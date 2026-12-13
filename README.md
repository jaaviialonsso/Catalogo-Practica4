# Portal Gamer · Catálogo de videojuegos (Práctica 4)

Aplicación de escritorio **WPF (.NET 8)** para el módulo *Desarrollo de Interfaces* (2º DAM).
Continúa la Práctica 3 (login contra MySQL) y añade:

- **Interfaz natural por voz** con `System.Speech`: órdenes en español y respuesta hablada.
- **Componente propio `TarjetaJuego`** en una biblioteca de controles independiente
  (`Catalogo.Componentes`) que aparece en el Cuadro de herramientas de Visual Studio.
- **Catálogo y carrito de la compra**: la Home carga los juegos de MySQL y crea una tarjeta por
  juego; ventana Carrito con quitar y vaciar.

![Home del catálogo](evidencias/capturas/TC04_home.png)

## Requisitos

| Componente | Versión | Notas |
|---|---|---|
| Windows | 10 / 11 | WPF y System.Speech solo funcionan en Windows |
| .NET SDK | 8.0 o superior | el proyecto apunta a `net8.0-windows` |
| Visual Studio | 2022 / 2026 con «Desarrollo de escritorio de .NET» | opcional, para ver el Cuadro de herramientas |
| MySQL Server | 8.x | probado con MySQL 8.4 |
| Voz en español | reconocimiento de voz «Español (España)» | Configuración > Hora e idioma > Idioma y región > Español (España) > Opciones de idioma > Voz |
| Micrófono | cualquiera | sin micrófono la aplicación funciona igual con ratón y teclado |

## Puesta en marcha

1. **Base de datos.** Ejecuta `database.sql` como `root` desde la carpeta del proyecto. Se puede
   repetir: deja la BD desde cero.
   ```powershell
   & "C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe" -u root -p --default-character-set=utf8mb4 -e "source database.sql"
   ```
   Crea la BD `catalogo_videojuegos`, las tablas `Usuarios` y `Juegos` (8 juegos de prueba) y el
   usuario de aplicación `catalogo_app`, que solo tiene los permisos que necesita.
2. **Conexión.** La cadena está en `Practica1_PortalVideojuegos/appsettings.json` y usa el
   usuario `catalogo_app` del script, así que no hay que tocar nada. Para usar otro servidor o
   usuario, copia `appsettings.local.ejemplo.json` como `appsettings.local.json` (Git lo ignora)
   y pon ahí tus datos.
3. **Ejecutar.** Abre `Practica1_PortalVideojuegos.slnx` y pulsa F5, o desde la consola:
   ```powershell
   dotnet run --project Practica1_PortalVideojuegos
   ```
4. **Usuarios de prueba:** `alumno` / `dam` y `admin` / `1234`.

## Uso

| Acción | Ratón | Teclado | Voz |
|---|---|---|---|
| Seleccionar juego | clic en la tarjeta | ← / → | «siguiente juego», «juego anterior» |
| Añadir al carrito | «Añadir al carrito» | Intro | «añadir al carrito» |
| Ver la ficha del juego | doble clic en la tarjeta | | |
| Abrir / cerrar el carrito | botón «Carrito (n)» / «Cerrar» | Ctrl+K / Esc | «ver carrito», «cerrar carrito» |
| Quitar un juego | «Quitar juego» | Supr | |
| Vaciar el carrito | «Vaciar» (pide confirmación) | | «vaciar carrito» |
| Buscar por título | caja de búsqueda | Ctrl+F | «buscar *título*» (p. ej. «buscar Gran Turismo siete») |
| Quitar el filtro | | Esc | «ver todos» |
| Recargar el catálogo | «Recargar catálogo» | F5 | «recargar catálogo» |
| Ver las órdenes de voz | «Órdenes de voz» | F1 | «ayuda» |
| Activar / desactivar la voz | botón del micrófono | Ctrl+M | |

La barra de estado muestra el estado del micrófono (*Escuchando*, *Hablando*, *Desactivado*) y
la última orden, por ejemplo `Reconocido: "añadir al carrito" (confianza 71 %)`. Si lo que se
dice no es una orden, o la confianza es menor de 0,60, aparece **«Interacción no reconocida»** y
no se ejecuta nada. Mientras la aplicación habla deja de escuchar, para no reconocerse a sí misma,
y el ruido de fondo sin palabras se descarta.

