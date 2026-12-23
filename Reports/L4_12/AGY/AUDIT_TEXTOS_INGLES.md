# AUDIT_TEXTOS_INGLES — Informe de Auditoría de Textos en Inglés Pendientes de Traducir

**Proyecto:** Villa del Chef  
**Fecha:** 2026-01-16  
**Alcance:** `Assets/_Projet/Scripts/` (excluyendo `Editor/`, `Urban/`, `Network/`)  
**Idioma objetivo:** español de Chile  
**Estado:** Informe final  
**Archivo de salida:** `Reports/L4_12/AGY/AUDIT_TEXTOS_INGLES.md`

---

## 1. Resumen Ejecutivo

Se auditó el código fuente C# bajo `Assets/_Projet/Scripts/` buscando strings en inglés mostrados al jugador. Se identificaron **3 textos en inglés puro** pendientes de traducción al español, todos en la interfaz del teléfono móvil (`PhoneUIController` y `PhoneUIController.MusicUnified`). Todos los demás hallazgos iniciales fueron descartados como falsos positivos (nombres de GameObject, claves de PlayerPrefs, strings ya en español, o parámetros de nombre que no se renderizan).

| Prioridad | Archivo | Línea | Texto en inglés | Propuesta español | Visibilidad |
|-----------|---------|-------|-----------------|-------------------|-------------|
| 1 | `Scripts\UI\PhoneUIController.cs` | 1343 | `"Chat"` | `"Mensajería"` | Muy alta (tile de app en pantalla principal del teléfono) |
| 2 | `Scripts\UI\PhoneUIController.cs` | 3148 | `"Chat"` | `"Mensajería"` | Alta (botón pill en pantalla de contactos del teléfono) |
| 3 | `Scripts\UI\PhoneUIController.MusicUnified.cs` | 564 | `"Info"` | `"Información"` | Media (botón de información en reproductor Radio Elqui) |

**Total: 3 textos para traducir.** Todos de baja complejidad (una palabra cada uno).

---

## 2. Hallazgos Confirmados (Textos en Inglés Mostrados al Jugador)

### 2.1. PhoneUIController.cs:1343 — "Chat" (Caption de Tile de App)

**Contexto:** Línea 1343 del archivo `Assets/_Projet/Scripts\UI\PhoneUIController.cs`.

```csharp
CreateAppTile(row3, "Chat", LoadAppIcon("chat", iconChat), ShowChat, 0);
```

**Análisis:** `CreateAppTile(parent, caption, ...)` usa el segundo parámetro `caption` como etiqueta visible de la aplicación en el lanzador del teléfono. El string `"Chat"` se renderiza como texto de la tile de la app de mensajería.

**Visibilidad:** Muy alta. Aparece en la pantalla principal del lanzador de apps del teléfono, visible cada vez que el jugador abre el teléfono.

**Propuesta:** `"Mensajería"` (español de Chile). Alternativa aceptable: `"Chat"` (término ya asimilado en el habla chilena).

---

### 2.2. PhoneUIController.cs:3148 — "Chat" (Botón Pill en Pantalla de Contactos)

**Contexto:** Línea 3148 del archivo `Assets/_Projet/Scripts\UI\PhoneUIController.cs`.

```csharp
CreateSmallPillButton(card, "Chat", () => ...
```

**Análisis:** `CreateSmallPillButton(parent, label, ...)` usa el segundo parámetro `label` como texto visible del botón píldora (pill button). En la implementación (línea 3753): `AddFullText(pill, label, ...)` — el label se renderiza como texto del botón.

**Visibilidad:** Alta. Aparece en la pantalla de contactos del teléfono como un botón de acción.

**Propuesta:** `"Mensajería"` (español de Chile). Para consistencia con la propuesta del hallazgo 2.1.

---

### 2.3. PhoneUIController.MusicUnified.cs:564 — "Info" (Botón de Radio Elqui)

**Contexto:** Línea 564 del archivo `Assets/_Projet/Scripts\UI\PhoneUIController.MusicUnified.cs`.

```csharp
MusicButton(buttons, "Info", 63, () => OpenMusicCredits(song.creditUrl), MusicSecondary);
```

**Análisis:** `MusicButton(parent, title, ...)` usa el segundo parámetro `title` como texto visible del botón. En la implementación (línea 165): `AddFullText(btn, title, ...)` — el title se renderiza como texto del botón. El botón abre los créditos de la canción actual.

**Visibilidad:** Media. Aparece en el reproductor de música (Radio Elqui) cuando se está reproduciendo una canción.

