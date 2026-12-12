using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhKhuonMat.Models.ViewModels;

namespace WebDiemDanhKhuonMat.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<IdentityUser> _signInManager;

    public AccountController(SignInManager<IdentityUser> signInManager) => _signInManager = signInManager;

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new DangNhapViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(DangNhapViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var kq = await _signInManager.PasswordSignInAsync(
            model.Email, model.MatKhau, model.GhiNho, lockoutOnFailure: true);

        if (kq.Succeeded)
        {
            // Chỉ chuyển về URL nội bộ, chống open redirect.
            return Url.IsLocalUrl(model.ReturnUrl)
                ? LocalRedirect(model.ReturnUrl)
                : RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty, kq.IsLockedOut
            ? "Tài khoản tạm khóa do đăng nhập sai nhiều lần. Thử lại sau ít phút."
            : "Email hoặc mật khẩu không đúng.");
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
