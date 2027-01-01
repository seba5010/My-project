# Encargo 296: por que el juego usa tanta memoria en el celular (SOLO INVESTIGAR, no cambies nada)
Medido en Android (version de prueba, ARM64): menu 1,4 GB (graficos 1,0 GB), ciudad 1,6 GB (graficos 1,07 GB), restaurante 2,5 GB. Meta: menu < 500 MB, restaurante y ciudad < 900 MB. APK 555 MB.
Averigua con numeros, leyendo codigo, .meta y tamano real de los PNG/audio (Python con PIL, acotado por carpetas):
1. Que se carga en el arranque y en 02_Restaurant: Resources.LoadAll, atlas, hojas de personajes (512x2048 y laminas de pelea 1280x1920), interiores, fondos, comida, musica. Suma ancho*alto*4 (x1,33 si hay mipmaps, x2 si isReadable) por grupo.
2. Quien retiene referencias (estaticos, diccionarios, SO con todos los sprites, CharacterDatabase, cache de Resources) y nunca llama a Resources.UnloadUnusedAssets.
3. AudioClips: loadType / compressionFormat; musica en DecompressOnLoad.
4. RenderTexture, luces 2D (Renderer2D.asset), MSAA, camaras duplicadas.
5. Escena 02_Restaurant: referencias directas a arte pesado.
Entrega una tabla con las 15 causas mas grandes (MB, archivo o codigo que lo provoca), y un plan en orden de ahorro/riesgo. Recuerda: los sprites son pixel art, Compression=None y Point son regla del dueno; propon descarga por necesidad, isReadable off, sin mipmaps y soltar lo no usado antes que comprimir. Distingue lo medido de lo supuesto.
Informe: Reports/L4_12/MEMORIA_296.md
