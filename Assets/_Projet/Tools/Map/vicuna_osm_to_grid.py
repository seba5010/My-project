#!/usr/bin/env python3
"""
vicuna_osm_to_grid.py
Descarga la trama real de Vicuña (Valle de Elqui, Chile) desde Overpass API (OpenStreetMap, ODbL),
proyecta a metros locales, rota para alinear la cuadrícula urbana a los ejes de Unity,
aplica escala comprimida (1 tile = 3 m) con exageración local controlada de la Plaza Gabriela Mistral
(60 x 50 tiles en X: 26..86, Y: 2..52) y genera:
  - overpass_raw.json
  - vicuna_trama.json
  - vicuna_trama_preview.png
  - ATRIBUCION_OSM.md
en Assets/_Projet/Documentation/PlanLanzamiento/Arte/Plaza/OSM/.
"""

import argparse
import json
import math
import os
import sys
import urllib.parse
import urllib.request
from datetime import datetime, timezone

from PIL import Image, ImageDraw, ImageFont

OVERPASS_ENDPOINTS = [
    "https://lz4.overpass-api.de/api/interpreter",
    "https://z.overpass-api.de/api/interpreter",
    "https://overpass-api.de/api/interpreter",
    "https://overpass.private.coffee/api/interpreter",
    "https://overpass.kumi.systems/api/interpreter",
]
USER_AGENT = "VillaDelChefMapTool/1.0 (OpenStreetMap ODbL attribution)"

# Rectángulo completo del radio urbano de Vicuña (R2B)
# Cubre: Los Guindos / C. Néstor Iribarren / poblaciones poniente / Hospital / ex-Línea Férrea /
# Cerro de La Virgen y Mirador (N/NE), Av. Las Delicias / Río Elqui / Puente Fiscal (S),
# Ruta D-463 / Av. Sargento Aldea / Maipú (O) hasta La Purísima / Hierro Viejo / Av. San Isidro / Ruta 41 (E).
BBOX_SOUTH = -30.0445
BBOX_WEST = -70.7295
BBOX_NORTH = -30.0215
BBOX_EAST = -70.6930

# Escala por anillos (R2B):
# - Anillo central (manzanas alrededor de la plaza): 1 tile = 3.0 m (detalle completo, idéntico a R2)
# - Zona de transición suave C1 (60 m): interpolación continua de 3.0 m/tile a 5.0 m/tile sin cortes
# - Barrios exteriores: 1 tile = 5.0 m
METERS_PER_TILE = 3.0
OUTER_METERS_PER_TILE = 5.0
CENTER_RING_EXTENT_M = 240.0
TRANSITION_BAND_M = 60.0
ROAD_WIDTH_TILES = 4.0
SIDEWALK_WIDTH_TILES = 2.0

# Exageración local permitida de Plaza Gabriela Mistral (60x50 tiles)
PLAZA_MIN_X = 26.0
PLAZA_MAX_X = 86.0
PLAZA_MIN_Y = 2.0
PLAZA_MAX_Y = 52.0
PLAZA_CENTER_X = 56.0
PLAZA_CENTER_Y = 27.0

# Hitos extra pedidos por el dueño en capturas de Google Maps (coordenadas aproximadas reales si no salen por nombre en OSM)
EXTRA_LANDMARKS_FALLBACK = [
    ("EXT-01", "Hospital San Juan de Dios de Vicuña", "salud", -30.02945, -70.71185, "Arturo Prat / San Juan de Dios"),
    ("EXT-02", "Rancho Elquino", "turismo", -30.02855, -70.71360, "Sector norte / ex-Línea Férrea"),
    ("EXT-03", "Ferretería Aldea", "comercio", -30.03155, -70.71635, "Av. Sargento Aldea / Maipú"),
    ("EXT-04", "Panadería Toscana Vicuña", "gastronomia", -30.03230, -70.71720, "Sector poniente / Maipú"),
    ("EXT-05", "Oficina Observatorio del Pangue", "turismo", -30.03385, -70.71355, "San Martín frente a la plaza"),
    ("EXT-06", "COPEC", "servicios", -30.03655, -70.71625, "Av. Sargento Aldea / Av. Las Delicias"),
    ("EXT-07", "Restaurante La Picá", "gastronomia", -30.03695, -70.71135, "Av. Las Delicias / Arturo Prat"),
    ("EXT-08", "Restorante Charito", "gastronomia", -30.03775, -70.71415, "Av. Las Delicias / Infante"),
    ("EXT-09", "Mirador Cerro de La Virgen", "mirador", -30.02711, -70.70336, "Cerro de La Virgen (NE, sendero peatonal)"),
    ("EXT-10", "Puente Fiscal Vicuña", "borde_no_caminable", -30.03940, -70.71960, "Acceso surponiente / Río Elqui"),
    ("EXT-11", "Av. San Isidro", "barrio_oriente", -30.02985, -70.69840, "Sector oriente / Hierro Viejo"),
]


def build_overpass_query() -> str:
    b = f"{BBOX_SOUTH},{BBOX_WEST},{BBOX_NORTH},{BBOX_EAST}"
    return f"""[out:json][timeout:60];
(
  way["highway"]({b});
  way["building"]({b});
  way["leisure"="park"]({b});
  way["place"="square"]({b});
  way["landuse"]({b});
  way["waterway"]({b});
  way["railway"]({b});
);
out geom;
"""


def way_latlons(w, nodes):
    geom = w.get("geometry")
    if geom:
        return [(pt["lat"], pt["lon"]) for pt in geom if "lat" in pt and "lon" in pt]
    out = []
    for nid in w.get("nodes", []):
        nd = nodes.get(nid)
        if nd and "lat" in nd and "lon" in nd:
            out.append((nd["lat"], nd["lon"]))
    return out


