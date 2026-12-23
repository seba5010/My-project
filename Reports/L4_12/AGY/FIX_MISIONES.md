# Villa del Chef · Correcciones de misiones N1–5 · 22 de diciembre de 2026

Se revisaron los nueve hallazgos de `AUDIT_MISIONES_N1_5.md` para el lanzamiento con la ciudad cerrada. Se implementaron los siete solicitados. Las referencias corresponden a `Assets/_Projet/`. Los scripts de pruebas y generadores están en `Scripts/Core/Editor/` y las misiones en `Resources/Quests/`.

## 1. Secundarias visibles y cobrables

Las misiones antiguas heredan Secundaria sin arco ni comerciante (`Scripts/ScriptableObjects/QuestSO.cs:81,120`). La pestaña Historia ahora las incluye, ordena primero las listas y permite cobrarlas con la validación existente (`Scripts/UI/PhoneUIController.Missions.cs:138,340,808–816`). El cobro libera el cupo mediante `Scripts/Managers/QuestManager.cs:1321,1411`. Las cobradas aparecen en Hechas.

El HUD respeta la misión fijada. Sin fijación, si el objetivo principal aún no se puede cobrar, muestra una secundaria cobrable. Al pulsar abre la pestaña correspondiente (`Scripts/UI/QuestHUDTrackerUI.cs:729–747,785` y `Scripts/UI/PhoneUIController.Missions.cs:61`).

## 2. Actitud del jugador

El filtro descartaba los bloqueos por actitud. Ahora se comprueban primero el orden, los requisitos y el nivel. Cuando solo falta cambiar la actitud, Comerciantes muestra la razón y tres botones. Seleccionar uno llama a `DialogueManager.SetPlayerAttitude`, marca la partida para guardar y reconstruye la pantalla. Aceptar sigue siendo una acción separada.

- `Scripts/Managers/QuestManager.cs:559–619` distingue nivel y actitud.
- `Scripts/UI/PhoneUIController.Missions.cs:542,639–644,664–681` conserva la oferta y crea los controles.
- `Scripts/Characters/DialogueManager.cs:305–319` sincroniza jugador y gestor de misiones.

## 3. Nivel y vista previa de las 20 historias de cocina

Se cotejaron los 20 objetivos por ID con sus recetas. Se cambió únicamente `requiredLevel` en 19 historias. La 02 ya coincidía. La igualdad solicitada también reduce niveles cuando la receta se desbloquea antes. No se editaron recetas. En Comerciantes, una oferta bloqueada por nivel muestra el nivel efectivo sin botón Aceptar (`Scripts/Managers/QuestManager.cs:502–517,603–609` y `Scripts/UI/PhoneUIController.Missions.cs:529–550,639–650`).

| Quests/HistoriasRestaurante | Resources/Recipes | Nivel |
|---|---|---:|
| `quest_hist_01.asset:35` | `rec_humitas.asset:33` | 10 |
| `quest_hist_02.asset:35` | `prep_cocer_ing_choclo.asset:37` | 1 |
| `quest_hist_03.asset:35` | `rec_completo_italiano.asset:37` | 1 |
| `quest_hist_04.asset:35` | `rec_empanada_pino.asset:33` | 6 |
| `quest_hist_05.asset:35` | `rec_cazuela_pollo.asset:42` | 8 |
| `quest_hist_06.asset:35` | `rec_churrasco_italiano.asset:37` | 4 |
| `quest_hist_07.asset:35` | `rec_humitas.asset:33` | 10 |
| `quest_hist_08.asset:35` | `prep_cocer_ing_choclo.asset:37` | 1 |
| `quest_hist_09.asset:35` | `rec_completo_italiano.asset:37` | 1 |
| `quest_hist_10.asset:35` | `rec_empanada_pino.asset:33` | 6 |
| `quest_hist_11.asset:35` | `rec_cazuela_pollo.asset:42` | 8 |
| `quest_hist_12.asset:35` | `rec_churrasco_italiano.asset:37` | 4 |
| `quest_hist_13.asset:35` | `rec_humitas.asset:33` | 10 |
| `quest_hist_14.asset:35` | `prep_asar_ing_choclo.asset:37` | 1 |
| `quest_hist_15.asset:35` | `rec_completo_italiano.asset:37` | 1 |
| `quest_hist_16.asset:35` | `rec_empanada_pino.asset:33` | 6 |
| `quest_hist_17.asset:35` | `rec_cazuela_pollo.asset:42` | 8 |
| `quest_hist_18.asset:35` | `rec_churrasco_italiano.asset:37` | 4 |
| `quest_hist_19.asset:35` | `rec_humitas.asset:33` | 10 |
| `quest_hist_20.asset:35` | `rec_completo_italiano.asset:37` | 1 |

## 5. Huerta antes de Tomás y Reputación

`story_05_tomas.asset:38` y `story_06_reputacion.asset:38` exigen haber cobrado `story_04_huerta`. Se aplicó el mismo requisito a `quest_tomas_01.asset:38` para que la oferta del teléfono no adelante el hito. Se conservaron los demás requisitos. El generador reproduce el orden en `StoryQuestGenerator.cs:115,124,219`.

