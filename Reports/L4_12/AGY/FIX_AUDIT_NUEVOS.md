# FIX_AUDIT_NUEVOS

Margen inferior en px con alfa > 50. El suelo queda bajo y=121. Cada fila enlaza a la tira de QA con pares antes y después. Se conserva la orientación original.

|Personaje|Hoja|Celdas y margen antes  ->  después|
|---|---|---|
|[sebas](QA/fix_audit_nuevos/sebas.png)|rnormal|c16 7 -> 6, c17 7 -> 6, c19 7 -> 6, c20 8 -> 6|
|[sebas](QA/fix_audit_nuevos/sebas.png)|rnchef|c16 7 -> 6, c17 7 -> 6, c19 7 -> 6, c20 8 -> 6|
|[sebas](QA/fix_audit_nuevos/sebas.png)|rbchef|c16 7 -> 6, c17 7 -> 6, c19 7 -> 6, c20 8 -> 6|
|[tori](QA/fix_audit_nuevos/tori.png)|rnormal|c16 5 -> 6, c17 5 -> 6, c18 5 -> 6, c19 5 -> 6|
|[tori](QA/fix_audit_nuevos/tori.png)|rnchef|c16 5 -> 6, c17 5 -> 6, c18 5 -> 6, c19 5 -> 6|
|[tori](QA/fix_audit_nuevos/tori.png)|rbchef|c16 5 -> 6, c17 5 -> 6, c18 5 -> 6, c19 5 -> 6, c20 6 -> 6|
|[nico](QA/fix_audit_nuevos/nico.png)|rnormal|c16 7 -> 6, c17 7 -> 6, c29 7 -> 6, c31 7 -> 6|
|[nico](QA/fix_audit_nuevos/nico.png)|rnchef|c16 7 -> 6, c17 7 -> 6, c29 7 -> 6, c31 7 -> 6|
|[nico](QA/fix_audit_nuevos/nico.png)|rbchef|c16 7 -> 6, c17 7 -> 6, c29 7 -> 6, c31 7 -> 6|
|[nikol](QA/fix_audit_nuevos/nikol.png)|rnormal|c23 7 -> 6, c29 7 -> 6|
|[nikol](QA/fix_audit_nuevos/nikol.png)|rnchef|c23 7 -> 6, c29 7 -> 6|
|[nikol](QA/fix_audit_nuevos/nikol.png)|rbchef|c23 7 -> 6, c29 7 -> 6|
|[seba](QA/fix_audit_nuevos/seba.png)|rnormal|c20 7 -> 6, c21 7 -> 6, c25 7 -> 6, c26 7 -> 6, c27 7 -> 6|
|[seba](QA/fix_audit_nuevos/seba.png)|rnchef|c20 7 -> 6, c21 7 -> 6, c25 7 -> 6, c26 7 -> 6, c27 7 -> 6|
|[seba](QA/fix_audit_nuevos/seba.png)|rbchef|c20 7 -> 6, c21 7 -> 6, c25 7 -> 6, c26 7 -> 6, c27 7 -> 6|
|[camilo](QA/fix_audit_nuevos/camilo.png)|rnormal|c23 7 -> 6|
|[camilo](QA/fix_audit_nuevos/camilo.png)|rnchef|c23 7 -> 6|
|[camilo](QA/fix_audit_nuevos/camilo.png)|rbchef|c23 7 -> 6|
|[millaray](QA/fix_audit_nuevos/millaray.png)|rnormal|c18 7 -> 6|
|[millaray](QA/fix_audit_nuevos/millaray.png)|rnchef|c18 7 -> 6|
|[millaray](QA/fix_audit_nuevos/millaray.png)|rbchef|c18 7 -> 6|
|[rafa](QA/fix_audit_nuevos/rafa.png)|rnormal|c16 7 -> 6, c17 7 -> 6, c20 7 -> 6|
|[rafa](QA/fix_audit_nuevos/rafa.png)|rnchef|c16 7 -> 6, c17 7 -> 6, c20 7 -> 6|
|[rafa](QA/fix_audit_nuevos/rafa.png)|rbchef|c16 7 -> 6, c17 7 -> 6, c20 7 -> 6|
|[luis](QA/fix_audit_nuevos/luis.png)|rnormal|c17 6 -> 6, c25 6 -> 6|
|[luis](QA/fix_audit_nuevos/luis.png)|rnchef|c17 6 -> 6, c25 6 -> 6|
|[luis](QA/fix_audit_nuevos/luis.png)|rbchef|c17 6 -> 6, c25 6 -> 6|

79 celdas modificadas en 27 hojas RGBA de 512 × 2048. Verificación por lectura de los PNG guardados.

Tori rbchef c16 y c20 llevan la cabeza 1 px más abajo respecto del cuerpo. En Sebas y Tori se conservaron los apoyos que ya medían 6 px dentro de c16..c23.

Luis conserva el torso original. Se reutilizaron las piernas de c21 y c29 de cada variante para c17 y c25 respectivamente. Se comprobó que cada fase difiere de ambas vecinas.

Copias originales verificadas byte a byte en Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/{id}/ con sufijo _antes_audit. Los dos PNG con_uppi y sus dos .meta se trasladaron a la carpeta de Luis tras verificar las cuatro copias. QA con Pillow, sin ejecutar Unity.

## REVERTIR_LUIS_C17_C25

Se revirtieron las piernas cruzadas de Luis en rnormal, rnchef y rbchef. Tras guardar y reabrir cada PNG con Pillow, c17 y c25 coinciden exactamente en RGBA con el respaldo _antes_audit. Las otras 62 celdas de cada hoja permanecen intactas respecto al inicio de la reversión. Se acepta el fotograma repetido en reposo.