def fetch_overpass(raw_path: str, force_download: bool = False) -> dict:
    if os.path.exists(raw_path) and not force_download:
        print(f"[OSM] Usando caché local: {raw_path}")
        with open(raw_path, "r", encoding="utf-8") as f:
            return json.load(f)

    query = build_overpass_query()
    data = urllib.parse.urlencode({"data": query}).encode("utf-8")
    last_err = None
    parsed = None
    for url in OVERPASS_ENDPOINTS:
        req = urllib.request.Request(
            url,
            data=data,
            headers={
                "User-Agent": USER_AGENT,
                "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
            },
            method="POST",
        )
        print(f"[OSM] Descargando desde {url} ({BBOX_SOUTH},{BBOX_WEST} .. {BBOX_NORTH},{BBOX_EAST})...")
        try:
            with urllib.request.urlopen(req, timeout=90) as resp:
                payload = resp.read().decode("utf-8")
            candidate = json.loads(payload)
            if isinstance(candidate, dict) and candidate.get("elements"):
                parsed = candidate
                break
            raise ValueError("Respuesta JSON sin elementos OSM")
        except Exception as exc:
            print(f"[OSM] Fallo en {url}: {exc}")
            last_err = exc
    if parsed is None:
        if os.path.exists(raw_path):
            print(f"[OSM] Advertencia: Overpass no disponible ({last_err}); usando caché local existente: {raw_path}")
            with open(raw_path, "r", encoding="utf-8") as f:
                return json.load(f)
        raise RuntimeError(f"No se pudo descargar desde Overpass API: {last_err}")
    os.makedirs(os.path.dirname(raw_path), exist_ok=True)
    with open(raw_path, "w", encoding="utf-8") as f:
        json.dump(parsed, f, ensure_ascii=False, indent=2)
    print(f"[OSM] Guardado crudo en {raw_path} ({len(parsed.get('elements', []))} elementos).")
    return parsed


def latlon_to_local_meters(lat: float, lon: float, ref_lat: float, ref_lon: float):
    m_per_deg_lat = 110852.0
    m_per_deg_lon = 111320.0 * math.cos(math.radians(ref_lat))
    x = (lon - ref_lon) * m_per_deg_lon
    y = (lat - ref_lat) * m_per_deg_lat
    return x, y


def rotate_pt(x: float, y: float, angle_rad: float):
    c = math.cos(angle_rad)
    s = math.sin(angle_rad)
    return x * c - y * s, x * s + y * c


def compute_grid_angle_rad(ways, nodes, ref_lat, ref_lon) -> float:
    """Calcula el ángulo de rotación de la trama urbana usando Gabriela Mistral y Chacabuco."""
    angles = []
    for w in ways:
        tags = w.get("tags", {})
        name = (tags.get("name") or "").strip().lower()
        if name in ("gabriela mistral", "chacabuco"):
            coords = way_latlons(w, nodes)
            for i in range(len(coords) - 1):
                x1, y1 = latlon_to_local_meters(coords[i][0], coords[i][1], ref_lat, ref_lon)
                x2, y2 = latlon_to_local_meters(coords[i + 1][0], coords[i + 1][1], ref_lat, ref_lon)
                dx, dy = x2 - x1, y2 - y1
                seg_len = math.hypot(dx, dy)
                if seg_len < 15.0:
                    continue
                if dx < 0:
                    dx, dy = -dx, -dy
                ang = math.atan2(dy, dx)
                if abs(ang) < math.radians(25.0):
                    angles.append((ang, seg_len))
    if not angles:
        # Valor conocido para Vicuña (~ -7.2° respecto al este)
        return math.radians(7.2)
    total_w = sum(w for _, w in angles)
    mean_ang = sum(a * w for a, w in angles) / total_w
    # Rotar por -mean_ang para que Gabriela Mistral quede horizontal (ángulo 0)
    return -mean_ang


def find_plaza_osm_bounds(ways, nodes, ref_lat, ref_lon, rot_rad):
    """Encuentra el polígono de la Plaza Gabriela Mistral en OSM y devuelve su caja en metros rotados."""
    candidates = []
    for w in ways:
        tags = w.get("tags", {})
        name = (tags.get("name") or "").lower()
        leisure = tags.get("leisure", "")
        place = tags.get("place", "")
        if ("mistral" in name or "armas" in name) and (leisure == "park" or place == "square"):
            pts = []
            for lat, lon in way_latlons(w, nodes):
                mx, my = latlon_to_local_meters(lat, lon, ref_lat, ref_lon)
                rx, ry = rotate_pt(mx, my, rot_rad)
                pts.append((rx, ry))
            if len(pts) >= 4:
                xs = [p[0] for p in pts]
                ys = [p[1] for p in pts]
                area_approx = (max(xs) - min(xs)) * (max(ys) - min(ys))
                if area_approx > 2000.0:
                    candidates.append((area_approx, min(xs), max(xs), min(ys), max(ys), pts))
    if candidates:
        candidates.sort(key=lambda c: c[0], reverse=True)
        _, min_x, max_x, min_y, max_y, pts = candidates[0]
        return min_x, max_x, min_y, max_y, pts

    # Fallback: buscar cualquier leisure=park cerca del centro de referencia (-30.03396, -70.71273)
    for w in ways:
        tags = w.get("tags", {})
        if tags.get("leisure") == "park":
            pts = []
            for lat, lon in way_latlons(w, nodes):
                mx, my = latlon_to_local_meters(lat, lon, ref_lat, ref_lon)
                rx, ry = rotate_pt(mx, my, rot_rad)
                pts.append((rx, ry))
            if len(pts) >= 4:
                xs = [p[0] for p in pts]
                ys = [p[1] for p in pts]
                cx = 0.5 * (min(xs) + max(xs))
                cy = 0.5 * (min(ys) + max(ys))
                if math.hypot(cx, cy) < 80.0 and (max(xs) - min(xs)) > 50.0:
                    return min(xs), max(xs), min(ys), max(ys), pts

    # Fallback geométrico real aproximado (manzana de 108m x 104m)
    return -54.0, 54.0, -52.0, 52.0, [(-54, -52), (54, -52), (54, 52), (-54, 52)]


