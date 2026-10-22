# CHECKLIST DE PUBLICACIÓN 1.0 — VILLA DEL CHEF

Lista de verificación técnica previa al empaquetado y entrega de la versión candidata 1.0.

---

## 1. Configuración de Identidad y Plataforma (PlayerSettings)

- [ ] **Nombre de Producto**: `Villa del Chef`
- [ ] **Nombre de Empresa / Estudio**: `Seba5010`
- [ ] **Application Identifier (Android)**: `com.seba5010.villadelchef`
- [ ] **Versión de Producto**: `1.0.0`
- [ ] **Bundle Version Code (Android)**: `1`
- [ ] **Scripting Backend**: `IL2CPP`
- [ ] **Target Architectures**: `ARMv7` + `ARM64`
- [ ] **Target API Level**: Android 14+ (API 34/35)
- [ ] **Minimum API Level**: Android 7.0 (API 24)

---

## 2. Arte, Audio e Iconografía

- [ ] **Icono de Aplicación**: Icono canónico pixel art de chef en todas las resoluciones requeridas (mipmap).
- [ ] **Splash Screen**: Pantalla de carga sobria acorde a la ambientación de Vicuña.
- [ ] **Audio**: Música ambiental y efectos de cocina balanceados, volumen configurable en opciones.
- [ ] **Alimentos Canónicos**: 58 assets de los Lotes 01 a 08 íntegros y protegidos.

---

## 3. Calidad de Código y Estabilidad

- [ ] **Compilación**: 0 errores, 0 advertencias.
- [ ] **Suite EditMode**: 100% PASS.
- [ ] **Serialización de Guardado**: Verificada con soporte de diccionarios y persistencia roundtrip.
- [ ] **Mundo y Tiempo**: Ciclo de 24 horas y tiendas sincronizados.
- [ ] **Campaña de Vicuña**: Capítulos jugables con diálogos limpios.

---

## 4. Auditoría de Seguridad y Permisos Android

- [ ] **Permisos en AndroidManifest.xml**: Únicamente los indispensables para juego offline (almacenamiento local interno).
- [ ] **Sin librerías de tracking invasivas o no declaradas**.
- [ ] **Funcionamiento 100% offline garantizado**.

---

## 5. Aprobación Final
- [ ] Revisión y certificación del Director Técnico y Arquitecto.
- [ ] **Autorización expresa del Propietario del Proyecto** para publicación.
