#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Solo en builds de desarrollo: revisa el juego en pantalla sin tocar la partida real.
    /// -qaDir "carpeta" (guardado aislado y capturas) -qaScene 02_Restaurant -qaEvery 3 -qaSeconds 60 -qaTour 1 -qaNoIntro 1
    /// </summary>
    public sealed class QaLaunchOptions : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            string dir = Arg("-qaDir");
            if (string.IsNullOrEmpty(dir)) return;
            Directory.CreateDirectory(dir);
            SaveManager.SetSaveFilePathForTests(Path.Combine(dir, "villadelchef_save.json"));
            var go = new GameObject("[QaLaunchOptions]");
            DontDestroyOnLoad(go);
            go.AddComponent<QaLaunchOptions>().StartCoroutine(Run(dir));
        }

        private static IEnumerator Run(string dir)
        {
            float every = Number("-qaEvery", 3f);
            float total = Number("-qaSeconds", 60f);
            string scene = Arg("-qaScene");
            bool jumped = string.IsNullOrEmpty(scene);
            float start = Time.realtimeSinceStartup;
            int shot = 0;
            while (Time.realtimeSinceStartup - start < total)
            {
                yield return new WaitForSecondsRealtime(every);
                string active = SceneManager.GetActiveScene().name;
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{shot++:000}_{active}.png"));
                yield return null;
                if (!jumped && active == "01_MainMenu")
                {
                    jumped = true;
                    if (Arg("-qaCampania") != null) yield return QaCampania.EntrarDesdeElMenu(scene);
                    else SceneManager.LoadScene(scene);
                }
                if (jumped && active == "02_Restaurant" && !string.IsNullOrEmpty(Arg("-qaVs")))
                {
                    yield return PartidaVs(dir);
                    break;
                }
                if (jumped && active == "02_Restaurant" && !string.IsNullOrEmpty(Arg("-qaSocial")))
                {
                    yield return QaSocial.Ejecutar(dir);
                    break;
                }
                if (jumped && active == "02_Restaurant" && Arg("-qaCampania") != null)
                {
                    yield return QaCampania.Ejecutar(dir, Number("-qaCampania", 300f), Number("-qaVelocidad", 4f));
                    break;
                }
                if (jumped && active == "02_Restaurant" && Arg("-qaTour") == "1")
                {
                    yield return Tour(dir);
                    break;
                }
            }
            Application.Quit();
        }

        /// <summary>
        /// Juega sola una partida de Chef VS Chef. -qaVs practica | crear | entrar.
        /// Con -qaCodigo "archivo" quien crea la sala deja ahí el código y quien entra lo lee.
        /// </summary>
        private static IEnumerator PartidaVs(string dir)
        {
            int n = 0;
            void Foto(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"vs_{n++:00}_{name}.png"));
            string papel = Arg("-qaVs"), archivo = Arg("-qaCodigo");
            Network.Modes.ChefVsChefController.QaPlaytestUnlockEnabled = true;
            UI.Multiplayer.Junta3UI.PeleaAutomatica = true;
            UI.Multiplayer.Junta3UI.EmpateForzado = !string.IsNullOrEmpty(Arg("-qaEmpate"));
            if (!string.IsNullOrEmpty(Arg("-qaChefs"))) UI.Multiplayer.Junta3UI.ChefsDePrueba = Arg("-qaChefs").Split(',');
            UI.Multiplayer.ControlesPelea.MostrarTactil = !string.IsNullOrEmpty(Arg("-qaTactil"));
            float.TryParse(Arg("-qaRonda"), out float corta); // segundos por ronda en la práctica
            UI.Multiplayer.ApuestaUI.Automatica = int.TryParse(Arg("-qaApuesta"), out int apuesta) ? apuesta : 0;
            yield return new WaitForSecondsRealtime(3f);
            TutorialManager.Instance.SkipTutorial();
            yield return new WaitForSecondsRealtime(1f);
            int monedas = Economy.EconomyManager.Instance.Coins;
            var phone = FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
            phone.TogglePhone();
            phone.ShowMultijugador();
            yield return new WaitForSecondsRealtime(1f);
            Foto("telefono");
            yield return null;
            phone.TogglePhone();

            // -qaGrabar 60 deja los cuadros y el sonido en la carpeta "video", para armar los videos del juego.
            float porSegundo = Number("-qaGrabar", 0f);
            var grabadora = porSegundo > 0f ? GrabadoraQa.Empezar(dir, porSegundo) : null;
            var elegidos = UI.Multiplayer.Junta3UI.ChefsDePrueba;
            if (elegidos != null) SaveManager.Instance.CurrentSave.playerName = Characters.CharacterCatalog.Load(elegidos[0])?.displayName ?? elegidos[0];

            if (papel == "practica") UI.Multiplayer.Junta3UI.Practicar();
            else
            {
                UI.Multiplayer.MultiplayerLobbyUI.ShowLobby();
                yield return new WaitForSecondsRealtime(1f);
                Tocar("TabVs");
                if (papel == "crear")
                {
                    var red = Network.MultiplayerManager.Instance;
                    Tocar("CreateOnlineBtn");
                    for (float t = 0f; t < 20f && string.IsNullOrEmpty(red.OnlineCode); t += Time.unscaledDeltaTime) yield return null;
                    Debug.Log($"[QA vs] sala {(string.IsNullOrEmpty(red.OnlineCode) ? "NO creada" : "creada")}");
                    if (!string.IsNullOrEmpty(red.OnlineCode)) File.WriteAllText(archivo, red.OnlineCode);
                }
                else
                {
                    for (float t = 0f; t < 60f && !File.Exists(archivo); t += Time.unscaledDeltaTime) yield return null;
                    yield return new WaitForSecondsRealtime(1f);
                    GameObject.Find("OnlineCodeInput").GetComponent<UnityEngine.UI.InputField>().text = File.ReadAllText(archivo);
                    Foto("codigo");
                    yield return null;
                    Tocar("JoinOnlineBtn");
                }
                yield return new WaitForSecondsRealtime(0.5f);
                Foto("sala");
                for (float t = 0f; t < 60f && UI.Multiplayer.ApuestaUI.Activa == null; t += Time.unscaledDeltaTime) yield return null;
                for (int i = 0; i < 4 && UI.Multiplayer.ApuestaUI.Activa != null; i++)
                {
                    yield return new WaitForSecondsRealtime(1.3f);
                    Foto("apuesta");
                }
                for (float t = 0f; t < 60f && !UI.Multiplayer.Junta3UI.Abierta; t += Time.unscaledDeltaTime) yield return null;
            }

            var vs = Network.Modes.ChefVsChefController.Instance;
            Debug.Log($"[QA vs] partida {(UI.Multiplayer.Junta3UI.Abierta ? "abierta" : "NO abierta")} como {papel}");
            if (!UI.Multiplayer.Junta3UI.Abierta) yield break;
            // Con la misma semilla y las mismas jugadas las ventas quedan iguales: obliga a pelear.
            int jugadas = 0;
            float proxima = 0f, foto = 0.2f, limite = Time.realtimeSinceStartup + 400f;
            int ronda = vs.Ronda;
            while (GameObject.Find("Junta3_Canvas/Resultado") == null && Time.realtimeSinceStartup < limite)
            {
                if (ronda != vs.Ronda) { ronda = vs.Ronda; jugadas = 0; }
                if (corta > 0f && papel == "practica") vs.AcortarRonda(corta);
                if (Time.realtimeSinceStartup > proxima)
                {
                    proxima = Time.realtimeSinceStartup + (grabadora != null ? 0.5f : 1.2f);
                    if ((jugadas < 12 || grabadora != null) && UI.Multiplayer.Junta3UI.Activa != null && UI.Multiplayer.Junta3UI.Activa.JugarSola()) jugadas++;
                }
                foto -= Time.unscaledDeltaTime;
                if (foto <= 0f && grabadora == null) { foto = vs.State == Network.Modes.ChefVsChefState.InMatch ? (vs.Arranque > 0f ? 0.4f : 14f) : 0.7f; Foto("partida"); }
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1f);
            Foto("final");
            var banco = SaveManager.Instance.CurrentSave.bankMovements;
            Debug.Log($"[QA vs] {papel}: apuesta {apuesta}, monedas {monedas} -> {Economy.EconomyManager.Instance.Coins}, banco '{(banco.Count > 0 ? banco[0].label + " " + banco[0].amount : "sin movimientos")}'");
            yield return null;
            Debug.Log($"[QA vs] {papel}: ventas {string.Join("+", vs.VentasPorRondaLocal)} contra {string.Join("+", vs.VentasPorRondaRival)}, rondas {vs.RondasLocal} a {vs.RondasRival}, pelea {vs.HayDesempate}, gana {vs.WinnerId}, récord '{GameObject.Find("Junta3_Canvas/Resultado/Cartel/Record")?.GetComponent<UnityEngine.UI.Text>().text}'");
            yield return new WaitForSecondsRealtime(grabadora != null ? 4f : 1.5f);
            if (grabadora != null) yield return grabadora.Terminar();
        }

        private static void Tocar(string boton)
        {
            var go = GameObject.Find(boton);
            var button = go != null ? go.GetComponent<UnityEngine.UI.Button>() : null;
            if (button != null && button.interactable) button.onClick.Invoke();
        }

        /// <summary>Recorre los menús del restaurante, abre el local y deja jugar unos segundos.</summary>
        private static IEnumerator Tour(string dir)
        {
            int n = 0;
            IEnumerator Step(string name, Action action, float wait = 1.2f)
            {
                try { action?.Invoke(); }
                catch (Exception e) { Debug.LogException(e); }
                yield return new WaitForSecondsRealtime(wait);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"tour_{n++:00}_{name}.png"));
                yield return null;
                yield return null;
            }

            var phone = FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
            yield return Step("tutorial", null, 4f);
            yield return Step("hud", () => TutorialManager.Instance.SkipTutorial(), 3f);
            yield return Step("telefono", () => phone.TogglePhone());
            yield return Step("tienda", () => phone.ShowShop());
            yield return Step("misiones", () => phone.ShowMissions());
            yield return Step("expansiones", () => phone.ShowExpansions());
            yield return Step("recetario", () => phone.ShowRecipeBook());
            yield return Step("midia", () => phone.ShowMiDia());
            yield return Step("recetario_plato", () => phone.ShowRecipeBookPage(RecipeManager.Instance.GetRecipeByID("rec_completo_italiano")));
            yield return Step("carta", () => phone.ShowDishMenu());
            yield return Step("chat", () => phone.ShowChat());
            yield return Step("mensajes", () => phone.ShowMessages());
            yield return Step("amigos", () => phone.ShowAmigos());
            yield return Step("personal", () => phone.ShowPersonal());
            yield return Step("milagros", () => phone.ShowMilagros());
            yield return Step("perfil", () => phone.ShowProfile());
            yield return Step("radio", () => phone.ShowMusic());
            yield return Step("ajustes", () => phone.ShowAjustes());
            yield return Step("mapa", () => phone.ShowMapa());
            yield return Step("album", () => phone.ShowAlbum());
            yield return Step("album_cerrado", () => AlbumUI.EnsureInstance().Hide(), 0.5f);
            yield return Step("inicio", () => phone.ShowHome());
            yield return Step("sin_telefono", () => phone.TogglePhone());
            yield return Step("inventario", () => InventoryUI.Instance.Toggle());
            yield return Step("inventario_cerrado", () => InventoryUI.Instance.Toggle(), 0.6f);
            foreach (var recipe in Resources.LoadAll<ScriptableObjects.RecipeSO>("Recipes"))
                if (recipe.recipeID.Contains("completo_italiano") || recipe.recipeID.Contains("ensalada_chilena"))
                    Debug.Log($"[QA] precio {recipe.recipeID} = {recipe.sellPrice}");
            foreach (string button in new[] { "staffButton", "masteryButton" })
            {
                var hud = FindAnyObjectByType<HUDController>();
                var target = button == "staffButton" ? hud.staffButton : hud.masteryButton;
                yield return Step(button, () => target.onClick.Invoke());
                yield return Step(button + "_cerrado", () => target.onClick.Invoke(), 0.6f);
            }
            yield return Step("construir", () => FindAnyObjectByType<HUDController>().OpenBuildMode());
            yield return Step("construir_cerrado", () => Building.BuildManager.Instance.SetBuildMode(false), 0.6f);
            foreach (var station in FindObjectsByType<Cooking.CookingStation>(FindObjectsInactive.Exclude))
            {
                yield return Step("cocina_" + station.name.Replace(' ', '_'), () => CookStationUI.Instance.OpenForStation(station));
                yield return Step("cocina_cerrada", () => CookStationUI.Instance.Close(), 0.3f);
                if (n > 24) break;
            }
            Vector3 dining = new Vector3(0f, -1.5f, 0f);
            yield return Step("pago_efectivo", () => Economy.RestaurantPayments.Instance.Receive(3050, 300, 0, 0, "Millaray", "Completo italiano", "qa", dining, false), 0.8f);
            yield return Step("boleta_dos_platos", () => Economy.RestaurantPayments.Instance.Receive(950, 100, 0, 0, "Seba", "Ensalada Chilena Fresca", "qa", dining, false), 0.8f);
            yield return Step("cobrar", () => Economy.RestaurantPayments.Instance.CollectCash(true), 0.3f);
            yield return Step("pago_tarjeta", () => Economy.RestaurantPayments.Instance.Receive(5250, 500, 0, 0, "Seba", "Preparar Cazuela", "", dining, true), 0.8f);
            yield return Step("telefono_banco", () => { phone.TogglePhone(); phone.ShowHome(); });
            yield return Step("banco", () => phone.ShowBank());
            int enCaja = Economy.EconomyManager.Instance.Coins;
            GameObject.Find("BankAmount").GetComponentInChildren<UnityEngine.UI.InputField>().text = "100000";
            yield return Step("banco_monto", null, 0.4f);
            yield return Step("banco_guardado", () => GameObject.Find("PillBtn_GUARDAR").GetComponent<UnityEngine.UI.Button>().onClick.Invoke());
            Debug.Log($"[QA banco] caja {enCaja} -> {Economy.EconomyManager.Instance.Coins}, ahorro {Economy.BancoAhorro.Saldo}");
            yield return Step("boletas", () => phone.ShowReceipts());
            yield return Step("boleta", () => GameObject.Find("ReceiptRow").GetComponent<UnityEngine.UI.Button>().onClick.Invoke());
            yield return Step("sin_telefono", () => phone.TogglePhone(), 0.5f);
            var player = FindAnyObjectByType<Characters.PlayerController>();
            yield return Step("comedor", () => player.transform.position = dining, 2f);
            yield return Step("abierto", () => FindAnyObjectByType<HUDController>().openCloseButton.onClick.Invoke(), 3f);
            float serviceSeconds = Number("-qaService", 0f);
            var orders = new Dictionary<string, float>();
            float serviceStart = Time.time, nextShot = 0f, nextTap = 0f;
            int served = 0, lost = 0;
            var seatedSeen = new HashSet<string>();
            bool rightSpeechSeen = false;
            void Left(Customers.CustomerController customer)
            {
                if (!orders.TryGetValue(customer.CustomerSessionId, out float since)) return;
                orders.Remove(customer.CustomerSessionId);
                lost++;
                Debug.Log($"[QA servicio] SE FUE {customer.orderedDish?.recipeName} esperó {Time.time - since:0} s, paciencia {customer.maxPatience:0} s");
            }
            void Delivered(object dish, object table)
            {
                foreach (var customer in FindObjectsByType<Customers.CustomerController>(FindObjectsInactive.Exclude))
                {
                    if (customer.currentState != Customers.CustomerState.Eating || !orders.TryGetValue(customer.CustomerSessionId, out float since)) continue;
                    orders.Remove(customer.CustomerSessionId);
                    served++;
                    Debug.Log($"[QA servicio] SERVIDO {customer.orderedDish.recipeName} en {Time.time - since:0} s, calculado {customer.ExpectedServiceSeconds:0} s, " +
                        $"paciencia {customer.maxPatience:0} s, contento {customer.currentPatience / customer.maxPatience:P0}");
                }
            }
            GameEvents.OnDishDelivered += Delivered;
            var shots = new Dictionary<string, int>();
            bool Fresh(string name, bool visible)
            {
                shots.TryGetValue(name, out int seen);
                if (!visible) { shots[name] = Mathf.Abs(seen); return false; }
                if (seen < 0 || seen >= 3) return false; // tres apariciones distintas bastan
                shots[name] = -(seen + 1);
                return true;
            }
            UI.HelperIntroDialogUI.ShowIfAvailable();
            yield return Step("invitacion_ayudante", null, 0.6f);
            UI.HelperIntroDialogUI.Instance?.HideTransient();
            while (Time.time - serviceStart < serviceSeconds)
            {
                if (Fresh("falta_comprar", GameObject.Find("MissingIngredientsBar/Panel") != null)) yield return Step("falta_comprar", null, 0.3f);
                bool talking = false;
                foreach (var customer in FindObjectsByType<Customers.CustomerController>(FindObjectsInactive.Exclude)) talking |= customer.IsDialogueActive;
                if (Fresh("dialogo", talking)) yield return Step("dialogo", null, 0.2f);
                if (Time.time >= nextTap)
                {
                    nextTap = Time.time + 0.7f; // ritmo de una persona tocando la pantalla
                    try { PlayOneTap(orders, Left); }
                    catch (Exception e) { Debug.LogException(e); nextTap = Time.time + 5f; }
                }
                if (Time.time >= nextShot)
                {
                    nextShot = Time.time + 12f;
                    yield return Step("servicio", null, 0f);
                    // La cámara sigue al chef: mirar un momento a quien esté sentado.
                    var camera = PlayerInput.CameraController2D.Instance;
                    foreach (var customer in FindObjectsByType<Customers.CustomerController>(FindObjectsInactive.Exclude))
                    {
                        if (camera == null || customer.assignedChair == null || !seatedSeen.Add(customer.CustomerSessionId) ||
                            Vector3.Distance(customer.transform.position, customer.assignedChair.GetSitPosition()) > 0.05f) continue;
                        Debug.Log($"[QA servicio] SENTADO {customer.characterAppearance?.name} en {customer.assignedChair.name} giro {customer.assignedChair.rotationDegrees}");
                        camera.SetTarget(customer.transform, true);
                        yield return Step("sentado", null, 0.3f);
                        if (customer != null && customer.assignedChair != null && customer.assignedChair.rotationDegrees == 270 && !rightSpeechSeen)
                        {
                            // El panel de comandas está de ese lado: el globo no puede quedar debajo.
                            rightSpeechSeen = true;
                            customer.ShowInWorldSpeech("Hola, vengo apurado: atiéndanme cuando puedan.", 1.5f);
                            yield return Step("globo_derecha", null, 0.3f);
                        }
                        camera.SetTarget(player.transform, true);
                        break;
                    }
                }
                yield return null;
            }
            GameEvents.OnDishDelivered -= Delivered;
            Debug.Log($"[QA servicio] RESUMEN servidos {served}, perdidos {lost}, sin terminar {orders.Count}");
        }

        private static float shoppingSince;

        /// <summary>Una decisión por toque, usando solo lo que el jugador puede tocar.</summary>
        internal static void PlayOneTap(Dictionary<string, float> orders, Action<Customers.CustomerController> left)
        {
            var actor = Cooking.KitchenActor.DefaultActor;
            var waiting = new List<ScriptableObjects.RecipeSO>();
            var customers = FindObjectsByType<Customers.CustomerController>(FindObjectsInactive.Exclude);
            foreach (var customer in customers)
            {
                if (customer.currentState == Customers.CustomerState.Leaving) left(customer);
                if (customer.BillRequested)
                {
                    customer.Interact();
                    Debug.Log($"[QA servicio] CUENTA {customer.name}, esperó {customer.BillWaited:0.0} s");
                    return;
                }
                if (customer.currentState == Customers.CustomerState.WaitingForOrderTaking)
                {
                    customer.Interact();
                    orders[customer.CustomerSessionId] = Time.time;
                    Debug.Log($"[QA servicio] PEDIDO {customer.orderedDish?.recipeName}, calculado {customer.ExpectedServiceSeconds:0} s, paciencia {customer.maxPatience:0} s");
                    return;
                }
                if (customer.currentState == Customers.CustomerState.WaitingForFood && customer.orderedDish != null) waiting.Add(customer.orderedDish);
            }
            foreach (var station in Cooking.CookingStation.activeStations)
                if (station.CanAdvancePreparation) { station.AdvancePreparation(station.PreparationStep); return; }
            foreach (var appliance in Cooking.ApplianceWorkstation.Active)
                if (appliance.CanAdvancePreparation) { appliance.AdvancePreparation(appliance.PreparationStep); return; }
            var shopping = Economy.OrderShopping.Current;
            if (shopping.items.Count == 0) shoppingSince = Time.time;
            else if (Time.time - shoppingSince > 2.5f) // lo que tarda una persona en ver la franja y tocar COMPRAR
            {
                shoppingSince = Time.time;
                bool bought = Economy.OrderShopping.TryBuy(shopping, 1, out string message);
                Debug.Log($"[QA servicio] COMPRA {bought}: {message}");
                if (bought) return;
            }
            if (actor == null || actor.IsBusy) return;
            foreach (var customer in customers)
            {
                if (customer.currentState != Customers.CustomerState.WaitingForFood || customer.orderedDish == null) continue;
                bool ready = Restaurant.DeliveryCounter.Instance.FindMatchingDish(customer.orderedDish) != null;
                foreach (var station in Cooking.CookingStation.activeStations)
                    ready |= station.State == Cooking.StationState.DishReady && station.currentRecipe != null &&
                        station.currentRecipe.recipeID == customer.orderedDish.recipeID;
                if (!ready) continue;
                customer.Interact();
                return;
            }
            foreach (var station in Cooking.CookingStation.activeStations)
                if (station.State == Cooking.StationState.DishReady || station.State == Cooking.StationState.Burnt) { station.Interact(); return; }
            foreach (var appliance in Cooking.ApplianceWorkstation.Active)
                if (appliance.State == Cooking.StationState.DishReady) { appliance.CollectResult(); return; }
            foreach (var table in Restaurant.Table.ActiveTables)
                if (table.needsCleaning) { table.Interact(); return; }
            foreach (var recipe in waiting)
            {
                if (Workers.WorkerProductionPlanner.IsOrderCovered(recipe, waiting)) continue;
                foreach (var station in Cooking.CookingStation.activeStations)
                    if (station.CanCook(recipe, out _) && actor.RequestCook(station, recipe)) return;
            }
            Workers.WorkerProductionPlanner.TryAdvanceWaitingOrders(actor, waiting);
        }

        private static float Number(string name, float fallback) =>
            float.TryParse(Arg(name), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float value) && value > 0f ? value : fallback;

        public static bool Active => !string.IsNullOrEmpty(Arg("-qaDir"));
        public static bool SkipIntro => Arg("-qaNoIntro") == "1";

        internal static string Arg(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
#endif
