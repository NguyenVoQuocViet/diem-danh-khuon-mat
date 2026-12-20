using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Face;
using WebDiemDanhKhuonMat.Helpers;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models;
using WebDiemDanhKhuonMat.Models.Entities;
using WebDiemDanhKhuonMat.Models.ViewModels;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Controllers;

// Buổi học, điểm danh, sửa tay và thống kê chuyên cần.
// Admin làm được trên mọi lớp; Giảng viên chỉ trên lớp mình dạy.
[Authorize(Roles = VaiTro.Admin + "," + VaiTro.GiangVien)]
public class DiemDanhController : Controller
{
    private readonly AppDbContext _db;
    private readonly IFaceRecognitionClient _nhanDien;
    private readonly MaHoaVector _maHoa;
    private readonly BoPhieuKhungHinh _boPhieu;

    public DiemDanhController(AppDbContext db, IFaceRecognitionClient nhanDien, MaHoaVector maHoa, BoPhieuKhungHinh boPhieu)
    {
        _db = db;
        _nhanDien = nhanDien;
        _maHoa = maHoa;
        _boPhieu = boPhieu;
    }

    // ---------- Danh sách buổi học của lớp ----------

    public IActionResult Lop(string id)
    {
        var lop = LayLopDuocPhep(id);
        if (lop == null)
        {
            return Forbid();
        }

        var vm = new DiemDanhLopViewModel();
        vm.Lop = lop;
        vm.Buois = _db.BuoiHoc_DS(id);

        // Điền sẵn form tạo buổi: hôm nay, giờ giống buổi gần nhất
        vm.TaoBuoi.MaLHP = id;
        vm.TaoBuoi.Ngay = DateOnly.FromDateTime(DateTime.Today);
        vm.TaoBuoi.GioBatDau = new TimeOnly(7, 0);
        if (vm.Buois.Count > 0)
        {
            vm.TaoBuoi.GioBatDau = vm.Buois[0].GioBatDau;
            vm.TaoBuoi.SoPhutTre = vm.Buois[0].SoPhutTre;
        }
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult TaoBuoi(TaoBuoiHocViewModel vm)
    {
        if (LayLopDuocPhep(vm.MaLHP) == null)
        {
            return Forbid();
        }
        if (!ModelState.IsValid)
        {
            TempData["Loi"] = "Ngày, giờ bắt đầu hoặc số phút trễ không hợp lệ.";
            return RedirectToAction("Lop", new { id = vm.MaLHP });
        }

        string? loi = ChayVaBatLoi(() => _db.BuoiHoc_Them(vm.ToEntity()));
        if (loi != null)
        {
            TempData["Loi"] = loi;
        }
        else
        {
            TempData["ThongBao"] = $"Đã tạo buổi ngày {vm.Ngay:dd/MM/yyyy} lúc {vm.GioBatDau:HH:mm}.";
        }
        return RedirectToAction("Lop", new { id = vm.MaLHP });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult MoBuoi(int id)
    {
        if (!DuocPhepVoiBuoi(id))
        {
            return Forbid();
        }
        string? loi = ChayVaBatLoi(() => _db.BuoiHoc_Mo(id));
        BaoKetQua(loi, "Đã mở buổi học. Có thể bắt đầu điểm danh.");
        return RedirectToAction("Buoi", new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult KetThucBuoi(int id)
    {
        if (!DuocPhepVoiBuoi(id))
        {
            return Forbid();
        }
        string? loi = _db.BuoiHoc_KetThuc(id);
        BaoKetQua(loi, "Đã kết thúc buổi. Sinh viên chưa điểm danh được ghi Vắng.");
        return RedirectToAction("Buoi", new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult XoaBuoi(int id)
    {
        var buoi = _db.BuoiHoc_CT(id);
        if (buoi == null || LayLopDuocPhep(buoi.MaLHP) == null)
        {
            return Forbid();
        }
        string maLHP = buoi.MaLHP;
        string? loi = ChayVaBatLoi(() => _db.BuoiHoc_Xoa(id));
        BaoKetQua(loi, "Đã xóa buổi học.");
        return RedirectToAction("Lop", new { id = maLHP });
    }

    // ---------- Điểm danh một buổi ----------

    public IActionResult Buoi(int id, string? loc)
    {
        var buoi = _db.BuoiHoc_CT(id);
        if (buoi == null)
        {
            return NotFound();
        }
        var lop = LayLopDuocPhep(buoi.MaLHP);
        if (lop == null)
        {
            return Forbid();
        }

        var vm = new DiemDanhBuoiViewModel();
        vm.Lop = lop;
        vm.Buoi = buoi;
        vm.DanhSach = _db.DiemDanh_DS(id);
        vm.LichSu = _db.LichSuChinhSua_DS(id);
        vm.Loc = loc;

        // Kết quả lần nhận diện ảnh vừa rồi (do action NhanDienAnh gửi qua TempData)
        object? ketQuaCu = TempData["KetQuaNhanDien"];
        if (ketQuaCu != null)
        {
            vm.KetQuaNhanDien = JsonSerializer.Deserialize<List<KetQuaKhuonMatDto>>(ketQuaCu.ToString()!);
        }
        return View(vm);
    }

    // Sửa tay trạng thái một sinh viên (bắt buộc có lý do)
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Sua(int id, string maSV, string trangThai, string? lyDo, string? loc)
    {
        if (!DuocPhepVoiBuoi(id))
        {
            return Forbid();
        }
        string? loi = ChayVaBatLoi(() => _db.DiemDanh_Sua(id, maSV, trangThai, NguoiDangNhap(), (lyDo ?? "").Trim()));
        BaoKetQua(loi, $"Đã cập nhật {maSV}: {TrangThaiDiemDanh.TenHienThi(trangThai)}.");
        return RedirectToAction("Buoi", new { id, loc });
    }

    // Duyệt nhanh một SV "Cần xác nhận": chấp nhận -> Có mặt, bác bỏ -> Vắng
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Duyet(int id, string maSV, bool chapNhan, string? loc)
    {
        if (!DuocPhepVoiBuoi(id))
        {
            return Forbid();
        }
        string trangThai;
        string lyDo;
        if (chapNhan)
        {
            trangThai = TrangThaiDiemDanh.CoMat;
            lyDo = "Duyệt kết quả nhận diện: xác nhận đúng sinh viên";
        }
        else
        {
            trangThai = TrangThaiDiemDanh.Vang;
            lyDo = "Duyệt kết quả nhận diện: không phải sinh viên này";
        }
        string? loi = ChayVaBatLoi(() => _db.DiemDanh_Sua(id, maSV, trangThai, NguoiDangNhap(), lyDo));
        BaoKetQua(loi, chapNhan ? $"Đã xác nhận {maSV} có mặt." : $"Đã bác bỏ, {maSV} ghi Vắng.");
        return RedirectToAction("Buoi", new { id, loc });
    }

    // ---------- Điểm danh từ một ảnh ----------

    // Nhận diện mọi khuôn mặt trong ảnh, so với vector mẫu của SV trong lớp, rồi để thủ tục
    // sp_XuLyKetQuaNhanDien quyết định: ghi Có mặt/Trễ, ghi Cần xác nhận, hay bỏ qua.
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(6_000_000)]
    public async Task<IActionResult> NhanDienAnh(int id, IFormFile? anh)
    {
        if (!DuocPhepVoiBuoi(id))
        {
            return Forbid();
        }
        var buoi = _db.BuoiHoc_CT(id)!;
        if (buoi.TrangThai != TrangThaiBuoi.DangMo)
        {
            TempData["Loi"] = "Chỉ điểm danh được khi buổi học đang mở.";
            return RedirectToAction("Buoi", new { id });
        }
        if (anh == null || anh.Length == 0 || (anh.ContentType != "image/jpeg" && anh.ContentType != "image/png"))
        {
            TempData["Loi"] = "Chọn một ảnh JPEG hoặc PNG.";
            return RedirectToAction("Buoi", new { id });
        }

        // 1. Vector mẫu của lớp
        int soVectorLoi;
        var vectorTheoSV = LayVectorLop(buoi.MaLHP, out soVectorLoi);
        if (vectorTheoSV.Count == 0)
        {
            TempData["Loi"] = "Chưa có sinh viên nào trong lớp đăng ký khuôn mặt.";
            return RedirectToAction("Buoi", new { id });
        }

        // 2. Trích khuôn mặt (ảnh chỉ nằm trong bộ nhớ)
        var ketQuaAI = await TrichKhuonMatAsync(anh, CheDoNhanDien.DiemDanh);
        if (ketQuaAI.Loi != null)
        {
            TempData["Loi"] = ketQuaAI.Loi;
            return RedirectToAction("Buoi", new { id });
        }

        // 3. So khớp từng khuôn mặt với các sinh viên
        var dsKetQua = SoKhopCacKhuonMat(ketQuaAI.KhuonMats, vectorTheoSV);

        // 4. Ảnh tĩnh chỉ có 1 khung hình: coi như đủ k/n khung (quyết định trong CLAUDE.md mục 6),
        //    nên gửi SoKhungKhop = k_khung; thủ tục chỉ còn xét T_cao và delta.
        int soKhungKhop = (int)_db.CauHinh_So("k_khung");
        foreach (var kq in dsKetQua)
        {
            if (kq.MaSV == null)
            {
                continue;   // trùng người: đã đánh dấu trong SoKhopCacKhuonMat
            }
            try
            {
                kq.KetQua = _db.DiemDanh_XuLyNhanDien(id, kq.MaSV,
                    (decimal)Math.Round(kq.Top1, 4), (decimal)Math.Round(kq.Top2, 4), soKhungKhop);
                if (kq.KetQua == "BoQua")
                {
                    kq.GhiChu = "Không giống sinh viên nào trong lớp đủ mức.";
                    kq.MaSV = null;
                    kq.HoTen = null;
                }
            }
            catch (SqlException ex)
            {
                kq.KetQua = "Loi";
                kq.GhiChu = ex.Message;
            }
        }

        TempData["KetQuaNhanDien"] = JsonSerializer.Serialize(dsKetQua);
        int soGhiNhan = dsKetQua.Count(k => k.KetQua == "GhiNhanTuDong");
        int soCanXacNhan = dsKetQua.Count(k => k.KetQua == "CanXacNhan");
        string thongBao = "Tìm thấy " + dsKetQua.Count + " khuôn mặt: ghi nhận " + soGhiNhan + ", cần xác nhận " + soCanXacNhan + ".";
        if (soVectorLoi > 0)
        {
            thongBao += " Có " + soVectorLoi + " vector mẫu không giải mã được (sai khóa?), đã bỏ qua.";
        }
        TempData["ThongBao"] = thongBao;
        return RedirectToAction("Buoi", new { id });
    }

    // ---------- Điểm danh bằng camera (bỏ phiếu k/n khung hình) ----------
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(6_000_000)]
    public async Task<IActionResult> NhanDienKhung(int id, IFormFile? khung, bool batDau)
    {
        if (!DuocPhepVoiBuoi(id))
        {
            return Forbid();
        }
        var buoi = _db.BuoiHoc_CT(id)!;
        if (buoi.TrangThai != TrangThaiBuoi.DangMo)
        {
            return Json(new { loi = "Buổi học không còn mở.", dung = true });
        }
        if (khung == null || khung.Length == 0)
        {
            return Json(new { loi = "Không nhận được khung hình." });
        }
        if (batDau)
        {
            _boPhieu.BatDau(id);
        }

        int soVectorLoi;
        var vectorTheoSV = LayVectorLop(buoi.MaLHP, out soVectorLoi);
        if (vectorTheoSV.Count == 0)
        {
            return Json(new { loi = "Chưa có sinh viên nào trong lớp đăng ký khuôn mặt.", dung = true });
        }
        var ketQuaAI = await TrichKhuonMatAsync(khung, CheDoNhanDien.Camera);
        if (ketQuaAI.Loi != null)
        {
            return Json(new { loi = ketQuaAI.Loi });
        }
        var khungNay = SoKhopCacKhuonMat(ketQuaAI.KhuonMats, vectorTheoSV);

        // Ngưỡng và k/n đọc từ bảng CauHinh
        double tThap = (double)_db.CauHinh_So("T_thap");
        double tCao = (double)_db.CauHinh_So("T_cao");
        double delta = (double)_db.CauHinh_So("delta");
        int k = (int)_db.CauHinh_So("k_khung");
        int n = (int)_db.CauHinh_So("n_khung");
        var cacKhung = _boPhieu.ThemKhung(id, khungNay, n);

        // Trạng thái điểm danh hiện có của từng SV
        var trangThaiHienTai = new Dictionary<string, string>();
        foreach (var d in _db.DiemDanh_DS(id))
        {
            if (!d.ChuaDiemDanh)
            {
                trangThaiHienTai[d.MaSV] = d.TrangThai;
            }
        }

        // Đếm phiếu cho từng sinh viên xuất hiện trong n khung gần nhất
        var dsSV = new List<string>();
        foreach (var kh in cacKhung)
        {
            foreach (var m in kh)
            {
                if (m.MaSV != null && m.Top1 >= tThap && !dsSV.Contains(m.MaSV))
                {
                    dsSV.Add(m.MaSV);
                }
            }
        }

        var soPhieu = new Dictionary<string, string>();   // MaSV -> "x/k" để hiển thị
        var ghiMoi = new List<string>();
        foreach (string maSV in dsSV)
        {
            var khop = new List<KetQuaKhuonMatDto>();       // khung nhận ra SV (top1 >= T_thap)
            var chacChan = new List<KetQuaKhuonMatDto>();   // khung nhận ra SV chắc chắn
            foreach (var kh in cacKhung)
            {
                foreach (var m in kh)
                {
                    if (m.MaSV == maSV && m.Top1 >= tThap)
                    {
                        khop.Add(m);
                        if (m.Top1 >= tCao && m.Top1 - m.Top2 >= delta)
                        {
                            chacChan.Add(m);
                        }
                    }
                }
            }
            soPhieu[maSV] = chacChan.Count + "/" + k;

            string? hienTai = null;
            if (trangThaiHienTai.ContainsKey(maSV))
            {
                hienTai = trangThaiHienTai[maSV];
            }
            // Đã có mặt / trễ / có phép: không cần làm gì nữa
            if (hienTai == TrangThaiDiemDanh.CoMat || hienTai == TrangThaiDiemDanh.Tre || hienTai == TrangThaiDiemDanh.CoPhep)
            {
                continue;
            }
            // Chưa đủ k khung nhận ra: chờ thêm khung
            if (khop.Count < k)
            {
                continue;
            }
            // Đang Cần xác nhận mà chưa đủ k khung chắc chắn: không có gì mới
            if (hienTai == TrangThaiDiemDanh.CanXacNhan && chacChan.Count < k)
            {
                continue;
            }

            // Điểm đưa vào thủ tục = trung bình các khung (khung chắc chắn nếu đã đủ k)
            var dungDeTinh = khop;
            if (chacChan.Count >= k)
            {
                dungDeTinh = chacChan;
            }
            double top1 = dungDeTinh.Average(m => m.Top1);
            double top2 = dungDeTinh.Average(m => m.Top2);
            try
            {
                string kq = _db.DiemDanh_XuLyNhanDien(id, maSV,
                    (decimal)Math.Round(top1, 4), (decimal)Math.Round(top2, 4), chacChan.Count);
                if (kq != "BoQua")
                {
                    ghiMoi.Add(maSV + " " + TenSinhVien(maSV) + ": " + (kq == "GhiNhanTuDong" ? "đã ghi nhận" : "cần xác nhận"));
                    trangThaiHienTai[maSV] = kq == "GhiNhanTuDong" ? TrangThaiDiemDanh.CoMat : TrangThaiDiemDanh.CanXacNhan;
                }
            }
            catch (SqlException ex)
            {
                ghiMoi.Add(maSV + ": " + ex.Message);
            }
        }

        // Nhãn cho từng khuôn mặt trong khung này
        foreach (var m in khungNay)
        {
            if (m.MaSV == null)
            {
                continue;   // trùng người
            }
            if (m.Top1 < tThap)
            {
                m.KetQua = "BoQua";
                m.MaSV = null;
                m.HoTen = null;
                continue;
            }
            string? hienTai = null;
            if (trangThaiHienTai.ContainsKey(m.MaSV))
            {
                hienTai = trangThaiHienTai[m.MaSV];
            }
            if (hienTai == TrangThaiDiemDanh.CanXacNhan)
            {
                m.KetQua = "CanXacNhan";
            }
            else if (hienTai == TrangThaiDiemDanh.CoMat || hienTai == TrangThaiDiemDanh.Tre || hienTai == TrangThaiDiemDanh.CoPhep)
            {
                m.KetQua = "GhiNhanTuDong";
            }
            else
            {
                m.KetQua = "DangXet";
                m.GhiChu = soPhieu.ContainsKey(m.MaSV) ? soPhieu[m.MaSV] : "";
            }
        }

        return Json(new { khuonMats = khungNay, ghiMoi = ghiMoi, soKhung = cacKhung.Count, n = n });
    }

    // ---------- Hàm dùng chung cho điểm danh bằng ảnh và bằng camera ----------

    // Vector mẫu của các sinh viên trong lớp, đã giải mã, gom theo MaSV
    private Dictionary<string, List<float[]>> LayVectorLop(string maLHP, out int soVectorLoi)
    {
        var vectorTheoSV = new Dictionary<string, List<float[]>>();
        soVectorLoi = 0;
        foreach (var e in _db.Embedding_TheoLop(maLHP))
        {
            try
            {
                float[] v = _maHoa.GiaiMa(e.Vector, e.MaSV);
                if (!vectorTheoSV.ContainsKey(e.MaSV))
                {
                    vectorTheoSV[e.MaSV] = new List<float[]>();
                }
                vectorTheoSV[e.MaSV].Add(v);
            }
            catch (CryptographicException)
            {
                soVectorLoi++;   // sai khóa hoặc dữ liệu bị sửa: bỏ vector này
            }
        }
        return vectorTheoSV;
    }

    // Đọc ảnh vào bộ nhớ (không lưu ra đĩa) và gửi sang dịch vụ nhận diện (chế độ điểm danh hoặc camera)
    private async Task<KetQuaNhanDienDto> TrichKhuonMatAsync(IFormFile anh, string cheDo)
    {
        string anhBase64;
        using (var boNho = new MemoryStream())
        {
            await anh.CopyToAsync(boNho);
            anhBase64 = Convert.ToBase64String(boNho.ToArray());
        }
        decimal doTinCay = _db.CauHinh_So("diem_tin_cay_phat_hien");
        int kichThuoc = (int)_db.CauHinh_So("kich_thuoc_mat_toi_thieu");
        return await _nhanDien.TrichKhuonMatAsync(anhBase64, cheDo, doTinCay, kichThuoc);
    }

    // Với mỗi khuôn mặt: điểm của SV = cosine lớn nhất với các vector mẫu; top1 = SV giống nhất,
    // top2 = điểm SV giống thứ nhì. Xét mặt có top1 cao trước, một SV chỉ nhận cho một mặt.
    private List<KetQuaKhuonMatDto> SoKhopCacKhuonMat(List<KhuonMatDto> khuonMats, Dictionary<string, List<float[]>> vectorTheoSV)
    {
        var dsKetQua = new List<KetQuaKhuonMatDto>();
        for (int i = 0; i < khuonMats.Count; i++)
        {
            var mat = khuonMats[i];
            var kq = new KetQuaKhuonMatDto();
            kq.SoThuTu = i + 1;
            kq.Bbox = mat.Bbox;
            kq.Top1 = -1;
            kq.Top2 = -1;
            foreach (var cap in vectorTheoSV)
            {
                double diem = SoKhopKhuonMat.DiemSinhVien(mat.Vector, cap.Value);
                if (diem > kq.Top1)
                {
                    kq.Top2 = kq.Top1;
                    kq.Top1 = diem;
                    kq.MaSV = cap.Key;
                }
                else if (diem > kq.Top2)
                {
                    kq.Top2 = diem;
                }
            }
            if (kq.Top2 < 0)
            {
                kq.Top2 = 0;   // lớp chỉ có 1 SV đăng ký khuôn mặt
            }
            dsKetQua.Add(kq);
        }

        var daNhan = new List<string>();
        foreach (var kq in dsKetQua.OrderByDescending(k => k.Top1))
        {
            if (kq.MaSV == null)
            {
                continue;
            }
            if (daNhan.Contains(kq.MaSV))
            {
                kq.KetQua = "TrungNguoi";
                kq.GhiChu = "Giống " + kq.MaSV + " nhưng sinh viên này đã được nhận ở khuôn mặt khác.";
                kq.MaSV = null;
                continue;
            }
            daNhan.Add(kq.MaSV);
            kq.HoTen = TenSinhVien(kq.MaSV);
        }
        return dsKetQua;
    }

    private string TenSinhVien(string maSV)
    {
        var sv = _db.SinhVien_CT(maSV);
        if (sv == null)
        {
            return "";
        }
        return sv.HoTen;
    }

    // ---------- Thống kê chuyên cần ----------
    public IActionResult ThongKe(string id)
    {
        var lop = LayLopDuocPhep(id);
        if (lop == null)
        {
            return Forbid();
        }
        var vm = new ThongKeLopViewModel();
        vm.Lop = lop;
        vm.DanhSach = _db.DiemDanh_ThongKe(id);
        return View(vm);
    }

    // ---------- Hàm phụ ----------

    // Trả về thông tin lớp nếu người đang đăng nhập được thao tác trên lớp đó, ngược lại trả về null
    private LopHocPhan? LayLopDuocPhep(string maLHP)
    {
        var lop = _db.LopHocPhan_CT(maLHP);
        if (lop == null)
        {
            return null;
        }
        if (User.IsInRole(VaiTro.Admin))
        {
            return lop;
        }
        var giangVien = _db.GiangVien_TheoTaiKhoan(User.FindFirstValue(ClaimTypes.NameIdentifier));
        if (giangVien != null && giangVien.MaGV == lop.MaGV)
        {
            return lop;
        }
        return null;
    }

    private bool DuocPhepVoiBuoi(int maBuoi)
    {
        var buoi = _db.BuoiHoc_CT(maBuoi);
        if (buoi == null)
        {
            return false;
        }
        return LayLopDuocPhep(buoi.MaLHP) != null;
    }

    private string NguoiDangNhap()
    {
        return User.Identity?.Name ?? "(không rõ)";
    }

    // Gọi một hàm thủ tục; thủ tục THROW thì trả về câu báo lỗi, chạy được thì trả về null
    private string? ChayVaBatLoi(Func<int> goiThuTuc)
    {
        try
        {
            goiThuTuc();
            return null;
        }
        catch (SqlException ex)
        {
            return ex.Message;
        }
    }

    private void BaoKetQua(string? loi, string thongBaoThanhCong)
    {
        if (loi != null)
        {
            TempData["Loi"] = loi;
        }
        else
        {
            TempData["ThongBao"] = thongBaoThanhCong;
        }
    }
}
