using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Controllers;

[Authorize(Roles = VaiTro.Admin)]
public class PhongController : Controller
{
    private readonly AppDbContext _context;

    public PhongController(AppDbContext context)
    {
        _context = context;
    }

    // GET: Phong
    public IActionResult Index(string? q, int trang = 1)
    {
        var ds = _context.Phong_DS(q);
        return View(PagedResult<Phong>.Tao(ds, trang, 10, q));
    }

    // GET: Phong/Create
    public IActionResult Create()
    {
        return View("Form", new PhongFormViewModel());
    }

    // POST: Phong/Create
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(PhongFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", vm);
        }
        try
        {
            _context.Phong_Them(vm.ToEntity());
            TempData["ThongBao"] = $"Đã thêm phòng {vm.MaPhong}.";
            return RedirectToAction("Index");
        }
        catch (SqlException ex)
        {
            ModelState.AddModelError("", ex.Message);   // câu báo lỗi do thủ tục THROW
            return View("Form", vm);
        }
    }

    // GET: Phong/Edit/5
    public IActionResult Edit(string id)
    {
        var phong = _context.Phong_CT(id);
        if (phong == null)
        {
            return NotFound();
        }
        return View("Form", PhongFormViewModel.From(phong));
    }

    // POST: Phong/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(string id, PhongFormViewModel vm)
    {
        vm.MaPhong = id;
        vm.LaSua = true;
        if (!ModelState.IsValid)
        {
            return View("Form", vm);
        }
        try
        {
            _context.Phong_Sua(vm.ToEntity());
            TempData["ThongBao"] = $"Đã cập nhật phòng {id}.";
            return RedirectToAction("Index");
        }
        catch (SqlException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Form", vm);
        }
    }

    // POST: Phong/Delete/5
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete(string id)
    {
        try
        {
            _context.Phong_Xoa(id);
            TempData["ThongBao"] = $"Đã xóa phòng {id}.";
        }
        catch (SqlException ex)
        {
            TempData["Loi"] = ex.Message;
        }
        return RedirectToAction("Index");
    }
}
