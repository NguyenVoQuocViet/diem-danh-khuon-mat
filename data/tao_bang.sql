-- =============================================================
-- CSDL hệ thống điểm danh bằng nhận diện khuôn mặt
-- Chạy: sqlcmd -S localhost -E -C -f 65001 -I -i tao_bang.sql
-- Sau đó chạy du_lieu_mau.sql để có dữ liệu mẫu.
-- =============================================================

-- 1. Tạo database
IF DB_ID(N'DiemDanhKhuonMat') IS NULL
    CREATE DATABASE DiemDanhKhuonMat;
GO
USE DiemDanhKhuonMat;
GO

-- 2. Tạo bảng

-- 2.1 Học phần
CREATE TABLE HocPhan (
    MaHP        VARCHAR(10)   NOT NULL CONSTRAINT PK_HocPhan PRIMARY KEY,
    TenHP       NVARCHAR(150) NOT NULL,
    SoTinChi    TINYINT       NOT NULL
        CONSTRAINT CK_HocPhan_SoTinChi CHECK (SoTinChi > 0)
);
GO

-- 2.2 Phòng
CREATE TABLE Phong (
    MaPhong     VARCHAR(10)  NOT NULL CONSTRAINT PK_Phong PRIMARY KEY,
    TenPhong    NVARCHAR(50) NOT NULL,
    SucChua     INT          NOT NULL
        CONSTRAINT CK_Phong_SucChua CHECK (SucChua > 0)
);
GO

-- 2.3 Giảng viên
CREATE TABLE GiangVien (
    MaGV        VARCHAR(8)    NOT NULL CONSTRAINT PK_GiangVien PRIMARY KEY,
    HoTen       NVARCHAR(100) NOT NULL,
    Email       VARCHAR(100)  NULL,
    MaKhoa      VARCHAR(10)   NULL,
    UserId      NVARCHAR(450) NULL,          -- liên kết AspNetUsers.Id (Identity quản lý ở tầng app)
    CONSTRAINT UQ_GiangVien_Email UNIQUE (Email)
);
GO

-- 2.4 Sinh viên
CREATE TABLE SinhVien (
    MaSV            VARCHAR(8)    NOT NULL CONSTRAINT PK_SinhVien PRIMARY KEY,
    HoTen           NVARCHAR(100) NOT NULL,
    NgaySinh        DATE          NULL,
    Email           VARCHAR(100)  NOT NULL,
    MaLop           VARCHAR(20)   NULL,
    UserId          NVARCHAR(450) NULL,       -- liên kết AspNetUsers.Id (Identity quản lý ở tầng app)
    DongYSinhTrac   BIT           NOT NULL CONSTRAINT DF_SinhVien_DongY DEFAULT (0),
    NgayDongY       DATETIME2     NULL,
    CONSTRAINT UQ_SinhVien_Email UNIQUE (Email),
    -- Đã đồng ý thì phải có ngày đồng ý (toàn vẹn quyền riêng tư - CLO4)
    CONSTRAINT CK_SinhVien_DongY CHECK
        (DongYSinhTrac = 0 OR (DongYSinhTrac = 1 AND NgayDongY IS NOT NULL))
);
GO

-- 2.5 Lớp học phần
CREATE TABLE LopHocPhan (
    MaLHP       VARCHAR(15)  NOT NULL CONSTRAINT PK_LopHocPhan PRIMARY KEY,
    MaHP        VARCHAR(10)  NOT NULL,
    MaGV        VARCHAR(8)   NOT NULL,
    MaPhong     VARCHAR(10)  NULL,
    HocKy       VARCHAR(10)  NOT NULL,                 -- VD: 2026.1
    Thu         TINYINT      NOT NULL                  -- 2..8 (Thứ Hai..Chủ Nhật)
        CONSTRAINT CK_LHP_Thu CHECK (Thu BETWEEN 2 AND 8),
    TietBatDau  TINYINT      NOT NULL
        CONSTRAINT CK_LHP_Tiet CHECK (TietBatDau BETWEEN 1 AND 15),
    SoTiet      TINYINT      NOT NULL
        CONSTRAINT CK_LHP_SoTiet CHECK (SoTiet BETWEEN 1 AND 10),
    CONSTRAINT FK_LHP_HocPhan   FOREIGN KEY (MaHP)    REFERENCES HocPhan(MaHP),
    CONSTRAINT FK_LHP_GiangVien FOREIGN KEY (MaGV)    REFERENCES GiangVien(MaGV),
    CONSTRAINT FK_LHP_Phong     FOREIGN KEY (MaPhong) REFERENCES Phong(MaPhong)
);
GO

-- 2.6 Đăng ký học
CREATE TABLE DangKyHoc (
    MaLHP   VARCHAR(15) NOT NULL,
    MaSV    VARCHAR(8)  NOT NULL,
    CONSTRAINT PK_DangKyHoc PRIMARY KEY (MaLHP, MaSV),
    CONSTRAINT FK_DKH_LHP FOREIGN KEY (MaLHP) REFERENCES LopHocPhan(MaLHP) ON DELETE CASCADE,
    CONSTRAINT FK_DKH_SV  FOREIGN KEY (MaSV)  REFERENCES SinhVien(MaSV)
);
GO

-- 2.7 Buổi học
CREATE TABLE BuoiHoc (
    MaBuoi      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BuoiHoc PRIMARY KEY,
    MaLHP       VARCHAR(15) NOT NULL,
    Ngay        DATE        NOT NULL,
    GioBatDau   TIME(0)     NOT NULL,
    SoPhutTre   TINYINT     NOT NULL CONSTRAINT DF_BuoiHoc_SoPhutTre DEFAULT (15),
    TrangThai   VARCHAR(10) NOT NULL CONSTRAINT DF_BuoiHoc_TrangThai DEFAULT ('ChuaMo')
        CONSTRAINT CK_BuoiHoc_TrangThai CHECK (TrangThai IN ('ChuaMo','DangMo','DaDong')),
    CONSTRAINT FK_BuoiHoc_LHP FOREIGN KEY (MaLHP) REFERENCES LopHocPhan(MaLHP) ON DELETE CASCADE,
    -- Một lớp có thể học nhiều buổi trong ngày, nhưng không trùng giờ bắt đầu
    CONSTRAINT UQ_BuoiHoc_LHP_Ngay_Gio UNIQUE (MaLHP, Ngay, GioBatDau)
);
GO

