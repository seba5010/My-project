# Contenido remoto en Django (tarea 289)

## Archivos (en `villa_chef_api/`)
- Nuevos: app `contenido/` (models, imagenes, versiones, views, urls, forms, panel_views, panel_urls, apps, tests, plantillas, migración 0001), `CONTENIDO.md`, `remote_config/migrations/0002_*`.
- Cambiados: `remote_config/{models,views,tests}.py`, `panel/urls.py`, `panel/templates/panel/base.html`, `panel/static/panel/panel.css`, `villa_chef_api/{settings,urls}.py`, `Dockerfile` (crea `/app/media`), `README_BACKEND.md`.
- `requirements.txt` ya traía Pillow.

## Resultado
- `makemigrations`: 2 migraciones creadas. `check`: sin problemas (ambos con `DEBUG=True` en el entorno).
- `test` (toda la suite): 147 pruebas, OK, 0 fallas, 194,7 s.
- No se ejecutó `migrate` ni el servidor. La vista en teléfono no se revisó visualmente.

## Decisiones
- La revisión también sube al editar algo publicado y al cambiar interruptores.
- Sin `version` válida en la petición solo sale lo que no tiene límites de versión.
- `plataforma` se acepta y se ignora (no hay contenido por plataforma).
- No se borra ni contenido ni archivos.

## Dudas
- El cambio de valor por defecto no toca una fila de configuración que ya exista: si tiene el multijugador apagado, hay que encenderlo en Interruptores.
- `publico` se interpretó como "mostrar gente mirando la pelea" (encendido por defecto). Confirmar con el lado del juego.
- Cambios hechos desde `/admin/` en la configuración no suben la revisión ni quedan en el historial (el ETag sí cambia).
