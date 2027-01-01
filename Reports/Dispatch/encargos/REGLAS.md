# Reglas para cualquier agente (Villa del Chef, Unity 6000.6.2f1)
- Proyecto: D:\escritorio\juego creado\My project (rama main). Lee AGENTS.md (secciones que toquen tu tarea).
- PROHIBIDO: git (ningun comando que escriba), borrar archivos, instalar paquetes, abrir Unity, usar adb o el telefono, matar procesos.
- PROHIBIDO tocar: QuestSO.cs, SaveData.cs, SaveManager.cs, formato de villadelchef_save.json, formulas de economia, arte protegido (comida lotes 01-08, memorial Mistral, Torre Bauer), ProjectSettings, .meta existentes, SpotifyRemoteBridge.cs.
- Consola permitida solo para: buscar y leer archivos, Python D:\Python310\python.exe, y compilar con
  /d/Python310/python.exe Reports/Dispatch/precompila.py  (tiene que decir 4 veces ": 0 errores"). El proyecto debe quedar compilando siempre.
- Conserva el fin de linea (CRLF o LF) de cada archivo. No hagas busquedas sin acotar sobre Assets (es enorme): usa Assets/_Projet/Scripts.
- Trampas de Unity: un MonoBehaviour vive en un archivo con su mismo nombre; GetInstanceID() da error; OnEnable no se llama en pruebas EditMode; nada de emojis en textos (la fuente no los tiene).
- Textos del juego en espanol de Chile, cortos y claros, con tildes. Letra minima 14-16.
- Estilo visual: marcos de madera, sprites de Resources/UI que ya existan; nada de rectangulos planos de color.
- Cada arreglo lleva su prueba EditMode nueva en Assets/_Projet/Scripts/Core/Editor.
- Al terminar: informe corto (que cambiaste por archivo, que no pudiste comprobar) en la ruta que diga tu encargo.
