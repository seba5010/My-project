# Integración de cocina V4 — 17 de octubre de 2026

## Estado de recuperación

El ZIP `Assets/_Drop/actualizacion cocina.zip` se extrajo en
`_Drop_Archive/actualizacion_cocina_v4/`. Se preservaron los cambios locales
anteriores; su respaldo se encuentra en `_Drop_Archive/actualizacion_cocina_v4_backup/`.
Esta sesión no ejecutó commit ni push. Otras sesiones integraron ramas durante
el trabajo; se conservaron esos cambios y se consultó la bitácora compartida.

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
7. Se desactivan los muebles anteriores antes de su destrucción diferida al
   restaurar la partida. Así el pase nuevo puede adquirir su singleton y no
   desaparecer al reconstruir el restaurante.
8. Las capturas reales revelaron que el frente del mesón apuntaba a un GUID
   inexistente y que la textura existente estaba importada como Default.
   Se enlazó el PNG existente y se corrigió exclusivamente su importación a
   Sprite; sus píxeles y GUID se conservaron. Las plazas laterales se proyectan
   sobre la cubierta visible, con orden de dibujo delantero/trasero.
9. El validador general reconoce las salidas `PreparedDish`; las pruebas de
   nueva partida usan la versión vigente. Los fixtures de radio inicializan
   `Awake` por reflexión en EditMode y los de maestría tienen guardado temporal.
   Las pruebas de escena incluyen el microondas legado inactivo y comprueban
   la creación funcional del congelador comprable, sin añadir muebles al layout.

## Evidencia verificada

- `dotnet build Assembly-CSharp-Editor.csproj --verbosity quiet --ignore-failed-sources`:
  cero errores y cero advertencias después del apagado.
- Auditoría real en Unity: 100 comprobaciones de instrumentos/importación aprobadas,
  incluyendo los iconos y vistas de los seis apoyos.
- Auditoría de plazas: capacidad, exclusión, desmontaje y ocupación del soporte aprobados.
- Reglas de cocina: 18 comprobaciones aprobadas.
- Catálogo: 111 recetas, 48 elaboraciones y 126 ingredientes; cero errores.
- `Logs/kitchen_v4_data.log`: ocho grupos aprobados; `VERDICT: PASS`.
- Play real en Unity: 206 comprobaciones aprobadas, cero errores. Incluye
  recorridos físicos, consumo exacto, preparación de los cinco aparatos,
  entregas, reconstrucción JSON con dos trabajos compartiendo mesón,
  quemado/limpieza, compras, movimiento, cancelación y venta.
- En las cuatro orientaciones se comprobaron los cinco blancos de selección,
  colliders de aparatos sin bloqueo adicional y bases dentro del soporte visible.
  Se inspeccionaron las cuatro capturas y el diálogo real de cocina.
- Regresión R01–R13: 63/63 aprobadas; EditMode: 10/10 aprobadas.
- Maestría y expansión: 33/33 aprobadas, sin el error de ruta del guardado ficticio.
- Verificación de correspondencia: los 623 archivos C# y recursos `.asset`
  del proyecto compartido coinciden con la copia ejecutada.

Las cinco ejecuciones de Unity terminaron con código de salida 0.

El validador general reporta cero errores y 23 avisos anteriores sobre datos
de NPC/atuendos y referencias visuales provisionales. Esos avisos no se resuelven
rediseñando arte ajeno a esta actualización.

Android requiere verificación posterior en un entorno que disponga de ese
módulo y de un dispositivo: esta instalación de Unity tiene soporte Windows y WebGL.
Las capturas de escala usan un fotograma existente del personaje como referencia;
no constituyen una revisión manual completa de sus Animator en la partida normal.

## Reproducción de pruebas

`KitchenV4IntegrationQA.RunDataBatch` ejecuta las auditorías de datos en batch.
`KitchenV4IntegrationQA.RunPlayBatch` ejecuta los recorridos y transacciones
en la copia cuyo producto sea `KitchenV4IsolatedQA`; se niega a ejecutarlos
sobre el producto de la partida real.

El contrato, estado recuperable y registro de evidencias están en
`.gravitas/sessions/cocina-v4-20261017/`.
El script `run_final_qa.ps1` de esa carpeta sincroniza la copia aislada y ejecuta
datos, Play, regresión R01–R13, EditMode y maestría en ese orden.
Los resultados y capturas están en
`_Drop_Archive/actualizacion_cocina_v4_qa/Logs/`, con las imágenes en
`KitchenV4Visual/`. La compilación del proyecto principal se registra en
`Logs/kitchen_v4_compile.log`.
