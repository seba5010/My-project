#if UNITY_EDITOR
namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// DEPRECADO — consolidado el 2026-10-18 en
    /// <see cref="VillaDelChef.Editor.MerchantCharacterSOGenerator"/>.
    ///
    /// Motivo de la consolidación: existían dos generadores con el mismo objetivo que
    /// escribían en rutas distintas:
    ///   - MerchantCharacterSOGenerator -> Assets/_Projet/Resources/Characters
    ///     (ruta que el runtime carga con Resources.Load&lt;CharacterSO&gt;("Characters/...")).
    ///   - MerchantCharacterAssetCreator -> Assets/_Projet/ScriptableObjects/Characters
    ///     (ruta que NO carga el runtime; generaba assets duplicados con otro set de
    ///     misiones y otro diálogo).
    ///
    /// Este archivo se conserva sólo para no romper llamadas antiguas. No tiene ítem de
    /// menú propio: la única entrada válida es
    /// Tools > Villa del Chef > Generar CharacterSO de Comerciantes.
    /// </summary>
    public static class MerchantCharacterAssetCreator
    {
        [System.Obsolete("Consolidado en VillaDelChef.Editor.MerchantCharacterSOGenerator. Usar Tools > Villa del Chef > Generar CharacterSO de Comerciantes.")]
        public static void CreateAllMerchantAssets()
        {
            VillaDelChef.Editor.MerchantCharacterSOGenerator.Generate();
        }
    }
}
#endif
