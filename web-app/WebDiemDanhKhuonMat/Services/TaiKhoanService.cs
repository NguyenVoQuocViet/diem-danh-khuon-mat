using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Data;
using WebDiemDanhKhuonMat.Security;

namespace WebDiemDanhKhuonMat.Services;

public class TaiKhoanService : ITaiKhoanService
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly AppDbContext _db;

    public TaiKhoanService(UserManager<IdentityUser> userManager, AppDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    public async Task<string> TaoTaiKhoanGiangVienAsync(string maGV, string email, string matKhau, CancellationToken ct = default)
    {
        var gv = await _db.GiangViens.FirstOrDefaultAsync(g => g.MaGV == maGV, ct)
                 ?? throw new NghiepVuException($"Không có giảng viên '{maGV}'.");
        // UserId trỏ tới tài khoản không còn tồn tại (vd dữ liệu mẫu) thì coi như chưa có.
        if (gv.UserId is not null && await _userManager.FindByIdAsync(gv.UserId) is not null)
            throw new NghiepVuException($"Giảng viên '{maGV}' đã có tài khoản.");
        if (await _userManager.FindByEmailAsync(email) is not null)
            throw new NghiepVuException($"Email '{email}' đã được dùng cho tài khoản khác.");

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        KiemTra(await _userManager.CreateAsync(user, matKhau));
        KiemTra(await _userManager.AddToRoleAsync(user, VaiTro.GiangVien));

        // Hai DbContext khác nhau nên không chung transaction: liên kết lỗi thì xóa user vừa tạo.
        try
        {
            gv.UserId = user.Id;
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            await _userManager.DeleteAsync(user);
            throw;
        }
        return user.Id;
    }

    public async Task LienKetGiangVienAsync(string maGV, string userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId)
                   ?? throw new NghiepVuException("Tài khoản không tồn tại.");
        var gv = await _db.GiangViens.FirstOrDefaultAsync(g => g.MaGV == maGV, ct)
                 ?? throw new NghiepVuException($"Không có giảng viên '{maGV}'.");
        if (await _db.GiangViens.AnyAsync(g => g.UserId == userId && g.MaGV != maGV, ct))
            throw new NghiepVuException("Tài khoản này đã liên kết với giảng viên khác.");

        if (!await _userManager.IsInRoleAsync(user, VaiTro.GiangVien))
            KiemTra(await _userManager.AddToRoleAsync(user, VaiTro.GiangVien));

        gv.UserId = userId;
        await _db.SaveChangesAsync(ct);
    }

    private static void KiemTra(IdentityResult kq)
    {
        if (!kq.Succeeded)
            throw new NghiepVuException(string.Join("; ", kq.Errors.Select(e => e.Description)));
    }
}
