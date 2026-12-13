using System.Diagnostics;
using System.Globalization;
using MySql.Data.MySqlClient;

namespace EjecutorPruebas;

/// <summary>Fila de la tabla Juegos leída directamente de MySQL.</summary>
internal sealed record FilaJuego(int Id, string Titulo, string Plataforma, decimal Precio, string? Caratula)
{
    public string PrecioTexto => Precio.ToString("N2", CultureInfo.GetCultureInfo("es-ES")) + " €";
}

/// <summary>Acceso a MySQL para preparar la BD y comprobar los datos de la interfaz.</summary>
internal sealed class BaseDatos
{
    private readonly string mysqlExe;
    private readonly string archivoCnf;
    private readonly string cadenaConexion;

    public BaseDatos(string mysqlExe, string archivoCnf)
    {
        this.mysqlExe = mysqlExe;
        this.archivoCnf = archivoCnf;
        cadenaConexion = LeerCadena(archivoCnf);
    }

    public string MysqlExe => mysqlExe;
    public string ArchivoCnf => archivoCnf;

    /// <summary>Ejecuta un script .sql con mysql.exe y devuelve la salida.</summary>
    public string EjecutarScript(string rutaScript, string directorio)
    {
        var info = new ProcessStartInfo(mysqlExe, $"--defaults-extra-file=\"{archivoCnf}\" -t")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = directorio,
            UseShellExecute = false
        };
        using Process p = Process.Start(info)!;
        p.StandardInput.Write(File.ReadAllText(rutaScript));
        p.StandardInput.Close();
        string salida = p.StandardOutput.ReadToEnd();
        string error = p.StandardError.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0)
        {
            throw new InvalidOperationException($"mysql.exe terminó con código {p.ExitCode}: {error}");
        }
        return salida;
    }

    public List<FilaJuego> LeerJuegos()
    {
        using var con = new MySqlConnection(cadenaConexion);
        con.Open();
        using var cmd = new MySqlCommand("SELECT Id, Titulo, Plataforma, Precio, Caratula FROM catalogo_videojuegos.Juegos ORDER BY Id", con);
        using var r = cmd.ExecuteReader();
        var lista = new List<FilaJuego>();
        while (r.Read())
        {
            lista.Add(new FilaJuego(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetDecimal(3), r.IsDBNull(4) ? null : r.GetString(4)));
        }
        return lista;
    }

    public string VersionServidor()
    {
        using var con = new MySqlConnection(cadenaConexion);
        con.Open();
        return "MySQL " + con.ServerVersion;
    }

    // Construye la cadena de conexión a partir del [client] del archivo .cnf local
    private static string LeerCadena(string cnf)
    {
        var valores = File.ReadAllLines(cnf)
            .Select(l => l.Split('=', 2))
            .Where(p => p.Length == 2)
            .ToDictionary(p => p[0].Trim(), p => p[1].Trim().Trim('"'));
        return $"Server={valores.GetValueOrDefault("host", "localhost")};Port={valores.GetValueOrDefault("port", "3306")};" +
               $"Uid={valores["user"]};Pwd={valores["password"]};CharSet=utf8mb4;";
    }
}
