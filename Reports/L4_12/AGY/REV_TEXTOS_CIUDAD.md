# REV_TEXTOS_CIUDAD - Report de Textos Visibles y Bloqueo de Ciudad

## Contexto
- Lanzamiento SOLO RESTAURANTE: la ciudad Vicuna está bloqueada (`CityAccessConfig.IsCityAccessAllowed`)
- Cualquier texto que pida ir a Vicuna, plaza, tienda o hablar con vendedor confunde al jugador
- Directiva: envolver textos sin CityAccessConfig check con alternativa dentro del restaurante

## Modificaciones Realizadas

### 1. RecipeExperimentUI.cs
- **Archivo:** `Assets/_Projet/Scripts/Discovery/RecipeExperimentUI.cs`
- **Using agregado:** `VillaDelChef.Core`
- **Línea 267 (antes):** `K.Text(ingredientGrid, "EmptyMsg", 255, 170, 460, 60, "No tienes ingredientes en la despensa.\nVisita los puestos de la plaza o cosecha en tu huerto.", 14, new Color(0.45f, 0.38f, 0.30f), false);`
- **Línea 267 (después):** 
  ```
  bool cityAllowed = CityAccessConfig.IsCityAccessAllowed(out _);
  string cityHint = cityAllowed
      ? "Visita los puestos de la plaza o cosecha en tu huerto."
      : "Compra ingredientes en la tienda del teléfono o en tu huerto.";
  K.Text(ingredientGrid, "EmptyMsg", 255, 170, 460, 60, $"No tienes ingredientes en la despensa.\n{cityHint}", 14, new Color(0.45f, 0.38f, 0.30f), false);
  ```
- **Pattern:** Usa variables locales, no ternario dentro de cadena interpolada
- **Resultado:** Cuando la ciudad está bloqueada, muestra "Compra ingredientes en la tienda del teléfono o en tu huerto." en lugar de dirigir a la plaza

### 2. BuildUI.cs
- **Archivo:** `Assets/_Projet/Scripts/UI/BuildUI.cs`
- **Using agregado:** `VillaDelChef.Core`
- **Línea 413 (antes):** `emTxt.text = "📦 Tu almacén de objetos está vacío.\n\nPuedes almacenar mesas, sillas, puertas, pisos o muros con el botón 'Almacenar' o comprarlos en las tiendas de la plaza.;`
- **Línea 413 (después):**
  ```
  bool cityAllowed = CityAccessConfig.IsCityAccessAllowed(out _);
  string cityHint = cityAllowed
      ? "comprarlos en las tiendas de la plaza."
      : "comprarlos en la tienda del teléfono.";
  emTxt.text = "📦 Tu almacén de objetos está vacío.\n\nPuedes almacenar mesas, sillas, puertas, pisos o muros con el botón 'Almacenar' o " + cityHint;
  ```
- **Pattern:** Usa variables locales para la lógica de ciudad bloqueada
- **Resultado:** Cuando la ciudad está bloqueada, indica "comprarlos en la tienda del teléfono" en lugar de las tiendas de la plaza

## Archivos que YA tenian CityAccessConfig check (NO MODIFICAR)
- **TutorialManager.cs:** Steps ExplainMarketAndFarming y ExplainQuestsAndFinish ya consultan `CityAccessConfig.IsCityAccessAllowed(out _)`
- **ContextualTutorialManager.cs:** Ya consulta `CityAccessConfig.IsCityAccessAllowed(out _)` en GetDiscoveryMessage y TriggerChefMatiasTutorial
- **PhoneUIController.Missions.cs:** Ya usa `IsCityAccessLockedForPhone()` para determinar texto de misiones

## Resumen
- Total archivos modificados: 2
- Textos envueltos con CityAccessConfig check: 2
- Textos ya con check (dejado intacto): 3
- Sin cambios necesarios (ya bloqueados o no aplicables): N/A