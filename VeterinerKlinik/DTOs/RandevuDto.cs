namespace VeterinerKlinik.DTOs
{
    public class RandevuDto
    {
        public int Id { get; set; }
        public string EvcilHayvan { get; set; } = "";
        public string Veteriner { get; set; } = "";
        public string Hizmet { get; set; } = "";
        public DateTime BaslangicTarihi { get; set; }
        public DateTime BitisTarihi { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public string Durum { get; set; } = "";
        public string? MuayeneNotu { get; set; }
    }
}