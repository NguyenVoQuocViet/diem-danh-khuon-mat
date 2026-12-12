namespace WebDiemDanhKhuonMat.Services;

/// <summary>Tạo tài khoản đăng nhập và liên kết với bản ghi nghiệp vụ qua UserId.</summary>
public interface ITaiKhoanService
{
    /// <summary>Tạo user role GiangVien rồi ghi GiangVien.UserId. Trả về UserId.</summary>
    Task<string> TaoTaiKhoanGiangVienAsync(string maGV, string email, string matKhau, CancellationToken ct = default);

    /// <summary>Gắn một user có sẵn vào giảng viên (ghi GiangVien.UserId) và bảo đảm có role GiangVien.</summary>
    Task LienKetGiangVienAsync(string maGV, string userId, CancellationToken ct = default);
}
