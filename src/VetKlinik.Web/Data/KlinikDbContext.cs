using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Data;

public class KlinikDbContext : IdentityDbContext
{
    public KlinikDbContext(DbContextOptions<KlinikDbContext> options) : base(options) { }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<MusaitlikSaati> MusaitlikSaatleri => Set<MusaitlikSaati>();
    public DbSet<Sahip> Sahipler => Set<Sahip>();
    public DbSet<Hayvan> Hayvanlar => Set<Hayvan>();
    public DbSet<Asi> Asilar => Set<Asi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();
    public DbSet<ApiAnahtari> ApiAnahtarlari => Set<ApiAnahtari>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Her kullanicinin tek anahtari olur; ozet ile hizli arama yapilir
        modelBuilder.Entity<ApiAnahtari>().HasIndex(a => a.AnahtarOzeti).IsUnique();
        modelBuilder.Entity<ApiAnahtari>().HasIndex(a => a.KullaniciId).IsUnique();

        // Randevu silinirken veteriner/hizmet/hayvan zinciri kopmasin
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Hizmet).WithMany()
            .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.MuayeneNotu).WithOne(m => m.Randevu)
            .HasForeignKey<MuayeneNotu>(m => m.RandevuId);

        modelBuilder.Entity<Hizmet>().Property(h => h.Fiyat).HasPrecision(10, 2);
        modelBuilder.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(10, 2);

        modelBuilder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler).WithMany(h => h.Veterinerler)
            .UsingEntity<VeterinerHizmet>();

        modelBuilder.Entity<VeterinerHizmet>().HasData(
            new VeterinerHizmet { VeterinerId = 1, HizmetId = 1 },
            new VeterinerHizmet { VeterinerId = 1, HizmetId = 2 },
            new VeterinerHizmet { VeterinerId = 1, HizmetId = 3 },
            new VeterinerHizmet { VeterinerId = 2, HizmetId = 1 },
            new VeterinerHizmet { VeterinerId = 2, HizmetId = 2 }
        );

        // Seed verisi: HasData kullanirken Id'ler elle verilir
        modelBuilder.Entity<Klinik>().HasData(
            new Klinik { Id = 1, Ad = "Pati Veteriner Kliniği", Adres = "Serdivan, Sakarya", Telefon = "0264 000 00 00",
                AcilisSaati = new TimeSpan(9, 0, 0), KapanisSaati = new TimeSpan(18, 0, 0) }
        );

        modelBuilder.Entity<Veteriner>().HasData(
            new Veteriner { Id = 1, AdSoyad = "Dr. Ahmet Onur Bal", Uzmanlik = "Kedi ve köpek hastalıkları", KlinikId = 1 },
            new Veteriner { Id = 2, AdSoyad = "Dr. Yiğit Şenel", Uzmanlik = "Cerrahi", KlinikId = 1 }
        );

        modelBuilder.Entity<Hizmet>().HasData(
            new Hizmet { Id = 1, Ad = "Genel muayene", SureDakika = 30, Fiyat = 400m, KlinikId = 1 },
            new Hizmet { Id = 2, Ad = "Aşı uygulaması", SureDakika = 15, Fiyat = 250m, KlinikId = 1 },
            new Hizmet { Id = 3, Ad = "Tırnak ve tüy bakımı", SureDakika = 45, Fiyat = 300m, KlinikId = 1 }
        );

        modelBuilder.Entity<MusaitlikSaati>().HasData(
            new MusaitlikSaati { Id = 1, VeterinerId = 1, Gun = DayOfWeek.Monday, Baslangic = new TimeSpan(9, 0, 0), Bitis = new TimeSpan(17, 0, 0) },
            new MusaitlikSaati { Id = 2, VeterinerId = 2, Gun = DayOfWeek.Tuesday, Baslangic = new TimeSpan(10, 0, 0), Bitis = new TimeSpan(18, 0, 0) }
        );
    }
}
