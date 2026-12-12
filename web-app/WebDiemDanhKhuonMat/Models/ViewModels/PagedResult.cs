namespace WebDiemDanhKhuonMat.Models.ViewModels;

public interface IPagedResult
{
    int Trang { get; }
    int KichThuoc { get; }
    int TongSo { get; }
    int SoTrang { get; }
    string? TuKhoa { get; }
    IDictionary<string, string?> BoLoc { get; }
}

public sealed class PagedResult<T> : IPagedResult
{
    public required IReadOnlyList<T> Items { get; init; }
    public int Trang { get; init; }
    public int KichThuoc { get; init; }
    public int TongSo { get; init; }
    public string? TuKhoa { get; init; }
    public IDictionary<string, string?> BoLoc { get; init; } = new Dictionary<string, string?>();
    public int SoTrang => Math.Max(1, (int)Math.Ceiling(TongSo / (double)KichThuoc));
}
