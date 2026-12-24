# Recuperación del guardado

## Resultado

La revisión del flujo de SaveManager confirmó que TryPreserveCorruptSave capturaba los errores de copia y el llamador seguía hasta CreateDefaultSave, que guarda inmediatamente. Si había espacio para el guardado nuevo pero la copia había fallado, podía perderse el original. La rotación posterior también podía sustituir un respaldo rechazado sin copia.

SaveManager ahora recuerda las copias pendientes en la instancia y reintenta antes de reemplazar el principal, incluso durante una migración. Si sigue fallando, conserva el principal y permite mantener la partida en memoria. Si falla la copia del respaldo, omite su rotación. Los indicadores se mantienen durante la sesión. Se conservaron los cambios previos del archivo.

## Cobertura EditMode

Assets/_Projet/Scripts/Core/Editor/RecuperacionGuardadoEditModeTests.cs contiene ocho casos.

- Principal truncado y texto inválido. Comprueba experiencia recuperada y conservación del respaldo al volver a guardar.
- Ambos dañados. Comprueba partida nueva, versión y copias .corrupt-* idénticas byte por byte.
- Temporal válido junto al principal y temporal incompleto con solo respaldo. Comprueba la prioridad de los archivos publicados.
- Versión 15 sin campos nuevos. Comprueba progreso, colección de objetivos y migración persistida con compresión activa.
- Temporal bloqueado con FileShare.None. Comprueba fallo, cambios pendientes, integridad de ambos archivos y reintento. Simula una IOException, sin llenar el disco.
- Principal bloqueado. Comprueba el reintento de la copia forense al liberarse el archivo.

Cada caso usa SetSaveFilePathForTests con un directorio único en Path.GetTempPath(), un GameObject inactivo y carga explícita. TearDown destruye el objeto, limpia la ruta, restaura los indicadores de memoria del editor y borra solo el directorio temporal del caso.

## Verificación

python Reports/Dispatch/precompila.py terminó con código 0. Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android dieron 0 errores cada uno. Se verificó la inclusión de la suite en Assembly-CSharp-Editor.rsp.

Por la restricción de no ejecutar Unity, los casos quedaron compilados y pendientes de ejecución. No se probó un teléfono físico ni agotamiento real del almacenamiento.
