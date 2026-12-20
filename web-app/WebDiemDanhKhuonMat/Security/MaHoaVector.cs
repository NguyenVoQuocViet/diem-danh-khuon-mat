using System.Security.Cryptography;
using System.Text;

namespace WebDiemDanhKhuonMat.Security;

// Mã hóa vector khuôn mặt bằng AES-256 (chế độ GCM)
public class MaHoaVector
{
    public const string KhoaCauHinh = "MaHoaVector:Khoa";

    private const int DoDaiNonce = 12;
    private const int DoDaiTag = 16;

    private readonly byte[]? _khoa;

    public MaHoaVector(IConfiguration cauHinh)
    {
        string? khoaBase64 = cauHinh[KhoaCauHinh];
        if (!string.IsNullOrWhiteSpace(khoaBase64))
        {
            _khoa = Convert.FromBase64String(khoaBase64);
            if (_khoa.Length != 32)
            {
                throw new InvalidOperationException("Khóa " + KhoaCauHinh + " phải dài đúng 32 byte (AES-256).");
            }
        }
    }

    public byte[] MaHoa(float[] vector, string maSV)
    {
        byte[] khoa = LayKhoa();

        // float[] -> byte[] (mỗi số 4 byte)
        byte[] banRo = new byte[vector.Length * 4];
        Buffer.BlockCopy(vector, 0, banRo, 0, banRo.Length);

        byte[] nonce = RandomNumberGenerator.GetBytes(DoDaiNonce);
        byte[] tag = new byte[DoDaiTag];
        byte[] banMa = new byte[banRo.Length];

        using (var aes = new AesGcm(khoa, DoDaiTag))
        {
            aes.Encrypt(nonce, banRo, banMa, tag, Encoding.UTF8.GetBytes(maSV));
        }

        // Ghép nonce + tag + bản mã thành một mảng để lưu vào 1 cột
        byte[] ketQua = new byte[DoDaiNonce + DoDaiTag + banMa.Length];
        Buffer.BlockCopy(nonce, 0, ketQua, 0, DoDaiNonce);
        Buffer.BlockCopy(tag, 0, ketQua, DoDaiNonce, DoDaiTag);
        Buffer.BlockCopy(banMa, 0, ketQua, DoDaiNonce + DoDaiTag, banMa.Length);
        return ketQua;
    }

    public float[] GiaiMa(byte[] duLieu, string maSV)
    {
        byte[] khoa = LayKhoa();
        if (duLieu.Length <= DoDaiNonce + DoDaiTag)
        {
            throw new CryptographicException("Dữ liệu vector không hợp lệ.");
        }

        // Tách lại nonce, tag, bản mã
        byte[] nonce = new byte[DoDaiNonce];
        byte[] tag = new byte[DoDaiTag];
        byte[] banMa = new byte[duLieu.Length - DoDaiNonce - DoDaiTag];
        Buffer.BlockCopy(duLieu, 0, nonce, 0, DoDaiNonce);
        Buffer.BlockCopy(duLieu, DoDaiNonce, tag, 0, DoDaiTag);
        Buffer.BlockCopy(duLieu, DoDaiNonce + DoDaiTag, banMa, 0, banMa.Length);

        byte[] banRo = new byte[banMa.Length];
        using (var aes = new AesGcm(khoa, DoDaiTag))
        {
            // Sai khóa, dữ liệu bị sửa, hoặc sai MaSV -> ném CryptographicException
            aes.Decrypt(nonce, banMa, tag, banRo, Encoding.UTF8.GetBytes(maSV));
        }

        float[] vector = new float[banRo.Length / 4];
        Buffer.BlockCopy(banRo, 0, vector, 0, banRo.Length);
        return vector;
    }

    private byte[] LayKhoa()
    {
        if (_khoa == null)
        {
            throw new InvalidOperationException("Chưa cấu hình khóa mã hóa vector (" + KhoaCauHinh +
                "). Chạy: dotnet user-secrets set \"" + KhoaCauHinh + "\" <khóa base64 32 byte>");
        }
        return _khoa;
    }
}
