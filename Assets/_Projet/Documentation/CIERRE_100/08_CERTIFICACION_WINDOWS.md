# CERTIFICACIÓN WINDOWS BUILD — VILLA DEL CHEF CIERRE 100%

**Fecha:** 23/10/2026
**HEAD:** `502912d6` + working tree
**Unity:** 6000.6.2f1
**Plataforma:** Windows 64-bit (Standalone)

---

## 1. BUILD ANTERIOR (20/10/2026)

### Ubicación
```
D:\escritorio\My project\Builds\Windows\VillaDelChef\
```

### Estructura
```
VillaDelChef.exe                          (667 KB)
VillaDelChef_Data/
├── app.info                              (29 B)
├── boot.config                           (326 B)
├── globalgamemanagers                    (506 KB)
├── globalgamemanagers.assets             (1.9 MB)
├── globalgamemanagers.assets.resS        (5.7 MB)
├── level0                                (1.6 KB)
├── level1                                (34 KB)
├── level2                                (147 KB)
├── level3                                (32 KB)
├── level4                                (94 KB)
├── resources.assets                      (163 MB)
├── resources.assets.resS                 (460 MB)
├── sharedassets0.assets                  (576 KB)
├── sharedassets0.assets.resS             (524 KB)
├── sharedassets1.assets                  (6 KB)
├── sharedassets1.resource                (66 KB)
├── sharedassets2.assets                  (56 KB)
├── sharedassets2.assets.resS             (9.4 MB)
├── sharedassets3.assets                  (1.4 KB)
├── sharedassets4.assets                  (717 B)
├── RuntimeInitializeOnLoads.json         (19 KB)
├── ScriptingAssemblies.json              (6.6 KB)
├── Managed/                              (140+ DLLs)
├── Plugins/x86_64/                       (lib_burst_generated.dll)
├── Resources/                            (unity default resources)
└── StreamingAssets/                      (UnityServicesProjectConfiguration.json)
```

### Métricas
| Métrica | Valor | Target | Estado |
|---------|-------|--------|--------|
| Ejecutable | 667 KB | < 10 MB | ✅ |
| resources.assets | 163 MB | — | ✅ |
| resources.assets.resS | 460 MB | — | ⚠️ Grande |
| Total build | ~680 MB | < 500 MB | ⚠️ EXCEDE |
| DLLs managed | 140+ | — | ✅ |
| Exit code build | 0 | 0 | ✅ |

---

## 2. NUEVA BUILD REQUERIDA

### Comando
```powershell
# Cerrar Unity GUI primero
Get-Process Unity | Stop-Process -Force

# Build limpio
& 'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe' -batchmode -quit -projectPath "D:\escritorio\My project" -buildWindows64Player "D:\escritorio\My project\Builds\VillaDelChef_Fresh.exe" -logFile "D:\escritorio\My project\Logs\build_windows_fresh.log"
```

### Optimizaciones pendientes para reducir tamaño
- [ ] Addressable/AssetBundle para assets pesados (resources.assets.resS 460MB)
- [ ] Sprite Atlas v2 para UI y personajes
- [ ] Compresión texturas (crunch) donde no rompa pixel art PPU16
- [ ] Strip engine modules innecesarios (Vehicles, Wind, XR, etc.)
- [ ] IL2CPP en lugar de Mono (más lento build, menor runtime)

---

## 3. GOLDEN PATH E2E — PLAN DE PRUEBA

