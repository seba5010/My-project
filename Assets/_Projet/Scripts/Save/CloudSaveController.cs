using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using VillaDelChef.Core;

using VillaDelChef.Network.Transport;

namespace VillaDelChef.Save
{
    /// <summary>
    /// Sincroniza la partida local con el servidor propio sin frenar el juego:
    /// sube al cerrar el día y al salir, baja al entrar en otro equipo y nunca
    /// reemplaza una partida sin que el jugador elija, guardando copia de la descartada.
    /// </summary>
    public sealed class CloudSaveController : MonoBehaviour
    {
        public static CloudSaveController ExistingInstance { get; private set; }

        /// <summary>Ruta del guardado local; reemplazable en pruebas EditMode.</summary>
        public static Func<string> RutaGuardadoLocalProvider = () =>
            Path.Combine(Application.persistentDataPath, SaveManager.SAVE_FILE_NAME);

        /// <summary>Evita que el arranque automático corra en pruebas EditMode.</summary>
        public static bool DesactivadoParaPruebas;

        public bool SincronizacionPausada { get; private set; }
        public CloudSaveConflict ConflictoActual { get; private set; }
        public event Action<CloudSaveConflict> ConflictoDetectado;

        private CloudSaveClient cliente;
        private SaveManager vinculado;
        private void Vincular()
        {
            var actual = SaveManager.ExistingInstance;
            if (actual == vinculado) return;
            if (vinculado != null) vinculado.OnSaveGame -= AlGuardarLocal;
            vinculado = actual;
            if (vinculado != null) vinculado.OnSaveGame += AlGuardarLocal;
        }
        private int revisionBase;
        private bool revisionConocida;
        private string ultimaHuellaSubida = "";
        private bool pendiente;
        private bool enCurso;
        private float temporizador;
        private float proximoIntento;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Arrancar()
        {
            if (!Application.isPlaying || Application.isEditor || Application.isBatchMode || DesactivadoParaPruebas ||
                Array.Exists(System.Environment.GetCommandLineArgs(), arg => string.Equals(arg, "-qaDir", StringComparison.OrdinalIgnoreCase))) return;
            if (!BackendConfig.HayServidor || ExistingInstance != null) return;

            var go = new GameObject("CloudSaveController");
            go.AddComponent<CloudSaveClient>();
            go.AddComponent<CloudSaveController>();
            DontDestroyOnLoad(go);
        }

        private void OnEnable()
        {
            ExistingInstance = this;
            cliente = GetComponent<CloudSaveClient>();
            if (cliente == null) cliente = gameObject.AddComponent<CloudSaveClient>();

            CloudSaveClient.Aviso += CloudSaveConflictUI.MostrarAviso;
            Vincular();
            Application.quitting += AlSalir;
            GameEvents.OnNewDay += AlDiaNuevo;
            if (Application.isPlaying) Invoke(nameof(VerificarAlEntrarInicial), 1.25f);
        }

        private void VerificarAlEntrarInicial() => _ = VerificarAlEntrar();

        private void OnDisable()
        {
            CancelInvoke();
            CloudSaveClient.Aviso -= CloudSaveConflictUI.MostrarAviso;
            if (vinculado != null) vinculado.OnSaveGame -= AlGuardarLocal;
            vinculado = null;
            Application.quitting -= AlSalir;
            GameEvents.OnNewDay -= AlDiaNuevo;
            if (ExistingInstance == this) ExistingInstance = null;
        }

        private void OnApplicationQuit() => AlSalir();
        private void OnApplicationPause(bool pausado) { if (pausado) AlSalir(); }
        private void OnApplicationFocus(bool tieneFoco) { if (!tieneFoco) AlSalir(); }

        private void Update()
        {
            Vincular();
            if (!pendiente || enCurso || SincronizacionPausada) return;
            if (Time.realtimeSinceStartup < proximoIntento) return;
            temporizador -= Time.unscaledDeltaTime;
            if (temporizador <= 0f) _ = EnviarPendienteAsync();
        }

