#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Editor
{
    /// <summary>
    /// GENERADOR CANÓNICO de los 7 CharacterSO de comerciantes NPC de Villa del Chef,
    /// con sus CharacterDialogueModifiers asociados.
    ///
    /// Escribe en Assets/_Projet/Resources/Characters y Resources/DialogueModifiers,
    /// que es la ruta que carga el runtime con Resources.Load&lt;CharacterSO&gt;("Characters/...").
    ///
    /// Consolidación 2026-10-18: MerchantCharacterAssetCreator (que escribía en
    /// ScriptableObjects/Characters, ruta no cargada en runtime) quedó como wrapper
    /// deprecado sin menú propio. No agregar un segundo generador de comerciantes.
    ///
    /// Ejecutar desde: Tools > Villa del Chef > Generar CharacterSO de Comerciantes
    /// </summary>
    public class MerchantCharacterSOGenerator : EditorWindow
    {
        [MenuItem("Tools/Villa del Chef/Generar CharacterSO de Comerciantes")]
        public static void Generate()
        {
            string charactersPath = "Assets/_Projet/Resources/Characters";
            string dialogueModifiersPath = "Assets/_Projet/Resources/DialogueModifiers";

            // Asegurar carpetas
            if (!AssetDatabase.IsValidFolder(charactersPath))
            {
                AssetDatabase.CreateFolder("Assets/_Projet/Resources", "Characters");
            }
            if (!AssetDatabase.IsValidFolder(dialogueModifiersPath))
            {
                AssetDatabase.CreateFolder("Assets/_Projet/Resources", "DialogueModifiers");
            }

            // Definición de los 7 comerciantes con sus diálogo modifiers
            var merchants = new[]
            {
                new MerchantDef
                {
                    id = "elena",
                    displayName = "Elena",
                    merchantType = CharacterSO.MerchantType.Elena,
                    preferredAttitude = NarrativeAttitude.Curioso,
                    description = "Dueña de la Verdulería. Experta en vegetales de temporada y planificación de compras.",
                    dialogueModifiers = new DialogueModDef
                    {
                        pragmaticoWeight = 0.3f,
                        curiosoWeight = 0.5f,
                        acogedorWeight = 0.2f,
                        greetingAtLevel3 = "¡Qué bueno verte por la verdulería!",
                        greetingAtLevel5 = "¡Hola! Ya tengo esas verduras frescas que te gustan.",
                        farewellAtLevel8 = "Vuelve pronto, que siempre hay algo nuevo del huerto.",
                        pragmaticoLine = "¡Buenas! Diga no más qué necesita para el menú de hoy, que tengo verduras fresquitas recién llegadas.",
                        curiosoLine = "¿Sabía que las verduras de la temporada salen más dulcecitas? Pase a ver el huerto y le cuento el secreto.",
                        acogedorLine = "¡Hola, mi niño! Siéntase como en casa y elija con calma; le guardé las mejores matas de tomate."
                    },
                    // Arco narrativo de 3 misiones por comerciante (generado por
                    // MerchantQuestArcGenerator; ver Character_Narrative_Vitacora.md §12).
                    relatedQuests = new[] { "quest_elena_01", "quest_elena_02", "quest_elena_03" }
                },
                new MerchantDef
                {
                    id = "bruno",
                    displayName = "Bruno",
                    merchantType = CharacterSO.MerchantType.Bruno,
                    preferredAttitude = NarrativeAttitude.Pragmatico,
                    description = "Carnicero del barrio. Especialista en higiene, cadena de frío y cortes de carne.",
                    dialogueModifiers = new DialogueModDef
                    {
                        pragmaticoWeight = 0.6f,
                        curiosoWeight = 0.2f,
                        acogedorWeight = 0.2f,
                        greetingAtLevel3 = "Buenos días, ¿qué corte necesita hoy?",
                        greetingAtLevel5 = "¡Eh! Traigo carne fresca de primera para tu restaurante.",
                        farewellAtLevel8 = "Que te vaya bien en la cocina, chef.",
                        pragmaticoLine = "Al grano, chef: ¿qué corte se lleva hoy? El filete está a punto y el precio es de amigo.",
                        curiosoLine = "¿Sabe por qué esta carne queda tiernecita? Venga, le muestro cómo la corto y le cuento el truco.",
                        acogedorLine = "¡Cómo está, vecino! Pase, pase; le guardé un lomo especial para la parrillada del domingo."
                    },
                    relatedQuests = new[] { "quest_bruno_01", "quest_bruno_02", "quest_bruno_03" }
                },
                new MerchantDef
                {
                    id = "tomas",
                    displayName = "Tomás",
                    merchantType = CharacterSO.MerchantType.Tomas,
                    preferredAttitude = NarrativeAttitude.Acogedor,
                    description = "Maestro panadero. Domina el tiempo de cocción, lotes y estimación de cantidades.",
                    dialogueModifiers = new DialogueModDef
                    {
                        pragmaticoWeight = 0.2f,
                        curiosoWeight = 0.3f,
                        acogedorWeight = 0.5f,
                        greetingAtLevel3 = "¡Hola! Acabo de sacar el pan del horno.",
                        greetingAtLevel5 = "Bienvenido a la panadería, aquí siempre huele rico.",
                        farewellAtLevel8 = "Vuelve cuando quieras, el horno está siempre caliente.",
                        pragmaticoLine = "El horno no espera, chef. Dígame cuánto pan necesita y se lo tengo en un dos por tres.",
                        curiosoLine = "¿Ha visto cómo crece la masa con el frío de la mañana? Venga a la cocina y le enseño el amasijo.",
                        acogedorLine = "¡Mi chef querido! Llegó justo, aún está calentito el pan. Tome, pruebe mientras conversamos."
                    },
                    relatedQuests = new[] { "quest_tomas_01", "quest_tomas_02", "quest_tomas_03" }
                },
                new MerchantDef
                {
                    id = "marina",
                    displayName = "Marina",
                    merchantType = CharacterSO.MerchantType.Marina,
                    preferredAttitude = NarrativeAttitude.Pragmatico,
                    description = "Pescadora de bahía. Conoce el orden de preparación del pescado y la creatividad de menú.",
                    dialogueModifiers = new DialogueModDef
                    {
                        pragmaticoWeight = 0.5f,
                        curiosoWeight = 0.3f,
                        acogedorWeight = 0.2f,
                        greetingAtLevel3 = "Pescado fresco del día, listo para cocinar.",
                        greetingAtLevel5 = "¡Chef! Tengo los mejores mariscos de la costa.",
                        farewellAtLevel8 = "Cocina con cariño, que el mar te lo devuelve.",
                        pragmaticoLine = "Diga no más: ¿venta o encargo? El pescado está saliendo ahora mismo del hielo.",
                        curiosoLine = "Mire que interesante viene la marea hoy... Venga, le muestro cómo elegir un pescado de verdad.",
                        acogedorLine = "¡Hola, corazón! Llegué del muelle y me acordé de usted; tengo algo rico para su cocina."
                    },
                    relatedQuests = new[] { "quest_marina_01", "quest_marina_02", "quest_marina_03" }
                },
                new MerchantDef
                {
                    id = "amelia",
                    displayName = "Amelia",
                    merchantType = CharacterSO.MerchantType.Amelia,
                    preferredAttitude = NarrativeAttitude.Acogedor,
                    description = "Hotel Viento Tibio. Gestiona capacidad, sustitución de ingredientes y rituales de cierre.",
                    dialogueModifiers = new DialogueModDef
                    {
                        pragmaticoWeight = 0.3f,
                        curiosoWeight = 0.2f,
                        acogedorWeight = 0.5f,
                        greetingAtLevel3 = "Buenas tardes, ¿en qué puedo ayudar con el servicio?",
                        greetingAtLevel5 = "¡Hola! Aquí tienes todo para que tu restaurante brille.",
                        farewellAtLevel8 = "Que tenga una excelente noche de servicio.",
                        pragmaticoLine = "Bienvenido al Viento Tibio. Cuénteme qué necesita y lo coordinamos sin demoras, chef.",
                        curiosoLine = "¿Le gustaría conocer los secretos del valle? Pase al spa y le cuento de las aguas termales.",
                        acogedorLine = "¡Qué gusto verlo! Siéntese, respire hondo; aquí lo esperamos como en casa."
                    },
                    relatedQuests = new[] { "quest_amelia_01", "quest_amelia_02", "quest_amelia_03" }
                },
                new MerchantDef
                {
                    id = "lucas",
                    displayName = "Lucas",
                    merchantType = CharacterSO.MerchantType.Lucas,
                    preferredAttitude = NarrativeAttitude.Pragmatico,
                    description = "Quesero y carpintero. Especialista en organización, orientación y decisiones no irrevocables.",
                    dialogueModifiers = new DialogueModDef
                    {
                        pragmaticoWeight = 0.5f,
                        curiosoWeight = 0.3f,
                        acogedorWeight = 0.2f,
                        greetingAtLevel3 = "Hola, ¿busca algún mueble o equipo para la cocina?",
                        greetingAtLevel5 = "¡Chef! Tengo justo lo que necesita para su restaurante.",
                        farewellAtLevel8 = "Todo queda a su disposición, cuando lo necesite.",
                        pragmaticoLine = "Directo, chef: ¿qué mueble, queso o herramienta necesita? Tengo todo a mano.",
                        curiosoLine = "Cada queso tiene su tiempo de maduración, ¿sabía? Venga, le muestro la bodega y le cuento.",
                        acogedorLine = "¡Amigo mío, bienvenido! Pruebe este mantecoso con pan amasado y me cuenta qué tal."
                    },
                    relatedQuests = new[] { "quest_lucas_01", "quest_lucas_02", "quest_lucas_03" }
                },
                new MerchantDef
                {
                    id = "sofia",
                    displayName = "Sofía",
                    merchantType = CharacterSO.MerchantType.Sofia,
                    preferredAttitude = NarrativeAttitude.Curioso,
                    description = "Especialista en especias y condimentos. Gestiona asignación de pedidos, recuperación de errores y retroalimentación.",
                    dialogueModifiers = new DialogueModDef
                    {
                        pragmaticoWeight = 0.2f,
                        curiosoWeight = 0.6f,
                        acogedorWeight = 0.2f,
                        greetingAtLevel3 = "¡Hola! ¿Qué especias busca hoy?",
                        greetingAtLevel5 = "¡Bienvenido! Tengo nuevas especias que le encantarán.",
                        farewellAtLevel8 = "Experimente con sabores, chef. La cocina es arte.",
                        pragmaticoLine = "Rápido y sabroso: dígame qué le falta al plato y le armo el condimento preciso.",
                        curiosoLine = "¿Sabe qué trae el merkén de verdad, chef? Acérquese, huela esto y le cuento el secreto.",
                        acogedorLine = "¡Hola, lindo! Le guardé especias fresquitas pensando en su cocina. ¡Pruebe no más!"
                    },
                    relatedQuests = new[] { "quest_sofia_01", "quest_sofia_02", "quest_sofia_03" }
                }
            };

            int created = 0;

            foreach (var m in merchants)
            {
                // Crear o actualizar CharacterDialogueModifiers
                string modFileName = $"dialogue_mod_{m.id}.asset";
                string modPath = $"{dialogueModifiersPath}/{modFileName}";
                CharacterDialogueModifiers mod = AssetDatabase.LoadAssetAtPath<CharacterDialogueModifiers>(modPath);

                if (mod == null)
                {
                    mod = ScriptableObject.CreateInstance<CharacterDialogueModifiers>();
                    mod.pragmaticoWeight = m.dialogueModifiers.pragmaticoWeight;
                    mod.curiosoWeight = m.dialogueModifiers.curiosoWeight;
                    mod.acogedorWeight = m.dialogueModifiers.acogedorWeight;
            mod.remembersCompletedMissions = true;
                    mod.greetingAtLevel3 = m.dialogueModifiers.greetingAtLevel3;
                    mod.greetingAtLevel5 = m.dialogueModifiers.greetingAtLevel5;
                    mod.farewellAtLevel8 = m.dialogueModifiers.farewellAtLevel8;
                    mod.pragmaticoLine = m.dialogueModifiers.pragmaticoLine;
                    mod.curiosoLine = m.dialogueModifiers.curiosoLine;
                    mod.acogedorLine = m.dialogueModifiers.acogedorLine;
                    AssetDatabase.CreateAsset(mod, modPath);
                    created++;
                    Debug.Log($"[MerchantCharacterSOGenerator] Creado DialogueModifiers: {modPath}");
                }
                else
                {
                    // Actualizar valores si ya existe
                    bool dirty = false;
                    if (mod.pragmaticoWeight != m.dialogueModifiers.pragmaticoWeight) { mod.pragmaticoWeight = m.dialogueModifiers.pragmaticoWeight; dirty = true; }
                    if (mod.curiosoWeight != m.dialogueModifiers.curiosoWeight) { mod.curiosoWeight = m.dialogueModifiers.curiosoWeight; dirty = true; }
                    if (mod.acogedorWeight != m.dialogueModifiers.acogedorWeight) { mod.acogedorWeight = m.dialogueModifiers.acogedorWeight; dirty = true; }
                    if (mod.greetingAtLevel3 != m.dialogueModifiers.greetingAtLevel3) { mod.greetingAtLevel3 = m.dialogueModifiers.greetingAtLevel3; dirty = true; }
                    if (mod.greetingAtLevel5 != m.dialogueModifiers.greetingAtLevel5) { mod.greetingAtLevel5 = m.dialogueModifiers.greetingAtLevel5; dirty = true; }
                    if (mod.farewellAtLevel8 != m.dialogueModifiers.farewellAtLevel8) { mod.farewellAtLevel8 = m.dialogueModifiers.farewellAtLevel8; dirty = true; }
                    if (mod.pragmaticoLine != m.dialogueModifiers.pragmaticoLine) { mod.pragmaticoLine = m.dialogueModifiers.pragmaticoLine; dirty = true; }
                    if (mod.curiosoLine != m.dialogueModifiers.curiosoLine) { mod.curiosoLine = m.dialogueModifiers.curiosoLine; dirty = true; }
                    if (mod.acogedorLine != m.dialogueModifiers.acogedorLine) { mod.acogedorLine = m.dialogueModifiers.acogedorLine; dirty = true; }
                    if (dirty) EditorUtility.SetDirty(mod);
                }

                // Crear o actualizar CharacterSO del comerciante
                string charFileName = $"{m.id}.asset";
                string charPath = $"{charactersPath}/{charFileName}";
                CharacterSO charSO = AssetDatabase.LoadAssetAtPath<CharacterSO>(charPath);

                if (charSO == null)
                {
                    charSO = ScriptableObject.CreateInstance<CharacterSO>();
                    charSO.characterID = m.id;
                    charSO.displayName = m.displayName;
                    charSO.selectableAsPlayer = false;
                    charSO.selectableAsHelper = false;
                    charSO.canAppearAsCustomer = false;
                    charSO.isMerchant = true;
                    charSO.merchantType = m.merchantType;
                    charSO.preferredAttitude = m.preferredAttitude;
                    charSO.relationshipLevel = 0;
                    charSO.currentStoryChapter = 0;
                    charSO.hasStoryArc = true;
                    charSO.dialogueModifiers = mod;
                    charSO.relatedQuests = new List<string>(m.relatedQuests);
                    charSO.description = m.description;
                    AssetDatabase.CreateAsset(charSO, charPath);
                    created++;
                    Debug.Log($"[MerchantCharacterSOGenerator] Creado CharacterSO: {charPath}");
                }
                else
                {
                    // Actualizar campos si ya existe
                    bool dirty = false;
                    if (charSO.displayName != m.displayName) { charSO.displayName = m.displayName; dirty = true; }
                    if (charSO.isMerchant != true) { charSO.isMerchant = true; dirty = true; }
                    if (charSO.canAppearAsCustomer) { charSO.canAppearAsCustomer = false; dirty = true; }
                    if (charSO.selectableAsPlayer) { charSO.selectableAsPlayer = false; dirty = true; }
                    if (charSO.selectableAsHelper) { charSO.selectableAsHelper = false; dirty = true; }
                    if (charSO.hasStoryArc != true) { charSO.hasStoryArc = true; dirty = true; }
                    if (charSO.merchantType != m.merchantType) { charSO.merchantType = m.merchantType; dirty = true; }
                    if (charSO.preferredAttitude != m.preferredAttitude) { charSO.preferredAttitude = m.preferredAttitude; dirty = true; }
                    if (charSO.dialogueModifiers != mod) { charSO.dialogueModifiers = mod; dirty = true; }
                    if (QuestsDiffer(charSO.relatedQuests, m.relatedQuests))
                    {
                        charSO.relatedQuests = new List<string>(m.relatedQuests);
                        dirty = true;
                    }
                    if (dirty) EditorUtility.SetDirty(charSO);
                }

                // Enlazar miniaturas si faltan: npc_<id> y portrait_<id> viven en Art/Characters/NPC.
                // No se sobrescriben previews ya asignados manualmente.
                bool spriteDirty = false;
                if (charSO.normalPreview == null)
                {
                    Sprite preview = FindSpriteByName("npc_" + m.id);
                    if (preview != null) { charSO.normalPreview = preview; spriteDirty = true; }
                }
                if (charSO.portrait == null)
                {
                    Sprite portrait = FindSpriteByName("portrait_" + m.id);
                    if (portrait != null) { charSO.portrait = portrait; spriteDirty = true; }
                }
                if (spriteDirty) EditorUtility.SetDirty(charSO);
            }

            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog(
                "CharacterSO de Comerciantes",
                $"Se generaron/actualizaron {created} assets de comerciantes correctamente.\n\nRuta: {charactersPath}",
                "Aceptar"
            );

            Debug.Log($"[MerchantCharacterSOGenerator] Generación completada. {created} assets creados/actualizados.");
        }

        private static bool QuestsDiffer(List<string> current, string[] expected)
        {
            if (current == null || expected == null || current.Count != expected.Length) return true;
            for (int i = 0; i < expected.Length; i++)
            {
                if (current[i] != expected[i]) return true;
            }
            return false;
        }

        private static Sprite FindSpriteByName(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName)) return null;
            string[] guids = AssetDatabase.FindAssets(spriteName + " t:Sprite");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != spriteName) continue;
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null) return sprite;
            }
            return null;
        }

        private class MerchantDef
        {
            public string id;
            public string displayName;
            public CharacterSO.MerchantType merchantType;
            public NarrativeAttitude preferredAttitude;
            public string description;
            public DialogueModDef dialogueModifiers;
            public string[] relatedQuests;
        }

        private class DialogueModDef
        {
            public float pragmaticoWeight;
            public float curiosoWeight;
            public float acogedorWeight;
            public string greetingAtLevel3;
            public string greetingAtLevel5;
            public string farewellAtLevel8;
            // Fase 5 (localización es-CL): líneas de apertura por actitud del jugador.
            public string pragmaticoLine;
            public string curiosoLine;
            public string acogedorLine;
        }
    }
}
#endif
