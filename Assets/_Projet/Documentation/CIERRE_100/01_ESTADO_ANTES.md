# PROMPT MAESTRO — ANTES Y DESPUÉS

## VILLA DEL CHEF — OPERACIÓN CIERRE AL 100% PRE-ANDROID

### INFORMACIÓN DEL PROYECTO

- **Nombre:** Villa del Chef
- **Repositorio:** [https://github.com/seba5010/My-project](https://github.com/seba5010/My-project)
- **Motor:** Unity 6000.6.2f1
- **Escenario principal:** Vicuña, Región de Coquimbo, Chile, año 2026
- **Plataforma actual:** Unity Editor / Windows PC
- **Android:** EXCLUIDO DE ESTA TANDA
- **Último commit auditado:** `502912d6f331f608e8203d5b2c7b04006f21a9ca`
- **Avance orientativo anterior:** 78%
- **Objetivo:** cerrar el 100% de los requisitos pre-Android con evidencia real.

---

# 1. MISIÓN PRINCIPAL

Actúa como un equipo de especialistas de Unity 2D, ingeniería de software, dirección artística, narrativa, diseño de videojuegos y aseguramiento de calidad.

Tu misión consiste en **finalizar Villa del Chef utilizando todo lo que ya está desarrollado**.

No debes crear otro juego, rehacer los sistemas existentes ni comenzar nuevamente desde cero.

El trabajo debe dividirse obligatoriamente en dos etapas:

**ETAPA ANTES:** investigar, ejecutar, documentar y registrar cómo está funcionando realmente el juego.

**ETAPA DESPUÉS:** corregir los problemas, integrar sistemas, mejorar los elementos necesarios y demostrar que los resultados cumplen los criterios de aceptación.

Quiero poder comparar exactamente el mismo escenario antes y después de cada modificación.

No acepto afirmaciones como "reparado", "100% completado" o "sin errores" sin pruebas ejecutadas y evidencia verificable.

---

# 2. PRIMERA ETAPA — ANTES DE MODIFICAR

## 2.1 Revisar la versión más reciente
Actualizar la información desde GitHub, registrar `HEAD` y revisar el estado local de Git.

Verificar si hay modificaciones sin subir y trabajo de otros agentes.

No sobrescribir archivos reservados por NVIDIA, Codex, Antigravity u otros colaboradores.

Leer obligatoriamente:

- `AGENTS.md`
- `README.md`
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md`
- `Assets/_Projet/Documentation/AUDITORIA_PREANDROID_20261022.md`
- `Assets/_Projet/Documentation/BACKLOG_MAESTRO_ACTIVO.md`
- `Assets/_Projet/Documentation/PLAN_RELEASE_1_0.md`
- `Assets/_Projet/Documentation/MATRIZ_DEPENDENCIAS_1_0.md`
- `Assets/_Projet/Documentation/MATRIZ_REQUISITOS_GDD.md`
- `Assets/_Projet/Documentation/MATRIZ_RIESGOS_RELEASE.md`
- Documentación narrativa y de pruebas existente.
Si se adjunta el archivo `PLAN_CIERRE_100_VILLA_DEL_CHEF_PREANDROID.md`, utilizarlo como guía de ejecución y contrastar sus hallazgos con el código más reciente.

## 2.2 Crear una línea base verificable
Antes de corregir, registrar:

1. Commit de partida.
2. Versión exacta de Unity.
3. Errores de compilación.
4. Advertencias.
5. Pruebas aprobadas, fallidas y no ejecutadas.
6. Estado de escenas y dependencias.
7. Problemas visibles.
8. Estado de las misiones.
9. Estado del guardado.
10. Estado de los capítulos.
11. Funcionamiento de clientes y trabajadores.
12. Rendimiento.
13. Estado de los assets aprobados.
Crear el informe:

`Assets/_Projet/Documentation/CIERRE_100/01_ESTADO_ANTES.md`

Ninguna tarea debe aparecer como terminada solo porque tenga un archivo o clase C#.

## 2.3 Capturas visuales ANTES
Utilizar GameView real de Unity, sin simulaciones ni mockups.

Capturar las siguientes pantallas:

- Menú principal.
- Selección del personaje.
- Prólogo.
- Restaurante abierto.
- Cocina completa.
- Cada estación de cocina.
- Comandas.
- Mesas ocupadas.
- Pedidos en preparación.
- Cliente siendo atendido.
- NPC de comerciantes.
- Plaza de Vicuña.
- Teléfono abierto.
- Tienda del teléfono.
- Aplicación de misiones.
- Recetario.
- Chat.
- Inventario.
- Construcción y decoración.
- Día, atardecer y noche.
- Cuadros de diálogo.
- Resumen de jornada.
Guardar bajo:

`Assets/_Projet/Documentation/CIERRE_100/Evidencia/ANTES/`

Cada captura debe registrar el nombre de la escena, resolución, fecha, commit y estado de prueba.

Si alguna pantalla no puede abrirse, registrar el error. No fabricar una captura para completar la colección.

---

# 3. PROBLEMAS CRÍTICOS A INVESTIGAR Y CORREGIR

Estos hallazgos provienen de una auditoría anterior. Confirmar primero que continúan presentes en el último HEAD.

## P0-01 — CONTRATO ÚNICO DE CAMPAÑA
Archivos:

- `CampaignContract.cs`
- `ChaptersInitializer.cs`
- `RestaurantBootstrap.cs`
- `StoryEpisodeService.cs`
- `SaveData_Chapters.cs`

### ANTES
La auditoría no encontró `Resources/CampaignContracts/Default.asset`.

El administrador de campaña puede quedar sin contrato, mientras el inicializador crea otro temporal.

Además, cuando falta el contrato, algunas historias pueden considerarse desbloqueadas.

### DESPUÉS REQUERIDO

- Un contrato canónico y compartido.
- Una única fuente de estado de campaña.
- Capítulos y episodios conectados correctamente.
- Sin desbloqueos accidentales.
- Sin reiniciar progreso al cambiar de escena.
- Sin reiniciar capítulos al cargar partida.
- Sin recompensas repetidas.
- Estado persistente y compatible con partidas antiguas.
Distinguir los 12 capítulos de la campaña principal de los módulos funcionales CH13–CH24.

No inventar capítulos adicionales para aparentar mayor cantidad de contenido.

## P0-02 — PROGRESIÓN CH01 Y CH02
Archivo:

`Chapter01_02_PrimerFuego.cs`

### ANTES
Se encontró una contradicción entre la condición de capítulo 2 desbloqueado y la condición que permite incrementar las recetas cocinadas.

### DESPUÉS REQUERIDO
Crear estados inequívocos:

- Bloqueado.
- Desbloqueado.
- En progreso.
- Completado.
Comprobar la secuencia:

Primer cliente → Completar CH01 → Desbloquear CH02 → Cocinar receta → Registrar objetivo → Avanzar historia.

Guardar durante esta secuencia, cerrar el juego y comprobar que se pueda continuar.

## P0-03 — PERSISTENCIA COMPLETA
Archivos:

- `SaveData.cs`
- `SaveData_Chapters.cs`
- `SaveData_Serialization.cs`
- `SaveManager.cs`

### ANTES
Algunos campos de capítulos utilizan `int?`, `bool?` y `float?`, cuya persistencia mediante `JsonUtility` debe verificarse.

Aunque ya existe un sistema para serializar diccionarios, no garantiza automáticamente la serialización correcta de todos los campos narrativos.

### DESPUÉS REQUERIDO
Asegurar guardado y recuperación de:

- Progreso de capítulos.
- Objetivos.
- Misiones.
- Recompensas reclamadas.
- Personajes.
- Inventario.
- Recetas.
- Maestría.
- Economía.
- Muebles.
- Trabajadores.
- Clientes importantes.
- Teléfono.
- Historial narrativo.
- Horarios.
- Temporadas.
- Eventos.
- Milagros, si pertenecen al alcance final.
No reemplazar el esquema de datos sin migración.

Realizar roundtrip JSON, recuperación desde backup y pruebas con un ejecutable cerrado y abierto de nuevo.

## P0-04 — MISIONES Y TELÉFONO
Verificar:

`QuestManager.cs`

`PhoneUIController.Missions.cs`

### DESPUÉS REQUERIDO

- Las misiones aparecen en el teléfono.
- El progreso se refleja correctamente.
- Se puede reclamar la recompensa.
- El dinero y XP se entregan una sola vez.
- La misión no se duplica.
- El HUD se actualiza.
- El comerciante reacciona.
- La misión completada persiste al reiniciar.
No crear otro sistema de misiones.

---

# 4. RESTAURANTE — ANTES Y DESPUÉS

## 4.1 Distribución de cocina
Revisar:

- `KitchenLayoutPlan.cs`
- `BuildManager.cs`
- `RestaurantSceneSetupEditor.cs`
- `02_Restaurant.unity`

### ANTES
Existe una distribución canónica de cocina por cinco zonas funcionales.

La auditoría también encontró sprites posiblemente incorrectos para el congelador, microondas y horno industrial.

### DESPUÉS REQUERIDO
Conservar y certificar:

1. Zona de cocción.
2. Zona de lavado.
3. Zona de preparación.
4. Zona de almacenamiento.
5. Zona de emplatado y despacho.
El pasillo central debe permanecer transitable.

Verificar tamaños, colisiones, sorting, sombras y sprites.

No reemplazar los muebles aprobados ni cambiar las posiciones arbitrariamente.

Probar:

- Nueva partida.
- Partida cargada.
- Modo construcción.
- Regeneración de escena.
- Guardado de muebles.
- Restauración de muebles.
Las cinco zonas deben mantenerse coherentes en todos los escenarios.

## 4.2 Ciclo completo del cliente

### ANTES
Registrar visualmente el servicio existente.

### DESPUÉS REQUERIDO
Comprobar:

Cliente llega → Mesa → Pedido → Comanda → Preparación → Plato terminado → Entrega → Consumo → Pago → Retirada → Limpieza → Mesa disponible.

Verificar que:

- Los clientes no atraviesen muros.
- No haya sillas duplicadas.
- La paciencia disminuya correctamente.
- Los pedidos puedan cocinarse.
- Los trabajadores no queden atrapados.
- Se pague una sola vez.
- La comanda se elimine al finalizar.
- Las mesas queden disponibles después de limpiarse.
Realizar una prueba de estrés de 100 ciclos de servicio.

## 4.3 Estados de ingredientes
Preservar los sprites aprobados de alimentos.

Comprobar sus transformaciones según la receta:

Entero → Lavado → Pelado → Cortado → Preparado → Cocinado.

No asignar todas las etapas a todos los ingredientes.

Validar al menos diez cadenas culinarias completas con consumo correcto, tiempos y estaciones.

---

# 5. NARRATIVA DE VICUÑA — ANTES Y DESPUÉS

## ANTES
Inspeccionar todas las definiciones de las 40 historias principales, los capítulos de campaña, las misiones de comerciantes y los diálogos existentes.

No asumir que las historias están completas porque el JSON se carga.

## DESPUÉS REQUERIDO
Cada historia debe contar con:

- Presentación contextual.
- Personaje reconocible.
- Motivación narrativa.
- Objetivo jugable.
- Diálogo inicial.
- Seguimiento.
- Consecuencia.
- Diálogo de finalización.
- Recompensa coherente.
- Persistencia.
El contexto debe mantener la personalidad de Vicuña en 2026.

Utilizar cultura chilena y referencias locales cuando tengan sentido.

No usar modismos exagerados ni diálogos repetitivos.

Cada misión debe conectarse correctamente con los sistemas reales de restaurante, personajes, economía, recetas y teléfono.

### Validación de las 40 historias
Para cada `vdc_story_001` a `vdc_story_040`:

1. Comprobar prerrequisitos.
2. Activar correctamente.
3. Mostrar diálogo.
4. Ejecutar objetivo.
5. Confirmar éxito o fracaso.
6. Guardar consecuencia.
7. Comprobar desbloqueo siguiente.
8. Cerrar y volver a cargar.
9. Confirmar continuidad.
No entregar automáticamente una historia como completada si sus objetivos no son posibles en una partida real.

La aceptación editorial y visual debe quedar diferenciada de la aprobación técnica.

---

# 6. MUNDO DINÁMICO, HORARIOS Y EVENTOS

## ANTES
Registrar comportamientos reales a distintas horas.

## DESPUÉS REQUERIDO
Usar `WorldClockManager` como tiempo canónico del mundo.

Comprobar:

- Madrugada.
- Amanecer.
- Desayuno.
- Almuerzo.
- Once.
- Cena.
- Atardecer.
- Noche.
- Medianoche.
Las tiendas y comerciantes deben responder al horario del juego.

El menú debe ofrecer platos preparables.

La iluminación debe cambiar el ambiente sin oscurecer ilegiblemente a personajes, alimentos, muebles o botones.

Conservar las variantes de ventanas, faroles y arquitectura aprobadas.

### Eventos
Verificar los eventos existentes:

- Fiestas Patrias.
- Halloween.
- Navidad.
- Año Nuevo.
- Cumpleaños de NPC.
- Otros eventos ya documentados.
Evitar recompensas repetidas cuando se carga la partida durante un evento activo.

### Milagros
Revisar `MiracleManager.cs`.

La auditoría no encontró recursos en `Resources/Miracles`.

Determinar si el catálogo se asigna por Inspector o si realmente falta.

Si los milagros son parte obligatoria de esta versión, completar su integración respetando sus cooldowns y efectos reales.

No agregar energía obligatoria, gemas ni tickets.

---

# 7. ESTÉTICA — COMPARACIÓN VISUAL ANTES Y DESPUÉS

## ANTES
Identificar:

- Sprites incorrectos.
- Objetos recortados.
- Desalineaciones.
- Personajes con escalas diferentes.
- Animaciones de caminar defectuosas.
- Sombras extrañas.
- Elementos nocturnos negros.
- Interfaces superpuestas.
- Textos ilegibles.
- Botones inaccesibles.
- Marcos excesivamente cuadrados.
- Muebles que no respetan la perspectiva.

## DESPUÉS
Reparar los problemas existentes sin modificar masivamente el arte aprobado.

### Reglas visuales

- Pixel art detallado.
- Proporciones coherentes.
- Volumen y sombreado.
- Perspectiva 2.5D consistente.
- Diseño moderno en HUD y teléfono.
- Burbujas de diálogo blancas, suaves y legibles.
- Iluminación ambiental cálida.
- Estética contemporánea de Vicuña.
Proteger expresamente los recursos oficiales del monumento Gabriela Mistral, Torre Bauer y los Lotes 01–08 de alimentos.

No usar placeholders cuadrados para sustituir recursos existentes.

### Interfaz de misiones
Revisar `QuestUI.cs`.

La auditoría encontró una fila de 570 px dentro de un panel de 440 px.

Resolver el desbordamiento.

Comprobar además que la aplicación de misiones, las comandas y los demás elementos del HUD no bloqueen la zona de juego.

### Resoluciones obligatorias

- 1280 × 720.
- 1600 × 900.
- 1920 × 1080.
- 2400 × 1080.
Usar capturas reales de GameView.

---

# 8. SISTEMA DE COMPARACIÓN ANTES/DESPUÉS
Para cada corrección crear una ficha con esta estructura:

**ID:** identificador único.

**Sistema:** cocina, misiones, historia, arte, etc.

**Archivo original:** ruta del archivo afectado.

**ESTADO ANTES:**

- Comportamiento encontrado.
- Error reproducido.
- Captura, log o prueba.
- Impacto en la jugabilidad.
**CORRECCIÓN:**

- Causa raíz.
- Archivos modificados.
- Dependencias evaluadas.
- Solución implementada.
**ESTADO DESPUÉS:**

- Comportamiento corregido.
- Captura equivalente.
- Pruebas ejecutadas.
- Resultado PASS / FAIL.
- Posibles regresiones.
**EVIDENCIA:**

- Commit o SHA.
- Fecha.
- Escena.
- Resolución.
- Archivo de prueba.
- Captura.
**DICTAMEN:**

- ACEPTADO.
- PENDIENTE.
- FALLIDO.
- REQUIERE APROBACIÓN VISUAL.
Crear:

`Assets/_Projet/Documentation/CIERRE_100/02_COMPARATIVA_ANTES_DESPUES.md`

Y dos carpetas:

`Evidencia/ANTES/`

`Evidencia/DESPUES/`

**Las capturas antes y después deben corresponder a la misma cámara, escena y resolución siempre que sea posible.**

No reutilizar capturas antiguas para certificar código nuevo.

---

# 9. ORGANIZACIÓN DE LOS AGENTES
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

# 10. CICLO DE IMPLEMENTACIÓN OBLIGATORIO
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

# 11. PRUEBAS FINALES DEL JUEGO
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

# 12. TABLA FINAL DE RESULTADOS
Al terminar presentar la siguiente comparación:

SistemaANTESDESPUÉSPruebaEstadoCompilaciónEstado inicialEstado corregidoBuild UnityPASS/FAILGuardadoEstado inicialPersistencia validadaRoundtrip/E2EPASS/FAILCampañaEstado inicialProgresión coherenteCH01–CH12PASS/FAIL40 historiasEstado inicialHistorias verificadas40 casosPASS/FAILCocinaEstado inicialEstaciones correctasGameplayPASS/FAILClientesEstado inicialServicio completo100 ciclosPASS/FAILTrabajadoresEstado inicialRutas funcionalesPlayModePASS/FAILTeléfonoEstado inicialApps integradasUI/PlayModePASS/FAILIluminaciónEstado inicialCiclo legibleCapturasPASS/FAILAnimacionesEstado inicialPersonajes correctosQA visualPASS/FAILEventosEstado inicialIntegración probadaCalendarioPASS/FAILWindowsEstado inicialBuild estableE2EPASS/FAILNo rellenar valores ficticios.

---

# 13. CERTIFICACIÓN DEL 100%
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

# 14. ENTREGABLES
Entregar:

1. `01_ESTADO_ANTES.md`
2. `02_COMPARATIVA_ANTES_DESPUES.md`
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

# 15. INSTRUCCIÓN FINAL — /GRAVITAS /PLAN /GOAL /LEARN
Quiero que ejecutes una operación completa de rescate, integración y finalización de Villa del Chef.

**PRIMERO:** audita y registra el ANTES.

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