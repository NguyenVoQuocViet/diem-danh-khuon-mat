using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhKhuonMat.Models.Entities;

// Thuộc tính thêm cho trang web, KHÔNG có cột trong CSDL ([NotMapped]).
// Viết ở file riêng để chạy lại lệnh scaffold không bị mất.

public partial class LopHocPhan
{
    [NotMapped]
    public int SoSinhVien { get; set; }
}

public partial class GiangVien
{
    [NotMapped]
    public int SoLop { get; set; }

    [NotMapped]
    public string? TaiKhoan { get; set; }   // tên đăng nhập, lấy từ bảng AspNetUsers
}

public partial class SinhVien
{
    [NotMapped]
    public int SoAnhMau { get; set; }   // số vector khuôn mặt đã đăng ký
}
