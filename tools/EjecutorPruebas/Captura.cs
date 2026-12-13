using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace EjecutorPruebas;

/// <summary>
/// Capturas de ventanas de la aplicación real: solo la ventana (sin escritorio ni
/// barra de tareas), en PNG.
/// </summary>
internal static class Captura
{
    private const int PwRenderFullContent = 2;
    private const int DwmwaExtendedFrameBounds = 9;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);
    [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, int flags);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hWnd, int attr, out Rect rect, int size);

    /// <summary>Rectángulo visible de la ventana (sin los bordes invisibles de Windows 11).</summary>
    public static Rectangle LimitesVisibles(IntPtr hwnd)
    {
        if (DwmGetWindowAttribute(hwnd, DwmwaExtendedFrameBounds, out Rect r, Marshal.SizeOf<Rect>()) != 0)
        {
            GetWindowRect(hwnd, out r);
        }
        return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
    }

    /// <summary>
    /// Captura una única ventana con PrintWindow (aunque haya otras encima).
    /// </summary>
    public static void Ventana(IntPtr hwnd, string ruta)
    {
        GetWindowRect(hwnd, out Rect completo);
        Rectangle visible = LimitesVisibles(hwnd);
        using var bmp = new Bitmap(completo.Right - completo.Left, completo.Bottom - completo.Top, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            IntPtr hdc = g.GetHdc();
            PrintWindow(hwnd, hdc, PwRenderFullContent);
            g.ReleaseHdc(hdc);
        }

        var recorte = new Rectangle(visible.Left - completo.Left, visible.Top - completo.Top, visible.Width, visible.Height);
        using Bitmap final = bmp.Clone(recorte, PixelFormat.Format24bppRgb);
        Guardar(final, ruta);
    }

    /// <summary>
    /// Captura la zona de pantalla que ocupa una ventana de la aplicación, incluidas sus
    /// ventanas hijas encima (p. ej. la Home con la ventana Carrito o un mensaje de confirmación).
    /// La ventana debe estar en primer plano.
    /// </summary>
    public static void ZonaDeVentana(IntPtr hwnd, string ruta)
    {
        Rectangle zona = LimitesVisibles(hwnd);
        using var bmp = new Bitmap(zona.Width, zona.Height, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.CopyFromScreen(zona.Location, Point.Empty, zona.Size);
        }
        Guardar(bmp, ruta);
    }

    private static void Guardar(Bitmap bmp, string ruta)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        bmp.Save(ruta, ImageFormat.Png);
    }
}
