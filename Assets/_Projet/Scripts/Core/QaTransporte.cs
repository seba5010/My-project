#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Casino;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Pool;
using VillaDelChef.Save;
using VillaDelChef.UI;
using VillaDelChef.UI.Casino;
using VillaDelChef.UI.Pool;
using VillaDelChef.URBAN;
using VillaDelChef.URBAN.Interiores;

namespace VillaDelChef.Core
{
    public static class QaTransporte
    {
        private const float TiempoMaximoTotal = 420f;

        public static IEnumerator Ejecutar(string dir, GameObject player)
        {
            if (string.IsNullOrEmpty(dir)) dir = QaLaunchOptions.Arg("-qaDir");
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            int fotoIdx = 0;
            int pasosOk = 0;
            float inicioTotal = Time.realtimeSinceStartup;

            void Foto(string nombre)
            {
                if (string.IsNullOrEmpty(dir)) return;
                QaCaptura.Guardar(Path.Combine(dir, $"transp_{fotoIdx++:00}_{nombre}.png"));
            }

            void Registrar(string paso, bool ok, string motivo = "")
            {
                if (ok)
                {
                    pasosOk++;
                    Debug.Log($"[QA transporte] {paso} ok");
                }
                else
                {
                    Debug.Log($"[QA transporte] {paso} FALLA {motivo}");
                }
            }

            if (EconomyManager.Instance != null && EconomyManager.Instance.Coins < 100000)
                EconomyManager.Instance.AddCoins(100000 - EconomyManager.Instance.Coins, CoinSource.Otro);

            // La ciudad sigue bloqueada para el público: el recorrido de QA la abre solo en memoria,
            // si no, EnterShop rechaza la entrada a los locales.
            var accesoQa = ScriptableObject.CreateInstance<CityAccessConfig>();
            accesoQa.mode = CityAccessMode.Abierta;
            accesoQa.hideFlags = HideFlags.HideAndDontSave;
            CityAccessConfig.SetOverrideForTests(accesoQa);

            TraficoCiudad.EnsureInstalled();
            ParaderosCiudad.EnsureInstalled();
            GuiaCiudad.AsegurarInicializado();

            bool okPaso = false;
            string motivoPaso = "";

            // a. trafico
            if (Time.realtimeSinceStartup - inicioTotal < TiempoMaximoTotal)
            {
                yield return PasoTrafico(player, Foto, (ok, m) => { okPaso = ok; motivoPaso = m; });
                Registrar("trafico", okPaso, motivoPaso);
            }
            else Registrar("trafico", false, "tiempo total agotado");

            yield return QaNuevos.PasoBicicletaScooter(dir);

            // b. taxi_telefono
            if (Time.realtimeSinceStartup - inicioTotal < TiempoMaximoTotal)
            {
                yield return PasoTaxiTelefono(player, Foto, (ok, m) => { okPaso = ok; motivoPaso = m; });
                Registrar("taxi_telefono", okPaso, motivoPaso);
            }
            else Registrar("taxi_telefono", false, "tiempo total agotado");

            // c. taxi_plaza
            if (Time.realtimeSinceStartup - inicioTotal < TiempoMaximoTotal)
            {
                yield return PasoTaxiPlaza(player, Foto, (ok, m) => { okPaso = ok; motivoPaso = m; });
                Registrar("taxi_plaza", okPaso, motivoPaso);
            }
            else Registrar("taxi_plaza", false, "tiempo total agotado");

            // d. colectivo
            if (Time.realtimeSinceStartup - inicioTotal < TiempoMaximoTotal)
            {
                yield return PasoColectivo(player, Foto, (ok, m) => { okPaso = ok; motivoPaso = m; });
                Registrar("colectivo", okPaso, motivoPaso);
            }
            else Registrar("colectivo", false, "tiempo total agotado");

            // e. terminal_dia
            if (Time.realtimeSinceStartup - inicioTotal < TiempoMaximoTotal)
            {
                yield return PasoTerminalDia(player, Foto, (ok, m) => { okPaso = ok; motivoPaso = m; });
                Registrar("terminal_dia", okPaso, motivoPaso);
            }
            else Registrar("terminal_dia", false, "tiempo total agotado");

            // f. terminal_noche
            if (Time.realtimeSinceStartup - inicioTotal < TiempoMaximoTotal)
            {
                yield return PasoTerminalNoche(player, Foto, (ok, m) => { okPaso = ok; motivoPaso = m; });
                Registrar("terminal_noche", okPaso, motivoPaso);
            }
            else Registrar("terminal_noche", false, "tiempo total agotado");

            // g. locales
            if (Time.realtimeSinceStartup - inicioTotal < TiempoMaximoTotal)
            {
                yield return PasoLocales(player, Foto, (ok, m) => { okPaso = ok; motivoPaso = m; });
                Registrar("locales", okPaso, motivoPaso);
            }
            else Registrar("locales", false, "tiempo total agotado");

            // h. pisos
            if (Time.realtimeSinceStartup - inicioTotal < TiempoMaximoTotal)
            {
                yield return PasoPisos(player, Foto, (ok, m) => { okPaso = ok; motivoPaso = m; });
                Registrar("pisos", okPaso, motivoPaso);
            }
            else Registrar("pisos", false, "tiempo total agotado");

            // i. noche
            if (Time.realtimeSinceStartup - inicioTotal < TiempoMaximoTotal)
            {
                yield return PasoNoche(player, Foto, (ok, m) => { okPaso = ok; motivoPaso = m; });
                Registrar("noche", okPaso, motivoPaso);
            }
            else Registrar("noche", false, "tiempo total agotado");

            // j. casino
            if (Time.realtimeSinceStartup - inicioTotal < TiempoMaximoTotal)
            {
                yield return PasoCasino(player, Foto, (ok, m) => { okPaso = ok; motivoPaso = m; });
                Registrar("casino", okPaso, motivoPaso);
            }
            else Registrar("casino", false, "tiempo total agotado");

            // k. pool
            if (Time.realtimeSinceStartup - inicioTotal < TiempoMaximoTotal)
            {
                yield return PasoPool(player, Foto, (ok, m) => { okPaso = ok; motivoPaso = m; });
                Registrar("pool", okPaso, motivoPaso);
            }
            else Registrar("pool", false, "tiempo total agotado");

            // l. hotel_viento
            if (Time.realtimeSinceStartup - inicioTotal < TiempoMaximoTotal)
            {
                yield return PasoHotelViento(player, Foto, (ok, m) => { okPaso = ok; motivoPaso = m; });
                Registrar("hotel_viento", okPaso, motivoPaso);
            }
            else Registrar("hotel_viento", false, "tiempo total agotado");

            Debug.Log($"[QA transporte] RESUMEN {pasosOk} de 12");
        }

