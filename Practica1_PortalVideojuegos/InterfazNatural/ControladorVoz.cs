using System.Globalization;
using System.IO;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Text.RegularExpressions;

namespace Practica1_PortalVideojuegos.InterfazNatural
{
    /// <summary>
    /// Interfaz natural por voz con System.Speech: reconoce órdenes en español con
    /// una gramática cerrada y responde hablando.
    /// </summary>
    /// <remarks>
    /// <para>No toca la interfaz: solo lanza eventos (<see cref="ComandoReconocido"/>,
    /// <see cref="InteraccionNoReconocida"/> y <see cref="EstadoCambiado"/>). Los eventos
    /// llegan desde hilos del motor de voz, así que la ventana debe pasarlos a su hilo
    /// con <c>Dispatcher.BeginInvoke</c>.</para>
    /// <para>Fuente de audio: el micrófono por defecto o, para las pruebas automáticas,
    /// archivos WAV (<c>--audio-wav</c>) que se reconocen de verdad con
    /// <see cref="SpeechRecognitionEngine.SetInputToWaveFile"/>.</para>
    /// </remarks>
    public sealed class ControladorVoz : IDisposable
    {
        /// <summary>
        /// Confianza mínima para aceptar una orden. Por debajo se considera
        /// «Interacción no reconocida» y no se ejecuta nada.
        /// </summary>
        public const float UmbralConfianza = 0.60f;

        /// <summary>Mensaje exacto que se muestra al usuario si no se entiende la orden.</summary>
        public const string MensajeNoReconocida = "Interacción no reconocida";

        private const string NombreGramaticaOrdenes = "ordenes";
        private const string NombreGramaticaBuscar = "buscar";
        private const string ClaveTitulo = "titulo";
        private const string CarpetaProcesados = "procesados";

        // Un rechazo más corto que esto suele ser un golpe o un ruido, no una frase
        private static readonly TimeSpan DuracionMinimaRechazo = TimeSpan.FromMilliseconds(350);
        // Evita repetir «Interacción no reconocida» varias veces seguidas por el mismo ruido
        private static readonly TimeSpan PausaEntreRechazos = TimeSpan.FromSeconds(1.5);
        // Puerta de ruido del micrófono (nivel 0-100 de AudioLevelUpdated): medido con el micrófono del portátil
        // en una habitación en silencio, el ruido de fondo no pasa de 2; la voz supera ese nivel
        private const int NivelMaximoRuidoFondo = 2;

        private static readonly Dictionary<string, ComandoVoz> frases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["siguiente juego"] = ComandoVoz.SiguienteJuego,
            ["juego siguiente"] = ComandoVoz.SiguienteJuego,
            ["juego anterior"] = ComandoVoz.JuegoAnterior,
            ["añadir al carrito"] = ComandoVoz.AnadirAlCarrito,
            ["ver carrito"] = ComandoVoz.VerCarrito,
            ["abrir carrito"] = ComandoVoz.VerCarrito,
            ["cerrar carrito"] = ComandoVoz.CerrarCarrito,
            ["vaciar carrito"] = ComandoVoz.VaciarCarrito,
            ["ver todos"] = ComandoVoz.VerTodos,
            ["recargar catálogo"] = ComandoVoz.RecargarCatalogo,
            ["ayuda"] = ComandoVoz.Ayuda
        };

        private readonly object cerrojo = new();
        private readonly string? rutaAudio;
        private SpeechRecognitionEngine? motor;
        private SpeechSynthesizer? sintetizador;
        private Grammar? gramaticaBuscar;
        private IReadOnlyCollection<string> titulos = Array.Empty<string>();
        private IReadOnlyCollection<string>? titulosPendientes;
        private Prompt? fraseActual;
        private Timer? temporizadorCarpeta;
        private string? wavEnCurso;
        private bool activo;
        private bool reconociendo;
        private bool hablando;
        private DateTime ultimoRechazo = DateTime.MinValue;
        private int nivelFrase;

        /// <summary>
        /// Crea el controlador. No empieza a escuchar hasta llamar a <see cref="Iniciar"/>.
        /// </summary>
        /// <param name="rutaAudioWav">
        /// <c>null</c> para usar el micrófono; o un archivo WAV, o una carpeta en la que se
        /// irán dejando archivos WAV, para reconocer audio grabado.
        /// </param>
        public ControladorVoz(string? rutaAudioWav = null)
        {
            rutaAudio = rutaAudioWav;
        }

