"""Đo FAR / FRR trên một bộ ảnh nhỏ.

Thư mục ảnh: mỗi người một thư mục con, mỗi ảnh chỉ có một người.
    du_lieu_do/<nguoi>/dang_ky/   ảnh đăng ký (tối đa 5)
    du_lieu_do/<nguoi>/kiem_tra/  ảnh để thử
Người không có ảnh đăng ký dùng được = người lạ (ngoài lớp).

FAR = ảnh người lạ bị TỰ ĐỘNG ghi nhận thành một người trong lớp / ảnh người lạ dùng được
FRR = ảnh người trong lớp KHÔNG được tự động ghi nhận đúng người / ảnh người trong lớp dùng được
("Cần xác nhận" không phải tự động ghi nhận. Ảnh bị loại vì không trích được mặt không tính vào mẫu số.)

Chạy (uvicorn phải đang chạy):  python cong_cu\\do_far_frr.py D:\\du_lieu_do
Ngưỡng mặc định chép từ bảng CauHinh.
"""
import argparse
import base64
import csv
import os

import numpy as np
import requests


def trich_vector(duong_dan, ts):
    """Trả về (vector, None) nếu ảnh có đúng 1 mặt đạt chuẩn, ngược lại (None, lý do bị loại)."""
    with open(duong_dan, "rb") as f:
        chuoi = base64.b64encode(f.read()).decode()
    yeu_cau = {"image_base64": chuoi, "mode": "register",
               "min_confidence": ts.min_confidence, "min_face_size": ts.min_face_size}
    tra_ve = requests.post(ts.dia_chi + "/detect", json=yeu_cau, timeout=120)
    if tra_ve.status_code != 200:
        try:
            return None, tra_ve.json().get("detail", "HTTP " + str(tra_ve.status_code))
        except ValueError:
            return None, "HTTP " + str(tra_ve.status_code)
    return np.array(tra_ve.json()[0]["vector"], dtype=np.float32), None


def doc_thu_muc(thu_muc, ts, gioi_han=None):
    """Đọc các ảnh trong thư mục: [(tên ảnh, vector hoặc None, lý do bị loại)]."""
    ten_anh = []
    if os.path.isdir(thu_muc):
        for ten in sorted(os.listdir(thu_muc)):
            if ten.lower().endswith((".jpg", ".jpeg", ".png")):
                ten_anh.append(ten)
    if gioi_han is not None:
        ten_anh = ten_anh[:gioi_han]   # cắt TRƯỚC khi gửi đi trích vector
    ds = []
    for ten in ten_anh:
        v, ly_do = trich_vector(os.path.join(thu_muc, ten), ts)
        ds.append((ten, v, ly_do))
    return ds


def ti_le(tu, mau):
    """Tránh chia cho 0: không có ảnh nào thì trả về None."""
    if mau == 0:
        return None
    return tu / mau


def phan_tram(x):
    if x is None:
        return "không tính được (không có ảnh)"
    return f"{x:.2%}"


