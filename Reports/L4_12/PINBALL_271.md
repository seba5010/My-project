# PINBALL_271 — SÚPER PICHANGA

## Archivos tocados
- `Assets/_Projet/Scripts/Casino/PichangaLogica.cs` (NUEVO): lógica pura de los 8 equipos, anillo de 20 casillas, apuestas ($250/crédito, máx. 4 por equipo, mín. $500), sorteo parejo `40 + k` con `System.Random` (semilla criptográfica), premios (`8x` equipo, `2x` LA COPA, `TIRA DE NUEVO`, `ACUMULADO`, `AL PALO`), y `RetornoTeorico(apuestaTotal, pozo)` exacto.
- `Assets/_Projet/Scripts/Casino/PichangaFisica.cs` (NUEVO): física 2D pura a `1/240 s` en píxeles (Y hacia abajo) leyendo `Resources/UI/Casino/pinball_mesa.json` con parser propio para `muros.puntos`, gravedad, rebotes, compuerta unidireccional, hoyos (captura `< 4.5 px` a velocidad moderada), paletas activas, empuje con `FALTA` a la 4.ª vez, seguro anti-traba (25 s / 1,5 s quieta) y puntaje de adorno.
- `Assets/_Projet/Scripts/Casino/CasinoLimites.cs` (EDITADO): campos `pozoPichanga` (default `2000`), `pozoCentavos` y `mejorPuntajePichanga` en `CasinoEstadoArchivo`, compatibles con `casino.json` antiguos, y métodos `AportarPozoPichanga`, `CobrarPozoPichanga` y `RegistrarPuntajePichanga`.
- `Assets/_Projet/Scripts/UI/Casino/SuperPichangaUI.cs` (NUEVO): pantalla `640x360` escalada `x3` a `1920x1080`, sprites opcionales en `Resources/UI/Casino/` (desactivados si faltan), multi-toque en paletas y lanzamiento, teclado y mando, animación del anillo (~2,4 s), lluvia de billetes, `PREMIOS` y `PROBAR GRATIS`.
- `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs` (EDITADO): agregado `Casino.SuperPichangaUI.Abierta` en `IsModalBlockingWorld`.
- `Assets/_Projet/Scripts/URBAN/Interiores/InteriorLocalInteraccion.cs` (EDITADO): acción `"pichanga"` en `EjecutarAccion`.
- `Assets/_Projet/Scripts/Core/QaTransporte.cs` (EDITADO): paso de Súper Pichanga dentro de `PasoCasino` con `casino_5_pichanga` y `casino_6_anillo`.
- `Assets/_Projet/Scripts/Core/Editor/PichangaEditModeTests.cs` (NUEVO): suite `[Category("VDC_CASINO")]` con pruebas de anillo, retorno teórico, 200.000 jugadas, pozo, JSON antiguo, cierre a mitad, límites, física (300 lanzamientos, carga mínima, compuerta) y acción.
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (EDITADO - solo append).

## Dudas y pendientes
- **Arte y JSON en `Resources/UI/Casino/`**: aún no están copiados los `.png` ni `pinball_mesa.json` en `Resources/UI/Casino/`; `SuperPichangaUI` desactiva las `Image` sin sprite y usa una mesa de respaldo básica si falta el JSON, y `PichangaEditModeTests` lee `Reports/Dispatch/arte/casino2/salida/pinball_mesa.json` como respaldo.
- **Compilación y pruebas**: no se ejecutó Unity ni consola (prohibido en esta sesión), por lo que la compilación y el pase de `PichangaEditModeTests` quedan pendientes de verificación en Unity.