-- 2.8 Điểm danh
CREATE TABLE DiemDanh (
    MaBuoi      INT           NOT NULL,
    MaSV        VARCHAR(8)    NOT NULL,
    ThoiGian    DATETIME2     NULL,
    TrangThai   VARCHAR(10)   NOT NULL
        CONSTRAINT CK_DiemDanh_TrangThai CHECK
            (TrangThai IN ('CoMat','Tre','Vang','CoPhep','CanXacNhan')),
    DoTuongDong DECIMAL(5,4)  NULL                     -- điểm cosine [-1,1], do AI ghi
        CONSTRAINT CK_DiemDanh_DoTuongDong CHECK (DoTuongDong BETWEEN -1 AND 1),
    Nguon VARCHAR(10) NOT NULL CONSTRAINT DF_DiemDanh_Nguon DEFAULT ('AI')
        CONSTRAINT CK_DiemDanh_Nguon CHECK (Nguon IN ('AI','ThuCong')),
    CONSTRAINT PK_DiemDanh PRIMARY KEY (MaBuoi, MaSV),
    CONSTRAINT FK_DiemDanh_Buoi FOREIGN KEY (MaBuoi) REFERENCES BuoiHoc(MaBuoi) ON DELETE CASCADE,
    CONSTRAINT FK_DiemDanh_SV   FOREIGN KEY (MaSV)   REFERENCES SinhVien(MaSV)
);
GO

-- 2.9 Embedding (vector khuôn mặt đã mã hóa AES-256)
CREATE TABLE Embedding (
    MaEmb           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Embedding PRIMARY KEY,
    MaSV            VARCHAR(8)     NOT NULL,
    Vector          VARBINARY(MAX) NOT NULL,           -- embedding đã mã hóa
    PhienBanMoHinh  VARCHAR(30)    NOT NULL,           -- VD: ArcFace-r100-v1
    DiemChatLuong   DECIMAL(5,4)   NULL
        CONSTRAINT CK_FaceEmb_ChatLuong CHECK (DiemChatLuong BETWEEN 0 AND 1),
    NgayTao         DATETIME2      NOT NULL CONSTRAINT DF_FaceEmb_NgayTao DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_FaceEmb_SV FOREIGN KEY (MaSV) REFERENCES SinhVien(MaSV) ON DELETE CASCADE
);
GO

-- 2.10 Lịch sử chỉnh sửa điểm danh
CREATE TABLE LichSuChinhSua (
    MaLS          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LichSuChinhSua PRIMARY KEY,
    MaBuoi        INT           NOT NULL,
    MaSV          VARCHAR(8)    NOT NULL,
    TrangThaiCu   VARCHAR(10)   NULL,
    TrangThaiMoi  VARCHAR(10)   NOT NULL,
    LyDo          NVARCHAR(255) NULL,
    NguoiSua      NVARCHAR(128) NULL,
    ThoiGian      DATETIME2     NOT NULL CONSTRAINT DF_LSCS_ThoiGian DEFAULT (SYSUTCDATETIME())
);
GO

-- 2.11 Cấu hình (ngưỡng nhận diện)
CREATE TABLE CauHinh (
    Khoa    VARCHAR(50)   NOT NULL CONSTRAINT PK_CauHinh PRIMARY KEY,
    GiaTri  NVARCHAR(100) NOT NULL,
    MoTa    NVARCHAR(200) NULL
);
GO

-- 2.12 Sự kiện
CREATE TABLE SuKien (
    MaSK        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SuKien PRIMARY KEY,
    TenSK       NVARCHAR(150) NOT NULL,
    ThoiGian    DATETIME2     NOT NULL,
    DiaDiem     NVARCHAR(100) NULL
);
GO

-- 2.13 Tham dự sự kiện
CREATE TABLE ThamDu (
    MaSK    INT         NOT NULL,
    MaSV    VARCHAR(8)  NOT NULL,
    CONSTRAINT PK_ThamDu PRIMARY KEY (MaSK, MaSV),
    CONSTRAINT FK_ThamDu_SK FOREIGN KEY (MaSK) REFERENCES SuKien(MaSK) ON DELETE CASCADE,
    CONSTRAINT FK_ThamDu_SV FOREIGN KEY (MaSV) REFERENCES SinhVien(MaSV)
);
GO

-- 3. Chỉ mục (index)
CREATE NONCLUSTERED INDEX IX_DiemDanh_MaSV        ON DiemDanh(MaSV) INCLUDE (TrangThai, ThoiGian);
CREATE NONCLUSTERED INDEX IX_BuoiHoc_MaLHP_Ngay   ON BuoiHoc(MaLHP, Ngay);
CREATE NONCLUSTERED INDEX IX_Embedding_MaSV   ON Embedding(MaSV);
CREATE NONCLUSTERED INDEX IX_DangKyHoc_MaSV       ON DangKyHoc(MaSV);
GO

-- 4. Trigger: đổi TrangThai điểm danh thì tự ghi LichSuChinhSua
--    (người sửa, lý do lấy từ SESSION_CONTEXT)
CREATE OR ALTER TRIGGER trg_DiemDanh_Update
ON DiemDanh
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Chỉ xử lý khi cột TrangThai thực sự thay đổi
    IF NOT UPDATE(TrangThai) RETURN;

    DECLARE @NguoiSua NVARCHAR(128) =
        COALESCE(CAST(SESSION_CONTEXT(N'NguoiSua') AS NVARCHAR(128)), SUSER_SNAME());
    DECLARE @LyDo NVARCHAR(255) =
        CAST(SESSION_CONTEXT(N'LyDoChinhSua') AS NVARCHAR(255));

    INSERT INTO LichSuChinhSua (MaBuoi, MaSV, TrangThaiCu, TrangThaiMoi, LyDo, NguoiSua, ThoiGian)
    SELECT  i.MaBuoi,
            i.MaSV,
            d.TrangThai,
            i.TrangThai,
            @LyDo,
            @NguoiSua,
            SYSUTCDATETIME()
    FROM    inserted i
            JOIN deleted d ON d.MaBuoi = i.MaBuoi AND d.MaSV = i.MaSV
    WHERE   d.TrangThai <> i.TrangThai;      -- chỉ ghi khi trạng thái đổi
END;
GO

-- 5. Thủ tục (stored procedure)

