using System;
using System.Collections.Generic;
using System.Linq;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Threading.Tasks;

namespace GameStation.Servicios
{
    public sealed class EstadoVozEventArgs : EventArgs
    {
        public bool MicrofonoActivo { get; }
        public string EstadoMicrofono { get; }
        public string MensajeDiagnostico { get; }
        public bool? ComandoExitoso { get; }

        public EstadoVozEventArgs(bool microfonoActivo, string estadoMicrofono, string mensajeDiagnostico, bool? comandoExitoso = null)
        {
            MicrofonoActivo = microfonoActivo;
            EstadoMicrofono = estadoMicrofono;
            MensajeDiagnostico = mensajeDiagnostico;
            ComandoExitoso = comandoExitoso;
        }
    }

    public sealed class RespuestaVozEventArgs : EventArgs
    {
        public string Comando { get; }
        public string Mensaje { get; }
        public bool? Exito { get; }
        public DateTime FechaHora { get; }

        public RespuestaVozEventArgs(string comando, string mensaje, bool? exito = null)
        {
            Comando = comando;
            Mensaje = mensaje;
            Exito = exito;
            FechaHora = DateTime.Now;
        }
    }

    public sealed class AsistenteVozService : IDisposable
    {
        private static readonly string[] Comandos =
        [
            "tienda", "biblioteca", "comunidad", "soporte", "perfil",
            "ver carrito", "abrir carrito", "cerrar carrito", "vaciar carrito",
            "quitar juego", "quitar seleccionado",
            "comprar carrito", "comprar",
            "bajar carrito", "subir carrito",
            "ir al inicio carrito", "ir al final carrito", "ir al inicio", "ir al final",
            "anadir al carrito", "anadir primero", "anadir siguiente", "anadir anterior",
            "seleccionar juego", "seleccionar primero", "seleccionar siguiente", "seleccionar anterior",
            "siguiente juego", "anterior juego",
            "abrir juego", "confirmar seleccion", "volver", "jugar",
            "buscar", "dictar busqueda", "limpiar busqueda",
            "ver comandos", "mostrar comandos", "comandos",
            "mi cuenta", "foros", "amigos", "ayuda", "contactar",
            "activar micro", "desactivar micro", "cerrar sesion", "salir"
        ];

        private readonly SpeechRecognitionEngine? _rec;
        private readonly Grammar? _gComandos;
        private readonly DictationGrammar? _gDictado;
        private readonly SpeechSynthesizer _tts = new();
        private Grammar? _gTitulos;
        private string _firmaTitulos = string.Empty;
        private string? _errorInicializacion;
        private bool _disposed;

        public bool MicrofonoActivo { get; private set; }
        public bool ModoDictadoActivo { get; private set; }
        public string EstadoMicrofono { get; private set; } = "Inicializando micrófono...";

        public event Action<string>? ComandoReconocido;
        public event Action<string>? TextoDictadoReconocido;
        public event Action<EstadoVozEventArgs>? EstadoActualizado;
        public event Action<RespuestaVozEventArgs>? RespuestaGenerada;

        public AsistenteVozService()
        {
            ConfigurarSintetizador();

            try
            {
                _rec = new SpeechRecognitionEngine();
                _gComandos = new Grammar(new GrammarBuilder(new Choices(Comandos))) { Name = "ComandosGameStation" };
                _rec.LoadGrammar(_gComandos);

                try
                {
                    _gDictado = new DictationGrammar() { Name = "DictadoBusqueda", Enabled = false };
                    _rec.LoadGrammar(_gDictado);
                }
                catch
                {
                    _gDictado = null;
                }

                _rec.SetInputToDefaultAudioDevice();
                _rec.SpeechRecognized += OnRecognized;
                _rec.SpeechRecognitionRejected += OnRejected;

                EstadoMicrofono = "Micrófono listo (en espera)";
                Notificar("Motor de voz inicializado.", null);
            }
            catch (Exception ex)
            {
                _rec = null;
                _errorInicializacion = ex.Message;
                EstadoMicrofono = "Micrófono no disponible";
                Notificar($"Error al iniciar voz: {ex.Message}", false);
            }
        }

        private void ConfigurarSintetizador()
        {
            try
            {
                _tts.SetOutputToDefaultAudioDevice();
                var vozEs = _tts.GetInstalledVoices()
                    .FirstOrDefault(v => v.Enabled &&
                                         v.VoiceInfo.Culture.TwoLetterISOLanguageName.Equals("es", StringComparison.OrdinalIgnoreCase));
                if (vozEs != null)
                {
                    _tts.SelectVoice(vozEs.VoiceInfo.Name);
                }
            }
            catch
            {
            }
        }

