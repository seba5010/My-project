# Informe de build Windows x64 — Villa del Chef

**Fecha:** 2026-10-20 (America/Santiago)  
**Unity:** 6000.6.2f1  
**Target:** StandaloneWindows64  
**Configuración:** Development Build + DetailedBuildReport  
**Salida:** `Builds/Windows/VillaDelChef/VillaDelChef.exe`  
**Build ID:** `build_6e75931116e9`

## 1. Resultado ejecutivo

| Criterio | Resultado |
|---|---|
| Compilación Unity | **PASS** |
| Errores de build | **0** |
| Warnings de build | **7** (ninguno bloqueante para Windows x64) |
| Archivos generados | **426** |
| Tamaño total | **841.267.346 bytes** |
| Duración del build | **102.967 ms** |
| Ejecutable | `Builds/Windows/VillaDelChef/VillaDelChef.exe` |
| Arranque real | **PASS** (`00_Boot` → `01_MainMenu`); clic real revela el menú |
| Interacción del menú | **PASS con hallazgo P2**: el prompt inicial no se ve, pero el clic funciona |
| EditMode | **117/117 PASS**, 0 failed, 0 skipped |
| Commit / push | **NO REALIZADO** |

El ejecutable existe y arranca. No se declara el juego completo ni release 1.0: el recorrido E2E completo, Android físico, ciudad/plaza y arte patrimonial siguen pendientes.

## 2. Causa raíz y correcciones aplicadas

### 2.1 Error de compilación CS0246

`Assets/_Projet/Validation/TestVicunaCity.cs` era una herramienta de Editor (`EditorWindow`, `MenuItem`) dentro de un ensamblado de runtime. Se movió, junto con su `.meta`, a:

- `Assets/_Projet/Validation/Editor/TestVicunaCity.cs`
- `Assets/_Projet/Validation/Editor/TestVicunaCity.cs.meta`

GUID preservado: `0382d439fc559594bb1a17b4d9606991`. El movimiento se registró con `git mv`; no se perdió el GUID ni la referencia del asset.

### 2.2 Assets con referencias de script rotas

El primer build generó el `.exe`, pero el reporte contenía **13 errores de deserialización** de assets. Unity marcaba el build como `Succeeded` a pesar de ellos. Se corrigieron:

| Asset | Problema | Corrección |
|---|---|---|
| `Assets/_Projet/Resources/ScriptableObjects/Urban/PlazaGabrielaMistralSO.asset` | `m_Script` apuntaba a un `MonoScript` embebido (`fileID: 2`) | Reescrito como `MonoBehaviour`/ScriptableObject con el GUID real `ca316e0745fe4d669a7093fb48cb68f2`; campos `plazaName`, `plazaSize`, `centralStatue`, `ppu`, `floorTexturePath`, `ambientLightColor` preservados |
| `Assets/_Projet/Resources/Ingredients/ing_aji_color.asset` | GUID de script incorrecto `d193160a2b5349544bc5f2e1a3bc3d45` | Corregido a `4d2fd015f6fc96f4a9a2fc8371504a07` |
| `Assets/_Projet/Resources/Ingredients/ing_comino_molido.asset` | mismo GUID incorrecto | misma corrección |
| `Assets/_Projet/Resources/Ingredients/ing_oregano_elqui.asset` | mismo GUID incorrecto | misma corrección |
| `Assets/_Projet/Resources/Ingredients/ing_sal_mar.asset` | mismo GUID incorrecto | misma corrección |

Verificación: los 5 assets cargan con `AssetDatabase.LoadAssetAtPath` sin diagnósticos; los 4 ingredientes conservan su `ingredientID`. El build final reporta **0 errores**.

### 2.3 Punto de entrada de build

Se creó `Assets/_Projet/Editor/BuildWindows.cs` con:

- `BuildFromMenu()` para `Tools > Villa del Chef > Build Windows x64`.
- `BuildFromBatch()` para `-executeMethod` en batchmode.
- Validación de las 4 escenas requeridas.
- `BuildTarget.StandaloneWindows64` y `BuildOptions.Development`.
- Salida por defecto a `Builds/Windows/VillaDelChef/VillaDelChef.exe`.

No se modificaron escenas, Build Settings, mecánicas ni recursos para “hacer pasar” el build.

