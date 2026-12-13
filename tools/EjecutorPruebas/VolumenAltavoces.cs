using NAudio.CoreAudioApi;

namespace EjecutorPruebas;

/// <summary>
/// Silencio y volumen de los altavoces (o del micrófono) por defecto (Core Audio con NAudio).
/// La prueba acústica y el vídeo los activan y al terminar se deja todo como estaba.
/// </summary>
internal sealed class VolumenAltavoces : IDisposable
{
    private readonly MMDeviceEnumerator enumerador = new();
    private readonly MMDevice dispositivo;
    private readonly bool silenciadoOriginal;
    private readonly float nivelOriginal;

    private VolumenAltavoces(DataFlow flujo, int nivel)
    {
        dispositivo = enumerador.GetDefaultAudioEndpoint(flujo, Role.Multimedia);
        AudioEndpointVolume volumen = dispositivo.AudioEndpointVolume;
        silenciadoOriginal = volumen.Mute;
        nivelOriginal = volumen.MasterVolumeLevelScalar;
        volumen.MasterVolumeLevelScalar = nivel / 100f;
        volumen.Mute = false;
    }

    /// <summary>Quita el silencio de los altavoces y pone el volumen indicado hasta Dispose.</summary>
    public static VolumenAltavoces Activar(int nivel) => new(DataFlow.Render, nivel);

    /// <summary>Quita el silencio del micrófono y pone su nivel de entrada hasta Dispose.</summary>
    public static VolumenAltavoces ActivarMicrofono(int nivel) => new(DataFlow.Capture, nivel);

    public string EstadoOriginal => $"silenciado={silenciadoOriginal}, volumen={Math.Round(nivelOriginal * 100)} %";

    public void Dispose()
    {
        dispositivo.AudioEndpointVolume.MasterVolumeLevelScalar = nivelOriginal;
        dispositivo.AudioEndpointVolume.Mute = silenciadoOriginal;
        dispositivo.Dispose();
        enumerador.Dispose();
    }
}
