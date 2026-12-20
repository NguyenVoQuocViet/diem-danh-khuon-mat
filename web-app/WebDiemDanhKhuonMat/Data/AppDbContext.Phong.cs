using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Data;

// Bảng Phong: gọi các thủ tục Phong_DS, _CT, _Them, _Sua, _Xoa
public partial class AppDbContext
{
    public List<Phong> Phong_DS(string? tuKhoa)
    {
        var p = new SqlParameter("@TuKhoa", TuKhoa(tuKhoa));
        return Phongs.FromSqlRaw("EXEC Phong_DS @TuKhoa", p).AsNoTracking().ToList();
    }

    public Phong? Phong_CT(string maPhong)
    {
        var p = new SqlParameter("@MaPhong", maPhong);
        return Phongs.FromSqlRaw("EXEC Phong_CT @MaPhong", p).AsNoTracking().ToList().FirstOrDefault();
    }

    public int Phong_Them(Phong phong)
    {
        return ChayThuTuc("Phong_Them",
            new SqlParameter("@MaPhong", phong.MaPhong),
            new SqlParameter("@TenPhong", phong.TenPhong),
            new SqlParameter("@SucChua", phong.SucChua));
    }

    public int Phong_Sua(Phong phong)
    {
        return ChayThuTuc("Phong_Sua",
            new SqlParameter("@MaPhong", phong.MaPhong),
            new SqlParameter("@TenPhong", phong.TenPhong),
            new SqlParameter("@SucChua", phong.SucChua));
    }

    public int Phong_Xoa(string maPhong)
    {
        return ChayThuTuc("Phong_Xoa", new SqlParameter("@MaPhong", maPhong));
    }
}
