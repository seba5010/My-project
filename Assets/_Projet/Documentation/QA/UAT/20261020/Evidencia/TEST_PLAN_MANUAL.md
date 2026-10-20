# Plan de Prueba Manual — Villa del Chef (Build 2026-10-20)

**Build:** `Builds/Windows/VillaDelChef/VillaDelChef.exe`  
**SHA-256:** `6833A3B986DA4ACF7EF8B009BAE7136A01BE3734071D9DDC57B3DD115830536A`  
**Fecha:** 2026-10-20  
**Escena principal:** `02_Restaurant_Plaza` (ciudad completa)  

---

## 🎯 Objetivo
Validar visual e interactivamente los sistemas implementados que no pueden probarse en batchmode:
- Transitabilidad y navegación
- Calidad visual (arte, UI, partículas, iluminación)
- Audio ambiental
- Flujo completo de juego (G1)

---

## 🖥️ Preparación

1. **Abrir build:** Ejecutar `Builds/Windows/VillaDelChef/VillaDelChef.exe`
2. **Resolución:** 1920x1080 (16:9) — probar también 1080x1920 (20:9) si posible
3. **Save limpio:** Borrar `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Villa del Chef\` antes de empezar
4. **Captura:** Usar Win+G (Game Bar) o OBS para grabar video + capturas

---

## 📋 Checklist de Pruebas

### 1. ARRANQUE Y MENÚ (5 min)

| Paso | Acción | Esperado | PASS/FAIL | Nota |
|------|--------|----------|-----------|------|
| 1.1 | Ejecutar .exe | Splash → Boot → MainMenu | | |
| 1.2 | Ver MainMenu | Título visible, botón "TOCA PARA COMENZAR" (aunque invisible, clic funciona) | | |
| 1.3 | Clic en "TOCA PARA COMENZAR" | Carga 02_Restaurant_Plaza | | |
| 1.4 | Verificar música | BGM suave ambiental suena | | |
| 1.5 | Verificar reloj día/noche | TopBar muestra hora (ej. 09:00) | | |

### 2. CIUDAD VICUÑA — VISTA GENERAL (10 min)

| Paso | Acción | Esperado | PASS/FAIL | Captura |
|------|--------|----------|-----------|---------|
| 2.1 | Cámara: alejar (rueda mouse) | Ve toda la plaza + 4 calles | | 📸 |
| 2.2 | Cámara: acercar (rueda mouse) | Detalle adoquines, veredas, faroles | | 📸 |
| 2.3 | Pan (arrastre click izq) | Movimiento suave, límites correctos | | |
| 2.4 | Identificar 4 calles | San Martín (O), Gabriela Mistral (N), Chacabuco (S), Arturo Prat (E) | | 📸 |
| 2.5 | Identificar hitos | Torre Bauer (NO), Iglesia (N), Pueblito (N), Municipalidad (O), Casa Cultura (S), Hotel Terral (NO), 7 locales (O), 6 casonas (E/N) | | 📸 |
| 2.6 | Ver pavimento plaza | Bordes vereda terracota, centro adoquín, ejes NS/EO, memorial centro | | 📸 |
| 2.7 | Ver vegetación | 6 pimientos plaza, 4 palmeras esquinas, 18 jardineras buganvilias | | 📸 |
| 2.8 | Ver mobiliario | 18 faroles, 10 bancas, 12 letreros, 20+ bolardos, 12 basureros | | 📸 |

### 3. PARTÍCULAS Y AUDIO AMBIENTAL (5 min)

| Paso | Acción | Esperado | PASS/FAIL | Nota |
|------|--------|----------|-----------|------|
| 3.1 | Hora 09:00 (día) | Polvo diurno visible (motes sutiles) | | |
| 3.2 | Avanzar reloj a 06:00 (consola: `WorldClockManager.Instance.currentMinutesOfDay = 360`) | Evento **DawnChorus** (pájaros) suena | | |
| 3.3 | Avanzar a 08:00 | Evento **DayStart** (campanas suaves) | | |
| 3.4 | Avanzar a 12:00 | Evento **NoonBells** (campanas) | | |
| 3.5 | Avanzar a 18:00 | Evento **SunsetCall** (atardecer) | | |
| 3.6 | Avanzar a 20:00 | Evento **NightFall** (grillos/búho) + faroles se encienden | | 📸 |
| 3.7 | Avanzar a 22:00 | Evento **NightDeep** + luciérnagas visibles | | 📸 |
| 3.8 | Avanzar a 02:00 (madrugada) | Solo luciérnagas, faroles encendidos, overlay noche | | |

> **Tip consola:** `WorldClockManager.Instance.currentMinutesOfDay = <minutos>` (ej. 360=6:00, 480=8:00, 720=12:00, 1080=18:00, 1200=20:00, 1320=22:00, 120=2:00)

### 4. PEATONES v2 — COMPORTAMIENTOS (10 min)

| Paso | Acción | Esperado | PASS/FAIL | Captura |
|------|--------|----------|-----------|---------|
| 4.1 | Observar plaza 30s | Peatones caminan en loop circular (PlazaCircular) | | 📸 |
| 4.2 | Observar 1 min | Algunos se sientan en bancas (SitOnBench) | | 📸 |
| 4.3 | Observar 1 min | Algunos van plaza→restaurante (ToRestaurant) | | 📸 |
| 4.5 | Observar calles | Peatones caminan ida/vuelta (StreetWalker) | | 📸 |
| 4.6 | Bloquear paso (colocar mueble en ruta) | Peatón evita lateralmente o se detiene | | |
| 4.6 | Ver colisiones | No atraviesan faroles, bancas, pircas, bolardos | | |

### 5. RESTAURANTE — FLUJO G1 (15 min)

| Paso | Acción | Esperado | PASS/FAIL | Captura |
|------|--------|----------|-----------|---------|
| 5.1 | Entrar al restaurante | Puertas se abren, transición suave | | |
| 5.2 | Abrir teléfono (ícono o tecla) | UI teléfono abre, HUD pausa | | 📸 |
| 5.3 | Comprar ingredientes (verduras/carne) | Compra atómica, monedas descuentan, inventario recibe | | |
| 5.4 | Cocinar receta simple (ej. Pastel de Choclo) | Estación funciona, timer corre, plato listo | | 📸 |
| 5.6 | Servir a cliente (si spawnea) | Cliente pide, come, paga, propina | | 📸 |
| 5.7 | Abrir menú pausa (ESC) | Panel pausa: Reanudar, Guardar+Menú, Fullscreen/Ventana, Guardar+Salir | | 📸 |
| 5.8 | Toggle Fullscreen (Alt+Enter o botón) | Cambia modo ventana/pantalla completa | | |
| 5.9 | Guardar y salir al menú | Save escribe, vuelve a MainMenu | | |
| 5.10 | Continuar partida | Carga save, estado preservado (dinero, inventario, hora) | | |

### 6. EDICIÓN Y CONSTRUCCIÓN (5 min)

| Paso | Acción | Esperado | PASS/FAIL |
|------|--------|----------|-----------|
| 6.1 | Entrar modo construcción (B o botón) | Ghost preview aparece | |
| 6.2 | Rotar (R) | 4 orientaciones (0/90/180/270) | |
| 6.3 | Colocar mesa + sillas | Se colocan, celdas ocupadas, sillas auto-orientan | |
| 6.4 | Mover objeto | Ghost sigue mouse, válido=verde, inválido=rojo | |
| 6.5 | Vender objeto | Monedas reembolsan, celdas liberadas | |

### 7. CICLO DÍA/NOCHE COMPLETO (5 min)

| Paso | Acción | Esperado | PASS/FAIL |
|------|--------|----------|-----------|
| 7.1 | Avanzar reloj 24h (x24 speed si hay, o consola cada hora) | Transiciones suaves: día→atardecer→noche→amanecer→día | |
| 7.2 | Verificar faroles | Se encienden 20:00, apagan 06:00 | |
| 7.3 | Verificar partículas | Polvo día, luciérnagas noche, polen primavera, hojas otoño, nieve invierno, calor verano | |
| 7.4 | Verificar skybox | Colores: día azul, atardecer dorado, noche azul oscuro, amanecer violeta | |

### 8. UI Y ACCESIBILIDAD (5 min)

| Paso | Acción | Esperado | PASS/FAIL |
|------|--------|----------|-----------|
| 8.1 | Resolución 16:9 (1920x1080) | Sin solapamientos, textos legibles | |
| 8.2 | Resolución 20:9 (1080x1920 portrait) | Safe area respetada, sin cortes | |
| 8.3 | Contraste textos | Blancos/ámbar sobre fondos oscuros legibles | |
| 8.4 | Escalado UI | Botones tocables (>48px), textos escalan | |

### 9. REGRESIONES Y EDGE CASES (5 min)

| Paso | Acción | Esperado | PASS/FAIL |
|------|--------|----------|-----------|
| 9.1 | Guardar → Salir → Continuar | Estado idéntico (dinero, inventario, hora, muebles) | |
| 9.2 | Doble clic rápido compra teléfono | Solo 1 cobro, 1 entrega | |
| 9.3 | Comida descompuesta en mercado | No comprable, precio "No disponible" | |
| 9.4 | Frenesí con restaurante cerrado | Icono no visible, no spawnea | |
| 9.5 | Cliente paciencia receta larga | Tiempo ≥ cocción + 18s | |
| 9.6 | Oleada apertura (primeros 5 min) | Máx 2 comensales, sin grupos, gradual | |

---

## 📝 Registro de Resultados

| Categoría | Total | PASS | FAIL | BLOQUEADO |
|-----------|-------|------|------|-----------|
| Arranque y Menú | 5 | | | |
| Ciudad - Vista General | 8 | | | |
| Partículas + Audio | 8 | | | |
| Peatones v2 | 6 | | | |
| Flujo G1 Restaurante | 10 | | | |
| Construcción | 5 | | | |
| Ciclo Día/Noche | 4 | | | |
| UI/Accesibilidad | 4 | | | |
| Regresiones | 6 | | | |
| **TOTAL** | **58** | | | |

---

## 📸 Capturas Requeridas (mínimo)

| Código | Qué capturar |
|--------|--------------|
| `01_mainmenu.png` | MainMenu cargado |
| `02_plaza_aerea.png` | Vista aérea plaza completa |
| `03_plaza_pavimento.png` | Detalle pavimento adoquín/vereda/ejes |
| `04_calle_sanmartin.png` | Calle San Martín con faroles/bolardos |
| `05_hitos_torre_bauer.png` | Torre Bauer + entorno |
| `06_vegetacion_pimientos.png` | Pimientos llorones plaza |
| `07_noche_faroles.png` | Plaza noche con faroles encendidos |
| `08_luciernagas.png` | Luciérnagas nocturnas |
| `09_peatones_banco.png` | Peatones sentados en bancas |
| `10_restaurante_interior.png` | Interior restaurante con mesas |
| `11_cocina_estacion.png` | Estación cocinando |
| `12_pausa_menu.png` | Menú pausa abierto |
| `13_construccion_ghost.png` | Modo construcción ghost preview |
| `14_atardecer.png` | Transición atardecer skybox |
| `15_noche_completa.png` | Vista nocturna completa |

---

## 🐛 Reporte de Bugs (formato)

| ID | Título | Pasos | Esperado | Actual | Severidad | Captura |
|----|--------|-------|----------|--------|-----------|---------|
| BUG-001 | | | | | C0/C1/C2/C3 | |

---

## ✅ Criterio de Aprobación

| Criterio | Mínimo |
|----------|--------|
| **0 C0/C1** | Ningún crash, excepción no controlada, pérdida de save |
| **≥ 90% PASS** | ≥ 52/58 checks PASS |
| **0 FAIL críticos** | Ningún FAIL en Arranque, Flujo G1, Guardado |
| **Capturas** | 15 capturas mínimas entregadas |

---

## 📤 Entrega

Comprimir y entregar:
```
VillaDelChef_ManualTest_20261020.zip
├── TEST_RESULTS.md (este checklist completado)
├── BUGS.md (bugs encontrados)
├── CAPTURAS/ (15+ PNG)
└── VIDEO/ (opcional, walkthrough 5-10 min)
```

---

**Firma evaluador:** _______________   **Fecha:** _______________   **Build:** `6833A3B986DA4ACF7EF8B009BAE7136A01BE3734071D9DDC57B3DD115830536A`