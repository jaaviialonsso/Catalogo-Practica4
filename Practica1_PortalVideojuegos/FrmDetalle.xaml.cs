using System.Windows;
using System.Windows.Automation;
using System.Windows.Media;
using Catalogo.Componentes;
using Practica1_PortalVideojuegos.Modelos;

namespace Practica1_PortalVideojuegos
{
    /// <summary>
    /// Ficha de un juego (evento <see cref="TarjetaJuego.VerDetalle"/>): carátula grande,
    /// descripción y botón «Añadir al carrito». Si se pulsa, se cierra con
    /// <c>DialogResult = true</c> y la Home lanza el mismo flujo que el botón de la tarjeta.
    /// </summary>
    public partial class FrmDetalle : Window
    {
        /// <summary>Crea la ficha del juego.</summary>
        /// <param name="juego">Juego que se muestra.</param>
        /// <param name="caratula">Carátula que ya muestra la tarjeta.</param>
        /// <param name="yaEnCarrito">Si el juego ya está en el carrito (el botón lo indica).</param>
        public FrmDetalle(Juego juego, ImageSource caratula, bool yaEnCarrito)
        {
            InitializeComponent();
            Title = "Portal Gamer · " + juego.Titulo;
            pincelCaratula.ImageSource = caratula;
            txtTitulo.Text = juego.Titulo;
            txtPlataforma.Text = juego.Plataforma;
            txtPrecio.Text = FormatoMoneda.Formatear(juego.Precio);
            txtDescripcion.Text = string.IsNullOrWhiteSpace(juego.Descripcion) ? "Sin descripción." : juego.Descripcion;
            if (yaEnCarrito)
            {
                runBotonAgregar.Text = "  Ya está en el carrito";
                AutomationProperties.SetName(btnAgregar, "Ya está en el carrito");
                btnAgregar.IsEnabled = false;
            }
        }

        private void BtnAgregar_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    }
}
