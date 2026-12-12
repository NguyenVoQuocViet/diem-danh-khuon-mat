using WebDiemDanhKhuonMat.Models.Dtos;

namespace WebDiemDanhKhuonMat.Services;

public interface ISinhVienImportService
{
    /// <summary>File .xlsx mẫu: sheet SinhVien (tiêu đề cột) + sheet HuongDan.</summary>
    byte[] TaoFileMau();

    /// <summary>
    /// Đọc sheet đầu tiên, kiểm tra từng dòng; chèn các dòng hợp lệ trong MỘT transaction,
    /// trả về danh sách dòng lỗi. File chỉ đọc trong bộ nhớ, không lưu ra đĩa.
    /// </summary>
    Task<KetQuaImportDto> ImportAsync(Stream file, CancellationToken ct = default);
}
