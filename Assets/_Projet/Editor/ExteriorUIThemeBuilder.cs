#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools
{
    [InitializeOnLoad]
    public static class ExteriorUIThemeBuilder
    {
        private const string BasePath = "Assets/_Projet/Art/UI/MenusExternos/";
        private const string AssetPath = "Assets/_Projet/Resources/UI/ExteriorUITheme.asset";

        static ExteriorUIThemeBuilder()
        {
            EditorApplication.delayCall += BuildWhenReady;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                    EditorApplication.delayCall += BuildWhenReady;
            };
        }

        [MenuItem("Tools/Villa del Chef/UI Exterior/Reconstruir catálogo de tema")]
        public static void BuildTheme()
        {
            EnsureFolder("Assets/_Projet/Resources/UI");
            ExteriorUITheme theme = AssetDatabase.LoadAssetAtPath<ExteriorUITheme>(AssetPath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<ExteriorUITheme>();
                AssetDatabase.CreateAsset(theme, AssetPath);
            }

            theme.hudPanel = Sprite("03_Ventanas_Paneles_9Slice/panel_hud_9slice.png");
            theme.levelBar = Sprite("04_HUD_Comandas/barra_estado_nivel_9slice.png");
            theme.moneyBar = Sprite("04_HUD_Comandas/barra_estado_monedas_9slice.png");
            theme.clockBar = Sprite("04_HUD_Comandas/barra_estado_reloj_9slice.png");
            theme.orderListPanel = Sprite("04_HUD_Comandas/fondo_lista_comandas_9slice.png");
            theme.orderNormal = Sprite("04_HUD_Comandas/comanda_normal_9slice.png");
            theme.orderUrgent = Sprite("04_HUD_Comandas/comanda_urgente_9slice.png");
            theme.orderCompleted = Sprite("04_HUD_Comandas/comanda_completada_9slice.png");
            theme.orderCancelled = Sprite("04_HUD_Comandas/comanda_cancelada_9slice.png");
            theme.patienceTrack = Sprite("04_HUD_Comandas/barra_paciencia_pista_9slice.png");
            theme.patienceFill = Sprite("04_HUD_Comandas/barra_paciencia_relleno_9slice.png");
            theme.pinnedMission = Sprite("04_HUD_Comandas/mision_fijada_9slice.png");

            AssignButton(theme.woodButton, "boton_madera_compacto");
            AssignButton(theme.actionButton, "boton_accion_normal");
            AssignButton(theme.successButton, "boton_verde_normal");
            AssignButton(theme.dangerButton, "boton_peligro_normal");
            AssignButton(theme.parchmentButton, "boton_pergamino_normal");

            theme.kitchenWindow = Sprite("03_Ventanas_Paneles_9Slice/ventana_cocina_9slice.png");
            theme.experimentWindow = Sprite("03_Ventanas_Paneles_9Slice/ventana_experimentos_9slice.png");
            theme.ingredientsPanel = Sprite("03_Ventanas_Paneles_9Slice/panel_ingredientes_9slice.png");
            theme.recipeCard = Sprite("03_Ventanas_Paneles_9Slice/tarjeta_receta_9slice.png");
            theme.ingredientSlotNormal = Sprite("05_Cocina_Experimentos/slot_ingrediente_normal.png");
            theme.ingredientSlotSelected = Sprite("05_Cocina_Experimentos/slot_ingrediente_seleccionado.png");
            theme.ingredientSlotLocked = Sprite("05_Cocina_Experimentos/slot_ingrediente_bloqueado.png");
            theme.ingredientSlotIncompatible = Sprite("05_Cocina_Experimentos/slot_ingrediente_incompatible.png");
            theme.stationHeaders = new List<ExteriorUIStationHeader>
            {
                Header("parrilla"), Header("horno"), Header("batidora"), Header("juguera"),
                Header("microondas"), Header("tostadora"), Header("cafetera"), Header("marmita"),
                Header("procesador"), Header("prensa_lactea", "prensa"), Header("cocina"),
                Header("congelador"), Header("freidora"), Header("refrigerador")
            };

            theme.coinIcon = Sprite("08_Iconos_Acciones/icono_monedas.png");
            theme.clockIcon = Sprite("08_Iconos_Acciones/icono_reloj.png");
            theme.buildIcon = Sprite("08_Iconos_Acciones/icono_construir.png");
            theme.inventoryIcon = Sprite("08_Iconos_Acciones/icono_inventario.png");
            theme.missionsIcon = Sprite("08_Iconos_Acciones/icono_misiones.png");
            theme.experimentIcon = Sprite("08_Iconos_Acciones/icono_experimentar.png");
            theme.closeIcon = Sprite("08_Iconos_Acciones/icono_cerrar.png");

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            ExteriorUITheme.Reload();
            Debug.Log("[ExteriorUIThemeBuilder] Catálogo de menús externos actualizado.");
        }

        private static void BuildWhenReady()
        {
            if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.delayCall += BuildWhenReady;
                return;
            }
            if (!AssetDatabase.IsValidFolder(BasePath.TrimEnd('/'))) return;
            BuildTheme();
        }

        private static ExteriorUIStationHeader Header(string fileKey, string matchKey = null)
        {
            return new ExteriorUIStationHeader
            {
                key = string.IsNullOrEmpty(matchKey) ? fileKey : matchKey,
                sprite = Sprite($"05_Cocina_Experimentos/encabezado_estacion_{fileKey}_9slice.png")
            };
        }

        private static void AssignButton(ExteriorUIButtonSkin target, string prefix)
        {
            target.normal = Sprite($"02_Botones_9Slice/{prefix}_normal_9slice.png");
            target.highlighted = Sprite($"02_Botones_9Slice/{prefix}_hover_9slice.png");
            target.pressed = Sprite($"02_Botones_9Slice/{prefix}_presionado_9slice.png");
            target.disabled = Sprite($"02_Botones_9Slice/{prefix}_deshabilitado_9slice.png");
        }

        private static Sprite Sprite(string relativePath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(BasePath + relativePath);
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
