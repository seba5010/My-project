# Integración de Reinaldo

23 de diciembre de 2026 · [Lámina](lamina_reinaldo.png) · [Tira QA](../../../Temp/QA_V2/reinaldo/qa_strip_reinaldo.png)

## Resultado

Reinaldo queda registrado en Resources/Characters con ID reinaldo, retrato de calle, tres vistas previas, tres controladores y las tres opciones habilitadas para protagonista, ayudante y cliente. El elenco se descubre con Resources.LoadAll<CharacterSO>("Characters"). La exclusión de los roles ocupados sigue a cargo del sistema existente.

Por la prohibición de ejecutar Unity, no corrí CharacterPipelineEditor.BuildOutfitAnimator ni CharacterExtendedAnimationImporter. Repliqué fuera del editor su salida serializada de Conny con GUID propios. La importación, reproducción y selección en juego quedan sin verificar.

## Arte y comprobaciones estáticas

Copié los siete PNG originales sin alterar los logos ni la carpeta candidata. En Friends están las referencias y las tres fuentes de 682 × 2048. En Generated recorté las columnas desde X 21, 192, 362 y 533 sin reescalar. El histograma alfa conserva todos los píxeles visibles. Revisé la tira y la lámina en vista reducida. Sin cortes detectados.

Las 192 poses principales tienen apoyo Y 119 con alfa superior a 50. La guía roja está en Y 121 según la guía de ingesta. Extended tiene 56 apoyos en 121 y ocho fases aéreas en 111 o 99. Cada salto sigue 121, 111, 99, 121. Las cuatro hojas finales son de 512 × 2048, con 64 rectángulos de 128 × 128, pivote inferior central, 16 PPU, Point y sin compresión.

Verifiqué 88 GUID locales, las referencias a subassets y la secuencia de cuatro sprites de cada uno de los 64 clips. Normal, ChefBlack (rnchef) y ChefWhite (rbchef) tienen 16 clips cada uno. Resources/CharacterExtendedAnimations/reinaldo.asset enlaza 64 sprites y 16 clips, incluidos los cuatro saltos.

## Archivos compartidos y EditMode

- Assets/_Projet/Scripts/Core/Editor/CharacterExtendedAnimationImporter.cs recibió una línea con el ID para futuras importaciones.
- Assets/_Projet/Scripts/Core/Editor/StreetClothesPlayerSelectionTests.cs recibió una línea TestCase para CharacterWithChefOutfit_KeepsStandardConfirmation. Al consolidar el elenco, incorporar también reinaldo en FriendIds y actualizar su longitud fija de 29.
- CharacterExtendedAnimationEditModeTests.AllExtendedSheets_HaveCanonicalImportSettingsAnd64Sprites espera 29 y fallará con el elenco ampliado. Actualizar el conteo al consolidar las altas simultáneas. No modifiqué esa aserción por el límite de inserciones. Ejecutar también AllExtendedSets_Expose64FramesAnd16FourFrameClips, CastCustomerEligibilityEditModeTests y SocialCastIntegrationTest. Verificar que Reinaldo quede excluido como cliente cuando ocupe uno de los otros dos roles.

## Archivos creados

Además de este informe y la lámina en Reports/L4_12/AGY, Temp/QA_V2/reinaldo contiene qa.py, build.py, files.txt, rnormal.png, rnchef.png, rbchef.png, extended.png, vista.png, plate.png y qa_strip_reinaldo.png.

Los 168 archivos de Unity se detallan a continuación.

~~~text
Assets/_Projet/Art/Animations/Characters/reinaldo.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Pickup.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Think.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/reinaldo_ChefBlack_Controller.controller
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefBlack/reinaldo_ChefBlack_Controller.controller.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Pickup.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Think.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/reinaldo_ChefWhite_Controller.controller
Assets/_Projet/Art/Animations/Characters/reinaldo/ChefWhite/reinaldo_ChefWhite_Controller.controller.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Carry_Serve.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Carry_Serve.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Celebrate.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Celebrate.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Cook_Down.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Cook_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Cook_Left.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Cook_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Cook_Right.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Cook_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Cook_Up.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Cook_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Idle_Down.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Idle_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Idle_Left.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Idle_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Idle_Right.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Idle_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Idle_Up.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Idle_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Pickup.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Pickup.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Think.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Think.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Walk_Down.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Walk_Down.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Walk_Left.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Walk_Left.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Walk_Right.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Walk_Right.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Walk_Up.anim
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/Walk_Up.anim.meta
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/reinaldo_Normal_Controller.controller
Assets/_Projet/Art/Animations/Characters/reinaldo/Normal/reinaldo_Normal_Controller.controller.meta
Assets/_Projet/Art/Characters/Friends/reinaldo.meta
Assets/_Projet/Art/Characters/Friends/reinaldo/movimientos_rbchef.png
Assets/_Projet/Art/Characters/Friends/reinaldo/movimientos_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/reinaldo/movimientos_rnchef.png
Assets/_Projet/Art/Characters/Friends/reinaldo/movimientos_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/reinaldo/movimientos_rnormal.png
Assets/_Projet/Art/Characters/Friends/reinaldo/movimientos_rnormal.png.meta
Assets/_Projet/Art/Characters/Friends/reinaldo/reinaldo_rbchef.png
Assets/_Projet/Art/Characters/Friends/reinaldo/reinaldo_rbchef.png.meta
Assets/_Projet/Art/Characters/Friends/reinaldo/reinaldo_rnchef.png
Assets/_Projet/Art/Characters/Friends/reinaldo/reinaldo_rnchef.png.meta
Assets/_Projet/Art/Characters/Friends/reinaldo/reinaldo_rnormal.png
Assets/_Projet/Art/Characters/Friends/reinaldo/reinaldo_rnormal.png.meta
Assets/_Projet/Generated/CharacterProfiles/reinaldo_sprite_profile.asset
Assets/_Projet/Generated/CharacterProfiles/reinaldo_sprite_profile.asset.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_eat_down.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_eat_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_eat_left.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_eat_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_eat_right.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_eat_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_eat_up.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_eat_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_jump_down.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_jump_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_jump_left.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_jump_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_jump_right.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_jump_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_jump_up.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_jump_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_sit_down.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_sit_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_sit_left.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_sit_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_sit_right.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_sit_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_sit_up.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_sit_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_talk_down.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_talk_down.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_talk_left.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_talk_left.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_talk_right.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_talk_right.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_talk_up.anim
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/Animations/reinaldo_talk_up.anim.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/movimientos_extended_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/reinaldo/Extended/movimientos_extended_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/movimientos_rbchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/reinaldo/movimientos_rbchef_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/movimientos_rnchef_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/reinaldo/movimientos_rnchef_reconstructed.png.meta
Assets/_Projet/Generated/CharacterSprites/reinaldo/movimientos_rnormal_reconstructed.png
Assets/_Projet/Generated/CharacterSprites/reinaldo/movimientos_rnormal_reconstructed.png.meta
Assets/_Projet/Resources/CharacterExtendedAnimations/reinaldo.asset
Assets/_Projet/Resources/CharacterExtendedAnimations/reinaldo.asset.meta
Assets/_Projet/Resources/Characters/reinaldo.asset
Assets/_Projet/Resources/Characters/reinaldo.asset.meta
~~~
