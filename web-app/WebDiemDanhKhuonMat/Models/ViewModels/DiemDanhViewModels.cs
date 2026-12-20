using System.ComponentModel.DataAnnotations;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Models.ViewModels;

// Form tạo buổi học
public class TaoBuoiHocViewModel
{
    [Required]
    public string MaLHP { get; set; } = "";

    [Display(Name = "Ngày")]
    [Required(ErrorMessage = "Chọn ngày.")]
    public DateOnly? Ngay { get; set; }

    [Display(Name = "Giờ bắt đầu")]
    [Required(ErrorMessage = "Nhập giờ bắt đầu.")]
    public TimeOnly? GioBatDau { get; set; }

    [Display(Name = "Số phút cho phép trễ")]
    [Range(0, 120, ErrorMessage = "Từ {1} đến {2} phút.")]
    public byte SoPhutTre { get; set; } = 15;

    public BuoiHoc ToEntity()
    {
        return new BuoiHoc
        {
            MaLHP = MaLHP,
            Ngay = Ngay!.Value,
            GioBatDau = GioBatDau!.Value,
            SoPhutTre = SoPhutTre,
            TrangThai = TrangThaiBuoi.ChuaMo,
        };
    }
}

// Tab đang chọn trong khu vực một lớp học phần
public enum TabLop { SinhVien, BuoiHoc, ThongKe }

// Dữ liệu cho partial _LopTabs.cshtml (tiêu đề lớp + 3 tab)
public class LopTabsViewModel
{
    public LopHocPhan Lop { get; set; }
    public TabLop Tab { get; set; }

    public LopTabsViewModel(LopHocPhan lop, TabLop tab)
    {
        Lop = lop;
        Tab = tab;
    }
}

// Trang danh sách buổi học của lớp
public class DiemDanhLopViewModel
{
    public LopHocPhan Lop { get; set; } = null!;
    public List<BuoiHocTomTatDto> Buois { get; set; } = new List<BuoiHocTomTatDto>();
    public TaoBuoiHocViewModel TaoBuoi { get; set; } = new TaoBuoiHocViewModel();
}

// Trang điểm danh một buổi
public class DiemDanhBuoiViewModel
{
    public LopHocPhan Lop { get; set; } = null!;
    public BuoiHoc Buoi { get; set; } = null!;
    public List<DiemDanhBuoiDto> DanhSach { get; set; } = new List<DiemDanhBuoiDto>();
    public List<LichSuChinhSuaDto> LichSu { get; set; } = new List<LichSuChinhSuaDto>();
    public string? Loc { get; set; }   // lọc theo trạng thái; "Chua" = chưa điểm danh
    public List<KetQuaKhuonMatDto>? KetQuaNhanDien { get; set; }   // kết quả lần nhận diện ảnh vừa rồi

    // Danh sách sau khi áp bộ lọc
    public List<DiemDanhBuoiDto> DanhSachDaLoc
    {
        get
        {
            if (string.IsNullOrEmpty(Loc))
                return DanhSach;
            if (Loc == "Chua")
                return DanhSach.Where(d => d.ChuaDiemDanh).ToList();
            return DanhSach.Where(d => !d.ChuaDiemDanh && d.TrangThai == Loc).ToList();
        }
    }

    // Đếm số SV có một trạng thái
    public int Dem(string trangThai)
    {
        return DanhSach.Count(d => !d.ChuaDiemDanh && d.TrangThai == trangThai);
    }

    public int SoChuaDiemDanh
    {
        get { return DanhSach.Count(d => d.ChuaDiemDanh); }
    }

    // Sau mốc này thì tính là Trễ
    public TimeOnly HanTre
    {
        get { return Buoi.GioBatDau.AddMinutes(Buoi.SoPhutTre); }
    }
}

// Trang thống kê chuyên cần
public class ThongKeLopViewModel
{
    public LopHocPhan Lop { get; set; } = null!;
    public List<ThongKeChuyenCanDto> DanhSach { get; set; } = new List<ThongKeChuyenCanDto>();
}
