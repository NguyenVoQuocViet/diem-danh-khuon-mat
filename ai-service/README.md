# ai-service — Dịch vụ nhận diện khuôn mặt (Python)

FastAPI + OpenCV + DeepFace (RetinaFace phát hiện mặt, ArcFace trích vector 512 chiều).

## 1. Cài đặt (một lần)

Cần **Python 3.11** (đã có trên máy). Mở PowerShell trong thư mục `ai-service`:

```powershell
py -3.11 -m venv .venv
.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
pip install -r requirements.txt
```

## 2. Chạy

```powershell
.venv\Scripts\Activate.ps1
uvicorn app.main:app --host 127.0.0.1 --port 8001
```

- **Lần chạy đầu:** DeepFace tự tải trọng số mô hình (RetinaFace khoảng 120 MB, ArcFace khoảng 130 MB) về `C:\Users\<tên>\.deepface\weights`. Các lần sau không tải lại.
- **Kiểm tra:** mở http://127.0.0.1:8001/health
- **Thử API trên trình duyệt:** mở http://127.0.0.1:8001/docs (Swagger).

## 3. Gửi thử một ảnh

Mở cửa sổ PowerShell thứ hai (vẫn kích hoạt `.venv`):

```powershell
python cong_cu\thu_anh.py D:\anh\mat_toi.jpg register
python cong_cu\thu_anh.py D:\anh\ca_lop.jpg attendance
```

## 4. Đo FAR / FRR

Bỏ ảnh vào một thư mục, mỗi người một thư mục con. **Mỗi ảnh chỉ có một người.**

```
D:\du_lieu_do\
    66134510\dang_ky\    1.jpg ... 5.jpg   ảnh đăng ký (tối đa 5, như trên web)
    66134510\kiem_tra\   a.jpg b.jpg ...   ảnh khác, chụp lúc khác, để thử
    66134511\...
    nguoi_la_1\kiem_tra\ ...               không có dang_ky = người ngoài lớp
```

Chạy (uvicorn phải đang chạy):

```powershell
python cong_cu\do_far_frr.py D:\du_lieu_do
```

Màn hình in số người, số ảnh (đăng ký, kiểm tra, bị loại, dùng được), FAR và FRR. Kết quả ghi vào `docs/far_frr/`: `tong_hop.csv` (các con số trên) và `chi_tiet.csv` (từng ảnh kiểm tra: nhóm, nhận là ai, top1, top2, quyết định, đánh giá hoặc lý do bị loại). FAR = ảnh người lạ bị tự động ghi nhận / ảnh người lạ dùng được; FRR = ảnh người trong lớp không được tự động ghi nhận đúng / ảnh người trong lớp dùng được. Công cụ không đọc CSDL, không lưu ảnh hay vector. Ngưỡng mặc định chép từ bảng `CauHinh`; đổi bằng `--t-thap`, `--t-cao`, `--delta`.

Ảnh khuôn mặt là dữ liệu cá nhân: chỉ dùng ảnh của các bạn đã đồng ý, để thư mục ảnh ngoài repo (hoặc trong `ai-service/du_lieu_do/`, đã có trong `.gitignore`).

## 5. API

### `POST /detect`

Request:
```json
{
  "image_base64": "<ảnh JPEG/PNG mã hóa base64, có thể kèm 'data:image/jpeg;base64,'>",
  "mode": "register",
  "min_confidence": 0.90,
  "min_face_size": 80
}
```
- `mode`:
  - `register`: dùng khi đăng ký khuôn mặt. Ảnh phải có **đúng 1** mặt đạt chuẩn.
  - `attendance`: dùng khi điểm danh từ ảnh. Trả mọi mặt đạt chuẩn.
- `camera`: như `attendance` nhưng dành cho khung hình webcam (người đứng gần, mặt to): RetinaFace tìm mặt ở mức nhỏ hơn (`CANH_NGAN_PHAT_HIEN_CAMERA` trong `cau_hinh.py`) nên nhanh hơn khoảng 2,5 lần.
- `min_confidence`, `min_face_size`: .NET đọc từ bảng `CauHinh` (`diem_tin_cay_phat_hien`, `kich_thuoc_mat_toi_thieu`) rồi gửi sang. Không gửi thì dùng mặc định 0.90 và 80.

Response 200 là danh sách mặt (rỗng nếu không có ai):
```json
[
  {
    "bbox": [x, y, w, h],          // tọa độ trên ảnh GỐC gửi lên (đã đổi lại nếu ảnh bị thu nhỏ)
    "confidence": 0.9987,
    "quality": { "score": 0.83, "sharpness": 142.5, "roll": 3.1, "yaw_ratio": 0.04, "passed": true, "reasons": [] },
    "vector": [0.0123, -0.0456, ...]
  }
]
```
- `vector`: 512 số, đã chuẩn hóa L2 (độ dài = 1), nên cosine giữa hai vector bằng tích vô hướng của chúng.
- `quality.score` (0–1): lưu vào `Embedding.DiemChatLuong`.

Response 422 khi ảnh lỗi hoặc không đạt, ví dụ:
```json
{ "detail": "Có 2 khuôn mặt trong ảnh, khi đăng ký chỉ được 1 người." }
```

### `GET /health`
Trả tên mô hình và phiên bản, để .NET kiểm tra dịch vụ còn chạy.

## 6. Pipeline xử lý một khung hình (`app/xu_ly_anh.py`)

| Bước | Hàm | Làm gì |
|---|---|---|
| 1 | `giai_ma_anh` | Base64 → mảng byte → ảnh BGR, chỉ trong RAM (`cv2.imdecode`), không ghi file |
| 2 | `tien_xu_ly` | Cạnh dài > 960px thì thu về 960px. Ảnh tối (độ sáng TB < 80) thì dùng CLAHE trên kênh sáng L |
| 3 | `DeepFace.represent` (RetinaFace) | Tìm khuôn mặt + 5 điểm mốc (mắt, mũi, miệng) |
| 4 | lọc + `danh_gia_chat_luong` | Bỏ mặt có độ tin cậy < 0.90 hoặc nhỏ hơn 80px. Kiểm tra độ nét (phương sai Laplacian), góc nghiêng đầu (đường nối 2 mắt), mặt quay ngang (tâm 2 mắt lệch khỏi tâm khung) |
| 5 | `DeepFace.represent` (ArcFace) | Xoay thẳng theo 2 mắt, cắt và đưa về **112×112**, trích **vector 512 chiều** |
| 6 | chuẩn hóa L2 | `vector / ‖vector‖` |

Bước 3 và 5 do DeepFace làm trong một lần gọi `DeepFace.represent(..., detector_backend="retinaface", model_name="ArcFace", align=True)`.

Các ngưỡng chất lượng (độ nét 60, nghiêng 20°, lệch 0.15) nằm trong `app/cau_hinh.py`. Có thể chỉnh sau khi đo thực tế.

## 7. Cấu trúc

```
ai-service/
├── app/
│   ├── main.py        # FastAPI: /detect, /health
│   ├── xu_ly_anh.py   # pipeline xử lý ảnh
│   └── cau_hinh.py    # giá trị mặc định, ngưỡng chất lượng
├── cong_cu/
│   └── thu_anh.py     # gửi thử 1 ảnh
├── requirements.txt
└── README.md
```
