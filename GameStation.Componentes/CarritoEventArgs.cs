using System;

namespace GameStation.Componentes
{
    // Datos del juego enviados cuando se dispara AgregadoAlCarrito
    public class CarritoEventArgs : EventArgs
    {
        public int JuegoId { get; }
        public string Titulo { get; }
        public string Plataforma { get; }
        public decimal Precio { get; }

        public CarritoEventArgs(int juegoId, string titulo, string plataforma, decimal precio)
        {
            JuegoId = juegoId;
            Titulo = titulo;
            Plataforma = plataforma;
            Precio = precio;
        }

        public override string ToString()
        {
            return $"{Titulo} ({Plataforma}) - {Precio:0.00} €";
        }
    }
}