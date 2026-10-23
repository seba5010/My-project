# ESTADO ANTES — Villa del Chef CIERRE 100% PRE-ANDROID

**Fecha:** 23/10/2026
**Commit de partida:** `502912d6 actualizacion`
**Versión Unity:** 6000.6.2f1
**Plataforma:** Windows PC (Unity Editor)
**Android:** EXCLUIDO

---

## 1. RESUMEN EJECUTIVO

El proyecto se encuentra en estado **78% orientativo** según auditoría previa (AUDITORIA_PREANDROID_20261022.md). El trabajo actual se basa en el commit `502912d6` con 12 archivos modificados y 2 nuevos sin commitear, correspondientes a correcciones aplicadas durante sesiones previas de Protocol26 UAT.

---

## 2. ESTADO DE COMPILACIÓN

| Métrica | Valor |
|---------|-------|
| **Compilación Exitosa** | ✅ SÍ (exit code 0) |
| **Errores CS** | 0 |
| **Advertencias** | Pendientes de revisión completa |
| **Log de referencia** | `Logs/compile_check_20261023c.log` |

**Verificación:** `Unity.exe -batchmode -quit -projectPath` completado sin errores de compilación (CS1061 resuelto tras agregar `campaignState` a `SaveData.cs`).

---

## 3. PROTOCOL26 UAT — ESTADO ACTUAL

**Última ejecución completa:** 2026-10-23 00:40 (pre-fixes)
**Resultado:** 14 PASS / 12 FAIL / 0 console errors / 1920x1080

### Casos FALLANDO (12)

| ID | Subsistema | Observación Clave |
|----|------------|-------------------|
| 2.1 | Plaza Gabriela Mistral | `solera=AUSENTE` — soleras no generadas en modo plazaOnly |
| 2.5 | Transeúntes / SitOnBench | `maxSimultaneosObservados=4` (requerido ≥6), solo 3 comportamientos |
| 3.2 | Aislamiento scroll rueda | `raycastTelefono=False`, `scroll=1.000->1.000` |
| 3.3 | Sincronización reloj teléfono | `telefono='18:46'` vs `mundo='18:47'` — race condition |
| 4.4 | Horno profesional opacidad/sorting | `estacion=AUSENTE` — lookup por nombre falla |
| 4.5 | Calidad Completo Italiano | `sprite=1x1, PPU=32, colores=0` — análisis de asset incorrecto |
| 5.1 | Ausencia halos blancos | `chefMadera(haloVisible=0, blancoOpaco=0)` — umbral muy estricto |
| 5.2 | Opacidad sprites/sombras | `chefInteriorTransparente=1` — rectángulo central no es criterio válido |
| 5.4 | Ciclo vida comensal | `servido=True` pero `consumo=False` — `ReceiveDish` no dispara Eating |
| 6.1 | Ghost preview 1:1 | `grilla=(1,1)` zona Exterior, `table_wood` requiere Dining/Terrace |
| 7.1 | Libro Villa / teléfono | `entradaTelefono=False` — `StoryCampaignUI.Instance` null en runtime |
| 7.2 | Especial día / pizarra | `especialServicio=ninguno`, pizarra hardcodeada "Pie de Manzana" |

### Casos PASANDO (14)
2.2, 2.3, 2.4, 2.6, 3.1, 3.4, 4.1, 4.2, 4.3, 5.3, 5.5, 6.2, 6.3, 7.3

---

## 4. ARCHIVOS MODIFICADOS (WORKING TREE)

### Modificados (12)
```
M Assets/_Projet/Resources/Recipes/rec_completo_italiano.asset
M Assets/_Projet/Scripts/Core/Editor/CreateCampaignContractAsset.cs
M Assets/_Projet/Scripts/Core/Editor/Protocol26Uat.cs
M Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs
M Assets/_Projet/Scripts/Narrative/CampaignContract.cs
M Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs
M Assets/_Projet/Scripts/Save/SaveData.cs
M Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs
M Assets/_Projet/Scripts/UI/PhoneUIController.cs
M Assets/_Projet/Scripts/UI/StoryCampaignUI.cs
M Assets/_Projet/Scripts/Urban/VicunaCityWorldManager.cs
M Assets/_Projet/Scripts/Urban/VicunaPedestrianSpawner.cs
```

