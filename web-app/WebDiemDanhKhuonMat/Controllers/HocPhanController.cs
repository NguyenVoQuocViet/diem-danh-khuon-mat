using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Controllers;

[Authorize(Roles = VaiTro.Admin)]
public class HocPhanController : Controller
{
    private readonly AppDbContext _context;

    public HocPhanController(AppDbContext context)
    {
        _context = context;
    }

    // GET: HocPhan
    public IActionResult Index(string? q, int trang = 1)
    {
        var ds = _context.HocPhan_DS(q);
        return View(PagedResult<HocPhan>.Tao(ds, trang, 10, q));
    }

    // GET: HocPhan/Create
    public IActionResult Create()
    {
        return View("Form", new HocPhanFormViewModel());
    }

    // POST: HocPhan/Create
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(HocPhanFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", vm);
        }
        try
        {
            _context.HocPhan_Them(vm.ToEntity());
            TempData["ThongBao"] = $"Đã thêm học phần {vm.MaHP}.";
            return RedirectToAction("Index");
        }
        catch (SqlException ex)
        {
            ModelState.AddModelError("", ex.Message);   // câu báo lỗi do thủ tục THROW
            return View("Form", vm);
        }
    }

    // GET: HocPhan/Edit/5
    public IActionResult Edit(string id)
    {
        var hocPhan = _context.HocPhan_CT(id);
        if (hocPhan == null)
        {
            return NotFound();
        }
        return View("Form", HocPhanFormViewModel.From(hocPhan));
    }

    // POST: HocPhan/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(string id, HocPhanFormViewModel vm)
    {
        vm.MaHP = id;
        vm.LaSua = true;
        if (!ModelState.IsValid)
        {
            return View("Form", vm);
        }
        try
        {
            _context.HocPhan_Sua(vm.ToEntity());
            TempData["ThongBao"] = $"Đã cập nhật học phần {id}.";
            return RedirectToAction("Index");
        }
        catch (SqlException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Form", vm);
        }
    }

    // POST: HocPhan/Delete/5
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete(string id)
    {
        try
        {
            _context.HocPhan_Xoa(id);
            TempData["ThongBao"] = $"Đã xóa học phần {id}.";
        }
        catch (SqlException ex)
        {
            TempData["Loi"] = ex.Message;
        }
        return RedirectToAction("Index");
    }
}
