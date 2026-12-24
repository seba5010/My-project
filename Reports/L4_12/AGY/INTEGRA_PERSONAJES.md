# Integración de personajes · 23 de diciembre de 2026

[Ver lámina de los siete personajes](lamina_integracion_personajes.png)

Los siete tienen habilitados jugador, ayudante y cliente. Los retratos de selección apuntan a las referencias de cuerpo entero de Friends, como en Conny. El reparto dinámico existente excluye al protagonista y al ayudante activo. Se conservaron los candidatos originales, los logotipos y los datos de partida.

## Verificación estática

Revisé las siete tiras y medí 1.792 poses con alfa superior a 50. La línea roja en Y 122 marca el límite inferior del apoyo en Y 121. Las seis hojas de chef de 512 × 2048 se copiaron sin cambios. Camilo y Seba apoyan en Y 120–121 y Sebas en 119–121, como sus hojas normales.

En las doce principales nuevas de 682 × 2048 extraje ventanas de 128 px en X 85, 256, 426 y 597 y bajé el apoyo de Y 119 a 121 sin reescalar. Las cuatro Extended se copiaron intactas. Comprobé 64 rectángulos por hoja, pivote inferior central, Point, 16 PPU y compresión desactivada en los sprites incorporados. Los saltos nuevos conservan Y 121, 111, 99 y 121 en las cuatro direcciones. Los clips y los conjuntos de Resources coinciden, incluido el intercambio previo de las poses 26 y 30 de Camilo que conserva su orientación.

Unity permaneció cerrado por instrucción del dueño. No ejecuté CharacterPipelineEditor ni CharacterExtendedAnimationImporter. Reproduje la salida serializada de Conny con referencias propias y comprobé GUID, fileID, enlaces y cobertura de los 448 clips de los siete personajes. Los 96 clips de chef de los tres existentes ya coincidían y se conservaron. Se regeneraron sus seis controladores manteniendo los GUID externos. Falta comprobar la importación, reproducción y selección en Unity.

## EditMode y registro compartido

En `Assets/_Projet/Scripts/Core/Editor/` actualicé los siguientes archivos.

- `CharacterExtendedAnimationImporter.cs` incorpora los cuatro identificadores.
- `CharacterExtendedAnimationEditModeTests.cs` contrasta el registro con los jugadores seleccionables y valida hojas y clips.
- `CharacterAndRestaurantVisualRegressionTests.cs` compara el tamaño del selector con el registro Extended para admitir altas simultáneas.
- `StreetClothesPlayerSelectionTests.cs` incluye los cuatro nuevos y simula la falta de uniforme en una copia. StreetClothesOnlyIds ya no existía.
- `FichasChefEditModeTests.cs` comprueba los tres roles, los dos uniformes y las rutas de los retratos.

Queda pendiente ejecutar estas cuatro suites y comprobar en PlayMode la exclusión del jugador y ayudante del grupo de clientes. No se modificaron escenas.

## Archivos por personaje

Las rutas de cada inventario parten de la raíz del proyecto. Incluyen los metadatos y excluyen los archivos sin diferencias de contenido.

### Camilo

[Tira QA](../../../Temp/QA_V2/camilo/qa_strip_camilo.png) · 19 archivos de proyecto.

<details><summary>Inventario de Camilo</summary>

```text
Assets/_Projet/Art/Animations/Characters/camilo/ChefBlack/camilo_ChefBlack_Controller.controller
Assets/_Projet/Art/Animations/Characters/camilo/ChefWhite/camilo_ChefWhite_Controller.controller
Assets/_Projet/Art/Characters/Friends/camilo/camilo_rbchef.png
Assets/_Projet/Art/Characters/Friends/camilo/camilo_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/camilo/camilo_rnchef.png
Assets/_Projet/Art/Characters/Friends/camilo/camilo_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/camilo/movimientos_rbchef.png
Assets/_Projet/Art/Characters/Friends/camilo/movimientos_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/camilo/movimientos_rnchef.png
Assets/_Projet/Art/Characters/Friends/camilo/movimientos_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/camilo/retrato_rbchef.png
Assets/_Projet/Art/Characters/Friends/camilo/retrato_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/camilo/retrato_rnchef.png
Assets/_Projet/Art/Characters/Friends/camilo/retrato_rnchef.png.meta
Assets/_Projet/Generated/CharacterSprites/camilo/movimientos_rbchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/camilo/movimientos_rbchef_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/camilo/movimientos_rnchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/camilo/movimientos_rnchef_reconstructed.png.meta
Assets/_Projet/Resources/Characters/camilo.asset
```

