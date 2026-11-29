using System;
using System.Collections.Generic;
using PazarYeri.Models;
using Microsoft.EntityFrameworkCore;

namespace PazarYeri.Data;

public partial class PazarYeriContext : DbContext
{
    public PazarYeriContext(DbContextOptions<PazarYeriContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Adresler> Adreslers { get; set; }

    public virtual DbSet<Favoriler> Favorilers { get; set; }

    public virtual DbSet<Kategoriler> Kategorilers { get; set; }

    public virtual DbSet<Kullanicilar> Kullanicilars { get; set; }

    public virtual DbSet<Markalar> Markalars { get; set; }

    public virtual DbSet<Roller> Rollers { get; set; }

    public virtual DbSet<SepetUrunleri> SepetUrunleris { get; set; }

    public virtual DbSet<SiparisDetaylari> SiparisDetaylaris { get; set; }

    public virtual DbSet<Siparisler> Siparislers { get; set; }

    public virtual DbSet<Ureticiler> Ureticilers { get; set; }

    public virtual DbSet<UrunGorselleri> UrunGorselleris { get; set; }

    public virtual DbSet<Urunler> Urunlers { get; set; }

    public virtual DbSet<Yorumlar> Yorumlars { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Adresler>(entity =>
        {
            entity.HasKey(e => e.AdresId);

            entity.ToTable("Adresler");

            entity.HasOne(d => d.Kullanici).WithMany(p => p.Adreslers)
                .HasForeignKey(d => d.KullaniciId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Favoriler>(entity =>
        {
            entity.HasKey(e => e.FavoriId);

            entity.ToTable("Favoriler");

            entity.HasIndex(e => new { e.KullaniciId, e.UrunId }, "IX_Favoriler_KullaniciId_UrunId").IsUnique();

            entity.Property(e => e.EklenmeTarihi)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("DATETIME");

            entity.HasOne(d => d.Kullanici).WithMany(p => p.Favorilers)
                .HasForeignKey(d => d.KullaniciId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Urun).WithMany(p => p.Favorilers)
                .HasForeignKey(d => d.UrunId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Kategoriler>(entity =>
        {
            entity.HasKey(e => e.KategoriId);

            entity.ToTable("Kategoriler");

            entity.HasOne(d => d.UstKategori).WithMany(p => p.InverseUstKategori).HasForeignKey(d => d.UstKategoriId);
        });

        modelBuilder.Entity<Kullanicilar>(entity =>
        {
            entity.HasKey(e => e.KullaniciId);

            entity.ToTable("Kullanicilar");

            entity.HasIndex(e => e.Email, "IX_Kullanicilar_Email").IsUnique();

            entity.Property(e => e.AktifMi)
                .HasDefaultValue(true)
                .HasColumnType("BOOLEAN");
            entity.Property(e => e.KayitTarihi)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("DATETIME");
            entity.Property(e => e.RolId).HasColumnType("INT");

            entity.HasOne(d => d.Rol).WithMany(p => p.Kullanicilars)
                .HasForeignKey(d => d.RolId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Markalar>(entity =>
        {
            entity.HasKey(e => e.MarkaId);

            entity.ToTable("Markalar");

            entity.HasIndex(e => e.Ad, "IX_Markalar_Ad").IsUnique();
        });

        modelBuilder.Entity<Roller>(entity =>
        {
            entity.HasKey(e => e.RolId);

            entity.ToTable("Roller");

            entity.HasIndex(e => e.Ad, "IX_Roller_Ad").IsUnique();
        });

        modelBuilder.Entity<SepetUrunleri>(entity =>
        {
            entity.HasKey(e => e.SepetUrunId);

            entity.ToTable("SepetUrunleri");

            entity.HasIndex(e => new { e.KullaniciId, e.UrunId }, "IX_SepetUrunleri_KullaniciId_UrunId").IsUnique();

            entity.Property(e => e.Adet).HasDefaultValue(1);

            entity.HasOne(d => d.Kullanici).WithMany(p => p.SepetUrunleris)
                .HasForeignKey(d => d.KullaniciId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Urun).WithMany(p => p.SepetUrunleris)
                .HasForeignKey(d => d.UrunId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<SiparisDetaylari>(entity =>
        {
            entity.HasKey(e => e.SiparisDetayId);

            entity.ToTable("SiparisDetaylari");

            entity.Property(e => e.BirimFiyat).HasColumnType("DECIMAL(10,2)");
            entity.Property(e => e.Durum).HasDefaultValue("Hazırlanıyor");

            entity.HasOne(d => d.Siparis).WithMany(p => p.SiparisDetaylaris)
                .HasForeignKey(d => d.SiparisId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Urun).WithMany(p => p.SiparisDetaylaris)
                .HasForeignKey(d => d.UrunId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Siparisler>(entity =>
        {
            entity.HasKey(e => e.SiparisId);

            entity.ToTable("Siparisler");

            entity.Property(e => e.SiparisTarihi)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("DATETIME");
            entity.Property(e => e.ToplamTutar).HasColumnType("DECIMAL(10,2)");

            entity.HasOne(d => d.Adres).WithMany(p => p.Siparislers)
                .HasForeignKey(d => d.AdresId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Kullanici).WithMany(p => p.Siparislers)
                .HasForeignKey(d => d.KullaniciId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Ureticiler>(entity =>
        {
            entity.HasKey(e => e.UreticiId);

            entity.ToTable("Ureticiler");

            entity.HasIndex(e => e.KullaniciId, "IX_Ureticiler_KullaniciId").IsUnique();

            entity.Property(e => e.OnayliMi).HasColumnType("BOOLEAN");

            entity.HasOne(d => d.Kullanici).WithOne(p => p.Ureticiler)
                .HasForeignKey<Ureticiler>(d => d.KullaniciId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<UrunGorselleri>(entity =>
        {
            entity.HasKey(e => e.GorselId);

            entity.ToTable("UrunGorselleri");

            entity.Property(e => e.AnaGorselMi).HasColumnType("BOOLEAN");

            entity.HasOne(d => d.Urun).WithMany(p => p.UrunGorselleris)
                .HasForeignKey(d => d.UrunId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Urunler>(entity =>
        {
            entity.HasKey(e => e.UrunId);

            entity.ToTable("Urunler");

            entity.Property(e => e.AktifMi)
                .HasDefaultValue(true)
                .HasColumnType("BOOLEAN");
            entity.Property(e => e.EklenmeTarihi)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("DATETIME");
            entity.Property(e => e.Fiyat).HasColumnType("DECIMAL(10,2)");

            entity.HasOne(d => d.Kategori).WithMany(p => p.Urunlers)
                .HasForeignKey(d => d.KategoriId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Marka).WithMany(p => p.Urunlers)
                .HasForeignKey(d => d.MarkaId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Uretici).WithMany(p => p.Urunlers)
                .HasForeignKey(d => d.UreticiId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Yorumlar>(entity =>
        {
            entity.HasKey(e => e.YorumId);

            entity.ToTable("Yorumlar");

            entity.Property(e => e.Tarih)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("DATETIME");

            entity.HasOne(d => d.Kullanici).WithMany(p => p.Yorumlars)
                .HasForeignKey(d => d.KullaniciId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Urun).WithMany(p => p.Yorumlars)
                .HasForeignKey(d => d.UrunId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
