namespace WebDiemDanhKhuonMat.Services;

/// <summary>Vi phạm quy tắc nghiệp vụ (validate, hoặc lỗi THROW 5xxxx từ stored procedure).</summary>
public class NghiepVuException : Exception
{
    public NghiepVuException(string message) : base(message) { }
    public NghiepVuException(string message, Exception inner) : base(message, inner) { }
}
