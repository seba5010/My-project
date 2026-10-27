# Confirmación de identidades — Villa del Chef

Fuente de estas **equivalencias**: confirmación explícita del propietario el 27-10-2026. No son inferencias del contenido de los chats.

| Exportación/contacto | Personaje Unity | ID canónico | Estado |
|---|---|---|---|
| Diego Rojas (amigo de Rafa) | Diego Serena | `diego_serena` | CONFIRMADO |
| Benja Inacap T | Benja Bacaba | `benja_bacaba` | CONFIRMADO |
| Diego Paking | Diego Vallenar | `diego_vallenar` | CONFIRMADO previamente |
| Zaito | Zack | `zack` | CONFIRMADO previamente |
| Mensajes propios del propietario | Seba | `seba` | CONFIRMADO previamente |
| Sebas (Zapallo) | Sebas | `sebas` | CONFIRMADO previamente; persona diferente de Seba |

## Actualización aplicada al catálogo entregable (NO en GitHub)

- Se añade `diego_serena_perfil_y_300_dialogos.json`; el catálogo llega a **23 perfiles y 6.900 diálogos**.
- Las ocho líneas Seba → Diego Rojas se renombran como Seba → `diego_serena` y dejan de estar bloqueadas por identidad.
- Se confirma Benja y se retiran advertencias de asociación provisional en los datos JSON.
- La cobertura pasa a **23/36**, con **13 fichas pendientes**.
- Diego Serena y Diego Vallenar siguen siendo identidades distintas y jamás deben compartir historial o perfiles.
- Sigue pendiente la edición de los guiones y las pruebas reales de Unity; no se ha hecho commit/push.

## QA obligatorio

1. Importar `02_DIALOGOS/perfiles_y_dialogos_6900.json` (no usar los archivos históricos marcados como VERSION_ANTERIOR).
2. Resolver `diego_serena` y `benja_bacaba` contra `CharacterSO` existente en `Assets/_Projet/Resources/Characters/`.
3. Probar ocho variantes `seba_to_diego_serena_XX` sin bloqueos y sin cargar la personalidad de `diego_vallenar`.
4. Pruebas: 23 personajes × 300 diálogos; IDs únicos; sin textos duplicados dentro de cada personaje; conservar `quest_offer` como oferta sin desbloqueo automático.
5. Revisar longitud, naturalidad, contenido seguro y legibilidad móvil de las nuevas líneas.
