using WebDiemDanhKhuonMat.Models.Dtos;

namespace WebDiemDanhKhuonMat.Face;

// Ba chế độ gửi sang dịch vụ nhận diện
public static class CheDoNhanDien
{
    public const string DangKy = "register";      // ảnh phải có đúng 1 khuôn mặt
    public const string DiemDanh = "attendance";  // trả về mọi khuôn mặt trong ảnh
    public const string Camera = "camera";      // khung hình camera: như điểm danh nhưng tìm mặt nhanh hơn
}

// Trích vector khuôn mặt từ ảnh. Có 2 cách làm (đa hình):
//   FaceApiClient  - gọi dịch vụ Python thật (ai-service)
//   MockFaceClient - giả lập, để thử web khi không chạy Python
public interface IFaceRecognitionClient
{
    // Kiểm tra dịch vụ có đang chạy không
    Task<bool> KiemTraAsync();

    // Gửi 1 ảnh (base64), nhận danh sách khuôn mặt kèm vector 512 chiều.
    // Có lỗi (ảnh hỏng, không đúng 1 mặt khi đăng ký, dịch vụ tắt...) thì KetQuaNhanDienDto.Loi khác null.
    Task<KetQuaNhanDienDto> TrichKhuonMatAsync(string anhBase64, string cheDo, decimal doTinCayToiThieu, int kichThuocMatToiThieu);
}
