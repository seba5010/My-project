# Vicuña City Validation Instructions

## How to Run the Validation

1. Open the Unity Editor and load the project.
2. Go to the menu: **Tools > Villa del Chef > Urbanismo > Ejecutar QA Completo de Vicuña**
3. The validation will run and output results to the Unity Console.
4. A detailed report will be logged to the Unity Editor log file.

## What the Validation Checks

The validation checks all AGENTS.md rules for the Vicuña city reconstruction:

1. **PPU Standards** - Verifies pixels per unit are 16 for urban assets, 32 for furniture, 100 for NPCs
2. **Filter Mode** - Ensures FilterMode is Point (no filter)
3. **Compression** - Confirms compression is None
4. **Palette Richness** - Checks vegetation assets have 1,500-2,500 unique colors
5. **Micro Details** - Verifies presence of micro-details in assets
6. **Contact Shadows** - Ensures objects have contact shadows
7. **No Primitive Designs** - Prohibits simple geometric shapes
8. **Vicuña Specific Elements** - Checks for required Vicuña landmarks and urban elements
9. **Food Art Standards** - Validates food assets match the Completo Italiano standard

## Expected Outcomes

- All tests should pass for a compliant city reconstruction
- Failed tests will indicate which assets need to be fixed or regenerated
- The validation can be run multiple times as assets are updated

## Troubleshooting

If the validation fails to run due to Unity initialization issues:
- Ensure you are running from a clean Unity session
- Check that all required packages are installed
- Verify the project loads correctly in the editor before running validation
- Check the Unity Editor log for detailed error messages

## Asset Requirements

The validation expects the following assets to be present in Resources folders:
- Floor/floor_vereda_vicuna
- Decorations/decor_arbol_pimiento
- Decorations/decor_palmera_patrimonial_vicuna
- Decorations/decor_torre_bauer
- Decorations/decor_pileta_mistral
- Exterior/facade_iglesia_inmaculada_vicuna
- Exterior/facade_pueblito_artesanos_vicuna
- Exterior/facade_municipalidad_vicuna
- Exterior/facade_casa_cultura_vicuna
- Exterior/store_carniceria_bruno
- Exterior/store_panaderia_tomas
- Decorations/decor_banca_vicuna
- Decorations/street_lamp_vicuna
- Decorations/light_halo_warm
- Decorations/decor_pirca_elqui
- Decorations/decor_planter_bougainvillea
- Food/InUse/PreparedDishes/rec_completo_italiano
- Floor/road_cobblestone_elqui
- Decorations/street_sign_vicuna
- Decorations/arch_restaurant_entrance
- Decorations/delivery_truck_blue
- Decorations/city_trash_bin
- Decorations/door_restaurant_double
- Decorations/door_restaurant_double_open

See AssetAvailabilityChecker.cs for the complete list.