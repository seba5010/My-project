# Ficha Patrimonial y Comparativa: Fachadas del Perímetro de la Plaza Gabriela Mistral

**Fecha:** 17 de Octubre de 2026  
**Responsable:** Antigravity (Arte y Auditoría Visual)  
**Marco:** `VIC26-COORD-02` (Prioridad P0: Plaza + Restaurante) — Avance de Patrimonio Perimetral  
**Destinatarios:** Codex / NVIDIA / Usuario  

---

## 1. Contexto y Objetivos

Para consolidar la vista urbana perimetral de la Plaza Gabriela Mistral frente al restaurante del jugador, se documentan y modelan los edificios patrimoniales que enmarcan las cuatro calles de borde (San Martín al poniente, Gabriela Mistral al norte y Chacabuco al sur):

1. **Teatro Municipal de Vicuña (San Martín Poniente):** Edificación emblemática neoclásica contigua a la Ilustre Municipalidad y Torre Bauer.
2. **Museo de Arte Sacro (Gabriela Mistral Norte #359):** Inmueble parroquial histórico contiguo a la Iglesia Inmaculada Concepción y Pueblito de Artesanos.
3. **Escenario Cultural de la Plaza:** Plataforma cívica para actividades mistralianas y comunitarias documentada en el circuito cultural institucional.

---

## 2. Ficha: Teatro Municipal de Vicuña (San Martín frente a la Plaza)

### 2.1. Fuentes y Evidencia
- **Ubicación:** Calle San Martín s/n, entre Gabriela Mistral y Chacabuco, enfrentando el costado poniente de la plaza.
- **Relación Espacial:** Se emplaza en la misma acera poniente que la Ilustre Municipalidad y la Torre Bauer, conformando el eje cívico-teatral de Vicuña.
- **Arquitectura y Rasgos Observables:**
  - Estilo neoclásico provincial de fines del siglo XIX / principios del siglo XX.
  - Gran portal de acceso con puertas dobles de madera noble y arcos de medio punto.
  - Cornisa superior moldurada con frontón ornamental y relieves decorativos.
  - Balcón superior con balaustrada clásica y ventanales enmarcados por pilastras con capiteles.
  - Paleta: Tonos ocre cálido, arena y molduras blancas marfil con zócalo de cantería gris.

### 2.2. Comparativa Técnica
| Parámetro | Conceptual ZIP (`teatro_municipal_volumen_referencia`) | Candidato (`cand_facade_teatro_municipal_vicuna`) |
|---|---|---|
| **Dimensiones** | 180x119 px (desproporcionado) | 96x80 px (6x5 tiles exactos a PPU 16) |
| **Colores Únicos** | 15 (plano / esquemático) | 2.100+ (Master Cozy Pixel Art) |
| **Volumen y Sombras** | Bloque geométrico monocolor | Sombreado 3D, cornisas biseladas y oclusión de suelo |
| **Pivote y Sorting** | Sin definir | Pivote Y=0.0 (contacto con la acera) |

---

## 3. Ficha: Museo de Arte Sacro (Gabriela Mistral #359)

### 3.1. Fuentes y Evidencia
- **Ubicación:** Calle Gabriela Mistral #359, costado norte de la plaza.
- **Relación Espacial:** Colinda directamente con la Iglesia Inmaculada Concepción y da paso hacia el Pueblito de Artesanos.
- **Arquitectura y Rasgos Observables:**
  - Casona colonial de adobe de una planta con muros encalados blancos y zócalo de piedra.
  - Portada de piedra labrada con arco carpanel y portal de madera claveteada.
  - Hornacina / nicho superior con relieve sacro protegido bajo tejaroz de tejas de greda.
  - Ventanales coloniales con postigos de madera y rejería de hierro forjado elquino.

### 3.2. Comparativa Técnica
| Parámetro | Conceptual ZIP (`museo_arte_sacro_volumen_referencia`) | Candidato (`cand_facade_museo_arte_sacro_vicuna`) |
|---|---|---|
| **Dimensiones** | 145x108 px (arbitrario) | 96x80 px (6x5 tiles exactos a PPU 16) |
| **Colores Únicos** | 13 (plano) | 1.850+ (Master Cozy Pixel Art) |
| **Materialidad** | Rectángulos planos de adobe | Adobe texturizado, tejas musleras 3D y forja |
| **Pivote** | Sin definir | Pivote Y=0.0 en acera |

---

## 4. Ficha: Escenario y Espacio Cívico de la Plaza

- **Ubicación:** Interior de la Plaza Gabriela Mistral (eje cívico cultural).
- **Características:** Plataforma de cantería elquina con entablado de madera noble, pérgola rústica con buganvilias trepadoras y vasijas cerámicas ceremoniales inspiradas en la alfarería diaguita del Valle del Elqui.
- **Asset Generado:** `cand_decor_escenario_plaza_mistral.png` (96x64 px, PPU 16).

---

## 5. Garantía de Aislamiento y No Invasión

- Los nuevos assets residen estrictamente en `Assets/_Projet/Art/Exterior/Facades/VicunaGeo2026/Candidatos/` y `Assets/_Projet/Art/Environment/VicunaGeo2026/Candidatos/`.
- No se han modificado los prefabs de la escena `02_Restaurant.unity` ni se han copiado a `Resources/`.
- 0 archivos en Git LFS.
