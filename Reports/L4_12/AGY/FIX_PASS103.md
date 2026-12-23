# FIX_PASS103 · Radio Elqui

El XML completo de pass103 registró 2178 casos, 2169 aprobados, 7 omitidos y 2 fallidos en QaRadioSinInternetEditModeTests.

## OfflineAndSlowProviders_FailWithClearSpanishMessageAndBackoff_NoSpam

La línea 124 alcanzó 100 pasos porque MoveNext solo avanzaba Search. El host inactivo en EditMode no ejecutaba las corrutinas hijas que reducen pending. Los proveedores reales ya limitan las solicitudes a 15 o 20 segundos y RunProvider comprueba un plazo de 30 segundos entre pasos.

MusicSearchCoordinator.cs ahora avanza RunProvider secuencialmente desde Search en EditMode. En juego conserva StartCoroutine en paralelo.

Verificación estática del flujo con los tres proveedores simulados, sin red. Cada uno entrega su mensaje y termina con yield break, lo que permite reducir pending a cero. La segunda consulta encuentra las API en pausa y omite las tres llamadas.

## SceneTransition_SingletonAndNoOrphanAudioSource

Awake llamaba a Destroy(this) en EditMode y Unity registraba un error. CustomRadioManager.cs usa Destroy en juego y DestroyImmediate fuera de juego. Se conserva el GameObject porque la prueba consulta sus componentes después de Awake.

Verificación estática del retorno antes de crear AudioSource y de la condición Instance == this en OnDestroy, que conserva la instancia principal al eliminar el duplicado.

## Verificación común

python Reports/Dispatch/precompila.py terminó con código 0 y 0 errores en Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android. git diff --check sin errores en ambos scripts. Por instrucción del usuario no se ejecutó Unity. Queda pendiente confirmar ambos casos en EditMode.
