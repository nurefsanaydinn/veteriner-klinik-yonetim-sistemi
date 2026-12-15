namespace VeterinerKlinik.DTOs
{
    public class HizmetDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = "";
        public string? Aciklama { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
    }
}