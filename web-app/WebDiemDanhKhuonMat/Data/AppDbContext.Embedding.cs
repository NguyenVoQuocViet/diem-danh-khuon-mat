using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Data;

// Bảng Embedding: vector khuôn mặt ĐÃ mã hóa (mã hóa / giải mã bằng Security/MaHoaVector,
// hàm ở đây chỉ nhận và trả chuỗi byte, không biết khóa).
public partial class AppDbContext
{
    // Các vector mẫu của một sinh viên
    public List<Embedding> Embedding_DS(string maSV)
    {
        var p = new SqlParameter("@MaSV", maSV);
        return Embeddings.FromSqlRaw("EXEC Embedding_DS @MaSV", p).AsNoTracking().ToList();
    }

    // Vector mẫu của các sinh viên trong lớp (đã đồng ý, đúng phiên bản mô hình) để so khớp khi điểm danh
    public List<Embedding> Embedding_TheoLop(string maLHP)
    {
        var p = new SqlParameter("@MaLHP", maLHP);
        return Embeddings.FromSqlRaw("EXEC Embedding_TheoLop @MaLHP", p).AsNoTracking().ToList();
    }

    // Thủ tục tự kiểm tra: SV tồn tại, đã đồng ý, chưa đủ số ảnh mẫu; tự ghi phiên bản mô hình
    public int Embedding_Them(string maSV, byte[] vectorDaMaHoa, decimal diemChatLuong)
    {
        return ChayThuTuc("Embedding_Them",
            new SqlParameter("@MaSV", maSV),
            new SqlParameter("@Vector", vectorDaMaHoa),
            new SqlParameter("@DiemChatLuong", Math.Round(diemChatLuong, 4)));
    }

    // Xóa toàn bộ dữ liệu khuôn mặt của sinh viên
    public int Embedding_Xoa(string maSV)
    {
        return ChayThuTuc("Embedding_Xoa", new SqlParameter("@MaSV", maSV));
    }
}
