#!/usr/bin/env python3
"""
sim_7dias.py — Simulación de los primeros 7 días de juego en "Villa del Chef"
(restaurante únicamente, 4 mesas de madera iniciales).

Responde cuatro preguntas de economía:
  Q1. ¿Cuántos días para comprar la primera mesa extra (table_wood = 36000)?
  Q2. ¿Cuántos días para comprar la primera estación nueva (más barata = 36000)?
  Q3. ¿Puede el jugador quedarse sin dinero para ingredientes (bloqueo) en algún día?
  Q4. ¿Alguna receta del menú inicial pierde dinero (costo de ingredientes > precio de venta)?

================================================================================
SUPUESTOS (todos con referencia archivo:línea)
================================================================================

Economía (Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs):
  - Línea 17 : InitialWorkingCapital = 250000
  - Línea 23-24: CompleteTutorial() → eco.AddCoins(15000)  →  efectivo inicial = 265000
  - Línea 23-24: DailyQuestRewardMin = 8000 ; DailyQuestRewardMax = 20000
  - Línea 117-123: todas las estaciones = 36000
  - Línea 125 : table_wood = 36000
  - Líneas 58-82 : IngredientUnitPrices (meat:180, bread:80, tomato:80, lettuce:100, ...)
  - Líneas 84-106: DishMenuPrices (burger:3650, ensalada_chilena:950, steak:5400, ...)

Clientes (Assets/_Projet/Scripts/Managers/CustomerManager.cs):
  - Línea 31-33: minSpawnInterval = 8f, maxSpawnInterval = 18f,
                 maxSimultaneousCustomers = 5

Reloj (Assets/_Projet/Scripts/Environment/WorldClockManager.cs):
  - Línea 27: RealSecondsPerFullDay = 1200f  (20 min reales por día de juego)

Mobiliario (Assets/_Projet/Scripts/ScriptableObjects/FurnitureSO.cs):
  - Línea 71 : maxDinersCapacity por defecto = 4 → table_wood lee 4 asientos/mesa
  - 4 mesas × 4 asientos = 16 asientos (no es el cuello de botella; el límite es 5 clientes simultáneos)

Servicio (Assets/_Projet/Scripts/Core/Editor/EconomySimulator.cs — referencia SOLO):
  - ServiceOverhead = 20 s, PrepHandling = 8 s, EatingDuration = 6 s, PaymentSeconds = 5 s,
    PlayerEfficiency = 0.6

GetDishPrice (Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs, líneas 308-334):
  - Sube prefijo "rec_", busca DishMenuPrices[id]; si falta, fallback por categoría.
  - floor = rawCost * 17 / 10 + 40, redondeo a centenas, retorna Math.Max(target, floor).
  - Para las tres recetas bootstrap el target de DishMenuPrices supera el floor,
    por tanto el precio de venta = el target del diccionario.

Recetas del menú inicial (Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs, líneas 955-1008):
  - burger   : meat(1) + bread(1) + tomato(1)   →  cook 6 s, Parrilla
  - salad    : lettuce(2) + tomato(1)            →  cook 4 s, Cocina
  - steak    : meat(2)                           →  cook 8 s, Parrilla

Ingredientes y costo unitario (IngredientUnitPrices, ChileEconomyPrices.cs):
  - meat:180, bread:80, tomato:80, lettuce:100

Modelo de simulación (discreto en eventos):
  - Día = 1200 s reales; el restaurante abre todo el día.
  - Los clientes aparecen cada Random(8,18) s (promedio 13 s → ~92 apariciones/día).
  - Un solo cocinero (el jugador): cocina un plato a la vez;
    tiempo de cocción = cookTimeSeconds / PlayerEfficiency (0.6).
  - Tras cocinar: el cliente come 6 s + paga 5 s, luego libera el asiento.
  - Si no hay asiento libre o ya hay 5 clientes activos, el cliente se pierde.
  - Cada cliente pide una receta elegida al azar con la misma probabilidad (1/3 cada una).
  - Al final del día se suma: venta − costo_ingredientes + recompensa_misión_diaria (Random 8000-20000).
  - No se incluyen bonos de racha ni nivel (días 1-7, conservador).

"""

import random
from dataclasses import dataclass, field
from typing import Dict, List, Optional

# ============================================================================
# CONSTANTES ECONÓMICAS
# ============================================================================

INITIAL_WORKING_CAPITAL = 250_000          # ChileEconomyPrices.cs:17
TUTORIAL_BONUS = 15_000                    # ChileEconomyPrices.cs:23-24 (CompleteTutorial)
STARTING_CASH = INITIAL_WORKING_CAPITAL + TUTORIAL_BONUS   # 265_000

