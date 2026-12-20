using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Controllers;

[Authorize(Roles = VaiTro.Admin)]
public class GiangVienController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;   // quản lý tài khoản đăng nhập (Identity)

    public GiangVienController(AppDbContext db, UserManager<IdentityUser> userManager)
    {
        _context = db;
        _userManager = userManager;
    }

    // GET: GiangVien
    public async Task<IActionResult> Index(string? q, int trang = 1)
    {
        var ds = _context.GiangVien_DS(q);
        var kq = PagedResult<GiangVien>.Tao(ds, trang, 10, q);

        // Số lớp đang dạy và tên đăng nhập (bảng AspNetUsers) của từng giảng viên
        foreach (var gv in kq.Items)
        {
            gv.SoLop = _context.LopHocPhan_DS(null, null, gv.MaGV).Count;
            gv.TaiKhoan = await LayTenTaiKhoanAsync(gv.UserId);
        }
        return View(kq);
    }

    // GET: GiangVien/Create
    public IActionResult Create()
    {
        return View("Form", new GiangVienFormViewModel());
    }

    // POST: GiangVien/Create
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(GiangVienFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", vm);
        }
        try
        {
            _context.GiangVien_Them(vm.ToEntity());
            TempData["ThongBao"] = $"Đã thêm giảng viên {vm.MaGV}.";
            return RedirectToAction("Index");
        }
        catch (SqlException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Form", vm);
        }
    }

    // GET: GiangVien/Edit/5
    public async Task<IActionResult> Edit(string id)
    {
        var giangVien = _context.GiangVien_CT(id);
        if (giangVien == null)
        {
            return NotFound();
        }
        string? taiKhoan = await LayTenTaiKhoanAsync(giangVien.UserId);
        return View("Form", GiangVienFormViewModel.From(giangVien, taiKhoan));
    }

    // POST: GiangVien/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, GiangVienFormViewModel vm)
    {
        vm.MaGV = id;
        vm.LaSua = true;
        var cu = _context.GiangVien_CT(id);
        if (cu != null)
        {
            vm.TaiKhoan = await LayTenTaiKhoanAsync(cu.UserId);
        }
        if (!ModelState.IsValid)
        {
            return View("Form", vm);
        }
        try
        {
            _context.GiangVien_Sua(vm.ToEntity());
            TempData["ThongBao"] = $"Đã cập nhật giảng viên {id}.";
            return RedirectToAction("Index");
        }
        catch (SqlException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Form", vm);
        }
    }

    // POST: GiangVien/Delete/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var giangVien = _context.GiangVien_CT(id);
        try
        {
            _context.GiangVien_Xoa(id);
        }
        catch (SqlException ex)
        {
            TempData["Loi"] = ex.Message;
            return RedirectToAction("Index");
        }

        // Xóa luôn tài khoản đăng nhập của giảng viên (nếu có)
        if (giangVien != null && giangVien.UserId != null)
        {
            var user = await _userManager.FindByIdAsync(giangVien.UserId);
            if (user != null)
            {
                await _userManager.DeleteAsync(user);
            }
        }
        TempData["ThongBao"] = $"Đã xóa giảng viên {id}.";
        return RedirectToAction("Index");
    }

    // Tạo tài khoản đăng nhập vai trò Giảng viên và gắn vào giảng viên
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoTaiKhoan(string id)
    {
        var giangVien = _context.GiangVien_CT(id);
        if (giangVien == null)
        {
            return NotFound();
        }
        // UserId trỏ tới tài khoản không còn tồn tại (vd dữ liệu mẫu) thì coi như chưa có
        if (await LayTenTaiKhoanAsync(giangVien.UserId) != null)
        {
            TempData["Loi"] = $"Giảng viên {id} đã có tài khoản.";
            return RedirectToAction("Edit", new { id });
        }
        if (string.IsNullOrWhiteSpace(giangVien.Email))
        {
            TempData["Loi"] = "Giảng viên chưa có email, nhập email trước rồi mới tạo tài khoản (mật khẩu ban đầu là email).";
            return RedirectToAction("Edit", new { id });
        }

        // Tên đăng nhập = MaGV, mật khẩu ban đầu = email giảng viên (phải đổi ở lần đăng nhập đầu)
        var user = new IdentityUser();
        user.UserName = giangVien.MaGV;
        user.Email = giangVien.Email;
        user.EmailConfirmed = true;
        var ketQua = await _userManager.CreateAsync(user);
        if (!ketQua.Succeeded)
        {
            TempData["Loi"] = string.Join(" ", ketQua.Errors.Select(e => e.Description));
            return RedirectToAction("Edit", new { id });
        }
        await MatKhauMacDinh.DatVeEmailAsync(_userManager, user, giangVien.Email);
        await _userManager.AddToRoleAsync(user, VaiTro.GiangVien);
        _context.GiangVien_GanTaiKhoan(giangVien.MaGV, user.Id);

        TempData["ThongBao"] = $"Đã tạo tài khoản {giangVien.MaGV}. Mật khẩu ban đầu là email giảng viên.";
        return RedirectToAction("Edit", new { id });
    }

    // Trả về tên đăng nhập của tài khoản, null nếu chưa có tài khoản
    private async Task<string?> LayTenTaiKhoanAsync(string? userId)
    {
        if (userId == null)
        {
            return null;
        }
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return null;
        }
        return user.UserName;
    }
}
