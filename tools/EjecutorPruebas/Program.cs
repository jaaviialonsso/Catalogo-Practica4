using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;

namespace EjecutorPruebas;

/// <summary>
/// Ejecuta el Plan de Pruebas de la Práctica 4 sobre la aplicación real compilada en
/// Release: prepara la BD, maneja la interfaz con UI Automation, compara lo que se ve
/// con lo esperado y con MySQL, y guarda capturas y resultados en evidencias/.
/// </summary>
/// <remarks>
/// Uso: dotnet run --project tools/EjecutorPruebas [-- --voz auto|acustico|wav] [--sin-compilar]
/// </remarks>
internal static class Program
{
    private const string Usuario = "alumno";
    private const string ClaveCorrecta = "dam";
    private const string ClaveIncorrecta = "clave_incorrecta";

    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

    private static string raiz = "";
    private static string carpetaCapturas = "";
    private static string carpetaAudio = "";
    private static string carpetaEntradaWav = "";
    private static BaseDatos bd = null!;
    private static Aplicacion app = null!;
    private static readonly Informe informe = new();
    private static string modoVoz = "auto";
    private static bool vozAcustica;
    private static string resumenAcustico = "no se ha intentado";

    private static readonly Dictionary<string, string> frases = new()
    {
        ["siguiente"] = "siguiente juego",
        ["anadir"] = "añadir al carrito",
        ["ver"] = "ver carrito",
        ["cerrar"] = "cerrar carrito",
        ["no_comando"] = "qué tiempo hace mañana"
    };

    // Consciente del DPI por monitor: coordenadas y capturas en píxeles reales de la pantalla
    [DllImport("user32.dll")] private static extern bool SetProcessDpiAwarenessContext(IntPtr valor);

