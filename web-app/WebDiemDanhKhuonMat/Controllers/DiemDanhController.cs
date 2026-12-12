using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhKhuonMat.Models;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;
using WebDiemDanhKhuonMat.Services;

namespace WebDiemDanhKhuonMat.Controllers;

/// <summary>
/// Buổi học, điểm danh, sửa tay và thống kê chuyên cần.
/// Admin thao tác trên mọi lớp; Giảng viên chỉ trên lớp mình phụ trách (kiểm tra ở từng action).
/// </summary>
[Authorize(Roles = VaiTro.Admin + "," + VaiTro.GiangVien)]
public class DiemDanhController : Controller
{
    private readonly ILopHocPhanService _lop;
    private readonly IBuoiHocService _buoi;
    private readonly IDiemDanhService _diemDanh;
    private readonly ICurrentUserService _user;

    public DiemDanhController(ILopHocPhanService lop, IBuoiHocService buoi, IDiemDanhService diemDanh, ICurrentUserService user)
    {
        _lop = lop;
        _buoi = buoi;
        _diemDanh = diemDanh;
        _user = user;
    }

    // ---------- Buổi học của lớp ----------

    public async Task<IActionResult> Lop(string id, CancellationToken ct)
    {
        var (lop, loi) = await LayLopAsync(id, ct);
        if (loi is not null) return loi;

        var buois = await _buoi.GetTomTatTheoLopAsync(id, ct);
        var gan = buois.FirstOrDefault();
        return View(new DiemDanhLopViewModel
        {
            Lop = lop!,
            Buois = buois,
            TaoBuoi = new TaoBuoiHocViewModel
            {
                MaLHP = id,
                Ngay = DateOnly.FromDateTime(DateTime.Today),
                GioBatDau = gan?.GioBatDau ?? new TimeOnly(7, 0),
                SoPhutTre = gan?.SoPhutTre ?? 15,
            },
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoBuoi(TaoBuoiHocViewModel vm, CancellationToken ct)
    {
        var (_, loi) = await LayLopAsync(vm.MaLHP, ct);
        if (loi is not null) return loi;

        if (!ModelState.IsValid)
        {
            TempData["Loi"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Lop), new { id = vm.MaLHP });
        }
        try
        {
            var buoi = await _buoi.CreateAsync(vm.ToEntity(), ct);
            TempData["ThongBao"] = $"Đã tạo buổi ngày {buoi.Ngay:dd/MM/yyyy}.";
        }
        catch (NghiepVuException ex) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Lop), new { id = vm.MaLHP });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> MoBuoi(int id, CancellationToken ct)
        => ThaoTacBuoiAsync(id, ct, () => _buoi.MoBuoiAsync(id, ct), "Đã mở buổi học. Có thể bắt đầu điểm danh.");

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> KetThucBuoi(int id, CancellationToken ct)
        => ThaoTacBuoiAsync(id, ct, () => _buoi.KetThucBuoiAsync(id, ct), "Đã kết thúc buổi. Sinh viên chưa điểm danh được gán Vắng.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaBuoi(int id, CancellationToken ct)
    {
        var (buoi, _, loi) = await LayBuoiAsync(id, ct);
        if (loi is not null) return loi;
        try
        {
            await _buoi.DeleteAsync(id, ct);
            TempData["ThongBao"] = $"Đã xóa buổi ngày {buoi!.Ngay:dd/MM/yyyy}.";
        }
        catch (NghiepVuException ex) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Lop), new { id = buoi!.MaLHP });
    }

    // ---------- Điểm danh một buổi ----------

    public async Task<IActionResult> Buoi(int id, string? loc, CancellationToken ct)
    {
        var (buoi, lop, loi) = await LayBuoiAsync(id, ct);
        if (loi is not null) return loi;

        return View(new DiemDanhBuoiViewModel
        {
            Lop = lop!,
            Buoi = buoi!,
            DanhSach = await _diemDanh.LayDanhSachAsync(id, ct),
            LichSu = await _diemDanh.LayLichSuAsync(id, ct),
            Loc = loc,
        });
    }

