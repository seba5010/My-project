# Plantilla Maestra Universal de Movimientos (16 Filas × 4 Columnas)

Esta carpeta contiene la **plantilla anatómica canónica y de animación ("maniquí base gris / mono gris")** oficial de **Villa del Chef**.

---

## 1. Archivos Disponibles

1. **`plantilla_movimientos_16x4.png`**:
   - Versión con fondo transparente (Alpha = 0).
   - Lista para importar directamente en Unity o cargar en herramientas de dibujo, Pixellover, img2img, Aseprite o Photoshop.
2. **`plantilla_movimientos_16x4_raw.png`**:
   - Generación original sin modificaciones (fondo blanco plano).

---

## 2. Especificaciones de la Cuadrícula

- **Total de Filas**: 16 filas verticales (proporción 1:4).
- **Total de Columnas**: 4 columnas por fila.
- **Total de Fotogramas**: **64 frames exactos**.
- **Alineación Vertical**: 4 columnas continuas sin desviaciones ni zig-zag.

---

## 3. Mapeo de Animaciones (64 Frames Canónicos)

| Fila | Acción | Dirección | Frames | Notas |
| :---: | :--- | :--- | :---: | :--- |
| **01** | Caminar (`Walk`) | Abajo (Frente) | 4 | Ciclo de marcha completo |
| **02** | Caminar (`Walk`) | Arriba (Espalda) | 4 | Ciclo de marcha de espaldas |
| **03** | Caminar (`Walk`) | Izquierda | 4 | Perfil izquierdo |
| **04** | Caminar (`Walk`) | Derecha | 4 | Perfil derecho (o espejo de Fila 03) |
| **05** | Reposo (`Idle`) | Abajo (Frente) | 4 | Respiración y postura neutra |
| **06** | Reposo (`Idle`) | Arriba (Espalda) | 4 | Postura de espaldas |
| **07** | Reposo (`Idle`) | Izquierda | 4 | Perfil izquierdo |
| **08** | Reposo (`Idle`) | Derecha | 4 | Perfil derecho (o espejo de Fila 07) |
| **09** | Cocinar / Interacción (`Cook`) | Abajo (Frente) | 4 | Movimiento de brazos / preparación |
| **10** | Cocinar / Interacción (`Cook`) | Arriba (Espalda) | 4 | Interacción de espaldas |
| **11** | Cocinar / Interacción (`Cook`) | Izquierda | 4 | Brazos extendidos perfil izquierdo |
| **12** | Cocinar / Interacción (`Cook`) | Derecha | 4 | Brazos extendidos perfil derecho |
| **13** | Cargar / Servir (`CarryServe`) | Abajo (Frente) | 4 | Marcha con bandeja / plato en manos |
| **14** | Sentarse (`Sit`) | Abajo (Frente) | 4 | Postura sentada para sillas y taburetes |
| **15** | Pensar / Esperar (`Think`) | Abajo (Frente) | 4 | Mano al mentón / duda / espera |
| **16** | Recoger (`Pickup`) | Abajo (Frente) | 4 | De pie $\rightarrow$ agachado al suelo $\rightarrow$ incorporarse |

---

## 4. Uso como Molde Anatómico

Este maniquí gris define:
1. **La altura canónica de cabeza y ojos** para evitar que los personajes reboten o cambien de tamaño entre animaciones.
2. **La posición exacta de los pies con la línea de suelo**, evitando el efecto de flotación o recorte de piernas en sillas y cocinas.
3. **La referencia base para vestir nuevos personajes**: cualquier nuevo personaje (clientes, ayudantes o trajes de chef) puede ser pintado directamente sobre estas 16 filas conservando 100% de compatibilidad con el pipeline de Unity y `AmbientSpriteAnimator`.