        /// <summary>Se produce al reconocer una orden con confianza suficiente.</summary>
        public event EventHandler<ComandoVozEventArgs>? ComandoReconocido;

        /// <summary>
        /// Se produce cuando se oye algo que no es una orden, o una orden con confianza
        /// inferior a <see cref="UmbralConfianza"/>. No se debe ejecutar ninguna acción.
        /// </summary>
        public event EventHandler<InteraccionNoReconocidaEventArgs>? InteraccionNoReconocida;

        /// <summary>Se produce cuando cambia el estado (escuchando, hablando, desactivado, error).</summary>
        public event EventHandler<EstadoVozEventArgs>? EstadoCambiado;

        /// <summary>Órdenes disponibles, tal como se muestran en la ayuda.</summary>
        public static IReadOnlyList<string> OrdenesDisponibles { get; } = new[]
        {
            "siguiente juego", "juego anterior", "añadir al carrito", "ver carrito",
            "cerrar carrito", "vaciar carrito", "buscar <título>", "ver todos",
            "recargar catálogo", "ayuda"
        };

        /// <summary>Indica si el reconocimiento está activado.</summary>
        public bool Activo
        {
            get { lock (cerrojo) { return activo; } }
        }

        /// <summary>Indica si la fuente de audio es el micrófono (y no archivos WAV).</summary>
        public bool UsaMicrofono => rutaAudio == null;

        /// <summary>Descripción de la fuente de audio para mostrarla al usuario.</summary>
        public string DescripcionFuente => UsaMicrofono ? "micrófono" : "audio WAV";

        /// <summary>
        /// Activa el reconocimiento. Si algo falla (no hay micrófono, no hay reconocedor
        /// en español...) no lanza excepción: avisa con <see cref="EstadoCambiado"/>
        /// en estado <see cref="EstadoVoz.Error"/> y el resto de la aplicación sigue funcionando.
        /// </summary>
        /// <returns><c>true</c> si ha empezado a escuchar.</returns>
        public bool Iniciar()
        {
            string mensaje;
            lock (cerrojo)
            {
                if (activo)
                {
                    return true;
                }

                try
                {
                    motor ??= CrearMotor();
                    activo = true;
                    if (UsaMicrofono)
                    {
                        AsignarMicrofono();
                        EmpezarReconocer();
                        mensaje = "Escuchando por el micrófono. Di «ayuda» para oír las órdenes.";
                    }
                    else if (Directory.Exists(rutaAudio))
                    {
                        Directory.CreateDirectory(Path.Combine(rutaAudio, CarpetaProcesados));
                        temporizadorCarpeta = new Timer(_ => RevisarCarpeta(), null, 300, 300);
                        mensaje = "Escuchando el audio WAV de la carpeta de entrada.";
                    }
                    else if (File.Exists(rutaAudio))
                    {
                        ReconocerArchivo(rutaAudio!);
                        mensaje = "Reconociendo el audio WAV " + Path.GetFileName(rutaAudio) + ".";
                    }
                    else
                    {
                        throw new InvalidOperationException("No se encuentra el audio indicado en --audio-wav: " + rutaAudio);
                    }
                }
                catch (Exception ex) when (ex is InvalidOperationException or PlatformNotSupportedException or IOException)
                {
                    activo = false;
                    mensaje = ex.Message;
                    Notificar(EstadoVoz.Error, mensaje);
                    return false;
                }
            }

            Notificar(EstadoVoz.Escuchando, mensaje);
            return true;
        }

        /// <summary>Desactiva el reconocimiento (se puede volver a activar con <see cref="Iniciar"/>).</summary>
        public void Detener()
        {
            lock (cerrojo)
            {
                if (!activo)
                {
                    return;
                }

                activo = false;
                temporizadorCarpeta?.Dispose();
                temporizadorCarpeta = null;
                if (reconociendo)
                {
                    motor?.RecognizeAsyncCancel();
                }
            }

            Notificar(EstadoVoz.Desactivado, "Reconocimiento de voz desactivado.");
        }

