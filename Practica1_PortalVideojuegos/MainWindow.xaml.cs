using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Catalogo.Componentes;
using Practica1_PortalVideojuegos.Datos;
using Practica1_PortalVideojuegos.InterfazNatural;
using Practica1_PortalVideojuegos.Modelos;
using Practica1_PortalVideojuegos.Servicios;

namespace Practica1_PortalVideojuegos
{
    /// <summary>
    /// Home del catálogo: una <see cref="TarjetaJuego"/> por cada juego de la base de
    /// datos, el contador y el total del carrito, la búsqueda y la interfaz por voz.
    /// </summary>
    public partial class MainWindow : Window
    {
        private const string CarpetaCaratulas = "Caratulas";
        // Iconos de la fuente Segoe MDL2 Assets (incluida en Windows 10 y 11)
        private const string IconoMicrofono = "\uE720";
        private const string IconoAltavoz = "\uE767";

        private readonly JuegoRepositorio repositorio = new();
        // Única instancia del carrito: la comparten la Home y la ventana Carrito
        private readonly Carrito carrito = new();
        private readonly ControladorVoz voz = new(App.RutaAudioWav);
        private readonly List<Juego> juegos = new();
        private readonly List<TarjetaJuego> tarjetas = new();

        private FrmCarrito? ventanaCarrito;
        private TarjetaJuego? tarjetaSeleccionada;
        private bool cerrandoSesion;
        // true mientras se ejecuta una orden de voz: la respuesta también se dice en voz alta
        private bool ordenPorVoz;
        private bool cargando;

        /// <summary>Crea la Home. El catálogo se carga al mostrarse la ventana.</summary>
        public MainWindow()
        {
            InitializeComponent();
            listaOrdenes.ItemsSource = ControladorVoz.OrdenesDisponibles;
            carrito.CarritoCambiado += Carrito_CarritoCambiado;
            voz.ComandoReconocido += (_, e) => Dispatcher.BeginInvoke(() => EjecutarOrdenVoz(e));
            voz.InteraccionNoReconocida += (_, e) => Dispatcher.BeginInvoke(() => MostrarInteraccionNoReconocida(e));
            voz.EstadoCambiado += (_, e) => Dispatcher.BeginInvoke(() => MostrarEstadoVoz(e));
            ActualizarResumenCarrito();
        }

        #region Ciclo de vida de la ventana

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await CargarCatalogoAsync();
            voz.Iniciar();
        }

        private void Window_Closed(object? sender, EventArgs e)
        {
            voz.Dispose();
            // Si se cierra la Home con la X (y no con «Cerrar sesión») se sale de la aplicación:
            // la ventana de login sigue oculta y, si no, el proceso quedaría abierto.
            if (!cerrandoSesion)
            {
                Application.Current.Shutdown();
            }
        }

        // Cerrar sesión: vuelve al login (Práctica 3)
        private void btnCerrarSesion_Click(object sender, RoutedEventArgs e)
        {
            cerrandoSesion = true;
            new F_Login().Show();
            Close();
        }

        #endregion

        #region Catálogo

        /// <summary>
        /// Lee los juegos de la base de datos y crea una tarjeta por juego. Si ya había
        /// un juego seleccionado, se mantiene la selección.
        /// </summary>
        private async Task CargarCatalogoAsync()
        {
            if (cargando)
            {
                return;
            }

            cargando = true;
            btnRecargar.IsEnabled = false;
            int? idSeleccionado = tarjetaSeleccionada?.JuegoId;
            MostrarEstado("Cargando el catálogo…", EstadoMensaje.Normal);
            try
            {
                List<Juego> leidos = await repositorio.ObtenerTodosAsync();
                juegos.Clear();
                juegos.AddRange(leidos);
                CrearTarjetas();
                voz.ActualizarTitulos(juegos.Select(j => j.Titulo));

                AplicarFiltro();
                TarjetaJuego? aSeleccionar = TarjetasVisibles().FirstOrDefault(t => t.JuegoId == idSeleccionado)
                                             ?? TarjetasVisibles().FirstOrDefault();
                Seleccionar(aSeleccionar);
                txtNumJuegos.Text = TextoJuegos(juegos.Count);
                MostrarEstado($"Catálogo cargado: {juegos.Count} juegos.", EstadoMensaje.Normal);
            }
            catch (CatalogoNoDisponibleException ex)
            {
                panelTarjetas.Children.Clear();
                tarjetas.Clear();
                tarjetaSeleccionada = null;
                txtNumJuegos.Text = "Sin conexión";
                MostrarAviso("⚠ " + ex.Message);
                MostrarEstado(ex.Message, EstadoMensaje.Error);
            }
            finally
            {
                cargando = false;
                btnRecargar.IsEnabled = true;
            }
        }

