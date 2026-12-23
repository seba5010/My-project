# Legibilidad del teléfono · R28 y R27
Revisión estática de los 10 archivos Assets/_Projet/Scripts/UI/PhoneUIController*.cs, sin ejecutar Unity.
En las referencias, Base = PhoneUIController.cs y X = PhoneUIController.X.cs. Líneas de creación salvo indicación.

## P1 · R28 y contraste
- Base 2114–2122 · item.ingredientName · fontSize 15 pt, Best Fit permite 11–15 pt si falta espacio.
- Ningún fontSize inicial inferior a 14 pt. AddLabel y AddFullText imponen ≥15 pt (Base 3499, 3520).
- Mapa 364,375 · item.label blanco sobre ocre activo, contraste aproximado 2,6:1 antes de efectos. Revisar también 509,516 (IR).
- Base 2783,3401 · alto solicitado de 14 para texto ≥15 con truncado vertical. Posible recorte.

## P1 · R27 · Image blanca habilitada si falta el recurso
ApplySprite (Base 3718–3730) solo aplica el color si falta el sprite. No desactiva la Image nueva.
- Base 2746 · AvContact del chat y Base 3028 · Avatar del directorio si GetContactAvatar agota sus alternativas.
- Base 3130 · ChefAvatar si tampoco hay retrato ni avatarChef.
- RecipeBook 53 · BookCoverArt sin iconRecipeBook.
- RecipeBook 122 · RecipeIcon sin plato ni icono o, bloqueada, sin bookLocked ni bookFragment.
- RecipeBook 235 · DishOrMystery sin plato ni icono o, desconocida, sin bookLocked.
- RecipeBook 348 · IngredientArt sin ingredient.icon.
- BookMockup 129 · DynamicDishArt sin finishedDishSprite ni recipe.icon.

## P2 · R27 · Fondos blancos y controles, sin indicio de icono perdido
- MusicUnified 258–259 y 311–313 · deslizador y fondo de entrada blancos, siempre sin sprite.
- Base 2061,2160,3674 · producto sin seleccionar, entrega inactiva y entrada de chat si falta cardSprite.
- Base 3471 · AddCard sin sprite personalizado ni cardSprite usa CardBgLight blanco al 98 % por defecto.
- RecipeBook 221 → Base 3471 · RecipePagePaper blanco si faltan bookPaper y cardSprite.

## P3 · R28 · 21 tamaños solicitados inferiores a 14 pt, todos elevados a ≥15 pt
- Base 2085 «Tienes: {stock}» 11 · 2098 «❄️» 11 · 2152 «✓ Seleccionado» o «+ Seleccionar» 13.
- Base 2783 «+ {threadMsgs.Count - 12} más» 12 · 2817 «{threadMsgs.Count} mensajes» 12.
- Base 3045 «{role} · {location}» 13 · 3144 «Nv.{level}» 11 · 3164 activeChefTitle 13.
- Base 3165 «Vicuña · Valle de Elqui, Chile» 11 · 3166 «Restaurante Nivel {level}  ({currExp}/{reqExp} XP)» 11.
- Base 3183 «Viste a tu chef para atender la casona:» 11.
- Base 3302 «Bajo el cielo más limpio del mundo, cada sabor cuenta la historia del Elqui.» 12.
- Base 3304 «— Casona Gastronómica de Vicuña» 11 · 3401 label 11 · 3429 title 12.
- Mapa 159 _selectedPoiSummary 13 · 375 item.label 12 · 428 tag 11.
- Mapa 499 «{store.specialty} · ~{dist:0}m | 06:00-20:30» 12 · 516 «EN RUTA» o «IR» 13.
- Multijugador 94 desc 13.

## P3 · Otras Image habilitadas sin sprite, coloreadas o transparentes
Sin sprite por diseño, sin cuadro blanco opaco.
- Base 823,885,912,922,1705 · sombra, insignias, muesca y pantalla.
- Apps 664,672,681,695 · zona táctil blanca al 1 %, pista, relleno y tirador.
- BookMockup 157 · relleno. Missions 417,425,503,719,727 · barras e insignia.
- Mapa 416,463 · etiqueta y zoom.
- MusicUnified 157,176,228,236,245,466 · botones, zona táctil blanca al 1,5 %, pista, relleno y máscara.

Si falla la carga del sprite, queda el color de fondo.
- Base 833,901,971,1655 · pestaña, marco, aviso y aplicación.
- Base 3120,3141,3362,3371,3386,3471 · marco, nivel, progreso, estadísticas y tarjetas con tinte.
- Apps 125,201,721 · caja, fondo de avatar y botón. BookMockup 118 · papel.
- Mapa 94,361,382,506 · pestaña, filtro, marcador rojo y guía.
- Milagros 216 · botón. Missions 482 · pestaña. Multijugador 101 · botón. MusicUnified 141 · fila.

## Aplicado

- R27 · `ApplyIconSprite` conserva las alternativas de cada recurso. Si faltan todas, limpia el sprite y deshabilita solo la `Image`. El objeto conserva su espacio y la imagen se reactiva al recibir un sprite válido. Se aplicó a AvContact, Avatar del directorio, ChefAvatar, BookCoverArt, RecipeIcon, DishOrMystery, IngredientArt y DynamicDishArt. Los fondos y controles conservan `ApplySprite`.
- Mapa · El filtro activo y «IR» usan ocre oscuro RGB (0,62 / 0,35 / 0,08) con texto blanco. El contraste calculado sobre el tinte base es 5,38:1 antes de aplicar la textura y los efectos del botón. «EN RUTA» conserva el verde.
- R28 · El contador de mensajes adicionales y las etiquetas de estadísticas pasan de 14 a 22 px de alto mínimo y preferido. La cabecera del chat reserva 108 px cuando incluye el contador. Se conservan los textos, tamaños de fuente y el Best Fit de la tienda.
- Verificación · Se añadió la prueba EditMode `PhoneIconSpriteEditModeTests.ApplyIconSprite_MissingSpriteKeepsLayoutAndCanBeRestored`. Roslyn compiló el juego y la prueba nueva. La compilación completa del editor detectó diez errores en `Qc07Qc04ServiceAndChairEditModeTests.cs` y `RuntimeLifecycleEditModeTests.cs`. Al excluir únicamente esos dos archivos en la comprobación temporal, el editor compiló. Quedan pendientes la ejecución de la prueba y la revisión visual en Unity.
