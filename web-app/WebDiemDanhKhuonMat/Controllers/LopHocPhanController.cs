using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Controllers;

[Authorize(Roles = VaiTro.Admin)]
public class LopHocPhanController : Controller
{
    private readonly AppDbContext _context;

    public LopHocPhanController(AppDbContext context)
    {
        _context = context;
    }

    // GET: LopHocPhan
    public IActionResult Index(string? q, string? hocKy, int trang = 1)
    {
        // Các học kỳ đang có, cho ô lọc
        ViewData["DsHocKy"] = _context.LopHocPhan_DS(null, null, null)
            .Select(l => l.HocKy)
            .Distinct()
            .OrderByDescending(h => h)
            .ToList();

        var ds = _context.LopHocPhan_DS(q, hocKy, null);
        var kq = PagedResult<LopHocPhan>.Tao(ds, trang, 10, q);
        kq.BoLoc["hocKy"] = hocKy;
        return View(kq);
    }

    // GET: LopHocPhan/Create
    public IActionResult Create()
    {
        var vm = new LopHocPhanFormViewModel();
        vm.HocKy = $"{DateTime.Now.Year}.1";
        NapDanhSachChon();
        return View("Form", vm);
    }

    // POST: LopHocPhan/Create
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(LopHocPhanFormViewModel vm)
    {
        if (ModelState.IsValid)
        {
            try
            {
                _context.LopHocPhan_Them(vm.ToEntity());
                TempData["ThongBao"] = $"Đã thêm lớp học phần {vm.MaLHP}.";
                return RedirectToAction("ChiTiet", new { id = vm.MaLHP });
            }
            catch (SqlException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }
        NapDanhSachChon();
        return View("Form", vm);
    }

    // GET: LopHocPhan/Edit/5
    public IActionResult Edit(string id)
    {
        var lop = _context.LopHocPhan_CT(id);
        if (lop == null)
        {
            return NotFound();
        }
        NapDanhSachChon();
        return View("Form", LopHocPhanFormViewModel.From(lop));
    }

    // POST: LopHocPhan/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(string id, LopHocPhanFormViewModel vm)
    {
        vm.MaLHP = id;
        vm.LaSua = true;
        if (ModelState.IsValid)
        {
            try
            {
                _context.LopHocPhan_Sua(vm.ToEntity());
                TempData["ThongBao"] = $"Đã cập nhật lớp học phần {id}.";
                return RedirectToAction("ChiTiet", new { id });
            }
            catch (SqlException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }
        NapDanhSachChon();
        return View("Form", vm);
    }

    // POST: LopHocPhan/Delete/5
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete(string id)
    {
        try
        {
            _context.LopHocPhan_Xoa(id);
            TempData["ThongBao"] = $"Đã xóa lớp học phần {id}.";
        }
        catch (SqlException ex)
        {
            TempData["Loi"] = ex.Message;
        }
        return RedirectToAction("Index");
    }

    // Trang chi tiết lớp: danh sách sinh viên + ô ghi danh
    public IActionResult ChiTiet(string id)
    {
        var lop = _context.LopHocPhan_CT(id);
        if (lop == null)
        {
            return NotFound();
        }
        var vm = new LopHocPhanChiTietViewModel();
        vm.Lop = lop;
        vm.SinhViens = _context.DangKyHoc_DS(id);
        vm.ChoPhepGhiDanh = true;
        return View(vm);
    }

    // Ghi danh nhiều SV: các mã cách nhau bởi dấu phẩy, khoảng trắng hoặc xuống dòng
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult GhiDanh(string id, string? danhSachMaSV)
    {
        char[] dauCach = { ',', ';', ' ', '\n', '\r', '\t' };
        var dsMaSV = (danhSachMaSV ?? "").Split(dauCach, StringSplitOptions.RemoveEmptyEntries).Distinct().ToList();
        if (dsMaSV.Count == 0)
        {
            TempData["Loi"] = "Nhập ít nhất một mã sinh viên.";
            return RedirectToAction("ChiTiet", new { id });
        }

        var kq = new GhiDanhKetQuaDto();
        foreach (string maSV in dsMaSV)
        {
            try
            {
                _context.DangKyHoc_Them(id, maSV);
                kq.DaThem.Add(maSV);
            }
            catch (SqlException ex)
            {
                // Số lỗi do thủ tục DangKyHoc_Them THROW
                if (ex.Number == 50049)
                {
                    kq.DaCoTrongLop.Add(maSV);
                }
                else
                {
                    kq.KhongTonTai.Add(maSV);
                }
            }
        }

        if (kq.DaThem.Count > 0)
        {
            TempData["ThongBao"] = $"Đã ghi danh {kq.DaThem.Count} sinh viên: {string.Join(", ", kq.DaThem)}.";
        }
        string canhBao = "";
        if (kq.DaCoTrongLop.Count > 0)
        {
            canhBao += $"Đã có trong lớp: {string.Join(", ", kq.DaCoTrongLop)}. ";
        }
        if (kq.KhongTonTai.Count > 0)
        {
            canhBao += $"Không tồn tại: {string.Join(", ", kq.KhongTonTai)}.";
        }
        if (canhBao != "")
        {
            TempData["Loi"] = canhBao;
        }
        return RedirectToAction("ChiTiet", new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult HuyGhiDanh(string id, string maSV)
    {
        try
        {
            _context.DangKyHoc_Xoa(id, maSV);
            TempData["ThongBao"] = $"Đã hủy ghi danh {maSV}.";
        }
        catch (SqlException ex)
        {
            TempData["Loi"] = ex.Message;
        }
        return RedirectToAction("ChiTiet", new { id });
    }

    // Danh sách cho các ô chọn học phần, giảng viên, phòng trên form (khóa ngoại)
    private void NapDanhSachChon()
    {
        var dsHocPhan = _context.HocPhan_DS(null)
            .Select(h => new { h.MaHP, Ten = h.MaHP + " — " + h.TenHP });
        ViewBag.HocPhans = new SelectList(dsHocPhan, "MaHP", "Ten");

        var dsGiangVien = _context.GiangVien_DS(null)
            .Select(g => new { g.MaGV, Ten = g.HoTen + " (" + g.MaGV + ")" });
        ViewBag.GiangViens = new SelectList(dsGiangVien, "MaGV", "Ten");

        var dsPhong = _context.Phong_DS(null)
            .Select(p => new { p.MaPhong, Ten = p.TenPhong + " · " + p.SucChua + " chỗ" });
        ViewBag.Phongs = new SelectList(dsPhong, "MaPhong", "Ten");
    }
}
