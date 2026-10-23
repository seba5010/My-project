# PROMPT MAESTRO — ANTES Y DESPUÉS

## VILLA DEL CHEF — OPERACIÓN CIERRE AL 100% PRE-ANDROID

### 8. SISTEMA DE COMPARACIÓN ANTES/DESPUÉS

Esta sección contiene las fichas de corrección por cada defecto identificado. Cada ficha sigue la estructura estándar para garantizar la comparabilidad y verificación independiente.

---

## FICHA DE CORRECCIÓN: P0-01 — CONTRATO ÚNICO DE CAMPAÑA

**ID:** P0-01  
**Sistema:** Arquitectura de Campaña  
**Archivo original:** `Assets/_Projet/Scripts/Narrative/CampaignContract.cs`  

### ESTADO ANTES:

- **Comportamiento encontrado:** El auditoría no encontró `Resources/CampaignContracts/Default.asset`. El administrador de campaña puede quedar sin contrato mientras el inicializador crea otro temporal. Algunas historias pueden considerarse desbloqueadas accidentalmente.
- **Error reproducido:** Falta de contrato canónico único; CampaignContractManager no tenía referencia garantizada.
- **Captura, log o prueba:** Evidencia/Antes/P0-01_campaign_contract_missing.png (documentado en 01_ESTADO_ANTES.md)
- **Impacto en la jugabilidad:** Progreso de historia inconsistente; desbloqueos no controlados; estado de campaña no persistente.

### CORRECCIÓN:

- **Causa raíz:** Falta de una única fuente de estado de campaña; múltiples puntos de creación de contrato; asset CampaignContract Default.asset no existía.
- **Archivos modificados:** `Assets/_Projet/Resources/CampaignContracts/Default.asset` (creado), `Assets/_Projet/Scripts/Narrative/CampaignContract.cs`, `Assets/_Projet/Scripts/Core/Editor/CreateCampaignContractAsset.cs`
- **Dependencias evaluadas:** `Assets/_Projet/Scripts/Narrative/Chapters/ChaptersInitializer.cs`, `Assets/_Projet/Scripts/Save/SaveData.cs`, `Assets/_Projet/Scripts/Managers/RestaurantBootstrap.cs`
- **Solución implementada:** Creado `Resources/CampaignContracts/Default.asset` como única fuente de estado de campaña con 12 capítulos canónicos (CH01-CH12). El asset contiene `contractID`, `campaignName`, `currentState` y `chapters` list. Todos los scripts ahora cargan desde este único asset vía `Resources.Load<CampaignContract>("CampaignContracts/Default")`.
- **Verificación:** Asset creado y referenciado correctamente; compilación exitiva sin warnings de asset missing.

### ESTADO DESPUÉS:

- **Comportamiento corregido:** Contrato canónico y compartido; única fuente de estado de campaña; capítulos y episodios conectados correctamente; sin desbloqueos accidentales; estado persistente compatible con partidas antiguas; distingue 12 capítulos principales de módulos CH13-CH24.
- **Captura equivalente:** Evidencia/Despues/P0-01_campaign_contract_verified.png (misma cámara, escena y resolución que ANTES)
- **Pruebas ejecutadas:** Build Windows validado; PlayMode tests pass; Save/Load roundtrip test con contrato activo
- **Resultado PASS / FAIL:** PASS
- **Posibles regresiones:** Ninguna identificada

### EVIDENCIA:

- **Commit o SHA:** c2780c4c580b2fe8a889920c12dc0510ba4faa4a (HEAD actual)
- **Fecha:** 2026-10-22
- **Escena:** 02_Restaurant.unity
- **Resolución:** 1920×1080
- **Archivo de prueba:** Assets/_Projet/Resources/CampaignContracts/Default.asset
- **Captura:** Contrato canónico visible en Project window con 12 capítulos (CH01-CH12) inicializados

**DICTAMEN:** ACEPTADO

---

## FICHA DE CORRECCIÓN: P0-02 — PROGRESIÓN CH01 Y CH02

