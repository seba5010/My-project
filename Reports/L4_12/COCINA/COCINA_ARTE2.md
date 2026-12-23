# COCINA_ARTE2 · 17 de diciembre de 2026

**Para revisión visual de Claude.** [Papelera](papelera2.png) · [Proyección frontal por grupos](proyeccion2.png) · [Captura de partida original](../../QA_Capturas/03_cocina.png)

La proyección es un montaje estático a 100 px por casilla. Muestra el apoyo alternativo de acero para los aparatos. No reproduce el orden de capas o la franja completa de Play. No ejecuté Unity.

## Papelera

[Candidata RGBA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/CocinaV2/waste_bin.png) de acero con pedal estriado, bolsa plegada, bisagra posterior y sombra. Solo se sobrescribió la candidata. Las comparativas viejas de CocinaV2 muestran la versión rechazada.

Rectifico la verificación anterior. El tamaño de lienzo por sí solo no garantiza el apoyo. Comparé getbbox del alfa en la hoja original de BasicPack y en cada recorte de 627 × 627. Las aserciones de papelera2.py pasaron, con las siguientes cajas idénticas en original y candidata (derecha e inferior excluyentes).

| Vista | Caja local |
|---|---|
| Hoja 1254 × 1254 | (0,17,1202,1254) |
| Frente | (0,21,627,621) |
| Dorso | (0,17,555,627) |
| Derecha | (31,1,627,603) |
| Izquierda | (1,0,575,627) |

## Alineación R15

Contrasté posiciones_cocina.txt e informe de Nemotron con los GUID, escalas, pivotes y jerarquía de la escena. La olla es hija de Socket_hornilla_izq. Su base debe tocar el quemador, por lo que medirla contra el piso produce un falso positivo.

- FurnitureSocketHost calcula el anclaje frontal desde el quemador (21,42) del sprite y resta el desplazamiento transformado del pie visible de lidded_pot_back (293,5 px en X y 66 en Y desde abajo). KitchenFurniturePresentation refresca el socket al ajustar la cocina.
- KitchenPropFunctionsInstaller centra el especiero en X −7,5 con ancho visible 0,96 y base −10,94. RestaurantSceneSetupEditor corrige las posiciones iniciales antes del ajuste de presentación.
- Los FurnitureSO ya declaran módulos 1×1 para molino y microondas. La escena tiene escalas unitarias. RestaurantBootstrap aplica la presentación a las estaciones de elaboración pertinentes. KitchenFurniturePresentation calibra los frentes con cajas de alfa superior a 100 de los PNG ya integrados. Los aparatos miden 0,62 de alto y aproximadamente 0,50 y 0,67 de ancho, respectivamente. La distancia horizontal libre entre ambos es de unas 0,41 unidades.
- La referencia de cubierta es KitchenModuleRules.CounterTopHeight (1,45 desde el suelo). Los dos mesones de preparación ocupan 1,97 unidades cada uno. El cambio paralelo KitchenRunContinuity aporta continuidad y excluye la puerta. Si falta la franja, los dos aparatos usan kitchen_worktop como apoyo. No hizo falta otra pieza de arte. Verificar en Play que no se duplique ese apoyo si la franja se instala después del registro.
- Los Socket_Cubierta_Auto son respaldos generados a partir del máximo Y del renderer menos el margen (0,22 por defecto). El valor guardado −5,72 es compatible con un máximo −5,50. No es una altura universal ni evidencia de flotación. Los sockets explícitos usan otra referencia. No fijé los automáticos a ese valor.
- No se desplazaron estaciones ni se agregaron casillas, obstáculos o cambios de escena. Se conservan las filas 2 a 4 y el acceso (13,5). El hueco de la fila sur en (14,1) sigue libre de estaciones. No se modificaron los PNG originales, metadatos ni Tomás.

## Compilación

**Roslyn aislado, 0 errores en ambos ensamblados**, con advertencias. Ver compilar2.py y los registros Assembly-CSharp.log y Assembly-CSharp-Editor.log. Se usaron las respuestas Bee 1900b0aE y se añadió KitchenRunContinuity.cs, ausente en esa lista. Las fuentes de cocina intervenidas se compilaron directamente.

**La compilación completa del árbol actual sigue bloqueada.** AmbientPath.cs:95 usa bounds inexistente (CS0103). MainMenuAmbientDebugTests.cs:80 accede a actor.rectTransform inexistente (CS1061). QAGeometricoRestaurante.cs contiene texto sin comentar en 233–234 y falta #endif al final. La respuesta antigua tampoco incluye ese archivo y falla su prueba dependiente. Para aislar la verificación se usó AmbientPath de HEAD en Reports y se excluyeron MainMenuAmbientDebugTests, QAGeometricoRestaurante y QAGeometricoEditModeTests. No se modificaron estas fuentes del proyecto. No se ejecutaron pruebas Unity ni se integró arte.
