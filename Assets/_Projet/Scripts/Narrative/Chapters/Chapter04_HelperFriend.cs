using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Progression;
using VillaDelChef.Managers;
using VillaDelChef.Customers;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de CH04: Helper Friend.
    /// Este capítulo define el sistema de contratación, gestión y progreso
    /// del ayudante Friend en el restaurante.
    /// </summary>
    public class Chapter04_HelperFriend : MonoBehaviour
    {
        [Header("Configuración CH04")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Pedidos servidos por el ayudante")]
        public int helperOrdersServed = 0;

        [Tooltip("Progreso: Tiempo de servicio del ayudante (minutos)")]
        public float helperServiceTime = 0f;

        public bool helperContracted => SaveManager.ExistingInstance != null &&
                                        SaveManager.ExistingInstance.CurrentSave?.helperContracted == true;

        [Tooltip("Estado: ¿CH04 desbloqueado?")]
        public bool ch04Unlocked = false;

        [Tooltip("Historial de ayudantes contratados")]
        public List<string> helperHistory = new List<string>();

        [Tooltip("Habilidades del ayudante actual")]
        public HelperSkills currentHelperSkills = HelperSkills.None;

        /// <summary>
        /// Estados de habilidades del ayudante.
        /// </summary>
        [Serializable]
        public enum HelperSkills
        {
            None,
            Cooking,
            Serving,
            Cleaning,
            All
        }

        /// <summary>
        /// Inicializa el capítulo 4.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                helperOrdersServed = save.helperOrdersServed >= 0 ? save.helperOrdersServed : 0;
                helperServiceTime = save.helperServiceTime >= 0f ? save.helperServiceTime : 0f;
                ch04Unlocked = save.ch04Unlocked;
                helperHistory = save.helperHistory ??= new List<string>();
                currentHelperSkills = (HelperSkills)(save.helperSkillsIndex >= 0 ? save.helperSkillsIndex : 0);
            }

            // Reinicializar el mismo componente no debe duplicar las entregas.
            Unsubscribe();
            ChapterGameEvents.OnMerchantHired += OnMerchantHired;
            ChapterGameEvents.OnOrderServed += OnOrderServed;
            ChapterGameEvents.OnGameMinuteChanged += OnGameMinuteChanged;

            Debug.Log("[Chapter04_HelperFriend] Capítulo 4 inicializado");
        }

        /// <summary>
        /// Evento cuando se contrata un merchant/ayudante.
        /// </summary>
        /// <param name="merchant">Merchant contratado</param>
        private void OnMerchantHired(VillaDelChef.ScriptableObjects.CustomerSO merchant)
        {
            if (merchant == null || SaveManager.ExistingInstance == null) return;
            var save = SaveManager.ExistingInstance.CurrentSave;
            var helper = save?.ResolveHelper();
            if (helper == null || CharacterSO.ResolveByID(merchant.customerID) != helper) return;
            helperHistory = save.helperHistory ??= new List<string>();
            if (!helperHistory.Contains(helper.characterID)) helperHistory.Add(helper.characterID);

            // Actualizar habilidades basadas en el merchant
            UpdateHelperSkills(merchant);

            Debug.Log($"[Chapter04_HelperFriend] Ayudante contratado: {merchant.customerID}");
            Debug.Log($"[Chapter04_HelperFriend] Historial: {string.Join(", ", helperHistory)}");

            save.helperSkillsIndex = (int)currentHelperSkills;

            // Verificar condición de desbloqueo CH04
            CheckCH04Progress();
        }

        /// <summary>
        /// Actualiza las habilidades del ayudante basado en el merchant.
        /// </summary>
        /// <param name="merchant">Merchant contratado</param>
        private void UpdateHelperSkills(VillaDelChef.ScriptableObjects.CustomerSO merchant)
        {
            currentHelperSkills = HelperSkills.None;

            if (merchant == null) return;

            // Asignar habilidades basadas en el tipo de merchant/character
            // Esto se conectaría con los datos reales de los personajes
            if (merchant.customerID.Contains("elena") || merchant.customerID.Contains("andres"))
            {
                currentHelperSkills |= HelperSkills.Cooking;
            }
            if (merchant.customerID.Contains("conny") || merchant.customerID.Contains("tomás"))
            {
                currentHelperSkills |= HelperSkills.Serving;
            }
            if (merchant.customerID.Contains("alex") || merchant.customerID.Contains("bruno"))
            {
                currentHelperSkills |= HelperSkills.Cleaning;
            }

            if (currentHelperSkills == HelperSkills.None)
            {
                currentHelperSkills = HelperSkills.All; // Por defecto
            }
        }

        /// <summary>
        /// Evento cuando un pedido es servido (por el ayudante o jugador).
        /// </summary>
        /// <param name="customer">Cliente servido</param>
        /// <param name="wasHelper">¿Fue el ayudante quien sirvió?</param>
        private void OnOrderServed(VillaDelChef.ScriptableObjects.CustomerSO customer, bool wasHelper)
        {
            if (!wasHelper || customer == null || !helperContracted) return;
            var manager = SaveManager.ExistingInstance;
            manager.CurrentSave.helperOrdersServed = ++helperOrdersServed;
            manager.MarkDirty();
            CheckCH04Progress();
        }

        /// <summary>
        /// Evento cuando pasa un minuto de juego.
        /// </summary>
        /// <param name="minute">Número de minuto</param>
        private void OnGameMinuteChanged(int minute)
        {
            if (GetCurrentHelper() == null) return;
            var manager = SaveManager.ExistingInstance;
            helperServiceTime += 1f;
            manager.CurrentSave.helperServiceTime = helperServiceTime;
            manager.MarkDirty();
        }

        /// <summary>
        /// Verifica y avanza el progreso CH04.
        /// </summary>
        private void CheckCH04Progress()
        {
            // Condición: Ayudante sirve 10 pedidos
            if (helperOrdersServed >= 10 && !ch04Unlocked)
            {
                ch04Unlocked = true;
                Debug.Log("[Chapter04_HelperFriend] CH04 desbloqueado: Ayudante sirve 10 pedidos");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.helperOrdersServed = helperOrdersServed;
                    save.helperServiceTime = helperServiceTime;
                    save.ch04Unlocked = true;
                    save.helperHistory = helperHistory;
                    save.helperSkillsIndex = (int)currentHelperSkills;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH04", "Helper Friend");
            }
        }

        /// <summary>
        /// Contrata un nuevo ayudante.
        /// </summary>
        /// <param name="merchantID">ID o nombre de asset del Friend a contratar</param>
        /// <returns>True si el contrato fue exitoso</returns>
        public bool HireHelper(string merchantID)
        {
            var friend = CharacterSO.ResolveByID(merchantID);
            if (friend == null || !HelperIntroDialogUI.TryHireHelper(friend, HelperIntroDialogUI.ResolveDefaultChefOutfit(friend)))
                return false;

            helperHistory = SaveManager.Instance.CurrentSave.helperHistory;
            CheckCH04Progress();
            return true;
        }

        /// <summary>
        /// Obtiene el ayudante actual.
        /// </summary>
        /// <returns>GameObject del helper o null</returns>
        public GameObject GetCurrentHelper()
        {
            var manager = WorkerManager.Instance;
            var saves = SaveManager.ExistingInstance;
            if (manager == null || saves == null) return null;
            var worker = manager.GetActiveHelper(saves.CurrentSave);
            return worker != null ? worker.gameObject : null;
        }

        /// <summary>
        /// Verifica si el capítulo está desbloqueado.
        /// </summary>
        /// <returns>True si CH04 está desbloqueado</returns>
        public bool IsUnlocked() => ch04Unlocked;

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Helper contratado (20% del progreso)
            currentPoints += helperContracted ? 20 : 0;

            // Pedidos servidos por helper (50% del progreso)
            currentPoints += Mathf.RoundToInt(50f * helperOrdersServed / 10f); // Max 50% a 10 pedidos

            // Tiempo de servicio (30% del progreso)
            currentPoints += Mathf.RoundToInt(30f * helperServiceTime / 60f); // Asumir 60 min max

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - unsubscribir eventos.
        /// </section>
        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            ChapterGameEvents.OnMerchantHired -= OnMerchantHired;
            ChapterGameEvents.OnOrderServed -= OnOrderServed;
            ChapterGameEvents.OnGameMinuteChanged -= OnGameMinuteChanged;
        }
    }

    /// <summary>
    /// Eventos estáticos para desbloqueo de capítulos.
    /// </summary>
    public static class Chapter04Events
    {
        public static event Action OnCH04Unlocked;

        public static void TriggerCH04Unlocked()
        {
            OnCH04Unlocked?.Invoke();
        }
    }
}