        private static IEnumerator PasoTrafico(GameObject player, Action<string> foto, Action<bool, string> fin)
        {
            FijarHora(12, 0);
            yield return MoverYEsperarSeccion(player, new Vector2(86f, 1.5f));

            var detenidosDesde = new Dictionary<VehiculoCiudad, float>();
            bool algunoDetenidoMas12s = false;
            bool huboSuperpuestos = false;
            bool alcanzoMinimo = false;
            bool foto5 = false, foto10 = false;

            float inicio = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - inicio < 20f)
            {
                float elapsed = Time.realtimeSinceStartup - inicio;
                var activos = VehiculoCiudad.Activos;
                if (activos.Count >= 2) alcanzoMinimo = true;

                for (int i = 0; i < activos.Count; i++)
                {
                    var v = activos[i];
                    if (v == null || v.EstacionadoEnParadero) continue;
                    if (v.EstaDetenido)
                    {
                        if (!detenidosDesde.ContainsKey(v)) detenidosDesde[v] = Time.realtimeSinceStartup;
                        else if (Time.realtimeSinceStartup - detenidosDesde[v] > 12f) algunoDetenidoMas12s = true;
                    }
                    else
                    {
                        detenidosDesde.Remove(v);
                    }

                    for (int j = i + 1; j < activos.Count; j++)
                    {
                        var otro = activos[j];
                        if (otro == null || otro.EstacionadoEnParadero) continue;
                        if (((Vector2)v.transform.position - (Vector2)otro.transform.position).sqrMagnitude < 2.2f * 2.2f)
                            huboSuperpuestos = true;
                    }
                }

                if (!foto5 && elapsed >= 5f) { foto5 = true; foto("trafico_05s"); }
                if (!foto10 && elapsed >= 10f) { foto10 = true; foto("trafico_10s"); }
                yield return null;
            }

            foto("trafico_20s");
            yield return null;

            int totalActivos = VehiculoCiudad.Activos.Count;
            Debug.Log($"[QA transporte] trafico detalle: activos={totalActivos}, detenidoMas12s={algunoDetenidoMas12s}, superpuestos={huboSuperpuestos}");
            if (!alcanzoMinimo) fin(false, $"menos de 2 vehiculos en 20s ({totalActivos})");
            else if (huboSuperpuestos) fin(false, "vehiculos superpuestos en trafico");
            else if (algunoDetenidoMas12s) fin(false, "vehiculo detenido mas de 12s seguidos");
            else fin(true, "");
        }

        private static IEnumerator PasoTaxiTelefono(GameObject player, Action<string> foto, Action<bool, string> fin)
        {
            player = ResolverJugador(player);
            if (player == null) { fin(false, "jugador nulo"); yield break; }

            var phone = PhoneUIController.EnsureInstalled();
            if (phone == null) { fin(false, "sin PhoneUIController"); yield break; }

            phone.OpenToView(PhoneUIController.View.Mapa);
            yield return new WaitForSecondsRealtime(0.6f);
            foto("taxi_mapa");
            yield return null;

            phone.ShowTaxi();
            yield return new WaitForSecondsRealtime(0.2f);
            foto("taxi_llamada");
            yield return null;

            GameObject listaGo = null;
            float limLista = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < limLista && listaGo == null)
            {
                listaGo = GameObject.Find("TaxiDestinosList");
                yield return null;
            }
            if (listaGo == null)
            {
                phone.ForceClosePhone();
                fin(false, "no aparecio lista de destinos de taxi");
                yield break;
            }
            yield return new WaitForSecondsRealtime(0.2f);
            foto("taxi_lista");
            yield return null;

            var dest = GuiaCiudad.BuscarDestino("VIC-021");
            if (dest == null)
            {
                phone.ForceClosePhone();
                fin(false, "VIC-021 no encontrado en GuiaCiudad");
                yield break;
            }

