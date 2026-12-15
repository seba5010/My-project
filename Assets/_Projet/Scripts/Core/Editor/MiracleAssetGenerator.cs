using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// L3-07: crea o actualiza los 4 Milagros del GDD §17.2 en Resources/Miracles.
    /// Idempotente. No toca los milagros previos (fuego_elqui, cosecha_dorada, gracia_culinaria, inspiracion_mistral).
    /// Batch: -executeMethod VillaDelChef.EditorTools.MiracleAssetGenerator.GenerateGddMiracles (sin Exit, R30).
    /// Regla GDD: milagro más fuerte = recarga más exigente y fatiga breve.
    /// </summary>
    public static class MiracleAssetGenerator
    {
        private const string MiraclesFolder = "Assets/_Projet/Resources/Miracles";
        private const string IconFolder = "Assets/_Projet/Art/UI/Miracles";

        private struct Def
        {
            public string id, name, desc, icon;
            public MiracleSO.MiracleType type;
            public float duration, cooldown, fatigue;
            public float cook, move, rep, crit, patience;
            public MiracleSO.MiracleFeat feat;
            public int featTarget;
            public Color color;
        }

        [MenuItem("Tools/Villa del Chef/Milagros/Generar Milagros GDD")]
        public static void GenerateGddMiracles()
        {
            if (!AssetDatabase.IsValidFolder(MiraclesFolder))
                AssetDatabase.CreateFolder("Assets/_Projet/Resources", "Miracles");

            Def[] defs =
            {
                new Def { id = "milagro_manos_rapidas", name = "Manos Rápidas", icon = "miracle_manos_rapidas",
                    desc = "Tus manos vuelan: cocinas un 35% más rápido durante 15 s.",
                    type = MiracleSO.MiracleType.Speed, duration = 15f, cooldown = 120f, fatigue = 6f,
                    cook = 1.35f, move = 1f, rep = 1f, crit = 0f, patience = 1f,
                    feat = MiracleSO.MiracleFeat.ClientesAtendidos, featTarget = 10,
                    color = new Color(1f, 0.78f, 0.25f) },
                new Def { id = "milagro_enfoque_total", name = "Enfoque Total", icon = "miracle_enfoque_total",
                    desc = "Concentración de chef: +25% velocidad de preparación y 15% de platos perfectos durante 20 s.",
                    type = MiracleSO.MiracleType.Mastery, duration = 20f, cooldown = 180f, fatigue = 8f,
                    cook = 1.25f, move = 1f, rep = 1f, crit = 0.15f, patience = 1f,
                    feat = MiracleSO.MiracleFeat.RecetasDesbloqueadas, featTarget = 6,
                    color = new Color(0.35f, 0.75f, 1f) },
                new Def { id = "milagro_servicio_impecable", name = "Servicio Impecable", icon = "miracle_servicio_impecable",
                    desc = "Atiendes y entregas un 30% más rápido y ganas +15% de reputación durante 20 s.",
                    type = MiracleSO.MiracleType.Blessing_Service, duration = 20f, cooldown = 180f, fatigue = 8f,
                    cook = 1f, move = 1.30f, rep = 1.15f, crit = 0f, patience = 1f,
                    feat = MiracleSO.MiracleFeat.ClientesAtendidos, featTarget = 50,
                    color = new Color(0.45f, 0.85f, 0.45f) },
                new Def { id = "milagro_tiempo_lento", name = "Tiempo Lento", icon = "miracle_tiempo_lento",
                    desc = "El salón respira: la paciencia de los clientes baja a la mitad de velocidad durante 12 s.",
                    type = MiracleSO.MiracleType.Blessing, duration = 12f, cooldown = 300f, fatigue = 10f,
                    cook = 1f, move = 1f, rep = 1f, crit = 0f, patience = 0.5f,
                    feat = MiracleSO.MiracleFeat.NivelAlcanzado, featTarget = 8,
                    color = new Color(0.55f, 0.45f, 0.95f) },
            };

            foreach (var d in defs)
            {
                string path = $"{MiraclesFolder}/{d.id}.asset";
                var so = AssetDatabase.LoadAssetAtPath<MiracleSO>(path);
                bool isNew = so == null;
                if (isNew) so = ScriptableObject.CreateInstance<MiracleSO>();

                so.miracleID = d.id;
                so.miracleName = d.name;
                so.description = d.desc;
                so.miracleType = d.type;
                so.duration = d.duration;
                so.cooldown = d.cooldown;
                so.fatigueDuration = d.fatigue;
                so.cookSpeedMultiplierDuringFatigue = 0.85f;
                so.moveSpeedMultiplierDuringFatigue = 0.85f;
                so.cookSpeedMultiplier = d.cook;
                so.moveSpeedMultiplier = d.move;
                so.goldMultiplier = 1f;
                so.xpMultiplier = 1f;
                so.reputationMultiplier = d.rep;
                so.criticalChance = d.crit;
                so.ingredientCostReduction = 0f;
                so.customerPatienceDecayMultiplier = d.patience;
                so.healsStress = false;
                so.revivesBurnedDish = false;
                so.unlockFeat = d.feat;
                so.unlockFeatTarget = d.featTarget;
                so.unlockLevel = 1;
                so.miraclePointsCost = 0;
                so.miracleColor = d.color;

                // Ícono solo si el arte ya fue integrado; si no, queda null (el botón oculta la imagen, R27).
                var icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconFolder}/{d.icon}.png");
                if (icon != null) so.icon = icon;

                if (isNew) AssetDatabase.CreateAsset(so, path);
                else EditorUtility.SetDirty(so);
                Debug.Log($"[MiracleAssetGenerator] {(isNew ? "Creado" : "Actualizado")}: {d.id}");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
