# QA de memoria en Android — Villa del Chef

Revisión estática del 24 de diciembre de 2026 en `Assets/_Projet/Scripts` para restaurante, menú e introducción. Se excluyeron Editor y 05_Vicuna. Las frecuencias se deducen de las llamadas del código. No se ejecutó Unity ni se midió la RAM en un dispositivo.

## Hallazgos por frecuencia de uso

Las filas con «No» incluyen los controles que ya funcionaban y los riesgos pendientes. La prioridad de corrección fue el álbum por la cantidad de texturas que puede crear en una sola apertura.

| Archivo | Método | Qué se fuga o qué se comprobó | Frecuencia estimada | Corregido |
|---|---|---|---|---|
| UI/PhoneUIController.cs | PaintSurface, OnDestroy | Una superficie compartida por controlador. Ya libera sprite y textura. | Cada botón, sin nueva textura por botón | No |
| UI/UIFontHelper.cs | RegisterScaledText, RefreshTrackedTexts | La lista estática elimina referencias débiles caducadas. | Cada alta de texto y cambio de escala | No |
| Phone/CustomRadioManager.cs | StartLoad, LoadAndPlayRoutine, StopRadio, OnDestroy | Desvincula y destruye el clip al cambiar, parar o destruir el gestor. Puede retener la última pista hasta entonces. No se observó acumulación por canción. | Cada cambio de pista | No |
| Phone/RadioElquiFederatedProviders.cs | HideFailedTrack, RemoveExpired | Las exclusiones de canciones caducan. Recortarlas antes alteraría los reintentos. | Cada fallo de proveedor o pista | No |
| UI/AlbumUI.cs | Show, Initialize, RefreshUI, ClearItems, Hide | Cada tarjeta dejaba un sprite y una textura nativa. Se eliminó la carga duplicada al inicializar, se cancelan solicitudes pendientes y se liberan las imágenes al reconstruir o cerrar. | Hasta 50 por apertura o actualización con capturas | Sí |
| UI/AlbumUI.cs | ShowPostalDetailModal, CloseModal, PostalImages.Load | La ampliación quedaba sin liberar y la carga podía terminar después del cierre. Ahora tiene su propio ciclo de vida, independiente de la cuadrícula. | Una por consulta de detalle con foto | Sí |
| UI/AlbumUI.cs | CreateDefaultPlaceholder, OnDestroy | Si faltaban los recursos de reserva, creaba un sprite y textura por imagen. Se reutiliza un único par por controlador. | Por postal sin imagen ni recurso de reserva | Sí |
| Cooking/CookingStation.cs, Environment/TimedLightProp.cs, Environment/DayNightVisualController.cs | EnsureCookingFX, EnsureHalo, SharedUnlitSpriteMaterial | Se creaban materiales HideAndDontSave por objeto sin liberación explícita. Ahora se usa el material compartido del mismo shader. | Una vez por estación o luz creada, también al reconstruirlas | Sí |
| Building/BuildManager.cs, Building/KitchenFurniturePresentation.cs | OnDestroy, RefreshPrepBoard | Ya liberan el material de cuadrícula y los recortes del mesón. La textura del mesón es compartida. | Al construir o retirar mobiliario | No |
| Core/RestaurantBootstrap.cs | SpawnInitialExpansionSigns, SpawnExpansionSign | Se fabricaban sprites y texturas de reserva incluso cuando existía el gráfico solicitado. Ahora se crean solo si fallan todas las búsquedas. | Por cartel y estrella al generar expansiones | Sí |
| Core/RestaurantBootstrap.cs | CreatePixelSprite | Los recursos de reserva realmente utilizados pueden quedar asociados a varios consumidores. Sin propietario único comprobado para su destrucción. | Inicialización de respaldo | No |
| UI/MainMenu/MainMenuJuiceController.cs | LoadCozySprites, OnDestroy | Los paneles y botones generados por falta de recursos quedaban sin liberar. Se destruyen únicamente los pares generados. | Hasta seis por entrada al menú si faltan recursos | Sí |
| UI/TutorialTargetIndicator.cs | BuildIndicatorVisuals, OnDestroy | La flecha creada en ausencia del sprite quedaba sin liberar. Ahora se destruye junto con su textura. | Una por indicador si falta el recurso | Sí |

## Otros controles y riesgo residual

En inventario, tienda, recetario e introducción no se localizaron creaciones directas repetidas de los recursos investigados. No se encontraron asignaciones explícitas de RenderTexture o Mesh ni llamadas a InvokeRepeating en el alcance. Las rutinas de ambiente y transición del menú tienen parada al desactivar sus controladores. El destello del título pertenece al menú y se inicia una vez. No se identificó un crecimiento ilimitado claro de las cachés de catálogo. Se conservaron los registros de deduplicación y los datos de juego.

El álbum sigue mostrando capturas a resolución nativa. Se pidió a Unity descartar la copia legible de CPU tras la carga. Una imagen RGBA32 de 1920 × 1080 ocupa aproximadamente 7,9 MiB sin mipmaps. Con 50 imágenes de ese tamaño serían unos 396 MiB solo en píxeles. Es una estimación de memoria simultánea, no una medición. Limitar las imágenes visibles o generar miniaturas requiere validar la presentación y el desplazamiento en dispositivo.

## Verificación

`python Reports/Dispatch/precompila.py` terminó con 0 errores en Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android. La comprobación de espacios con `git diff --check` en los siete scripts no señaló errores. Queda pendiente medir en Android si el recuento de texturas y sprites vuelve al nivel inicial tras abrir, ampliar y cerrar repetidamente el álbum, incluido el cierre durante la carga.
