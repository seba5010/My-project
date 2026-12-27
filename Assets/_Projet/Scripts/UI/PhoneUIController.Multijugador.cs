using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Network;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Transport;
using VillaDelChef.Social;
using VillaDelChef.UI.MainMenu;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.UI
{
    public partial class PhoneUIController
    {
        public void ShowMultijugador()
        {
            BeginScreen(View.Multijugador, "MULTIJUGADOR");

            if (BackendConfig.HayServidor)
            {
                int unread = SocialClient.ExistingInstance != null ? SocialClient.ExistingInstance.TotalNoLeidos : 0;
                string desc = unread > 0
                    ? $"Tienes {unread} aviso{(unread == 1 ? "" : "s")} sin leer. Escribe, llama o agrega otros chefs."
                    : "Agrega otros chefs con su código, chatea y llama por voz.";
                AddMultiplayerActionCard("AmigosCard", "AMIGOS", desc,
                    unread > 0 ? $"ABRIR AMIGOS ({unread})" : "ABRIR AMIGOS",
                    EmeraldGreen, ShowAmigos);
            }

            MultiplayerManager mgr = MultiplayerManager.Instance;
            bool connected = mgr != null && mgr.IsConnected;
            string roleLabel = mgr != null ? GetMultiplayerRoleLabel(mgr.Role) : "Sin sesión";
            string modeLabel = mgr != null ? GetMultiplayerModeLabel(mgr.ActiveMode) : "Individual";

            // 1. Estado de conexión actual
            RectTransform statusCard = AddCard("MpStatusCard", 108, ScreenCreamColor);
            VerticalLayoutGroup svlg = statusCard.gameObject.AddComponent<VerticalLayoutGroup>();
            svlg.padding = new RectOffset(14, 14, 10, 10);
            svlg.spacing = 4;
            svlg.childControlWidth = true;
            svlg.childControlHeight = true;
            svlg.childForceExpandWidth = true;
            svlg.childForceExpandHeight = false;

            string connState = connected ? "<color=#2E7D32><b>jugando con otro chef</b></color>" : "<color=#7A5533>sin sala abierta</color>";
            AddLabel(statusCard, $"Estado: {connState}", 17, TextAnchor.MiddleLeft, DarkText, true, 24);
            AddLabel(statusCard, $"{roleLabel}  |  Modo: {modeLabel}", 14, TextAnchor.MiddleLeft, MutedText, false, 22);
            AddLabel(statusCard, $"Modo Chef VS Chef: {(ChefVsChefController.IsVsModeUnlocked ? "Disponible (prueba)" : "Próximamente")}",
                14, TextAnchor.MiddleLeft, GoldenTitle, true, 22);

            // 2. Botón principal para abrir el Lobby P2P completo
            AddMultiplayerActionCard("LobbyCard", "Jugar con otro chef",
                "Crea una sala por internet y pasa el código, o jueguen en el mismo Wi-Fi.",
                "ABRIR SALAS", new Color(0.22f, 0.48f, 0.68f), () =>
                {
                    ClosePhone();
                    MultiplayerLobbyUI.ShowLobby();
                });

            // 3. Modos dedicados con acceso directo
            AddMultiplayerActionCard("CoopCard", "Modo cooperativo",
                "Cocina junto a otro chef en el mismo restaurante.",
                "PANEL COOPERATIVO", new Color(0.20f, 0.50f, 0.28f), () =>
                {
                    ClosePhone();
                    CoopSessionHUD.ShowHUD();
                });

            AddMultiplayerActionCard("TradeCard", "Intercambio de Recetas",
                "Propón tus recetas desbloqueadas e intercámbialas con otro chef.",
                "ABRIR INTERCAMBIO", new Color(0.42f, 0.26f, 0.58f), () =>
                {
                    ClosePhone();
                    RecipeTradingUI.ShowTradingModal();
                });

            if (!ChefVsChefController.CanPlaytestVs)
            {
                AddMultiplayerActionCard("VsCard", "Chef VS Chef",
                    "Próximamente", null, default, null);
                return;
            }

            AddMultiplayerActionCard("VsCard", "Chef VS Chef",
                ChefVsChefController.IsVsModeUnlocked
                    ? "Junta 3 platillos y vende más que tu rival. Si empatan, ¡a los puños!"
                    : "Se habilitará en una actualización futura.",
                ChefVsChefController.IsVsModeUnlocked ? "PRACTICAR" : "ACTIVAR PRUEBA VS",
                new Color(0.62f, 0.24f, 0.22f), () =>
                {
                    if (!ChefVsChefController.IsVsModeUnlocked)
                    {
                        ChefVsChefController.QaPlaytestUnlockEnabled = true;
                        ShowMultijugador();
                        return;
                    }
                    ClosePhone();
                    ElegirModoVsUI.Abrir("¿CÓMO QUIERES JUGAR?", modo => Junta3UI.Practicar(modo));
                });
        }

        private void AddMultiplayerActionCard(string name, string title, string desc, string btnLabel,
            Color btnColor, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform card = AddCard(name, onClick == null ? 90 : 132, ScreenCreamColor);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 10, 10);
            vlg.spacing = 6;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            AddLabel(card, title, 16, TextAnchor.MiddleLeft, DarkText, true, 24);
            Text descTxt = AddLabel(card, desc, 13, TextAnchor.UpperLeft, MutedText, false, 36);
            descTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (onClick == null) return;

            RectTransform btnRt = NewUIObject(name + "_Btn", card).GetComponent<RectTransform>();
            LayoutElement ble = btnRt.gameObject.AddComponent<LayoutElement>();
            ble.minHeight = ble.preferredHeight = 36f;

            Image bImg = btnRt.gameObject.AddComponent<Image>();
            EnsureTouchHeight(bImg, ble.minHeight);
            bImg.sprite = LoadSprite("UI/Buttons/ui_button_secondary_9slice");
            if (bImg.sprite != null) bImg.type = Image.Type.Sliced;
            bImg.color = btnColor;

            Button btn = btnRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bImg;
            ApplyButtonColors(btn);
            btn.onClick.AddListener(onClick);
            btnRt.gameObject.AddComponent<JuicyButton>().Configure(1.03f, 0.96f, true);

            Text lbl = AddFullText(btnRt, btnLabel, 14, TextAnchor.MiddleCenter, Color.white, true);
            lbl.raycastTarget = false;
        }

        private void ClosePhone()
        {
            if (opened)
            {
                TogglePhone();
            }
        }

        private static string GetMultiplayerRoleLabel(NetworkRole role)
        {
            switch (role)
            {
                case NetworkRole.Host: return "Anfitrión";
                case NetworkRole.Client: return "Invitado";
                default: return "Sin sesión";
            }
        }

        private static string GetMultiplayerModeLabel(MultiplayerGameMode mode)
        {
            switch (mode)
            {
                case MultiplayerGameMode.Coop: return "Cooperativo";
                case MultiplayerGameMode.ChefVsChef: return "Chef VS Chef";
                case MultiplayerGameMode.RecipeTrading: return "Intercambio de recetas";
                default: return "Individual";
            }
        }
    }
}
