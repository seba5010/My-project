using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Teléfono con pestaña inferior derecha y animación deslizante.
    /// Montaje automático NO DESTRUCTIVO solo para la escena 02_Restaurant.
    /// No modifica los prefabs, sprites, HUD ni escenarios existentes.
    /// </summary>
    public sealed class PhoneUIController : MonoBehaviour
    {
        private enum View { Inicio, Tienda, Producto, Paquetes, Musica, Chat, Perfil }
        private enum MusicTab { CasonaBGM, RadioPersonalizada, SpotifyRemoto }
        private static PhoneUIController active;
        private PhoneShopService shop;
        private RectTransform panel;
        private RectTransform phoneTab;
        private RectTransform listContent;
        private Text heading;
        private Text statusText;
        private Text phoneTabText;
        private View currentView = View.Inicio;
        private MusicTab currentMusicTab = MusicTab.CasonaBGM;
        private IngredientSO selectedItem;
        private int quantity = 1;
        private bool opened;
        private float refreshTimer;
        private Font uiFont;
        private Sprite woodPanel;
        private Sprite buttonSprite;

        private const float PanelWidth = 550f;
        private const float PanelHeight = 820f;
        private const float ClosedOffset = PanelWidth + 80f;
        private float openOffset = -24f;
        private float bottomOffset = 102f;
        private static readonly Color darkBrown = new Color(0.14f, 0.10f, 0.075f, 0.97f);
        private static readonly Color warmCream = new Color(1f, 0.91f, 0.72f, 1f);
        private static readonly Color buttonBrown = new Color(0.33f, 0.20f, 0.13f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "02_Restaurant" || active != null) return;
            GameObject go = new GameObject("VillaPhone_Runtime");
            go.AddComponent<PhoneShopService>();
            go.AddComponent<CustomRadioManager>();
            go.AddComponent<SpotifyRemoteBridge>();
            go.AddComponent<PhoneUIController>();
        }

        private void Awake()
        {
            if (active != null && active != this) { Destroy(gameObject); return; }
            active = this;
            shop = GetComponent<PhoneShopService>();
            if (GetComponent<CustomRadioManager>() == null) gameObject.AddComponent<CustomRadioManager>();
            if (GetComponent<SpotifyRemoteBridge>() == null) gameObject.AddComponent<SpotifyRemoteBridge>();
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                     ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            woodPanel = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            buttonSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_wood_9slice")
                        ?? Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_primary");
            BuildUI();
            ApplySafeArea();
        }

        private void OnDestroy()
        {
            if (active == this) active = null;
        }

        private void ApplySafeArea()
        {
            if (panel == null || phoneTab == null) return;
            Canvas c = panel.GetComponentInParent<Canvas>();
            float scale = c != null && c.scaleFactor > 0 ? c.scaleFactor : 1f;
            Rect safe = Screen.safeArea;
            float right = Mathf.Max(0, Screen.width - safe.xMax) / scale;
            float bottom = Mathf.Max(0, safe.yMin) / scale;
            openOffset = -24f - right;
            bottomOffset = 102f + bottom;
            panel.anchoredPosition = new Vector2(opened ? openOffset : ClosedOffset, bottomOffset);
            phoneTab.anchoredPosition = new Vector2(-24f - right, 22f + bottom);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (panel != null && phoneTab != null) ApplySafeArea();
        }

        private void Update()
        {
            if (panel == null) return;
            float x = opened ? openOffset : ClosedOffset;
            Vector2 pos = panel.anchoredPosition;
            pos.x = Mathf.MoveTowards(pos.x, x, 2000f * Time.unscaledDeltaTime);
            panel.anchoredPosition = pos;

            if (!opened) return;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) { TogglePhone(); return; }