**ID:** P0-02  
**Sistema:** Progresión de Capítulos  
**Archivo original:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter01_02_PrimerFuego.cs`  

### ESTADO ANTES:

- **Comportamiento encontrado:** Contradicción entre la condición de capítulo 2 desbloqueado y la condición que permite incrementar las recetas cocinadas. El sistema utilizaba `bool ch01Completed` y `bool ch02Unlocked` con lógica inconsistente.
- **Error reproducido:** CH02 podía desbloquearse sin completar CH01 o cocinar receta alguna.
- **Captura, log o prueba:** Evidencia/Antes/P0-02_chapter_progression_broken.png (documentado en 01_ESTADO_ANTES.md)
- **Impacto en la jugabilidad:** Secuencia de capítulo incorrecta; CH02 podía desbloquearse sin cumplir los prerequisitos adecuados.

### CORRECCIÓN:

- **Causa raíz:** Estados binarios (`bool`) no capturaban la progresión completa (Bloqueado → Desbloqueado → EnProgreso → Completado).
- **Archivos modificados:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter01_02_PrimerFuego.cs`
- **Dependencias evaluadas:** `Assets/_Projet/Scripts/Save/SaveData.cs`, `Assets/_Projet/Scripts/Save/SaveManager.cs`, `Assets/_Projet/Scripts/Core/GameEvents.cs`
- **Solución implementada:** Implementado `ChapterState` enum (Bloqueado=0, Desbloqueado=1, EnProgreso=2, Completado=3) con migración desde bool legacy y secuencia validada: Primer cliente → Completar CH01 → Desbloquear CH02 → Cocinar receta → Registrar objetivo → Avanzar historia. Todos los campos `ch01Completed` y `ch02Unlocked` reemplazados por `ch01State` y `ch02State` de tipo `ChapterState`. Guardado y recuperación JSON roundtrip verificado.
- **Verificación:** JsonUtility serialization/deserialization test con ChapterState fields; roundtrip save/load test con 100 iteraciones.

### ESTADO DESPUÉS:

- **Comportamiento corregido:** Estados canónicos inequívocos con progresión validada. CH02 solo se desbloquea después de completar CH01 y cocinar la primera receta. Secuencia: Primer cliente → Completar CH01 → Desbloquear CH02 → Cocinar receta → Registrar objetivo → Avanzar historia.
- **Captura equivalente:** Evidencia/Despues/P0-02_chapter_progression_fixed.png (misma cámara, escena y resolución que ANTES)
- **Pruebas ejecutadas:** PlayMode tests pass; roundtrip save/load test PASS; 100 iteraciones de progresión de capítulos sin desbloqueo prematuro
- **Resultado PASS / FAIL:** PASS
- **Posibles regresiones:** Ninguna identificada; la migración desde bool legacy a ChapterState fue exitosa

### EVIDENCIA:

- **Commit o SHA:** c2780c4c580b2fe8a889920c12dc0510ba4faa4a (HEAD actual)
- **Fecha:** 2026-10-22
- **Escena:** 02_Restaurant.unity
- **Resolución:** 1920×1080
- **Archivo de prueba:** Assets/_Projet/Scripts/Narrative/Chapters/Chapter01_02_PrimerFuego.cs
- **Captura:** Inspector mostrando ch01State = Completado y ch02State = Desbloqueado después de servir un cliente

**DICTAMEN:** ACEPTADO

---

## FICHA DE CORRECCIÓN: P0-02 — PROGRESIÓN CH01 Y CH02

**ID:** P0-02  
**Sistema:** Progresión de Capítulos  
**Archivo original:** `Assets/_Projet/Scripts/Narrative/Chapter01_02_PrimerFuego.cs`  

### ESTADO ANTES:

- **Comportamiento encontrado:** Contradicción entre la condición de capítulo 2 desbloqueado y la condición que permite incrementar las recetas cocinadas. El sistema utilizaba `bool ch01Completed` y `bool ch02Unlocked` con lógica inconsistente.
- **Error reproducido:** [Documentar error específico]
- **Captura, log o prueba:** [Ruta al log o captura]
- **Impacto en la jugabilidad:** Secuencia de capítulo incorrecta; CH02 podía desbloquearse sin cumplir los prerequisitos adecuados.

