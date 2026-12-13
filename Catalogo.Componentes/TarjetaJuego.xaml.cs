using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Catalogo.Componentes
{
    /// <summary>
    /// Tarjeta de un videojuego del catálogo: muestra la carátula, el título, la
    /// plataforma y el precio, con un botón «Añadir al carrito».
    /// </summary>
    /// <remarks>
    /// Es un control reutilizable: no sabe nada de la base de datos ni del carrito.
    /// Solo avisa con sus eventos (<see cref="AgregadoAlCarrito"/> y <see cref="VerDetalle"/>)
    /// y quien la usa decide qué hacer.
    /// </remarks>
    [ToolboxItem(true)]
    [DefaultEvent(nameof(AgregadoAlCarrito))]
    [DefaultProperty(nameof(Titulo))]
    [Description("Tarjeta de un videojuego con carátula, título, plataforma, precio y botón «Añadir al carrito».")]
    public partial class TarjetaJuego : UserControl
    {
        /// <summary>Título que muestra la tarjeta si no se indica otro.</summary>
        public const string TituloPorDefecto = "Título del juego";

        /// <summary>Plataforma que muestra la tarjeta si no se indica otra.</summary>
        public const string PlataformaPorDefecto = "PC";

        /// <summary>Color de acento por defecto (el cian del Portal Gamer).</summary>
        public const string ColorAcentoPorDefecto = "#FF00E5FF";

        private static readonly Color colorBorde = Color.FromRgb(0x3F, 0x3F, 0x5A);
        private static readonly Color colorHover = Color.FromRgb(0x8A, 0x8A, 0xB0);

        /// <summary>
        /// Imagen «Sin carátula» embebida en la biblioteca. Es el valor por defecto de
        /// <see cref="Caratula"/> y se usa también si se asigna <c>null</c>.
        /// </summary>
        public static ImageSource ImagenSinCaratula { get; } = CargarImagenSinCaratula();

        #region Propiedades de dependencia

        /// <summary>Identifica la propiedad <see cref="JuegoId"/>.</summary>
        public static readonly DependencyProperty JuegoIdProperty = DependencyProperty.Register(
            nameof(JuegoId), typeof(int), typeof(TarjetaJuego), new PropertyMetadata(0));

        /// <summary>Identifica la propiedad <see cref="Titulo"/>.</summary>
        public static readonly DependencyProperty TituloProperty = DependencyProperty.Register(
            nameof(Titulo), typeof(string), typeof(TarjetaJuego),
            new PropertyMetadata(TituloPorDefecto, AlCambiarTexto));

        /// <summary>Identifica la propiedad <see cref="Plataforma"/>.</summary>
        public static readonly DependencyProperty PlataformaProperty = DependencyProperty.Register(
            nameof(Plataforma), typeof(string), typeof(TarjetaJuego),
            new PropertyMetadata(PlataformaPorDefecto, AlCambiarTexto));

        /// <summary>Identifica la propiedad <see cref="Precio"/>.</summary>
        public static readonly DependencyProperty PrecioProperty = DependencyProperty.Register(
            nameof(Precio), typeof(decimal), typeof(TarjetaJuego),
            new PropertyMetadata(0m, AlCambiarTexto), EsPrecioValido);

        /// <summary>Identifica la propiedad <see cref="Caratula"/>.</summary>
        public static readonly DependencyProperty CaratulaProperty = DependencyProperty.Register(
            nameof(Caratula), typeof(ImageSource), typeof(TarjetaJuego),
            new PropertyMetadata(ImagenSinCaratula, AlCambiarCaratula, ForzarCaratula));

        /// <summary>Identifica la propiedad <see cref="Seleccionada"/>.</summary>
        public static readonly DependencyProperty SeleccionadaProperty = DependencyProperty.Register(
            nameof(Seleccionada), typeof(bool), typeof(TarjetaJuego),
            new PropertyMetadata(false, AlCambiarAspecto));

        /// <summary>Identifica la propiedad <see cref="ColorAcento"/>.</summary>
        public static readonly DependencyProperty ColorAcentoProperty = DependencyProperty.Register(
            nameof(ColorAcento), typeof(Color), typeof(TarjetaJuego),
            new PropertyMetadata((Color)ColorConverter.ConvertFromString(ColorAcentoPorDefecto), AlCambiarAcento));

        /// <summary>Identifica la propiedad <see cref="MostrarBoton"/>.</summary>
        public static readonly DependencyProperty MostrarBotonProperty = DependencyProperty.Register(
            nameof(MostrarBoton), typeof(bool), typeof(TarjetaJuego),
            new PropertyMetadata(true, AlCambiarMostrarBoton));

        #endregion

        /// <summary>Crea una tarjeta con los valores por defecto.</summary>
        public TarjetaJuego()
        {
            InitializeComponent();
            pincelCaratula.ImageSource = Caratula;
            ActualizarTextos();
            ActualizarAspecto();
        }

        #region Propiedades públicas (ventana Propiedades del diseñador)

        /// <summary>Id del juego en la base de datos. Por defecto 0.</summary>
        [Category("Juego")]
        [Description("Id del juego en la base de datos. Viaja en el CarritoEventArgs del evento AgregadoAlCarrito.")]
        [DefaultValue(0)]
        public int JuegoId
        {
            get => (int)GetValue(JuegoIdProperty);
            set => SetValue(JuegoIdProperty, value);
        }

        /// <summary>Título del juego. Si no cabe se corta con puntos suspensivos.</summary>
        [Category("Juego")]
        [Description("Título del juego. Si es muy largo se corta con «…» y se ve entero en la información sobre herramientas.")]
        [DefaultValue(TituloPorDefecto)]
        public string Titulo
        {
            get => (string)GetValue(TituloProperty);
            set => SetValue(TituloProperty, value);
        }

        /// <summary>Plataforma del juego (PC, PlayStation 5, Nintendo Switch...).</summary>
        [Category("Juego")]
        [Description("Plataforma en la que se vende el juego.")]
        [DefaultValue(PlataformaPorDefecto)]
        public string Plataforma
        {
            get => (string)GetValue(PlataformaProperty);
            set => SetValue(PlataformaProperty, value);
        }

        /// <summary>Precio en euros. Por defecto 0, que se muestra como «0,00 €».</summary>
        [Category("Juego")]
        [Description("Precio en euros. Se muestra con formato español: 59,99 €. No puede ser negativo.")]
        [DefaultValue(typeof(decimal), "0")]
        public decimal Precio
        {
            get => (decimal)GetValue(PrecioProperty);
            set => SetValue(PrecioProperty, value);
        }

        /// <summary>
        /// Imagen de la carátula. Por defecto (o si se asigna <c>null</c>) se muestra
        /// la imagen «Sin carátula» de la biblioteca.
        /// </summary>
        [Category("Juego")]
        [Description("Imagen de la carátula. Si no se asigna ninguna, se muestra la imagen «Sin carátula».")]
        public ImageSource Caratula
        {
            get => (ImageSource)GetValue(CaratulaProperty);
            set => SetValue(CaratulaProperty, value);
        }

        /// <summary>
        /// Indica si la tarjeta es la seleccionada (se resalta con el color de acento).
        /// La interfaz natural actúa sobre la tarjeta seleccionada.
        /// </summary>
        [Category("Juego")]
        [Description("Resalta la tarjeta. La interfaz natural (voz) actúa sobre el juego seleccionado.")]
        [DefaultValue(false)]
        public bool Seleccionada
        {
            get => (bool)GetValue(SeleccionadaProperty);
            set => SetValue(SeleccionadaProperty, value);
        }

        /// <summary>Color de la plataforma, del botón y del resaltado de selección.</summary>
        [Category("Juego")]
        [Description("Color de acento de la plataforma, el botón y el borde de selección.")]
        [DefaultValue(typeof(Color), ColorAcentoPorDefecto)]
        public Color ColorAcento
        {
            get => (Color)GetValue(ColorAcentoProperty);
            set => SetValue(ColorAcentoProperty, value);
        }

        /// <summary>Muestra u oculta el botón «Añadir al carrito».</summary>
        [Category("Juego")]
        [Description("Muestra u oculta el botón «Añadir al carrito».")]
        [DefaultValue(true)]
        public bool MostrarBoton
        {
            get => (bool)GetValue(MostrarBotonProperty);
            set => SetValue(MostrarBotonProperty, value);
        }

        #endregion

        #region Eventos

        /// <summary>
        /// Se lanza al pulsar «Añadir al carrito» (o al llamar a <see cref="SimularClicAgregar"/>).
        /// Lleva los datos del juego en un <see cref="CarritoEventArgs"/>.
        /// </summary>
        [Category("Juego")]
        [Description("Se produce al pulsar «Añadir al carrito». Lleva los datos del juego en un CarritoEventArgs.")]
        public event EventHandler<CarritoEventArgs>? AgregadoAlCarrito;

        /// <summary>
        /// Se lanza al hacer doble clic en la tarjeta para ver la ficha del juego.
        /// </summary>
        [Category("Juego")]
        [Description("Se produce al hacer doble clic en la tarjeta para ver el detalle del juego.")]
        public event EventHandler<CarritoEventArgs>? VerDetalle;

        /// <summary>Lanza el evento <see cref="AgregadoAlCarrito"/>.</summary>
        /// <param name="e">Datos del juego.</param>
        protected virtual void OnAgregadoAlCarrito(CarritoEventArgs e) => AgregadoAlCarrito?.Invoke(this, e);

        /// <summary>Lanza el evento <see cref="VerDetalle"/>.</summary>
        /// <param name="e">Datos del juego.</param>
        protected virtual void OnVerDetalle(CarritoEventArgs e) => VerDetalle?.Invoke(this, e);

        #endregion

        /// <summary>
        /// Produce exactamente el mismo clic que el botón «Añadir al carrito»: se lanza el
        /// evento <see cref="ButtonBase.ClickEvent"/> del botón y, desde él,
        /// <see cref="AgregadoAlCarrito"/>. Lo usan la interfaz natural y la ventana de detalle,
        /// así no se duplica la lógica.
        /// </summary>
        public void SimularClicAgregar() =>
            btnAgregar.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, btnAgregar));

        /// <inheritdoc/>
        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            ActualizarAspecto();
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            ActualizarAspecto();
        }

        /// <inheritdoc/>
        protected override void OnMouseDoubleClick(MouseButtonEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            // El doble clic sobre el botón no abre el detalle (sería un doble «añadir»)
            if (e.ChangedButton == MouseButton.Left && !btnAgregar.IsMouseOver)
            {
                e.Handled = true;
                OnVerDetalle(CrearArgumentos());
            }
        }

        private void BtnAgregar_Click(object sender, RoutedEventArgs e) => OnAgregadoAlCarrito(CrearArgumentos());

        private CarritoEventArgs CrearArgumentos() => new(JuegoId, Titulo, Plataforma, Precio);

        private void ActualizarTextos()
        {
            txtTitulo.Text = Titulo;
            txtTitulo.ToolTip = Titulo;
            txtPlataforma.Text = Plataforma;
            txtPrecio.Text = FormatoMoneda.Formatear(Precio);
            // Nombre accesible: lo leen los lectores de pantalla y las pruebas automáticas
            AutomationProperties.SetName(this, Titulo);
            AutomationProperties.SetName(btnAgregar, "Añadir al carrito " + Titulo);
        }

        private void ActualizarAspecto()
        {
            if (Seleccionada)
            {
                bordeTarjeta.BorderBrush = new SolidColorBrush(ColorAcento);
                bordeTarjeta.BorderThickness = new Thickness(3);
                sombra.Color = ColorAcento;
                sombra.BlurRadius = 22;
                sombra.ShadowDepth = 0;
                sombra.Opacity = 0.9;
            }
            else
            {
                bordeTarjeta.BorderBrush = new SolidColorBrush(IsMouseOver ? colorHover : colorBorde);
                bordeTarjeta.BorderThickness = new Thickness(2);
                sombra.Color = Colors.Black;
                sombra.BlurRadius = IsMouseOver ? 18 : 12;
                sombra.ShadowDepth = IsMouseOver ? 6 : 3;
                sombra.Opacity = 0.45;
            }

            distintivoSeleccion.Visibility = Seleccionada ? Visibility.Visible : Visibility.Collapsed;
            AutomationProperties.SetItemStatus(this, Seleccionada ? "Seleccionada" : string.Empty);
        }

        private static void AlCambiarTexto(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
            ((TarjetaJuego)d).ActualizarTextos();

        private static void AlCambiarAspecto(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
            ((TarjetaJuego)d).ActualizarAspecto();

        private static void AlCambiarCaratula(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
            ((TarjetaJuego)d).pincelCaratula.ImageSource = (ImageSource)e.NewValue;

        private static void AlCambiarAcento(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var tarjeta = (TarjetaJuego)d;
            tarjeta.Resources["PincelAcento"] = new SolidColorBrush((Color)e.NewValue);
            tarjeta.ActualizarAspecto();
        }

        private static void AlCambiarMostrarBoton(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
            ((TarjetaJuego)d).btnAgregar.Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;

        // Asignar null a Caratula vuelve a la imagen «Sin carátula»: la tarjeta nunca queda vacía
        private static object ForzarCaratula(DependencyObject d, object? valor) => valor ?? ImagenSinCaratula;

        private static bool EsPrecioValido(object valor) => (decimal)valor >= 0m;

        private static ImageSource CargarImagenSinCaratula()
        {
            var imagen = new BitmapImage();
            imagen.BeginInit();
            imagen.UriSource = new Uri("pack://application:,,,/Catalogo.Componentes;component/Recursos/sin_caratula.png");
            imagen.CacheOption = BitmapCacheOption.OnLoad;
            imagen.EndInit();
            imagen.Freeze();
            return imagen;
        }
    }
}