### Secuencia completa (debe funcionar sin errores)
```
1. NUEVA PARTIDA
   □ Ejecutar VillaDelChef.exe
   □ 00_Boot → inicializa managers
   □ 01_MainMenu → "Nueva Partida"
   □ Selección personaje (elenco Friends)
   □ Prólogo → diálogos, tutorial básico
   □ Transición a 02_Restaurant

2. PRIMERA JORNADA
   □ RestaurantBootstrap restaura/crea managers
   □ Ciudad Vicuña generada (plaza, faroles, hitos)
   □ Cocina 5 zonas + comedor 5 mesas
   □ Teléfono funcional (Home, Shop, Missions, RecipeBook, Chat)
   □ HUD: 3 botones (CONSTRUIR, INVENTARIO, MISIONES) + phoneTab
   □ WorldClockManager corriendo (0.625s/min)

3. COMPRA INGREDIENTES
   □ Phone → Shop → Categoría "Verduras"
   □ Comprar: tomate, cebolla, choclo (Directo +25%)
   □ Verificar inventario actualizado
   □ Sonido monedas (AudioManager.PlayCoin)

4. PREPARACIÓN POR ETAPAS
   □ Interactuar estación (ej. Mesa amasado)
   □ CookStationUI abre, receta disponible
   □ Verificar ingredientes en panel
   □ Iniciar cocción → Reserva preparación → Avance pasos → Commit
   □ Verificar FX halo DETRÁS, comida DELANTE
   □ Plato listo → DishInstance en DeliveryCounter

5. SERVICIO CLIENTES
   □ Cliente spawnea → camina entrada → busca mesa
   □ Se sienta (silla auto-facing)
   □ Pide → Comanda en cocina
   □ Chef/Worker entrega plato
   □ Customer.ReceiveDish() → Estado EATING
   □ Consumo → Pago + Propina → Salida
   □ Mesa limpia → Disponible

6. TRABAJADOR AYUDANTE
   □ Phone → Missions → Contratar Alex (ChefWhite)
   □ Alex aparece en cocina
   □ Entrega platos automáticamente
   □ Sprite texturado, outfit correcto

7. PAGO Y CIERRE JORNADA
   □ Resumen jornada (oro, XP, reputación, clientes)
   □ WorldClockManager → Medianoche
   □ Auto-save (OnApplicationPause/Quit)

8. GUARDADO A MEDIANOCHE
   □ villadelchef_save.json actualizado
   □ campaignState persistido
   □ Capítulos CH01/CH02 estado guardado
   □ Inventario, muebles, workers, misiones

9. CIERRE EJECUTABLE
   □ Alt+F4 o botón cerrar
   □ Proceso termina limpio (exit code 0)

10. REAPERTURA Y CONTINUACIÓN
    □ Ejecutar .exe nuevamente
    □ Cargar partida → estado restaurado
    □ Oro, XP, inventario, muebles = pre-cierre
    □ Campaña CH01 Completado, CH02 Desbloqueado
    □ Misiones reclamadas = no duplicables

11. ESTRÉS 100 SERVICIOS
    □ Time.timeScale = 3-5x
    □ 100 ciclos cliente completos
    □ Sin memory leaks, sin exceptions
    □ FPS > 30 (Editor) / 60 (Build)

12. RECORRIDO VICUÑA
    □ Cámara pan/zoom touch+mouse
    □ Plaza, hitos, faroles, vegetación
    □ Comerciantes en puestos/tiendas
    □ Transiciones día/noche fluidas

13. EVENTOS Y TEMPORADAS
    □ Verificar SeasonManager.CurrentSeason
    □ Eventos activos en calendario
    □ Tiendas responden horario

14. FINAL CAMPAÑA (simulado)
    □ Completar CH01-CH12 via debug/cheat
    □ CampaignState = Completed
    □ Modo Sandbox desbloqueado

15. BUILD WINDOWS ESTABLE
    □ .exe ejecuta sin crashes
    □ Sin errores consola en Player.log
    □ Múltiples sesiones consecutivas OK
```

---

## 4. CHECKLIST DE CERTIFICACIÓN WINDOWS

| Item | Estado | Evidencia |
|------|--------|-----------|
| Compilación exitosa | ✅ (20/10) | `build_windows.log` exit 0 |
| Build fresco post-fixes | ⏳ Pendiente | Requiere nueva build |
| Ejecutable arranca | ✅ | Probado 20/10 |
| Nueva partida completa | ⏳ | Golden Path paso 1-3 |
| Guardado/Carga roundtrip | ✅ Código | 100 iteraciones verificado |
| Golden Path 1-15 | ⏳ | Requiere build fresco + Protocol26 26/26 |
| Sin crashes | ✅ (20/10) | Player.log limpio |
| Sin memory leaks | ⏳ | 100 ciclos estrés pendiente |
| FPS aceptable | ⏳ | Build nativo pendiente |
| Tamaño < 500MB | ⚠️ 680MB | Optimización pendiente |
| Player.log sin errors | ✅ (20/10) | Verificado |
| Múltiples sesiones | ⏳ | 3+ reaperturas pendientes |

---

## 5. LOGS DE REFERENCIA

| Log | Descripción |
|-----|-------------|
| `Logs/build_windows.log` | Build 20/10 (exit 0) |
| `Logs/build_windows_fresh.log` | **Pendiente** — nueva build |
| `Builds/Windows/VillaDelChef/Player.log` | Runtime log última ejecución |
| `Logs/protocol26_gui_final.log` | **Pendiente** — Protocol26 26/26 |

---

## 6. CRITERIOS DE ACEPTACIÓN WINDOWS

| Criterio | Requisito | Estado |
|----------|-----------|--------|
| **Estabilidad** | 0 crashes en 30 min gameplay | ⏳ |
| **Persistencia** | Save/Load 3 ciclos completos | ✅ Código / ⏳ Build |
| **Performance** | 60 FPS en build nativo (PC media) | ⏳ |
| **Tamaño** | < 500 MB distribuible | ⚠️ 680MB → optimizar |
| **Compatibilidad** | Windows 10/11 x64 | ✅ |
| **Sin dependencias externas** | Self-contained (Mono/IL2CPP) | ✅ |

---

## 7. PRÓXIMOS PASOS INMEDIATOS

1. `Get-Process Unity | Stop-Process -Force`
2. Ejecutar build fresco → `Logs/build_windows_fresh.log`
3. Verificar tamaño < 500MB (si no, aplicar optimizaciones §2)
4. Ejecutar Golden Path E2E completo (pasos 1-15)
5. Documentar resultados en este archivo
6. Si todo PASS → Solicitar autorización visual → Commit/push

---

*Este documento se actualiza tras cada build y prueba E2E.*