## 3. Configuración de build observada

| Elemento | Valor |
|---|---|
| Target | `StandaloneWindows64` |
| Development Build | Sí |
| Escenas habilitadas | `00_Boot`, `01_MainMenu`, `02_Restaurant`, `03_Prologue` |
| Orden de escenas | Sin cambios; el orden existente se preservó |
| URP | Asignado por Quality Settings (`681886c5eb7344803b6206f758bf0b1c`) |
| Color space | Linear (`m_ActiveColorSpace: 1`) |
| Input | Both / nuevo Input System (`activeInputHandler: 2`) |

El build final se ejecutó con el comando `build` del Unity Pipeline local (`StandaloneWindows64`, `Development` + `DetailedBuildReport`). `BuildWindows.cs` queda como punto de entrada reproducible para el menú de Unity y batchmode; no fue el ejecutor de esta corrida.

Nota: el timestamp del `.exe` es `2026-10-19 23:55:20` porque Unity reutilizó el lanzador nativo sin cambios; la carpeta `VillaDelChef_Data` y el reporte de 426 archivos corresponden al build final de las 00:16.

## 4. Warnings del build final

| Warning | Origen | ¿Bloquea Windows x64? | Observación |
|---|---|---|---|
| `Pipeline: No RuntimePipelineConfig asset found` | Paquete `com.unity.pipeline@0.7.0-exp.1` (servidor de automatización), no URP | No | Benigno; el servidor runtime queda deshabilitado en el Player. No se fabricó un asset vacío para ocultarlo |
| `CS0219: variable 'interval' asignada y no usada` | Código de usuario | No | Higiene de código |
| `CS0618: FindObjectOfType<T>() obsoleto` | Código de usuario | No | Recomendado migrar a `FindAnyObjectByType` en una tarea de limpieza |
| `CS0414: ChefSpecialService._hydrated` | Código de usuario | No | Campo asignado y no usado |
| `CS0414: RegularCustomerService._hydrated` | Código de usuario | No | Campo asignado y no usado |
| `UAC1015: Dictionary 'metrics' sin [SerializeField]` | Analizador de serialización Unity | No | Puede afectar la serialización de ese campo; revisar si debe persistir |
| `System.Windows.Forms.dll` referenciado por código de usuario | Dependencia no soportada en Windows Player | **Riesgo potencial** | El build termina, pero la dependencia puede fallar en runtime si se usa. Debe rastrearse y retirarse o aislarse antes de release |

Los warnings de código no se corrigieron en esta intervención para no ampliar el alcance ni tocar sistemas ajenos. Quedan registrados para una tarjeta de limpieza/release.

## 5. Prueba de arranque

Se ejecutó el `.exe` en ventana 1280×720 con `-logFile`:

```powershell
VillaDelChef.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "D:\escritorio\My project\Logs\QA_Build_20261020\Player.log"
```

Resultado:

- `00_Boot` cargó y transitó a `01_MainMenu` (splash de 1 s).
- El menú principal se renderiza correctamente; captura inicial: `main_menu_front.png`.
- `Player.log` sin excepciones de juego. Solo aparece el aviso benigno de D3D12 `failed to query info queue interface (0x80004002)`.
- El juego se cerró de forma limpia con `CloseMainWindow()`.

### 5.1 Prueba de clic real y hallazgo P2

Se repitió el arranque del build final y se envió un clic real en el centro de la ventana:

- **Pantalla inicial:** fondo, logo y personajes; **no se ve el texto “TOCA PARA COMENZAR”**. El `StartPrompt` está activo, pero `PromptTextContainer` está en `anchoredPosition.y = -380` y el botón no tiene un `Image` de raycast propio.
- **Después del clic:** el panel de menú se revela con `CONTINUAR`, `NUEVA PARTIDA`, `OPCIONES`, `CRÉDITOS` y `SALIR`; `CONTINUAR` está habilitado.
- **Conclusión:** el clic funciona y el menú es usable, pero la llamada a la acción inicial es invisible. Se clasifica como **P2 de UI/pulido, no bloqueante del build**. Corregir en una tarjeta de UI con aprobación visual.
- **Alcance:** la escena `01_MainMenu` no se modificó en esta intervención; el hallazgo es preexistente, no una regresión del build.
- **Evidencia comparativa:** `main_menu_click_qa.png` (antes/después).

