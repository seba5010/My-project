# 07 — Auditoría de Narrativa, Campaña y Misiones
**Proyecto**: Villa del Chef 1.0 (Windows PC)  
**Fecha**: 24 de Octubre de 2026  
**Área**: Narrativa, Diálogos, Campaña y Sistema de Misiones  

---

## 1. Alcance Canónico de Campaña para 1.0 (Capítulos CH01–CH12)

El alcance oficial aprobado para el lanzamiento 1.0 abarca los primeros 12 capítulos de la historia de Villa del Chef, ambientados en Vicuña, Región de Coquimbo, año 2026:

| Capítulo | Título / Hito Narrativo | Requisitos de Activación | Desbloqueos Principales |
|---|---|---|---|
| **CH01** | *El Retorno a Vicuña* | Prólogo completado | Apertura del restaurante familiar |
| **CH02** | *Primeros Fuegos* | Servir 3 comensales | Cocina básica y recetas de entrada |
| **CH03** | *La Feria de Abastos* | Visita a la plaza / reloj 09:00 | Comercio local y compras en puestos |
| **CH04** | *Masa Amasada Tradicional* | Maestría 1★ en pan amasado | Mesa de preparación y harinas |
| **CH05** | *El Secreto del Choclo* | Nivel 3 de restaurante | Pastel de choclo y humitas |
| **CH06** | *El Toque de Gabriela* | Visita al Memorial Mistraliano | Receta emblemática del Elqui |
| **CH07** | *Caldos y Cazuelas* | Paila de greda adquirida | Cazuela de vacuno y porotos granados |
| **CH08** | *Hora Punta en la Villa* | Reputación >= 25 | Modo Frenesí y gestión de ayudantes |
| **CH09** | *Bajo el Cielo del Elqui* | Servicio nocturno (20:00 - 23:00) | Ciclo de iluminación y faroles |
| **CH10** | *El Sabor del Asado* | Parrilla de hierro instalada | Cortes de carne y asado criollo |
| **CH11** | *La Dulzura Mistraliana* | Despensa gourmet equipada | Mote con huesillos y leche asada |
| **CH12** | *El Banquete de Vicuña* | 100 servicios impecables | Certificación de Maestro Culinario 1.0 |

> **Nota de Alcance**: Los capítulos CH13–CH24 pertenecen a expansiones futuras posteriores al lanzamiento 1.0 y se mantienen latentes sin activación forzada en `ChaptersInitializer.cs`.

---

## 2. Arquitectura de Doble Canal de Misiones [Regla R14]

Se eliminaron y prohibieron estrictamente los modales intrusivos en el centro de la pantalla (`QuestModal` central con anclaje `0.5, 0.5`) que bloqueaban la vista del restaurante y la cocina. Se opera bajo la arquitectura oficial de dos canales:

1. **Canal Flotante de Esquina (HUD Rápido)**:
   - Componente: `QuestHUDTrackerUI`.
   - Anclaje: Esquina superior derecha (`anchorMin = anchorMax = 1.0`, `pivot = 1.0, 1.0`, tamaño compacto `440x560`).
   - Función: Vista rápida de objetivos en curso, contador de progreso en tiempo real y botón de repliegue accesible.
2. **Canal Integral Digital en el Smartphone (`PhoneUIController.ShowMissions`)**:
   - Pestañas semánticas: "En Curso", "Completadas", "Comerciantes".
   - Detalle enriquecido: Narrativa de la misión, recompensas exactas (oro en pesos chilenos y reputación) y botón "Reclamar".
   - Persistencia: Al reclamar, el estado se consolida en `SaveData.claimedQuests`, se descuentan de la lista activa y se marca el guardado sucio (`SaveManager.MarkDirty()`).

---

## 3. Coherencia Narrativa y Habla Local
- Diálogos fluidos y creíbles situados en el Valle del Elqui contemporáneo (2026), evitando modismos exagerados o anacrónicos.
- Interacciones contextuales con personajes locales (don Juan de la vega, doña Rosa de las masas, comerciante de semillas de la plaza).
- Cobertura de pruebas en `QuestManagerEditModeTests.cs` y `ChapterProgressionTests.cs`.
- Estado: **COMPLETO_VERIFICADO**.
