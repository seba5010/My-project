using System;
using UnityEngine;
using VillaDelChef.Network.Protocol;
using VillaDelChef.Save;

namespace VillaDelChef.Network.Modes
{
    public enum RecipeTradeState
    {
        Idle,
        ChoosingOffers,
        ReadyToConfirm,
        Completed,
        Cancelled
    }

    /// <summary>
    /// Controlador del modo de Intercambio de Recetas (GDD Sección 22.5 y 33).
    /// Permite a dos jugadores compartir o intercambiar recetas dominadas de manera segura y atómica.
    /// Nunca retira la receta del inventario del jugador emisor (preserva el dominio previo).
    /// </summary>
    public class RecipeTradingController : MonoBehaviour
    {
        public static RecipeTradingController Instance { get; private set; }

        public RecipeTradeState State { get; private set; } = RecipeTradeState.Idle;

        public string LocalOfferedRecipeId { get; private set; } = "";
        public bool LocalConfirmed { get; private set; }

        public string OpponentOfferedRecipeId { get; private set; } = "";
        public bool OpponentConfirmed { get; private set; }

        public event Action<string, string> OnOffersUpdated; // localRecipe, oppRecipe
        public event Action<bool, bool> OnConfirmationsUpdated; // localConf, oppConf
        public event Action<string> OnTradeCompleted; // receivedRecipeId
        public event Action<string> OnTradeCancelled; // reason

        private Action<NetworkPacket> _packetSender;
        private string _tradeId = "";

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void Initialize(Action<NetworkPacket> packetSender)
        {
            _packetSender = packetSender;
            ResetTrade();
        }

        public void StartTradeSession()
        {
            ResetTrade();
            _tradeId = Guid.NewGuid().ToString().Substring(0, 8);
            State = RecipeTradeState.ChoosingOffers;
            Debug.Log($"[RecipeTradingController] Sesión de intercambio iniciada (ID: {_tradeId})");
        }

        public void ResetTrade()
        {
            State = RecipeTradeState.Idle;
            LocalOfferedRecipeId = "";
            LocalConfirmed = false;
            OpponentOfferedRecipeId = "";
            OpponentConfirmed = false;
            _tradeId = "";
        }

        public void OfferRecipe(string recipeId)
        {
            if (State != RecipeTradeState.ChoosingOffers && State != RecipeTradeState.ReadyToConfirm) return;

            LocalOfferedRecipeId = recipeId;
            LocalConfirmed = false; // Resetear confirmación al cambiar oferta
            OpponentConfirmed = false;

            OnOffersUpdated?.Invoke(LocalOfferedRecipeId, OpponentOfferedRecipeId);
            OnConfirmationsUpdated?.Invoke(LocalConfirmed, OpponentConfirmed);

            SendTradeOfferPacket();
        }

        public void ConfirmTrade()
        {
            if (string.IsNullOrEmpty(LocalOfferedRecipeId) || string.IsNullOrEmpty(OpponentOfferedRecipeId))
            {
                Debug.LogWarning("[RecipeTradingController] No se puede confirmar: ambas partes deben seleccionar una receta.");
                return;
            }

            LocalConfirmed = true;
            OnConfirmationsUpdated?.Invoke(LocalConfirmed, OpponentConfirmed);

            SendTradeConfirmPacket();

            CheckAndExecuteTrade();
        }

        public void CancelTrade(string reason = "Intercambio cancelado por el usuario")
        {
            State = RecipeTradeState.Cancelled;
            if (_packetSender != null)
            {
                var payload = new RecipeTradePayload
                {
                    tradeId = _tradeId,
                    isCancelled = true
                };
                _packetSender(new NetworkPacket(NetworkPacketType.RecipeTradeConfirm, "Local", payload));
            }

            OnTradeCancelled?.Invoke(reason);
            ResetTrade();
        }

        public void ApplyTradeOfferFromNetwork(RecipeTradePayload payload)
        {
            if (payload == null) return;

            if (payload.isCancelled)
            {
                CancelTrade("El otro jugador canceló el intercambio.");
                return;
            }

            OpponentOfferedRecipeId = payload.offeredRecipeId;
            OpponentConfirmed = payload.isConfirmed;

            State = (!string.IsNullOrEmpty(LocalOfferedRecipeId) && !string.IsNullOrEmpty(OpponentOfferedRecipeId))
                ? RecipeTradeState.ReadyToConfirm
                : RecipeTradeState.ChoosingOffers;

            OnOffersUpdated?.Invoke(LocalOfferedRecipeId, OpponentOfferedRecipeId);
            OnConfirmationsUpdated?.Invoke(LocalConfirmed, OpponentConfirmed);

            CheckAndExecuteTrade();
        }

        private void CheckAndExecuteTrade()
        {
            if (LocalConfirmed && OpponentConfirmed && State != RecipeTradeState.Completed)
            {
                ExecuteTradeSuccess();
            }
        }

        private void ExecuteTradeSuccess()
        {
            State = RecipeTradeState.Completed;

            // Desbloquear atómicamente la receta del oponente en el save del jugador
            string receivedRecipe = OpponentOfferedRecipeId;
            if (!string.IsNullOrEmpty(receivedRecipe))
            {
                if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
                {
                    var save = SaveManager.Instance.CurrentSave;
                    if (save.unlockedRecipes == null)
                    {
                        save.unlockedRecipes = new System.Collections.Generic.List<string>();
                    }

                    if (!save.unlockedRecipes.Contains(receivedRecipe))
                    {
                        save.unlockedRecipes.Add(receivedRecipe);
                        SaveManager.Instance.SaveGame();
                    }
                }
            }

            OnTradeCompleted?.Invoke(receivedRecipe);
            Debug.Log($"[RecipeTradingController] ¡Intercambio exitoso! Receta recibida y desbloqueada: '{receivedRecipe}'");
        }

        private void SendTradeOfferPacket()
        {
            if (_packetSender == null) return;

            var payload = new RecipeTradePayload
            {
                tradeId = _tradeId,
                offeredRecipeId = LocalOfferedRecipeId,
                isConfirmed = LocalConfirmed,
                isCancelled = false
            };

            _packetSender(new NetworkPacket(NetworkPacketType.RecipeTradeOffer, "Local", payload));
        }

        private void SendTradeConfirmPacket()
        {
            if (_packetSender == null) return;

            var payload = new RecipeTradePayload
            {
                tradeId = _tradeId,
                offeredRecipeId = LocalOfferedRecipeId,
                isConfirmed = LocalConfirmed,
                isCancelled = false
            };

            _packetSender(new NetworkPacket(NetworkPacketType.RecipeTradeConfirm, "Local", payload));
        }
    }
}