La 04 entra tras la 03 al alcanzar N2 aunque falte la compra. Muestra el cartel HUERTO, nivel 2, $30.000 y una estrella de maestría, leídos de `Resources/Expansions/exp_crops.asset:25–27`. Tras comprar, vuelve al objetivo de cosecha. Las otras secundarias de cultivo siguen requiriendo la expansión (`Scripts/Managers/QuestManager.cs:531–536,794–801,1842`). Si una partida antigua adelantó la 05 o 06, se conserva el progreso pendiente sin ocupar el cupo de la 04. Los cobros previos se respetan (`QuestManager.cs:970–972,1154–1162,2108`).

## 7. Hervidor para Tomás

`Resources/CraftingRecipes/craft_te.asset:23` exige la estación 11, Hervidor (`Scripts/ScriptableObjects/CraftingRecipeSO.cs:19` y `Scripts/Managers/CraftingManager.cs:135,217`). La pista de `quest_tomas_02.asset:41` indica comprarlo y colocarlo en Construir. Se muestra junto al objetivo activo en el teléfono y como pista en el HUD (`Scripts/UI/PhoneUIController.Missions.cs:689,730`, `Scripts/UI/QuestHUDTrackerUI.cs:560`, `MerchantQuestArcGenerator.cs:73–78,291`).

## 8. Mesón de Lucas

`quest_lucas_02.asset:17` y `MerchantQuestArcGenerator.cs:420` indican «Deja instalado 1 mesón de trabajo». Se mantiene el cómputo retroactivo del mesón ya instalado (`Scripts/Managers/QuestManager.cs:639,1741,1775–1779`).

## 9. Tutorial y encargos por teléfono

Se reutiliza la comprobación del tutorial de Historia, incluido el caso de una partida que ya lo terminó. Durante el tutorial se bloquean la aceptación directa y las ofertas de Misiones y se oculta la acción de aceptar en Mensajes (`Scripts/Managers/QuestManager.cs:521–526,559–572,627,784`, `Scripts/UI/PhoneUIController.Missions.cs:534,604`, `Scripts/UI/PhoneMessageUI.cs:714`).

Descripción y pista remiten a Misiones del teléfono en `story_03_elena.asset:16–17,41`, `story_05_tomas.asset:17,42`, `story_07_bruno.asset:17,41`, `story_08_sofia.asset:17,41` y `story_10_lucas.asset:17,41`. También se retiró la visita del título de Elena. El generador conserva los textos en `StoryQuestGenerator.cs:95,100,118,136,145,163`.

## Pruebas y verificación

Se agregaron seis pruebas EditMode en `MisionesN15FixEditModeTests.cs`. Usan un guardado en memoria, aíslan los gestores y eventos, acceden por reflexión a miembros no públicos y preparan el estado sin depender de Awake ni Start.

| Línea | Cobertura |
|---|---|
| 99 | Seguimiento, cobro único por botón, liberación de cupo y paso a Hechas |
| 132 | Cambio a Curioso y aceptación de Elena desde la tarjeta |
| 153 | Tutorial activo y partida con tutorial completado |
| 171 | Niveles y ofertas de las 20 historias |
| 190 | Textos de las cinco introducciones, hervidor y mesón |
| 205 | Recuperación del progreso de Reputación tras cobrar la huerta |

Se actualizaron expectativas anteriores en `QuestColumnEditModeTests.cs:569,734`, `QuestTrackerEditModeTests.cs:88`, `LanzSoloRestauranteEditModeTests.cs:255` e `HistoriasCocinaEditModeTests.cs:98`.

La validación estática confirmó los 20 pares historia–receta, los tres requisitos de huerta y las cinco descripciones con sus pistas. Roslyn del SDK 10.0.401 procesó los archivos de los proyectos con sus referencias y constantes. Se incluyó explícitamente el archivo nuevo en la respuesta de Editor cuando faltaba en el proyecto. Registros en `Temp/MisionesN15Roslyn/`.

- **Assembly-CSharp** procesó 385 fuentes sin errores en los archivos de misiones. El único error global fue CS1623 en `Scripts/Customers/CustomerController.cs:2795`, archivo de otro agente que se dejó intacto.
- **Assembly-CSharp-Editor** compiló 325 fuentes con cero errores, incluidas las seis pruebas nuevas, contra la última DLL de runtime compilada correctamente en esta sesión.

## Pendientes

- Repetir la compilación conjunta tras la corrección externa. Claude tiene pendiente ejecutar EditMode y validar las tarjetas en móvil y PC. No se ejecutó Unity.
- **Hallazgo 4**, fuera del alcance solicitado. Las recetas automáticas cuentan al cocinar y entregar después de aceptar. El objetivo dinámico ya lo expresa, pero algunas descripciones de los assets aún hablan de experimentar (`Scripts/Managers/QuestManager.cs:550–555,1229–1259` y `HistoriasRestaurante/quest_hist_01.asset:17`).
- **Hallazgo 6**, fuera del alcance solicitado. La diaria de 5.000 sigue disponible desde N1 y excluye recompensas, reembolsos y ventas de muebles. El cambio de día reemplaza las diarias (`Daily/daily_02_earn_5000.asset:21,35`, `Scripts/Economy/EconomyManager.cs:255`, `Scripts/Managers/QuestManager.cs:1967`).
