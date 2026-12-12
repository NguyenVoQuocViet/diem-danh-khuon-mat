using System.ComponentModel.DataAnnotations;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Models.ViewModels;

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

    public BuoiHoc ToEntity() => new()
    {
        MaLHP = MaLHP, Ngay = Ngay!.Value, GioBatDau = GioBatDau!.Value, SoPhutTre = SoPhutTre,
        TrangThai = TrangThaiBuoi.ChuaMo,
    };
}

/// <summary>Tab đang chọn trong khu vực một lớp học phần.</summary>
public enum TabLop { SinhVien, BuoiHoc, ThongKe }

public record LopTabsViewModel(LopHocPhanTomTatDto Lop, TabLop Tab);

public class DiemDanhLopViewModel
{
    public required LopHocPhanTomTatDto Lop { get; init; }
    public required IReadOnlyList<BuoiHocTomTatDto> Buois { get; init; }
    public required TaoBuoiHocViewModel TaoBuoi { get; init; }
}

public class DiemDanhBuoiViewModel
{
    public required LopHocPhanTomTatDto Lop { get; init; }
    public required BuoiHoc Buoi { get; init; }
    public required IReadOnlyList<DiemDanhBuoiDto> DanhSach { get; init; }
    public required IReadOnlyList<LichSuChinhSuaDto> LichSu { get; init; }
    public string? Loc { get; init; }

    public IEnumerable<DiemDanhBuoiDto> DanhSachDaLoc => Loc switch
    {
        null or "" => DanhSach,
        "Chua" => DanhSach.Where(d => d.ChuaDiemDanh),
        _ => DanhSach.Where(d => !d.ChuaDiemDanh && d.TrangThai == Loc),
    };

    public int Dem(string trangThai) => DanhSach.Count(d => !d.ChuaDiemDanh && d.TrangThai == trangThai);
    public int SoChuaDiemDanh => DanhSach.Count(d => d.ChuaDiemDanh);
    public TimeOnly HanTre => Buoi.GioBatDau.AddMinutes(Buoi.SoPhutTre);
}

public class ThongKeLopViewModel
{
    public required LopHocPhanTomTatDto Lop { get; init; }
    public required IReadOnlyList<ThongKeChuyenCanDto> DanhSach { get; init; }
}
