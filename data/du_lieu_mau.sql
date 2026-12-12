USE DiemDanhKhuonMat;
GO
SET NOCOUNT ON;
GO

-------------------------------------------------------------------------------
-- 0) XÓA DỮ LIỆU CŨ
-------------------------------------------------------------------------------
DELETE FROM ThamDu;
DELETE FROM SuKien;
DELETE FROM ThoiTiet;
DELETE FROM LichSuChinhSua;
DELETE FROM DiemDanh;
DELETE FROM Embedding;
DELETE FROM BuoiHoc;
DELETE FROM DangKyHoc;
DELETE FROM LopHocPhan;
DELETE FROM SinhVien;
DELETE FROM GiangVien;
DELETE FROM Phong;
DELETE FROM HocPhan;
DELETE FROM CauHinh;
GO

-------------------------------------------------------------------------------
-- 1) DANH MỤC GỐC
-------------------------------------------------------------------------------
INSERT INTO HocPhan (MaHP, TenHP, SoTinChi) VALUES
 ('CT101', N'Cơ sở dữ liệu',             3),
 ('CT102', N'Lập trình hướng đối tượng', 3),
 ('CT201', N'Trí tuệ nhân tạo',          3),
 ('CT202', N'Công nghệ phần mềm',        2);
GO

INSERT INTO Phong (MaPhong, TenPhong, SucChua) VALUES
 ('G3-01',  N'Giảng đường G3-01', 80),
 ('G3-02',  N'Giảng đường G3-02', 60),
 ('LAB-01', N'Phòng máy LAB-01',  40),
 ('LAB-02', N'Phòng máy LAB-02',  40);
GO

-- UserId là Id tài khoản Identity minh họa (không có ràng buộc khóa ngoại ở CSDL)
INSERT INTO GiangVien (MaGV, HoTen, Email, MaKhoa, UserId) VALUES
 ('GV001', N'Trần Viết Thi',  N'thitv@ntu.edu.vn',   'CNTT', N'U-GV001'),
 ('GV002', N'Lê Hoàng Thanh', N'thanhlh@ntu.edu.vn', 'CNTT', N'U-GV002');
GO

INSERT INTO SinhVien (MaSV, HoTen, NgaySinh, Email, MaLop, UserId, DongYSinhTrac, NgayDongY) VALUES
 ('66134510', N'Nguyễn Võ Quốc Việt', '2004-02-11', N'viet.nvq@ntu.edu.vn', '66.CNPM', N'U-SV01', 1, '2026-09-05T08:00:00'),
 ('66134511', N'Nguyễn Văn An',       '2004-05-20', N'an.nv@ntu.edu.vn',    '66.CNPM', N'U-SV02', 1, '2026-09-05T08:05:00'),
 ('66134512', N'Trần Thanh Bình',     '2004-07-01', N'binh.tt@ntu.edu.vn',  '66.CNPM', N'U-SV03', 1, '2026-09-05T08:10:00'),
 ('66134513', N'Lê Chí Cường',        '2004-03-15', N'cuong.lc@ntu.edu.vn', '66.CNPM', N'U-SV04', 1, '2026-09-05T08:12:00'),
 ('66134514', N'Phạm Thị Dung',       '2004-11-09', N'dung.pt@ntu.edu.vn',  '66.CNPM', N'U-SV05', 1, '2026-09-05T08:15:00'),
 ('66134515', N'Ngô Hoàng Hà',        '2004-08-22', N'ha.nh@ntu.edu.vn',    '66.CNPM', N'U-SV06', 0, NULL),
 ('66134516', N'Võ Hương Giang',      '2004-12-30', N'giang.vh@ntu.edu.vn', '66.CNPM', N'U-SV07', 1, '2026-09-06T09:00:00'),
 ('66134517', N'Đặng Quốc Khánh',     '2004-01-18', N'khanh.dq@ntu.edu.vn', '66.CNPM', N'U-SV08', 1, '2026-09-06T09:05:00');
GO

