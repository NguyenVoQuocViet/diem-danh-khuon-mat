using System.Security.Cryptography;
using System.Text;
using WebDiemDanhKhuonMat.Models.Dtos;

namespace WebDiemDanhKhuonMat.Face;

// Giả lập dịch vụ nhận diện, để thử web khi không chạy Python / không có camera.
// Mỗi ảnh coi như có đúng 1 khuôn mặt; vector sinh từ nội dung ảnh,
// nên cùng một ảnh luôn ra cùng một vector (đăng ký bằng ảnh A rồi điểm danh bằng ảnh A sẽ khớp).
public class MockFaceClient : IFaceRecognitionClient
{
    public Task<bool> KiemTraAsync()
    {
        return Task.FromResult(true);
    }

    public Task<KetQuaNhanDienDto> TrichKhuonMatAsync(string anhBase64, string cheDo, decimal doTinCayToiThieu, int kichThuocMatToiThieu)
    {
        var ketQua = new KetQuaNhanDienDto();
        if (string.IsNullOrWhiteSpace(anhBase64))
        {
            ketQua.Loi = "Ảnh rỗng.";
            return Task.FromResult(ketQua);
        }

        var mat = new KhuonMatDto();
        mat.Bbox = new List<int> { 100, 80, 160, 160 };
        mat.Confidence = 0.99;
        mat.Quality.Score = 0.95;
        mat.Vector = TaoVector(anhBase64);
        ketQua.KhuonMats.Add(mat);
        return Task.FromResult(ketQua);
    }

    // Vector 512 chiều lấy từ mã băm SHA-256 của ảnh, chuẩn hóa độ dài = 1 như ArcFace
    private static float[] TaoVector(string anhBase64)
    {
        byte[] hat = SHA256.HashData(Encoding.UTF8.GetBytes(anhBase64));
        var ngauNhien = new Random(BitConverter.ToInt32(hat, 0));

        float[] vector = new float[512];
        double tongBinhPhuong = 0;
        for (int i = 0; i < vector.Length; i++)
        {
            vector[i] = (float)(ngauNhien.NextDouble() * 2 - 1);
            tongBinhPhuong += vector[i] * vector[i];
        }
        float doDai = (float)Math.Sqrt(tongBinhPhuong);
        for (int i = 0; i < vector.Length; i++)
        {
            vector[i] = vector[i] / doDai;
        }
        return vector;
    }
}