#endif
            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer >= 3f)
            {
                refreshTimer = 0f;
                RefreshBadge();
                if (currentView == View.Paquetes) ShowPaquetes();
            }
        }

        private void BuildUI()
        {
            GameObject canvasObject = NewUIObject("VillaPhone_Canvas", transform);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 220;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            // La scene 02_Restaurant debe conservar su EventSystem; no se crea otro.
            if (EventSystem.current == null)
                Debug.LogWarning("[VillaPhone] No se encontro EventSystem. La interfaz necesita el EventSystem de la escena.");

            phoneTab = NewUIObject("PhoneTab", canvasObject.transform).GetComponent<RectTransform>();
            AnchorBottomRight(phoneTab, 208f, 66f, new Vector2(-24f, 22f));
            Button tabButton = phoneTab.gameObject.AddComponent<Button>();
            Image tabImg = phoneTab.gameObject.AddComponent<Image>();
            ApplyPanelSprite(tabImg, buttonSprite, buttonBrown);
            tabButton.targetGraphic = tabImg;
            tabButton.onClick.AddListener(TogglePhone);
            phoneTabText = AddText(phoneTab, "TELÉFONO", 24, TextAnchor.MiddleCenter, warmCream);

            panel = NewUIObject("SlidingPhonePanel", canvasObject.transform).GetComponent<RectTransform>();
            AnchorBottomRight(panel, PanelWidth, PanelHeight, new Vector2(ClosedOffset, bottomOffset));
            Image bg = panel.gameObject.AddComponent<Image>();
            ApplyPanelSprite(bg, woodPanel, darkBrown);

            // Cabecera
            RectTransform header = NewUIObject("Header", panel).GetComponent<RectTransform>();
            header.anchorMin = new Vector2(0, 1); header.anchorMax = new Vector2(1, 1);
            header.pivot = new Vector2(0.5f, 1);
            header.sizeDelta = new Vector2(-20f, 80f);
            header.anchoredPosition = new Vector2(0, -8f);
            heading = AddText(header, "TELÉFONO", 28, TextAnchor.MiddleCenter, warmCream);
            heading.rectTransform.offsetMin = new Vector2(90, 0);
            heading.rectTransform.offsetMax = new Vector2(-75, 0);
            MakeHeaderButton(header, "‹", -1f, 38f, () => ShowHome());
            MakeHeaderButton(header, "X", 1f, 42f, TogglePhone);

            RectTransform viewport = NewUIObject("ScrollViewport", panel).GetComponent<RectTransform>();
            Stretch(viewport, new Vector2(24, 102), new Vector2(-24, -92));
            viewport.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 35;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = viewport;

            listContent = NewUIObject("ListContent", viewport).GetComponent<RectTransform>();
            listContent.anchorMin = new Vector2(0, 1);
            listContent.anchorMax = new Vector2(1, 1);
            listContent.pivot = new Vector2(0.5f, 1f);
            listContent.anchoredPosition = Vector2.zero;
            listContent.sizeDelta = Vector2.zero;
            VerticalLayoutGroup layout = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.spacing = 12;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            ContentSizeFitter fitter = listContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = listContent;

            RectTransform footer = NewUIObject("StatusFooter", panel).GetComponent<RectTransform>();
            footer.anchorMin = new Vector2(0, 0);
            footer.anchorMax = new Vector2(1, 0);
            footer.pivot = new Vector2(0.5f, 0);
            footer.sizeDelta = new Vector2(-34f, 83f);
            footer.anchoredPosition = new Vector2(0, 8);
            statusText = AddText(footer, "", 18, TextAnchor.MiddleCenter, warmCream);
            statusText.horizontalOverflow = HorizontalWrapMode.Wrap;
            statusText.verticalOverflow = VerticalWrapMode.Truncate;
            RefreshBadge();
            ShowHome();
        }

        private void MakeHeaderButton(RectTransform header, string caption, float side, float offset, UnityAction action)
        {
            RectTransform button = NewUIObject("HeaderButton_" + caption, header).GetComponent<RectTransform>();
            button.anchorMin = button.anchorMax = new Vector2(side < 0 ? 0f : 1f, 0.5f);
            button.pivot = new Vector2(0.5f, 0.5f);
            button.sizeDelta = new Vector2(58, 52);
            button.anchoredPosition = new Vector2(side < 0f ? offset : -offset, 0);
            Image image = button.gameObject.AddComponent<Image>();
            ApplyPanelSprite(image, buttonSprite, buttonBrown);
            Button b = button.gameObject.AddComponent<Button>();
            b.onClick.AddListener(action);
            AddText(button, caption, 32, TextAnchor.MiddleCenter, Color.white);
        }

        private void TogglePhone()
        {
            opened = !opened;
            if (opened) { RefreshBadge(); SetStatus("Bienvenido a tu teléfono de la Villa."); }
        }

        private void RefreshBadge()
        {
            if (phoneTabText == null || shop == null) return;
            int ready = shop.ReadyParcelCount();
            phoneTabText.text = ready > 0 ? "TELÉFONO (" + ready + ")" : "TELÉFONO";
        }

        private void SetStatus(string message) { if (statusText != null) statusText.text = message; }
        private void ClearList()
        {
            if (listContent == null) return;
            for (int i = listContent.childCount - 1; i >= 0; i--)
                Destroy(listContent.GetChild(i).gameObject);
        }

        private void BeginView(View view, string title)
        {
            currentView = view;
            heading.text = title;
            ClearList();
        }

        private void ShowHome()
        {
            BeginView(View.Inicio, "MI TELÉFONO");
            AddInfo("Tu restaurante, tus compras y tus amistades, en un solo lugar.", 96);
            AddListButton("TIENDA EN LÍNEA", () => ShowShop(), 82);
            AddListButton("MIS PAQUETES Y ENVÍOS", () => ShowPaquetes(), 82);
            AddListButton("MÚSICA / YOUTUBE / SPOTIFY", () => ShowMusic(), 82);
            AddListButton("CHAT SOCIAL (LOCAL)", () => ShowChat(), 82);
            AddListButton("MI PERFIL", () => ShowProfile(), 82);
        }

        private void ShowShop()
        {
            BeginView(View.Tienda, "TIENDA EN LÍNEA");
            AddInfo("Compra ingredientes con las monedas de tu partida. Envío directo (+25%) o paquete (+5 monedas, 2 min reales).", 112);
            IReadOnlyList<IngredientSO> products = shop.GetCatalog();
            int level = VillaDelChef.Save.SaveManager.Instance.CurrentSave != null
                ? VillaDelChef.Save.SaveManager.Instance.CurrentSave.level : 1;
            if (products.Count == 0) AddInfo("No hay IngredientSO en Resources/Ingredients.", 90);
            foreach (IngredientSO product in products.Take(60))
            {
                IngredientSO local = product;
                string name = !string.IsNullOrEmpty(local.ingredientName) ? local.ingredientName : local.ingredientID;
                string caption = name + "   " + ChileanCurrency.Format(local.buyPrice);
                if (level < local.unlockLevel) caption += "  (NIVEL " + local.unlockLevel + ")";
                AddListButton(caption, () => ShowProduct(local), 72);
            }
        }

        private void ShowProduct(IngredientSO item)
        {
            if (item == null) { ShowShop(); return; }
            currentView = View.Producto;
            selectedItem = item;
            BeginView(View.Producto, "DETALLE PRODUCTO");
            AddInfo(item.ingredientName + "\n" + item.description + "\nUnidad: " + ChileanCurrency.Format(item.buyPrice), 150);
            AddInfo("Cantidad: " + quantity + " (máx. " + PhoneShopPricing.MaxQuantity + ")", 72);
            AddListButton("-  QUITAR UNA UNIDAD", () => { quantity = Mathf.Max(1, quantity - 1); ShowProduct(item); }, 63);
            AddListButton("+  AGREGAR UNA UNIDAD", () => { quantity = Mathf.Min(PhoneShopPricing.MaxQuantity, quantity + 1); ShowProduct(item); }, 63);
            PhoneShopPricing.TryGetTotal(item.buyPrice, quantity, PhoneDeliveryMode.Directo, out int direct);
            PhoneShopPricing.TryGetTotal(item.buyPrice, quantity, PhoneDeliveryMode.Paquete, out int parcel);
            AddListButton("RECIBIR DIRECTO  " + ChileanCurrency.Format(direct), () => Buy(item, PhoneDeliveryMode.Directo), 78);
            AddListButton("PEDIR PAQUETE  " + ChileanCurrency.Format(parcel), () => Buy(item, PhoneDeliveryMode.Paquete), 78);
            AddListButton("VOLVER A LA TIENDA", () => ShowShop(), 64);
        }

        private void Buy(IngredientSO item, PhoneDeliveryMode delivery)
        {
            bool ok = shop.TryOrder(item, quantity, delivery, out string message);
            SetStatus(message);
            RefreshBadge();
            if (ok) { quantity = 1; ShowPaquetes(); SetStatus(message); }
        }

        private void ShowPaquetes()
        {
            BeginView(View.Paquetes, "MIS PEDIDOS");
            AddInfo("Los paquetes se liberan por tiempo real, incluso con el juego cerrado. También puedes retirarlos en un buzón físico opcional.", 116);
            var orders = shop.GetOrders();
            if (orders.Count == 0) AddInfo("Todavía no tienes pedidos. Compra en la tienda del teléfono.", 112);
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (PhoneShopOrder order in orders.Take(35))
            {
                if (order == null) continue;
                string state;
                if (order.status == PhoneOrderStatus.Entregado) state = "ENTREGADO";
                else if (order.status == PhoneOrderStatus.ListoParaRetirar) state = "PAQUETE LISTO";
                else state = "EN CAMINO - " + Math.Max(0L, order.availableAtUtc - now) + " s";
                string label = order.quantity + " x " + order.itemName + "\n" + state + " · " + ChileanCurrency.Format(order.totalPaid);
                if (order.status == PhoneOrderStatus.ListoParaRetirar)
                {
                    string id = order.orderID;
                    AddListButton(label + "\nABRIR PAQUETE", () =>
                    {
                        bool ok = shop.TryClaim(id, out string result);
                        ShowPaquetes(); SetStatus(result); RefreshBadge();
                    }, 108);
                }
                else AddInfo(label, 96);
            }
            AddListButton("IR A LA TIENDA", () => ShowShop(), 68);
        }

        private void ShowMusic(MusicTab tab = MusicTab.CasonaBGM)
        {
            currentMusicTab = tab;
            BeginView(View.Musica, "SISTEMA DE MÚSICA");

            // Selector de pestaña superior
            AddListButton(tab == MusicTab.CasonaBGM ? "▶ CASONA BGM (OFICIAL)" : "CASONA BGM", () => ShowMusic(MusicTab.CasonaBGM), 55);
            AddListButton(tab == MusicTab.RadioPersonalizada ? "▶ RADIO PERSONALIZADA (GTA)" : "RADIO PERSONALIZADA (GTA)", () => ShowMusic(MusicTab.RadioPersonalizada), 55);
            AddListButton(tab == MusicTab.SpotifyRemoto ? "▶ SPOTIFY REMOTO (CONNECT)" : "SPOTIFY REMOTO (CONNECT)", () => ShowMusic(MusicTab.SpotifyRemoto), 55);

            if (tab == MusicTab.CasonaBGM)
            {
                AddInfo("Música ambiental oficial de la casona elquina gestionada por AudioManager. Se pausa automáticamente si activas la Radio Personalizada.", 115);

                AudioManager audio = AudioManager.Instance;
                bool isPlaying = audio != null && audio.musicSource != null && audio.musicSource.isPlaying;
                string status = isPlaying ? "ESTADO: Reproduciendo música ambiental" : "ESTADO: Música ambiental en pausa";
                AddInfo(status, 65);

                AddListButton(isPlaying ? "PAUSAR MÚSICA DE LA CASONA" : "REANUDAR MÚSICA DE LA CASONA", () =>
                {
                    if (audio != null && audio.musicSource != null)
                    {
                        if (audio.musicSource.isPlaying) audio.musicSource.Pause();
                        else audio.musicSource.UnPause();
                        ShowMusic(MusicTab.CasonaBGM);
                        SetStatus(audio.musicSource.isPlaying ? "Música de la casona reanudada." : "Música de la casona pausada.");
                    }
                    else SetStatus("AudioManager no disponible.");
                }, 75);

                AddBrandedButton("ABRIR YOUTUBE MUSIC (EXTERNO)", "UI/Phone/icon_youtube", () => Application.OpenURL("https://music.youtube.com/"));
            }
            else if (tab == MusicTab.RadioPersonalizada)
            {
                CustomRadioManager radio = CustomRadioManager.Instance ?? GetComponent<CustomRadioManager>();
                if (radio == null)
                {
                    AddInfo("El gestor de Radio Personalizada se está inicializando...", 75);
                    return;
                }

                AddInfo("ESTILO SELF RADIO (GTA): Escucha tus archivos locales (.mp3, .wav, .ogg) sin servidores ni internet. Copia tus canciones a la carpeta de la radio.", 115);

                string radioStatus = radio.IsPlaying 
                    ? "REPRODUCIENDO: " + radio.CurrentTrackTitle 
                    : (radio.TrackCount > 0 ? "RADIO DETENIDA (" + radio.TrackCount + " pistas listas)" : "CARPETA VACÍA (0 pistas encontradas)");
                AddInfo(radioStatus, 70);

                if (radio.TrackCount > 0)
                {
                    AddListButton(radio.IsPlaying ? "PAUSAR RADIO LOCAL" : "REPRODUCIR RADIO LOCAL", () =>
                    {
                        radio.TogglePlayPause();
                        ShowMusic(MusicTab.RadioPersonalizada);
                    }, 70);

                    AddListButton("SIGUIENTE CANCIÓN ▶▶", () =>
                    {
                        radio.NextTrack();
                        ShowMusic(MusicTab.RadioPersonalizada);
                    }, 65);

                    AddListButton("◀◀ CANCIÓN ANTERIOR", () =>
                    {
                        radio.PreviousTrack();
                        ShowMusic(MusicTab.RadioPersonalizada);
                    }, 65);

                    if (radio.IsPlaying)
                    {
                        AddListButton("DETENER RADIO Y RESTAURAR CASONA", () =>
                        {
                            radio.StopRadio();
                            ShowMusic(MusicTab.RadioPersonalizada);
                            SetStatus("Radio detenida. Restaurada música de la casona.");
                        }, 65);
                    }
                }

                AddListButton("📂 ABRIR CARPETA DE MÚSICA (AGREGAR CANCIONES)", () =>
                {
                    radio.OpenMusicFolder();
                    SetStatus("Carpeta abierta en el explorador. Pega tus archivos .mp3/.wav/.ogg.");
                }, 75);

                AddListButton("🔄 REESCANEAR CARPETA DE MÚSICA", () =>
                {
                    radio.ScanTracks();
                    ShowMusic(MusicTab.RadioPersonalizada);
                    SetStatus("Escaneo completo: " + radio.TrackCount + " pistas encontradas.");
                }, 70);

                if (radio.TrackCount > 0)
                {
                    AddInfo("LISTA DE REPRODUCCIÓN (Toca una pista para escucharla):", 55);
                    var tracks = radio.GetTracks();
                    for (int i = 0; i < tracks.Count && i < 20; i++)
                    {
                        int index = i;
                        string prefix = (radio.CurrentIndex == i && radio.IsPlaying) ? "▶ [SONANDO] " : "♪ ";
                        AddListButton(prefix + tracks[i].title, () =>
                        {
                            radio.PlayTrack(index);
                            ShowMusic(MusicTab.RadioPersonalizada);
                        }, 60);
                    }
                }
            }
            else if (tab == MusicTab.SpotifyRemoto)
            {
                SpotifyRemoteBridge bridge = SpotifyRemoteBridge.Instance ?? GetComponent<SpotifyRemoteBridge>();
                if (bridge == null)
                {
                    AddInfo("El puente de Spotify se está inicializando...", 75);
                    return;
                }

                AddInfo("ESTILO SPOTIFY CONNECT / PLAYSTATION: La música suena en tu app oficial de Spotify en segundo plano. El teléfono actúa como control remoto sin extraer audio.", 125);

                string remoteStatus = "ESTADO REMOTO: " + bridge.State + " | " + (bridge.IsPlaying ? "En reproducción" : "En pausa");
                AddInfo(remoteStatus, 65);

                AddBrandedButton("ABRIR APP SPOTIFY (SEGUNDO PLANO)", "UI/Phone/icon_spotify", () =>
                {
                    bridge.LaunchSpotifyApp();
                    ShowMusic(MusicTab.SpotifyRemoto);
                    SetStatus("Abriendo Spotify...");
                });

                AddListButton("CONTROL: PLAY / PAUSAR EN SPOTIFY", () =>
                {
                    bridge.TogglePlayPauseRemote();
                    ShowMusic(MusicTab.SpotifyRemoto);
                    SetStatus("Comando remoto enviado a Spotify.");
                }, 70);

                AddListButton("CONTROL: SIGUIENTE CANCIÓN ▶▶", () =>
                {
                    bridge.NextTrackRemote();
                    ShowMusic(MusicTab.SpotifyRemoto);
                }, 65);

                AddListButton("CONTROL: CANCIÓN ANTERIOR ◀◀", () =>
                {
                    bridge.PreviousTrackRemote();
                    ShowMusic(MusicTab.SpotifyRemoto);
                }, 65);

                string apiInfo = bridge.HasConfiguredCredentials()
                    ? "API Spotify: Client ID configurado (" + bridge.GetClientId() + ")."
                    : "API Spotify: Modo Intent/URI activo. Para SDK nativo con OAuth, ingresa a developer.spotify.com y registra tu Client ID.";
                AddInfo(apiInfo, 105);
            }
        }

        private void ShowChat()
        {
            BeginView(View.Chat, "CHAT SOCIAL");
            AddInfo("ETAPA LOCAL: aquí puedes guardar mensajes de prueba. Nadie más los recibe. Los contactos y el chat en línea llegarán cuando exista un servidor autenticado.", 133);
            var messages = shop.GetLocalMessages();
            foreach (PhoneChatMessage msg in messages.Skip(Math.Max(0, messages.Count - 16)))
            {
                if (msg == null) continue;
                AddInfo(shop.ProfileName + " (local): " + msg.body, 90);
            }
            InputField field = AddInputField("Escribe un mensaje de prueba...", 95);
            AddListButton("GUARDAR MENSAJE LOCAL", () =>
            {
                bool ok = shop.SaveLocalMessage(field.text, out string result);
                ShowChat();
                SetStatus(result);
            }, 84);
        }

        private void ShowProfile()
        {
            BeginView(View.Perfil, "MI PERFIL");
            AddInfo("Nombre del chef: " + shop.ProfileName, 105);
            AddInfo("Saldo: " + (EconomyManager.Instance != null ? EconomyManager.Instance.FormattedCoins : "sin datos"), 105);
            AddInfo("Paquetes listos: " + shop.ReadyParcelCount(), 92);
            AddInfo("Social futuro: avatar, biografía, amigos, solicitudes, privacidad, estados y conversaciones autenticadas.", 150);
        }

        private RectTransform AddRow(string objectName, float height)
        {
            RectTransform row = NewUIObject(objectName, listContent).GetComponent<RectTransform>();
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return row;
        }

        private void AddInfo(string content, float height)
        {
            RectTransform row = AddRow("Info", height);
            Image bg = row.gameObject.AddComponent<Image>();
            ApplyPanelSprite(bg, woodPanel, new Color(0.27f, 0.20f, 0.145f, 0.93f));
            Text label = AddText(row, content, 21, TextAnchor.MiddleLeft, warmCream);
            label.rectTransform.offsetMin = new Vector2(18f, 8f);
            label.rectTransform.offsetMax = new Vector2(-16f, -8f);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void AddListButton(string caption, UnityAction click, float height)
        {
            RectTransform row = AddRow("Action_" + caption, height);
            Image image = row.gameObject.AddComponent<Image>();
            ApplyPanelSprite(image, buttonSprite, buttonBrown);
            Button button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(click);
            Text label = AddText(row, caption, 22, TextAnchor.MiddleCenter, Color.white);
            label.rectTransform.offsetMin = new Vector2(12, 4);
            label.rectTransform.offsetMax = new Vector2(-12, -4);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void AddBrandedButton(string caption, string iconResourcesPath, UnityAction onClick)
        {
            RectTransform row = AddRow("MusicLink_" + caption, 88);
            Image background = row.gameObject.AddComponent<Image>();
            ApplyPanelSprite(background, buttonSprite, buttonBrown);
            Button btn = row.gameObject.AddComponent<Button>();
            btn.targetGraphic = background;
            btn.onClick.AddListener(onClick);
            Sprite brand = Resources.Load<Sprite>(iconResourcesPath);
            if (brand != null)
            {
                RectTransform irt = NewUIObject("OfficialBrandIcon", row).GetComponent<RectTransform>();
                irt.anchorMin = irt.anchorMax = new Vector2(0, 0.5f);
                irt.pivot = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = new Vector2(55, 55);
                irt.anchoredPosition = new Vector2(52, 0);
                Image icon = irt.gameObject.AddComponent<Image>();
                icon.sprite = brand;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }
            Text label = AddText(row, caption, 23, TextAnchor.MiddleLeft, Color.white);
            label.rectTransform.offsetMin = new Vector2(brand != null ? 100 : 24, 4);
            label.rectTransform.offsetMax = new Vector2(-12, -4);
        }

        private InputField AddInputField(string placeholder, float height)
        {
            RectTransform row = AddRow("ChatInput", height);
            Image bg = row.gameObject.AddComponent<Image>();
            bg.color = new Color(0.92f, 0.83f, 0.67f, 1f);
            InputField input = row.gameObject.AddComponent<InputField>();
            Text editable = AddText(row, "", 22, TextAnchor.MiddleLeft, new Color(0.16f, 0.11f, 0.08f, 1f));
            editable.rectTransform.offsetMin = new Vector2(16, 10);
            editable.rectTransform.offsetMax = new Vector2(-16, -10);
            Text hint = AddText(row, placeholder, 20, TextAnchor.MiddleLeft, new Color(0.5f, 0.43f, 0.35f, 0.8f));
            hint.rectTransform.offsetMin = new Vector2(16, 10);
            hint.rectTransform.offsetMax = new Vector2(-16, -10);
            input.textComponent = editable;
            input.placeholder = hint;
            input.characterLimit = 300;
            input.lineType = InputField.LineType.MultiLineNewline;
            return input;
        }

        private static GameObject NewUIObject(string name, Transform parent)
        {
            GameObject child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return child;
        }

        private Text AddText(RectTransform parent, string value, int size, TextAnchor align, Color color)
        {
            RectTransform r = NewUIObject("Label", parent).GetComponent<RectTransform>();
            Stretch(r, Vector2.zero, Vector2.zero);
            Text text = r.gameObject.AddComponent<Text>();
            text.font = uiFont;
            text.text = value;
            text.fontSize = size;
            text.alignment = align;
            text.color = color;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = size;
            text.raycastTarget = false;
            return text;
        }

        private static void ApplyPanelSprite(Image img, Sprite sprite, Color fallbackColor)
        {
            img.color = sprite != null ? Color.white : fallbackColor;
            if (sprite == null) return;
            img.sprite = sprite;
            img.type = sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
        }

        private static void AnchorBottomRight(RectTransform r, float w, float h, Vector2 pos)
        {
            r.anchorMin = r.anchorMax = new Vector2(1f, 0f);
            r.pivot = new Vector2(1f, 0f);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = pos;
        }

        private static void Stretch(RectTransform r, Vector2 min, Vector2 max)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = min;
            r.offsetMax = max;
        }
    }
}
