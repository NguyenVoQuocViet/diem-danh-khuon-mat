"""Các giá trị cấu hình của dịch vụ AI.

Ngưỡng phát hiện (độ tin cậy, kích thước mặt) nằm trong bảng CauHinh của CSDL.
Dịch vụ Python KHÔNG đọc CSDL: .NET đọc rồi gửi kèm trong mỗi request.
Giá trị dưới đây chỉ là mặc định khi request không gửi.
"""
import os

# Mặc định, trùng với bảng CauHinh (diem_tin_cay_phat_hien, kich_thuoc_mat_toi_thieu)
DO_TIN_CAY_TOI_THIEU = 0.90
KICH_THUOC_MAT_TOI_THIEU = 80  # pixel, cạnh ngắn của khung mặt

# Thu nhỏ ảnh: cạnh dài lớn hơn mức này thì thu về đúng mức này (ảnh nhỏ hơn 640 giữ nguyên)
CANH_DAI_TOI_DA = 960

# RetinaFace tìm mặt trên ảnh có cạnh ngắn bằng mức này (thư viện mặc định 1024).
# DeepFace thêm viền làm ảnh to gấp đôi trước khi tìm mặt, nên 1024 rất chậm trên CPU;
# 640 nhanh khoảng 2,5 lần, vector gần như không đổi (cosine 0,93-0,98 so với 1024).
CANH_NGAN_PHAT_HIEN = 640
# Khung hình camera (mode "camera"): người đứng gần webcam nên mặt to, tìm mặt ở mức nhỏ hơn cho nhanh
# (đo trên khung 960x540: 640 -> 5,2 s; 360 -> 2,1 s; vector so với 640 vẫn giống 0,92-0,97).
CANH_NGAN_PHAT_HIEN_CAMERA = 360

# Ảnh tối (độ sáng trung bình 0-255 thấp hơn mức này) thì tăng tương phản bằng CLAHE
DO_SANG_TOI = 80

# Kiểm tra chất lượng khuôn mặt
DO_NET_TOI_THIEU = 60.0      # phương sai Laplacian của mặt 112x112; nhỏ hơn = mờ
GOC_NGHIENG_TOI_DA = 20.0    # độ, góc của đường nối 2 mắt so với phương ngang
DO_LECH_NGANG_TOI_DA = 0.15  # (tâm 2 mắt - tâm khung) / bề rộng khung; lớn = quay mặt sang bên

# Giới hạn kích thước chuỗi base64 gửi lên (khoảng 6 MB ảnh)
BASE64_TOI_DA = 8_000_000

# Mô hình (bắt buộc theo đề tài)
DETECTOR = "retinaface"
MO_HINH = "ArcFace"
PHIEN_BAN_MO_HINH = os.getenv("PHIEN_BAN_MO_HINH", "ArcFace-r100-v1")
