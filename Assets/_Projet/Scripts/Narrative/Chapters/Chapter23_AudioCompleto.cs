using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de VDC-ATR-023: CH23: Audio Completo.
    /// Este capítulo define un sistema de audio completo con música, efectos de sonido,
    /// licencias y bucles optimizados para móvil y PC.
    /// </summary>
    public class Chapter23_AudioCompleto : MonoBehaviour
    {
        [Header("Configuración CH23")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Total de pistas de música reproducidas")]
        public int totalPistasMusica = 0;

        [Tooltip("Progreso: Total de efectos de sonido reproducidos")]
        public int totalSFX = 0;

        [Tooltip("Configuración: Volumen de música (0-1)")]
        public float volumenMusica = 0.7f;

        [Tooltip("Configuración: Volumen de SFX (0-1)")]
        public float volumenSFX = 0.8f;

        [Tooltip("Estado: ¿CH23 desbloqueado?")]
        public bool ch23Unlocked = false;

        [Tooltip("Historial de reproducción")]
        public List<HistorialAudio> historialReproduccion = new List<HistorialAudio>();

        [Serializable]
        public class HistorialAudio
        {
            public string tipoAudio; // "musica" o "sfx"
            public string nombrePista;
            public float tiempoReproduccion;
            public float volumenUsado;
        }

        [Tooltip("Configuración: Pistas meta para desbloqueo")]
        public int pistasMusicaMeta = 20;

        [Tooltip("Configuración: Efectos meta para desbloqueo")]
        public int sfxMeta = 50;

        /// <summary>
        /// Inicializa el capítulo 23.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                totalPistasMusica = save.totalPistasMusica >= 0 ? save.totalPistasMusica : 0;
                totalSFX = save.totalSFX >= 0 ? save.totalSFX : 0;
                volumenMusica = save.volumenMusica >= 0f ? save.volumenMusica : 0.7f;
                volumenSFX = save.volumenSFX >= 0f ? save.volumenSFX : 0.8f;
                ch23Unlocked = save.ch23Unlocked;
                historialReproduccion = save.historialReproduccion ?? new List<HistorialAudio>();
            }

            Debug.Log("[Chapter23_AudioCompleto] Capítulo 23 inicializado");
        }

        [Tooltip("Lista de pistas de música ambiental disponibles")]
        public List<string> playlistAmbiental = new List<string>
        {
            "track_cozy_morning_elqui",
            "track_restaurant_bustle",
            "track_vicuna_afternoon",
            "track_sunset_valle",
            "track_night_under_stars"
        };

        /// <summary>
        /// Reproduce la siguiente pista de la playlist ambiental conectada a AudioManager.
        /// </summary>
        public void ReproducirSiguientePistaAmbiental()
        {
            if (playlistAmbiental.Count == 0) return;
            int index = totalPistasMusica % playlistAmbiental.Count;
            string pista = playlistAmbiental[index];
            ReproducirMusica(pista, volumenMusica);

            var audioMgr = VillaDelChef.Managers.AudioManager.Instance;
            if (audioMgr != null)
            {
                audioMgr.SetMusicVolume(volumenMusica);
            }
        }

        /// <summary>
        /// Reproduce una pista de música.
        /// </summary>
        /// <param name="nombrePista">Nombre de la pista</param>
        /// <param name="volumen">Volumen (0-1)</param>
        public void ReproducirMusica(string nombrePista, float volumen = -1f)
        {
            if (volumen >= 0)
            {
                volumenMusica = volumen;
            }

            totalPistasMusica++;

            var historial = new HistorialAudio
            {
                tipoAudio = "musica",
                nombrePista = nombrePista,
                tiempoReproduccion = Time.time,
                volumenUsado = volumenMusica
            };

            historialReproduccion.Add(historial);

            // Mantener historial limitado (últimas 100 reproducciones)
            if (historialReproduccion.Count > 100)
            {
                historialReproduccion.RemoveAt(0);
            }

            // Actualizar save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.totalPistasMusica = totalPistasMusica;
                save.volumenMusica = volumenMusica;
                save.ch23Unlocked = ch23Unlocked;
                save.historialReproduccion = historialReproduccion;
            }

            CheckCH23Progress();
        }

        /// <summary>
        /// Reproduce un efecto de sonido.
        /// </summary>
        /// <param name="nombreSFX">Nombre del efecto</param>
        /// <param name="volumen">Volumen (0-1)</param>
        public void ReproducirSFX(string nombreSFX, float volumen = -1f)
        {
            if (volumen >= 0)
            {
                volumenSFX = volumen;
            }

            totalSFX++;

            var historial = new HistorialAudio
            {
                tipoAudio = "sfx",
                nombrePista = nombreSFX,
                tiempoReproduccion = Time.time,
                volumenUsado = volumenSFX
            };

            historialReproduccion.Add(historial);

            // Mantener historial limitado (últimas 100 reproducciones)
            if (historialReproduccion.Count > 100)
            {
                historialReproduccion.RemoveAt(0);
            }

            // Actualizar save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.totalSFX = totalSFX;
                save.volumenSFX = volumenSFX;
                save.ch23Unlocked = ch23Unlocked;
                save.historialReproduccion = historialReproduccion;
            }

            CheckCH23Progress();
        }

        /// <summary>
        /// Verifica y avanza el progreso CH23.
        /// </summary>
        private void CheckCH23Progress()
        {
            // Condición: Reproducir 20 pistas de música + 50 SFX
            if (totalPistasMusica >= pistasMusicaMeta && totalSFX >= sfxMeta && !ch23Unlocked)
            {
                ch23Unlocked = true;
                Debug.Log("[Chapter23_AudioCompleto] CH23 desbloqueado: Audio completo");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.totalPistasMusica = totalPistasMusica;
                    save.totalSFX = totalSFX;
                    save.volumenMusica = volumenMusica;
                    save.volumenSFX = volumenSFX;
                    save.ch23Unlocked = true;
                    save.historialReproduccion = historialReproduccion;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH23", "Audio Completo");
            }
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Pistas de música (50% del progreso)
            if (pistasMusicaMeta > 0)
            {
                currentPoints += Mathf.RoundToInt(50f * totalPistasMusica / pistasMusicaMeta); // Max 50% a meta
            }

            // Efectos de sonido (30% del progreso)
            if (sfxMeta > 0)
            {
                currentPoints += Mathf.RoundToInt(30f * totalSFX / sfxMeta); // Max 30% a meta
            }

            // Configuración de volumen (20% del progreso)
            float volumenPromedio = Mathf.Clamp01((volumenMusica + volumenSFX) / 2f);
            currentPoints += Mathf.RoundToInt(20f * volumenPromedio); // Max 20% a volumen 1.0

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - cleanup.
        /// </summary>
        private void OnDestroy()
        {
            // Cleanup if needed
        }
    }
}
