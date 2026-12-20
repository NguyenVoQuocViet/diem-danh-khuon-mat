using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Data;

// Hàm dùng chung để gọi thủ tục thêm / sửa / xóa.
public partial class AppDbContext
{
    // Chạy một thủ tục không trả về dữ liệu, trả về số dòng bị ảnh hưởng.
    // Thủ tục báo lỗi bằng THROW thì hàm này ném SqlException, controller bắt và hiện câu báo lỗi.
    private int ChayThuTuc(string tenThuTuc, params SqlParameter[] thamSo)
    {
        using var cmd = Database.GetDbConnection().CreateCommand();
        cmd.CommandText = tenThuTuc;
        cmd.CommandType = CommandType.StoredProcedure;
        cmd.Parameters.AddRange(thamSo);
        Database.OpenConnection();
        try
        {
            return cmd.ExecuteNonQuery();
        }
        finally
        {
            Database.CloseConnection();
        }
    }

    // SQL không nhận null của C#: giá trị null phải đổi thành DBNull.Value
    private static object GiaTri(object? giaTri)
    {
        if (giaTri == null)
        {
            return DBNull.Value;
        }
        return giaTri;
    }

    // Chuỗi rỗng coi như không lọc (null)
    private static object TuKhoa(string? tuKhoa)
    {
        if (string.IsNullOrWhiteSpace(tuKhoa))
        {
            return DBNull.Value;
        }
        return tuKhoa.Trim();
    }
}
