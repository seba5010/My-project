#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Juega varios días acelerados, vuelve al menú, continúa con el botón real y compara la partida.
    /// -qaCampania SEGUNDOS por mitad, -qaVelocidad 4. Al repetir con la misma -qaDir retoma lo guardado.
    /// </summary>
    internal static class QaCampania
    {
        private static int fotos, servidos, perdidos;
        private static readonly Dictionary<string, float> pedidos = new Dictionary<string, float>();

        internal static IEnumerator Ejecutar(string dir, float segundos, float velocidad)
        {
            string anterior = Path.Combine(dir, "estado.txt");
            yield return new WaitForSecondsRealtime(3f);
            if (File.Exists(anterior)) Comparar("AL REABRIR EL JUEGO", File.ReadAllText(anterior), Estado());
            else Debug.Log($"[QA campania] PARTIDA NUEVA {Estado()}");
            if (TutorialManager.Instance != null) TutorialManager.Instance.SkipTutorial();
            Foto(dir, "inicio");

            GameEvents.OnNewDay += DiaNuevo;
            GameEvents.OnLevelUp += Nivel;
            GameEvents.OnDishDelivered += Servido;
            yield return Jugar(dir, segundos, velocidad);

            string antes = Estado();
            Foto(dir, "antes_de_salir");
            yield return null;
            var pausa = UnityEngine.Object.FindAnyObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
            typeof(PauseMenuUI).GetMethod("SaveAndReturnToMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(pausa, null);
            for (float t = 0f; t < 20f && SceneManager.GetActiveScene().name != "01_MainMenu"; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            Foto(dir, "menu");
            yield return null;
            if (!Continuar()) yield break;
            for (float t = 0f; t < 30f && SceneManager.GetActiveScene().name != "02_Restaurant"; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            Comparar("TRAS CONTINUAR", antes, Estado());
            Foto(dir, "tras_continuar");
            pedidos.Clear();

            yield return Jugar(dir, segundos, velocidad);
            GameEvents.OnNewDay -= DiaNuevo;
            GameEvents.OnLevelUp -= Nivel;
            GameEvents.OnDishDelivered -= Servido;
            Debug.Log($"[QA campania] FINAL servidos {servidos}, perdidos {perdidos}, {Estado()}");
            Foto(dir, "final");
            yield return null;
            SaveManager.Instance.SaveGame();
            File.WriteAllText(anterior, Estado());
            yield return new WaitForSecondsRealtime(1f);
        }

        /// <summary>Continúa la partida guardada o empieza una como el botón JUGAR, sin ver el prólogo.</summary>
        internal static IEnumerator EntrarDesdeElMenu(string escena)
        {
            yield return new WaitForSecondsRealtime(2f);
            if (Continuar()) yield break;
            SaveManager.Instance.StartNewGame();
            SaveManager.Instance.CurrentSave.prologueCompleted = true;
            SaveManager.Instance.SaveGame();
            SceneManager.LoadScene(escena);
        }

        internal static bool Continuar()
        {
            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
            // La portada «Toca para comenzar» puede estar delante: basta con que el botón esté ofrecido.
            bool puede = menu != null && menu.continueButton != null && menu.continueButton.gameObject.activeSelf && menu.continueButton.interactable;
            Debug.Log($"[QA campania] botón CONTINUAR {(puede ? "disponible" : "NO disponible")}");
            if (puede) menu.continueButton.onClick.Invoke();
            return puede;
        }

        private static IEnumerator Jugar(string dir, float segundos, float velocidad)
        {
            Time.timeScale = velocidad;
            float fin = Time.realtimeSinceStartup + segundos, toque = 0f, gestion = 0f, foto = 0f;
            while (Time.realtimeSinceStartup < fin)
            {
                if (Time.timeScale > 0f && !Mathf.Approximately(Time.timeScale, velocidad)) Time.timeScale = velocidad;
                if (Time.time >= toque)
                {
                    toque = Time.time + 0.7f;
                    try { QaLaunchOptions.PlayOneTap(pedidos, SeFue); }
                    catch (Exception e) { Debug.LogException(e); toque = Time.time + 5f; }
                }
                if (Time.time >= gestion)
                {
                    gestion = Time.time + 20f;
                    try { Gestionar(); }
                    catch (Exception e) { Debug.LogException(e); }
                }
                if (Time.realtimeSinceStartup >= foto)
                {
                    foto = Time.realtimeSinceStartup + 20f;
                    Foto(dir, "juego");
                }
                yield return null;
            }
            Time.timeScale = 1f;
        }

        /// <summary>Lo que haría quien juega entre pedidos: abrir, cobrar misiones, contratar y ampliar.</summary>
        private static void Gestionar()
        {
            var local = RestaurantOperatingManager.Instance;
            if (local != null && local.State == RestaurantOperatingState.Closed)
                UnityEngine.Object.FindAnyObjectByType<HUDController>().openCloseButton.onClick.Invoke();
            RestaurantPayments.Instance?.CollectCash(true);
            var misiones = QuestManager.Instance;
            foreach (var mision in misiones.activeQuests.ToArray())
            {
                if (!misiones.IsReadyToClaim(mision)) continue;
                int plata = EconomyManager.Instance.Coins;
                misiones.CompleteQuest(mision);
                Debug.Log($"[QA campania] MISION {mision.questData.questID} pagó {EconomyManager.Instance.Coins - plata}");
            }
            var save = SaveManager.Instance.CurrentSave;
            if (ProgressionManager.Instance.CurrentLevel >= 2 && string.IsNullOrEmpty(save.selectedHelperCharacterID))
            {
                save.selectedHelperCharacterID = save.selectedPlayerCharacterID == "conny" ? "mario" : "conny";
                WorkerManager.Instance.ReconcileHelper(save);
                Debug.Log($"[QA campania] AYUDANTE {save.selectedHelperCharacterID}");
            }
            foreach (var zona in ExpansionManager.Instance.GetAllExpansions())
            {
                if (EconomyManager.Instance.Coins < zona.costGold + 60000 || !ExpansionManager.Instance.CanUnlockExpansion(zona, out _)) continue;
                Debug.Log($"[QA campania] EXPANSION {zona.expansionID}: {ExpansionManager.Instance.UnlockExpansion(zona)}");
                break;
            }
        }

        private static string Estado()
        {
            if (EconomyManager.Instance == null || QuestManager.Instance == null) return "sin restaurante";
            var save = SaveManager.Instance.CurrentSave;
            var reloj = WorldClockManager.Instance;
            var zonas = ExpansionManager.Instance.GetAllExpansions().Where(z => ExpansionManager.Instance.IsExpansionUnlocked(z.expansionID)).Select(z => z.expansionID);
            var ayudantes = WorkerManager.Instance.activeWorkers.Count(w => w != null);
            return string.Join(" | ", new[]
            {
                $"plata {EconomyManager.Instance.Coins}", $"nivel {ProgressionManager.Instance.CurrentLevel}", $"xp {ProgressionManager.Instance.CurrentExperience}",
                $"reputacion {save.reputation}", $"dia {reloj.DayOfPlaythrough}", $"hora {reloj.CurrentHour}",
                $"misiones {string.Join(",", QuestManager.Instance.activeQuests.Where(q => q?.questData != null && !q.isCompleted).Select(q => q.questData.questID + ":" + q.currentProgress).OrderBy(q => q, StringComparer.Ordinal))}",
                $"zonas {string.Join(",", zonas)}", $"ayudantes {ayudantes}",
                $"mesas {Restaurant.Table.ActiveTables.Count()}", $"estaciones {Cooking.CookingStation.activeStations.Count()}",
                $"abierto {RestaurantOperatingManager.Instance.State}"
            });
        }

        private static void Comparar(string momento, string antes, string despues)
        {
            var a = antes.Trim().Split(new[] { " | " }, StringSplitOptions.None);
            var b = despues.Split(new[] { " | " }, StringSplitOptions.None);
            var cambios = new List<string>();
            for (int i = 0; i < Mathf.Min(a.Length, b.Length); i++) if (a[i] != b[i]) cambios.Add($"{a[i]} -> {b[i]}");
            Debug.Log($"[QA campania] {momento}: {(cambios.Count == 0 ? "TODO IGUAL" : "CAMBIO " + string.Join(" ; ", cambios))}");
        }

        private static void DiaNuevo(int dia) => Debug.Log($"[QA campania] DIA {dia}: servidos {servidos}, perdidos {perdidos}, {Estado()}");
        private static void Nivel(int nivel) => Debug.Log($"[QA campania] NIVEL {nivel} con {servidos} servidos");
        private static void Servido(object plato, object mesa) => servidos++;

        private static void SeFue(Customers.CustomerController cliente)
        {
            if (!pedidos.Remove(cliente.CustomerSessionId)) return;
            // Sale tanto quien se va molesto como quien ya comió: solo cuenta quien no alcanzó a comer.
            if (cliente.currentPatience > 0f) return;
            perdidos++;
            Debug.Log($"[QA campania] SE FUE {cliente.orderedDish?.recipeName}");
        }

        private static void Foto(string dir, string nombre) =>
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"camp_{fotos++:000}_{nombre}.png"));
    }
}
#endif