**Propuesta:** `"Información"` (español de Chile). Alternativa: `"Info"` (término ya asimilado).

---

## 3. Falsos Positivos Descartados (No se traducen)

| Archivo | Línea | Texto | Razón de descarte |
|---------|-------|-------|-------------------|
| `Scripts\Discovery\RecipeExperimentUI.cs` | 180 | `"Close"` | 2º parámetro de `K.CloseButton(panel,"Close",...)` = nombre del GameObject. Texto mostrado es `"×"` (símbolo, no texto). |
| `Scripts\Discovery\RecipeExperimentUI.cs` | 188 | `"Help"` | 2º parámetro de `K.Text(...,"Help",...)` = nombre del GameObject. Texto mostrado (7º parámetro `value`) está en español: `"Combina hasta 8 ingredientes..."`. |
| `Scripts\Discovery\RecipeExperimentUI.cs` | 206 | `"Next"` | 2º parámetro de `K.Button(...,"Next",...,"Siguiente ▶",...)` = nombre del GameObject. Texto mostrado es `"Siguiente ▶"` (ya en español). |
| `Scripts\UI\KitchenEquipmentView.cs` | 23 | `"Close"` | 2º parámetro de `K.Button(panel,"Close",...,"×",...)` = nombre del GameObject. Texto mostrado es `"×"`. |
| `Scripts\UI\KitchenEquipmentView.cs` | 34 | `"Buy"` | 2º parámetro de `K.Button(panel,"Buy",...,"Comprar",...)` = nombre del GameObject. Texto mostrado es `"Comprar"` (ya en español). |
| `Scripts\UI\Multiplayer\MultiplayerLobbyUI.cs` | 747 | `"Info"` | `new GameObject("Info", ...)` — nombre de GameObject, no se renderiza como texto. |
| `Scripts\UI\PhoneUIController.Mapa.cs` | 521 | `"Info"` | `NewUIObject("Info", card)` — nombre de GameObject, no se renderiza como texto. |
| `Scripts\UI\MainMenu\MainMenuJuiceController.cs` | 573 | `"Close"` / `"Cancel"` | `b.name.Contains(...)` — compara nombres de GameObject, no texto mostrado. |
| `Scripts\GridObject.cs` / `DoorController.cs` | — | `"Settings"` | `[Header("Settings")]` — atributo de Inspector de Unity, no se muestra al jugador. |
| Todos | — | `"OK"` | IDs de PlayerPrefs o strings de tests, no texto de UI. |

**Nota sobre helpers K:** El 2º parámetro de `K.Text` / `K.Button` / `K.CloseButton` es siempre el **nombre del GameObject** (no se muestra al jugador). El texto visible se pasa en parámetros posteriores (`label`, `value`, `title`, `caption`).

---

## 4. Casos de Revisión Pendiente (Anglicismos Asimilados)

Estos textos no son "inglés puro" en el sentido estricto, pero son anglicismos que podrían revisarse para consistencia:

| Archivo | Línea | Texto | Nota |
|---------|-------|-------|------|
| `Scripts\Cooking\CookStationUI.cs` | 185 | `"Chef"` | Label de botón que identifica al jugador como chef. `"Chef"` es un anglicismo ampliamente aceptado en español chileno. No es prioritario traducir. |
| `Scripts\Cooking\CookStationUI.cs` | 186 | `"Ayudante"` | Ya está en español. No requiere acción. |

---

## 5. Clasificación por Visibilidad

Ordenados de más a menos visible para el jugador:

1. **PhoneUIController.cs:1343** — `"Chat"` (tile de app en pantalla principal del teléfono) — **Muy alta**
2. **PhoneUIController.cs:3148** — `"Chat"` (botón pill en pantalla de contactos) — **Alta**
3. **PhoneUIController.MusicUnified.cs:564** — `"Info"` (botón en reproductor Radio Elqui) — **Media**

---

## 6. Recomendaciones de Traducción

| Texto actual | Propuesta española | Justificación |
|--------------|-------------------|---------------|
| `"Chat"` | `"Mensajería"` | Término estándar en español de Chile para apps de mensajería. Consistente en ambas apariciones (líneas 1343 y 3148). |
| `"Info"` | `"Información"` | Traducción directa y natural en español de Chile. |

---

## 7. Conclusión

Se identificaron exactamente **3 textos en inglés** pendientes de traducción en todo el alcance de auditoría. Todos están en la UI del teléfono móvil y son de baja complejidad. No se requieren cambios en archivos `.cs` de lógica de juego, cocina, construcción, o cualquier otro subsistema. El informe está listo para ser entregado al equipo de localización.

---

*Fin del informe*
