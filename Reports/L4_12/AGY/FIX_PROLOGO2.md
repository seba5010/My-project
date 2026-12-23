# Villa del Chef · Segunda revisión del prólogo

Se corrigieron los seis hallazgos de `REVISION_PROLOGO.md`. Las rutas de código son relativas a `Assets/_Projet/Scripts/`.

## Cambios por hallazgo

1. **Salida del paso 5.** `UI/PrologueController.cs:1162`, `:490`, `:917`, `:1006` y `:1032`. Ante un rechazo se conserva el paso y se muestra el motivo. Volver lleva al paso 2, desbloquea la selección y desmarca el prólogo completado para que se pueda reanudar. El botón queda inhabilitado al iniciar la transición. La navegación de mando evita que confirmar Volver también abra el restaurante (`:227`, `:1341`). Prueba en `Core/Editor/PrologoMejorasEditModeTests.cs:204`.
2. **Un solo controlador visual.** `UI/PrologueController.cs:103` busca en las raíces de la misma escena, reutiliza un componente activo y deshabilita y destruye los componentes activos sobrantes. Solo el elegido inicia la presentación y se suscribe a los cambios de paso (`UI/PrologueVisualController.cs:39`, `:50`). El overlay y la tipografía toman el Canvas del prólogo aunque el componente esté en otro objeto (`:84`, `:252`).
3. **Redirección directa.** `UI/PrologueController.cs:130`, `:142`, `:150` y `:1071`. Si el prólogo ya terminó, se resuelve el destino antes de crear la interfaz o iniciar el fundido. La entrada normal conserva la transición de `UI/PrologueVisualController.cs:140`. Prueba en `Core/Editor/PrologoMejorasEditModeTests.cs:191`.
4. **Escala uniforme.** `UI/PrologueVisualController.cs:293`, `:314`, `:326` y `:419`. Se conserva el tamaño de diseño del panel y se escala toda su jerarquía según el espacio disponible. La animación termina en la escala calculada. Sin ScrollRect nuevo. Prueba de alto, ancho y recuperación de escala en `Core/Editor/PrologoMejorasEditModeTests.cs:353`.
5. **EditMode aislado.** `Core/Editor/PrologoMejorasEditModeTests.cs:28`, `:49`, `:70`, `:103`, `:146`, `:172` y `:384`. Personajes creados con `ScriptableObject.CreateInstance<CharacterSO>()`, previsualización y animador en memoria, lista inyectada y restauración del gestor previo. El doble de guardado evita escribir en disco. `UI/PrologueController.cs:1071` intercepta la transición en EditMode antes de cualquier corrutina o carga y permite comprobar que el segundo intento no duplica la petición.
6. **Saltar intro.** `UI/PrologueController.cs:598`, `:622`, `:642`, `:868`, `:1032` y `:512`. Se busca un atuendo completo respetando la identidad bloqueada. Se conserva la ropa normal para personajes sin uniforme de chef. Sin atuendo válido se ofrece Volver en el paso 4. Los fallos de validación se muestran también fuera del paso 5 mediante un aviso que deja pasar los toques y se oculta al cambiar de paso. Pruebas en `Core/Editor/PrologoMejorasEditModeTests.cs:228` y `:254`.

## Verificación

Se revisaron antes de editar los nueve casos de `Core/Editor/PrologueIntegrationTest.cs:82` a `:289`. El archivo quedó intacto. Se conservaron las expectativas de reanudación, identidad y rechazo de uniformes incompletos en `UI/PrologueController.cs:283`, `:335`, `:868` y `:932`.

Compilación con Roslyn del SDK .NET 10.0.401 usando copias temporales de los archivos de respuesta de `Library/Bee/artifacts/1900b0aE.dag`. Se incluyeron los tres archivos de pruebas de Core/Editor ausentes de la lista de Bee, incluido el del prólogo. Editor se compiló contra la referencia recién generada del ensamblado de ejecución.

| Ensamblado | Errores | Advertencias |
| --- | ---: | ---: |
| Assembly-CSharp | 0 | 8 |
| Assembly-CSharp-Editor | 0 | 0 |

Las advertencias se ubican fuera de los archivos editados, en `Core/RestaurantBootstrap.cs:882`, `Customers/CustomerController.cs:2723` y `:2725`, `Managers/DayStatsTracker.cs:53` y `Save/SaveData_CharacterAffinity.cs:19`.

Unity no se ejecutó por indicación del usuario. Quedan pendientes de ejecución en Unity las 13 pruebas de EditMode y la integración, además de la comprobación visual del fundido, la navegación y la legibilidad en pantallas pequeñas.
