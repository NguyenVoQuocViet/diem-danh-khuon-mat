using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Data;

// Bảng SinhVien: gọi các thủ tục SinhVien_DS, _CT, _Them, _Sua, _Xoa
public partial class AppDbContext
{
    public List<SinhVien> SinhVien_DS(string? tuKhoa, string? maLop)
    {
        var p = new[]
        {
            new SqlParameter("@TuKhoa", TuKhoa(tuKhoa)),
            new SqlParameter("@MaLop", TuKhoa(maLop))
        };
        return SinhViens.FromSqlRaw("EXEC SinhVien_DS @TuKhoa, @MaLop", p).AsNoTracking().ToList();
    }

    public SinhVien? SinhVien_CT(string maSV)
    {
        var p = new SqlParameter("@MaSV", maSV);
        return SinhViens.FromSqlRaw("EXEC SinhVien_CT @MaSV", p).AsNoTracking().ToList().FirstOrDefault();
    }

    // Thủ tục tự ghi NgayDongY khi sinh viên đồng ý dùng dữ liệu khuôn mặt
    public int SinhVien_Them(SinhVien sv)
    {
        return ChayThuTuc("SinhVien_Them", ThamSoSinhVien(sv));
    }

    public int SinhVien_Sua(SinhVien sv)
    {
        return ChayThuTuc("SinhVien_Sua", ThamSoSinhVien(sv));
    }

    public int SinhVien_Xoa(string maSV)
    {
        return ChayThuTuc("SinhVien_Xoa", new SqlParameter("@MaSV", maSV));
    }

    // Thêm và sửa dùng cùng một bộ tham số
    private SqlParameter[] ThamSoSinhVien(SinhVien sv)
    {
        object ngaySinh = DBNull.Value;
        if (sv.NgaySinh != null)
        {
            ngaySinh = sv.NgaySinh.Value.ToDateTime(TimeOnly.MinValue);
        }
        return new[]
        {
            new SqlParameter("@MaSV", sv.MaSV),
            new SqlParameter("@HoTen", sv.HoTen),
            new SqlParameter("@NgaySinh", ngaySinh),
            new SqlParameter("@Email", sv.Email),
            new SqlParameter("@MaLop", GiaTri(sv.MaLop)),
            new SqlParameter("@DongYSinhTrac", sv.DongYSinhTrac)
        };
    }
}
