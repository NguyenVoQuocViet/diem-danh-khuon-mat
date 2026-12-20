using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Face;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Controllers;

// Khu vực quản trị: chỉ Admin
[Authorize(Roles = VaiTro.Admin)]
public class QuanTriController : Controller
{
    private readonly AppDbContext _db;
    private readonly IFaceRecognitionClient _nhanDien;

    public QuanTriController(AppDbContext db, IFaceRecognitionClient nhanDien)
    {
        _db = db;
        _nhanDien = nhanDien;
    }

    public IActionResult Index()
    {
        return View(_db.CauHinh_DS());
    }

    // Trang thử dịch vụ nhận diện: xem dịch vụ có chạy không, gửi thử 1 ảnh
    public async Task<IActionResult> KiemTraNhanDien()
    {
        var vm = new KiemTraNhanDienViewModel();
        vm.DichVuDangChay = await _nhanDien.KiemTraAsync();
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(6_000_000)]
    public async Task<IActionResult> KiemTraNhanDien(IFormFile? anh)
    {
        var vm = new KiemTraNhanDienViewModel();
        vm.DichVuDangChay = await _nhanDien.KiemTraAsync();
        if (anh == null || anh.Length == 0)
        {
            vm.Loi = "Chọn một ảnh JPEG hoặc PNG.";
            return View(vm);
        }

        // Đọc ảnh vào bộ nhớ rồi đổi sang base64; KHÔNG lưu ảnh ra đĩa
        string anhBase64;
        using (var boNho = new MemoryStream())
        {
            await anh.CopyToAsync(boNho);
            anhBase64 = Convert.ToBase64String(boNho.ToArray());
        }

        // Ngưỡng phát hiện đọc từ bảng CauHinh
        decimal doTinCay = _db.CauHinh_So("diem_tin_cay_phat_hien");
        int kichThuoc = (int)_db.CauHinh_So("kich_thuoc_mat_toi_thieu");

        var ketQua = await _nhanDien.TrichKhuonMatAsync(anhBase64, CheDoNhanDien.DiemDanh, doTinCay, kichThuoc);
        vm.Loi = ketQua.Loi;
        vm.KhuonMats = ketQua.KhuonMats;
        vm.DaGui = true;
        vm.TenAnh = anh.FileName;
        return View(vm);
    }
}
