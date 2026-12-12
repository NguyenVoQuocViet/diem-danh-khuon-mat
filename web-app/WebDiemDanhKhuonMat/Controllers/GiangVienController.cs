using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;
using WebDiemDanhKhuonMat.Services;

namespace WebDiemDanhKhuonMat.Controllers;

[Authorize(Roles = VaiTro.Admin)]
public class GiangVienController : Controller
{
    private readonly IGiangVienService _service;
    private readonly ITaiKhoanService _taiKhoan;

    public GiangVienController(IGiangVienService service, ITaiKhoanService taiKhoan)
    {
        _service = service;
        _taiKhoan = taiKhoan;
    }

    public async Task<IActionResult> Index(string? q, int trang = 1, CancellationToken ct = default)
        => View(await _service.TimKiemAsync(q, trang, 10, ct));

    public IActionResult Create() => View("Form", new GiangVienFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(GiangVienFormViewModel vm, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Form", vm);
        try
        {
            await _service.CreateAsync(vm.ToEntity(), ct);
            TempData["ThongBao"] = $"Đã thêm giảng viên {vm.MaGV}.";
            return RedirectToAction(nameof(Index));
        }
        catch (NghiepVuException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Form", vm);
        }
    }

    public async Task<IActionResult> Edit(string id, CancellationToken ct)
    {
        var gv = await _service.GetByIdAsync(id, ct);
        if (gv is null) return NotFound();
        return View("Form", GiangVienFormViewModel.From(gv, await _service.GetEmailTaiKhoanAsync(id, ct)));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, GiangVienFormViewModel vm, CancellationToken ct)
    {
        vm.MaGV = id;
        vm.LaSua = true;
        vm.TaiKhoan = await _service.GetEmailTaiKhoanAsync(id, ct);
        if (!ModelState.IsValid) return View("Form", vm);
        try
        {
            await _service.UpdateAsync(vm.ToEntity(), ct);
            TempData["ThongBao"] = $"Đã cập nhật giảng viên {id}.";
            return RedirectToAction(nameof(Index));
        }
        catch (NghiepVuException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Form", vm);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        try
        {
            await _service.DeleteAsync(id, ct);
            TempData["ThongBao"] = $"Đã xóa giảng viên {id}.";
        }
        catch (NghiepVuException ex) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoTaiKhoan(TaoTaiKhoanGiangVienViewModel vm, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["Loi"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Edit), new { id = vm.MaGV });
        }
        try
        {
            await _taiKhoan.TaoTaiKhoanGiangVienAsync(vm.MaGV, vm.Email.Trim(), vm.MatKhau, ct);
            TempData["ThongBao"] = $"Đã tạo tài khoản {vm.Email} cho giảng viên {vm.MaGV}.";
        }
        catch (NghiepVuException ex) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Edit), new { id = vm.MaGV });
    }
}