DAILY_QUEST_REWARD_MIN = 8_000             # ChileEconomyPrices.cs:23-24
DAILY_QUEST_REWARD_MAX = 20_000            # ChileEconomyPrices.cs:23-24

TABLE_WOOD_PRICE = 36_000                  # ChileEconomyPrices.cs:125  (table_wood)
STATION_PRICE = 36_000                     # ChileEconomyPrices.cs:117-123 (todas las estaciones)

# Precios de ingredientes (IngredientUnitPrices, ChileEconomyPrices.cs:58-82)
INGREDIENT_PRICES: Dict[str, int] = {
    "meat": 180,        # línea 71
    "bread": 80,        # línea 60
    "tomato": 80,       # línea 60
    "lettuce": 100,     # línea 69
}

# Precios de menú (DishMenuPrices, ChileEconomyPrices.cs:84-106)
DISH_MENU_PRICES: Dict[str, int] = {
    "burger": 3650,            # línea 87
    "ensalada_chilena": 950,   # línea 95
    "steak": 5400,             # línea 104
}

# Modelo de clientes (CustomerManager.cs)
MIN_SPAWN_INTERVAL = 8.0       # CustomerManager.cs:31
MAX_SPAWN_INTERVAL = 18.0      # CustomerManager.cs:32
MAX_SIMULTANEOUS_CUSTOMERS = 5 # CustomerManager.cs:33

# Reloj (WorldClockManager.cs)
REAL_SECONDS_PER_FULL_DAY = 1200.0   # WorldClockManager.cs:27

# Mesas (FurnitureSO.cs)
SEATS_PER_TABLE = 4              # FurnitureSO.cs:71
NUM_TABLES = 4                   # 4 mesas de madera iniciales
TOTAL_SEATS = NUM_TABLES * SEATS_PER_TABLE   # 16

# Servicio (EconomySimulator.cs — referencia)
EATING_SECONDS = 6
PAYMENT_SECONDS = 5
PLAYER_EFFICIENCY = 0.6


