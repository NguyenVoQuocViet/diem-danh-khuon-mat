using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Services;

/// <summary>Nguồn duy nhất của các ngưỡng/tham số (bảng CauHinh), có cache. Không hardcode ngưỡng ở nơi khác.</summary>
public interface IConfigService
{
    Task<NguongNhanDien> GetNguongNhanDienAsync(CancellationToken ct = default);
    Task<string> GetStringAsync(string khoa, CancellationToken ct = default);
    Task<decimal> GetDecimalAsync(string khoa, CancellationToken ct = default);
    Task<int> GetIntAsync(string khoa, CancellationToken ct = default);

    /// <summary>Danh sách cấu hình cho màn hình quản trị.</summary>
    Task<IReadOnlyList<CauHinh>> GetAllAsync(CancellationToken ct = default);
    /// <summary>Sửa giá trị một khóa, xóa cache ngay.</summary>
    Task CapNhatGiaTriAsync(string khoa, string giaTri, CancellationToken ct = default);
    void LamMoiCache();
}
