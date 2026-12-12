using WebDiemDanhKhuonMat.Models.Dtos;

namespace WebDiemDanhKhuonMat.Services;

public interface IDiemDanhService
{
    /// <summary>
    /// Áp quy tắc mục 6 CLAUDE.md, ngưỡng lấy từ IConfigService:
    /// top1 ≥ T_cao, top1−top2 ≥ delta và khớp ở ≥ k trong n khung → ghi tự động;
    /// T_thap ≤ top1 nhưng chưa đủ điều kiện → CanXacNhan; top1 &lt; T_thap → bỏ qua.
    /// </summary>
    /// <param name="soKhungKhop">Số khung (trong n khung gần nhất) mà SV này là top1.</param>
    Task<KetQuaXuLyNhanDien> XuLyKetQuaNhanDienAsync(int maBuoi, string maSV,
        double top1, double top2, int soKhungKhop, CancellationToken ct = default);

    /// <summary>Giảng viên sửa tay trạng thái (Nguon = ThuCong), lịch sử do trigger ghi.</summary>
    Task SuaThuCongAsync(int maBuoi, string maSV, string trangThaiMoi,
        string nguoiSua, string lyDo, CancellationToken ct = default);

    Task<IReadOnlyList<DiemDanhBuoiDto>> LayDanhSachAsync(int maBuoi, CancellationToken ct = default);
    Task<IReadOnlyList<ThongKeChuyenCanDto>> ThongKeChuyenCanAsync(string maLHP, CancellationToken ct = default);

    /// <summary>Lịch sử chỉnh sửa trạng thái của một buổi, mới nhất trước.</summary>
    Task<IReadOnlyList<LichSuChinhSuaDto>> LayLichSuAsync(int maBuoi, CancellationToken ct = default);
}
