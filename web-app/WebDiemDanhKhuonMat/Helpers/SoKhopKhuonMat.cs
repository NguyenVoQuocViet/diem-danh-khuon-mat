namespace WebDiemDanhKhuonMat.Helpers;

// Tính độ giống nhau giữa các vector khuôn mặt (không đụng CSDL)
public static class SoKhopKhuonMat
{
    // Vector ArcFace đã chuẩn hóa độ dài = 1 nên cosine = tích vô hướng.
    // Kết quả từ -1 đến 1; càng gần 1 càng giống.
    public static double Cosine(float[] a, float[] b)
    {
        double tong = 0;
        for (int i = 0; i < a.Length; i++)
        {
            tong += a[i] * b[i];
        }
        return tong;
    }

    // Điểm của một sinh viên = cosine lớn nhất giữa khuôn mặt và các vector mẫu của sinh viên đó
    public static double DiemSinhVien(float[] khuonMat, List<float[]> vectorMau)
    {
        double lonNhat = -1;
        foreach (var v in vectorMau)
        {
            double doGiong = Cosine(khuonMat, v);
            if (doGiong > lonNhat)
            {
                lonNhat = doGiong;
            }
        }
        return lonNhat;
    }
}
