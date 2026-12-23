using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.UI;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Carrito de servicio (Prop_CartService): al interactuar abre una ventana de 30 s
    /// en la que los platos listos del <see cref="DeliveryCounter"/> se marcan con un
    /// ícono pequeño (estrella existente de Resources) y suena una campana suave.
    /// No mueve platos ni altera tiempos, paciencia, recetas o economía.
    ///
    /// Interacción: contrato IInteractable de las estaciones existentes. Sin halos de luz.
    /// </summary>
    public class ServiceCartFunction : MonoBehaviour, IInteractable
    {
        public const float ServiceWindowSeconds = 30f;
        public const float RefreshIntervalSeconds = 0.5f;
        public const string MarkerObjectName = "CartReadyMarker";
        public const string MarkerSpriteResourcePath = "UI/Icons/ui_icon_star_3d";
        public const float MarkerWorldSize = 0.22f;

        private readonly Dictionary<DishInstance, GameObject> markers = new Dictionary<DishInstance, GameObject>();
        private Coroutine serviceRoutine;
        private Sprite markerSprite;
        private bool markerSpriteLoaded;

        public bool IsActive { get; private set; }
        public float RemainingSeconds { get; private set; }
        public int MarkedDishCount => markers.Count;

        public string InteractionPrompt => IsActive
            ? $"Carrito de servicio ({Mathf.CeilToInt(RemainingSeconds)} s)"
            : $"Carrito de servicio ({Mathf.RoundToInt(ServiceWindowSeconds)} s)";

        public bool CanInteract => true;

        public void Interact()
        {
            if (IsActive)
            {
                HUDController.NotifyPlayer($"🛎️ El carrito sigue marcando platos ({Mathf.CeilToInt(RemainingSeconds)} s).", 2.5f);
                return;
            }
            ActivateServiceWindow(ServiceWindowSeconds);
        }

        /// <summary>Activa (o reinicia) la ventana de servicio y marca los platos listos actuales.</summary>
        public void ActivateServiceWindow(float seconds)
        {
            if (Application.isPlaying && !isActiveAndEnabled) return;
            float duration = Mathf.Max(1f, seconds);
            IsActive = true;
            RemainingSeconds = duration;

            if (Application.isPlaying) PlaySoftBell();
            int marked = RefreshMarkers();
            if (Application.isPlaying) HUDController.NotifyPlayer(
                $"🛎️ Carrito de servicio activo {Mathf.RoundToInt(duration)} s: {marked} plato(s) listo(s) marcado(s).", 3f);

            if (Application.isPlaying)
            {
                if (serviceRoutine != null) StopCoroutine(serviceRoutine);
                serviceRoutine = StartCoroutine(ServiceRoutine());
            }
        }

        public void StopService()
        {
            if (serviceRoutine != null)
            {
                StopCoroutine(serviceRoutine);
                serviceRoutine = null;
            }
            IsActive = false;
            RemainingSeconds = 0f;
            ClearMarkers();
        }

        private IEnumerator ServiceRoutine()
        {
            float end = Time.time + RemainingSeconds;
            float nextRefresh = Time.time + RefreshIntervalSeconds;
            while (Time.time < end)
            {
                yield return null;
                RemainingSeconds = Mathf.Max(0f, end - Time.time);
                if (RemainingSeconds > 0f && Time.time >= nextRefresh)
                {
                    RefreshMarkers();
                    nextRefresh = Time.time + RefreshIntervalSeconds;
                }
            }
            serviceRoutine = null;
            StopService();
        }

        /// <summary>
        /// Sincroniza los marcadores con los platos listos del mostrador de entrega.
        /// Devuelve cuántos platos quedaron marcados.
        /// </summary>
        public int RefreshMarkers()
        {
            if (!IsActive) return 0;
            var counter = DeliveryCounter.Instance;
            var ready = counter != null ? counter.readyDishes : null;

            var stale = new List<DishInstance>();
            foreach (var pair in markers)
            {
                if (pair.Key == null || ready == null || !ready.Contains(pair.Key)) stale.Add(pair.Key);
            }
            foreach (var dish in stale) RemoveMarker(dish);

            if (ready != null)
            {
                foreach (var dish in ready)
                {
                    if (dish == null) continue;
                    EnsureMarker(dish);
                }
            }
            return markers.Count;
        }

        public void ClearMarkers()
        {
            var all = new List<DishInstance>(markers.Keys);
            foreach (var dish in all) RemoveMarker(dish);
            markers.Clear();
        }

        private void EnsureMarker(DishInstance dish)
        {
            if (dish == null) return;
            if (markers.TryGetValue(dish, out GameObject existing) && existing != null) return;

            GameObject marker = new GameObject(MarkerObjectName);
            marker.transform.SetParent(dish.transform, false);

            float scale = Mathf.Max(0.001f, Mathf.Abs(dish.transform.lossyScale.x));
            marker.transform.localScale = Vector3.one * (MarkerWorldSize / scale);
            marker.transform.localPosition = new Vector3(0f, 0.32f / scale, 0f);

            SpriteRenderer renderer = marker.AddComponent<SpriteRenderer>();
            Sprite sprite = MarkerSprite;
            renderer.sprite = sprite;
            renderer.enabled = sprite != null; // R27: sin cuadros blancos si falta el sprite.

            SpriteRenderer dishRenderer = dish.dishRenderer != null ? dish.dishRenderer : dish.GetComponent<SpriteRenderer>();
            if (dishRenderer != null)
            {
                renderer.sortingLayerID = dishRenderer.sortingLayerID;
                renderer.sortingOrder = dishRenderer.sortingOrder + 5;
            }
            markers[dish] = marker;
        }

        private void RemoveMarker(DishInstance dish)
        {
            if (markers.TryGetValue(dish, out GameObject marker) && marker != null)
            {
                DestroySafe(marker);
            }
            markers.Remove(dish);
        }

        private Sprite MarkerSprite
        {
            get
            {
                if (!markerSpriteLoaded)
                {
                    markerSprite = Resources.Load<Sprite>(MarkerSpriteResourcePath);
                    markerSpriteLoaded = true;
                }
                return markerSprite;
            }
        }

        private void PlaySoftBell()
        {
            AudioManager audio = AudioManager.ExistingInstance;
            if (audio == null) return;
            // dayStartClip está documentado como «campanas suaves»; si falta, el SFX de plato listo.
            if (audio.dayStartClip != null) audio.PlayAmbientEvent("DayStart");
            else audio.PlayDishReady();
        }

        private static void DestroySafe(Object target)
        {
            if (target == null) return;
            if (Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
        }

        private void OnDisable()
        {
            StopService();
        }
    }
}
