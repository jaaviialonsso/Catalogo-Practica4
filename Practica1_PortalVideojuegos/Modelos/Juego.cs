namespace Practica1_PortalVideojuegos.Modelos
{
    /// <summary>
    /// Videojuego del catálogo. Es una fila de la tabla <c>Juegos</c> de MySQL.
    /// </summary>
    public class Juego
    {
        /// <summary>Clave primaria del juego en la base de datos.</summary>
        public int Id { get; init; }

        /// <summary>Título comercial del juego.</summary>
        public string Titulo { get; init; } = string.Empty;

        /// <summary>Plataforma en la que se vende (PC, PlayStation 5...).</summary>
        public string Plataforma { get; init; } = string.Empty;

        /// <summary>Precio en euros, con dos decimales.</summary>
        public decimal Precio { get; init; }

        /// <summary>
        /// Nombre del archivo de la carátula dentro de la carpeta <c>Caratulas</c>,
        /// o <c>null</c> si el juego no tiene carátula.
        /// </summary>
        public string? Caratula { get; init; }

        /// <summary>Texto descriptivo que se muestra en la ventana de detalle.</summary>
        public string? Descripcion { get; init; }
    }
}
