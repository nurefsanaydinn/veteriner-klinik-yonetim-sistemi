using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data
{
    public class ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext(options)
    {
        public DbSet<Hizmet> Hizmetler { get; set; }

        public DbSet<Veteriner> Veterinerler { get; set; }

        public DbSet<Musaitlik> Musaitlikler { get; set; }

        public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }

        public DbSet<AsiKaydi> AsiKayitlari { get; set; }

        public DbSet<Randevu> Randevular { get; set; }

        public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<Veteriner>()
                .HasMany(v => v.Hizmetler)
                .WithMany();
            builder.Entity<Randevu>()
                .HasOne(r => r.Veteriner)
                .WithMany()
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet)
                .WithMany()
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.EvcilHayvan)
                .WithMany()
                .HasForeignKey(r => r.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}