using System.Runtime.InteropServices;

namespace EjecutorPruebas;

/// <summary>
/// Silencio y volumen de los altavoces (o del micrófono) por defecto (Core Audio). La prueba
/// acústica los activa mientras suenan las órdenes y al terminar se deja todo como estaba.
/// </summary>
internal sealed class VolumenAltavoces : IDisposable
{
    private readonly IAudioEndpointVolume volumen;
    private readonly bool silenciadoOriginal;
    private readonly float nivelOriginal;

    private VolumenAltavoces(int flujo, int nivel)
    {
        var enumerador = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        Marshal.ThrowExceptionForHR(enumerador.GetDefaultAudioEndpoint(flujo, 1, out IMMDevice dispositivo));
        Guid iid = typeof(IAudioEndpointVolume).GUID;
        Marshal.ThrowExceptionForHR(dispositivo.Activate(ref iid, 23, IntPtr.Zero, out object o));
        volumen = (IAudioEndpointVolume)o;
        volumen.GetMute(out silenciadoOriginal);
        volumen.GetMasterVolumeLevelScalar(out nivelOriginal);
        volumen.SetMasterVolumeLevelScalar(nivel / 100f, Guid.Empty);
        volumen.SetMute(false, Guid.Empty);
    }

    /// <summary>Quita el silencio y pone el volumen indicado hasta que se llame a Dispose.</summary>
    public static VolumenAltavoces Activar(int nivel) => new(0, nivel);

    /// <summary>Quita el silencio y pone el nivel de entrada del micrófono hasta que se llame a Dispose.</summary>
    public static VolumenAltavoces ActivarMicrofono(int nivel) => new(1, nivel);

    public string EstadoOriginal => $"silenciados={silenciadoOriginal}, volumen={Math.Round(nivelOriginal * 100)} %";

    public void Dispose()
    {
        volumen.SetMasterVolumeLevelScalar(nivelOriginal, Guid.Empty);
        volumen.SetMute(silenciadoOriginal, Guid.Empty);
    }

    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(IntPtr p);
        int UnregisterControlChangeNotify(IntPtr p);
        int GetChannelCount(out int n);
        int SetMasterVolumeLevel(float db, Guid ctx);
        int SetMasterVolumeLevelScalar(float nivel, Guid ctx);
        int GetMasterVolumeLevel(out float db);
        int GetMasterVolumeLevelScalar(out float nivel);
        int SetChannelVolumeLevel(uint c, float db, Guid ctx);
        int SetChannelVolumeLevelScalar(uint c, float nivel, Guid ctx);
        int GetChannelVolumeLevel(uint c, out float db);
        int GetChannelVolumeLevelScalar(uint c, out float nivel);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool silencio, Guid ctx);
        int GetMute([MarshalAs(UnmanagedType.Bool)] out bool silencio);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        int Activate(ref Guid iid, int contexto, IntPtr parametros, [MarshalAs(UnmanagedType.IUnknown)] out object interfaz);
    }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int flujo, int estado, out IntPtr dispositivos);
        int GetDefaultAudioEndpoint(int flujo, int rol, out IMMDevice dispositivo);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator { }
}
