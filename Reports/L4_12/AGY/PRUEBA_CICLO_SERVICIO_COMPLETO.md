# PRUEBA_CICLO_SERVICIO_COMPLETO

Se añadieron dos pruebas EditMode en `Assets/_Projet/Scripts/Core/Editor/CicloServicioCompletoEditModeTests.cs`. Se siguieron los patrones de CoccionFlujo, ClientesCiclo, FixComandasListo y JornadaGuardados.

## Servicio y cobro

La prueba carga el Completo Italiano de nivel 1 desde Resources, desbloquea la receta y aporta los ingredientes indicados en el asset. Registra el pedido en la mesa y lo publica desde el cliente. Comprueba Pending, prepara con KitchenActor y avanza CookingStation hasta que su propio evento vincula el plato a la comanda Ready.

Tras recoger y entregar el mismo plato mediante ReceiveDishFrom, exige que el cliente esté comiendo y aún no haya pagado. Avanza manualmente WaitEatPayAndLeave con duración de comida cero. Con paciencia al 50 % se evitan la propina aleatoria y el bono de aderezo. Comprueba el incremento exacto de sellPrice (140 en el asset revisado), saldo en memoria, un solo evento satisfecho con el saldo ya abonado, comanda Delivered y una solicitud de guardado cobro_cliente. El mock conserva la lógica de RequestSaveSoon y sustituye la escritura. Se comprueban la marca dirty y cero escrituras.

## Plato quemado y corrección

Al agotar GraceSeconds se exige Burnt, comanda Pending sin vínculo, recogida y entrega rechazadas, cliente aún esperando, saldo intacto y ausencia de evento y de solicitud de cobro.

Por inspección de código, BurnDish deja isCooked en false, pero IsSafeToServe solo evalúa conservación y antigüedad. Una referencia retenida podía entrar por ReceiveDishFrom aunque la estación impidiera recogerla. Se añadió una guarda en CustomerController.ReceiveDishFrom antes de colocar el plato. Se conservaron las fórmulas, SaveData y el avance del tutorial.

## Verificación

`python Reports/Dispatch/precompila.py` terminó con código 0.

| Configuración | Errores |
| --- | ---: |
| Assembly-CSharp | 0 |
| Assembly-CSharp-Editor | 0 |
| Jugador-PC | 0 |
| Jugador-Android | 0 |

Por instrucción del usuario no se ejecutó Unity. Los resultados corresponden a compilación. La ejecución de ambos casos en EditMode queda sin verificar.
