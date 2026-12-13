using Catalogo.Componentes;
using Xunit;

namespace Catalogo.Tests
{
    /// <summary>Pruebas de los datos del evento y del formato de precios de la biblioteca.</summary>
    public class CarritoEventArgsTests
    {
        [Fact]
        public void Constructor_GuardaLosDatosDelJuego()
        {
            var e = new CarritoEventArgs(7, "Forza Horizon 5", "Xbox Series X", 39.99m);

            Assert.Equal(7, e.JuegoId);
            Assert.Equal("Forza Horizon 5", e.Titulo);
            Assert.Equal("Xbox Series X", e.Plataforma);
            Assert.Equal(39.99m, e.Precio);
        }

        [Fact]
        public void Propiedades_SonDeSoloLectura()
        {
            foreach (var propiedad in typeof(CarritoEventArgs).GetProperties())
            {
                Assert.False(propiedad.CanWrite, $"{propiedad.Name} no debería tener set");
            }
        }

        [Theory]
        [InlineData("59.99", "59,99 €")]
        [InlineData("0", "0,00 €")]
        [InlineData("154.97", "154,97 €")]
        [InlineData("1234.5", "1.234,50 €")]
        public void FormatoMoneda_UsaFormatoEspanol(string importe, string esperado)
        {
            decimal valor = decimal.Parse(importe, System.Globalization.CultureInfo.InvariantCulture);

            Assert.Equal(esperado, FormatoMoneda.Formatear(valor));
        }
    }
}