-------------------------------------------------------------------------------
-- 2) LỚP HỌC PHẦN + ĐĂNG KÝ HỌC
-------------------------------------------------------------------------------
-- CT101.01: Cơ sở dữ liệu - GV001, phòng LAB-01, thứ 3, tiết 1, 3 tiết (buổi sáng)
-- CT201.01: Trí tuệ nhân tạo - GV002, phòng G3-01, thứ 5, tiết 7 (buổi chiều)
INSERT INTO LopHocPhan (MaLHP, MaHP, MaGV, MaPhong, HocKy, Thu, TietBatDau, SoTiet) VALUES
 ('CT101.01', 'CT101', 'GV001', 'LAB-01', '2026.1', 3, 1, 3),
 ('CT201.01', 'CT201', 'GV002', 'G3-01',  '2026.1', 5, 7, 3);
GO

-- Lớp CT101.01: 7 sinh viên (66134515 chưa đồng ý sinh trắc nhưng vẫn đăng ký học)
INSERT INTO DangKyHoc (MaLHP, MaSV) VALUES
 ('CT101.01','66134510'),('CT101.01','66134511'),('CT101.01','66134512'),
 ('CT101.01','66134513'),('CT101.01','66134514'),('CT101.01','66134515'),
 ('CT101.01','66134516');
-- Lớp CT201.01: 5 sinh viên
INSERT INTO DangKyHoc (MaLHP, MaSV) VALUES
 ('CT201.01','66134510'),('CT201.01','66134513'),('CT201.01','66134514'),
 ('CT201.01','66134516'),('CT201.01','66134517');
GO

-------------------------------------------------------------------------------
-- 3) BUỔI HỌC
--    CT101.01: 2 buổi đã đóng (tuần trước) + 1 buổi đang mở (hôm nay)
-------------------------------------------------------------------------------
INSERT INTO BuoiHoc (MaLHP, Ngay, GioBatDau, SoPhutTre, TrangThai) VALUES
 ('CT101.01', '2026-11-25', '07:00:00', 15, 'DaDong'),
 ('CT101.01', '2026-12-02', '07:00:00', 15, 'DaDong'),
 ('CT101.01', '2026-12-09', '07:00:00', 15, 'DangMo'),
 ('CT201.01', '2026-11-27', '13:00:00', 15, 'DaDong');
GO

-- Lấy đúng MaBuoi (IDENTITY) để tham chiếu an toàn
DECLARE @B1 INT, @B2 INT, @B3 INT, @B4 INT;
SELECT @B1 = MaBuoi FROM BuoiHoc WHERE MaLHP='CT101.01' AND Ngay='2026-11-25';
SELECT @B2 = MaBuoi FROM BuoiHoc WHERE MaLHP='CT101.01' AND Ngay='2026-12-02';
SELECT @B3 = MaBuoi FROM BuoiHoc WHERE MaLHP='CT101.01' AND Ngay='2026-12-09';
SELECT @B4 = MaBuoi FROM BuoiHoc WHERE MaLHP='CT201.01' AND Ngay='2026-11-27';

-------------------------------------------------------------------------------
-- 4) ĐIỂM DANH
--    Buổi 1 (đã đóng): hầu hết có mặt, 1 trễ, 1 vắng, 1 có phép
-------------------------------------------------------------------------------
INSERT INTO DiemDanh (MaBuoi, MaSV, ThoiGian, TrangThai, DoTuongDong, Nguon) VALUES
 (@B1,'66134510','2026-11-25T07:02:10','CoMat', 0.5820,'AI'),
 (@B1,'66134511','2026-11-25T07:05:40','CoMat', 0.5410,'AI'),
 (@B1,'66134512','2026-11-25T07:08:05','CoMat', 0.6130,'AI'),
 (@B1,'66134513','2026-11-25T07:22:30','Tre',   0.4990,'AI'),   -- quá 15 phút
 (@B1,'66134514','2026-11-25T07:03:00','CoMat', 0.5700,'AI'),
 (@B1,'66134515',NULL,                 'Vang',  NULL,  'AI'),   -- do sp_KetThucBuoiHoc
 (@B1,'66134516',NULL,                 'CoPhep',NULL,  'ThuCong');

