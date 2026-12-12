using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Services;

public class SinhVienImportService : ISinhVienImportService
{
    public const int SoDongToiDa = 5000;

    private static readonly string[] CotBatBuoc = ["MaSV", "HoTen", "Email"];
    private static readonly string[] CotTuyChon = ["MaLop", "NgaySinh"];
    private static readonly string[] DinhDangNgay = ["dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd"];
    private static readonly EmailAddressAttribute KiemTraEmail = new();

    private readonly AppDbContext _db;

    public SinhVienImportService(AppDbContext db) => _db = db;

    public byte[] TaoFileMau()
    {
        using var wb = new XLWorkbook();

        var ws = wb.AddWorksheet("SinhVien");
        string[] tieuDe = [.. CotBatBuoc, .. CotTuyChon];
        for (var i = 0; i < tieuDe.Length; i++)
            ws.Cell(1, i + 1).Value = tieuDe[i];
        ws.Row(1).Style.Font.Bold = true;
        ws.Column(1).Style.NumberFormat.Format = "@"; // MaSV dạng chữ, giữ số 0 đầu
        ws.Column(5).Style.NumberFormat.Format = "dd/mm/yyyy";
        ws.Columns(1, 5).Width = 22;
        ws.SheetView.FreezeRows(1);

        var hd = wb.AddWorksheet("HuongDan");
        object[][] dong =
        [
            ["Cột", "Bắt buộc", "Quy tắc", "Ví dụ"],
            ["MaSV", "Có", "Tối đa 10 ký tự, chỉ chữ/số; không trùng trong file và trong hệ thống", "66134520"],
            ["HoTen", "Có", "Tối đa 100 ký tự", "Nguyễn Văn A"],
            ["Email", "Có", "Email hợp lệ, tối đa 100 ký tự; không trùng", "a.nv@ntu.edu.vn"],
            ["MaLop", "Không", "Tối đa 20 ký tự", "66.CNPM"],
            ["NgaySinh", "Không", "Ô ngày Excel hoặc dd/MM/yyyy", "15/03/2006"],
        ];
        for (var r = 0; r < dong.Length; r++)
            for (var c = 0; c < dong[r].Length; c++)
                hd.Cell(r + 1, c + 1).Value = dong[r][c]?.ToString();
        hd.Row(1).Style.Font.Bold = true;
        hd.Cell(8, 1).Value = "Dữ liệu nhập ở sheet SinhVien, dòng 1 là tiêu đề. Dòng trống bị bỏ qua. Dòng lỗi không được chèn; các dòng hợp lệ vẫn được chèn.";
        hd.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<KetQuaImportDto> ImportAsync(Stream file, CancellationToken ct = default)
    {
        XLWorkbook wb;
        try { wb = new XLWorkbook(file); }
        catch (Exception ex) { throw new NghiepVuException("Không đọc được file. Hãy dùng file .xlsx (tải file mẫu).", ex); }

        using (wb)
        {
            var ws = wb.Worksheets.First();
            var cot = DocTieuDe(ws);
            var kq = new KetQuaImportDto();

            var dongDuLieu = ws.RowsUsed().Where(r => r.RowNumber() > 1).ToList();
            if (dongDuLieu.Count > SoDongToiDa)
                throw new NghiepVuException($"File có {dongDuLieu.Count} dòng, tối đa {SoDongToiDa} dòng mỗi lần.");

            // 1) Đọc + kiểm tra định dạng từng dòng
            var ungVien = new List<(int Dong, SinhVien Sv)>();
            var maTrongFile = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var emailTrongFile = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var row in dongDuLieu)
            {
                var soDong = row.RowNumber();
                var maSV = DocChuoi(row, cot, "MaSV");
                var hoTen = DocChuoi(row, cot, "HoTen");
                var email = DocChuoi(row, cot, "Email");
                var maLop = DocChuoi(row, cot, "MaLop");
                var oNgay = cot.TryGetValue("NgaySinh", out var cn) ? row.Cell(cn) : null;

                if (maSV is null && hoTen is null && email is null && maLop is null && (oNgay is null || oNgay.Value.IsBlank))
                    continue; // dòng trống
                kq.TongSoDong++;

                var loi = new List<string>();
                if (maSV is null) loi.Add("thiếu MaSV");
                else if (maSV.Length > 10) loi.Add("MaSV quá 10 ký tự");
                else if (!maSV.All(char.IsAsciiLetterOrDigit)) loi.Add("MaSV chỉ gồm chữ/số");

                if (hoTen is null) loi.Add("thiếu HoTen");
                else if (hoTen.Length > 100) loi.Add("HoTen quá 100 ký tự");

                if (email is null) loi.Add("thiếu Email");
                else if (email.Length > 100 || !KiemTraEmail.IsValid(email)) loi.Add("Email không hợp lệ");

                if (maLop is { Length: > 20 }) loi.Add("MaLop quá 20 ký tự");

                DateOnly? ngaySinh = null;
                if (oNgay is not null && !oNgay.Value.IsBlank)
                {
                    ngaySinh = DocNgay(oNgay);
                    if (ngaySinh is null) loi.Add("NgaySinh không đúng định dạng dd/MM/yyyy");
                }

                if (maSV is not null)
                {
                    if (maTrongFile.TryGetValue(maSV, out var d)) loi.Add($"trùng MaSV với dòng {d}");
                    else maTrongFile[maSV] = soDong;
                }
                if (email is not null)
                {
                    if (emailTrongFile.TryGetValue(email, out var d)) loi.Add($"trùng Email với dòng {d}");
                    else emailTrongFile[email] = soDong;
                }

                if (loi.Count > 0)
                {
                    kq.Loi.Add(new LoiDongImport(soDong, maSV, VietHoaDau(string.Join("; ", loi))));
                    continue;
                }

                ungVien.Add((soDong, new SinhVien
                {
                    MaSV = maSV!, HoTen = hoTen!, Email = email!, MaLop = maLop, NgaySinh = ngaySinh,
                    DongYSinhTrac = false,
                }));
            }

            // 2) Kiểm tra trùng với dữ liệu đã có trong CSDL
            var maCanKiem = ungVien.Select(u => u.Sv.MaSV).ToList();
            var emailCanKiem = ungVien.Select(u => u.Sv.Email).ToList();
            var maDaCo = (await _db.SinhViens.Where(s => maCanKiem.Contains(s.MaSV)).Select(s => s.MaSV).ToListAsync(ct))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var emailDaCo = (await _db.SinhViens.Where(s => emailCanKiem.Contains(s.Email)).Select(s => s.Email).ToListAsync(ct))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var hopLe = new List<SinhVien>();
            foreach (var (soDong, sv) in ungVien)
            {
                var loi = new List<string>();
                if (maDaCo.Contains(sv.MaSV)) loi.Add("MaSV đã tồn tại trong hệ thống");
                if (emailDaCo.Contains(sv.Email)) loi.Add("Email đã được dùng trong hệ thống");
                if (loi.Count > 0) kq.Loi.Add(new LoiDongImport(soDong, sv.MaSV, string.Join("; ", loi)));
                else hopLe.Add(sv);
            }

            // 3) Chèn các dòng hợp lệ trong một transaction: lỗi giữa chừng thì không chèn dòng nào
            if (hopLe.Count > 0)
            {
                await using var tx = await _db.Database.BeginTransactionAsync(ct);
                _db.SinhViens.AddRange(hopLe);
                await _db.LuuAsync(ct, khiTrungKhoa: "Dữ liệu vừa bị thay đổi đồng thời (trùng MaSV/Email). Không dòng nào được chèn, hãy import lại.");
                await tx.CommitAsync(ct);
                kq.MaSVDaChen.AddRange(hopLe.Select(s => s.MaSV));
            }

            kq.Loi.Sort((a, b) => a.Dong.CompareTo(b.Dong));
            return kq;
        }
    }

