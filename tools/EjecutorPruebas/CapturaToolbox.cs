using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;

namespace EjecutorPruebas;

/// <summary>
/// Evidencia «Componente_toolbox.png» (--toolbox): abre la solución en Visual Studio, abre el
/// diseñador XAML de la Home, muestra el Cuadro de herramientas filtrado por «TarjetaJuego»
/// y captura solo la ventana de Visual Studio.
/// </summary>
internal static class CapturaToolbox
{
    public static void Ejecutar(string raiz, string destino, string carpetaPasos)
    {
        string devenv = BuscarDevenv() ?? throw new InvalidOperationException("No se encuentra Visual Studio (devenv.exe).");
        string solucion = Path.Combine(raiz, "Practica1_PortalVideojuegos.slnx");
        string xaml = Path.Combine(raiz, "Practica1_PortalVideojuegos", "MainWindow.xaml");
        Directory.CreateDirectory(carpetaPasos);

        using Process vs = Process.Start(new ProcessStartInfo(devenv, $"\"{solucion}\" /Command \"File.OpenFile {xaml}\"") { UseShellExecute = false })!;
        using var automatizacion = new UIA3Automation();
        try
        {
            Window? ventana = null;
            Aplicacion.Esperar(() =>
            {
                vs.Refresh();
                if (vs.MainWindowHandle == IntPtr.Zero) return false;
                ventana = automatizacion.FromHandle(vs.MainWindowHandle).AsWindow();
                return (ventana.Title ?? "").Contains("Practica1_PortalVideojuegos");
            }, 240_000);
            if (ventana == null) throw new InvalidOperationException("Visual Studio no ha abierto la solución.");
            Console.WriteLine("Visual Studio abierto: " + ventana.Title);
            ventana.Patterns.Window.PatternOrDefault?.SetWindowVisualState(WindowVisualState.Maximized);

            // Se espera a que cargue el diseñador XAML (pestaña MainWindow.xaml)
            Aplicacion.Esperar(() => ventana.FindFirstDescendant(cf => cf.ByName("MainWindow.xaml")) != null, 120_000);
            Thread.Sleep(30_000);
            Paso(ventana, carpetaPasos, "1_disenador");

            // Clic en la superficie del diseñador para que el Cuadro de herramientas muestre controles WPF
            var limites = ventana.BoundingRectangle;
            ventana.Focus();
            Mouse.Click(new System.Drawing.Point(limites.Left + limites.Width / 2, limites.Top + limites.Height / 3));
            Thread.Sleep(1500);
            Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.KEY_X);
            Thread.Sleep(5000);
            Paso(ventana, carpetaPasos, "2_toolbox");

            AutomationElement? buscar = Buscar(ventana);
            if (buscar != null)
            {
                buscar.Focus();
                Keyboard.Type("TarjetaJuego");
                Thread.Sleep(4000);
            }
            Console.WriteLine(buscar != null ? "Cuadro de herramientas filtrado por TarjetaJuego" : "No se encontró la caja de búsqueda del Cuadro de herramientas");
            Captura.Ventana(vs.MainWindowHandle, destino);
            Console.WriteLine("Captura guardada en " + destino);
        }
        finally
        {
            if (!vs.HasExited)
            {
                vs.CloseMainWindow();
                if (!vs.WaitForExit(20_000)) vs.Kill();
            }
        }
    }

    private static AutomationElement? Buscar(Window ventana)
    {
        foreach (var edit in ventana.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit)))
        {
            string nombre = (edit.Name ?? "") + "|" + (edit.AutomationId ?? "") + "|" + (edit.HelpText ?? "");
            Console.WriteLine("  edit: " + nombre);
            if (nombre.Contains("Cuadro de herramientas", StringComparison.OrdinalIgnoreCase) || nombre.Contains("Toolbox", StringComparison.OrdinalIgnoreCase))
            {
                return edit;
            }
        }
        return null;
    }

    private static void Paso(Window ventana, string carpeta, string nombre) =>
        Captura.Ventana(ventana.Properties.NativeWindowHandle.Value, Path.Combine(carpeta, nombre + ".png"));

    private static string? BuscarDevenv()
    {
        string vswhere = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft Visual Studio", "Installer", "vswhere.exe");
        if (!File.Exists(vswhere)) return null;
        using Process p = Process.Start(new ProcessStartInfo(vswhere, "-latest -prerelease -property productPath") { RedirectStandardOutput = true, UseShellExecute = false })!;
        string ruta = p.StandardOutput.ReadToEnd().Trim();
        p.WaitForExit();
        return File.Exists(ruta) ? ruta : null;
    }
}
