using System.Data.Common;
using MySql.Data.MySqlClient;
using Practica1_PortalVideojuegos.Modelos;

namespace Practica1_PortalVideojuegos.Datos
{
    /// <summary>
    /// Acceso a la tabla <c>Juegos</c>. Toda la SQL del catálogo está aquí: las
    /// ventanas solo piden la lista de juegos y no saben nada de MySQL.
    /// </summary>
    public class JuegoRepositorio
    {
        /// <summary>
        /// Lee todos los juegos ordenados por su Id (orden de alta).
        /// </summary>
        /// <returns>Lista de juegos; vacía si la tabla no tiene filas.</returns>
        /// <exception cref="CatalogoNoDisponibleException">
        /// Si MySQL no responde o la consulta falla. Lleva un mensaje pensado para el usuario.
        /// </exception>
        public async Task<List<Juego>> ObtenerTodosAsync()
        {
            const string sql = "SELECT Id, Titulo, Plataforma, Precio, Caratula, Descripcion " +
                               "FROM Juegos ORDER BY Id";
            try
            {
                using MySqlConnection conexion = await DatabaseHelper.AbrirConexionAsync();
                using var comando = new MySqlCommand(sql, conexion);
                using DbDataReader lector = await comando.ExecuteReaderAsync();

                var juegos = new List<Juego>();
                while (await lector.ReadAsync())
                {
                    juegos.Add(LeerJuego(lector));
                }
                return juegos;
            }
            catch (MySqlException ex)
            {
                throw new CatalogoNoDisponibleException(MensajeError(ex), ex);
            }
        }

        private static Juego LeerJuego(DbDataReader lector) => new()
        {
            Id = lector.GetInt32(0),
            Titulo = lector.GetString(1),
            Plataforma = lector.GetString(2),
            Precio = lector.GetDecimal(3),
            Caratula = lector.IsDBNull(4) ? null : lector.GetString(4),
            Descripcion = lector.IsDBNull(5) ? null : lector.GetString(5)
        };

        private static string MensajeError(MySqlException ex) =>
            ex.Number == (int)MySqlErrorCode.UnableToConnectToHost
                ? "No se puede cargar el catálogo: el servidor MySQL no responde. " +
                  "Comprueba que el servicio MySQL está iniciado y pulsa «Recargar catálogo»."
                : "No se puede cargar el catálogo (error de base de datos " + ex.Number + "): " + ex.Message;
    }

    /// <summary>
    /// Error al leer el catálogo. Su <see cref="Exception.Message"/> se puede mostrar
    /// directamente al usuario.
    /// </summary>
    public class CatalogoNoDisponibleException : Exception
    {
        /// <summary>Crea la excepción con el mensaje para el usuario y el error original.</summary>
        /// <param name="mensaje">Mensaje claro para el usuario.</param>
        /// <param name="interna">Excepción de MySQL que la provocó.</param>
        public CatalogoNoDisponibleException(string mensaje, Exception interna) : base(mensaje, interna)
        {
        }
    }
}
