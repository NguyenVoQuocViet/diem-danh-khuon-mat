using System.Net.Http.Json;
using System.Text.Json;
using WebDiemDanhKhuonMat.Models.Dtos;

namespace WebDiemDanhKhuonMat.Face;

// Gọi dịch vụ Python (ai-service) qua HTTP/JSON.
// Địa chỉ dịch vụ lấy từ appsettings.json: "DichVuNhanDien:DiaChi".
public class FaceApiClient : IFaceRecognitionClient
{
    private readonly HttpClient _http;

    public FaceApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<bool> KiemTraAsync()
    {
        try
        {
            var phanHoi = await _http.GetAsync("/health");
            return phanHoi.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
    }

    public async Task<KetQuaNhanDienDto> TrichKhuonMatAsync(string anhBase64, string cheDo, decimal doTinCayToiThieu, int kichThuocMatToiThieu)
    {
        var ketQua = new KetQuaNhanDienDto();

        // Tên trường phải đúng như main.py của dịch vụ Python
        var yeuCau = new Dictionary<string, object>();
        yeuCau["image_base64"] = anhBase64;
        yeuCau["mode"] = cheDo;
        yeuCau["min_confidence"] = doTinCayToiThieu;
        yeuCau["min_face_size"] = kichThuocMatToiThieu;

        HttpResponseMessage phanHoi;
        try
        {
            phanHoi = await _http.PostAsJsonAsync("/detect", yeuCau);
        }
        catch (HttpRequestException)
        {
            ketQua.Loi = "Không kết nối được dịch vụ nhận diện. Hãy chạy ai-service (uvicorn) trước.";
            return ketQua;
        }
        catch (TaskCanceledException)
        {
            ketQua.Loi = "Dịch vụ nhận diện trả lời quá lâu.";
            return ketQua;
        }

        if (phanHoi.IsSuccessStatusCode)
        {
            var dsMat = await phanHoi.Content.ReadFromJsonAsync<List<KhuonMatDto>>();
            if (dsMat != null)
            {
                ketQua.KhuonMats = dsMat;
            }
            return ketQua;
        }

        // Lỗi 422: Python gửi câu báo lỗi trong trường "detail"
        ketQua.Loi = await DocCauBaoLoiAsync(phanHoi);
        return ketQua;
    }

    private static async Task<string> DocCauBaoLoiAsync(HttpResponseMessage phanHoi)
    {
        string noiDung = await phanHoi.Content.ReadAsStringAsync();
        try
        {
            using var json = JsonDocument.Parse(noiDung);
            var detail = json.RootElement.GetProperty("detail");
            if (detail.ValueKind == JsonValueKind.String)
            {
                return detail.GetString()!;
            }
        }
        catch (Exception)
        {
            // không phải JSON có "detail" thì dùng câu chung bên dưới
        }
        return "Dịch vụ nhận diện báo lỗi (mã " + (int)phanHoi.StatusCode + ").";
    }
}
