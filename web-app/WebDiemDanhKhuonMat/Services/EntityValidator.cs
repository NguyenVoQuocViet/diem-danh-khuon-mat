using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhKhuonMat.Services;

/// <summary>Tiện ích dùng chung cho các service.</summary>
internal static class EntityValidator
{
    /// <summary>Kiểm tra Data Annotation trên entity ([StringLength], [Range], [AllowedValues]...).</summary>
    public static void Validate(object entity)
    {
        var loi = new List<ValidationResult>();
        if (!Validator.TryValidateObject(entity, new ValidationContext(entity), loi, validateAllProperties: true))
            throw new NghiepVuException(string.Join("; ", loi.Select(l => l.ErrorMessage)));
    }

    /// <summary>Lỗi THROW 5xxxx do stored procedure ném ra.</summary>
    public static bool LaLoiStoredProc(SqlException ex) => ex.Number is >= 50000 and < 51000;

    /// <summary>Vi phạm FK (547) khi xóa bản ghi còn dữ liệu liên quan.</summary>
    public static bool LaLoiKhoaNgoai(DbUpdateException ex) => ex.InnerException is SqlException { Number: 547 };

    /// <summary>Trùng khóa chính / unique (2627, 2601).</summary>
    public static bool LaLoiTrungKhoa(DbUpdateException ex) => ex.InnerException is SqlException { Number: 2627 or 2601 };
}
