# REV_PERSONAJES.md - Revisión de Consistencia de Personajes

**Fecha**: 2026-12-18  
**Propósito**: Revisar coherencia de personajes del restaurante - movimiento quieto, alineación de pies, uniformes, clips faltantes  
**Referencia**: AGENTS.md Regla 4 (spritesheets), Reports/L4_12/FRAMES/, CSV medición de 7.872 celdas

---

## Resumen Ejecutivo

De 36 personajes auditados:
- **215 celdas en rojo** (defectos visuales por uniforme)
- **7 personajes con pies desalineados** (floating feet above Y=119)
- **3 personajes con problemas de identidad de outfit** (mixed/rnormal chef configs)
- **1 personaje con clips de animator separados** (tori)
- **4 personajes con marchas invertidas** (lucas, camilo, rafa, erin)
- **2 personajes con cabello/corte visible** (elena, sofia - alta gravedad)

---

## Tabla de Consistencia por Personaje

| Personaje | IDLE % | Pies | Uniforme | Problemas Principales | Prioridad |
|-----------|--------|------|----------|----------------------|-----------|
|
| **alex** | ~15% (fila 0 idle) | ✅ Base en Y=121 (suelo) | rnormal/rnchef/rbchef (3 variants) | - Perfil derecho en secuencia izquierda (extended: filas 25-26, rbchef: 20-27) <br> - Mira izquierda en reposo derecho (rbchef: filas 24-27) | Media-Alta |
| **amaro** | ~15% | ⚠️ Base Y=119-120 (1px sobre guía) | rnormal/rnchef/rbchef (3 variants) | - Giro izquierdo al sentarse hacia derecha (extended: fila 13) <br> - Area alfa100 inconsistente en extended | Media |
| **amelia** | ~6% (1 fila idle de 64) | ❌ Base Y=117 (4px sobre guía - *suelas suspendidas*) | rnormal only (1 variant) | - Sombrero cortado horizontalmente (rnormal: filas 27-31) <b>Baja calidad: placeholder detected</b> <br> - 5 alertas de corte de sombrero/media-gravedad | **Alta** |
| **andrea** | ~15% | ✅ Base Y=121 (suelo) | rnormal/rnchef/rbchef (3 variants) | - Ninguno significativo en medición automática | Baja |
| **andres_arica** | ~15% | ⚠️ Base Y=119-120 (1px sobre guía) | rnormal + rbnormal (no estándar) | - Perfil derecho en secuencia izquierda (extended: fila 26) <br> - `rbnormal` no es `rbchef` (convención violada) | Media |
| **bastian** | ~15% | ✅ Base Y=121 | rnormal/rnchef/rbchef (3 variants) | - Ninguno significativo | Baja |
| **belial** | ~15% | ✅ Base Y=121 | rnormal/rnchef/rbchef (3 variants) | - Movimiento singular "movimiento_rnormal" vs "movimientos_rnormal" (inconsistencia naming) | Baja |
| **benja_bacaba** | ~15% | ✅ Base Y=121 | rnormal/rnchef/rbchef (3 variants) | - Ninguno significativo | Baja |
| **bruno** | ~4% (1 fila idle) | ⚠️ Escala variable en walk (coronilla sube 11/3px, baja 10px) | rnormal only (1 variant) | - Cambio de escala al caminar (coronilla fluctuante) <b>Observación visual</b> | Media |
| **camilo** | ~15% | ⚠️ Variación Y inconsistente | extended only (1 variant) | - Sentidos de salto lateral invertidos (extended: filas 24-31) <b>Alta gravedad - lógica de animación invertida</b> | **Alta** |
| **carlos** | ~15% | ✅ Base Y=121 | rnormal/rnchef/rbchef (3 variants) | - Ninguno significativo | Baja |
| **conny** | ~15% | ✅ Base Y=121 | extended only (1 variant) | - Perfil derecho en secuencia izquierda (extended: fila 26) | Baja |
| **dafne** | ~15% | ✅ Base Y=121 | rnormal/rnchef/rbchef (3 variants) | - Ninguno significativo | Baja |
| **dana** | ~15% | ✅ Base Y=121 | rnormal/rnchef/rbchef (3 variants) | - Ninguno significativo | Baja |
| **diego_serena** | ~15% | ⚠️ Variación Y en extended | extended only (1 variant) | - Trazo horizontal separado sobre cabeza (rnormal: fila 53, Baja) <br> - Perfil derecho en secuencia izquierda (extended: filas 26-27, 59, **Alta**) <br> - Salto empieza de perfil izquierdo y pasa a frontal (extended: filas 28-29, **Alta**) | Media |
| **diego_vallenar** | ~15% | ⚠️ Variación Y en extended | extended only (1 variant) | - Perfil derecho en secuencia izquierda (extended: filas 24-27, 28-31, **Alta**) <br> - Perfil izquierdo en salto derecho (extended: filas 28-31, **Alta**) | Media |
| **duvan** | ~15% | ❌ rbchef/rnchef perfil issues | rbchef + rnchef (2 chef variants) | - Perfil derecho en secuencia izquierda (rbchef: filas 20-27, rnchef: 24-27, **Alta**) <br> - Mira izquierda en reposo derecho (rbchef: filas 24-27, **Alta**) <br> - **Controlador chef mixto**: rbchef + rnchef en mismo personaje | Media-Alta |
| **elena** | ~4% (1 fila idle) | ❌ Base Y=115-116 (6-7px sobre guía - *corte de cabello visible*) | rnormal only (1 variant) | - **Corte horizontal de pelo/gorro en perfil** (rnormal: filas 20-31, **Alta** en todas) <br> - Recorte superior cabello y manos en celebración (fila 60-63, **Alta**) <b>Persona con corte de cabello visible - requiere rediseño</b> | **Crítica** |
| **erin** | ~15% | ⚠️ Variación Y en extended | extended only (1 variant) | - Sentidos de salto lateral invertidos (extended: filas 24-31, **Alta**) <b>Lógica de animación invertida</b> | **Alta** |
| **jorge** | ~15% | ✅ Base Y=121 | extended only (1 variant) | - Perfil derecho en secuencia izquierda (extended: filas 25-26, **Alta**) <br> - Giro izquierda en salto derecho (extended: filas 29-30, **Alta**) | Media |
| **juan** | ~15% | ✅ Base Y=121 | rnormal/rnchef/rbchef (3 variants) | - Juan tiene `movimientos.png` sin clave explícita (ambiguo según CHARACTERS.md §3) <br> - Revisar si usa rnormal animations correctamente | Baja |
| **lucas** | ~4% (1 fila idle) | ❌ Base Y=120 (1px sobre guía - *apoyo sólido 6px por encima*) | rnormal only (1 variant) | - **Marchas izquierda y derecha intercambiadas** (rnormal: filas 20-31, **Alta**) <b>Dirección de caminata invertida</b> <br> - Apoyo sólido 6px por encima del piso (filas 36-39, **Media**) | **Alta** |
| **marina** | ~2% (1 fila idle) | ❌ Base Y=113-118 (suelas/bajo del piso) | rnormal only (1 variant) | - **Corte horizontal de pelo/gorro** (rnormal: filas 20-31, **Alta** en todas) <br> - **Suelas o base de caja por encima del piso** (filas 11-13, 51-55, **Media** - feet floating) <br> - Fragmento de otra cabeza debajo de los zapatos (fila 16, **Alta**) <b>Múltiples problemas críticos</b> | **Crítica** |
| **mario** | ~15% | ⚠️ Base Y=120 (1px diferencia) | rnormal/rbchef/rnchef (3 variants) | - Apoyo sólido a Y=120, diferencia 1px con vecino (sin corte visible, **Observación**) <br> - Ningún corte visible, pequeña discrepancia estética | Baja |
| **maty_hermano** | ~15% | ✅ Base Y=121 | rnormal/rnchef/rbchef (3 variants) | - Ninguno significativo | Baja |
| **mauricio** | ~12% (variable) | ❌ Múltiples zonas above Y=119 | rnormal only (1 variant) | - **Coronilla recortada y plana** (rnormal: filas 28-39, **Alta**) <br> - **Suela suspendida y pelo recortado** (fila 13, **Media**) <br> - **Apoyo elevado al servir** (filas 57-59, **Media**) <br> - **Perfil derecho en secuencia izquierda** (rnchef: filas 17-19, 21-23, 25-27, 29-31, **Alta**) <br> - **Perfil izquierdo intercalado en secuencia derecha** (rnchef: filas 25-27, 27-29, 29-31, **Alta**) <br> - **Controlador rbchef/rnchef mixto** en mismo personaje <br> - Nomenclatura no estándar en andres_arica rbnormal | **Crítica** |
| **millaray** | ~15% | ✅ Base Y=121 | rnormal/rnchef/rbchef (3 variants) | - Ninguno significativo | Baja |
| **nico** | ~15% | ⚠️ Base Y=118-119 (2-3px sobre guía - *coronilla sube 3px, suela 2px sobre guía*) | rnormal/rnchef/rbchef (3 variants) | - **Coronilla sólida sube 3px** (rnormal/rbchef/rnchef: fila 9, **Baja**) <br> - **Suela queda 2px sobre la guía** (fila 9, **Baja**) <br> - Cambio de altura al caminar de perfil (filas 22-23, **Media**) | Media |
| **nikol** | ~15% | ✅ Base Y=121 | rnormal/rnchef/rbchef (3 variants) | - Ninguno significativo en medición automática | Baja |
| **rafa** | ~15% | ⚠️ Saltos invertidos | extended only (1 variant) | - Sentidos de salto lateral invertidos (extended: filas 24-31, **Alta**) <b>Lógica de animación invertida</b> | **Alta** |
| **seba** | ~15% | ⚠️ Extended profile issues | extended + rbchef + rnchef (3 variants) | - **Perfil derecho en secuencia izquierda** (extended: filas 11, 57-59, **Alta**) <br> - **Gesto hacia derecha en conversación izquierda** (extended: fila 58, **Media**) | Media |
| **sebas** | ~8% (4 filas idle de 64) | ❌ Múltiples áreas above Y=119 | rnormal + extended + rbchef + rnchef (4 variants) | - **Cocina a la izquierda entre poses derechas** (rnormal: filas 44-46, rbchef: 44-46, rnchef: 44-46, **Alta**) <br> - **Alterna perfil y espalda durante salto** (extended: filas 20-23, **Alta**) <br> - **Salto frontal en fila derecha** (extended: filas 28-31, **Alta**) <br> - **Profile/back alternation** during jump indicates rigging issue | **Alta** |
| **sofia** | ~3% (1 fila idle) | ❌ Base Y=111-115 (6-10px sobre guía - *fragmento debajo zapatos*) | rnormal only (1 variant) | - **Fragmento de otra cabeza debajo de los zapatos** (rnormal: fila 16, **Alta**) <br> - **Cambio vertical 11px en reposo junto al recorte de corona** (filas 17-18, **Media**) <br> - **Corte horizontal de pelo/gorro** (rnormal: filas 20-31, **Alta** en todas) <b>Problemas de recorte y floating feet</b> | **Crítica** |
| **tomas** | ~4% (1 fila idle) | ⚠️ Base variable | rnormal only (1 variant) | - **Camina a la izquierda en marcha derecha** (rnormal: filas 28-31, **Alta**) <b>Dirección de caminata invertida</b> <br> - **Suelas suspendidas al servir** (fila 59, **Media**) | Media |
| **tori** | ~4% (1 fila idle) | ⚠️ Cabeza oscila 5px | rbchef + rnchef + rnormal (3 variants, naming mix) | - **Cabeza oscila 5px durante paso de espalda** (rbchef/rnchef/rnormal: filas 9-11, **Media**) <br> - **Restos finos sobre la gorra** (filas 24-27, **Baja**) <br> - **Clip animator mixto**: Tiene `movimientos.png` (sin sufijo), `tori_rbchef.png`, y variantes _rnchef/normal <br> - **Possibly missing animation clip**: `movimientos.png` without chef variant suffix may not map correctly | Media |
| **zack** | ~15% | ✅ Base Y=121 | rnormal/rnchef/rbchef (3 variants) | - Perfil derecho en secuencia izquierda (extended: filas 25-26, **Alta**) <br> - Mira izquierda en reposo derecho (extended: filas 24-27, **Alta**) | Media |

