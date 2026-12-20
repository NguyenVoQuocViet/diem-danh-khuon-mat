using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Face;
using WebDiemDanhKhuonMat.Helpers;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Controllers;

[Authorize(Roles = VaiTro.Admin)]
public class SinhVienController : Controller
{
    private const long KichThuocFileToiDa = 5 * 1024 * 1024;   // 5 MB

    private const long KichThuocAnhToiDa = 5 * 1024 * 1024;    // 5 MB mỗi ảnh khuôn mặt

    private readonly AppDbContext _context;
    private readonly IFaceRecognitionClient _nhanDien;
    private readonly MaHoaVector _maHoa;

    public SinhVienController(AppDbContext db, IFaceRecognitionClient nhanDien, MaHoaVector maHoa)
    {
        _context = db;
        _nhanDien = nhanDien;
        _maHoa = maHoa;
    }

    // GET: SinhVien
    public IActionResult Index(string? q, string? maLop, int trang = 1)
    {
        // Danh sách lớp sinh hoạt cho ô lọc (lấy từ toàn bộ sinh viên)
        var dsMaLop = _context.SinhVien_DS(null, null)
            .Where(s => s.MaLop != null)
            .Select(s => s.MaLop!)
            .Distinct()
            .OrderBy(m => m)
            .ToList();
        ViewData["DsMaLop"] = dsMaLop;

        var ds = _context.SinhVien_DS(q, maLop);
        var kq = PagedResult<SinhVien>.Tao(ds, trang, 20, q);
        kq.BoLoc["maLop"] = maLop;   // giữ bộ lọc khi chuyển trang

        // Số ảnh khuôn mặt đã đăng ký của từng sinh viên trên trang
        foreach (var sv in kq.Items)
        {
            sv.SoAnhMau = _context.Embedding_DS(sv.MaSV).Count;
        }
        ViewBag.SoAnhToiDa = (int)_context.CauHinh_So("so_vector_mau");
        return View(kq);
    }

    // GET: SinhVien/Create
    public IActionResult Create()
    {
        return View("Form", new SinhVienFormViewModel());
    }

