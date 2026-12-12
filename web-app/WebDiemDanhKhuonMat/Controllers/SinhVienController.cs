using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;
using WebDiemDanhKhuonMat.Services;

namespace WebDiemDanhKhuonMat.Controllers;

[Authorize(Roles = VaiTro.Admin)]
public class SinhVienController : Controller
{
    private const long KichThuocFileToiDa = 5 * 1024 * 1024;

    private readonly ISinhVienService _service;
    private readonly ISinhVienImportService _import;

    public SinhVienController(ISinhVienService service, ISinhVienImportService import)
    {
        _service = service;
        _import = import;
    }

    public async Task<IActionResult> Index(string? q, string? maLop, int trang = 1, CancellationToken ct = default)
    {
        ViewData["DsMaLop"] = await _service.GetDanhSachMaLopAsync(ct);
        return View(await _service.TimKiemAsync(q, maLop, trang, 20, ct));
    }

    public IActionResult Create() => View("Form", new SinhVienFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SinhVienFormViewModel vm, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Form", vm);
        try
        {
            await _service.CreateAsync(vm.ToEntity(), ct);
            TempData["ThongBao"] = $"Đã thêm sinh viên {vm.MaSV}.";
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
        var sv = await _service.GetByIdAsync(id, ct);
        return sv is null ? NotFound() : View("Form", SinhVienFormViewModel.From(sv));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, SinhVienFormViewModel vm, CancellationToken ct)
    {
        vm.MaSV = id;
        vm.LaSua = true;
        if (!ModelState.IsValid) return View("Form", vm);
        try
        {
            await _service.UpdateAsync(vm.ToEntity(), ct);
            TempData["ThongBao"] = $"Đã cập nhật sinh viên {id}.";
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
            TempData["ThongBao"] = $"Đã xóa sinh viên {id}.";
        }
        catch (NghiepVuException ex) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Import() => View(new ImportSinhVienViewModel());

    public IActionResult TaiFileMau()
        => File(_import.TaoFileMau(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "mau_import_sinh_vien.xlsx");

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(KichThuocFileToiDa + 64 * 1024)]
    public async Task<IActionResult> Import(IFormFile? file, CancellationToken ct)
    {
        var vm = new ImportSinhVienViewModel { TenFile = file?.FileName };
        if (file is null || file.Length == 0)
            ModelState.AddModelError(string.Empty, "Chọn file .xlsx để import.");
        else if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(string.Empty, "Chỉ nhận file .xlsx.");
        else if (file.Length > KichThuocFileToiDa)
            ModelState.AddModelError(string.Empty, "File vượt quá 5 MB.");

        if (!ModelState.IsValid) return View(vm);

        try
        {
            // Đọc thẳng từ stream upload, không lưu file ra đĩa.
            await using var stream = file!.OpenReadStream();
            vm.KetQua = await _import.ImportAsync(stream, ct);
        }
        catch (NghiepVuException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        return View(vm);
    }
}