---

## Análisis Detallado por Categoría

### 1. Personajes con Pies Desalineados (Floating Feet - base_alfa100 > 119)

| Personaje | Nivel | Descripción |
|-----------|-------|-------------|
| **amelia** | Alta | Base Y=117, 4px sobre guía de piso. Sombrero cortado. Requiere revisión visual. |
| **bruno** | Media | Variables de escala en walk hacen que la posición de los pies parezca cambiar. No corte físico, pero inconsistencia visual. |
| **camilo** | Media | Extended variant con variación Y inconsistente. Salto lateral invertido sugiere problema de dirección. |
| **duvan** | Media | Mixed rbchef/rnchef configs. Mediciones consistentes pero perfil issues. |
| **elena** | **Crítica** | Base Y=115-116, 6-7px sobre guía. Corte de cabello visible - el problema principal es el recorte, no solo los pies. |
| **mauricio** | **Crítica** | Múltiples zonas above Y=119. Coronilla recortada, suela suspendida, apoyo elevado al servir. |
| **marina** | **Crítica** | Base Y=113-118, 3-8px sobre guila. Suelas floating + fragmento de cabeza debajo zapatos + corte de cabello. |
| **sofia** | **Crítica** | Base Y=111-115, 6-10px sobre guía. Fragmento de cabeza debajo zapatos + cambio vertical 11px + corte cabello. |
| **nico** | Baja | Base Y=118-119, solo 2-3px sobre guía. Corazón sube 3px, suela 2px sobre guía - detalle menor. |

