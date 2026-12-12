using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Services;

public interface IBuoiHocService
{
    Task<BuoiHoc?> GetByIdAsync(int maBuoi, CancellationToken ct = default);
    Task<IReadOnlyList<BuoiHoc>> GetByLopHocPhanAsync(string maLHP, CancellationToken ct = default);
    Task<IReadOnlyList<BuoiHoc>> GetDangMoAsync(CancellationToken ct = default);
    /// <summary>Các buổi của lớp kèm số SV theo từng trạng thái điểm danh.</summary>
    Task<IReadOnlyList<BuoiHocTomTatDto>> GetTomTatTheoLopAsync(string maLHP, CancellationToken ct = default);
    Task<BuoiHoc> CreateAsync(BuoiHoc buoi, CancellationToken ct = default);
    /// <summary>ChuaMo → DangMo.</summary>
    Task MoBuoiAsync(int maBuoi, CancellationToken ct = default);
    /// <summary>sp_KetThucBuoiHoc: DangMo → DaDong, gán Vang cho SV chưa điểm danh. Chỉ áp dụng cho buổi đang mở.</summary>
    Task KetThucBuoiAsync(int maBuoi, CancellationToken ct = default);
    /// <summary>Chỉ xóa được buổi chưa mở và chưa có bản ghi điểm danh.</summary>
    Task<bool> DeleteAsync(int maBuoi, CancellationToken ct = default);
}
