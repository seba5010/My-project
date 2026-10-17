# Integración de cocina V4 — 17 de octubre de 2026

## Estado de recuperación

El ZIP `Assets/_Drop/actualizacion cocina.zip` se extrajo en
`_Drop_Archive/actualizacion_cocina_v4/`. Se preservaron los cambios locales
anteriores; su respaldo se encuentra en `_Drop_Archive/actualizacion_cocina_v4_backup/`.
No se hicieron commit ni push.

Después del apagado del equipo se comprobaron los 309 archivos del manifiesto
y los hashes SHA-256 de los 23 atlas nuevos: ningún PNG nuevo está alterado.
No se encontraron archivos vacíos de código, recursos, imágenes o metadatos.

## Integración

- Cinco aparatos, quince utensilios reutilizables y seis apoyos de cocina.
- Mesones independientes de dos plazas; los aparatos montados conservan su propia identidad.
- Preparación física por chef/ayudante, pasos de ingredientes y herramientas,
  temporizadores, recogida y transporte de platos/bebidas al pase.
- Tostadas con ventana de recogida, quemado, limpieza y residuos.
- Compra de agua, café y té; conservación de los sistemas anteriores de cocina y frío.
- Guardado aditivo v7 con soporte/plaza y trabajos por identificador de instancia.

## Correcciones necesarias al integrar

1. El validador del ZIP intentaba asignar desde el ensamblado de Editor una
   propiedad con setter interno de runtime. Ahora utiliza `GridObject.Setup`,
   que también evita que un aparato pendiente de soporte ocupe el suelo.
2. Se conservaron `GridObject.Rotate`, `IsBeingDestroyed` y las correcciones
   locales de inicialización/cierre del menú de cocina.
3. Se corrigieron metadatos YAML con llaves duplicadas, preservando PNG y GUID.
4. Se añadió una reparación limitada a `Art/Kitchen/BasicPack`: un Editor que
   ya estaba abierto podía importar los atlas como Single con su ensamblado
   anterior. La reparación recupera Multiple, cuatro vistas, PPU 16, Point y
   ausencia de compresión/mipmaps.
5. Se normalizaron booleanos, referencias YAML abreviadas y referencias de
   objetos al formato de serialización de Unity. También se reconciliaron
   referencias del paquete con GUID existentes de recursos locales sin
   cambiar esos GUID. Esto corrigió ingredientes/resultados nulos en doce
   contratos de producción.
6. El entorno de pruebas se trasladó de `Temp` a
   `_Drop_Archive/actualizacion_cocina_v4_qa/`: Unity limpia `Temp` al arrancar.
   Esa copia usa otro nombre de producto para proteger la partida real.

## Evidencia verificada

- `dotnet build Assembly-CSharp-Editor.csproj --verbosity quiet --ignore-failed-sources`:
  cero errores y cero advertencias después del apagado.
- Auditoría real en Unity: 94 comprobaciones de instrumentos/importación aprobadas.
- Auditoría de plazas: capacidad, exclusión, desmontaje y ocupación del soporte aprobados.
- Reglas de cocina: 18 comprobaciones aprobadas.
- Catálogo: 111 recetas, 48 elaboraciones y 126 ingredientes; cero errores.
- `Logs/kitchen_v4_data.log`: ocho grupos aprobados; `VERDICT: PASS`.

Las pruebas de Play y regresión están en ejecución; sus resultados se añadirán
al finalizar. Este documento no certifica todavía su aprobación.

Android requiere verificación posterior en un entorno que disponga de ese
módulo y de un dispositivo: esta instalación de Unity tiene soporte Windows y WebGL.

## Reproducción de pruebas

`KitchenV4IntegrationQA.RunDataBatch` ejecuta las auditorías de datos en batch.
`KitchenV4IntegrationQA.RunPlayBatch` ejecuta los recorridos y transacciones
en la copia cuyo producto sea `KitchenV4IsolatedQA`; se niega a ejecutarlos
sobre el producto de la partida real.

El contrato, estado recuperable y registro de evidencias están en
`.gravitas/sessions/cocina-v4-20261017/`.