</details>

### Seba

[Tira QA](../../../Temp/QA_V2/seba/qa_strip_seba.png) · 19 archivos de proyecto.

<details><summary>Inventario de Seba</summary>

```text
Assets/_Projet/Art/Animations/Characters/seba/ChefBlack/seba_ChefBlack_Controller.controller
Assets/_Projet/Art/Animations/Characters/seba/ChefWhite/seba_ChefWhite_Controller.controller
Assets/_Projet/Art/Characters/Friends/seba/movimientos_rbchef.png
Assets/_Projet/Art/Characters/Friends/seba/movimientos_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/seba/movimientos_rnchef.png
Assets/_Projet/Art/Characters/Friends/seba/movimientos_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/seba/retrato_rbchef.png
Assets/_Projet/Art/Characters/Friends/seba/retrato_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/seba/retrato_rnchef.png
Assets/_Projet/Art/Characters/Friends/seba/retrato_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/seba/seba_rbchef.png
Assets/_Projet/Art/Characters/Friends/seba/seba_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/seba/seba_rnchef.png
Assets/_Projet/Art/Characters/Friends/seba/seba_rnchef.png.meta
Assets/_Projet/Generated/CharacterSprites/seba/movimientos_rbchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/seba/movimientos_rbchef_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/seba/movimientos_rnchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/seba/movimientos_rnchef_reconstructed.png.meta
Assets/_Projet/Resources/Characters/seba.asset
```

</details>

### Sebas

[Tira QA](../../../Temp/QA_V2/sebas/qa_strip_sebas.png) · 19 archivos de proyecto.

<details><summary>Inventario de Sebas</summary>

```text
Assets/_Projet/Art/Animations/Characters/sebas/ChefBlack/sebas_ChefBlack_Controller.controller
Assets/_Projet/Art/Animations/Characters/sebas/ChefWhite/sebas_ChefWhite_Controller.controller
Assets/_Projet/Art/Characters/Friends/sebas/movimientos_rbchef.png
Assets/_Projet/Art/Characters/Friends/sebas/movimientos_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/sebas/movimientos_rnchef.png
Assets/_Projet/Art/Characters/Friends/sebas/movimientos_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/sebas/retrato_rbchef.png
Assets/_Projet/Art/Characters/Friends/sebas/retrato_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/sebas/retrato_rnchef.png
Assets/_Projet/Art/Characters/Friends/sebas/retrato_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/sebas/sebas_rbchef.png
Assets/_Projet/Art/Characters/Friends/sebas/sebas_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/sebas/sebas_rnchef.png
Assets/_Projet/Art/Characters/Friends/sebas/sebas_rnchef.png.meta
Assets/_Projet/Generated/CharacterSprites/sebas/movimientos_rbchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/sebas/movimientos_rbchef_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/sebas/movimientos_rnchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/sebas/movimientos_rnchef_reconstructed.png.meta
Assets/_Projet/Resources/Characters/sebas.asset
```

</details>

### Gabriel

[Tira QA](../../../Temp/QA_V2/gabriel/qa_strip_gabriel.png) · 168 archivos de proyecto.

<details><summary>Inventario de Gabriel</summary>

