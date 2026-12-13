using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EjecutorPruebas;

/// <summary>Imagen de evidencia de un caso, con su pie de figura.</summary>
internal sealed record Evidencia(string Archivo, string Pie);

/// <summary>Resultado de un caso de prueba, tal como se guarda en resultados.json.</summary>
internal sealed class ResultadoCaso
{
    public required string Id { get; init; }
    public required string Titulo { get; init; }
    public required string Bloque { get; init; }
    public required string Descripcion { get; init; }
    public required string ResultadoEsperado { get; init; }
    public List<string> Pasos { get; } = new();
    public string ResultadoObtenido { get; set; } = "";
    public string Estado { get; set; } = "FALLO";
    public List<Evidencia> Capturas { get; } = new();
    public string Inicio { get; set; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
}

/// <summary>Conjunto de resultados de una ejecución de la batería.</summary>
internal sealed class Informe
{
    public string Fecha { get; set; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    public string Entorno { get; set; } = "";
    public string ModoVoz { get; set; } = "";
    public List<ResultadoCaso> Casos { get; } = new();

    public void Guardar(string ruta)
    {
        var opciones = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never
        };
        File.WriteAllText(ruta, JsonSerializer.Serialize(this, opciones));
    }
}
