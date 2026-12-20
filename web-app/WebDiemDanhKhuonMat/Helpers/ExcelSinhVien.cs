using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Helpers;

// Một dòng hợp lệ đọc được từ file Excel
public class DongExcelSinhVien
{
    public int SoDong { get; set; }
    public SinhVien SinhVien { get; set; } = null!;
}

// Tạo file mẫu và đọc file Excel danh sách sinh viên (không đụng tới CSDL).
public static class ExcelSinhVien
{
    public const int SoDongToiDa = 5000;
    private static readonly string[] CacCot = { "MaSV", "HoTen", "Email", "MaLop", "NgaySinh" };
    private static readonly string[] DinhDangNgay = { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" };

    public static byte[] TaoFileMau()
    {
        using var wb = new XLWorkbook();

        var ws = wb.AddWorksheet("SinhVien");
        for (int i = 0; i < CacCot.Length; i++)
        {
            ws.Cell(1, i + 1).Value = CacCot[i];
        }
        ws.Row(1).Style.Font.Bold = true;
        ws.Column(1).Style.NumberFormat.Format = "@";          // MaSV dạng chữ, giữ số 0 ở đầu
        ws.Column(5).Style.NumberFormat.Format = "dd/mm/yyyy";
        ws.Columns(1, 5).Width = 22;

        var hd = wb.AddWorksheet("HuongDan");
        hd.Cell(1, 1).Value = "Cột";      hd.Cell(1, 2).Value = "Bắt buộc"; hd.Cell(1, 3).Value = "Quy tắc";
        hd.Cell(2, 1).Value = "MaSV";     hd.Cell(2, 2).Value = "Có";       hd.Cell(2, 3).Value = "Tối đa 8 ký tự, chỉ chữ/số; không trùng";
        hd.Cell(3, 1).Value = "HoTen";    hd.Cell(3, 2).Value = "Có";       hd.Cell(3, 3).Value = "Tối đa 100 ký tự";
        hd.Cell(4, 1).Value = "Email";    hd.Cell(4, 2).Value = "Có";       hd.Cell(4, 3).Value = "Email hợp lệ, tối đa 100 ký tự; không trùng";
        hd.Cell(5, 1).Value = "MaLop";    hd.Cell(5, 2).Value = "Không";    hd.Cell(5, 3).Value = "Tối đa 20 ký tự";
        hd.Cell(6, 1).Value = "NgaySinh"; hd.Cell(6, 2).Value = "Không";    hd.Cell(6, 3).Value = "Ô ngày Excel hoặc dd/MM/yyyy";
        hd.Cell(8, 1).Value = "Nhập dữ liệu ở sheet SinhVien, dòng 1 là tiêu đề. Dòng lỗi bị bỏ qua, các dòng hợp lệ vẫn được thêm.";
        hd.Row(1).Style.Font.Bold = true;
        hd.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    // Đọc file: dòng hợp lệ cho vào cacDong, dòng sai ghi vào ketQua.Loi.
    // Trả về câu báo lỗi nếu không đọc được cả file, null nếu đọc được.
    public static string? DocFile(Stream file, List<DongExcelSinhVien> cacDong, KetQuaImportDto ketQua)
    {
        XLWorkbook wb;
        try
        {
            wb = new XLWorkbook(file);
        }
        catch
        {
            return "Không đọc được file. Hãy dùng file .xlsx (tải file mẫu).";
        }

        using (wb)
        {
            var ws = wb.Worksheets.First();

            // Tìm cột theo tên ở dòng 1 (chấp nhận "Mã SV", "ma sv", "MASV"...)
            var viTriCot = new Dictionary<string, int>();
            foreach (var o in ws.Row(1).CellsUsed())
            {
                string ten = BoDauVaKhoangTrang(o.GetFormattedString());
                foreach (var cot in CacCot)
                {
                    if (ten == cot.ToLower() && !viTriCot.ContainsKey(cot))
                    {
                        viTriCot[cot] = o.Address.ColumnNumber;
                    }
                }
            }
            if (!viTriCot.ContainsKey("MaSV") || !viTriCot.ContainsKey("HoTen") || !viTriCot.ContainsKey("Email"))
            {
                return "Dòng 1 phải có đủ các cột MaSV, HoTen, Email. Hãy dùng file mẫu.";
            }

            var cacDongExcel = ws.RowsUsed().Where(r => r.RowNumber() > 1).ToList();
            if (cacDongExcel.Count > SoDongToiDa)
            {
                return $"File có {cacDongExcel.Count} dòng, tối đa {SoDongToiDa} dòng mỗi lần.";
            }

            var maDaGap = new Dictionary<string, int>();     // MaSV -> số dòng gặp đầu tiên
            var emailDaGap = new Dictionary<string, int>();
            var kiemTraEmail = new EmailAddressAttribute();

            foreach (var dong in cacDongExcel)
            {
                int soDong = dong.RowNumber();
                string? maSV = DocChu(dong, viTriCot, "MaSV");
                string? hoTen = DocChu(dong, viTriCot, "HoTen");
                string? email = DocChu(dong, viTriCot, "Email");
                string? maLop = DocChu(dong, viTriCot, "MaLop");
                string? chuNgay = DocChu(dong, viTriCot, "NgaySinh");

                if (maSV == null && hoTen == null && email == null && maLop == null && chuNgay == null)
                {
                    continue;   // dòng trống
                }
                ketQua.TongSoDong++;

                var loi = new List<string>();
                if (maSV == null) loi.Add("Thiếu MaSV");
                else if (maSV.Length > 8) loi.Add("MaSV quá 8 ký tự");
                else if (!maSV.All(char.IsAsciiLetterOrDigit)) loi.Add("MaSV chỉ gồm chữ và số");

                if (hoTen == null) loi.Add("Thiếu HoTen");
                else if (hoTen.Length > 100) loi.Add("HoTen quá 100 ký tự");

                if (email == null) loi.Add("Thiếu Email");
                else if (email.Length > 100 || !kiemTraEmail.IsValid(email)) loi.Add("Email không hợp lệ");

                if (maLop != null && maLop.Length > 20) loi.Add("MaLop quá 20 ký tự");

                DateOnly? ngaySinh = null;
                if (chuNgay != null)
                {
                    ngaySinh = DocNgay(dong.Cell(viTriCot["NgaySinh"]));
                    if (ngaySinh == null) loi.Add("NgaySinh không đúng định dạng dd/MM/yyyy");
                }

                // Trùng ngay trong file
                if (maSV != null)
                {
                    string khoa = maSV.ToLower();
                    if (maDaGap.ContainsKey(khoa)) loi.Add($"Trùng MaSV với dòng {maDaGap[khoa]}");
                    else maDaGap[khoa] = soDong;
                }
                if (email != null)
                {
                    string khoa = email.ToLower();
                    if (emailDaGap.ContainsKey(khoa)) loi.Add($"Trùng Email với dòng {emailDaGap[khoa]}");
                    else emailDaGap[khoa] = soDong;
                }

                if (loi.Count > 0)
                {
                    ketQua.Loi.Add(new LoiDongImport(soDong, maSV, string.Join("; ", loi)));
                    continue;
                }

                cacDong.Add(new DongExcelSinhVien
                {
                    SoDong = soDong,
                    SinhVien = new SinhVien
                    {
                        MaSV = maSV!,
                        HoTen = hoTen!,
                        Email = email!,
                        MaLop = maLop,
                        NgaySinh = ngaySinh,
                        DongYSinhTrac = false,
                    },
                });
            }
        }
        return null;
    }

    // Đọc một ô thành chữ; ô trống trả về null. MaSV gõ dạng số (66134520) vẫn đọc đúng.
    private static string? DocChu(IXLRow dong, Dictionary<string, int> viTriCot, string tenCot)
    {
        if (!viTriCot.ContainsKey(tenCot))
        {
            return null;
        }
        var o = dong.Cell(viTriCot[tenCot]);
        if (o.Value.IsBlank)
        {
            return null;
        }
        string chu = o.Value.IsNumber
            ? o.Value.GetNumber().ToString(CultureInfo.InvariantCulture)
            : o.GetFormattedString();
        chu = chu.Trim();
        return chu == "" ? null : chu;
    }

    private static DateOnly? DocNgay(IXLCell o)
    {
        if (o.Value.IsDateTime)
        {
            return DateOnly.FromDateTime(o.Value.GetDateTime());
        }
        if (o.Value.IsNumber)
        {
            try { return DateOnly.FromDateTime(DateTime.FromOADate(o.Value.GetNumber())); }
            catch (ArgumentException) { return null; }
        }
        if (DateOnly.TryParseExact(o.GetFormattedString().Trim(), DinhDangNgay, CultureInfo.InvariantCulture,
                                   DateTimeStyles.None, out DateOnly ngay))
        {
            return ngay;
        }
        return null;
    }

    // "Mã SV" -> "masv"
    private static string BoDauVaKhoangTrang(string chu)
    {
        var sb = new StringBuilder();
        foreach (char c in chu.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (c == 'đ' || c == 'Đ') sb.Append('d');
            else if (char.IsLetterOrDigit(c)) sb.Append(char.ToLower(c));
        }
        return sb.ToString();
    }
}