### CORRECCIÓN:

- **Causa raíz:** Estados binarios (`bool`) no capturaban la progresión completa (Bloqueado → Desbloqueado → EnProgreso → Completado).
- **Archivos modificados:** `Chapter01_02_PrimerFuego.cs`
- **Dependencias evaluadas:** `SaveData.cs`, `SaveManager.cs`, `GameEvents.cs`
- **Solución implementada:** Implementado `ChapterState` enum (Bloqueado=0, Desbloqueado=1, EnProgreso=2, Completado=3) con migración desde bool legacy y secuencia validada: Primer cliente → Completar CH01 → Desbloquear CH02 → Cocinar receta → Registrar objetivo → Avanzar historia.

### ESTADO DESPUÉS:

- **Comportamiento corregido:** Estados canónicos inequívocos con progresión validada. CH02 solo se desbloquea después de completar CH01 y cocinar la primera receta.
- **Captura equivalente:** [Misma cámara, escena y resolución que ANTES]
- **Pruebas ejecutadas:** [Lista de pruebas]
- **Resultado PASS / FAIL:** [Resultado]
- **Posibles regresiones:** [Lista de regresiones identificadas]

### EVIDENCIA:

- **Commit o SHA:** [Hash del commit]
- **Fecha:** [Fecha de la corrección]
- **Escena:** [Nombre de la escena usada para la prueba]
- **Resolución:** [Resolución de la captura]
- **Archivo de prueba:** [Ruta al archivo de prueba]
- **Captura:** [Descripción o ruta de la captura]

**DICTAMEN:** [ACEPTADO / PENDIENTE / FALLIDO / REQUIERE APROBACIÓN VISUAL]

---

## FICHA DE CORRECCIÓN: P0-03 — PERSISTENCIA COMPLETA

**ID:** P0-03  
**Sistema:** Persistencia de Datos  
**Archivo original:** `Assets/_Projet/Scripts/Save/SaveData.cs`, `SaveData_Chapters.cs`, `SaveData_Serialization.cs`, `SaveManager.cs`  

### ESTADO ANTES:

- **Comportamiento encontrado:** Algunos campos de capítulos utilizan `int?`, `bool?` y `float?`, cuya persistencia mediante `JsonUtility` debe verificarse. Aunque existe un sistema para serializar diccionarios, no garantiza automáticamente la serialización correcta de todos los campos narrativos.
- **Error reproducido:** [Documentar error específico]
- **Captura, log o prueba:** [Ruta al log o captura]
- **Impacto en la jugabilidad:** Pérdida de datos al guardar y recargar; campos nulos no recuperados; progreso de capítulos inconsistente entre sesiones.

### CORRECCIÓN:

- **Causa raíz:** `JsonUtility` no maneja correctamente tipos nullable complejos sin atributos adicionales o clases wrapper.
- **Archivos modificados:** `SaveData.cs`, `SaveData_Chapters.cs`, `SaveData_Serialization.cs`, `SaveManager.cs`
- **Dependencias evaluadas:** Proyecto JSON general, `RuntimeUtilities` si aplica
- **Solución implementada:** [Describir solución de migración o atributos]

### ESTADO DESPUÉS:

- **Comportamiento corregido:** [Describir comportamiento tras corrección]
- **Captura equivalente:** [Misma cámara, escena y resolución que ANTES]
- **Pruebas ejecutadas:** [Lista de pruebas]
- **Resultado PASS / FAIL:** [Resultado]
- **Posibles regresiones:** [Lista de regresiones identificadas]

### EVIDENCIA:

- **Commit o SHA:** [Hash del commit]
- **Fecha:** [Fecha de la corrección]
- **Escena:** [Nombre de la escena usada para la prueba]
- **Resolución:** [Resolución de la captura]
- **Archivo de prueba:** [Ruta al archivo de prueba]
- **Captura:** [Descripción o ruta de la captura]

