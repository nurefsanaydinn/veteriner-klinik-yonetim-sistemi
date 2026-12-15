namespace VeterinerKlinik.DTOs
{
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = "";
        public string UzmanlikAlani { get; set; } = "";
        public List<string> Hizmetler { get; set; } = new();
    }
}