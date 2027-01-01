using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Economy;
using VillaDelChef.NPC;
using VillaDelChef.Pool;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.UI;
using VillaDelChef.UI.Casino;
using VillaDelChef.UI.Pool;
using VillaDelChef.URBAN.Interiores;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Recorrido automático de QA por los interiores JSON de Resources/Interiores.
    /// Se activa solo con -qaInteriores en builds de desarrollo (-qaDir requerido).
    /// </summary>
    public static class QaInteriores
    {
        private const float TiempoMaximoTotal = 380f;
        private const float TimeoutElemento = 12f;

        /// <summary>
        /// Resuelve la lista ordenada y sin duplicados de IDs de interiores a partir del argumento de línea de comandos.
        /// "todos" devuelve los disponibles ordenados por nombre; una lista separada por comas recorta espacios y deduplica.
        /// </summary>
        public static List<string> ResolverListaInteriores(string argumento, IEnumerable<string> disponibles)
        {
            var resultado = new List<string>();
            if (string.IsNullOrWhiteSpace(argumento)) return resultado;

            string limpio = argumento.Trim();
            if (string.Equals(limpio, "todos", StringComparison.OrdinalIgnoreCase))
            {
                if (disponibles == null) return resultado;
                var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string id in disponibles)
                {
                    if (string.IsNullOrWhiteSpace(id)) continue;
                    string t = id.Trim();
                    if (vistos.Add(t)) resultado.Add(t);
                }
                resultado.Sort(StringComparer.OrdinalIgnoreCase);
                return resultado;
            }

            string[] partes = limpio.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            var usados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < partes.Length; i++)
            {
                string id = partes[i].Trim();
                if (string.IsNullOrEmpty(id)) continue;
                if (usados.Add(id)) resultado.Add(id);
            }
            return resultado;
        }

