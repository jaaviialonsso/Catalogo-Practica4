using System.Runtime.InteropServices;
using System.Text;

namespace EjecutorPruebas;

/// <summary>Búsqueda y manejo de ventanas Win32 que no son de la aplicación (consola de MySQL).</summary>
internal static class Ventanas
{
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int max);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr w, IntPtr l);

    public static IntPtr BuscarPorTitulo(string inicio)
    {
        IntPtr encontrada = IntPtr.Zero;
        EnumWindows((h, _) =>
        {
            var sb = new StringBuilder(512);
            GetWindowText(h, sb, sb.Capacity);
            if (IsWindowVisible(h) && sb.ToString().Contains(inicio))
            {
                encontrada = h;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return encontrada;
    }

    public static void Frente(IntPtr h) => SetForegroundWindow(h);

    public static void Cerrar(IntPtr h)
    {
        const uint WmClose = 0x0010;
        if (h != IntPtr.Zero) PostMessage(h, WmClose, IntPtr.Zero, IntPtr.Zero);
    }
}
