using Catalogo.Componentes;
using Practica1_PortalVideojuegos.Modelos;
using Practica1_PortalVideojuegos.Servicios;
using Xunit;

namespace Catalogo.Tests
{
    /// <summary>Pruebas unitarias de <see cref="Carrito"/>.</summary>
    public class CarritoTests
    {
        private static readonly Juego EldenRing = new() { Id = 1, Titulo = "Elden Ring", Plataforma = "PC", Precio = 59.99m };
        private static readonly Juego RainbowSix = new() { Id = 3, Titulo = "Rainbow Six Siege", Plataforma = "Xbox Series X", Precio = 19.95m };
        private static readonly Juego HollowKnight = new() { Id = 4, Titulo = "Hollow Knight", Plataforma = "Nintendo Switch", Precio = 14.79m };

        [Fact]
        public void CarritoNuevo_EstaVacio()
        {
            var carrito = new Carrito();

            Assert.Equal(0, carrito.Cantidad);
            Assert.Equal(0m, carrito.Total);
            Assert.Empty(carrito.Juegos);
        }

        [Fact]
        public void Agregar_JuegoNuevo_SubeCantidadYTotal()
        {
            var carrito = new Carrito();

            bool agregado = carrito.Agregar(EldenRing);

            Assert.True(agregado);
            Assert.Equal(1, carrito.Cantidad);
            Assert.Equal(59.99m, carrito.Total);
            Assert.Same(EldenRing, Assert.Single(carrito.Juegos));
        }

        [Fact]
        public void Agregar_JuegoRepetido_NoSeDuplica()
        {
            var carrito = new Carrito();
            carrito.Agregar(EldenRing);

            bool agregado = carrito.Agregar(new Juego { Id = 1, Titulo = "Elden Ring", Plataforma = "PC", Precio = 59.99m });

            Assert.False(agregado);
            Assert.Equal(1, carrito.Cantidad);
            Assert.Equal(59.99m, carrito.Total);
        }

        [Fact]
        public void Total_ConDecimales_EsLaSumaExacta()
        {
            var carrito = new Carrito();
            carrito.Agregar(RainbowSix);
            carrito.Agregar(HollowKnight);
            carrito.Agregar(EldenRing);

            // 19,95 + 14,79 + 59,99 = 94,73 exactos (decimal, sin errores de redondeo)
            Assert.Equal(94.73m, carrito.Total);
            Assert.Equal("94,73 €", FormatoMoneda.Formatear(carrito.Total));
        }

        [Fact]
        public void Quitar_JuegoExistente_LoEliminaYActualizaTotal()
        {
            var carrito = new Carrito();
            carrito.Agregar(RainbowSix);
            carrito.Agregar(HollowKnight);

            bool quitado = carrito.Quitar(RainbowSix.Id);

            Assert.True(quitado);
            Assert.Equal(1, carrito.Cantidad);
            Assert.Equal(14.79m, carrito.Total);
            Assert.False(carrito.Contiene(RainbowSix.Id));
        }

        [Fact]
        public void Quitar_JuegoQueNoEsta_DevuelveFalseYNoCambiaNada()
        {
            var carrito = new Carrito();
            carrito.Agregar(EldenRing);

            Assert.False(carrito.Quitar(999));
            Assert.Equal(1, carrito.Cantidad);
        }

        [Fact]
        public void Vaciar_DejaCantidadYTotalACero()
        {
            var carrito = new Carrito();
            carrito.Agregar(EldenRing);
            carrito.Agregar(RainbowSix);

            carrito.Vaciar();

            Assert.Equal(0, carrito.Cantidad);
            Assert.Equal(0m, carrito.Total);
            Assert.Equal("0,00 €", FormatoMoneda.Formatear(carrito.Total));
        }

        [Fact]
        public void CarritoCambiado_SeLanzaAlAgregarQuitarYVaciar()
        {
            var carrito = new Carrito();
            int avisos = 0;
            carrito.CarritoCambiado += (_, _) => avisos++;

            carrito.Agregar(EldenRing);
            carrito.Agregar(RainbowSix);
            carrito.Quitar(EldenRing.Id);
            carrito.Vaciar();

            Assert.Equal(4, avisos);
        }

        [Fact]
        public void CarritoCambiado_NoSeLanzaSiNoCambiaNada()
        {
            var carrito = new Carrito();
            carrito.Agregar(EldenRing);
            int avisos = 0;
            carrito.CarritoCambiado += (_, _) => avisos++;

            carrito.Agregar(EldenRing); // repetido
            carrito.Quitar(999);        // no está
            new Carrito().Vaciar();     // otro carrito, ya vacío

            Assert.Equal(0, avisos);
        }

        [Fact]
        public void CarritoCambiado_EmisorEsElPropioCarrito()
        {
            var carrito = new Carrito();
            object? emisor = null;
            carrito.CarritoCambiado += (s, _) => emisor = s;

            carrito.Agregar(EldenRing);

            Assert.Same(carrito, emisor);
        }

        [Fact]
        public void Agregar_Null_LanzaExcepcion()
        {
            Assert.Throws<ArgumentNullException>(() => new Carrito().Agregar(null!));
        }

        [Fact]
        public void Juegos_EsDeSoloLectura()
        {
            var carrito = new Carrito();
            carrito.Agregar(EldenRing);

            Assert.IsNotType<List<Juego>>(carrito.Juegos);
            Assert.Throws<NotSupportedException>(() => ((ICollection<Juego>)carrito.Juegos).Clear());
        }
    }
}
