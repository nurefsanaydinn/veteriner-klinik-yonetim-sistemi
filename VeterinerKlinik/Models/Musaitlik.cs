using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class Musaitlik
    {
        public int Id { get; set; }

        [Required]
        public int VeterinerId { get; set; }

        public Veteriner? Veteriner { get; set; }

        [Required]
        public DayOfWeek Gun { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeOnly BaslangicSaati { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeOnly BitisSaati { get; set; }
    }
}