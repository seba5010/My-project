using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.NPC;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Instala físicamente al Chef Matías y su puesto de recetas del Valle
    /// en la plaza de Vicuña (02_Restaurant) de manera idempotente sin editar el YAML de la escena.
    /// </summary>
    public static class ChefMatiasWorldBootstrap
    {
        private const string CitySceneName = "05_Vicuna";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnSceneLoaded()
        {
            EnsureChefMatiasInScene(SceneManager.GetActiveScene());
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureChefMatiasInScene(scene);
        }

        public static void EnsureChefMatiasInScene(Scene scene)
        {
            if (!scene.IsValid() || !VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(scene.name)) return;

            // Verificar si ya existe en la escena (solo dentro de sus raíces, no en otras escenas aditivas)
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root != null && root.GetComponentInChildren<ChefMatiasVendorController>(true) != null) return;
            }

            // Posición canónica en la zona comercial / plaza de Vicuña (fácil acceso, sin colisiones)
            Vector3 matiasPos = new Vector3(28.0f, 7.0f, 0f);

            GameObject matiasRoot = new GameObject("NPC_Chef_Matias");
            if (scene.isLoaded) SceneManager.MoveGameObjectToScene(matiasRoot, scene);
            matiasRoot.transform.position = matiasPos;

            // 1. Puesto rústico de mercado de fondo
            GameObject stallObj = new GameObject("Stall_Backdrop");
            stallObj.transform.SetParent(matiasRoot.transform, false);
            stallObj.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            var stallSR = stallObj.AddComponent<SpriteRenderer>();
            stallSR.sprite = (Resources.Load<Sprite>("Exterior/sign_stall_wood") is var spriteRef && spriteRef != null ? spriteRef
                          : (Resources.Load<Sprite>("Furniture/sign_wood") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                          : Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice")));
            stallSR.sortingOrder = 2;
            if (stallSR.sprite != null)
            {
                float w = stallSR.sprite.rect.width / stallSR.sprite.pixelsPerUnit;
                float h = stallSR.sprite.rect.height / stallSR.sprite.pixelsPerUnit;
                float maxDim = Mathf.Max(w, h);
                if (maxDim > 2.5f)
                {
                    float scale = 2.2f / maxDim;
                    stallObj.transform.localScale = new Vector3(scale, scale, 1f);
                }
            }

            // 2. Sprite del Chef Matías
            var charSO = (Resources.Load<CharacterSO>("Characters/maty_hermano") is var characterSORef && characterSORef != null ? characterSORef
                      : Resources.Load<CharacterSO>("Characters/seba"));
            var chefSR = matiasRoot.AddComponent<SpriteRenderer>();
            chefSR.sprite = charSO != null && charSO.normalPreview != null
                ? charSO.normalPreview
                : (charSO != null && charSO.normalMovementSprites != null && charSO.normalMovementSprites.Length > 0
                    ? charSO.normalMovementSprites[0]
                    : Resources.Load<Sprite>("UI/Phone/avatar_chef"));
            chefSR.sortingOrder = 5;
            if (chefSR.sprite != null)
            {
                float h = chefSR.sprite.rect.height / chefSR.sprite.pixelsPerUnit;
                if (h > 2.2f)
                {
                    float scale = 1.9f / h;
                    chefSR.transform.localScale = new Vector3(scale, scale, 1f);
                }
            }

            // 3. Colisionador e Interacción
            var col = matiasRoot.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 1.3f;

            // 4. Vendor Controller de Matías con catálogo rotativo
            var matiasVendor = matiasRoot.AddComponent<ChefMatiasVendorController>();
            matiasVendor.EvaluateWeeklyCatalogRotation(true);

            // 5. NPC Controller y datos narrativos
            var npc = matiasRoot.AddComponent<NPCController>();
            var npcData = ScriptableObject.CreateInstance<NPCSO>();
            npcData.npcID = "npc_chef_matias";
            npcData.npcName = "Chef Matías";
            npcData.roleTitle = "Maestro Culinario del Valle";
            npcData.characterReference = charSO;
            npcData.worldSprite = chefSR.sprite;
            npcData.vendorData = matiasVendor.vendorData;
            npcData.greetingDialogue = "¡Buenas, chef! Te he visto por acá y parece que recién estás empezando con tu restaurante.\n\nMira, yo llevo años aprendiendo recetas del Valle. ¿Qué te parece si le echas un vistazo a mi puesto?\n\nTodas las semanas traigo preparaciones distintas. Algunas son sencillitas, pero otras te van a exigir experiencia.\n\nY te cuento un secreto: las mejores recetas no siempre se compran. A veces hay que conversar con la gente, investigar y probar cosas nuevas en la cocina.\n\n¡Pasa a mirar, que algo bueno vas a encontrar!";

            npc.npcData = npcData;
            npc.vendorController = matiasVendor;

            Debug.Log("[ChefMatiasWorldBootstrap] Chef Matías instalado con éxito en la plaza de Vicuña.");
        }
    }
}
