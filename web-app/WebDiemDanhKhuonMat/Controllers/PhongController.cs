using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;
using WebDiemDanhKhuonMat.Services;

namespace WebDiemDanhKhuonMat.Controllers;

[Authorize(Roles = VaiTro.Admin)]
public class PhongController : Controller
{
    private readonly IPhongService _service;

    public PhongController(IPhongService service) => _service = service;

    public async Task<IActionResult> Index(string? q, int trang = 1, CancellationToken ct = default)
        => View(await _service.TimKiemAsync(q, trang, 10, ct));

    public IActionResult Create() => View("Form", new PhongFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PhongFormViewModel vm, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Form", vm);
        try
        {
            await _service.CreateAsync(vm.ToEntity(), ct);
            TempData["ThongBao"] = $"Đã thêm phòng {vm.MaPhong}.";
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
        var phong = await _service.GetByIdAsync(id, ct);
        return phong is null ? NotFound() : View("Form", PhongFormViewModel.From(phong));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, PhongFormViewModel vm, CancellationToken ct)
    {
        vm.MaPhong = id;
        vm.LaSua = true;
        if (!ModelState.IsValid) return View("Form", vm);
        try
        {
            await _service.UpdateAsync(vm.ToEntity(), ct);
            TempData["ThongBao"] = $"Đã cập nhật phòng {id}.";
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
            TempData["ThongBao"] = $"Đã xóa phòng {id}.";
        }
        catch (NghiepVuException ex) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}
