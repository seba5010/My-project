#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Captura de pantallas de cada aplicación del teléfono para el video de TikTok.
    /// Se lanza desde PowerShell con:
    ///   Unity.exe -projectPath %PROJECT% -executeMethod VillaDelChef.EditorTools.PhoneAppsCaptureRunner.RunFromBatch
    /// La captura es un render manual a RenderTexture (cámara temporal que copia la
    /// Camera.main + Canvas overlay pasados a ScreenSpaceCamera): no usa ScreenCapture y
    /// no depende de que el Game view tenga foco.
    ///
    /// Seguridad del guardado del dueño: toda la sesión corre como "partida en memoria",
    /// el mismo mecanismo que usan RestaurantPlayModeBatch y ServicioE2EPlayModeRunner
    /// (SaveManager.InMemoryFirstSession lee SessionState "VDC.FirstSession.Memory").
    /// Con esa bandera activa SaveManager nunca lee ni escribe villadelchef_save.json, ni
    /// siquiera en OnApplicationQuit. Además se deja un override de ruta aislada en
    /// Library/PhoneCapture como segunda barrera. El tutorial y el nivel se cambian SOLO
    /// en esa partida en memoria, escribiendo sus campos directamente: nunca se invocan
    /// métodos que guarden (CompleteTutorial/SkipTutorial/AddExperience/SaveGame).
    ///
    /// Rule R30: este es el lanzador raíz, por eso al final sí se llama EditorApplication.Exit(0/1).
    /// </summary>
    [InitializeOnLoad]
    public static class PhoneAppsCaptureRunner
    {
        // Rutas de salida
        private const string CapturasFolder = "Reports/QA_Capturas/telefono";
        private const string InformePath = "Reports/QA_Capturas/telefono/informe.txt";
        private const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";

        // Claves de SessionState: sobreviven la recarga de dominio al entrar a PlayMode.
        private const string PendingKey = "VDC.PhoneCapture.Pending";
        private const string StartedAtKey = "VDC.PhoneCapture.StartedAtTicks";
        private const string IsolatedSaveKey = "VDC.PhoneCapture.IsolatedSavePath";
        private const string MemoryKey = "VDC.FirstSession.Memory"; // misma clave que SaveManager.InMemoryFirstSession

        // Timeout global de la captura completa.
        private const double TimeoutSeconds = 360d; // 6 minutos

        // Resolución fija de cada captura (render manual a RenderTexture vertical).
        private const int CaptureWidth = 1080;
        private const int CaptureHeight = 1920;

        // Lista de apps a capturar (en orden). NO incluir ShowMusic ni ShowMultijugador.
        private static readonly string[] AppMethods = new[]
        {
            "ShowHome",
            "ShowShop",
            "ShowCart",
            "ShowPaquetes",
            "ShowMissions",
            "ShowRecipeBook",
            "ShowRecipeBookExperiment",
            "ShowDishMenu",
            "ShowMessages",
            "ShowChat",
            "ShowProfile",
            "ShowMiDia",
            "ShowPersonal",
            "ShowAlbum",
            "ShowMapa",
            "ShowMilagros",
            "ShowAjustes"
        };

        // Nombres de archivo con número de secuencia.
        private static readonly string[] AppFilenames = new[]
        {
            "01_ShowHome",
            "02_ShowShop",
            "03_ShowCart",
            "04_ShowPaquetes",
            "05_ShowMissions",
            "06_ShowRecipeBook",
            "07_ShowRecipeBookExperiment",
            "08_ShowDishMenu",
            "09_ShowMessages",
            "10_ShowChat",
            "11_ShowProfile",
            "12_ShowMiDia",
            "13_ShowPersonal",
            "14_ShowAlbum",
            "15_ShowMapa",
            "16_ShowMilagros",
            "17_ShowAjustes"
        };

        // Complementaria: restaurante sin el panel del teléfono.
        private const string RestaurantWithoutPhone = "00_restaurante";

        // Captura extra inmediatamente después de 02_ShowShop: la tarjeta de producto
        // seleccionado (selector de cantidad, modos de entrega, compra y carrito).
        private const string ShopSelectionFilename = "02b_ShowShopSeleccion";

        // Estado de la captura (se reinicia al comenzar cada corrida).
        private static int _passed;
        private static int _failed;
        private static bool _finished;
        private static string _abortReason;
        private static readonly List<string> _resolutions = new List<string>();

        /// <summary>
        /// Tras la recarga de dominio que precede a PlayMode, este constructor se ejecuta
        /// de nuevo: si hay una captura pendiente, vuelve a engancharse a los eventos.
        /// </summary>
        static PhoneAppsCaptureRunner()
        {
            if (!SessionState.GetBool(PendingKey, false)) return;
            // Segunda barrera: si algo limpiara la bandera de memoria durante el cierre,
            // cualquier guardado automático/de salida iría al archivo aislado y jamás a
            // villadelchef_save.json. El override estático se pierde con la recarga de
            // dominio, por eso se restaura aquí desde SessionState antes de cargar la escena.
            string isolatedSave = SessionState.GetString(IsolatedSaveKey, "");
            if (!string.IsNullOrEmpty(isolatedSave)) SaveManager.SetSaveFilePathForTests(isolatedSave);
            // Si RestaurantPlayModeBatch ya se suscribió en esta recarga, retirarlo cuanto
            // antes; en EnteredPlayMode se reintenta por si el orden fue el inverso.
            DetachRestaurantPlayModeBatch();
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update -= WatchTimeout;
            EditorApplication.update += WatchTimeout;
        }

        /// <summary>
        /// Método público static lanzable con -executeMethod.
        /// No usa -quit: la corrida termina en Finish() con EditorApplication.Exit.
        /// </summary>
        [MenuItem("Tools/Villa del Chef/QA/Captura Telefonos TikTok")]
        public static void RunFromBatch()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[PhoneAppsCaptureRunner] Inicia la captura desde Edit Mode.");
                return;
            }

            Directory.CreateDirectory(CapturasFolder);
            File.WriteAllText(InformePath,
                "=== Reporte de Capturas de Aplicaciones del Telefono ===\n" +
                "Fecha: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n" +
                "Modo: " + (Application.isBatchMode ? "batchmode (sin ventana)" : "ventana visible") + "\n");
            if (Application.isBatchMode)
            {
                File.AppendAllText(InformePath, "AVISO: en batchmode sin dispositivo gráfico el render manual puede no producir imagen.\n");
            }

            _passed = 0;
            _failed = 0;
            _finished = false;
            _abortReason = null;
            _resolutions.Clear();

            SessionState.SetString(StartedAtKey, DateTime.UtcNow.Ticks.ToString());
            // Partida en memoria: SaveManager.InMemoryFirstSession no toca el guardado real.
            SessionState.SetBool(MemoryKey, true);
            SessionState.SetBool(PendingKey, true);

            // Barrera adicional: si la bandera de memoria se perdiera, los guardados irían
            // a este archivo aislado en Library (nunca al villadelchef_save.json del dueño).
            string isolatedSave = Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                "Library", "PhoneCapture", "captura_telefono_save.json");
            Directory.CreateDirectory(Path.GetDirectoryName(isolatedSave));
            SessionState.SetString(IsolatedSaveKey, isolatedSave);
            SaveManager.SetSaveFilePathForTests(isolatedSave);

            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update -= WatchTimeout;
            EditorApplication.update += WatchTimeout;

            try
            {
                SceneAsset scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(RestaurantScenePath);
                if (scene == null) throw new FileNotFoundException("No existe la escena " + RestaurantScenePath);
                EditorSceneManager.playModeStartScene = scene;
                EditorApplication.EnterPlaymode();
            }
            catch (Exception ex)
            {
                _abortReason = "ERROR al preparar PlayMode: " + ex;
                Finish(false);
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (_finished || !SessionState.GetBool(PendingKey, false)) return;

            switch (state)
            {
                case PlayModeStateChange.ExitingEditMode: // Unity no tiene EnteringPlayMode; este es el paso previo a entrar en Play
                {
                    // La bandera de memoria hace que RestaurantPlayModeBatch ([InitializeOnLoad])
                    // lance en paralelo su propio escenario E2E de primera sesión. Se neutraliza
                    // únicamente en esta sesión del editor, sin tocar su archivo.
                    if (!NeutralizeRestaurantPlayModeBatch())
                    {
                        _abortReason = "No se pudo neutralizar RestaurantPlayModeBatch; se aborta para no perder las capturas.";
                    }
                    break;
                }

                case PlayModeStateChange.EnteredPlayMode:
                {
                    if (!string.IsNullOrEmpty(_abortReason))
                    {
                        File.AppendAllText(InformePath, "FAIL preparación: " + _abortReason + "\n");
                        Finish(false);
                        break;
                    }
                    // Tras la recarga de dominio RestaurantPlayModeBatch pudo volver a
                    // suscribirse: se neutraliza otra vez antes de lanzar la secuencia.
                    if (!NeutralizeRestaurantPlayModeBatch())
                    {
                        File.AppendAllText(InformePath,
                            "AVISO: RestaurantPlayModeBatch no quedó neutralizado del todo; se continúa con las capturas.\n");
                    }
                    PhoneUIController phone = PhoneUIController.Instance;
                    if (phone == null) phone = PhoneUIController.EnsureInstalled();
                    if (phone == null)
                    {
                        File.AppendAllText(InformePath, "FAIL preparación: PhoneUIController no disponible\n");
                        Finish(false);
                        break;
                    }
                    phone.StartCoroutine(CaptureSequence());
                    break;
                }

                case PlayModeStateChange.EnteredEditMode:
                {
                    if (!_finished)
                    {
                        File.AppendAllText(InformePath, "FAIL secuencia: PlayMode terminó antes de completar las capturas\n");
                        Finish(false);
                    }
                    break;
                }
            }
        }

        /// <summary>
        /// Desengancha el handler de RestaurantPlayModeBatch de playModeStateChanged
        /// mediante un delegado equivalente (mismo método estático privado). Solo afecta
        /// esta sesión de editor; no modifica ningún archivo.
        /// </summary>
        private static bool DetachRestaurantPlayModeBatch()
        {
            try
            {
                MethodInfo handler = typeof(RestaurantPlayModeBatch).GetMethod(
                    "StateChanged", BindingFlags.Static | BindingFlags.NonPublic);
                if (handler == null) return false;

                var subscription = (Action<PlayModeStateChange>)Delegate.CreateDelegate(
                    typeof(Action<PlayModeStateChange>), handler);
                EditorApplication.playModeStateChanged -= subscription;

                // Verificación si el evento está respaldado por un campo: ya no debe estar.
                FieldInfo eventField = typeof(EditorApplication).GetField(
                    "playModeStateChanged", BindingFlags.Static | BindingFlags.NonPublic);
                if (eventField?.GetValue(null) is Action<PlayModeStateChange> current)
                {
                    foreach (Delegate subscriber in current.GetInvocationList())
                    {
                        if (subscriber.Method == handler) return false;
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                File.AppendAllText(InformePath, "AVISO: no se pudo desacoplar RestaurantPlayModeBatch: " + ex.Message + "\n");
                return false;
            }
        }

        /// <summary>
        /// Neutraliza RestaurantPlayModeBatch SOLO en esta sesión del editor (sin tocar su
        /// archivo): retira su handler de playModeStateChanged y su Tick de update, y
        /// descarta el escenario E2E que haya quedado armado. Como comparte la bandera de
        /// partida en memoria ("VDC.FirstSession.Memory"), sin esto su escenario corre en
        /// paralelo al nuestro y llama EditorApplication.ExitPlaymode() antes de terminar
        /// las capturas.
        /// </summary>
        private static bool NeutralizeRestaurantPlayModeBatch()
        {
            bool stateDetached = DetachRestaurantPlayModeBatch();
            bool tickDetached = DetachRestaurantPlayModeTick();
            bool scenarioCleared = ClearRestaurantPlayModeScenario();
            return stateDetached && tickDetached && scenarioCleared;
        }

        /// <summary>
        /// Retira RestaurantPlayModeBatch.Tick de EditorApplication.update (solo esta
        /// sesión): aunque su scenario quede armado por el orden de suscripción de los
        /// eventos, ya nada lo avanza ni llama a ExitPlaymode.
        /// </summary>
        private static bool DetachRestaurantPlayModeTick()
        {
            try
            {
                MethodInfo tick = typeof(RestaurantPlayModeBatch).GetMethod(
                    "Tick", BindingFlags.Static | BindingFlags.NonPublic);
                if (tick == null) return true;

                // EditorApplication.update es un campo delegado: se lee y reescribe directo.
                FieldInfo updateField = typeof(EditorApplication).GetField(
                    "update", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (updateField == null)
                {
                    File.AppendAllText(InformePath, "AVISO: no se encontró EditorApplication.update para retirar Tick.\n");
                    return false;
                }
                if (!(updateField.GetValue(null) is Delegate current)) return true;

                Delegate remaining = current;
                foreach (Delegate subscriber in current.GetInvocationList())
                {
                    if (subscriber.Method == tick) remaining = Delegate.Remove(remaining, subscriber);
                }
                if (ReferenceEquals(remaining, current)) return true;
                updateField.SetValue(null, remaining);
                return true;
            }
            catch (Exception ex)
            {
                File.AppendAllText(InformePath, "AVISO: no se pudo retirar Tick de RestaurantPlayModeBatch: " + ex.Message + "\n");
                return false;
            }
        }

        /// <summary>Descarta el escenario E2E que RestaurantPlayModeBatch tenga armado.</summary>
        private static bool ClearRestaurantPlayModeScenario()
        {
            try
            {
                FieldInfo scenarioField = typeof(RestaurantPlayModeBatch).GetField(
                    "scenario", BindingFlags.Static | BindingFlags.NonPublic);
                if (scenarioField == null || scenarioField.GetValue(null) == null) return true;
                scenarioField.SetValue(null, null);
                File.AppendAllText(InformePath,
                    "RestaurantPlayModeBatch neutralizado: escenario E2E en curso descartado.\n");
                return true;
            }
            catch (Exception ex)
            {
                File.AppendAllText(InformePath, "AVISO: no se pudo descartar el escenario de RestaurantPlayModeBatch: " + ex.Message + "\n");
                return false;
            }
        }

        /// <summary>
        /// Timeout global: escribe el informe y sale aunque PlayMode se haya quedado colgado.
        /// </summary>
        private static void WatchTimeout()
        {
            if (_finished || !SessionState.GetBool(PendingKey, false)) return;
            if (!long.TryParse(SessionState.GetString(StartedAtKey, ""), out long ticks)) return;
            if ((DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc)).TotalSeconds < TimeoutSeconds) return;

            File.AppendAllText(InformePath,
                $"FAIL timeout global de {TimeoutSeconds:0} segundos: la captura no terminó a tiempo\n");
            Finish(false);
        }

        /// <summary>
        /// Envoltorio de la secuencia: ejecuta el núcleo paso a paso atrapando cualquier
        /// excepción no controlada (C# no permite yield dentro de try/catch, por eso el try
        /// solo envuelve MoveNext). Pase lo que pase, la corrida termina escribiendo el
        /// informe en Finish, sin dejar PlayMode colgado.
        /// </summary>
        private static IEnumerator CaptureSequence()
        {
            IEnumerator core = CaptureSequenceCore();
            while (true)
            {
                bool moved;
                object current = null;
                try
                {
                    moved = core.MoveNext();
                    if (moved) current = core.Current;
                }
                catch (Exception ex)
                {
                    RecordFail("secuencia", "excepción no controlada: " + ex);
                    break;
                }
                if (!moved) break;
                yield return current;
            }
            Finish(_failed == 0);
        }

        /// <summary>
        /// Secuencia de captura: espera el despertar de la escena, prepara la partida en
        /// memoria, captura el restaurante sin teléfono y luego cada app del teléfono.
        /// </summary>
        private static IEnumerator CaptureSequenceCore()
        {
            float started = Time.realtimeSinceStartup;
            while ((SaveManager.ExistingInstance == null || SaveManager.ExistingInstance.CurrentSave == null ||
                    PhoneUIController.Instance == null) && Time.realtimeSinceStartup - started < 20f)
            {
                yield return null;
            }
            yield return null;
            yield return null;

            Time.timeScale = 1f;
            PrepareInMemorySession();

            PhoneUIController phone = PhoneUIController.Instance;
            if (phone == null) phone = PhoneUIController.EnsureInstalled();
            if (phone == null)
            {
                RecordFail("telefono", "PhoneUIController no disponible");
                yield break;
            }
            if (!phone.gameObject.activeInHierarchy) phone.gameObject.SetActive(true);

            // 00: restaurante con el panel del teléfono cerrado.
            try
            {
                phone.ForceClosePhone();
            }
            catch (Exception ex)
            {
                RecordFail(RestaurantWithoutPhone, "no se pudo cerrar el teléfono: " + ex);
            }
            yield return WaitRealSeconds(0.4f);
            yield return null;
            CaptureScreenshot(RestaurantWithoutPhone);

            // Abrir el teléfono: los ShowXxx solo pueblan la pantalla si el panel está desplegado.
            try
            {
                if (!phone.IsOpenForTests) phone.TogglePhone();
            }
            catch (Exception ex)
            {
                RecordFail("telefono", "no se pudo abrir el teléfono: " + ex);
            }
            yield return WaitRealSeconds(0.5f);

            for (int i = 0; i < AppMethods.Length; i++)
            {
                // Cada app se ejecuta aislada: un fallo solo registra FAIL y la
                // secuencia continúa con la siguiente.
                yield return RunGuarded(AppFilenames[i], CaptureApp(phone, AppMethods[i], AppFilenames[i]));
                // Extra de la tienda: la tarjeta de producto seleccionado, justo tras 02_ShowShop.
                if (AppMethods[i] == "ShowShop")
                {
                    yield return RunGuarded(ShopSelectionFilename, CaptureShopSelection(phone));
                }
            }

            try
            {
                phone.ForceClosePhone();
            }
            catch (Exception ex)
            {
                RecordFail("telefono", "no se pudo cerrar el teléfono al final: " + ex);
            }
            yield return WaitRealSeconds(0.3f);
        }

        /// <summary>
        /// Captura una app del teléfono: abre el panel si hace falta, invoca el ShowXxx
        /// por reflexión, deja asentar el layout y toma la foto.
        /// </summary>
        private static IEnumerator CaptureApp(PhoneUIController phone, string methodName, string filename)
        {
            MethodInfo method = typeof(PhoneUIController).GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
            if (method == null)
            {
                RecordFail(filename, "método no encontrado: " + methodName);
                yield break;
            }

            try
            {
                if (!phone.IsOpenForTests) phone.TogglePhone();
                method.Invoke(phone, null);
            }
            catch (Exception ex)
            {
                RecordFail(filename, "excepción en " + methodName + ": " + ex);
                yield break;
            }

            yield return null;                  // primer pase de layout del contenido nuevo
            yield return null;                  // segundo pase (LateUpdate/LayoutRebuilder)
            yield return WaitRealSeconds(0.45f); // animación de revelado y refrescos periódicos
            CaptureScreenshot(filename);
        }

        /// <summary>
        /// Captura extra de la tienda: selecciona el primer producto visible del catálogo y
        /// fotografía la tarjeta destacada (selector de cantidad -, 1, 5, 10, +, modos de
        /// entrega Directo/Paquete Buzón, Comprar y + Al Carrito). El título "+ Seleccionar"
        /// es solo visual (raycastTarget = false): el clic lo atiende el Button de la tarjeta
        /// de producto creado en PhoneUIController.CreateProductCard, cuyo onClick asigna
        /// selectedItem/quantity y vuelve a llamar a ShowShop. No existe un método con
        /// nombre propio que invocar por reflexión, así que se dispara ese mismo onClick.
        /// </summary>
        private static IEnumerator CaptureShopSelection(PhoneUIController phone)
        {
            string failReason = null;
            Button firstCard = null;
            ScrollRect contentScroll = null;
            try
            {
                RectTransform screenContent = GetPhonePrivateField<RectTransform>(phone, "screenContent");
                contentScroll = GetPhonePrivateField<ScrollRect>(phone, "contentScroll");
                if (screenContent == null)
                {
                    failReason = "screenContent no disponible";
                }
                else
                {
                    Transform grid = screenContent.Find("ProductGrid");
                    if (grid == null)
                    {
                        failReason = "no se encontró ProductGrid en la tienda";
                    }
                    else
                    {
                        for (int i = 0; i < grid.childCount && firstCard == null; i++)
                        {
                            Transform child = grid.GetChild(i);
                            if (child.name.StartsWith("ProdCard_", StringComparison.Ordinal))
                            {
                                firstCard = child.GetComponent<Button>();
                            }
                        }
                        if (firstCard == null) failReason = "no hay tarjetas de producto visibles en el catálogo";
                    }
                }
            }
            catch (Exception ex)
            {
                failReason = "excepción buscando el primer producto: " + ex;
            }

            if (failReason != null)
            {
                RecordFail(ShopSelectionFilename, failReason);
                yield break;
            }

            try
            {
                firstCard.onClick.Invoke();
            }
            catch (Exception ex)
            {
                RecordFail(ShopSelectionFilename, "excepción al seleccionar el primer producto: " + ex);
                yield break;
            }

            yield return null; // primer pase de layout de la tarjeta destacada
            yield return null; // segundo pase (LateUpdate/LayoutRebuilder)

            // ShowShop conserva el scroll al redibujar la misma vista: subirlo garantiza
            // que la tarjeta seleccionada (renderizada arriba) quede a la vista.
            if (contentScroll != null)
            {
                contentScroll.StopMovement();
                contentScroll.verticalNormalizedPosition = 1f;
            }

            yield return WaitRealSeconds(0.45f); // fade de la pantalla (0.16 s) y refrescos
            CaptureScreenshot(ShopSelectionFilename);
        }

        /// <summary>Lee un campo privado de PhoneUIController por reflexión (null si no existe).</summary>
        private static T GetPhonePrivateField<T>(PhoneUIController phone, string fieldName) where T : class
        {
            FieldInfo field = typeof(PhoneUIController).GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null ? field.GetValue(phone) as T : null;
        }

        /// <summary>
        /// Ejecuta un paso como sub-corrutina aislando sus excepciones: si el paso falla se
        /// registra el FAIL y la secuencia principal sigue con el siguiente.
        /// </summary>
        private static IEnumerator RunGuarded(string label, IEnumerator step)
        {
            while (true)
            {
                bool moved;
                object current = null;
                try
                {
                    moved = step.MoveNext();
                    if (moved) current = step.Current;
                }
                catch (Exception ex)
                {
                    RecordFail(label, "excepción no controlada: " + ex);
                    yield break;
                }
                if (!moved) yield break;
                yield return current;
            }
        }

        /// <summary>
        /// Marca tutorial completado y nivel 3 SOLO dentro de la partida en memoria.
        /// Nunca llama a métodos que guarden: escribe campos directamente (CompleteTutorial,
        /// SkipTutorial o AddExperience dispararían SaveGame/PlayerPrefs).
        /// </summary>
        private static void PrepareInMemorySession()
        {
            if (!SaveManager.InMemoryFirstSession)
            {
                // Nunca debería ocurrir con la bandera puesta; sin partida en memoria
                // solo se oculta el panel y no se toca ningún dato del guardado.
                HideTutorialPanel();
                File.AppendAllText(InformePath,
                    "AVISO: la sesión no está en modo memoria; no se modifica el guardado.\n");
                return;
            }
            File.AppendAllText(InformePath, "Sesion en memoria (no se toca villadelchef_save.json).\n");

            SaveManager save = SaveManager.ExistingInstance;
            if (save != null && save.CurrentSave != null)
            {
                save.CurrentSave.tutorialCompleted = true;
                save.CurrentSave.tutorialStep = (int)TutorialStep.Completed;
                save.CurrentSave.level = 3;
            }

            TutorialManager tutorial = TutorialManager.Instance;
            if (tutorial != null)
            {
                tutorial.currentStep = TutorialStep.Completed;
                tutorial.isTutorialActive = false;
            }

            ProgressionManager progression = ProgressionManager.Instance;
            if (progression != null)
            {
                FieldInfo levelField = typeof(ProgressionManager).GetField(
                    "currentLevel", BindingFlags.Instance | BindingFlags.NonPublic);
                if (levelField != null) levelField.SetValue(progression, 3);
            }

            // Despensa mínima con ingredientes reales del catálogo (Resources/Ingredients).
            InventoryManager inventory = InventoryManager.Instance;
            if (inventory != null)
            {
                inventory.AddItem("ing_flour", 10);   // harina
                inventory.AddItem("ing_sal_mar", 10); // sal de mar
                inventory.AddItem("ing_tomate", 5);   // tomate
            }

            HideTutorialPanel();
        }

        private static void HideTutorialPanel()
        {
            TutorialUI ui = TutorialUI.Instance;
            if (ui == null) ui = UnityEngine.Object.FindAnyObjectByType<TutorialUI>(FindObjectsInactive.Include);
            if (ui == null) return;
            ui.HideTutorialPanel();
            if (ui.panelRoot != null) ui.panelRoot.SetActive(false);
        }

        /// <summary>Estado original de un Canvas para restaurarlo tras la foto.</summary>
        private struct CanvasState
        {
            public Canvas canvas;
            public RenderMode renderMode;
            public Camera worldCamera;
            public float planeDistance;
        }

        /// <summary>
        /// Captura manual por render, sin ScreenCapture (poco fiable cuando el Game view no
        /// tiene foco): crea una cámara temporal copiando el encuadre de la Camera.main,
        /// pasa temporalmente cada Canvas overlay activo a ScreenSpaceCamera apuntándole,
        /// renderiza a una RenderTexture 1080x1920 y guarda el PNG. Restaura los Canvas y
        /// libera cámara/RenderTexture/Texture2D al terminar.
        /// </summary>
        private static void CaptureScreenshot(string filename)
        {
            GameObject cameraObject = null;
            Camera camera = null;
            RenderTexture renderTexture = null;
            Texture2D texture = null;
            var canvasStates = new List<CanvasState>();
            try
            {
                Camera source = Camera.main;
                if (source == null) source = UnityEngine.Object.FindAnyObjectByType<Camera>();
                if (source == null)
                {
                    RecordFail(filename, "no hay cámara en la escena para copiar el encuadre");
                    return;
                }

                cameraObject = new GameObject("QA_PhoneCapture_Camera");
                camera = cameraObject.AddComponent<Camera>();
                camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                camera.orthographic = source.orthographic;
                camera.orthographicSize = source.orthographicSize;
                camera.clearFlags = source.clearFlags;
                camera.backgroundColor = source.backgroundColor;
                camera.cullingMask = source.cullingMask;
                camera.nearClipPlane = source.nearClipPlane;
                camera.farClipPlane = source.farClipPlane;
                camera.depth = source.depth;
                camera.allowHDR = false;
                camera.allowMSAA = false;

                renderTexture = new RenderTexture(CaptureWidth, CaptureHeight, 24, RenderTextureFormat.ARGB32);
                renderTexture.name = "QA_PhoneCapture_RT";
                camera.targetTexture = renderTexture;

                // El teléfono y el HUD viven en Canvas overlay: para que la cámara temporal
                // los incluya en la foto se pasan a ScreenSpaceCamera apuntándole.
                foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(
                             FindObjectsInactive.Exclude))
                {
                    if (canvas == null || !canvas.isActiveAndEnabled ||
                        canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;

                    canvasStates.Add(new CanvasState
                    {
                        canvas = canvas,
                        renderMode = canvas.renderMode,
                        worldCamera = canvas.worldCamera,
                        planeDistance = canvas.planeDistance
                    });
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 1f;
                }
                Canvas.ForceUpdateCanvases();

                camera.Render();

                RenderTexture previousActive = RenderTexture.active;
                RenderTexture.active = renderTexture;
                texture = new Texture2D(CaptureWidth, CaptureHeight, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, CaptureWidth, CaptureHeight), 0, 0);
                texture.Apply();
                RenderTexture.active = previousActive;

                string resolution = CaptureWidth + "x" + CaptureHeight;
                if (!_resolutions.Contains(resolution)) _resolutions.Add(resolution);

                byte[] bytes = texture.EncodeToPNG();
                if (bytes == null || bytes.Length == 0)
                {
                    RecordFail(filename, "PNG vacío");
                    return;
                }

                string path = Path.Combine(CapturasFolder, filename + ".png");
                File.WriteAllBytes(path, bytes);
                _passed++;
                File.AppendAllText(InformePath, $"PASS {filename} ({resolution}) -> {path}\n");
            }
            catch (Exception ex)
            {
                RecordFail(filename, ex.ToString());
            }
            finally
            {
                // Restaura los Canvas exactamente como estaban antes de la foto.
                for (int i = canvasStates.Count - 1; i >= 0; i--)
                {
                    CanvasState state = canvasStates[i];
                    if (state.canvas == null) continue;
                    state.canvas.renderMode = state.renderMode;
                    state.canvas.worldCamera = state.worldCamera;
                    state.canvas.planeDistance = state.planeDistance;
                }
                if (canvasStates.Count > 0) Canvas.ForceUpdateCanvases();

                if (camera != null) camera.targetTexture = null;
                if (renderTexture != null)
                {
                    if (RenderTexture.active == renderTexture) RenderTexture.active = null;
                    renderTexture.Release();
                    UnityEngine.Object.DestroyImmediate(renderTexture);
                }
                if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
                if (cameraObject != null) UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        private static IEnumerator WaitRealSeconds(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static void RecordFail(string filename, string reason)
        {
            _failed++;
            File.AppendAllText(InformePath, $"FAIL {filename}: {reason}\n");
        }

        /// <summary>
        /// Escribe el resumen y termina el proceso: 0 si todas las capturas salieron,
        /// 1 si alguna falló. No limpia MemoryKey: OnApplicationQuit llama SaveGame y
        /// InMemoryFirstSession debe seguir activo para que no escriba el guardado real.
        /// </summary>
        private static void Finish(bool success)
        {
            if (_finished) return;
            _finished = true;
            EditorApplication.update -= WatchTimeout;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;

            string resolution = _resolutions.Count == 0 ? "sin capturas" : string.Join(", ", _resolutions);
            File.AppendAllText(InformePath,
                "\n--- RESUMEN ---\n" +
                $"Capturas OK: {_passed}\n" +
                $"Capturas FAIL: {_failed}\n" +
                $"Resolucion de captura: {resolution}\n" +
                (success ? "PASS captura completa\n" : "FAIL captura incompleta\n"));

            EditorApplication.Exit(success ? 0 : 1);
        }
    }
}
#endif
