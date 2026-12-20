using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Data;

// Bảng GiangVien: gọi các thủ tục GiangVien_DS, _CT, _Them, _Sua, _Xoa, _TheoTaiKhoan, _GanTaiKhoan
public partial class AppDbContext
{
    public List<GiangVien> GiangVien_DS(string? tuKhoa)
    {
        var p = new SqlParameter("@TuKhoa", TuKhoa(tuKhoa));
        return GiangViens.FromSqlRaw("EXEC GiangVien_DS @TuKhoa", p).AsNoTracking().ToList();
    }

    public GiangVien? GiangVien_CT(string maGV)
    {
        var p = new SqlParameter("@MaGV", maGV);
        return GiangViens.FromSqlRaw("EXEC GiangVien_CT @MaGV", p).AsNoTracking().ToList().FirstOrDefault();
    }

    // Giảng viên gắn với tài khoản đang đăng nhập (null nếu chưa liên kết)
    public GiangVien? GiangVien_TheoTaiKhoan(string? userId)
    {
        if (userId == null)
        {
            return null;
        }
        var p = new SqlParameter("@UserId", userId);
        return GiangViens.FromSqlRaw("EXEC GiangVien_TheoTaiKhoan @UserId", p).AsNoTracking().ToList().FirstOrDefault();
    }

    public int GiangVien_Them(GiangVien gv)
    {
        return ChayThuTuc("GiangVien_Them",
            new SqlParameter("@MaGV", gv.MaGV),
            new SqlParameter("@HoTen", gv.HoTen),
            new SqlParameter("@Email", GiaTri(gv.Email)),
            new SqlParameter("@MaKhoa", GiaTri(gv.MaKhoa)));
    }

    public int GiangVien_Sua(GiangVien gv)
    {
        return ChayThuTuc("GiangVien_Sua",
            new SqlParameter("@MaGV", gv.MaGV),
            new SqlParameter("@HoTen", gv.HoTen),
            new SqlParameter("@Email", GiaTri(gv.Email)),
            new SqlParameter("@MaKhoa", GiaTri(gv.MaKhoa)));
    }

    public int GiangVien_Xoa(string maGV)
    {
        return ChayThuTuc("GiangVien_Xoa", new SqlParameter("@MaGV", maGV));
    }

    // Gắn tài khoản đăng nhập (AspNetUsers.Id) vào giảng viên
    public int GiangVien_GanTaiKhoan(string maGV, string userId)
    {
        return ChayThuTuc("GiangVien_GanTaiKhoan",
            new SqlParameter("@MaGV", maGV),
            new SqlParameter("@UserId", userId));
    }
}
