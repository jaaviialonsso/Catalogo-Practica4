using Practica1_PortalVideojuegos.Modelos;

namespace Practica1_PortalVideojuegos.Servicios
{
    /// <summary>
    /// Carrito de la compra. No depende de ninguna ventana: la Home y la ventana
    /// Carrito comparten una única instancia y se enteran de los cambios con el
    /// evento <see cref="CarritoCambiado"/>.
    /// </summary>
    /// <remarks>
    /// Los juegos son digitales: un mismo juego solo puede estar una vez en el carrito.
    /// </remarks>
    public class Carrito
    {
        private readonly List<Juego> juegos = new();

        /// <summary>
        /// Se lanza cada vez que el contenido del carrito cambia (añadir, quitar o vaciar).
        /// No se lanza si la operación no cambia nada (p. ej. añadir un juego repetido).
        /// </summary>
        public event EventHandler? CarritoCambiado;

        /// <summary>Juegos del carrito en el orden en que se añadieron (solo lectura).</summary>
        public IReadOnlyList<Juego> Juegos => juegos.AsReadOnly();

        /// <summary>Número de juegos del carrito.</summary>
        public int Cantidad => juegos.Count;

        /// <summary>Suma exacta (decimal) de los precios de los juegos del carrito.</summary>
        public decimal Total => juegos.Sum(j => j.Precio);

        /// <summary>Indica si el juego con ese Id ya está en el carrito.</summary>
        /// <param name="juegoId">Id del juego.</param>
        public bool Contiene(int juegoId) => juegos.Any(j => j.Id == juegoId);

        /// <summary>
        /// Añade un juego al carrito.
        /// </summary>
        /// <param name="juego">Juego que se añade.</param>
        /// <returns>
        /// <c>true</c> si se ha añadido; <c>false</c> si ya estaba (el carrito no cambia).
        /// </returns>
        public bool Agregar(Juego juego)
        {
            ArgumentNullException.ThrowIfNull(juego);
            if (Contiene(juego.Id))
            {
                return false;
            }

            juegos.Add(juego);
            OnCarritoCambiado();
            return true;
        }

        /// <summary>
        /// Quita del carrito el juego con ese Id.
        /// </summary>
        /// <param name="juegoId">Id del juego que se quita.</param>
        /// <returns><c>true</c> si estaba y se ha quitado; <c>false</c> si no estaba.</returns>
        public bool Quitar(int juegoId)
        {
            int quitados = juegos.RemoveAll(j => j.Id == juegoId);
            if (quitados == 0)
            {
                return false;
            }

            OnCarritoCambiado();
            return true;
        }

        /// <summary>Deja el carrito sin juegos.</summary>
        public void Vaciar()
        {
            if (juegos.Count == 0)
            {
                return;
            }

            juegos.Clear();
            OnCarritoCambiado();
        }

        /// <summary>Lanza el evento <see cref="CarritoCambiado"/>.</summary>
        protected virtual void OnCarritoCambiado() => CarritoCambiado?.Invoke(this, EventArgs.Empty);
    }
}