```text
Assets/_Projet/Art/Animations/Characters/gabriel.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Pickup.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Think.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/gabriel_ChefBlack_Controller.controller
Assets/_Projet/Art/Animations/Characters/gabriel/ChefBlack/gabriel_ChefBlack_Controller.controller.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Pickup.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Think.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/gabriel_ChefWhite_Controller.controller
Assets/_Projet/Art/Animations/Characters/gabriel/ChefWhite/gabriel_ChefWhite_Controller.controller.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Pickup.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Think.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/gabriel_Normal_Controller.controller
Assets/_Projet/Art/Animations/Characters/gabriel/Normal/gabriel_Normal_Controller.controller.meta
Assets/_Projet/Art/Characters/Friends/gabriel.meta
Assets/_Projet/Art/Characters/Friends/gabriel/gabriel_rbchef.png
Assets/_Projet/Art/Characters/Friends/gabriel/gabriel_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/gabriel/gabriel_rnchef.png
Assets/_Projet/Art/Characters/Friends/gabriel/gabriel_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/gabriel/gabriel_rnormal.png
Assets/_Projet/Art/Characters/Friends/gabriel/gabriel_rnormal.png.meta
Assets/_Projet/Art/Characters/Friends/gabriel/movimientos_rbchef.png
Assets/_Projet/Art/Characters/Friends/gabriel/movimientos_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/gabriel/movimientos_rnchef.png
Assets/_Projet/Art/Characters/Friends/gabriel/movimientos_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/gabriel/movimientos_rnormal.png
Assets/_Projet/Art/Characters/Friends/gabriel/movimientos_rnormal.png.meta
Assets/_Projet/Generated/CharacterProfiles/gabriel_sprite_profile.asset
Assets/_Projet/Generated/CharacterProfiles/gabriel_sprite_profile.asset.meta
Assets/_Projet/Generated/CharacterSprites/gabriel.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_eat_down.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_eat_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_eat_left.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_eat_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_eat_right.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_eat_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_eat_up.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_eat_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_jump_down.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_jump_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_jump_left.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_jump_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_jump_right.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_jump_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_jump_up.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_jump_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_sit_down.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_sit_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_sit_left.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_sit_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_sit_right.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_sit_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_sit_up.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_sit_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_talk_down.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_talk_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_talk_left.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_talk_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_talk_right.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_talk_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_talk_up.anim
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/Animations/gabriel_talk_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/movimientos_extended_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/gabriel/Extended/movimientos_extended_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/movimientos_rbchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/gabriel/movimientos_rbchef_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/movimientos_rnchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/gabriel/movimientos_rnchef_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/gabriel/movimientos_rnormal_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/gabriel/movimientos_rnormal_reconstructed.png.meta
Assets/_Projet/Resources/CharacterExtendedAnimations/gabriel.asset
Assets/_Projet/Resources/CharacterExtendedAnimations/gabriel.asset.meta
Assets/_Projet/Resources/Characters/gabriel.asset
Assets/_Projet/Resources/Characters/gabriel.asset.meta
```

</details>

### Jerry

[Tira QA](../../../Temp/QA_V2/jerry/qa_strip_jerry.png) · 168 archivos de proyecto.

<details><summary>Inventario de Jerry</summary>

