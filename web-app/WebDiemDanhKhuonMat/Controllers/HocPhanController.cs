using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;
using WebDiemDanhKhuonMat.Services;

namespace WebDiemDanhKhuonMat.Controllers;

[Authorize(Roles = VaiTro.Admin)]
public class HocPhanController : Controller
{
    private readonly IHocPhanService _service;

    public HocPhanController(IHocPhanService service) => _service = service;

    public async Task<IActionResult> Index(string? q, int trang = 1, CancellationToken ct = default)
        => View(await _service.TimKiemAsync(q, trang, 10, ct));

    public IActionResult Create() => View("Form", new HocPhanFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HocPhanFormViewModel vm, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Form", vm);
        try
        {
            await _service.CreateAsync(vm.ToEntity(), ct);
            TempData["ThongBao"] = $"Đã thêm học phần {vm.MaHP}.";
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
        var hp = await _service.GetByIdAsync(id, ct);
        return hp is null ? NotFound() : View("Form", HocPhanFormViewModel.From(hp));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, HocPhanFormViewModel vm, CancellationToken ct)
    {
        vm.MaHP = id;
        vm.LaSua = true;
        if (!ModelState.IsValid) return View("Form", vm);
        try
        {
            await _service.UpdateAsync(vm.ToEntity(), ct);
            TempData["ThongBao"] = $"Đã cập nhật học phần {id}.";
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
            TempData["ThongBao"] = $"Đã xóa học phần {id}.";
        }
        catch (NghiepVuException ex) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}
