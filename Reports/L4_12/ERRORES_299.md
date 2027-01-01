# Encargo 299: registro de errores de celulares y PC

## Hecho
**Juego**
- `Scripts/Network/Registro/RegistroLogica.cs` (nuevo): limpieza de datos privados, huella, cola con topes, marca de sesión, JSON.
- `Scripts/Network/Registro/RegistroErrores.cs` (nuevo): escucha de errores, cierres de golpe, poca memoria, disco y envío.
- `Scripts/Social/SocialClient.cs`: `PaseVigente` (usa la sesión si ya existe, nunca la crea).
- `Scripts/UI/PhoneUIController.Apps.cs`: tarjeta "Enviar informes de errores" en Ajustes.
- `Scripts/UI/MainMenuController.cs`: mismo interruptor en Opciones (agranda el panel).
- `Scripts/Core/Editor/RegistroErroresEditModeTests.cs` (nuevo).

**Servidor** (`villa_chef_api`)
- `telemetry`: modelos, serializador, vista, admin, `limpieza.py`, comando `limpiar_registros`, migración `0002`, pruebas.
- `panel`: `errores_views.py`, plantillas `errores.html` y `error.html`, menú, tarjeta en el resumen, estilos, pruebas.
- `README_BACKEND.md` y `PRIVACIDAD_286.md`.

## Resultados
- precompila: 4 veces 0 errores.
- `manage.py test telemetry panel`: 45 pruebas, todas pasan.
- Se cambió una prueba antigua (`test_anonymous_batch_of_20_is_accepted`): distinguía errores solo por un número y la huella nueva los ignora.
- Las pruebas de lógica pura se corrieron fuera de Unity con un sustituto de JsonUtility: 7 pasan.

## No comprobado
- Las pruebas EditMode dentro de Unity (incluida la de apagar) no se corrieron: no se abre Unity.
- Nada probado en un juego compilado ni en celular: envío real, cierre de golpe, poca memoria.
- Cómo se ven la tarjeta de Ajustes, las Opciones del menú y las páginas del panel (sin capturas).

## Pendiente y límites
- En el servidor real falta actualizar el código y correr `migrate`.
- Los grupos de error guardados antes usan la huella antigua: si se repiten, aparecerán como grupo nuevo.
- La política de privacidad publicada debe mencionar el envío.
- En PC, matar el juego desde el administrador de tareas cuenta como cierre de golpe.
- Se borran nombres de amigos y el último mensaje de cada chat conocidos por el juego; no hay garantía sobre otros textos que algún error copie.
