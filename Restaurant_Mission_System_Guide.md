# Villa del Chef - Restaurant-Focused Mission System

## Overview
This document creates a mission system specifically focused on the restaurant experience, designed to engage users through character interactions, recipe progression, and restaurant management. The system is built to work with existing systems (QuestSO, QuestManager, RecipeSO) while adding character-driven narrative elements.

## 1. Mission Architecture

### 1.1 Mission Types (Focused on Restaurant)
Based on existing QuestType enum, we add restaurant-specific types:

```csharp
public enum RestaurantQuestType
{
    // Customer Service
    ServeSpecificCustomer,      // Serve a specific character's preferred dish
    SatisfyCustomerPatience,    // Keep customer patient while cooking
    CollectTips,                // Earn tips from served customers
    
    // Cooking Stations
    CookSpecificRecipe,         // Cook a specific recipe
    MasterRecipe,               // Reach 3+ stars on a recipe
    CookWithStation,            // Use specific cooking station
    
    // Ingredient Management
    BuyFromVendor,              // Purchase from one of 7 vendors
    CollectIngredients,         // Gather required ingredients
    CheckIngredientQuality,     // Verify ingredient freshness
    
    // Restaurant Management
    TableManagement,            // Seat/serve specific number of customers
    KeepRestaurantClean,        // Maintain cleanliness standards
    ExpandRestaurant,           // Unlock new space/furniture
    
    // Character Interaction
    HelpSpecificCharacter,      // Assist a friend/merchant character
    BuildRelationship,          // Increase rapport with character
    CharacterStoryProgress      // Progress character's personal story
}
```

### 1.2 Mission Structure
Each mission has:
- **Identity**: ID, title, description, icon
- **Goal**: What the player must do (type + target + amount)
- **Rewards**: Coins, XP, reputation, unlocked content
- **Narrative**: Character involvement, story progression
- **State**: Progress tracking, completion status

## 2. Character-Driven Missions System

### 2.1 Merchant Mission Arcs (7 Merchants × 3 Missions Each)
Following the documented arcs from 10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md:

#### Merchant: Elena (Verdulería)
**Mission Q_Elena_01 — La caja justa**
- **Type**: BuyFromVendor + CollectIngredients
- **Target**: Purchase specific vegetables from Elena's stand
- **Amount**: Buy 3 different vegetable ingredients
- **Description**: "Elena needs fresh vegetables for her stand. Buy what she needs without saturating your inventory."
- **Rewards**: 100 coins, 30 XP, Elena reputation +2, seed packet recipe unlock
- **Story**: Introduces Elena and her desire for sustainable business

**Mission Q_Elena_02 — Antes de que se eche a perder**
- **Type**: CookSpecificRecipe + CheckIngredientQuality
- **Target**: Cook recipe using vegetables before they spoil
- **Amount**: Prepare 1 recipe with fresh vegetables, check freshness before cooking
- **Description**: "A delivery arrives with vegetables close to expiration. Can you use them before they spoil?"
- **Rewards**: 150 coins, 50 XP, freshness conservation info unlock, recipe variant
- **Story**: Teaches ingredient management and alternative recipes

**Mission Q_Elena_03 — La lista compartida**
- **Type**: HelpSpecificCharacter + BuildRelationship
- **Target**: Assist Elena with order planning for an "once" (afternoon snack)
- **Amount**: Complete 1 order planning session with Elena
- **Description**: "Plan demand for an afternoon snack with Elena. Coordinate purchases without losing her autonomy."
- **Rewards**: 200 coins, 70 XP, unlocked "once" menu, relationship level 1 with Elena
- **Story**: Elena accepts coordinating larger purchases

#### Merchant: Bruno (Carnicería)
**Mission Q_Bruno_01 — Corte y cuenta**
- **Type**: BuyFromVendor + CollectIngredients
- **Target**: Purchase meat ingredients from Bruno
- **Amount**: Buy 2 different meat ingredients, stay within budget
- **Description**: "Consult Bruno's meat catalog. Buy only what you can afford for compatible recipes."
- **Rewards**: 120 coins, 35 XP, Bruno reputation +2, meat cutting tutorial unlock
- **Story**: Introduces Bruno's focus on quality and safety

**Mission Q_Bruno_02 — La cadena de frío**
- **Type**: CookSpecificRecipe + StationType
- **Target**: Cook recipe using meat, maintain hygiene standards
- **Amount**: Prepare 1 recipe with meat, ensure proper processing
- **Description**: "Prepare meat dish following hygiene rules. Don't break the cold chain."
- **Rewards**: 180 coins, 55 XP, hygiene badge, meat preservation recipe
- **Story**: Teaches meat processing and hygiene