**No ejecutado en esta pasada:** recorrido manual completo `MainMenu → 03_Prologue → 02_Restaurant → servicio → guardado → carga`. Queda como `PENDIENTE` para `VDC-G1-001`/`VDC-ORD-016`. No se presenta como PASS.

## 6. Pruebas automatizadas

| Suite | Resultado | Evidencia |
|---|---|---|
| EditMode completo | **117/117 PASS**, 0 failed, 0 skipped, duración 6,52 s | `EditMode_Status.json` |

La corrida se hizo sobre el worktree posterior a las correcciones de assets y al build final. No sustituye Play Mode ni Android.

## 7. Evidencia

| Evidencia | Ruta |
|---|---|
| Informe | `Assets/_Projet/Documentation/QA/Build/Windows_20261020/INFORME_BUILD_WINDOWS.md` |
| Resumen del build | `Assets/_Projet/Documentation/QA/Build/Windows_20261020/build_summary.json` |
| Reporte completo del build | `Logs/QA_Build_20261020/Build_Status_Final.json` (6,2 MB; no se versiona para evitar bloat) |
| EditMode | `Assets/_Projet/Documentation/QA/Build/Windows_20261020/EditMode_Status.json` |
| Captura inicial del menú | `Assets/_Projet/Documentation/QA/Build/Windows_20261020/main_menu_front.png` |
| Comparativa antes/después del clic | `Assets/_Projet/Documentation/QA/Build/Windows_20261020/main_menu_click_qa.png` |
| Log del Player | `Assets/_Projet/Documentation/QA/Build/Windows_20261020/Player.log` |
| Ejecutable | `Builds/Windows/VillaDelChef/VillaDelChef.exe` (ignorado por `.gitignore`) |

## 8. Estado Git

- **Esta sesión no ejecutó `git commit` ni `git push`.**
- Durante el cierre, el propietario/automatización creó y publicó dos commits locales:
  - `71a777cb`: incluye el movimiento `TestVicunaCity.cs → Validation/Editor/`.
  - `b4a370d4`: incluye `BuildWindows.cs`, las correcciones de los assets y el resto del lote de trabajo.
- `origin/main` apunta a `b4a370d4`; el commit ya está publicado. No fue creado por esta sesión y no se modificó ni se revirtió.
- `Builds/` está ignorado por `.gitignore` (`/[Bb]uilds/`); el `.exe` no se versiona.
- Quedan sin commitear la entrada de bitácora (`AI_SESSION_LOG.md`) y la carpeta de evidencia `Assets/_Projet/Documentation/QA/Build/Windows_20261020/`. No se hizo un commit adicional sin autorización.
- El worktree conserva cambios previos del usuario y de otros agentes; no se revirtió ni se sobrescribió ninguno.
- Antes de un commit documental adicional se debe revisar `git diff`, confirmar los `.meta` y separar el lote de build del resto de cambios.

## 9. Pendientes y siguientes pasos

1. Ejecutar el recorrido E2E real `Boot → Prólogo → Restaurante → pedido → cocina → servicio → cobro → limpieza → guardado → carga` (`VDC-G1-001`).
2. Correr las 59 pruebas ambientales y revisar Belial/Friends (`VDC-QA-AMBIENT-001`).
3. Resolver o aislar `System.Windows.Forms.dll` y revisar `UAC1015` antes de release.
4. Completar configuración de release (`companyName`, identificadores, versión, iconos) — auditoría en curso.
5. Android físico, ciudad/plaza y arte patrimonial siguen fuera de este build.
6. No declarar release 1.0 hasta completar G1/G2 y la aprobación visual del propietario.
7. Corregir la visibilidad del prompt “TOCA PARA COMENZAR” en `01_MainMenu` (P2, no bloqueante): el texto está fuera de posición/ocluido y el botón no tiene un `Image` de raycast propio, aunque el clic en pantalla revela el menú.

---

**Conclusión:** el bloqueo de compilación que impedía generar el `.exe` quedó resuelto. El build Windows x64 es reproducible, arranca y pasa la suite EditMode. Los pendientes restantes son de QA de juego, arte, configuración de release y Android, no de compilación.