        public void ActualizarTitulosConocidos(IEnumerable<string> titulos)
        {
            if (_rec == null) return;

            string[] limpios = titulos
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t.Trim().ToLowerInvariant())
                .Distinct()
                .OrderBy(t => t, StringComparer.Ordinal)
                .ToArray();

            string firma = string.Join("\n", limpios);
            if (firma == _firmaTitulos) return;
            _firmaTitulos = firma;

            try
            {
                if (_gTitulos != null)
                {
                    _rec.UnloadGrammar(_gTitulos);
                    _gTitulos = null;
                }

                if (limpios.Length == 0) return;

                _gTitulos = new Grammar(new GrammarBuilder(new Choices(limpios)))
                {
                    Name = "TitulosJuegos",
                    Enabled = ModoDictadoActivo
                };
                _rec.LoadGrammar(_gTitulos);
            }
            catch
            {
            }
        }

        public void IniciarEscucha(bool notificar = true)
        {
            if (_rec == null)
            {
                MicrofonoActivo = false;
                EstadoMicrofono = "Micrófono inactivo";
                if (notificar)
                {
                    string mensaje = string.IsNullOrWhiteSpace(_errorInicializacion)
                        ? "No hay ningún dispositivo o motor de micrófono disponible."
                        : $"Micrófono no disponible: {_errorInicializacion}";
                    Responder("microfono", mensaje, false);
                }
                return;
            }

            try
            {
                _rec.RecognizeAsync(RecognizeMode.Multiple);
                MicrofonoActivo = true;
                EstadoMicrofono = ModoDictadoActivo ? "Micrófono activo (dictando búsqueda)" : "Micrófono activo (escuchando)";
                if (notificar)
                {
                    Responder("microfono", "Asistente de voz activo. Escuchando comandos.", null);
                }
            }
            catch (Exception ex)
            {
                MicrofonoActivo = false;
                EstadoMicrofono = "Error de micrófono";
                if (notificar)
                {
                    Responder("microfono", $"Error al iniciar la escucha: {ex.Message}", false);
                }
            }
        }

        public void DetenerEscucha(bool notificar = true)
        {
            try
            {
                _rec?.RecognizeAsyncCancel();
            }
            catch
            {
            }

            if (_rec != null)
            {
                MicrofonoActivo = false;
                ModoDictadoActivo = false;
                EstadoMicrofono = "Micrófono pausado";
                if (notificar)
                {
                    Responder("microfono", "Escucha detenida.", null);
                }
            }
        }

        public bool ActivarModoDictadoBusqueda()
        {
            if (_rec == null || _gComandos == null)
            {
                Responder("dictar busqueda", "El dictado por voz no está disponible.", false);
                return false;
            }

            if (_gDictado == null && _gTitulos == null)
            {
                Responder("dictar busqueda", "No hay dictado libre ni títulos cargados.", false);
                return false;
            }

            try
            {
                _gComandos.Enabled = false;
                if (_gDictado != null) _gDictado.Enabled = true;
                if (_gTitulos != null) _gTitulos.Enabled = true;
                ModoDictadoActivo = true;
                if (MicrofonoActivo)
                {
                    EstadoMicrofono = "Micrófono activo (dictando búsqueda)";
                }

                Responder("dictar busqueda", "Te escucho, di el nombre del juego que quieres buscar.", null);
                return true;
            }
            catch (Exception ex)
            {
                DesactivarModoDictadoBusqueda();
                Responder("dictar busqueda", $"Error al activar el dictado: {ex.Message}", false);
                return false;
            }
        }

        public void DesactivarModoDictadoBusqueda()
        {
            try
            {
                if (_gDictado != null) _gDictado.Enabled = false;
                if (_gTitulos != null) _gTitulos.Enabled = false;
                if (_gComandos != null) _gComandos.Enabled = true;
            }
            catch
            {
            }

            ModoDictadoActivo = false;
            if (MicrofonoActivo)
            {
                EstadoMicrofono = "Micrófono activo (escuchando)";
            }
        }

        public void InformarResultadoComando(string comando, bool exito, string motivo)
            => Responder(comando, motivo, exito);

        public void Responder(string comando, string mensaje, bool? exito = null)
        {
            if (string.IsNullOrWhiteSpace(mensaje))
            {
                return;
            }

            EmitirRespuestaVisual(comando, mensaje, exito);
            Hablar(mensaje);
        }

