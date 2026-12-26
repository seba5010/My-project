using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Narrative.V8;
using VillaDelChef.Customers;
using VillaDelChef.Cooking;
using VillaDelChef.Economy;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Restaurant;
using VillaDelChef.UI;

namespace VillaDelChef.Save
{
    /// <summary>
    /// Servicio singleton que gestiona las afinidades entre personajes del juego.
    ///
    /// Las puntuaciones se almacenan por par normalizado e indeterminado de IDs de personaje,
    /// formateado como "idA|idB" con idA < idB (orden alfabético tras V8IdentityResolver.NormalizeId).
    /// El rango de puntuación está clamped a [-100, 100].
    ///
    /// La persistencia se realiza a través de SaveData.characterAffinityScores,
    /// hidratada/guardada mediante los eventos SaveManager.OnLoadGame / OnSaveGame.
    /// </summary>
    public class CharacterAffinityService : MonoBehaviour
    {
        public static CharacterAffinityService Instance { get; private set; }

        /// <summary>Etapas de relación según la puntuación de afinidad.</summary>
        public enum Stage
        {
            Rivales,        // -100 .. -51
            Conocidos,      // -50 .. -1
            Amigos,         // 0 .. 49
            MejoresAmigos,  // 50 .. 89
            Enamorados,     // 90 .. 99
            Pareja          // 100
        }

        private const int MinScore = -100;
        private const int MaxScore = 100;

        // Puntuaciones en memoria. Key: "idA|idB" (idA < idB alfabéticamente, normalizado).
        private readonly Dictionary<string, int> _scores = new Dictionary<string, int>();

        // Umbrales de etapa (puntuación mínima inclusive para cada etapa).
        private static readonly int[] StageThresholds = { -100, -50, 0, 50, 90, 100 };
        private static readonly Stage[] StageOrder =
        {
            Stage.Rivales,
            Stage.Conocidos,
            Stage.Amigos,
            Stage.MejoresAmigos,
            Stage.Enamorados,
            Stage.Pareja
        };

        private SaveData _hydratedSave;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            BindSave(SaveManager.Instance);

            GameEvents.OnDishDelivered += OnGameEventDishDelivered;
            GameEvents.OnCustomerServed += OnGameEventCustomerServed;
        }

        private void BindSave(SaveManager saveManager)
        {
            if (saveManager != null)
            {
                saveManager.OnLoadGame += OnSaveLoaded;
                saveManager.OnSaveGame += OnSaveRequested;
                OnSaveLoaded(saveManager.CurrentSave);
            }
        }