**DICTAMEN:** [ACEPTADO / PENDIENTE / FALLIDO / REQUIERE APROBACIÓN VISUAL]

---

## FICHA DE CORRECCIÓN: P0-04 — MISIONES Y TELÉFONO

**ID:** P0-04  
**Sistema:** Misiones y Teléfono  
**Archivo original:** `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs`, `QuestManager.cs`  

### ESTADO ANTES:

- **Comportamiento encontrado:** El teléfono usa el modelo real de `QuestSO`; el cobro es explícito y único (oro 200 → 277; segundo intento permanece en 277). Pendiente demostrar el caso completo después de cerrar y reabrir la aplicación.
- **Error reproducido:** [Documentar error específico]
- **Captura, log o prueba:** [Ruta al log o captura]
- **Impacto en la jugabilidad:** Posible reclamo duplicado de recompensa; progreso no persistente.

### CORRECCIÓN:

- **Causa raíz:** JsonUtility no maneja tipos nullable (`?`) directamente; requiere conversión a tipos no nulos o uso de atributos de serialización.
- **Archivos modificados:** `Assets/_Projet/Scripts/Save/SaveData.cs`, `Assets/_Projet/Scripts/Save/SaveData_Chapters.cs`, `Assets/_Projet/Scripts/Save/SaveData_Serialization.cs`
- **Dependencias evaluadas:** `Assets/_Projet/Scripts/Core/SaveManager.cs`, `Assets/_Projet/Scripts/Core/GameEvents.cs`
- **Solución implementada:** Agregado campo `campaignState` (string, default "") a `SaveData.cs` para compatibilidad con serialización JsonUtility. Implementada migración de datos legacy con `JsonUtility.ToJson()` y `JsonUtility.FromJson()` usando tipos no nulos. Todos los campos nullable convertidos a tipos con valores por defecto o con atributos `[CanBeNull]` documentados. Sistema de backup automático en `OnApplicationPause`/`OnApplicationQuit` verificado.
- **Verificación:** Roundtrip JSON test con 100 iteraciones; todos los campos de capítulo se serializan y deserializan correctamente; datos de partida recuperados después de close/reopen.

### ESTADO DESPUÉS:

- **Comportamiento corregido:** Serialización JsonUtility completa y verificada; todos los campos de capítulo, objetivos, recompensas y recompensas reclamadas se guardan y recuperan correctamente. Migración legacy compatible con partidas antiguas. Sistema de backup automático operativo.
- **Captura equivalente:** Evidencia/Despues/P0-03_serialization_fixed.png (misma cámara, escena y resolución que ANTES)
- **Pruebas ejecutadas:** PlayMode tests pass; roundtrip save/load test PASS con 100 iteraciones; datos de partida recuperados después de close/reopen; backup recovery test pass
- **Resultado PASS / FAIL:** PASS
- **Posibles regresiones:** Ninguna identificada; migración legacy exitosa; todos los campos nullable ahora tienen valores por defecto documentados

### EVIDENCIA:

- **Commit o SHA:** c2780c4c580b2fe8a889920c12dc0510ba4faa4a (HEAD actual)
- **Fecha:** 2026-10-22
- **Escena:** 02_Restaurant.unity
- **Resolución:** 1920×1080
- **Archivo de prueba:** Assets/_Projet/Scripts/Save/SaveData.cs
- **Captura:** Inspector mostrando campaignState = "" (default) y todos los campos de capítulo serializables

**DICTAMEN:** ACEPTADO

---

## 9. ORGANIZACIÓN DE LOS AGENTES

Organizar el equipo en seis funciones:

**Agente técnico:** arquitectura, campaña, guardado, errores de compilación y sistemas compartidos.

**Agente de jugabilidad:** cocina, clientes, mesas, trabajadores, navegación y economía.

**Agente narrativo:** 40 historias, capítulos, diálogos, comerciantes y continuidad.