-- Buổi 2 (đã đóng): có một bản ghi CanXacNhan sẽ được giảng viên sửa ở mục 8
INSERT INTO DiemDanh (MaBuoi, MaSV, ThoiGian, TrangThai, DoTuongDong, Nguon) VALUES
 (@B2,'66134510','2026-12-02T07:01:50','CoMat',     0.6010,'AI'),
 (@B2,'66134511','2026-12-02T07:04:20','CoMat',     0.5330,'AI'),
 (@B2,'66134512','2026-12-02T07:10:15','CanXacNhan',0.3600,'AI'),  -- nằm giữa T_thấp..T_cao
 (@B2,'66134513','2026-12-02T07:06:00','CoMat',     0.5120,'AI'),
 (@B2,'66134514',NULL,                 'Vang',      NULL,  'AI'),
 (@B2,'66134515',NULL,                 'Vang',      NULL,  'AI'),
 (@B2,'66134516','2026-12-02T07:03:40','CoMat',     0.5890,'AI');

-- Buổi 3 (đang mở): mới vài sinh viên vừa được AI nhận diện
INSERT INTO DiemDanh (MaBuoi, MaSV, ThoiGian, TrangThai, DoTuongDong, Nguon) VALUES
 (@B3,'66134510','2026-12-09T07:00:55','CoMat', 0.5950,'AI'),
 (@B3,'66134512','2026-12-09T07:02:10','CoMat', 0.6220,'AI');

-- Buổi 4 - lớp CT201.01 (đã đóng)
INSERT INTO DiemDanh (MaBuoi, MaSV, ThoiGian, TrangThai, DoTuongDong, Nguon) VALUES
 (@B4,'66134510','2026-11-27T13:01:30','CoMat', 0.5600,'AI'),
 (@B4,'66134513','2026-11-27T13:02:00','CoMat', 0.5440,'AI'),
 (@B4,'66134514','2026-11-27T13:18:00','Tre',   0.5010,'AI'),
 (@B4,'66134516','2026-11-27T13:04:10','CoMat', 0.5720,'AI'),
 (@B4,'66134517',NULL,                 'Vang',  NULL,  'AI');
GO

-------------------------------------------------------------------------------
-- 5) FACE EMBEDDING (giả lập)
--    Vector thật là embedding ArcFace 512 chiều đã mã hóa AES-256 (~2,1 KB).
--    Ở đây chỉ chèn chuỗi byte placeholder để minh họa cấu trúc. Mỗi SV đã đồng
--    ý sinh trắc có 5 bản ghi (5 tư thế: thẳng, trái, phải, ngẩng, cúi).
-------------------------------------------------------------------------------
;WITH TuThe AS (
    SELECT * FROM (VALUES
        (1,0.95),(2,0.90),(3,0.91),(4,0.88),(5,0.89)
    ) AS t(STT, ChatLuong)
)
INSERT INTO Embedding (MaSV, Vector, PhienBanMoHinh, DiemChatLuong, NgayTao)
SELECT  sv.MaSV,
        CONVERT(VARBINARY(MAX),
            N'ENC::' + sv.MaSV + N'::poz' + CAST(t.STT AS NVARCHAR(2))),  -- placeholder
        'ArcFace-r100-v1',
        t.ChatLuong,
        '2026-09-10T10:00:00'
FROM    SinhVien sv
        CROSS JOIN TuThe t
WHERE   sv.DongYSinhTrac = 1;   -- chỉ SV đã đồng ý mới có dữ liệu sinh trắc
GO

