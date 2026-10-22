#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Recovery tool for saves that contain furniture IDs which can no longer be resolved.
    /// It never runs automatically: the menu asks for confirmation and creates a timestamped
    /// backup before removing only the broken entries (and any appliance mounted on them).
    /// </summary>
    public static class KitchenSaveRepairTool
    {
        private const string SaveFileName = "villadelchef_save.json";
        private const string MenuPath = "Tools/Villa del Chef/QA/Diagnose and Repair Invalid Saved Furniture";

        public static string DefaultSavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        [MenuItem(MenuPath, false, 40)]
        public static void DiagnoseAndRepairMenu()
        {
            string path = DefaultSavePath;
            if (!File.Exists(path))
            {
                EditorUtility.DisplayDialog(
                    "Reparar mobiliario guardado",
                    "No se encontró una partida en:\n" + path,
                    "Aceptar");
                return;
            }

            SaveData data;
            string parseError;
            if (!TryRead(path, out data, out parseError))
            {
                EditorUtility.DisplayDialog(
                    "Reparar mobiliario guardado",
                    "No se pudo leer la partida:\n" + parseError,
                    "Aceptar");
                return;
            }

            List<string> invalid = FindInvalidEntries(data);
            if (invalid.Count == 0)
            {
                EditorUtility.DisplayDialog(
                    "Reparar mobiliario guardado",
                    "Diagnóstico completado: no se encontraron muebles inválidos.\n\n" + path,
                    "Aceptar");
                return;
            }

            string preview = string.Join("\n", invalid.Take(12));
            if (invalid.Count > 12) preview += "\n… y " + (invalid.Count - 12) + " más.";

            bool confirmed = EditorUtility.DisplayDialog(
                "Reparar mobiliario guardado",
                "Se encontraron " + invalid.Count + " mueble(s) sin definición resoluble:\n\n" + preview +
                "\n\nSe creará un backup con marca de tiempo y se quitarán únicamente esas entradas. " +
                "El resto de la partida (posiciones, muebles, recetas, progreso e inventario) no se modificará.",
                "Reparar con backup",
                "Cancelar");

            if (!confirmed) return;

            string report;
            bool changed;
            bool ok = TryRepair(path, true, out changed, out report);
            EditorUtility.DisplayDialog(
                ok ? "Reparación completada" : "No se pudo reparar",
                report,
                "Aceptar");

            if (ok && changed)
            {
                AssetDatabase.Refresh();
                Debug.Log("[KitchenSaveRepairTool] " + report);
            }
        }

        public static List<string> FindInvalidEntries(SaveData data)
        {
            var invalid = new List<string>();
            if (data == null || data.placedFurniture == null) return invalid;

            var unresolved = new HashSet<string>(StringComparer.Ordinal);
            var unresolvedEntries = new List<PlacedFurnitureData>();
            var presentIds = new HashSet<string>(
                data.placedFurniture.Where(e => e != null && !string.IsNullOrEmpty(e.instanceID)).Select(e => e.instanceID),
                StringComparer.Ordinal);
            foreach (var entry in data.placedFurniture)
            {
                if (entry == null)
                {
                    invalid.Add("<null>");
                    continue;
                }

                bool missingDefinition = string.IsNullOrEmpty(entry.furnitureID) || ResolveFurniture(entry.furnitureID) == null;
                bool orphanMount = !string.IsNullOrEmpty(entry.surfaceHostID) && !presentIds.Contains(entry.surfaceHostID);
                if (missingDefinition || orphanMount)
                {
                    unresolvedEntries.Add(entry);
                    if (!string.IsNullOrEmpty(entry.instanceID)) unresolved.Add(entry.instanceID);
                }
            }

            // A mounted appliance whose host cannot be resolved is also unsafe to keep:
            // restoring it alone would leave it floating at floor level.
            bool changed;
            do
            {
                changed = false;
                foreach (var entry in data.placedFurniture)
                {
                    if (entry == null || unresolvedEntries.Contains(entry)) continue;
                    if (!string.IsNullOrEmpty(entry.surfaceHostID) && unresolved.Contains(entry.surfaceHostID))
                    {
                        unresolvedEntries.Add(entry);
                        if (!string.IsNullOrEmpty(entry.instanceID)) unresolved.Add(entry.instanceID);
                        changed = true;
                    }
                }
            } while (changed);

            foreach (var entry in unresolvedEntries)
            {
                invalid.Add(Label(entry));
            }

            return invalid;
        }

        public static bool TryRepair(string savePath, bool createBackup, out bool changed, out string report)
        {
            changed = false;
            report = string.Empty;

            SaveData data;
            string error;
            if (!TryRead(savePath, out data, out error))
            {
                report = error;
                return false;
            }

            var remove = new HashSet<PlacedFurnitureData>();
            if (data.placedFurniture != null)
            {
                var presentIds = new HashSet<string>(
                    data.placedFurniture.Where(e => e != null && !string.IsNullOrEmpty(e.instanceID))
                        .Select(e => e.instanceID), StringComparer.Ordinal);

                foreach (var entry in data.placedFurniture)
                {
                    if (entry == null) continue;
                    bool missingDefinition = string.IsNullOrEmpty(entry.furnitureID) || ResolveFurniture(entry.furnitureID) == null;
                    bool orphanMount = !string.IsNullOrEmpty(entry.surfaceHostID) && !presentIds.Contains(entry.surfaceHostID);
                    if (missingDefinition || orphanMount) remove.Add(entry);
                }

                bool grew;
                do
                {
                    grew = false;
                    var removedIds = new HashSet<string>(remove
                        .Where(e => e != null && !string.IsNullOrEmpty(e.instanceID))
                        .Select(e => e.instanceID), StringComparer.Ordinal);

                    foreach (var entry in data.placedFurniture)
                    {
                        if (entry == null || remove.Contains(entry)) continue;
                        if (!string.IsNullOrEmpty(entry.surfaceHostID) && removedIds.Contains(entry.surfaceHostID))
                        {
                            remove.Add(entry);
                            grew = true;
                        }
                    }
                } while (grew);
            }

            if (remove.Count == 0)
            {
                report = "Diagnóstico completado: no hay muebles inválidos que reparar.";
                return true;
            }

            string backupPath = string.Empty;
            string temp = savePath + ".repair.tmp";
            try
            {
                string directory = Path.GetDirectoryName(savePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

                if (createBackup)
                {
                    backupPath = savePath + ".repair-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".bak";
                    File.Copy(savePath, backupPath, true);
                }

                int before = data.placedFurniture.Count;
                data.placedFurniture.RemoveAll(e => e == null || remove.Contains(e));
                string json = JsonUtility.ToJson(data, true);

                File.WriteAllText(temp, json);
                var parsed = JsonUtility.FromJson<SaveData>(File.ReadAllText(temp));
                if (parsed == null || parsed.placedFurniture == null)
                    throw new IOException("La validación del JSON reparado falló.");

                if (File.Exists(savePath))
                {
                    try { File.Replace(temp, savePath, null, true); }
                    catch (PlatformNotSupportedException)
                    {
                        File.Copy(temp, savePath, true);
                        File.Delete(temp);
                    }
                }
                else
                {
                    File.Move(temp, savePath);
                }
                if (File.Exists(temp))
                {
                    try { File.Delete(temp); } catch { }
                }

                changed = true;
                report = "Se quitaron " + (before - data.placedFurniture.Count) + " entrada(s) inválida(s).\n" +
                         "Backup: " + backupPath + "\nPartida: " + savePath;
                return true;
            }
            catch (Exception ex)
            {
                report = "La reparación se canceló sin dejar cambios parciales: " + ex.Message;
                try { if (File.Exists(temp)) File.Delete(temp); } catch { }
                if (createBackup && !string.IsNullOrEmpty(backupPath) && File.Exists(backupPath))
                {
                    try { File.Delete(backupPath); } catch { }
                }
                return false;
            }
        }

        internal static FurnitureSO ResolveFurniture(string furnitureID)
        {
            if (string.IsNullOrEmpty(furnitureID)) return null;
            FurnitureSO so = Resources.Load<FurnitureSO>("Furniture/" + furnitureID)
                             ?? Resources.Load<FurnitureSO>(furnitureID);
            if (so == null) so = NPC.VendorController.ResolvePlaceableFurniture(furnitureID);
            return so;
        }

        private static bool TryRead(string path, out SaveData data, out string error)
        {
            data = null;
            error = string.Empty;
            try
            {
                if (!File.Exists(path))
                {
                    error = "No existe el archivo: " + path;
                    return false;
                }

                string json = File.ReadAllText(path);
                data = JsonUtility.FromJson<SaveData>(json);
                if (data == null)
                {
                    error = "El archivo no contiene un SaveData válido.";
                    return false;
                }
                if (data.placedFurniture == null) data.placedFurniture = new List<PlacedFurnitureData>();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static string Label(PlacedFurnitureData entry)
        {
            if (entry == null) return "<null>";
            return (string.IsNullOrEmpty(entry.furnitureID) ? "<sin id>" : entry.furnitureID) +
                   "@" + entry.gridX + "," + entry.gridY;
        }
    }
}
#endif