        private void CrearTarjetas()
        {
            foreach (TarjetaJuego antigua in tarjetas)
            {
                antigua.AgregadoAlCarrito -= Tarjeta_AgregadoAlCarrito;
                antigua.VerDetalle -= Tarjeta_VerDetalle;
            }
            panelTarjetas.Children.Clear();
            tarjetas.Clear();
            tarjetaSeleccionada = null;

            foreach (Juego juego in juegos)
            {
                var tarjeta = new TarjetaJuego
                {
                    JuegoId = juego.Id,
                    Titulo = juego.Titulo,
                    Plataforma = juego.Plataforma,
                    Precio = juego.Precio,
                    Margin = new Thickness(5)
                };
                ImageSource? caratula = CargarCaratula(juego.Caratula);
                if (caratula != null)
                {
                    tarjeta.Caratula = caratula;
                }

                AutomationProperties.SetAutomationId(tarjeta, "tarjeta_" + juego.Id);
                tarjeta.AgregadoAlCarrito += Tarjeta_AgregadoAlCarrito;
                tarjeta.VerDetalle += Tarjeta_VerDetalle;
                tarjeta.PreviewMouseLeftButtonDown += (_, _) => Seleccionar(tarjeta);

                tarjetas.Add(tarjeta);
                panelTarjetas.Children.Add(tarjeta);
            }
        }

        /// <summary>
        /// Carga la carátula desde la carpeta Caratulas. Si el nombre es NULL, el archivo
        /// no existe o la imagen está dañada, devuelve null y la tarjeta se queda con
        /// su imagen por defecto «Sin carátula».
        /// </summary>
        private static ImageSource? CargarCaratula(string? archivo)
        {
            if (string.IsNullOrWhiteSpace(archivo))
            {
                return null;
            }

            // GetFileName: el valor de la BD no puede salirse de la carpeta de carátulas
            string ruta = Path.Combine(AppContext.BaseDirectory, CarpetaCaratulas, Path.GetFileName(archivo));
            if (!File.Exists(ruta))
            {
                return null;
            }

            try
            {
                var imagen = new BitmapImage();
                imagen.BeginInit();
                imagen.UriSource = new Uri(ruta);
                imagen.CacheOption = BitmapCacheOption.OnLoad; // no deja el archivo bloqueado
                imagen.DecodePixelWidth = 600;
                imagen.EndInit();
                imagen.Freeze();
                return imagen;
            }
            catch (Exception ex) when (ex is IOException or NotSupportedException or UriFormatException or ArgumentException)
            {
                return null;
            }
        }

        private Juego? BuscarJuego(int id) => juegos.FirstOrDefault(j => j.Id == id);

        private TarjetaJuego? BuscarTarjeta(int id) => tarjetas.FirstOrDefault(t => t.JuegoId == id);

        private List<TarjetaJuego> TarjetasVisibles() => tarjetas.Where(t => t.Visibility == Visibility.Visible).ToList();

        private async void BtnRecargar_Click(object sender, RoutedEventArgs e) => await CargarCatalogoAsync();

        #endregion

        #region Selección y búsqueda

