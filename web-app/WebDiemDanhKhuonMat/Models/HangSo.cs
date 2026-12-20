namespace WebDiemDanhKhuonMat.Models;

/// <summary>Giá trị BuoiHoc.TrangThai, khớp CK_BuoiHoc_TrangThai.</summary>
public static class TrangThaiBuoi
{
    public const string ChuaMo = "ChuaMo";
    public const string DangMo = "DangMo";
    public const string DaDong = "DaDong";

    public static string TenHienThi(string trangThai) => trangThai switch
    {
        ChuaMo => "Chưa mở",
        DangMo => "Đang mở",
        DaDong => "Đã đóng",
        _ => trangThai,
    };

    /// <summary>Lớp CSS của nhãn trạng thái buổi: chỉ buổi đang mở được tô màu nhấn.</summary>
    public static string CssTag(string trangThai) => trangThai == DangMo ? "tag tag-accent" : "tag";
}

/// <summary>Giá trị DiemDanh.TrangThai, khớp CK_DiemDanh_TrangThai.</summary>
public static class TrangThaiDiemDanh
{
    public const string CoMat = "CoMat";
    public const string Tre = "Tre";
    public const string Vang = "Vang";
    public const string CoPhep = "CoPhep";
    public const string CanXacNhan = "CanXacNhan";

    /// <summary>Trạng thái giảng viên được phép gán khi sửa tay.</summary>
    public static readonly IReadOnlySet<string> SuaTay =
        new HashSet<string> { CoMat, Tre, Vang, CoPhep };

    public static string TenHienThi(string? trangThai) => trangThai switch
    {
        CoMat => "Có mặt",
        Tre => "Trễ",
        Vang => "Vắng",
        CoPhep => "Có phép",
        CanXacNhan => "Cần xác nhận",
        null => "—",
        _ => "Chưa điểm danh",
    };

    /// <summary>Lớp CSS của nhãn trạng thái (site.css).</summary>
    public static string CssTag(string? trangThai) => trangThai switch
    {
        CoMat => "tag tag-ok",
        Tre => "tag tag-warn",
        Vang => "tag tag-err",
        CanXacNhan => "tag tag-warn",
        _ => "tag",
    };
}

/// <summary>Giá trị DiemDanh.Nguon, khớp CK_DiemDanh_Nguon.</summary>
public static class NguonDiemDanh
{
    public const string AI = "AI";
    public const string ThuCong = "ThuCong";
}

/// <summary>Tên khóa trong bảng CauHinh. Chỉ là tên khóa, giá trị luôn đọc từ CSDL.</summary>
public static class KhoaCauHinh
{
    public const string TThap = "T_thap";
    public const string TCao = "T_cao";
    public const string Delta = "delta";
    public const string KKhung = "k_khung";
    public const string NKhung = "n_khung";
    public const string DiemTinCayPhatHien = "diem_tin_cay_phat_hien";
    public const string KichThuocMatToiThieu = "kich_thuoc_mat_toi_thieu";
    public const string PhienBanMoHinh = "phien_ban_mo_hinh";
}

public static class LichHoc
{
    public static string TenThu(byte thu) => thu == 8 ? "CN" : $"T{thu}";
    public static string Tiet(byte batDau, byte soTiet) => $"{batDau}–{batDau + soTiet - 1}";
}
