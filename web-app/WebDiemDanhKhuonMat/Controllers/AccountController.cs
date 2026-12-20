using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Controllers;

// Đăng nhập, đăng xuất, đổi mật khẩu, quên mật khẩu
public class AccountController : Controller
{
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly AppDbContext _db;

    public AccountController(SignInManager<IdentityUser> signInManager, UserManager<IdentityUser> userManager, AppDbContext db)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _db = db;
    }

    // ---------- Đăng nhập / đăng xuất ----------

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity != null && User.Identity.IsAuthenticated)
        {
            return RedirectToAction("Index", "Home");
        }
        var model = new DangNhapViewModel();
        model.ReturnUrl = returnUrl;
        return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(DangNhapViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Tên đăng nhập là MaGV / MaSV / admin (không phân biệt hoa thường)
        var ketQua = await _signInManager.PasswordSignInAsync(
            model.TenDangNhap.Trim(), model.MatKhau, model.GhiNho, lockoutOnFailure: true);

        if (ketQua.Succeeded)
        {
            // Chỉ chuyển về địa chỉ trong trang web, chống chuyển hướng sang trang lạ
            if (Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }
            return RedirectToAction("Index", "Home");
        }

        if (ketQua.IsLockedOut)
        {
            ModelState.AddModelError("", "Tài khoản tạm khóa do đăng nhập sai nhiều lần. Thử lại sau ít phút.");
        }
        else
        {
            ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Login");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // ---------- Đổi mật khẩu (đã đăng nhập) ----------

    [HttpGet]
    public IActionResult DoiMatKhau()
    {
        return View(new DoiMatKhauViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiMatKhau(DoiMatKhauViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return RedirectToAction("Login");
        }

        var ketQua = await _userManager.ChangePasswordAsync(user, model.MatKhauCu, model.MatKhauMoi);
        if (!ketQua.Succeeded)
        {
            foreach (var loi in ketQua.Errors)
            {
                ModelState.AddModelError("", loi.Description);
            }
            return View(model);
        }

        // Bỏ dấu "phải đổi mật khẩu" (nếu có)
        var cacClaim = await _userManager.GetClaimsAsync(user);
        foreach (var claim in cacClaim)
        {
            if (claim.Type == MatKhauMacDinh.PhaiDoiMatKhau)
            {
                await _userManager.RemoveClaimAsync(user, claim);
            }
        }

        // Đổi mật khẩu làm phiên đăng nhập cũ hết hiệu lực: đăng nhập lại ngay để không bị đá ra
        await _signInManager.RefreshSignInAsync(user);
        TempData["ThongBao"] = "Đã đổi mật khẩu.";
        return RedirectToAction("Index", "Home");
    }

    // ---------- Quên mật khẩu (giảng viên) ----------
    // Nhập MaGV -> mật khẩu được đặt lại thành email của giảng viên đó, đăng nhập xong phải đổi ngay.

    [HttpGet]
    [AllowAnonymous]
    public IActionResult QuenMatKhau()
    {
        return View(new QuenMatKhauViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuenMatKhau(QuenMatKhauViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var giangVien = _db.GiangVien_CT(model.MaGV.Trim());
        IdentityUser? user = null;
        if (giangVien != null && giangVien.UserId != null)
        {
            user = await _userManager.FindByIdAsync(giangVien.UserId);
        }

        if (giangVien == null || user == null)
        {
            ModelState.AddModelError("", "Mã giảng viên không đúng hoặc giảng viên chưa có tài khoản. Liên hệ quản trị viên.");
            return View(model);
        }
        if (string.IsNullOrWhiteSpace(giangVien.Email))
        {
            ModelState.AddModelError("", "Giảng viên chưa có email trong hệ thống. Liên hệ quản trị viên.");
            return View(model);
        }

        await MatKhauMacDinh.DatVeEmailAsync(_userManager, user, giangVien.Email);
        TempData["ThongBao"] = "Đã đặt lại mật khẩu thành email giảng viên (viết thường). Đăng nhập rồi đổi mật khẩu mới.";
        return RedirectToAction("Login");
    }
}