    /// <summary>Sửa tay trạng thái: bắt buộc lý do; lịch sử ghi kèm người sửa.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sua(int id, string maSV, string trangThai, string? lyDo, string? loc, CancellationToken ct)
    {
        var (_, _, loi) = await LayBuoiAsync(id, ct);
        if (loi is not null) return loi;
        try
        {
            await _diemDanh.SuaThuCongAsync(id, maSV, trangThai, NguoiSua(), lyDo?.Trim() ?? "", ct);
            TempData["ThongBao"] = $"Đã cập nhật {maSV}: {TrangThaiDiemDanh.TenHienThi(trangThai)}.";
        }
        catch (NghiepVuException ex) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Buoi), new { id, loc });
    }

    /// <summary>Duyệt nhanh một SV "Cần xác nhận": chấp nhận (Có mặt) hoặc bác bỏ (Vắng).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duyet(int id, string maSV, bool chapNhan, string? loc, CancellationToken ct)
    {
        var (_, _, loi) = await LayBuoiAsync(id, ct);
        if (loi is not null) return loi;
        try
        {
            var lyDo = chapNhan
                ? "Duyệt kết quả nhận diện: xác nhận đúng sinh viên"
                : "Duyệt kết quả nhận diện: không phải sinh viên này";
            await _diemDanh.SuaThuCongAsync(id, maSV, chapNhan ? TrangThaiDiemDanh.CoMat : TrangThaiDiemDanh.Vang, NguoiSua(), lyDo, ct);
            TempData["ThongBao"] = chapNhan ? $"Đã xác nhận {maSV} có mặt." : $"Đã bác bỏ, {maSV} ghi Vắng.";
        }
        catch (NghiepVuException ex) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Buoi), new { id, loc });
    }

    // ---------- Thống kê ----------

    public async Task<IActionResult> ThongKe(string id, CancellationToken ct)
    {
        var (lop, loi) = await LayLopAsync(id, ct);
        if (loi is not null) return loi;
        return View(new ThongKeLopViewModel { Lop = lop!, DanhSach = await _diemDanh.ThongKeChuyenCanAsync(id, ct) });
    }

    // ---------- Phân quyền theo lớp ----------

    private async Task<(LopHocPhanTomTatDto? Lop, IActionResult? Loi)> LayLopAsync(string maLHP, CancellationToken ct)
    {
        var lop = await _lop.GetTomTatAsync(maLHP, ct);
        if (lop is null) return (null, NotFound());
        if (_user.LaAdmin) return (lop, null);

        var gv = await _user.GetGiangVienAsync(ct);
        return gv is not null && gv.MaGV == lop.MaGV ? (lop, null) : (null, Forbid());
    }

    private async Task<(BuoiHoc? Buoi, LopHocPhanTomTatDto? Lop, IActionResult? Loi)> LayBuoiAsync(int maBuoi, CancellationToken ct)
    {
        var buoi = await _buoi.GetByIdAsync(maBuoi, ct);
        if (buoi is null) return (null, null, NotFound());
        var (lop, loi) = await LayLopAsync(buoi.MaLHP, ct);
        return (buoi, lop, loi);
    }

    private async Task<IActionResult> ThaoTacBuoiAsync(int maBuoi, CancellationToken ct, Func<Task> thaoTac, string thongBao)
    {
        var (_, _, loi) = await LayBuoiAsync(maBuoi, ct);
        if (loi is not null) return loi;
        try
        {
            await thaoTac();
            TempData["ThongBao"] = thongBao;
        }
        catch (NghiepVuException ex) { TempData["Loi"] = ex.Message; }
        return RedirectToAction(nameof(Buoi), new { id = maBuoi });
    }

    private string NguoiSua() => _user.UserName ?? "(không rõ)";
}
