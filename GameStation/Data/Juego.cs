namespace GameStation.Data
{
    public class Juego
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Plataforma { get; set; } = "PC";
        public decimal Precio { get; set; }
        public string ImagenGrid { get; set; } = string.Empty;
        public string ImagenBanner { get; set; } = string.Empty;
    }
}