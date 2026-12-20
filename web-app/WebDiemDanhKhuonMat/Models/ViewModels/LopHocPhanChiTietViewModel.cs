using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Models.ViewModels;

public class LopHocPhanChiTietViewModel
{
    public LopHocPhan Lop { get; set; } = null!;
    public List<SinhVien> SinhViens { get; set; } = new List<SinhVien>();
    public bool ChoPhepGhiDanh { get; set; }   // Admin: true, Giảng viên: false (chỉ xem)
}
