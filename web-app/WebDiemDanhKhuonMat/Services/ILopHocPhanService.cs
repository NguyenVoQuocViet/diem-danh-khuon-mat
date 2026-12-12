using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;

namespace WebDiemDanhKhuonMat.Services;

public interface ILopHocPhanService
{
    Task<PagedResult<LopHocPhanTomTatDto>> TimKiemAsync(string? tuKhoa, string? hocKy, int trang, int kichThuoc, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetDanhSachHocKyAsync(CancellationToken ct = default);
    Task<IReadOnlyList<LopHocPhanTomTatDto>> GetByGiangVienAsync(string maGV, CancellationToken ct = default);
    Task<LopHocPhanTomTatDto?> GetTomTatAsync(string maLHP, CancellationToken ct = default);
    Task<LopHocPhan?> GetByIdAsync(string maLHP, CancellationToken ct = default);
    Task<bool> CoSinhVienAsync(string maLHP, string maSV, CancellationToken ct = default);
    Task CreateAsync(LopHocPhan lop, CancellationToken ct = default);
    Task UpdateAsync(LopHocPhan lop, CancellationToken ct = default);
    Task DeleteAsync(string maLHP, CancellationToken ct = default);

    /// <summary>Ghi danh nhiều SV vào lớp (bỏ qua SV đã có trong lớp, báo mã không tồn tại).</summary>
    Task<GhiDanhKetQuaDto> GhiDanhAsync(string maLHP, IEnumerable<string> maSVs, CancellationToken ct = default);
    Task HuyGhiDanhAsync(string maLHP, string maSV, CancellationToken ct = default);
}
