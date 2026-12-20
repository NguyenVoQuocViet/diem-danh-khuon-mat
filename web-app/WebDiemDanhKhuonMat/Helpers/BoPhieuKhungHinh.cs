using WebDiemDanhKhuonMat.Models.Dtos;

namespace WebDiemDanhKhuonMat.Helpers;

// Nhớ kết quả nhận diện của các khung hình camera gần nhất, theo từng buổi học,
// để bỏ phiếu k/n khung (một sinh viên phải khớp ở k trong n khung mới được ghi nhận tự động).
// Chỉ lưu kết quả so khớp (MaSV, top1, top2), KHÔNG lưu ảnh hay vector. Nằm trong bộ nhớ,
// khởi động lại web là mất (không sao: lần sau bật camera lại đếm từ đầu).
// Đăng ký Singleton trong Program.cs vì phải sống qua nhiều request.
public class BoPhieuKhungHinh
{
    private readonly object _khoa = new object();
    private readonly Dictionary<int, List<List<KetQuaKhuonMatDto>>> _cacBuoi = new Dictionary<int, List<List<KetQuaKhuonMatDto>>>();

    // Bắt đầu một lượt camera mới: xóa các khung cũ của buổi
    public void BatDau(int maBuoi)
    {
        lock (_khoa)
        {
            _cacBuoi[maBuoi] = new List<List<KetQuaKhuonMatDto>>();
        }
    }

    // Thêm kết quả một khung, chỉ giữ n khung gần nhất; trả về bản sao các khung đang giữ
    public List<List<KetQuaKhuonMatDto>> ThemKhung(int maBuoi, List<KetQuaKhuonMatDto> khung, int n)
    {
        lock (_khoa)
        {
            if (!_cacBuoi.ContainsKey(maBuoi))
            {
                _cacBuoi[maBuoi] = new List<List<KetQuaKhuonMatDto>>();
            }
            var ds = _cacBuoi[maBuoi];
            ds.Add(khung);
            while (ds.Count > n)
            {
                ds.RemoveAt(0);
            }
            return new List<List<KetQuaKhuonMatDto>>(ds);
        }
    }
}
