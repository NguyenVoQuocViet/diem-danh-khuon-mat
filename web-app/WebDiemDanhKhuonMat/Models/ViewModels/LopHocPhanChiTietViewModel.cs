using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Models.ViewModels;

public class LopHocPhanChiTietViewModel
{
    public required LopHocPhanTomTatDto Lop { get; init; }
    public required IReadOnlyList<SinhVien> SinhViens { get; init; }
    public bool ChoPhepGhiDanh { get; init; }
}
