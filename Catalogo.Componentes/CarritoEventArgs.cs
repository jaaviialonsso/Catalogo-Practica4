namespace Catalogo.Componentes
{
    /// <summary>
    /// Datos del juego que acompañan a los eventos de <see cref="TarjetaJuego"/>
    /// (<see cref="TarjetaJuego.AgregadoAlCarrito"/> y <see cref="TarjetaJuego.VerDetalle"/>).
    /// Son de solo lectura: se fijan al crear el objeto y nadie los puede cambiar después.
    /// </summary>
    public class CarritoEventArgs : EventArgs
    {
        /// <summary>Crea los datos del evento con la información del juego.</summary>
        /// <param name="juegoId">Id del juego en la base de datos.</param>
        /// <param name="titulo">Título del juego.</param>
        /// <param name="plataforma">Plataforma del juego.</param>
        /// <param name="precio">Precio en euros.</param>
        public CarritoEventArgs(int juegoId, string titulo, string plataforma, decimal precio)
        {
            JuegoId = juegoId;
            Titulo = titulo;
            Plataforma = plataforma;
            Precio = precio;
        }

        /// <summary>Id del juego en la base de datos.</summary>
        public int JuegoId { get; }

        /// <summary>Título del juego.</summary>
        public string Titulo { get; }

        /// <summary>Plataforma del juego.</summary>
        public string Plataforma { get; }

        /// <summary>Precio en euros.</summary>
        public decimal Precio { get; }
    }
}
