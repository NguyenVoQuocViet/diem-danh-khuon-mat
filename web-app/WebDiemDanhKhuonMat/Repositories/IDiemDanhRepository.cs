using WebDiemDanhKhuonMat.Models.Dtos;

namespace WebDiemDanhKhuonMat.Repositories;

/// <summary>
/// Gom phần SQL đặc thù của nghiệp vụ điểm danh: stored procedure và SESSION_CONTEXT cho trigger.
/// Truy vấn thông thường thì service dùng thẳng AppDbContext.
/// </summary>
public interface IDiemDanhRepository
{
    /// <summary>sp_GhiNhanDiemDanh: SP tự gán CoMat/Tre, chống trùng, kiểm tra buổi mở và SV thuộc lớp.</summary>
    Task GhiNhanAsync(int maBuoi, string maSV, decimal? doTuongDong, string nguon, CancellationToken ct = default);

    /// <summary>sp_KetThucBuoiHoc: đóng buổi, gán Vang cho SV chưa có bản ghi.</summary>
    Task KetThucBuoiHocAsync(int maBuoi, CancellationToken ct = default);

    /// <summary>sp_LayDanhSachDiemDanh.</summary>
    Task<IReadOnlyList<DiemDanhBuoiDto>> LayDanhSachAsync(int maBuoi, CancellationToken ct = default);

    /// <summary>sp_ThongKeChuyenCan.</summary>
    Task<IReadOnlyList<ThongKeChuyenCanDto>> ThongKeChuyenCanAsync(string maLHP, CancellationToken ct = default);

    /// <summary>
    /// Đặt SESSION_CONTEXT (NguoiSua, LyDoChinhSua) rồi UPDATE TrangThai, Nguon = ThuCong,
    /// để trg_DiemDanh_Update ghi LichSuChinhSua. Trả về số dòng cập nhật (0 nếu chưa có bản ghi).
    /// </summary>
    Task<int> CapNhatTrangThaiCoNhatKyAsync(int maBuoi, string maSV, string trangThaiMoi,
        string nguoiSua, string lyDo, CancellationToken ct = default);
}