    private static Dictionary<string, int> DocTieuDe(IXLWorksheet ws)
    {
        var hang = ws.Row(1);
        var cot = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var tenChuan = CotBatBuoc.Concat(CotTuyChon).ToDictionary(ChuanHoaTen, t => t);

        foreach (var cell in hang.CellsUsed())
        {
            var ten = ChuanHoaTen(cell.GetFormattedString());
            if (tenChuan.TryGetValue(ten, out var chuan) && !cot.ContainsKey(chuan))
                cot[chuan] = cell.Address.ColumnNumber;
        }

        var thieu = CotBatBuoc.Where(c => !cot.ContainsKey(c)).ToList();
        if (thieu.Count > 0)
            throw new NghiepVuException($"Dòng 1 thiếu cột: {string.Join(", ", thieu)}. Hãy dùng file mẫu.");
        return cot;
    }

    // "Mã SV", "ma_sv", "MASV" → "masv"
    private static string ChuanHoaTen(string s)
    {
        var sb = new StringBuilder();
        foreach (var ch in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            if (ch is 'đ' or 'Đ') sb.Append('d');
            else if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
        }
        return sb.ToString();
    }

    private static string? DocChuoi(IXLRow row, Dictionary<string, int> cot, string ten)
    {
        if (!cot.TryGetValue(ten, out var c)) return null;
        var v = row.Cell(c).Value;
        var s = v.IsBlank ? null
              : v.IsNumber ? v.GetNumber().ToString("0.##########", CultureInfo.InvariantCulture) // MaSV gõ dạng số
              : row.Cell(c).GetFormattedString();
        s = s?.Trim();
        return string.IsNullOrEmpty(s) ? null : s;
    }

    private static DateOnly? DocNgay(IXLCell cell)
    {
        var v = cell.Value;
        if (v.IsDateTime) return DateOnly.FromDateTime(v.GetDateTime());
        if (v.IsNumber)
        {
            try { return DateOnly.FromDateTime(DateTime.FromOADate(v.GetNumber())); }
            catch (ArgumentException) { return null; }
        }
        var s = cell.GetFormattedString().Trim();
        return DateOnly.TryParseExact(s, DinhDangNgay, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
    }

    private static string VietHoaDau(string s) => s.Length == 0 ? s : char.ToUpper(s[0]) + s[1..];
}
