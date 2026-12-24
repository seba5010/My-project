#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.UI;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_L4_12_R27")]
    public sealed class PulirSfxYR27EditModeTests
    {
        [Test]
        public void Prologue_MentorPortrait_IniciaDeshabilitadoSinSprite_R27()
        {
            GameObject go = null;
            try
            {
                go = new GameObject("VDC_Prologue_R27_Test");
                var ctrl = go.AddComponent<PrologueController>();

                MethodInfo ensure = typeof(PrologueController).GetMethod(
                    "EnsureEnhancedUIElements",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Assert.IsNotNull(ensure, "PrologueController debe exponer EnsureEnhancedUIElements para construir UI de prólogo.");
                ensure.Invoke(ctrl, null);

                Transform portrait = go.transform.Find("Step0_MentorIntroPanel/MentorPortrait");
                Assert.IsNotNull(portrait, "Debe existir el retrato de Don Mateo en el panel construido.");

                var img = portrait.GetComponent<Image>();
                Assert.IsNotNull(img, "El retrato debe tener Image.");
                Assert.IsNull(img.sprite, "El retrato no tiene sprite en construcción.");
                Assert.IsFalse(img.enabled, "R27: Image sin sprite no debe quedar habilitada (cuadro blanco).");
            }
            finally
            {
                if (go != null) Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Prologue_UpdateCharacterDisplay_SinPersonajes_DeshabilitaPreview_R27()
        {
            GameObject go = null;
            try
            {
                go = new GameObject("VDC_Prologue_R27_Preview_Test");
                var ctrl = go.AddComponent<PrologueController>();

                var previewGO = new GameObject("Preview", typeof(RectTransform), typeof(Image));
                previewGO.transform.SetParent(go.transform, false);
                var previewImg = previewGO.GetComponent<Image>();
                previewImg.sprite = null;
                previewImg.enabled = true; // estado inválido que el código debe corregir

                FieldInfo previewField = typeof(PrologueController).GetField("characterPreviewImage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Assert.IsNotNull(previewField, "PrologueController debe tener characterPreviewImage.");
                previewField.SetValue(ctrl, previewImg);

                MethodInfo update = typeof(PrologueController).GetMethod("UpdateCharacterDisplay", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(update, "PrologueController debe tener UpdateCharacterDisplay.");
                update.Invoke(ctrl, null);

                Assert.IsNull(previewImg.sprite, "No hay personaje cargado, el sprite debe quedar null.");
                Assert.IsFalse(previewImg.enabled, "R27: preview sin sprite/personaje no debe quedar habilitada (cuadro blanco).");
            }
            finally
            {
                if (go != null) Object.DestroyImmediate(go);
            }
        }
    }
}
#endif