            Button btnDestino = BuscarBotonPorTexto(listaGo.transform, dest.Nombre);
            if (btnDestino == null)
            {
                phone.ForceClosePhone();
                fin(false, "boton VIC-021 no encontrado en jerarquia");
                yield break;
            }
            Transform raizPantalla = listaGo.transform.parent != null ? listaGo.transform.parent : phone.transform;
            btnDestino.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.35f);

            Button btnPedir = BuscarBotonEnRaizPorTexto(raizPantalla, "PEDIR TAXI");
            if (btnPedir == null)
            {
                phone.ForceClosePhone();
                fin(false, "boton PEDIR TAXI no encontrado");
                yield break;
            }

            int monedasAntes = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            btnPedir.onClick.Invoke();

            GameObject promptGo = null;
            Button promptBtn = null;
            float limTaxi = Time.realtimeSinceStartup + 45f;
            bool taxiLlego = false;
            while (Time.realtimeSinceStartup < limTaxi)
            {
                if (promptGo == null) promptGo = GameObject.Find("TransportePromptPanel");
                if (promptGo != null && promptGo.activeInHierarchy)
                {
                    var txt = promptGo.GetComponentInChildren<Text>(true);
                    if (txt != null && txt.text.IndexOf("taxi", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        promptBtn = promptGo.GetComponent<Button>();
                        taxiLlego = true;
                        break;
                    }
                }
                yield return null;
            }

            if (!taxiLlego || promptBtn == null)
            {
                fin(false, "taxi no llego en 45s");
                yield break;
            }

            foto("taxi_llego");
            yield return null;
            promptBtn.onClick.Invoke();

            float limViaje = Time.realtimeSinceStartup + 15f;
            while (ViajeCiudad.ViajeEnCurso && Time.realtimeSinceStartup < limViaje)
                yield return null;

            yield return EsperarCargaSeccion(10f);
            yield return new WaitForSecondsRealtime(0.4f);
            foto("taxi_bajada");
            yield return null;

            player = ResolverJugador(player);
            int cobrado = EconomyManager.Instance != null ? monedasAntes - EconomyManager.Instance.Coins : 0;
            float dist = player != null ? Vector2.Distance(player.transform.position, dest.PuertaMundo) : 999f;
            if (cobrado != 3000) fin(false, $"cobro {cobrado} != 3000");
            else if (dist >= 8f) fin(false, $"distancia {dist:0.0} >= 8");
            else fin(true, "");
        }

        private static IEnumerator PasoTaxiPlaza(GameObject player, Action<string> foto, Action<bool, string> fin)
        {
            yield return MoverYEsperarSeccion(player, ParaderosCiudad.PuntoTaxisPosicion);
            foto("taxi_plaza");
            yield return null;

            int monedasAntes = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            var interactuables = UnityEngine.Object.FindObjectsByType<ParaderoVehiculoInteractable>(FindObjectsInactive.Exclude);
            ParaderoVehiculoInteractable taxiPlaza = null;
            float mejorDist = float.MaxValue;
            for (int i = 0; i < interactuables.Length; i++)
            {
                var it = interactuables[i];
                if (it == null || it.InteractionPrompt.IndexOf("taxi", StringComparison.OrdinalIgnoreCase) < 0) continue;
                float d = Vector2.Distance(it.transform.position, ParaderosCiudad.PuntoTaxisPosicion);
                if (d < mejorDist) { mejorDist = d; taxiPlaza = it; }
            }

            if (taxiPlaza == null) { fin(false, "no se encontro taxi estacionado en plaza"); yield break; }
            taxiPlaza.Interact();
            yield return new WaitForSecondsRealtime(0.4f);

            var panel = GameObject.Find("TaxiParaderoPanel");
            if (panel == null || !panel.activeInHierarchy)
            {
                fin(false, "no abrio menu de taxi de plaza");
                yield break;
            }
            foto("taxi_plaza_menu");
            yield return null;

            var closeBtn = panel.transform.Find("CloseBtn")?.GetComponent<Button>();
            if (closeBtn != null) closeBtn.onClick.Invoke();
            else ParaderosCiudad.Instance?.CerrarMenuTaxiDirecto();
            yield return new WaitForSecondsRealtime(0.25f);

            int monedasDespues = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            if (monedasDespues != monedasAntes) fin(false, $"se cobro {monedasAntes - monedasDespues}");
            else fin(true, "");
        }

        private static IEnumerator PasoColectivo(GameObject player, Action<string> foto, Action<bool, string> fin)
        {
            yield return MoverYEsperarSeccion(player, ParaderosCiudad.PuntoColectivosPosicion);
            foto("colectivo_paradero");
            yield return null;

            int monedasAntes = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            var interactuables = UnityEngine.Object.FindObjectsByType<ParaderoVehiculoInteractable>(FindObjectsInactive.Exclude);
            ParaderoVehiculoInteractable colL1 = null;
            for (int i = 0; i < interactuables.Length; i++)
            {
                var it = interactuables[i];
                if (it != null && it.InteractionPrompt.IndexOf("Línea 1", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    colL1 = it;
                    break;
                }
            }

            if (colL1 == null) { fin(false, "no se encontro colectivo linea 1"); yield break; }
            colL1.Interact();
            yield return new WaitForSecondsRealtime(0.4f);

            var panel = GameObject.Find("ColectivoMenuPanel");
            if (panel == null || !panel.activeInHierarchy)
            {
                fin(false, "no abrio menu de colectivo");
                yield break;
            }
            foto("colectivo_menu");
            yield return null;

            var list = panel.transform.Find("DestinosList");
            Button btnTerminal = BuscarBotonPorTexto(list, "Terminal");
            if (btnTerminal == null)
            {
                fin(false, "sin boton de parada Terminal en menu colectivo");
                yield break;
            }
            btnTerminal.onClick.Invoke();

            float limViaje = Time.realtimeSinceStartup + 15f;
            while (ViajeCiudad.ViajeEnCurso && Time.realtimeSinceStartup < limViaje)
                yield return null;

            yield return EsperarCargaSeccion(10f);
            yield return new WaitForSecondsRealtime(0.4f);
            foto("colectivo_llegada");
            yield return null;

            player = ResolverJugador(player);
            int cobrado = EconomyManager.Instance != null ? monedasAntes - EconomyManager.Instance.Coins : 0;
            Vector2 paradaEsperada = TraficoCiudad.Linea1Paraderos[1].PosicionFallback;
            float dist = player != null ? Vector2.Distance(player.transform.position, paradaEsperada) : 999f;
            if (cobrado != 1000) fin(false, $"cobro {cobrado} != 1000");
            else if (dist > 12f) fin(false, $"distancia a parada {dist:0.0} > 12");
            else fin(true, "");
        }

        private static IEnumerator PasoTerminalDia(GameObject player, Action<string> foto, Action<bool, string> fin)
        {
            FijarHora(14, 0);
            int monedasAntes = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;

            yield return MoverYEsperarSeccion(player, new Vector2(86f, -29.5f));
            foto("terminal_entrada");
            yield return null;

            yield return MoverYEsperarSeccion(player, new Vector2(71f, -28f));
            foto("terminal_patio");
            yield return null;

            var interactuables = UnityEngine.Object.FindObjectsByType<TerminalInteractable>(FindObjectsInactive.Exclude);
            var rolesVistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < interactuables.Length; i++)
            {
                var t = interactuables[i];
                if (t == null || !t.CanInteract) continue;
                t.Interact();
                yield return new WaitForSecondsRealtime(0.25f);

                string rol = string.IsNullOrEmpty(t.Rol) ? "desconocido" : t.Rol;
                if (rolesVistos.Add(rol))
                {
                    foto($"terminal_rol_{rol}");
                    yield return null;
                }

                float limGlobo = Time.realtimeSinceStartup + 1f;
                while (InteriorLocalInteraccion.GloboAbierto && Time.realtimeSinceStartup < limGlobo)
                    yield return null;
                if (InteriorLocalInteraccion.GloboAbierto)
                    InteriorLocalInteraccion.OcultarGlobo();
                yield return new WaitForSecondsRealtime(0.15f);
            }

            int monedasDespues = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            if (rolesVistos.Count == 0) fin(false, "sin TerminalInteractable activos");
            else if (monedasDespues != monedasAntes) fin(false, $"se cobro {monedasAntes - monedasDespues}");
            else fin(true, "");
        }

        private static IEnumerator PasoTerminalNoche(GameObject player, Action<string> foto, Action<bool, string> fin)
        {
            yield return MoverYEsperarSeccion(player, new Vector2(71f, -28f));
            FijarHora(19, 0);
            yield return new WaitForSecondsRealtime(0.6f);
            foto("terminal_19h");
            yield return null;

            yield return MoverYEsperarSeccion(player, new Vector2(71f, -28f));
            FijarHora(21, 55);
            if (WorldClockManager.Instance != null)
                WorldClockManager.Instance.isClockPaused = false;

            float lim = Time.realtimeSinceStartup + 25f;
            while (Time.realtimeSinceStartup < lim && WorldClockManager.Instance != null)
            {
                int mins = WorldClockManager.Instance.CurrentMinutesOfDay;
                if (mins >= 22 * 60 + 5) break;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.4f);
            foto("terminal_22h05");
            yield return null;

            player = ResolverJugador(player);
            Rect patio = new Rect(57.5f, -38f, 27f, 20f);
            bool quedoAfuera = player != null && !patio.Contains((Vector2)player.transform.position);

            bool portonCerradoActivo = false;
            var terminalRoot = GameObject.Find("Terminal_Patio_Vicuna");
            if (terminalRoot != null)
            {
                foreach (Transform hijo in terminalRoot.transform)
                {
                    if (hijo.name.IndexOf("porton_cerrado", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        portonCerradoActivo = hijo.gameObject.activeInHierarchy;
                        break;
                    }
                }
            }

            if (!quedoAfuera) fin(false, "jugador sigue dentro del patio a las 22:05");
            else if (!portonCerradoActivo) fin(false, "porton cerrado no activo a las 22:05");
            else fin(true, "");
        }

        private static IEnumerator PasoLocales(GameObject player, Action<string> foto, Action<bool, string> fin)
        {
            FijarHora(14, 0);
            string[] ids = { "VIC-037", "VIC-038", "VIC-039", "VIC-045" };
            var errores = new List<string>();

            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                bool entro = false;
                Vector3 posPuerta = Vector3.zero;
                string motivoEntrada = "";
                yield return EntrarALocalConDiagnostico(player, id, (ok, pos, m) =>
                {
                    entro = ok;
                    posPuerta = pos;
                    motivoEntrada = m;
                });

                if (!entro)
                {
                    errores.Add(motivoEntrada);
                    continue;
                }

                yield return new WaitForSecondsRealtime(0.5f);
                foto($"local_{id}_dentro");
                yield return null;

                bool salio = false;
                string motivoSalida = "";
                yield return SalirACalleYVerificar(posPuerta, id, (ok, m) => { salio = ok; motivoSalida = m; });
                if (!salio)
                {
                    errores.Add(motivoSalida);
                    continue;
                }

                foto($"local_{id}_fuera");
                yield return null;
            }

            if (errores.Count > 0) fin(false, string.Join("; ", errores));
            else fin(true, "");
        }

        private static IEnumerator PasoPisos(GameObject player, Action<string> foto, Action<bool, string> fin)
        {
            FijarHora(14, 0);
            var errores = new List<string>();

            var edificios = new (string id, (string pasoId, string esperado)[] pasos)[]
            {
                ("VIC-025", new[]
                {
                    ("escala|paso1", "hotel_siesta_p2"),
                    ("pieza4", "hotel_siesta_pieza4"),
                    ("puerta", "hotel_siesta_p2"),
                    ("pieza5", "hotel_siesta_pieza5"),
                    ("puerta", "hotel_siesta_p2"),
                    ("pieza6", "hotel_siesta_pieza6"),
                    ("puerta", "hotel_siesta_p2"),
                    ("escala", "hotel_siesta")
                }),
                ("VIC-040", new[]
                {
                    ("escala", "liceo_p2"),
                    ("sala5",  "liceo_sala"),
                    ("puerta", "liceo_p2"),
                    ("sala2",  "liceo_sala"),
                    ("puerta", "liceo_p2"),
                    ("escala", "liceo_despertar"),
                    ("cancha", "liceo_cancha"),
                    ("patio2", "liceo_talleres"),
                    ("cancha", "liceo_cancha"),
                    ("cancha", "liceo_despertar")
                })
            };

            for (int e = 0; e < edificios.Length; e++)
            {
                string id = edificios[e].id;
                var pasos = edificios[e].pasos;

                bool entro = false;
                Vector3 posPuerta = Vector3.zero;
                string motivoEntrada = "";
                yield return EntrarALocalConDiagnostico(player, id, (ok, pos, m) =>
                {
                    entro = ok;
                    posPuerta = pos;
                    motivoEntrada = m;
                });

                if (!entro)
                {
                    errores.Add(motivoEntrada);
                    continue;
                }

                yield return new WaitForSecondsRealtime(0.5f);

                string idAnterior = null;
                string pasoAnterior = null;

                for (int s = 0; s < pasos.Length; s++)
                {
                    string pasoIdRaw = pasos[s].pasoId;
                    string esperado = pasos[s].esperado;

                    var ctrlAntes = UnityEngine.Object.FindAnyObjectByType<ShopInteriorController>(FindObjectsInactive.Exclude);
                    string idAntes = ctrlAntes != null ? ctrlAntes.InteriorActualId : string.Empty;

                    string pasoId = pasoIdRaw;
                    GameObject pasoGo = null;
                    if (pasoIdRaw.IndexOf('|') >= 0)
                    {
                        string[] candidatos = pasoIdRaw.Split('|');
                        for (int c = 0; c < candidatos.Length; c++)
                        {
                            pasoGo = BuscarPaso(candidatos[c]);
                            if (pasoGo != null) { pasoId = candidatos[c]; break; }
                        }
                    }
                    else
                    {
                        pasoGo = BuscarPaso(pasoId);
                    }
                    InteriorLocalInteraccion interaccion = pasoGo != null ? pasoGo.GetComponent<InteriorLocalInteraccion>() : null;
                    if (interaccion == null)
                    {
                        errores.Add($"{id} paso {s + 1} ({pasoId}): no encontrado en '{idAntes}'");
                        continue;
                    }

                    player = ResolverJugador(null);
                    if (player != null)
                    {
                        player.transform.position = new Vector3(pasoGo.transform.position.x, pasoGo.transform.position.y, player.transform.position.z);
                        var rb = player.GetComponent<Rigidbody2D>();
                        if (rb != null) rb.linearVelocity = Vector2.zero;
                    }
                    yield return null;

                    interaccion.Interact();

                    float limTrans = Time.realtimeSinceStartup + 5f;
                    while (ShopInteriorController.TransicionPasoEnCurso && Time.realtimeSinceStartup < limTrans)
                        yield return null;

                    yield return new WaitForSecondsRealtime(0.5f);
                    foto($"piso_{id}_{s + 1}_{esperado}");
                    yield return null;

                    var ctrlDespues = UnityEngine.Object.FindAnyObjectByType<ShopInteriorController>(FindObjectsInactive.Exclude);
                    string actualId = ctrlDespues != null ? ctrlDespues.InteriorActualId : string.Empty;
                    if (!string.Equals(actualId, esperado, StringComparison.OrdinalIgnoreCase))
                    {
                        errores.Add($"{id} paso {s + 1} ({pasoId}): esperaba '{esperado}' pero mostro '{actualId}'");
                    }
                    else if (TryCalcularLlegadaEsperadaMundo(idAntes, pasoId, idAnterior, pasoAnterior, esperado, out Vector3 llegadaMundo))
                    {
                        player = ResolverJugador(null);
                        float distLlegada = player != null ? Vector2.Distance(player.transform.position, llegadaMundo) : 999f;
                        if (distLlegada >= 1f)
                            errores.Add($"{id} paso {s + 1} ({pasoId} -> {esperado}): distancia a llegada {distLlegada:0.00} >= 1");
                    }

                    idAnterior = idAntes;
                    pasoAnterior = pasoId;
                }

                bool salio = false;
                string motivoSalida = "";
                yield return SalirACalleYVerificar(posPuerta, id, (ok, m) => { salio = ok; motivoSalida = m; });
                if (!salio)
                    errores.Add(motivoSalida);
            }

            if (errores.Count > 0) fin(false, string.Join("; ", errores));
            else fin(true, "");
        }

        private static IEnumerator EntrarALocalConDiagnostico(GameObject player, string id, Action<bool, Vector3, string> resultado)
        {
            var dest = GuiaCiudad.BuscarDestino(id);
            if (dest == null)
            {
                resultado(false, Vector3.zero, $"{id} no encontrado en GuiaCiudad");
                yield break;
            }

            yield return MoverYEsperarSeccion(player, dest.PuertaMundo);
            ShopDoorTrigger puerta = BuscarPuertaMasCercana(dest.PuertaMundo, 14f);
            if (puerta == null)
            {
                resultado(false, Vector3.zero, $"puerta de {id} no encontrada");
                yield break;
            }
            if (!string.IsNullOrEmpty(dest.InteriorId) && puerta.shopID != dest.InteriorId)
            {
                resultado(false, Vector3.zero, $"la guia de {id} lleva a '{puerta.shopID}' y no a '{dest.InteriorId}'");
                yield break;
            }

            Vector3 posPuerta = puerta.transform.position;
            string shopIdPuerta = puerta.shopID;
            bool transicionAntes = ShopTransitionManager.IsTransitioning;
            bool accesoPermitido = CityAccessConfig.IsCityAccessAllowed(out string motivoAcceso);

            puerta.Interact();

            bool objetoDesactivado = false;
            float limEntrada = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != ShopTransitionManager.ShopInteriorSceneName &&
                   Time.realtimeSinceStartup < limEntrada)
            {
                if (puerta == null || !puerta.gameObject.activeInHierarchy)
                    objetoDesactivado = true;
                yield return null;
            }

            if (SceneManager.GetActiveScene().name == ShopTransitionManager.ShopInteriorSceneName)
            {
                // la carga puede durar mas que la espera fija: seguir solo cuando el interior ya esta armado
                float limArmado = Time.realtimeSinceStartup + 8f;
                while (GameObject.Find("InteriorLocal") == null && Time.realtimeSinceStartup < limArmado)
                    yield return null;
                resultado(true, posPuerta, "");
                yield break;
            }

            string motivo;
            if (transicionAntes || ShopTransitionManager.IsTransitioning)
                motivo = $"no entro a {id}: transicion en curso (puerta shopID={shopIdPuerta})";
            else if (!accesoPermitido)
                motivo = $"no entro a {id}: acceso a la ciudad bloqueado ({motivoAcceso})";
            else if (objetoDesactivado)
                motivo = $"no entro a {id}: corrutina cortada porque el objeto se desactivo (puerta shopID={shopIdPuerta})";
            else if (!InteriorLocalCatalogo.TieneDatosYFondo(shopIdPuerta))
                motivo = $"no entro a {id}: puerta equivocada o sin datos/fondo (shopID={shopIdPuerta})";
            else
                motivo = $"no entro a {id}: motivo desconocido (puerta shopID={shopIdPuerta})";

            resultado(false, posPuerta, motivo);
        }

        private static IEnumerator SalirACalleYVerificar(Vector3 posPuerta, string id, Action<bool, string> resultado)
        {
            var salida = UnityEngine.Object.FindAnyObjectByType<InteriorLocalSalidaTrigger>(FindObjectsInactive.Exclude);
            GameObject player = ResolverJugador(null);
            if (salida != null && player != null)
            {
                CiudadSeccionLoader.MoverCuerpo(player.transform, salida.transform.position + Vector3.up * 2f);
                yield return new WaitForSecondsRealtime(0.1f);
                CiudadSeccionLoader.MoverCuerpo(player.transform, salida.transform.position);
                float limSalidaTrigger = Time.realtimeSinceStartup + 2f;
                while (SceneManager.GetActiveScene().name == ShopTransitionManager.ShopInteriorSceneName &&
                       Time.realtimeSinceStartup < limSalidaTrigger)
                {
                    yield return null;
                }
            }
            if (SceneManager.GetActiveScene().name == ShopTransitionManager.ShopInteriorSceneName)
            {
                Debug.Log($"[QA transporte] {id}: la salida caminando no funciono, salgo por codigo");
                ShopTransitionManager.ExitShop();
            }

            float limCiudad = Time.realtimeSinceStartup + 10f;
            while (!CiudadSecciones.EsEscenaCiudad(SceneManager.GetActiveScene().name) &&
                   Time.realtimeSinceStartup < limCiudad)
            {
                yield return null;
            }
            if (!CiudadSecciones.EsEscenaCiudad(SceneManager.GetActiveScene().name))
            {
                resultado(false, $"no salio a ciudad desde {id}");
                yield break;
            }

            yield return EsperarCargaSeccion(12f);
            yield return new WaitForSecondsRealtime(0.5f);

            player = ResolverJugador(null);
            float dist = player != null ? Vector2.Distance(player.transform.position, posPuerta) : 999f;
            if (dist >= 6f)
            {
                resultado(false, $"al salir de {id} quedo a {dist:0.0} de la puerta");
                yield break;
            }

            resultado(true, "");
        }

        private static bool TryCalcularLlegadaEsperadaMundo(
            string idOrigen,
            string idPaso,
            string idAnterior,
            string pasoAnterior,
            string idDestino,
            out Vector3 llegadaMundo)
        {
            llegadaMundo = Vector3.zero;
            InteriorLocalDatos datosDest = InteriorLocalCatalogo.Cargar(idDestino);
            if (datosDest == null) return false;

            InteriorLocalDatos datosOrig = !string.IsNullOrEmpty(idOrigen) ? InteriorLocalCatalogo.Cargar(idOrigen) : null;
            InteriorPasoDatos pasoOrig = datosOrig?.pasos?.Find(p => p != null && string.Equals(p.id, idPaso, StringComparison.OrdinalIgnoreCase));

            float lx = datosDest.entradaX;
            float ly = datosDest.entradaY;

            if (pasoOrig != null && string.Equals(pasoOrig.destino, RecorridoInterior.DestinoVolver, StringComparison.OrdinalIgnoreCase))
            {
                var pasoPrevio = !string.IsNullOrEmpty(pasoAnterior)
                    ? datosDest.pasos?.Find(p => p != null && string.Equals(p.id, pasoAnterior, StringComparison.OrdinalIgnoreCase))
                    : null;
                if (pasoPrevio != null)
                {
                    lx = pasoPrevio.llegadaX;
                    ly = pasoPrevio.llegadaY;
                }
            }
            else if (pasoOrig != null && !string.IsNullOrWhiteSpace(pasoOrig.destinoPaso))
            {
                var pasoDest = datosDest.pasos?.Find(p => p != null && string.Equals(p.id, pasoOrig.destinoPaso, StringComparison.OrdinalIgnoreCase));
                if (pasoDest != null)
                {
                    lx = pasoDest.llegadaX;
                    ly = pasoDest.llegadaY;
                }
            }
            else
            {
                var pasoVuelta = datosDest.pasos?.Find(p => p != null && string.Equals(p.destino, idOrigen, StringComparison.OrdinalIgnoreCase));
                if (pasoVuelta != null)
                {
                    lx = pasoVuelta.llegadaX;
                    ly = pasoVuelta.llegadaY;
                }
            }

            llegadaMundo = InteriorLocalConstructor.OrigenMundo(datosDest) + new Vector3(
                lx / InteriorLocalCatalogo.PxPorCasilla,
                ly / InteriorLocalCatalogo.PxPorCasilla,
                0f);
            return true;
        }

        private static IEnumerator PasoNoche(GameObject player, Action<string> foto, Action<bool, string> fin)
        {
            FijarHora(22, 30);

            yield return MoverYEsperarSeccion(player, new Vector2(56f, 27f));
            yield return new WaitForSecondsRealtime(0.4f);
            foto("noche_plaza");
            bool plazaNegra = false;
            yield return ComprobarMitadNegroPuro(r => plazaNegra = r);
            if (plazaNegra) { fin(false, "plaza de noche tiene mas de la mitad en negro puro"); yield break; }

            yield return MoverYEsperarSeccion(player, new Vector2(56f, 55f));
            yield return new WaitForSecondsRealtime(0.4f);
            foto("noche_mistral");
            bool mistralNegra = false;
            yield return ComprobarMitadNegroPuro(r => mistralNegra = r);
            if (mistralNegra) { fin(false, "Gabriela Mistral de noche tiene mas de la mitad en negro puro"); yield break; }

            fin(true, "");
        }

        private static IEnumerator ComprobarMitadNegroPuro(Action<bool> resultado)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex == null)
            {
                resultado(false);
                yield break;
            }

            Color32[] pixels = tex.GetPixels32();
            int w = tex.width;
            int maxY = Mathf.RoundToInt(tex.height * 0.88f); // Excluir barra superior del HUD
            int total = w * maxY;
            int negros = 0;
            for (int y = 0; y < maxY; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    Color32 p = pixels[row + x];
                    if (p.r == 0 && p.g == 0 && p.b == 0)
                        negros++;
                }
            }

            UnityEngine.Object.Destroy(tex);
            resultado(total > 0 && negros * 2 > total);
        }

        private static IEnumerator PasoCasino(GameObject player, Action<string> foto, Action<bool, string> fin)
        {
            FijarHora(14, 0);
            var dest = GuiaCiudad.BuscarDestino("EXT-CASINO");
            Vector2 posCasino = dest != null ? dest.PuertaMundo : new Vector2(97f, -14f);
            yield return MoverYEsperarSeccion(player, posCasino);

            ShopDoorTrigger puerta = BuscarPuertaMasCercana(posCasino, 16f);
            if (puerta == null)
            {
                fin(false, "puerta de EXT-CASINO no encontrada");
                yield break;
            }

            Vector3 posPuerta = puerta.transform.position;
            puerta.Interact();

            float limEntrada = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != ShopTransitionManager.ShopInteriorSceneName &&
                   Time.realtimeSinceStartup < limEntrada)
            {
                yield return null;
            }

            if (SceneManager.GetActiveScene().name != ShopTransitionManager.ShopInteriorSceneName)
            {
                fin(false, "no entro a EXT-CASINO");
                yield break;
            }

            yield return new WaitForSecondsRealtime(0.4f);

            int coinsAntes = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            int netoAntes = CasinoLimites.Actual.NetoHoy;
            int gastadoAntes = CasinoLimites.Actual.GastadoHoy;

            // 1. Tragamonedas: 3 giros de 500
            InteriorLocalInteraccion.EjecutarAccion("tragamonedas", "casino_peso_perdido");
            yield return new WaitForSecondsRealtime(0.25f);
            if (TragamonedasUI.Activa == null)
            {
                fin(false, "no abrio TragamonedasUI");
                yield break;
            }

            for (int g = 0; g < 3; g++)
            {
                TragamonedasUI.Activa.AlTocarGirar();
                if (g == 0)
                {
                    yield return new WaitForSecondsRealtime(0.8f);
                    foto("casino_1_giro");
                }

                float limGiro = Time.realtimeSinceStartup + 6f;
                while (TragamonedasUI.Activa != null && TragamonedasUI.Activa.EstaGirando && Time.realtimeSinceStartup < limGiro)
                    yield return null;

                if (TragamonedasUI.Activa != null && TragamonedasUI.Activa.EstaEnBono)
                {
                    var olla0 = GameObject.Find("Olla_0")?.GetComponent<Button>();
                    if (olla0 != null) olla0.onClick.Invoke();
                    float limBono = Time.realtimeSinceStartup + 4f;
                    while (TragamonedasUI.Activa != null && TragamonedasUI.Activa.EstaEnBono && Time.realtimeSinceStartup < limBono)
                        yield return null;
                }

                yield return new WaitForSecondsRealtime(0.4f);
                if (g == 0) foto("casino_2_resultado");
            }

            if (TragamonedasUI.Activa != null)
            {
                TragamonedasUI.Activa.AbrirPremios();
                yield return new WaitForSecondsRealtime(0.25f);
                foto("casino_3_premios");
                TragamonedasUI.Activa.Cerrar();
            }
            yield return new WaitForSecondsRealtime(0.25f);

            // 2. Junta y Gana en practica: 3 jugadas con BuscarJugada
            InteriorLocalInteraccion.EjecutarAccion("junta_gana", "casino_peso_perdido");
            yield return new WaitForSecondsRealtime(0.25f);
            if (JuntaYGanaUI.Activa == null)
            {
                fin(false, "no abrio JuntaYGanaUI");
                yield break;
            }

            JuntaYGanaUI.Activa.IniciarPractica();
            yield return new WaitForSecondsRealtime(0.2f);
            for (int j = 0; j < 3; j++)
            {
                JuntaYGanaUI.Activa.JugarUnaPorQa();
                float limJugada = Time.realtimeSinceStartup + 5f;
                while (JuntaYGanaUI.Activa != null && JuntaYGanaUI.Activa.EstaOcupado && Time.realtimeSinceStartup < limJugada)
                    yield return null;
                yield return new WaitForSecondsRealtime(0.2f);
            }
            foto("casino_4_junta");
            if (JuntaYGanaUI.Activa != null) JuntaYGanaUI.Activa.Cerrar();
            yield return new WaitForSecondsRealtime(0.25f);

            // 3. Súper Pichanga en modo gratis: apuesta a 3 equipos, lanza, foto en juego y foto con anillo corriendo
            InteriorLocalInteraccion.EjecutarAccion("pichanga", "casino_peso_perdido");
            yield return new WaitForSecondsRealtime(0.25f);
            if (SuperPichangaUI.Activa == null)
            {
                fin(false, "no abrio SuperPichangaUI");
                yield break;
            }

            SuperPichangaUI.Activa.ActivarModoGratis(true);
            SuperPichangaUI.Activa.ApostarEquipo(0);
            SuperPichangaUI.Activa.ApostarEquipo(2);
            SuperPichangaUI.Activa.ApostarEquipo(5);
            SuperPichangaUI.Activa.LanzarConCargaParaQa(0.85f);
            yield return new WaitForSecondsRealtime(0.55f);
            foto("casino_5_pichanga");

            float limAnillo = Time.realtimeSinceStartup + 28f;
            while (SuperPichangaUI.Activa != null && !SuperPichangaUI.Activa.EstaCorriendoAnillo && Time.realtimeSinceStartup < limAnillo)
            {
                if (SuperPichangaUI.Activa.Fisica != null && SuperPichangaUI.Activa.Fisica.EnSalida && !SuperPichangaUI.Activa.Fisica.Terminada)
                    SuperPichangaUI.Activa.LanzarConCargaParaQa(0.85f);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.35f);
            foto("casino_6_anillo");
            if (SuperPichangaUI.Activa != null) SuperPichangaUI.Activa.Cerrar();
            yield return new WaitForSecondsRealtime(0.25f);

            int coinsDespues = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            // un bono puede ocupar los giros siguientes: se compara contra lo que anoto el casino
            int esperado = coinsAntes + CasinoLimites.Actual.NetoHoy - netoAntes;
            bool aposto = CasinoLimites.Actual.GastadoHoy > gastadoAntes;

            yield return SalirACalleYVerificar(posPuerta, "EXT-CASINO", (okSal, mSal) =>
            {
                if (!okSal) fin(false, mSal);
                else if (!aposto) fin(false, "ningun giro cobro la apuesta");
                else if (coinsDespues != esperado) fin(false, $"plata final {coinsDespues} != esperada {esperado}");
                else fin(true, "");
            });
        }

        private static IEnumerator PasoPool(GameObject player, Action<string> foto, Action<bool, string> fin)
        {
            FijarHora(14, 0);
            var dest = GuiaCiudad.BuscarDestino("EXT-POOL");
            Vector2 posPool = dest != null ? dest.PuertaMundo : new Vector2(10.5f, 99f);
            yield return MoverYEsperarSeccion(player, posPool);

            ShopDoorTrigger puerta = BuscarPuertaMasCercana(posPool, 16f);
            if (puerta == null)
            {
                fin(false, "puerta de EXT-POOL no encontrada");
                yield break;
            }

            Vector3 posPuerta = puerta.transform.position;
            puerta.Interact();

            float limEntrada = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != ShopTransitionManager.ShopInteriorSceneName &&
                   Time.realtimeSinceStartup < limEntrada)
            {
                yield return null;
            }

            if (SceneManager.GetActiveScene().name != ShopTransitionManager.ShopInteriorSceneName)
            {
                fin(false, "no entro a EXT-POOL");
                yield break;
            }

            yield return new WaitForSecondsRealtime(0.4f);
            foto("pool_1_sala");

            int coinsAntes = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            string tempDir = Path.Combine(QaLaunchOptions.Arg("-qaDir"), "pool_qa");
            Directory.CreateDirectory(tempDir);
            PoolRegistro.UsarParaPruebas(new PoolRegistro(Path.Combine(tempDir, "pool.json")));

            string errorPaso = "";
            try
            {
                InteriorLocalInteraccion.EjecutarAccion("pool", "pool_taco");
                yield return new WaitForSecondsRealtime(0.25f);
                if (PoolUI.Activa == null)
                {
                    errorPaso = "no abrio PoolUI";
                }
                else
                {
                    foto("pool_2_pago");
                    yield return null;

                    if (PoolUI.Activa.TienePanelPagoAbierto && !PoolUI.Activa.PagarIngresoParaQa())
                    {
                        errorPaso = "fallo pago de ingreso en PoolUI";
                    }
                    else
                    {
                        PoolUI.Activa.ElegirApuestaBotParaQa(2000);
                        yield return null;
                        foto("pool_apuesta");

                        PoolUI.Activa.IniciarPractica();
                        yield return new WaitForSecondsRealtime(0.2f);
                        PoolUI.Activa.LanzarSaqueParaQa(0.85f);
                        yield return new WaitForSecondsRealtime(0.45f);
                        foto("pool_3_mesa");

                        float limTiro = Time.realtimeSinceStartup + 15f;
                        while (PoolUI.Activa != null && PoolUI.Activa.SimulandoTiro && Time.realtimeSinceStartup < limTiro)
                            yield return null;

                        yield return new WaitForSecondsRealtime(0.25f);
                        foto("pool_4_final");
                    }

                    if (PoolUI.Activa != null)
                        PoolUI.Activa.Cerrar();
                }
            }
            finally
            {
                PoolRegistro.UsarParaPruebas(null);
                if (EconomyManager.Instance != null)
                    EconomyManager.Instance.RestoreCoinsSnapshot(coinsAntes);
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch (Exception) { }
            }

            if (!string.IsNullOrEmpty(errorPaso))
            {
                yield return SalirACalleYVerificar(posPuerta, "EXT-POOL", (_, __) => { });
                fin(false, errorPaso);
                yield break;
            }

            yield return SalirACalleYVerificar(posPuerta, "EXT-POOL", fin);
        }

        private static IEnumerator PasoHotelViento(GameObject player, Action<string> foto, Action<bool, string> fin)
        {
            FijarHora(14, 0);
            bool entro = false;
            Vector3 posPuerta = Vector3.zero;
            string motivoEntrada = "";
            yield return EntrarALocalConDiagnostico(player, "VIC-024", (ok, pos, m) =>
            {
                entro = ok;
                posPuerta = pos;
                motivoEntrada = m;
            });

            if (!entro)
            {
                fin(false, motivoEntrada);
                yield break;
            }

            yield return new WaitForSecondsRealtime(0.4f);
            var pasos = new (string pasoId, string esperado, string nombreFoto)[]
            {
                ("ascensor", "hotel_viento_p2", "hotel_viento_p2"),
                ("pieza201", "hotel_viento_pieza201", "hotel_viento_201"),
                ("puerta", "hotel_viento_p2", null),
                ("pieza202", "hotel_viento_pieza202", "hotel_viento_202"),
                ("puerta", "hotel_viento_p2", null),
                ("ascensor", "hotel_viento", null)
            };

            var errores = new List<string>();
            for (int i = 0; i < pasos.Length; i++)
            {
                string pasoId = pasos[i].pasoId;
                string esperado = pasos[i].esperado;
                string nombreFoto = pasos[i].nombreFoto;

                GameObject pasoGo = BuscarPaso(pasoId);
                InteriorLocalInteraccion inter = pasoGo != null ? pasoGo.GetComponent<InteriorLocalInteraccion>() : null;
                if (inter == null)
                {
                    errores.Add($"VIC-024 paso '{pasoId}' no encontrado");
                    break;
                }

                player = ResolverJugador(null);
                if (player != null)
                {
                    player.transform.position = new Vector3(pasoGo.transform.position.x, pasoGo.transform.position.y, player.transform.position.z);
                    var rb = player.GetComponent<Rigidbody2D>();
                    if (rb != null) rb.linearVelocity = Vector2.zero;
                }
                yield return null;

                inter.Interact();

                float limTrans = Time.realtimeSinceStartup + 5f;
                while (ShopInteriorController.TransicionPasoEnCurso && Time.realtimeSinceStartup < limTrans)
                    yield return null;

                yield return new WaitForSecondsRealtime(0.4f);
                if (!string.IsNullOrEmpty(nombreFoto))
                    foto(nombreFoto);

                var ctrl = UnityEngine.Object.FindAnyObjectByType<ShopInteriorController>(FindObjectsInactive.Exclude);
                string actualId = ctrl != null ? ctrl.InteriorActualId : string.Empty;
                if (!string.Equals(actualId, esperado, StringComparison.OrdinalIgnoreCase))
                    errores.Add($"VIC-024 paso '{pasoId}': esperaba '{esperado}' pero mostró '{actualId}'");
            }

            yield return SalirACalleYVerificar(posPuerta, "VIC-024", (okSal, mSal) =>
            {
                if (!okSal) errores.Add(mSal);
            });

            if (errores.Count > 0) fin(false, string.Join("; ", errores));
            else fin(true, "");
        }

        // InteriorLocal / Interior_{id} / Pasos / Paso_{id}
        private static GameObject BuscarPaso(string pasoId)
        {
            GameObject raiz = GameObject.Find("InteriorLocal");
            if (raiz == null) return null;
            foreach (InteriorLocalInteraccion paso in raiz.GetComponentsInChildren<InteriorLocalInteraccion>())
                if (paso.name == "Paso_" + pasoId) return paso.gameObject;
            return null;
        }

        private static IEnumerator MoverYEsperarSeccion(GameObject player, Vector2 destino)
        {
            if (CiudadSeccionLoader.Instance != null)
                yield return CiudadSeccionLoader.Instance.AsegurarSeccionCargadaEn(destino);
            yield return EsperarCargaSeccion(15f);

            player = ResolverJugador(player);
            if (player != null)
            {
                CiudadSeccionLoader.MoverCuerpo(player.transform, destino);
            }
            yield return new WaitForSecondsRealtime(0.35f);

            player = ResolverJugador(player);
            if (player != null)
            {
                float dist = Vector2.Distance(player.transform.position, destino);
                if (dist >= 2f)
                    Debug.Log($"[QA transporte] MoverYEsperarSeccion: jugador quedo a {dist:0.0} >= 2 de {destino}");
            }
        }

        private static IEnumerator EsperarCargaSeccion(float maxSegundos)
        {
            float lim = Time.realtimeSinceStartup + maxSegundos;
            while (CiudadSeccionLoader.Instance != null &&
                   CiudadSeccionLoader.Instance.IsOperationInProgress &&
                   Time.realtimeSinceStartup < lim)
            {
                yield return null;
            }
        }

        private static GameObject ResolverJugador(GameObject actual)
        {
            return actual != null ? actual : GameObject.FindGameObjectWithTag("Player");
        }

        private static void FijarHora(int hora, int minuto)
        {
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null)
            {
                save.worldClockInitialized = true;
                save.gameTimeMinutes = Mathf.Clamp(hora * 60 + minuto, 0, 1439);
            }
            if (WorldClockManager.Instance != null)
                WorldClockManager.Instance.ReloadFromSave();
        }

        private static Button BuscarBotonPorTexto(Transform raiz, string textoParcial)
        {
            if (raiz == null || string.IsNullOrEmpty(textoParcial)) return null;
            var botones = raiz.GetComponentsInChildren<Button>(false);
            for (int i = 0; i < botones.Length; i++)
            {
                var txt = botones[i].GetComponentInChildren<Text>(true);
                if (txt != null && txt.text.IndexOf(textoParcial, StringComparison.OrdinalIgnoreCase) >= 0)
                    return botones[i];
            }
            return null;
        }

        private static Button BuscarBotonEnRaizPorTexto(Transform raiz, string textoExacto)
        {
            if (raiz == null) return null;
            var botones = raiz.GetComponentsInChildren<Button>(false);
            for (int i = 0; i < botones.Length; i++)
            {
                var txt = botones[i].GetComponentInChildren<Text>(true);
                if (txt != null && string.Equals(txt.text.Trim(), textoExacto, StringComparison.OrdinalIgnoreCase))
                    return botones[i];
            }
            return null;
        }

        private static ShopDoorTrigger BuscarPuertaMasCercana(Vector2 pos, float maxDist)
        {
            var puertas = UnityEngine.Object.FindObjectsByType<ShopDoorTrigger>(FindObjectsInactive.Include);
            ShopDoorTrigger mejor = null;
            float mejorDist = maxDist;
            for (int i = 0; i < puertas.Length; i++)
            {
                if (puertas[i] == null) continue;
                float d = Vector2.Distance(puertas[i].transform.position, pos);
                if (d < mejorDist) { mejorDist = d; mejor = puertas[i]; }
            }
            return mejor;
        }
    }
}
#endif
