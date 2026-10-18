# Ciudad de Vicuña: correspondencia con el Word

Referencia principal: `Assets/_Drop/mecanicas de la cocina en la prepararcion/Villa_del_Chef_Plan_Integral_2026/fuentes_originales/Investigacion_Vicuna_Unificada_2026(3).docx`, edición corregida del 16 de octubre de 2026.

## Comprobado

- Los 45 registros conservan exactamente las coordenadas y el nivel de evidencia del Word. Prueba: `word-parity.json`.
- Los 14 ejes documentados están identificados. La red adicional contiene 132 vías y 434 segmentos de OpenStreetMap, recortados al área de trabajo y con atribución ODbL. Las calles no se generan uniendo lugares de interés.
- La conversión XY conserva la fórmula del complemento y sus 1,5 metros por unidad en la escena documental. No modifica personajes, muebles ni la cuadrícula del restaurante.
- Se conserva la relación territorial del Word: Iglesia/Artesanos al norte, Torre Bauer al poniente y conjunto cultural al sur. Se registra la diferencia `Ildefonso Rivera` (Word) / `Idelfonso Rivera` (OSM). Carrera y Carrera Pinto son ejes distintos.
- La escena `Assets/_Projet/Scenes/04_Vicuna_Documentacion.unity` está separada del restaurante y de Build Settings. Se abre con **Tools > Villa del Chef > Urbanismo > Abrir mapa del Word (45 lugares)**. En Play permite buscar y enfocar lugares, desplazar y ampliar el mapa. La cámara reserva espacio para la lista lateral.
- La primera prueba aislada en Unity 6000.6.2f1 pasó 24 comprobaciones: reconstrucción en edición y Play, tamaños del suelo, corredor de entrada, ausencia de la fuente azul inventada, 45 referencias, 434 segmentos y ausencia de colisionadores documentales. Se usó un sustituto del generador de peatones; esta prueba no acredita circulación ni servicio real del restaurante.

## Pendiente para terminar la ciudad artística

La cartografía es una referencia geográfica. No representa 45 fachadas terminadas ni puertas medidas. No se asignan edificios genéricos por categoría ni se deducen predios vacíos. Las huellas de edificios, los anchos y materiales de calles y la ubicación exacta de árboles requieren evidencia adicional. Una consulta de polígonos agotó su tiempo; no se utilizó su respuesta incompleta.

El generador antiguo del restaurante sigue siendo una adaptación ilustrativa: su pavimento y distribución no equivalen al plano cenital del Word. Se corrigieron duplicados, tamaños y acceso; se retiraron la fuente azul y el busto usados como sustitutos del memorial. El campo del memorial queda vacío hasta revisar su arte. La torre y las fachadas también requieren contraste visual con la documentación.

Otro agente añadió `VicunaGeoCityMapManager` y una integración opcional `build45POIMap`. Debe mantenerse desactivada hasta conciliar ambas vistas y validar el conjunto; no se asume que la prueba anterior cubra cambios posteriores de terceros.

Los recorridos, el servicio, el guardado y la fidelidad visual necesitan validación propia. No hay commit ni push. Los ajustes de teléfono, menú y carta tienen su seguimiento separado en la bitácora.

## Fuentes y licencia

Word del usuario y documentación 02/08 del complemento. Red vial: [OpenStreetMap](https://www.openstreetmap.org/copyright), [Overpass API](https://wiki.openstreetmap.org/wiki/Overpass_API). La respuesta y la consulta originales se conservan en `osm_calles_original.json` y `osm_procedencia.json`. Las fechas del servidor se registran como procedencia, sin presentarlas como verificación en terreno.