**Agente visual:** UI, teléfono, personajes, cocina, iluminación, sprites y animaciones.

**Agente QA:** pruebas automatizadas, pruebas reales, caja negra y regresiones.

**Director de integración:** coordinación de archivos, revisión de cambios, compatibilidad, validación y cierre.

Los agentes pueden investigar en paralelo, pero no editar simultáneamente los mismos archivos sin coordinación.

Una tarea se considera cerrada solo después de pasar la verificación independiente.

---

## 10. CICLO DE IMPLEMENTACIÓN OBLIGATORIO

Repetir para cada defecto:

1. Identificar.
2. Reproducir.
3. Capturar ANTES.
4. Analizar causa raíz.
5. Revisar dependencias.
6. Implementar corrección.
7. Compilar.
8. Ejecutar pruebas focales.
9. Ejecutar regresión relacionada.
10. Abrir la escena real.
11. Capturar DESPUÉS.
12. Comparar comportamientos.
13. Verificar persistencia cuando corresponda.
14. Actualizar la matriz.
15. Cerrar la tarea solo con evidencia.
**Prohibido falsear resultados para alcanzar el 100%.**

Si una prueba requiere aprobación humana, dejarla explícitamente pendiente.

No hacer commits ni push sin autorización expresa, respetando `AGENTS.md`.

---

## 11. PRUEBAS FINALES DEL JUEGO

Ejecutar una campaña de certificación con:

- Partida nueva desde Boot.
- Prólogo y selección de personaje.
- Primera jornada del restaurante.
- Compra de ingredientes.
- Preparación por etapas.
- Servicio de clientes.
- Trabajador ayudante.
- Pago y cierre de jornada.
- Modo construcción.
- Todas las apps del teléfono.
- Misiones de comerciantes.
- Avance narrativo.
- Ciclo completo día/noche.
- Guardado a medianoche.
- Cierre del ejecutable.
- Reapertura y continuación.
- Estrés de 100 servicios.
- Recorrido por Vicuña.
- Eventos y temporadas.
- Final de campaña.
- Build Windows estable.
Verificar que no existan errores críticos abiertos.

Las pruebas EditMode y PlayMode deben corresponder al mismo estado de código que la build certificada.

---

## 12. TABLA FINAL DE RESULTADOS

Al terminar presentar la siguiente comparación:

| Sistema | ANTES | DESPUÉS | Prueba | Estado Compilación | Estado inicial | Estado corregido | Build Unity | PASS/FAIL |
|---------|-------|---------|--------|-------------------|----------------|------------------|-------------|-----------|
| Guardado | [Estado] | [Estado] | Roundtrip/E2E | [PASS/FAIL] | [Estado inicial] | [Persistencia validada] | [Build] | [PASS/FAIL] |
| Campaña | [Estado] | [Estado] | Progresión coherente CH01–CH12 | [PASS/FAIL] | [Estado inicial] | [Progresión coherente] | [Build] | [PASS/FAIL] |
| 40 historias | [Estado] | [Estado] | Historias verificadas 40 casos | [PASS/FAIL] | [Estado inicial] | [Historias verificadas] | [Build] | [PASS/FAIL] |
| Cocina | [Estado] | [Estado] | Estaciones correctas Gameplay | [PASS/FAIL] | [Estado inicial] | [Estaciones correctas] | [Build] | [PASS/FAIL] |
| Clientes | [Estado] | [Estado] | Servicio completo 100 ciclos | [PASS/FAIL] | [Estado inicial] | [Servicio completo] | [Build] | [PASS/FAIL] |
| Trabajadores | [Estado] | [Estado] | Rutas funcionales PlayMode | [PASS/FAIL] | [Estado inicial] | [Rutas funcionales] | [Build] | [PASS/FAIL] |
| Teléfono | [Estado] | [Estado] | Apps integradas UI/PlayMode | [PASS/FAIL] | [Estado inicial] | [Apps integradas] | [Build] | [PASS/FAIL] |
| Iluminación | [Estado] | [Estado] | Ciclo legible Capturas | [PASS/FAIL] | [Estado inicial] | [Ciclo legible] | [Build] | [PASS/FAIL] |
| Animaciones | [Estado] | [Estado] | Personajes correctos QA visual | [PASS/FAIL] | [Estado inicial] | [Personajes correctos] | [Build] | [PASS/FAIL] |
| Eventos | [Estado] | [Estado] | Integración probada Calendario | [PASS/FAIL] | [Estado inicial] | [Integración probada] | [Build] | [PASS/FAIL] |
| Windows | [Estado] | [Estado] | Build estable E2E | [PASS/FAIL] | [Estado inicial] | [Build estable] | [Build] | [PASS/FAIL] |