        private void Seleccionar(TarjetaJuego? tarjeta)
        {
            foreach (TarjetaJuego t in tarjetas)
            {
                t.Seleccionada = t == tarjeta;
            }
            tarjetaSeleccionada = tarjeta;
            tarjeta?.BringIntoView();
        }

        /// <summary>Mueve la selección a la tarjeta visible siguiente (+1) o anterior (-1), en bucle.</summary>
        private TarjetaJuego? MoverSeleccion(int paso)
        {
            List<TarjetaJuego> visibles = TarjetasVisibles();
            if (visibles.Count == 0)
            {
                return null;
            }

            int actual = tarjetaSeleccionada == null ? -1 : visibles.IndexOf(tarjetaSeleccionada);
            int siguiente = actual < 0
                ? (paso > 0 ? 0 : visibles.Count - 1)
                : (actual + paso + visibles.Count) % visibles.Count;
            Seleccionar(visibles[siguiente]);
            return visibles[siguiente];
        }

        private void TxtBuscar_TextChanged(object sender, TextChangedEventArgs e)
        {
            txtMarcaBuscar.Visibility = txtBuscar.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            AplicarFiltro();
            if (tarjetaSeleccionada == null || tarjetaSeleccionada.Visibility != Visibility.Visible)
            {
                Seleccionar(TarjetasVisibles().FirstOrDefault());
            }
        }

