"""Pipeline xử lý 1 khung hình: ảnh base64 -> danh sách khuôn mặt (khung, độ tin cậy, chất lượng, vector).
"""
import base64
import binascii
import math
import threading

import cv2
import numpy as np
from deepface import DeepFace
from retinaface.commons import preprocess as rf_tien_xu_ly

from app import cau_hinh

_khoa_mo_hinh = threading.Lock()


# Thư viện RetinaFace luôn đưa ảnh về cạnh ngắn 1024px trước khi tìm mặt (cố định trong code thư viện,
# DeepFace không cho đổi). Thay hàm thu phóng của thư viện để dùng CANH_NGAN_PHAT_HIEN cho nhanh hơn.
# Mức tìm mặt của lần gọi hiện tại (chỉ đổi khi đang giữ _khoa_mo_hinh nên các request không giẫm lên nhau).
_thu_phong_goc = rf_tien_xu_ly.resize_image
_canh_phat_hien = cau_hinh.CANH_NGAN_PHAT_HIEN


def _thu_phong_nho_hon(img, scales, allow_upscaling):
    return _thu_phong_goc(img, [_canh_phat_hien, scales[1]], allow_upscaling)

rf_tien_xu_ly.resize_image = _thu_phong_nho_hon

class LoiAnh(Exception):
    """Lỗi do ảnh gửi lên (không đọc được, không đúng 1 khuôn mặt...). Trả về HTTP 422."""

# ---------- Bước 1: giải mã base64 ----------

def giai_ma_anh(image_base64: str) -> np.ndarray:
    # Bỏ phần đầu "data:image/jpeg;base64," nếu trình duyệt gửi kèm
    if "," in image_base64[:100]:
        image_base64 = image_base64.split(",", 1)[1]

    if len(image_base64) > cau_hinh.BASE64_TOI_DA:
        raise LoiAnh("Ảnh quá lớn.")

    try:
        du_lieu = base64.b64decode(image_base64, validate=True)
    except (binascii.Error, ValueError):
        raise LoiAnh("Chuỗi base64 không hợp lệ.")

    mang_byte = np.frombuffer(du_lieu, dtype=np.uint8)
    anh = cv2.imdecode(mang_byte, cv2.IMREAD_COLOR)  # ảnh màu BGR
    if anh is None:
        raise LoiAnh("Không đọc được ảnh (chỉ nhận JPEG/PNG).")
    return anh


# ---------- Bước 2: thu nhỏ + tăng sáng ----------

def tien_xu_ly(anh: np.ndarray) -> np.ndarray:
    cao, rong = anh.shape[:2]
    canh_dai = max(cao, rong)
    if canh_dai > cau_hinh.CANH_DAI_TOI_DA:
        ti_le = cau_hinh.CANH_DAI_TOI_DA / canh_dai
        anh = cv2.resize(anh, (round(rong * ti_le), round(cao * ti_le)), interpolation=cv2.INTER_AREA)

    xam = cv2.cvtColor(anh, cv2.COLOR_BGR2GRAY)
    if xam.mean() < cau_hinh.DO_SANG_TOI:
        # CLAHE chỉ trên kênh độ sáng L (không làm sai màu da)
        lab = cv2.cvtColor(anh, cv2.COLOR_BGR2LAB)
        l, a, b = cv2.split(lab)
        clahe = cv2.createCLAHE(clipLimit=2.0, tileGridSize=(8, 8))
        l = clahe.apply(l)
        anh = cv2.cvtColor(cv2.merge((l, a, b)), cv2.COLOR_LAB2BGR)
    return anh


# ---------- Bước 4: kiểm tra chất lượng 1 khuôn mặt ----------

def danh_gia_chat_luong(anh: np.ndarray, khung: dict) -> dict:
    x, y, w, h = khung["x"], khung["y"], khung["w"], khung["h"]
    mat = anh[max(y, 0):y + h, max(x, 0):x + w]

    # Độ nét: phương sai Laplacian trên mặt đã đưa về 112x112 (cùng tỉ lệ để so được với nhau)
    mat_xam = cv2.cvtColor(cv2.resize(mat, (112, 112)), cv2.COLOR_BGR2GRAY)
    do_net = float(cv2.Laplacian(mat_xam, cv2.CV_64F).var())

    # Góc: dựa vào vị trí 2 mắt do RetinaFace trả về
    goc_nghieng = 0.0
    do_lech = 0.0
    mat_trai = khung.get("left_eye")
    mat_phai = khung.get("right_eye")
    if mat_trai is not None and mat_phai is not None:
        dx = mat_trai[0] - mat_phai[0]
        dy = mat_trai[1] - mat_phai[1]
        goc_nghieng = abs(math.degrees(math.atan2(dy, dx)))
        if goc_nghieng > 90:
            goc_nghieng = 180 - goc_nghieng
        tam_hai_mat = (mat_trai[0] + mat_phai[0]) / 2
        do_lech = abs(tam_hai_mat - (x + w / 2)) / w

    ly_do = []
    if do_net < cau_hinh.DO_NET_TOI_THIEU:
        ly_do.append("ảnh mờ")
    if goc_nghieng > cau_hinh.GOC_NGHIENG_TOI_DA:
        ly_do.append("đầu nghiêng")
    if do_lech > cau_hinh.DO_LECH_NGANG_TOI_DA:
        ly_do.append("mặt quay sang bên")

    diem_net = min(do_net / (2 * cau_hinh.DO_NET_TOI_THIEU), 1.0)
    diem_goc = max(1 - goc_nghieng / (2 * cau_hinh.GOC_NGHIENG_TOI_DA), 0.0)
    diem_lech = max(1 - do_lech / (2 * cau_hinh.DO_LECH_NGANG_TOI_DA), 0.0)

    return {
        "score": round((diem_net + diem_goc + diem_lech) / 3, 4),
        "sharpness": round(do_net, 1),
        "roll": round(goc_nghieng, 1),
        "yaw_ratio": round(do_lech, 3),
        "passed": len(ly_do) == 0,
        "reasons": ly_do,
    }


