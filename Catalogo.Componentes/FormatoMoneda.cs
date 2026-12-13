using System.Globalization;

namespace Catalogo.Componentes
{
    /// <summary>
    /// Formato único de los precios en toda la aplicación: cultura es-ES, dos
    /// decimales y el símbolo del euro detrás (59,99 €).
    /// </summary>
    public static class FormatoMoneda
    {
        /// <summary>Cultura española que se usa para los precios.</summary>
        public static CultureInfo Cultura { get; } = CultureInfo.GetCultureInfo("es-ES");

        /// <summary>
        /// Devuelve el importe con el formato del catálogo, por ejemplo <c>154,97 €</c>.
        /// </summary>
        /// <param name="importe">Importe en euros.</param>
        public static string Formatear(decimal importe) => importe.ToString("N2", Cultura) + " €";

        /// <summary>
        /// Importe para leerlo en voz alta, por ejemplo <c>89,98 euros</c>.
        /// </summary>
        /// <param name="importe">Importe en euros.</param>
        public static string FormatearHablado(decimal importe) => importe.ToString("N2", Cultura) + " euros";
    }
}
