# Contrato del contenido remoto (servidor Django <-> juego)

`GET /api/v1/contenido/manifiesto?version=1.0.0&plataforma=android|pc`  (publico, sin sesion, con ETag y 304)

```json
{
  "revision": 12,
  "version_minima": "0.1.0",
  "mantenimiento": "",
  "vs_activo": true,
  "ciudad_activa": true,
  "escenarios": [
    {"codigo": "feria-de-noche", "nombre": "LA FERIA", "orden": 1,
     "dia":   {"url": "/media/contenido/....png", "sha256": "hex", "bytes": 812345},
     "noche": {"url": "...", "sha256": "...", "bytes": 1},
     "publico": true}
  ],
  "novedades": [
    {"codigo": "navidad-2027", "titulo": "...", "texto": "...", "fijada": false,
     "desde": "2027-12-01T00:00:00Z", "hasta": null,
     "imagen": {"url": "...", "sha256": "...", "bytes": 1}}
  ]
}
```
- `dia` es obligatorio; `noche`, `imagen` y `hasta` pueden ser null.
- `codigo`: minusculas, numeros y guion, 3 a 40 caracteres, unico y nunca se reutiliza con otro dibujo del mismo archivo (el archivo lleva el hash en el nombre).
- Escenario: PNG o JPG de 1600x760 exactos, maximo 4 MB. Imagen de novedad: hasta 1024x1024, maximo 2 MB.
- Las listas salen solo con lo PUBLICADO, dentro de su fecha y compatible con la version pedida.
- `revision` sube cada vez que se publica o se retira algo.
- El juego NUNCA descarga codigo: solo datos e imagenes. Un campo desconocido se ignora.