# ---------- Toàn bộ pipeline ----------

def xu_ly_khung_hinh(image_base64: str, mode: str, do_tin_cay_toi_thieu: float, kich_thuoc_toi_thieu: int) -> list:
    anh_goc = giai_ma_anh(image_base64)
    anh = tien_xu_ly(anh_goc)
    # Ảnh lớn bị thu nhỏ ở bước 2: tỉ lệ để đổi khung mặt về tọa độ ảnh gốc (web vẽ khung lên ảnh gốc)
    ti_le_goc = anh_goc.shape[1] / anh.shape[1]

    # Bước 3 + 5: RetinaFace phát hiện mặt, căn chỉnh theo 2 mắt, đưa về 112x112,
    # rồi ArcFace trích vector 512 chiều. DeepFace làm cả chuỗi này trong 1 lần gọi.
    global _canh_phat_hien
    with _khoa_mo_hinh:
        if mode == "camera":
            _canh_phat_hien = cau_hinh.CANH_NGAN_PHAT_HIEN_CAMERA
        else:
            _canh_phat_hien = cau_hinh.CANH_NGAN_PHAT_HIEN
        ket_qua = DeepFace.represent(
            img_path=anh,
            model_name=cau_hinh.MO_HINH,
            detector_backend=cau_hinh.DETECTOR,
            align=True,
            enforce_detection=False,  # không có mặt thì trả danh sách rỗng thay vì báo lỗi
        )

    cac_mat = []
    so_mat_bi_loai_vi_chat_luong = 0
    ly_do_chat_luong = []
    for mat in ket_qua:
        khung = mat["facial_area"]
        do_tin_cay = float(mat.get("face_confidence") or 0)

        # Lọc theo độ tin cậy và kích thước (enforce_detection=False có thể trả "mặt" là cả ảnh, độ tin cậy 0)
        if do_tin_cay < do_tin_cay_toi_thieu:
            continue
        if min(khung["w"], khung["h"]) < kich_thuoc_toi_thieu:
            continue

        chat_luong = danh_gia_chat_luong(anh, khung)
        if not chat_luong["passed"]:
            so_mat_bi_loai_vi_chat_luong += 1
            ly_do_chat_luong = chat_luong["reasons"]
            continue

        # Chuẩn hóa L2: độ dài vector = 1, khi đó cosine = tích vô hướng
        vector = np.asarray(mat["embedding"], dtype=np.float32)
        do_dai = float(np.linalg.norm(vector))
        if do_dai == 0:
            continue
        vector = vector / do_dai

        cac_mat.append({
            "bbox": [round(khung["x"] * ti_le_goc), round(khung["y"] * ti_le_goc),
                     round(khung["w"] * ti_le_goc), round(khung["h"] * ti_le_goc)],
            "confidence": round(do_tin_cay, 4),
            "quality": chat_luong,
            "vector": [round(float(v), 6) for v in vector],
        })

    # Đăng ký khuôn mặt: bắt buộc đúng 1 mặt đạt chuẩn
    if mode == "register":
        if len(cac_mat) == 0:
            if so_mat_bi_loai_vi_chat_luong > 0:
                raise LoiAnh("Khuôn mặt chưa đạt: " + ", ".join(ly_do_chat_luong) + ". Nhìn thẳng camera, giữ yên.")
            raise LoiAnh("Không tìm thấy khuôn mặt đủ rõ, đủ lớn trong ảnh.")
        if len(cac_mat) > 1:
            raise LoiAnh(f"Có {len(cac_mat)} khuôn mặt trong ảnh, khi đăng ký chỉ được 1 người.")

    return cac_mat


def khoi_dong_mo_hinh():
    anh_trang = np.zeros((160, 160, 3), dtype=np.uint8)
    with _khoa_mo_hinh:
        DeepFace.represent(img_path=anh_trang, model_name=cau_hinh.MO_HINH,
                           detector_backend=cau_hinh.DETECTOR, enforce_detection=False)
