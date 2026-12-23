#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    public static class AssetDatabasePopulator
    {
        [MenuItem("Tools/Villa del Chef/Populate ScriptableObjects from Sprites", false, 3)]
        public static void GenerateAllScriptableObjects()
        {
            EnsureDirectories();

            // 1. INGREDIENTES CULTIVABLES (Fruits & Nuts pack)
            var ingStrawberry = CreateOrUpdateIngredient("ing_strawberry", "Frutilla", IngredientCategory.Cultivable, FindSpriteByName("strawberry"), 8, 4);
            var ingApple = CreateOrUpdateIngredient("ing_apple", "Manzana Roja", IngredientCategory.Cultivable, FindSpriteByName("apple_red"), 6, 3);
            var ingLemon = CreateOrUpdateIngredient("ing_lemon", "Limón", IngredientCategory.Cultivable, FindSpriteByName("lemon"), 5, 2);
            var ingWatermelon = CreateOrUpdateIngredient("ing_watermelon", "Sandía", IngredientCategory.Cultivable, FindSpriteByName("watermelon"), 14, 7);
            var ingBanana = CreateOrUpdateIngredient("ing_banana", "Plátano", IngredientCategory.Cultivable, FindSpriteByName("banana"), 6, 3);
            var ingBlueberry = CreateOrUpdateIngredient("ing_blueberry", "Arándano", IngredientCategory.Cultivable, FindSpriteByName("blueberry"), 7, 3);
            var ingPineapple = CreateOrUpdateIngredient("ing_pineapple", "Piña", IngredientCategory.Cultivable, FindSpriteByName("pineapple"), 12, 6);
            var ingPeach = CreateOrUpdateIngredient("ing_peach", "Durazno", IngredientCategory.Cultivable, FindSpriteByName("peach"), 7, 3);
            var ingCherry = CreateOrUpdateIngredient("ing_cherry", "Cereza", IngredientCategory.Cultivable, FindSpriteByName("cherry"), 8, 4);
            var ingOrange = CreateOrUpdateIngredient("ing_orange", "Mandarina", IngredientCategory.Cultivable, FindSpriteByName("mandarin"), 6, 3);
            var ingWalnut = CreateOrUpdateIngredient("ing_walnut", "Nuez", IngredientCategory.Cultivable, FindSpriteByName("walnut"), 10, 5);

            // INGREDIENTES BÁSICOS COMPRABLES (Retrocompatibles)
            var ingBread = CreateOrUpdateIngredient("ing_bread", "Pan de Campo", IngredientCategory.Comprable, FindSpriteByName("65_loafbread"), 6, 3, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, false);
            var ingCheese = CreateOrUpdateIngredient("ing_cheese", "Queso Fundido", IngredientCategory.Comprable, FindSpriteByName("24_cheese"), 8, 4, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, false);
            var ingPotato = CreateOrUpdateIngredient("ing_potato", "Papa de Campo", IngredientCategory.Cultivable, FindSpriteByName("ing_papa_entera") ?? FindSpriteByName("77_potatochips"), 5, 2);
            var ingEgg = CreateOrUpdateIngredient("ing_egg", "Huevo de Granja", IngredientCategory.Comprable, FindSpriteByName("ing_huevo_entero") ?? FindSpriteByName("38_friedegg"), 5, 2, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, true, 0);
            var ingSalmon = CreateOrUpdateIngredient("ing_salmon", "Salmón Fresco", IngredientCategory.Carnico, FindSpriteByName("88_salmon"), 22, 11, PreparationStage.EnteroCrudo, MeatType.Pescado, PreservationState.Ambiente, true);
            var ingBacon = CreateOrUpdateIngredient("ing_bacon", "Tocino Crujiente", IngredientCategory.Carnico, FindSpriteByName("13_bacon"), 12, 6, PreparationStage.CozinadoFinal, MeatType.Cerdo, PreservationState.Ambiente, true);
            var ingChocolate = CreateOrUpdateIngredient("ing_chocolate", "Chocolate Dulce", IngredientCategory.Comprable, FindSpriteByName("26_chocolate"), 10, 5, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, false);
            var ingFlour = CreateOrUpdateIngredient("ing_flour", "Harina Sin Polvos de Hornear", IngredientCategory.Comprable, FindSpriteByName("ing_flour") ?? ingBread.icon, 8, 4, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, false, 0, CookingMethod.Ninguno, LeaveningType.HarinaSinPolvos, false);
            var ingFlourConPolvo = CreateOrUpdateIngredient("ing_flour_con_polvo", "Harina Con Polvos de Hornear", IngredientCategory.Procesado, FindSpriteByName("ing_flour_con_polvo") ?? ingFlour.icon, 12, 6, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, false, 0, CookingMethod.Ninguno, LeaveningType.HarinaConPolvos, true);
            var ingPolvoHornear = CreateOrUpdateIngredient("ing_polvo_hornear", "Polvos de Hornear", IngredientCategory.Comprable, FindSpriteByName("ing_polvo_hornear") ?? ingFlour.icon, 6, 3, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, false, 0, CookingMethod.Ninguno, LeaveningType.PolvoDeHornear, true);
            var ingLevadura = CreateOrUpdateIngredient("ing_levadura", "Levadura Activa de Panadería", IngredientCategory.Comprable, FindSpriteByName("ing_levadura") ?? ingFlour.icon, 7, 3, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, true, 0, CookingMethod.Ninguno, LeaveningType.LevaduraActiva, true);
            var ingDough = CreateOrUpdateIngredient("ing_dough", "Masa Artesanal con Levadura", IngredientCategory.Procesado, FindSpriteByName("ing_dough") ?? ingBread.icon, 14, 7, PreparationStage.MolidoProcesado, MeatType.None, PreservationState.Ambiente, false, 0, CookingMethod.Ninguno, LeaveningType.MasaFermentada, true);
            var ingSauce = CreateOrUpdateIngredient("ing_sauce", "Salsa de Tomate Casera", IngredientCategory.Procesado, FindSpriteByName("ing_sauce") ?? ingBread.icon, 10, 5, PreparationStage.MolidoProcesado, MeatType.None, PreservationState.Ambiente, false);
            var ingVienesa = CreateOrUpdateIngredient("ing_vienesa", "Vienesa Sureña", IngredientCategory.Carnico, FindSpriteByName("ing_vienesa") ?? ingBread.icon, 16, 8, PreparationStage.EnteroCrudo, MeatType.Cerdo);

            // ====================================================================
            // 1.1 DIFERENCIACIÓN COMPLETA DE CARNES Y VARIANTES DE COCCIÓN
            // ====================================================================
            // VACUNO (Beef) - Crudo, Picado, Asado, Cocido, Frito, Congelado
            var ingVacuno = CreateOrUpdateIngredient("ing_carne_vacuno", "Carne de Vacuno", IngredientCategory.Carnico, FindSpriteByName("ing_carne_vacuno") ?? FindSpriteByName("10_beef"), 18, 9, PreparationStage.EnteroCrudo, MeatType.Vacuno, PreservationState.Ambiente, true);
            var ingVacunoPicado = CreateOrUpdateIngredient("ing_vacuno_picado", "Posta de Vacuno Picada", IngredientCategory.Carnico, FindSpriteByName("ing_vacuno_picado") ?? ingVacuno.icon, 20, 10, PreparationStage.PeladoCortado, MeatType.Vacuno, PreservationState.Ambiente, true);
            var ingVacunoAsado = CreateOrUpdateIngredient("ing_vacuno_asado", "Bife de Vacuno Asado", IngredientCategory.Carnico, FindSpriteByName("ing_vacuno_asado") ?? FindSpriteByName("95_steak"), 28, 15, PreparationStage.CozinadoFinal, MeatType.Vacuno, PreservationState.Ambiente, true, 0, CookingMethod.Asado);
            var ingVacunoCocido = CreateOrUpdateIngredient("ing_vacuno_cocido", "Vacuno Cocido de Olla", IngredientCategory.Carnico, FindSpriteByName("ing_vacuno_cocido") ?? ingVacuno.icon, 26, 14, PreparationStage.CozinadoFinal, MeatType.Vacuno, PreservationState.Ambiente, true, 0, CookingMethod.Cocido);
            var ingVacunoFrito = CreateOrUpdateIngredient("ing_vacuno_frito", "Tiras de Vacuno Salteadas / Fritas", IngredientCategory.Carnico, FindSpriteByName("ing_vacuno_frito") ?? ingVacuno.icon, 27, 14, PreparationStage.CozinadoFinal, MeatType.Vacuno, PreservationState.Ambiente, true, 0, CookingMethod.Frito);
            var ingVacunoCongelado = CreateOrUpdateIngredient("ing_vacuno_congelado", "Vacuno Congelado", IngredientCategory.Conserva, FindSpriteByName("ing_vacuno_congelado") ?? ingVacuno.icon, 18, 8, PreparationStage.CongeladoPreservado, MeatType.Vacuno, PreservationState.Congelado, false);

            var ingMeat = CreateOrUpdateIngredient("ing_meat", "Carne Fresca (Vacuno)", IngredientCategory.Carnico, FindSpriteByName("ing_carne_vacuno") ?? FindSpriteByName("10_beef"), 18, 9, PreparationStage.EnteroCrudo, MeatType.Vacuno, PreservationState.Ambiente, true);
            ingMeat.frozenVariant = ingVacunoCongelado;
            ingMeat.roastedVariant = ingVacunoAsado;
            ingMeat.boiledVariant = ingVacunoCocido;
            ingMeat.friedVariant = ingVacunoFrito;

            ingVacuno.frozenVariant = ingVacunoCongelado;
            ingVacunoCongelado.thawedVariant = ingVacuno;
            ingVacuno.nextStage = ingVacunoPicado;
            ingVacunoPicado.previousStage = ingVacuno;
            ingVacunoPicado.nextStage = null;
            ingVacunoAsado.previousStage = ingVacuno;
            ingVacuno.roastedVariant = ingVacunoAsado;
            ingVacuno.boiledVariant = ingVacunoCocido;
            ingVacuno.friedVariant = ingVacunoFrito;

            // CERDO (Pork) - Crudo, Trozado, Asado, Cocido, Frito, Congelado
            var ingCerdo = CreateOrUpdateIngredient("ing_carne_cerdo", "Carne de Cerdo", IngredientCategory.Carnico, FindSpriteByName("ing_carne_cerdo") ?? FindSpriteByName("ham"), 16, 8, PreparationStage.EnteroCrudo, MeatType.Cerdo, PreservationState.Ambiente, true);
            var ingCerdoTrozado = CreateOrUpdateIngredient("ing_cerdo_trozado", "Pulpa de Cerdo Trozada", IngredientCategory.Carnico, FindSpriteByName("ing_cerdo_trozado") ?? ingCerdo.icon, 18, 9, PreparationStage.PeladoCortado, MeatType.Cerdo, PreservationState.Ambiente, true);
            var ingCerdoAsado = CreateOrUpdateIngredient("ing_cerdo_asado", "Costillar de Cerdo Asado", IngredientCategory.Carnico, FindSpriteByName("ing_cerdo_asado") ?? ingCerdo.icon, 26, 14, PreparationStage.CozinadoFinal, MeatType.Cerdo, PreservationState.Ambiente, true, 0, CookingMethod.Asado);
            var ingCerdoCocido = CreateOrUpdateIngredient("ing_cerdo_cocido", "Pulpa de Cerdo Cocida", IngredientCategory.Carnico, FindSpriteByName("ing_cerdo_cocido") ?? ingCerdo.icon, 25, 13, PreparationStage.CozinadoFinal, MeatType.Cerdo, PreservationState.Ambiente, true, 0, CookingMethod.Cocido);
            var ingCerdoFrito = CreateOrUpdateIngredient("ing_cerdo_frito", "Chicharrón de Cerdo Frito", IngredientCategory.Carnico, FindSpriteByName("ing_cerdo_frito") ?? ingCerdo.icon, 27, 14, PreparationStage.CozinadoFinal, MeatType.Cerdo, PreservationState.Ambiente, true, 0, CookingMethod.Frito);
            var ingCerdoCongelado = CreateOrUpdateIngredient("ing_cerdo_congelado", "Cerdo Congelado", IngredientCategory.Conserva, FindSpriteByName("ing_cerdo_congelado") ?? ingCerdo.icon, 16, 7, PreparationStage.CongeladoPreservado, MeatType.Cerdo, PreservationState.Congelado, false);

            ingCerdo.frozenVariant = ingCerdoCongelado;
            ingCerdoCongelado.thawedVariant = ingCerdo;
            ingCerdo.nextStage = ingCerdoTrozado;
            ingCerdoTrozado.previousStage = ingCerdo;
            ingCerdoTrozado.nextStage = null;
            ingCerdoAsado.previousStage = ingCerdo;
            ingCerdo.roastedVariant = ingCerdoAsado;
            ingCerdo.boiledVariant = ingCerdoCocido;
            ingCerdo.friedVariant = ingCerdoFrito;

            // POLLO (Chicken) - Crudo, Desmenuzado, Asado/Dorado, Cocido en Caldo, Frito Crujiente, Congelado
            var ingPollo = CreateOrUpdateIngredient("ing_carne_pollo", "Carne de Pollo de Granja", IngredientCategory.Carnico, FindSpriteByName("ing_carne_pollo") ?? FindSpriteByName("chicken_drumstick_raw"), 14, 7, PreparationStage.EnteroCrudo, MeatType.Pollo, PreservationState.Ambiente, true);
            var ingPolloDesmenuzado = CreateOrUpdateIngredient("ing_pollo_desmenuzado", "Pollo Desmenuzado", IngredientCategory.Carnico, FindSpriteByName("ing_pollo_desmenuzado") ?? ingPollo.icon, 16, 8, PreparationStage.PeladoCortado, MeatType.Pollo, PreservationState.Ambiente, true);
            var ingPolloDorado = CreateOrUpdateIngredient("ing_pollo_dorado", "Presa de Pollo Asada / Dorada", IngredientCategory.Carnico, FindSpriteByName("ing_pollo_dorado") ?? FindSpriteByName("chicken_drumstick_cooked"), 22, 12, PreparationStage.CozinadoFinal, MeatType.Pollo, PreservationState.Ambiente, true, 0, CookingMethod.Asado);
            var ingPolloCocido = CreateOrUpdateIngredient("ing_pollo_cocido", "Presa de Pollo Cocida en Caldo", IngredientCategory.Carnico, FindSpriteByName("ing_pollo_cocido") ?? ingPollo.icon, 21, 11, PreparationStage.CozinadoFinal, MeatType.Pollo, PreservationState.Ambiente, true, 0, CookingMethod.Cocido);
            var ingPolloFrito = CreateOrUpdateIngredient("ing_pollo_frito", "Pollo Frito Crujiente", IngredientCategory.Carnico, FindSpriteByName("ing_pollo_frito") ?? ingPollo.icon, 23, 12, PreparationStage.CozinadoFinal, MeatType.Pollo, PreservationState.Ambiente, true, 0, CookingMethod.Frito);
            var ingPolloCongelado = CreateOrUpdateIngredient("ing_pollo_congelado", "Pollo Congelado", IngredientCategory.Conserva, FindSpriteByName("ing_pollo_congelado") ?? ingPollo.icon, 14, 6, PreparationStage.CongeladoPreservado, MeatType.Pollo, PreservationState.Congelado, false);

            ingPollo.frozenVariant = ingPolloCongelado;
            ingPolloCongelado.thawedVariant = ingPollo;
            ingPollo.nextStage = ingPolloDesmenuzado;
            ingPolloDesmenuzado.previousStage = ingPollo;
            ingPolloDesmenuzado.nextStage = null;
            ingPolloDorado.previousStage = ingPollo;
            ingPollo.roastedVariant = ingPolloDorado;
            ingPollo.boiledVariant = ingPolloCocido;
            ingPollo.friedVariant = ingPolloFrito;

            // PESCADO / SALMÓN (Fish / Salmon) - Asado Grill, Cocido Vapor, Frito Crocante
            var ingSalmonAsado = CreateOrUpdateIngredient("ing_salmon_asado", "Salmón a la Plancha Grill", IngredientCategory.Carnico, FindSpriteByName("ing_salmon_asado") ?? ingSalmon.icon, 30, 16, PreparationStage.CozinadoFinal, MeatType.Pescado, PreservationState.Ambiente, true, 0, CookingMethod.Asado);
            var ingSalmonCocido = CreateOrUpdateIngredient("ing_salmon_cocido", "Salmón Cocido al Vapor", IngredientCategory.Carnico, FindSpriteByName("ing_salmon_cocido") ?? ingSalmon.icon, 28, 15, PreparationStage.CozinadoFinal, MeatType.Pescado, PreservationState.Ambiente, true, 0, CookingMethod.Cocido);
            var ingPescadoFrito = CreateOrUpdateIngredient("ing_pescado_frito", "Pescado Frito Crocante", IngredientCategory.Carnico, FindSpriteByName("ing_pescado_frito") ?? ingSalmon.icon, 29, 15, PreparationStage.CozinadoFinal, MeatType.Pescado, PreservationState.Ambiente, true, 0, CookingMethod.Frito);
            ingSalmon.roastedVariant = ingSalmonAsado;
            ingSalmon.boiledVariant = ingSalmonCocido;
            ingSalmon.friedVariant = ingPescadoFrito;

            // VIENESA (Sausage) - Asada Grill, Cocida en Agua, Frita Dorada
            var ingVienesaAsada = CreateOrUpdateIngredient("ing_vienesa_asada", "Vienesa Asada a la Parrilla", IngredientCategory.Carnico, FindSpriteByName("ing_vienesa_asada") ?? ingVienesa.icon, 20, 10, PreparationStage.CozinadoFinal, MeatType.Cerdo, PreservationState.Ambiente, true, 0, CookingMethod.Asado);
            var ingVienesaCocida = CreateOrUpdateIngredient("ing_vienesa_cocida", "Vienesa Cocida en Agua", IngredientCategory.Carnico, FindSpriteByName("ing_vienesa_cocida") ?? ingVienesa.icon, 19, 9, PreparationStage.CozinadoFinal, MeatType.Cerdo, PreservationState.Ambiente, true, 0, CookingMethod.Cocido);
            var ingVienesaFrita = CreateOrUpdateIngredient("ing_vienesa_frita", "Vienesa Frita Dorada", IngredientCategory.Carnico, FindSpriteByName("ing_vienesa_frita") ?? ingVienesa.icon, 20, 10, PreparationStage.CozinadoFinal, MeatType.Cerdo, PreservationState.Ambiente, true, 0, CookingMethod.Frito);
            ingVienesa.roastedVariant = ingVienesaAsada;
            ingVienesa.boiledVariant = ingVienesaCocida;
            ingVienesa.friedVariant = ingVienesaFrita;

            // ====================================================================
            // 1.2 VERDURAS: FRESCA, LAVADA, CONGELADA Y VARIANTES DE COCCIÓN
            // ====================================================================
            // PAPA (Potato) - Asada Brasas, Cocida Olla, Frita Bastón, Lavada, Congelada
            var ingPapaLavada = CreateOrUpdateIngredient("ing_papa_lavada", "Papa de Campo Lavada", IngredientCategory.Cultivable, FindSpriteByName("ing_papa_lavada") ?? ingPotato.icon, 7, 3, PreparationStage.LavadoHigienico, MeatType.None, PreservationState.Lavado, true, 10);
            var ingPapaCongelada = CreateOrUpdateIngredient("ing_papa_congelada", "Papa Congelada", IngredientCategory.Conserva, FindSpriteByName("ing_papa_congelada") ?? ingPotato.icon, 6, 2, PreparationStage.CongeladoPreservado, MeatType.None, PreservationState.Congelado, false);
            var ingPapaAsada = CreateOrUpdateIngredient("ing_papa_asada", "Papa Asada a las Brasas", IngredientCategory.Cultivable, FindSpriteByName("ing_papa_asada") ?? ingPotato.icon, 10, 5, PreparationStage.CozinadoFinal, MeatType.None, PreservationState.Ambiente, true, 0, CookingMethod.Asado);
            var ingPapaCocida = CreateOrUpdateIngredient("ing_papa_cocida", "Papa Cocida de Olla", IngredientCategory.Cultivable, FindSpriteByName("ing_papa_cocida") ?? ingPotato.icon, 9, 4, PreparationStage.CozinadoFinal, MeatType.None, PreservationState.Ambiente, true, 0, CookingMethod.Cocido);
            var ingPapaFrita = CreateOrUpdateIngredient("ing_papa_frita", "Papas Fritas Crujientes", IngredientCategory.Procesado, FindSpriteByName("ing_papa_frita") ?? ingPotato.icon, 12, 6, PreparationStage.CozinadoFinal, MeatType.None, PreservationState.Ambiente, true, 0, CookingMethod.Frito);
            ingPotato.washedVariant = ingPapaLavada;
            ingPotato.frozenVariant = ingPapaCongelada;
            ingPotato.roastedVariant = ingPapaAsada;
            ingPotato.boiledVariant = ingPapaCocida;
            ingPotato.friedVariant = ingPapaFrita;

            // TOMATE (Tomato)
            var ingTomate = CreateOrUpdateIngredient("ing_tomate", "Tomate Limachino", IngredientCategory.Cultivable, FindSpriteByName("ing_tomate_entero") ?? FindSpriteByName("tomato") ?? ingPotato.icon, 6, 3, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, true);
            var ingTomateLavado = CreateOrUpdateIngredient("ing_tomate_lavado", "Tomate Limachino Lavado", IngredientCategory.Cultivable, FindSpriteByName("ing_tomate_lavado") ?? ingTomate.icon, 8, 4, PreparationStage.LavadoHigienico, MeatType.None, PreservationState.Lavado, true, 15);
            var ingTomatePicado = CreateOrUpdateIngredient("ing_tomate_picado", "Tomate Limachino Picado", IngredientCategory.Procesado, FindSpriteByName("ing_tomate_picado") ?? ingTomate.icon, 9, 4, PreparationStage.PeladoCortado);
            var ingTomateCongelado = CreateOrUpdateIngredient("ing_tomate_congelado", "Tomate Congelado", IngredientCategory.Conserva, FindSpriteByName("ing_tomate_congelado") ?? ingTomate.icon, 7, 3, PreparationStage.CongeladoPreservado, MeatType.None, PreservationState.Congelado, false);
            ingTomate.washedVariant = ingTomateLavado;
            ingTomate.frozenVariant = ingTomateCongelado;
            ingTomateLavado.nextStage = ingTomatePicado;
            ingTomatePicado.previousStage = ingTomateLavado;

            // CHOCLO (Corn) - Asado, Cocido, Lavado, Pastelera, Congelado
            var ingChoclo = CreateOrUpdateIngredient("ing_choclo", "Choclo Tierno", IngredientCategory.Cultivable, FindSpriteByName("ing_choclo_entero") ?? FindSpriteByName("corn") ?? ingPotato.icon, 8, 4, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, true);
            var ingChocloLavado = CreateOrUpdateIngredient("ing_choclo_lavado", "Choclo Tierno Lavado", IngredientCategory.Cultivable, FindSpriteByName("ing_choclo_lavado") ?? ingChoclo.icon, 10, 5, PreparationStage.LavadoHigienico, MeatType.None, PreservationState.Lavado, true, 15);
            var ingChocloPastelera = CreateOrUpdateIngredient("ing_choclo_pastelera", "Pastelera de Choclo con Albahaca", IngredientCategory.Procesado, FindSpriteByName("ing_choclo_pastelera") ?? ingChoclo.icon, 16, 8, PreparationStage.MolidoProcesado);
            var ingChocloCongelado = CreateOrUpdateIngredient("ing_choclo_congelado", "Choclo Congelado", IngredientCategory.Conserva, FindSpriteByName("ing_choclo_congelado") ?? ingChoclo.icon, 9, 4, PreparationStage.CongeladoPreservado, MeatType.None, PreservationState.Congelado, false);
            var ingChocloAsado = CreateOrUpdateIngredient("ing_choclo_asado", "Choclo Asado a las Brasas", IngredientCategory.Cultivable, FindSpriteByName("ing_choclo_asado") ?? ingChoclo.icon, 12, 6, PreparationStage.CozinadoFinal, MeatType.None, PreservationState.Ambiente, true, 0, CookingMethod.Asado);
            var ingChocloCocido = CreateOrUpdateIngredient("ing_choclo_cocido", "Choclo Cocido Tierno", IngredientCategory.Cultivable, FindSpriteByName("ing_choclo_cocido") ?? ingChoclo.icon, 11, 5, PreparationStage.CozinadoFinal, MeatType.None, PreservationState.Ambiente, true, 0, CookingMethod.Cocido);
            ingChoclo.washedVariant = ingChocloLavado;
            ingChoclo.frozenVariant = ingChocloCongelado;
            ingChoclo.roastedVariant = ingChocloAsado;
            ingChoclo.boiledVariant = ingChocloCocido;
            ingChocloLavado.nextStage = ingChocloPastelera;
            ingChocloPastelera.previousStage = ingChocloLavado;

            // PALTA (Avocado)
            var ingPalta = CreateOrUpdateIngredient("ing_palta", "Palta Hass", IngredientCategory.Cultivable, FindSpriteByName("ing_palta_entera") ?? FindSpriteByName("avocado_whole") ?? ingPotato.icon, 10, 5, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, true);
            var ingPaltaLavada = CreateOrUpdateIngredient("ing_palta_lavada", "Palta Hass Lavada", IngredientCategory.Cultivable, FindSpriteByName("ing_palta_lavada") ?? ingPalta.icon, 12, 6, PreparationStage.LavadoHigienico, MeatType.None, PreservationState.Lavado, true, 15);
            var ingPaltaMolida = CreateOrUpdateIngredient("ing_palta_molida", "Palta Molida para Completos", IngredientCategory.Procesado, FindSpriteByName("ing_palta_molida") ?? ingPalta.icon, 14, 7, PreparationStage.MolidoProcesado);
            var ingPaltaCongelada = CreateOrUpdateIngredient("ing_palta_congelada", "Palta Congelada", IngredientCategory.Conserva, FindSpriteByName("ing_palta_congelada") ?? ingPalta.icon, 11, 5, PreparationStage.CongeladoPreservado, MeatType.None, PreservationState.Congelado, false);
            ingPalta.washedVariant = ingPaltaLavada;
            ingPalta.frozenVariant = ingPaltaCongelada;
            ingPaltaLavada.nextStage = ingPaltaMolida;
            ingPaltaMolida.previousStage = ingPaltaLavada;

            // CEBOLLA (Onion) - Asada, Frita Sofrito, Lavada, Picada, Congelada
            var ingCebolla = CreateOrUpdateIngredient("ing_cebolla", "Cebolla Criolla", IngredientCategory.Comprable, FindSpriteByName("ing_cebolla_entera") ?? FindSpriteByName("onion_brown") ?? ingPotato.icon, 5, 2, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, true);
            var ingCebollaLavada = CreateOrUpdateIngredient("ing_cebolla_lavada", "Cebolla Criolla Lavada", IngredientCategory.Comprable, FindSpriteByName("ing_cebolla_lavada") ?? ingCebolla.icon, 7, 3, PreparationStage.LavadoHigienico, MeatType.None, PreservationState.Lavado, true, 15);
            var ingCebollaPicada = CreateOrUpdateIngredient("ing_cebolla_picada", "Cebolla Criolla Picada", IngredientCategory.Procesado, FindSpriteByName("ing_cebolla_picada") ?? ingCebolla.icon, 8, 4, PreparationStage.PeladoCortado);
            var ingCebollaCongelada = CreateOrUpdateIngredient("ing_cebolla_congelada", "Cebolla Congelada", IngredientCategory.Conserva, FindSpriteByName("ing_cebolla_congelada") ?? ingCebolla.icon, 6, 2, PreparationStage.CongeladoPreservado, MeatType.None, PreservationState.Congelado, false);
            var ingCebollaAsada = CreateOrUpdateIngredient("ing_cebolla_asada", "Cebolla Asada Caramelizada", IngredientCategory.Comprable, FindSpriteByName("ing_cebolla_asada") ?? ingCebolla.icon, 10, 5, PreparationStage.CozinadoFinal, MeatType.None, PreservationState.Ambiente, true, 0, CookingMethod.Asado);
            var ingCebollaFrita = CreateOrUpdateIngredient("ing_cebolla_frita", "Sofrito de Cebolla Frita", IngredientCategory.Procesado, FindSpriteByName("ing_cebolla_frita") ?? ingCebolla.icon, 11, 5, PreparationStage.CozinadoFinal, MeatType.None, PreservationState.Ambiente, true, 0, CookingMethod.Frito);
            ingCebolla.washedVariant = ingCebollaLavada;
            ingCebolla.frozenVariant = ingCebollaCongelada;
            ingCebolla.roastedVariant = ingCebollaAsada;
            ingCebolla.friedVariant = ingCebollaFrita;
            ingCebollaLavada.nextStage = ingCebollaPicada;
            ingCebollaPicada.previousStage = ingCebollaLavada;

            // HUEVO (Egg) - Crudo, Frito a la Sartén, Cocido Duro
            var ingHuevoFrito = CreateOrUpdateIngredient("ing_huevo_frito", "Huevo Frito a la Sartén", IngredientCategory.Procesado, FindSpriteByName("ing_huevo_frito") ?? ingEgg.icon, 8, 4, PreparationStage.CozinadoFinal, MeatType.None, PreservationState.Ambiente, true, 0, CookingMethod.Frito);
            var ingHuevoCocido = CreateOrUpdateIngredient("ing_huevo_cocido", "Huevo Duro Cocido", IngredientCategory.Procesado, FindSpriteByName("ing_huevo_cocido") ?? ingEgg.icon, 8, 4, PreparationStage.CozinadoFinal, MeatType.None, PreservationState.Ambiente, true, 0, CookingMethod.Cocido);
            ingEgg.friedVariant = ingHuevoFrito;
            ingEgg.boiledVariant = ingHuevoCocido;

            // LECHUGA
            var ingLettuceCosechada = CreateOrUpdateIngredient("ing_lettuce_cosechada", "Lechuga Costina Cosechada", IngredientCategory.Cultivable, FindSpriteByName("ing_lettuce_cosechada") ?? FindSpriteByName("lettuce") ?? ingPotato.icon, 6, 3, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, true);
            var ingLettuceLavada = CreateOrUpdateIngredient("ing_lettuce_lavada", "Lechuga Costina Lavada", IngredientCategory.Cultivable, FindSpriteByName("ing_lettuce_lavada") ?? ingLettuceCosechada.icon, 8, 4, PreparationStage.LavadoHigienico, MeatType.None, PreservationState.Lavado, true, 20);
            var ingLettuceCongelada = CreateOrUpdateIngredient("ing_lettuce_congelada", "Lechuga Congelada", IngredientCategory.Conserva, FindSpriteByName("ing_lettuce_congelada") ?? ingLettuceCosechada.icon, 7, 3, PreparationStage.CongeladoPreservado, MeatType.None, PreservationState.Congelado, false);
            ingLettuceCosechada.washedVariant = ingLettuceLavada;
            ingLettuceCosechada.frozenVariant = ingLettuceCongelada;

            // PAPA Y ZAPALLO (LAVADOS Y CONGELADOS)
            var ingZapallo = CreateOrUpdateIngredient("ing_zapallo", "Zapallo Camote", IngredientCategory.Cultivable, FindSpriteByName("ing_zapallo") ?? FindSpriteByName("pumpkin") ?? ingPotato.icon, 7, 3, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, true);
            var ingZapalloLavado = CreateOrUpdateIngredient("ing_zapallo_lavado", "Zapallo Camote Lavado", IngredientCategory.Cultivable, FindSpriteByName("ing_zapallo_lavado") ?? ingZapallo.icon, 9, 4, PreparationStage.LavadoHigienico, MeatType.None, PreservationState.Lavado, true, 15);
            var ingZapalloCongelado = CreateOrUpdateIngredient("ing_zapallo_congelado", "Zapallo Congelado", IngredientCategory.Conserva, FindSpriteByName("ing_zapallo_congelado") ?? ingZapallo.icon, 8, 3, PreparationStage.CongeladoPreservado, MeatType.None, PreservationState.Congelado, false);
            ingZapallo.washedVariant = ingZapalloLavado;
            ingZapallo.frozenVariant = ingZapalloCongelado;

            // OTROS INGREDIENTES
            var ingPorotos = CreateOrUpdateIngredient("ing_porotos", "Porotos Granados", IngredientCategory.Cultivable, FindSpriteByName("ing_porotos") ?? ingPotato.icon, 7, 3, PreparationStage.EnteroCrudo);
            var ingMote = CreateOrUpdateIngredient("ing_mote", "Mote de Trigo", IngredientCategory.Comprable, FindSpriteByName("ing_mote") ?? ingBread.icon, 6, 3, PreparationStage.EnteroCrudo);
            var ingHuesillo = CreateOrUpdateIngredient("ing_huesillo", "Huesillos Secos", IngredientCategory.Cultivable, FindSpriteByName("ing_huesillo") ?? ingApple.icon, 8, 4, PreparationStage.EnteroCrudo);
            var ingPinoCarne = CreateOrUpdateIngredient("ing_pino_carne", "Pino Tradicional Chileno", IngredientCategory.Procesado, FindSpriteByName("ing_pino_carne") ?? ingMeat.icon, 28, 14, PreparationStage.CozinadoFinal);
            var ingMasaAmasada = CreateOrUpdateIngredient("ing_masa_amasada", "Masa de Empanada Amasada", IngredientCategory.Procesado, FindSpriteByName("ing_masa_amasada") ?? ingBread.icon, 16, 8, PreparationStage.CozinadoFinal);

            // NUEVOS INGREDIENTES ARTESANALES
            var ingArroz = CreateOrUpdateIngredient("ing_arroz", "Arroz Blanco Graneado", IngredientCategory.Comprable, FindSpriteByName("ing_arroz") ?? ingBread.icon, 10, 5, PreparationStage.EnteroCrudo);
            var ingNori = CreateOrUpdateIngredient("ing_nori", "Alga Nori Tostada", IngredientCategory.Comprable, FindSpriteByName("ing_nori") ?? ingBread.icon, 12, 6, PreparationStage.EnteroCrudo);
            var ingFideosRamen = CreateOrUpdateIngredient("ing_fideos_ramen", "Fideos Ramen Artesanales", IngredientCategory.Procesado, FindSpriteByName("ing_fideos_ramen") ?? ingBread.icon, 16, 8, PreparationStage.PeladoCortado);
            var ingCaldo = CreateOrUpdateIngredient("ing_caldo", "Caldo Concentrado de Campo", IngredientCategory.Procesado, FindSpriteByName("ing_caldo") ?? ingMeat.icon, 14, 7, PreparationStage.CozinadoFinal);
            var ingTortilla = CreateOrUpdateIngredient("ing_tortilla", "Tortillas de Maíz Tradicionales", IngredientCategory.Procesado, FindSpriteByName("ing_tortilla") ?? ingBread.icon, 12, 6, PreparationStage.CozinadoFinal);
            var ingLeche = CreateOrUpdateIngredient("ing_leche", "Leche Fresca de Granja", IngredientCategory.Comprable, FindSpriteByName("ing_leche") ?? ingBread.icon, 12, 6, PreparationStage.EnteroCrudo);
            var ingLettuce = CreateOrUpdateIngredient("ing_lettuce", "Lechuga Costina Fresca", IngredientCategory.Cultivable, FindSpriteByName("ing_lettuce") ?? ingLettuceCosechada.icon, 8, 4, PreparationStage.EnteroCrudo);

            // ADEREZOS & SALSAS CASERAS (FASE ARTESANAL)
            var ingMayonesa = CreateOrUpdateIngredient("ing_mayonesa", "Mayonesa Casera al Huevo", IngredientCategory.Aderezo, FindSpriteByName("ing_mayonesa") ?? ingEgg.icon, 12, 6, PreparationStage.MolidoProcesado, MeatType.None, PreservationState.Ambiente, true, 5);
            var ingKetchup = CreateOrUpdateIngredient("ing_ketchup", "Kétchup Casero de Tomate", IngredientCategory.Aderezo, FindSpriteByName("ing_ketchup") ?? ingTomate.icon, 10, 5, PreparationStage.MolidoProcesado, MeatType.None, PreservationState.Ambiente, true, 5);
            var ingMostaza = CreateOrUpdateIngredient("ing_mostaza", "Mostaza Criolla en Grano", IngredientCategory.Aderezo, FindSpriteByName("ing_mostaza") ?? ingEgg.icon, 11, 5, PreparationStage.MolidoProcesado, MeatType.None, PreservationState.Ambiente, true, 5);
            var ingPebre = CreateOrUpdateIngredient("ing_pebre", "Pebre Chileno Tradicional", IngredientCategory.Aderezo, FindSpriteByName("ing_pebre") ?? ingTomate.icon, 14, 7, PreparationStage.MolidoProcesado, MeatType.None, PreservationState.Ambiente, true, 5);
            var ingChimichurri = CreateOrUpdateIngredient("ing_chimichurri", "Chimichurri Campesino", IngredientCategory.Aderezo, FindSpriteByName("ing_chimichurri") ?? ingCebolla.icon, 13, 6, PreparationStage.MolidoProcesado, MeatType.None, PreservationState.Ambiente, true, 5);
            var ingSalsaTartara = CreateOrUpdateIngredient("ing_salsa_tartara", "Salsa Tártara Casera", IngredientCategory.Aderezo, FindSpriteByName("ing_salsa_tartara") ?? ingEgg.icon, 15, 7, PreparationStage.MolidoProcesado, MeatType.None, PreservationState.Ambiente, true, 5);
            var ingAjiChileno = CreateOrUpdateIngredient("ing_aji_chileno", "Pasta de Ají Chileno", IngredientCategory.Aderezo, FindSpriteByName("ing_aji_chileno") ?? ingTomate.icon, 12, 6, PreparationStage.MolidoProcesado, MeatType.None, PreservationState.Ambiente, true, 5);

            // INGREDIENTES PARA LA BIBLIOTECA GASTRONÓMICA CHILENA COMPLETA
            var ingMariscos = CreateOrUpdateIngredient("ing_mariscos", "Surtido de Mariscos", IngredientCategory.Carnico, FindSpriteByName("ing_mariscos") ?? FindSpriteByName("88_salmon"), 24, 12, PreparationStage.EnteroCrudo, MeatType.Pescado);
            var ingCamaron = CreateOrUpdateIngredient("ing_camaron", "Camarón Costero", IngredientCategory.Carnico, FindSpriteByName("ing_camaron") ?? FindSpriteByName("88_salmon"), 26, 13, PreparationStage.EnteroCrudo, MeatType.Pescado);
            var ingCongrio = CreateOrUpdateIngredient("ing_congrio", "Congrio Colorado", IngredientCategory.Carnico, FindSpriteByName("ing_congrio") ?? FindSpriteByName("88_salmon"), 28, 14, PreparationStage.EnteroCrudo, MeatType.Pescado);
            var ingJaiba = CreateOrUpdateIngredient("ing_jaiba", "Carne de Jaiba", IngredientCategory.Carnico, FindSpriteByName("ing_jaiba") ?? FindSpriteByName("88_salmon"), 30, 15, PreparationStage.EnteroCrudo, MeatType.Pescado);
            var ingMachas = CreateOrUpdateIngredient("ing_machas", "Machas Frescas", IngredientCategory.Carnico, FindSpriteByName("ing_machas") ?? FindSpriteByName("88_salmon"), 27, 13, PreparationStage.EnteroCrudo, MeatType.Pescado);
            var ingLonganiza = CreateOrUpdateIngredient("ing_longaniza", "Longaniza de Chillán", IngredientCategory.Carnico, FindSpriteByName("ing_longaniza") ?? ingVienesa.icon, 22, 11, PreparationStage.EnteroCrudo, MeatType.Cerdo);
            var ingPrieta = CreateOrUpdateIngredient("ing_prieta", "Prieta Campesina", IngredientCategory.Carnico, FindSpriteByName("ing_prieta") ?? ingVienesa.icon, 20, 10, PreparationStage.EnteroCrudo, MeatType.Cerdo);
            var ingLentejas = CreateOrUpdateIngredient("ing_lentejas", "Lentejas de Campo", IngredientCategory.Cultivable, FindSpriteByName("ing_lentejas") ?? ingPorotos.icon, 8, 4);
            var ingZanahoria = CreateOrUpdateIngredient("ing_zanahoria", "Zanahoria Fresca", IngredientCategory.Cultivable, FindSpriteByName("ing_zanahoria") ?? ingPotato.icon, 6, 3);
            var ingChancaca = CreateOrUpdateIngredient("ing_chancaca", "Chancaca Tradicional", IngredientCategory.Comprable, FindSpriteByName("ing_chancaca") ?? ingChocolate.icon, 10, 5);
            var ingAzucar = CreateOrUpdateIngredient("ing_azucar", "Azúcar Blanca", IngredientCategory.Comprable, FindSpriteByName("ing_azucar") ?? ingFlour.icon, 6, 3);
            var ingChucrut = CreateOrUpdateIngredient("ing_chucrut", "Chucrut en Conserva", IngredientCategory.Procesado, FindSpriteByName("ing_chucrut") ?? ingLettuce.icon, 8, 4);
            var ingAlbahaca = CreateOrUpdateIngredient("ing_albahaca", "Albahaca Fresca", IngredientCategory.Cultivable, FindSpriteByName("ing_albahaca") ?? ingLettuce.icon, 5, 2);

            // ====================================================================
            // 1.3 CICLO ORGÁNICO & SUBPRODUCTOS DE PRESERVACIÓN
            // ====================================================================
            var ingComidaDescompuesta = CreateOrUpdateIngredient("ing_comida_descompuesta", "Comida Descompuesta", IngredientCategory.Procesado, FindSpriteByName("ing_comida_descompuesta") ?? FindSpriteByName("tools"), 0, 1, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Descompuesto, false);
            var ingFertilizante = CreateOrUpdateIngredient("ing_fertilizante_organico", "Fertilizante Orgánico", IngredientCategory.Procesado, FindSpriteByName("ing_fertilizante_organico") ?? FindSpriteByName("star"), 25, 12, PreparationStage.CozinadoFinal, MeatType.None, PreservationState.Ambiente, false);

            // 2. ESTACIONES DE COCINA (con los nuevos sprites de professional_kitchen)
            CreateOrUpdateStation("station_cocina", "Cocina a Gas Profesional", StationType.Cocina, FindSpriteByName("station_stove_pro") ?? FindSpriteByName("tools"));
            CreateOrUpdateStation("station_parrilla", "Parrilla de Carbón Industrial", StationType.Parrilla, FindSpriteByName("station_grill_iron") ?? FindSpriteByName("10_beef"));
            CreateOrUpdateStation("station_horno", "Horno de Piedra y Acero", StationType.Horno, FindSpriteByName("station_oven_stone") ?? FindSpriteByName("81_pizza"));
            CreateOrUpdateStation("station_freidora", "Freidora Profesional", StationType.Freidora, FindSpriteByName("station_fryer_basket") ?? FindSpriteByName("44_frenchfries"));
            CreateOrUpdateStation("station_cafetera", "Cafetera Espresso", StationType.Cafetera, FindSpriteByName("coffee_maker_front") ?? FindSpriteByName("tools"));
            CreateOrUpdateStation("station_refrigerador", "Refrigerador Industrial", StationType.Refrigerador, FindSpriteByName("station_refrigerator_tall") ?? FindSpriteByName("tools"));
            CreateOrUpdateStation("station_fregadero", "Fregadero Doble de Acero", StationType.Fregadero, FindSpriteByName("station_sink_double") ?? FindSpriteByName("tools"));

            // 3. RECETAS COMPLETAS CON VARIANTES CULINARIAS (ASADA, FRITA, COCIDA)
            // Hamburguesa Clásica (Carne Vacuno Asada a la Parrilla con Mayonesa Casera)
            CreateOrUpdateRecipe("rec_burger", "Hamburguesa Clásica", StationType.Parrilla, 12f, 130, 25,
                FindSpriteByName("15_burger"),
                FindSpriteByName("16_burger_dish"),
                new[] { (ingBread, 1), (ingVacunoAsado, 1), (ingCheese, 1), (ingLettuce, 1), (ingMayonesa, 1) });

            // Papas Fritas Crujientes con Kétchup Casero (Papas Fritas en Freidora)
            CreateOrUpdateRecipe("rec_fries", "Papas Fritas Crujientes", StationType.Freidora, 8f, 80, 15,
                FindSpriteByName("44_frenchfries"),
                FindSpriteByName("45_frenchfries_dish"),
                new[] { (ingPapaFrita, 2), (ingKetchup, 1) });

            // Pizza Margarita
            CreateOrUpdateRecipe("rec_pizza", "Pizza Margarita", StationType.Horno, 20f, 190, 40,
                FindSpriteByName("81_pizza"),
                FindSpriteByName("82_pizza_dish"),
                new[] { (ingDough, 1), (ingSauce, 1), (ingCheese, 2) });

            // Bife Asado con Papa Asada a las Brasas
            CreateOrUpdateRecipe("rec_steak", "Bife de Lomo Jugoso", StationType.Parrilla, 16f, 220, 45,
                FindSpriteByName("95_steak"),
                FindSpriteByName("96_steak_dish"),
                new[] { (ingVacunoAsado, 2), (ingPapaAsada, 1) });

            // Tacos con Carne de Vacuno Asada
            CreateOrUpdateRecipe("rec_tacos", "Tacos con Carne y Queso", StationType.Parrilla, 14f, 160, 30,
                FindSpriteByName("99_taco"),
                FindSpriteByName("100_taco_dish"),
                new[] { (ingTortilla, 1), (ingVacunoAsado, 1), (ingCheese, 1) });

            // Tarta de Frutillas
            CreateOrUpdateRecipe("rec_strawberry_cake", "Tarta de Frutillas Frescas", StationType.Horno, 22f, 240, 50,
                FindSpriteByName("90_strawberrycake"),
                FindSpriteByName("91_strawberrycake_dish"),
                new[] { (ingDough, 1), (ingStrawberry, 3), (ingCheese, 1), (ingLeche, 1) });

            // Tarta de Manzana
            CreateOrUpdateRecipe("rec_apple_pie", "Pie de Manzana Horneado", StationType.Horno, 18f, 175, 35,
                FindSpriteByName("05_apple_pie"),
                FindSpriteByName("06_apple_pie_dish"),
                new[] { (ingDough, 1), (ingApple, 3) });

            // Tarta de Limón
            CreateOrUpdateRecipe("rec_lemon_pie", "Pie de Limón Merengado", StationType.Horno, 16f, 165, 32,
                FindSpriteByName("63_lemonpie"),
                FindSpriteByName("64_lemonpie_dish"),
                new[] { (ingDough, 1), (ingLemon, 3), (ingEgg, 1) });

            // Sushi Rolls con Salmón
            CreateOrUpdateRecipe("rec_sushi", "Rolls de Salmón", StationType.Cocina, 15f, 210, 42,
                FindSpriteByName("97_sushi"),
                FindSpriteByName("98_sushi_dish"),
                new[] { (ingSalmon, 1), (ingArroz, 1), (ingNori, 1) });

            // Hot Dog con Salchicha Vienesa Asada
            CreateOrUpdateRecipe("rec_hotdog", "Hot Dog Americano", StationType.Parrilla, 10f, 110, 20,
                FindSpriteByName("54_hotdog"),
                FindSpriteByName("56_hotdog_dish"),
                new[] { (ingBread, 1), (ingVienesaAsada, 1), (ingSauce, 1) });

            // Ramen con Cerdo Asado y Huevo Cocido
            CreateOrUpdateRecipe("rec_ramen", "Ramen Tradicional", StationType.Cocina, 16f, 185, 38,
                FindSpriteByName("87_ramen"),
                FindSpriteByName("87_ramen"),
                new[] { (ingCerdoAsado, 1), (ingHuevoCocido, 1), (ingFideosRamen, 1), (ingCaldo, 1) });

            // Waffles
            CreateOrUpdateRecipe("rec_waffle", "Waffles con Frutas", StationType.Cocina, 10f, 125, 24,
                FindSpriteByName("101_waffle"),
                FindSpriteByName("102_waffle_dish"),
                new[] { (ingDough, 1), (ingStrawberry, 1), (ingBanana, 1), (ingLeche, 1) });

            // --- GASTRONOMÍA CHILENA TRADICIONAL COMPLETA (50 PREPARACIONES DE REFERENCIA) ---
            // 1. Completo italiano
            CreateOrUpdateRecipe("rec_completo_italiano", "Completo Italiano", StationType.Parrilla, 10f, 140, 28,
                FindSpriteByName("rec_completo_italiano") ?? FindSpriteByName("54_hotdog"),
                FindSpriteByName("rec_completo_italiano") ?? FindSpriteByName("56_hotdog_dish"),
                new[] { (ingBread, 1), (ingVienesaCocida, 1), (ingPaltaMolida, 1), (ingTomatePicado, 1), (ingMayonesa, 1) },
                null, 1, RecipeCategory.PlatoPrincipal, "Clásico completo chileno con vienesa, palta molida, tomate fresco y mayonesa casera.");

            // 2. Completo dinámico
            CreateOrUpdateRecipe("rec_completo_dinamico", "Completo Dinámico", StationType.Parrilla, 11f, 155, 30,
                FindSpriteByName("rec_completo_dinamico") ?? FindSpriteByName("54_hotdog"),
                FindSpriteByName("rec_completo_dinamico") ?? FindSpriteByName("56_hotdog_dish"),
                new[] { (ingBread, 1), (ingVienesaCocida, 1), (ingPaltaMolida, 1), (ingTomatePicado, 1), (ingChucrut, 1), (ingMayonesa, 1) },
                null, 3, RecipeCategory.PlatoPrincipal, "Completo cargado con vienesa, palta, tomate, chucrut y mayonesa.");

            // 3. Completo completo
            CreateOrUpdateRecipe("rec_completo_completo", "Completo Completo", StationType.Parrilla, 10f, 145, 29,
                FindSpriteByName("rec_completo_completo") ?? FindSpriteByName("54_hotdog"),
                FindSpriteByName("rec_completo_completo") ?? FindSpriteByName("56_hotdog_dish"),
                new[] { (ingBread, 1), (ingVienesaCocida, 1), (ingTomatePicado, 1), (ingChucrut, 1), (ingMayonesa, 1) },
                null, 2, RecipeCategory.PlatoPrincipal, "La fórmula tradicional con vienesa, tomate, chucrut crocante y mayonesa.");

            // 4. As italiano
            CreateOrUpdateRecipe("rec_as_italiano", "As Italiano", StationType.Parrilla, 11f, 160, 32,
                FindSpriteByName("rec_as_italiano") ?? FindSpriteByName("54_hotdog"),
                FindSpriteByName("rec_as_italiano") ?? FindSpriteByName("56_hotdog_dish"),
                new[] { (ingBread, 1), (ingVacunoFrito, 1), (ingPaltaMolida, 1), (ingTomatePicado, 1), (ingMayonesa, 1) },
                null, 2, RecipeCategory.PlatoPrincipal, "Carne de vacuno salteada en pan de completo con palta y tomate fresco.");

            // 5. Churrasco italiano
            CreateOrUpdateRecipe("rec_churrasco_italiano", "Churrasco Italiano", StationType.Parrilla, 12f, 175, 35,
                FindSpriteByName("rec_churrasco_italiano") ?? FindSpriteByName("15_burger"),
                FindSpriteByName("rec_churrasco_italiano") ?? FindSpriteByName("16_burger_dish"),
                new[] { (ingBread, 1), (ingVacunoAsado, 1), (ingPaltaMolida, 1), (ingTomatePicado, 1), (ingMayonesa, 1) },
                null, 4, RecipeCategory.PlatoPrincipal, "Finas láminas de vacuno a la plancha con suave palta y tomate en pan frica.");

            // 6. Chacarero
            CreateOrUpdateRecipe("rec_chacarero", "Chacarero Tradicional", StationType.Parrilla, 13f, 180, 36,
                FindSpriteByName("rec_chacarero") ?? FindSpriteByName("15_burger"),
                FindSpriteByName("rec_chacarero") ?? FindSpriteByName("16_burger_dish"),
                new[] { (ingBread, 1), (ingVacunoAsado, 1), (ingPorotos, 1), (ingTomatePicado, 1), (ingAjiChileno, 1) },
                null, 4, RecipeCategory.PlatoPrincipal, "Churrasco con porotos verdes, rodajas de tomate y ají verde.");

            // 7. Barros Luco
            CreateOrUpdateRecipe("rec_barros_luco", "Barros Luco", StationType.Parrilla, 10f, 165, 33,
                FindSpriteByName("rec_barros_luco") ?? FindSpriteByName("15_burger"),
                FindSpriteByName("rec_barros_luco") ?? FindSpriteByName("16_burger_dish"),
                new[] { (ingBread, 1), (ingVacunoAsado, 1), (ingCheese, 2) },
                null, 4, RecipeCategory.PlatoPrincipal, "Legendario sándwich de churrasco de vacuno caliente y queso derretido.");

            // 8. Barros Jarpa
            CreateOrUpdateRecipe("rec_barros_jarpa", "Barros Jarpa", StationType.Parrilla, 8f, 140, 28,
                FindSpriteByName("rec_barros_jarpa") ?? FindSpriteByName("15_burger"),
                FindSpriteByName("rec_barros_jarpa") ?? FindSpriteByName("16_burger_dish"),
                new[] { (ingBread, 1), (ingCerdoCocido, 1), (ingCheese, 2) },
                null, 3, RecipeCategory.PlatoPrincipal, "Tostón caliente con jamón o cerdo tierno y abundante queso fundido.");

            // 9. Lomito italiano
            CreateOrUpdateRecipe("rec_lomito_italiano", "Lomito Italiano", StationType.Parrilla, 12f, 175, 35,
                FindSpriteByName("rec_lomito_italiano") ?? FindSpriteByName("15_burger"),
                FindSpriteByName("rec_lomito_italiano") ?? FindSpriteByName("16_burger_dish"),
                new[] { (ingBread, 1), (ingCerdoAsado, 1), (ingPaltaMolida, 1), (ingTomatePicado, 1), (ingMayonesa, 1) },
                null, 5, RecipeCategory.PlatoPrincipal, "Jugoso lomo de cerdo asado en tajadas finas con palta, tomate y mayonesa.");

            // 10. Ave palta
            CreateOrUpdateRecipe("rec_ave_palta", "Ave Palta", StationType.Cocina, 9f, 150, 30,
                FindSpriteByName("rec_ave_palta") ?? FindSpriteByName("15_burger"),
                FindSpriteByName("rec_ave_palta") ?? FindSpriteByName("16_burger_dish"),
                new[] { (ingBread, 1), (ingPolloDesmenuzado, 1), (ingPaltaMolida, 1), (ingMayonesa, 1) },
                null, 3, RecipeCategory.PlatoPrincipal, "Pechuga de pollo desmenuzada mezclada con palta Hass y mayonesa casera.");

            // 11. Empanada de pino
            CreateOrUpdateRecipe("rec_empanada_pino", "Empanada de Pino al Horno", StationType.Horno, 15f, 190, 36,
                FindSpriteByName("rec_empanada_pino") ?? FindSpriteByName("18_burrito"),
                FindSpriteByName("rec_empanada_pino") ?? FindSpriteByName("19_burrito_dish"),
                new[] { (ingMasaAmasada, 1), (ingPinoCarne, 1), (ingHuevoCocido, 1) },
                null, 6, RecipeCategory.PlatoPrincipal, "Empanada dorada horneada, rellena de pino de carne, cebolla y huevo duro.");

            // 12. Empanada de queso
            CreateOrUpdateRecipe("rec_empanada_queso", "Empanada de Queso Frita", StationType.Freidora, 10f, 150, 30,
                FindSpriteByName("rec_empanada_queso") ?? FindSpriteByName("18_burrito"),
                FindSpriteByName("rec_empanada_queso") ?? FindSpriteByName("19_burrito_dish"),
                new[] { (ingMasaAmasada, 1), (ingCheese, 2) },
                null, 5, RecipeCategory.PlatoPrincipal, "Masa frita crujiente con relleno desbordante de queso fundido.");

            // 13. Empanada de mariscos
            CreateOrUpdateRecipe("rec_empanada_mariscos", "Empanada de Mariscos", StationType.Freidora, 12f, 210, 42,
                FindSpriteByName("rec_empanada_mariscos") ?? FindSpriteByName("18_burrito"),
                FindSpriteByName("rec_empanada_mariscos") ?? FindSpriteByName("19_burrito_dish"),
                new[] { (ingMasaAmasada, 1), (ingMariscos, 1), (ingCebollaFrita, 1) },
                null, 12, RecipeCategory.PlatoPrincipal, "Empanada marina frita con sofrito campesino y surtido de mariscos frescos.");

            // 14. Empanada camarón queso
            CreateOrUpdateRecipe("rec_empanada_camaron_queso", "Empanada Camarón Queso", StationType.Freidora, 11f, 220, 44,
                FindSpriteByName("rec_empanada_camaron_queso") ?? FindSpriteByName("18_burrito"),
                FindSpriteByName("rec_empanada_camaron_queso") ?? FindSpriteByName("19_burrito_dish"),
                new[] { (ingMasaAmasada, 1), (ingCamaron, 1), (ingCheese, 1) },
                null, 13, RecipeCategory.PlatoPrincipal, "Combinación costera de camarones seleccionados con queso caliente.");

            // 15. Sopaipillas
            CreateOrUpdateRecipe("rec_sopaipillas", "Sopaipillas Tradicionales", StationType.Freidora, 8f, 90, 18,
                FindSpriteByName("rec_sopaipillas") ?? FindSpriteByName("77_potatochips"),
                FindSpriteByName("rec_sopaipillas") ?? FindSpriteByName("77_potatochips"),
                new[] { (ingFlourConPolvo, 1), (ingZapalloLavado, 1) },
                null, 2, RecipeCategory.Acompanamiento, "Masa frita con puré de zapallo camote, crujiente por fuera y tierna por dentro.");

            // 16. Sopaipillas pasadas
            CreateOrUpdateRecipe("rec_sopaipillas_pasadas", "Sopaipillas Pasadas", StationType.Cocina, 12f, 130, 26,
                FindSpriteByName("rec_sopaipillas_pasadas") ?? FindSpriteByName("59_jelly"),
                FindSpriteByName("rec_sopaipillas_pasadas") ?? FindSpriteByName("60_jelly_dish"),
                new[] { (ingFlourConPolvo, 1), (ingZapalloLavado, 1), (ingChancaca, 1) },
                null, 3, RecipeCategory.Postre, "Sopaipillas bañadas en almíbar caliente de chancaca, naranja y canela.");

            // 17. Pan amasado
            CreateOrUpdateRecipe("rec_pan_amasado", "Pan Amasado Calentito", StationType.Horno, 10f, 70, 15,
                FindSpriteByName("rec_pan_amasado") ?? FindSpriteByName("65_loafbread"),
                FindSpriteByName("rec_pan_amasado_dish") ?? FindSpriteByName("rec_pan_amasado") ?? FindSpriteByName("65_loafbread"),
                new[] { (ingFlourConPolvo, 1), (ingLeche, 1) },
                null, 1, RecipeCategory.Acompanamiento, "Pan rústico recién salido del horno de greda con miga tierna y corteza dorada.");

            // 18. Hallulla
            CreateOrUpdateRecipe("rec_hallulla", "Hallulla Tradicional", StationType.Horno, 9f, 65, 14,
                FindSpriteByName("rec_hallulla") ?? FindSpriteByName("65_loafbread"),
                FindSpriteByName("rec_hallulla") ?? FindSpriteByName("65_loafbread"),
                new[] { (ingFlour, 1), (ingLeche, 1) },
                null, 1, RecipeCategory.Acompanamiento, "Pan plano chileno punteado, ideal para acompañar la once o el desayuno.");

            // 19. Dobladitas
            CreateOrUpdateRecipe("rec_dobladitas", "Dobladitas Criollas", StationType.Horno, 9f, 75, 16,
                FindSpriteByName("rec_dobladitas") ?? FindSpriteByName("65_loafbread"),
                FindSpriteByName("rec_dobladitas") ?? FindSpriteByName("65_loafbread"),
                new[] { (ingFlourConPolvo, 1), (ingLeche, 1) },
                null, 2, RecipeCategory.Acompanamiento, "Hojaldre tradicional doblado en cuatro partes con brillo dorado.");

            // 20. Cazuela de vacuno (con alias rec_cazuela)
            CreateOrUpdateRecipe("rec_cazuela_vacuno", "Cazuela de Vacuno", StationType.Cocina, 18f, 240, 48,
                FindSpriteByName("rec_cazuela") ?? FindSpriteByName("32_curry"),
                FindSpriteByName("rec_cazuela") ?? FindSpriteByName("33_curry_dish"),
                new[] { (ingVacunoCocido, 1), (ingPapaCocida, 1), (ingChocloCocido, 1), (ingZapallo, 1), (ingArroz, 1) },
                null, 8, RecipeCategory.PlatoPrincipal, "Sopa reconstituyente con carne de vacuno de olla, papa, choclo y zapallo.");
            CreateOrUpdateRecipe("rec_cazuela", "Cazuela de Campo Tradicional", StationType.Cocina, 18f, 240, 48,
                FindSpriteByName("rec_cazuela") ?? FindSpriteByName("32_curry"),
                FindSpriteByName("rec_cazuela") ?? FindSpriteByName("33_curry_dish"),
                new[] { (ingVacunoCocido, 1), (ingPapaCocida, 1), (ingChocloCocido, 1), (ingZapallo, 1), (ingArroz, 1) },
                null, 8, RecipeCategory.PlatoPrincipal, "Cazuela clásica de campo.");

            // 21. Cazuela de pollo
            CreateOrUpdateRecipe("rec_cazuela_pollo", "Cazuela de Pollo de Campo", StationType.Cocina, 17f, 220, 44,
                FindSpriteByName("rec_cazuela_pollo") ?? FindSpriteByName("32_curry"),
                FindSpriteByName("rec_cazuela_pollo") ?? FindSpriteByName("33_curry_dish"),
                new[] { (ingPolloCocido, 1), (ingPapaCocida, 1), (ingChocloCocido, 1), (ingZapallo, 1), (ingArroz, 1) },
                null, 7, RecipeCategory.PlatoPrincipal, "Cazuela casera de presa de pollo con verduras de la huerta y caldo claro.");

            // 22. Carbonada
            CreateOrUpdateRecipe("rec_carbonada", "Carbonada Casera", StationType.Cocina, 15f, 210, 42,
                FindSpriteByName("rec_carbonada") ?? FindSpriteByName("32_curry"),
                FindSpriteByName("rec_carbonada") ?? FindSpriteByName("33_curry_dish"),
                new[] { (ingVacunoPicado, 1), (ingPapaCocida, 1), (ingZapallo, 1), (ingArroz, 1), (ingZanahoria, 1) },
                null, 6, RecipeCategory.PlatoPrincipal, "Guiso espeso de carne picada en cubitos finos, verduras y arroz graneado.");

            // 23. Charquicán
            CreateOrUpdateRecipe("rec_charquican", "Charquicán Campesino", StationType.Cocina, 15f, 200, 40,
                FindSpriteByName("rec_charquican") ?? FindSpriteByName("73_omlet"),
                FindSpriteByName("rec_charquican") ?? FindSpriteByName("74_omlet_dish"),
                new[] { (ingVacunoCocido, 1), (ingPapaCocida, 1), (ingZapallo, 1), (ingCebollaFrita, 1) },
                null, 7, RecipeCategory.PlatoPrincipal, "Puré rústico de papas y zapallo chancado con carne desmenuzada y sofrito.");

            // 24. Charquicán con huevo
            CreateOrUpdateRecipe("rec_charquican_con_huevo", "Charquicán con Huevo Frito", StationType.Cocina, 16f, 220, 42,
                FindSpriteByName("rec_charquican") ?? FindSpriteByName("73_omlet"),
                FindSpriteByName("rec_charquican") ?? FindSpriteByName("74_omlet_dish"),
                new[] { (ingVacunoCocido, 1), (ingPapaCocida, 1), (ingZapallo, 1), (ingHuevoFrito, 1), (ingCebollaFrita, 1) },
                null, 7, RecipeCategory.PlatoPrincipal, "Charquicán tradicional coronado con un huevo frito a la sartén.");

            // 25. Porotos con riendas
            CreateOrUpdateRecipe("rec_porotos_con_riendas", "Porotos con Riendas", StationType.Cocina, 18f, 240, 48,
                FindSpriteByName("rec_porotos_con_riendas") ?? FindSpriteByName("40_eggsalad"),
                FindSpriteByName("rec_porotos_con_riendas") ?? FindSpriteByName("41_eggsalad_bowl"),
                new[] { (ingPorotos, 1), (ingFideosRamen, 1), (ingZapallo, 1), (ingLonganiza, 1) },
                null, 9, RecipeCategory.PlatoPrincipal, "Plato invernal de porotos cocidos a fuego lento con tallarines y rodajas de longaniza.");

            // 26. Porotos granados
            CreateOrUpdateRecipe("rec_porotos_granados", "Porotos Granados con Mazamorra", StationType.Cocina, 19f, 250, 50,
                FindSpriteByName("rec_porotos_granados") ?? FindSpriteByName("40_eggsalad"),
                FindSpriteByName("rec_porotos_granados") ?? FindSpriteByName("41_eggsalad_bowl"),
                new[] { (ingPorotos, 2), (ingChocloCocido, 1), (ingZapallo, 1), (ingCebollaFrita, 1) },
                null, 8, RecipeCategory.PlatoPrincipal, "Plato veraniego de porotos frescos con mazamorra de choclo tierno y albahaca.");

            // 27. Lentejas con longaniza
            CreateOrUpdateRecipe("rec_lentejas_con_longaniza", "Lentejas con Longaniza", StationType.Cocina, 17f, 230, 46,
                FindSpriteByName("rec_lentejas_con_longaniza") ?? FindSpriteByName("40_eggsalad"),
                FindSpriteByName("rec_lentejas_con_longaniza") ?? FindSpriteByName("41_eggsalad_bowl"),
                new[] { (ingLentejas, 1), (ingLonganiza, 1), (ingArroz, 1), (ingZapallo, 1) },
                null, 10, RecipeCategory.PlatoPrincipal, "Guiso caliente de lentejas de campo cocidas con longaniza y arroz.");

            // 28. Pastel de choclo (con alias rec_pastel_choclo)
            CreateOrUpdateRecipe("rec_pastel_de_choclo", "Pastel de Choclo en Greda", StationType.Horno, 20f, 280, 55,
                FindSpriteByName("rec_pastel_choclo") ?? FindSpriteByName("42_eggtart"),
                FindSpriteByName("rec_pastel_choclo") ?? FindSpriteByName("43_eggtart_dish"),
                new[] { (ingChocloPastelera, 2), (ingPinoCarne, 1), (ingHuevoCocido, 1) },
                null, 10, RecipeCategory.PlatoPrincipal, "Pastelera dulce gratinada al horno sobre pino de carne, pollo y huevo duro.");
            CreateOrUpdateRecipe("rec_pastel_choclo", "Pastel de Choclo en Greda", StationType.Horno, 20f, 280, 55,
                FindSpriteByName("rec_pastel_choclo") ?? FindSpriteByName("42_eggtart"),
                FindSpriteByName("rec_pastel_choclo") ?? FindSpriteByName("43_eggtart_dish"),
                new[] { (ingChocloPastelera, 2), (ingPinoCarne, 1), (ingHuevoCocido, 1) },
                null, 10, RecipeCategory.PlatoPrincipal, "Pastel de choclo en paila de greda.");

            // 29. Humitas
            CreateOrUpdateRecipe("rec_humitas", "Humitas Chilenas con Albahaca", StationType.Cocina, 16f, 210, 42,
                FindSpriteByName("rec_humitas") ?? FindSpriteByName("18_burrito"),
                FindSpriteByName("rec_humitas") ?? FindSpriteByName("19_burrito_dish"),
                new[] { (ingChocloPastelera, 2), (ingCebollaFrita, 1), (ingAlbahaca, 1) },
                null, 10, RecipeCategory.PlatoPrincipal, "Pasta de choclo fresco aliñada con albahaca y cebolla, envuelta en hojas de choclo.");

            // 30. Tomaticán
            CreateOrUpdateRecipe("rec_tomatican", "Tomaticán de Campo", StationType.Cocina, 14f, 195, 39,
                FindSpriteByName("rec_tomatican") ?? FindSpriteByName("32_curry"),
                FindSpriteByName("rec_tomatican") ?? FindSpriteByName("33_curry_dish"),
                new[] { (ingTomatePicado, 2), (ingChocloCocido, 1), (ingVacunoPicado, 1), (ingCebollaPicada, 1) },
                null, 8, RecipeCategory.PlatoPrincipal, "Guiso veraniego de tomates maduros, choclo tierno y posta de vacuno salteada.");

            // 31. Pantrucas
            CreateOrUpdateRecipe("rec_pantrucas", "Pantrucas Criollas", StationType.Cocina, 15f, 200, 40,
                FindSpriteByName("rec_pantrucas") ?? FindSpriteByName("32_curry"),
                FindSpriteByName("rec_pantrucas") ?? FindSpriteByName("33_curry_dish"),
                new[] { (ingCaldo, 1), (ingFlour, 1), (ingHuevoCocido, 1), (ingCebollaPicada, 1) },
                null, 9, RecipeCategory.PlatoPrincipal, "Caldo sustancioso con tiritas de masa fina cortadas a mano y huevo escalfado.");

            // 32. Caldillo de congrio
            CreateOrUpdateRecipe("rec_caldillo_de_congrio", "Caldillo de Congrio", StationType.Cocina, 19f, 270, 54,
                FindSpriteByName("rec_caldillo_de_congrio") ?? FindSpriteByName("88_salmon"),
                FindSpriteByName("rec_caldillo_de_congrio") ?? FindSpriteByName("88_salmon"),
                new[] { (ingCongrio, 1), (ingTomatePicado, 1), (ingCebollaPicada, 1), (ingCaldo, 1) },
                null, 13, RecipeCategory.PlatoPrincipal, "Famoso caldo nerudiano de congrio colorado con cebolla frita y tomate fresco.");

            // 33. Paila marina
            CreateOrUpdateRecipe("rec_paila_marina", "Paila Marina Tradicional", StationType.Cocina, 20f, 290, 58,
                FindSpriteByName("rec_paila_marina") ?? FindSpriteByName("88_salmon"),
                FindSpriteByName("rec_paila_marina_dish") ?? FindSpriteByName("rec_paila_marina") ?? FindSpriteByName("88_salmon"),
                new[] { (ingMariscos, 2), (ingSalmonCocido, 1), (ingCaldo, 1) },
                null, 14, RecipeCategory.PlatoPrincipal, "Sopa caliente de mariscos surtidos, pescado fresco y caldo reconfortante en paila.");

            // 34. Chupe de jaiba
            CreateOrUpdateRecipe("rec_chupe_de_jaiba", "Chupe de Jaiba Gratinado", StationType.Horno, 20f, 310, 62,
                FindSpriteByName("rec_chupe_de_jaiba") ?? FindSpriteByName("42_eggtart"),
                FindSpriteByName("rec_chupe_de_jaiba") ?? FindSpriteByName("43_eggtart_dish"),
                new[] { (ingJaiba, 2), (ingBread, 1), (ingLeche, 1), (ingCheese, 1) },
                null, 15, RecipeCategory.PlatoPrincipal, "Crema horneada de carne de jaiba desmenuzada con miga de pan, leche y queso.");

            // 35. Machas a la parmesana
            CreateOrUpdateRecipe("rec_machas_a_la_parmesana", "Machas a la Parmesana", StationType.Horno, 15f, 280, 56,
                FindSpriteByName("rec_machas_a_la_parmesana") ?? FindSpriteByName("88_salmon"),
                FindSpriteByName("rec_machas_a_la_parmesana") ?? FindSpriteByName("88_salmon"),
                new[] { (ingMachas, 2), (ingCheese, 2) },
                null, 14, RecipeCategory.PlatoPrincipal, "Lenguas de machas frescas en su concha gratinadas con abundante queso parmesano.");

            // 36. Curanto en olla
            CreateOrUpdateRecipe("rec_curanto_en_olla", "Curanto en Olla (Pulmay)", StationType.Cocina, 22f, 340, 68,
                FindSpriteByName("rec_curanto_en_olla") ?? FindSpriteByName("88_salmon"),
                FindSpriteByName("rec_curanto_en_olla") ?? FindSpriteByName("88_salmon"),
                new[] { (ingMariscos, 1), (ingCerdoCocido, 1), (ingLonganiza, 1), (ingPapaCocida, 1) },
                null, 15, RecipeCategory.PlatoPrincipal, "Festín chilote al vapor de olla con mariscos, costilla ahumada, longaniza y papas.");

            // 37. Pulmay
            CreateOrUpdateRecipe("rec_pulmay", "Pulmay Costero", StationType.Cocina, 22f, 330, 66,
                FindSpriteByName("rec_pulmay") ?? FindSpriteByName("88_salmon"),
                FindSpriteByName("rec_pulmay") ?? FindSpriteByName("88_salmon"),
                new[] { (ingMariscos, 1), (ingPolloCocido, 1), (ingLonganiza, 1), (ingCaldo, 1) },
                null, 15, RecipeCategory.PlatoPrincipal, "Variante sureña de curanto cocida en olla con pollo, mariscos y caldo concentrado.");

            // 38. Milcao
            CreateOrUpdateRecipe("rec_milcao", "Milcao Frito Chilote", StationType.Freidora, 12f, 170, 34,
                FindSpriteByName("rec_milcao") ?? FindSpriteByName("77_potatochips"),
                FindSpriteByName("rec_milcao") ?? FindSpriteByName("77_potatochips"),
                new[] { (ingPapaCocida, 2), (ingCerdoFrito, 1) },
                null, 11, RecipeCategory.PlatoPrincipal, "Tortilla chilota elaborada con mezcla de papas crudas ralladas, cocidas y chicharrones.");

            // 39. Chapaleles
            CreateOrUpdateRecipe("rec_chapaleles", "Chapaleles Chiloé", StationType.Cocina, 12f, 160, 32,
                FindSpriteByName("rec_chapaleles") ?? FindSpriteByName("65_loafbread"),
                FindSpriteByName("rec_chapaleles") ?? FindSpriteByName("65_loafbread"),
                new[] { (ingPapaCocida, 2), (ingFlour, 1) },
                null, 12, RecipeCategory.Acompanamiento, "Masa tradicional chilota a base de papa cocida molida y harina.");

            // 40. Prietas con papas
            CreateOrUpdateRecipe("rec_prietas_con_papas", "Prietas con Papas Cocidas", StationType.Parrilla, 14f, 210, 42,
                FindSpriteByName("rec_prietas_con_papas") ?? FindSpriteByName("54_hotdog"),
                FindSpriteByName("rec_prietas_con_papas_dish") ?? FindSpriteByName("rec_prietas_con_papas") ?? FindSpriteByName("56_hotdog_dish"),
                new[] { (ingPrieta, 2), (ingPapaCocida, 1) },
                null, 10, RecipeCategory.PlatoPrincipal, "Prietas campesinas a la parrilla acompañadas de papas cocidas al vapor.");

            // 41. Longaniza con papas
            CreateOrUpdateRecipe("rec_longaniza_con_papas", "Longaniza con Papas y Pebre", StationType.Parrilla, 13f, 200, 40,
                FindSpriteByName("rec_longaniza_con_papas") ?? FindSpriteByName("54_hotdog"),
                FindSpriteByName("rec_longaniza_con_papas_dish") ?? FindSpriteByName("rec_longaniza_con_papas") ?? FindSpriteByName("56_hotdog_dish"),
                new[] { (ingLonganiza, 2), (ingPapaCocida, 1), (ingPebre, 1) },
                null, 9, RecipeCategory.PlatoPrincipal, "Longaniza chillaneja asada servida con papas cocidas y pebre cuchareado.");

            // 42. Anticuchos
            CreateOrUpdateRecipe("rec_anticuchos", "Anticuchos Parrilleros Criollos", StationType.Parrilla, 15f, 250, 50,
                FindSpriteByName("rec_anticuchos") ?? FindSpriteByName("95_steak"),
                FindSpriteByName("rec_anticuchos") ?? FindSpriteByName("96_steak_dish"),
                new[] { (ingVacunoAsado, 1), (ingCerdoAsado, 1), (ingLonganiza, 1), (ingCebollaAsada, 1) },
                null, 11, RecipeCategory.PlatoPrincipal, "Fierritos dieciocheros con trozos de vacuno, cerdo, longaniza y cebolla asada.");

            // 43. Costillar de cerdo
            CreateOrUpdateRecipe("rec_costillar_de_cerdo", "Costillar de Cerdo al Horno", StationType.Horno, 18f, 270, 54,
                FindSpriteByName("rec_costillar_de_cerdo") ?? FindSpriteByName("95_steak"),
                FindSpriteByName("rec_costillar_de_cerdo") ?? FindSpriteByName("96_steak_dish"),
                new[] { (ingCerdoAsado, 2), (ingAjiChileno, 1), (ingPapaCocida, 1) },
                null, 11, RecipeCategory.PlatoPrincipal, "Costillar de cerdo macerado en pasta de ají chileno horneado con papas.");

            // 44. Ensalada chilena
            CreateOrUpdateRecipe("rec_ensalada_chilena", "Ensalada Chilena Fresca", StationType.Cocina, 8f, 90, 18,
                FindSpriteByName("rec_ensalada_chilena") ?? FindSpriteByName("40_eggsalad"),
                FindSpriteByName("rec_ensalada_chilena") ?? FindSpriteByName("41_eggsalad_bowl"),
                new[] { (ingTomatePicado, 2), (ingCebollaPicada, 1) },
                null, 1, RecipeCategory.Acompanamiento, "Ensalada fresca de tomates en gajos con cebolla en pluma lavada.");

            // 45. Pebre
            CreateOrUpdateRecipe("rec_pebre", "Pebre Cuchareado", StationType.Cocina, 7f, 80, 16,
                FindSpriteByName("ing_pebre") ?? FindSpriteByName("rec_pebre"),
                FindSpriteByName("ing_pebre") ?? FindSpriteByName("rec_pebre"),
                new[] { (ingTomatePicado, 1), (ingCebollaPicada, 1), (ingAjiChileno, 1) },
                null, 1, RecipeCategory.Acompanamiento, "Aderezo campesino infaltable con tomate, cebolla, cilantro y ají verde.");

            // 46. Mote con huesillos (con alias rec_mote_huesillos)
            CreateOrUpdateRecipe("rec_mote_con_huesillos", "Mote con Huesillos Helado", StationType.Cocina, 11f, 160, 30,
                FindSpriteByName("rec_mote_huesillos") ?? FindSpriteByName("59_jelly"),
                FindSpriteByName("rec_mote_huesillos") ?? FindSpriteByName("60_jelly_dish"),
                new[] { (ingMote, 1), (ingHuesillo, 1) },
                null, 5, RecipeCategory.Bebida, "Bebida refrescante dulce con jugo acaramelado, huesillos secos hidratados y mote de trigo.");
            CreateOrUpdateRecipe("rec_mote_huesillos", "Mote con Huesillos Helado", StationType.Cocina, 11f, 160, 30,
                FindSpriteByName("rec_mote_huesillos") ?? FindSpriteByName("59_jelly"),
                FindSpriteByName("rec_mote_huesillos") ?? FindSpriteByName("60_jelly_dish"),
                new[] { (ingMote, 1), (ingHuesillo, 1) },
                null, 5, RecipeCategory.Bebida, "Mote con huesillos helado.");

            // 47. Leche asada
            CreateOrUpdateRecipe("rec_leche_asada", "Leche Asada Casera", StationType.Horno, 15f, 180, 36,
                FindSpriteByName("rec_leche_asada") ?? FindSpriteByName("90_strawberrycake"),
                FindSpriteByName("rec_leche_asada") ?? FindSpriteByName("91_strawberrycake_dish"),
                new[] { (ingLeche, 2), (ingEgg, 2), (ingAzucar, 1) },
                null, 5, RecipeCategory.Postre, "Postre tradicional de leche, huevos y caramelo horneado hasta dorar su capa superior.");

            // 48. Arroz con leche
            CreateOrUpdateRecipe("rec_arroz_con_leche", "Arroz con Leche Cremoso", StationType.Cocina, 12f, 150, 30,
                FindSpriteByName("rec_arroz_con_leche") ?? FindSpriteByName("59_jelly"),
                FindSpriteByName("rec_arroz_con_leche") ?? FindSpriteByName("60_jelly_dish"),
                new[] { (ingArroz, 1), (ingLeche, 2), (ingAzucar, 1) },
                null, 4, RecipeCategory.Postre, "Postre tibio o frío de arroz cocido lentamente en leche aromatizada con canela.");

            // 49. Kuchen de manzana
            CreateOrUpdateRecipe("rec_kuchen_de_manzana", "Kuchen de Manzana Sureño", StationType.Horno, 18f, 230, 46,
                FindSpriteByName("rec_kuchen_de_manzana") ?? FindSpriteByName("90_strawberrycake"),
                FindSpriteByName("rec_kuchen_de_manzana") ?? FindSpriteByName("91_strawberrycake_dish"),
                new[] { (ingApple, 2), (ingDough, 1), (ingLeche, 1), (ingEgg, 1) },
                null, 12, RecipeCategory.Postre, "Tarta dulce sureña con base crujiente, láminas de manzana y crema pastelera horneada.");

            // 50. Calzones rotos (con alias rec_roscas)
            CreateOrUpdateRecipe("rec_calzones_rotos", "Calzones Rotos Tradicionales", StationType.Freidora, 10f, 155, 32,
                FindSpriteByName("rec_roscas"),
                FindSpriteByName("rec_roscas_dish"),
                new[] { (ingFlourConPolvo, 1), (ingEgg, 1), (ingAzucar, 1), (ingLemon, 1) },
                FindSpriteByName("prep_roscas"), 6, RecipeCategory.Postre, "Masitas fritas dobladas con toque de limón, espolvoreadas con azúcar flor.");
            CreateOrUpdateRecipe("rec_roscas", "Roscas Dulces Tradicionales", StationType.Freidora, 10f, 155, 32,
                FindSpriteByName("rec_roscas"),
                FindSpriteByName("rec_roscas_dish"),
                new[] { (ingFlourConPolvo, 1), (ingEgg, 1), (ingLeche, 1), (ingLemon, 1) },
                FindSpriteByName("prep_roscas"), 6, RecipeCategory.Postre, "Roscas dulces tradicionales.");

            // RECETAS CLÁSICAS ADICIONALES (RETROCOMPATIBILIDAD)
            CreateOrUpdateRecipe("rec_asado_parrillero", "Asado Criollo a la Parrilla", StationType.Parrilla, 17f, 270, 52,
                FindSpriteByName("rec_asado_parrillero") ?? FindSpriteByName("95_steak"),
                FindSpriteByName("rec_asado_parrillero") ?? FindSpriteByName("96_steak_dish"),
                new[] { (ingVacunoAsado, 1), (ingCerdoAsado, 1), (ingBacon, 1), (ingPapaAsada, 1), (ingPebre, 1) },
                null, 8, RecipeCategory.PlatoPrincipal, "Cortes selectos asados a la parrilla con papas asadas.");

            CreateOrUpdateRecipe("rec_pescado_frito", "Pescado Frito con Papas Fritas", StationType.Freidora, 14f, 230, 45,
                FindSpriteByName("ing_pescado_frito") ?? FindSpriteByName("88_salmon"),
                FindSpriteByName("ing_pescado_frito") ?? FindSpriteByName("88_salmon"),
                new[] { (ingPescadoFrito, 1), (ingPapaFrita, 1), (ingSalsaTartara, 1), (ingTomatePicado, 1) },
                null, 7, RecipeCategory.PlatoPrincipal, "Pescado frito crujiente con papas y salsa tártara.");

            CreateOrUpdateRecipe("rec_salmon_grill", "Salmón Grill con Papa Asada", StationType.Parrilla, 15f, 255, 48,
                FindSpriteByName("ing_salmon_asado") ?? FindSpriteByName("88_salmon"),
                FindSpriteByName("ing_salmon_asado") ?? FindSpriteByName("88_salmon"),
                new[] { (ingSalmonAsado, 1), (ingPapaAsada, 1), (ingLettuce, 1) },
                null, 9, RecipeCategory.PlatoPrincipal, "Salmón a la plancha grill con ensalada.");

            CreateOrUpdateRecipe("rec_pollo_frito", "Pollo Frito Crujiente", StationType.Freidora, 13f, 210, 42,
                FindSpriteByName("ing_pollo_frito") ?? FindSpriteByName("chicken_drumstick_cooked"),
                FindSpriteByName("ing_pollo_frito") ?? FindSpriteByName("chicken_drumstick_cooked"),
                new[] { (ingPolloFrito, 1), (ingPapaFrita, 1) },
                null, 5, RecipeCategory.PlatoPrincipal, "Presas de pollo frito con papas fritas.");

            // 4. CULTIVOS EXTERIORES
            CreateOrUpdateCrop("crop_strawberry", "Sembradero de Frutillas", 60f, ingStrawberry, 4, 15,
                FindSpriteByName("strawberry"),
                FindSpriteByName("strawberry"));

            CreateOrUpdateCrop("crop_lemon", "Limonero de Patio", 90f, ingLemon, 3, 12,
                FindSpriteByName("lemon"),
                FindSpriteByName("lemon"));

            CreateOrUpdateCrop("crop_watermelon", "Huerto de Sandía", 150f, ingWatermelon, 2, 20,
                FindSpriteByName("watermelon"),
                FindSpriteByName("watermelon"));

            CreateOrUpdateCrop("crop_apple", "Manzano Pequeño", 120f, ingApple, 3, 15,
                FindSpriteByName("apple_red"),
                FindSpriteByName("apple_red"));

            CreateOrUpdateCrop("crop_blueberry", "Arbusto de Arándanos", 80f, ingBlueberry, 4, 14,
                FindSpriteByName("blueberry"),
                FindSpriteByName("blueberry"));

            CreateOrUpdateCrop("crop_pineapple", "Sembradero de Piña", 140f, ingPineapple, 2, 18,
                FindSpriteByName("pineapple"),
                FindSpriteByName("pineapple"));

            // Cultivos Chilenos
            CreateOrUpdateCrop("crop_choclo", "Maizal de Choclo Dulce", 100f, ingChoclo, 4, 18,
                ingChoclo.icon, ingChoclo.icon);
            CreateOrUpdateCrop("crop_zapallo", "Huerto de Zapallo Camote", 110f, ingZapallo, 3, 20,
                ingZapallo.icon, ingZapallo.icon);
            CreateOrUpdateCrop("crop_porotos", "Sembradero de Porotos", 95f, ingPorotos, 4, 16,
                ingPorotos.icon, ingPorotos.icon);
            CreateOrUpdateCrop("crop_tomate", "Tomateras de Campo", 75f, ingTomate, 5, 14,
                ingTomate.icon, ingTomate.icon);

            // 5. MISIONES
            CreateOrUpdateQuest("quest_serve_burgers", "¡Especialidad de la Casa!", "Sirve 5 hamburguesas a los clientes para complacer al público.",
                QuestType.ServeCustomers, "rec_burger", 5, 200, 40, FindSpriteByName("coins"));

            CreateOrUpdateQuest("quest_harvest_strawberries", "Cosecha Frutal", "Cosecha 8 frutillas frescas de tu huerta exterior.",
                QuestType.HarvestCrops, "crop_strawberry", 8, 160, 35, FindSpriteByName("star"));

            CreateOrUpdateQuest("quest_bake_pizzas", "Fiebre de Pizza", "Hornea 3 pizzas crujientes en el horno de piedra.",
                QuestType.CookDishes, "rec_pizza", 3, 220, 45, FindSpriteByName("tools"));

            CreateOrUpdateQuest("quest_earn_coins", "Camino a las Estrellas", "Gana 500 monedas atendiendo clientes y expandiendo tu menú.",
                QuestType.EarnCoins, "", 500, 250, 60, FindSpriteByName("coins"));

            // 6. COMERCIANTES Y NPCS ESPECIALIZADOS (FASE 2)
            // Elena: Semillas y vegetales
            var elenaItems = new List<VendorItemEntry>
            {
                new VendorItemEntry { itemID = "ing_strawberry", displayName = "Semillas de Frutilla", icon = ingStrawberry.icon, buyPrice = 12, maxStock = 15 },
                new VendorItemEntry { itemID = "ing_lemon", displayName = "Semillas de Limón", icon = ingLemon.icon, buyPrice = 10, maxStock = 15 },
                new VendorItemEntry { itemID = "ing_watermelon", displayName = "Semillas de Sandía", icon = ingWatermelon.icon, buyPrice = 20, maxStock = 10 },
                new VendorItemEntry { itemID = "ing_apple", displayName = "Manzana de Huerta", icon = ingApple.icon, buyPrice = 10, maxStock = 15 },
                new VendorItemEntry { itemID = "ing_potato", displayName = "Papas de Campo", icon = ingPotato.icon, buyPrice = 8, maxStock = 20 },
                new VendorItemEntry { itemID = "ing_banana", displayName = "Plátano Maduro", icon = ingBanana.icon, buyPrice = 10, maxStock = 15 },
                new VendorItemEntry { itemID = "ing_blueberry", displayName = "Arándano Silvestre", icon = ingBlueberry.icon, buyPrice = 12, maxStock = 15 },
                new VendorItemEntry { itemID = "ing_lettuce", displayName = "Lechuga Costina Fresca", icon = ingLettuce.icon, buyPrice = 8, maxStock = 25 }
            };
            var vendorElena = CreateOrUpdateVendor("vendor_elena", "Semillas & Huerto de Elena", 180, elenaItems);
            CreateOrUpdateNPC("npc_elena", "Elena", "Agricultora de la Villa", FindSpriteByName("portrait_elena") ?? ingStrawberry.icon, FindSpriteByName("npc_elena"), "¡Hola Chef! La tierra fértil de la villa nos da las mejores semillas y verduras frescas.", vendorElena, 1);

            // Bruno: Carnes y embutidos
            var brunoItems = new List<VendorItemEntry>
            {
                new VendorItemEntry { itemID = "ing_carne_vacuno", displayName = "Carne de Vacuno Fresca", icon = ingVacuno.icon, buyPrice = 18, maxStock = 20 },
                new VendorItemEntry { itemID = "ing_carne_cerdo", displayName = "Carne de Cerdo", icon = ingCerdo.icon, buyPrice = 16, maxStock = 20 },
                new VendorItemEntry { itemID = "ing_carne_pollo", displayName = "Pollo de Granja", icon = ingPollo.icon, buyPrice = 14, maxStock = 20 },
                new VendorItemEntry { itemID = "ing_vienesa", displayName = "Vienesa Sureña", icon = ingVienesa.icon, buyPrice = 16, maxStock = 25 },
                new VendorItemEntry { itemID = "ing_bacon", displayName = "Tocino Ahumado", icon = ingBacon.icon, buyPrice = 14, maxStock = 15 },
                new VendorItemEntry { itemID = "ing_egg", displayName = "Huevos de Granja", icon = ingEgg.icon, buyPrice = 6, maxStock = 30 }
            };
            var vendorBruno = CreateOrUpdateVendor("vendor_bruno", "Carnicería Criolla de Bruno", 180, brunoItems);
            CreateOrUpdateNPC("npc_bruno", "Bruno", "Maestro Carnicero", FindSpriteByName("portrait_bruno") ?? ingMeat.icon, FindSpriteByName("npc_bruno"), "¡Buenas! Los mejores cortes de carne, costillas y tocino artesanal para tu cocina.", vendorBruno, 1);

            // Tomás: Panadería y lácteos
            var tomasItems = new List<VendorItemEntry>
            {
                new VendorItemEntry { itemID = "ing_bread", displayName = "Pan Rústico Artesanal", icon = ingBread.icon, buyPrice = 8, maxStock = 25 },
                new VendorItemEntry { itemID = "ing_cheese", displayName = "Queso Fundido Suave", icon = ingCheese.icon, buyPrice = 10, maxStock = 20 },
                new VendorItemEntry { itemID = "ing_leche", displayName = "Leche Fresca de Granja", icon = ingLeche.icon, buyPrice = 12, maxStock = 25 },
                new VendorItemEntry { itemID = "ing_arroz", displayName = "Arroz Blanco Graneado", icon = ingArroz.icon, buyPrice = 10, maxStock = 30 },
                new VendorItemEntry { itemID = "ing_flour", displayName = "Harina Sin Polvos de Hornear", icon = ingFlour.icon, buyPrice = 8, maxStock = 30 },
                new VendorItemEntry { itemID = "ing_polvo_hornear", displayName = "Polvos de Hornear", icon = ingPolvoHornear.icon, buyPrice = 6, maxStock = 25 },
                new VendorItemEntry { itemID = "ing_levadura", displayName = "Levadura Activa de Panadería", icon = ingLevadura.icon, buyPrice = 7, maxStock = 25 },
                new VendorItemEntry { itemID = "ing_chocolate", displayName = "Chocolate Dulce", icon = ingChocolate.icon, buyPrice = 12, maxStock = 15 },
                new VendorItemEntry { itemID = "ing_walnut", displayName = "Nueces Tostadas", icon = ingWalnut.icon, buyPrice = 12, maxStock = 15 }
            };
            var vendorTomas = CreateOrUpdateVendor("vendor_tomas", "Panadería & Molino de Tomás", 180, tomasItems);
            CreateOrUpdateNPC("npc_tomas", "Tomás", "Panadero Artesanal", FindSpriteByName("portrait_tomas") ?? ingBread.icon, FindSpriteByName("npc_tomas"), "¡Huele a pan recién horneado! Harina pura, quesos y panecillos dorados para tus recetas.", vendorTomas, 1);

            // Marina: Pescadería
            var marinaItems = new List<VendorItemEntry>
            {
                new VendorItemEntry { itemID = "ing_salmon", displayName = "Salmón Fresco del Muelle", icon = ingSalmon.icon, buyPrice = 25, maxStock = 15 },
                new VendorItemEntry { itemID = "ing_nori", displayName = "Alga Nori Tostada", icon = ingNori.icon, buyPrice = 12, maxStock = 20 }
            };
            var vendorMarina = CreateOrUpdateVendor("vendor_marina", "Lonja Marina de Pescados", 180, marinaItems);
            CreateOrUpdateNPC("npc_marina", "Marina", "Pescadora del Muelle", FindSpriteByName("portrait_marina") ?? ingSalmon.icon, FindSpriteByName("npc_marina"), "¡Directo del agua cristalina! Salmón fresco y delicias marinas para tu menú.", vendorMarina, 2);

            // Amelia: Maquinaria y estaciones
            var ameliaItems = new List<VendorItemEntry>
            {
                new VendorItemEntry { itemID = "station_cocina", displayName = "Cocina a Gas Profesional", icon = FindSpriteByName("station_stove_pro") ?? FindSpriteByName("tools"), buyPrice = 150, maxStock = 2, isInventoryItem = false },
                new VendorItemEntry { itemID = "station_parrilla", displayName = "Parrilla de Hierro Industrial", icon = FindSpriteByName("station_grill_iron") ?? FindSpriteByName("10_beef"), buyPrice = 200, maxStock = 2, isInventoryItem = false },
                new VendorItemEntry { itemID = "station_horno", displayName = "Horno de Barro y Piedra", icon = FindSpriteByName("station_oven_stone") ?? FindSpriteByName("81_pizza"), buyPrice = 250, maxStock = 1, isInventoryItem = false },
                new VendorItemEntry { itemID = "station_horno_industrial", displayName = "Horno Convector Industrial", icon = FindSpriteByName("station_oven_industrial") ?? FindSpriteByName("tools"), buyPrice = 350, maxStock = 1, isInventoryItem = false },
                new VendorItemEntry { itemID = "station_microondas", displayName = "Microondas Digital Profesional", icon = FindSpriteByName("station_microwave") ?? FindSpriteByName("tools"), buyPrice = 220, maxStock = 2, isInventoryItem = false },
                new VendorItemEntry { itemID = "station_congelador", displayName = "Arcón Congelador Criogénico", icon = FindSpriteByName("station_freezer") ?? FindSpriteByName("tools"), buyPrice = 280, maxStock = 1, isInventoryItem = false },
                new VendorItemEntry { itemID = "station_freidora", displayName = "Freidora Profesional", icon = FindSpriteByName("station_fryer_basket") ?? FindSpriteByName("44_frenchfries"), buyPrice = 180, maxStock = 2, isInventoryItem = false },
                new VendorItemEntry { itemID = "station_refrigerador", displayName = "Refrigerador Industrial", icon = FindSpriteByName("station_refrigerator_tall") ?? FindSpriteByName("tools"), buyPrice = 160, maxStock = 2, isInventoryItem = false },
                new VendorItemEntry { itemID = "station_fregadero", displayName = "Fregadero Doble de Acero", icon = FindSpriteByName("station_sink_double") ?? FindSpriteByName("tools"), buyPrice = 120, maxStock = 2, isInventoryItem = false },
                new VendorItemEntry { itemID = "door_kitchen_steel", displayName = "Puerta Vaivén Acero Industrial", icon = FindSpriteByName("door_kitchen_steel") ?? FindSpriteByName("tools"), buyPrice = 120, maxStock = 5, requiredPlayerLevel = 2, isInventoryItem = false }
            };
            var vendorAmelia = CreateOrUpdateVendor("vendor_amelia", "Equipamiento de Cocina Amelia", 300, ameliaItems);
            CreateOrUpdateNPC("npc_amelia", "Amelia", "Proveedora de Cocinas & Equipamiento", FindSpriteByName("portrait_amelia") ?? FindSpriteByName("tools"), FindSpriteByName("npc_amelia"), "¡Hola colega! Te traigo la maquinaria industrial y estaciones de acero para hacer brillar tu cocina.", vendorAmelia, 2);

            // Lucas: Muebles y carpintería
            var lucasItems = new List<VendorItemEntry>
            {
                new VendorItemEntry { itemID = "table_wood", displayName = "Mesa de Madera Rústica", icon = FindSpriteByName("table") ?? FindSpriteByName("tools"), buyPrice = 80, maxStock = 5, isInventoryItem = false },
                new VendorItemEntry { itemID = "chair_wood", displayName = "Silla de Madera", icon = FindSpriteByName("chair") ?? FindSpriteByName("tools"), buyPrice = 30, maxStock = 10, isInventoryItem = false },
                new VendorItemEntry { itemID = "counter_delivery", displayName = "Mesa de Despacho", icon = FindSpriteByName("tools"), buyPrice = 100, maxStock = 2, isInventoryItem = false },
                new VendorItemEntry { itemID = "door_kitchen_wood", displayName = "Puerta Vaivén Roble & Ojo de Buey", icon = FindSpriteByName("door_kitchen_closed") ?? FindSpriteByName("tools"), buyPrice = 85, maxStock = 5, requiredPlayerLevel = 1, isInventoryItem = false },
                new VendorItemEntry { itemID = "door_kitchen_rustic", displayName = "Puerta Vaivén Taberna Colonial con Reja", icon = FindSpriteByName("door_kitchen_rustic_closed") ?? FindSpriteByName("tools"), buyPrice = 95, maxStock = 5, requiredPlayerLevel = 1, isInventoryItem = false },
                new VendorItemEntry { itemID = "door_kitchen_bistro", displayName = "Puerta Vaivén Menta Bistro Vidrio Esmerilado", icon = FindSpriteByName("door_kitchen_bistro_closed") ?? FindSpriteByName("tools"), buyPrice = 110, maxStock = 5, requiredPlayerLevel = 2, isInventoryItem = false },
                new VendorItemEntry { itemID = "door_kitchen_steel", displayName = "Puerta Vaivén Acero Industrial", icon = FindSpriteByName("door_kitchen_steel_closed") ?? FindSpriteByName("tools"), buyPrice = 120, maxStock = 5, requiredPlayerLevel = 2, isInventoryItem = false },
                new VendorItemEntry { itemID = "door_restaurant_double", displayName = "Puertas Batientes de Entrada", icon = FindSpriteByName("door_restaurant_double") ?? FindSpriteByName("tools"), buyPrice = 120, maxStock = 3, requiredPlayerLevel = 1, isInventoryItem = false }
            };
            var vendorLucas = CreateOrUpdateVendor("vendor_lucas", "Carpintería y Muebles Lucas", 300, lucasItems);
            CreateOrUpdateNPC("npc_lucas", "Lucas", "Carpintero & Constructor", FindSpriteByName("portrait_lucas") ?? FindSpriteByName("tools"), FindSpriteByName("npc_lucas"), "Mesas de roble, sillas cómodas y mostradores resistentes. ¡Hagamos tu restaurante acogedor!", vendorLucas, 1);

            // Sofía: Decoraciones y ambientación
            var sofiaItems = new List<VendorItemEntry>
            {
                new VendorItemEntry { itemID = "crop_plot", displayName = "Parcela de Cultivo Decorada", icon = FindSpriteByName("star"), buyPrice = 50, maxStock = 5, isInventoryItem = false }
            };
            var vendorSofia = CreateOrUpdateVendor("vendor_sofia", "Decoraciones & Estilo Sofía", 300, sofiaItems);
            CreateOrUpdateNPC("npc_sofia", "Sofía", "Decoradora & Paisajista", FindSpriteByName("portrait_sofia") ?? FindSpriteByName("star"), FindSpriteByName("npc_sofia"), "¡La estética lo es todo! Plantas ornamentales, lámparas y faroles para enamorar a los clientes.", vendorSofia, 3);

            // 7. INSUMOS Y RECETAS DE CRAFTING INTERMEDIO (FASE 3)
            ingFlour = CreateOrUpdateIngredient("ing_flour", "Harina Sin Polvos de Hornear", IngredientCategory.Procesado, FindSpriteByName("ing_flour") ?? FindSpriteByName("tools"), 10, 5, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, false, 0, CookingMethod.Ninguno, LeaveningType.HarinaSinPolvos, false);
            ingFlourConPolvo = CreateOrUpdateIngredient("ing_flour_con_polvo", "Harina Con Polvos de Hornear", IngredientCategory.Procesado, FindSpriteByName("ing_flour_con_polvo") ?? ingFlour.icon, 12, 6, PreparationStage.EnteroCrudo, MeatType.None, PreservationState.Ambiente, false, 0, CookingMethod.Ninguno, LeaveningType.HarinaConPolvos, true);
            ingDough = CreateOrUpdateIngredient("ing_dough", "Masa Artesanal con Levadura", IngredientCategory.Procesado, FindSpriteByName("ing_dough") ?? FindSpriteByName("tools"), 14, 7, PreparationStage.MolidoProcesado, MeatType.None, PreservationState.Ambiente, false, 0, CookingMethod.Ninguno, LeaveningType.MasaFermentada, true);
            ingSauce = CreateOrUpdateIngredient("ing_sauce", "Salsa Casera", IngredientCategory.Procesado, FindSpriteByName("ing_sauce") ?? FindSpriteByName("tools"), 12, 6);
            var ingJam = CreateOrUpdateIngredient("ing_jam", "Mermelada Dulce", IngredientCategory.Procesado, FindSpriteByName("ing_jam") ?? FindSpriteByName("tools"), 18, 9);

            // Receta 1: Molienda de Harina Sin Polvos (Molino)
            CreateOrUpdateCraftingRecipe("craft_flour", "Molienda de Harina Sin Polvos", "Muele granos y tubérculos para obtener harina blanca pura de repostería.",
                CraftingStationType.Molino, 8f,
                new[] { (ingPotato, 2) },
                ingFlour, 2, 15, FindSpriteByName("ing_flour") ?? FindSpriteByName("tools"));

            // Receta 1B: Mezcla de Harina Leudante con Polvos de Hornear (Mesa de Amasado)
            CreateOrUpdateCraftingRecipe("craft_flour_con_polvo", "Preparación de Harina Leudante", "Tamiza y mezcla harina pura con polvos de hornear para masas que esponjan en el calor.",
                CraftingStationType.MesaAmasado, 6f,
                new[] { (ingFlour, 1), (ingPolvoHornear, 1) },
                ingFlourConPolvo, 2, 14, FindSpriteByName("ing_flour_con_polvo") ?? ingFlour.icon);

            // Receta 2: Amasado Tradicional con Levadura (Mesa de Amasado)
            CreateOrUpdateCraftingRecipe("craft_dough", "Amasado con Levadura", "Mezcla harina sin polvos con levadura activa y huevo para amasar bases esponjosas de pizza y panes dorados.",
                CraftingStationType.MesaAmasado, 10f,
                new[] { (ingFlour, 1), (ingLevadura, 1), (ingEgg, 1) },
                ingDough, 2, 20, FindSpriteByName("ing_dough") ?? FindSpriteByName("tools"));

            // Receta 3: Salsa de Tomate & Especias (Procesador)
            CreateOrUpdateCraftingRecipe("craft_sauce", "Salsa Especial de la Casa", "Reduce y sazona salsa rústica espesa para pastas y pizzas al horno.",
                CraftingStationType.Procesador, 12f,
                new[] { (ingPotato, 2) },
                ingSauce, 2, 18, FindSpriteByName("ing_sauce") ?? FindSpriteByName("tools"));

            // Receta 4: Mermelada de Frutilla (Marmita Dulce)
            CreateOrUpdateCraftingRecipe("craft_strawberry_jam", "Mermelada de Frutilla", "Cocción lenta de frutillas cosechadas a fuego lento hasta espesar.",
                CraftingStationType.MarmitaDulce, 15f,
                new[] { (ingStrawberry, 2) },
                ingJam, 1, 25, FindSpriteByName("ing_jam") ?? FindSpriteByName("tools"));

            // Receta 5: Confitura de Manzana (Marmita Dulce)
            CreateOrUpdateCraftingRecipe("craft_apple_jam", "Dulce de Manzana", "Dulce aromático de manzanas frescas para pasteles y tostadas.",
                CraftingStationType.MarmitaDulce, 14f,
                new[] { (ingApple, 2) },
                ingJam, 1, 22, FindSpriteByName("ing_jam") ?? FindSpriteByName("tools"));

            // --- FASES DE PREPARACIÓN CULINARIA / MISE EN PLACE ---
            // Receta 6: Palta Molida en Pocillo
            CreateOrUpdateCraftingRecipe("craft_palta_molida", "Molienda de Palta para Completos", "Pela y muele palta Hass en un pocillo de greda hasta lograr una textura cremosa para completos y sándwiches.",
                CraftingStationType.Procesador, 5f,
                new[] { (ingPalta, 1) },
                ingPaltaMolida, 1, 10, FindSpriteByName("ing_palta_molida") ?? ingPalta.icon);

            // Receta 7: Pastelera de Choclo con Albahaca
            CreateOrUpdateCraftingRecipe("craft_choclo_pastelera", "Pastelera de Choclo con Albahaca", "Desgrana y procesa choclo dulce con hojas de albahaca fresca en paila tradicional para pastel de choclo y porotos.",
                CraftingStationType.Procesador, 8f,
                new[] { (ingChoclo, 2) },
                ingChocloPastelera, 2, 18, FindSpriteByName("ing_choclo_pastelera") ?? ingChoclo.icon);

            // Receta 8: Tomate Picado en Cubitos
            CreateOrUpdateCraftingRecipe("craft_tomate_picado", "Picado de Tomate Limachino", "Corta tomates maduros en cubos uniformes para completos italianos y pebres.",
                CraftingStationType.Procesador, 4f,
                new[] { (ingTomate, 1) },
                ingTomatePicado, 1, 8, FindSpriteByName("ing_tomate_picado") ?? ingTomate.icon);

            // Receta 9: Cebolla Picada en Brunoise
            CreateOrUpdateCraftingRecipe("craft_cebolla_picada", "Picado de Cebolla Criolla", "Corta finamente la cebolla criolla en cuadritos para la base del pino y charquicán.",
                CraftingStationType.Procesador, 4f,
                new[] { (ingCebolla, 1) },
                ingCebollaPicada, 1, 8, FindSpriteByName("ing_cebolla_picada") ?? ingCebolla.icon);

            // Receta 10: Pino Tradicional Salteado
            CreateOrUpdateCraftingRecipe("craft_pino", "Pino Tradicional Chileno", "Saltea carne picada con cebolla criolla, comino y ají de color para empanadas y pastel de choclo.",
                CraftingStationType.Procesador, 10f,
                new[] { (ingMeat, 1), (ingCebollaPicada, 1) },
                ingPinoCarne, 2, 25, FindSpriteByName("ing_pino_carne") ?? ingMeat.icon);

            // Receta 11: Masa Amasada para Empanadas
            CreateOrUpdateCraftingRecipe("craft_masa", "Masa de Empanada Amasada", "Mezcla harina de trigo con huevo de granja para amasar una masa suave y dorada.",
                CraftingStationType.MesaAmasado, 8f,
                new[] { (ingFlour, 1), (ingEgg, 1) },
                ingMasaAmasada, 2, 20, FindSpriteByName("ing_masa_amasada") ?? ingBread.icon);

            // Receta 12: Mayonesa Casera al Huevo
            CreateOrUpdateCraftingRecipe("craft_mayonesa", "Mayonesa Casera al Huevo", "Emulsión batida de huevo fresco con gotas de limón para salsas y completos.",
                CraftingStationType.Procesador, 6f,
                new[] { (ingEgg, 1), (ingLemon, 1) },
                ingMayonesa, 2, 12, FindSpriteByName("ing_mayonesa") ?? ingEgg.icon);

            // Receta 12B: Kétchup Casero de Tomate
            CreateOrUpdateCraftingRecipe("craft_ketchup", "Kétchup Casero de Tomate", "Reducción espesa de tomates frescos y jugo de limón sazonado.",
                CraftingStationType.Procesador, 6f,
                new[] { (ingTomate, 2), (ingLemon, 1) },
                ingKetchup, 2, 12, FindSpriteByName("ing_ketchup") ?? ingTomate.icon);

            // Receta 12C: Mostaza Criolla en Grano
            CreateOrUpdateCraftingRecipe("craft_mostaza", "Mostaza Criolla en Grano", "Molienda y maceración artesanal de granos con limón para hamburguesas y carnes.",
                CraftingStationType.Procesador, 6f,
                new[] { (ingFlour, 1), (ingLemon, 1) },
                ingMostaza, 2, 12, FindSpriteByName("ing_mostaza") ?? ingEgg.icon);

            // Receta 12D: Pebre Chileno Tradicional
            CreateOrUpdateCraftingRecipe("craft_pebre", "Pebre Chileno Tradicional", "Picado fino de tomate, cebolla criolla y gotas de limón con toque picante campesino.",
                CraftingStationType.Procesador, 7f,
                new[] { (ingTomatePicado, 1), (ingCebollaPicada, 1), (ingLemon, 1) },
                ingPebre, 2, 16, FindSpriteByName("ing_pebre") ?? ingTomate.icon);

            // Receta 12E: Chimichurri Campesino
            CreateOrUpdateCraftingRecipe("craft_chimichurri", "Chimichurri Campesino", "Aderezo parrillero de hierbas, cebolla picada y emulsión cítrica para asados y carnes.",
                CraftingStationType.Procesador, 6f,
                new[] { (ingCebollaPicada, 1), (ingLemon, 1) },
                ingChimichurri, 2, 14, FindSpriteByName("ing_chimichurri") ?? ingCebolla.icon);

            // Receta 12F: Salsa Tártara Casera
            CreateOrUpdateCraftingRecipe("craft_salsa_tartara", "Salsa Tártara Casera", "Suave combinación de mayonesa casera, cebolla picada y gotas de limón para pescados y frituras.",
                CraftingStationType.Procesador, 6f,
                new[] { (ingMayonesa, 1), (ingCebollaPicada, 1), (ingLemon, 1) },
                ingSalsaTartara, 2, 16, FindSpriteByName("ing_salsa_tartara") ?? ingEgg.icon);

            // Receta 12G: Pasta de Ají Chileno
            CreateOrUpdateCraftingRecipe("craft_aji_chileno", "Pasta de Ají Chileno", "Molienda intensa de ajíes rojos y tomates criollos con limón para sazonar platos chilenos.",
                CraftingStationType.Procesador, 6f,
                new[] { (ingTomate, 1), (ingLemon, 1) },
                ingAjiChileno, 2, 12, FindSpriteByName("ing_aji_chileno") ?? ingTomate.icon);

            // Receta 13: Tortillas de Maíz al Comal
            CreateOrUpdateCraftingRecipe("craft_tortillas", "Tortillas de Maíz al Comal", "Masa amasada y prensada en tortillas doradas al horno/comal.",
                CraftingStationType.MesaAmasado, 8f,
                new[] { (ingFlour, 1), (ingEgg, 1) },
                ingTortilla, 2, 12, FindSpriteByName("ing_tortilla") ?? ingBread.icon);

            // Receta 14: Fideos Ramen Artesanales
            CreateOrUpdateCraftingRecipe("craft_fideos", "Fideos Ramen Artesanales", "Amasado y corte fino de fideos ramen frescos al huevo.",
                CraftingStationType.MesaAmasado, 8f,
                new[] { (ingFlour, 1), (ingEgg, 1) },
                ingFideosRamen, 2, 16, FindSpriteByName("ing_fideos_ramen") ?? ingBread.icon);

            // Receta 15: Caldo Concentrado de Campo
            CreateOrUpdateCraftingRecipe("craft_caldo", "Caldo Concentrado de Campo", "Caldo dorado campesino con carne y cebolla a fuego lento.",
                CraftingStationType.Procesador, 12f,
                new[] { (ingMeat, 1), (ingCebolla, 1) },
                ingCaldo, 2, 14, FindSpriteByName("ing_caldo") ?? ingMeat.icon);

            // --- RECETAS DE PRESERVACIÓN, HIGIENE Y RECICLAJE ORGÁNICO ---
            // Lavado en Fregadero
            CreateOrUpdateCraftingRecipe("craft_lavar_tomate", "Lavado de Tomates Frescos", "Lava tomates limachinos con agua corriente para eliminar tierra y maximizar su frescura e higiene.",
                CraftingStationType.FregaderoLavado, 2f,
                new[] { (ingTomate, 1) },
                ingTomateLavado, 1, 5, FindSpriteByName("ing_tomate_lavado") ?? ingTomate.icon);

            CreateOrUpdateCraftingRecipe("craft_lavar_choclo", "Lavado de Mazorcas de Choclo", "Limpia y deshoja choclos tiernos bajo agua fresca para dejarlos listos para desgranar o pastelera.",
                CraftingStationType.FregaderoLavado, 2f,
                new[] { (ingChoclo, 1) },
                ingChocloLavado, 1, 5, FindSpriteByName("ing_choclo_lavado") ?? ingChoclo.icon);

            CreateOrUpdateCraftingRecipe("craft_lavar_palta", "Lavado de Paltas Hass", "Higieniza la piel rugosa de las paltas de la huerta para cortes seguros sin impurezas.",
                CraftingStationType.FregaderoLavado, 2f,
                new[] { (ingPalta, 1) },
                ingPaltaLavada, 1, 5, FindSpriteByName("ing_palta_lavada") ?? ingPalta.icon);

            CreateOrUpdateCraftingRecipe("craft_lavar_cebolla", "Pelado y Lavado de Cebollas", "Retira la cáscara terrosa y lava cebollas criollas en agua para un corte brillante y sin picor.",
                CraftingStationType.FregaderoLavado, 2f,
                new[] { (ingCebolla, 1) },
                ingCebollaLavada, 1, 5, FindSpriteByName("ing_cebolla_lavada") ?? ingCebolla.icon);

            CreateOrUpdateCraftingRecipe("craft_lavar_lettuce", "Lavado de Lechuga Costina", "Lava hoja por hoja lechugas recién cosechadas para dejarlas crujientes con gotitas cristalinas.",
                CraftingStationType.FregaderoLavado, 2f,
                new[] { (ingLettuce, 1) },
                ingLettuceLavada, 1, 6, FindSpriteByName("ing_lettuce_lavada") ?? ingLettuce.icon);

            // Ultracongelación en Frío
            CreateOrUpdateCraftingRecipe("craft_congelar_vacuno", "Ultracongelación de Vacuno", "Congela cortes de vacuno fresco para frenar su deterioro por completo por tiempo ilimitado.",
                CraftingStationType.CongeladorPreservacion, 3f,
                new[] { (ingVacuno, 1) },
                ingVacunoCongelado, 1, 8, FindSpriteByName("ing_vacuno_congelado") ?? ingVacuno.icon);

            CreateOrUpdateCraftingRecipe("craft_congelar_cerdo", "Ultracongelación de Cerdo", "Conserva pulpa y costillares de cerdo en bloque criogénico.",
                CraftingStationType.CongeladorPreservacion, 3f,
                new[] { (ingCerdo, 1) },
                ingCerdoCongelado, 1, 8, FindSpriteByName("ing_cerdo_congelado") ?? ingCerdo.icon);

            CreateOrUpdateCraftingRecipe("craft_congelar_pollo", "Ultracongelación de Pollo", "Congela presas de pollo fresco manteniendo su terneza para futuras cazuelas.",
                CraftingStationType.CongeladorPreservacion, 3f,
                new[] { (ingPollo, 1) },
                ingPolloCongelado, 1, 8, FindSpriteByName("ing_pollo_congelado") ?? ingPollo.icon);

            // Ciclo de Compostaje Orgánico
            CreateOrUpdateCraftingRecipe("craft_compost_organico", "Compostaje en Fertilizante Orgánico", "Transforma desechos y comida descompuesta por calor en sacos de abono rico para tu huerta.",
                CraftingStationType.Procesador, 5f,
                new[] { (ingComidaDescompuesta, 3) },
                ingFertilizante, 1, 15, FindSpriteByName("ing_fertilizante_organico") ?? FindSpriteByName("star"));

            // 8. EXPANSIONES DE LA VILLA Y ZONIFICACIÓN (FASE 4)
            CreateOrUpdateExpansion("exp_terrace", "Terraza del Jardín", "Abre las puertas al patio exterior. Permite colocar mesas y sombrillas al aire libre para que los clientes disfruten del sol y la brisa.",
                ZoneType.Terrace, new RectInt(0, 7, 6, 9), 2, 200, 60, new Vector2(-12.5f, -3.5f), FindSpriteByName("exp_terrace") ?? FindSpriteByName("star"));

            CreateOrUpdateExpansion("exp_crops", "Huerto Alto del Valle", "Tierra fértil rica en minerales para duplicar tu producción agrícola. Desbloquea espacio para nuevas parcelas de cultivo.",
                ZoneType.Farming, new RectInt(0, 16, 12, 3), 3, 450, 100, new Vector2(-10f, 4.5f), FindSpriteByName("exp_crops") ?? FindSpriteByName("star"));

            CreateOrUpdateExpansion("exp_crafting", "Taller de Molienda & Artesanía", "Espacio pavimentado ideal para instalar múltiples molinos, mesas de amasado, prensas y marmitas de salsas.",
                ZoneType.Crafting, new RectInt(18, 16, 14, 3), 4, 750, 150, new Vector2(8f, 4.5f), FindSpriteByName("exp_crafting") ?? FindSpriteByName("tools"));

            CreateOrUpdateExpansion("exp_market", "Plaza del Mercado Gastronómico", "Un amplio bulevar adoquinado donde los 7 comerciantes de la villa pueden establecer sus puestos comerciales permanentes.",
                ZoneType.Market, new RectInt(26, 0, 6, 16), 5, 1200, 250, new Vector2(10.5f, -6f), FindSpriteByName("exp_market") ?? FindSpriteByName("coins"));

            // 9. ARQUETIPOS DE CLIENTES CON REPUTACIÓN Y DINÁMICA (FASE 5)
            CreateOrUpdateCustomer("cust_normal", "Comensal Tranquilo", CustomerArchetype.Normal, 2.5f, 60f, 0.5f, 1.0f, 1, 2, 2, 15, FindSpriteByName("cust_normal") ?? FindSpriteByName("chef_player"));
            CreateOrUpdateCustomer("cust_impatient", "Oficinista Apurado", CustomerArchetype.Impaciente, 3.2f, 30f, 0.35f, 0.8f, 1, 2, 3, 20, FindSpriteByName("cust_impatient") ?? FindSpriteByName("chef_player"));
            CreateOrUpdateCustomer("cust_generous", "Abuela Consentidora", CustomerArchetype.Generoso, 2.2f, 75f, 1.0f, 2.0f, 2, 3, 2, 25, FindSpriteByName("cust_generous") ?? FindSpriteByName("chef_player"));
            CreateOrUpdateCustomer("cust_gourmet", "Sibarita del Buen Comer", CustomerArchetype.Gourmet, 2.4f, 50f, 0.7f, 1.8f, 2, 4, 4, 35, FindSpriteByName("cust_gourmet") ?? FindSpriteByName("chef_player"));
            CreateOrUpdateCustomer("cust_tourist", "Turista Curioso", CustomerArchetype.Turista, 2.6f, 65f, 0.8f, 1.5f, 3, 4, 2, 30, FindSpriteByName("cust_tourist") ?? FindSpriteByName("chef_player"));
            CreateOrUpdateCustomer("cust_critic", "Crítico Gastronómico", CustomerArchetype.CriticoGastronomico, 2.3f, 45f, 0.4f, 1.2f, 4, 15, 10, 100, FindSpriteByName("cust_critic") ?? FindSpriteByName("chef_player"));
            CreateOrUpdateCustomer("cust_vip", "Celebridad Gourmet", CustomerArchetype.VIP, 2.7f, 40f, 0.95f, 3.0f, 5, 8, 6, 80, FindSpriteByName("cust_vip") ?? FindSpriteByName("chef_player"));

            // 10. CADENA DE MISIONES NARRATIVAS CON LOS 7 ESPECIALISTAS (FASE 5)
            CreateOrUpdateQuest("quest_elena_garden", "Huerto en Flor", "Cosecha 6 frutillas dulces de la huerta para los postres de la villa.",
                QuestType.HarvestCrops, "crop_strawberry", 6, 180, 40, FindSpriteByName("strawberry") ?? FindSpriteByName("star"), 5, "Elena");

            CreateOrUpdateQuest("quest_bruno_grill", "Festín del Asador", "Asa 4 hamburguesas a la parrilla con tocino y queso fundido.",
                QuestType.CookDishes, "rec_burger", 4, 240, 50, FindSpriteByName("15_burger") ?? FindSpriteByName("tools"), 6, "Bruno");

            CreateOrUpdateQuest("quest_tomas_flour", "El Secreto de la Molienda", "Muele 3 sacos de harina blanca en el molino de grano para amasar el pan del día.",
                QuestType.CraftItems, "craft_flour", 3, 200, 45, FindSpriteByName("ing_flour") ?? FindSpriteByName("tools"), 6, "Tomás");

            CreateOrUpdateQuest("quest_marina_salmon", "Frescura del Mar", "Sirve 2 platos de salmón fresco a los visitantes del restaurante.",
                QuestType.CookDishes, "rec_salmon_grill", 2, 280, 60, FindSpriteByName("88_salmon") ?? FindSpriteByName("coins"), 8, "Marina");

            CreateOrUpdateQuest("quest_amelia_kitchen", "Cocina a Toda Marcha", "Fríe 5 porciones de papas crujientes en la freidora profesional.",
                QuestType.CookDishes, "rec_fries", 5, 220, 45, FindSpriteByName("44_frenchfries") ?? FindSpriteByName("tools"), 5, "Amelia");

            CreateOrUpdateQuest("quest_lucas_terrace", "Brisa en la Terraza", "Adquiere la expansión de la terraza del jardín para ofrecer mesas al aire libre.",
                QuestType.UnlockExpansion, "exp_terrace", 1, 350, 80, FindSpriteByName("exp_terrace") ?? FindSpriteByName("star"), 10, "Lucas");

            CreateOrUpdateQuest("quest_sofia_prestige", "Villa de Prestigio", "Genera 600 monedas deleitando a clientes de todos los rincones.",
                QuestType.EarnCoins, "", 600, 300, 70, FindSpriteByName("coins"), 12, "Sofía");

            // 9. MUEBLES Y ESTACIONES DATA-DRIVEN (FASE 6.1)
            CreateOrUpdateFurniture("stove_01", "Cocina a Gas", FurnitureCategory.Cocina, 2, 2, 150, 75, 1, FindSpriteByName("station_stove_pro") ?? FindSpriteByName("stove_kitchen"), new List<ZoneType> { ZoneType.Kitchen }, "Cocina profesional a gas para hervir y saltear alimentos.");
            CreateOrUpdateFurniture("grill_01", "Parrilla de Hierro", FurnitureCategory.Cocina, 2, 2, 200, 100, 1, FindSpriteByName("station_grill_iron") ?? FindSpriteByName("grill_iron"), new List<ZoneType> { ZoneType.Kitchen }, "Parrilla de carbón y hierro fundido para carnes y hamburguesas.");
            CreateOrUpdateFurniture("counter_delivery", "Mesa de Entrega", FurnitureCategory.MesaEntrega, 3, 1, 100, 50, 1, FindSpriteByName("counter_delivery") ?? FindSpriteByName("tools"), new List<ZoneType> { ZoneType.Kitchen, ZoneType.Dining }, "Mostrador de servicio donde los cocineros despachan los pedidos.");
            CreateOrUpdateFurniture("table_wood", "Mesa de Madera", FurnitureCategory.Mesa, 2, 2, 80, 40, 1, FindSpriteByName("table_wood"), new List<ZoneType> { ZoneType.Dining, ZoneType.Terrace }, "Mesa rústica de madera noble para cuatro comensales.");
            CreateOrUpdateFurniture("chair_wood", "Silla de Madera", FurnitureCategory.Silla, 1, 1, 30, 15, 1, FindSpriteByName("chair_wood"), new List<ZoneType> { ZoneType.Dining, ZoneType.Terrace }, "Silla cómoda para comensales en el salón comedor o terraza.");
            CreateOrUpdateFurniture("crop_plot", "Sembradero", FurnitureCategory.Sembradero, 2, 2, 50, 25, 1, FindSpriteByName("crop_plot"), new List<ZoneType> { ZoneType.Exterior, ZoneType.Farming }, "Parcela fértil para sembrar y cosechar cultivos frescos.");

            CreateOrUpdateFurniture("station_molino", "Molino de Grano", FurnitureCategory.EstacionCrafting, 2, 2, 250, 125, 1, FindSpriteByName("station_molino") ?? FindSpriteByName("station_mill") ?? FindSpriteByName("tools"), new List<ZoneType> { ZoneType.Exterior, ZoneType.Kitchen }, "Molino de piedra para transformar granos en harina blanca.");
            CreateOrUpdateFurniture("station_mesaamasado", "Mesa de Amasado", FurnitureCategory.EstacionCrafting, 2, 2, 200, 100, 2, FindSpriteByName("station_mesaamasado") ?? FindSpriteByName("station_prep_table_steel") ?? FindSpriteByName("station_dough_table"), new List<ZoneType> { ZoneType.Kitchen }, "Mesa de trabajo para amasar masas tradicionales.");
            CreateOrUpdateFurniture("station_procesador", "Procesador de Alimentos", FurnitureCategory.EstacionCrafting, 2, 2, 300, 150, 3, FindSpriteByName("station_procesador") ?? FindSpriteByName("station_prep_table_steel"), new List<ZoneType> { ZoneType.Kitchen }, "Triturador y procesador para salsas rústicas.");
            CreateOrUpdateFurniture("station_prensalactea", "Prensa Láctea", FurnitureCategory.EstacionCrafting, 2, 2, 280, 140, 2, FindSpriteByName("station_prensalactea") ?? FindSpriteByName("24_cheese"), new List<ZoneType> { ZoneType.Kitchen, ZoneType.Exterior }, "Prensa tradicional para cuajar y madurar quesos.");
            CreateOrUpdateFurniture("station_marmitadulce", "Marmita Dulce", FurnitureCategory.EstacionCrafting, 2, 2, 320, 160, 3, FindSpriteByName("station_marmitadulce") ?? FindSpriteByName("tools"), new List<ZoneType> { ZoneType.Kitchen }, "Olla de cobre para confituras y mermeladas frutales.");

            // Estaciones de conservación e higiene
            CreateOrUpdateFurniture("station_refrigerador", "Refrigerador Industrial", FurnitureCategory.Cocina, 2, 3, 160, 80, 1, FindSpriteByName("station_refrigerator_tall") ?? FindSpriteByName("tools"), new List<ZoneType> { ZoneType.Kitchen }, "Refrigerador y congelador industrial para conservar carnes y verduras al 100%.");
            CreateOrUpdateFurniture("station_fregadero", "Fregadero Doble", FurnitureCategory.Cocina, 3, 2, 120, 60, 1, FindSpriteByName("station_sink_double") ?? FindSpriteByName("tools"), new List<ZoneType> { ZoneType.Kitchen }, "Estación de lavado con agua fresca para higienizar verduras de la huerta.");
            CreateOrUpdateFurniture("station_horno_stone", "Horno de Barro y Piedra", FurnitureCategory.Cocina, 2, 2, 250, 125, 1, FindSpriteByName("station_oven_stone") ?? FindSpriteByName("oven_stone"), new List<ZoneType> { ZoneType.Kitchen, ZoneType.Exterior }, "Horno rústico de barro y leña para panes, roscas, empanadas y pizzas artesanales.");
            CreateOrUpdateFurniture("station_horno_industrial", "Horno Convector Industrial", FurnitureCategory.Cocina, 2, 2, 350, 175, 3, FindSpriteByName("station_oven_industrial"), new List<ZoneType> { ZoneType.Kitchen }, "Horno convector con aire caliente uniforme y panel digital para repostería masiva.");
            CreateOrUpdateFurniture("station_microondas", "Microondas Digital Profesional", FurnitureCategory.Cocina, 2, 1, 220, 110, 2, FindSpriteByName("station_microwave"), new List<ZoneType> { ZoneType.Kitchen }, "Microondas digital para descongelamiento ultrarrápido y recalentamiento de platillos fríos al vapor.");
            CreateOrUpdateFurniture("station_congelador", "Arcón Congelador Criogénico", FurnitureCategory.Cocina, 2, 2, 280, 140, 2, FindSpriteByName("station_freezer"), new List<ZoneType> { ZoneType.Kitchen }, "Arcón congelador con enfriamiento a -18°C para detener el deterioro de carnes y verduras al 100%.");

            // 10. GENERAR/ACTUALIZAR DEFINICIONES DE ESTACIONES (StationSO)
            CreateOrUpdateStation("station_cocina", "Cocina a Gas Profesional", StationType.Cocina, FindSpriteByName("station_stove_pro") ?? FindSpriteByName("stove_kitchen"));
            CreateOrUpdateStation("station_parrilla", "Parrilla de Hierro Industrial", StationType.Parrilla, FindSpriteByName("station_grill_iron") ?? FindSpriteByName("grill_iron"));
            CreateOrUpdateStation("station_horno", "Horno de Barro y Piedra", StationType.Horno, FindSpriteByName("station_oven_stone") ?? FindSpriteByName("oven_stone"));
            CreateOrUpdateStation("station_horno_industrial", "Horno Convector Industrial", StationType.HornoIndustrial, FindSpriteByName("station_oven_industrial"));
            CreateOrUpdateStation("station_microondas", "Microondas Digital Profesional", StationType.Microondas, FindSpriteByName("station_microwave"));
            CreateOrUpdateStation("station_refrigerador", "Refrigerador Industrial de Dos Puertas", StationType.Refrigerador, FindSpriteByName("station_refrigerator_tall") ?? FindSpriteByName("refrigerator"));
            CreateOrUpdateStation("station_congelador", "Arcón Congelador Criogénico", StationType.Congelador, FindSpriteByName("station_freezer"));
            CreateOrUpdateStation("station_fregadero", "Fregadero Doble", StationType.Fregadero, FindSpriteByName("station_sink_double"));
            CreateOrUpdateStation("station_freidora", "Freidora Profesional", StationType.Freidora, FindSpriteByName("station_fryer_basket"));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AssetDatabasePopulator] ¡Todos los ScriptableObjects, NPCs, Crafting, Expansiones, Muebles, Clientes y Misiones han sido creados!");
        }

        private static void EnsureDirectories()
        {
            string[] dirs = new[]
            {
                "Assets/_Projet/Resources/Ingredients",
                "Assets/_Projet/Resources/Recipes",
                "Assets/_Projet/Resources/Crops",
                "Assets/_Projet/Resources/Furniture",
                "Assets/_Projet/Resources/Quests",
                "Assets/_Projet/Resources/Stations",
                "Assets/_Projet/Resources/Vendors",
                "Assets/_Projet/Resources/NPC",
                "Assets/_Projet/Resources/CraftingRecipes",
                "Assets/_Projet/Resources/Expansions",
                "Assets/_Projet/Resources/Customers",
                "Assets/_Projet/ScriptableObjects/Ingredients",
                "Assets/_Projet/ScriptableObjects/Recipes",
                "Assets/_Projet/ScriptableObjects/Crops",
                "Assets/_Projet/ScriptableObjects/Furniture",
                "Assets/_Projet/ScriptableObjects/Customers",
                "Assets/_Projet/ScriptableObjects/Workers",
                "Assets/_Projet/ScriptableObjects/Quests",
                "Assets/_Projet/ScriptableObjects/Stations"
            };
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
            }
        }

        private static Sprite FindSpriteByName(string name)
        {
            string[] guids = AssetDatabase.FindAssets($"{name} t:Sprite");
            if (guids != null && guids.Length > 0)
            {
                // 1. Prefer InUse folder
                foreach (var guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.Contains("Assets/_Projet/Art/") && path.Contains("InUse"))
                    {
                        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                        if (s != null) return s;
                    }
                }
                // 2. Fallback to any in Assets/_Projet/Art/
                foreach (var guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.Contains("Assets/_Projet/Art/"))
                    {
                        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                        if (s != null) return s;
                    }
                }
                string fallbackPath = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<Sprite>(fallbackPath);
            }
            return null;
        }

        private static IngredientSO CreateOrUpdateIngredient(string id, string name, IngredientCategory cat, Sprite icon, int buy, int sell, PreparationStage stage = PreparationStage.EnteroCrudo, MeatType meat = MeatType.None, PreservationState pres = PreservationState.Ambiente, bool perishable = true, int hygiene = 0, CookingMethod cookingMethod = CookingMethod.Ninguno, LeaveningType leaveningType = LeaveningType.Ninguno, bool hasLeavening = false)
        {
            string path = $"Assets/_Projet/Resources/Ingredients/{id}.asset";
            IngredientSO so = AssetDatabase.LoadAssetAtPath<IngredientSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<IngredientSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.ingredientID = id;
            so.ingredientName = name;
            so.category = cat;
            so.icon = icon;
            so.buyPrice = buy;
            so.sellPrice = sell;
            so.preparationStage = stage;
            so.meatType = meat;
            so.preservationState = pres;
            so.isPerishable = perishable;
            so.hygieneBonus = hygiene;
            so.cookingMethod = cookingMethod;
            so.leaveningType = leaveningType;
            so.hasLeaveningAgent = hasLeavening;
            EditorUtility.SetDirty(so);
            return so;
        }

        private static StationSO CreateOrUpdateStation(string id, string name, StationType type, Sprite icon)
        {
            string path = $"Assets/_Projet/Resources/Stations/{id}.asset";
            StationSO so = AssetDatabase.LoadAssetAtPath<StationSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<StationSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.stationID = id;
            so.stationName = name;
            so.stationType = type;
            so.icon = icon;
            EditorUtility.SetDirty(so);
            return so;
        }

        private static RecipeSO CreateOrUpdateRecipe(string id, string name, StationType station, float cookTime, int sellPrice, int xp, Sprite icon, Sprite dishSprite, (IngredientSO ing, int count)[] ingredients, Sprite prepSprite = null, int unlockLevel = 1, RecipeCategory category = RecipeCategory.PlatoPrincipal, string desc = "")
        {
            string path = $"Assets/_Projet/Resources/Recipes/{id}.asset";
            RecipeSO so = AssetDatabase.LoadAssetAtPath<RecipeSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<RecipeSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.recipeID = id;
            so.recipeName = name;
            so.requiredStation = station;
            so.cookTimeSeconds = cookTime;
            so.sellPrice = sellPrice;
            so.experienceReward = xp;
            so.unlockLevel = unlockLevel;
            so.category = category;
            so.description = !string.IsNullOrEmpty(desc) ? desc : name;
            so.icon = icon;
            string cleanId = id.Replace("rec_", "");
            so.cookingPhaseSprite = prepSprite != null ? prepSprite : (FindSpriteByName($"prep_{cleanId}") ?? icon);
            so.finishedDishSprite = dishSprite != null ? dishSprite : (FindSpriteByName($"{id}_dish") ?? FindSpriteByName($"{cleanId}_dish") ?? icon);
            so.requiredIngredients = new List<IngredientRequirement>();
            if (ingredients != null)
            {
                foreach (var (ing, count) in ingredients)
                {
                    if (ing != null)
                    {
                        so.requiredIngredients.Add(new IngredientRequirement { ingredient = ing, amount = count });
                    }
                }
            }
            EditorUtility.SetDirty(so);
            return so;
        }

        private static CropSO CreateOrUpdateCrop(string id, string name, float growthTime, IngredientSO harvestIng, int harvestAmt, int cost, Sprite seedIcon, Sprite readySprite)
        {
            string path = $"Assets/_Projet/Resources/Crops/{id}.asset";
            CropSO so = AssetDatabase.LoadAssetAtPath<CropSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<CropSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.cropID = id;
            so.cropName = name;
            so.totalGrowthTimeSeconds = growthTime;
            so.harvestIngredient = harvestIng;
            so.harvestAmount = harvestAmt;
            so.seedCost = cost;
            so.seedIcon = seedIcon;
            so.readyStageSprite = readySprite;
            so.seedStageSprite = seedIcon;
            EditorUtility.SetDirty(so);
            return so;
        }

        private static QuestSO CreateOrUpdateQuest(string id, string title, string desc, QuestType type, string target, int required, int rewardCoins, int rewardXP, Sprite icon, int rewardRep = 0, string speaker = "", RecipeSO unlockRecipe = null)
        {
            string path = $"Assets/_Projet/Resources/Quests/{id}.asset";
            QuestSO so = AssetDatabase.LoadAssetAtPath<QuestSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<QuestSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.questID = id;
            so.title = title;
            so.description = desc;
            so.questType = type;
            so.targetID = target;
            so.requiredAmount = required;
            so.rewardCoins = rewardCoins;
            so.rewardXP = rewardXP;
            so.rewardReputation = rewardRep;
            so.storySpeakerName = speaker;
            so.unlockedRecipeReward = unlockRecipe;
            so.icon = icon;
            EditorUtility.SetDirty(so);
            return so;
        }

        private static CustomerSO CreateOrUpdateCustomer(string id, string title, CustomerArchetype archetype, float speed, float patience, float tipProb, float tipMult, int level, int repReward, int repPenalty, int bonusXP, Sprite sprite)
        {
            string path = $"Assets/_Projet/Resources/Customers/{id}.asset";
            CustomerSO so = AssetDatabase.LoadAssetAtPath<CustomerSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<CustomerSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.customerID = id;
            so.customerTitle = title;
            so.archetype = archetype;
            so.movementSpeed = speed;
            so.basePatienceSeconds = patience;
            so.tipProbability = tipProb;
            so.tipMultiplier = tipMult;
            so.unlockLevel = level;
            so.reputationReward = repReward;
            so.reputationPenalty = repPenalty;
            so.bonusXP = bonusXP;
            so.characterSprite = sprite;
            EditorUtility.SetDirty(so);
            return so;
        }

        private static VendorSO CreateOrUpdateVendor(string id, string title, int restockInterval, List<VendorItemEntry> items)
        {
            string path = $"Assets/_Projet/Resources/Vendors/{id}.asset";
            VendorSO so = AssetDatabase.LoadAssetAtPath<VendorSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<VendorSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.vendorID = id;
            so.vendorTitle = title;
            so.restockIntervalSeconds = restockInterval;
            so.catalog = items ?? new List<VendorItemEntry>();
            EditorUtility.SetDirty(so);
            return so;
        }

        private static NPCSO CreateOrUpdateNPC(string id, string name, string role, Sprite portrait, Sprite worldSprite, string greeting, VendorSO vendor, int unlockLevel = 1)
        {
            string path = $"Assets/_Projet/Resources/NPC/{id}.asset";
            NPCSO so = AssetDatabase.LoadAssetAtPath<NPCSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<NPCSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.npcID = id;
            so.npcName = name;
            so.roleTitle = role;
            if (portrait != null || so.portrait == null) so.portrait = portrait;
            if (worldSprite != null || so.worldSprite == null) so.worldSprite = worldSprite;
            so.greetingDialogue = greeting;
            so.vendorData = vendor;
            so.unlockLevel = unlockLevel;
            EditorUtility.SetDirty(so);
            return so;
        }

        private static CraftingRecipeSO CreateOrUpdateCraftingRecipe(string id, string name, string desc, CraftingStationType station, float craftTime, (IngredientSO ing, int count)[] reqs, IngredientSO result, int resultAmt, int xp, Sprite icon)
        {
            string path = $"Assets/_Projet/Resources/CraftingRecipes/{id}.asset";
            CraftingRecipeSO so = AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<CraftingRecipeSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.craftID = id;
            so.recipeName = name;
            so.description = desc;
            so.requiredStation = station;
            so.craftTimeSeconds = craftTime;
            so.resultIngredient = result;
            so.resultAmount = resultAmt;
            so.experienceReward = xp;
            so.icon = icon;
            so.requiredIngredients = new List<IngredientRequirement>();
            if (reqs != null)
            {
                foreach (var (ing, count) in reqs)
                {
                    if (ing != null)
                    {
                        so.requiredIngredients.Add(new IngredientRequirement { ingredient = ing, amount = count });
                    }
                }
            }
            EditorUtility.SetDirty(so);
            return so;
        }

        private static ExpansionSO CreateOrUpdateExpansion(string id, string name, string desc, ZoneType zone, RectInt bounds, int level, int cost, int xp, Vector2 signPos, Sprite icon)
        {
            string path = $"Assets/_Projet/Resources/Expansions/{id}.asset";
            ExpansionSO so = AssetDatabase.LoadAssetAtPath<ExpansionSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<ExpansionSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.expansionID = id;
            so.displayName = name;
            so.description = desc;
            so.targetZone = zone;
            so.gridBounds = bounds;
            so.requiredRestaurantLevel = level;
            so.costGold = cost;
            so.rewardXP = xp;
            so.worldSignPosition = signPos;
            so.icon = icon;
            EditorUtility.SetDirty(so);
            return so;
        }

        private static FurnitureSO CreateOrUpdateFurniture(string id, string name, FurnitureCategory cat, int sizeX, int sizeY, int cost, int sellPrice, int unlockLevel, Sprite icon, List<ZoneType> allowedZones, string description = "")
        {
            string path = $"Assets/_Projet/Resources/Furniture/{id}.asset";
            FurnitureSO so = AssetDatabase.LoadAssetAtPath<FurnitureSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<FurnitureSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.furnitureID = id;
            so.furnitureName = name;
            so.category = cat;
            so.sizeX = sizeX;
            so.sizeY = sizeY;
            so.cost = cost;
            so.sellPrice = sellPrice;
            so.unlockLevel = unlockLevel;
            so.shopIcon = icon;
            if (so.spriteFront == null && icon != null) so.spriteFront = icon;
            Sprite frontSprite = FindSpriteByName(id) ?? FindSpriteByName($"{id}_front");
            if (frontSprite != null) so.spriteFront = frontSprite;
            Sprite backSprite = FindSpriteByName($"{id}_back");
            if (backSprite != null) so.spriteBack = backSprite;
            Sprite sideSprite = FindSpriteByName($"{id}_side") ?? FindSpriteByName($"{id}_sideRight");
            // Conservar las vistas de cocina serializadas (incluidos los atlas).
            if (sideSprite != null && (!so.useKitchenModules || so.spriteSideRight == null))
                so.spriteSideRight = sideSprite;
            if (so.useKitchenModules && so.spriteSideRight != null && so.spriteSideLeft == null)
            {
                string right = AssetDatabase.GetAssetPath(so.spriteSideRight);
                if (right.EndsWith("_side.png"))
                    so.spriteSideLeft = AssetDatabase.LoadAssetAtPath<Sprite>(right.Replace("_side.png", "_side_left.png"));
            }
            so.allowedZones = allowedZones ?? new List<ZoneType>();
            so.description = description;
            EditorUtility.SetDirty(so);
            return so;
        }
    }
}
#endif