-- 5.1 Ghi nhận điểm danh do AI nhận diện 1 sinh viên
--     Kiểm tra buổi đang mở, SV thuộc lớp, chống ghi trùng; so GioBatDau + SoPhutTre để gán CoMat/Tre
CREATE OR ALTER PROCEDURE sp_GhiNhanDiemDanh
    @MaBuoi      INT,
    @MaSV        VARCHAR(8),
    @DoTuongDong DECIMAL(5,4) = NULL,
    @Nguon       VARCHAR(10)  = 'AI'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @MaLHP VARCHAR(15), @Ngay DATE, @GioBatDau TIME(0),
                @SoPhutTre TINYINT, @TrangThaiBuoi VARCHAR(10);

        -- Khóa dòng buổi học trong giao dịch để tránh tranh chấp
        SELECT  @MaLHP = MaLHP, @Ngay = Ngay, @GioBatDau = GioBatDau,
                @SoPhutTre = SoPhutTre, @TrangThaiBuoi = TrangThai
        FROM    BuoiHoc WITH (UPDLOCK, ROWLOCK)
        WHERE   MaBuoi = @MaBuoi;

        IF @MaLHP IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50001, N'Buổi học không tồn tại.', 1;
        END

        IF @TrangThaiBuoi <> 'DangMo'
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50002, N'Buổi học chưa mở hoặc đã đóng, không thể điểm danh.', 1;
        END

        -- Sinh viên phải thuộc lớp học phần của buổi này
        IF NOT EXISTS (SELECT 1 FROM DangKyHoc WHERE MaLHP = @MaLHP AND MaSV = @MaSV)
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50003, N'Sinh viên không thuộc lớp học phần này.', 1;
        END

        -- Chống ghi trùng: nếu đã có bản ghi hợp lệ thì bỏ qua
        IF EXISTS (SELECT 1 FROM DiemDanh
                   WHERE MaBuoi = @MaBuoi AND MaSV = @MaSV
                     AND TrangThai IN ('CoMat','Tre','CoPhep'))
        BEGIN
            COMMIT TRANSACTION;   -- coi như idempotent, không lỗi
            RETURN 0;
        END

        -- Xác định CoMat hay Tre theo mốc GioBatDau + SoPhutTre
        DECLARE @ThoiGian  DATETIME2 = SYSDATETIME();
        DECLARE @MocChuan  DATETIME2 = CAST(@Ngay AS DATETIME2);
        SET @MocChuan = DATEADD(SECOND, DATEDIFF(SECOND, 0, @GioBatDau), @MocChuan);
        DECLARE @HanTre    DATETIME2 = DATEADD(MINUTE, @SoPhutTre, @MocChuan);
        DECLARE @TrangThai VARCHAR(10) = CASE WHEN @ThoiGian <= @HanTre THEN 'CoMat' ELSE 'Tre' END;

        -- MERGE: nếu đang là Vang/CanXacNhan thì cập nhật, ngược lại chèn mới
        MERGE DiemDanh AS t
        USING (SELECT @MaBuoi AS MaBuoi, @MaSV AS MaSV) AS s
            ON (t.MaBuoi = s.MaBuoi AND t.MaSV = s.MaSV)
        WHEN MATCHED THEN
            UPDATE SET ThoiGian = @ThoiGian, TrangThai = @TrangThai,
                       DoTuongDong = @DoTuongDong, Nguon = @Nguon
        WHEN NOT MATCHED THEN
            INSERT (MaBuoi, MaSV, ThoiGian, TrangThai, DoTuongDong, Nguon)
            VALUES (@MaBuoi, @MaSV, @ThoiGian, @TrangThai, @DoTuongDong, @Nguon);

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 5.2 Kết thúc buổi học: đóng buổi, gán Vang cho SV chưa có bản ghi
CREATE OR ALTER PROCEDURE sp_KetThucBuoiHoc
    @MaBuoi INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @MaLHP VARCHAR(15);
        SELECT @MaLHP = MaLHP FROM BuoiHoc WITH (UPDLOCK) WHERE MaBuoi = @MaBuoi;

        IF @MaLHP IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50001, N'Buổi học không tồn tại.', 1;
        END

        -- Gán Vang cho sinh viên thuộc lớp nhưng chưa có bản ghi điểm danh
        INSERT INTO DiemDanh (MaBuoi, MaSV, ThoiGian, TrangThai, DoTuongDong, Nguon)
        SELECT  @MaBuoi, dk.MaSV, NULL, 'Vang', NULL, 'AI'
        FROM    DangKyHoc dk
        WHERE   dk.MaLHP = @MaLHP
          AND   NOT EXISTS (SELECT 1 FROM DiemDanh dd
                            WHERE dd.MaBuoi = @MaBuoi AND dd.MaSV = dk.MaSV);

        UPDATE BuoiHoc SET TrangThai = 'DaDong' WHERE MaBuoi = @MaBuoi;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 5.3 Danh sách điểm danh của 1 buổi (gồm cả SV chưa có bản ghi)
CREATE OR ALTER PROCEDURE sp_LayDanhSachDiemDanh
    @MaBuoi INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @MaLHP VARCHAR(15);
    SELECT @MaLHP = MaLHP FROM BuoiHoc WHERE MaBuoi = @MaBuoi;

    SELECT  sv.MaSV,
            sv.HoTen,
            sv.MaLop,
            ISNULL(CAST(dd.TrangThai AS NVARCHAR(20)), N'(chưa điểm danh)') AS TrangThai,
            dd.ThoiGian,
            dd.DoTuongDong,
            dd.Nguon
    FROM    DangKyHoc dk
            JOIN SinhVien sv ON sv.MaSV = dk.MaSV
            LEFT JOIN DiemDanh dd ON dd.MaBuoi = @MaBuoi AND dd.MaSV = dk.MaSV
    WHERE   dk.MaLHP = @MaLHP
    ORDER BY sv.HoTen;
END;
GO