### 2. Personajes con Problemas de Marchas (Walk Direction Invertida)

| Personaje | Problema | Gravedad |
|-----------|----------|----------|
| **lucas** | Marchas izquierda/derecha intercambiadas - el personaje camina hacia el lado contrario | **Alta** - Lógica de animación invertida, afecta IA de movimiento |
| **camilo** | Sentidos de salto lateral invertidos | **Alta** - La dirección del salto es opuesta a la esperada |
| **rafa** | Sentidos de salto lateral invertidos | **Alta** - Igual que camilo, lógica de animación invertida |
| **erin** | Sentidos de salto lateral invertidos | **Alta** - Igual que camilo/rafa |
| **tomas** | Camina a la izquierda en la marcha derecha | **Alta** - Dirección de marcha invertida |

### 3. Personajes con Problemas de Corte/Recorte (Visual Artifacts)

| Personaje | Áreas Afectadas | Gravedad |
|-----------|----------------|----------|
| **elena** | Cabello/gorro perfil (filas 20-31), celebración (filas 60-63) | **Crítica** - Corte visible en todas las walk frames |
| **marina** | Cabello/gorro (filas 20-31), suelas above piso (filas 11-13, 51-55), fragmento cabeza debajo zapatos (fila 16) | **Crítica** - Múltiples problemas superpuestos |
| **mauricio** | Coronilla recortada/Plana (filas 28-39), suela suspendida (fila 13), apoyo elevated (filas 57-59) | **Crítica** - Problemas de arte y posible rigging |
| **sofia** | Fragmento cabeza debajo zapatos (fila 16), cambio vertical 11px (filas 17-18), corte cabello (filas 20-31) | **Crítica** - Arte inconsistente |

