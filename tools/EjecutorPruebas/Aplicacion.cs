using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;
using Application = FlaUI.Core.Application;

namespace EjecutorPruebas;

/// <summary>
/// Maneja la aplicación real del catálogo con UI Automation (FlaUI): la arranca,
/// encuentra sus ventanas y lee los valores que muestra la interfaz.
/// </summary>
internal sealed class Aplicacion : IDisposable
{
    public const string TituloLogin = "Inicio de Sesión";
    public const string TituloHome = "Portal Gamer · Catálogo de videojuegos";
    public const string TituloCarrito = "Portal Gamer · Carrito";

    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");
    private readonly UIA3Automation automatizacion = new();
    private readonly string exe;
    private Application? app;

    public Aplicacion(string exe) => this.exe = exe;

    public UIA3Automation Automatizacion => automatizacion;

    public void Arrancar(params string[] argumentos)
    {
        Cerrar();
        var info = new ProcessStartInfo(exe)
        {
            WorkingDirectory = Path.GetDirectoryName(exe)!,
            UseShellExecute = false
        };
        foreach (string a in argumentos)
        {
            info.ArgumentList.Add(a);
        }
        app = Application.Launch(info);
        app.WaitWhileMainHandleIsMissing(TimeSpan.FromSeconds(20));
    }

    public bool Vivo => app != null && !app.HasExited;

    public void Cerrar()
    {
        if (app == null)
        {
            return;
        }
        if (!app.HasExited)
        {
            // Cerrar la Home termina la aplicación (el login queda oculto, no cerrado)
            Window? home = BuscarVentana(TituloHome);
            if (home != null)
            {
                SinExcepcion(() => { home.Close(); return true; });
            }
            else
            {
                app.Close();
            }
            if (!Esperar(() => app.HasExited, 5000))
            {
                app.Kill();
            }
        }
        app.Dispose();
        app = null;
    }

    public void Dispose()
    {
        Cerrar();
        automatizacion.Dispose();
    }

    // ------------------------------------------------------------------ ventanas

    /// <summary>
    /// Busca una ventana visible de la aplicación por su título. Las ventanas con propietario
    /// (Carrito, confirmaciones) cuelgan en UI Automation de su ventana propietaria.
    /// </summary>
    public Window? BuscarVentana(string titulo)
    {
        if (app == null || app.HasExited)
        {
            return null;
        }
        foreach (Window v in SinExcepcion(() => app.GetAllTopLevelWindows(automatizacion)) ?? Array.Empty<Window>())
        {
            if (SinExcepcion(() => v.Title) == titulo)
            {
                return v;
            }
            AutomationElement? hija = SinExcepcion(() => v.FindFirstDescendant(cf => cf.ByControlType(ControlType.Window).And(cf.ByName(titulo))));
            if (hija != null)
            {
                return hija.AsWindow();
            }
        }
        return null;
    }

    public Window EsperarVentana(string titulo, int ms = 15000)
    {
        Window? v = null;
        if (!Esperar(() => (v = BuscarVentana(titulo)) != null, ms))
        {
            throw new TimeoutException($"No aparece la ventana «{titulo}».");
        }
        return v!;
    }

    public Window Home => EsperarVentana(TituloHome);

    public static void Frente(Window ventana)
    {
        ventana.SetForeground();
        Thread.Sleep(350);
    }

    // ------------------------------------------------------------------ lectura

    public static AutomationElement Elemento(AutomationElement raiz, string automationId, int ms = 8000)
    {
        AutomationElement? e = null;
        if (!Esperar(() => (e = raiz.FindFirstDescendant(cf => cf.ByAutomationId(automationId))) != null, ms))
        {
            throw new TimeoutException($"No se encuentra el elemento «{automationId}».");
        }
        return e!;
    }

    public static string Texto(AutomationElement raiz, string automationId) => Elemento(raiz, automationId).Name ?? "";

    public static List<AutomationElement> Tarjetas(Window home) =>
        // El WrapPanel no tiene par de automatización: las tarjetas cuelgan del ScrollViewer
        Elemento(home, "desplazamiento").FindAllChildren()
            .Where(e => (SinExcepcion(() => e.AutomationId) ?? "").StartsWith("tarjeta_"))
            .ToList();