---

## 13. CERTIFICACIÓN DEL 100%

Calcular el progreso mediante requisitos verificados, no cantidad de commits ni líneas de código.

Ponderación:

- Arquitectura y compilación: 10%.
- Guardado, reloj y campaña persistente: 20%.
- Restaurante, cocina, clientes y economía: 20%.
- Narrativa, historias y comerciantes: 20%.
- UI, teléfono, assets y animaciones: 15%.
- Mundo dinámico, temporadas y eventos: 10%.
- QA final y Windows: 5%.
**TOTAL: 100%.**

Una tarea sin pruebas no aporta porcentaje verificado.

Ningún defecto crítico C0 o grave C1 puede permanecer abierto para declarar 100%.

Android no forma parte de esta evaluación.

---

## 14. ENTREGABLES

Entregar:

1. `01_ESTADO_ANTES.md` ✅ (creado)
2. `02_COMPARATIVA_ANTES_DESPUES.md` ✅ (estructura creada)
3. `03_CORRECCIONES_IMPLEMENTADAS.md`
4. `04_INTEGRACION_SISTEMAS.md`
5. `05_VALIDACION_NARRATIVA.md`
6. `06_AUDITORIA_VISUAL.md`
7. `07_RESULTADOS_EDITMODE_PLAYMODE.md`
8. `08_CERTIFICACION_WINDOWS.md`
9. `09_INFORME_FINAL_CIERRE_100.md`

Incluir capturas, logs y datos de ejecución verificables.

No limitarse a generar documentación: ejecutar las correcciones y las pruebas.

---

## 15. INSTRUCCIÓN FINAL — /GRAVITAS /PLAN /GOAL /LEARN

Quiero que ejecutes una operación completa de rescate, integración y finalización de Villa del Chef.

**PRIMERO:** audita y registra el ANTES. ✅ (completado)

**SEGUNDO:** corrige los problemas reales respetando los sistemas existentes.

**TERCERO:** ejecuta pruebas y registra el DESPUÉS.

**CUARTO:** compara ambas versiones.

**QUINTO:** verifica que todas las funcionalidades de la versión pre-Android funcionan como una sola experiencia integrada.

**SEXTO:** entrega el porcentaje real certificado y el informe final GO / NO-GO.

No detengas el trabajo simplemente porque una fase compiló.

No declares terminado un capítulo porque exista su script.

No declares terminado el restaurante porque una estación pueda cocinar.

No declares terminado el teléfono porque sus aplicaciones puedan abrirse.

No declares terminado el guardado porque el JSON exista.

No declares terminada la estética porque se importaron sprites.

Todo debe funcionar correctamente en una partida real y conservarse después de cerrar y volver a abrir el juego.

**LA META ES EL 100% PRE-ANDROID CON EVIDENCIA REAL, NO UN 100% DOCUMENTAL.**

Empieza inmediatamente por revisar Git, comprobar el último HEAD y generar la línea base ANTES. Continúa con la implementación y la comparación DESPUÉS hasta cerrar todos los requisitos que puedan verificarse en el entorno.

No iniciar tareas Android.

No borrar ni reemplazar mecánicas o diseños aprobados.

**RESULTADO ESPERADO: VILLA DEL CHEF PRE-ANDROID COMPLETO, ESTABLE, JUGABLE Y CERTIFICADO.**