**Mission Q_Bruno_03 — El pedido difícil**
- **Type**: CookSpecificRecipe + TimePressure
- **Target**: Cook during high demand period
- **Amount**: Serve 3 customers during rush hour with meat dishes
- **Description**: "Lunch rush! Choose between expensive recipe vs. available ingredients."
- **Rewards**: 250 coins, 75 XP, rush hour badge, special meat cut unlock
- **Story**: Bruno recognizes responsible decision-making

#### Merchant: Tomás (Panadería)
**Mission Q_Tomas_01 — La primera hornada**
- **Type**: CookSpecificRecipe + StationType
- **Target**: Bake bread using Tomás's recipes
- **Amount**: Prepare 1 bread recipe, unlock batch system
- **Description**: "Tomás sells bread/masa. Learn about batches, times, and pans."
- **Rewards**: 100 coins, 30 XP, bread recipe unlock, batch system tutorial
- **Story**: Only triggers if Tomás actually sells bread/masa in game data

**Mission Q_Tomas_02 — Una once con horario**
- **Type**: CookSpecificRecipe + WorldClock
- **Target**: Cook at recommended time using WorldClock
- **Amount**: Prepare 1 recipe at recommended hour, integrate clock
- **Description**: "Integrate WorldClock with menu recommendation. Wait if player arrives at wrong hour."
- **Rewards**: 150 coins, 50 XP, clock integration badge, time-specific recipe
- **Story**: WorldClock integration with menu recommendations

**Mission Q_Tomas_03 — Promesas anotadas**
- **Type**: HelpSpecificCharacter + CollectIngredients
- **Target**: Learn to estimate quantities with player
- **Amount**: Assist Tomás 1 time, learn quantity estimation
- **Description**: "Tomás learns to estimate quantities with you. No pressure, just practice."
- **Rewards**: 120 coins, 40 XP, quantity estimation skill, decoration item
- **Story**: Tomás learns quantity estimation

#### Merchant: Marina (Pescadería)
**Mission Q_Marina_01 — Dos maneras correctas**
- **Type**: BuyFromVendor + CollectIngredients
- **Target**: Purchase fish from Marina
- **Amount**: Buy 1 fish ingredient, compare with catalog
- **Description**: "Compare ingredient options and current catalog recipe."
- **Rewards**: 110 coins, 30 XP, Marina reputation +2, fish preparation tip
- **Story**: "Traditional" doesn't mean one immutable way

**Mission Q_Marina_02 — Preparar antes de prender**
- **Type**: CookSpecificRecipe + CraftingStation
- **Target**: Prepare intermediate recipe with correct processing order
- **Amount**: Prepare 1 intermediate recipe, correct processing order
- **Description**: "Tutorial with CraftingStation and correct processing order. Safe exits if station missing."
- **Rewards**: 160 coins, 50 XP, processing tutorial, safe exit mechanism
- **Story**: Tutorial on preparation order

**Mission Q_Marina_03 — La versión del barrio**
- **Type**: CookSpecificRecipe + ServeCustomers
- **Target**: Serve customer with special menu
- **Amount**: Serve 1 customer with special temporary menu
- **Description**: "Temporary menu preserves fiction name and real chip reviewed separately."
- **Rewards**: 200 coins, 60 XP, special menu badge, dialogue variation
- **Story**: Menu with fiction name and real chip review

#### Merchant: Amelia (Hotel Terral & Spa)
**Mission Q_Amelia_01 — Listo el espacio**
- **Type**: TableManagement + ExpandRestaurant
- **Target**: Decorate table/area without blocking routes
- **Amount**: Set up 1 table sector, verify no route blocking
- **Description**: "Decorate a table or sector without blocking pathways. Lesson on capacity and collisions."
- **Rewards**: 130 coins, 40 XP, layout lesson, table decoration item
- **Story**: Lesson on capacity and collisions

**Mission Q_Amelia_02 — Se acabó el ingrediente**
- **Type**: CookSpecificRecipe + IngredientManagement
- **Target**: Handle ingredient shortage during service
- **Amount**: Cook 1 recipe with ingredient substitution
- **Description**: "Party runs out of ingredient. Learn allowed substitution and expectation management."
- **Rewards**: 180 coins, 55 XP, substitution system, dialogue variation
- **Story**: Change menu, teach expectation management

**Mission Q_Amelia_03 — Que quede tiempo para conversar**
- **Type**: ServeCustomers + CloseRestaurant
- **Target**: Finish service without expelling customers
- **Amount**: Complete service, close manually without ejecting customers
- **Description**: "End service and close manually without expelling customers. Amelia learns to leave imperfect space."
- **Rewards**: 220 coins, 70 XP, closing system, imperfect space badge
- **Story**: Amelia learns to leave imperfect space at chapter end