        private void AlDiaNuevo(int _) => SolicitarEnvio(0f);

        private void AlGuardarLocal(SaveData save)
        {
            if (save == null || !save.hasStartedGame) return;
            SolicitarEnvio(2.5f);
        }

        private void AlSalir()
        {
            SolicitarEnvio(0f);
            _ = EnviarPendienteAsync();
        }

        private void SolicitarEnvio(float esperaSegundos)
        {
            if (!Application.isPlaying || SincronizacionPausada || !BackendConfig.HayServidor) return;
            pendiente = true;
            temporizador = esperaSegundos;
        }

        private static string LeerLocal()
        {
            string ruta = RutaGuardadoLocalProvider();
            if (string.IsNullOrEmpty(ruta) || !File.Exists(ruta)) return "";
            try { return File.ReadAllText(ruta); }
            catch (IOException) { return ""; }
            catch (UnauthorizedAccessException) { return ""; }
        }

        private async Task VerificarAlEntrar()
        {
            pendiente = true;
            await EnviarPendienteAsync();
        }

        private async Task EnviarPendienteAsync()
        {
            if (enCurso || SincronizacionPausada || !BackendConfig.HayServidor) return;
            if (!EsperaServidor.PuedeIntentar) { Reintentar(); return; }
            enCurso = true;
            pendiente = false;
            try
            {
                if (!await cliente.AsegurarPaseAsync(false)) { Reintentar(); return; }
                if (!revisionConocida)
                {
                    // Consultar la revisión antes de leer los bytes. Una escritura concurrente
                    // invalida la lectura y nunca debe permitir subir sobre la versión nueva.
                    var meta = CloudSaveClient.ParseMeta(await cliente.ObtenerMetaAsync());
                    if (meta == null) { Reintentar(); return; }
                    revisionBase = meta.revision;
                    if (revisionBase > 0)
                    {
                        var remoto = await cliente.ObtenerPartidaAsync();
                        var actual = CloudSaveClient.ParseMeta(await cliente.ObtenerMetaAsync());
                        if (!remoto.Ok || actual == null || actual.revision != revisionBase ||
                            !CloudSaveLogic.TienePartida(remoto.Data)) { Reintentar(); return; }
                        string local = LeerLocal();
                        ultimaHuellaSubida = CloudSaveLogic.Huella(remoto.Data);
                        if (!CloudSaveLogic.TienePartida(local) || CloudSaveLogic.SonDistintas(local, remoto.Data))
                        {
                            MostrarConflicto(local, remoto.Data, meta);
                            return;
                        }
                    }
                    revisionConocida = true;
                }
                string json = LeerLocal();
                if (!CloudSaveLogic.TienePartida(json)) return;
                string huella = CloudSaveLogic.Huella(json);
                if (huella == ultimaHuellaSubida) return;
                var res = await cliente.SubirPartidaAsync(json, revisionBase);
                var subida = CloudSaveClient.ParseMeta(res);
                if (!res.Ok || subida == null || subida.revision <= revisionBase)
                {
                    revisionConocida = false;
                    if (res.StatusCode == 409) SolicitarEnvio(0f);
                    else Reintentar();
                    return;
                }
                revisionBase = subida.revision;
                ultimaHuellaSubida = huella;
            }
            catch (Exception) { Reintentar(); }
            finally { enCurso = false; }
        }

        private void Reintentar()
        {
            if (!pendiente && proximoIntento <= 0)
                CloudSaveClient.Notificar("Sin conexión a la nube. Tu partida sigue en el equipo.");
            pendiente = true;
            proximoIntento = Time.realtimeSinceStartup + 60f;
        }