```text
Assets/_Projet/Art/Animations/Characters/jerry.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Pickup.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Think.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/jerry_ChefBlack_Controller.controller
Assets/_Projet/Art/Animations/Characters/jerry/ChefBlack/jerry_ChefBlack_Controller.controller.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Pickup.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Think.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/jerry_ChefWhite_Controller.controller
Assets/_Projet/Art/Animations/Characters/jerry/ChefWhite/jerry_ChefWhite_Controller.controller.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Pickup.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Think.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/jerry/Normal/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/jerry/Normal/jerry_Normal_Controller.controller
Assets/_Projet/Art/Animations/Characters/jerry/Normal/jerry_Normal_Controller.controller.meta
Assets/_Projet/Art/Characters/Friends/jerry.meta
Assets/_Projet/Art/Characters/Friends/jerry/jerry_rbchef.png
Assets/_Projet/Art/Characters/Friends/jerry/jerry_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/jerry/jerry_rnchef.png
Assets/_Projet/Art/Characters/Friends/jerry/jerry_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/jerry/jerry_rnormal.png
Assets/_Projet/Art/Characters/Friends/jerry/jerry_rnormal.png.meta
Assets/_Projet/Art/Characters/Friends/jerry/movimientos_rbchef.png
Assets/_Projet/Art/Characters/Friends/jerry/movimientos_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/jerry/movimientos_rnchef.png
Assets/_Projet/Art/Characters/Friends/jerry/movimientos_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/jerry/movimientos_rnormal.png
Assets/_Projet/Art/Characters/Friends/jerry/movimientos_rnormal.png.meta
Assets/_Projet/Generated/CharacterProfiles/jerry_sprite_profile.asset
Assets/_Projet/Generated/CharacterProfiles/jerry_sprite_profile.asset.meta
Assets/_Projet/Generated/CharacterSprites/jerry.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_eat_down.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_eat_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_eat_left.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_eat_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_eat_right.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_eat_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_eat_up.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_eat_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_jump_down.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_jump_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_jump_left.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_jump_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_jump_right.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_jump_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_jump_up.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_jump_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_sit_down.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_sit_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_sit_left.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_sit_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_sit_right.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_sit_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_sit_up.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_sit_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_talk_down.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_talk_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_talk_left.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_talk_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_talk_right.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_talk_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_talk_up.anim
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/Animations/jerry_talk_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/movimientos_extended_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/jerry/Extended/movimientos_extended_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/jerry/movimientos_rbchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/jerry/movimientos_rbchef_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/jerry/movimientos_rnchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/jerry/movimientos_rnchef_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/jerry/movimientos_rnormal_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/jerry/movimientos_rnormal_reconstructed.png.meta
Assets/_Projet/Resources/CharacterExtendedAnimations/jerry.asset
Assets/_Projet/Resources/CharacterExtendedAnimations/jerry.asset.meta
Assets/_Projet/Resources/Characters/jerry.asset
Assets/_Projet/Resources/Characters/jerry.asset.meta
```

</details>

### Luis

[Tira QA](../../../Temp/QA_V2/luis/qa_strip_luis.png) · 168 archivos de proyecto.

<details><summary>Inventario de Luis</summary>

```text
Assets/_Projet/Art/Animations/Characters/luis.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Pickup.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Think.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/luis_ChefBlack_Controller.controller
Assets/_Projet/Art/Animations/Characters/luis/ChefBlack/luis_ChefBlack_Controller.controller.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Pickup.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Think.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/luis_ChefWhite_Controller.controller
Assets/_Projet/Art/Animations/Characters/luis/ChefWhite/luis_ChefWhite_Controller.controller.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Pickup.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Think.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/luis/Normal/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis/Normal/luis_Normal_Controller.controller
Assets/_Projet/Art/Animations/Characters/luis/Normal/luis_Normal_Controller.controller.meta
Assets/_Projet/Art/Characters/Friends/luis.meta
Assets/_Projet/Art/Characters/Friends/luis/luis_rbchef.png
Assets/_Projet/Art/Characters/Friends/luis/luis_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/luis/luis_rnchef.png
Assets/_Projet/Art/Characters/Friends/luis/luis_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/luis/luis_rnormal.png
Assets/_Projet/Art/Characters/Friends/luis/luis_rnormal.png.meta
Assets/_Projet/Art/Characters/Friends/luis/movimientos_rbchef.png
Assets/_Projet/Art/Characters/Friends/luis/movimientos_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/luis/movimientos_rnchef.png
Assets/_Projet/Art/Characters/Friends/luis/movimientos_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/luis/movimientos_rnormal.png
Assets/_Projet/Art/Characters/Friends/luis/movimientos_rnormal.png.meta
Assets/_Projet/Generated/CharacterProfiles/luis_sprite_profile.asset
Assets/_Projet/Generated/CharacterProfiles/luis_sprite_profile.asset.meta
Assets/_Projet/Generated/CharacterSprites/luis.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_eat_down.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_eat_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_eat_left.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_eat_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_eat_right.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_eat_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_eat_up.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_eat_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_jump_down.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_jump_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_jump_left.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_jump_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_jump_right.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_jump_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_jump_up.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_jump_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_sit_down.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_sit_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_sit_left.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_sit_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_sit_right.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_sit_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_sit_up.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_sit_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_talk_down.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_talk_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_talk_left.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_talk_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_talk_right.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_talk_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_talk_up.anim
Assets/_Projet/Generated/CharacterSprites/luis/Extended/Animations/luis_talk_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis/Extended/movimientos_extended_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/luis/Extended/movimientos_extended_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/luis/movimientos_rbchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/luis/movimientos_rbchef_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/luis/movimientos_rnchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/luis/movimientos_rnchef_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/luis/movimientos_rnormal_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/luis/movimientos_rnormal_reconstructed.png.meta
Assets/_Projet/Resources/CharacterExtendedAnimations/luis.asset
Assets/_Projet/Resources/CharacterExtendedAnimations/luis.asset.meta
Assets/_Projet/Resources/Characters/luis.asset
Assets/_Projet/Resources/Characters/luis.asset.meta
```

