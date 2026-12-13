# Guía para la defensa · Práctica 4

## Demostración en 2 minutos

1. Login con `alumno` / `dam` → la Home carga las 8 tarjetas desde MySQL.
2. Clic en «Añadir al carrito» en una tarjeta → sube el contador y el total.
3. Decir «siguiente juego» y «añadir al carrito» → la barra de estado muestra lo reconocido y la confianza, y la aplicación responde hablando.
4. Decir algo que no sea una orden → «Interacción no reconocida» y no cambia nada.
5. «ver carrito» → quitar un juego y vaciar (pide confirmación).
6. En Visual Studio: Cuadro de herramientas → «Controles de Catalogo.Componentes» → TarjetaJuego.

## Dónde está cada criterio

| Criterio | Qué enseñar | Dónde |
|---|---|---|
| **RA2 b** Interfaz de voz | Gramática con las órdenes y «buscar + títulos de la BD»; umbral 0,60; respuesta con `SpeechSynthesizer`; deja de escuchar mientras habla | `InterfazNatural/ControladorVoz.cs` |
| **RA3 b** Componente reutilizable | `TarjetaJuego` en la biblioteca `Catalogo.Componentes`, sin saber nada de MySQL ni del carrito | `Catalogo.Componentes/TarjetaJuego.xaml(.cs)` |
| **RA3 c** Propiedades y métodos con valores por defecto | 8 propiedades de dependencia con `DefaultValue`, `Category` y `Description`; validación de `Precio ≥ 0`; carátula por defecto; método `SimularClicAgregar()` | `TarjetaJuego.xaml.cs` |
| **RA3 d** Eventos | `AgregadoAlCarrito` con `CarritoEventArgs` y `VerDetalle`, cada uno con su `protected virtual On…`; `[DefaultEvent]` | `TarjetaJuego.xaml.cs`, `CarritoEventArgs.cs` |
| **RA3 h** Aplicación que usa el componente | La Home crea una tarjeta por juego y se suscribe a sus eventos; el carrito avisa con `CarritoCambiado` | `MainWindow.xaml.cs`, `Servicios/Carrito.cs` |

## Preguntas probables

**1. ¿Por qué propiedades de dependencia y no propiedades normales?**
Porque en WPF son las que admiten enlace de datos, estilos, valores por defecto y aparecen en el panel de Propiedades del diseñador. Además permiten un callback al cambiar (`Precio` actualiza el texto) y validación.

**2. ¿Cómo aparece la tarjeta en el Cuadro de herramientas?**
Visual Studio añade automáticamente los controles públicos de los proyectos de la solución. Lleva `[ToolboxItem(true)]` y el icono va incrustado como recurso con el nombre `Catalogo.Componentes.TarjetaJuego.Icon.png`.

**3. ¿Por qué el evento lleva `CarritoEventArgs` y no el objeto `Juego`?**
Para que la biblioteca no dependa del modelo de la aplicación: el componente es reutilizable en cualquier proyecto. `CarritoEventArgs` tiene el Id, el título, la plataforma y el precio, solo de lectura.

**4. ¿Qué pasa si se dice algo que no es una orden?**
El motor lo rechaza o lo reconoce con confianza menor de 0,60. Se muestra «Interacción no reconocida» (con lo más parecido y la confianza), se dice en voz alta y no se ejecuta nada. Con el micrófono, el ruido sin palabras se descarta.

**5. ¿Cómo evitas que la aplicación se reconozca a sí misma cuando habla?**
Antes de hablar cancela el reconocimiento y lo reanuda en `SpeakCompleted`. El indicador pasa de «Escuchando» a «Hablando».

**6. ¿Cómo funciona «buscar» si los títulos están en la base de datos?**
Cada vez que se carga el catálogo se genera una gramática «buscar» + títulos (también con los números en palabras: «Gran Turismo siete») y se cambia con `RequestRecognizerUpdate`, sin parar el motor.

**7. ¿Cómo probaste la voz sin hablar tú?**
Con audios WAV generados con la voz española de Windows. Primero se reproducen por los altavoces con la aplicación escuchando el micrófono; en mi portátil la confianza quedaba por debajo de 0,60, así que el ejecutor arranca la aplicación con `--audio-wav` y el motor reconoce esos WAV con `SetInputToWaveFile`. Es reconocimiento real, no `EmulateRecognize`.

**8. ¿Por qué no se puede añadir dos veces el mismo juego?**
Son juegos digitales: el carrito comprueba el Id, devuelve `false` y la Home avisa al usuario.

**9. ¿Cómo evitas la inyección SQL y no subir contraseñas?**
Consultas parametrizadas con `MySqlParameter`. La aplicación usa el usuario `catalogo_app` con permisos mínimos; la cadena está en `appsettings.json` y se puede sustituir con `appsettings.local.json`, que Git ignora.

**10. ¿Qué pasa si MySQL está parado o falta una carátula?**
La Home muestra «No se puede cargar el catálogo: el servidor MySQL no responde…» y pide pulsar «Recargar catálogo»; la aplicación no se cierra. Si falta la imagen, la tarjeta muestra «Sin carátula».
