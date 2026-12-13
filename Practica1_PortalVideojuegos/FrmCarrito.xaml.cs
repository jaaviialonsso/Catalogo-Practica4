using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Catalogo.Componentes;
using Practica1_PortalVideojuegos.Modelos;
using Practica1_PortalVideojuegos.Servicios;

namespace Practica1_PortalVideojuegos
{
    /// <summary>
    /// Ventana Carrito: lista de juegos añadidos con su precio y el total. Permite
    /// quitar un juego o vaciar el carrito. Trabaja sobre la misma instancia de
    /// <see cref="Carrito"/> que la Home, así que la Home se actualiza sola.
    /// </summary>
    public partial class FrmCarrito : Window
    {
        private readonly Carrito carrito;

        /// <summary>Crea la ventana sobre el carrito compartido.</summary>
        /// <param name="carrito">Carrito de la Home.</param>
        public FrmCarrito(Carrito carrito)
        {
            InitializeComponent();
            this.carrito = carrito;
            carrito.CarritoCambiado += Carrito_CarritoCambiado;
            Closed += (_, _) => carrito.CarritoCambiado -= Carrito_CarritoCambiado;
            Refrescar();
        }

        /// <summary>Fila que muestra la tabla: el juego con el precio ya formateado.</summary>
        /// <param name="Id">Id del juego.</param>
        /// <param name="Titulo">Título.</param>
        /// <param name="Plataforma">Plataforma.</param>
        /// <param name="PrecioTexto">Precio con formato español (59,99 €).</param>
        public record FilaCarrito(int Id, string Titulo, string Plataforma, string PrecioTexto)
        {
            /// <summary>Texto de la fila para lectores de pantalla y pruebas automáticas.</summary>
            public override string ToString() => $"{Titulo} · {Plataforma} · {PrecioTexto}";
        }

        private void Carrito_CarritoCambiado(object? sender, EventArgs e) => Refrescar();

        private void Refrescar()
        {
            int? idSeleccionado = (gridCarrito.SelectedItem as FilaCarrito)?.Id;
            List<FilaCarrito> filas = carrito.Juegos
                .Select(j => new FilaCarrito(j.Id, j.Titulo, j.Plataforma, FormatoMoneda.Formatear(j.Precio)))
                .ToList();
            gridCarrito.ItemsSource = filas;
            gridCarrito.SelectedItem = filas.FirstOrDefault(f => f.Id == idSeleccionado) ?? filas.FirstOrDefault();

            bool vacio = filas.Count == 0;
            txtVacio.Visibility = vacio ? Visibility.Visible : Visibility.Collapsed;
            gridCarrito.Visibility = vacio ? Visibility.Hidden : Visibility.Visible;
            txtTotalCarrito.Text = FormatoMoneda.Formatear(carrito.Total);
            txtCantidad.Text = vacio ? "" : filas.Count == 1 ? "1 juego" : $"{filas.Count} juegos";
            btnVaciar.IsEnabled = !vacio;
            ActualizarBotonQuitar();
        }

        private void ActualizarBotonQuitar() => btnQuitar.IsEnabled = gridCarrito.SelectedItem is FilaCarrito;

        private void GridCarrito_SelectionChanged(object sender, SelectionChangedEventArgs e) => ActualizarBotonQuitar();

        private void BtnQuitar_Click(object sender, RoutedEventArgs e) => QuitarSeleccionado();

        private void QuitarSeleccionado()
        {
            if (gridCarrito.SelectedItem is FilaCarrito fila)
            {
                carrito.Quitar(fila.Id);
            }
        }

        private void BtnVaciar_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult respuesta = MessageBox.Show(this,
                $"¿Seguro que quieres vaciar el carrito? Se quitarán {carrito.Cantidad} juegos.",
                "Vaciar carrito", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
            if (respuesta == MessageBoxResult.Yes)
            {
                carrito.Vaciar();
            }
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e) => Close();

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete && btnQuitar.IsEnabled)
            {
                e.Handled = true;
                QuitarSeleccionado();
            }
        }
    }
}