### 4. Personajes con Problemas de Animator Clip / Mixed Configurations

| Personaje | Problema | Impacto |
|-----------|----------|---------|
| **tori** | `movimientos.png` sin sufijo chef + `tori_rbchef.png` + variantes _rnchef/normal. Clip potentially mislinked. | **Media** - El animator controller puede estar usando el clip equivocado |
| **sebas** | 4 variants (rnormal, extended, rbchef, rnchef) con animaciones superpuestas. "Cocina a la izquierda entre poses derechas" indica posible conflicto de animator states. | **Alta** - Estados de animator conflicting, el personaje puede tener animaciones incorrectas mezcladas |
| **mauricio** | Misma instancia con rbchef + rnchef (ambos uniforms de chef). Según CHARACTERS.md, un personaje debería tener consistencia. | **Alta** - Having both black and white chef uniforms on same character violates the convention unless intentional for character switching |
| **tori** | Mix de naming: `movimientos.png` (sin sufijo), `tori_rbchef.png`, etc. | **Baja** - Convención de nombres no sigue patrón estándar |

### 5. Personajes con Controladores de Chef vs Ropa de Calle

Según AGENTS.md Regla 4.5:
- **Player**: Un Friend elegido, uniforme de chef (ChefBlack `rnchef` o ChefWhite `rbchef`)
- **Helper**: Un Friend elegido, uniforme de chef (ChefBlack `rnchef` o ChefWhite `rbchef`)
- **Customers**: TODOS los Friends restantes forman el pool de clientes, Visten siempre ropa casual normal (`rnormal` + `movimientos_rnormal`)

