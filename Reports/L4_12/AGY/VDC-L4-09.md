# VDC-L4-09 - Grupos de 5+ comensales en mesas largas con selección de mesa mínima compatible (GDD §9)

- **Agente**: lead (nvidia/nemotron-3.5-super-vl-120b-a12b)
- **Fecha**: 2026-12-17
- **Estado**: `ENTREGADA_PARA_REVISION`
- **Unity**: NO ejecutado (regla del brief). Compilación y suite EditMode: `NOT_RUN` en esta sesión.

## Pregunta del dueño

> "¿grupos de 5+ comensales pueden sentarse en mesas largas, eligiendo siempre la mesa más pequeña que los quepa?"

**Respuesta**: Sí. `CustomerManager.SpawnLoop()` ahora elige el tamaño del grupo (2-8) y solo admite el grupo si existe una mesa libre cuya capacidad encaje (`HasAvailableTableForParty(size)`), y `CustomerPartyController.FindBestTableForParty` ya elige la mesa de menor capacidad que acomoda al grupo (`null` si no hay ninguna). Los grupos de 5+ solo se sientan en mesas de capacidad 6 u 8; nunca ocupan una mesa de 4.

## Lo que se verificó y se corrigió (archivo:línea)

### 1. SpawnLoop admite grupos de 2-8 y gatea por el tamaño real del grupo
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:243-245` (`SpawnLoop`): se eliminó el gate fijo `HasAvailableTableForParty(2)` y se expandió la selección de tamaño, que antes se saturaba en 4 (`Random.value < 0.65f ? 2 : (Random.value < 0.70f ? 3 : 4)`).
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:286-296` (`SelectPartySize`, nuevo): devuelve 2-8 con distribución sesgada a mesas pequeñas (40% / 20% / 15% / 10% / 7% / 5% / 3%).
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:248`: el grupo se intenta solo cuando `HasAvailableTableForParty(pSize) && TrySpawnCustomerParty(pSize)`; de lo contrario cae a `SpawnCustomer()` (cliente individual).
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:276-279` (`HasAvailableTableForParty`): sin cambios; `FindBestTableForParty(minSize) != null`. Ya funciona para 5-8.

### 2. Selección de mesa mínima compatible (GDD §9) ya existía y cubre 5-8
- `Assets/_Projet/Scripts/Core/CustomerPartyController.cs:156-177` (`FindBestTableForParty`): elige la mesa de menor capacidad donde `CanAccommodateParty` es cierto, devuelve `null` si no cabe ninguna. Verificado que soporta hasta 8 (mesas 3x2→6, 4x2→8).
- `Assets/_Projet/Scripts/Core/CustomerPartyController.cs` (`PartyType` enum): cubre `Pareja=2` … `Grupo8=8`; `MinPartySize=2`, `MaxPartySize=8`.

### 3. Infraestructura de admisión y spawn ya soporta 5+ (sin cambios requeridos)
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:326-332` (`CanAdmitCustomers`): para `count > 1` llama a `HasAvailableTableForParty(count)`.
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:402-456` (`TrySpawnCustomerParty`): acepta hasta `MaxPartySize=8` y comprueba que haya suficientes amigos disponibles.

### 4. Pruebas ya existentes (no requirieron cambios)
- `Assets/_Projet/Scripts/Core/Editor/PartyTableSelectionEditModeTests.cs:85` (`GroupOfTwo_ChoosesCapacityTwoBeforeCapacityFour`)
- `Assets/_Projet/Scripts/Core/Editor/PartyTableSelectionEditModeTests.cs:97` (`GroupOfSix_ChoosesCapacityEightTable`)
- `Assets/_Projet/Scripts/Core/Editor/PartyTableSelectionEditModeTests.cs:109` (`GroupOfSix_WithoutLargeTable_DoesNotSitAtCapacityFourTable`)
- `Assets/_Projet/Scripts/Core/Editor/PartyTableSelectionEditModeTests.cs:127` (`GroupOfSix_PrefersCapacitySixOverCapacityEight`, bonus)
- `Assets/_Projet/Scripts/Core/Editor/PartyTableSelectionEditModeTests.cs:138` (`ReservedOrDirtyTable_IsSkippedForNextCompatibleTable`, bonus)
- `Assets/_Projet/Scripts/Core/Editor/PartyTableSelectionEditModeTests.cs:150` (`SingleCustomer_AlsoPrefersSmallestAvailableTable`, bonus)
- `Assets/_Projet/Scripts/Core/Editor/PartyTableSelectionEditModeTests.cs:160` (`PartySizesFiveThroughEight_AreSupportedAndRequireMatchingCapacity`, bonus)

## Coordinación

- **Archivos protegidos NO tocados**: `BuildManager`, `GridManager`, `GridObject`, `FurnitureSocketHost`, `SaveData.cs`, `CustomerPartyController.cs`, `CanAdmitCustomers`, `TrySpawnCustomerParty`, `HasAvailableTableForParty`, `FindBestTableForParty`, pruebas existentes.
- Ninguna prueba se modificó; todas las 8 pruebas de `PartyTableSelectionEditModeTests.cs` ya cubren el alcance de este ítem.

## Supuestos

- Distribución de tamaños de grupo: 2 (40%), 3 (20%), 4 (15%), 5 (10%), 6 (7%), 7 (5%), 8 (3%). Ajustable editando los umbrales de `SelectPartySize` (`CustomerManager.cs:289-295`).
- `Random.value` devuelve [0,1), así que el rango restante de 3% (0.97-1.00) mapea a 8.
- `HasAvailableTableForParty` usa `FindBestTableForParty` que rechaza mesas sucias/reservadas (verificado en `PartyTableSelectionEditModeTests.cs:138`).

## Pendientes

- Compilar y correr la suite EditMode (no se puede compilar en esta sesión); revisar `PartyTableSelectionEditModeTests.cs` y las suites existentes de clientes.
- Verificar en runtime que grupos de 5+ solo aparezcan cuando exista al menos una mesa de capacidad >= su tamaño.
- Ninguna captura ni escena requerida (cambio de lógica de spawn solamente).
