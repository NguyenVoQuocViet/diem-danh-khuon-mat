namespace WebDiemDanhKhuonMat.Services;

/// <summary>Kết quả áp quy tắc ngưỡng kép + bỏ phiếu k/n cho một SV.</summary>
public enum KetQuaXuLyNhanDien
{
    /// <summary>top1 &lt; T_thap: không xác định, bỏ qua.</summary>
    BoQua,
    /// <summary>Đủ điều kiện tự động: đã ghi CoMat/Tre qua sp_GhiNhanDiemDanh.</summary>
    GhiNhanTuDong,
    /// <summary>Vùng nghi ngờ: đã ghi CanXacNhan để giảng viên duyệt.</summary>
    CanXacNhan,
}
