# Villa del Chef – UI Addon NO DESTRUCTIVO

Versión objetivo observada: Unity 6000.6.2f1 (ProjectSettings/ProjectVersion.txt), octubre 2026.

Código fuente para integrar **en rama de trabajo**. La compilación de Unity y el PlayMode final requieren validación en tu proyecto/PC; se ha comprobado manualmente la compatibilidad nominal con los nombres de clases del repositorio, no se ha ejecutado el Editor desde este ZIP.

1. Copia `UnityPackage/Assets/VillaDelChef/UIEnhancement` en `<proyecto>/Assets/VillaDelChef/UIEnhancement`.
2. En Import Settings para cada PNG: Texture Type=Sprite (2D and UI), Filter Mode=Point, Compression=None, Mip Maps=Off. Los fondos PNG están en `Resources` para hacer `Resources.Load`.
3. Abre `03_Codigo/INTEGRACION_MINIMA_CookStationUI.md` y añade TRES hooks en la UI original (sin eliminar código).
4. Editor: `Tools > Villa del Chef > UI Addon > Validar recursos básicos`.
5. Opcional: `Tools > Villa del Chef > UI Addon > Crear temas visuales (sin sobrescribir)`.
6. Para VFX por estado: añadir StationVFXObserver al GO de una estación de prueba y asignar hijos visuales que no contengan colliders ni scripts de gameplay. Nunca modificar el GO original si aún no pasó QA.
7. Prueba `Idle > Preparing > Cooking > DishReady > Burnt > Cleaning > Idle`, así como pedidos, ayudantes y guardar/cargar.
8. Si falla: quitar los 3 hooks y la carpeta del addon; puedes conservar todos los assets existentes.

**El addon no implementa mecánicas nuevas, no consume ingredientes, no altera paciencia, no pausa el tiempo y no reasigna empleados.** Los mockups describen presentación; no son pruebas funcionales de Unity.
