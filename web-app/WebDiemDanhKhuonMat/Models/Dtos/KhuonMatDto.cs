using System.Text.Json.Serialization;

namespace WebDiemDanhKhuonMat.Models.Dtos;

public class KhuonMatDto
{
    public List<int> Bbox { get; set; } = new List<int>();
    public double Confidence { get; set; }
    public ChatLuongMatDto Quality { get; set; } = new ChatLuongMatDto();
    public float[] Vector { get; set; } = new float[0];
}

public class ChatLuongMatDto
{
    public double Score { get; set; }
    public double Sharpness { get; set; }
    public double Roll { get; set; }

    [JsonPropertyName("yaw_ratio")]
    public double YawRatio { get; set; }
}

public class KetQuaNhanDienDto
{
    public List<KhuonMatDto> KhuonMats { get; set; } = new List<KhuonMatDto>();
    public string? Loi { get; set; }
}
