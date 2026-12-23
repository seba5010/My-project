#!/usr/bin/env python3
import os
import re
import json
import yaml

project_dir = r"D:\escritorio\juego creado\My project"
recipes_dir = os.path.join(project_dir, "Assets/_Projet/Resources/Recipes")

# Storage for results
results = {
    "horno_recipes": [],        # Requires Horno (station_horno - se va de la cocina inicial)
    "horno_industrial_recipes": [],  # Requires HornoIndustrial (también afecta)
    "missing_ingredient_recipes": [], # Ingredients not in Resources/Ingredients
    "no_icon_recipes": [],      # No icon assigned
    "zero_price_recipes": [],   # sellPrice = 0
    "zero_time_recipes": [],    # cookTimeSeconds = 0
    "duplicate_ids": [],        # Duplicate recipeIDs
    "impossible_initial_recipes": [], # Recipes from initial menu can't be cooked starting
}

# Get all recipe files
recipe_files = [f for f in os.listdir(recipes_dir) if f.endswith('.asset')]
print(f"Total recipe files: {len(recipe_files)}")

# Load all ingredient GUIDs from Resources/Ingredients
ingredients_dir = os.path.join(project_dir, "Assets/_Projet/Resources/Ingredients")
ingredient_guids = set()
if os.path.isdir(ingredients_dir):
    for f in os.listdir(ingredients_dir):
        if f.endswith('.asset'):
            filepath = os.path.join(ingredients_dir, f)
            try:
                with open(filepath, 'r', encoding='utf-8', errors='ignore') as fh:
                    content = fh.read()
                guid_match = re.search(r'guid:\s*([a-f0-9]+)', content)
                if guid_match:
                    ingredient_guids.add(guid_match.group(1))
            except:
                pass

print(f"Total ingredient GUIDs loaded: {len(ingredient_guids)}")

# Track recipe IDs for duplicate detection
recipe_ids = {}

# Process each recipe
for rf in recipe_files:
    filepath = os.path.join(recipes_dir, rf)
    try:
        with open(filepath, 'r', encoding='utf-8', errors='ignore') as f:
            content = f.read()
        
        # Parse YAML content - extract key fields
        # Use regex to find the key-value pairs
        id_match = re.search(r'recipeID:\s*(\S+)', content)
        name_match = re.search(r'recipeName:\s*(\S+)', content)
        station_match = re.search(r'requiredStation:\s*(\d+)', content)
        time_match = re.search(r'cookTimeSeconds:\s*([\d.]+)', content)
        price_match = re.search(r'sellPrice:\s*(\d+)', content)
        icon_match = re.search(r'icon:\s*\{fileID:\d+, guid:(\S+),', content)
        
        recipe_id = id_match.group(1) if id_match else None
        recipe_name = name_match.group(1) if name_match else None
        required_station = int(station_match.group(1)) if station_match else None
        cook_time = float(time_match.group(1)) if time_match else None
        sell_price = int(price_match.group(1)) if price_match else None
        icon_guid = icon_match.group(1) if icon_match else None
        
        if not recipe_id:
            print(f"WARNING: No recipeID in {rf}")
            continue
        
        # Track duplicates
        if recipe_id in recipe_ids:
            results["duplicate_ids"].append((rf, recipe_id, recipe_ids[recipe_id]))
        else:
            recipe_ids[recipe_id] = rf
        
        # Check for Horno station (2) - se va de la cocina inicial
        if required_station == 2:
            # Get recipe name
            rname = recipe_name if recipe_name else "Unknown"
            rcook = cook_time if cook_time else 0
            rprice = sell_price if sell_price else 0
            results["horno_recipes"].append((rf, recipe_id, rname, rcook, rprice))
        
        # Check for HornoIndustrial station (11)
        elif required_station == 11:
            rname = recipe_name if recipe_name else "Unknown"
            rcook = cook_time if cook_time else 0
            rprice = sell_price if sell_price else 0
            results["horno_industrial_recipes"].append((rf, recipe_id, rname, rcook, rprice))
        
        # Check for zero price
        if sell_price == 0:
            results["zero_price_recipes"].append((rf, recipe_id, recipe_name, sell_price, cook_time))
        
        # Check for zero time
        if cook_time == 0:
            results["zero_time_recipes"].append((rf, recipe_id, recipe_name, cook_time, sell_price))
        
        # Check for no icon
        if not icon_guid:
            results["no_icon_recipes"].append((rf, recipe_id, recipe_name))
        elif icon_guid not in ingredient_guids and not icon_guid.startswith(''):
            # Check if the icon GUID belongs to an ingredient - that would be wrong
            # Actually we should check if the icon exists as a Sprite asset
            pass
        
        # Check for missing ingredients
        # Parse requiredIngredients
        ingredient_lines = re.findall(r'- ingredient:\s*\{fileID:\d+, guid:(\S+),', content)
        missing_ingredients = []
        for iguid in ingredient_lines:
            if iguid not in ingredient_guids:
                missing_ingredients.append(iguid)
        
        if missing_ingredients:
            results["missing_ingredient_recipes"].append((rf, recipe_id, recipe_name, missing_ingredients))
        
    except Exception as e:
        print(f"Error processing {rf}: {e}")