-- 5.4 Thống kê chuyên cần theo lớp học phần
CREATE OR ALTER PROCEDURE sp_ThongKeChuyenCan
    @MaLHP VARCHAR(15)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @TongBuoi INT =
        (SELECT COUNT(*) FROM BuoiHoc WHERE MaLHP = @MaLHP AND TrangThai = 'DaDong');

    SELECT  sv.MaSV,
            sv.HoTen,
            @TongBuoi AS TongBuoiDaHoc,
            SUM(CASE WHEN dd.TrangThai = 'CoMat'  THEN 1 ELSE 0 END) AS SoBuoiCoMat,
            SUM(CASE WHEN dd.TrangThai = 'Tre'    THEN 1 ELSE 0 END) AS SoBuoiTre,
            SUM(CASE WHEN dd.TrangThai = 'Vang'   THEN 1 ELSE 0 END) AS SoBuoiVang,
            SUM(CASE WHEN dd.TrangThai = 'CoPhep' THEN 1 ELSE 0 END) AS SoBuoiCoPhep,
            CAST(100.0 *
                 SUM(CASE WHEN dd.TrangThai IN ('CoMat','Tre') THEN 1 ELSE 0 END)
                 / NULLIF(@TongBuoi,0) AS DECIMAL(5,2)) AS TyLeChuyenCan
    FROM    DangKyHoc dk
            JOIN SinhVien sv ON sv.MaSV = dk.MaSV
            LEFT JOIN BuoiHoc bh  ON bh.MaLHP = @MaLHP AND bh.TrangThai = 'DaDong'
            LEFT JOIN DiemDanh dd ON dd.MaBuoi = bh.MaBuoi AND dd.MaSV = dk.MaSV
    WHERE   dk.MaLHP = @MaLHP
    GROUP BY sv.MaSV, sv.HoTen
    ORDER BY TyLeChuyenCan ASC, sv.HoTen;   -- SV chuyên cần kém lên đầu (cảnh báo sớm)
END;
GO

-- 5.5 Mở buổi học (ChuaMo -> DangMo)
CREATE OR ALTER PROCEDURE sp_MoBuoiHoc
    @MaBuoi INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @TrangThai VARCHAR(10);
    SELECT @TrangThai = TrangThai FROM BuoiHoc WHERE MaBuoi = @MaBuoi;

    IF @TrangThai IS NULL
        THROW 50001, N'Buổi học không tồn tại.', 1;
    IF @TrangThai <> 'ChuaMo'
        THROW 50004, N'Chỉ mở được buổi học đang ở trạng thái Chưa mở.', 1;

    UPDATE BuoiHoc SET TrangThai = 'DangMo' WHERE MaBuoi = @MaBuoi;
END;
GO

-- 5.6 Sửa điểm danh bằng tay (có lý do)
--     Đã có bản ghi: UPDATE, trigger tự ghi lịch sử. Chưa có: INSERT và tự ghi lịch sử.
CREATE OR ALTER PROCEDURE sp_SuaDiemDanh
    @MaBuoi    INT,
    @MaSV      VARCHAR(8),
    @TrangThai VARCHAR(10),
    @NguoiSua  NVARCHAR(128),
    @LyDo      NVARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;   -- có lỗi thì tự hủy cả giao dịch

    IF @TrangThai NOT IN ('CoMat', 'Tre', 'Vang', 'CoPhep')
        THROW 50010, N'Trạng thái không hợp lệ khi sửa tay.', 1;
    IF LTRIM(RTRIM(ISNULL(@LyDo, N''))) = N''
        THROW 50011, N'Phải nhập lý do chỉnh sửa.', 1;

    DECLARE @MaLHP VARCHAR(15), @TrangThaiBuoi VARCHAR(10);
    SELECT @MaLHP = MaLHP, @TrangThaiBuoi = TrangThai FROM BuoiHoc WHERE MaBuoi = @MaBuoi;

    IF @MaLHP IS NULL
        THROW 50001, N'Buổi học không tồn tại.', 1;
    IF @TrangThaiBuoi = 'ChuaMo'
        THROW 50012, N'Buổi học chưa mở, chưa thể điểm danh.', 1;
    IF NOT EXISTS (SELECT 1 FROM DangKyHoc WHERE MaLHP = @MaLHP AND MaSV = @MaSV)
        THROW 50003, N'Sinh viên không thuộc lớp học phần này.', 1;

    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM DiemDanh WHERE MaBuoi = @MaBuoi AND MaSV = @MaSV)
    BEGIN
        EXEC sp_set_session_context @key = N'NguoiSua',     @value = @NguoiSua;
        EXEC sp_set_session_context @key = N'LyDoChinhSua', @value = @LyDo;

        UPDATE DiemDanh
        SET    TrangThai = @TrangThai, Nguon = 'ThuCong'
        WHERE  MaBuoi = @MaBuoi AND MaSV = @MaSV;

        EXEC sp_set_session_context @key = N'NguoiSua',     @value = NULL;
        EXEC sp_set_session_context @key = N'LyDoChinhSua', @value = NULL;
    END
    ELSE
    BEGIN
        INSERT INTO DiemDanh (MaBuoi, MaSV, ThoiGian, TrangThai, DoTuongDong, Nguon)
        VALUES (@MaBuoi, @MaSV, SYSDATETIME(), @TrangThai, NULL, 'ThuCong');

        INSERT INTO LichSuChinhSua (MaBuoi, MaSV, TrangThaiCu, TrangThaiMoi, LyDo, NguoiSua)
        VALUES (@MaBuoi, @MaSV, NULL, @TrangThai, @LyDo, @NguoiSua);
    END

    COMMIT TRANSACTION;
END;
GO