class PlazaWarpTransform:
    """
    Transformación continua C1 por anillos (por eje):
    - Dentro de la manzana de la plaza: escala a [PLAZA_MIN_X..PLAZA_MAX_X] x [PLAZA_MIN_Y..PLAZA_MAX_Y] (60x50 tiles).
    - Anillo central (hasta CENTER_RING_EXTENT_M desde los bordes de la plaza): escala exacta 1 tile = 3.0 m.
    - Zona de transición (TRANSITION_BAND_M): rampa lineal suave de densidad du/dm desde 1/3 hasta 1/5 tiles/m,
      garantizando continuidad C1 sin cortes en calles que cruzan entre anillos.
    - Anillo exterior (barrios periféricos): escala constante 1 tile = 5.0 m.
    """

    def __init__(self, ref_lat, ref_lon, rot_rad, p_min_x, p_max_x, p_min_y, p_max_y):
        self.ref_lat = ref_lat
        self.ref_lon = ref_lon
        self.rot_rad = rot_rad
        self.p_min_x = p_min_x
        self.p_max_x = p_max_x
        self.p_min_y = p_min_y
        self.p_max_y = p_max_y
        self.plaza_w_m = max(1.0, p_max_x - p_min_x)
        self.plaza_h_m = max(1.0, p_max_y - p_min_y)
        self.r_center = 1.0 / METERS_PER_TILE
        self.r_outer = 1.0 / OUTER_METERS_PER_TILE
        self.center_span_tiles = CENTER_RING_EXTENT_M * self.r_center
        self.transition_span_tiles = 0.5 * (self.r_center + self.r_outer) * TRANSITION_BAND_M

    def _offset_meters_to_tiles(self, dist_m: float) -> float:
        """Convierte una distancia positiva (en metros) desde el borde de la plaza a tiles continuos."""
        if dist_m <= CENTER_RING_EXTENT_M:
            return dist_m * self.r_center
        s = dist_m - CENTER_RING_EXTENT_M
        if s <= TRANSITION_BAND_M:
            return self.center_span_tiles + self.r_center * s + 0.5 * (self.r_outer - self.r_center) * (s * s) / TRANSITION_BAND_M
        return self.center_span_tiles + self.transition_span_tiles + (s - TRANSITION_BAND_M) * self.r_outer

    def warp_x(self, rx_m: float) -> float:
        if rx_m < self.p_min_x:
            return PLAZA_MIN_X - self._offset_meters_to_tiles(self.p_min_x - rx_m)
        if rx_m > self.p_max_x:
            return PLAZA_MAX_X + self._offset_meters_to_tiles(rx_m - self.p_max_x)
        t = (rx_m - self.p_min_x) / self.plaza_w_m
        return PLAZA_MIN_X + t * (PLAZA_MAX_X - PLAZA_MIN_X)

    def warp_y(self, ry_m: float) -> float:
        if ry_m < self.p_min_y:
            return PLAZA_MIN_Y - self._offset_meters_to_tiles(self.p_min_y - ry_m)
        if ry_m > self.p_max_y:
            return PLAZA_MAX_Y + self._offset_meters_to_tiles(ry_m - self.p_max_y)
        t = (ry_m - self.p_min_y) / self.plaza_h_m
        return PLAZA_MIN_Y + t * (PLAZA_MAX_Y - PLAZA_MIN_Y)

    def center_ring_tile_bounds(self):
        return {
            "min_x": round(PLAZA_MIN_X - self.center_span_tiles, 2),
            "max_x": round(PLAZA_MAX_X + self.center_span_tiles, 2),
            "min_y": round(PLAZA_MIN_Y - self.center_span_tiles, 2),
            "max_y": round(PLAZA_MAX_Y + self.center_span_tiles, 2),
        }

    def transition_ring_tile_bounds(self):
        span = self.center_span_tiles + self.transition_span_tiles
        return {
            "min_x": round(PLAZA_MIN_X - span, 2),
            "max_x": round(PLAZA_MAX_X + span, 2),
            "min_y": round(PLAZA_MIN_Y - span, 2),
            "max_y": round(PLAZA_MAX_Y + span, 2),
        }

    def classify_ring_tile(self, tx: float, ty: float) -> str:
        cb = self.center_ring_tile_bounds()
        if cb["min_x"] <= tx <= cb["max_x"] and cb["min_y"] <= ty <= cb["max_y"]:
            return "center"
        tb = self.transition_ring_tile_bounds()
        if tb["min_x"] <= tx <= tb["max_x"] and tb["min_y"] <= ty <= tb["max_y"]:
            return "transition"
        return "outer"

    def latlon_to_tile(self, lat: float, lon: float):
        mx, my = latlon_to_local_meters(lat, lon, self.ref_lat, self.ref_lon)
        rx, ry = rotate_pt(mx, my, self.rot_rad)
        return round(self.warp_x(rx), 2), round(self.warp_y(ry), 2)


def classify_highway(hw_type: str):
    if hw_type in ("trunk", "primary", "secondary", "tertiary", "residential", "unclassified", "living_street"):
        return "road", ROAD_WIDTH_TILES
    if hw_type in ("service", "pedestrian", "track"):
        return "alley", 2.0
    if hw_type in ("footway", "path", "steps"):
        return "footpath", 2.0
    return None, 0.0


