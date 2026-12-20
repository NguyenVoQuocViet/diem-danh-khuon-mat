using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Data;

// Bảng HocPhan: gọi các thủ tục HocPhan_DS, _CT, _Them, _Sua, _Xoa
public partial class AppDbContext
{
    public List<HocPhan> HocPhan_DS(string? tuKhoa)
    {
        var p = new SqlParameter("@TuKhoa", TuKhoa(tuKhoa));
        return HocPhans.FromSqlRaw("EXEC HocPhan_DS @TuKhoa", p).AsNoTracking().ToList();
    }

    public HocPhan? HocPhan_CT(string maHP)
    {
        var p = new SqlParameter("@MaHP", maHP);
        return HocPhans.FromSqlRaw("EXEC HocPhan_CT @MaHP", p).AsNoTracking().ToList().FirstOrDefault();
    }

    public int HocPhan_Them(HocPhan hp)
    {
        return ChayThuTuc("HocPhan_Them",
            new SqlParameter("@MaHP", hp.MaHP),
            new SqlParameter("@TenHP", hp.TenHP),
            new SqlParameter("@SoTinChi", hp.SoTinChi));
    }

    public int HocPhan_Sua(HocPhan hp)
    {
        return ChayThuTuc("HocPhan_Sua",
            new SqlParameter("@MaHP", hp.MaHP),
            new SqlParameter("@TenHP", hp.TenHP),
            new SqlParameter("@SoTinChi", hp.SoTinChi));
    }

    public int HocPhan_Xoa(string maHP)
    {
        return ChayThuTuc("HocPhan_Xoa", new SqlParameter("@MaHP", maHP));
    }
}