#### Merchant: Lucas (Quesería)
**Mission Q_Lucas_01 — La mesa atravesada**
- **Type**: ExpandRestaurant + BuildManager
- **Target**: Move furniture, verify passage
- **Amount**: Move 1 furniture item, test passage to door/oven/counter
- **Description**: "Move a furniture and check passage. Dialogue: 'Pretty, but where does the one bringing the plate pass?'"
- **Rewards**: 140 coins, 45 XP, build management lesson, furniture rearrangement tool
- **Story**: "Mire, bonita queda, pero ¿por dónde pasa el que trae el plato?"

**Mission Q_Lucas_02 — Cada cosa a su escala**
- **Type**: ExpandRestaurant + StationOrientation
- **Target**: Organize kitchen by orientation
- **Amount**: Organize 1 kitchen section by front/back/side orientation
- **Description**: "Order kitchen according to front/back/side without arbitrary sprite rotation."
- **Rewards**: 150 coins, 50 XP, orientation system, kitchen organization badge
- **Story**: Brief before/after look

**Mission Q_Lucas_03 — Una mejora con sentido**
- **Type**: ExpandRestaurant + Progression
- **Target**: Choose between comfort and capacity
- **Amount**: Expand restaurant with equivalent effects on progression
- **Description**: "Choose between comfort and capacity. Equivalent progress effects. No irreversible choice."
- **Rewards**: 200 coins, 65 XP, expansion choice, progression continuity
- **Story**: Teaches expansion within property without irreversible choices

#### Merchant: Sofía (Especias y Condimentos)
**Mission Q_Sofia_01 — El pedido no es un número**
- **Type**: ServeSpecificCustomer + TableManagement
- **Target**: Correctly seat and assign person for order
- **Amount**: Seat 1 person correctly, especially if 2 ordered same recipe
- **Description**: "Accert the table and person destination, especially if two ordered same recipe."
- **Rewards**: 120 coins, 35 XP, Sofía reputation +2, order accuracy system
- **Story**: "The order isn't a number"

**Mission Q_Sofia_02 — Un error recuperable**
- **Type**: CookSpecificRecipe + TutorialControlled
- **Target**: Introduce erroneous order in tutorial only
- **Amount**: Show error-controlled scenario in tutorial (alternatively show previous error story)
- **Description**: "Controlled erroneous order in tutorial mode, without manipulating real transaction. Show error story alternatively."
- **Rewards**: 160 coins, 50 XP, error recovery system, dialogue variation
- **Story**: Trains apology, correction, and atomic plate reservation

**Mission Q_Sofia_03 — Lo que se ve al final**
- **Type**: CollectFeedback + CloseService
- **Target**: Collect feedback after payment
- **Amount**: Gather feedback after collecting payment, don't double-reward
- **Description**: "Collect feedback after charging, don't double-reward. Dialogue: 'Good service isn't that nothing fails. It's knowing what to do when it fails.'"
- **Rewards**: 200 coins, 60 XP, feedback system, "what's seen at the end" badge
- **Story**: "Attending well isn't that nothing fails. It's knowing what to do when it fails."

### 2.2 Protagonist Attitude Missions
Three attitude options affecting all dialogue:

**Attitude: Pragmatico**
- Focus on solutions and efficiency
- Dialogue variants prioritize practical outcomes
- Example: "Anoto qué pasó" → records the issue for later

**Attitude: Curioso**
- Inclined to learn and explore
- Dialogue variants ask questions and seek understanding
- Example: "Le pido un consejo" → asks for community advice

**Attitude: Acogedor**
- Oriented toward community and care
- Dialogue variants focus on hospitality and relationships
- Example: "Repito con calma" → repeats with patience for better experience

## 3. Recipe Integration System

### 3.1 Recipe Unlock Progression
Missions reward recipes that unlock culinary progression:

```csharp
// Example: Q_Bruno_01 unlocks basic meat recipes
// Example: Q_Elena_01 unlocks vegetable-based recipes
// Example: Q_Tomas_01 unlocks bread recipes

public class RecipeUnlockManager : MonoBehaviour
{
    public void UnlockRecipeByQuest(string questID)
    {
        switch (questID)
        {
            case "Q_Elena_01": UnlockRecipe("rec_vegetable_stew"); break;
            case "Q_Bruno_01": UnlockRecipe("rec_meat_stew"); break;
            case "Q_Tomas_01": UnlockRecipe("rec_bread_white"); break;
            // ... more mappings
        }
    }
}
```

### 3.2 Recipe Mastery Integration
Connect mission completion to RecipeMastery system:

