# MATRIZ DE RIESGOS DE RELEASE — VILLA DEL CHEF 1.0

Este documento clasifica los riesgos técnicos, funcionales y de publicación para el lanzamiento de la versión 1.0, estableciendo su probabilidad, impacto, indicadores de detección y planes de mitigación.

---

## 1. Clasificación de Severidad

- **C0 (Bloqueante Crítico)**: Provoca crash, pérdida de partida, bloqueo de compilación o violación de políticas de Play Store.
- **C1 (Grave)**: Degrada severamente la experiencia jugable (ej. imposibilidad de completar un pedido, pantalla congelada, interfaces ilegibles).
- **C2 (Moderado)**: Defecto estético o balance que no impide el avance pero reduce el pulido general.

---

## 2. Matriz de Riesgos Identificados

| ID | Riesgo Identificado | Severidad | Probabilidad | Detección | Plan de Mitigación / Contingencia |
|---|---|---|---|---|---|
| **RSK-01** | Pérdida de relaciones de comerciantes y progreso de capítulos tras guardar | **C0** | Alta (Confirmada sin fix) | `SaveData.cs` roundtrip test | Implementar `ISerializationCallbackReceiver` con listas auxiliares serializables en `SaveData.cs`. |
| **RSK-02** | Configuración de PlayerSettings no apta para Google Play (DefaultCompany / v0.1.0) | **C0** | Alta | Inspección de `ProjectSettings.asset` | Establecer Company Name, Bundle Identifier `com.seba5010.villadelchef` y Version 1.0.0. |
| **RSK-03** | Fuga de memoria en transiciones de escena repetidas en dispositivos móviles | **C1** | Media | Profiler en Android | Descargar assets no utilizados con `Resources.UnloadUnusedAssets()` al transicionar de Boot/Menu a Restaurant. |
| **RSK-04** | Bloqueo o desbordamiento de pedidos de clientes en horas punta | **C1** | Baja | Prueba de 100 ciclos de servicio continuo | Máquina de estados en `CustomerController` con timeout de paciencia seguro y liberación garantizada de sillas. |
| **RSK-05** | Conflicto de Sorting Layer entre comensales, platos y muebles de cocina | **C2** | Baja | Inspección visual en URP 2D | Asignación estricta de `sortingOrder`: Mueble base (Z), Comida en cocción (Z+1), Resplandor cálido (Z-1). |
| **RSK-06** | Falta de conectividad a Internet afectando apps del smartphone | **C2** | Baja | Modo avión en pruebas Android | Toda la lógica del smartphone (`PhoneShopService`, etc.) corre 100% en local como simulación offline. |

---

## 3. Criterio de Pase / No-Pase (Go / No-Go)

- Para autorizar la build release 1.0:
  - **Riesgos C0 abiertos permitidos**: **0**
  - **Riesgos C1 abiertos permitidos**: **0**
  - **Cobertura de pruebas automatizadas**: 100% PASS en suite EditMode y pruebas de persistencia.
