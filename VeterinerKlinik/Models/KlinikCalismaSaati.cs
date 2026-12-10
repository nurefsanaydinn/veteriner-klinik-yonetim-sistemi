using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class KlinikCalismaSaati
    {
        public int Id { get; set; }

        [Required]
        public DayOfWeek Gun { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeOnly AcilisSaati { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeOnly KapanisSaati { get; set; }

        public bool AcikMi { get; set; } = true;
    }
}