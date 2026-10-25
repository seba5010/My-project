# Ajuste acotado para mostrar la silueta misteriosa en el catálogo

**Archivo objetivo ya existente:** `Assets/_Projet/Scripts/UI/BuildUI.cs`. El instalador NO lo modifica.

En `PopulateCatalog()`, ya existen `isLocked`, `item.furnitureID` e `item.shopIcon`. Allí, en la creación del icono, reemplazar:

```csharp
iconImg.sprite = item.shopIcon;
```

por:

```csharp
bool isTuliluffy = !string.IsNullOrEmpty(item.furnitureID) &&
                   item.furnitureID.StartsWith("decor_tuliluffy_", System.StringComparison.Ordinal);
Sprite mysterySprite = isTuliluffy
    ? Resources.Load<Sprite>("Decorations/Tuliluffy/tuliluffy_misterio")
    : null;
iconImg.sprite = isLocked && mysterySprite != null ? mysterySprite : item.shopIcon;
```

Actualmente `BuildUI` también aplica un color gris semitransparente a bloqueados. Para preservar el contraste del `?`, sustituir el matiz del icono en esa misma rama por:

```csharp
if (isLocked)
    iconImg.color = mysterySprite != null ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.65f);
```

**Importante:** este fragmento está dentro del bloque que crea el icono solamente cuando `furnitureCardPrefab == null`. Si la escena utiliza un prefab real para las tarjetas, hay que identificar su `Image` correspondiente y aplicar el mismo criterio también allí, preferentemente mediante un método `ResolveCatalogIcon(FurnitureSO item, bool isLocked)` para ambos caminos. No meter condicionales en el sistema económico, el guardado o el teléfono.

Pruebas manuales:
- Con nivel 1, terracota muestra color; variantes de nivel 4+ muestran silueta.
- Al desbloquear nivel 4, cerámica azul muestra icono azul normal.
- Si una variante está en almacén pendiente aunque su nivel fuese mayor, la UI existente no debe bloquearla.
- La silueta jamás reemplaza el SpriteRenderer del objeto en el mundo.
