using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        [Required]
        public int EvcilHayvanId { get; set; }

        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        public string AsiAdi { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime YapilmaTarihi { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime SonrakiDozTarihi { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }
    }
}