using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinik.Models
{
    public enum RandevuDurumu
    {
        Bekliyor,
        Onaylandi,
        Reddedildi,
        Tamamlandi,
        IptalEdildi
    }

    public class Randevu
    {
        public int Id { get; set; }

        [Required]
        public int EvcilHayvanId { get; set; }

        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required]
        public int VeterinerId { get; set; }

        public Veteriner? Veteriner { get; set; }

        [Required]
        public int HizmetId { get; set; }

        public Hizmet? Hizmet { get; set; }

        [Required]
        public DateTime BaslangicTarihi { get; set; }

        [Required]
        public DateTime BitisTarihi { get; set; }

        [Range(1, 480)]
        public int SureDakika { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Ucret { get; set; }

        public RandevuDurumu Durum { get; set; }
            = RandevuDurumu.Bekliyor;

        [StringLength(2000)]
        public string? MuayeneNotu { get; set; }
    }
}