using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;
using WebDiemDanhKhuonMat.Services;

namespace WebDiemDanhKhuonMat.Controllers;

[Authorize(Roles = VaiTro.Admin)]
public class LopHocPhanController : Controller
{
    private readonly ILopHocPhanService _service;
    private readonly IHocPhanService _hocPhan;
    private readonly IGiangVienService _giangVien;
    private readonly IPhongService _phong;
    private readonly ISinhVienService _sinhVien;

    public LopHocPhanController(ILopHocPhanService service, IHocPhanService hocPhan,
        IGiangVienService giangVien, IPhongService phong, ISinhVienService sinhVien)
    {
        _service = service;
        _hocPhan = hocPhan;
        _giangVien = giangVien;
        _phong = phong;
        _sinhVien = sinhVien;
    }

    public async Task<IActionResult> Index(string? q, string? hocKy, int trang = 1, CancellationToken ct = default)
    {
        ViewData["DsHocKy"] = await _service.GetDanhSachHocKyAsync(ct);
        return View(await _service.TimKiemAsync(q, hocKy, trang, 10, ct));
    }

    public async Task<IActionResult> Create(CancellationToken ct)
        => View("Form", await NapDanhSachAsync(new LopHocPhanFormViewModel { HocKy = $"{DateTime.Now.Year}.1" }, ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LopHocPhanFormViewModel vm, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Form", await NapDanhSachAsync(vm, ct));
        try
        {
            await _service.CreateAsync(vm.ToEntity(), ct);
            TempData["ThongBao"] = $"Đã thêm lớp học phần {vm.MaLHP}.";
            return RedirectToAction(nameof(ChiTiet), new { id = vm.MaLHP });
        }
        catch (NghiepVuException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Form", await NapDanhSachAsync(vm, ct));
        }
    }

    public async Task<IActionResult> Edit(string id, CancellationToken ct)
    {
        var lop = await _service.GetByIdAsync(id, ct);
        return lop is null ? NotFound() : View("Form", await NapDanhSachAsync(LopHocPhanFormViewModel.From(lop), ct));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, LopHocPhanFormViewModel vm, CancellationToken ct)
    {
        vm.MaLHP = id;
        vm.LaSua = true;
        if (!ModelState.IsValid) return View("Form", await NapDanhSachAsync(vm, ct));
        try
        {
            await _service.UpdateAsync(vm.ToEntity(), ct);
            TempData["ThongBao"] = $"Đã cập nhật lớp học phần {id}.";
            return RedirectToAction(nameof(ChiTiet), new { id });
        }
        catch (NghiepVuException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Form", await NapDanhSachAsync(vm, ct));
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        try
        {
            await _service.DeleteAsync(id, ct);
            TempData["ThongBao"] = $"Đã xóa lớp học phần {id}.";
        }
        catch (NghiepVuException ex) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> ChiTiet(string id, CancellationToken ct)
    {
        var lop = await _service.GetTomTatAsync(id, ct);
        if (lop is null) return NotFound();
        return View(new LopHocPhanChiTietViewModel
        {
            Lop = lop,
            SinhViens = await _sinhVien.GetByLopHocPhanAsync(id, ct),
            ChoPhepGhiDanh = true,
        });
    }

    /// <summary>Ghi danh: nhập nhiều mã SV, cách nhau bởi dấu phẩy, khoảng trắng hoặc xuống dòng.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GhiDanh(string id, string? danhSachMaSV, CancellationToken ct)
    {
        var ds = (danhSachMaSV ?? "").Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries);
        try
        {
            var kq = await _service.GhiDanhAsync(id, ds, ct);
            if (kq.DaThem.Count > 0) TempData["ThongBao"] = $"Đã ghi danh {kq.DaThem.Count} sinh viên: {string.Join(", ", kq.DaThem)}.";
            var canhBao = new List<string>();
            if (kq.DaCoTrongLop.Count > 0) canhBao.Add($"Đã có trong lớp: {string.Join(", ", kq.DaCoTrongLop)}.");
            if (kq.KhongTonTai.Count > 0) canhBao.Add($"Không tồn tại: {string.Join(", ", kq.KhongTonTai)}.");
            if (canhBao.Count > 0) TempData["Loi"] = string.Join(" ", canhBao);
            if (ds.Length == 0) TempData["Loi"] = "Nhập ít nhất một mã sinh viên.";
        }
        catch (NghiepVuException ex) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(ChiTiet), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyGhiDanh(string id, string maSV, CancellationToken ct)
    {
        try
        {
            await _service.HuyGhiDanhAsync(id, maSV, ct);
            TempData["ThongBao"] = $"Đã hủy ghi danh {maSV}.";
        }
        catch (NghiepVuException ex) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(ChiTiet), new { id });
    }

    private async Task<LopHocPhanFormViewModel> NapDanhSachAsync(LopHocPhanFormViewModel vm, CancellationToken ct)
    {
        vm.DsHocPhan = (await _hocPhan.GetAllAsync(ct)).Select(h => new SelectListItem($"{h.MaHP} — {h.TenHP}", h.MaHP));
        vm.DsGiangVien = (await _giangVien.GetAllAsync(ct)).Select(g => new SelectListItem($"{g.HoTen} ({g.MaGV})", g.MaGV));
        vm.DsPhong = (await _phong.GetAllAsync(ct)).Select(p => new SelectListItem($"{p.TenPhong} · {p.SucChua} chỗ", p.MaPhong));
        return vm;
    }
}
