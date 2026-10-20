# VDC-PHONE-TXN-001-OC / VDC-PHONE-QA-001 — cierre técnico

**Fecha:** 2026-10-19  
**Responsable de integración y revisión:** Codex  
**Resultado:** ACEPTADA — focal 8/8 PASS; EditMode global 43/43 PASS.

## Hallazgo corregido

`PhoneShopService.TryCheckoutCart` permitía una segunda confirmación reentrante mientras el primer `SpendCoins` publicaba `GameEvents.OnCoinsChanged`. Un listener podía entrar otra vez antes de vaciar el carrito y provocar doble cobro, doble entrega y dos órdenes. Se añadió un bloqueo por instancia con liberación en `finally`; una confirmación anidada ahora falla sin mutar saldo, inventario, carrito ni órdenes.

## Cobertura focal

| Caso | Contrato | Resultado |
|---|---|---|
| T1 | Carrito multiítem directo, cantidades exactas, cobro único, IDs únicos y persistencia | PASS |
| T2 | Saldo insuficiente conserva carrito, inventario y órdenes | PASS |
| T3 | Línea ya no disponible en catálogo — equivalente de disponibilidad/stock del teléfono — revierte sin cambios | PASS |
| T4 | Doble confirmación reentrante produce un cobro, una orden y una entrega | PASS |
| T5 | Fallo real de escritura del save revierte monedas, inventario, órdenes y restaura carrito | PASS |
| T6 | Paquete multiítem comparte instante UTC, vence a 120 s y no entrega antes de retiro | PASS |
| T7 | Carrito pendiente sobrevive roundtrip JSON con líneas y cantidades | PASS |
| T8 | Navegación carrito→tienda, perfil→inicio e inicio→cerrado conserva carrito | PASS |

La tienda telefónica no modela stock finito por SKU; su contrato de disponibilidad es pertenecer al catálogo y cumplir nivel. T3 protege ese rechazo sin cobro. No se inventó un contador de stock paralelo.

## Comandos reproducibles y esperas

1. Comprobar que no exista otra instancia del proyecto:

   `Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" | Where-Object { $_.CommandLine -like '*D:\escritorio\My project*' }`

2. Ejecutar focal:

   `& 'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe' -batchmode -nographics -projectPath 'D:\escritorio\My project' -runTests -testPlatform EditMode -testCategory VDC_PHONE_TXN_001_OC -testResults 'D:\escritorio\My project\Logs\PhoneTxnQA_results_final3.xml' -logFile 'D:\escritorio\My project\Logs\PhoneTxnQA_unity_final3.log'`

3. PowerShell puede devolver el control mientras Unity sigue activo. Esperar el proceso, no leer el XML inmediatamente:

   `$p = Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" | Where-Object { $_.CommandLine -like '*D:\escritorio\My project*' }; if ($p) { Wait-Process -Id $p.ProcessId -Timeout 220 }; Start-Sleep -Seconds 2`

4. Ejecutar global reemplazando el filtro por ningún `-testCategory` y usando `Logs/EditMode_after_phone.xml`.

**Tiempos observados:** lanzamiento desacoplado ≈2,2 s; focal completo ≈22,6 s; global completo ≈18,8 s. Usar timeout de 220 s para absorber reimportación/compilación. Nunca abrir dos Unity sobre el proyecto.

## Evidencia

- Focal: `Logs/PhoneTxnQA_results_final3.xml` y `Logs/PhoneTxnQA_unity_final3.log` — 8/8 PASS.
- Global: `Logs/EditMode_after_phone.xml` y `Logs/EditMode_after_phone.log` — 43/43 PASS.
- Compilación previa: `Assembly-CSharp.csproj` y `Assembly-CSharp-Editor.csproj`, 0 errores y 0 advertencias.
- El fixture usa un directorio temporal por test y compara bytes/existencia del save real y su `.bak` en cada `TearDown`.
