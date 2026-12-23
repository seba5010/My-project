# ARTE_ICONO_APP — Propuesta de 3 Candidatos de Ícono de la App (Android y PC)

**Fecha**: 2026-12-22  
**Estado**: `ENTREGADA_PARA_REVISION` (solo candidatos en `Reports/L4_12/ICONO_APP/`, sin modificar `Assets/` ni `ProjectSettings/`)  
**Lámina comparativa**: `Reports/L4_12/ICONO_APP/lamina_iconos.png` (`3420×2960` px, comparativa a `1024×1024`, `192×192`, `48×48` y vista previa `Adaptativo Android` sobre fondo claro `#F4EFE6` y fondo oscuro `#1E2026`).

---

## 1. Criterios Técnicos y Reglas Aplicadas

- **Estándar Pixel Art Cozy (AGENTS.md reglas 5, 6 y 7)**:
  - Lienzo maestro pixel art de `128×128` px escalado con filtro `Nearest-Neighbor` (`Image.NEAREST`) a `1024×1024`, `512×512`, `192×192` y `48×48` para preservar bordes nítidos sin difuminado.
  - Iluminación direccional coherente desde arriba a la izquierda, sombreado con 5–8 tonos por material, marco biselado 3D de madera con remaches de bronce y sombras de contacto elípticas.
  - Sin texto (sin menciones a Vicuña, valle ni Elqui) ni marcas ajenas.
- **Assets reales del juego reutilizados (sin modificación alguna)**:
  - `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_completo_italiano.png` (`64×64` RGBA, a escala nativa `1:1` sobre el lienzo `128×128`).
  - `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_cazuela.png` (`64×64` RGBA).
  - `Assets/_Projet/Art/Characters/Friends/alex/alex_rbchef.png` (busto con chaqueta blanca cruzada de chef y botones negros).
  - `Assets/_Projet/Art/Environment/Tiles/floor_restaurant_wood.png`, `floor_wood_walnut.png` y `floor_kitchen_checker.png`.
- **Android Adaptive Icon**:
  - Cada candidato incluye `adaptive_foreground_1024.png` (fondo transparente, elementos principales contenidos dentro de la zona segura central del **66%**) y `adaptive_background_1024.png` (fondo completo con textura e iluminación).

---

## 2. Descripción de los 3 Candidatos

### Candidato 1 — Mesa del Chef: Completo & Gorro (`candidato_1_mesa_chef`)
- **Carpeta**: `Reports/L4_12/ICONO_APP/candidato_1_mesa_chef/`
- **Composición**:
  - Fondo dividido entre azulejos damero azul-gris/crema (`floor_kitchen_checker.png`) en la zona superior y mesón de madera nogal (`floor_wood_walnut.png`) en la zona inferior, separados por una moldura biselada y enmarcados en madera con remaches de bronce.
  - En primer plano, `rec_completo_italiano.png` reposa sobre una tabla ovalada de madera biselada (6 tonos con veta y sombra de contacto), respaldado por un gorro de chef 3D con pliegues, cinta dorada y sombreado de 6+ tonos.
- **Fortaleza**: Silueta limpia y lectura inmediata incluso a `48×48` px y dentro de la máscara circular adaptativa de Android.

### Candidato 2 — El Chef en su Cocina: Alex & Completo (`candidato_2_chef_cocina`)
- **Carpeta**: `Reports/L4_12/ICONO_APP/candidato_2_chef_cocina/`
- **Composición**:
  - Fondo de azulejos de cocina (`floor_kitchen_checker.png`) y mesón de madera del restaurante (`floor_restaurant_wood.png`) en el tercio inferior.
  - Busto del personaje **Alex** con su chaqueta blanca cruzada de chef (`alex_rbchef.png`, reescalado limpiamente con `Image.BOX` para evitar ruido de píxeles sueltos) haciendo gesto positivo detrás de `rec_completo_italiano.png`.
- **Fortaleza**: Aporta carisma de personaje y comunica de inmediato que se trata de un juego de gestión de restaurante/chef.

### Candidato 3 — Escudo Gastronómico: Cazuela, Completo & Gorro (`candidato_3_escudo_platos`)
- **Carpeta**: `Reports/L4_12/ICONO_APP/candidato_3_escudo_platos/`
- **Composición**:
  - Fondo de madera del restaurante (`floor_restaurant_wood.png`) con marco biselado e iluminación cálida desde arriba a la izquierda.
  - Medallón circular central con borde de madera/bronce y relleno de azulejos (`floor_kitchen_checker.png`), coronado por un gorro de chef 3D y protagonizado por `rec_cazuela.png` (paila de greda humeante) junto a `rec_completo_italiano.png` en primer plano.
- **Fortaleza**: Mayor riqueza cromática y doble guiño a la cocina tradicional chilena (cazuela + completo italiano).

---

## 3. Inventario de Archivos Generados

Por cada candidato (`candidato_1_mesa_chef`, `candidato_2_chef_cocina`, `candidato_3_escudo_platos`) en `Reports/L4_12/ICONO_APP/`:
- `icon_1024.png` (`1024×1024`)
- `icon_512.png` (`512×512`)
- `icon_192.png` (`192×192`)
- `icon_48.png` (`48×48`)
- `adaptive_foreground_1024.png` (`1024×1024`, RGBA transparente, zona segura 66%)
- `adaptive_background_1024.png` (`1024×1024`, RGBA fondo completo)

Además:
- `Reports/L4_12/ICONO_APP/lamina_iconos.png` (`3420×2960`)

---

## 4. Verificación Visual

- Inspeccionada directamente `Reports/L4_12/ICONO_APP/lamina_iconos.png` junto con los maestros `icon_1024.png` de los 3 candidatos:
  - Contraste sólido tanto sobre fondo claro (`#F4EFE6`) como sobre fondo oscuro (`#1E2026`).
  - Lectura reconocible a `192×192`, `48×48` y en la vista previa circular de icono adaptativo Android sin recortes de los elementos principales.
  - Sin artefactos de escala, sin texto prohibido y sin modificaciones en `Assets/`.