-------------------------------------------------------------------------------
-- 6) CẤU HÌNH NGƯỠNG (mục 2.4.3 - bảng tham số)
-------------------------------------------------------------------------------
INSERT INTO CauHinh (Khoa, GiaTri, MoTa) VALUES
 ('T_thap',                  '0.32', N'Dưới ngưỡng này coi là không xác định (cosine)'),
 ('T_cao',                   '0.40', N'Từ ngưỡng này mới tự động ghi có mặt (cosine)'),
 ('delta',                   '0.08', N'Khoảng cách tối thiểu top1 - top2'),
 ('k_khung',                 '3',    N'Số khung hình cần khớp (k)'),
 ('n_khung',                 '5',    N'Tổng số khung hình xét (n)'),
 ('diem_tin_cay_phat_hien',  '0.90', N'Ngưỡng tin cậy RetinaFace'),
 ('kich_thuoc_mat_toi_thieu','80',   N'Kích thước mặt tối thiểu (px)'),
 ('phien_ban_mo_hinh', 'ArcFace-r100-v1', N'Phiên bản mô hình trích đặc trưng hiện hành');
GO

-------------------------------------------------------------------------------
-- 7) DỮ LIỆU ỨNG DỤNG MỞ RỘNG (mục 2.7)
-------------------------------------------------------------------------------
INSERT INTO ThoiTiet (Ngay, LuongMua, NhietDo) VALUES
 ('2026-11-25',  0.0, 29.5),
 ('2026-11-27', 12.4, 26.0),
 ('2026-12-02', 45.8, 24.5),   -- ngày mưa lớn
 ('2026-12-09',  2.0, 28.0);
GO

INSERT INTO SuKien (TenSK, ThoiGian, DiaDiem) VALUES
 (N'Sinh hoạt công dân đầu khóa', '2026-12-15T08:00:00', N'Hội trường số 1'),
 (N'Hội thảo Trí tuệ nhân tạo',   '2026-12-20T14:00:00', N'Giảng đường G3-01');
GO

DECLARE @SK1 INT = (SELECT MIN(MaSK) FROM SuKien);
INSERT INTO ThamDu (MaSK, MaSV) VALUES
 (@SK1,'66134510'),(@SK1,'66134511'),(@SK1,'66134513'),(@SK1,'66134516');
GO

-------------------------------------------------------------------------------
-- 8) DEMO TRIGGER trg_DiemDanh_Update
--    Giảng viên sửa tay bản ghi CanXacNhan ở buổi 2 thành CoMat.
--    SESSION_CONTEXT cung cấp người sửa + lý do để Trigger ghi LichSuChinhSua.
-------------------------------------------------------------------------------
DECLARE @B2b INT = (SELECT MaBuoi FROM BuoiHoc WHERE MaLHP='CT101.01' AND Ngay='2026-12-02');

EXEC sp_set_session_context @key=N'NguoiSua',     @value=N'GV001';
EXEC sp_set_session_context @key=N'LyDoChinhSua', @value=N'AI nhận diện chưa chắc chắn, giảng viên xác nhận có mặt';

UPDATE DiemDanh
SET    TrangThai = 'CoMat', Nguon = 'ThuCong'
WHERE  MaBuoi = @B2b AND MaSV = '66134512';
GO

-------------------------------------------------------------------------------
-- 9) KIỂM TRA NHANH
-------------------------------------------------------------------------------
PRINT N'--- Số dòng mỗi bảng ---';
SELECT 'SinhVien' AS Bang, COUNT(*) AS SoDong FROM SinhVien
UNION ALL SELECT 'DangKyHoc',      COUNT(*) FROM DangKyHoc
UNION ALL SELECT 'BuoiHoc',        COUNT(*) FROM BuoiHoc
UNION ALL SELECT 'DiemDanh',       COUNT(*) FROM DiemDanh
UNION ALL SELECT 'Embedding',  COUNT(*) FROM Embedding
UNION ALL SELECT 'LichSuChinhSua', COUNT(*) FROM LichSuChinhSua
UNION ALL SELECT 'CauHinh',        COUNT(*) FROM CauHinh;

PRINT N'--- Nhật ký chỉnh sửa do Trigger ghi ---';
SELECT MaLS, MaBuoi, MaSV, TrangThaiCu, TrangThaiMoi, NguoiSua, LyDo FROM LichSuChinhSua;

PRINT N'--- Thống kê chuyên cần lớp CT101.01 ---';
EXEC sp_ThongKeChuyenCan @MaLHP = 'CT101.01';
GO