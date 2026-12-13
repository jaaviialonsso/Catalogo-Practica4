using System.Diagnostics;
using System.Globalization;
using System.Text;
using FlaUI.Core.AutomationElements;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace EjecutorPruebas;

/// <summary>
/// Graba el vídeo de la interfaz natural (--video): la ventana de la aplicación con ffmpeg
/// (gdigrab) y el sonido del equipo (WASAPI loopback: las órdenes que suenan por los
/// altavoces y las respuestas habladas de la aplicación). Añade rótulos con el caso de prueba.
/// </summary>
internal sealed class Video
{
    private readonly string ffmpeg;
    private readonly string carpetaTrabajo;
    private readonly string carpetaEntradaWav;
    private readonly List<(TimeSpan Inicio, TimeSpan Fin, string Texto)> rotulos = new();
    private readonly Stopwatch reloj = new();

    public Video(string ffmpeg, string carpetaTrabajo, string carpetaEntradaWav)
    {
        this.ffmpeg = ffmpeg;
        this.carpetaTrabajo = carpetaTrabajo;
        this.carpetaEntradaWav = carpetaEntradaWav;
        Directory.CreateDirectory(carpetaTrabajo);
    }

    /// <summary>Órdenes de la demostración: (frase, rótulo).</summary>
    public static readonly (string Frase, string Rotulo)[] Guion =
    {
        ("ayuda", "Orden «ayuda»: muestra las órdenes disponibles y las resume en voz alta"),
        ("siguiente juego", "TC 01 · Orden reconocida: «siguiente juego» (mira la barra de estado)"),
        ("añadir al carrito", "TC 02 · «añadir al carrito»: el contador y el total cambian sin teclado ni ratón"),
        ("buscar Gran Turismo siete", "«buscar Gran Turismo siete»: gramática generada con los títulos de la BD"),
        ("añadir al carrito", "TC 02 · «añadir al carrito»: segundo juego, la respuesta dice el total"),
        ("ver carrito", "«ver carrito»: abre la ventana Carrito"),
        ("cerrar carrito", "«cerrar carrito»"),
        ("qué tiempo hace mañana", "TC 03 · Frase que no es una orden → «Interacción no reconocida», no se ejecuta nada"),
        ("vaciar carrito", "«vaciar carrito»: la aplicación sigue funcionando con normalidad")
    };

    public static string ClaveWav(string frase) =>
        "video_" + new string(frase.Normalize(NormalizationForm.FormD)
            .Where(ch => char.IsLetterOrDigit(ch) || ch == ' ').ToArray()).Replace(' ', '_').ToLowerInvariant();

