# Encargo 298: bajar la memoria en el celular
Base: Reports/L4_12/MEMORIA_296.md. Correccion medida en el APK de hoy: Atlas_Characters ocupa 270 MB sin comprimir (no 970), Atlas_Furniture 56 MB, texturas totales 1,7 GB; cada lamina de Characters/Pelea 9,4 MB (el doble en memoria si isReadable=1).
Permiso para este encargo: cambiar SOLO el campo isReadable (1 -> 0) en .meta de Resources/Characters/Pelea, Resources/Interiores, Art/Characters, hojas Generated/CharacterSprites y Resources/Exterior, y loadType/compressionFormat de audio en Resources/Music/VS. Nada mas de cada .meta (guid, PPU, filtro, compresion y sprites identicos: compruebalo con un script que compare campo a campo). Comida, memorial y Torre Bauer no se tocan. Los PNG no se tocan.

1. Atlas_Characters: deja la lista packables vacia (sin borrar el archivo ni su .meta) y ajusta SpriteAtlasSetupEditor y las pruebas para que no la vuelva a llenar. Muebles: igual, solo si no rompe pruebas que exijan el atlas; si no, dejalo y dilo.
2. Personajes: que el menu, peatones, tienda, clientes, ayudante y la seleccion elijan primero los ids desde el indice (character_index.json / CharacterCatalog) y carguen la hoja solo de los que van a salir. La pantalla de seleccion usa retratos; carga la hoja solo del elegido. No cambies que personajes pueden salir ni sus probabilidades.
3. Al cambiar de escena, al salir de un local y al cerrar el VS: vaciar las caches de sprites (CharacterCatalog, V8RuntimeSupport, DialogueManager, CookStationUI, Junta3Chef.Cargadas, VsPiezas, VehiculoCiudad, InteriorPersonal) y llamar una sola vez Resources.UnloadUnusedAssets, sin tirones visibles (durante el fundido o la carga). Nada en uso puede quedar en blanco.
4. isReadable 0 en los grupos de arriba. Revisa que ningun codigo de juego lea pixeles de ellos ni use Sprite.Create con malla Tight, y que PixelArtAssetPostprocessor no lo reactive.
5. Musica del VS en Streaming (como la del restaurante). Los empalmes y el volumen deben seguir igual (MusicaVs).
6. Utensilios de cocina (KitchenToolSO, 15 imagenes de ~1254 px): cargar solo el pedido.
Pruebas nuevas: elegir ids sin cargar hojas; caches vacias tras el cambio; atlas de personajes vacio; metas sin mas cambios que los permitidos.
Otro agente trabaja en MOVIL_295 (red, Qa*, menu principal, VendorSchedule, textos): no toques sus archivos.
Informe: Reports/L4_12/MEMORIA_298.md con ahorro esperado por punto (calculado, dilo asi).