# Print results
print("\n" + "="*70)
print("QA_RECETAS ANALYSIS RESULTS")
print("="*70)

print(f"\n--- RECETAS que requieren Horno (station_horno = 2, se va de la cocina inicial) ---")
print(f"Total: {len(results['horno_recipes'])}")
for r in results['horno_recipes']:
    print(f"  {r[0]}: ID={r[1]}, Nombre={r[2]}, Tiempo={r[3]}s, Precio={r[4]}")

print(f"\n--- RECETAS que requieren HornoIndustrial (station_horno_industrial = 11) ---")
print(f"Total: {len(results['horno_industrial_recipes'])}")
for r in results['horno_industrial_recipes']:
    print(f"  {r[0]}: ID={r[1]}, Nombre={r[2]}, Tiempo={r[3]}s, Precio={r[4]}")

print(f"\n--- RECETAS con precio 0 ---")
print(f"Total: {len(results['zero_price_recipes'])}")
for r in results['zero_price_recipes']:
    print(f"  {r[0]}: ID={r[1]}, Nombre={r[2]}, Precio={r[3]}, Tiempo={r[4]}s")

print(f"\n--- RECETAS con tiempo 0 ---")
print(f"Total: {len(results['zero_time_recipes'])}")
for r in results['zero_time_recipes']:
    print(f"  {r[0]}: ID={r[1]}, Nombre={r[2]}, Tiempo={r[3]}s, Precio={r[4]}")

print(f"\n--- RECETAS sin icono ---")
print(f"Total: {len(results['no_icon_recipes'])}")
for r in results['no_icon_recipes']:
    print(f"  {r[0]}: ID={r[1]}, Nombre={r[2]}")

print(f"\n--- RECETAS con ingredientes faltantes ---")
print(f"Total: {len(results['missing_ingredient_recipes'])}")
for r in results['missing_ingredient_recipes']:
    print(f"  {r[0]}: ID={r[1]}, Nombre={r[2]}, Ingredientes faltantes={r[3][:3]}...")

print(f"\n--- RECETAS DUPLICADAS (misma ID) ---")
print(f"Total: {len(results['duplicate_ids'])}")
for r in results['duplicate_ids']:
    print(f"  {r[0]}: ID={r[1]}, Original={r[2]}")

print(f"\n--- RESUMEN EJECUTIVO ---")
print(f"Recetas afectadas por salida de horno (Horno=2): {len(results['horno_recipes'])}")
print(f"Recetas afectadas por HornoIndustrial (11): {len(results['horno_industrial_recipes'])}")
print(f"Recetas con precio 0: {len(results['zero_price_recipes'])}")
print(f"Recetas con tiempo 0: {len(results['zero_time_recipes'])}")
print(f"Recetas sin icono: {len(results['no_icon_recipes'])}")
print(f"Recetas con ingredientes faltantes: {len(results['missing_ingredient_recipes'])}")
print(f"Recetas duplicadas: {len(results['duplicate_ids'])}")

# Save results to file for later use
with open(os.path.join(project_dir, "qa_recetas_results.json"), 'w') as f:
    json.dump(results, f, indent=2, default=str)

print("\nResultados guardados en qa_recetas_results.json")