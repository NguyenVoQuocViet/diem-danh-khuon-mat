using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;
using WebDiemDanhKhuonMat.Services;

namespace WebDiemDanhKhuonMat.Controllers;

/// <summary>Khu vực giảng viên: chỉ role GiangVien, chỉ thấy lớp mình phụ trách.</summary>
[Authorize(Roles = VaiTro.GiangVien)]
public class GiangDayController : Controller
{
    private readonly ICurrentUserService _currentUser;
    private readonly ILopHocPhanService _lopHocPhan;
    private readonly ISinhVienService _sinhVien;

    public GiangDayController(ICurrentUserService currentUser, ILopHocPhanService lopHocPhan, ISinhVienService sinhVien)
    {
        _currentUser = currentUser;
        _lopHocPhan = lopHocPhan;
        _sinhVien = sinhVien;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var gv = await _currentUser.GetGiangVienAsync(ct);
        if (gv is null) return View("ChuaLienKet");

        ViewData["HoTen"] = gv.HoTen;
        return View(await _lopHocPhan.GetByGiangVienAsync(gv.MaGV, ct));
    }

    public async Task<IActionResult> ChiTiet(string id, CancellationToken ct)
    {
        var gv = await _currentUser.GetGiangVienAsync(ct);
        if (gv is null) return View("ChuaLienKet");

        var lop = await _lopHocPhan.GetTomTatAsync(id, ct);
        if (lop is null) return NotFound();
        if (lop.MaGV != gv.MaGV) return Forbid(); // lớp của giảng viên khác

        return View("~/Views/LopHocPhan/ChiTiet.cshtml", new LopHocPhanChiTietViewModel
        {
            Lop = lop,
            SinhViens = await _sinhVien.GetByLopHocPhanAsync(id, ct),
            ChoPhepGhiDanh = false,
        });
    }
}
