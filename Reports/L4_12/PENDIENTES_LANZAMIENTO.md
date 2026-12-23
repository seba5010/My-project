# Villa del Chef · Restaurante e intro · Android y PC · 22-12-2026
Revisión estática de 148 informes de AGY y AUDITORIA_ANDROID, sin ejecutar Unity. Esfuerzo S pequeño, M medio, L grande. Los FIX citados delimitan lo ya corregido.
Descartados por corrección en código · Rutas y colisiones (FIX_RUTAS3), límites de clientes y pausa (FIX_DECISIONES), tutorial de compra (FIX_TUTORIAL), textos de objetivos (FIX_HOY2) y acceso a secundarias (FIX_MISIONES).
También cerrados · Catálogo de Construir, papaya y siembra (FIX_PASS78), anchos de tarjetas (FIX_R27_TEXTOS), zona segura (FIX_MOVIL, FIX_HUD2) y descarte en frío (FIX_UI). El aviso telefónico deja pasar toques en PhoneUIController.cs:973,3580.
## A. Bloqueantes para publicar
- Ambos builds incluyen siete escenas y exigen Plaza y ShopInterior. Desactivarlas sin ajustar ambos validadores impide compilar solo Boot, menú, restaurante y prólogo. EditorBuildSettings.asset:20-28, BuildAndroid.cs:21-28,55-65, BuildWindows.cs:21-28,57-67. FIX_ANDROID cubrió las cargas en juego. **S**
- Android carece de firma de publicación configurada. Con el almacén y alias vacíos, el flujo local no produce una versión con clave de distribución. ProjectSettings.asset:278-291, AUDITORIA_ANDROID B02. **M**
- Para Google Play falta generar el AAB. Release fuerza APK y SDK automático, por lo que también hay que verificar la API efectiva del paquete. BuildAndroid.cs:19,77-81, AUDITORIA_ANDROID B03. **S**
## B. Bugs de jugabilidad abiertos
- Recargar a mitad del servicio elimina grupos y clientes que esperan dar la orden o están comiendo. Se puede perder el cobro de un plato servido. CustomerController.cs:1461-1465,1595-1633. FIX_GUARDADO2 solo corrige la postura en espera. Decisión del dueño en PROPUESTA_GUARDADO_SERVICIO §5 sobre restaurar el servicio o liquidar consumos. **L**
- Guardar un plato listo en la estación pierde su vínculo con la misión y reinicia su frescura al cargar. Servirlo puede no dar progreso. CookingStation.cs:370-400,468-494, QuestManager.cs:1285-1294. FIX_PLATOS_MISION cubre mostrador y transporte. **M** **HECHO** (FIX_B2_B7, FIX_PLATOS3).
- Una entrega en el mismo fotograma que la toma de comanda puede devolver al cliente a la espera después de recibir el plato y reiniciar su paciencia. CustomerController.cs:1433-1445,2425,2466, Table.cs:1011-1015, AUDIT_CLIENTES2 H1. **S**
- Al agotar un perecedero queda su contador por identificador. La siguiente compra puede echarse a perder antes de tiempo. PreservationManager.cs:220-256,779-784, AUDIT_COCINA H-08. **M** **HECHO** (FIX_PRESERVACION, FIX_PRESERVACION2, FIX_PASS83).
- Refrigerar ingredientes borra su antigüedad y retirarlos reinicia el contador. Se puede prolongar indefinidamente la vida del lote, incluso guardando solo una unidad. PreservationManager.cs:391-417,732-737. **M** **HECHO** (FIX_PRESERVACION, FIX_PRESERVACION2).
- La paciencia se calcula sin reconstruir todos los pasos desde el stock disponible. Puede faltar tiempo para lavar o descongelar insumos. RecipePreparationTime.cs:86-111, CustomerController.cs:1439-1443, FIX_HOY2 H-15. **M** **HECHO** (FIX_PACIENCIA_MESAS).
- Historia 11 no recupera las cinco estrellas ya ganadas al activarse. El jugador puede tener que obtener otra estrella para cobrar. QuestManager.cs:1786-1821, RecipeMasteryManager.cs:355-356, story_11_maestria.asset:17-21. **S** **HECHO** (FIX_B2_B7).
- Si falla la carga al terminar la intro, queda la pantalla negra sin reintento. FIX_PROLOGO2 recupera errores de selección previos al fundido. PrologueVisualController.cs:175-194, PrologueController.cs:1013-1014. **M** **HECHO** (FIX_PROLOGO_NEGRO).
- En partidas con ayudante y el aviso inicial sin marcar, la invitación puede repetirse y sustituir al contratado. CustomerManager.cs:340-343, HelperIntroDialogUI.cs:467-480, AUDIT_AYUDANTE H19. **S** **HECHO** (FIX_CLIENTES_REND).
## C. Pulido opcional
- Añadir volumen de Radio Elqui y ajustes de audio en pausa. El control de música solo afecta al fondo. FIX_AUDIO4 F3, PhoneUIController.Apps.cs:540-549, PauseMenuUI.cs:301-304. FIX_DECISIONES ya pausa la radio. **M** **HECHO** (FIX_PULIDO_C1).
- Faltan seis sonidos ambientales y las transiciones horarias quedan mudas. FIX_AUDIO2 conectó los eventos, FIX_AUDIO4 F8 documenta los clips ausentes. AudioManager.cs:241-246, 02_Restaurant.unity:7561-7566. **M**
- Diferenciar los iconos finales de café, tostadas y bebidas. El recetario muestra leche, pan o fruta cruda. rec_cafe.asset:23, rec_tostadas.asset:23, rec_bebida_manzana.asset:23, AUDIT_RECETAS_DATOS H-04. **L**
- Evitar anunciar como nueva una receta ya conocida al cobrar encargos de Elena, Sofía, Lucas o Amelia. PhoneUIController.Missions.cs:464-467, FIX_HOY2, AUDIT_PROGRESION H-05. **S** **HECHO** (FIX_PULIDO_C1).
- Aclarar que Lucas y Amelia cuentan la colocación de mesas después de aceptar. Una mesa previa requiere recolocación. BuildManager.cs:970, QuestManager.cs:1811. FIX_MISIONES §8 ya reconoce el mesón de Lucas. **S** **HECHO** (FIX_PACIENCIA_MESAS): las mesas ya colocadas cuentan al aceptar.
- Mostrar espera y pedidos al cierre junto con las propinas del turno. La interfaz no consume el resumen que FIX_FIN_DE_DIA corrigió. ShiftSummaryService.cs:125-144, AUDIT_FIN_DE_DIA §3. **M** **HECHO** (FIX_PULIDO_C2).
- Evitar la ruta temporal si falla el directorio persistente de Android. Una partida allí puede desaparecer al limpiar temporales. SaveManager.cs:126,1084, AUDIT_ANDROID_P1 P1.3. **S** **HECHO** (FIX_PULIDO_C2).
- Reducir listas temporales al salir clientes para limitar la presión de memoria en móvil. OrderBoardService.cs:189-199. FIX_RENDIMIENTO ya optimizó la consulta de pedidos activos. **S** **HECHO** (FIX_PULIDO_C2).
## D. Decisiones del dueño
- Aprobar iconos de Android y PC. Las plataformas siguen sin imágenes propias para identificar el juego. ProjectSettings.asset:303,402-403, AUDIT_BUILD_LANZAMIENTO §§3-4. **M**
- Aprobar las correcciones de animación antes de integrarlas. Las hojas candidatas de Duván que corrigen piernas duplicadas y cambios de orientación siguen fuera de Assets. REVISION_FRAMES_COCINA A, ARTE_DUVAN §3. **L**
- Definir dónde abrir Almacén al restituir Misiones en la barra de tres botones de R11. Hoy se oculta el acceso directo a Misiones. RestaurantHUDPresentation.cs:174-182, RestaurantSceneSetupEditor.cs:1252-1255, FIX_UI. **M**
- Confirmar la tarifa de buzón frente a las 5 monedas de R11. FIX_TIENDA_R11 igualó anuncio y cobro en $1.500. PhoneShopModels.cs:60, PhoneUIController.cs:1950. **S**
- Decidir si el primer ayudante es gratis. Se configura un cargo de $29.300 que la contratación no descuenta. ChileEconomyPrices.cs:384, HelperIntroDialogUI.cs:467-485, FIX_TUTORIAL L-04. **S**
- Definir si se ofrecen prioridades del ayudante. No hay perfiles en Resources/Policies y los pesos solo habilitan acciones en orden fijo. OrderBoardUI.cs:561-564, WorkerController.cs:440-616. **M**
- Elegir entre 90 segundos totales o de inactividad. Hoy la preparación puede cancelarse aunque el jugador siga avanzando. KitchenActor.cs:153-157,433-437, FIX_UI §7. **S**
- Acordar qué significa congelar platos y cómo cuenta la pausa. Se promete conservación total, pero vencen tras siete días reales y los refrigerados tras 48 horas. PreservationManager.cs:18-19,480-518,601-610, FIX_UI §12. **M**
- Decidir si abrir el teléfono pausa el servicio. Bloquea el control mientras siguen la cocción y la paciencia. PhoneUIController.cs:1149, FIX_HOY2 H-13. **M**
- Definir si omitir el tutorial merece $15.000 y 25 XP. Saltar y Siguiente permiten cobrarlos sin completar las acciones. TutorialManager.cs:187-203,239-248. FIX_TUTORIAL_VISIBLE ya exige confirmar el salto. **S**
- Aprobar el aviso de salida durante el tutorial. Promete acceso a Vicuña aunque seguirá cerrada tras terminarlo. RestaurantExitDoorTrigger.cs:19, CityAccessConfig.cs:36-40, FIX_TUTORIAL L-08. **S**
- Decidir si ofrecer insumos de emergencia al quedarse sin caja ni platos viables. FIX_ECONOMIA añadió una advertencia que se puede ignorar. AUDIT_ECONOMIA_PRIMERA_HORA §5, propuesta 2. **M**