        /// <summary>
        /// Regenera la gramática «buscar &lt;título&gt;» con los títulos del catálogo.
        /// Se llama cada vez que se carga el catálogo de la base de datos.
        /// </summary>
        /// <param name="nuevosTitulos">Títulos de los juegos.</param>
        public void ActualizarTitulos(IEnumerable<string> nuevosTitulos)
        {
            lock (cerrojo)
            {
                titulos = nuevosTitulos.Distinct().ToList();
                if (motor == null)
                {
                    return;
                }

                if (reconociendo)
                {
                    // Con el motor en marcha la gramática se cambia en un punto seguro
                    titulosPendientes = titulos;
                    motor.RequestRecognizerUpdate();
                }
                else
                {
                    CargarGramaticaBuscar();
                }
            }
        }

        /// <summary>
        /// Lee un texto en voz alta (voz en español si está instalada). Mientras habla,
        /// el micrófono deja de escuchar para que la aplicación no se oiga a sí misma.
        /// </summary>
        /// <param name="texto">Texto que se lee.</param>
        public void Hablar(string texto)
        {
            lock (cerrojo)
            {
                if (sintetizador == null)
                {
                    return;
                }

                hablando = true;
                if (UsaMicrofono && reconociendo)
                {
                    motor?.RecognizeAsyncCancel();
                }

                sintetizador.SpeakAsyncCancelAll();
                fraseActual = sintetizador.SpeakAsync(texto);
            }

            Notificar(EstadoVoz.Hablando, "Respondiendo: " + texto);
        }

        /// <summary>Detiene el reconocimiento y libera el motor y el sintetizador.</summary>
        public void Dispose()
        {
            Detener();
            lock (cerrojo)
            {
                sintetizador?.SpeakAsyncCancelAll();
                sintetizador?.Dispose();
                sintetizador = null;
                motor?.Dispose();
                motor = null;
            }
        }

        private SpeechRecognitionEngine CrearMotor()
        {
            RecognizerInfo? info = SpeechRecognitionEngine.InstalledRecognizers()
                .OrderByDescending(r => r.Culture.Name == "es-ES")
                .FirstOrDefault(r => r.Culture.TwoLetterISOLanguageName == "es");
            if (info == null)
            {
                throw new InvalidOperationException(
                    "No hay ningún reconocedor de voz en español instalado. Instálalo en Configuración > " +
                    "Hora e idioma > Idioma y región > Español (España) > Opciones de idioma > Voz, " +
                    "y vuelve a abrir la aplicación. El catálogo funciona igual con ratón y teclado.");
            }

            var nuevoMotor = new SpeechRecognitionEngine(info);
            nuevoMotor.LoadGrammar(CrearGramaticaOrdenes(info.Culture));
            nuevoMotor.SpeechRecognized += AlReconocer;
            nuevoMotor.SpeechRecognitionRejected += AlRechazar;
            nuevoMotor.SpeechDetected += (_, _) => nivelFrase = 0;
            nuevoMotor.AudioLevelUpdated += (_, e) => nivelFrase = Math.Max(nivelFrase, e.AudioLevel);
            nuevoMotor.RecognizeCompleted += AlTerminarReconocimiento;
            nuevoMotor.RecognizerUpdateReached += AlLlegarActualizacion;
            motor = nuevoMotor;
            CargarGramaticaBuscar();

            sintetizador = new SpeechSynthesizer();
            InstalledVoice? vozEspanol = sintetizador.GetInstalledVoices()
                .FirstOrDefault(v => v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName == "es");
            if (vozEspanol != null)
            {
                sintetizador.SelectVoice(vozEspanol.VoiceInfo.Name);
            }
            sintetizador.SetOutputToDefaultAudioDevice();
            sintetizador.SpeakCompleted += AlTerminarDeHablar;

            return nuevoMotor;
        }

        private void AsignarMicrofono()
        {
            try
            {
                motor!.SetInputToDefaultAudioDevice();
            }
            catch (InvalidOperationException ex)
            {
                throw new InvalidOperationException(
                    "No se ha encontrado ningún micrófono. Conecta uno y pulsa el botón del micrófono de la barra de estado. " +
                    "El catálogo funciona igual con ratón y teclado.", ex);
            }
        }