Se trasladaron los retratos luis_rnchef_con_uppi.png y luis_rbchef_con_uppi.png con sus .meta a Personajes_Nuevos/luis/ sin renombrarlos. Se verificaron las cuatro copias byte a byte antes de retirar los originales.

[Tira antes y después de c16..c19 y c24..c27](QA/fix_audit_nuevos/luis_revertido.png) revisada con la referencia de suelo. Sin ejecutar Unity.


## REVERTIDO

La auditoría anterior usaba alfa > 50 y descartaba píxeles que MainMenuAmbientDebugTests cuenta con alfa > 0. Ese desplazamiento redujo los márgenes de caminata y provocó fallos como el de Camilo en c23 (5 px en vez de 6). Se restauraron las 27 hojas completas desde sus respaldos _antes_audit. Se verificaron con Python y Pillow sin ejecutar Unity.

Margen inferior de rnormal en px con alfa > 0, en orden de cuadro.

|Personaje|c16..c19|c20..c23|c24..c27|c28..c31|
|---|---|---|---|---|
|camilo|6 6 6 6|6 6 6 6|6 6 6 6|6 6 6 6|
|luis|6 6 6 6|6 6 6 6|6 6 6 6|6 6 6 6|
|millaray|6 6 6 6|6 6 6 6|6 6 6 6|6 6 6 6|
|nico|6 6 6 6|6 6 6 6|3 3 3 3|6 6 6 6|
|nikol|6 6 6 6|6 6 6 6|4 4 4 4|6 6 6 6|
|rafa|6 6 6 6|6 6 6 6|6 6 6 6|6 6 6 6|
|seba|6 6 6 6|6 6 6 6|6 6 6 6|6 6 6 6|
|sebas|6 6 6 6|6 6 6 6|5 5 5 5|6 6 6 6|
|tori|4 4 4 4|6 6 6 6|4 4 4 4|6 6 6 6|

|Personaje|Hoja|SHA-256 del respaldo y del PNG restaurado|
|---|---|---|
|camilo|rbchef|71c35b7e8f90edfd8ee7a5f6a9389055da472b92dd00d33cd1cf5beffb40481a|
|camilo|rnchef|699b49675d61f795f1f7c0d745a230bc6f8a93ea4639f5c1b1e1915216a0c8cf|
|camilo|rnormal|e2726420a49e1c51fe8c5661476ad7d9a0afa8542b382c713c80b6bae79a08d3|
|luis|rbchef|49b7a0020cb425c03e62d58ac54d33c2e746f156f51d86b027f8c767d4ddf828|
|luis|rnchef|d2df564d2b7759401414cbde9267783ea149c7b45b71a6f2e8be5c6526853ca4|
|luis|rnormal|20abfc84ecc2ff8600e2e7f90f7d14d95a4849862b613c6b0e750d1217b61808|
|millaray|rbchef|4e2e44b0834fe3c89f98db8bdf16de0028dbc712ad55d202c9e047a5cdef49d6|
|millaray|rnchef|6bfb4e5966178248d6e383835ba4b38742f13f1343a037c01db2a90afc4a220a|
|millaray|rnormal|fdc79ba9fede7616d64887b1ec94c9328206d63a2775cec10a0abb7f04956007|
|nico|rbchef|a26a56e86c459a47a017308d0ce7f244846364fff057d7f1ea2b9509d07583e3|
|nico|rnchef|428d91548e01173c2fcf2be3b0da66446d1a31d90b31dfa307ebc19e59b52611|
|nico|rnormal|c686077786f2d9cf2873ba735f2a7e7d077b6336c5b90474478d76edd4f0935e|
|nikol|rbchef|8bcee919f9d1b4ff1efed1f6dbce082b2a99a9b31f55b7e2e674bede4b5d478b|
|nikol|rnchef|6f2656810542bde44567bc2da1f067a1a0ed06151f9de942dc3f93699fbb79c8|
|nikol|rnormal|57b035c0fc3de3c0e9f44698bd9a97089d563779b89313e09c4dda270b9f219d|
|rafa|rbchef|ccc45722b66040532ffaa533f604b9336e2a9514e0c9a07d0c1a75308e6cba68|
|rafa|rnchef|6fb8edefa18c082180057d0d3aefac3b8e49f7491239dc4de31fecc1d4610efa|
|rafa|rnormal|b8fd314bca41642dcb4f207af61d07541972935e319e91bc2b9556f2b0554673|
|seba|rbchef|e4f44bb3ce407d3be8489308f3f10447c9864c107711e0b8cb692146cbc35a9d|
|seba|rnchef|3874a76339f2d31ee1114f24728f159397df19880d192a18ba2d62e355aa0ebc|
|seba|rnormal|7a0b9ac94465e6ea9e0cb903f5da7a9be6a5d40cece42bddea7124e7f7075c33|
|sebas|rbchef|3fb3577bc143ca93d18354243500b0fdb67daf7b1da0f856f0b541235a9cafe9|
|sebas|rnchef|d83333726b0ce74694e2e7112b1236eef50f57cbd011ec0bacce39aa32090d03|
|sebas|rnormal|f506c691ac0866d30367b7967eaafe602b9223c82ef20738c52b877c9e05e1f0|
|tori|rbchef|5e84c9b76426b71132ece9d6b4ae9a611b3ac88c916f5798afc365e9f053e498|
|tori|rnchef|1718f6cdd133765e3c32d330146fd720196190b9564c83d0e2695b6ea1e5db9b|
|tori|rnormal|4be96b8b5474bc070b813698d72557ba9a3aa0b05078f0b3c4f20249a0ba3823|