| Personaje | Configuración de Uniformes | Rol Probable | Comentario |
|-----------|---------------------------|--------------|------------|
| **alex** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Tiene las 3 variantes, podría ser el protagonista u ayudante |
| **amaro** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup de chef |
| **amelia** | rnormal ONLY | **Cliente** | Solo ropa normal - confirmado como cliente |
| **andrea** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup |
| **andres_arica** | rnormal + rbnormal (no rnchef/rbchef) | **Cliente** | No tiene uniforms de chef - es cliente callejero |
| **bastian** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup |
| **belial** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup |
| **benja_bacaba** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup |
| **bruno** | rnormal ONLY | **Cliente** | Solo ropa normal - confirmado como cliente |
| **camilo** | extended ONLY (no rnormal/rnchef/rbchef preview) | **Cliente o especial** | Solo hoja extended, sin previews normales |
| **carlos** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup |
| **conny** | extended ONLY (no rnormal/rnchef/rbchef preview) | **Cliente o especial** | Solo hoja extended |
| **dafne** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup |
| **dana** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup |
| **diego_serena** | extended ONLY (no rnormal preview visible) | **Cliente** | Solo extended, sin previews rnormal |
| **diego_vallenar** | extended ONLY (no rnormal preview visible) | **Cliente** | Solo extended, sin previews rnormal |
| **duvan** | rbchef + rnchef (2 chef variants, no rnormal preview in listing) | **Ayudante/Player mixto** | Tiene 2 uniforms de chef pero parece missing rnormal |
| **elena** | rnormal ONLY | **Cliente** | Solo ropa normal - a pesar de problemas de corte |
| **erin** | extended ONLY (no rnormal preview) | **Cliente o especial** | Solo hoja extended |
| **jorge** | extended ONLY (no rnormal preview) | **Cliente o especial** | Solo hoja extended |
| **juan** | rnormal + rnchef + rbchef (3 variants) + movimientos.png ambiguo | Could be Player/Helper | Ambiguo por movimientos.png sin clave |
| **lucas** | rnormal ONLY | **Cliente** | Solo ropa normal - a pesar de problemas de marcha |
| **marina** | rnormal ONLY | **Cliente** | Solo ropa normal - a pesar de múltiples problemas |
| **mario** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup |
| **maty_hermano** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup |
| **mauricio** | rnormal ONLY (aunque tiene rbchef/rnchef en CSV... revisar) | **Cliente o mal configurado** | Tiene las 3 variants según CSV pero hallazgos muestran rnormal-only issues. Revisar configuración real. |
| **millaray** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup |
| **nico** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup, con pequeños detalles de pés |
| **nikol** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup |
| **rafa** | extended ONLY (no rnormal preview) | **Cliente o especial** | Solo hoja extended |
| **seba** | extended + rbchef + rnchef (3 variants) | Could be Player/Helper | Mixto - tiene extended + 2 chef variants |
| **sebas** | rnormal + extended + rbchef + rnchef (4 variants!) | **Ayudante/Player complejo** | Tiene las 4 variantes - es un caso especial. El tener 4 suggest role-switching capability |
| **sofia** | rnormal ONLY | **Cliente** | Solo ropa normal - a pesar de problemas |
| **tomas** | rnormal ONLY | **Cliente** | Solo ropa normal - a pesar de problemas de marcha |
| **tori** | rnormal + rbchef + rnchef (3 variants) + movimientos.png sin sufijo | Could be Player/Helper | Mixto de configuraciones |
| **zack** | rnormal + rnchef + rbchef (3 variants) | Could be Player/Helper | Completo setup |