-- 5.7 Xử lý kết quả nhận diện (ngưỡng kép + bỏ phiếu k/n khung, ngưỡng đọc từ CauHinh)
--     Trả 1 dòng, cột Value: BoQua | GhiNhanTuDong | CanXacNhan
CREATE OR ALTER PROCEDURE sp_XuLyKetQuaNhanDien
    @MaBuoi      INT,
    @MaSV        VARCHAR(8),
    @Top1        DECIMAL(5,4),   -- điểm cosine cao nhất
    @Top2        DECIMAL(5,4),   -- điểm cao thứ hai (của SV khác)
    @SoKhungKhop INT             -- số khung hình nhận ra SV này
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @TThap  DECIMAL(5,4) = (SELECT TRY_CAST(GiaTri AS DECIMAL(5,4)) FROM CauHinh WHERE Khoa = 'T_thap');
    DECLARE @TCao   DECIMAL(5,4) = (SELECT TRY_CAST(GiaTri AS DECIMAL(5,4)) FROM CauHinh WHERE Khoa = 'T_cao');
    DECLARE @Delta  DECIMAL(5,4) = (SELECT TRY_CAST(GiaTri AS DECIMAL(5,4)) FROM CauHinh WHERE Khoa = 'delta');
    DECLARE @KKhung INT          = (SELECT TRY_CAST(GiaTri AS INT)          FROM CauHinh WHERE Khoa = 'k_khung');

    IF @TThap IS NULL OR @TCao IS NULL OR @Delta IS NULL OR @KKhung IS NULL
        THROW 50020, N'Bảng CauHinh thiếu hoặc sai ngưỡng T_thap, T_cao, delta, k_khung.', 1;

    -- a) Điểm quá thấp: không xác định được, bỏ qua
    IF @Top1 < @TThap
    BEGIN
        SELECT 'BoQua' AS Value;
        RETURN;
    END

    -- b) Đủ chắc chắn: ghi Có mặt/Trễ bằng thủ tục có sẵn
    IF @Top1 >= @TCao AND @Top1 - @Top2 >= @Delta AND @SoKhungKhop >= @KKhung
    BEGIN
        EXEC sp_GhiNhanDiemDanh @MaBuoi = @MaBuoi, @MaSV = @MaSV, @DoTuongDong = @Top1, @Nguon = 'AI';
        SELECT 'GhiNhanTuDong' AS Value;
        RETURN;
    END

    -- c) Vùng chưa chắc chắn: ghi CanXacNhan để giảng viên duyệt
    DECLARE @MaLHP VARCHAR(15), @TrangThaiBuoi VARCHAR(10);
    SELECT @MaLHP = MaLHP, @TrangThaiBuoi = TrangThai FROM BuoiHoc WHERE MaBuoi = @MaBuoi;

    IF @MaLHP IS NULL
        THROW 50001, N'Buổi học không tồn tại.', 1;
    IF @TrangThaiBuoi <> 'DangMo'
        THROW 50002, N'Buổi học chưa mở hoặc đã đóng, không thể điểm danh.', 1;
    IF NOT EXISTS (SELECT 1 FROM DangKyHoc WHERE MaLHP = @MaLHP AND MaSV = @MaSV)
        THROW 50003, N'Sinh viên không thuộc lớp học phần này.', 1;

    -- Đã có bản ghi (Có mặt, Trễ, Cần xác nhận...) thì không ghi đè
    IF NOT EXISTS (SELECT 1 FROM DiemDanh WHERE MaBuoi = @MaBuoi AND MaSV = @MaSV)
        INSERT INTO DiemDanh (MaBuoi, MaSV, ThoiGian, TrangThai, DoTuongDong, Nguon)
        VALUES (@MaBuoi, @MaSV, SYSDATETIME(), 'CanXacNhan', @Top1, 'AI');

    SELECT 'CanXacNhan' AS Value;
END;
GO

-- 6. Thủ tục danh mục: <Bảng>_DS (danh sách), _CT (chi tiết), _Them, _Sua, _Xoa
--    Lỗi nghiệp vụ báo bằng THROW, câu báo lỗi hiện thẳng lên trang web.

-- 6.1 Học phần
CREATE OR ALTER PROCEDURE HocPhan_DS
    @TuKhoa NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM HocPhan
    WHERE @TuKhoa IS NULL OR MaHP LIKE '%' + @TuKhoa + '%' OR TenHP LIKE N'%' + @TuKhoa + N'%'
    ORDER BY MaHP;
END;
GO

CREATE OR ALTER PROCEDURE HocPhan_CT
    @MaHP VARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM HocPhan WHERE MaHP = @MaHP;
END;
GO

CREATE OR ALTER PROCEDURE HocPhan_Them
    @MaHP VARCHAR(10), @TenHP NVARCHAR(150), @SoTinChi TINYINT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM HocPhan WHERE MaHP = @MaHP)
        THROW 50030, N'Mã học phần đã tồn tại.', 1;
    INSERT INTO HocPhan (MaHP, TenHP, SoTinChi) VALUES (@MaHP, @TenHP, @SoTinChi);
END;
GO

CREATE OR ALTER PROCEDURE HocPhan_Sua
    @MaHP VARCHAR(10), @TenHP NVARCHAR(150), @SoTinChi TINYINT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM HocPhan WHERE MaHP = @MaHP)
        THROW 50031, N'Không tìm thấy học phần.', 1;
    UPDATE HocPhan SET TenHP = @TenHP, SoTinChi = @SoTinChi WHERE MaHP = @MaHP;
END;
GO

CREATE OR ALTER PROCEDURE HocPhan_Xoa
    @MaHP VARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM LopHocPhan WHERE MaHP = @MaHP)
        THROW 50032, N'Không thể xóa: học phần đang có lớp học phần sử dụng.', 1;
    DELETE FROM HocPhan WHERE MaHP = @MaHP;
END;
GO

-- 6.2 Phòng
CREATE OR ALTER PROCEDURE Phong_DS
    @TuKhoa NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM Phong
    WHERE @TuKhoa IS NULL OR MaPhong LIKE '%' + @TuKhoa + '%' OR TenPhong LIKE N'%' + @TuKhoa + N'%'
    ORDER BY MaPhong;
END;
GO

CREATE OR ALTER PROCEDURE Phong_CT
    @MaPhong VARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM Phong WHERE MaPhong = @MaPhong;
END;
GO

CREATE OR ALTER PROCEDURE Phong_Them
    @MaPhong VARCHAR(10), @TenPhong NVARCHAR(50), @SucChua INT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM Phong WHERE MaPhong = @MaPhong)
        THROW 50033, N'Mã phòng đã tồn tại.', 1;
    INSERT INTO Phong (MaPhong, TenPhong, SucChua) VALUES (@MaPhong, @TenPhong, @SucChua);
END;
GO

CREATE OR ALTER PROCEDURE Phong_Sua
    @MaPhong VARCHAR(10), @TenPhong NVARCHAR(50), @SucChua INT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM Phong WHERE MaPhong = @MaPhong)
        THROW 50034, N'Không tìm thấy phòng.', 1;
    UPDATE Phong SET TenPhong = @TenPhong, SucChua = @SucChua WHERE MaPhong = @MaPhong;
END;
GO

CREATE OR ALTER PROCEDURE Phong_Xoa
    @MaPhong VARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM LopHocPhan WHERE MaPhong = @MaPhong)
        THROW 50035, N'Không thể xóa: phòng đang được xếp cho lớp học phần.', 1;
    DELETE FROM Phong WHERE MaPhong = @MaPhong;
END;
GO

-- 6.3 Giảng viên
CREATE OR ALTER PROCEDURE GiangVien_DS
    @TuKhoa NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM GiangVien
    WHERE @TuKhoa IS NULL OR MaGV LIKE '%' + @TuKhoa + '%' OR HoTen LIKE N'%' + @TuKhoa + N'%'
       OR Email LIKE '%' + @TuKhoa + '%'
    ORDER BY MaGV;
