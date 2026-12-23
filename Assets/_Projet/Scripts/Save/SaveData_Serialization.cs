using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Narrative;

namespace VillaDelChef.Save
{
    [Serializable]
    public struct SerializedDictStringIntEntry
    {
        public string key;
        public int value;

        public SerializedDictStringIntEntry(string k, int v)
        {
            key = k;
            value = v;
        }
    }

    [Serializable]
    public struct SerializedDictStringStringEntry
    {
        public string key;
        public string value;

        public SerializedDictStringStringEntry(string k, string v)
        {
            key = k;
            value = v;
        }
    }

    [Serializable]
    public struct SerializedDictStringBoolEntry
    {
        public string key;
        public bool value;

        public SerializedDictStringBoolEntry(string k, bool v)
        {
            key = k;
            value = v;
        }
    }

    [Serializable]
    public struct SerializedDictStringFloatEntry
    {
        public string key;
        public float value;

        public SerializedDictStringFloatEntry(string k, float v)
        {
            key = k;
            value = v;
        }
    }

    [Serializable]
    public struct SerializedDictStoryEpisodeEntry
    {
        public string key;
        public VillaDelChef.StoryEpisodes.StoryEpisodeState value;

        public SerializedDictStoryEpisodeEntry(string k, VillaDelChef.StoryEpisodes.StoryEpisodeState v)
        {
            key = k;
            value = v;
        }
    }

    [Serializable]
    public struct SerializedDictRegularCustomerEntry
    {
        public string key;
        public VillaDelChef.Customers.RegularCustomerProfile value;

        public SerializedDictRegularCustomerEntry(string k, VillaDelChef.Customers.RegularCustomerProfile v)
        {
            key = k;
            value = v;
        }
    }

    [Serializable]
    public struct SerializedDictNotebookPageEntry
    {
        public string key;
        public NotebookPage value;

        public SerializedDictNotebookPageEntry(string k, NotebookPage v)
        {
            key = k;
            value = v;
        }
    }

    /// <summary>
    /// Extensión parcial de SaveData que implementa ISerializationCallbackReceiver.
    /// Resuelve de forma definitiva y transparente la limitación de Unity JsonUtility
    /// (que no serializa Dictionary<TKey, TValue>), respaldando y restaurando todas
    /// las colecciones asociativas en listas serializables durante el ciclo ToJson/FromJson.
    /// </summary>
    public partial class SaveData : ISerializationCallbackReceiver
    {
        [SerializeField] private List<SerializedDictStringIntEntry> serializedMerchantRelationships = new List<SerializedDictStringIntEntry>();
        [SerializeField] private List<SerializedDictStringIntEntry> serializedMerchantStoryChapters = new List<SerializedDictStringIntEntry>();
        [SerializeField] private List<SerializedDictStoryEpisodeEntry> serializedStoryEpisodes = new List<SerializedDictStoryEpisodeEntry>();
        [SerializeField] private List<SerializedDictRegularCustomerEntry> serializedRegularCustomers = new List<SerializedDictRegularCustomerEntry>();
        [SerializeField] private List<SerializedDictNotebookPageEntry> serializedNotebookPages = new List<SerializedDictNotebookPageEntry>();
        [SerializeField] private List<SerializedDictStringStringEntry> serializedWorkerPolicies = new List<SerializedDictStringStringEntry>();
        [SerializeField] private List<SerializedDictStringIntEntry> serializedWorkerBlockReasons = new List<SerializedDictStringIntEntry>();
        [SerializeField] private List<SerializedDictStringIntEntry> serializedCharacterAffinityScores = new List<SerializedDictStringIntEntry>();

        // Capítulos narrativos
        [SerializeField] private List<SerializedDictStringIntEntry> serializedClientesPorPersonalidad = new List<SerializedDictStringIntEntry>();
        [SerializeField] private List<SerializedDictStringIntEntry> serializedElementosPorCategoria = new List<SerializedDictStringIntEntry>();
        [SerializeField] private List<SerializedDictStringIntEntry> serializedIngredientStockDictionary = new List<SerializedDictStringIntEntry>();
        [SerializeField] private List<SerializedDictStringBoolEntry> serializedOcupacionGrilla = new List<SerializedDictStringBoolEntry>();
        [SerializeField] private List<SerializedDictStringIntEntry> serializedRecetasMetaPorCategoria = new List<SerializedDictStringIntEntry>();
        [SerializeField] private List<SerializedDictStringIntEntry> serializedRecetasPorCategoria = new List<SerializedDictStringIntEntry>();