        private void MostrarConflicto(string local, string nube, CloudSaveMetaDto meta)
        {
            SincronizacionPausada = true;
            pendiente = false;
            ConflictoActual = new CloudSaveConflict
            {
                Local = CloudSaveLogic.CrearSnapshot(local, null),
                Nube = CloudSaveLogic.CrearSnapshot(nube, meta),
                RevisionBase = meta != null ? meta.revision : 0
            };
            try
            {
                Action<CloudSaveConflict> handler = ConflictoDetectado;
                if (handler != null) handler(ConflictoActual);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[CloudSaveController] ConflictoDetectado falló: " + ex.Message);
            }
            CloudSaveConflictUI.Mostrar(ConflictoActual);
        }

        public void ResolverConflicto(bool usarNube)
        {
            var conflicto = ConflictoActual;
            if (conflicto == null || enCurso) return;
            string ruta = RutaGuardadoLocalProvider();
            try
            {
                string local = File.Exists(ruta) ? File.ReadAllText(ruta) : "";
                if (CloudSaveLogic.Huella(local) != CloudSaveLogic.Huella(conflicto.Local.Json))
                {
                    MostrarConflicto(local, conflicto.Nube.Json, conflicto.Nube.Meta);
                    return;
                }
                if (usarNube)
                {
                    if (conflicto.Nube.Meta.save_version > SaveManager.CURRENT_SAVE_VERSION ||
                        !CloudSaveLogic.TienePartida(conflicto.Nube.Json))
                    {
                        CloudSaveClient.Notificar("Actualiza el juego para abrir esta partida.");
                        return;
                    }
                    string temporal = ruta + "." + Guid.NewGuid().ToString("N") + ".nueva";
                    File.WriteAllText(temporal, conflicto.Nube.Json);
                    if (File.Exists(ruta))
                        File.Replace(temporal, ruta, CloudSaveLogic.RutaCopiaDescartada(ruta, DateTimeOffset.Now, "local"));
                    else File.Move(temporal, ruta);
                    SaveManager.ExistingInstance?.LoadOrCreateData();
                }
                else
                {
                    if (!CloudSaveLogic.TienePartida(local)) { PosponerConflicto(); return; }
                    string copia = CloudSaveLogic.RutaCopiaDescartada(ruta, DateTimeOffset.Now, "nube");
                    using (var archivo = new StreamWriter(new FileStream(copia, FileMode.CreateNew, FileAccess.Write)))
                        archivo.Write(conflicto.Nube.Json);
                }
            }
            catch (Exception)
            {
                CloudSaveClient.Notificar("No se pudo completar el respaldo. La sincronización sigue en pausa.");
                return;
            }
            revisionBase = conflicto.RevisionBase;
            revisionConocida = true;
            ConflictoActual = null;
            SincronizacionPausada = false;
            CloudSaveConflictUI.Ocultar();
            if (!usarNube) SolicitarEnvio(0f);
        }

        public void PosponerConflicto()
        {
            ConflictoActual = null;
            SincronizacionPausada = true;
            pendiente = false;
            CloudSaveConflictUI.Ocultar();
        }

        public async Task EntrarConGoogleAsync()
        {
            if (enCurso) return;
            enCurso = true;
            try
            {
                if (!await cliente.EntrarConGoogleAsync()) return;
                revisionConocida = false;
                ultimaHuellaSubida = "";
                ConflictoActual = null;
                SincronizacionPausada = false;
                CloudSaveConflictUI.Ocultar();
                SolicitarEnvio(0);
            }
            finally { enCurso = false; }
        }

        public async Task EntrarConCorreoAsync(string email, string password, bool crear)
        {
            if (enCurso) return;
            enCurso = true;
            try
            {
                if (!await cliente.EntrarConCorreoAsync(email, password, crear)) return;
                revisionConocida = false;
                ultimaHuellaSubida = "";
                ConflictoActual = null;
                SincronizacionPausada = false;
                CloudSaveConflictUI.Ocultar();
                SolicitarEnvio(0);
            }
            finally { enCurso = false; }
        }
    }
}
