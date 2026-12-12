using Microsoft.EntityFrameworkCore;
using WebDiemDanhKhuonMat.Models.Entities;

namespace WebDiemDanhKhuonMat.Data;

/// <summary>
/// DbContext nghiệp vụ, scaffold Database-First từ CSDL DiemDanhKhuonMat.
/// KHÔNG dùng để tạo migration: schema do script SQL trong data/ quản lý.
/// Cấu hình mô hình đặt bằng Data Annotation trên entity; Fluent API chỉ dùng
/// cho những gì attribute không diễn đạt được.
/// </summary>
public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<BuoiHoc> BuoiHocs { get; set; }
    public virtual DbSet<CauHinh> CauHinhs { get; set; }
    public virtual DbSet<DangKyHoc> DangKyHocs { get; set; }
    public virtual DbSet<DiemDanh> DiemDanhs { get; set; }
    public virtual DbSet<Embedding> Embeddings { get; set; }
    public virtual DbSet<GiangVien> GiangViens { get; set; }
    public virtual DbSet<HocPhan> HocPhans { get; set; }
    public virtual DbSet<LichSuChinhSua> LichSuChinhSuas { get; set; }
    public virtual DbSet<LopHocPhan> LopHocPhans { get; set; }
    public virtual DbSet<Phong> Phongs { get; set; }
    public virtual DbSet<SinhVien> SinhViens { get; set; }
    public virtual DbSet<SuKien> SuKiens { get; set; }
    public virtual DbSet<ThamDu> ThamDus { get; set; }
    public virtual DbSet<ThoiTiet> ThoiTiets { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DiemDanh>()
            .ToTable(tb => tb.HasTrigger("trg_DiemDanh_Update"));

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
