-------------------------------------------------------------------------------
-- 1) TẠO DATABASE
-------------------------------------------------------------------------------
IF DB_ID(N'DiemDanhKhuonMat') IS NULL
    CREATE DATABASE DiemDanhKhuonMat;
GO
USE DiemDanhKhuonMat;
GO

-------------------------------------------------------------------------------
-- 2) TẠO BẢNG
-------------------------------------------------------------------------------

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
    MaGV        VARCHAR(10)   NOT NULL CONSTRAINT PK_GiangVien PRIMARY KEY,
    HoTen       NVARCHAR(100) NOT NULL,
    Email       VARCHAR(100)  NULL,
    MaKhoa      VARCHAR(10)   NULL,
    UserId      NVARCHAR(450) NULL,          -- liên kết AspNetUsers.Id (Identity quản lý ở tầng app)
    CONSTRAINT UQ_GiangVien_Email UNIQUE (Email)
);
GO

-- 2.4 Sinh viên
CREATE TABLE SinhVien (
    MaSV            VARCHAR(10)   NOT NULL CONSTRAINT PK_SinhVien PRIMARY KEY,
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
    MaGV        VARCHAR(10)  NOT NULL,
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
    MaSV    VARCHAR(10) NOT NULL,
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
    -- Mỗi lớp học phần chỉ có 1 buổi trong 1 ngày
    CONSTRAINT UQ_BuoiHoc_LHP_Ngay UNIQUE (MaLHP, Ngay)
);
GO

-- 2.8 Điểm danh
CREATE TABLE DiemDanh (
    MaBuoi      INT           NOT NULL,
    MaSV        VARCHAR(10)   NOT NULL,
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

-- 2.9 Embedding

CREATE TABLE Embedding (
    MaEmb           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Embedding PRIMARY KEY,
    MaSV            VARCHAR(10)    NOT NULL,
    Vector          VARBINARY(MAX) NOT NULL,           -- embedding đã mã hóa
    PhienBanMoHinh  VARCHAR(30)    NOT NULL,           -- VD: ArcFace-r100-v1
    DiemChatLuong   DECIMAL(5,4)   NULL
        CONSTRAINT CK_FaceEmb_ChatLuong CHECK (DiemChatLuong BETWEEN 0 AND 1),
    NgayTao         DATETIME2      NOT NULL CONSTRAINT DF_FaceEmb_NgayTao DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_FaceEmb_SV FOREIGN KEY (MaSV) REFERENCES SinhVien(MaSV) ON DELETE CASCADE
);
GO

-- 3.0 LichSuChinhSua
CREATE TABLE LichSuChinhSua (
    MaLS          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LichSuChinhSua PRIMARY KEY,
    MaBuoi        INT           NOT NULL,
    MaSV          VARCHAR(10)   NOT NULL,
    TrangThaiCu   VARCHAR(10)   NULL,
    TrangThaiMoi  VARCHAR(10)   NOT NULL,
    LyDo          NVARCHAR(255) NULL,
    NguoiSua      NVARCHAR(128) NULL,
    ThoiGian      DATETIME2     NOT NULL CONSTRAINT DF_LSCS_ThoiGian DEFAULT (SYSUTCDATETIME())
);
GO

-- 3.1 Cấu hình
CREATE TABLE CauHinh (
    Khoa    VARCHAR(50)   NOT NULL CONSTRAINT PK_CauHinh PRIMARY KEY,
    GiaTri  NVARCHAR(100) NOT NULL,
    MoTa    NVARCHAR(200) NULL
);
GO

-- 3.2 Thời tiết
CREATE TABLE ThoiTiet (
    Ngay        DATE        NOT NULL CONSTRAINT PK_ThoiTiet PRIMARY KEY,
    LuongMua    DECIMAL(6,2) NULL,                     -- mm
    NhietDo     DECIMAL(4,1) NULL                      -- độ C
);
GO

-- 3.3 Sự kiện

CREATE TABLE SuKien (
    MaSK        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SuKien PRIMARY KEY,
    TenSK       NVARCHAR(150) NOT NULL,
    ThoiGian    DATETIME2     NOT NULL,
    DiaDiem     NVARCHAR(100) NULL
);
GO

-- 3.4 Tham dự

CREATE TABLE ThamDu (
    MaSK    INT         NOT NULL,
    MaSV    VARCHAR(10) NOT NULL,
    CONSTRAINT PK_ThamDu PRIMARY KEY (MaSK, MaSV),
    CONSTRAINT FK_ThamDu_SK FOREIGN KEY (MaSK) REFERENCES SuKien(MaSK) ON DELETE CASCADE,
    CONSTRAINT FK_ThamDu_SV FOREIGN KEY (MaSV) REFERENCES SinhVien(MaSV)
);
GO

-------------------------------------------------------------------------------
-- 4) INDEX BỔ SUNG
-------------------------------------------------------------------------------
CREATE NONCLUSTERED INDEX IX_DiemDanh_MaSV        ON DiemDanh(MaSV) INCLUDE (TrangThai, ThoiGian);
CREATE NONCLUSTERED INDEX IX_BuoiHoc_MaLHP_Ngay   ON BuoiHoc(MaLHP, Ngay);
CREATE NONCLUSTERED INDEX IX_Embedding_MaSV   ON Embedding(MaSV);
CREATE NONCLUSTERED INDEX IX_DangKyHoc_MaSV       ON DangKyHoc(MaSV);
GO

-------------------------------------------------------------------------------
-- 5) TRIGGER: trg_DiemDanh_Update
-------------------------------------------------------------------------------
GO
CREATE TRIGGER trg_DiemDanh_Update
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

-------------------------------------------------------------------------------
-- 6) STORED PROCEDURE
-------------------------------------------------------------------------------

-- 6.1 Ghi nhận điểm danh do AI nhận diện (một sinh viên, trong 1 giao dịch)
--     Kiểm tra: buổi đang mở, SV thuộc lớp, chống ghi trùng;
--     so GioBatDau + SoPhutTre để gán CoMat / Tre.
GO
CREATE PROCEDURE sp_GhiNhanDiemDanh
    @MaBuoi      INT,
    @MaSV        VARCHAR(10),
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

-- 6.2 Kết thúc buổi học: đóng buổi và tự gán Vang cho SV chưa có bản ghi
GO
CREATE PROCEDURE sp_KetThucBuoiHoc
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

-- 6.3 Lấy danh sách điểm danh theo buổi (gồm cả SV chưa có bản ghi)
GO
CREATE PROCEDURE sp_LayDanhSachDiemDanh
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

-- 6.4 Thống kê chuyên cần theo lớp học phần
GO
CREATE PROCEDURE sp_ThongKeChuyenCan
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

PRINT N'>> Tạo lược đồ CSDL DiemDanhKhuonMat thành công.';
GO