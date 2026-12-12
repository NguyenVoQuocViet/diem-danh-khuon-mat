using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhKhuonMat.Security;
using WebDiemDanhKhuonMat.Services;

namespace WebDiemDanhKhuonMat.Controllers;

/// <summary>Khu vực quản trị: chỉ Admin.</summary>
[Authorize(Roles = VaiTro.Admin)]
public class QuanTriController : Controller
{
    private readonly IConfigService _config;

    public QuanTriController(IConfigService config) => _config = config;

    public async Task<IActionResult> Index(CancellationToken ct)
        => View(await _config.GetAllAsync(ct));
}
