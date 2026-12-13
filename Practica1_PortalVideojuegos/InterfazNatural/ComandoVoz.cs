namespace Practica1_PortalVideojuegos.InterfazNatural
{
    /// <summary>Órdenes de voz que entiende el catálogo.</summary>
    public enum ComandoVoz
    {
        /// <summary>«siguiente juego»: selecciona la tarjeta siguiente.</summary>
        SiguienteJuego,

        /// <summary>«juego anterior»: selecciona la tarjeta anterior.</summary>
        JuegoAnterior,

        /// <summary>«añadir al carrito»: añade el juego seleccionado.</summary>
        AnadirAlCarrito,

        /// <summary>«ver carrito»: abre la ventana Carrito.</summary>
        VerCarrito,

        /// <summary>«cerrar carrito»: cierra la ventana Carrito.</summary>
        CerrarCarrito,

        /// <summary>«vaciar carrito»: quita todos los juegos del carrito.</summary>
        VaciarCarrito,

        /// <summary>«buscar &lt;título&gt;»: filtra el catálogo y selecciona ese juego.</summary>
        Buscar,

        /// <summary>«ver todos»: quita el filtro de búsqueda.</summary>
        VerTodos,

        /// <summary>«recargar catálogo»: vuelve a leer los juegos de la base de datos.</summary>
        RecargarCatalogo,

        /// <summary>«ayuda»: muestra y lee las órdenes disponibles.</summary>
        Ayuda
    }

    /// <summary>Datos de una orden de voz reconocida.</summary>
    public class ComandoVozEventArgs : EventArgs
    {
        /// <summary>Crea los datos de la orden reconocida.</summary>
        /// <param name="comando">Orden reconocida.</param>
        /// <param name="texto">Texto exacto que ha reconocido el motor.</param>
        /// <param name="confianza">Confianza del reconocimiento (0 a 1).</param>
        /// <param name="argumento">Título buscado en la orden «buscar», o <c>null</c>.</param>
        public ComandoVozEventArgs(ComandoVoz comando, string texto, float confianza, string? argumento)
        {
            Comando = comando;
            Texto = texto;
            Confianza = confianza;
            Argumento = argumento;
        }

        /// <summary>Orden reconocida.</summary>
        public ComandoVoz Comando { get; }

        /// <summary>Texto exacto que ha reconocido el motor, por ejemplo «ver carrito».</summary>
        public string Texto { get; }

        /// <summary>Confianza del reconocimiento, de 0 a 1.</summary>
        public float Confianza { get; }

        /// <summary>Título buscado en la orden «buscar»; <c>null</c> en el resto.</summary>
        public string? Argumento { get; }
    }

    /// <summary>Datos de una interacción de voz que no corresponde a ninguna orden.</summary>
    public class InteraccionNoReconocidaEventArgs : EventArgs
    {
        /// <summary>Crea los datos de la interacción rechazada.</summary>
        /// <param name="textoProbable">Lo que el motor cree haber oído (puede estar vacío).</param>
        /// <param name="confianza">Confianza del resultado (0 a 1).</param>
        public InteraccionNoReconocidaEventArgs(string textoProbable, float confianza)
        {
            TextoProbable = textoProbable;
            Confianza = confianza;
        }

        /// <summary>Lo que el motor cree haber oído (puede estar vacío).</summary>
        public string TextoProbable { get; }

        /// <summary>Confianza del resultado, de 0 a 1.</summary>
        public float Confianza { get; }
    }

    /// <summary>Estado del reconocimiento de voz.</summary>
    public enum EstadoVoz
    {
        /// <summary>No se está escuchando.</summary>
        Desactivado,

        /// <summary>Escuchando órdenes.</summary>
        Escuchando,

        /// <summary>Pausado mientras la aplicación habla, para no oírse a sí misma.</summary>
        Hablando,

        /// <summary>No se puede usar la voz (sin micrófono, sin reconocedor en español...).</summary>
        Error
    }

    /// <summary>Datos del cambio de estado del reconocimiento de voz.</summary>
    public class EstadoVozEventArgs : EventArgs
    {
        /// <summary>Crea los datos del cambio de estado.</summary>
        /// <param name="estado">Nuevo estado.</param>
        /// <param name="mensaje">Explicación para el usuario (sobre todo en caso de error).</param>
        public EstadoVozEventArgs(EstadoVoz estado, string mensaje)
        {
            Estado = estado;
            Mensaje = mensaje;
        }

        /// <summary>Nuevo estado.</summary>
        public EstadoVoz Estado { get; }

        /// <summary>Explicación para el usuario.</summary>
        public string Mensaje { get; }
    }
}