#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        public static IEnumerator Ejecutar(string dir, string argumento, GameObject player, Action<int> onExitCode)
        {
            if (string.IsNullOrEmpty(dir)) dir = QaLaunchOptions.Arg("-qaDir");
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            float inicioTotal = Time.realtimeSinceStartup;
            int interioresOk = 0;
            int accionesOk = 0;
            var fallas = new List<string>();

            // 1. Acceso abierto en memoria, plata suficiente y nivel 5 sin tocar la partida real.
            var accesoQa = ScriptableObject.CreateInstance<CityAccessConfig>();
            accesoQa.mode = CityAccessMode.Abierta;
            accesoQa.hideFlags = HideFlags.HideAndDontSave;
            CityAccessConfig.SetOverrideForTests(accesoQa);

            if (EconomyManager.Instance != null && EconomyManager.Instance.Coins < 100000)
                EconomyManager.Instance.AddCoins(100000 - EconomyManager.Instance.Coins, CoinSource.Otro);

            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null && save.level < 5) save.level = 5;
            var prog = ProgressionManager.Instance;
            if (prog != null)
            {
                int guard = 0;
                while (prog.CurrentLevel < 5 && guard++ < 50)
                    prog.AddExperience(500);
            }

            // 2. Armar lista de interiores desde Resources/Interiores.
            TextAsset[] assets = Resources.LoadAll<TextAsset>("Interiores");
            var disponibles = new List<string>(assets != null ? assets.Length : 0);
            if (assets != null)
            {
                for (int i = 0; i < assets.Length; i++)
                {
                    if (assets[i] != null && !string.IsNullOrWhiteSpace(assets[i].name))
                        disponibles.Add(assets[i].name);
                }
            }

            List<string> ids = ResolverListaInteriores(argumento, disponibles);
            if (ids.Count == 0)
            {
                fallas.Add("lista: no hay interiores para visitar");
            }

            if (!string.IsNullOrEmpty(dir))
                PoolRegistro.UsarParaPruebas(new PoolRegistro(Path.Combine(dir, "pool_qa.json")));

            try
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    if (Time.realtimeSinceStartup - inicioTotal >= TiempoMaximoTotal)
                    {
                        fallas.Add($"{ids[i]}: tiempo total agotado ({TiempoMaximoTotal:0} s)");
                        break;
                    }

                    string id = ids[i];
                    string prefix = $"int_{i:00}_{SanitizarNombre(id)}";
                    bool interiorBien = true;
                    string motivoFalla = null;

                    yield return RunSafe(
                        ProcesarInterior(dir, prefix, id, inicioTotal,
                            () => accionesOk++,
                            m => { interiorBien = false; motivoFalla = m; },
                            fallas),
                        ex =>
                        {
                            interiorBien = false;
                            motivoFalla = $"excepcion: {ex.Message}";
                        });

                    if (interiorBien)
                    {
                        interioresOk++;
                    }
                    else if (!string.IsNullOrEmpty(motivoFalla))
                    {
                        fallas.Add($"{id}: {motivoFalla}");
                    }
                }
            }
            finally
            {
                PoolRegistro.UsarParaPruebas(null);
            }

            string resumen = $"RESUMEN {interioresOk} de {ids.Count} interiores bien, {accionesOk} acciones bien";
            Debug.Log($"[QA interiores] {resumen}");
            for (int i = 0; i < fallas.Count; i++)
                Debug.Log($"[QA interiores] FALLA {fallas[i]}");

            if (!string.IsNullOrEmpty(dir))
            {
                var lineas = new List<string>(fallas.Count + 1) { resumen };
                for (int i = 0; i < fallas.Count; i++)
                    lineas.Add($"FALLA {fallas[i]}");
                File.WriteAllLines(Path.Combine(dir, "interiores_resumen.txt"), lineas);
            }

            onExitCode?.Invoke(fallas.Count == 0 ? 0 : 1);
        }

        private static IEnumerator ProcesarInterior(
            string dir,
            string prefix,
            string id,
            float inicioTotal,
            Action onAccionOk,
            Action<string> onFallaInterior,
            List<string> fallas)
        {
            if (!InteriorLocalCatalogo.TieneDatosYFondo(id))
            {
                onFallaInterior("sin datos validos o sin sprite de fondo");
                yield break;
            }

            InteriorLocalDatos datos = InteriorLocalCatalogo.Cargar(id);
            if (datos == null)
            {
                onFallaInterior("no se pudieron cargar datos del interior");
                yield break;
            }

            bool enEscenaInterior = string.Equals(
                SceneManager.GetActiveScene().name,
                ShopTransitionManager.ShopInteriorSceneName,
                StringComparison.OrdinalIgnoreCase);

            if (!enEscenaInterior)
            {
                if (!ShopTransitionManager.EnterShop(id, datos.nombre, "", Vector3.zero))
                {
                    onFallaInterior("EnterShop devolvio false");
                    yield break;
                }

                float limEscena = Time.realtimeSinceStartup + TimeoutElemento;
                while (!string.Equals(SceneManager.GetActiveScene().name, ShopTransitionManager.ShopInteriorSceneName, StringComparison.OrdinalIgnoreCase) &&
                       Time.realtimeSinceStartup < limEscena)
                {
                    yield return null;
                }

                if (!string.Equals(SceneManager.GetActiveScene().name, ShopTransitionManager.ShopInteriorSceneName, StringComparison.OrdinalIgnoreCase))
                {
                    onFallaInterior($"no cargo {ShopTransitionManager.ShopInteriorSceneName} en {TimeoutElemento:0} s");
                    yield break;
                }
            }

            ShopInteriorController ctrl = null;
            float limCtrl = Time.realtimeSinceStartup + TimeoutElemento;
            while (ctrl == null && Time.realtimeSinceStartup < limCtrl)
            {
                ctrl = UnityEngine.Object.FindAnyObjectByType<ShopInteriorController>(FindObjectsInactive.Exclude);
                yield return null;
            }
            if (ctrl == null)
            {
                onFallaInterior("no se encontro ShopInteriorController");
                yield break;
            }

            if (enEscenaInterior)
            {
                if (!ctrl.CargarInteriorPorIdParaQa(id))
                {
                    onFallaInterior("CargarInteriorPorIdParaQa fallo");
                    yield break;
                }
            }

            // Esperar a que se vea el interior
            float limVisible = Time.realtimeSinceStartup + TimeoutElemento;
            while (!string.Equals(ctrl.InteriorActualId, id, StringComparison.OrdinalIgnoreCase) &&
                   Time.realtimeSinceStartup < limVisible)
            {
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.45f);

            // Poner jugador en la llegada y sacar foto int_NN_id.png
            Vector3 posLlegada = InteriorLocalConstructor.OrigenMundo(datos) + new Vector3(
                datos.entradaX / InteriorLocalCatalogo.PxPorCasilla,
                datos.entradaY / InteriorLocalCatalogo.PxPorCasilla,
                0f);
            MoverJugador(posLlegada);
            yield return new WaitForSecondsRealtime(0.25f);

            SacarFoto(dir, $"{prefix}.png");
            yield return null;

            // Si el mapa es mas grande que la pantalla, segunda foto en la mitad superior
            Camera cam = MainCameraCache.Get();
            if (cam != null && cam.orthographic)
            {
                float anchoMundo = datos.anchoPx / InteriorLocalCatalogo.PxPorCasilla;
                float altoMundo = datos.altoPx / InteriorLocalCatalogo.PxPorCasilla;
                float camAlto = cam.orthographicSize * 2f;
                float camAncho = camAlto * cam.aspect;
                if (altoMundo > camAlto + 0.25f || anchoMundo > camAncho + 0.25f)
                {
                    if (TryBuscarPuntoLibreArriba(datos, out Vector3 puntoArriba))
                    {
                        MoverJugador(puntoArriba);
                        yield return new WaitForSecondsRealtime(0.3f);
                        SacarFoto(dir, $"{prefix}_arriba.png");
                        yield return null;
                    }
                }
            }

            // 4. Recorrer puntos con accion distinta de decir y salir, sin repetir accion
            if (datos.puntos == null || datos.puntos.Count == 0) yield break;

            var accionesVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int p = 0; p < datos.puntos.Count; p++)
            {
                if (Time.realtimeSinceStartup - inicioTotal >= TiempoMaximoTotal)
                {
                    fallas.Add($"{id}: tiempo total agotado durante acciones");
                    yield break;
                }

                InteriorPuntoDatos pt = datos.puntos[p];
                if (pt == null || string.IsNullOrWhiteSpace(pt.accion)) continue;

                string accion = pt.accion.Trim();
                if (string.Equals(accion, "decir", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(accion, "salir", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(accion, "paso", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!accionesVistas.Add(accion)) continue;

                bool accionOk = true;
                string motivoAccion = null;
                yield return RunSafe(
                    EjecutarYProbarAccion(dir, prefix, id, accion, m => { accionOk = false; motivoAccion = m; }),
                    ex =>
                    {
                        accionOk = false;
                        motivoAccion = $"excepcion en accion {accion}: {ex.Message}";
                        CerrarVentanasConocidas();
                    });

                if (accionOk)
                {
                    onAccionOk?.Invoke();
                }
                else
                {
                    fallas.Add($"{id} ({accion}): {motivoAccion ?? "fallo desconocido"}");
                }
            }
        }

        private static IEnumerator EjecutarYProbarAccion(
            string dir,
            string prefix,
            string id,
            string accion,
            Action<string> onFalla)
        {
            string accionSana = SanitizarNombre(accion);
            InteriorLocalInteraccion.EjecutarAccion(accion, id);
            yield return new WaitForSecondsRealtime(1.5f);
            SacarFoto(dir, $"{prefix}_{accionSana}.png");
            yield return null;

            string lower = accion.ToLowerInvariant();
            switch (lower)
            {
                case "tragamonedas":
                {
                    float lim = Time.realtimeSinceStartup + TimeoutElemento;
                    while (TragamonedasUI.Activa == null && Time.realtimeSinceStartup < lim)
                        yield return null;

                    if (TragamonedasUI.Activa == null)
                    {
                        onFalla("no abrio TragamonedasUI");
                        yield break;
                    }

                    TragamonedasUI.Activa.AlTocarGirar();
                    yield return new WaitForSecondsRealtime(2.5f);
                    SacarFoto(dir, $"{prefix}_{accionSana}_giro.png");
                    yield return null;

                    if (TragamonedasUI.Activa != null)
                        TragamonedasUI.Activa.Cerrar();
                    break;
                }

                case "pichanga":
                {
                    float lim = Time.realtimeSinceStartup + TimeoutElemento;
                    while (SuperPichangaUI.Activa == null && Time.realtimeSinceStartup < lim)
                        yield return null;

                    if (SuperPichangaUI.Activa == null)
                    {
                        onFalla("no abrio SuperPichangaUI");
                        yield break;
                    }

                    SuperPichangaUI.Activa.ActivarModoGratis(true);
                    // El mínimo son dos créditos: con uno la bola no sale.
                    SuperPichangaUI.Activa.ApostarEquipo(0);
                    SuperPichangaUI.Activa.ApostarEquipo(3);
                    SuperPichangaUI.Activa.LanzarConCargaParaQa(0.85f);
                    yield return new WaitForSecondsRealtime(2.0f);
                    SacarFoto(dir, $"{prefix}_{accionSana}_2s.png");
                    yield return new WaitForSecondsRealtime(3.0f);
                    SacarFoto(dir, $"{prefix}_{accionSana}_5s.png");
                    yield return null;

                    if (SuperPichangaUI.Activa != null)
                        SuperPichangaUI.Activa.Cerrar();
                    break;
                }

                case "junta_gana":
                {
                    float lim = Time.realtimeSinceStartup + TimeoutElemento;
                    while (JuntaYGanaUI.Activa == null && Time.realtimeSinceStartup < lim)
                        yield return null;

                    if (JuntaYGanaUI.Activa == null)
                    {
                        onFalla("no abrio JuntaYGanaUI");
                        yield break;
                    }

                    JuntaYGanaUI.Activa.Cerrar();
                    break;
                }

                case "pool":
                {
                    float lim = Time.realtimeSinceStartup + TimeoutElemento;
                    while (PoolUI.Activa == null && Time.realtimeSinceStartup < lim)
                        yield return null;

                    if (PoolUI.Activa == null)
                    {
                        onFalla("no abrio PoolUI");
                        yield break;
                    }

                    if (PoolUI.Activa.TienePanelPagoAbierto && !PoolUI.Activa.PagarIngresoParaQa())
                    {
                        PoolUI.Activa.Cerrar();
                        onFalla("no pudo pagar ingreso en PoolUI");
                        yield break;
                    }

                    PoolUI.Activa.ElegirApuestaBotParaQa(0);
                    PoolUI.Activa.IniciarUnJugador();
                    yield return new WaitForSecondsRealtime(0.5f);
                    SacarFoto(dir, $"{prefix}_{accionSana}_mesa.png");
                    yield return null;

                    PoolUI.Activa.LanzarSaqueParaQa(0.85f);
                    yield return new WaitForSecondsRealtime(3.0f);
                    SacarFoto(dir, $"{prefix}_{accionSana}_3s.png");
                    yield return null;

                    if (PoolUI.Activa != null)
                        PoolUI.Activa.Cerrar();
                    break;
                }

                case "tienda_tacos":
                {
                    float lim = Time.realtimeSinceStartup + TimeoutElemento;
                    while (TiendaTacosUI.Activa == null && Time.realtimeSinceStartup < lim)
                        yield return null;

                    if (TiendaTacosUI.Activa == null)
                    {
                        onFalla("no abrio TiendaTacosUI");
                        yield break;
                    }

                    TiendaTacosUI.Activa.Cerrar();
                    break;
                }

                case "abrir_ejecutivos":
                {
                    float lim = Time.realtimeSinceStartup + TimeoutElemento;
                    while (EjecutivosBancoUI.Activa == null && Time.realtimeSinceStartup < lim)
                        yield return null;

                    if (EjecutivosBancoUI.Activa == null)
                    {
                        onFalla("no abrio EjecutivosBancoUI");
                        yield break;
                    }

                    EjecutivosBancoUI.Activa.Cerrar();
                    break;
                }

                case "abrir_banco":
                {
                    float lim = Time.realtimeSinceStartup + TimeoutElemento;
                    while ((PhoneUIController.Instance == null || !PhoneUIController.Instance.IsOpenForTests) &&
                           Time.realtimeSinceStartup < lim)
                    {
                        yield return null;
                    }

                    if (PhoneUIController.Instance == null || !PhoneUIController.Instance.IsOpenForTests)
                    {
                        onFalla("no abrio PhoneUIController en Banco");
                        yield break;
                    }

                    PhoneUIController.Instance.ForceClosePhone();
                    break;
                }

                default:
                    CerrarVentanasConocidas();
                    break;
            }

            yield return new WaitForSecondsRealtime(0.25f);
            if (UIInputFocusGuard.BlocksWorldMovementAndCamera)
            {
                CerrarVentanasConocidas();
                yield return new WaitForSecondsRealtime(0.2f);
                if (UIInputFocusGuard.BlocksWorldMovementAndCamera)
                {
                    onFalla("el jugador quedo bloqueado despues de cerrar la ventana");
                }
            }
        }

        private static void CerrarVentanasConocidas()
        {
            if (TragamonedasUI.Activa != null) TragamonedasUI.Activa.Cerrar();
            if (JuntaYGanaUI.Activa != null) JuntaYGanaUI.Activa.Cerrar();
            if (SuperPichangaUI.Activa != null) SuperPichangaUI.Activa.Cerrar();
            if (PoolUI.Activa != null) PoolUI.Activa.Cerrar();
            if (TiendaTacosUI.Activa != null) TiendaTacosUI.Activa.Cerrar();
            if (EjecutivosBancoUI.Activa != null) EjecutivosBancoUI.Activa.Cerrar();
            if (PhoneUIController.Instance != null && PhoneUIController.Instance.IsOpenForTests)
                PhoneUIController.Instance.ForceClosePhone();
        }

        private static void MoverJugador(Vector3 destino)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;
            player.transform.position = new Vector3(destino.x, destino.y, player.transform.position.z);
            if (player.TryGetComponent(out Rigidbody2D rb))
            {
                rb.linearVelocity = Vector2.zero;
                rb.position = new Vector2(destino.x, destino.y);
            }
        }

        private static bool TryBuscarPuntoLibreArriba(InteriorLocalDatos datos, out Vector3 puntoMundo)
        {
            Vector3 origen = InteriorLocalConstructor.OrigenMundo(datos);
            float anchoMundo = datos.anchoPx / InteriorLocalCatalogo.PxPorCasilla;
            float altoMundo = datos.altoPx / InteriorLocalCatalogo.PxPorCasilla;

            float[] fracY = { 0.75f, 0.70f, 0.65f, 0.80f, 0.60f };
            float[] fracX = { 0.50f, 0.35f, 0.65f, 0.25f, 0.75f, 0.20f, 0.80f };

            var filtro = new ContactFilter2D { useTriggers = false };
            var resultados = new Collider2D[1];

            for (int iy = 0; iy < fracY.Length; iy++)
            {
                for (int ix = 0; ix < fracX.Length; ix++)
                {
                    Vector2 cand = new Vector2(
                        origen.x + anchoMundo * fracX[ix],
                        origen.y + altoMundo * fracY[iy]);
                    if (Physics2D.OverlapCircle(cand, 0.35f, filtro, resultados) == 0)
                    {
                        puntoMundo = new Vector3(cand.x, cand.y, 0f);
                        return true;
                    }
                }
            }

            puntoMundo = Vector3.zero;
            return false;
        }

        private static void SacarFoto(string dir, string nombreArchivo)
        {
            if (string.IsNullOrEmpty(dir)) return;
            QaCaptura.Guardar(Path.Combine(dir, nombreArchivo));
        }

        private static string SanitizarNombre(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "sin_nombre";
            return raw.Trim().Replace(' ', '_').Replace('/', '_').Replace('\\', '_');
        }

        private static IEnumerator RunSafe(IEnumerator routine, Action<Exception> onError)
        {
            while (true)
            {
                object current = null;
                bool hasNext = false;
                try
                {
                    hasNext = routine.MoveNext();
                    if (hasNext) current = routine.Current;
                }
                catch (Exception ex)
                {
                    onError?.Invoke(ex);
                    yield break;
                }
                if (!hasNext) yield break;

                if (current is IEnumerator nested)
                    yield return RunSafe(nested, onError);
                else
                    yield return current;
            }
        }
#endif
    }
}