        public void OnBeforeSerialize()
        {
            // Sincronizar diccionarios a listas antes de que JsonUtility lea los campos
            SyncStringIntToList(merchantRelationships, serializedMerchantRelationships);
            SyncStringIntToList(merchantStoryChapters, serializedMerchantStoryChapters);
            SyncStoryEpisodesToList(storyEpisodes, serializedStoryEpisodes);
            SyncRegularCustomersToList(regularCustomers, serializedRegularCustomers);
            SyncNotebookPagesToList(notebookPages, serializedNotebookPages);
            SyncStringStringToList(workerPolicies, serializedWorkerPolicies);
            SyncStringIntToList(workerBlockReasons, serializedWorkerBlockReasons);
            SyncStringIntToList(characterAffinityScores, serializedCharacterAffinityScores);

            SyncStringIntToList(clientesPorPersonalidad, serializedClientesPorPersonalidad);
            SyncStringIntToList(elementosPorCategoria, serializedElementosPorCategoria);
            SyncStringIntToList(ingredientStockDictionary, serializedIngredientStockDictionary);
            SyncStringBoolToList(ocupacionGrilla, serializedOcupacionGrilla);
            SyncStringIntToList(recetasMetaPorCategoria, serializedRecetasMetaPorCategoria);
            SyncStringIntToList(recetasPorCategoria, serializedRecetasPorCategoria);
        }

        public void OnAfterDeserialize()
        {
            // Restaurar diccionarios desde listas serializadas después de que JsonUtility popule los campos
            if (merchantRelationships == null) merchantRelationships = new Dictionary<string, int>();
            SyncStringIntToDict(serializedMerchantRelationships, merchantRelationships);

            if (merchantStoryChapters == null) merchantStoryChapters = new Dictionary<string, int>();
            SyncStringIntToDict(serializedMerchantStoryChapters, merchantStoryChapters);

            if (storyEpisodes == null) storyEpisodes = new Dictionary<string, VillaDelChef.StoryEpisodes.StoryEpisodeState>();
            SyncStoryEpisodesToDict(serializedStoryEpisodes, storyEpisodes);

            if (regularCustomers == null) regularCustomers = new Dictionary<string, VillaDelChef.Customers.RegularCustomerProfile>();
            SyncRegularCustomersToDict(serializedRegularCustomers, regularCustomers);

            if (notebookPages == null) notebookPages = new Dictionary<string, NotebookPage>();
            SyncNotebookPagesToDict(serializedNotebookPages, notebookPages);

            if (workerPolicies == null) workerPolicies = new Dictionary<string, string>();
            SyncStringStringToDict(serializedWorkerPolicies, workerPolicies);

            if (workerBlockReasons == null) workerBlockReasons = new Dictionary<string, int>();
            if (characterAffinityScores == null) characterAffinityScores = new Dictionary<string, int>();
            SyncStringIntToDict(serializedWorkerBlockReasons, workerBlockReasons);
            SyncStringIntToDict(serializedCharacterAffinityScores, characterAffinityScores);

            if (serializedClientesPorPersonalidad != null && serializedClientesPorPersonalidad.Count > 0)
            {
                if (clientesPorPersonalidad == null) clientesPorPersonalidad = new Dictionary<string, int>();
                SyncStringIntToDict(serializedClientesPorPersonalidad, clientesPorPersonalidad);
            }

            if (serializedElementosPorCategoria != null && serializedElementosPorCategoria.Count > 0)
            {
                if (elementosPorCategoria == null) elementosPorCategoria = new Dictionary<string, int>();
                SyncStringIntToDict(serializedElementosPorCategoria, elementosPorCategoria);
            }

            if (serializedIngredientStockDictionary != null && serializedIngredientStockDictionary.Count > 0)
            {
                if (ingredientStockDictionary == null) ingredientStockDictionary = new Dictionary<string, int>();
                SyncStringIntToDict(serializedIngredientStockDictionary, ingredientStockDictionary);
            }

            if (serializedOcupacionGrilla != null && serializedOcupacionGrilla.Count > 0)
            {
                if (ocupacionGrilla == null) ocupacionGrilla = new Dictionary<string, bool>();
                SyncStringBoolToDict(serializedOcupacionGrilla, ocupacionGrilla);
            }

            if (serializedRecetasMetaPorCategoria != null && serializedRecetasMetaPorCategoria.Count > 0)
            {
                if (recetasMetaPorCategoria == null) recetasMetaPorCategoria = new Dictionary<string, int>();
                SyncStringIntToDict(serializedRecetasMetaPorCategoria, recetasMetaPorCategoria);
            }

            if (serializedRecetasPorCategoria != null && serializedRecetasPorCategoria.Count > 0)
            {
                if (recetasPorCategoria == null) recetasPorCategoria = new Dictionary<string, int>();
                SyncStringIntToDict(serializedRecetasPorCategoria, recetasPorCategoria);
            }
        }

        #region Helper Synchronization Methods

        private static void SyncStringIntToList(Dictionary<string, int> dict, List<SerializedDictStringIntEntry> list)
        {
            if (list == null) return;
            list.Clear();
            if (dict == null) return;
            foreach (var kvp in dict)
            {
                if (!string.IsNullOrEmpty(kvp.Key))
                    list.Add(new SerializedDictStringIntEntry(kvp.Key, kvp.Value));
            }
        }