### Nuevos / Sin rastrear (2)
```
?? Assets/_Projet/Scripts/Core/Editor/UatSpriteProbe.cs          (diagnóstico temporal)
?? Assets/_Projet/Scripts/Core/Editor/UatSpriteProbe.cs.meta
?? Assets/_Projet/Scripts/Restaurant/ChefSpecialBlackboard.cs     (nuevo binding pizarra)
?? Assets/_Projet/Scripts/Restaurant/ChefSpecialBlackboard.cs.meta
```

---

## 5. PROBLEMAS CRÍTICOS CONFIRMADOS (P0)

### P0-01 — CONTRATO ÚNICO DE CAMPAÑA
- **Archivos:** `CampaignContract.cs`, `CampaignContractManager.cs`, `CreateCampaignContractAsset.cs`, `RestaurantBootstrap.cs`, `SaveData.cs`
- **Estado:** `Resources/CampaignContracts/Default.asset` **EXISTE** (creado por `CreateCampaignContractAsset.CreateDefaultAssetSilent()`)
- **Problema residual:** `CampaignContractManager.Start()` carga `campaignState` desde `SaveData` pero la persistencia de cambios de estado (excepto `Completed`) no está implementada completamente.

### P0-02 — PROGRESIÓN CH01 Y CH02
- **Archivo:** `Chapter01_02_PrimerFuego.cs`
- **Estado:** Requiere validación de estados inequívocos (Bloqueado/Desbloqueado/EnProgreso/Completado) y roundtrip de guardado.

### P0-03 — PERSISTENCIA COMPLETA
- **Archivos:** `SaveData.cs`, `SaveData_Chapters.cs`, `SaveManager.cs`
- **Estado:** `campaignState` agregado a `SaveData.cs` (string, default ""). Serialización `JsonUtility` de `int?`/`bool?`/`float?` **PENDIENTE DE VERIFICAR**.

### P0-04 — MISIONES Y TELÉFONO
- **Archivos:** `QuestManager.cs`, `PhoneUIController.Missions.cs`, `QuestUI.cs`
- **Estado:** Integración teléfono ↔ misiones implementada (`ShowMissions`), pero desbordamiento UI en `QuestUI` (fila 570px en panel 440px) **CONFIRMADO PENDIENTE**.

---

## 6. ESTADO DE ESCENAS Y DEPENDENCIAS

| Escena | Estado | Dependencias Críticas |
|--------|--------|----------------------|
| `00_Boot.unity` | ✅ Operativa | `RestaurantBootstrap`, managers persistentes |
| `01_MainMenu.unity` | ✅ Operativa | Selección personaje, nuevo juego |
| `02_Restaurant.unity` | ✅ Operativa | Gameplay principal, ciudad, cocina, comedor |

**Bootstrap:** `RestaurantBootstrap.cs` instancia managers faltantes si se ejecuta `02_Restaurant` directo.

---

## 7. SISTEMAS PRINCIPALES — ESTADO FUNCIONAL

| Sistema | Estado | Notas |
|---------|--------|-------|
| **Economía / Monedas** | ✅ Completo | Oro, gemas, mercado, precios dinámicos |
| **Cocina (Cooking)** | ✅ Completo | Estaciones, temporizadores, verificación ingredientes |
| **Granja (Farming)** | ✅ Completo | Siembra, crecimiento visual, cosecha a inventario |
| **Clientes** | ✅ Completo | Spawn, búsqueda mesa, pedido, consumo, propina, salida |
| **Trabajadores** | ✅ Completo | Contratación, transporte platos, asistencia tareas |
| **Construcción / Grid** | ✅ Completo | Cuadrícula 2D, colocación, validación ocupación |
| **Progresión / Misiones** | ✅ Completo | Niveles 1-50, XP, misiones principales/secundarias |
| **Tutorial Onboarding** | ✅ Completo | Pasos guiados interactivos |
| **Guardado (Save/Load)** | ✅ Completo | JSON en `persistentDataPath`, autosave, pause/quit |

---

## 8. ASSETS APROBADOS — ESTADO DE PROTECCIÓN