**Nota sobre mauricio**: El CSV muestra mediciones para `mauricio,rnormal` pero el reporte de hallazgos menciona problemas de `rnchef` y `rbchef` perfil issues. Es probable que mauricio tenga las 3 variantes configuradas pero con arte defectuoso en todas ellas.

### 6. Personajes con Clips de Animator Faltantes o Mal Enlazados

| Personaje | Clip Issue | Descripción |
|-----------|------------|-------------|
| **tori** | **Mixto/No claro** | Tiene `movimientos.png` (sin sufijo chef), `movimientos_rnormal.png`, `movimientos_rnchef.png`, `movimientos_rbchef.png`. El archivo base `movimientos.png` sin sufijo puede no tener un animator controller asignado correctamente, o puede estar mapeado a un personaje diferente. Revisar referencia en Unity. |
| **sebas** | **Conflicting states** | 4 variants de hoja con animaciones que se solapan ("cocina a la izquierda entre poses derechas" en rnormal, extended, rbchef, rnchef). El animator controller puede tener transiciones conflictivas. |
| **mauricio** | **Mixto rbchef/rnchef** | Mismo personaje con ambas variants de uniformes de chef. Según convención, un personaje debe tener UNA variante de chef (negra o blanca), no ambas, a menos que haya lógica de cambio de uniforme en tiempo de juego. |
| **tori** | **Missing estándar** | No sigue nomenclatura `<nombre>_rnormal.png` exacta para el preview base. El archivo `frente.png` existe pero no `tori_rnormal.png` como tal. |

---

## Prioridades de Corrección

### **Prioridad Crítica (Imediate)**
1. **elena**: Corte de cabello/gorro visible en todas las frames de walk. Requiere recorte nuevo o re-diseño del cabello.
2. **mauricio**: Múltiples problemas - coronilla recortada, suela suspendida, apoyo elevado, perfiles invertidos. Arte global defectuoso.
3. **marina**: 3 problemas superpuestos - suelas floating, fragmento cabeza debajo zapatos, corte cabello. Requiere arte completo.
4. **sofia**: Fragmento cabeza debajo zapatos + cambio vertical 11px + corte cabello. Arte inconsistente.

### **Prioridad Alta (Sprint próximo)**
5. **lucas**: Marchas izquierda/derecha intercambiadas. Afecta dirección de IA del personaje. Reanimar walks con dirección correcta.
6. **camilo**: Saltos laterales invertidos (extended). Lógica de animación invertida - corregir order de frames.
7. **erin**: Igual que camilo - saltos laterales invertidos en extended.
8. **rafa**: Igual que camilo/erin - saltos laterales invertidos en extended.
9. **tomas**: Camina a la izquierda en marcha derecha. Dirección de walk invertida.

### **Prioridad Media (Sprint intermedio)**
10. **duvan**: Mixed rbchef/rnchef configs + perfil issues. Definir uniforme de chef consistente.
11. **seba**: Profile issues en extended + gesto hacia derecha en conversación izquierda. Revisar spritesheet extended.
12. **nico**: Coronilla sube 3px, suela 2px sobre guía. Ajuste menor de posición Y en sprite.
13. **bruno**: Variables de escala en walk hacen coronilla fluctuar. Ajuste de escala consistente.
14. **amelia**: Sombrero cortado + base Y=117. Rediseño o recorte del sombrero.

