using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Models;
using WebDiemDanhKhuonMat.Models.Dtos;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Data;

// Buổi học, điểm danh, lịch sử chỉnh sửa, cấu hình.
// Nghiệp vụ điểm danh nằm trong thủ tục: sp_MoBuoiHoc, sp_KetThucBuoiHoc, sp_SuaDiemDanh,
// sp_XuLyKetQuaNhanDien, sp_LayDanhSachDiemDanh, sp_ThongKeChuyenCan.
public partial class AppDbContext
{
    // ---------- Buổi học ----------

    // Các buổi của lớp, kèm số SV theo từng trạng thái (thủ tục trả cột đếm nên dùng DTO)
    public List<BuoiHocTomTatDto> BuoiHoc_DS(string maLHP)
    {
        return Database.SqlQueryRaw<BuoiHocTomTatDto>("EXEC BuoiHoc_DS @MaLHP",
            new SqlParameter("@MaLHP", maLHP)).ToList();
    }

    public BuoiHoc? BuoiHoc_CT(int maBuoi)
    {
        var p = new SqlParameter("@MaBuoi", maBuoi);
        return BuoiHocs.FromSqlRaw("EXEC BuoiHoc_CT @MaBuoi", p).AsNoTracking().ToList().FirstOrDefault();
    }

    public int BuoiHoc_Them(BuoiHoc buoi)
    {
        return ChayThuTuc("BuoiHoc_Them",
            new SqlParameter("@MaLHP", buoi.MaLHP),
            new SqlParameter("@Ngay", buoi.Ngay.ToDateTime(TimeOnly.MinValue)),
            new SqlParameter("@GioBatDau", buoi.GioBatDau.ToTimeSpan()),
            new SqlParameter("@SoPhutTre", buoi.SoPhutTre));
    }

    public int BuoiHoc_Xoa(int maBuoi)
    {
        return ChayThuTuc("BuoiHoc_Xoa", new SqlParameter("@MaBuoi", maBuoi));
    }

    public int BuoiHoc_Mo(int maBuoi)
    {
        return ChayThuTuc("sp_MoBuoiHoc", new SqlParameter("@MaBuoi", maBuoi));
    }

    // sp_KetThucBuoiHoc không kiểm tra trạng thái nên kiểm tra trước,
    // để không ghi Vắng cả lớp cho một buổi chưa mở. Trả về câu báo lỗi, null nếu thành công.
    public string? BuoiHoc_KetThuc(int maBuoi)
    {
        var buoi = BuoiHoc_CT(maBuoi);
        if (buoi == null || buoi.TrangThai != TrangThaiBuoi.DangMo)
        {
            return "Chỉ kết thúc được buổi học đang mở.";
        }
        ChayThuTuc("sp_KetThucBuoiHoc", new SqlParameter("@MaBuoi", maBuoi));
        return null;
    }

    // ---------- Điểm danh ----------

    public List<DiemDanhBuoiDto> DiemDanh_DS(int maBuoi)
    {
        return Database.SqlQueryRaw<DiemDanhBuoiDto>("EXEC sp_LayDanhSachDiemDanh @MaBuoi",
            new SqlParameter("@MaBuoi", maBuoi)).ToList();
    }

    public List<ThongKeChuyenCanDto> DiemDanh_ThongKe(string maLHP)
    {
        return Database.SqlQueryRaw<ThongKeChuyenCanDto>("EXEC sp_ThongKeChuyenCan @MaLHP",
            new SqlParameter("@MaLHP", maLHP)).ToList();
    }

    // Sửa tay: thủ tục tự kiểm tra và ghi lịch sử (người sửa, lý do)
    public int DiemDanh_Sua(int maBuoi, string maSV, string trangThai, string nguoiSua, string lyDo)
    {
        return ChayThuTuc("sp_SuaDiemDanh",
            new SqlParameter("@MaBuoi", maBuoi),
            new SqlParameter("@MaSV", maSV),
            new SqlParameter("@TrangThai", trangThai),
            new SqlParameter("@NguoiSua", nguoiSua),
            new SqlParameter("@LyDo", lyDo));
    }

    // Kết quả nhận diện từ camera. Trả về "BoQua", "GhiNhanTuDong" hoặc "CanXacNhan".
    public string DiemDanh_XuLyNhanDien(int maBuoi, string maSV, decimal top1, decimal top2, int soKhungKhop)
    {
        var ketQua = Database.SqlQueryRaw<string>(
            "EXEC sp_XuLyKetQuaNhanDien @MaBuoi, @MaSV, @Top1, @Top2, @SoKhungKhop",
            new SqlParameter("@MaBuoi", maBuoi),
            new SqlParameter("@MaSV", maSV),
            new SqlParameter("@Top1", top1),
            new SqlParameter("@Top2", top2),
            new SqlParameter("@SoKhungKhop", soKhungKhop)).ToList();
        return ketQua[0];
    }

    public List<LichSuChinhSuaDto> LichSuChinhSua_DS(int maBuoi)
    {
        return Database.SqlQueryRaw<LichSuChinhSuaDto>("EXEC LichSuChinhSua_DS @MaBuoi",
            new SqlParameter("@MaBuoi", maBuoi)).ToList();
    }

    // ---------- Cấu hình ----------

    public List<CauHinh> CauHinh_DS()
    {
        return CauHinhs.FromSqlRaw("EXEC CauHinh_DS").AsNoTracking().ToList();
    }

    // Lấy một giá trị số trong bảng CauHinh (vd "T_cao", "kich_thuoc_mat_toi_thieu").
    // Ngưỡng không ghi cứng trong code: thiếu khóa thì báo lỗi để người quản trị bổ sung.
    public decimal CauHinh_So(string khoa)
    {
        foreach (var c in CauHinh_DS())
        {
            if (c.Khoa == khoa)
            {
                return decimal.Parse(c.GiaTri, System.Globalization.CultureInfo.InvariantCulture);
            }
        }
        throw new InvalidOperationException("Bảng CauHinh thiếu khóa '" + khoa + "'.");
    }
}