END;
GO

CREATE OR ALTER PROCEDURE GiangVien_CT
    @MaGV VARCHAR(8)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM GiangVien WHERE MaGV = @MaGV;
END;
GO

-- Giảng viên gắn với tài khoản đăng nhập (AspNetUsers.Id)
CREATE OR ALTER PROCEDURE GiangVien_TheoTaiKhoan
    @UserId NVARCHAR(450)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM GiangVien WHERE UserId = @UserId;
END;
GO

CREATE OR ALTER PROCEDURE GiangVien_Them
    @MaGV VARCHAR(8), @HoTen NVARCHAR(100), @Email VARCHAR(100), @MaKhoa VARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM GiangVien WHERE MaGV = @MaGV)
        THROW 50036, N'Mã giảng viên đã tồn tại.', 1;
    IF @Email IS NOT NULL AND EXISTS (SELECT 1 FROM GiangVien WHERE Email = @Email)
        THROW 50037, N'Email đã được dùng cho giảng viên khác.', 1;
    INSERT INTO GiangVien (MaGV, HoTen, Email, MaKhoa) VALUES (@MaGV, @HoTen, @Email, @MaKhoa);
END;
GO

CREATE OR ALTER PROCEDURE GiangVien_Sua
    @MaGV VARCHAR(8), @HoTen NVARCHAR(100), @Email VARCHAR(100), @MaKhoa VARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM GiangVien WHERE MaGV = @MaGV)
        THROW 50038, N'Không tìm thấy giảng viên.', 1;
    IF @Email IS NOT NULL AND EXISTS (SELECT 1 FROM GiangVien WHERE Email = @Email AND MaGV <> @MaGV)
        THROW 50037, N'Email đã được dùng cho giảng viên khác.', 1;
    UPDATE GiangVien SET HoTen = @HoTen, Email = @Email, MaKhoa = @MaKhoa WHERE MaGV = @MaGV;
END;
GO

CREATE OR ALTER PROCEDURE GiangVien_Xoa
    @MaGV VARCHAR(8)
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM LopHocPhan WHERE MaGV = @MaGV)
        THROW 50039, N'Không thể xóa: giảng viên đang phụ trách lớp học phần.', 1;
    DELETE FROM GiangVien WHERE MaGV = @MaGV;
END;
GO

CREATE OR ALTER PROCEDURE GiangVien_GanTaiKhoan
    @MaGV VARCHAR(8), @UserId NVARCHAR(450)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE GiangVien SET UserId = @UserId WHERE MaGV = @MaGV;
END;
GO

-- 6.4 Sinh viên
CREATE OR ALTER PROCEDURE SinhVien_DS
    @TuKhoa NVARCHAR(100) = NULL,
    @MaLop  VARCHAR(20)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM SinhVien
    WHERE (@TuKhoa IS NULL OR MaSV LIKE '%' + @TuKhoa + '%' OR HoTen LIKE N'%' + @TuKhoa + N'%'
           OR Email LIKE '%' + @TuKhoa + '%')
      AND (@MaLop IS NULL OR MaLop = @MaLop)
    ORDER BY MaSV;
END;
GO

CREATE OR ALTER PROCEDURE SinhVien_CT
    @MaSV VARCHAR(8)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM SinhVien WHERE MaSV = @MaSV;
END;
GO

CREATE OR ALTER PROCEDURE SinhVien_Them
    @MaSV VARCHAR(8), @HoTen NVARCHAR(100), @NgaySinh DATE, @Email VARCHAR(100),
    @MaLop VARCHAR(20), @DongYSinhTrac BIT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM SinhVien WHERE MaSV = @MaSV)
        THROW 50040, N'Mã sinh viên đã tồn tại.', 1;
    IF EXISTS (SELECT 1 FROM SinhVien WHERE Email = @Email)
        THROW 50041, N'Email đã được dùng cho sinh viên khác.', 1;
    -- Đồng ý dùng dữ liệu khuôn mặt thì ghi ngày đồng ý
    INSERT INTO SinhVien (MaSV, HoTen, NgaySinh, Email, MaLop, DongYSinhTrac, NgayDongY)
    VALUES (@MaSV, @HoTen, @NgaySinh, @Email, @MaLop, @DongYSinhTrac,
            CASE WHEN @DongYSinhTrac = 1 THEN SYSDATETIME() ELSE NULL END);
END;
GO

CREATE OR ALTER PROCEDURE SinhVien_Sua
    @MaSV VARCHAR(8), @HoTen NVARCHAR(100), @NgaySinh DATE, @Email VARCHAR(100),
    @MaLop VARCHAR(20), @DongYSinhTrac BIT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM SinhVien WHERE MaSV = @MaSV)
        THROW 50042, N'Không tìm thấy sinh viên.', 1;
    IF EXISTS (SELECT 1 FROM SinhVien WHERE Email = @Email AND MaSV <> @MaSV)
        THROW 50041, N'Email đã được dùng cho sinh viên khác.', 1;
    -- Mới đồng ý: ghi ngày hôm nay; vẫn đồng ý: giữ ngày cũ; bỏ đồng ý: xóa ngày
    UPDATE SinhVien
    SET HoTen = @HoTen, NgaySinh = @NgaySinh, Email = @Email, MaLop = @MaLop,
        NgayDongY = CASE WHEN @DongYSinhTrac = 0 THEN NULL
                         WHEN DongYSinhTrac = 1 THEN NgayDongY
                         ELSE SYSDATETIME() END,
        DongYSinhTrac = @DongYSinhTrac
    WHERE MaSV = @MaSV;

    -- Rút lại đồng ý thì xóa luôn dữ liệu khuôn mặt đã lưu
    IF @DongYSinhTrac = 0
        DELETE FROM Embedding WHERE MaSV = @MaSV;
END;
GO

CREATE OR ALTER PROCEDURE SinhVien_Xoa
    @MaSV VARCHAR(8)
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM DangKyHoc WHERE MaSV = @MaSV)
       OR EXISTS (SELECT 1 FROM DiemDanh WHERE MaSV = @MaSV)
       OR EXISTS (SELECT 1 FROM ThamDu WHERE MaSV = @MaSV)
        THROW 50043, N'Không thể xóa: sinh viên còn đăng ký học, điểm danh hoặc tham dự sự kiện. Hủy ghi danh trước.', 1;
    DELETE FROM SinhVien WHERE MaSV = @MaSV;   -- Embedding tự xóa theo (ON DELETE CASCADE)