```csharp
public void AwardMasteryStars(string recipeID, int stars)
{
    // Grant stars for completing related missions
    // Track in SaveData
    // Unlock new recipe levels
}
```

## 4. User Engagement Mechanics

### 4.1 Engagement Hooks
1. **Character Connection**: Missions tie gameplay to specific characters players grow attached to
2. **Story Progression**: Each completed mission advances a narrative thread
3. **Tangible Rewards**: Recipes, furniture, decorations, and story fragments are concrete rewards
4. **Choice Consequences**: Attitude choices and mission decisions have visible effects
5. **Repeatable Engagement**: Even after completion, characters have ongoing dialogue and requests

### 4.2 Engagement Loop
```
Mission Discovery → Character Interaction → Goal Completion → Reward → 
New Mission Unlock → Story Advancement → Deeper Connection → Repeat
```

### 4.3 Skip/Rewatch System
- Players can skip non-essential dialogue
- Rewatch completed story moments from notebook/gallery
- Progress tracking shows what's been seen vs. what's new

## 5. Implementation Roadmap

### Phase 1: Core System (Weeks 1-2)
1. Extend QuestSO with RestaurantQuestType
2. Implement QuestManager enhancements for mission tracking
3. Create basic mission UI framework
4. Set up mission-to-recipe unlock mappings

### Phase 2: Merchant Arcs (Weeks 3-6)
1. Implement 7 merchant × 3 mission chains (21 total missions)
2. Create vendor trigger systems (Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía)
3. Implement reward systems (recipes, reputation, items)
4. Build relationship tracking with merchants

### Phase 3: Character Integration (Weeks 7-8)
1. Implement protagonist attitude system
2. Create helper archetype dialogue variants
3. Build customer assignment system with attitude consideration
4. Integrate with existing customer manager

### Phase 4: Polish & Integration (Weeks 9-10)
1. Visual storytelling (notebook, gallery)
2. Localization for Chilean Spanish expressions
3. QA testing of engagement flow
4. Balance tuning for pacing and difficulty

## 6. Technical Integration Points

### 6.1 SaveData Extensions
Add to SaveData.cs:
```csharp
public List<string> completedMerchantMissions; // Track which merchant missions finished
public Dictionary<string, int> merchantRelationships; // npcId -> relationship level
public NarrativeAttitude playerAttitude; // Current attitude selection
public int storyChapter; // Current narrative chapter 0-12
```

### 6.2 GameEvents Extensions
Add new events:
```csharp
public delegate void OnMerchantMissionStarted(string merchantId, string missionId);
public delegate void OnMerchantMissionCompleted(string merchantId, string missionId, bool success);
public delegate void OnPlayerAttitudeChanged(NarrativeAttitude newAttitude);
```

### 6.3 UI Integration
Enhance QuestUI.cs to show:
- Character portraits with missions
- Story progress indicators
- Attitude selection interface
- Merchant relationship meters

## 7. Success Metrics

### Quantitative
- % of players completing at least 3 merchant missions
- Average missions completed per player
- Recipe unlock rate from missions
- Player retention increase with narrative engagement

### Qualitative
- Player feedback on character connection authenticity
- QA verification of natural dialogue delivery
- Balance assessment between narrative and core gameplay
- Validation that missions enhance rather than distract from restaurant management

## 8. Appendix: Quick Reference

### Key Systems Modified/Extended
- `QuestSO.cs` - Add RestaurantQuestType and narrative fields
- `QuestManager.cs` - Enhanced tracking and completion handling
- `SaveData.cs` - Merchant relationships, attitude, story chapter
- `GameEvents.cs` - New event types for mission tracking
- `UI/QuestUI.cs` - Enhanced mission display
- `UI/DialogueUI.cs` - Attitude-based dialogue system
- `MarketUI.cs` - Vendor mission triggers
- `RecipeManager.cs` - Recipe unlock from missions

### Key Characters Involved
**Merchants (7 quest chains)**:
- Elena (3 missions: vegetable focus)
- Bruno (3 missions: meat/hygiene)
- Tomás (3 missions: bread/time)
- Marina (3 missions: fish/preparation)
- Amelia (3 missions: capacity/closing)
- Lucas (3 missions: furniture/organization)
- Sofía (3 missions: orders/feedback)

**Supporting Characters**:
- 19 Friends (as Player/Helper/Customer with attitudes)
- Customer types with personality variations

### Key Documents Referenced
- `10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md` - Main mission definitions
- `02_BIBLIA_NARRATIVA_Y_MISIONES.md` - Narrative structure
- `CHARACTERS.md` - Asset conventions and roles
- `AI_SESSION_LOG.md` - Technical implementation context