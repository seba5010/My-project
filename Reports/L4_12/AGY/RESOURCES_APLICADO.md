# Villa del Chef · 20 de diciembre de 2026

Se aplicaron los pasos 1 y 2 de RESOURCES_PLAN.md. Se renombraron las tres carpetas Resources a Resources_Referencia y sus Resources.meta a Resources_Referencia.meta mediante Move-Item.

| Ubicación del plan | Archivos antes | Archivos después |
|---|---:|---:|
| Candidatos/VariantesHorarias | 296 | 296 |
| _Respaldo_Fachadas_V1 | 215 | 215 |
| _Drop/Villa_del_Chef_40_Historias_y_Recetas/_IMPORTAR_EN_UNITY/Assets/_Projet | 3 | 3 |
| **Total con .meta internos** | **514** | **514** |

No quedan carpetas Resources bajo esas tres ubicaciones. Coinciden las rutas relativas y los SHA-256 de los 514 archivos. También coinciden los SHA-256 de los tres .meta de carpeta, contados aparte.

En ServingAndFacadesV2EditModeTests.cs solo cambió la construcción de backupPng. Se verificaron en disco los 17 respaldos, 8 bajo Resources_Referencia y 9 bajo Art. Las rutas activas siguen intactas.

Roslyn compiló Assembly-CSharp y Assembly-CSharp-Editor con 0 errores y código de salida 0 en ambos casos. No se abrió Unity ni se ejecutaron pruebas EditMode.
