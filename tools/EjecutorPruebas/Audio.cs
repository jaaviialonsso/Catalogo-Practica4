using System.Media;
using System.Speech.AudioFormat;
using System.Speech.Synthesis;

namespace EjecutorPruebas;

/// <summary>
/// Genera las órdenes habladas en WAV con la voz española de Windows y las reproduce
/// por los altavoces (prueba acústica real).
/// </summary>
internal static class Audio
{
    /// <summary>Genera un WAV (16 kHz, 16 bits, mono) con la frase en español.</summary>
    public static void GenerarWav(string frase, string ruta)
    {
        using var voz = new SpeechSynthesizer();
        InstalledVoice? es = voz.GetInstalledVoices().FirstOrDefault(v => v.VoiceInfo.Culture.Name.StartsWith("es"));
        if (es == null)
        {
            throw new InvalidOperationException("No hay ninguna voz en español instalada para generar los WAV.");
        }
        voz.SelectVoice(es.VoiceInfo.Name);
        voz.Rate = -1;
        voz.SetOutputToWaveFile(ruta, new SpeechAudioFormatInfo(16000, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
        var pb = new PromptBuilder(es.VoiceInfo.Culture);
        pb.AppendBreak(TimeSpan.FromMilliseconds(400));
        pb.AppendText(frase);
        pb.AppendBreak(TimeSpan.FromMilliseconds(700));
        voz.Speak(pb);
        voz.SetOutputToNull();
    }

    /// <summary>Reproduce el WAV por el dispositivo de salida por defecto y espera a que termine.</summary>
    public static void Reproducir(string ruta)
    {
        using var reproductor = new SoundPlayer(ruta);
        reproductor.PlaySync();
    }
}
