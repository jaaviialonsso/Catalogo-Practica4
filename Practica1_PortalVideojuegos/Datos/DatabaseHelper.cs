using System.Data;
using System.IO;
using System.Text.Json;
using MySql.Data.MySqlClient;

namespace Practica1_PortalVideojuegos.Datos
{
    /// <summary>
    /// Clase encargada de todo lo relacionado con la conexión a MySQL.
    /// La cadena de conexión solo está aquí: si cambia el servidor, el puerto
    /// o la contraseña, se modifica en un único sitio y ninguna ventana la repite.
    /// </summary>
    public static class DatabaseHelper
    {
        // Práctica 4: la cadena ya no está escrita en el código. Se lee de
        // appsettings.json (usuario 'catalogo_app' creado en database.sql, que solo
        // puede leer y dar de alta usuarios y leer el catálogo; nunca root).
        // Si existe appsettings.local.json (no se sube a Git) tiene prioridad, para
        // poner otra contraseña o servidor sin tocar el repositorio.
        // Connection Timeout=5 -> si MySQL está parado, el error salta a los 5 segundos
        // en lugar de esperar los 15 que vienen por defecto.
        private static readonly Lazy<string> CadenaConexion = new(LeerCadenaConexion);

        /// <summary>
        /// Crea una conexión y la abre. Hay que usarla dentro de un 'using'
        /// para que se cierre sola al terminar, incluso si salta una excepción.
        /// Si el servidor no responde, lanza MySqlException y la ventana que la
        /// pidió se encarga de mostrar el mensaje (aquí no se toca la interfaz).
        /// </summary>
        public static async Task<MySqlConnection> AbrirConexionAsync()
        {
            var conexion = new MySqlConnection(CadenaConexion.Value);
            try
            {
                // Abrir en asíncrono evita que la ventana se quede congelada
                // mientras se intenta conectar (se nota mucho con el servidor parado).
                await conexion.OpenAsync();
                return conexion;
            }
            catch
            {
                // Si no se ha podido abrir, se libera el objeto antes de relanzar el error.
                conexion.Dispose();
                throw;
            }
        }

        /// <summary>
        /// Cierra la conexión si sigue abierta. Con 'using' no hace falta llamarlo
        /// (Dispose ya la cierra), pero lo dejo para usarlo de forma explícita.
        /// </summary>
        public static void CerrarConexion(MySqlConnection? conexion)
        {
            if (conexion != null && conexion.State != ConnectionState.Closed)
            {
                conexion.Close();
            }
        }

        /// <summary>
        /// Busca la cadena "ConnectionStrings:Catalogo" primero en appsettings.local.json
        /// y después en appsettings.json, ambos junto al ejecutable.
        /// </summary>
        private static string LeerCadenaConexion()
        {
            foreach (string archivo in new[] { "appsettings.local.json", "appsettings.json" })
            {
                string ruta = Path.Combine(AppContext.BaseDirectory, archivo);
                if (!File.Exists(ruta))
                {
                    continue;
                }

                using JsonDocument json = JsonDocument.Parse(File.ReadAllText(ruta));
                if (json.RootElement.TryGetProperty("ConnectionStrings", out JsonElement cadenas) &&
                    cadenas.TryGetProperty("Catalogo", out JsonElement cadena) &&
                    !string.IsNullOrWhiteSpace(cadena.GetString()))
                {
                    return cadena.GetString()!;
                }
            }

            throw new InvalidOperationException(
                "No se encuentra la cadena de conexión 'Catalogo' en appsettings.json.");
        }
    }
}