    private static int Main(string[] args)
    {
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        Console.OutputEncoding = Encoding.UTF8;
        modoVoz = ValorArgumento(args, "--voz") ?? "auto";
        raiz = BuscarRaiz();
        carpetaCapturas = Path.Combine(raiz, "evidencias", "capturas");
        carpetaAudio = Path.Combine(raiz, "evidencias", "audio");
        carpetaEntradaWav = Path.Combine(raiz, "tools", "EjecutorPruebas", "entrada_wav");

        string mysqlExe = Environment.GetEnvironmentVariable("MYSQL_EXE") ?? @"C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe";
        bd = new BaseDatos(mysqlExe, Path.Combine(raiz, "tools", "mysql.local.cnf"));

        if (args.Contains("--diagnostico-voz"))
        {
            DiagnosticoVoz.Ejecutar(Path.Combine(carpetaAudio, "orden_siguiente.wav"));
            return 0;
        }

        if (args.Contains("--toolbox"))
        {
            CapturaToolbox.Ejecutar(raiz, Path.Combine(carpetaCapturas, "Componente_toolbox.png"),
                                    Path.Combine(raiz, "tools", "EjecutorPruebas", "video_trabajo", "toolbox"));
            return 0;
        }

        if (args.Contains("--video"))
        {
            GrabarVideo(exe: Path.Combine(raiz, "Practica1_PortalVideojuegos", "bin", "Release", "net8.0-windows7.0", "Practica1_PortalVideojuegos.exe"));
            return 0;
        }

        if (!args.Contains("--sin-compilar"))
        {
            Ejecutar("dotnet", $"build \"{Path.Combine(raiz, "Practica1_PortalVideojuegos.sln")}\" -c Release --nologo -v q", raiz);
        }
        string exe = Path.Combine(raiz, "Practica1_PortalVideojuegos", "bin", "Release", "net8.0-windows7.0", "Practica1_PortalVideojuegos.exe");

        PrepararCarpetas();
        Paso("Preparando la base de datos desde cero (database.sql)");
        bd.EjecutarScript(Path.Combine(raiz, "database.sql"), raiz);
        informe.Entorno = $"Desarrollo · {RuntimeInformation.OSDescription} · .NET {Environment.Version} · {bd.VersionServidor()}";

        using (app = new Aplicacion(exe))
        {
            try
            {
                TC11_LoginCorrecto();
                TC12_LoginIncorrecto();
                TC04_Visualizacion();
                TC05_AltaJuego();
                TC06_AnadirAlCarrito();
                TC07_AnadirVarios();
                TC08_VerCarrito();
                TC09_QuitarJuego();
                TC10_VaciarCarrito();
                PruebasVoz();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("ERROR durante la ejecución: " + ex);
                Console.ResetColor();
                informe.Guardar(Path.Combine(raiz, "evidencias", "resultados.json"));
                return 2;
            }
        }

        informe.Casos.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        informe.Guardar(Path.Combine(raiz, "evidencias", "resultados.json"));
        Console.WriteLine();
        foreach (ResultadoCaso c in informe.Casos)
        {
            Console.ForegroundColor = c.Estado == "OK" ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"{c.Id,-6} {c.Estado,-6} {c.Titulo}");
        }
        Console.ResetColor();
        return informe.Casos.All(c => c.Estado == "OK") ? 0 : 1;
    }

    // =====================================================================
    // Regresión del login (Práctica 3)
    // =====================================================================

    private static void TC11_LoginCorrecto()
    {
        var c = NuevoCaso("TC 11", "TC 11. Regresión: login correcto", "Regresión login (P3)",
            "Con la aplicación recién abierta, iniciamos sesión con un usuario válido de la tabla Usuarios",
            "Se abre la Home del catálogo con los juegos de la base de datos (el login de la P3 funciona igual)");

        app.Arrancar();
        Window login = app.EsperarVentana(Aplicacion.TituloLogin);
        c.Pasos.Add("Se ejecuta database.sql desde cero y se abre la aplicación (Release)");
        app.RellenarLogin(Usuario, ClaveCorrecta);
        c.Pasos.Add($"Se escribe el usuario «{Usuario}» y su contraseña (el PasswordBox la oculta)");
        Capturar(c, login, "TC11_login.png", "Login de la Práctica 3 relleno con un usuario válido; la contraseña aparece oculta");

        app.PulsarLogin();
        c.Pasos.Add("Se pulsa «INICIAR SESIÓN»");
        Window home = app.EsperarVentana(Aplicacion.TituloHome);
        Aplicacion.EsperarCatalogo(home);
        bool loginOculto = app.BuscarVentana(Aplicacion.TituloLogin) == null;
        int tarjetas = Aplicacion.Tarjetas(home).Count;
        Capturar(c, home, "TC11_home.png", "Tras el login correcto se abre la Home con el catálogo");

        Cerrar(c, loginOculto && tarjetas > 0,
            $"Se abre la ventana «{home.Title}» con {tarjetas} tarjetas y la ventana de login se oculta. " +
            $"Barra de estado: «{Aplicacion.Texto(home, "txtEstado")}».");
    }

    private static void TC12_LoginIncorrecto()
    {
        var c = NuevoCaso("TC 12", "TC 12. Regresión: login incorrecto", "Regresión login (P3)",
            "Cerramos sesión e intentamos entrar con una contraseña incorrecta",
            "Se muestra «Usuario o contraseña incorrectos» y no se entra en la Home");

        Aplicacion.Clic(Aplicacion.Elemento(app.Home, "btnCerrarSesion"));
        c.Pasos.Add("En la Home se pulsa «CERRAR SESIÓN»: vuelve la ventana de login");
        Window login = app.EsperarVentana(Aplicacion.TituloLogin);
        app.RellenarLogin(Usuario, ClaveIncorrecta);
        c.Pasos.Add($"Se escribe el usuario «{Usuario}» con una contraseña incorrecta y se pulsa «INICIAR SESIÓN»");
        app.PulsarLogin();
        Aplicacion.Esperar(() => Aplicacion.Texto(login, "lblMensaje").Length > 0, 8000);
        string mensaje = Aplicacion.Texto(login, "lblMensaje");
        bool sinHome = !Aplicacion.Esperar(() => app.BuscarVentana(Aplicacion.TituloHome) != null, 1500);
        Capturar(c, login, "TC12_login_incorrecto.png", "Login con contraseña incorrecta: mensaje de error y no se entra");

        Cerrar(c, mensaje == "Usuario o contraseña incorrectos" && sinHome,
            $"La aplicación muestra el mensaje «{mensaje}» y {(sinHome ? "no se abre la Home" : "SE ABRE LA HOME")}; " +
            "se sigue en la ventana de login.");

        // Se vuelve a entrar para las pruebas siguientes
        app.EntrarEnHome(Usuario, ClaveCorrecta);
    }

    // =====================================================================
    // Componente Juego (UD3)
    // =====================================================================

    private static void TC04_Visualizacion()
    {
        var c = NuevoCaso("TC 04", "TC 04. Visualización de los juegos", "Componente Juego (UD3)",
            "Entramos en la Home",
            "Cada juego aparece en su tarjeta con carátula, título, plataforma y precio, y los datos coinciden con la base de datos");

        Window home = app.Home;
        List<FilaJuego> filas = bd.LeerJuegos();
        c.Pasos.Add("Se entra en la Home con un usuario válido");
        c.Pasos.Add("Se leen de la interfaz (UI Automation) el título, la plataforma y el precio de cada TarjetaJuego");
        c.Pasos.Add("Se compara con SELECT Id, Titulo, Plataforma, Precio, Caratula FROM Juegos");

        var diferencias = new List<string>();
        List<AutomationElement> tarjetas = Aplicacion.Tarjetas(home);
        foreach (FilaJuego f in filas)
        {
            AutomationElement? t = tarjetas.FirstOrDefault(x => x.AutomationId == "tarjeta_" + f.Id);
            if (t == null)
            {
                diferencias.Add($"falta la tarjeta del juego {f.Id}");
                continue;
            }
            var (titulo, plataforma, precio) = Aplicacion.DatosTarjeta(t);
            if (titulo != f.Titulo || plataforma != f.Plataforma || precio != f.PrecioTexto)
            {
                diferencias.Add($"juego {f.Id}: interfaz «{titulo} | {plataforma} | {precio}» ≠ BD «{f.Titulo} | {f.Plataforma} | {f.PrecioTexto}»");
            }
        }
        int conCaratula = filas.Count(f => f.Caratula != null &&
            File.Exists(Path.Combine(raiz, "Practica1_PortalVideojuegos", "Caratulas", f.Caratula)));

        Capturar(c, home, "TC04_home.png", "Home: una TarjetaJuego por cada juego de la tabla Juegos");
        string lista = string.Join("; ", filas.Select(f => $"{f.Titulo} ({f.Plataforma}, {f.PrecioTexto})"));
        Cerrar(c, diferencias.Count == 0 && tarjetas.Count == filas.Count,
            $"La BD tiene {filas.Count} juegos y la Home muestra {tarjetas.Count} tarjetas. " +
            (diferencias.Count == 0 ? "Título, plataforma y precio coinciden en todas: " + lista + ". " : "Diferencias: " + string.Join("; ", diferencias) + ". ") +
            $"{conCaratula} de {filas.Count} juegos tienen su archivo de carátula y se ve en la tarjeta.");
    }

    // =====================================================================
    // Catálogo y carrito
    // =====================================================================

    private static void TC05_AltaJuego()
    {
        var c = NuevoCaso("TC 05", "TC 05. Alta de un juego nuevo", "Catálogo y carrito",
            "Insertamos un juego nuevo en la tabla Juegos y volvemos a la Home",
            "Aparece la tarjeta del nuevo juego (captura del INSERT en MySQL y de la Home)");

        int antes = bd.LeerJuegos().Count;
        string bat = Path.Combine(Path.GetTempPath(), "tc05_insert.bat");
        File.WriteAllText(bat,
            "@echo off\r\n" +
            "chcp 65001 > nul\r\n" +
            "mode con: cols=118 lines=46\r\n" +
            "title TC 05 - Alta de un juego nuevo en MySQL\r\n" +
            $"cd /d \"{raiz}\"\r\n" +
            "echo C:\\Catalogo-Practica4^> mysql --defaults-extra-file=tools\\mysql.local.cnf -t -vvv catalogo_videojuegos ^< sql\\tc05_insert_juego_nuevo.sql\r\n" +
            "echo.\r\n" +
            $"\"{bd.MysqlExe}\" --defaults-extra-file=tools\\mysql.local.cnf -t -vvv catalogo_videojuegos < sql\\tc05_insert_juego_nuevo.sql\r\n" +
            "pause > nul\r\n", new UTF8Encoding(false));
        using Process consola = Process.Start(new ProcessStartInfo("conhost.exe", $"cmd.exe /c \"{bat}\"") { UseShellExecute = true })!;
        c.Pasos.Add("Se ejecuta sql/tc05_insert_juego_nuevo.sql con mysql.exe en una consola (INSERT + SELECT de la fila nueva)");

        IntPtr ventanaConsola = IntPtr.Zero;
        Aplicacion.Esperar(() => (ventanaConsola = Ventanas.BuscarPorTitulo("TC 05 - Alta de un juego nuevo en MySQL")) != IntPtr.Zero, 10000);
        Aplicacion.Esperar(() => bd.LeerJuegos().Count > antes, 10000);
        Thread.Sleep(1500);
        if (ventanaConsola != IntPtr.Zero)
        {
            Ventanas.Frente(ventanaConsola);
            Thread.Sleep(500);
            Captura.Ventana(ventanaConsola, Path.Combine(carpetaCapturas, "TC05_insert_mysql.png"));
            c.Capturas.Add(new Evidencia("TC05_insert_mysql.png", "INSERT del juego nuevo en MySQL y SELECT que muestra la fila"));
        }
        Ventanas.Cerrar(ventanaConsola);
        if (!consola.HasExited) consola.Kill(true);

        FilaJuego nuevo = bd.LeerJuegos().Last();
        Window home = app.Home;
        Aplicacion.Frente(home);
        Aplicacion.Clic(Aplicacion.Elemento(home, "btnRecargar"));
        c.Pasos.Add("En la Home se pulsa «Recargar catálogo» (F5)");
        Aplicacion.EsperarCatalogo(home, antes + 1);
        AutomationElement tarjeta = Aplicacion.Tarjeta(home, nuevo.Id);
        Aplicacion.Clic(Aplicacion.Elemento(tarjeta, "txtTitulo"));
        c.Pasos.Add($"Se hace clic en la tarjeta nueva para seleccionarla");
        var (titulo, plataforma, precio) = Aplicacion.DatosTarjeta(tarjeta);
        int total = Aplicacion.Tarjetas(home).Count;
        Capturar(c, home, "TC05_home.png", $"Home tras recargar: aparece la tarjeta de «{nuevo.Titulo}» (seleccionada)");

        Cerrar(c, titulo == nuevo.Titulo && plataforma == nuevo.Plataforma && precio == nuevo.PrecioTexto && total == antes + 1,
            $"El INSERT crea el juego Id {nuevo.Id} «{nuevo.Titulo}» ({nuevo.Plataforma}, {nuevo.PrecioTexto}). Tras «Recargar catálogo» la Home " +
            $"pasa de {antes} a {total} tarjetas y la nueva muestra «{titulo} | {plataforma} | {precio}».");
    }

    private static void TC06_AnadirAlCarrito()
    {
        var c = NuevoCaso("TC 06", "TC 06. Añadir al carrito", "Catálogo y carrito",
            "Pulsamos \"Añadir al carrito\" en una tarjeta",
            "El contador del carrito sube en 1 y el total suma el precio del juego");

        Window home = app.Home;
        Aplicacion.Frente(home);
        FilaJuego juego = bd.LeerJuegos().First();
        int contadorAntes = Aplicacion.Contador(home);
        decimal totalAntes = Aplicacion.Importe(Aplicacion.TotalTexto(home));
        Aplicacion.Clic(Aplicacion.Elemento(Aplicacion.Tarjeta(home, juego.Id), "txtTitulo"));
        Capturar(c, home, "TC06_antes.png", $"Antes: carrito ({contadorAntes}) y total {FormatoEur(totalAntes)}; «{juego.Titulo}» seleccionado");
        c.Pasos.Add($"Carrito vacío: contador {contadorAntes}, total {FormatoEur(totalAntes)}");

        Aplicacion.Clic(Aplicacion.Elemento(Aplicacion.Tarjeta(home, juego.Id), "btnAgregar"));
        c.Pasos.Add($"Se pulsa «Añadir al carrito» en la tarjeta de «{juego.Titulo}» ({juego.PrecioTexto})");
        Aplicacion.Esperar(() => Aplicacion.Contador(home) == contadorAntes + 1, 5000);
        int contadorDespues = Aplicacion.Contador(home);
        string totalDespues = Aplicacion.TotalTexto(home);
        Capturar(c, home, "TC06_despues.png", $"Después: el contador sube a {contadorDespues} y el total suma {juego.PrecioTexto}");

        Cerrar(c, contadorDespues == contadorAntes + 1 && Aplicacion.Importe(totalDespues) == totalAntes + juego.Precio,
            $"El contador pasa de {contadorAntes} a {contadorDespues} y el total de {FormatoEur(totalAntes)} a «{totalDespues.Replace("Total: ", "")}» " +
            $"({FormatoEur(totalAntes)} + {juego.PrecioTexto}). Barra de estado: «{Aplicacion.Texto(home, "txtEstado")}».");
    }

    private static void TC07_AnadirVarios()
    {
        var c = NuevoCaso("TC 07", "TC 07. Añadir varios juegos", "Catálogo y carrito",
            "Añadimos 3 juegos distintos",
            "El contador marca 3 y el total es la suma de los tres precios");

        // Cada bloque parte de un carrito vacío: se vuelve a abrir la aplicación
        app.Arrancar();
        Window home = app.EntrarEnHome(Usuario, ClaveCorrecta);
        Aplicacion.Frente(home);
        c.Pasos.Add("Se abre de nuevo la aplicación e inicia sesión: carrito vacío (contador " + Aplicacion.Contador(home) + ")");

        List<FilaJuego> elegidos = bd.LeerJuegos().Where(f => f.Id is 3 or 4 or 5).ToList();
        foreach (FilaJuego f in elegidos)
        {
            Aplicacion.Clic(Aplicacion.Elemento(Aplicacion.Tarjeta(home, f.Id), "btnAgregar"));
            c.Pasos.Add($"Se pulsa «Añadir al carrito» en «{f.Titulo}» ({f.PrecioTexto})");
        }
        Aplicacion.Esperar(() => Aplicacion.Contador(home) == 3, 5000);
        decimal suma = elegidos.Sum(f => f.Precio);
        int contador = Aplicacion.Contador(home);
        string total = Aplicacion.TotalTexto(home);
        Capturar(c, home, "TC07_tres_juegos.png", $"Tres juegos añadidos: contador 3 y total {FormatoEur(suma)}");

        Cerrar(c, contador == 3 && Aplicacion.Importe(total) == suma,
            $"El contador marca {contador} y la Home muestra «{total}». Suma esperada: " +
            string.Join(" + ", elegidos.Select(f => f.PrecioTexto)) + $" = {FormatoEur(suma)}.");
    }

    private static void TC08_VerCarrito()
    {
        var c = NuevoCaso("TC 08", "TC 08. Ver el carrito", "Catálogo y carrito",
            "Abrimos la ventana Carrito",
            "Aparecen los juegos añadidos con su precio y el total");

        Window home = app.Home;
        Aplicacion.Frente(home);
        Aplicacion.Clic(Aplicacion.Elemento(home, "btnCarrito"));
        c.Pasos.Add("Con 3 juegos en el carrito se pulsa el botón «Carrito (3)» de la Home");
        Window carrito = app.EsperarVentana(Aplicacion.TituloCarrito);
        Thread.Sleep(600);
        List<string[]> filas = Aplicacion.FilasCarrito(carrito);
        string total = Aplicacion.Texto(carrito, "txtTotalCarrito");
        List<FilaJuego> esperados = bd.LeerJuegos().Where(f => f.Id is 3 or 4 or 5).ToList();
        bool coinciden = filas.Count == esperados.Count &&
                         esperados.All(e => filas.Any(f => f.SequenceEqual(new[] { e.Titulo, e.Plataforma, e.PrecioTexto })));
        Capturar(c, carrito, "TC08_carrito.png", "Ventana Carrito con los tres juegos, su precio y el total");
        c.Pasos.Add("Se leen las filas de la tabla y el total de la ventana Carrito");

        Cerrar(c, coinciden && Aplicacion.Importe(total) == esperados.Sum(e => e.Precio),
            $"La ventana «{carrito.Title}» muestra {filas.Count} filas: " +
            string.Join("; ", filas.Select(f => string.Join(" | ", f))) + $". Total: {total}.");
    }

    private static void TC09_QuitarJuego()
    {
        var c = NuevoCaso("TC 09", "TC 09. Quitar un juego del carrito", "Catálogo y carrito",
            "En la ventana Carrito quitamos uno de los juegos",
            "El juego desaparece de la lista y el total se actualiza");

        Window carrito = app.EsperarVentana(Aplicacion.TituloCarrito);
        Aplicacion.Frente(carrito);
        FilaJuego quitar = bd.LeerJuegos().First(f => f.Id == 3);
        AutomationElement fila = Aplicacion.Elemento(carrito, "gridCarrito")
            .FindAllChildren(cf => cf.ByControlType(ControlType.DataItem))
            .First(f => f.FindAllDescendants(cf => cf.ByControlType(ControlType.Text)).Any(t => t.Name == quitar.Titulo));
        Aplicacion.Clic(fila);
        string totalAntes = Aplicacion.Texto(carrito, "txtTotalCarrito");
        Capturar(c, carrito, "TC09_antes.png", $"Antes de quitar: «{quitar.Titulo}» seleccionado, total {totalAntes}");
        c.Pasos.Add($"Se selecciona la fila «{quitar.Titulo}» ({quitar.PrecioTexto}); total {totalAntes}");

        Aplicacion.Clic(Aplicacion.Elemento(carrito, "btnQuitar"));
        c.Pasos.Add("Se pulsa «Quitar juego»");
        Thread.Sleep(600);
        List<string[]> filas = Aplicacion.FilasCarrito(carrito);
        string totalDespues = Aplicacion.Texto(carrito, "txtTotalCarrito");
        Window home = app.Home;
        decimal esperado = Aplicacion.Importe(totalAntes) - quitar.Precio;
        Aplicacion.Frente(home);
        Aplicacion.Frente(carrito);
        CapturarZona(c, home, "TC09_despues.png", $"Después: «{quitar.Titulo}» ya no está; el total del carrito y de la Home baja a {FormatoEur(esperado)}");

        bool ok = filas.Count == 2 && filas.All(f => f[0] != quitar.Titulo) &&
                  Aplicacion.Importe(totalDespues) == esperado &&
                  Aplicacion.Contador(home) == 2 && Aplicacion.Importe(Aplicacion.TotalTexto(home)) == esperado;
        Cerrar(c, ok,
            $"La tabla pasa a {filas.Count} filas (" + string.Join("; ", filas.Select(f => f[0])) + $"), sin «{quitar.Titulo}». " +
            $"Total del carrito: {totalAntes} → {totalDespues}. En la Home: «{Aplicacion.Texto(home, "btnCarrito").Trim()}» y «{Aplicacion.TotalTexto(home)}».");
    }

    private static void TC10_VaciarCarrito()
    {
        var c = NuevoCaso("TC 10", "TC 10. Vaciar el carrito", "Catálogo y carrito",
            "En la ventana Carrito pulsamos \"Vaciar\"",
            "El carrito queda sin juegos y el total a 0");

        Window carrito = app.EsperarVentana(Aplicacion.TituloCarrito);
        Aplicacion.Frente(carrito);
        Aplicacion.Clic(Aplicacion.Elemento(carrito, "btnVaciar"));
        c.Pasos.Add("Se pulsa «Vaciar»");
        Window? confirmacion = null;
        Aplicacion.Esperar(() => (confirmacion = app.BuscarVentana("Vaciar carrito") ?? carrito.ModalWindows.FirstOrDefault()) != null, 5000);
        Thread.Sleep(400);
        CapturarZona(c, carrito, "TC10_confirmacion.png", "Se pide confirmación antes de vaciar el carrito");
        AutomationElement si = confirmacion?.FindFirstDescendant(cf => cf.ByName("Sí").Or(cf.ByName("Yes")).And(cf.ByControlType(ControlType.Button)))
                               ?? throw new InvalidOperationException("No aparece la confirmación de «Vaciar».");
        Aplicacion.Clic(si);
        c.Pasos.Add("Se confirma con «Sí»");
        Thread.Sleep(600);

        bool vacioVisible = Aplicacion.SinExcepcion(() => !Aplicacion.Elemento(carrito, "txtVacio").IsOffscreen);
        string mensaje = Aplicacion.Texto(carrito, "txtVacio");
        string total = Aplicacion.Texto(carrito, "txtTotalCarrito");
        bool quitarOff = !Aplicacion.Elemento(carrito, "btnQuitar").IsEnabled;
        bool vaciarOff = !Aplicacion.Elemento(carrito, "btnVaciar").IsEnabled;
        int filas = Aplicacion.FilasCarrito(carrito).Count;
        Window home = app.Home;
        Aplicacion.Frente(home);
        Aplicacion.Frente(carrito);
        CapturarZona(c, home, "TC10_vacio.png", "Carrito vacío: «El carrito está vacío», total 0,00 € y la Home con Carrito (0)");

        bool ok = vacioVisible && filas == 0 && total == "0,00 €" && quitarOff && vaciarOff &&
                  Aplicacion.Contador(home) == 0 && Aplicacion.TotalTexto(home) == "Total: 0,00 €";
        Cerrar(c, ok,
            $"La tabla queda con {filas} juegos y se muestra «{mensaje}». Total: {total}. Botones Quitar y Vaciar " +
            $"{(quitarOff && vaciarOff ? "deshabilitados" : "HABILITADOS")}. Home: «{Aplicacion.Texto(home, "btnCarrito").Trim()}», «{Aplicacion.TotalTexto(home)}».");

        Aplicacion.Clic(Aplicacion.Elemento(carrito, "btnCerrar"));
    }

    // =====================================================================
    // Interfaz natural (UD2): voz con audio real
    // =====================================================================

    private static void PruebasVoz()
    {
        Paso("Generando las órdenes habladas en WAV (voz española de Windows)");
        foreach (var (clave, frase) in frases)
        {
            Audio.GenerarWav(frase, RutaWav(clave));
        }

        // Los altavoces se activan solo durante las pruebas de voz y luego se restauran
        using VolumenAltavoces altavoces = VolumenAltavoces.Activar(100);
        using VolumenAltavoces microfono = VolumenAltavoces.ActivarMicrofono(100);
        Paso("Altavoces y micrófono al 100 % (original altavoces: " + altavoces.EstadoOriginal + "; micrófono: " + microfono.EstadoOriginal + ")");

        Window home = app.Home;
        vozAcustica = false;
        if (modoVoz != "wav")
        {
            vozAcustica = ProbarModoAcustico(home);
        }
        if (!vozAcustica)
        {
            if (modoVoz == "acustico")
            {
                throw new InvalidOperationException("La prueba acústica no reconoce las órdenes y se ha pedido --voz acustico.");
            }
            Paso("Prueba acústica no disponible: se arranca la aplicación con --audio-wav");
            app.Arrancar("--audio-wav", carpetaEntradaWav);
            home = app.EntrarEnHome(Usuario, ClaveCorrecta);
            Aplicacion.Esperar(() => Aplicacion.Texto(home, "txtMicrofono").Contains("Escuchando"), 10000);
        }
        informe.ModoVoz = vozAcustica
            ? "Acústico real: la aplicación escucha por el micrófono mientras las órdenes suenan por los altavoces. Prueba previa: " + resumenAcustico + "."
            : "Audio WAV real: la aplicación reconoce los archivos con SetInputToWaveFile (--audio-wav). Se intentó antes la prueba " +
              "acústica (micrófono + altavoces del portátil): " + resumenAcustico + ". Con el micrófono integrado del portátil la voz que sale de sus " +
              "propios altavoces llega muy débil y la confianza queda por debajo del umbral de 0,60, así que la prueba acústica no es fiable en este equipo.";

        TC01_Reconocimiento(home);
        TC02_AccionPorVoz(home);
        TC03_NoReconocida(home);
    }

    /// <summary>
    /// Prueba acústica real: la aplicación escucha por el micrófono mientras «siguiente juego»
    /// suena por los altavoces (3 intentos). Si alguno se reconoce con confianza ≥ 0,60 se usa
    /// el modo acústico; si no, se pasa a --audio-wav.
    /// </summary>
    private static bool ProbarModoAcustico(Window home)
    {
        Aplicacion.Frente(home);
        if (!Aplicacion.Esperar(() => Aplicacion.Texto(home, "txtMicrofono").Contains("Escuchando"), 8000))
        {
            resumenAcustico = "el micrófono no está escuchando (" + Aplicacion.Texto(home, "txtEstado") + ")";
            Paso("Prueba acústica no posible: " + resumenAcustico);
            return false;
        }

        int aciertos = 0;
        var oidos = new List<string>();
        for (int intento = 1; intento <= 3; intento++)
        {
            Paso($"Prueba acústica, intento {intento}: «siguiente juego» por los altavoces");
            string seleccionAntes = Aplicacion.TituloSeleccionado(home) ?? "";
            string estadoAntes = Aplicacion.Texto(home, "txtEstado");
            Audio.Reproducir(RutaWav("siguiente"));
            Aplicacion.Esperar(() => Aplicacion.Texto(home, "txtEstado") != estadoAntes, 6000);
            Thread.Sleep(500);
            bool acierto = (Aplicacion.TituloSeleccionado(home) ?? "") != seleccionAntes &&
                           Aplicacion.Texto(home, "txtReconocido").Contains("siguiente juego");
            string oido = Aplicacion.Texto(home, "txtEstado") == estadoAntes ? "(nada)" : Aplicacion.Texto(home, "txtReconocido");
            oidos.Add(oido);
            Paso($"   → {oido}");
            if (acierto) aciertos++;
            EsperarSilencio(home);
        }

        resumenAcustico = $"{aciertos} de 3 reproducciones reconocidas con confianza suficiente ({string.Join(" · ", oidos)})";
        return aciertos > 0;
    }

    private static void TC01_Reconocimiento(Window home)
    {
        var c = NuevoCaso("TC 01", "TC 01. Reconocimiento de la interacción natural", "Interfaz natural (UD2)",
            "Con el catálogo abierto, realizamos una interacción válida con la interfaz natural elegida",
            "La aplicación reconoce la interacción y lo indica al usuario");

        Aplicacion.Frente(home);
        string antes = Aplicacion.TituloSeleccionado(home) ?? "(ninguno)";
        string reconocidoAntes = Aplicacion.Texto(home, "txtReconocido");
        Decir(c, "siguiente");
        bool reconocido = Aplicacion.Esperar(() =>
            Aplicacion.Texto(home, "txtReconocido").StartsWith("Reconocido: \"siguiente juego\"") &&
            Aplicacion.Texto(home, "txtReconocido") != reconocidoAntes || Aplicacion.TituloSeleccionado(home) != antes, 10000);
        Aplicacion.Esperar(() => Aplicacion.Texto(home, "txtReconocido").StartsWith("Reconocido: \"siguiente juego\""), 3000);
        string indicadorRespuesta = Aplicacion.Texto(home, "txtMicrofono");
        string respuesta = Aplicacion.Texto(home, "txtEstado");
        // Se espera a que termine la respuesta hablada: el indicador vuelve a «Escuchando»
        EsperarSilencio(home);
        string indicador = Aplicacion.Texto(home, "txtReconocido");
        string micro = Aplicacion.Texto(home, "txtMicrofono");
        string despues = Aplicacion.TituloSeleccionado(home) ?? "(ninguno)";
        Capturar(c, home, "TC01_reconocido.png", $"Indicador «{indicador}» en la barra de estado y micrófono «{micro}»");

        Cerrar(c, reconocido && indicador.StartsWith("Reconocido: \"siguiente juego\"") && indicador.Contains("confianza"),
            $"Modo: {ModoTexto()}. La barra de estado muestra «{indicador}» y la selección pasa de «{antes}» a «{despues}». " +
            $"Mientras responde, el indicador pasa a «{indicadorRespuesta}» con el mensaje «{respuesta}» y después vuelve a «{micro}».");
    }

    private static void TC02_AccionPorVoz(Window home)
    {
        var c = NuevoCaso("TC 02", "TC 02. Acción en el catálogo mediante interacción natural", "Interfaz natural (UD2)",
            "Realizamos la interacción asociada a una acción del catálogo",
            "El catálogo ejecuta la acción asociada, sin usar teclado ni ratón");

        Aplicacion.Frente(home);
        string seleccionado = Aplicacion.TituloSeleccionado(home) ?? "";
        FilaJuego juego = bd.LeerJuegos().First(f => f.Titulo == seleccionado);
        int contadorAntes = Aplicacion.Contador(home);
        string totalAntes = Aplicacion.TotalTexto(home);
        Capturar(c, home, "TC02_antes.png", $"Antes de la orden: «{seleccionado}» seleccionado, carrito ({contadorAntes}), {totalAntes}");
        c.Pasos.Add($"Estado inicial: juego seleccionado «{seleccionado}», carrito ({contadorAntes}), {totalAntes}");

        Decir(c, "anadir");
        Aplicacion.Esperar(() => Aplicacion.Contador(home) == contadorAntes + 1, 10000);
        Aplicacion.Esperar(() => Aplicacion.Texto(home, "txtReconocido").Contains("añadir al carrito"), 3000);
        int contadorDespues = Aplicacion.Contador(home);
        string totalDespues = Aplicacion.TotalTexto(home);
        string reconocido = Aplicacion.Texto(home, "txtReconocido");
        string estado = Aplicacion.Texto(home, "txtEstado");
        Capturar(c, home, "TC02_despues.png", $"Después de decir «añadir al carrito»: carrito ({contadorDespues}) y {totalDespues}, sin teclado ni ratón");
        EsperarSilencio(home);

        Decir(c, "ver");
        bool abierto = Aplicacion.Esperar(() => app.BuscarVentana(Aplicacion.TituloCarrito) != null, 10000);
        Thread.Sleep(800);
        Window? carrito = app.BuscarVentana(Aplicacion.TituloCarrito);
        int filas = carrito == null ? 0 : Aplicacion.FilasCarrito(carrito).Count;
        if (carrito != null)
        {
            Aplicacion.Frente(home);
            Aplicacion.Frente(carrito);
            CapturarZona(c, home, "TC02_ver_carrito.png", "La orden «ver carrito» abre la ventana Carrito con el juego añadido por voz");
        }
        EsperarSilencio(home);
        Decir(c, "cerrar");
        bool cerrado = Aplicacion.Esperar(() => app.BuscarVentana(Aplicacion.TituloCarrito) == null, 10000);
        EsperarSilencio(home);

        bool ok = contadorDespues == contadorAntes + 1 &&
                  Aplicacion.Importe(totalDespues) == Aplicacion.Importe(totalAntes) + juego.Precio &&
                  abierto && filas == contadorDespues && cerrado;
        Cerrar(c, ok,
            $"Modo: {ModoTexto()}. Sin tocar teclado ni ratón: «añadir al carrito» → «{reconocido}»; el contador pasa de {contadorAntes} a {contadorDespues} " +
            $"y el total de «{totalAntes.Replace("Total: ", "")}» a «{totalDespues.Replace("Total: ", "")}» (+{juego.PrecioTexto} de «{seleccionado}»). " +
            $"Respuesta: «{estado}». «ver carrito» {(abierto ? $"abre la ventana Carrito con {filas} juego(s)" : "NO abre el carrito")} y " +
            $"«cerrar carrito» {(cerrado ? "la cierra" : "NO la cierra")}.");
    }

    private static void TC03_NoReconocida(Window home)
    {
        var c = NuevoCaso("TC 03", "TC 03. Interacción no reconocida", "Interfaz natural (UD2)",
            "Realizamos una interacción que no corresponde a ninguna acción",
            "La aplicación muestra al usuario el mensaje «Interacción no reconocida», no ejecuta ninguna acción y sigue funcionando con normalidad");

        Aplicacion.Frente(home);
        int contador = Aplicacion.Contador(home);
        string total = Aplicacion.TotalTexto(home);
        string seleccion = Aplicacion.TituloSeleccionado(home) ?? "";
        string estadoAntes = Aplicacion.Texto(home, "txtEstado");
        Decir(c, "no_comando");
        bool mostrado = Aplicacion.Esperar(() =>
            Aplicacion.Texto(home, "txtReconocido") == "Interacción no reconocida" &&
            Aplicacion.Texto(home, "txtEstado") != estadoAntes, 12000);
        string indicador = Aplicacion.Texto(home, "txtReconocido");
        string estado = Aplicacion.Texto(home, "txtEstado");
        bool sinCambios = Aplicacion.Contador(home) == contador && Aplicacion.TotalTexto(home) == total &&
                          (Aplicacion.TituloSeleccionado(home) ?? "") == seleccion &&
                          app.BuscarVentana(Aplicacion.TituloCarrito) == null;
        Capturar(c, home, "TC03_no_reconocida.png", "Frase que no es una orden: «Interacción no reconocida» y no cambia nada");
        EsperarSilencio(home);

        c.Pasos.Add("Para comprobar que sigue funcionando, se da después una orden válida");
        Decir(c, "siguiente");
        bool sigue = Aplicacion.Esperar(() => Aplicacion.TituloSeleccionado(home) != seleccion, 10000);
        Aplicacion.Esperar(() => Aplicacion.Texto(home, "txtReconocido").StartsWith("Reconocido: \"siguiente juego\""), 3000);
        string nuevaSeleccion = Aplicacion.TituloSeleccionado(home) ?? "";
        Capturar(c, home, "TC03_sigue_funcionando.png", $"Después, «siguiente juego» se reconoce con normalidad (selecciona «{nuevaSeleccion}»)");
        EsperarSilencio(home);

        Cerrar(c, mostrado && sinCambios && sigue && app.Vivo,
            $"Modo: {ModoTexto()}. Con «{frases["no_comando"]}» la aplicación muestra «{indicador}» y en la barra de estado «{estado}». " +
            $"No se ejecuta ninguna acción: carrito ({Aplicacion.Contador(home)}), «{Aplicacion.TotalTexto(home)}», selección «{seleccion}» sin cambios. " +
            $"La aplicación sigue respondiendo: a continuación «siguiente juego» selecciona «{nuevaSeleccion}».");
    }

    /// <summary>
    /// Vídeo de la interfaz natural (--video): BD desde cero, aplicación con --audio-wav y
    /// guion de órdenes habladas que suenan por los altavoces y se reconocen de verdad.
    /// </summary>
    private static void GrabarVideo(string exe)
    {
        string ffmpeg = Environment.GetEnvironmentVariable("FFMPEG_EXE")
                        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet", "Links", "ffmpeg.exe");
        PrepararCarpetaWav();
        Directory.CreateDirectory(carpetaAudio);
        Paso("Generando las órdenes del vídeo en WAV");
        foreach (string frase in Video.Guion.Select(g => g.Frase).Distinct())
        {
            Audio.GenerarWav(frase, RutaWav(Video.ClaveWav(frase)));
        }

        bd.EjecutarScript(Path.Combine(raiz, "database.sql"), raiz);
        using (app = new Aplicacion(exe))
        using (VolumenAltavoces.Activar(70))
        {
            app.Arrancar("--audio-wav", carpetaEntradaWav);
            Window home = app.EntrarEnHome(Usuario, ClaveCorrecta);
            Aplicacion.Esperar(() => Aplicacion.Texto(home, "txtMicrofono").Contains("Escuchando"), 10000);
            vozAcustica = false;
            Thread.Sleep(1500);
            string destino = Path.Combine(raiz, "evidencias", "Video_interfaz_natural.mp4");
            Paso("Grabando el vídeo…");
            new Video(ffmpeg, Path.Combine(raiz, "tools", "EjecutorPruebas", "video_trabajo"), carpetaEntradaWav)
                .Grabar(home, RutaWav, EsperarSilencio, destino);
            Paso("Vídeo guardado en " + destino);
        }
    }

    /// <summary>Reproduce la orden por los altavoces (modo acústico) o la deja en la carpeta de audio WAV.</summary>
    private static void Decir(ResultadoCaso c, string clave)
    {
        string frase = frases[clave];
        if (vozAcustica)
        {
            c.Pasos.Add($"Se reproduce por los altavoces la orden «{frase}» (la aplicación escucha por el micrófono)");
            Window home = app.Home;
            string estadoAntes = Aplicacion.Texto(home, "txtEstado");
            Audio.Reproducir(RutaWav(clave));
            if (clave == "no_comando")
            {
                return;
            }
            // Como haría una persona, si no se entiende la orden se repite (como máximo 3 veces)
            for (int intento = 2; intento <= 3; intento++)
            {
                bool entendida = Aplicacion.Esperar(() => Aplicacion.Texto(home, "txtReconocido").Contains(frase) &&
                                                          Aplicacion.Texto(home, "txtEstado") != estadoAntes, 5000);
                if (entendida)
                {
                    return;
                }
                c.Pasos.Add($"La aplicación muestra «{Aplicacion.Texto(home, "txtReconocido")}»: se repite la orden (intento {intento})");
                EsperarSilencio(home);
                estadoAntes = Aplicacion.Texto(home, "txtEstado");
                Audio.Reproducir(RutaWav(clave));
            }
        }
        else
        {
            c.Pasos.Add($"Se entrega a la aplicación el audio WAV de la orden «{frase}» (reconocimiento real con SetInputToWaveFile)");
            File.Copy(RutaWav(clave), Path.Combine(carpetaEntradaWav, $"{DateTime.Now:HHmmssfff}_{clave}.wav"));
        }
    }

    // Espera a que la aplicación termine de hablar antes de la siguiente orden
    private static void EsperarSilencio(Window home)
    {
        Thread.Sleep(500);
        Aplicacion.Esperar(() => !Aplicacion.Texto(home, "txtMicrofono").Contains("Hablando"), 20000);
        Thread.Sleep(vozAcustica ? 900 : 300);
    }

    private static string ModoTexto() => vozAcustica
        ? "acústico real (micrófono + altavoces)"
        : "audio WAV real con --audio-wav (SetInputToWaveFile)";

    // =====================================================================
    // Utilidades
    // =====================================================================

    private static ResultadoCaso NuevoCaso(string id, string titulo, string bloque, string descripcion, string esperado)
    {
        Paso($"{titulo}");
        var c = new ResultadoCaso { Id = id, Titulo = titulo, Bloque = bloque, Descripcion = descripcion, ResultadoEsperado = esperado };
        informe.Casos.Add(c);
        return c;
    }

    private static void Cerrar(ResultadoCaso c, bool ok, string obtenido)
    {
        c.Estado = ok ? "OK" : "FALLO";
        c.ResultadoObtenido = obtenido;
        Console.ForegroundColor = ok ? ConsoleColor.Green : ConsoleColor.Red;
        Console.WriteLine($"   {c.Estado}: {obtenido}");
        Console.ResetColor();
        informe.Guardar(Path.Combine(raiz, "evidencias", "resultados.json"));
    }

    private static void Capturar(ResultadoCaso c, Window ventana, string archivo, string pie)
    {
        Thread.Sleep(300);
        Captura.Ventana(ventana.Properties.NativeWindowHandle.Value, Path.Combine(carpetaCapturas, archivo));
        c.Capturas.Add(new Evidencia(archivo, pie));
    }

    private static void CapturarZona(ResultadoCaso c, Window ventana, string archivo, string pie)
    {
        Thread.Sleep(400);
        Captura.ZonaDeVentana(ventana.Properties.NativeWindowHandle.Value, Path.Combine(carpetaCapturas, archivo));
        c.Capturas.Add(new Evidencia(archivo, pie));
    }

    private static string RutaWav(string clave) => Path.Combine(carpetaAudio, $"orden_{clave}.wav");

    private static string FormatoEur(decimal d) => d.ToString("N2", Es) + " €";

    private static void PrepararCarpetas()
    {
        if (Directory.Exists(carpetaCapturas))
        {
            foreach (string f in Directory.GetFiles(carpetaCapturas, "TC*.png")) File.Delete(f);
        }
        Directory.CreateDirectory(carpetaCapturas);
        Directory.CreateDirectory(carpetaAudio);
        PrepararCarpetaWav();
    }

    private static void PrepararCarpetaWav()
    {
        if (Directory.Exists(carpetaEntradaWav)) Directory.Delete(carpetaEntradaWav, true);
        Directory.CreateDirectory(carpetaEntradaWav);
    }

    private static void Paso(string texto)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {texto}");
        Console.ResetColor();
    }

    private static void Ejecutar(string exe, string argumentos, string dir)
    {
        Paso($"{exe} {argumentos}");
        using Process p = Process.Start(new ProcessStartInfo(exe, argumentos) { WorkingDirectory = dir, UseShellExecute = false })!;
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException($"{exe} terminó con código {p.ExitCode}");
    }

    private static string? ValorArgumento(string[] args, string nombre)
    {
        int i = Array.IndexOf(args, nombre);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    private static string BuscarRaiz()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir != null && !File.Exists(Path.Combine(dir, "Practica1_PortalVideojuegos.sln")))
        {
            dir = Path.GetDirectoryName(dir);
        }
        return dir ?? throw new InvalidOperationException("No se encuentra la raíz del repositorio.");
    }
}