def main():
    p = argparse.ArgumentParser()
    p.add_argument("thu_muc")
    p.add_argument("--dia-chi", default="http://127.0.0.1:8001")
    p.add_argument("--t-thap", type=float, default=0.32)
    p.add_argument("--t-cao", type=float, default=0.40)
    p.add_argument("--delta", type=float, default=0.08)
    p.add_argument("--min-confidence", type=float, default=0.90)
    p.add_argument("--min-face-size", type=int, default=80)
    p.add_argument("--ket-qua", default=os.path.join("..", "docs", "far_frr"))
    ts = p.parse_args()

    # 1. Trích vector. Đọc ảnh đăng ký của mọi người trước để biết ai là người trong lớp.
    mau = {}            # người trong lớp -> [vector đăng ký]
    so_anh_dang_ky = 0
    so_loai_dang_ky = 0
    ds_nguoi = []
    for nguoi in sorted(os.listdir(ts.thu_muc)):
        goc = os.path.join(ts.thu_muc, nguoi)
        if not os.path.isdir(goc):
            continue
        ds_nguoi.append(nguoi)
        for ten, v, ly_do in doc_thu_muc(os.path.join(goc, "dang_ky"), ts, gioi_han=5):
            so_anh_dang_ky += 1
            if v is None:
                so_loai_dang_ky += 1
            else:
                mau.setdefault(nguoi, []).append(v)

    if not mau:
        print("Không có người nào có ảnh đăng ký dùng được, không đo được.")
        return

    # Ảnh kiểm tra: nhóm "trong_lop" nếu người đó có vector đăng ký, ngược lại "nguoi_la"
    kiem_tra = []       # (nhóm, người, tên ảnh, vector, lý do bị loại)
    for nguoi in ds_nguoi:
        nhom = "trong_lop" if nguoi in mau else "nguoi_la"
        for ten, v, ly_do in doc_thu_muc(os.path.join(ts.thu_muc, nguoi, "kiem_tra"), ts):
            kiem_tra.append((nhom, nguoi, ten, v, ly_do))

    # 2. Nhận diện từng ảnh kiểm tra theo đúng quy tắc của hệ thống (sp_XuLyKetQuaNhanDien;
    #    ảnh tĩnh nên coi như đủ k/n khung hình) rồi đánh giá đúng/sai
    chi_tiet = []
    for nhom, nguoi, ten, v, ly_do in kiem_tra:
        if v is None:
            chi_tiet.append([nhom, nguoi, ten, "bi_loai", "", "", "", "", ly_do])
            continue

        diem = {}
        for ten_mau, ds_v in mau.items():
            diem[ten_mau] = max(float(np.dot(v, m)) for m in ds_v)   # cosine lớn nhất với các mẫu
        xep = sorted(diem.items(), key=lambda x: x[1], reverse=True)
        nhan_la, top1 = xep[0]
        top2 = xep[1][1] if len(xep) > 1 else 0.0
        if top1 < ts.t_thap:
            quyet_dinh = "BoQua"
        elif top1 >= ts.t_cao and top1 - top2 >= ts.delta:
            quyet_dinh = "GhiNhanTuDong"
        else:
            quyet_dinh = "CanXacNhan"

        if nhom == "trong_lop":
            if quyet_dinh == "GhiNhanTuDong" and nhan_la == nguoi:
                danh_gia = "Dung"
            elif quyet_dinh == "GhiNhanTuDong":
                danh_gia = "NhanSaiNguoi"        # tính vào FRR
            else:
                danh_gia = "TuChoi"              # Cần xác nhận / Bỏ qua: tính vào FRR
        else:
            if quyet_dinh == "GhiNhanTuDong":
                danh_gia = "ChapNhanNham"        # tính vào FAR
            else:
                danh_gia = "TuChoiDung"
        chi_tiet.append([nhom, nguoi, ten, "dung_duoc", nhan_la, round(top1, 4), round(top2, 4), quyet_dinh, danh_gia])

    # 3. FAR / FRR: mẫu số chỉ gồm ảnh dùng được của đúng nhóm
    dung_duoc = [c for c in chi_tiet if c[3] == "dung_duoc"]
    anh_la = [c for c in dung_duoc if c[0] == "nguoi_la"]
    anh_lop = [c for c in dung_duoc if c[0] == "trong_lop"]
    so_chap_nhan_nham = sum(1 for c in anh_la if c[8] == "ChapNhanNham")
    so_dung = sum(1 for c in anh_lop if c[8] == "Dung")
    so_tu_choi = sum(1 for c in anh_lop if c[8] == "TuChoi")
    so_nhan_sai = sum(1 for c in anh_lop if c[8] == "NhanSaiNguoi")
    far = ti_le(so_chap_nhan_nham, len(anh_la))
    frr = ti_le(so_tu_choi + so_nhan_sai, len(anh_lop))

    # 4. Ghi CSV: chi tiết từng ảnh kiểm tra và bảng tổng hợp
    so_nguoi_la = len(ds_nguoi) - len(mau)
    so_kt_lop = sum(1 for k in kiem_tra if k[0] == "trong_lop")
    so_kt_la = sum(1 for k in kiem_tra if k[0] == "nguoi_la")
    so_loai_kiem_tra = len(kiem_tra) - len(dung_duoc)
    tong_hop = [
        ["Tổng số người tham gia", len(ds_nguoi)],
        ["Người trong lớp (có ảnh đăng ký dùng được)", len(mau)],
        ["Người lạ", so_nguoi_la],
        ["Tổng ảnh đăng ký", so_anh_dang_ky],
        ["Ảnh đăng ký bị loại", so_loai_dang_ky],
        ["Tổng ảnh kiểm tra ban đầu", len(kiem_tra)],
        ["Ảnh kiểm tra của người trong lớp", so_kt_lop],
        ["Ảnh kiểm tra của người lạ", so_kt_la],
        ["Ảnh kiểm tra bị loại (không trích được khuôn mặt)", so_loai_kiem_tra],
        ["Ảnh kiểm tra dùng để tính FAR/FRR", len(dung_duoc)],
        ["Ảnh người lạ được kiểm tra", len(anh_la)],
        ["Ảnh người lạ bị nhận nhầm", so_chap_nhan_nham],
        ["FAR (%)", "" if far is None else round(far * 100, 2)],
        ["Ảnh người trong lớp được kiểm tra", len(anh_lop)],
        ["Ảnh người trong lớp nhận diện đúng", so_dung],
        ["Ảnh người trong lớp bị từ chối hoặc nhận sai", so_tu_choi + so_nhan_sai],
        ["  - trong đó bị từ chối (Cần xác nhận / Bỏ qua)", so_tu_choi],
        ["  - trong đó nhận sai người", so_nhan_sai],
        ["FRR (%)", "" if frr is None else round(frr * 100, 2)],
        ["Ngưỡng T_thap / T_cao / delta", f"{ts.t_thap} / {ts.t_cao} / {ts.delta}"],
    ]
    os.makedirs(ts.ket_qua, exist_ok=True)
    with open(os.path.join(ts.ket_qua, "chi_tiet.csv"), "w", newline="", encoding="utf-8-sig") as f:
        w = csv.writer(f)
        w.writerow(["nhom", "nguoi", "anh", "trang_thai", "nhan_la", "top1", "top2", "quyet_dinh", "danh_gia_hoac_ly_do_loai"])
        w.writerows(chi_tiet)
    with open(os.path.join(ts.ket_qua, "tong_hop.csv"), "w", newline="", encoding="utf-8-sig") as f:
        w = csv.writer(f)
        w.writerow(["chi_so", "gia_tri"])
        w.writerows(tong_hop)

    # 5. In ra màn hình
    for ten_chi_so, gia_tri in tong_hop:
        if ten_chi_so.startswith("FAR"):
            gia_tri = f"{phan_tram(far)} ({so_chap_nhan_nham}/{len(anh_la)})"
        elif ten_chi_so.startswith("FRR"):
            gia_tri = f"{phan_tram(frr)} ({so_tu_choi + so_nhan_sai}/{len(anh_lop)})"
        print(f"{ten_chi_so}: {gia_tri}")
    print("CSV ghi tại:", os.path.abspath(ts.ket_qua))


if __name__ == "__main__":
    main()