    /// <summary>
    /// Ejecuta el guion sobre la Home ya abierta y genera el MP4 final.
    /// </summary>
    public void Grabar(Window home, Func<string, string> rutaWav, Action<Window> esperarSilencio, string mp4Final)
    {
        string mp4Bruto = Path.Combine(carpetaTrabajo, "pantalla.mp4");
        string wavSonido = Path.Combine(carpetaTrabajo, "sonido.wav");
        File.Delete(mp4Bruto);

        Aplicacion.Frente(home);
        var zona = Captura.LimitesVisibles(home.Properties.NativeWindowHandle.Value);
        int ancho = zona.Width / 2 * 2, alto = zona.Height / 2 * 2;

        // 1) Vídeo de la zona de la ventana (incluye la ventana Carrito cuando se abre encima)
        var info = new ProcessStartInfo(ffmpeg,
            $"-hide_banner -loglevel error -y -f gdigrab -framerate 30 -draw_mouse 0 " +
            $"-offset_x {zona.X} -offset_y {zona.Y} -video_size {ancho}x{alto} -i desktop " +
            $"-c:v libx264 -preset veryfast -crf 20 -pix_fmt yuv420p \"{mp4Bruto}\"")
        {
            RedirectStandardInput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using Process grabador = Process.Start(info)!;
        try
        {
            GrabarGuion(home, rutaWav, esperarSilencio, grabador, mp4Bruto, wavSonido);
        }
        finally
        {
            // Pase lo que pase, ffmpeg no se queda grabando
            if (!grabador.HasExited)
            {
                grabador.Kill();
            }
        }

        // 3) Montaje: vídeo + sonido sincronizado + rótulos, H.264 1280 px de ancho
        string srt = Path.Combine(carpetaTrabajo, "rotulos.srt");
        File.WriteAllText(srt, GenerarSrt(), new UTF8Encoding(false));
        string desfase = desfaseAudio.TotalSeconds.ToString("0.000", CultureInfo.InvariantCulture);
        Ejecutar($"-hide_banner -loglevel error -y -i pantalla.mp4 -itsoffset {desfase} -i sonido.wav " +
                 "-vf \"scale=1280:-2,pad=1280:ih+50:0:0:0x0A0A12,subtitles=rotulos.srt:force_style='FontName=Segoe UI,FontSize=7,Bold=1,PrimaryColour=&H00FFE500,Outline=0,Shadow=0,MarginV=5,WrapStyle=2'\" " +
                 "-c:v libx264 -preset medium -crf 23 -pix_fmt yuv420p -c:a aac -b:a 128k -ar 48000 -shortest -movflags +faststart " +
                 $"\"{mp4Final}\"");
    }

    private TimeSpan desfaseAudio;

    private void GrabarGuion(Window home, Func<string, string> rutaWav, Action<Window> esperarSilencio,
                             Process grabador, string mp4Bruto, string wavSonido)
    {
        Aplicacion.Esperar(() => File.Exists(mp4Bruto) && new FileInfo(mp4Bruto).Length > 0, 10000);
        reloj.Restart();

        // 2) Sonido del equipo en bucle invertido (lo que sale por los altavoces)
        using var sonido = new WasapiLoopbackCapture();
        // El bucle invertido no entrega datos si no suena nada: un flujo continuo de silencio
        // mantiene la pista de audio con la misma duración que el vídeo (sincronía)
        using var silencio = new WasapiOut();
        silencio.Init(new SilenceProvider(sonido.WaveFormat));
        silencio.Play();
        using var escritor = new WaveFileWriter(wavSonido, sonido.WaveFormat);
        using var detenido = new ManualResetEventSlim();
        sonido.DataAvailable += (_, e) => escritor.Write(e.Buffer, 0, e.BytesRecorded);
        sonido.RecordingStopped += (_, _) => detenido.Set();
        sonido.StartRecording();
        desfaseAudio = reloj.Elapsed;

        Rotulo(TimeSpan.Zero, TimeSpan.FromSeconds(3.5), "Práctica 4 · Interfaz natural por voz (System.Speech) · Javier Alonso Yañez");
        Thread.Sleep(3500);

        foreach (var (frase, rotulo) in Guion)
        {
            TimeSpan inicio = reloj.Elapsed;
            string wav = rutaWav(ClaveWav(frase));
            // El público oye la orden por los altavoces y la aplicación reconoce ese mismo audio
            Audio.Reproducir(wav);
            File.Copy(wav, Path.Combine(carpetaEntradaWav, $"{DateTime.Now:HHmmssfff}_{ClaveWav(frase)}.wav"));
            Thread.Sleep(600);
            esperarSilencio(home);
            Thread.Sleep(500);
            Rotulo(inicio, reloj.Elapsed, rotulo);
        }

        Rotulo(reloj.Elapsed, reloj.Elapsed + TimeSpan.FromSeconds(2), "Fin de la demostración · todas las órdenes reconocidas a partir de audio real");
        Thread.Sleep(2000);

        sonido.StopRecording();
        detenido.Wait(5000);
        silencio.Stop();
        grabador.StandardInput.Write('q');
        grabador.StandardInput.Flush();
        grabador.WaitForExit(20000);
        escritor.Flush();
    }

    private void Rotulo(TimeSpan inicio, TimeSpan fin, string texto) => rotulos.Add((inicio, fin, texto));

    private string GenerarSrt()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < rotulos.Count; i++)
        {
            var (inicio, fin, texto) = rotulos[i];
            sb.AppendLine((i + 1).ToString(CultureInfo.InvariantCulture));
            sb.AppendLine($"{Tiempo(inicio)} --> {Tiempo(fin)}");
            sb.AppendLine(texto);
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private static string Tiempo(TimeSpan t) => t.ToString(@"hh\:mm\:ss\,fff", CultureInfo.InvariantCulture);

    private void Ejecutar(string argumentos)
    {
        using Process p = Process.Start(new ProcessStartInfo(ffmpeg, argumentos)
        {
            WorkingDirectory = carpetaTrabajo,
            UseShellExecute = false,
            CreateNoWindow = true
        })!;
        p.WaitForExit();
        if (p.ExitCode != 0)
        {
            throw new InvalidOperationException("ffmpeg terminó con código " + p.ExitCode);
        }
    }
}