        private static void SyncStringIntToDict(List<SerializedDictStringIntEntry> list, Dictionary<string, int> dict)
        {
            if (list == null || dict == null) return;
            dict.Clear();
            foreach (var entry in list)
            {
                if (!string.IsNullOrEmpty(entry.key))
                    dict[entry.key] = entry.value;
            }
        }

        private static void SyncStringStringToList(Dictionary<string, string> dict, List<SerializedDictStringStringEntry> list)
        {
            if (list == null) return;
            list.Clear();
            if (dict == null) return;
            foreach (var kvp in dict)
            {
                if (!string.IsNullOrEmpty(kvp.Key))
                    list.Add(new SerializedDictStringStringEntry(kvp.Key, kvp.Value));
            }
        }

        private static void SyncStringStringToDict(List<SerializedDictStringStringEntry> list, Dictionary<string, string> dict)
        {
            if (list == null || dict == null) return;
            dict.Clear();
            foreach (var entry in list)
            {
                if (!string.IsNullOrEmpty(entry.key))
                    dict[entry.key] = entry.value;
            }
        }

        private static void SyncStringBoolToList(Dictionary<string, bool> dict, List<SerializedDictStringBoolEntry> list)
        {
            if (list == null) return;
            list.Clear();
            if (dict == null) return;
            foreach (var kvp in dict)
            {
                if (!string.IsNullOrEmpty(kvp.Key))
                    list.Add(new SerializedDictStringBoolEntry(kvp.Key, kvp.Value));
            }
        }

        private static void SyncStringBoolToDict(List<SerializedDictStringBoolEntry> list, Dictionary<string, bool> dict)
        {
            if (list == null || dict == null) return;
            dict.Clear();
            foreach (var entry in list)
            {
                if (!string.IsNullOrEmpty(entry.key))
                    dict[entry.key] = entry.value;
            }
        }

        private static void SyncStoryEpisodesToList(Dictionary<string, VillaDelChef.StoryEpisodes.StoryEpisodeState> dict, List<SerializedDictStoryEpisodeEntry> list)
        {
            if (list == null) return;
            list.Clear();
            if (dict == null) return;
            foreach (var kvp in dict)
            {
                if (!string.IsNullOrEmpty(kvp.Key) && kvp.Value != null)
                    list.Add(new SerializedDictStoryEpisodeEntry(kvp.Key, kvp.Value));
            }
        }

        private static void SyncStoryEpisodesToDict(List<SerializedDictStoryEpisodeEntry> list, Dictionary<string, VillaDelChef.StoryEpisodes.StoryEpisodeState> dict)
        {
            if (list == null || dict == null) return;
            dict.Clear();
            foreach (var entry in list)
            {
                if (!string.IsNullOrEmpty(entry.key) && entry.value != null)
                    dict[entry.key] = entry.value;
            }
        }

        private static void SyncRegularCustomersToList(Dictionary<string, VillaDelChef.Customers.RegularCustomerProfile> dict, List<SerializedDictRegularCustomerEntry> list)
        {
            if (list == null) return;
            list.Clear();
            if (dict == null) return;
            foreach (var kvp in dict)
            {
                if (!string.IsNullOrEmpty(kvp.Key) && kvp.Value != null)
                    list.Add(new SerializedDictRegularCustomerEntry(kvp.Key, kvp.Value));
            }
        }

        private static void SyncRegularCustomersToDict(List<SerializedDictRegularCustomerEntry> list, Dictionary<string, VillaDelChef.Customers.RegularCustomerProfile> dict)
        {
            if (list == null || dict == null) return;
            dict.Clear();
            foreach (var entry in list)
            {
                if (!string.IsNullOrEmpty(entry.key) && entry.value != null)
                    dict[entry.key] = entry.value;
            }
        }

        private static void SyncNotebookPagesToList(Dictionary<string, NotebookPage> dict, List<SerializedDictNotebookPageEntry> list)
        {
            if (list == null) return;
            list.Clear();
            if (dict == null) return;
            foreach (var kvp in dict)
            {
                if (!string.IsNullOrEmpty(kvp.Key) && kvp.Value != null)
                    list.Add(new SerializedDictNotebookPageEntry(kvp.Key, kvp.Value));
            }
        }

        private static void SyncNotebookPagesToDict(List<SerializedDictNotebookPageEntry> list, Dictionary<string, NotebookPage> dict)
        {
            if (list == null || dict == null) return;
            dict.Clear();
            foreach (var entry in list)
            {
                if (!string.IsNullOrEmpty(entry.key) && entry.value != null)
                    dict[entry.key] = entry.value;
            }
        }

        #endregion
    }
}