        private static Grammar CrearGramaticaOrdenes(CultureInfo cultura)
        {
            var constructor = new GrammarBuilder { Culture = cultura };
            constructor.Append(new Choices(frases.Keys.ToArray()));
            return new Grammar(constructor) { Name = NombreGramaticaOrdenes };
        }

        // «buscar» + uno de los títulos del catálogo. Cada título se añade también con los
        // números en palabras («Forza Horizon cinco») para que se entienda de las dos formas.
        private void CargarGramaticaBuscar()
        {
            if (gramaticaBuscar != null)
            {
                motor!.UnloadGrammar(gramaticaBuscar);
                gramaticaBuscar = null;
            }

            var opciones = new Choices();
            int variantes = 0;
            foreach (string titulo in titulos)
            {
                foreach (string variante in VariantesHabladas(titulo))
                {
                    opciones.Add(new SemanticResultValue(variante, titulo));
                    variantes++;
                }
            }

            if (variantes == 0)
            {
                return;
            }

            var constructor = new GrammarBuilder { Culture = motor!.RecognizerInfo.Culture };
            constructor.Append("buscar");
            constructor.Append(new SemanticResultKey(ClaveTitulo, opciones));
            gramaticaBuscar = new Grammar(constructor) { Name = NombreGramaticaBuscar };
            motor.LoadGrammar(gramaticaBuscar);
        }

        private static IEnumerable<string> VariantesHabladas(string titulo)
        {
            string limpio = Regex.Replace(titulo, @"[^\p{L}\p{N}\s]", " ");
            limpio = Regex.Replace(limpio, @"\s+", " ").Trim();
            if (limpio.Length == 0)
            {
                yield break;
            }

            yield return limpio;
            string conPalabras = Regex.Replace(limpio, @"\b(\d{1,2}|II|III|IV)\b", m => NumeroEnPalabras(m.Value));
            if (conPalabras != limpio)
            {
                yield return conPalabras;
            }
        }

        private static string NumeroEnPalabras(string numero)
        {
            string[] unidades =
            {
                "cero", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve", "diez",
                "once", "doce", "trece", "catorce", "quince", "dieciséis", "diecisiete", "dieciocho",
                "diecinueve", "veinte", "veintiuno", "veintidós", "veintitrés", "veinticuatro",
                "veinticinco", "veintiséis", "veintisiete", "veintiocho", "veintinueve"
            };
            string[] decenas = { "", "", "", "treinta", "cuarenta", "cincuenta", "sesenta", "setenta", "ochenta", "noventa" };

            int valor = numero switch { "II" => 2, "III" => 3, "IV" => 4, _ => int.Parse(numero, CultureInfo.InvariantCulture) };
            if (valor < unidades.Length)
            {
                return unidades[valor];
            }
            return valor % 10 == 0 ? decenas[valor / 10] : decenas[valor / 10] + " y " + unidades[valor % 10];
        }

        private void AlReconocer(object? sender, SpeechRecognizedEventArgs e)
        {
            RecognitionResult resultado = e.Result;
            if (resultado.Confidence < UmbralConfianza)
            {
                NotificarRechazo(resultado.Text, resultado.Confidence);
                return;
            }

            if (resultado.Grammar.Name == NombreGramaticaBuscar && resultado.Semantics.ContainsKey(ClaveTitulo))
            {
                string titulo = (string)resultado.Semantics[ClaveTitulo].Value;
                ComandoReconocido?.Invoke(this, new ComandoVozEventArgs(ComandoVoz.Buscar, resultado.Text, resultado.Confidence, titulo));
            }
            else if (frases.TryGetValue(resultado.Text, out ComandoVoz comando))
            {
                ComandoReconocido?.Invoke(this, new ComandoVozEventArgs(comando, resultado.Text, resultado.Confidence, null));
            }
            else
            {
                NotificarRechazo(resultado.Text, resultado.Confidence);
            }
        }

