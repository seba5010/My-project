# Propina musical por compatibilidad de personalidad — Villa del Chef

## Mecanica implementada
Al reproducir una pista en **Radio Elqui** (hub `UnifiedMusicHub`), el cliente
escucha el **genero confirmado de una pista que realmente se esta reproduciendo**,
no el genero de una busqueda, descarga fallida o cancion pausada.

- El NPC debe **estar sentado o esperando su pedido en una mesa**.
- Debe acumular **8 segundos reales de reproduccion audible compatible** durante
  esa visita; pausas, cambios a musica no compatible y cargas fallidas no cuentan.
- Al **pagar un plato**, si conserva mas del **50% de la paciencia**, deja una
  propina musical de **5% del precio del plato, con tope $1.500 CLP**.
- Se liquida **dentro del pago normal** (un unico `EconomyManager.AddCoins`);
  **no** se crean transferencias por cada cancion, cada cambio o cada frame.
- Se muestra un mensaje flotante y la animacion `Celebrate` si existe.
- No altera el 10% voluntario original, la comanda manual, aderezos, maestria,
  Frenesi o Milagros. Los multiplicadores globales existentes siguen vigentes.

Ejemplo: hamburguesa $6.900, cancion afín sonando durante 8 segundos, cliente
con paciencia suficiente -> **+$345 CLP de propina musical**. Este extra puede
existir aunque ese cliente no haya dejado la propina aleatoria habitual.

## Preferencias de personaje: orden de prioridad
1. `CharacterSO.preferredMusicGenres` (editable en Inspector).
2. `Resources/NarrativeV8/Profiles/<character_id>.json` con campo opcional
   `"preferred_music_genres": ["cumbia", "pop"]` en el objeto raiz.
3. Si el personaje no tiene gustos musicales declarados, **perfil de
   jugabilidad generico por `CustomerSO.archetype`** para que el sistema
   funcione desde la primera partida. Estos generos son un ajuste ficticio
   de diseno; no describen los gustos reales de amigos o personas.

| Arquetipo generico | Generos compatibles de partida |
|---|---|
| Normal | pop, latino |
| Impaciente | rock, electronica |
| Generoso | cumbia, folclore |
| Gourmet | jazz, acustica |
| VIP | jazz, indie |
| Critico | jazz, clasica |
| Turista | latino, cumbia |
| Familia | pop, cumbia |
| Celebridad | urbano, pop |
| Mision especial | ninguno (requiere configuracion explicita) |

El perfil V8 de dialogos sigue intacto: solo se agrega un campo **opcional**.
No se infieren preferencias a partir de chats de WhatsApp; el autor debe
aprobar las preferencias individuales de cada personaje.

## Reglas de seguridad y equilibrio
- Comparacion de generos insensible a mayusculas, tildes, separadores
  y aliases conocidos (hip-hop/rap/trap/urbano; folk/folclore; EDM/electronica).
- `Desconocido`, `Unknown` y ausencia de metadata **no activan bonificacion**.
- El tiempo acumulado se reinicia en `Setup`, `OnSpawnFromPool` y
  `OnReturnToPool`; no se comparte entre clientes ni partidas.
- Requisito de pago exitoso protegido por `TryBeginPayment()`.
- No se leen cuentas externas ni gustos reales de nadie.
- Este cambio premia **a clientes del restaurante**; NPC que solo transitan
  por la plaza y no hacen pedidos requieren otro disparador de propinas
  de paseo, con control de frecuencia y distancia.

## Validacion
Ejecutar `MusicTasteTipPolicyEditModeTests` y luego `CustomerServiceLifecycleEditModeTests`
y suite completa en Unity 6000.6.2f1. Hacer test en Android:
pista compatible real -> 8 segundos -> servir y cobrar -> +5%;
pista pausada o sin metadata -> 0; cliente impaciente -> 0;
reciclar cliente de pool -> 0 antes de escuchar de nuevo.
Este PR fue escrito sin Unity Test Runner disponible en esta sesion;
NO se declara compilacion o ejecucion de tests hasta correrlos.