        public async Task ResponderYEsperarAsync(string comando, string mensaje, bool? exito = null, int timeoutMs = 2500)
        {
            if (string.IsNullOrWhiteSpace(mensaje))
            {
                return;
            }

            EmitirRespuestaVisual(comando, mensaje, exito);

            if (_disposed)
            {
                return;
            }

            try
            {
                var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                var prompt = new Prompt(mensaje);

                void OnSpeakCompleted(object? sender, SpeakCompletedEventArgs e)
                {
                    if (ReferenceEquals(e.Prompt, prompt))
                    {
                        tcs.TrySetResult(true);
                    }
                }

                _tts.SpeakCompleted += OnSpeakCompleted;
                try
                {
                    _tts.SpeakAsyncCancelAll();
                    _tts.SpeakAsync(prompt);
                    await Task.WhenAny(tcs.Task, Task.Delay(timeoutMs));
                }
                finally
                {
                    _tts.SpeakCompleted -= OnSpeakCompleted;
                }
            }
            catch
            {
            }
        }

        public void Hablar(string mensaje)
        {
            if (_disposed || string.IsNullOrWhiteSpace(mensaje))
            {
                return;
            }

            try
            {
                _tts.SpeakAsyncCancelAll();
                _tts.SpeakAsync(mensaje);
            }
            catch
            {
            }
        }

        public void DetenerHabla()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                _tts.SpeakAsyncCancelAll();
            }
            catch
            {
            }
        }

        private void EmitirRespuestaVisual(string comando, string mensaje, bool? exito)
        {
            string textoBarra = string.IsNullOrWhiteSpace(comando)
                ? $"🔊 {mensaje}"
                : $"🔊 [\"{comando}\"] {mensaje}";

            Notificar(textoBarra, exito);
            RespuestaGenerada?.Invoke(new RespuestaVozEventArgs(comando, mensaje, exito));
        }

        private void OnRecognized(object? sender, SpeechRecognizedEventArgs e)
        {
            if (e.Result == null)
            {
                Responder("voz", "No se ha detectado ningún resultado de voz.", false);
                return;
            }

            string texto = e.Result.Text.Trim();
            int pct = (int)Math.Round(e.Result.Confidence * 100);
            bool esDictado = (_gDictado != null && e.Result.Grammar == _gDictado) ||
                             (_gTitulos != null && e.Result.Grammar == _gTitulos);

            if (ModoDictadoActivo && esDictado)
            {
                DesactivarModoDictadoBusqueda();
                float umbral = (_gTitulos != null && e.Result.Grammar == _gTitulos) ? 0.55f : 0.30f;
                if (e.Result.Confidence < umbral || string.IsNullOrWhiteSpace(texto))
                {
                    Responder("dictar busqueda", $"No te he entendido bien ({pct}% de confianza). Inténtalo de nuevo.", false);
                    return;
                }

                DetenerHabla();
                TextoDictadoReconocido?.Invoke(texto);
                return;
            }

            string comando = texto.ToLowerInvariant();
            if (e.Result.Confidence < 0.65f)
            {
                Responder(comando, $"No te he entendido bien ({pct}% de confianza en {comando}). Inténtalo de nuevo.", false);
                return;
            }

            DetenerHabla();
            Notificar($"Reconocido \"{comando}\" ({pct}%).", null);
            ComandoReconocido?.Invoke(comando);
        }

        private void OnRejected(object? sender, SpeechRecognitionRejectedEventArgs e)
        {
            if (ModoDictadoActivo)
            {
                DesactivarModoDictadoBusqueda();
                Responder("dictar busqueda", "No se ha reconocido la búsqueda. Modo comandos restaurado.", false);
                return;
            }

            string textoParcial = e.Result?.Text?.Trim() ?? string.Empty;
            string mensaje = string.IsNullOrWhiteSpace(textoParcial)
                ? "Comando no reconocido. Inténtalo de nuevo."
                : $"No he entendido \"{textoParcial}\". Inténtalo de nuevo.";

            Responder("no reconocido", mensaje, false);
        }

        private void Notificar(string mensaje, bool? exito)
            => EstadoActualizado?.Invoke(new EstadoVozEventArgs(MicrofonoActivo, EstadoMicrofono, mensaje, exito));

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            try
            {
                _rec?.RecognizeAsyncCancel();
                _rec?.Dispose();
            }
            catch
            {
            }

            MicrofonoActivo = false;
            ModoDictadoActivo = false;
            EstadoMicrofono = "Micrófono liberado";
            _tts.Dispose();
        }
    }
}