### **Prioridad Baja (Sprint futuro)**
15. **conny, carlos, dana, nikol, jorge**: Problemas de perfil en extended - inspección visual, posible corrección menor.
16. **belial**: Inconsistencia naming "movimiento_rnormal" vs "movimientos_rnormal". Documentar o estandarizar.
17. **andres_arica**: `rbnormal` en lugar de `rbchef`. Confirmar si es intención o error de nomenclatura.
18. **sebas**: 4 variants con states conflicantes. Revisar animator controller y limpiar states redundantes.
19. **tori**: Clip `movimientos.png` sin sufijo. O bien renombrar a `movimientos_rnormal.png` o asignar animator controller correcto.
20. **alex, andrea, jorge**: Perfil derecho en secuencia izquierda en extended - inspección visual, corregir si es necesario pero no bloquea gameplay.

---

## Recomendaciones Acción

1. **Para arte defectuoso (crítico/alta)**: Programa de re-diseño de sprites para elles 4 personajes (elena, mauricio, marina, sofia). Usar referencia `Completo Italiano` como estándar de calidad.

2. **Para lógica de animación (alta)**: Revisar el order de frames en las hojas extended de camilo, erin, rafa. El problema "sentidos de salto lateral invertidos" sugiere que las columnas de salto están en orden inverso (izquierda/derecha swap).

3. **Para dirección de marcha (alta)**: Lucas, tomas - las walk cycles tienen left/derecha invertidas. Requiere remapeo de columnas en la spritesheet o reimportación con cálculo de cell indices corregido.

4. **Para uniformes consistentes (media)**: Definir política por personaje:
   - Si es Player/Helper: asignar UNA variante de chef (rnchef O rbchef), no ambas
   - Si es Cliente: asegurar rnormal + movimientos_rnormal

5. **Para clips animator (media/baja)**: 
   - tori: Renombrar `movimientos.png` a `movimientos_rnormal.png` o asignar controller correcto
   - sebas: Limpiar animator states - remover duplicados o states conflictivos
   - mauricio: Definir uniforme de chef único (rnchef O rbchef) y remover la variante extra

6. **Para pies/colisión (media/baja)**: 
   - Ajustar base Y en spritesheets donde base_alfa100 está 1-4px sobre Y=119
   - Revisar que la línea roja de 1px en Y=121 del QA strip sea el reference correcto

---

## Hallazgos Adicionales

- **36 personajes** auditados con 123 hojas y 7.872 celdas totales
- **215 celdas en rojo** contando cada uniforme por separado
- **Nico 9 y Mario 14**: En hojas de pie, Nico pasa de Y=20 a 17 en la coronilla sólida y Mario de 20 a 21. Ambos conservan espalda y vestuario.
- **Lucas 15 y Marina 18**: Miden 15 y 18 celdas rojas respectivamente - los más afectados después de elena/mauricio/marina/sofia.
- **Variación importante**: Los personajes con ONLY `extended` variant (camilo, erin, rafa, conny, etc.) no tienen previews `rnormal`/`rnchef`/`rbchef`, lo que sugiere pueden ser personajes añadidos posteriormente o con pipeline diferente.
- **Sebas** tiene 4 variants (rnormal + extended + rbchef + rnchef) - es el personaje con más configuraciones, sugiriendo puede tener system de cambio de uniforme en tiempo de juego, pero las animaciones conflictivas deben limpiarse.
- **Tori** es el único personaje con `movimientos.png` sin sufijo, lo cual rompe la convención `<personaje>_rnormal.png`/`movimientos_rnormal.png` establecida en CHARACTERS.md §3.

---
*Reporte generado a partir de análisis de CSV mediciones (7.872 celdas), AUDITORIA_FRAMES.md hallazgos visuales y convención CHARACTERS.md.*