END;
GO

-- 6.5 Lớp học phần
CREATE OR ALTER PROCEDURE LopHocPhan_DS
    @TuKhoa NVARCHAR(100) = NULL,
    @HocKy  VARCHAR(10)   = NULL,
    @MaGV   VARCHAR(8)    = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT l.* FROM LopHocPhan l
    JOIN HocPhan h   ON h.MaHP = l.MaHP
    JOIN GiangVien g ON g.MaGV = l.MaGV
    WHERE (@TuKhoa IS NULL OR l.MaLHP LIKE '%' + @TuKhoa + '%'
           OR h.TenHP LIKE N'%' + @TuKhoa + N'%' OR g.HoTen LIKE N'%' + @TuKhoa + N'%')
      AND (@HocKy IS NULL OR l.HocKy = @HocKy)
      AND (@MaGV IS NULL OR l.MaGV = @MaGV)
    ORDER BY l.HocKy DESC, l.MaLHP;
END;
GO

CREATE OR ALTER PROCEDURE LopHocPhan_CT
    @MaLHP VARCHAR(15)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM LopHocPhan WHERE MaLHP = @MaLHP;
END;
GO

CREATE OR ALTER PROCEDURE LopHocPhan_Them
    @MaLHP VARCHAR(15), @MaHP VARCHAR(10), @MaGV VARCHAR(8), @MaPhong VARCHAR(10),
    @HocKy VARCHAR(10), @Thu TINYINT, @TietBatDau TINYINT, @SoTiet TINYINT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM LopHocPhan WHERE MaLHP = @MaLHP)
        THROW 50044, N'Mã lớp học phần đã tồn tại.', 1;
    IF @TietBatDau + @SoTiet - 1 > 15
        THROW 50045, N'Tiết kết thúc vượt quá tiết 15.', 1;
    INSERT INTO LopHocPhan (MaLHP, MaHP, MaGV, MaPhong, HocKy, Thu, TietBatDau, SoTiet)
    VALUES (@MaLHP, @MaHP, @MaGV, @MaPhong, @HocKy, @Thu, @TietBatDau, @SoTiet);
END;
GO

CREATE OR ALTER PROCEDURE LopHocPhan_Sua
    @MaLHP VARCHAR(15), @MaHP VARCHAR(10), @MaGV VARCHAR(8), @MaPhong VARCHAR(10),
    @HocKy VARCHAR(10), @Thu TINYINT, @TietBatDau TINYINT, @SoTiet TINYINT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM LopHocPhan WHERE MaLHP = @MaLHP)
        THROW 50046, N'Không tìm thấy lớp học phần.', 1;
    IF @TietBatDau + @SoTiet - 1 > 15
        THROW 50045, N'Tiết kết thúc vượt quá tiết 15.', 1;
    UPDATE LopHocPhan
    SET MaHP = @MaHP, MaGV = @MaGV, MaPhong = @MaPhong, HocKy = @HocKy,
        Thu = @Thu, TietBatDau = @TietBatDau, SoTiet = @SoTiet
    WHERE MaLHP = @MaLHP;
END;
GO

CREATE OR ALTER PROCEDURE LopHocPhan_Xoa
    @MaLHP VARCHAR(15)
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM BuoiHoc WHERE MaLHP = @MaLHP)
        THROW 50047, N'Không thể xóa: lớp đã có buổi học (xóa sẽ mất dữ liệu điểm danh).', 1;
    DELETE FROM LopHocPhan WHERE MaLHP = @MaLHP;   -- DangKyHoc tự xóa theo (ON DELETE CASCADE)
END;
GO

-- 6.6 Đăng ký học (ghi danh sinh viên vào lớp)
-- Danh sách sinh viên của một lớp
CREATE OR ALTER PROCEDURE DangKyHoc_DS
    @MaLHP VARCHAR(15)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT sv.* FROM SinhVien sv
    JOIN DangKyHoc dk ON dk.MaSV = sv.MaSV
    WHERE dk.MaLHP = @MaLHP
    ORDER BY sv.MaSV;
END;
GO

CREATE OR ALTER PROCEDURE DangKyHoc_Them
    @MaLHP VARCHAR(15), @MaSV VARCHAR(8)
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM SinhVien WHERE MaSV = @MaSV)
        THROW 50048, N'Sinh viên không tồn tại.', 1;
    IF EXISTS (SELECT 1 FROM DangKyHoc WHERE MaLHP = @MaLHP AND MaSV = @MaSV)
        THROW 50049, N'Sinh viên đã có trong lớp.', 1;
    INSERT INTO DangKyHoc (MaLHP, MaSV) VALUES (@MaLHP, @MaSV);
END;
GO

CREATE OR ALTER PROCEDURE DangKyHoc_Xoa
    @MaLHP VARCHAR(15), @MaSV VARCHAR(8)
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM DiemDanh dd JOIN BuoiHoc bh ON bh.MaBuoi = dd.MaBuoi
               WHERE bh.MaLHP = @MaLHP AND dd.MaSV = @MaSV)
        THROW 50050, N'Không thể hủy ghi danh: sinh viên đã có dữ liệu điểm danh trong lớp này.', 1;
    DELETE FROM DangKyHoc WHERE MaLHP = @MaLHP AND MaSV = @MaSV;
END;
GO

-- 6.7 Buổi học
-- Các buổi của một lớp, kèm số sinh viên theo từng trạng thái điểm danh
CREATE OR ALTER PROCEDURE BuoiHoc_DS
    @MaLHP VARCHAR(15)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT b.MaBuoi, b.MaLHP, b.Ngay, b.GioBatDau, b.SoPhutTre, b.TrangThai,
           SUM(CASE WHEN d.TrangThai = 'CoMat'      THEN 1 ELSE 0 END) AS CoMat,
           SUM(CASE WHEN d.TrangThai = 'Tre'        THEN 1 ELSE 0 END) AS Tre,
           SUM(CASE WHEN d.TrangThai = 'Vang'       THEN 1 ELSE 0 END) AS Vang,
           SUM(CASE WHEN d.TrangThai = 'CoPhep'     THEN 1 ELSE 0 END) AS CoPhep,
           SUM(CASE WHEN d.TrangThai = 'CanXacNhan' THEN 1 ELSE 0 END) AS CanXacNhan
    FROM BuoiHoc b
    LEFT JOIN DiemDanh d ON d.MaBuoi = b.MaBuoi
    WHERE b.MaLHP = @MaLHP
    GROUP BY b.MaBuoi, b.MaLHP, b.Ngay, b.GioBatDau, b.SoPhutTre, b.TrangThai
    ORDER BY b.Ngay DESC, b.GioBatDau DESC;
