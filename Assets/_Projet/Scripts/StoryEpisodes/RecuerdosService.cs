using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Narrative;
using VillaDelChef.Narrative.V8;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.StoryEpisodes
{
    public struct RecuerdoVistoResumen
    {
        public string id;
        public string titulo;
        public int dia;
        public string fraseFinal;
    }

    /// <summary>
    /// Servicio independiente de Recuerdos (HISTORIAS_232).
    /// Revisa cada 2 segundos en 02_Restaurant si corresponde mostrar un recuerdo,
    /// aplica efectos de las opciones A/B y persiste en SaveData_Recuerdos.
    /// </summary>
    public class RecuerdosService : MonoBehaviour
    {
        public static RecuerdosService Instance { get; private set; }

        public const float CheckIntervalSeconds = 2f;
        public const int MinDayToTrigger = 3;
        public const string RestaurantSceneName = "02_Restaurant";
        public const float MicrowaveStorySeconds = 6f;

        private float _checkTimer;
        private int _lastDismissedDayInSession = -1;
        private RecuerdoDefinicion _activeRecuerdo;
        private CustomerController _activeTargetCustomer;
        private CustomerPartyController _activeTargetParty;
        private bool _microwaveHeatingInProgress;
        private MicrowaveStation _activeMicrowaveStation;
        private Coroutine _activeMicrowaveRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            Instance = this;
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            AbortMicrowaveStoryReheat();
            if (Instance == this) Instance = null;
        }

        private void OnActiveSceneChanged(Scene previousScene, Scene nextScene)
        {
            if (_microwaveHeatingInProgress)
            {
                AbortMicrowaveStoryReheat();
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            _checkTimer += Time.deltaTime;
            if (_checkTimer < CheckIntervalSeconds) return;
            _checkTimer = 0f;
            EvaluarAhora();
        }

        public bool EvaluarAhora(string sceneNameOverride = null)
        {
            string sceneName = sceneNameOverride ?? SceneManager.GetActiveScene().name;
            if (!string.Equals(sceneName, RestaurantSceneName, StringComparison.OrdinalIgnoreCase))
                return false;

            if (TutorialManager.IsTutorialInProgress || TutorialManager.IsAwaitingAcknowledge)
                return false;

            if (IsAnyBlockingWindowOpen())
                return false;

            if (_activeRecuerdo != null)
            {
                if (RecuerdoCardUI.Instance != null && RecuerdoCardUI.Instance.IsVisible)
                    return false;

                OnCardTimeout();
            }

            if (RecuerdoCardUI.Instance != null && RecuerdoCardUI.Instance.IsVisible)
                return false;

            SaveData save = GetSaveData();
            if (save == null) return false;
            EnsureSaveLists(save);

            int currentDay = GetCurrentDay(save);
            if (currentDay < MinDayToTrigger)
                return false;

            if (save.ultimoRecuerdoDia >= currentDay || _lastDismissedDayInSession == currentDay)
                return false;

            IReadOnlyList<RecuerdoDefinicion> todas = RecuerdosDefiniciones.ObtenerTodas();
            for (int i = 0; i < todas.Count; i++)
            {
                RecuerdoDefinicion def = todas[i];
                if (def == null || YaFueVisto(save, def.id)) continue;

                if (def.esDeCiudad && !CityAccessConfig.IsCityAccessAllowed(out _))
                    continue;

                if (!string.IsNullOrEmpty(def.recetaRequeridaId) && !RecipeExists(def.recetaRequeridaId))
                    continue;

                if (!TryMatchTrigger(def, out CustomerController targetCustomer, out CustomerPartyController targetParty))
                    continue;

                ActivarRecuerdo(def, targetCustomer, targetParty, currentDay);
                return true;
            }

            return false;
        }

        private void ActivarRecuerdo(RecuerdoDefinicion def, CustomerController targetCustomer, CustomerPartyController targetParty, int currentDay)
        {
            _activeRecuerdo = def;
            _activeTargetCustomer = targetCustomer;
            _activeTargetParty = targetParty;

            if (def.llegaPorTelefono && VillageMessageService.Instance != null)
            {
                VillageMessageService.Instance.QueueMessage(new VillageMessage
                {
                    messageId = $"msg_recuerdo_{def.id}_day{currentDay}",
                    senderFictionalName = "Seba",
                    senderRole = SenderRole.Friend,
                    text = "Quiero mis palitos, de pollo.",
                    triggerCondition = def.id,
                    dayGenerated = currentDay,
                    isRead = false
                });
            }

            RecuerdoCardUI card = RecuerdoCardUI.EnsureInstalled();
            if (card != null)
            {
                card.Mostrar(def, opcion => ElegirOpcion(opcion), OnCardTimeout);
            }
        }

        public void ElegirOpcion(string opcion)
        {
            if (_activeRecuerdo == null) return;
            RecuerdoDefinicion def = _activeRecuerdo;
            CustomerController targetCustomer = _activeTargetCustomer;
            CustomerPartyController targetParty = _activeTargetParty;

            _activeRecuerdo = null;
            _activeTargetCustomer = null;
            _activeTargetParty = null;

            string normOpcion = string.Equals(opcion, "B", StringComparison.OrdinalIgnoreCase) ? "B" : "A";
            AplicarEfecto(def, normOpcion, targetCustomer, targetParty);

            SaveData save = GetSaveData();
            int currentDay = GetCurrentDay(save);
            if (save != null)
            {
                EnsureSaveLists(save);
                if (!YaFueVisto(save, def.id))
                {
                    save.recuerdosVistos.Add(new RecuerdoVistoEntry
                    {
                        id = def.id,
                        opcion = normOpcion,
                        dia = currentDay
                    });
                }
                save.ultimoRecuerdoDia = currentDay;
                SaveManager.ExistingInstance?.MarkDirty();
                SaveManager.ExistingInstance?.RequestSaveSoon("recuerdo_visto");
            }
        }

        private void OnCardTimeout()
        {
            if (_activeRecuerdo == null) return;
            _activeRecuerdo = null;
            _activeTargetCustomer = null;
            _activeTargetParty = null;
            _lastDismissedDayInSession = GetCurrentDay(GetSaveData());
        }

        public void AplicarEfecto(RecuerdoDefinicion def, string opcion, CustomerController targetCustomer, CustomerPartyController targetParty)
        {
            if (def == null) return;
            bool isA = !string.Equals(opcion, "B", StringComparison.OrdinalIgnoreCase);

            switch (def.id)
            {
                case "rec_v2_1":
                    if (isA)
                    {
                        if (targetCustomer != null) targetCustomer.SetRecuerdoPatienceMultiplier(0.5f);
                        ModifyAffinityForSpeaker(RecuerdoSpeaker.Zapallo, 3);
                    }
                    else
                    {
                        if (targetCustomer != null) targetCustomer.RestorePatienceSeconds(25f);
                        CustomerController other = FindOtherWaitingCustomer(targetCustomer);
                        if (other != null) other.ReducePatienceSecondsWithFloor(10f, 15f);
                    }
                    break;

                case "rec_v2_2":
                    if (isA)
                    {
                        ModifyAffinityForSpeaker(RecuerdoSpeaker.Seba, 4);
                        SaveData save = GetSaveData();
                        if (save != null)
                        {
                            save.recuerdoMicroondasPendiente = true;
                            SaveManager.ExistingInstance?.MarkDirty();
                        }
                        if (Application.isPlaying)
                        {
                            HUDController.NotifyPlayer("Objetivo: Toca el microondas para recalentar el almuerzo (6 s).", 6f);
                        }
                    }
                    else
                    {
                        EconomyManager.Instance?.ModifyReputation(1);
                        ModifyAffinityForSpeaker(RecuerdoSpeaker.Seba, -1);
                    }
                    break;

                case "rec_v2_6":
                    if (isA)
                    {
                        ApplyGroupAffinityBonus(targetParty, 2);
                    }
                    else
                    {
                        ApplyGroupPatienceBonus(targetParty, 0.10f);
                    }
                    break;

                case "rec_v2_7":
                    if (isA)
                    {
                        SaveData save = GetSaveData();
                        if (save != null)
                        {
                            int currentDay = GetCurrentDay(save);
                            save.recuerdoPalitosLimiteDia = currentDay + 2;
                            save.recuerdoPalitosEntregado = false;
                            SaveManager.ExistingInstance?.MarkDirty();
                        }
                    }
                    else
                    {
                        RecipeSO alt = FindAnyAvailablePreparedDish();
                        int delta = (alt != null && IsPreferredAlternative(alt)) ? 3 : 1;
                        ModifyAffinityForSpeaker(RecuerdoSpeaker.Seba, delta);
                    }
                    break;
            }
        }

        public bool TryTriggerMicrowaveStoryReheat(MicrowaveStation station)
        {
            SaveData save = GetSaveData();
            if (save == null || !save.recuerdoMicroondasPendiente || _microwaveHeatingInProgress || station == null)
                return false;

            if (station.isOperating)
                return false;

            var adapter = station.GetComponent<ApplianceWorkstation>();
            if (adapter != null && adapter.State != StationState.Idle)
                return false;

            _microwaveHeatingInProgress = true;
            _activeMicrowaveStation = station;
            SetMicrowaveOccupiedState(station, true, 0f);

            if (Application.isPlaying)
            {
                string startScene = SceneManager.GetActiveScene().name;
                _activeMicrowaveRoutine = StartCoroutine(MicrowaveStoryRoutine(station, save, startScene));
            }
            else
            {
                SetMicrowaveOccupiedState(station, false, 0f);
                _activeMicrowaveStation = null;
                CompleteMicrowaveStoryReheat(save);
            }
            return true;
        }

        public void AbortMicrowaveStoryReheat()
        {
            if (_activeMicrowaveRoutine != null)
            {
                StopCoroutine(_activeMicrowaveRoutine);
                _activeMicrowaveRoutine = null;
            }
            SetMicrowaveOccupiedState(_activeMicrowaveStation, false, 0f);
            _activeMicrowaveStation = null;
            _microwaveHeatingInProgress = false;
        }

        private static void SetMicrowaveOccupiedState(MicrowaveStation station, bool occupied, float progress)
        {
            if (station == null) return;
            station.isOperating = occupied;
            station.operationProgress = occupied ? Mathf.Clamp01(progress) : 0f;
            if (station.runningFX != null)
            {
                if (occupied) station.EnsureRunningFXBehindStation();
                if (station.runningFX.activeSelf != occupied)
                    station.runningFX.SetActive(occupied);
            }
        }

        private IEnumerator MicrowaveStoryRoutine(MicrowaveStation station, SaveData save, string startScene)
        {
            FloatingTextManager.Instance?.Show("Recalentando almuerzo (6 s)...", station.transform.position + Vector3.up, Color.yellow);
            float elapsed = 0f;
            while (elapsed < MicrowaveStorySeconds)
            {
                if (station == null || !string.Equals(SceneManager.GetActiveScene().name, startScene, StringComparison.OrdinalIgnoreCase))
                {
                    AbortMicrowaveStoryReheat();
                    yield break;
                }
                SetMicrowaveOccupiedState(station, true, elapsed / MicrowaveStorySeconds);
                yield return null;
                elapsed += Time.deltaTime;
            }

            if (station == null || !string.Equals(SceneManager.GetActiveScene().name, startScene, StringComparison.OrdinalIgnoreCase))
            {
                AbortMicrowaveStoryReheat();
                yield break;
            }

            SetMicrowaveOccupiedState(station, false, 0f);
            _activeMicrowaveStation = null;
            _activeMicrowaveRoutine = null;
            CompleteMicrowaveStoryReheat(save);
        }

        private void CompleteMicrowaveStoryReheat(SaveData save)
        {
            _microwaveHeatingInProgress = false;
            if (save != null)
            {
                save.recuerdoMicroondasPendiente = false;
                SaveManager.ExistingInstance?.MarkDirty();
            }
            if (Application.isPlaying)
            {
                HUDController.NotifyPlayer("Recalentar en el microondas devuelve el vapor y el sabor a tus platos guardados.", 6f);
            }
        }

        public static bool IsPalitosDeliveryPending(SaveData save = null, int? dayOverride = null)
        {
            save ??= GetSaveDataStatic();
            if (save == null || save.recuerdoPalitosEntregado || save.recuerdoPalitosLimiteDia <= 0)
                return false;
            int day = dayOverride ?? GetCurrentDay(save);
            return day <= save.recuerdoPalitosLimiteDia;
        }

        public static bool TryDeliverPalitosFromPhone()
        {
            SaveData save = GetSaveDataStatic();
            if (!IsPalitosDeliveryPending(save)) return false;
            if (!ConsumePreparedDishById("rec_palitos_pollo")) return false;

            save.recuerdoPalitosEntregado = true;
            save.recuerdoPalitosLimiteDia = 0;
            EconomyManager.Instance?.ModifyReputation(2);
            SaveManager.ExistingInstance?.MarkDirty();
            SaveManager.ExistingInstance?.RequestSaveSoon("recuerdo_palitos_entregado");
            return true;
        }

        public static List<RecuerdoVistoResumen> GetRecuerdosVistosParaUI(SaveData save = null)
        {
            var lista = new List<RecuerdoVistoResumen>();
            save ??= GetSaveDataStatic();
            if (save == null || save.recuerdosVistos == null) return lista;

            for (int i = 0; i < save.recuerdosVistos.Count; i++)
            {
                RecuerdoVistoEntry entry = save.recuerdosVistos[i];
                if (entry == null || string.IsNullOrEmpty(entry.id)) continue;
                RecuerdoDefinicion def = RecuerdosDefiniciones.ObtenerPorId(entry.id);
                if (def == null) continue;
                string frase = string.Equals(entry.opcion, "B", StringComparison.OrdinalIgnoreCase)
                    ? def.fraseFinalB
                    : def.fraseFinalA;
                lista.Add(new RecuerdoVistoResumen
                {
                    id = def.id,
                    titulo = def.titulo,
                    dia = entry.dia,
                    fraseFinal = frase
                });
            }
            return lista;
        }

        public static void ResolveAffinityPair(RecuerdoSpeaker targetSpeaker, out string idA, out string idB)
        {
            string rawPlayer = V8IdentityResolver.PlayerCharacterId;
            if (string.IsNullOrEmpty(rawPlayer))
            {
                rawPlayer = SaveManager.ExistingInstance?.CurrentSave?.selectedPlayerCharacterID;
            }
            string playerId = V8IdentityResolver.NormalizeId(rawPlayer);
            if (string.IsNullOrEmpty(playerId)) playerId = "alex";

            if (playerId == "seba" || playerId == "sebas")
            {
                idA = "seba";
                idB = "sebas";
                return;
            }

            idA = playerId;
            idB = RecuerdosDefiniciones.SpeakerCharacterId(targetSpeaker);
        }

        private static void ModifyAffinityForSpeaker(RecuerdoSpeaker speaker, int delta)
        {
            if (CharacterAffinityService.Instance == null || delta == 0) return;
            ResolveAffinityPair(speaker, out string idA, out string idB);
            CharacterAffinityService.Instance.ModifyAffinity(idA, idB, delta);
        }

        private static void ApplyGroupAffinityBonus(CustomerPartyController party, int delta)
        {
            if (CharacterAffinityService.Instance == null || party == null || party.members == null) return;
            for (int i = 0; i < party.members.Count; i++)
            {
                var mA = party.members[i];
                string idA = mA?.characterAppearance?.characterID;
                if (string.IsNullOrEmpty(idA)) continue;

                for (int j = i + 1; j < party.members.Count; j++)
                {
                    var mB = party.members[j];
                    string idB = mB?.characterAppearance?.characterID;
                    if (string.IsNullOrEmpty(idB)) continue;
                    CharacterAffinityService.Instance.ModifyAffinity(idA, idB, delta);
                }
            }
        }

        private static void ApplyGroupPatienceBonus(CustomerPartyController party, float pct)
        {
            if (party == null || party.members == null || pct <= 0f) return;
            for (int i = 0; i < party.members.Count; i++)
            {
                CustomerController member = party.members[i];
                if (member == null || member.maxPatience <= 0f) continue;
                float extra = member.maxPatience * pct;
                member.maxPatience += extra;
                member.currentPatience = Mathf.Min(member.maxPatience, member.currentPatience + extra);
            }
        }

        private static bool TryMatchTrigger(RecuerdoDefinicion def, out CustomerController targetCustomer, out CustomerPartyController targetParty)
        {
            targetCustomer = null;
            targetParty = null;

            if (def.requiereClienteCompleto)
            {
                targetCustomer = FindWaitingCompletoCustomer();
                return targetCustomer != null;
            }

            if (def.requiereMicroondas)
            {
                return FindAnyObjectByType<MicrowaveStation>(FindObjectsInactive.Exclude) != null;
            }

            if (def.requiereMesaGrupo3)
            {
                targetParty = FindActiveGroup3Party();
                return targetParty != null;
            }

            return true;
        }

        private static CustomerController FindWaitingCompletoCustomer()
        {
            CustomerController[] customers = FindObjectsByType<CustomerController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < customers.Length; i++)
            {
                CustomerController c = customers[i];
                if (c == null || c.currentState != CustomerState.WaitingForFood) continue;
                if (c.orderedDish == null || c.orderedDish.recipeID != "rec_completo_italiano") continue;
                if (c.maxPatience <= 0f || (c.currentPatience / c.maxPatience) >= 0.55f) continue;
                return c;
            }
            return null;
        }

        private static CustomerController FindOtherWaitingCustomer(CustomerController exclude)
        {
            CustomerController[] customers = FindObjectsByType<CustomerController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < customers.Length; i++)
            {
                CustomerController c = customers[i];
                if (c == null || c == exclude || c.currentState != CustomerState.WaitingForFood) continue;
                return c;
            }
            return null;
        }

        private static CustomerPartyController FindActiveGroup3Party()
        {
            CustomerPartyController[] parties = FindObjectsByType<CustomerPartyController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < parties.Length; i++)
            {
                CustomerPartyController p = parties[i];
                if (p != null && !p.hasFinishedEating && p.PartySize >= 3)
                    return p;
            }
            return null;
        }

        private static bool RecipeExists(string recipeId)
        {
            if (string.IsNullOrEmpty(recipeId)) return false;
            if (RecipeManager.Instance != null && RecipeManager.Instance.GetRecipeByID(recipeId) != null)
                return true;
            return Resources.Load<RecipeSO>($"Recipes/{recipeId}") != null;
        }

        private static RecipeSO FindAnyAvailablePreparedDish()
        {
            if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.readyDishes != null)
            {
                for (int i = 0; i < DeliveryCounter.Instance.readyDishes.Count; i++)
                {
                    DishInstance d = DeliveryCounter.Instance.readyDishes[i];
                    if (d != null && d.recipeData != null) return d.recipeData;
                }
            }

            if (PreservationManager.Instance != null)
            {
                var stored = PreservationManager.Instance.GetStoredDishes();
                for (int i = 0; i < stored.Count; i++)
                {
                    var entry = stored[i];
                    if (entry == null || string.IsNullOrEmpty(entry.recipeID)) continue;
                    RecipeSO r = Resources.Load<RecipeSO>($"Recipes/{entry.recipeID}");
                    if (r != null) return r;
                }
            }

            return null;
        }

        private static bool IsPreferredAlternative(RecipeSO recipe)
        {
            if (recipe == null) return false;
            string id = (recipe.recipeID ?? string.Empty).ToLowerInvariant();
            string name = (recipe.recipeName ?? string.Empty).ToLowerInvariant();
            return id.Contains("frit") || id.Contains("sandwich") || id.Contains("completo") ||
                   id.Contains("churrasco") || id.Contains("empanada") || id.Contains("sopaipilla") ||
                   name.Contains("frit") || name.Contains("sándwich") || name.Contains("sandwich") ||
                   name.Contains("completo") || name.Contains("churrasco");
        }

        private static bool ConsumePreparedDishById(string recipeId)
        {
            if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.readyDishes != null)
            {
                for (int i = 0; i < DeliveryCounter.Instance.readyDishes.Count; i++)
                {
                    DishInstance d = DeliveryCounter.Instance.readyDishes[i];
                    if (d != null && !d.isReserved && d.recipeData != null && d.recipeData.recipeID == recipeId)
                    {
                        return DeliveryCounter.Instance.DiscardDish(d);
                    }
                }
            }

            if (InventoryManager.Instance != null && InventoryManager.Instance.GetItemCount(recipeId) > 0)
            {
                return InventoryManager.Instance.RemoveItem(recipeId, 1);
            }

            if (PreservationManager.Instance != null)
            {
                IReadOnlyList<StoredPreparedDishEntry> stored = PreservationManager.Instance.GetStoredDishes();
                if (stored != null)
                {
                    for (int i = 0; i < stored.Count; i++)
                    {
                        StoredPreparedDishEntry entry = stored[i];
                        if (entry != null &&
                            entry.recipeID == recipeId &&
                            entry.preservationState != PreparedDishState.Expired &&
                            PreservationManager.Instance.TryTakeStoredDishForProduction(entry.storageID, out _))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool IsAnyBlockingWindowOpen()
        {
            return UIInputFocusGuard.IsModalBlockingWorld ||
                   UIInputFocusGuard.IsPhoneBlockingWorld ||
                   UIInputFocusGuard.KitchenBlocksInput ||
                   UIInputFocusGuard.IsBuildModeActive;
        }

        private static bool YaFueVisto(SaveData save, string id)
        {
            if (save == null || save.recuerdosVistos == null || string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < save.recuerdosVistos.Count; i++)
            {
                if (save.recuerdosVistos[i] != null && save.recuerdosVistos[i].id == id)
                    return true;
            }
            return false;
        }

        private static void EnsureSaveLists(SaveData save)
        {
            if (save != null && save.recuerdosVistos == null)
                save.recuerdosVistos = new List<RecuerdoVistoEntry>();
        }

        private SaveData GetSaveData() => GetSaveDataStatic();

        private static SaveData GetSaveDataStatic()
        {
            SaveManager mgr = SaveManager.ExistingInstance ?? SaveManager.Instance;
            return mgr != null ? mgr.CurrentSave : null;
        }

        private static int GetCurrentDay(SaveData save)
        {
            if (WorldClockManager.Instance != null)
                return Mathf.Max(1, WorldClockManager.Instance.DayOfPlaythrough);
            return save != null ? Mathf.Max(1, save.currentDay) : 1;
        }
    }
}
