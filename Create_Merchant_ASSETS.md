# Creating Merchant CharacterSO Assets - Villa del Chef

> **HISTÓRICO / DEPRECADO (2026-10-18).** Este instructivo describe el generador
> `MerchantCharacterAssetCreator`, que escribía en `Assets/_Projet/ScriptableObjects/Characters/`
> (ruta no cargada en runtime). Fue consolidado en `MerchantCharacterSOGenerator`, que escribe en
> `Assets/_Projet/Resources/Characters/` y asigna miniaturas y misiones reales.
>
> **Ruta vigente:** `Tools > Villa del Chef > Generar CharacterSO de Comerciantes`.
> Ver `Character_Narrative_Vitacora.md` §11 para el estado verificado. El contenido de abajo
> se conserva sólo como historial de diseño; no ejecutarlo como fuente de verdad.

## Instructions for Unity Editor

Create 7 CharacterSO assets in Unity at:
`Assets/_Projet/ScriptableObjects/Characters/`

Each asset should be configured as follows:

---

### 1. elena.asset (Elena - Vegetable Merchant)

**Inspector Setup:**
- **Name**: Elena
- **Merchant Type**: Vegetable specialist
- **Relationship Level**: 0 (starts at 0)
- **Preferred Attitude**: Pragmatico (default)
- **Has Story Arc**: true
- **Current Story Chapter**: 0

**Related Quests (mission IDs):**
- `merchant_vegetable_intro_01`
- `merchant_vegetable_mid_01`
- `merchant_vegetable_end_01`

**Dialogue Modifiers:**
- pragmaticoWeight: 0.6
- curiosoWeight: 0.3
- acogedorWeight: 0.1
- remembersCompletedMissions: true
- greetingAtLevel3: "¡Hola de nuevo! ¿Ya conseguiste los tomates?"
- greetingAtLevel5: "Veo que te interesa mi huerta, amigo. Cuéntame más sobre tus cultivos."
- farewellAtLevel8: "Que tengas un buen viaje. Siempre es un placer verte."

**Sprite Setup:**
- normalMovementSprites: elena_movement (PPU 100)
- blackChefAnimator: elena_black_chef (if applicable)
- whiteChefAnimator: elena_white_chef (if applicable)

---

### 2. bruno.asset (Bruno - Meat/Hygiene Merchant)

**Inspector Setup:**
- **Name**: Bruno
- **Merchant Type**: Meat and hygiene specialist
- **Relationship Level**: 0
- **Preferred Attitude**: Curioso (default - different from others)
- **Has Story Arc**: true
- **Current Story Chapter**: 0

**Related Quests:**
- `merchant_meat_hygiene_01`
- `merchant_meat_hygiene_02`
- `merchant_meat_hygiene_03`

**Dialogue Modifiers:**
- pragmaticoWeight: 0.2
- curiosoWeight: 0.7
- acogedorWeight: 0.1
- remembersCompletedMissions: true
- greetingAtLevel3: "¡Bruno aquí! ¿Necesitas carne fresca?"
- greetingAtLevel5: "Mi conocimiento sobre cortes y preparación es amplio. Pregunta lo que quieras."
- farewellAtLevel8: "Cuidado con la carne. Un buen cocinero respeta los ingredientes."

**Sprite Setup:**
- normalMovementSprites: bruno_movement (PPU 100)

---

### 3. tomas.asset (Tomás - Bread/Time Merchant)

**Inspector Setup:**
- **Name**: Tomás
- **Merchant Type**: Bread and time specialist
- **Relationship Level**: 0
- **Preferred Attitude**: Acogedor (default)
- **Has Story Arc**: true
- **Current Story Chapter**: 0

**Related Quests:**
- `merchant_bread_time_01`
- `merchant_bread_time_02`
- `merchant_bread_time_03`

**Dialogue Modifiers:**
- pragmaticoWeight: 0.3
- curiosoWeight: 0.2
- acogedorWeight: 0.5
- remembersCompletedMissions: true
- greetingAtLevel3: "¡Tomás aquí! ¿Necesitas pan recién horneado?"
- greetingAtLevel5: "El pan es arte y ciencia. Permíteme explicarte la fermentación adecuada."
- farewellAtLevel8: "Que tu mesa siempre tenga pan fresco. Adiós."

**Sprite Setup:**
- normalMovementSprites: tomas_movement (PPU 100)

---

### 4. marina.asset (Marina - Fish/Preparation Merchant)

**Inspector Setup:**
- **Name**: Marina
- **Merchant Type**: Fish and preparation specialist
- **Relationship Level**: 0
- **Preferred Attitude**: Pragmatico
- **Has Story Arc**: true
- **Current Story Chapter**: 0

**Related Quests:**
- `merchant_fish_preparation_01`
- `merchant_fish_preparation_02`
- `merchant_fish_preparation_03`

