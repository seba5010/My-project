# FIX_CATCH_VACIOS

Se verificaron los ocho casos de la sección 2 de AUDIT_CATCH_VACIOS.md. Las líneas corresponden a la auditoría original. Se conservaron los reintentos, los valores de retorno y el flujo de recuperación.

| Archivo y línea | Tratamiento |
|---|---|
| PlayerController.cs:239 | Aviso con el mensaje de la excepción al reiniciar o evaluar el Animator del jugador. |
| PlayerController.cs:406 | Aviso único al fallar la lectura de Horizontal o Vertical. Continúan las demás fuentes de movimiento. |
| CharacterAppearanceController.cs:70 | Aviso con el identificador del personaje y el error del Animator. |
| CameraController2D.cs:248 | Aviso único si falla la lectura de Mouse ScrollWheel. |
| ShopInteriorController.cs:957 | Aviso con el error de búsqueda por etiqueta al reservar identidades. La ausencia normal del jugador devuelve null y sigue sin aviso. |
| ShopInteriorController.cs:1138 | Aviso con el error al evaluar la orientación del cliente. |
| CustomRadioManager.cs:81 | Aviso único y retorno de 0f. RadioElquiTimelineView.Update consulta la posición mediante Refresh y UnifiedMusicHub en cada cuadro. La falta de clip ya se controla antes del try. |
| BuildManager.cs:706 | Aviso con la segunda excepción si también falla la recuperación del aparato sin soporte. Se conserva el aviso exterior. |

Cada aviso único usa una bandera estática independiente bajo `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. La entrada legacy puede estar deshabilitada por configuración. En producción esas lecturas y la posición de radio siguen sin emitir avisos.

## Verificación

`python Reports/Dispatch/precompila.py` terminó con código 0.

    Assembly-CSharp: 0 errores (5 archivos nuevos)
    Assembly-CSharp-Editor: 0 errores (62 archivos nuevos)
    Jugador-PC: 0 errores (5 archivos nuevos)
    Jugador-Android: 0 errores (5 archivos nuevos)

Se revisaron los cambios en los seis scripts con `git diff --check`. No se ejecutó Unity ni se provocaron excepciones en tiempo de ejecución.
