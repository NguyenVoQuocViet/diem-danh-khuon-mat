namespace WebDiemDanhKhuonMat.Models.ViewModels;

// Thông tin chung của một trang danh sách, dùng cho partial _PhanTrang.cshtml
public interface IPagedResult
{
    int Trang { get; }
    int SoTrang { get; }
    int TongSo { get; }
    int KichThuoc { get; }
    string? TuKhoa { get; }
    Dictionary<string, string?> BoLoc { get; }
}

// Một trang dữ liệu: danh sách các dòng + số trang, từ khóa tìm kiếm
public class PagedResult<T> : IPagedResult
{
    public List<T> Items { get; set; } = new List<T>();
    public int Trang { get; set; }
    public int KichThuoc { get; set; }
    public int TongSo { get; set; }
    public string? TuKhoa { get; set; }
    public Dictionary<string, string?> BoLoc { get; set; } = new Dictionary<string, string?>();

    public int SoTrang
    {
        get
        {
            int soTrang = (TongSo + KichThuoc - 1) / KichThuoc;
            return soTrang < 1 ? 1 : soTrang;
        }
    }

    // Cắt danh sách đầy đủ thành trang cần xem
    public static PagedResult<T> Tao(List<T> ds, int trang, int kichThuoc, string? tuKhoa)
    {
        var kq = new PagedResult<T>();
        kq.KichThuoc = kichThuoc;
        kq.TuKhoa = tuKhoa;
        kq.TongSo = ds.Count;

        if (trang < 1) trang = 1;
        if (trang > kq.SoTrang) trang = kq.SoTrang;
        kq.Trang = trang;

        kq.Items = ds.Skip((trang - 1) * kichThuoc).Take(kichThuoc).ToList();
        return kq;
    }
}
