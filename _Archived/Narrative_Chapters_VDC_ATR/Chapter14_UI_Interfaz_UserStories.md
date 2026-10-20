# Historias de Usuario - VDC-ATR-014: Capítulo 14 - UI e Interfaz

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 14 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos canvasReferencia, elementosUI, configuracionIdioma se cargan del save
- [ ] ch14Unlocked se carga correctamente (false por defecto)
- [ ] Referencias a Canvas y CanvasGroup verificadas
- [ ] Debug log: "[Chapter14_UI_Interfaz] Capítulo 14 inicializado"
- [ ] Verificación de progreso CheckCH14Progress() después de inicializar

## Historia 2: Canvas y Safe Area
**Título:** Como jugador, la UI se adapta correctamente a la safe area  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] CanvasScaler referencia configurada correctamente
- [ ] SafeAreaFitter ajusta Canvas a notches e islas dinámicas
- [ ] UI elementos no se cortan en bordes de dispositivo
- [ ] Compatibilidad iOS y Android verificadas
- [ ] Escala UI responsiva a diferentes resoluciones

## Historia 3: Menú Principal
**Título:** Como jugador, menú principal funciona correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Botón "Jugar" carga escena del restaurante
- [ ] Botón "Opciones" abre menú de configuración
- [ ] Botón "Créditos" muestra información del equipo
- [ ] Botón "Salir" cierra la aplicación graceful
- [ ] Audio se mutea/desmutea al salir

## Historia 4: HUD de Restaurante
**Título:** Como jugador, HUD de restaurante muestra información correcta  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Oro y gemas mostrados en tiempo real
- [ ] Nivel actual y experiencia mostrados
- [ ] Timer de cocina visible cuando hay plato cocinando
- [ ] Íconos de estado de mesas (ocupado/libre)
- [ ] Notificaciones de pedidos nuevos

## Historia 5: Menú de Pausa
**Título:** Como jugador, menú de pausa funciona correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Botón "Resume" oculta pausa y reanuda juego
- [ ] Botón "Configuración" abre menú de opciones pausado
- [ ] Botón "Reiniciar" reinicia escena actual
- [ ] Botón "Menú Principal" vuelve al menú principal
- [ ] Botón "Salir" cierra aplicación desde pausa

## Historia 6: Diálogos de Pedido
**Título:** Como jugador, diálogos de pedido son claros e informativos  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Al recibir nuevo pedido: diálogo muestra nombre cliente + receta
- [ ] Información de tiempo límite visible
- [ ] Botones: "Aceptar", "Cancelar", "Detalles"
- [ ] Detalles muestran ingredientes requeridos y progreso
- [ ] Diálogo se cierra al completar/cancelar pedido

## Historia 7: Notificaciones Toast
**Título:** Como jugador, notificaciones toast son visibles y desaparecen automáticamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Notificaciones de: "Pedido completado", "Ingrediente añadido", "Nivel subido"
- [ ] Tiempo de visualización configurable (3-5 segundos)
- [ ] Desaparecen automáticamente sin acción del jugador
- [ ] No se superponen múltiples notificaciones
- [ ] Posición consistente en pantalla

## Historia 8: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 8: Eventos de UI
**Título:** Como sistema, GameEvents se suscribe a eventos de UI  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Suscripción a eventos de UI en Initialize()
- [ ] No hay suscripciones duplicadas (verifica `if` antes de suscribir)
- [ ] OnDestroy desuscribe eventos

## Historia 9: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDesuscribe todos los eventos de GameEvents a los que se suscribió
- [ ] Referencias a Canvas, elementos UI limpieza
- [ ] Sin memory leaks de eventos

## Historia 10: Progreso Ponderado CH14
**Título:** Como jugador, el progreso CH14 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en elementosUI configurados, elementos activos, visibilidad
- [ ] Fórmula: (elementosActivos / elementosTotales) * 100, clampeado 0-100
- [ ] Consistente con patrón universal de capítulos

## Historia 11: Idiomas y Localización
**Título:** Como jugador, UI soporta múltiples idiomas  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Idioma por defecto: español (es)
- [ ] Idiomas adicionales: inglés (en), francés (fr) opcionales
- [ ] Todos los textos UI son localizables mediante key system
- [ ] Cambio de idioma en tiempo real afecta UI inmediatamente
- [ ] Save file guarda preferencia de idioma

## Historia 11: Tooltips y Ayuda
**Título:** Como jugador, tooltips explican funcionalidades UI  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Hover sobre elementos muestra tooltip con descripción
- [ ] Tooltips son configurables por elemento
- [ ] Tiempo de aparición configurable (0.5-2 segundos)
- [ ] Tooltips no obstruyen elementos importantes

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 14 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter14_UI_Interfaz.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 12: Integración con Economía
**Título:** Como jugador, UI integra con economía  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Oro y gemas se actualizan en UI cuando cambian en EconomyManager
- [ ] Formato CLP ($XX pesos) mostrado consistentemente
- [ ] Símbolo de moneda correcto según configuración regional

## Historia 12: Integración con Progresión
**Título:** Como jugador, UI integra con sistema de nivelación  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Nivel y experiencia mostrados en HUD
- [ ] Barra de progreso de experiencia visible
- [ ] Subir de nivel actualiza UI automáticamente

## Historia 13: Validación Cruzada
**Título:** Como desarrollador, capítulo 14 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH14Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter14_UI_Interfaz.cs

## Historia 13: Integración con Misiones
**Título:** Como jugador, UI integra con sistema de misiones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Progreso de misiones mostrado en UI
- [ ] Iconos de misión completada/pendiente en HUD
- [ ] Recompensas de misión reflejadas en oro/experiencia

## Historia 14: Accesibilidad
**Título:** Como jugador, UI tiene consideraciones de accesibilidad básicas  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Contraste mínimo de colores cumplido
- [ ] Tamaño de fuente mínimo configurado
- [ ] Elementos interactivos tienen tamaño táctil mínimo
- [ ] UI operable con lector de pantalla básico

## Historia 15: Integración con Construcción
**Título:** Como jugador, UI integra con sistema de construcción  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Menú de construcción accesible desde HUD
- [ ] Estado de construcción mostrado en UI principal
- [ ] Recursos disponibles mostrados antes de construir