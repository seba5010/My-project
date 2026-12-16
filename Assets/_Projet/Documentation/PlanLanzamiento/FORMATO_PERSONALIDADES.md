# D19 · Formato de personalidades del elenco Friends

## Propósito y procedencia

`PersonalityDatabase` permite que el propietario incorpore, de forma manual y explícita, las personalidades de personajes basadas en chats filtrados de amigos reales que aceptaron participar. **Ningún agente debe inventar, inferir o completar frases, gustos o rasgos de una persona real.** Tampoco deben incorporarse conversaciones completas, datos privados ni texto de terceros que no haya autorizado su uso.

Los archivos reales se colocan en `Assets/_Projet/Resources/Personalities/`, uno por personaje, con extensión `.json` y codificación UTF-8. El ejemplo de este documento es completamente ficticio y no se instala como dataset del juego.

## Contrato JSON

Cada archivo contiene **un objeto JSON raíz** (no un array de perfiles). El nombre recomendado del archivo es `<id>.json`, aunque el cargador utiliza el campo `id` como identidad y no el nombre del archivo.

| Campo | Tipo | Uso |
|---|---|---|
| `id` | string | Obligatorio. Debe ser exactamente el mismo `CharacterSO.characterID`; la búsqueda no distingue mayúsculas/minúsculas. |
| `estilo` | string | Descripción editorial del estilo de comunicación. Es metadato; no genera texto automáticamente. |
| `muletillas` | string[] | Muletillas autorizadas por el propietario. Se cargan como metadatos y no se insertan automáticamente en otras frases. |
| `saludo` | string[] | Llegada o saludo genérico del cliente. |
| `pedido` | string[] | Frases al realizar un pedido genérico. |
| `comida_rica` | string[] | Reacción positiva al ser servido o disfrutar la comida. |
| `comida_mala` | string[] | Reacción negativa a la comida, cuando exista un evento de juego apropiado. |
| `espera_larga` | string[] | Comentarios durante los avisos genéricos de espera. |
| `enojo` | string[] | Abandono o enfado genérico del cliente. |
| `despedida` | string[] | Despedida genérica del cliente. |
| `propina` | string[] | Comentario asociado a una propina, cuando se presenta ese evento. |
| `como_ayudante` | string[] | Voz del ayudante en sus burbujas genéricas, si están habilitadas. |
| `telefono_chat` | string[] | Saludos predeterminados del contacto en Chat Social. No altera mensajes del jugador ni el historial guardado. |
| `musica_gusta` | string[] | Reacción positiva existente a Radio Elqui/música del restaurante. |
| `musica_no_gusta` | string[] | Reacción negativa disponible para un futuro evento real; D19 no inventa una reacción que hoy no existe. |
| `gustos_comida` | string[] | Preferencias editoriales; se recomienda usar IDs de recetas cuando corresponda. |
| `generos_musica` | string[] | Géneros declarados por el propietario; la comparación de gustos del juego es insensible a mayúsculas. |

Todos los campos de listas son opcionales. Se admiten listas vacías o ausentes para completar el dataset por etapas. Las entradas vacías se descartan y los textos duplicados dentro de una misma lista se conservan una sola vez. Si falta el personaje, el contexto o todas sus líneas válidas, `GetLine` devuelve la frase genérica recibida por el punto de llamada.

En las frases de cliente procesadas por `CustomerOrderDialoguePresenter` se pueden usar los marcadores `{recipeName}` y `{recipeID}`; se sustituyen por la receta actual con el mismo saneamiento del catálogo existente.

## EJEMPLO — datos 100 % ficticios, no pertenecen a una persona real

```json
{
  "id": "ejemplo_personaje_ficticio",
  "estilo": "EJEMPLO: personaje inventado, cordial y breve.",
  "muletillas": [
    "EJEMPLO: ya veo",
    "EJEMPLO: suena bien"
  ],
  "saludo": [
    "EJEMPLO: Hola, qué gusto llegar hasta aquí.",
    "EJEMPLO: Buenas, vine a conocer el restaurante."
  ],
  "pedido": [
    "EJEMPLO: Me gustaría probar {recipeName}, por favor."
  ],
  "comida_rica": [
    "EJEMPLO: Este plato quedó delicioso."
  ],
  "comida_mala": [
    "EJEMPLO: Esta preparación no quedó como esperaba."
  ],
  "espera_larga": [
    "EJEMPLO: ¿Sabes cuánto falta para el pedido?"
  ],
  "enojo": [
    "EJEMPLO: La espera fue demasiado larga; me retiro."
  ],
  "despedida": [
    "EJEMPLO: Gracias por todo, nos vemos pronto."
  ],
  "propina": [
    "EJEMPLO: Dejo una propina por la atención."
  ],
  "como_ayudante": [
    "EJEMPLO: Chef, revisemos los suministros antes de seguir."
  ],
  "telefono_chat": [
    "EJEMPLO: Hola chef, te escribo desde este chat ficticio."
  ],
  "musica_gusta": [
    "EJEMPLO: Esta canción me alegra la visita."
  ],
  "musica_no_gusta": [
    "EJEMPLO: Preferiría escuchar otro género."
  ],
  "gustos_comida": [
    "receta_ficticia_ejemplo"
  ],
  "generos_musica": [
    "genero_ficticio_ejemplo"
  ]
}
```

## Validación, selección y prioridad narrativa

- Un JSON mal formado, un perfil sin `id` o un ID duplicado genera `Debug.LogWarning` y se omite sin detener el arranque ni la carga de los otros perfiles.
- La selección es aleatoria por personaje y contexto; con dos o más opciones no repite la última frase entregada. Con una única opción válida, la reutiliza.
- Los textos Story, V8, misiones y demás diálogos autorales existentes conservan su prioridad. La personalidad solo reemplaza el **fallback genérico** de los puntos conectados en D19.
- `Reload()` permite recargar los datasets manualmente. El juego los carga de forma perezosa al primer `GetLine` y no modifica `SaveData`, archivos de chats ni datasets del propietario.
