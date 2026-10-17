# Instalación segura del prototipo y luego construcción v2

1. Clonar/actualizar repo en tu PC y abrir Unity compatible con el proyecto. En terminal Git registrar `git status -sb` y `git rev-parse HEAD`, hacer copia de `villadelchef_save.json`.
2. Comparar `main` con `feature/gravitas-full-integration`. El último head verificado de feature es `90091c60358da4a6ae7a76fccbea5335c324922d`; puede cambiar. Elegir explícitamente qué rama será destino de trabajo.
3. Descomprimir el ZIP en una carpeta **fuera** del repositorio; evitar arrastrar toda la carpeta al Assets.
4. Abrir `01_Modulo_Prototipo_V01/README_INSTALACION.md` para instalar la base si no está instalada. Ejecutar primero:

```powershell
python "RUTA_DEL_ZIP\01_Modulo_Prototipo_V01\install_phone.py" --repo "RUTA_DE_TU_REPO" --check
```

5. **No ejecutar `--apply` hasta confirmar compatibilidad y copia de seguridad.** El instalador original parchea SaveData/SaveManager con anclajes; en caso de nueva edición del repositorio detenerse y revisar diff, no forzar reemplazos.
6. Construir prefabs en el orden de `04_HITOS_Y_ORDEN_DE_EJECUCION.md`; integrar los nuevos `PhoneScreenDefinitionSO` sin reemplazar HUD ni escenas preexistentes.
7. Cada botón tiene ID en `03_MATRIZ_COMPLETA_BOTONES.csv`; marcar implementado SOLO con test y captura.
8. Ejecutar EditMode / PlayMode / build Android. Controlar duplicado de `EventSystem`, `Canvas`, `DontDestroyOnLoad`, listeners, y click-through.
9. Actualizar `AI_SESSION_LOG.md`, `ROADMAP.md`, `KNOWN_ISSUES.md`, `TECHNICAL_DECISIONS.md` con fecha y evidencia.
10. **No commit ni push** hasta revisión visual y autorización expresa del propietario (regla `AGENTS.md`).

## Importante: este ZIP no instala las interfaces finales automáticamente

Incluye el código fuente del prototipo anterior y el plano exhaustivo de la versión v2. Las dos PNG son referencias de diseño. Construir prefabs/UI final, ampliar servicios y completar pruebas es trabajo pendiente en Unity. Esta descripción impide confundir un paquete de especificación con un juego ya probado.