    // POST: SinhVien/Create
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(SinhVienFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", vm);
        }
        try
        {
            _context.SinhVien_Them(vm.ToEntity());
            TempData["ThongBao"] = $"Đã thêm sinh viên {vm.MaSV}.";
            return RedirectToAction("Index");
        }
        catch (SqlException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Form", vm);
        }
    }

    // GET: SinhVien/Edit/5
    public IActionResult Edit(string id)
    {
        var sinhVien = _context.SinhVien_CT(id);
        if (sinhVien == null)
        {
            return NotFound();
        }
        return View("Form", SinhVienFormViewModel.From(sinhVien));
    }

    // POST: SinhVien/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(string id, SinhVienFormViewModel vm)
    {
        vm.MaSV = id;
        vm.LaSua = true;
        if (!ModelState.IsValid)
        {
            return View("Form", vm);
        }
        try
        {
            _context.SinhVien_Sua(vm.ToEntity());
            TempData["ThongBao"] = $"Đã cập nhật sinh viên {id}.";
            return RedirectToAction("Index");
        }
        catch (SqlException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Form", vm);
        }
    }

    // POST: SinhVien/Delete/5
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete(string id)
    {
        try
        {
            _context.SinhVien_Xoa(id);
            TempData["ThongBao"] = $"Đã xóa sinh viên {id}.";
        }
        catch (SqlException ex)
        {
            TempData["Loi"] = ex.Message;
        }
        return RedirectToAction("Index");
    }

    // ---------- Nhập sinh viên từ Excel ----------

    public IActionResult Import()
    {
        return View(new ImportSinhVienViewModel());
    }

    public IActionResult TaiFileMau()
    {
        return File(ExcelSinhVien.TaoFileMau(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "mau_import_sinh_vien.xlsx");
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(KichThuocFileToiDa + 64 * 1024)]
    public IActionResult Import(IFormFile? file)
    {
        var vm = new ImportSinhVienViewModel();
        vm.TenFile = file?.FileName;

        if (file == null || file.Length == 0)
        {
            ModelState.AddModelError("", "Chọn file .xlsx để import.");
            return View(vm);
        }
        if (Path.GetExtension(file.FileName).ToLower() != ".xlsx")
        {
            ModelState.AddModelError("", "Chỉ nhận file .xlsx.");
            return View(vm);
        }
        if (file.Length > KichThuocFileToiDa)
        {
            ModelState.AddModelError("", "File vượt quá 5 MB.");
            return View(vm);
        }

        // Đọc thẳng từ file tải lên, không lưu file ra đĩa
        var ketQua = new KetQuaImportDto();
        var cacDong = new List<DongExcelSinhVien>();
        using (var stream = file.OpenReadStream())
        {
            string? loi = ExcelSinhVien.DocFile(stream, cacDong, ketQua);
            if (loi != null)
            {
                ModelState.AddModelError("", loi);
                return View(vm);
            }
        }

        // Thêm từng dòng hợp lệ; dòng bị thủ tục từ chối (trùng mã, trùng email) thì ghi lỗi rồi làm tiếp
        foreach (var dong in cacDong)
        {
            try
            {
                _context.SinhVien_Them(dong.SinhVien);
                ketQua.MaSVDaChen.Add(dong.SinhVien.MaSV);
            }
            catch (SqlException ex)
            {
                ketQua.Loi.Add(new LoiDongImport(dong.SoDong, dong.SinhVien.MaSV, ex.Message));
            }
        }
        ketQua.Loi.Sort((a, b) => a.Dong.CompareTo(b.Dong));
        vm.KetQua = ketQua;
        return View(vm);
    }

    // ---------- Đăng ký khuôn mặt ----------

    // GET: SinhVien/KhuonMat/5
    public IActionResult KhuonMat(string id)
    {
        var vm = TaoKhuonMatViewModel(id);
        if (vm == null)
        {
            return NotFound();
        }
        return View(vm);
    }

    // POST: SinhVien/KhuonMat/5 - tải lên một hoặc nhiều ảnh, mỗi ảnh có đúng 1 khuôn mặt
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(30_000_000)]
    public async Task<IActionResult> KhuonMat(string id, List<IFormFile> dsAnh)
    {
        var vm = TaoKhuonMatViewModel(id);
        if (vm == null)
        {
            return NotFound();
        }
        if (!vm.SinhVien.DongYSinhTrac)
        {
            TempData["Loi"] = "Sinh viên chưa đồng ý cho dùng dữ liệu khuôn mặt. Sửa thông tin sinh viên trước.";
            return RedirectToAction("KhuonMat", new { id });
        }
        if (dsAnh == null || dsAnh.Count == 0)
        {
            TempData["Loi"] = "Chọn ít nhất một ảnh.";
            return RedirectToAction("KhuonMat", new { id });
        }

        // Ngưỡng đọc từ bảng CauHinh
        decimal doTinCay = _context.CauHinh_So("diem_tin_cay_phat_hien");
        int kichThuoc = (int)_context.CauHinh_So("kich_thuoc_mat_toi_thieu");
        double nguongThap = (double)_context.CauHinh_So("T_thap");

        // Vector đã có của sinh viên, để kiểm tra ảnh mới có cùng một người không
        var vectorDaCo = new List<float[]>();
        foreach (var mau in vm.AnhMau)
        {
            vectorDaCo.Add(_maHoa.GiaiMa(mau.Vector, id));
        }

        foreach (var anh in dsAnh)
        {
            var kq = new KetQuaAnhMau();
            kq.TenFile = anh.FileName;
            vm.KetQua.Add(kq);

            if (anh.Length == 0 || anh.Length > KichThuocAnhToiDa)
            {
                kq.ThongBao = "Ảnh rỗng hoặc lớn hơn 5 MB.";
                continue;
            }
            if (anh.ContentType != "image/jpeg" && anh.ContentType != "image/png")
            {
                kq.ThongBao = "Chỉ nhận ảnh JPEG hoặc PNG.";
                continue;
            }

            // Đọc ảnh vào bộ nhớ, KHÔNG lưu ra đĩa; xong hàm này ảnh bị bỏ đi
            string anhBase64;
            using (var boNho = new MemoryStream())
            {
                await anh.CopyToAsync(boNho);
                anhBase64 = Convert.ToBase64String(boNho.ToArray());
            }

            // Chế độ đăng ký: dịch vụ Python báo lỗi nếu ảnh không có đúng 1 khuôn mặt đạt chuẩn
            var ketQua = await _nhanDien.TrichKhuonMatAsync(anhBase64, CheDoNhanDien.DangKy, doTinCay, kichThuoc);
            if (ketQua.Loi != null)
            {
                kq.ThongBao = ketQua.Loi;
                continue;
            }
            var mat = ketQua.KhuonMats[0];

            // Ảnh mới phải giống các ảnh mẫu trước đó (cùng một người)
            if (vectorDaCo.Count > 0)
            {
                double giongNhat = 0;
                foreach (var v in vectorDaCo)
                {
                    double doGiong = SoKhopKhuonMat.Cosine(mat.Vector, v);
                    if (doGiong > giongNhat)
                    {
                        giongNhat = doGiong;
                    }
                }
                if (giongNhat < nguongThap)
                {
                    kq.ThongBao = "Khuôn mặt không giống các ảnh mẫu đã có (độ giống " + giongNhat.ToString("0.00") +
                        "). Có thể là ảnh của người khác.";
                    continue;
                }
            }

            // Mã hóa AES-256 rồi lưu; thủ tục kiểm tra đồng ý và số ảnh tối đa
            try
            {
                byte[] daMaHoa = _maHoa.MaHoa(mat.Vector, id);
                _context.Embedding_Them(id, daMaHoa, (decimal)mat.Quality.Score);
                vectorDaCo.Add(mat.Vector);
                kq.ThanhCong = true;
                kq.ThongBao = "Đã lưu (quality " + mat.Quality.Score.ToString("0.00") + ").";
            }
            catch (SqlException ex)
            {
                kq.ThongBao = ex.Message;
            }
        }

        // Nạp lại danh sách ảnh mẫu sau khi thêm
        vm.AnhMau = _context.Embedding_DS(id);
        return View(vm);
    }

    // POST: SinhVien/XoaKhuonMat/5 - xóa toàn bộ dữ liệu khuôn mặt (sinh viên yêu cầu, hoặc để đăng ký lại)
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult XoaKhuonMat(string id)
    {
        _context.Embedding_Xoa(id);
        TempData["ThongBao"] = "Đã xóa dữ liệu khuôn mặt của sinh viên " + id + ".";
        return RedirectToAction("KhuonMat", new { id });
    }

    private KhuonMatViewModel? TaoKhuonMatViewModel(string maSV)
    {
        var sv = _context.SinhVien_CT(maSV);
        if (sv == null)
        {
            return null;
        }
        var vm = new KhuonMatViewModel();
        vm.SinhVien = sv;
        vm.AnhMau = _context.Embedding_DS(maSV);
        vm.SoToiDa = (int)_context.CauHinh_So("so_vector_mau");
        return vm;
    }
}