## Pendiente real al 22-12

Cerrados hoy con HECHO: 7 de los 9 ítems de B y 6 de los 8 de C. Sigue abierto:

- **A. Publicación (3)**: escenas exigidas por ambos builds; firma Android de publicación; AAB y API efectiva para Google Play.
- **B. Jugabilidad (2)**: recarga a mitad del servicio con pérdida de grupos y cobros; entrega en el mismo fotograma que la toma de comanda.
- **C. Pulido (2)**: sonidos ambientales y transiciones horarias mudas; iconos finales de café, tostadas y bebida de manzana.
- **D. Decisiones del dueño (12)**: iconos Android/PC; animaciones candidatas; ubicación de Almacén y Misiones; tarifa de buzón; ayudante gratis; prioridades del ayudante; 90 s totales o de inactividad; qué significa congelar y cómo cuenta la pausa; si el teléfono pausa el servicio; recompensa por omitir el tutorial; aviso de salida; insumos de emergencia.
- **Arte en espera de aprobación**: Reports/L4_12/ICONO_APP (3 iconos de app), Reports/L4_12/ICONOS_RECETAS (café, tostadas y jugo de manzana) y Reports/L4_12/FRAMES/fix_1222 (9 personajes).

Nota: FIX_RECETAS_CACHE no existía en AGY al redactar esta sección.