</details>

### Luis Óscar

[Tira QA](../../../Temp/QA_V2/luis_oscar/qa_strip_luis_oscar.png) · 168 archivos de proyecto.

<details><summary>Inventario de Luis Óscar</summary>

```text
Assets/_Projet/Art/Animations/Characters/luis_oscar.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Pickup.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Think.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/luis_oscar_ChefBlack_Controller.controller
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefBlack/luis_oscar_ChefBlack_Controller.controller.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Pickup.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Think.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/luis_oscar_ChefWhite_Controller.controller
Assets/_Projet/Art/Animations/Characters/luis_oscar/ChefWhite/luis_oscar_ChefWhite_Controller.controller.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Pickup.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Think.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/luis_oscar_Normal_Controller.controller
Assets/_Projet/Art/Animations/Characters/luis_oscar/Normal/luis_oscar_Normal_Controller.controller.meta
Assets/_Projet/Art/Characters/Friends/luis_oscar.meta
Assets/_Projet/Art/Characters/Friends/luis_oscar/luis_oscar_rbchef.png
Assets/_Projet/Art/Characters/Friends/luis_oscar/luis_oscar_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/luis_oscar/luis_oscar_rnchef.png
Assets/_Projet/Art/Characters/Friends/luis_oscar/luis_oscar_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/luis_oscar/luis_oscar_rnormal.png
Assets/_Projet/Art/Characters/Friends/luis_oscar/luis_oscar_rnormal.png.meta
Assets/_Projet/Art/Characters/Friends/luis_oscar/movimientos_rbchef.png
Assets/_Projet/Art/Characters/Friends/luis_oscar/movimientos_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/luis_oscar/movimientos_rnchef.png
Assets/_Projet/Art/Characters/Friends/luis_oscar/movimientos_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/luis_oscar/movimientos_rnormal.png
Assets/_Projet/Art/Characters/Friends/luis_oscar/movimientos_rnormal.png.meta
Assets/_Projet/Generated/CharacterProfiles/luis_oscar_sprite_profile.asset
Assets/_Projet/Generated/CharacterProfiles/luis_oscar_sprite_profile.asset.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_eat_down.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_eat_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_eat_left.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_eat_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_eat_right.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_eat_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_eat_up.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_eat_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_jump_down.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_jump_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_jump_left.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_jump_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_jump_right.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_jump_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_jump_up.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_jump_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_sit_down.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_sit_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_sit_left.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_sit_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_sit_right.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_sit_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_sit_up.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_sit_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_talk_down.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_talk_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_talk_left.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_talk_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_talk_right.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_talk_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_talk_up.anim
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/Animations/luis_oscar_talk_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/movimientos_extended_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/luis_oscar/Extended/movimientos_extended_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/movimientos_rbchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/luis_oscar/movimientos_rbchef_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/movimientos_rnchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/luis_oscar/movimientos_rnchef_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/luis_oscar/movimientos_rnormal_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/luis_oscar/movimientos_rnormal_reconstructed.png.meta
Assets/_Projet/Resources/CharacterExtendedAnimations/luis_oscar.asset
Assets/_Projet/Resources/CharacterExtendedAnimations/luis_oscar.asset.meta
Assets/_Projet/Resources/Characters/luis_oscar.asset
Assets/_Projet/Resources/Characters/luis_oscar.asset.meta
```

</details>
