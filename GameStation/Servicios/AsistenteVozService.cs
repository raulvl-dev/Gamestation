using System;
using System.Collections.Generic;
using System.Linq;
using System.Speech.Recognition;
using System.Speech.Synthesis;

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

        public bool MicrofonoActivo { get; private set; }
        public bool ModoDictadoActivo { get; private set; }
        public string EstadoMicrofono { get; private set; } = "Inicializando micrófono...";

        public event Action<string>? ComandoReconocido;
        public event Action<string>? TextoDictadoReconocido;
        public event Action<EstadoVozEventArgs>? EstadoActualizado;

        public AsistenteVozService()
        {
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
                EstadoMicrofono = "Micrófono no disponible";
                Notificar($"Error al iniciar voz: {ex.Message}", false);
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

        public void IniciarEscucha()
        {
            if (_rec == null)
            {
                MicrofonoActivo = false;
                EstadoMicrofono = "Micrófono inactivo";
                Notificar("Sin dispositivo o motor de micrófono.", false);
                return;
            }

            try
            {
                _rec.RecognizeAsync(RecognizeMode.Multiple);
                MicrofonoActivo = true;
                EstadoMicrofono = ModoDictadoActivo ? "Micrófono activo (dictando búsqueda)" : "Micrófono activo (escuchando)";
                Notificar("Escuchando comandos de voz.", null);
            }
            catch (Exception ex)
            {
                MicrofonoActivo = false;
                EstadoMicrofono = "Error de micrófono";
                Notificar($"Error al escuchar: {ex.Message}", false);
            }
        }

        public void DetenerEscucha()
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
                Notificar("Escucha detenida.", null);
            }
        }

        public bool ActivarModoDictadoBusqueda()
        {
            if (_rec == null || _gComandos == null)
            {
                Notificar("Dictado no disponible.", false);
                return false;
            }

            if (_gDictado == null && _gTitulos == null)
            {
                Notificar("Sin dictado libre ni títulos cargados.", false);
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

                Notificar("Habla ahora: di el nombre del juego que quieres buscar.", null);
                return true;
            }
            catch (Exception ex)
            {
                DesactivarModoDictadoBusqueda();
                Notificar($"Error al activar dictado: {ex.Message}", false);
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
            => Notificar($"{(exito ? "Comando OK" : "Comando NO ejecutado")} [\"{comando}\"]: {motivo}", exito);

        public void Hablar(string mensaje)
        {
            try
            {
                _tts.SpeakAsyncCancelAll();
                _tts.SpeakAsync(mensaje);
            }
            catch
            {
            }
        }

        private void OnRecognized(object? sender, SpeechRecognizedEventArgs e)
        {
            if (e.Result == null)
            {
                Notificar("Sin resultado de voz.", false);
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
                    Notificar($"No se entendió el dictado ({pct}%). Pulsa o di 'dictar busqueda' para intentarlo de nuevo.", false);
                    Hablar("No te he entendido bien, inténtalo de nuevo");
                    return;
                }

                Notificar($"Buscado por voz: \"{texto}\" ({pct}%).", true);
                TextoDictadoReconocido?.Invoke(texto);
                return;
            }

            string comando = texto.ToLowerInvariant();
            if (e.Result.Confidence < 0.65f)
            {
                Notificar($"Baja confianza en \"{comando}\" ({pct}%).", false);
                return;
            }

            Notificar($"Reconocido \"{comando}\" ({pct}%).", null);
            ComandoReconocido?.Invoke(comando);
        }

        private void OnRejected(object? sender, SpeechRecognitionRejectedEventArgs e)
        {
            if (ModoDictadoActivo)
            {
                DesactivarModoDictadoBusqueda();
                Notificar("No se entendió lo dictado; modo comandos restaurado.", false);
                Hablar("No se ha reconocido la búsqueda");
                return;
            }

            Notificar("Audio rechazado por la gramática.", false);
        }

        private void Notificar(string mensaje, bool? exito)
            => EstadoActualizado?.Invoke(new EstadoVozEventArgs(MicrofonoActivo, EstadoMicrofono, mensaje, exito));

        public void Dispose()
        {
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