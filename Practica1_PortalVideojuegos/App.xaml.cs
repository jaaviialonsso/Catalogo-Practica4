using System.IO;
using System.Windows;

namespace Practica1_PortalVideojuegos
{
    /// <summary>
    /// Aplicación del catálogo. Arranca en la ventana de inicio de sesión (F_Login)
    /// y lee los argumentos de la línea de órdenes.
    /// </summary>
    /// <remarks>
    /// Argumento admitido: <c>--audio-wav &lt;ruta&gt;</c>. La interfaz por voz deja de
    /// escuchar el micrófono y reconoce el audio de archivos WAV. La ruta puede ser
    /// un archivo (se reconoce una vez) o una carpeta (se reconoce cada WAV que se
    /// copie en ella). Sirve para las pruebas automáticas con audio real.
    /// </remarks>
    public partial class App : Application
    {
        /// <summary>
        /// Archivo o carpeta de audio WAV indicado con <c>--audio-wav</c>, o <c>null</c>
        /// para usar el micrófono (valor por defecto).
        /// </summary>
        public static string? RutaAudioWav { get; private set; }

        /// <inheritdoc/>
        protected override void OnStartup(StartupEventArgs e)
        {
            int posicion = Array.FindIndex(e.Args, a => a.Equals("--audio-wav", StringComparison.OrdinalIgnoreCase));
            if (posicion >= 0 && posicion + 1 < e.Args.Length)
            {
                RutaAudioWav = Path.GetFullPath(e.Args[posicion + 1]);
            }

            base.OnStartup(e);
        }
    }
}