def round_to_100(value: int) -> int:
    """Redondeo a centenas (GetDishPrice, línea 327-328)."""
    return ((max(0, value) + 99) // 100) * 100


def get_dish_price(raw_cost: int, target: int) -> int:
    """
    GetDishPrice (ChileEconomyPrices.cs:308-334):
      floor = rawCost * 17 / 10 + 40, redondeo a 100, retorna Math.Max(target, floor).
    """
    floor = raw_cost * 17 // 10 + 40   # 17/10 = 1.7 en enteros
    floor = round_to_100(floor)
    return max(target, floor)


@dataclass
class Recipe:
    name: str
    recipe_id: str
    ingredients: Dict[str, int]     # ingredient_id -> cantidad
    cook_time_seconds: float
    station: str
    sell_price: int                 # precio tras aplicar GetDishPrice


# --- Recetas del menú inicial (RestaurantBootstrap.cs:955-1008) -------------

burger = Recipe(
    name="Hamburguesa Clasica",
    recipe_id="burger",
    ingredients={"meat": 1, "bread": 1, "tomato": 1},
    cook_time_seconds=6.0,   # RestaurantBootstrap.cs:959
    station="Parrilla",      # RestaurantBootstrap.cs:958
    sell_price=DISH_MENU_PRICES["burger"],   # 3650  (línea 87)
)

salad = Recipe(
    name="Ensalada Fresca",
    recipe_id="salad",
    ingredients={"lettuce": 2, "tomato": 1},
    cook_time_seconds=4.0,   # RestaurantBootstrap.cs:975
    station="Cocina",        # RestaurantBootstrap.cs:974
    sell_price=DISH_MENU_PRICES["ensalada_chilena"],   # 950  (línea 95)
)

steak = Recipe(
    name="Carne Asada",
    recipe_id="steak",
    ingredients={"meat": 2},
    cook_time_seconds=8.0,   # RestaurantBootstrap.cs:990
    station="Parrilla",      # RestaurantBootstrap.cs:989
    sell_price=DISH_MENU_PRICES["steak"],   # 5400  (línea 104)
)

MENU: List[Recipe] = [burger, salad, steak]


# ============================================================================
# VERIFICACIÓN de GetDishPrice (precio de venta tras fórmula)
# ============================================================================

# Mapeo recipe_id -> clave en DishMenuPrices (ChileEconomyPrices.cs:84-106)
MENU_KEY_MAP: Dict[str, str] = {
    "burger": "burger",            # línea 87
    "salad": "ensalada_chilena",   # línea 95
    "steak": "steak",              # línea 104
}


def verify_prices() -> None:
    """Comprueba que sell_price == GetDishPrice(rawCost, target) para cada receta."""
    for r in MENU:
        menu_key = MENU_KEY_MAP[r.recipe_id]
        raw_cost = sum(INGREDIENT_PRICES[ing] * amt for ing, amt in r.ingredients.items())
        computed = get_dish_price(raw_cost, DISH_MENU_PRICES[menu_key])
        assert computed == r.sell_price, (
            f"{r.recipe_id}: GetDishPrice={computed} != sell_price={r.sell_price}"
        )
        print(f"[OK] {r.recipe_id}: rawCost={raw_cost}, floor={get_dish_price(raw_cost, 0)}, "
              f"target={DISH_MENU_PRICES[menu_key]}, sellPrice={r.sell_price}")


@dataclass
class Customer:
    arrival_time: float
    recipe: Recipe
    seat_start: Optional[float] = None
    cook_end: Optional[float] = None
    leave_time: Optional[float] = None


def simulate_day(seed: int, starting_cash: float) -> dict:
    """
    Simula un día completo (1200 s reales) con eventos discretos.

    Flujo por cliente:
      1. Aparece (si hay asiento libre y < 5 activos) → se sienta, entra a la cola de cocción.
      2. El cocinero (uno solo) cocina un plato a la vez: cookTime / PLAYER_EFFICIENCY.
      3. Al terminar la cocción, el cliente come 6 s + paga 5 s, luego se va (libera asiento).
      4. Se registra venta (sell_price) y costo de ingredientes.

    Devuelve dict con métricas del día y el efectivo final.
    """
    rng = random.Random(seed)
    cash = starting_cash
    revenue = 0
    ingredient_cost = 0
    customers_served = 0
    customers_lost = 0

    free_seats = TOTAL_SEATS
    active_customers: List[Customer] = []
    cook_queue: List[Customer] = []      # esperando a que el cocinero les prepare el plato

    # Estado del cocinero
    cook_until = 0.0   # instante en que termina la cocción actual (0.0 si ocioso)

    t = 0.0
    next_spawn = rng.uniform(MIN_SPAWN_INTERVAL, MAX_SPAWN_INTERVAL)

    def try_start_cooking() -> None:
        nonlocal cook_until
        if cook_queue and cook_until <= t:
            nxt = cook_queue[0]
            cook_until = t + nxt.recipe.cook_time_seconds / PLAYER_EFFICIENCY

    while t < REAL_SECONDS_PER_FULL_DAY:
        # Candidatos de próximo evento
        candidates = []
        if next_spawn < REAL_SECONDS_PER_FULL_DAY:
            candidates.append(("spawn", next_spawn))
        if cook_until < REAL_SECONDS_PER_FULL_DAY and cook_until > t:
            candidates.append(("cook_done", cook_until))
        for c in active_customers:
            if c.leave_time is not None and t < c.leave_time < REAL_SECONDS_PER_FULL_DAY:
                candidates.append(("leave", c.leave_time))

        if not candidates:
            break

        event_type, event_time = min(candidates, key=lambda e: e[1])
        t = event_time

        if event_type == "spawn":
            if free_seats > 0 and len(active_customers) < MAX_SIMULTANEOUS_CUSTOMERS:
                recipe = rng.choice(MENU)
                customer = Customer(arrival_time=t, recipe=recipe)
                customer.seat_start = t
                free_seats -= 1
                active_customers.append(customer)
                cook_queue.append(customer)
                try_start_cooking()
            else:
                customers_lost += 1
            next_spawn = t + rng.uniform(MIN_SPAWN_INTERVAL, MAX_SPAWN_INTERVAL)

        elif event_type == "cook_done":
            if cook_queue:
                customer = cook_queue.pop(0)
                customer.cook_end = t
                customer.leave_time = t + EATING_SECONDS + PAYMENT_SECONDS
                revenue += customer.recipe.sell_price
                cost = sum(INGREDIENT_PRICES[ing] * amt
                           for ing, amt in customer.recipe.ingredients.items())
                ingredient_cost += cost
                customers_served += 1
            if cook_queue:
                nxt = cook_queue[0]
                cook_until = t + nxt.recipe.cook_time_seconds / PLAYER_EFFICIENCY
            else:
                cook_until = 0.0

        elif event_type == "leave":
            customer = next(c for c in active_customers if c.leave_time == t)
            active_customers.remove(customer)
            free_seats += 1

    # Recompensa de misión diaria (líneas 23-24 de ChileEconomyPrices.cs)
    daily_quest = rng.randint(DAILY_QUEST_REWARD_MIN, DAILY_QUEST_REWARD_MAX)
    cash = cash - ingredient_cost + revenue + daily_quest

    return {
        "cash_end": cash,
        "revenue": revenue,
        "ingredient_cost": ingredient_cost,
        "daily_quest": daily_quest,
        "customers_served": customers_served,
        "customers_lost": customers_lost,
        "net_operating": revenue - ingredient_cost + daily_quest,
    }


def run_simulation(days: int = 7, seed: int = 42) -> None:
    verify_prices()
    print()

    cash = STARTING_CASH
    print(f"Capital inicial (250000 + 15000 tutorial): ${STARTING_CASH:,}")
    print(f"Precio mesa extra (table_wood):              ${TABLE_WOOD_PRICE:,}")
    print(f"Precio estación (más barata):                ${STATION_PRICE:,}")
    print(f"Longitud del día:                            {REAL_SECONDS_PER_FULL_DAY:.0f} s reales")
    print(f"Mesas iniciales:                             {NUM_TABLES} × {SEATS_PER_TABLE} asientos = {TOTAL_SEATS} asientos")
    print(f"Límite clientes simultáneos:                 {MAX_SIMULTANEOUS_CUSTOMERS}")
    print()

    table_bought_day: Optional[int] = None
    station_bought_day: Optional[int] = None
    blockade_day: Optional[int] = None
    min_cash = cash

    for day in range(1, days + 1):
        result = simulate_day(seed + day, cash)
        cash = result["cash_end"]
        min_cash = min(min_cash, cash)

        print(f"Día {day:>2}: clientes_atendidos={result['customers_served']:>3}  "
              f"perdidos={result['customers_lost']:<3}  "
              f"venta=${result['revenue']:>7,}  "
              f"costo_ing=${result['ingredient_cost']:>6,}  "
              f"misión=${result['daily_quest']:>6,}  "
              f"efectivo_final=${cash:>10,.0f}")

        if table_bought_day is None and cash >= TABLE_WOOD_PRICE:
            table_bought_day = day
        if station_bought_day is None and cash >= STATION_PRICE:
            station_bought_day = day
        # Bloqueo: efectivo menor que el ingrediente más barato del menú (tomato/bread = 80)
        if cash < min(INGREDIENT_PRICES.values()):
            blockade_day = day

    print()
    print("=" * 70)
    print("RESULTADOS — REV_ECONOMIA_DIAS")
    print("=" * 70)

    print(f"\nQ1 — Días para comprar la primera mesa extra (${TABLE_WOOD_PRICE:,}):")
    if table_bought_day:
        print(f"  → Día {table_bought_day} (ya se puede comprar desde el Día 1 porque "
              f"el capital inicial ${STARTING_CASH:,} ≥ ${TABLE_WOOD_PRICE:,})")
    else:
        print(f"  → No en {days} días")

    print(f"\nQ2 — Días para comprar la primera estación nueva (${STATION_PRICE:,}):")
    if station_bought_day:
        print(f"  → Día {station_bought_day} (ya se puede comprar desde el Día 1 porque "
              f"el capital inicial ${STARTING_CASH:,} ≥ ${STATION_PRICE:,})")
    else:
        print(f"  → No en {days} días")

    print(f"\nQ3 — ¿Bloqueo de dinero para ingredientes (bloqueo)?")
    if blockade_day:
        print(f"  → SÍ, día {blockade_day}")
    else:
        print(f"  → NO. Efectivo mínimo en 7 días: ${min_cash:,.0f}; "
              f"el ingrediente más barato cuesta ${min(INGREDIENT_PRICES.values())}.")

    print(f"\nQ4 — ¿Alguna receta del menú inicial pierde dinero? (costo > venta)")
    any_loss = False
    for r in MENU:
        raw_cost = sum(INGREDIENT_PRICES[ing] * amt for ing, amt in r.ingredients.items())
        profit = r.sell_price - raw_cost
        status = "GANANCIA" if profit > 0 else ("PÉRDIDA" if profit < 0 else "EQUILIBRIO")
        if profit < 0:
            any_loss = True
        print(f"  - {r.name} ({r.recipe_id}): venta=${r.sell_price:,}, "
              f"costo_ingredientes=${raw_cost:,}, margen=${profit:,} → {status}")
    if not any_loss:
        print("  → Ninguna receta pierde dinero. Todas tienen margen positivo.")

    print()
    print("Resumen de respuestas:")
    print(f"  Q1: Día {table_bought_day if table_bought_day else '>7'}")
    print(f"  Q2: Día {station_bought_day if station_bought_day else '>7'}")
    print(f"  Q3: {'SÍ (día ' + str(blockade_day) + ')' if blockade_day else 'NO'}")
    print(f"  Q4: {'SÍ' if any_loss else 'NO'}")


if __name__ == "__main__":
    run_simulation()
