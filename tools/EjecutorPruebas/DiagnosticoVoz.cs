using System.Speech.Recognition;

namespace EjecutorPruebas;

/// <summary>
/// Diagnóstico de la prueba acústica (--diagnostico-voz): escucha el micrófono por defecto
/// igual que la aplicación mientras suena una orden por los altavoces y muestra qué oye.
/// </summary>
internal static class DiagnosticoVoz
{
    public static void Ejecutar(string wav)
    {
        using VolumenAltavoces altavoces = VolumenAltavoces.Activar(100);
        using VolumenAltavoces microfono = VolumenAltavoces.ActivarMicrofono(100);
        Console.WriteLine("Altavoces y micrófono al 100 % (original altavoces: " + altavoces.EstadoOriginal + "; micrófono: " + microfono.EstadoOriginal + ")");
        RecognizerInfo info = SpeechRecognitionEngine.InstalledRecognizers().First(r => r.Culture.Name == "es-ES");
        using var motor = new SpeechRecognitionEngine(info);
        var gb = new GrammarBuilder { Culture = info.Culture };
        gb.Append(new Choices("siguiente juego", "juego anterior", "añadir al carrito", "ver carrito", "cerrar carrito", "vaciar carrito", "ayuda"));
        motor.LoadGrammar(new Grammar(gb));
        motor.SetInputToDefaultAudioDevice();
        Console.WriteLine($"Entrada: {motor.AudioFormat?.SamplesPerSecond} Hz, {motor.AudioFormat?.BitsPerSample} bits, {motor.AudioFormat?.ChannelCount} canal(es)");
        int nivelMaximo = 0;
        motor.AudioLevelUpdated += (_, e) => nivelMaximo = Math.Max(nivelMaximo, e.AudioLevel);
        motor.SpeechHypothesized += (_, e) => Console.WriteLine($"  hipótesis: {e.Result.Text} ({e.Result.Confidence:F2})");
        motor.SpeechRecognized += (_, e) => Console.WriteLine($"  RECONOCIDO: {e.Result.Text} ({e.Result.Confidence:F2})");
        motor.SpeechRecognitionRejected += (_, e) => Console.WriteLine($"  rechazado: '{e.Result.Text}' ({e.Result.Confidence:F2})");
        int nivelFrase = 0;
        motor.SpeechDetected += (_, _) => nivelFrase = 0;
        motor.AudioLevelUpdated += (_, e) => nivelFrase = Math.Max(nivelFrase, e.AudioLevel);
        motor.SpeechRecognitionRejected += (_, e) => Console.WriteLine($"    (nivel máximo de la frase rechazada: {nivelFrase}, duración {e.Result.Audio?.Duration.TotalMilliseconds:F0} ms)");
        motor.SpeechRecognized += (_, e) => Console.WriteLine($"    (nivel máximo de la frase reconocida: {nivelFrase}, duración {e.Result.Audio?.Duration.TotalMilliseconds:F0} ms)");
        motor.RecognizeAsync(RecognizeMode.Multiple);
        nivelMaximo = 0;
        Console.WriteLine("Ruido ambiente durante 20 s (sin reproducir nada)…");
        Thread.Sleep(20000);
        Console.WriteLine($"  nivel de audio máximo del ambiente: {nivelMaximo}");
        for (int i = 1; i <= 3; i++)
        {
            nivelMaximo = 0;
            Thread.Sleep(1000);
            Console.WriteLine($"Reproducción {i}");
            Audio.Reproducir(wav);
            Thread.Sleep(2500);
            Console.WriteLine($"  nivel de audio máximo (0-100): {nivelMaximo}");
        }
        motor.RecognizeAsyncCancel();
    }
}