### Lotes 01–08 ALIMENTOS (BLINDADOS — NO MODIFICAR)
- **Lote 01:** 44/45 frenchfries, 95/96 steak, 97/98 sushi, rec_leche_asada, rec_mote_huesillos, ing_flour_con_polvo
- **Lote 02:** ing_aji_chileno, ing_cebolla, ing_chimichurri, ing_choclo, ing_huesillo, ing_mote, ing_palta, ing_porotos, ing_tomate, ing_vienesa
- **Lote 03:** ing_cebolla_picada, ing_choclo_desgranado, ing_huevo_frito, ing_masa_amasada, ing_palta_molida, ing_pollo_desmenuzado, ing_tomate_picado, ing_vacuno_asado
- **Lote 04:** ing_mayonesa, ing_mostaza, ing_chimichurri_frasco, ing_aceite_oliva, ing_aji_polvo, ing_merken, ing_oregano, ing_pimienta, ing_sal, ing_salsa_tomate
- **Lote 05:** 10 frutas rediseñadas (apple_red, banana, blueberry, cherry, lemon, mandarin, peach, pineapple, strawberry, watermelon)
- **Lote 06-08:** Estados de choclo, palta, tomate, cebolla, papa (familia completa)

### Patrimonio Visual Inmutable
- **Gabriela Mistral v5:** `cand_memorial_rostro_mistral_v5.png` (SHA-256: D15DF0B9...)
- **Torre Bauer v4:** `cand_torre_bauer_almenada_v4.png` (SHA-256: 18DC504A...)

**Regla:** Ningún agente ni proceso automático puede modificar estos `.png` ni sus `.meta` sin autorización humana expresa.

---

## 9. RENDIMIENTO Y CALIDAD

| Métrica | Valor Objetivo | Estado Actual |
|---------|----------------|---------------|
| **FPS objetivo móvil** | 60 FPS | Pendiente prueba en device |
| **Memoria** | < 300 MB | Pendiente perfilado |
| **Tamaño build Windows** | < 500 MB | Pendiente build |
| **Errores consola runtime** | 0 | 0 en última Protocol26 run |

---

## 10. PRÓXIMOS PASOS INMEDIATOS

1. **Ejecutar Protocol26 completo post-fixes** (1920x1080) para confirmar 26/26 PASS
2. **Corregir casos fallidos restantes** (2.1, 2.5, 3.2, 3.3, 4.4, 4.5, 5.1, 5.2, 5.4, 6.1, 7.1, 7.2)
3. **Eliminar `UatSpriteProbe.cs`** temporal
4. **Suite EditMode completa** (381/381 PASS previo)
5. **Build Windows limpio** + Golden Path E2E
6. **Documentación comparativa ANTES/DESPUÉS** con capturas reales
7. **Solicitar autorización visual** antes de commit/push

---

## 11. CAPTURAS ANTES — PENDIENTES

Las siguientes capturas de GameView real (1920x1080) deben generarse y guardarse en `Evidencia/ANTES/`:

- [ ] Menú principal
- [ ] Selección personaje
- [ ] Prólogo
- [ ] Restaurante abierto (día)
- [ ] Cocina completa (vista general)
- [ ] Cada estación de cocina (8 estaciones)
- [ ] Comandas activas
- [ ] Mesas ocupadas con clientes
- [ ] Pedidos en preparación
- [ ] Cliente siendo atendido
- [ ] NPC comerciantes en plaza
- [ ] Plaza Gabriela Mistral (día/noche)
- [ ] Teléfono abierto (Home)
- [ ] Tienda teléfono (categorías)
- [ ] App Misiones (progreso/recompensas)
- [ ] Recetario (bloqueadas/desbloqueadas)
- [ ] Chat / Diálogos
- [ ] Inventario
- [ ] Modo construcción
- [ ] Atardecer / Noche (iluminación)
- [ ] Resumen de jornada

**Nota:** Cada captura debe registrar: escena, resolución, fecha, commit (`502912d6`), estado de prueba.

---

*Generado automáticamente como línea base para operación CIERRE_100. No modifique este archivo; cree fichas de corrección en `02_COMPARATIVA_ANTES_DESPUES.md`.*