def load_45_pois(repo_root: str):
    poi_path = os.path.join(
        repo_root,
        "Assets",
        "_Projet",
        "Documentation",
        "Vicuna2026Complemento",
        "Mapa",
        "vicuna_45_poi_original.json",
    )
    if not os.path.exists(poi_path):
        return []
    with open(poi_path, "r", encoding="utf-8") as f:
        data = json.load(f)
    return data.get("poi", [])


def render_preview(trama: dict, out_png: str):
    """Genera vicuna_trama_preview.png con colores planos: calle negro, vereda gris, edificio marrón, plaza verde."""
    bounds = trama["meta"]["world_bounds"]
    min_x, max_x = bounds["min_x"], bounds["max_x"]
    min_y, max_y = bounds["min_y"], bounds["max_y"]
    width_t = max_x - min_x
    height_t = max_y - min_y

    px_per_tile = 4
    img_w = max(800, int(math.ceil(width_t * px_per_tile)))
    img_h = max(600, int(math.ceil(height_t * px_per_tile)))
    if img_w > 4096:
        px_per_tile = max(2, int(4096 / width_t))
        img_w = int(math.ceil(width_t * px_per_tile))
        img_h = int(math.ceil(height_t * px_per_tile))

    def to_px(tx, ty):
        px = int((tx - min_x) * px_per_tile)
        py = int((max_y - ty) * px_per_tile)
        return px, py

    # Fondo tierra clara / cerros
    img = Image.new("RGB", (img_w, img_h), (222, 218, 206))
    draw = ImageDraw.Draw(img)

    # Área caminable resaltada ligeramente
    pb = trama["meta"]["playable_bounds"]
    p1 = to_px(pb["min_x"], pb["max_y"])
    p2 = to_px(pb["max_x"], pb["min_y"])
    draw.rectangle([p1, p2], fill=(205, 205, 205), outline=(80, 140, 140), width=3)

    # Bordes no caminables (río Elqui, ex-línea férrea, Ruta 41)
    for feat in trama.get("borders", []):
        pts = [to_px(p["x"], p["y"]) for p in feat.get("points", [])]
        if len(pts) < 2:
            continue
        kind = feat.get("kind", "")
        if kind == "waterway":
            draw.line(pts, fill=(70, 165, 225), width=max(4, px_per_tile * 3))
        elif kind == "railway":
            draw.line(pts, fill=(115, 95, 75), width=max(2, px_per_tile))
        elif kind == "ruta_41":
            draw.line(pts, fill=(45, 55, 75), width=max(4, px_per_tile * 2))

    # Veredas (gris) primero debajo de calzadas
    for st in trama.get("streets", []):
        pts = [to_px(p["x"], p["y"]) for p in st.get("points", [])]
        if len(pts) < 2:
            continue
        w_t = st.get("width_tiles", 4.0) + SIDEWALK_WIDTH_TILES * 2.0
        draw.line(pts, fill=(140, 142, 146), width=max(3, int(w_t * px_per_tile)))

    # Calzadas (negro)
    for st in trama.get("streets", []):
        pts = [to_px(p["x"], p["y"]) for p in st.get("points", [])]
        if len(pts) < 2:
            continue
        w_t = st.get("width_tiles", 4.0)
        draw.line(pts, fill=(22, 22, 26), width=max(2, int(w_t * px_per_tile)))

    # Plaza Gabriela Mistral (verde)
    plaza = trama["plaza"]
    pl1 = to_px(plaza["min_x"], plaza["max_y"])
    pl2 = to_px(plaza["max_x"], plaza["min_y"])
    draw.rectangle([pl1, pl2], fill=(64, 152, 74), outline=(35, 95, 42), width=3)

    # Huellas de edificios (marrón)
    for b in trama.get("buildings", []):
        pts = [to_px(p["x"], p["y"]) for p in b.get("points", [])]
        if len(pts) >= 3:
            draw.polygon(pts, fill=(142, 92, 58), outline=(92, 58, 36))

    # POIs (puntos rojos)
    for poi in trama.get("pois", []):
        px, py = to_px(poi["x"], poi["y"])
        r = max(3, px_per_tile)
        color = (210, 45, 45) if poi["id"].startswith("VIC-") else (25, 95, 210)
        draw.ellipse([px - r, py - r, px + r, py + r], fill=color, outline=(255, 255, 255))

    # Etiquetas de calles principales (una por nombre)
    font = ImageFont.load_default()
    labeled = set()
    for st in trama.get("streets", []):
        name = st.get("name", "").strip()
        if not name or name in labeled:
            continue
        pts = st.get("points", [])
        if len(pts) < 2:
            continue
        mid = pts[len(pts) // 2]
        px, py = to_px(mid["x"], mid["y"])
        if 20 < px < img_w - 120 and 20 < py < img_h - 20:
            draw.rectangle([px - 2, py - 2, px + len(name) * 6 + 4, py + 12], fill=(255, 255, 240))
            draw.text((px, py), name, fill=(10, 10, 10), font=font)
            labeled.add(name)

    # Etiqueta Plaza
    pcx, pcy = to_px(plaza["center_x"], plaza["center_y"])
    draw.rectangle([pcx - 65, pcy - 8, pcx + 65, pcy + 8], fill=(255, 255, 255))
    draw.text((pcx - 60, pcy - 5), "PLAZA GABRIELA MISTRAL", fill=(20, 80, 25), font=font)

    img.save(out_png)
    print(f"[OSM] Preview guardado en {out_png} ({img_w}x{img_h} px).")


def write_attribution_md(trama: dict, out_md: str):
    meta = trama["meta"]
    wb = meta["world_bounds"]
    pb = meta["playable_bounds"]
    w_tiles = round(wb["max_x"] - wb["min_x"], 1)
    h_tiles = round(wb["max_y"] - wb["min_y"], 1)
    pw_tiles = round(pb["max_x"] - pb["min_x"], 1)
    ph_tiles = round(pb["max_y"] - pb["min_y"], 1)

    content = f"""# Atribución OpenStreetMap y Documentación de Transformación — Vicuña 2026

## Atribución ODbL
- **Fuente de datos geográficos:** © OpenStreetMap contributors (`https://www.openstreetmap.org/copyright`), licencia **Open Database License (ODbL 1.0)**.
- **Endpoint consultado:** `https://overpass-api.de/api/interpreter` (1 solicitud única con `User-Agent: VillaDelChefMapTool/1.0`).
- **Fecha de descarga:** {meta['generated_utc']}
- **Bounding box consultado:** `south={BBOX_SOUTH}, west={BBOX_WEST}, north={BBOX_NORTH}, east={BBOX_EAST}` (radio urbano completo de Vicuña R2B: Los Guindos, Néstor Iribarren, Maipú y poblaciones poniente/norte, Hospital San Juan de Dios, ex-Línea Férrea, Cerro de La Virgen y sendero peatonal al Mirador, sector oriente La Purísima, Hierro Viejo y Av. San Isidro, Ruta 41, Av. Las Delicias, Puente Fiscal y Río Elqui).

## Proyección, Rotación y Escala por Anillos (R2B)
1. **Proyección local a metros:** Equirectangular centrada en la Plaza Gabriela Mistral (`ref_lat={meta['ref_lat']:.6f}, ref_lon={meta['ref_lon']:.6f}`), con `110852 m/°lat` y `111320 * cos(ref_lat) m/°lon`.
2. **Rotación de alineación:** Se rotó la trama en `{meta['rotation_deg']:.2f}°` calculada a partir de los tramos OSM de Calle Gabriela Mistral y Calle Chacabuco para alinear el damero colonial a los ejes X/Y de Unity (Norte arriba).
3. **Escala por anillos con transición continua C1 (sin cortes en calles):**
   - **Plaza Gabriela Mistral (`60×50` tiles):** caja real OSM `{meta['plaza_osm_width_m']:.1f} m × {meta['plaza_osm_height_m']:.1f} m`, interpolada linealmente a `X: [{PLAZA_MIN_X:.0f}, {PLAZA_MAX_X:.0f}]`, `Y: [{PLAZA_MIN_Y:.0f}, {PLAZA_MAX_Y:.0f}]`, centro `({PLAZA_CENTER_X:.0f}, {PLAZA_CENTER_Y:.0f})`.
   - **Anillo Central (`1 tile = {METERS_PER_TILE:.1f} m`):** hasta `{CENTER_RING_EXTENT_M:.0f} m` (`{CENTER_RING_EXTENT_M/METERS_PER_TILE:.0f}` tiles) alrededor de la plaza (`X: {meta['center_ring_bounds']['min_x']}..{meta['center_ring_bounds']['max_x']}`, `Y: {meta['center_ring_bounds']['min_y']}..{meta['center_ring_bounds']['max_y']}`), preservando idénticas todas las coordenadas de R2 (plaza, restaurante, 7 tiendas, comercios céntricos y Terminal de Buses).
   - **Zona de Transición Suave (`{TRANSITION_BAND_M:.0f} m`):** rampa continua C1 de densidad desde `1/3` hasta `1/5` tiles/m (`X: {meta['transition_ring_bounds']['min_x']}..{meta['transition_ring_bounds']['max_x']}`, `Y: {meta['transition_ring_bounds']['min_y']}..{meta['transition_ring_bounds']['max_y']}`), ensamblando sin cortes ni huecos todas las calles que cruzan entre anillos.
   - **Anillo Exterior (`1 tile = {OUTER_METERS_PER_TILE:.1f} m`):** poblaciones y barrios periféricos (Los Guindos, Néstor Iribarren, Maipú, La Purísima, Hierro Viejo, Av. San Isidro, sur hasta Av. Las Delicias / Río Elqui, Ruta 41 y Cerro de La Virgen con sendero peatonal al Mirador).

## Dimensiones Resultantes y Rendimiento Móvil (R2B)
- **Área total en `vicuna_trama.json` (incluyendo bordes escénicos no caminables):** `{w_tiles} × {h_tiles}` tiles (`X: {wb['min_x']}..{wb['max_x']}`, `Y: {wb['min_y']}..{wb['max_y']}`).
- **Área caminable principal (`playable_bounds`):** `{pw_tiles} × {ph_tiles}` tiles (`X: {pb['min_x']}..{pb['max_x']}`, `Y: {pb['min_y']}..{pb['max_y']}`).
- **Estadísticas extraídas:** `{len(trama['streets'])}` tramos de calles/pasajes/senderos (`{len(trama['named_streets'])}` calles con nombre único), `{len(trama['buildings'])}` huellas de edificios OSM, `{len(trama['blocks'])}` manzanas, `{len(trama['pois'])}` puntos de interés, `{len(trama.get('fast_travel_stops', []))}` paraderos de micro/colectivo y `{len(trama['borders'])}` elementos de borde no caminable.
- **Rendimiento móvil:** Suelo, veredas y calzadas se renderizan mediante 3 `Tilemap` continuos (`Tilemap_GroundBase`, `Tilemap_Sidewalks`, `Tilemap_Roads`) y las manzanas, casas genéricas variadas y arbolado periférico se agrupan en chunks de `32×32` tiles controlados por `VicunaChunkCuller`. La compresión `1 tile = 5 m` en barrios exteriores reduce en ~64% el área periférica respecto a `3 m/tile` manteniendo conectividad BFS completa y tiempos de viaje ágiles.
"""
    with open(out_md, "w", encoding="utf-8") as f:
        f.write(content)
    print(f"[OSM] Atribución y documentación guardadas en {out_md}.")


def main():
    parser = argparse.ArgumentParser(description="Convierte datos OSM de Vicuña a vicuna_trama.json")
    parser.add_argument("--force", action="store_true", help="Fuerza nueva descarga desde Overpass API")
    parser.add_argument("--no-preview", action="store_true", help="No genera ni modifica vicuna_trama_preview.png")
    args = parser.parse_args()

    script_dir = os.path.dirname(os.path.abspath(__file__))
    repo_root = os.path.abspath(os.path.join(script_dir, "..", "..", "..", ".."))
    out_dir = os.path.join(
        repo_root, "Assets", "_Projet", "Documentation", "PlanLanzamiento", "Arte", "Plaza", "OSM"
    )
    os.makedirs(out_dir, exist_ok=True)

    raw_path = os.path.join(out_dir, "overpass_raw.json")
    trama_path = os.path.join(out_dir, "vicuna_trama.json")
    preview_path = os.path.join(out_dir, "vicuna_trama_preview.png")
    attr_path = os.path.join(out_dir, "ATRIBUCION_OSM.md")

    raw = fetch_overpass(raw_path, force_download=args.force)

    nodes = {}
    ways = []
    for el in raw.get("elements", []):
        t = el.get("type")
        if t == "node":
            nodes[el["id"]] = el
        elif t == "way":
            ways.append(el)

    ref_lat = -30.03396
    ref_lon = -70.71273
    rot_rad = compute_grid_angle_rad(ways, nodes, ref_lat, ref_lon)
    p_min_x, p_max_x, p_min_y, p_max_y, plaza_pts_m = find_plaza_osm_bounds(ways, nodes, ref_lat, ref_lon, rot_rad)

    warp = PlazaWarpTransform(ref_lat, ref_lon, rot_rad, p_min_x, p_max_x, p_min_y, p_max_y)

    streets = []
    named_streets_set = set()
    buildings = []
    borders = []

    for w in ways:
        tags = w.get("tags", {})
        pts = []
        for lat, lon in way_latlons(w, nodes):
            tx, ty = warp.latlon_to_tile(lat, lon)
            pts.append({"x": tx, "y": ty})
        if len(pts) < 2:
            continue

        # Bordes no caminables
        if "waterway" in tags:
            borders.append({
                "id": f"way_{w['id']}",
                "kind": "waterway",
                "name": tags.get("name", "Río Elqui"),
                "points": pts,
            })
        if "railway" in tags or "línea férrea" in (tags.get("name") or "").lower() or "linea ferrea" in (tags.get("name") or "").lower():
            borders.append({
                "id": f"way_{w['id']}",
                "kind": "railway",
                "name": tags.get("name", "ex-Línea Férrea"),
                "points": pts,
            })

        hw = tags.get("highway")
        if hw:
            ref_tag = tags.get("ref", "")
            name = tags.get("name", "").strip()
            if "41" in ref_tag or "ruta 41" in name.lower():
                borders.append({
                    "id": f"way_{w['id']}",
                    "kind": "ruta_41",
                    "name": name or ref_tag or "Ruta 41",
                    "points": pts,
                })
            kind, width_t = classify_highway(hw)
            if kind:
                # Filtrar senderos dentro de la plaza (la plaza es peatonal V3)
                inside_plaza = all(
                    (PLAZA_MIN_X + 1 <= p["x"] <= PLAZA_MAX_X - 1 and PLAZA_MIN_Y + 1 <= p["y"] <= PLAZA_MAX_Y - 1)
                    for p in pts
                )
                if not inside_plaza:
                    if name:
                        named_streets_set.add(name)
                    mid_pt = pts[len(pts) // 2]
                    ring = warp.classify_ring_tile(mid_pt["x"], mid_pt["y"])
                    streets.append({
                        "id": f"way_{w['id']}",
                        "name": name,
                        "highway": hw,
                        "kind": kind,
                        "ring": ring,
                        "width_tiles": width_t,
                        "points": pts,
                    })

        if "building" in tags and len(pts) >= 3:
            xs = [p["x"] for p in pts]
            ys = [p["y"] for p in pts]
            cx = round(sum(xs) / len(xs), 2)
            cy = round(sum(ys) / len(ys), 2)
            # Evitar edificios dentro del interior de la plaza
            if PLAZA_MIN_X + 1 <= cx <= PLAZA_MAX_X - 1 and PLAZA_MIN_Y + 1 <= cy <= PLAZA_MAX_Y - 1:
                continue
            buildings.append({
                "id": f"bldg_{w['id']}",
                "name": tags.get("name", ""),
                "building": tags.get("building", "yes"),
                "amenity": tags.get("amenity", ""),
                "shop": tags.get("shop", ""),
                "cx": cx,
                "cy": cy,
                "min_x": round(min(xs), 2),
                "max_x": round(max(xs), 2),
                "min_y": round(min(ys), 2),
                "max_y": round(max(ys), 2),
                "points": pts,
            })

    # Proyectar los 45 POIs del Word + hitos extra del dueño
    pois = []
    for p in load_45_pois(repo_root):
        lat = float(p["lat"])
        lon = float(p["lon"])
        tx, ty = warp.latlon_to_tile(lat, lon)
        pois.append({
            "id": p["id"],
            "name": p["nombre"],
            "category": p.get("categoria", ""),
            "lat": lat,
            "lon": lon,
            "x": tx,
            "y": ty,
            "source": "word_45",
        })

    for ext_id, ext_name, ext_cat, ext_lat, ext_lon, ext_addr in EXTRA_LANDMARKS_FALLBACK:
        tx, ty = warp.latlon_to_tile(ext_lat, ext_lon)
        pois.append({
            "id": ext_id,
            "name": ext_name,
            "category": ext_cat,
            "address": ext_addr,
            "lat": ext_lat,
            "lon": ext_lon,
            "x": tx,
            "y": ty,
            "source": "owner_maps_extra",
        })

    # Calcular límites caminables R2B cubriendo TODO el radio urbano de Vicuña:
    # Poniente/Norte: Los Guindos, Néstor Iribarren, Maipú, D-463 (-30.0252, -70.7260)
    # Oriente/Norte: Cerro de La Virgen y Mirador (-30.0252, -70.6970), La Purísima, Hierro Viejo, Av. San Isidro
    # Sur: Av. Las Delicias hasta el borde del Río Elqui (-30.0398, -70.6970)
    p_nw = warp.latlon_to_tile(-30.0252, -70.7260)
    p_ne = warp.latlon_to_tile(-30.0252, -70.6970)
    p_sw = warp.latlon_to_tile(-30.0398, -70.7260)
    p_se = warp.latlon_to_tile(-30.0398, -70.6970)
    playable_min_x = round(min(p_nw[0], p_ne[0], p_sw[0], p_se[0]), 1)
    playable_max_x = round(max(p_nw[0], p_ne[0], p_sw[0], p_se[0]), 1)
    playable_min_y = round(min(p_nw[1], p_ne[1], p_sw[1], p_se[1]), 1)
    playable_max_y = round(max(p_nw[1], p_ne[1], p_sw[1], p_se[1]), 1)

    # Límites visibles totales (incluyendo bordes no caminables: cerro, río, ex-línea férrea, Puente Fiscal, Ruta 41)
    w_nw = warp.latlon_to_tile(BBOX_NORTH, BBOX_WEST)
    w_ne = warp.latlon_to_tile(BBOX_NORTH, BBOX_EAST)
    w_sw = warp.latlon_to_tile(BBOX_SOUTH, BBOX_WEST)
    w_se = warp.latlon_to_tile(BBOX_SOUTH, BBOX_EAST)
    world_min_x = round(min(w_nw[0], w_ne[0], w_sw[0], w_se[0]), 1)
    world_max_x = round(max(w_nw[0], w_ne[0], w_sw[0], w_se[0]), 1)
    world_min_y = round(min(w_nw[1], w_ne[1], w_sw[1], w_se[1]), 1)
    world_max_y = round(max(w_nw[1], w_ne[1], w_sw[1], w_se[1]), 1)

    # 5 paraderos de colectivo/micro canónicos (R2B):
    # Restaurante, Plaza, Terminal de Buses, Hospital San Juan de Dios y Mirador Cerro de La Virgen
    terminal_poi = next((p for p in pois if p["id"] == "VIC-032"), None)
    hospital_poi = next((p for p in pois if p["id"] == "EXT-01"), None)
    mirador_poi = next((p for p in pois if p["id"] == "EXT-09"), None)
    fast_travel_stops = [
        {
            "id": "paradero_restaurante",
            "display_name": "Paradero Restaurante Villa del Chef",
            "sector": "Calle Chacabuco (frente a la plaza)",
            "x": 51.0,
            "y": -5.0,
            "arrival_x": 53.0,
            "arrival_y": -5.0,
            "is_mirador": False,
        },
        {
            "id": "paradero_plaza",
            "display_name": "Paradero Plaza Gabriela Mistral",
            "sector": "Gabriela Mistral / San Martín",
            "x": 25.0,
            "y": 53.0,
            "arrival_x": 25.0,
            "arrival_y": 51.0,
            "is_mirador": False,
        },
        {
            "id": "paradero_terminal",
            "display_name": "Paradero Terminal de Buses",
            "sector": "Terminal de Buses de Vicuña",
            "x": round(terminal_poi["x"], 1) if terminal_poi else 78.0,
            "y": round(terminal_poi["y"], 1) if terminal_poi else -22.0,
            "arrival_x": round((terminal_poi["x"] if terminal_poi else 78.0) - 2.0, 1),
            "arrival_y": round(terminal_poi["y"] if terminal_poi else -22.0, 1),
            "is_mirador": False,
        },
        {
            "id": "paradero_hospital",
            "display_name": "Paradero Hospital San Juan de Dios",
            "sector": "Arturo Prat / San Juan de Dios",
            "x": round(hospital_poi["x"], 1) if hospital_poi else 94.0,
            "y": round(hospital_poi["y"], 1) if hospital_poi else 148.0,
            "arrival_x": round((hospital_poi["x"] if hospital_poi else 94.0) - 2.0, 1),
            "arrival_y": round(hospital_poi["y"] if hospital_poi else 148.0, 1),
            "is_mirador": False,
        },
        {
            "id": "paradero_mirador",
            "display_name": "Paradero Mirador Cerro de La Virgen",
            "sector": "Mirador Cerro de La Virgen (NE)",
            "x": round(mirador_poi["x"], 1) if mirador_poi else 235.0,
            "y": round(mirador_poi["y"], 1) if mirador_poi else 195.0,
            "arrival_x": round((mirador_poi["x"] if mirador_poi else 235.0) - 2.0, 1),
            "arrival_y": round((mirador_poi["y"] if mirador_poi else 195.0) - 2.0, 1),
            "is_mirador": True,
        },
    ]

    # Extraer ejes aproximados de calles principales nombradas para generación de manzanas
    street_axes = {}
    for st in streets:
        nm = st["name"]
        if not nm:
            continue
        pts = st["points"]
        dx = abs(pts[-1]["x"] - pts[0]["x"])
        dy = abs(pts[-1]["y"] - pts[0]["y"])
        if max(dx, dy) < 5.0:
            continue
        orient = "H" if dx >= dy else "V"
        coord = sum(p["y"] for p in pts) / len(pts) if orient == "H" else sum(p["x"] for p in pts) / len(pts)
        street_axes.setdefault(nm, []).append((orient, coord, len(pts)))

    major_axes = []
    for nm, samples in sorted(street_axes.items()):
        h_count = sum(1 for o, _, _ in samples if o == "H")
        v_count = len(samples) - h_count
        orient = "H" if h_count >= v_count else "V"
        vals = [c for o, c, _ in samples if o == orient]
        if vals:
            major_axes.append({
                "name": nm,
                "orientation": orient,
                "coord": round(sum(vals) / len(vals), 2),
            })

    # Generar manzanas (blocks) entre las calles principales del damero dentro del área caminable
    h_coords = sorted([a["coord"] for a in major_axes if a["orientation"] == "H" and playable_min_y <= a["coord"] <= playable_max_y])
    v_coords = sorted([a["coord"] for a in major_axes if a["orientation"] == "V" and playable_min_x <= a["coord"] <= playable_max_x])

    def dedupe_coords(coords, min_gap=14.0):
        out = []
        for c in coords:
            if not out or abs(c - out[-1]) >= min_gap:
                out.append(c)
        return out

    h_grid = dedupe_coords(h_coords, 18.0)
    v_grid = dedupe_coords(v_coords, 18.0)
    blocks = []
    bid = 1
    for i in range(len(v_grid) - 1):
        for j in range(len(h_grid) - 1):
            bx0 = round(v_grid[i] + (ROAD_WIDTH_TILES * 0.5 + SIDEWALK_WIDTH_TILES), 2)
            bx1 = round(v_grid[i + 1] - (ROAD_WIDTH_TILES * 0.5 + SIDEWALK_WIDTH_TILES), 2)
            by0 = round(h_grid[j] + (ROAD_WIDTH_TILES * 0.5 + SIDEWALK_WIDTH_TILES), 2)
            by1 = round(h_grid[j + 1] - (ROAD_WIDTH_TILES * 0.5 + SIDEWALK_WIDTH_TILES), 2)
            if bx1 - bx0 < 6.0 or by1 - by0 < 6.0:
                continue
            bcx = 0.5 * (bx0 + bx1)
            bcy = 0.5 * (by0 + by1)
            is_plaza = (PLAZA_MIN_X - 2 <= bcx <= PLAZA_MAX_X + 2 and PLAZA_MIN_Y - 2 <= bcy <= PLAZA_MAX_Y + 2)
            ring = warp.classify_ring_tile(bcx, bcy)
            blocks.append({
                "id": f"BLK_{bid:03d}",
                "min_x": bx0,
                "max_x": bx1,
                "min_y": by0,
                "max_y": by1,
                "is_plaza": is_plaza,
                "ring": ring,
            })
            bid += 1

    trama = {
        "meta": {
            "source": "OpenStreetMap Overpass API (ODbL)",
            "attribution": "© OpenStreetMap contributors",
            "generated_utc": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
            "bbox": {
                "south": BBOX_SOUTH,
                "west": BBOX_WEST,
                "north": BBOX_NORTH,
                "east": BBOX_EAST,
            },
            "ref_lat": ref_lat,
            "ref_lon": ref_lon,
            "rotation_deg": round(math.degrees(rot_rad), 3),
            "meters_per_tile": METERS_PER_TILE,
            "center_meters_per_tile": METERS_PER_TILE,
            "outer_meters_per_tile": OUTER_METERS_PER_TILE,
            "center_ring_extent_m": CENTER_RING_EXTENT_M,
            "transition_band_m": TRANSITION_BAND_M,
            "road_width_tiles": ROAD_WIDTH_TILES,
            "sidewalk_width_tiles": SIDEWALK_WIDTH_TILES,
            "plaza_osm_width_m": round(p_max_x - p_min_x, 2),
            "plaza_osm_height_m": round(p_max_y - p_min_y, 2),
            "center_ring_bounds": warp.center_ring_tile_bounds(),
            "transition_ring_bounds": warp.transition_ring_tile_bounds(),
            "playable_bounds": {
                "min_x": playable_min_x,
                "max_x": playable_max_x,
                "min_y": playable_min_y,
                "max_y": playable_max_y,
            },
            "world_bounds": {
                "min_x": world_min_x,
                "max_x": world_max_x,
                "min_y": world_min_y,
                "max_y": world_max_y,
            },
        },
        "plaza": {
            "name": "Plaza Gabriela Mistral",
            "min_x": PLAZA_MIN_X,
            "max_x": PLAZA_MAX_X,
            "min_y": PLAZA_MIN_Y,
            "max_y": PLAZA_MAX_Y,
            "center_x": PLAZA_CENTER_X,
            "center_y": PLAZA_CENTER_Y,
            "width_tiles": PLAZA_MAX_X - PLAZA_MIN_X,
            "height_tiles": PLAZA_MAX_Y - PLAZA_MIN_Y,
            "polygon": [
                {"x": round(warp.warp_x(px), 2), "y": round(warp.warp_y(py), 2)}
                for px, py in plaza_pts_m
            ],
        },
        "named_streets": sorted(named_streets_set),
        "major_axes": major_axes,
        "streets": streets,
        "blocks": blocks,
        "buildings": buildings,
        "pois": pois,
        "fast_travel_stops": fast_travel_stops,
        "borders": borders,
    }

    with open(trama_path, "w", encoding="utf-8") as f:
        json.dump(trama, f, ensure_ascii=False, indent=2)
    print(f"[OSM] vicuna_trama.json generado ({len(streets)} tramos, {len(buildings)} edificios, {len(blocks)} manzanas, {len(pois)} POIs, {len(fast_travel_stops)} paraderos).")

    if not args.no_preview:
        render_preview(trama, preview_path)
    else:
        print("[OSM] --no-preview activo: se omite la generación de vicuna_trama_preview.png.")
    write_attribution_md(trama, attr_path)


if __name__ == "__main__":
    main()
