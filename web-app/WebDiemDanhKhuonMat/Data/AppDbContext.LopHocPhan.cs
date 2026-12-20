using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Data;

// Bảng LopHocPhan và DangKyHoc (ghi danh): gọi các thủ tục LopHocPhan_*, DangKyHoc_*
public partial class AppDbContext
{
    // maGV khác null: chỉ lấy lớp của giảng viên đó
    public List<LopHocPhan> LopHocPhan_DS(string? tuKhoa, string? hocKy, string? maGV)
    {
        var p = new[]
        {
            new SqlParameter("@TuKhoa", TuKhoa(tuKhoa)),
            new SqlParameter("@HocKy", TuKhoa(hocKy)),
            new SqlParameter("@MaGV", TuKhoa(maGV))
        };
        var dsLop = LopHocPhans.FromSqlRaw("EXEC LopHocPhan_DS @TuKhoa, @HocKy, @MaGV", p).AsNoTracking().ToList();

        foreach (var lop in dsLop)
        {
            GanThongTinLop(lop);
        }
        return dsLop;
    }

    public LopHocPhan? LopHocPhan_CT(string maLHP)
    {
        var p = new SqlParameter("@MaLHP", maLHP);
        var lop = LopHocPhans.FromSqlRaw("EXEC LopHocPhan_CT @MaLHP", p).AsNoTracking().ToList().FirstOrDefault();
        if (lop == null)
        {
            return null;
        }
        GanThongTinLop(lop);
        return lop;
    }

    // Gán học phần, giảng viên, phòng (theo khóa ngoại) và sĩ số để trang web hiện tên
    private void GanThongTinLop(LopHocPhan lop)
    {
        lop.MaHPNavigation = HocPhan_CT(lop.MaHP)!;
        lop.MaGVNavigation = GiangVien_CT(lop.MaGV)!;
        if (lop.MaPhong != null)
        {
            lop.MaPhongNavigation = Phong_CT(lop.MaPhong);
        }
        lop.SoSinhVien = DangKyHoc_DS(lop.MaLHP).Count;
    }

    public int LopHocPhan_Them(LopHocPhan lop)
    {
        return ChayThuTuc("LopHocPhan_Them", ThamSoLop(lop));
    }

    public int LopHocPhan_Sua(LopHocPhan lop)
    {
        return ChayThuTuc("LopHocPhan_Sua", ThamSoLop(lop));
    }

    public int LopHocPhan_Xoa(string maLHP)
    {
        return ChayThuTuc("LopHocPhan_Xoa", new SqlParameter("@MaLHP", maLHP));
    }

    private SqlParameter[] ThamSoLop(LopHocPhan lop)
    {
        return new[]
        {
            new SqlParameter("@MaLHP", lop.MaLHP),
            new SqlParameter("@MaHP", lop.MaHP),
            new SqlParameter("@MaGV", lop.MaGV),
            new SqlParameter("@MaPhong", GiaTri(lop.MaPhong)),
            new SqlParameter("@HocKy", lop.HocKy),
            new SqlParameter("@Thu", lop.Thu),
            new SqlParameter("@TietBatDau", lop.TietBatDau),
            new SqlParameter("@SoTiet", lop.SoTiet)
        };
    }

    // ---------- Ghi danh ----------

    // Sinh viên đã ghi danh vào lớp
    public List<SinhVien> DangKyHoc_DS(string maLHP)
    {
        var p = new SqlParameter("@MaLHP", maLHP);
        return SinhViens.FromSqlRaw("EXEC DangKyHoc_DS @MaLHP", p).AsNoTracking().ToList();
    }

    public int DangKyHoc_Them(string maLHP, string maSV)
    {
        return ChayThuTuc("DangKyHoc_Them",
            new SqlParameter("@MaLHP", maLHP),
            new SqlParameter("@MaSV", maSV));
    }

    public int DangKyHoc_Xoa(string maLHP, string maSV)
    {
        return ChayThuTuc("DangKyHoc_Xoa",
            new SqlParameter("@MaLHP", maLHP),
            new SqlParameter("@MaSV", maSV));
    }
}