        private void OnDestroy()
        {
            var saveManager = SaveManager.ExistingInstance;
            if (saveManager != null)
            {
                saveManager.OnLoadGame -= OnSaveLoaded;
                saveManager.OnSaveGame -= OnSaveRequested;
            }

            GameEvents.OnDishDelivered -= OnGameEventDishDelivered;
            GameEvents.OnCustomerServed -= OnGameEventCustomerServed;

            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Normaliza dos IDs de personaje y devuelve la clave de par ordenada alfabéticamente.
        /// Devuelve string.Empty si cualquiera de los IDs está vacío tras normalización.
        /// </summary>
        public static string NormalizePairKey(string idA, string idB)
        {
            string a = V8IdentityResolver.NormalizeId(idA);
            string b = V8IdentityResolver.NormalizeId(idB);
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return string.Empty;
            if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return string.Empty;
            return string.CompareOrdinal(a, b) < 0 ? $"{a}|{b}" : $"{b}|{a}";
        }

        /// <summary>Obtiene la puntuación de affinidad entre dos personajes (0 si no hay dato).</summary>
        public int GetAffinity(string idA, string idB)
        {
            string key = NormalizePairKey(idA, idB);
            if (string.IsNullOrEmpty(key)) return 0;
            return _scores.TryGetValue(key, out int value) ? value : 0;
        }

        /// <summary>Obtiene la etapa de relación a partir de una puntuación.</summary>
        public static Stage GetStage(int score)
        {
            int clamped = Mathf.Clamp(score, MinScore, MaxScore);
            for (int i = StageOrder.Length - 1; i >= 0; i--)
            {
                if (clamped >= StageThresholds[i]) return StageOrder[i];
            }
            return Stage.Rivales;
        }

        /// <summary>Obtiene la etapa de relación entre dos personajes.</summary>
        public Stage GetStage(string idA, string idB) => GetStage(GetAffinity(idA, idB));

        /// <summary>
        /// Modifica la puntuación de affinidad entre dos personajes por un delta,
        /// clampando el resultado a [-100, 100]. Devuelve la nueva puntuación.
        /// </summary>
        public int ModifyAffinity(string idA, string idB, int delta)
        {
            string key = NormalizePairKey(idA, idB);
            if (string.IsNullOrEmpty(key)) return 0;

            int current = _scores.TryGetValue(key, out int v) ? v : 0;
            int newScore = Mathf.Clamp(current + delta, MinScore, MaxScore);
            _scores[key] = newScore;
            return newScore;
        }

        /// <summary>Establece una puntuación absoluta (clampada). Devuelve la puntuación establecida.</summary>
        public int SetAffinity(string idA, string idB, int score)
        {
            string key = NormalizePairKey(idA, idB);
            if (string.IsNullOrEmpty(key)) return 0;
            int clamped = Mathf.Clamp(score, MinScore, MaxScore);
            _scores[key] = clamped;
            return clamped;
        }

        /// <summary>Devuelve true si existe una entrada de afinidad para el par.</summary>
        public bool HasAffinity(string idA, string idB)
        {
            string key = NormalizePairKey(idA, idB);
            return !string.IsNullOrEmpty(key) && _scores.ContainsKey(key);
        }

        // ========================================================================
        // Persistencia (SaveData)
        // ========================================================================

        private void OnSaveLoaded(SaveData data)
        {
            if (data == null) return;
            if (data.characterAffinityScores == null)
                data.characterAffinityScores = new Dictionary<string, int>();

            _scores.Clear();
            foreach (var kvp in data.characterAffinityScores)
            {
                if (string.IsNullOrEmpty(kvp.Key)) continue;
                _scores[kvp.Key] = Mathf.Clamp(kvp.Value, MinScore, MaxScore);
            }
            _hydratedSave = data;
            Debug.Log($"[CharacterAffinityService] Afinidades hidratadas: {_scores.Count} pares.");
        }

        private void OnSaveRequested(SaveData data)
        {
            if (data == null) return;
            // Una partida nueva puede reemplazar CurrentSave sin emitir OnLoadGame.
            if (!ReferenceEquals(_hydratedSave, data))
            {
                OnSaveLoaded(data);
                return;
            }
            if (data.characterAffinityScores == null)
                data.characterAffinityScores = new Dictionary<string, int>();

            data.characterAffinityScores.Clear();
            foreach (var kvp in _scores)
            {
                data.characterAffinityScores[kvp.Key] = kvp.Value;
            }
        }

        // ========================================================================
        // Cálculo de afinidad base al formar una partida (llamado desde CustomerManager)
        // ========================================================================

        /// <summary>
        /// Calcula una puntuación de afinidad inicial entre dos personajes basada en:
        ///   - Coincidencia de géneros musicales preferidos (MusicTasteTipPolicy.ResolveGenres)
        ///   - Comida preferida compartida (CustomerSO.preferredFoods)
        ///   - Arquetipo de cliente (CustomerSO.archetype)
        ///
        /// Devuelve la puntuación ya clampada (-100..100) y la almacena si store es true.
        /// </summary>
        public int ComputeBaseAffinity(CharacterSO charA, CustomerSO custA, CharacterSO charB, CustomerSO custB, bool store = true)
        {
            if (charA == null || charB == null) return 0;

            string key = NormalizePairKey(charA.characterID, charB.characterID);
            if (string.IsNullOrEmpty(key)) return 0;

            int score = 0;

            // 1. Gustos musicales (jerarquía de 4 niveles vía MusicTasteTipPolicy.ResolveGenres)
            string[] genresA = MusicTasteTipPolicy.ResolveGenres(charA, custA);
            string[] genresB = MusicTasteTipPolicy.ResolveGenres(charB, custB);
            int sharedGenres = CountShared(genresA, genresB);
            score += sharedGenres * 10; // +10 por género compartido, máximo +30

            // 2. Comida preferida compartida
            int sharedFoods = CountSharedPreferredFoods(custA, custB);
            score += sharedFoods * 15; // +15 por plato preferido compartido, máximo +30

            // 3. Arquetipo compatible (mismo arquetipo = afinidad base ligera)
            if (custA != null && custB != null && custA.archetype == custB.archetype)
                score += 5;

            score = Mathf.Clamp(score, MinScore, MaxScore);

            if (store) _scores[key] = score;
            return score;
        }

        private static int CountShared(string[] a, string[] b)
        {
            if (a == null || b == null) return 0;
            int count = 0;
            foreach (var ga in a)
            {
                if (string.IsNullOrEmpty(ga)) continue;
                foreach (var gb in b)
                {
                    if (string.Equals(ga, gb, StringComparison.OrdinalIgnoreCase))
                    {
                        count++;
                        break;
                    }
                }
            }
            return Mathf.Min(count, 3);
        }

        private static int CountSharedPreferredFoods(CustomerSO custA, CustomerSO custB)
        {
            if (custA == null || custB == null) return 0;
            if (custA.preferredFoods == null || custB.preferredFoods == null) return 0;
            int count = 0;
            foreach (var f in custA.preferredFoods)
            {
                if (f == null) continue;
                foreach (var g in custB.preferredFoods)
                {
                    if (g != null && f.recipeID == g.recipeID)
                    {
                        count++;
                        break;
                    }
                }
            }
            return Mathf.Min(count, 3);
        }

        // ========================================================================
        // Disparadores de cambio de afinidad (llamado desde GameEvents / CustomerPartyController)
        // ========================================================================

        // Manejadores privados para suscripción a GameEvents (firma compatible con Action<object, bool>).
        private void OnGameEventCustomerServed(object customer, bool satisfied) => OnCustomerServed(customer as CustomerController, satisfied);

        /// <summary>
        /// Se invoca cuando un cliente es servido. Si el cliente pertenece a una partida
        /// y el plato servido es uno de sus preferidos, aumenta la afinidad entre los miembros
        /// de la partida que están sentados juntos.
        /// </summary>
        public void OnCustomerServed(CustomerController customer, bool satisfied)
        {
            if (customer == null || customer.partyController == null) return;

            var party = customer.partyController;
            if (!party.isSeated) return;

            DishInstance servedDish = customer.personalDish;
            if (servedDish == null && customer.assignedTable != null)
                servedDish = customer.assignedTable.GetDishForCustomer(customer);

            bool likedDish = servedDish != null && servedDish.recipe != null && IsPreferredDish(customer, servedDish.recipe.recipeID);

            // Cada par de miembros sentados recibe un ajuste de afinidad.
            var members = party.members;
            for (int i = 0; i < members.Count; i++)
            {
                for (int j = i + 1; j < members.Count; j++)
                {
                    var mA = members[i];
                    var mB = members[j];
                    if (mA == null || mB == null) continue;
                    if (mA.characterAppearance == null || mB.characterAppearance == null) continue;

                    int delta = 0;
                    if (likedDish && satisfied) delta += 5;      // plato liked + servicio satisfactorio
                    else if (satisfied) delta += 2;              // solo servicio satisfactorio
                    else delta -= 2;                             // servicio insatisfactorio

                    if (delta != 0)
                    {
                        int previousScore = GetAffinity(mA.characterAppearance.characterID, mB.characterAppearance.characterID);
                        int newScore = ModifyAffinity(
                            mA.characterAppearance.characterID,
                            mB.characterAppearance.characterID,
                            delta);
                        ShowAffinityBubble(mA, mB, newScore, delta);
                        NotifyStageUpIfChanged(mA, mB, previousScore, newScore);
                    }
                }
            }
        }

        // Manejador privado para suscripción a GameEvents (firma compatible con Action<object, object>).
        private void OnGameEventDishDelivered(object dishInstance, object table) => OnDishDelivered(dishInstance, table);

        /// <summary>
        /// Se invoca cuando se entrega un plato. Si el destinatario es cliente y el plato es
        /// preferido, aumenta ligeramente la afinidad entre los comensales de su partida.
        /// </summary>
        public void OnDishDelivered(object dishInstance, object table)
        {
            if (dishInstance == null) return;

            var dish = dishInstance as DishInstance;
            if (dish == null) return;

            // Buscar el cliente destinatario a través de la mesa.
            if (table is Table t)
            {
                // Notify cada comensal de la mesa que tenga partido.
                var members = t.currentParty?.members;
                if (members == null) return;

                foreach (var c in members)
                {
                    if (c == null || c.partyController == null || !c.partyController.isSeated) continue;
                    if (!IsPreferredDish(c, dish.recipe?.recipeID)) continue;

                    var party = c.partyController;
                    var tableMembers = party.members;
                    for (int i = 0; i < tableMembers.Count; i++)
                    {
                        for (int j = i + 1; j < tableMembers.Count; j++)
                        {
                            var mA = tableMembers[i];
                            var mB = tableMembers[j];
                            if (mA == null || mB == null) continue;
                            if (mA.characterAppearance == null || mB.characterAppearance == null) continue;

                            int newScore = ModifyAffinity(
                                mA.characterAppearance.characterID,
                                mB.characterAppearance.characterID,
                                3); // plato preferido entregado
                            ShowAffinityBubble(mA, mB, newScore, 3);
                        }
                    }
                    break; // un plato suma una sola vez por pareja, aunque les guste a varios
                }
            }
        }

        /// <summary>
        /// Se invoca cuando la partida queda completamente sentada (transición única).
        /// Aplica un pequeño impulso de afinidad (+1) a TODAS las parejas del grupo,
        /// independientemente del orden de llegada. No duplica el bono.
        /// QC-06 (review fix 7).
        /// </summary>
        public void OnPartyFullySeated(CustomerPartyController party)
        {
            if (party == null || !party.isSeated) return;

            var members = party.members;
            if (members == null) return;
            for (int i = 0; i < members.Count; i++)
            {
                for (int j = i + 1; j < members.Count; j++)
                {
                    var mA = members[i];
                    var mB = members[j];
                    if (mA == null || mB == null) continue;
                    if (mA.characterAppearance == null || mB.characterAppearance == null) continue;

                    int newScore = ModifyAffinity(
                        mA.characterAppearance.characterID,
                        mB.characterAppearance.characterID,
                        1); // sentarse juntos (toda la mesa, una sola vez)
                    ShowAffinityBubble(mA, mB, newScore, 1);
                }
            }
        }

        /// <summary>
        /// Se invoca cuando un miembro de la partida termina de comer.
        /// Impulso de afinidad solo entre parejas donde AMBOS miembros comieron realmente.
        /// </summary>
        public void OnMemberFinishedEating(CustomerController finishedMember)
        {
            if (finishedMember == null || finishedMember.partyController == null) return;
            if (!finishedMember.HadEatenMeal) return;
            var party = finishedMember.partyController;

            var members = party.members;
            for (int i = 0; i < members.Count; i++)
            {
                for (int j = i + 1; j < members.Count; j++)
                {
                    var mA = members[i];
                    var mB = members[j];
                    if (mA == null || mB == null) continue;
                    if (!mA.HadEatenMeal || !mB.HadEatenMeal) continue;
                    if (mA.characterAppearance == null || mB.characterAppearance == null) continue;

                    int newScore = ModifyAffinity(
                        mA.characterAppearance.characterID,
                        mB.characterAppearance.characterID,
                        2); // terminar de comer juntos
                    ShowAffinityBubble(mA, mB, newScore, 2);
                }
            }
        }

        // ========================================================================
        // Utilidades internas
        // ========================================================================

        private static bool IsPreferredDish(CustomerController customer, string recipeID)
        {
            if (customer == null || customer.customerData == null) return false;
            if (customer.customerData.preferredFoods == null) return false;
            foreach (var pref in customer.customerData.preferredFoods)
            {
                if (pref != null && pref.recipeID == recipeID) return true;
            }
            return false;
        }

        private static void ShowAffinityBubble(CustomerController mA, CustomerController mB, int newScore, int delta)
        {
            if (mA == null || mB == null) return;

            Stage stage = GetStage(newScore);
            string sign = delta > 0 ? "+" : "";
            string message = $"{mA.characterAppearance.displayName} y {mB.characterAppearance.displayName}: {sign}{delta} → {stage}";

            // Mostrar burbuja en el primero de los dos (evita duplicados).
            mA.ShowInWorldSpeech(message, 2.5f);
        }

        /// <summary>
        /// Si la afinidad entre dos miembros subió de etapa, muestra una notificación
        /// en el HUD. Se llama tras cada ModifyAffinity para avisar al jugador cuando
        /// una relación avanza (p. ej. alcanza Enamorados o Pareja).
        /// </summary>
        private static void NotifyStageUpIfChanged(CustomerController mA, CustomerController mB, int previousScore, int newScore)
        {
            if (mA == null || mB == null) return;
            var previousStage = GetStage(previousScore);
            var newStage = GetStage(newScore);
            if ((int)newStage <= (int)previousStage) return;

            string nameA = mA.characterAppearance != null ? mA.characterAppearance.displayName : mA.name;
            string nameB = mB.characterAppearance != null ? mB.characterAppearance.displayName : mB.name;
            string message = $"¡Nueva etapa de relación! {nameA} y {nameB} son ahora {newStage}.";
            HUDController.Instance?.ShowNotification(message, 5f);
        }
    }
}
