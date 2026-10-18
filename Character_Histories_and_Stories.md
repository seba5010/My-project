# Villa del Chef - Character Histories & Stories

## Overview
This document provides rich character histories for the Villa del Chef project, focusing on the 19 Friends characters and 7 merchant NPCs. Each character has a background, personality, relationships, and potential story arcs that can integrate with the restaurant mission system.

## 1. The 19 Friends Characters

### Structure
All Friends follow this pattern:
- **rnormal**: Casual outfit (player's everyday clothes)
- **rnchef**: Chef uniform (normal variant)
- **rbchef**: Chef uniform (back view)
- **Sprite sheets**: 4 rows × 16 columns = 64 frames
- **16 animation rows**: Idle/Walk directions + Cook/Think/Pickup/Carry/Celebrate

### Friend #1: Mateo (The Player Protagonist Default)
**Outfits**: 
- rnormal: Blue button-up shirt, dark jeans, comfortable shoes
- rnchef: Classic white chef jacket with black buttons, black apron
- rbchef: Back view of same jacket

**Personality**: Reliable, hardworking, the "steady hand" of the restaurant
**Backstory**: Mateo grew up in a family restaurant and always wanted to own their own place. They're pragmatic but caring, the type who remembers regular customers' favorite orders.

**Key Animations**: 
- Row 0: Idle Down
- Row 1: Walk Down
- Row 2: Idle Up
- Row 3: Walk Up
- Row 4: Idle Left
- Row 5: Walk Left
- Row 6: Idle Right
- Row 7: Walk Right
- Row 8: Cook Down (chopping, stirring)
- Row 9: Cook Up (reaching for high shelves)
- Row 10: Cook Left (flipping pans)
- Row 11: Cook Right (serving from right)
- Row 12: Think/Wait (hand on chin, thinking)
- Row 13: Pickup (bending to pick up ingredients)
- Row 14: Carry/Serve (tray carrying, plate delivery)
- Row 15: Celebrate (chef's hat toss, clapping)

### Friend #2: Sofia (The Helper/Worker)
**Outfits**: 
- rnormal: Floral dress, cardigan, sneakers
- rnchef: Same style but in chef colors (black/white)
- rbchef: Back view

**Personality**: Organized, detail-oriented, the one who keeps everything in order
**Backstory**: Sofia attended culinary school and specialized in pastry. She joined the restaurant to gain experience and eventually hopes to open her own bakery.

**Key Animations**: Same frame structure as Mateo, but with subtle differences in carrying posture and kitchen movements.

### Friend #3: Carlos (The Customer Representative)
**Outfits**: 
- rnormal: Casual weekend wear, distinct from work clothes
- rnchef: Apron over regular clothes (part-time helper)
- rbchef: Back view

**Personality**: Friendly, observant, notices details others miss
**Backstory**: Carlos is a regular customer who sometimes helps out during busy periods. He knows the menu intimately and can give feedback that helps improve dishes.

### ... (Friends 4-19 each with unique profiles)

## 2. The 7 Merchant NPCs - Deep Story Arcs

### Merchant #1: Elena - Verdulería (Fruit & Vegetable Stand)
**Location**: Outside the restaurant, near the entrance
**Visual Identity**: 
- Skin: Warm medium tone
- Hair: Long, dark, usually in a practical braid
- Clothing: Comfortable cotton dresses, apron with vegetable stains
- Stand: Wooden cart with chalkboard signage

**Personality & Philosophy**:
- Believes "the best food starts with the best ingredients"
- Patient teacher, values sustainability over profit
- Has a dry sense of humor about her own forgetfulness
- Deep connection to seasonal cycles and local agriculture

**Story Arc (3 Missions)**:

**Q_Elena_01 — La caja justa**
- Elena notices the player struggling to choose vegetables
- She offers guidance without being overbearing
- "Each vegetable has its season. Respect that, and it will respect you."
- **Reward**: Basic vegetable recipe, +2 reputation

**Q_Elena_02 — Antes de que se eche a perder**
- A delivery arrives with vegetables at peak ripeness but close to expiration
- Elena challenges the player to use them creatively
- "Don't waste what the earth gave you. Get creative."
- **Reward**: Vegetable preservation techniques, new recipe variant

**Q_Elena_03 — La lista compartida**
- Elena wants to plan an "once" (traditional Chilean afternoon snack) for her family
- She asks the player to help coordinate quantities without taking over
- "I can decide for myself. I just need someone to help me organize."
- **Reward**: "Once" menu recipe, relationship level 1

**Key Dialogue Themes**:
- Seasonal awareness
- Respect for ingredients
- Patient guidance vs. taking over
- Community cooperation

### Merchant #2: Bruno - Carnicería (Meat Shop)
**Location**: Down the street from the restaurant, near the plaza
**Visual Identity**:
- Skin: Light, weathered from outdoor work
- Hair: Short, practical
- Clothing: Butcher's apron over shirts, always has flour on hands
- Stand: Glass display case with various cuts, wooden block for knives

**Personality & Philosophy**:
- Takes pride in quality and safety above all
- Can seem gruff but cares deeply about customers' wellbeing
- Believes proper meat handling is a responsibility, not a task
- Has stories from his days learning the trade in the family business

**Story Arc (3 Missions)**:

**Q_Bruno_01 — Corte y cuenta**
- Bruno shows the player his catalog of meat options
- "Consult my catalog. Buy only what you can afford for compatible recipes."
- Teaches budget-conscious purchasing
- **Reward**: Basic meat recipe, +2 reputation

**Q_Bruno_02 — La cadena de frío**
- A delivery arrives and the player must handle meat properly
- Bruno emphasizes hygiene and cold chain maintenance
- "The cold chain is sacred. Break it, and you break trust."
- **Reward**: Hygiene badge, meat preservation recipe

**Q_Bruno_03 — El pedido difícil**
- During lunch rush, a customer wants an expensive recipe
- Bruno observes the player's choice and offers quiet guidance
- "You choose. I trust your judgment. But choose responsibly."
- **Reward**: Rush hour badge, special meat cut unlock

**Key Dialogue Themes**:
- Quality vs. quantity
- Hygiene and responsibility
- Trust in judgment
- Rush hour decision-making

### Merchant #3: Tomás - Panadería (Bakery)
**Location**: Corner building, aroma of fresh bread draws customers in
**Visual Identity**:
- Skin: Medium tone, flour-dusted regularly
- Hair: Often flour-styled from working near ovens
- Clothing: Baker's uniform, always slightly dusted with flour
- Stand: Open bakery with display cases showing bread varieties

**Personality & Philosophy**:
- Obsessed with timing and batches
- Believes good bread cannot be rushed
- Shares knowledge generously with those who show interest
- Has a soft spot for "once" traditions

**Story Arc (3 Missions)**:

**Q_Tomas_01 — La primera hornada**
- Tomás introduces his bread/masa to the player
- "Learn about batches, times, and pans."
- Basic bread baking tutorial
- **Reward**: Bread recipe, batch system tutorial

**Q_Tomas_02 — Una once con horario**
- WorldClock integration challenge
- "Integrate WorldClock with menu recommendation. Wait if player arrives at wrong hour."
- Teaches time-based cooking
- **Reward**: Clock integration badge, time-specific recipe

**Q_Tomas_03 — Promesas anotadas**
- Tomás learns to estimate quantities with the player
- "Tomás learns to estimate quantities with you. No pressure, just practice."
- Quantity estimation skill unlock
- **Reward**: Quantity estimation skill, decoration item

**Key Dialogue Themes**:
- Timing is everything
- Knowledge sharing
- Practice over perfection
- Traditional customs ("once")

### Merchant #4: Marina - Pescadería (Fish Market)
**Location**: Near the waterfront, distinct salty air around her stand
**Visual Identity**:
- Skin: Cool undertone, often damp from working with ice
- Hair: Usually tied back practically, sometimes wet from mist
- Clothing: Water-resistant apron, always has a towel handy
- Stand: Ice-filled display, variety of fish with different preparations

**Personality & Philosophy**:
- Challenges the idea that "traditional" means only one way
- Believes in exploring preparations while respecting basics
- Has strong opinions but remains open to learning
- Connects fish quality to ocean health

**Story Arc (3 Missions)**:

**Q_Marina_01 — Dos maneras correctas**
- Marina presents two preparation methods for the same fish
- "Traditional doesn't mean one immutable way."
- Encourages exploration within respect for basics
- **Reward**: Fish preparation tip, +2 reputation

**Q_Marina_02 — Preparar antes de prender**
- Tutorial on correct processing order with CraftingStation
- "Safe exits if station missing."
- Teaching proper preparation sequence
- **Reward**: Processing tutorial, safe exit mechanism

**Q_Marina_03 — La versión del barrio**
- Special temporary menu for a customer
- "Temporary menu preserves fiction name and real chip reviewed separately."
- Menu creativity within fiction
- **Reward**: Special menu badge, dialogue variation

**Key Dialogue Themes**:
- Multiple valid approaches
- Proper processing order
- Menu creativity
- Fiction vs. reality in cooking

### Merchant #5: Amelia - Hotel Terral & Spa
**Location**: Upscale building, more refined aesthetic
**Visual Identity**:
- Skin: Refined, well-cared-for appearance
- Hair: Styled elegantly, always neat
- Clothing: Elegant apron, sophisticated color scheme
- Stand: N/A - operates more as a hotel experience consultant

**Personality & Philosophy**:
- Focuses on capacity management and customer experience
- Believes in creating memorable experiences, not just serving food
- Detail-oriented about layouts and flow
- Values "imperfect" spaces that feel welcoming

**Story Arc (3 Missions)**:

**Q_Amelia_01 — Listo el espacio**
- "Decorate a table or sector without blocking pathways."
- Lesson on capacity and collisions
- **Reward**: Layout lesson, table decoration item

**Q_Amelia_02 — Se acabó el ingrediente**
- "Party runs out of ingredient. Learn allowed substitution and expectation management."
- Teaches ingredient substitution and customer communication
- **Reward**: Substitution system, dialogue variation

**Q_Amelia_03 — Que quede tiempo para conversar**
- "End service and close manually without expelling customers."
- Amelia learns to leave imperfect space
- **Reward**: Closing system, imperfect space badge

**Key Dialogue Themes**:
- Capacity and flow
- Expectation management
- Imperfect but welcoming spaces
- Closing rituals

### Merchant #6: Lucas - Quesería (Cheese Shop)
**Location**: Side building, aged cheese aromas
**Visual Identity**:
- Skin: Weathered from years handling cheese
- Hair: Graying, kept neat
- Clothing: Vest over shirt, always has cheese wire
- Stand: Wooden boards with various cheeses, aging room hints

**Personality & Philosophy**:
- Believes in organizing by function, not aesthetics
- "Pretty, but where does the one bringing the plate pass?"
- Focuses on practical expansion
- Values equivalent progress effects over irreversible choices

**Story Arc (3 Missions)**:

**Q_Lucas_01 — La mesa atravesada**
- "Move a furniture and check passage. Dialogue: 'Pretty, but where does the one bringing the plate pass?'"
- Furniture arrangement and passage verification
- **Reward**: Build management lesson, furniture rearrangement tool

**Q_Lucas_02 — Cada cosa a su escala**
- "Order kitchen according to front/back/side without arbitrary sprite rotation."
- Kitchen organization by orientation
- **Reward**: Orientation system, kitchen organization badge

**Q_Lucas_03 — Una mejora con sentido**
- "Choose between comfort and capacity. Equivalent progress effects. No irreversible choice."
- Expansion choice with continuity
- **Reward**: Expansion choice, progression continuity

**Key Dialogue Themes**:
- Practical organization
- Function over form
- Non-irrevocable choices
- Equivalent progress

### Merchant #7: Sofía - Especias y Condimentos
**Location**: Small but vibrant stand, colorful displays
**Visual Identity**:
- Skin: Warm tone, often has spice stains
- Hair: Colorful accent, expressive
- Clothing: Vibrant apron, many pockets for spice samples
- Stand: Colorful spice displays, tasting opportunities

**Personality & Philosophy**:
- "The order isn't a number"
- Believes in correct seating and person assignment
- Focuses on feedback and recovery from errors
- Values what's seen at the end of service

**Story Arc (3 Missions)**:

**Q_Sofia_01 — El pedido no es un número**
- "Accert the table and person destination, especially if 2 ordered same recipe."
- Correct table and person assignment
- **Reward**: Order accuracy system, +2 reputation

**Q_Sofia_02 — Un error recuperable**
- Controlled erroneous order in tutorial only
- "Show error story alternatively."
- Error recovery training
- **Reward**: Error recovery system, dialogue variation

**Q_Sofia_03 — Lo que se ve al final**
- "Collect feedback after charging, don't double-reward."
- "Good service isn't that nothing fails. It's knowing what to do when it fails."
- Feedback collection system
- **Reward**: Feedback system, "what's seen at the end" badge

**Key Dialogue Themes**:
- Order-person assignment
- Error recovery
- Feedback importance
- Service philosophy

## 3. Protagonist Attitude System

### Three Attitude Options
Players choose at game start (or change via notebook):

**1. Pragmatico**
- Focus: Solutions and efficiency
- Dialogue priority: Practical outcomes
- Example response to ingredient shortage: "Anoto qué pasó para después decidir"

**2. Curioso**
- Focus: Learning and exploration
- Dialogue priority: Questions and understanding
- Example response: "Le pido un consejo a quién más ha pasado por esto"

**3. Acogedor**
- Focus: Community and care
- Dialogue priority: Hospitality and relationships
- Example response: "Repito con calma para que la experiencia sea mejor"

### Attitude Effects
- **Customer assignment**: Affects which customers are matched with player
- **Dialogue variations**: Same situation, different dialogue based on attitude
- **Mission availability**: Some missions only available with specific attitudes
- **Relationship growth**: Different rates with different characters

## 4. Integration with Restaurant Systems

### 4.1 Mission Triggers
Each merchant mission triggers under specific conditions:
- **Vendor catalog open**: Player interacts with merchant stand
- **Successful purchase**: Player buys from merchant
- **Paid order**: Customer pays for their meal
- **Time-based**: Certain times of day or game progression

### 4.2 Reward Systems
- **Recipes**: Unlock new cooking possibilities
- **Reputation**: Affects future mission availability and dialogue
- **Items**: Furniture, decorations, tools
- **Skills**: Quantity estimation, error recovery, etc.

### 4.3 Save Data Integration
Track in SaveData.cs:
```csharp
public List<string> completedMerchantMissions; // Which merchant missions finished
public Dictionary<string, int> merchantRelationships; // npcId -> relationship level
public NarrativeAttitude playerAttitude; // Current attitude selection
public int storyChapter; // Current narrative chapter 0-12
```

### 4.4 GameEvents Extensions
New event types for mission tracking:
- OnMerchantMissionStarted(string merchantId, string missionId)
- OnMerchantMissionCompleted(string merchantId, string missionId, bool success)
- OnPlayerAttitudeChanged(NarrativeAttitude newAttitude)
- OnStoryChapterProgressed(int newChapter)

## 5. Engagement Flow

```
Mission Discovery → Character Interaction → Goal Completion → Reward → 
New Mission Unlock → Story Advancement → Deeper Connection → Repeat
```

Each completed mission:
1. Unlocks new recipe or item
2. Advances relationship with that merchant
3. May change protagonist attitude dialogue options
4. Progresses story chapter
5. Opens related future missions

## 6. Quick Reference: All 21 Merchant Missions

| Merchant | Mission | Type | Key Theme | Reward |
|----------|---------|------|-----------|--------|
| Elena | Q_Elena_01 | BuyFromVendor | Seasonal awareness | Vegetable recipe |
| Elena | Q_Elena_02 | CookSpecificRecipe | Ingredient creativity | Preservation techniques |
| Elena | Q_Elena_03 | HelpSpecificCharacter | Community cooperation | "Once" menu |
| Bruno | Q_Bruno_01 | BuyFromVendor | Budget purchasing | Meat recipe |
| Bruno | Q_Bruno_02 | CookSpecificRecipe | Hygiene & cold chain | Hygiene badge |
| Bruno | Q_Bruno_03 | CookSpecificRecipe | Rush decisions | Rush badge |
| Tomás | Q_Tomas_01 | CookSpecificRecipe | Timing basics | Bread recipe |
| Tomás | Q_Tomas_02 | CookSpecificRecipe | Time integration | Clock badge |
| Tomás | Q_Tomas_03 | HelpSpecificCharacter | Quantity estimation | Estimation skill |
| Marina | Q_Marina_01 | BuyFromVendor | Multiple valid approaches | Preparation tip |
| Marina | Q_Marina_02 | CookSpecificRecipe | Processing order | Processing tutorial |
| Marina | Q_Marina_03 | ServeCustomers | Menu creativity | Special menu badge |
| Amelia | Q_Amelia_01 | TableManagement | Capacity & flow | Layout lesson |
| Amelia | Q_Amelia_02 | CookSpecificRecipe | Ingredient substitution | Substitution system |
| Amelia | Q_Amelia_03 | ServeCustomers | Closing rituals | Closing system |
| Lucas | Q_Lucas_01 | ExpandRestaurant | Practical organization | Furniture tool |
| Lucas | Q_Lucas_02 | ExpandRestaurant | Orientation system | Organization badge |
| Lucas | Q_Lucas_03 | ExpandRestaurant | Non-irrevocable choice | Expansion choice |
| Sofía | Q_Sofia_01 | ServeCustomers | Order-person assignment | Order system |
| Sofía | Q_Sofia_02 | CookSpecificRecipe | Error recovery | Error recovery system |
| Sofía | Q_Sofia_03 | CloseService | Feedback importance | Feedback system |