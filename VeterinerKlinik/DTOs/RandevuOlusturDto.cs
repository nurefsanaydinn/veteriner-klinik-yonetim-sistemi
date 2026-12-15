using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.DTOs
{
    public class RandevuOlusturDto
    {
        [Range(1, int.MaxValue)]
        public int EvcilHayvanId { get; set; }

        [Range(1, int.MaxValue)]
        public int VeterinerId { get; set; }

        [Range(1, int.MaxValue)]
        public int HizmetId { get; set; }

        [Required]
        public DateTime BaslangicTarihi { get; set; }
    }
}