    public static (string Titulo, string Plataforma, string Precio) DatosTarjeta(AutomationElement tarjeta) =>
        (Texto(tarjeta, "txtTitulo"), Texto(tarjeta, "txtPlataforma"), Texto(tarjeta, "txtPrecio"));

    public static AutomationElement Tarjeta(Window home, int id) => Elemento(home, "tarjeta_" + id);

    public static string? TituloSeleccionado(Window home) =>
        Tarjetas(home).FirstOrDefault(t => SinExcepcion(() => t.Properties.ItemStatus.ValueOrDefault) == "Seleccionada")?.Name;

    public static int Contador(Window home)
    {
        Match m = Regex.Match(Texto(home, "btnCarrito"), @"\((\d+)\)");
        return m.Success ? int.Parse(m.Groups[1].Value) : -1;
    }

    public static string TotalTexto(Window home) => Texto(home, "txtTotal");

    public static decimal Importe(string texto)
    {
        Match m = Regex.Match(texto, @"(\d{1,3}(\.\d{3})*,\d{2})");
        return m.Success ? decimal.Parse(m.Groups[1].Value, NumberStyles.Number, Es) : -1m;
    }

    /// <summary>Filas visibles de la tabla del carrito: título, plataforma y precio.</summary>
    public static List<string[]> FilasCarrito(Window carrito)
    {
        // Con el carrito vacío la tabla se oculta y desaparece del árbol de automatización
        AutomationElement? grid = SinExcepcion(() => carrito.FindFirstDescendant(cf => cf.ByAutomationId("gridCarrito")));
        if (grid == null || SinExcepcion(() => grid.IsOffscreen))
        {
            return new List<string[]>();
        }
        return grid.FindAllChildren(cf => cf.ByControlType(ControlType.DataItem))
            .Select(fila => fila.FindAllDescendants(cf => cf.ByControlType(ControlType.Text))
                .Select(t => t.Name ?? "").Where(t => t.Length > 0).ToArray())
            .ToList();
    }

    // ------------------------------------------------------------------ acciones

    public static void Clic(AutomationElement elemento)
    {
        elemento.Click(moveMouse: true);
        Thread.Sleep(300);
    }

    public static void Escribir(AutomationElement caja, string texto)
    {
        caja.Focus();
        Thread.Sleep(150);
        Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
        Keyboard.Type(VirtualKeyShort.DELETE);
        Keyboard.Type(texto);
        Thread.Sleep(200);
    }

    /// <summary>Rellena el login y pulsa «INICIAR SESIÓN».</summary>
    public void RellenarLogin(string usuario, string clave)
    {
        Window login = EsperarVentana(TituloLogin);
        Frente(login);
        Escribir(Elemento(login, "txtUsuario"), usuario);
        Escribir(Elemento(login, "txtPassword"), clave);
    }

    public void PulsarLogin() => Clic(Elemento(EsperarVentana(TituloLogin), "btnLogin"));

    /// <summary>Entra con un usuario válido y espera a que el catálogo esté cargado.</summary>
    public Window EntrarEnHome(string usuario, string clave)
    {
        RellenarLogin(usuario, clave);
        PulsarLogin();
        Window home = EsperarVentana(TituloHome);
        EsperarCatalogo(home);
        return home;
    }

    public static void EsperarCatalogo(Window home, int juegos = -1)
    {
        bool ok = Esperar(() =>
        {
            string numero = Texto(home, "txtNumJuegos");
            return numero.EndsWith(" juegos") && Elemento(home, "btnRecargar").IsEnabled &&
                   (juegos < 0 || numero == $"{juegos} juegos") && Tarjetas(home).Count > 0;
        }, 15000);
        if (!ok)
        {
            throw new TimeoutException("El catálogo no termina de cargarse: " + Texto(home, "txtEstado"));
        }
        Thread.Sleep(400);
    }

    // ------------------------------------------------------------------ utilidades

    public static bool Esperar(Func<bool> condicion, int ms)
    {
        var reloj = Stopwatch.StartNew();
        while (reloj.ElapsedMilliseconds < ms)
        {
            if (SinExcepcion(condicion))
            {
                return true;
            }
            Thread.Sleep(150);
        }
        return SinExcepcion(condicion);
    }

    public static T? SinExcepcion<T>(Func<T> f)
    {
        try { return f(); }
        catch { return default; }
    }
}
