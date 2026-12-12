namespace WebDiemDanhKhuonMat.Models.Dtos;

public sealed record NguongNhanDien(
    decimal TThap,
    decimal TCao,
    decimal Delta,
    int KKhung,
    int NKhung,
    decimal DiemTinCayPhatHien,
    int KichThuocMatToiThieu,
    string PhienBanMoHinh);