## Estructura

```
Practica1_PortalVideojuegos.slnx
├── Practica1_PortalVideojuegos/     Aplicación WPF (proyecto de inicio)
│   ├── F_Login.xaml                 Login y alta de usuarios (Práctica 3, misma lógica)
│   ├── MainWindow.xaml              Home: tarjetas, búsqueda, carrito y barra de estado
│   ├── FrmCarrito.xaml              Ventana Carrito (quitar, vaciar, total)
│   ├── FrmDetalle.xaml              Ficha del juego (evento VerDetalle)
│   ├── Datos/                       DatabaseHelper (conexión) y JuegoRepositorio (consultas parametrizadas)
│   ├── Modelos/Juego.cs
│   ├── Servicios/Carrito.cs         Lógica del carrito y evento CarritoCambiado
│   ├── InterfazNatural/             ControladorVoz (System.Speech) y órdenes
│   └── Caratulas/                   Imágenes de las carátulas
├── Catalogo.Componentes/            Biblioteca de controles
│   ├── TarjetaJuego.xaml(.cs)       Componente con propiedades de dependencia y eventos propios
│   ├── CarritoEventArgs.cs          Datos del juego en el evento AgregadoAlCarrito
│   └── FormatoMoneda.cs             Precios en formato español («59,99 €»)
├── Catalogo.Tests/                  Pruebas unitarias xUnit del carrito
├── database.sql                     Script completo de la base de datos
├── sql/tc05_insert_juego_nuevo.sql  INSERT del caso de prueba TC 05
├── evidencias/                      Capturas, audios, vídeo y resultados del Plan de Pruebas
└── tools/                           Herramientas de pruebas (fuera de la solución)
```

## Componente `TarjetaJuego`

Al compilar la solución aparece en el Cuadro de herramientas, en la pestaña
**«Controles de Catalogo.Componentes»**, con su propio icono.

| Propiedad | Tipo | Valor por defecto |
|---|---|---|
| `JuegoId` | `int` | `0` |
| `Titulo` | `string` | `"Título del juego"` |
| `Plataforma` | `string` | `"PC"` |
| `Precio` | `decimal` | `0` (no admite negativos) |
| `Caratula` | `ImageSource` | imagen «Sin carátula» |
| `Seleccionada` | `bool` | `false` |
| `ColorAcento` | `Color` | cian `#00E5FF` |
| `MostrarBoton` | `bool` | `true` |

Son propiedades de dependencia con `[Category("Juego")]`, `[Description]` y `[DefaultValue]`.

| Evento | Cuándo se lanza |
|---|---|
| `AgregadoAlCarrito` (`EventHandler<CarritoEventArgs>`, evento por defecto) | al pulsar «Añadir al carrito» |
| `VerDetalle` | al hacer doble clic en la tarjeta |

`SimularClicAgregar()` lanza el mismo evento desde código (lo usan la ficha del juego y la voz).

```xml
<comp:TarjetaJuego JuegoId="1" Titulo="Elden Ring" Plataforma="PC" Precio="59.99"
                   AgregadoAlCarrito="Tarjeta_AgregadoAlCarrito" />
```

## Pruebas

- **Unitarias:** `dotnet test` ejecuta las 18 pruebas de `Catalogo.Tests`.
- **Plan de Pruebas (TC 01–TC 12):** `tools/EjecutorPruebas` (FlaUI) prepara la base de datos,
  maneja la aplicación real compilada en Release, compara lo que se ve con MySQL, captura solo la
  ventana de la aplicación y guarda `evidencias/resultados.json`. Necesita
  `tools/mysql.local.cnf` con el usuario `root` de MySQL (Git lo ignora).
  ```powershell
  dotnet run --project tools/EjecutorPruebas -c Release
  ```
  Para la voz intenta primero la prueba acústica (los WAV suenan por los altavoces y la aplicación
  escucha por el micrófono); si no se reconocen con confianza, arranca la aplicación con
  `--audio-wav <carpeta>` y le entrega los mismos WAV con `SetInputToWaveFile` (reconocimiento
  real, sin `EmulateRecognize`). Con `--video` graba el vídeo de la interfaz natural y con
  `--toolbox` la captura del Cuadro de herramientas.

## Autor

Javier Alonso Yañez · 2º DAM · Desarrollo de Interfaces · IES Barajas