END;
GO

CREATE OR ALTER PROCEDURE BuoiHoc_CT
    @MaBuoi INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM BuoiHoc WHERE MaBuoi = @MaBuoi;
END;
GO

CREATE OR ALTER PROCEDURE BuoiHoc_Them
    @MaLHP VARCHAR(15), @Ngay DATE, @GioBatDau TIME(0), @SoPhutTre TINYINT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM BuoiHoc WHERE MaLHP = @MaLHP AND Ngay = @Ngay AND GioBatDau = @GioBatDau)
        THROW 50051, N'Lớp đã có buổi học vào ngày và giờ này.', 1;
    INSERT INTO BuoiHoc (MaLHP, Ngay, GioBatDau, SoPhutTre) VALUES (@MaLHP, @Ngay, @GioBatDau, @SoPhutTre);
END;
GO

CREATE OR ALTER PROCEDURE BuoiHoc_Xoa
    @MaBuoi INT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM BuoiHoc WHERE MaBuoi = @MaBuoi AND TrangThai = 'ChuaMo')
       OR EXISTS (SELECT 1 FROM DiemDanh WHERE MaBuoi = @MaBuoi)
        THROW 50052, N'Chỉ xóa được buổi học chưa mở và chưa có dữ liệu điểm danh.', 1;
    DELETE FROM BuoiHoc WHERE MaBuoi = @MaBuoi;
END;
GO

-- 6.8 Lịch sử chỉnh sửa điểm danh của một buổi (mới nhất trước)
CREATE OR ALTER PROCEDURE LichSuChinhSua_DS
    @MaBuoi INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ls.MaLS, ls.MaSV, sv.HoTen, ls.TrangThaiCu, ls.TrangThaiMoi, ls.LyDo, ls.NguoiSua,
           ls.ThoiGian AS ThoiGianUtc
    FROM LichSuChinhSua ls
    JOIN SinhVien sv ON sv.MaSV = ls.MaSV
    WHERE ls.MaBuoi = @MaBuoi
    ORDER BY ls.ThoiGian DESC, ls.MaLS DESC;
END;
GO

-- 6.9 Cấu hình ngưỡng
CREATE OR ALTER PROCEDURE CauHinh_DS
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM CauHinh ORDER BY Khoa;
END;
GO

-- 6.10 Vector khuôn mặt (Embedding)
--      Cột Vector lưu vector ArcFace 512 chiều ĐÃ mã hóa AES-256 ở phía web;
--      SQL Server chỉ giữ chuỗi byte, không có khóa nên không đọc được.
CREATE OR ALTER PROCEDURE Embedding_DS
    @MaSV VARCHAR(8)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM Embedding WHERE MaSV = @MaSV ORDER BY NgayTao, MaEmb;
END;
GO

-- Vector mẫu của các sinh viên trong một lớp (để so khớp khi điểm danh),
-- chỉ lấy SV đã đồng ý và vector của phiên bản mô hình đang dùng
CREATE OR ALTER PROCEDURE Embedding_TheoLop
    @MaLHP VARCHAR(15)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @PhienBan VARCHAR(30) = (SELECT GiaTri FROM CauHinh WHERE Khoa = 'phien_ban_mo_hinh');
    SELECT e.* FROM Embedding e
    JOIN DangKyHoc dk ON dk.MaSV = e.MaSV
    JOIN SinhVien sv  ON sv.MaSV = e.MaSV
    WHERE dk.MaLHP = @MaLHP AND sv.DongYSinhTrac = 1 AND e.PhienBanMoHinh = @PhienBan
    ORDER BY e.MaSV, e.MaEmb;
END;
GO

CREATE OR ALTER PROCEDURE Embedding_Them
    @MaSV VARCHAR(8), @Vector VARBINARY(MAX), @DiemChatLuong DECIMAL(5,4)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @PhienBan VARCHAR(30) = (SELECT GiaTri FROM CauHinh WHERE Khoa = 'phien_ban_mo_hinh');
    DECLARE @SoToiDa INT = (SELECT CAST(GiaTri AS INT) FROM CauHinh WHERE Khoa = 'so_vector_mau');

    IF NOT EXISTS (SELECT 1 FROM SinhVien WHERE MaSV = @MaSV)
        THROW 50053, N'Sinh viên không tồn tại.', 1;
    IF NOT EXISTS (SELECT 1 FROM SinhVien WHERE MaSV = @MaSV AND DongYSinhTrac = 1)
        THROW 50054, N'Sinh viên chưa đồng ý cho dùng dữ liệu khuôn mặt.', 1;
    IF @PhienBan IS NULL OR @SoToiDa IS NULL
        THROW 50055, N'Bảng CauHinh thiếu phien_ban_mo_hinh hoặc so_vector_mau.', 1;
    IF (SELECT COUNT(*) FROM Embedding WHERE MaSV = @MaSV AND PhienBanMoHinh = @PhienBan) >= @SoToiDa
        THROW 50056, N'Sinh viên đã đủ số ảnh mẫu. Xóa dữ liệu khuôn mặt cũ trước nếu muốn đăng ký lại.', 1;

    INSERT INTO Embedding (MaSV, Vector, PhienBanMoHinh, DiemChatLuong)
    VALUES (@MaSV, @Vector, @PhienBan, @DiemChatLuong);
END;
GO

-- Xóa toàn bộ dữ liệu khuôn mặt của một sinh viên (quyền yêu cầu xóa của SV)
CREATE OR ALTER PROCEDURE Embedding_Xoa
    @MaSV VARCHAR(8)
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM Embedding WHERE MaSV = @MaSV;
END;
GO

-- Số ảnh mẫu tối đa mỗi sinh viên
IF NOT EXISTS (SELECT 1 FROM CauHinh WHERE Khoa = 'so_vector_mau')
    INSERT INTO CauHinh (Khoa, GiaTri, MoTa) VALUES ('so_vector_mau', '5', N'Số vector mẫu (ảnh đăng ký) mỗi sinh viên');
GO

PRINT N'Đã tạo xong CSDL DiemDanhKhuonMat.';
GO