        private void AlRechazar(object? sender, SpeechRecognitionRejectedEventArgs e)
        {
            // Ruidos muy cortos (un golpe, un clic) no se tratan como interacciones
            if (e.Result.Audio != null && e.Result.Audio.Duration < DuracionMinimaRechazo)
            {
                return;
            }
            // Con micrófono, el ruido de fondo (sin palabras o casi sin volumen) tampoco
            if (UsaMicrofono && (string.IsNullOrWhiteSpace(e.Result.Text) || nivelFrase <= NivelMaximoRuidoFondo))
            {
                return;
            }
            NotificarRechazo(e.Result.Text, e.Result.Confidence);
        }

        private void NotificarRechazo(string texto, float confianza)
        {
            lock (cerrojo)
            {
                if (UsaMicrofono && DateTime.Now - ultimoRechazo < PausaEntreRechazos)
                {
                    return;
                }
                ultimoRechazo = DateTime.Now;
            }
            InteraccionNoReconocida?.Invoke(this, new InteraccionNoReconocidaEventArgs(texto, confianza));
        }

        private void AlTerminarDeHablar(object? sender, SpeakCompletedEventArgs e)
        {
            bool reanudado;
            lock (cerrojo)
            {
                // Al cancelar una frase para decir otra también llega este evento: se ignora
                if (e.Prompt != fraseActual)
                {
                    return;
                }

                hablando = false;
                reanudado = activo;
                if (activo && UsaMicrofono && !reconociendo)
                {
                    EmpezarReconocer();
                }
            }

            if (reanudado)
            {
                Notificar(EstadoVoz.Escuchando, "Escuchando por el " + DescripcionFuente + ".");
            }
        }

        private void AlTerminarReconocimiento(object? sender, RecognizeCompletedEventArgs e)
        {
            bool finAudioUnico = false;
            lock (cerrojo)
            {
                reconociendo = false;
                if (wavEnCurso != null)
                {
                    // Se suelta el archivo para poder moverlo a «procesados»
                    motor?.SetInputToNull();
                    if (Directory.Exists(rutaAudio))
                    {
                        string destino = Path.Combine(rutaAudio, CarpetaProcesados, Path.GetFileName(wavEnCurso));
                        try
                        {
                            File.Move(wavEnCurso, destino, overwrite: true);
                        }
                        catch (IOException)
                        {
                            // Si no se puede mover, se borra para no reconocerlo dos veces
                            File.Delete(wavEnCurso);
                        }
                    }
                    else
                    {
                        activo = false;
                        finAudioUnico = true;
                    }
                    wavEnCurso = null;
                }
                else if (activo && UsaMicrofono && !hablando)
                {
                    EmpezarReconocer();
                }
            }

            if (finAudioUnico)
            {
                Notificar(EstadoVoz.Desactivado, "Audio WAV reconocido por completo.");
            }
        }

        private void AlLlegarActualizacion(object? sender, RecognizerUpdateReachedEventArgs e)
        {
            lock (cerrojo)
            {
                if (titulosPendientes != null)
                {
                    titulosPendientes = null;
                    CargarGramaticaBuscar();
                }
            }
        }

        // Modo carpeta: cada WAV que aparece se reconoce entero y se mueve a «procesados»
        private void RevisarCarpeta()
        {
            lock (cerrojo)
            {
                if (!activo || reconociendo || wavEnCurso != null || motor == null)
                {
                    return;
                }

                string? siguiente = Directory.GetFiles(rutaAudio!, "*.wav").OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault();
                if (siguiente == null || EstaSiendoEscrito(siguiente))
                {
                    return;
                }

                ReconocerArchivo(siguiente);
            }
        }

        private void ReconocerArchivo(string ruta)
        {
            motor!.SetInputToWaveFile(ruta);
            wavEnCurso = ruta;
            EmpezarReconocer();
        }

        private void EmpezarReconocer()
        {
            motor!.RecognizeAsync(RecognizeMode.Multiple);
            reconociendo = true;
        }

        private static bool EstaSiendoEscrito(string ruta)
        {
            try
            {
                using FileStream _ = File.Open(ruta, FileMode.Open, FileAccess.Read, FileShare.None);
                return false;
            }
            catch (IOException)
            {
                return true;
            }
        }

        private void Notificar(EstadoVoz estado, string mensaje) =>
            EstadoCambiado?.Invoke(this, new EstadoVozEventArgs(estado, mensaje));
    }
}