        /// <summary>Oculta las tarjetas cuyo título no contiene el texto buscado (sin distinguir mayúsculas ni tildes).</summary>
        private void AplicarFiltro()
        {
            string texto = txtBuscar.Text.Trim();
            CompareInfo comparador = CultureInfo.GetCultureInfo("es-ES").CompareInfo;
            foreach (TarjetaJuego tarjeta in tarjetas)
            {
                bool coincide = texto.Length == 0 ||
                                comparador.IndexOf(tarjeta.Titulo, texto, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
                tarjeta.Visibility = coincide ? Visibility.Visible : Visibility.Collapsed;
            }

            if (tarjetas.Count > 0 && TarjetasVisibles().Count == 0)
            {
                MostrarAviso($"Ningún juego coincide con «{texto}».");
            }
            else if (tarjetas.Count == 0 && juegos.Count == 0 && !cargando)
            {
                MostrarAviso("No hay juegos en el catálogo.");
            }
            else
            {
                panelAviso.Visibility = Visibility.Collapsed;
            }
        }

        private void MostrarAviso(string texto)
        {
            txtAviso.Text = texto;
            panelAviso.Visibility = Visibility.Visible;
        }

        #endregion

        #region Carrito

        // La tarjeta avisa con su evento propio; la Home decide qué hacer con él
        private void Tarjeta_AgregadoAlCarrito(object? sender, CarritoEventArgs e)
        {
            if (sender is TarjetaJuego tarjeta)
            {
                Seleccionar(tarjeta);
            }

            Juego juego = BuscarJuego(e.JuegoId) ?? new Juego
            {
                Id = e.JuegoId,
                Titulo = e.Titulo,
                Plataforma = e.Plataforma,
                Precio = e.Precio
            };

            if (carrito.Agregar(juego))
            {
                MostrarEstado($"Añadido «{e.Titulo}» al carrito. Llevas {TextoJuegos(carrito.Cantidad)}, " +
                              $"total {FormatoMoneda.Formatear(carrito.Total)}.", EstadoMensaje.Exito);
                Responder($"Añadido {e.Titulo}. Llevas {TextoJuegos(carrito.Cantidad)}, " +
                          $"total {FormatoMoneda.FormatearHablado(carrito.Total)}.");
            }
            else
            {
                // Juego digital: no se compra dos veces. El contador no cambia.
                MostrarEstado($"«{e.Titulo}» ya está en el carrito: los juegos digitales solo se pueden comprar una vez.",
                              EstadoMensaje.Aviso);
                Responder($"{e.Titulo} ya está en el carrito.");
            }
        }

        private void Tarjeta_VerDetalle(object? sender, CarritoEventArgs e)
        {
            if (sender is not TarjetaJuego tarjeta || BuscarJuego(e.JuegoId) is not Juego juego)
            {
                return;
            }

            Seleccionar(tarjeta);
            var detalle = new FrmDetalle(juego, tarjeta.Caratula, carrito.Contiene(juego.Id)) { Owner = this };
            if (detalle.ShowDialog() == true)
            {
                // Mismo flujo que el botón de la tarjeta: se lanza su evento AgregadoAlCarrito
                tarjeta.SimularClicAgregar();
            }
        }

        private void Carrito_CarritoCambiado(object? sender, EventArgs e) => ActualizarResumenCarrito();

        private void ActualizarResumenCarrito()
        {
            runCarrito.Text = $"  Carrito ({carrito.Cantidad})";
            AutomationProperties.SetName(btnCarrito, $"Carrito ({carrito.Cantidad})");
            txtTotal.Text = "Total: " + FormatoMoneda.Formatear(carrito.Total);
        }

        private void BtnCarrito_Click(object sender, RoutedEventArgs e) => AbrirCarrito();

        private void AbrirCarrito()
        {
            if (ventanaCarrito == null)
            {
                ventanaCarrito = new FrmCarrito(carrito) { Owner = this };
                ventanaCarrito.Closed += (_, _) =>
                {
                    ventanaCarrito = null;
                    Activate();
                };
                ventanaCarrito.Show();
            }
            else
            {
                ventanaCarrito.Activate();
            }
        }

        private bool CerrarCarrito()
        {
            if (ventanaCarrito == null)
            {
                return false;
            }
            ventanaCarrito.Close();
            return true;
        }

        private static string TextoJuegos(int cantidad) => cantidad == 1 ? "1 juego" : $"{cantidad} juegos";

        #endregion

        #region Interfaz natural (voz)

        private void BtnMicrofono_Click(object sender, RoutedEventArgs e) => AlternarMicrofono();

        private void AlternarMicrofono()
        {
            if (voz.Activo)
            {
                voz.Detener();
            }
            else
            {
                voz.Iniciar();
            }
        }

        /// <summary>
        /// Ejecuta la orden reconocida por el <see cref="ControladorVoz"/>. Ya está en el hilo
        /// de la interfaz (el controlador solo lanza eventos y la Home reacciona).
        /// </summary>
        private async void EjecutarOrdenVoz(ComandoVozEventArgs e)
        {
            txtReconocido.Text = $"Reconocido: \"{e.Texto}\" (confianza {e.Confianza:P0})".Replace(" ", " ");
            txtReconocido.Foreground = (Brush)FindResource("ColorExito");
            panelAyuda.Visibility = Visibility.Collapsed;

            ordenPorVoz = true;
            try
            {
                switch (e.Comando)
                {
                    case ComandoVoz.SiguienteJuego:
                    case ComandoVoz.JuegoAnterior:
                        TarjetaJuego? nueva = MoverSeleccion(e.Comando == ComandoVoz.SiguienteJuego ? 1 : -1);
                        if (nueva == null)
                        {
                            Informar("No hay juegos en el catálogo.", EstadoMensaje.Aviso);
                        }
                        else
                        {
                            Informar($"Seleccionado {nueva.Titulo}, {FormatoMoneda.FormatearHablado(nueva.Precio)}.",
                                     EstadoMensaje.Normal, $"Seleccionado «{nueva.Titulo}» ({FormatoMoneda.Formatear(nueva.Precio)}).");
                        }
                        break;

                    case ComandoVoz.AnadirAlCarrito:
                        if (tarjetaSeleccionada == null)
                        {
                            Informar("No hay ningún juego seleccionado. Di «siguiente juego» para elegir uno.", EstadoMensaje.Aviso);
                        }
                        else
                        {
                            // Exactamente el mismo flujo que pulsar el botón de la tarjeta
                            tarjetaSeleccionada.SimularClicAgregar();
                        }
                        break;

                    case ComandoVoz.VerCarrito:
                        AbrirCarrito();
                        Informar($"Carrito abierto. Llevas {TextoJuegos(carrito.Cantidad)}, total {FormatoMoneda.FormatearHablado(carrito.Total)}.",
                                 EstadoMensaje.Normal,
                                 $"Carrito abierto: {TextoJuegos(carrito.Cantidad)}, total {FormatoMoneda.Formatear(carrito.Total)}.");
                        break;

                    case ComandoVoz.CerrarCarrito:
                        Informar(CerrarCarrito() ? "Carrito cerrado." : "El carrito no estaba abierto.", EstadoMensaje.Normal);
                        break;

                    case ComandoVoz.VaciarCarrito:
                        int quitados = carrito.Cantidad;
                        carrito.Vaciar();
                        Informar(quitados == 0 ? "El carrito ya estaba vacío." : $"Carrito vaciado. Se han quitado {TextoJuegos(quitados)}.",
                                 EstadoMensaje.Normal);
                        break;

                    case ComandoVoz.Buscar:
                        txtBuscar.Text = e.Argumento ?? string.Empty;
                        Seleccionar(TarjetasVisibles().FirstOrDefault());
                        Informar(tarjetaSeleccionada == null
                                     ? $"No se ha encontrado {e.Argumento}."
                                     : $"Mostrando {tarjetaSeleccionada.Titulo}, {FormatoMoneda.FormatearHablado(tarjetaSeleccionada.Precio)}.",
                                 EstadoMensaje.Normal);
                        break;

                    case ComandoVoz.VerTodos:
                        txtBuscar.Clear();
                        Informar($"Mostrando los {TarjetasVisibles().Count} juegos del catálogo.", EstadoMensaje.Normal);
                        break;

                    case ComandoVoz.RecargarCatalogo:
                        await CargarCatalogoAsync();
                        Informar($"Catálogo recargado: {juegos.Count} juegos.", EstadoMensaje.Normal);
                        break;

                    case ComandoVoz.Ayuda:
                        panelAyuda.Visibility = Visibility.Visible;
                        // Se lee un resumen; la lista completa queda en pantalla
                        Informar("Puedes decir, por ejemplo: siguiente juego, añadir al carrito, ver carrito o buscar y el título. " +
                                 "Tienes todas las órdenes en pantalla.",
                                 EstadoMensaje.Normal, "Órdenes de voz: " + string.Join(" · ", ControladorVoz.OrdenesDisponibles));
                        break;
                }
            }
            finally
            {
                ordenPorVoz = false;
            }
        }

        // TC 03: no se ejecuta ninguna acción, solo se avisa al usuario
        private void MostrarInteraccionNoReconocida(InteraccionNoReconocidaEventArgs e)
        {
            txtReconocido.Text = ControladorVoz.MensajeNoReconocida;
            txtReconocido.Foreground = (Brush)FindResource("ColorPeligro");
            string detalle = string.IsNullOrWhiteSpace(e.TextoProbable)
                ? ""
                : $" (lo más parecido: \"{e.TextoProbable}\", confianza {e.Confianza:P0})".Replace(" ", " ");
            MostrarEstado(ControladorVoz.MensajeNoReconocida + detalle + ". No se ha ejecutado ninguna acción.", EstadoMensaje.Error);
            voz.Hablar(ControladorVoz.MensajeNoReconocida);
        }

        private void MostrarEstadoVoz(EstadoVozEventArgs e)
        {
            switch (e.Estado)
            {
                case EstadoVoz.Escuchando:
                    iconoMicrofono.Text = IconoMicrofono;
                    txtMicrofono.Text = "Escuchando";
                    btnMicrofono.Background = (Brush)FindResource("ColorExito");
                    btnMicrofono.Foreground = Brushes.Black;
                    break;
                case EstadoVoz.Hablando:
                    iconoMicrofono.Text = IconoAltavoz;
                    txtMicrofono.Text = "Hablando";
                    btnMicrofono.Background = (Brush)FindResource("ColorAcento");
                    btnMicrofono.Foreground = Brushes.Black;
                    return; // el mensaje de la respuesta ya está en la barra de estado
                case EstadoVoz.Desactivado:
                    iconoMicrofono.Text = IconoMicrofono;
                    txtMicrofono.Text = "Desactivado";
                    btnMicrofono.ClearValue(BackgroundProperty);
                    btnMicrofono.ClearValue(ForegroundProperty);
                    break;
                case EstadoVoz.Error:
                    iconoMicrofono.Text = IconoMicrofono;
                    txtMicrofono.Text = "Sin voz";
                    btnMicrofono.Background = (Brush)FindResource("ColorPeligro");
                    btnMicrofono.Foreground = Brushes.White;
                    MostrarEstado(e.Mensaje, EstadoMensaje.Error);
                    return;
            }

            // Solo se muestra si no hay un mensaje más reciente de una acción
            if (string.IsNullOrEmpty(txtEstado.Text) || txtEstado.Text.StartsWith("Catálogo cargado", StringComparison.Ordinal))
            {
                MostrarEstado(e.Mensaje, EstadoMensaje.Normal);
            }
        }

        /// <summary>Muestra el mensaje en la barra de estado y, si la orden fue por voz, lo dice en voz alta.</summary>
        private void Informar(string textoHablado, EstadoMensaje tipo, string? textoEscrito = null)
        {
            MostrarEstado(textoEscrito ?? textoHablado, tipo);
            Responder(textoHablado);
        }

        private void Responder(string texto)
        {
            if (ordenPorVoz)
            {
                voz.Hablar(texto);
            }
        }

        private void BtnAyuda_Click(object sender, RoutedEventArgs e) =>
            panelAyuda.Visibility = panelAyuda.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;

        #endregion

        #region Teclado y barra de estado

        private enum EstadoMensaje { Normal, Exito, Aviso, Error }

        private void MostrarEstado(string texto, EstadoMensaje tipo)
        {
            txtEstado.Text = texto;
            txtEstado.ToolTip = texto;
            txtEstado.Foreground = (Brush)FindResource(tipo switch
            {
                EstadoMensaje.Exito => "ColorExito",
                EstadoMensaje.Aviso => "ColorAviso",
                EstadoMensaje.Error => "ColorPeligro",
                _ => "TextoSecundario"
            });
        }

        // Atajos: F5 recargar, Ctrl+F buscar, Ctrl+K carrito, Ctrl+M micrófono, F1 ayuda,
        // ←/→ cambiar de juego, Intro añadir el seleccionado, Esc limpiar la búsqueda.
        private async void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            bool enBuscador = txtBuscar.IsKeyboardFocusWithin;
            bool ctrl = Keyboard.Modifiers == ModifierKeys.Control;

            if (e.Key == Key.F5)
            {
                e.Handled = true;
                await CargarCatalogoAsync();
            }
            else if (ctrl && e.Key == Key.F)
            {
                e.Handled = true;
                txtBuscar.Focus();
                txtBuscar.SelectAll();
            }
            else if (ctrl && e.Key == Key.K)
            {
                e.Handled = true;
                AbrirCarrito();
            }
            else if (ctrl && e.Key == Key.M)
            {
                e.Handled = true;
                AlternarMicrofono();
            }
            else if (e.Key == Key.F1)
            {
                e.Handled = true;
                BtnAyuda_Click(sender, e);
            }
            else if (e.Key == Key.Escape && enBuscador)
            {
                e.Handled = true;
                txtBuscar.Clear();
            }
            else if (!enBuscador && (e.Key == Key.Right || e.Key == Key.Left))
            {
                e.Handled = true;
                MoverSeleccion(e.Key == Key.Right ? 1 : -1);
            }
            else if (!enBuscador && e.Key == Key.Enter && tarjetaSeleccionada != null && Keyboard.FocusedElement is not Button)
            {
                e.Handled = true;
                tarjetaSeleccionada.SimularClicAgregar();
            }
        }

        #endregion
    }
}