**Dialogue Modifiers:**
- pragmaticoWeight: 0.7
- curiosoWeight: 0.2
- acogedorWeight: 0.1
- remembersCompletedMissions: true
- greetingAtLevel3: "Marina aquí. ¿Necesita pescado fresco del mar?"
- greetingAtLevel5: "La preparación adecuada del pescado es clave. Déjame mostrarte las técnicas adecuadas."
- farewellAtLevel8: "Cuida bien el mar. Nos proveerá mientras lo respetemos."

**Sprite Setup:**
- normalMovementSprites: marina_movement (PPU 100)

---

### 5. amelia.asset (Amelia - Capacity/Closing Merchant)

**Inspector Setup:**
- **Name**: Amelia
- **Merchant Type**: Capacity and closing specialist
- **Relationship Level**: 0
- **Preferred Attitude**: Acogedor
- **Has Story Arc**: true
- **Current Story Chapter**: 0

**Related Quests:**
- `merchant_capacity_closing_01`
- `merchant_capacity_closing_02`
- `merchant_capacity_closing_03`

**Dialogue Modifiers:**
- pragmaticoWeight: 0.3
- curiosoWeight: 0.2
- acogedorWeight: 0.5
- remembersCompletedMissions: true
- greetingAtLevel3: "Amelia aquí. ¿Necesita más capacidad para sus comensales?"
- greetingAtLevel5: "La hospitalidad es mi especialidad. Permíteme ayudarle a crecer su restaurante."
- farewellAtLevel8: "Que la paz acompañe su cocina. Adiós, buen chef."

**Sprite Setup:**
- normalMovementSprites: amelia_movement (PPU 100)

---

### 6. luca.asset (Lucas - Furniture/Organization Merchant)

**Inspector Setup:**
- **Name**: Lucas
- **Merchant Type**: Furniture and organization specialist
- **Relationship Level**: 0
- **Preferred Attitude**: Curioso
- **Has Story Arc**: true
- **Current Story Chapter**: 0

**Related Quests:**
- `merchant_furniture_org_01`
- `merchant_furniture_org_02`
- `merchant_furniture_org_03`

**Dialogue Modifiers:**
- pragmaticoWeight: 0.2
- curiosoWeight: 0.6
- acogedorWeight: 0.2
- remembersCompletedMissions: true
- greetingAtLevel3: "Lucas aquí. ¿Nuevas piezas de mobiliario para su restaurante?"
- greetingAtLevel5: "La organización es el secreto de la eficiencia. Déjeme mostrarle mis diseños."
- farewellAtLevel8: "Que su restaurante esté siempre ordenado. Adiós."

**Sprite Setup:**
- normalMovementSprites: lucas_movement (PPU 100)

---

### 7. sofia.asset (Sofía - Orders/Feedback Merchant)

**Inspector Setup:**
- **Name**: Sofía
- **Merchant Type**: Orders and feedback specialist
- **Relationship Level**: 0
- **Preferred Attitude**: Pragmatico
- **Has Story Arc**: true
- **Current Story Chapter**: 0

**Related Quests:**
- `merchant_orders_feedback_01`
- `merchant_orders_feedback_02`
- `merchant_orders_feedback_03`

**Dialogue Modifiers:**
- pragmaticoWeight: 0.6
- curiosoWeight: 0.2
- acogedorWeight: 0.2
- remembersCompletedMissions: true
- greetingAtLevel3: "Sofía aquí. ¿Alguna nueva orden o retroalimentación?"
- greetingAtLevel5: "La retroalimentación es cómo mejoramos. Cuénteme qué opina de mis platillos."
- farewellAtLevel8: "Que su cocina siempre esté llena de sabor. Adiós, chef."

**Sprite Setup:**
- normalMovementSprites: sofia_movement (PPU 100)

---

## Post-Creation Steps

After creating each asset in Unity:

1. **Set isMerchant = true** in the Inspector for each asset
2. **Assign merchantType** from the MerchantType enum:
   - Elena → MerchantType.Elena
   - Bruno → MerchantType.Bruno
   - Tomás → MerchantType.Tomas
   - Marina → MerchantType.Marina
   - Amelia → MerchantType.Amelia
   - Lucas → MerchantType.Lucas
   - Sofía → MerchantType.Sofia

3. **Configure relatedQuests** with the mission IDs listed above
4. **Set up dialogueModifiers** with the weights listed
5. **Ensure PPU settings**:
   - Merchants: PPU = 100 (per CHARACTERS.md conventions)
   - Sprites: TextureType = Sprite (2D and UI), SpriteMode = Single, Filter Mode = Point, Compression = None

---

## Integration with Existing Systems

These CharacterSO assets will integrate with:

- **QuestManager**: Tracks merchantRelationships (0-10) and merchantStoryChapters (0-3)
- **PlayerController**: Uses GetCharacterDialogue() and ApplyRelationshipFlavor() 
- **QuestSO**: Each merchant has quests with merchantID field linking to CharacterSO.merchantID
- **GameEvents**: Will emit OnMerchantMissionStarted/Completed events (pending)
- **SaveSystem**: Automatically persists merchant relationships and story chapters

Each merchant starts at relationship level 0 and can progress to 10 through completed missions, unlocking new dialogue and story chapters at levels 3, 5, and 8.