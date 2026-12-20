using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Controllers;

// Khu vực giảng viên: chỉ thấy các lớp mình phụ trách
[Authorize(Roles = VaiTro.GiangVien)]
public class GiangDayController : Controller
{
    private readonly AppDbContext _db;

    public GiangDayController(AppDbContext db)
    {
        _db = db;
    }

    public IActionResult Index()
    {
        var giangVien = _db.GiangVien_TheoTaiKhoan(User.FindFirstValue(ClaimTypes.NameIdentifier));
        if (giangVien == null)
        {
            return View("ChuaLienKet");
        }
        ViewData["HoTen"] = giangVien.HoTen;
        return View(_db.LopHocPhan_DS(null, null, giangVien.MaGV));
    }

    public IActionResult ChiTiet(string id)
    {
        var giangVien = _db.GiangVien_TheoTaiKhoan(User.FindFirstValue(ClaimTypes.NameIdentifier));
        if (giangVien == null)
        {
            return View("ChuaLienKet");
        }
        var lop = _db.LopHocPhan_CT(id);
        if (lop == null)
        {
            return NotFound();
        }
        if (lop.MaGV != giangVien.MaGV)
        {
            return Forbid();   // lớp của giảng viên khác
        }

        var vm = new LopHocPhanChiTietViewModel();
        vm.Lop = lop;
        vm.SinhViens = _db.DangKyHoc_DS(id);
        vm.ChoPhepGhiDanh = false;
        return View("~/Views/LopHocPhan/ChiTiet.cshtml", vm);
    }
}
