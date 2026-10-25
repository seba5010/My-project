#!/usr/bin/env python3
"""Build non-destructive 4x16 character sheets from the reviewed source frames.

The source art under Art/Characters/Friends and Assets/_Drop is read-only.  Every
output is written under Generated/CharacterSprites and can be regenerated.
"""

from __future__ import annotations

import json
import re
import unicodedata
from collections import Counter, deque
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


PROJECT = Path(__file__).resolve().parents[6]
FRIENDS = PROJECT / "Assets/_Projet/Art/Characters/Friends"
DATASET = PROJECT / "Assets/_Drop/personajes/dataset_frames_individuales"
GENERATED = PROJECT / "Assets/_Projet/Generated/CharacterSprites"
REPORT_DIR = PROJECT / "Assets/_Projet/Documentation/QA/Characters/Codex/20261025"

CELL = 128
ROWS = 16
COLS = 4
FLOOR_EXCLUSIVE = 122
BOTTOM_MARGIN = CELL - FLOOR_EXCLUSIVE  # 6 px
SAFE_MARGIN = 4

CANONICAL_HEIGHTS = (
    (102, 102, 102, 102),  # Idle Down
    (102, 102, 102, 102),  # Walk Down
    (106, 106, 106, 106),  # Idle Up
    (102, 102, 102, 102),  # Walk Up
    (106, 106, 106, 106),  # Idle Left
    (106, 106, 104, 104),  # Walk Left
    (110, 108, 108, 110),  # Idle Right
    (104, 106, 106, 108),  # Walk Right
    (106, 106, 106, 106),  # Cook Down
    (106, 106, 106, 106),  # Cook Up
    (106, 106, 106, 106),  # Cook Left
    (114, 114, 114, 114),  # Cook Right
    (110, 110, 112, 108),  # Think
    (96, 84, 84, 102),     # Pickup
    (114, 114, 112, 114),  # Carry / Serve
    (118, 118, 118, 118),  # Celebrate
)

OUTFITS = {
    "rnormal": "ropa_normal",
    "rnchef": "ropa_negra_chef",
    "rbchef": "ropa_blanca_chef",
}

# These legacy outfits predate the extracted-frame dataset. Their reviewed
# PNGs use explicit 4x16 semantics but non-uniform export dimensions; no
# generic geometry guess is made.
RAW_LAYOUTS = {
    ("diego_serena", "rbchef"): (4, 16),
    ("erin", "rnchef"): (4, 16),
    ("jorge", "rbchef"): (4, 16),
    ("juan", "rnchef"): (4, 16),
    ("juan", "rbchef"): (4, 16),
    ("mario", "rnchef"): (4, 16),
    ("mario", "rbchef"): (4, 16),
    ("maty_hermano", "rnchef"): (4, 16),
    ("maty_hermano", "rbchef"): (4, 16),
    ("mauricio", "rnormal"): (4, 16),
    ("mauricio", "rnchef"): (4, 16),
    ("mauricio", "rbchef"): (4, 16),
}

# The legacy atlases are visibly complete, but their sprites do not share an
# exact vertical stride. Most can be split at per-column alpha valleys. A few
# densely packed exports have overlapping row extents and require a seeded
# foreground partition instead of any rectangular row crop.
OVERLAPPING_LAYOUTS = {
    # The poses touch or overlap vertically; rectangular/valley crops leave
    # the neighbouring shoes, hair or entire head inside the wrong frame.
    ("mauricio", "rnormal"),
}
SEGMENTED_LAYOUTS = {
    ("erin", "rnchef"),
    ("jorge", "rbchef"),
    ("juan", "rbchef"),
    ("mauricio", "rnormal"),
    ("mauricio", "rnchef"),
    ("mauricio", "rbchef"),
}

# The first black-chef column has a large left margin and the four pose axes
# are not spaced at width/4.  These reviewed midpoints keep props (notably the
# pickup box) with their owning pose instead of slicing them into a neighbour.
CUSTOM_X_BOUNDARIES = {
    ("mario", "rnchef"): (0, 264, 443, 620, 887),
    ("mario", "rbchef"): (0, 264, 443, 620, 887),
    ("maty_hermano", "rnchef"): (0, 293, 447, 598, 887),
    ("maty_hermano", "rbchef"): (0, 293, 447, 598, 887),
    ("mauricio", "rnchef"): (0, 280, 445, 620, 887),
}

LEGACY_BAND_CLEANUP = {
    ("diego_serena", "rbchef"),
    ("erin", "rnchef"),
    ("jorge", "rbchef"),
    ("juan", "rnchef"),
    ("juan", "rbchef"),
    ("mario", "rnchef"),
    ("mario", "rbchef"),
    ("maty_hermano", "rnchef"),
    ("maty_hermano", "rbchef"),
    ("mauricio", "rbchef"),
}

# Characters without a dedicated chef atlas still need both uniforms because
# every Friend may become Player or Helper. These are rebuilt from that same
# character's canonical motion layer; identity, anatomy, props and timing are
# kept intact while only the garment palette/details are transferred.
DERIVED_CHEF_OUTFITS = {
    **{
        (character_id, "rnchef"): ("rnormal", "black")
        for character_id in ("camilo", "millaray", "nico", "nikol", "rafa", "seba", "sebas", "tori")
    },
    **{
        (character_id, "rbchef"): ("rnormal", "white")
        for character_id in ("camilo", "millaray", "nico", "nikol", "rafa", "seba", "sebas", "tori")
    },
    ("diego_serena", "rbchef"): ("rnchef", "white"),
    ("erin", "rbchef"): ("rnormal", "white"),
    ("mario", "rnchef"): ("rnormal", "black"),
    ("mario", "rbchef"): ("rnchef", "white"),
    ("maty_hermano", "rnchef"): ("rnormal", "black"),
    ("maty_hermano", "rbchef"): ("rnchef", "white"),
}

DERIVED_ACTION_STATES = {
    # The packed black atlas splits heads and torsos across neighbouring cells
    # in its locomotion rows. Rebuild only those eight states from Erin's own
    # complete normal atlas, preserving identity and motion while transferring
    # the black chef uniform.
    ("erin", "rnchef"): ("rnormal", "black", tuple(range(0, 8))),
    # The packed legacy white sheet mixes neighbouring heads into its last
    # rows. Jorge's complete normal actions keep his exact identity and props;
    # only the chef palette is transferred.
    ("jorge", "rbchef"): ("rnormal", "white", tuple(range(12, 16))),
}

LONG_HAIR_UNIFORM_PROTECTION = {"andrea", "dana", "millaray", "nikol"}

# Several compact chef atlases contain valid side-walk cycles but label those
# same moving drawings as side idles.  Repeating a neutral frame from the
# matching chef walk preserves the real uniform (and avoids importing casual
# backpacks/hair accessories) while restoring the intended static silhouette.
COMPACT_CHEF_IDLE_REPAIRS = {
    ("andrea", "rbchef"),
    ("andres_arica", "rnchef"),
    ("andres_arica", "rbchef"),
    ("bastian", "rnchef"),
    ("bastian", "rbchef"),
    ("belial", "rnchef"),
    ("benja_bacaba", "rnchef"),
    ("benja_bacaba", "rbchef"),
    ("carlos", "rnchef"),
    ("carlos", "rbchef"),
    ("dana", "rnchef"),
    ("dana", "rbchef"),
}

# Some compact atlases omit one directional walk.  The casual sheet supplies
# a correct leg cycle, but its upper body may include a backpack or hoodie.
# Keep only those moving legs and combine them with the matching chef idle
# torso so no casual accessory leaks into the reconstructed uniform.
CHEF_WALK_TORSO_REPAIRS = {
    ("andrea", "rbchef"): {3: 2},
    ("andres_arica", "rnchef"): {3: 2},
    ("andres_arica", "rbchef"): {3: 2},
    ("bastian", "rnchef"): {3: 2},
    ("bastian", "rbchef"): {3: 2},
    ("belial", "rnchef"): {3: 2},
    ("benja_bacaba", "rnchef"): {1: 0},
    ("benja_bacaba", "rbchef"): {1: 0},
    ("carlos", "rnchef"): {3: 2},
    ("carlos", "rbchef"): {3: 2},
}

LONG_HAIR_BACK_WALK_REPAIRS = {
    ("dana", "rnchef"): {3: (2, 5)},
    ("dana", "rbchef"): {3: (2, 5)},
}

# Source rows that are semantically wrong or incomplete are replaced only for
# the affected state, always from the same character and an already-built
# canonical outfit.
SEMANTIC_STATE_REPAIRS = {
    # The black atlas repeats a second thinking row where pickup should be.
    # The same identity's normal sheet has the complete crouch and box pose.
    ("juan", "rnchef"): {13: ("rnormal", "black"), 15: ("rnormal", "black")},
    ("duvan", "rbchef"): {14: ("rnormal", "white")},
    ("erin", "rnchef"): {14: ("rnormal", "black")},
    ("erin", "rbchef"): {14: ("rnormal", "white")},
    ("andrea", "rbchef"): {3: ("rnchef", "white")},
    ("andres_arica", "rnchef"): {3: ("rnormal", "black")},
    ("andres_arica", "rbchef"): {
        3: ("rnchef", "white"),
        9: ("rnchef", "white"),
        10: ("rnchef", "white"),
        11: ("rnchef", "white"),
    },
    ("bastian", "rnchef"): {3: ("rnormal", "black")},
    ("bastian", "rbchef"): {
        3: ("rnchef", "white"),
        10: ("rnchef", "white"),
        11: ("rnchef", "white"),
    },
    ("belial", "rnchef"): {3: ("rnormal", "black")},
    ("benja_bacaba", "rnchef"): {
        state: ("rnormal", "black") for state in (1, 8, 9, 10, 11, 14)
    },
    ("benja_bacaba", "rbchef"): {
        state: ("rnormal", "white") for state in (1, 8, 9, 10, 11, 14)
    },
    ("carlos", "rnchef"): {3: ("rnormal", "black")},
    ("carlos", "rbchef"): {
        3: ("rnchef", "white"),
        10: ("rnchef", "white"),
        11: ("rnchef", "white"),
    },
    ("dana", "rnchef"): {
        3: ("rnormal", "black"),
        9: ("rnormal", "black"),
    },
    ("dana", "rbchef"): {
        3: ("rnchef", "white"),
        9: ("rnormal", "white"),
    },
    ("diego_vallenar", "rbchef"): {
        10: ("rnchef", "white"),
        11: ("rnchef", "white"),
    },
}

TEMPLATE_STATE_REPAIRS = {
    ("zack", outfit): ("nico", outfit, (12, 13, 14, 15))
    for outfit in OUTFITS
}

FOOD_OVERLAY_REPAIRS = {
    ("alex", "rnchef"): ("rnormal", 14),
    ("amaro", "rnchef"): ("rnormal", 14),
    ("amaro", "rbchef"): ("rnormal", 14),
}

NORMAL_DATASET_PREFERRED = {"alex", "andres_arica", "carlos", "nico", "tori", "zack"}

COMPACT_LOCOMOTION_ROWS = {
    ("andrea", "rbchef"): 5,
    ("andres_arica", "rbchef"): 5,
}

ACTION_ROW_OVERRIDES = {
    ("andres_arica", "rbchef"): (6, 7, 8, 10),
    ("carlos", "rnchef"): (9, 11, 12, 13),
    ("carlos", "rbchef"): (8, 8, 9, 11),
}

FORCE_RECOMPOSE_STATES = {
    # This reviewed sheet contains enlarged waist-only kitchen poses (the
    # defect visible in the user's screenshot).
    ("andrea", "rbchef"): {8, 9},
}


def slug(value: str) -> str:
    value = unicodedata.normalize("NFKD", value).encode("ascii", "ignore").decode("ascii")
    return re.sub(r"[^a-z0-9]+", "_", value.lower()).strip("_")


def alpha_bbox(image: Image.Image):
    return image.getchannel("A").getbbox()


def remove_edge_background(image: Image.Image) -> Image.Image:
    """Clear a flat legacy backdrop only where it is connected to the edge."""
    image = image.convert("RGBA")
    # Legacy exports carry nearly invisible resampling residue far outside the
    # painted sprite.  Alpha-bbox must ignore it or a tiny edge speck makes a
    # complete character normalize at miniature scale.
    alpha = image.getchannel("A").point(lambda value: 0 if value < 12 else value)
    image.putalpha(alpha)
    pixels = image.load()
    width, height = image.size
    corners = [pixels[0, 0], pixels[width - 1, 0], pixels[0, height - 1], pixels[width - 1, height - 1]]
    if sum(1 for color in corners if color[3] < 16) >= 3:
        bbox = image.getchannel("A").getbbox()
        if bbox is None or bbox == (0, 0, width, height):
            return image
        nested = image.crop(bbox)
        nested_pixels = nested.load()
        nested_corners = [
            nested_pixels[0, 0],
            nested_pixels[nested.width - 1, 0],
            nested_pixels[0, nested.height - 1],
            nested_pixels[nested.width - 1, nested.height - 1],
        ]
        if sum(1 for color in nested_corners if color[3] >= 16) < 2:
            return image
        cleaned = remove_edge_background(nested)
        result = Image.new("RGBA", image.size, (0, 0, 0, 0))
        result.alpha_composite(cleaned, (bbox[0], bbox[1]))
        return result

    edge = []
    for x in range(width):
        edge.extend((pixels[x, 0], pixels[x, height - 1]))
    for y in range(height):
        edge.extend((pixels[0, y], pixels[width - 1, y]))
    opaque_edge = [(r, g, b) for r, g, b, a in edge if a >= 16]
    if not opaque_edge:
        return image
    background, count = Counter(opaque_edge).most_common(1)[0]
    if count / len(edge) < 0.12:
        return image

    result = image.copy()
    out = result.load()
    visited = bytearray(width * height)
    queue = deque()
    for x in range(width):
        queue.append((x, 0))
        queue.append((x, height - 1))
    for y in range(height):
        queue.append((0, y))
        queue.append((width - 1, y))

    def matches(color):
        return color[3] >= 16 and sum((color[index] - background[index]) ** 2 for index in range(3)) <= 18 * 18

    while queue:
        x, y = queue.popleft()
        offset = y * width + x
        if visited[offset]:
            continue
        visited[offset] = 1
        if not matches(pixels[x, y]):
            continue
        r, g, b, _ = out[x, y]
        out[x, y] = (r, g, b, 0)
        if x > 0:
            queue.append((x - 1, y))
        if x + 1 < width:
            queue.append((x + 1, y))
        if y > 0:
            queue.append((x, y - 1))
        if y + 1 < height:
            queue.append((x, y + 1))
    return result


def empty_frame() -> Image.Image:
    return Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))


def is_empty(image: Image.Image | None) -> bool:
    return image is None or alpha_bbox(image) is None


def mirror(image: Image.Image | None) -> Image.Image | None:
    return image.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if image is not None else None


def load_dataset_grid(folder: Path):
    grid: dict[tuple[int, int], Image.Image] = {}
    rows = cols = 0
    for path in sorted(folder.glob("frame_*.png")):
        match = re.search(r"_r(\d+)_c(\d+)$", path.stem)
        if not match:
            continue
        row, col = int(match.group(1)) - 1, int(match.group(2)) - 1
        grid[(row, col)] = Image.open(path).convert("RGBA")
        rows, cols = max(rows, row + 1), max(cols, col + 1)
    return grid, rows, cols


def load_even_grid(path: Path, cols: int, rows: int):
    sheet = Image.open(path).convert("RGBA")
    grid: dict[tuple[int, int], Image.Image] = {}
    for row in range(rows):
        y0 = round(row * sheet.height / rows)
        y1 = round((row + 1) * sheet.height / rows)
        for col in range(cols):
            x0 = round(col * sheet.width / cols)
            x1 = round((col + 1) * sheet.width / cols)
            grid[(row, col)] = sheet.crop((x0, y0, x1, y1))
    return grid, rows, cols


def load_custom_x_even_grid(path: Path, cols: int, rows: int, x_boundaries):
    """Use reviewed per-column bounds while keeping the source's fixed row cadence."""
    sheet = Image.open(path).convert("RGBA")
    grid: dict[tuple[int, int], Image.Image] = {}
    for row in range(rows):
        y0 = round(row * sheet.height / rows)
        y1 = round((row + 1) * sheet.height / rows)
        for col in range(cols):
            grid[(row, col)] = sheet.crop((x_boundaries[col], y0, x_boundaries[col + 1], y1))
    return grid, rows, cols


def load_segmented_grid(path: Path, cols: int, rows: int, x_boundaries=None):
    """Split each column independently at its lowest-alpha inter-row valleys."""
    sheet = Image.open(path).convert("RGBA")
    alpha = sheet.getchannel("A")
    grid: dict[tuple[int, int], Image.Image] = {}
    for col in range(cols):
        if x_boundaries is None:
            x0 = round(col * sheet.width / cols)
            x1 = round((col + 1) * sheet.width / cols)
        else:
            x0, x1 = x_boundaries[col], x_boundaries[col + 1]
        projection = [sum(1 for x in range(x0, x1) if alpha.getpixel((x, y)) >= 12) for y in range(sheet.height)]
        boundaries = [0]
        expected_height = sheet.height / rows
        for boundary in range(1, rows):
            expected = boundary * expected_height
            radius = max(3, round(expected_height * 0.28))
            lo = max(boundaries[-1] + 1, round(expected) - radius)
            hi = min(sheet.height - 1, round(expected) + radius)
            best = min(range(lo, hi + 1), key=lambda y: (projection[y], abs(y - expected)))
            boundaries.append(best)
        boundaries.append(sheet.height)
        for row in range(rows):
            y0, y1 = boundaries[row], boundaries[row + 1]
            grid[(row, col)] = sheet.crop((x0, y0, x1, y1))
    return grid, rows, cols


def load_partitioned_grid(path: Path, cols: int, rows: int, x_boundaries=None):
    """Separate touching legacy poses with a seeded foreground watershed.

    Some historical sheets place a tall pose across the nominal row boundary,
    so even the best rectangular cut necessarily includes a neighbour's hair
    or shoes. Each expected row receives a foreground seed; a multi-source
    flood partitions connected pixels at the narrow contact between poses.
    Detached props are assigned by their vertical centre to the nearest row.
    """
    sheet = Image.open(path).convert("RGBA")
    grid: dict[tuple[int, int], Image.Image] = {}
    for col in range(cols):
        if x_boundaries is None:
            x0 = round(col * sheet.width / cols)
            x1 = round((col + 1) * sheet.width / cols)
        else:
            x0, x1 = x_boundaries[col], x_boundaries[col + 1]
        region = sheet.crop((x0, 0, x1, sheet.height))
        alpha = region.getchannel("A")
        width, height = region.size
        foreground = bytearray(width * height)
        for y in range(height):
            for x in range(width):
                if alpha.getpixel((x, y)) >= 12:
                    foreground[y * width + x] = 1

        labels = [-1] * (width * height)
        distance = [-1] * (width * height)
        queue = deque()
        center_x = width / 2
        for row in range(rows):
            expected_y = (row + 0.5) * height / rows
            candidates = (
                index for index, opaque in enumerate(foreground)
                if opaque and labels[index] < 0
            )
            seed = min(
                candidates,
                key=lambda index: (
                    ((index % width) - center_x) ** 2
                    + ((index // width) - expected_y) ** 2,
                    abs((index // width) - expected_y),
                ),
            )
            if labels[seed] < 0:
                labels[seed] = row
                distance[seed] = 0
                queue.append(seed)

        while queue:
            index = queue.popleft()
            x, y = index % width, index // width
            next_distance = distance[index] + 1
            for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                if not (0 <= nx < width and 0 <= ny < height):
                    continue
                neighbour = ny * width + nx
                if not foreground[neighbour] or distance[neighbour] >= 0:
                    continue
                labels[neighbour] = labels[index]
                distance[neighbour] = next_distance
                queue.append(neighbour)

        # A speech bubble, utensil or other detached island has no path to a
        # body seed. Assign the whole island to the vertically nearest pose.
        visited = bytearray(width * height)
        for start, opaque in enumerate(foreground):
            if not opaque or labels[start] >= 0 or visited[start]:
                continue
            component = [start]
            visited[start] = 1
            for index in component:
                x, y = index % width, index // width
                for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                    if not (0 <= nx < width and 0 <= ny < height):
                        continue
                    neighbour = ny * width + nx
                    if foreground[neighbour] and labels[neighbour] < 0 and not visited[neighbour]:
                        visited[neighbour] = 1
                        component.append(neighbour)
            centre_y = sum(index // width for index in component) / len(component)
            owner = min(range(rows), key=lambda row: abs(centre_y - (row + 0.5) * height / rows))
            for index in component:
                labels[index] = owner

        source_pixels = region.load()
        for row in range(rows):
            isolated = Image.new("RGBA", region.size, (0, 0, 0, 0))
            output_pixels = isolated.load()
            for index, owner in enumerate(labels):
                if owner == row:
                    output_pixels[index % width, index // width] = source_pixels[index % width, index // width]
            grid[(row, col)] = isolated
    return grid, rows, cols


def row_frames(grid, row: int, cols: int, start: int = 0, count: int = 4):
    return [grid.get((row, col)) for col in range(start, min(start + count, cols))]


def four(frames):
    values = [frame for frame in frames if not is_empty(frame)]
    if not values:
        return [None] * 4
    if len(values) == 1:
        return [values[0].copy() for _ in range(4)]
    return [values[round(index * (len(values) - 1) / 3)].copy() for index in range(4)]


def set_state(states, row: int, frames):
    states[row] = four(frames)


def set_split_eight_column_locomotion(states, grid, cols: int):
    """Map the compact 8-column family whose directions share source rows."""
    set_state(states, 0, row_frames(grid, 3, cols, 0, 4))
    set_state(states, 1, row_frames(grid, 2, cols, 0, 4))
    set_state(states, 2, row_frames(grid, 0, cols, 0, 4))
    set_state(states, 3, row_frames(grid, 0, cols, 4, 4))
    left = row_frames(grid, 1, cols, 0, 4)
    right = row_frames(grid, 1, cols, 4, 4)
    set_state(states, 4, left[:1])
    set_state(states, 5, left)
    set_state(states, 6, right[:1])
    set_state(states, 7, right)


def canonicalize(grid, rows: int, cols: int, character_id: str, outfit: str):
    states: list[list[Image.Image | None]] = [[None] * 4 for _ in range(ROWS)]
    notes: list[str] = []

    if character_id == "amaro" and outfit in {"rnchef", "rbchef"} and cols == 8:
        set_split_eight_column_locomotion(states, grid, cols)
        set_state(states, 8, row_frames(grid, 6, cols, 0, 4))
        set_state(states, 9, row_frames(grid, 5, cols, 0, 4))
        set_state(states, 10, row_frames(grid, 5, cols, 4, 4))
        states[11] = [mirror(frame) for frame in reversed(states[10])]
        set_state(states, 12, row_frames(grid, 8, cols, 0, 4))
        set_state(states, 13, row_frames(grid, 8, cols, 4, 4))
        carry_row = 11 if rows >= 12 else 9
        celebrate_row = 11 if rows >= 12 else 9
        set_state(states, 14, row_frames(grid, carry_row, cols, 0, 4))
        celebration = row_frames(grid, celebrate_row, cols, 4, 4)
        if rows == 11:
            celebration = four(celebration[:2])
        set_state(states, 15, celebration)
        notes.append("layout_amaro_8col_semantic_review")
    elif character_id == "benja_bacaba" and outfit in {"rnchef", "rbchef"} and cols == 8:
        set_split_eight_column_locomotion(states, grid, cols)
        set_state(states, 8, row_frames(grid, 7, cols, 0, 4))
        states[9] = [frame.copy() if frame is not None else None for frame in states[2]]
        carry_row = 11 if rows >= 12 else 9
        set_state(states, 10, row_frames(grid, carry_row, cols, 0, 4))
        states[11] = [mirror(frame) for frame in reversed(states[10])]
        set_state(states, 12, row_frames(grid, 8, cols, 0, 4))
        pickup_row = 9 if rows >= 12 else 8
        set_state(states, 13, row_frames(grid, pickup_row, cols, 4, 4))
        set_state(states, 14, row_frames(grid, carry_row, cols, 0, 4))
        celebrate_row = 11 if rows >= 12 else 10
        set_state(states, 15, row_frames(grid, celebrate_row, cols, 4, 4))
        notes.append("layout_benja_8col_semantic_review")
    elif character_id == "carlos" and outfit == "rnormal" and cols == 4 and rows == 15:
        for row in range(8):
            set_state(states, row, row_frames(grid, row, cols))
        set_state(states, 8, row_frames(grid, 8, cols))
        set_state(states, 9, row_frames(grid, 9, cols))
        set_state(states, 10, row_frames(grid, 10, cols))
        states[11] = [mirror(frame) for frame in reversed(states[10])]
        set_state(states, 12, row_frames(grid, 12, cols))
        set_state(states, 13, row_frames(grid, 11, cols))
        set_state(states, 14, row_frames(grid, 13, cols))
        set_state(states, 15, row_frames(grid, 14, cols))
        notes.append("layout_carlos_rnormal_4x15_semantic_review")
    elif character_id == "tori" and outfit == "rnormal" and cols == 4 and rows == 15:
        for row in range(8):
            set_state(states, row, row_frames(grid, row, cols))
        set_state(states, 8, row_frames(grid, 8, cols))
        set_state(states, 9, row_frames(grid, 9, cols))
        set_state(states, 10, row_frames(grid, 10, cols))
        states[11] = [mirror(frame) for frame in reversed(states[10])]
        set_state(states, 12, row_frames(grid, 11, cols))
        set_state(states, 13, row_frames(grid, 12, cols))
        set_state(states, 14, row_frames(grid, 13, cols))
        set_state(states, 15, row_frames(grid, 14, cols))
        notes.append("layout_tori_rnormal_4x15_semantic_review")
    elif character_id == "duvan" and outfit == "rbchef" and cols == 4 and rows == 15:
        for row in range(6):
            set_state(states, row, row_frames(grid, row, cols))
        set_state(states, 6, row_frames(grid, 4, cols)[:1])
        set_state(states, 7, row_frames(grid, 6, cols))
        for source_row, target in zip(range(7, 15), range(8, 16)):
            set_state(states, target, row_frames(grid, source_row, cols))
        notes.append("layout_duvan_rbchef_4x15_semantic_review")
    elif character_id == "nico" and outfit == "rnormal" and cols == 4 and rows in {15, 16}:
        for row in range(11):
            set_state(states, row, row_frames(grid, row, cols))
        states[11] = [mirror(frame) for frame in reversed(states[10])]
        set_state(states, 12, row_frames(grid, 11, cols))
        set_state(states, 13, row_frames(grid, 12, cols))
        set_state(states, 14, row_frames(grid, 13, cols))
        set_state(states, 15, row_frames(grid, 14, cols))
        notes.append("layout_nico_rnormal_semantic_review")
    elif character_id == "carlos" and outfit == "rnchef" and cols == 4 and rows == 14:
        set_state(states, 0, row_frames(grid, 0, cols))
        set_state(states, 1, row_frames(grid, 1, cols))
        set_state(states, 2, row_frames(grid, 2, cols))
        set_state(states, 3, row_frames(grid, 3, cols))
        set_state(states, 4, row_frames(grid, 4, cols)[:1])
        set_state(states, 5, row_frames(grid, 4, cols))
        set_state(states, 6, row_frames(grid, 5, cols)[:1])
        set_state(states, 7, row_frames(grid, 6, cols))
        set_state(states, 8, row_frames(grid, 7, cols))
        set_state(states, 9, row_frames(grid, 8, cols))
        set_state(states, 10, row_frames(grid, 9, cols, 0, 2))
        states[11] = [mirror(frame) for frame in reversed(states[10])]
        set_state(states, 12, row_frames(grid, 10, cols))
        set_state(states, 13, row_frames(grid, 11, cols))
        set_state(states, 14, row_frames(grid, 12, cols))
        set_state(states, 15, row_frames(grid, 13, cols))
        notes.append("layout_carlos_rnchef_4x14_semantic_review")
    elif character_id == "carlos" and outfit == "rbchef" and cols == 4 and rows == 12:
        for row in range(6):
            set_state(states, row, row_frames(grid, row, cols))
        set_state(states, 6, row_frames(grid, 4, cols)[:1])
        set_state(states, 7, row_frames(grid, 5, cols))
        set_state(states, 8, row_frames(grid, 6, cols))
        set_state(states, 9, row_frames(grid, 7, cols))
        set_state(states, 10, row_frames(grid, 9, cols))
        states[11] = [mirror(frame) for frame in reversed(states[10])]
        set_state(states, 12, row_frames(grid, 8, cols, 0, 1))
        set_state(states, 13, row_frames(grid, 8, cols, 1, 3))
        set_state(states, 14, row_frames(grid, 9, cols))
        set_state(states, 15, row_frames(grid, 11, cols))
        notes.append("layout_carlos_rbchef_4x12_semantic_review")
    elif outfit == "rnormal" and character_id == "andres_arica" and cols == 4 and rows == 10:
        # Reviewed Andrés sheet: four directional locomotion rows, two kitchen
        # rows, then Think/Pickup/Carry/Celebrate.
        for direction in range(4):
            movement = row_frames(grid, direction, cols)
            set_state(states, direction * 2, movement[:1])
            set_state(states, direction * 2 + 1, movement)
        set_state(states, 8, row_frames(grid, 4, cols))
        set_state(states, 9, row_frames(grid, 5, cols))
        states[10] = [mirror(frame) for frame in states[8]]
        states[11] = [mirror(frame) for frame in states[8]]
        for source_row, target in zip(range(6, 10), (12, 13, 14, 15)):
            set_state(states, target, row_frames(grid, source_row, cols))
        notes.append("layout_andres_rnormal_4x10_reviewed")
    elif character_id == "alex" and outfit == "rbchef" and cols == 8 and rows == 12:
        # This one Alex export uses paired idle/walk rows instead of the shared
        # eight-direction mold used by his other two outfits.
        direction_rows = {
            0: (0, 7),  # front
            1: (3, 4),  # back
            2: (1, 5),  # left
            3: (2, 6),  # right
        }
        for direction, (idle_row, walk_row) in direction_rows.items():
            set_state(states, direction * 2, row_frames(grid, idle_row, cols, 0, 4))
            set_state(states, direction * 2 + 1, row_frames(grid, walk_row, cols, 4, 4))
        set_state(states, 8, row_frames(grid, 8, cols, 0, 4))
        set_state(states, 9, row_frames(grid, 8, cols, 4, 4))
        set_state(states, 11, row_frames(grid, 9, cols, 0, 4))
        states[10] = [mirror(frame) for frame in reversed(states[11])]
        set_state(states, 12, row_frames(grid, 10, cols, 0, 4))
        set_state(states, 13, row_frames(grid, 10, cols, 4, 4))
        set_state(states, 14, row_frames(grid, 11, cols, 0, 4))
        set_state(states, 15, row_frames(grid, 11, cols, 4, 4))
        notes.append("layout_alex_rbchef_paired_direction_rows")
    elif character_id == "zack" and cols == 8 and rows == 9:
        direction_rows = {0: 3, 1: 0, 2: 4, 3: 2}
        for direction, source_row in direction_rows.items():
            set_state(states, direction * 2, row_frames(grid, source_row, cols, 0, 4))
            set_state(states, direction * 2 + 1, row_frames(grid, source_row, cols, 4, 4))
        set_state(states, 8, row_frames(grid, 8, cols, 0, 4))
        set_state(states, 9, row_frames(grid, 8, cols, 4, 4))
        states[10] = [mirror(frame) for frame in reversed(states[8])]
        states[11] = [mirror(frame) for frame in states[10]]
        states[12] = [frame.copy() if frame is not None else None for frame in states[0]]
        states[13] = [
            states[0][0].copy(),
            states[8][0].copy(),
            states[8][1].copy(),
            states[0][0].copy(),
        ]
        states[14] = [frame.copy() if frame is not None else None for frame in states[8]]
        states[15] = [frame.copy() if frame is not None else None for frame in states[0]]
        notes.append("layout_zack_8x9_same_identity_action_recovery")
    elif cols >= 8:
        # Reviewed 8x12 mold: S, SE, E, NE, N, NW, W, SW.  Each
        # locomotion row has four rests followed by four steps.
        # The production exports use row 1 as the back view and row 5 as the
        # front view (the legacy LEEME labels these two in reverse).
        direction_rows = {0: 4, 1: 0, 2: 6, 3: 2}  # down, up, left, right
        for direction, source_row in direction_rows.items():
            set_state(states, direction * 2, row_frames(grid, source_row, cols, 0, 4))
            set_state(states, direction * 2 + 1, row_frames(grid, source_row, cols, 4, 4))

        set_state(states, 8, row_frames(grid, 8, cols, 0, 4))
        set_state(states, 9, row_frames(grid, 8, cols, 4, 4))
        set_state(states, 11, row_frames(grid, 9, cols, 0, 4))
        set_state(states, 10, row_frames(grid, 9, cols, 4, 4))
        set_state(states, 12, row_frames(grid, 10, cols, 0, 4))
        set_state(states, 13, row_frames(grid, 10, cols, 4, 4))
        set_state(states, 14, row_frames(grid, 11, cols, 0, 4))
        set_state(states, 15, row_frames(grid, 11, cols, 4, 4))
        notes.append("layout_8x12_reviewed")
    elif character_id == "dafne" and outfit == "rnchef" and cols == 4 and rows == 16:
        for row in range(12):
            set_state(states, row, row_frames(grid, row, cols))
        # Row 12 interleaves Think and Pickup. Split it by semantics instead of
        # treating the following carry row as pickup.
        set_state(states, 12, [grid.get((12, 0)), grid.get((12, 2))])
        set_state(states, 13, [grid.get((12, 1)), grid.get((12, 3))])
        set_state(states, 14, row_frames(grid, 13, cols))
        set_state(states, 15, row_frames(grid, 15, cols))
        notes.append("layout_dafne_rnchef_split_think_pickup")
    elif character_id == "juan" and outfit == "rnchef" and cols == 4 and rows == 16:
        for row in range(13):
            set_state(states, row, row_frames(grid, row, cols))
        # Row 13 is the intact food-carry cycle. Row 14 is a duplicate thinking
        # gesture in this historical export; pickup is supplied from the same
        # identity's complete white-chef atlas after normalization.
        set_state(states, 13, row_frames(grid, 14, cols))
        set_state(states, 14, row_frames(grid, 13, cols))
        set_state(states, 15, row_frames(grid, 15, cols))
        notes.append("layout_juan_rnchef_pickup_gap_reviewed")
    elif rows >= 15:
        # Full 4-column sheets already follow the game's canonical row order.
        for row in range(min(rows, ROWS)):
            set_state(states, row, row_frames(grid, row, cols))
        if (character_id, outfit) == ("mauricio", "rnchef"):
            # The historical right-walk row was vertically overlapped by the
            # preceding export row.  Rebuild it from the intact opposite walk
            # rather than retaining half bodies.
            states[7] = [mirror(frame) for frame in reversed(states[5])]
            # The same overlap damaged the first right-cook frame.  The intact
            # left-cook cycle supplies the anatomically equivalent mirror.
            states[11] = [mirror(frame) for frame in reversed(states[10])]
            # The last back-cook export has an inconsistent zoom despite being
            # the same pose; retain timing with the nearest intact drawing.
            states[9][3] = states[9][2].copy()
            notes.append("walk_and_cook_right_rebuilt_from_intact_left")
            notes.append("cook_up_zoom_outlier_replaced")
        notes.append("layout_4x16_canonical")
    elif rows <= 8:
        # Short sheets in this family are locomotion-only.  Do not reinterpret
        # their last rows as object actions.
        for row in range(min(rows, 8)):
            set_state(states, row, row_frames(grid, row, cols))
        notes.append(f"layout_4x{rows}_locomotion_only")
    else:
        # Compact reviewed sheets: six locomotion rows, two-to-four kitchen
        # rows, then Think/Pickup/Carry/Celebrate.  Only one lateral side is
        # normally supplied, so the opposite side is derived by mirroring.
        set_state(states, 0, row_frames(grid, 0, cols))
        set_state(states, 1, row_frames(grid, 1, cols))
        set_state(states, 2, row_frames(grid, 2, cols))
        set_state(states, 3, row_frames(grid, 3, cols))
        locomotion_rows = COMPACT_LOCOMOTION_ROWS.get((character_id, outfit), 6)
        set_state(states, 6, row_frames(grid, 4, cols))
        set_state(states, 7, row_frames(grid, min(5, locomotion_rows - 1), cols))
        states[4] = [mirror(frame) for frame in states[6]]
        states[5] = [mirror(frame) for frame in states[7]]

        action_rows = ACTION_ROW_OVERRIDES.get((character_id, outfit), tuple(range(rows - 4, rows)))
        action_start = min(action_rows)
        cook_rows = list(range(locomotion_rows, action_start))
        if cook_rows:
            set_state(states, 8, row_frames(grid, cook_rows[0], cols))
        if len(cook_rows) >= 2:
            if len(cook_rows) == 2:
                set_state(states, 11, row_frames(grid, cook_rows[1], cols))
                states[10] = [mirror(frame) for frame in states[11]]
            else:
                set_state(states, 9, row_frames(grid, cook_rows[1], cols))
                set_state(states, 11, row_frames(grid, cook_rows[2], cols))
                states[10] = [mirror(frame) for frame in states[11]]
        if len(cook_rows) >= 4:
            set_state(states, 10, row_frames(grid, cook_rows[2], cols))
            set_state(states, 11, row_frames(grid, cook_rows[3], cols))

        for source_row, target in zip(action_rows, (12, 13, 14, 15)):
            set_state(states, target, row_frames(grid, source_row, cols))
        notes.append(f"layout_4x{rows}_compact_reviewed")

    fallback_states: list[int] = []
    # Empty canonical right-idle rows are common in the legacy exports.
    if all(is_empty(frame) for frame in states[6]) and any(not is_empty(frame) for frame in states[4]):
        states[6] = [mirror(frame) for frame in states[4]]
        notes.append("idle_right_mirrored")
    if all(is_empty(frame) for frame in states[4]) and any(not is_empty(frame) for frame in states[6]):
        states[4] = [mirror(frame) for frame in states[6]]
        notes.append("idle_left_mirrored")

    for state in range(ROWS):
        if not all(is_empty(frame) for frame in states[state]):
            continue
        if state < 8:
            replacement = states[(state // 2) * 2]
            if state % 2 == 0 or all(is_empty(frame) for frame in replacement):
                replacement = states[0]
        elif state < 12:
            # Preserve the station interaction when a compact source omits a
            # direction.  A same-outfit cooking pose is preferable to silently
            # dropping the bowl/tool and reverting to an idle frame.
            replacement = states[8] if any(not is_empty(frame) for frame in states[8]) else states[(state - 8) * 2]
            if state in {10, 11}:
                replacement = [mirror(frame) for frame in replacement]
        else:
            replacement = states[0]
        states[state] = [frame.copy() if frame is not None else None for frame in four(replacement)]
        fallback_states.append(state)

    # Fill isolated holes only from the same state/outfit/identity.
    for state in range(ROWS):
        available = [frame for frame in states[state] if not is_empty(frame)]
        if not available:
            available = [frame for frame in states[0] if not is_empty(frame)]
        for index in range(4):
            if is_empty(states[state][index]):
                states[state][index] = available[index % len(available)].copy() if available else empty_frame()

    return [frame for state in states for frame in state], notes, fallback_states


def has_flat_cut(image: Image.Image) -> bool:
    bbox = alpha_bbox(image)
    if bbox is None:
        return False
    crop = image.crop(bbox)
    alpha = crop.getchannel("A")
    if crop.width < 8 or crop.height < 8:
        return False
    rows = range(max(0, crop.height - 3), crop.height)
    opaque = sum(1 for y in rows for x in range(crop.width) if alpha.getpixel((x, y)) >= 24)
    return opaque / (crop.width * max(1, len(list(rows)))) > 0.50


def resize_trimmed(image: Image.Image, max_height: int, max_width: int):
    bbox = alpha_bbox(image)
    if bbox is None:
        return empty_frame()
    crop = image.crop(bbox)
    scale = min(max_height / crop.height, max_width / crop.width)
    size = (max(1, round(crop.width * scale)), max(1, round(crop.height * scale)))
    method = Image.Resampling.LANCZOS if scale < 1 else Image.Resampling.NEAREST
    return crop.resize(size, method)


def retain_primary_band(image: Image.Image) -> Image.Image:
    """Drop disconnected spill from the preceding/following packed row."""
    image = image.copy()
    alpha = image.getchannel("A")
    counts = [sum(1 for x in range(image.width) if alpha.getpixel((x, y)) >= 12) for y in range(image.height)]
    runs = []
    start = None
    last_opaque = None
    for y, count in enumerate(counts + [0, 0, 0, 0]):
        if count > 0:
            if start is None:
                start = y
            last_opaque = y
        elif start is not None and last_opaque is not None and y - last_opaque > 3:
            end = last_opaque + 1
            area = sum(counts[start:end])
            runs.append((start, end, area))
            start = last_opaque = None
    if len(runs) <= 1:
        return image
    center = image.height / 2
    best = max(runs, key=lambda run: (run[2], -abs((run[0] + run[1]) / 2 - center)))
    result = empty_frame().resize(image.size)
    result.alpha_composite(image.crop((0, best[0], image.width, best[1])), (0, best[0]))
    return result


def normalize_full(image: Image.Image, target_height: int = 102):
    body = resize_trimmed(image, target_height, CELL - 12)
    canvas = empty_frame()
    x = (CELL - body.width) // 2
    x = max(SAFE_MARGIN, min(CELL - SAFE_MARGIN - body.width, x))
    y = FLOOR_EXCLUSIVE - body.height
    canvas.alpha_composite(body, (x, y))
    return canvas


def recompose_partial(image: Image.Image, idle: Image.Image, target_height: int = 106):
    # Keep only the source character's lower anatomy, then place the active
    # upper-body pose at the original upright head height.
    canvas = empty_frame()
    idle_norm = normalize_full(idle, target_height=102)
    top = FLOOR_EXCLUSIVE - target_height
    hip_y = top + round(target_height * 0.58)
    lower = idle_norm.crop((0, hip_y, CELL, CELL))
    canvas.alpha_composite(lower, (0, hip_y))
    upper_max_height = max(10, round(target_height * 0.70))
    upper = resize_trimmed(image, upper_max_height, CELL - 12)
    x = (CELL - upper.width) // 2
    x = max(SAFE_MARGIN, min(CELL - SAFE_MARGIN - upper.width, x))
    canvas.alpha_composite(upper, (x, top))
    return canvas


def recompose_legacy_outfit(frames, lower_frames):
    """Keep a legacy atlas' real upper art and restore only same-pose legs."""
    result = []
    for index, (source, lower) in enumerate(zip(frames, lower_frames)):
        state = index // 4
        offset = index % 4
        target_height = CANONICAL_HEIGHTS[state][offset]
        clean_upper = retain_primary_band(remove_edge_background(source))
        result.append(recompose_partial(clean_upper, lower, target_height))
    return result


def normalize_frames(frames, character_id: str, outfit: str, allow_recompose: bool):
    frames = [remove_edge_background(frame) for frame in frames]
    if (character_id, outfit) in LEGACY_BAND_CLEANUP:
        frames = [retain_primary_band(frame) for frame in frames]
        # These legacy sheets already contain complete bodies. Recomposition
        # would magnify harmless flat shoe/apron edges into false extra limbs.
        allow_recompose = False
    if (character_id, outfit) == ("mauricio", "rnormal"):
        # This full-body 4x16 export has dense shoes/shadows that resemble a
        # flat waist cut to the heuristic.  Its anatomy is already complete.
        allow_recompose = False
    normalized: list[Image.Image] = []
    partial_indices: list[int] = []
    idle_by_direction = [frames[0], frames[8], frames[16], frames[24]]
    for index, frame in enumerate(frames):
        state = index // 4
        offset = index % 4
        target_height = CANONICAL_HEIGHTS[state][offset]
        forced = state in FORCE_RECOMPOSE_STATES.get((character_id, outfit), set())
        if allow_recompose and state >= 8 and (forced or has_flat_cut(frame)):
            direction = state - 8 if state < 12 else 0
            normalized.append(recompose_partial(frame, idle_by_direction[min(direction, 3)], target_height))
            partial_indices.append(index)
        else:
            normalized.append(normalize_full(frame, target_height))

    if (character_id, outfit) == ("mauricio", "rnchef"):
        # Mirror only the already-clean normalized cycles.  Mirroring the raw
        # packed cells can carry invisible fragments from the next row into
        # the new pose (seen as detached heads below the floor line).
        normalized[7 * 4:8 * 4] = [mirror(frame) for frame in reversed(normalized[5 * 4:6 * 4])]
        normalized[11 * 4:12 * 4] = [mirror(frame) for frame in reversed(normalized[10 * 4:11 * 4])]
        normalized[6 * 4:7 * 4] = [mirror(frame) for frame in normalized[4 * 4:5 * 4]]
        normalized[9 * 4 + 3] = normalized[9 * 4 + 2].copy()
    if (character_id, outfit) == ("mauricio", "rnormal"):
        # The source's previous-row shoes are painted over the crown in all
        # four WalkDown cells. Replace only that contaminated head window with
        # Mauricio's matching clean idle head; the walking body remains intact.
        normalized[1 * 4:2 * 4] = [
            replace_identity_head(normalized[1 * 4 + offset], normalized[offset])
            for offset in range(4)
        ]
        # The last two carry/celebrate cells contain fragments from the next
        # packed row.  Preserve motion using the two intact drawings.
        normalized[14 * 4 + 2] = normalized[14 * 4].copy()
        normalized[14 * 4 + 3] = normalized[14 * 4 + 1].copy()
        normalized[15 * 4 + 2] = normalized[15 * 4].copy()
        normalized[15 * 4 + 3] = normalized[15 * 4 + 1].copy()
    if (character_id, outfit) == ("diego_vallenar", "rnchef"):
        # The second pickup source frame contains two detached shoe pixels from
        # its neighbour.  Reuse the next intact crouch frame in the same cycle.
        normalized[13 * 4 + 1] = normalized[13 * 4 + 2].copy()
    if (character_id, outfit) == ("amaro", "rnchef"):
        # One legacy side-cook pose carries a stray walking shoe from the
        # packed neighbour.  Keep the four-frame cadence with the nearest
        # intact same-action drawing, then derive the opposite side cleanly.
        normalized[10 * 4 + 1] = normalized[10 * 4 + 2].copy()
        normalized[11 * 4:12 * 4] = [mirror(frame) for frame in reversed(normalized[10 * 4:11 * 4])]
    if character_id == "alex":
        # The source's opposite lateral block mixes pickup boxes into cooking.
        # Derive west from the intact east cooking cycle instead, normalized to expected Cook Left height.
        mirrored = [mirror(frame) for frame in reversed(normalized[11 * 4:12 * 4])]
        normalized[10 * 4:11 * 4] = [
            normalize_full(frame, target_height=CANONICAL_HEIGHTS[10][offset])
            for offset, frame in enumerate(mirrored)
        ]
    if (character_id, outfit) == ("duvan", "rnchef"):
        normalized[14 * 4 + 2] = normalized[14 * 4 + 1].copy()
    if (character_id, outfit) == ("duvan", "rbchef"):
        normalized[14 * 4 + 3] = normalized[14 * 4 + 1].copy()
        normalized[14 * 4 + 2] = normalize_full(
            normalized[14 * 4 + 2], target_height=CANONICAL_HEIGHTS[14][2]
        )
    if (character_id, outfit) == ("nico", "rnormal"):
        # The fourth Think cell is a mislabeled serving pose in the source.
        # A 0-1-2-1 cadence keeps the intended contemplative loop intact.
        normalized[12 * 4 + 3] = normalized[12 * 4 + 1].copy()
        normalized[14 * 4 + 2] = normalized[14 * 4 + 1].copy()
    if (character_id, outfit) == ("benja_bacaba", "rnormal"):
        # The fourth carry source cell is actually a cheer pose and drops the
        # plate. Preserve a four-frame food-carry cycle with the adjacent pose.
        normalized[14 * 4 + 3] = normalized[14 * 4 + 2].copy()
    return normalized, partial_indices


def find_casefold_dir(root: Path, wanted: str):
    wanted_slug = slug(wanted)
    for path in root.iterdir():
        if path.is_dir() and slug(path.name) == wanted_slug:
            return path
    return None


def dataset_variant(character_dir: Path, variant: str):
    character = find_casefold_dir(DATASET, character_dir.name)
    if character is None:
        return None
    expected = slug(character_dir.name) + "_" + variant
    return find_casefold_dir(character, expected)


def existing_normal(character_id: str):
    path = GENERATED / character_id / "movimientos_rnormal_normalized.png"
    if not path.exists():
        return None
    return load_even_grid(path, 4, 16)


def find_source(character_dir: Path, character_id: str, outfit: str):
    if outfit == "rnormal" and character_id not in NORMAL_DATASET_PREFERRED and (character_id, outfit) not in RAW_LAYOUTS:
        normal = existing_normal(character_id)
        if normal is not None:
            return normal, "generated_normalized_reviewed"

    variant = dataset_variant(character_dir, OUTFITS[outfit])
    if variant is not None:
        return load_dataset_grid(variant), variant.relative_to(PROJECT).as_posix()

    raw = character_dir / f"movimientos_{outfit}.png"
    layout = RAW_LAYOUTS.get((character_id, outfit))
    if raw.exists() and layout is not None:
        if (character_id, outfit) in OVERLAPPING_LAYOUTS:
            bounds = CUSTOM_X_BOUNDARIES.get((character_id, outfit))
            return load_partitioned_grid(raw, *layout, bounds), raw.relative_to(PROJECT).as_posix()
        if (character_id, outfit) in SEGMENTED_LAYOUTS:
            bounds = CUSTOM_X_BOUNDARIES.get((character_id, outfit))
            return load_segmented_grid(raw, *layout, bounds), raw.relative_to(PROJECT).as_posix()
        bounds = CUSTOM_X_BOUNDARIES.get((character_id, outfit))
        if bounds is not None:
            return load_custom_x_even_grid(raw, *layout, bounds), raw.relative_to(PROJECT).as_posix()
        return load_even_grid(raw, *layout), raw.relative_to(PROJECT).as_posix()
    derived = DERIVED_CHEF_OUTFITS.get((character_id, outfit))
    if derived is not None:
        source_outfit, _ = derived
        canonical_path = GENERATED / character_id / f"movimientos_{source_outfit}_reconstructed.png"
        if canonical_path.exists():
            return load_even_grid(canonical_path, COLS, ROWS), f"derived_same_identity:{source_outfit}"
    if outfit == "rnormal":
        normal = existing_normal(character_id)
        if normal is not None:
            return normal, "generated_normalized_reviewed"
    return None, None


def write_sheet(frames, path: Path):
    sheet = Image.new("RGBA", (COLS * CELL, ROWS * CELL), (0, 0, 0, 0))
    for index, frame in enumerate(frames):
        x = (index % COLS) * CELL
        y = (index // COLS) * CELL
        sheet.alpha_composite(frame, (x, y))
    path.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(path, optimize=True)


def load_canonical_sheet(path: Path):
    grid, _, _ = load_even_grid(path, COLS, ROWS)
    return [grid[(row, col)] for row in range(ROWS) for col in range(COLS)]


def is_skin(rgb):
    red, green, blue = rgb
    return (
        red > 90
        and green > 45
        and blue > 20
        and red > green * 1.10
        and green > blue * 1.05
    )


def derive_uniform(frames, style: str, character_id: str | None = None):
    """Transfer a chef palette onto a clean same-identity canonical sheet."""
    idle = frames[0]
    bbox = alpha_bbox(idle)
    if bbox is None:
        return [frame.copy() for frame in frames]
    x0, y0, x1, y1 = bbox
    width, height = x1 - x0, y1 - y0
    samples = []
    idle_pixels = idle.load()
    for y in range(y0 + round(height * 0.42), y0 + round(height * 0.72)):
        for x in range(x0 + round(width * 0.30), x0 + round(width * 0.70)):
            red, green, blue, alpha = idle_pixels[x, y]
            if alpha < 32 or is_skin((red, green, blue)):
                continue
            samples.append((red, green, blue))

    # Stable quantized palette from the character's own torso, excluding rare
    # accessory/highlight colors that should not be interpreted as clothing.
    counts = Counter((r // 8 * 8, g // 8 * 8, b // 8 * 8) for r, g, b in samples)
    common_floor = max(2, round(max(counts.values(), default=0) * 0.08))
    palette = [color for color, count in counts.most_common(14) if count >= common_floor]
    if not palette:
        palette = [(48, 48, 48)]

    # Long hair must remain in front of the coat. Learn its own palette from
    # the reviewed back idle, where the central mass is hair rather than face,
    # and restore those pixels after garment recolouring. This avoids the
    # white rectangular patches previously painted across Millaray/Nikol hair.
    hair_palette = []
    if character_id in LONG_HAIR_UNIFORM_PROTECTION:
        hair_source = frames[8]
        hair_bbox = alpha_bbox(hair_source)
        if hair_bbox is not None:
            hx0, hy0, hx1, hy1 = hair_bbox
            hw, hh = hx1 - hx0, hy1 - hy0
            hair_counts = Counter()
            hair_pixels = hair_source.load()
            for hy in range(hy0 + round(hh * 0.25), hy0 + round(hh * 0.72)):
                for hx in range(hx0 + round(hw * 0.18), hx0 + round(hw * 0.82)):
                    hr, hg, hb, ha = hair_pixels[hx, hy]
                    if ha < 32 or is_skin((hr, hg, hb)):
                        continue
                    # Reject blue/teal garments and Nikol's cap; retain brown,
                    # black and purple hair plus their antialiased edge tones.
                    if hr * 4 < hb * 3 or hr * 4 < hg * 3:
                        continue
                    hair_counts[(hr // 8 * 8, hg // 8 * 8, hb // 8 * 8)] += 1
            hair_palette = [color for color, count in hair_counts.most_common(64) if count >= 2]

    if hair_palette:
        # Relearn the garment from a wider torso sample after excluding the
        # hair palette. The previous top-14 sample was dominated by long hair,
        # leaving Nikol's blue/teal jacket as noisy holes in the white coat.
        garment_samples = []
        for gy in range(y0 + round(height * 0.40), y0 + round(height * 0.80)):
            for gx in range(x0 + round(width * 0.10), x0 + round(width * 0.90)):
                gr, gg, gb, ga = idle_pixels[gx, gy]
                if ga < 32 or is_skin((gr, gg, gb)):
                    continue
                quantized = (gr // 8 * 8, gg // 8 * 8, gb // 8 * 8)
                hair_distance = min(
                    (quantized[0] - hr) ** 2
                    + (quantized[1] - hg) ** 2
                    + (quantized[2] - hb) ** 2
                    for hr, hg, hb in hair_palette
                )
                if hair_distance > 12 * 12:
                    garment_samples.append((gr, gg, gb))
        garment_counts = Counter(
            (r // 8 * 8, g // 8 * 8, b // 8 * 8)
            for r, g, b in garment_samples
        )
        garment_floor = max(2, round(max(garment_counts.values(), default=0) * 0.02))
        learned_garment = [
            color for color, count in garment_counts.most_common(40)
            if count >= garment_floor
        ]
        if learned_garment:
            palette = learned_garment

    result = []
    front_states = {0, 1, 8, 12, 13, 14, 15}
    for index, source in enumerate(frames):
        target = source.copy()
        frame_bbox = alpha_bbox(source)
        if frame_bbox is None:
            result.append(target)
            continue
        fx0, fy0, fx1, fy1 = frame_bbox
        fw, fh = fx1 - fx0, fy1 - fy0
        protected_head = head_region(source)
        pixels = target.load()
        changed = bytearray(target.width * target.height)
        default_top = fy0 + round(fh * 0.34)
        head_scan_bottom = fy0 + round(fh * 0.48)
        skin_rows = []
        source_pixels = source.load()
        for scan_y in range(fy0, min(target.height, head_scan_bottom)):
            # The collar is derived from the central face/neck only. Hands at
            # the sides or over a bowl must not push the uniform down into a
            # flat horizontal band.
            for scan_x in range(
                fx0 + round(fw * 0.28),
                fx0 + round(fw * 0.72),
            ):
                sr, sg, sb, sa = source_pixels[scan_x, scan_y]
                if sa >= 32 and is_skin((sr, sg, sb)):
                    skin_rows.append(scan_y)
        top = max(default_top, (max(skin_rows) + 1) if skin_rows else default_top)
        bottom = fy0 + round(fh * 0.80)
        left = fx0 + round(fw * 0.08)
        right = fx0 + round(fw * 0.92)
        for y in range(max(0, top), min(target.height, bottom)):
            for x in range(max(0, left), min(target.width, right)):
                if (
                    protected_head is not None
                    and protected_head[0] <= x < protected_head[2]
                    and protected_head[1] <= y < protected_head[3]
                ):
                    continue
                red, green, blue, alpha = pixels[x, y]
                if alpha < 32 or is_skin((red, green, blue)):
                    continue
                quantized = (red // 8 * 8, green // 8 * 8, blue // 8 * 8)
                distance = min(
                    (quantized[0] - pr) ** 2 + (quantized[1] - pg) ** 2 + (quantized[2] - pb) ** 2
                    for pr, pg, pb in palette
                )
                if distance > 30 * 30:
                    continue
                luminance = (red * 3 + green * 6 + blue) // 10
                if luminance < 18:
                    continue
                horizontal_volume = max(
                    0,
                    12 - round(abs(x - (fx0 + fx1) / 2) / max(1, fw / 2) * 12),
                )
                vertical_light = max(0, round((bottom - y) / max(1, bottom - top) * 8))
                if style == "black":
                    shade = max(20, min(78, 16 + luminance // 3 + horizontal_volume + vertical_light))
                    pixels[x, y] = (shade, max(16, shade - 4), max(16, shade - 5), alpha)
                else:
                    shade = max(188, min(248, 184 + luminance * 3 // 5 + horizontal_volume + vertical_light))
                    pixels[x, y] = (shade, max(0, shade - 3), max(0, shade - 7), alpha)
                changed[y * target.width + x] = 1

        # Remove small holes left by logos/prints in the original casual shirt
        # without flooding into hair, hands, bowls or trays. A pixel is filled
        # only when it is enclosed by garment pixels on most sides.
        for _ in range(3):
            pending = []
            for y in range(max(1, top), min(target.height - 1, bottom)):
                for x in range(max(1, left), min(target.width - 1, right)):
                    offset = y * target.width + x
                    if changed[offset]:
                        continue
                    if (
                        protected_head is not None
                        and protected_head[0] <= x < protected_head[2]
                        and protected_head[1] <= y < protected_head[3]
                    ):
                        continue
                    red, green, blue, alpha = pixels[x, y]
                    if alpha < 32 or is_skin((red, green, blue)):
                        continue
                    neighbours = 0
                    for ny in range(y - 1, y + 2):
                        for nx in range(x - 1, x + 2):
                            if (nx != x or ny != y) and changed[ny * target.width + nx]:
                                neighbours += 1
                    if neighbours >= 4:
                        pending.append((x, y, offset, red, green, blue, alpha))
            for x, y, offset, red, green, blue, alpha in pending:
                luminance = (red * 3 + green * 6 + blue) // 10
                if style == "black":
                    shade = max(20, min(78, 16 + luminance // 3))
                    pixels[x, y] = (shade, max(16, shade - 4), max(16, shade - 5), alpha)
                else:
                    shade = max(188, min(248, 184 + luminance * 3 // 5))
                    pixels[x, y] = (shade, max(0, shade - 3), max(0, shade - 7), alpha)
                changed[offset] = 1

        # Front views receive restrained double-breasted buttons. Draw only on
        # pixels positively identified as garment, never over hands or dishes.
        state = index // 4
        if state in front_states:
            center_x = (fx0 + fx1) // 2
            trim_color = (176, 35, 28, 255) if style == "black" else (49, 48, 48, 255)
            line_top = max(top, fy0 + round(fh * 0.42))
            line_bottom = min(bottom, fy0 + round(fh * 0.69))
            for line_y in range(line_top, line_bottom):
                neighbours = range(max(0, center_x - 1), min(target.width, center_x + 2))
                if any(changed[line_y * target.width + nx] for nx in neighbours):
                    red, green, blue, alpha = pixels[center_x, line_y]
                    if alpha >= 32 and not is_skin((red, green, blue)):
                        pixels[center_x, line_y] = trim_color
            for relative_y in (0.43, 0.52, 0.61):
                button_y = fy0 + round(fh * relative_y)
                for button_x in (center_x - 3, center_x + 3):
                    if 0 <= button_x < target.width and 0 <= button_y < target.height:
                        offset = button_y * target.width + button_x
                        if changed[offset]:
                            pixels[button_x, button_y] = trim_color

        if hair_palette:
            original = source.load()
            hair_bottom = min(target.height, fy0 + round(fh * 0.82))
            for y in range(fy0, hair_bottom):
                for x in range(fx0, fx1):
                    red, green, blue, alpha = original[x, y]
                    if alpha < 32 or is_skin((red, green, blue)):
                        continue
                    quantized = (red // 8 * 8, green // 8 * 8, blue // 8 * 8)
                    if min(
                        (quantized[0] - hr) ** 2
                        + (quantized[1] - hg) ** 2
                        + (quantized[2] - hb) ** 2
                        for hr, hg, hb in hair_palette
                    ) <= 12 * 12:
                        pixels[x, y] = original[x, y]
        result.append(target)
    return result


def apply_semantic_state_repairs(character_id: str, outfit: str, frames):
    repairs = SEMANTIC_STATE_REPAIRS.get((character_id, outfit), {})
    cache = {}
    for state, (source_outfit, style) in repairs.items():
        key = (source_outfit, style)
        if key not in cache:
            source_path = GENERATED / character_id / f"movimientos_{source_outfit}_reconstructed.png"
            if not source_path.exists():
                raise FileNotFoundError(f"Semantic repair source missing: {source_path}")
            cache[key] = derive_uniform(load_canonical_sheet(source_path), style, character_id)
        frames[state * 4:(state + 1) * 4] = [frame.copy() for frame in cache[key][state * 4:(state + 1) * 4]]
    if (character_id, outfit) == ("juan", "rnchef"):
        # The first pickup key is the anticipation pose. Keep Juan's genuine
        # black-chef idle instead of importing the gray casual shirt.
        frames[13 * 4] = normalize_full(
            frames[0], target_height=CANONICAL_HEIGHTS[13][0]
        )
    return frames


def apply_compact_chef_idle_repairs(character_id: str, outfit: str, frames):
    """Build static side idles from that same chef outfit's intact walk art."""
    if (character_id, outfit) not in COMPACT_CHEF_IDLE_REPAIRS:
        return frames
    for idle_state, walk_state in ((4, 5), (6, 7)):
        # Frame zero is the least displaced drawing in these reviewed cycles.
        neutral = frames[walk_state * 4].copy()
        frames[idle_state * 4:(idle_state + 1) * 4] = [
            normalize_full(neutral, target_height=CANONICAL_HEIGHTS[idle_state][offset])
            for offset in range(4)
        ]
    return frames


def apply_chef_walk_torso_repairs(character_id: str, outfit: str, frames):
    """Join a correct walk leg cycle to the target chef outfit's own torso."""
    repairs = CHEF_WALK_TORSO_REPAIRS.get((character_id, outfit), {})
    for walk_state, idle_state in repairs.items():
        rebuilt = []
        for offset in range(4):
            target_height = CANONICAL_HEIGHTS[walk_state][offset]
            walk = normalize_full(frames[walk_state * 4 + offset], target_height)
            torso = normalize_full(frames[idle_state * 4 + offset], target_height)
            top = FLOOR_EXCLUSIVE - target_height
            # The lower 28% contains the hip/leg cadence. Everything above it
            # remains the reviewed chef torso, hair and head for this view.
            seam_y = top + round(target_height * 0.72)
            frame = empty_frame()
            frame.alpha_composite(torso.crop((0, 0, CELL, seam_y)), (0, 0))
            frame.alpha_composite(walk.crop((0, seam_y, CELL, CELL)), (0, seam_y))
            rebuilt.append(frame)
        frames[walk_state * 4:(walk_state + 1) * 4] = rebuilt
    return frames


def apply_long_hair_back_walk_repairs(character_id: str, outfit: str, frames):
    """Preserve long back hair while restoring chef clothing and moving feet."""
    repairs = LONG_HAIR_BACK_WALK_REPAIRS.get((character_id, outfit), {})
    for walk_state, (idle_state, side_walk_state) in repairs.items():
        hair_reference = frames[idle_state * 4]
        hair_bbox = alpha_bbox(hair_reference)
        if hair_bbox is None:
            continue
        hx0, hy0, hx1, hy1 = hair_bbox
        hw, hh = hx1 - hx0, hy1 - hy0
        hair_counts = Counter()
        ref_pixels = hair_reference.load()
        for y in range(hy0 + round(hh * 0.14), hy0 + round(hh * 0.72)):
            for x in range(hx0 + round(hw * 0.18), hx0 + round(hw * 0.82)):
                red, green, blue, alpha = ref_pixels[x, y]
                if alpha < 32 or is_skin((red, green, blue)):
                    continue
                # Brown hair is red-dominant; neutral black chef fabric is not.
                if red < 24 or red < green * 1.08 or red < blue * 1.12:
                    continue
                hair_counts[(red // 8 * 8, green // 8 * 8, blue // 8 * 8)] += 1
        hair_palette = [color for color, count in hair_counts.most_common(64) if count >= 2]
        if not hair_palette:
            continue

        rebuilt = []
        for offset in range(4):
            target_height = CANONICAL_HEIGHTS[walk_state][offset]
            base = normalize_full(frames[idle_state * 4 + offset], target_height)
            moving_hair = normalize_full(frames[walk_state * 4 + offset], target_height)
            moving_feet = normalize_full(frames[side_walk_state * 4 + offset], target_height)
            top = FLOOR_EXCLUSIVE - target_height
            feet_seam = top + round(target_height * 0.82)
            frame = empty_frame()
            frame.alpha_composite(base.crop((0, 0, CELL, feet_seam)), (0, 0))
            frame.alpha_composite(moving_feet.crop((0, feet_seam, CELL, CELL)), (0, feet_seam))

            source_pixels = moving_hair.load()
            target_pixels = frame.load()
            hair_bottom = min(CELL, top + round(target_height * 0.84))
            for y in range(top, hair_bottom):
                for x in range(CELL):
                    red, green, blue, alpha = source_pixels[x, y]
                    if alpha < 32 or is_skin((red, green, blue)):
                        continue
                    # Only copy confidently brown hair. Neutral dark jacket
                    # seams can share an antialias shade with the hair palette
                    # and previously produced a black/white lattice on Dana's
                    # white coat when viewed from behind.
                    if red < green * 1.30 or green < blue * 0.92:
                        continue
                    quantized = (red // 8 * 8, green // 8 * 8, blue // 8 * 8)
                    if min(
                        (quantized[0] - hr) ** 2
                        + (quantized[1] - hg) ** 2
                        + (quantized[2] - hb) ** 2
                        for hr, hg, hb in hair_palette
                    ) <= 12 * 12:
                        target_pixels[x, y] = (red, green, blue, alpha)
            rebuilt.append(frame)
        frames[walk_state * 4:(walk_state + 1) * 4] = rebuilt
    return frames


def apply_template_state_repairs(character_id: str, outfit: str, frames):
    repair = TEMPLATE_STATE_REPAIRS.get((character_id, outfit))
    if repair is None:
        return frames
    template_character, template_outfit, states = repair
    template_path = GENERATED / template_character / f"movimientos_{template_outfit}_reconstructed.png"
    if not template_path.exists():
        raise FileNotFoundError(f"Template state source missing: {template_path}")
    template = load_canonical_sheet(template_path)
    identity_frames = [frame.copy() for frame in frames]
    head_state_by_action = {
        12: (0, 0, 0, 0),
        13: (0, 0, 0, 0),
        14: (0, 4, 6, 0),
        15: (0, 0, 0, 0),
    }
    for state in states:
        repaired = []
        for offset in range(4):
            body = template[state * 4 + offset]
            head_state = head_state_by_action.get(state, (0, 0, 0, 0))[offset]
            head = identity_frames[head_state * 4 + offset]
            target_frame = transplant_identity_head(body, head)
            exp_h = CANONICAL_HEIGHTS[state][offset]
            repaired.append(normalize_full(target_frame, target_height=exp_h))
        frames[state * 4:(state + 1) * 4] = repaired
    return frames


def face_anchor(frame: Image.Image, bbox):
    """Find the head mass, excluding hands and carried props."""
    x0, y0, x1, y1 = bbox
    height = y1 - y0
    scan_bottom = min(y1, y0 + round(height * 0.48))
    alpha = frame.getchannel("A")
    upper_alpha = set()
    for y in range(y0, scan_bottom):
        for x in range(x0, x1):
            if alpha.getpixel((x, y)) >= 32:
                upper_alpha.add((x, y))

    components = []
    remaining = set(upper_alpha)
    while remaining:
        seed = remaining.pop()
        component = [seed]
        for x, y in component:
            for neighbour in (
                (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1),
                (x - 1, y - 1), (x + 1, y - 1),
                (x - 1, y + 1), (x + 1, y + 1),
            ):
                if neighbour in remaining:
                    remaining.remove(neighbour)
                    component.append(neighbour)
        if len(component) >= 3:
            components.append(component)

    if not components:
        return ((x0 + x1) / 2, y0 + height * 0.36)

    center_x = (x0 + x1) / 2
    # Hair plus face form the dominant upper component. Raised hands are
    # smaller islands, even when they sit above the hair during celebration.
    head = max(
        components,
        key=lambda component: (
            len(component),
            -abs(sum(x for x, _ in component) / len(component) - center_x),
            -sum(y for _, y in component) / len(component),
        ),
    )
    return (
        sum(x for x, _ in head) / len(head),
        sum(y for _, y in head) / len(head),
    )


def head_geometry(frame: Image.Image):
    bbox = alpha_bbox(frame)
    if bbox is None:
        return None
    x0, y0, x1, y1 = bbox
    height = y1 - y0
    face_x, face_y = face_anchor(frame, bbox)
    half_width = max(10, round(height * 0.32))
    region = (
        max(0, round(face_x - half_width)),
        y0,
        min(frame.width, round(face_x + half_width) + 1),
        min(y1, y0 + max(12, round(height * 0.52))),
    )
    return region, (face_x, face_y)


def head_region(frame: Image.Image):
    geometry = head_geometry(frame)
    return geometry[0] if geometry is not None else None


def transplant_identity_head(body: Image.Image, identity: Image.Image):
    body_geometry = head_geometry(body)
    identity_geometry = head_geometry(identity)
    if body_geometry is None or identity_geometry is None:
        return body.copy()
    body_region, body_face = body_geometry
    identity_region, identity_face = identity_geometry
    bx0, by0, bx1, by1 = body_region
    ix0, iy0, ix1, iy1 = identity_region
    source = identity.crop(identity_region)
    result = body.copy()
    # Zack's hair is larger than the donor head and fully covers it. Keeping
    # the donor pixels underneath avoids erasing raised arms that cross the
    # head window during celebration.
    paste_x = round(body_face[0] - (identity_face[0] - ix0))
    result.alpha_composite(source, (paste_x, by0))
    return result


def replace_identity_head(body: Image.Image, identity: Image.Image):
    """Replace a contaminated head while preserving the active lower body."""
    body_geometry = head_geometry(body)
    identity_geometry = head_geometry(identity)
    if body_geometry is None or identity_geometry is None:
        return body.copy()
    body_region, body_face = body_geometry
    identity_region, identity_face = identity_geometry
    bx0, by0, bx1, by1 = body_region
    ix0, iy0, ix1, iy1 = identity_region
    body_bottom = min(by1, round(body_face[1] + 18))
    identity_bottom = min(iy1, round(identity_face[1] + 18))
    result = body.copy()
    result.paste((0, 0, 0, 0), (max(0, bx0 - 3), by0, min(body.width, bx1 + 3), body_bottom))
    source = identity.crop((ix0, iy0, ix1, identity_bottom))
    paste_x = round(body_face[0] - (identity_face[0] - ix0))
    paste_y = round(body_face[1] - (identity_face[1] - iy0))
    result.alpha_composite(source, (paste_x, paste_y))
    return result


def neutral_prop_bbox(frame: Image.Image):
    """Locate the widest plate/bowl component in the lower character half."""
    pixels = frame.load()
    width, height = frame.size
    mask = bytearray(width * height)
    for y in range(round(height * 0.34), height):
        for x in range(width):
            red, green, blue, alpha = pixels[x, y]
            if alpha >= 32 and max(red, green, blue) - min(red, green, blue) <= 52 and (red + green + blue) / 3 >= 78:
                mask[y * width + x] = 1
    visited = bytearray(width * height)
    components = []
    for start, present in enumerate(mask):
        if not present or visited[start]:
            continue
        component = [start]
        visited[start] = 1
        for index in component:
            x, y = index % width, index // width
            for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                if 0 <= nx < width and 0 <= ny < height:
                    neighbour = ny * width + nx
                    if mask[neighbour] and not visited[neighbour]:
                        visited[neighbour] = 1
                        component.append(neighbour)
        if len(component) < 5:
            continue
        xs = [index % width for index in component]
        ys = [index // width for index in component]
        bbox = (min(xs), min(ys), max(xs) + 1, max(ys) + 1)
        if bbox[2] - bbox[0] >= 8:
            components.append((bbox[2] - bbox[0], len(component), bbox))
    upper_props = [component for component in components if (component[2][1] + component[2][3]) / 2 < height * 0.78]
    candidates = upper_props or components
    # Plates and bowls are wider than they are tall.  Ranking by horizontal
    # span alone mistook a white chef jacket for the prop in side views.
    return max(
        candidates,
        key=lambda component: component[0] * component[0] / max(1, component[2][3] - component[2][1]),
        default=(0, 0, None),
    )[2]


def overlay_food_on_plate(target: Image.Image, source: Image.Image):
    source_plate = neutral_prop_bbox(source)
    target_plate = neutral_prop_bbox(target)
    if source_plate is None or target_plate is None:
        return target.copy()
    sx0, sy0, sx1, sy1 = source_plate
    tx0, ty0, tx1, ty1 = target_plate
    source_center = ((sx0 + sx1) // 2, (sy0 + sy1) // 2)
    target_center = ((tx0 + tx1) // 2, (ty0 + ty1) // 2)
    dx, dy = target_center[0] - source_center[0], target_center[1] - source_center[1]
    result = target.copy()
    source_pixels = source.load()
    result_pixels = result.load()
    for y in range(max(0, sy0 - 14), min(source.height, sy1 + 3)):
        for x in range(max(0, sx0 - 4), min(source.width, sx1 + 4)):
            red, green, blue, alpha = source_pixels[x, y]
            if alpha < 32 or is_skin((red, green, blue)):
                continue
            saturation = max(red, green, blue) - min(red, green, blue)
            edible_hue = (
                (green > 62 and green > blue * 1.20)
                or (red > 92 and red > blue * 1.35 and green < red * 0.92)
                or (red > 105 and green > 72 and blue < 82)
            )
            if saturation < 28 or not edible_hue:
                continue
            tx, ty = x + dx, y + dy
            if 0 <= tx < result.width and 0 <= ty < result.height:
                result_pixels[tx, ty] = (red, green, blue, alpha)
    return result


def food_overlay_score(before: Image.Image, after: Image.Image):
    """Count edible pixels added around the target's own plate or bowl."""
    target_plate = neutral_prop_bbox(before)
    if target_plate is None:
        return 0
    tx0, ty0, tx1, ty1 = target_plate
    before_pixels = before.load()
    after_pixels = after.load()
    score = 0
    for y in range(max(0, ty0 - 14), min(after.height, ty1 + 3)):
        for x in range(max(0, tx0 - 4), min(after.width, tx1 + 4)):
            if after_pixels[x, y] == before_pixels[x, y]:
                continue
            red, green, blue, alpha = after_pixels[x, y]
            if alpha < 32 or is_skin((red, green, blue)):
                continue
            saturation = max(red, green, blue) - min(red, green, blue)
            edible_hue = (
                (green > 62 and green > blue * 1.20)
                or (red > 92 and red > blue * 1.35 and green < red * 0.92)
                or (red > 105 and green > 72 and blue < 82)
            )
            if saturation >= 28 and edible_hue:
                score += 1
    return score


def apply_food_overlay_repairs(character_id: str, outfit: str, frames):
    repair = FOOD_OVERLAY_REPAIRS.get((character_id, outfit))
    if repair is None:
        return frames
    source_outfit, state = repair
    source_path = GENERATED / character_id / f"movimientos_{source_outfit}_reconstructed.png"
    if not source_path.exists():
        raise FileNotFoundError(f"Food overlay source missing: {source_path}")
    source = load_canonical_sheet(source_path)
    for offset in range(4):
        index = state * 4 + offset
        target = frames[index]
        candidates = [overlay_food_on_plate(target, source[state * 4 + source_offset]) for source_offset in range(4)]
        frames[index] = max(candidates, key=lambda candidate: food_overlay_score(target, candidate))
    return frames


def write_source_layout_qa(character_id: str, outfit: str, grid, rows: int, cols: int):
    """Render the heterogeneous source matrix with explicit row/column labels."""
    thumb = 104
    gutter = 8
    label_width = 72
    header = 46
    width = label_width + cols * (thumb + gutter) + gutter
    height = header + rows * (thumb + gutter) + gutter
    canvas = Image.new("RGB", (width, height), (37, 47, 49))
    draw = ImageDraw.Draw(canvas)
    draw.text((12, 10), f"{character_id} / {outfit} — source {cols}x{rows}", fill=(255, 255, 255), font=qa_font(18))
    for col in range(cols):
        draw.text((label_width + col * (thumb + gutter) + 42, 27), f"c{col}", fill=(190, 198, 198), font=qa_font(12))
    for row in range(rows):
        y = header + row * (thumb + gutter)
        draw.text((12, y + 42), f"r{row}", fill=(232, 232, 226), font=qa_font(15))
        for col in range(cols):
            frame = grid.get((row, col))
            if frame is None:
                continue
            clean = normalize_full(remove_edge_background(frame)).resize((thumb, thumb), Image.Resampling.LANCZOS)
            x = label_width + col * (thumb + gutter)
            canvas.paste(clean, (x, y), clean)
    output_dir = REPORT_DIR / "source_layouts"
    output_dir.mkdir(parents=True, exist_ok=True)
    canvas.save(output_dir / f"{character_id}_{outfit}_source.png", optimize=True)


def qa_font(size: int):
    for name in ("C:/Windows/Fonts/arial.ttf", "C:/Windows/Fonts/segoeui.ttf"):
        if Path(name).exists():
            return ImageFont.truetype(name, size)
    return ImageFont.load_default()


def write_clean_qa_strip(character_id: str, outfits: list[dict]):
    row_height = 138
    width, height = 1740, 70 + ROWS * row_height + 24
    canvas = Image.new("RGB", (width, height), (37, 47, 49))
    draw = ImageDraw.Draw(canvas)
    title_font = qa_font(28)
    label_font = qa_font(20)
    small_font = qa_font(17)
    draw.text((18, 16), character_id, fill=(255, 255, 255), font=title_font)

    outfit_map = {entry["outfit"]: entry for entry in outfits}
    outfit_specs = (("rnormal", "Normal"), ("rnchef", "ChefBlack"), ("rbchef", "ChefWhite"))
    states = (
        (0, "Reposo sur"),
        (1, "Caminar sur"),
        (2, "Reposo norte"),
        (3, "Caminar norte"),
        (4, "Reposo oeste"),
        (5, "Caminar oeste"),
        (6, "Reposo este"),
        (7, "Caminar este"),
        (8, "Cocina sur"),
        (9, "Cocina norte"),
        (10, "Cocina oeste"),
        (11, "Cocina este"),
        (12, "Pensar"),
        (13, "Recoger"),
        (14, "Transportar"),
        (15, "Celebrar"),
    )

    for index, (_, label) in enumerate(outfit_specs):
        x = 180 + index * 520
        draw.text((x + 170, 22), label, fill=(255, 255, 255), font=label_font)

    for row, (state, label) in enumerate(states):
        y = 70 + row * row_height
        draw.text((16, y + 42), label, fill=(238, 238, 232), font=small_font)
        for outfit_index, (suffix, _) in enumerate(outfit_specs):
            x = 180 + outfit_index * 520
            entry = outfit_map.get(suffix)
            if entry is None:
                draw.text((x + 172, y + 43), "Sin hoja propia", fill=(170, 178, 178), font=small_font)
                continue
            with Image.open(PROJECT / entry["output"]) as source:
                sheet = source.convert("RGBA")
                for frame_index in range(4):
                    canonical_index = state * 4 + frame_index
                    col, visual_row = canonical_index % 4, canonical_index // 4
                    frame = sheet.crop((col * CELL, visual_row * CELL, (col + 1) * CELL, (visual_row + 1) * CELL))
                    frame_x = x + frame_index * CELL
                    draw.rectangle(
                        (frame_x, y, frame_x + CELL - 1, y + CELL - 1),
                        outline=(69, 82, 84),
                    )
                    canvas.paste(frame, (frame_x, y), frame)
                    # Cyan: four-pixel lateral/top safety area. Red: the exact
                    # floor immediately after the final permitted foot pixel.
                    draw.rectangle(
                        (frame_x + SAFE_MARGIN, y + SAFE_MARGIN,
                         frame_x + CELL - SAFE_MARGIN - 1, y + FLOOR_EXCLUSIVE - 1),
                        outline=(42, 105, 111),
                    )
                    draw.line(
                        (frame_x, y + FLOOR_EXCLUSIVE,
                         frame_x + CELL - 1, y + FLOOR_EXCLUSIVE),
                        fill=(232, 55, 48),
                        width=2,
                    )

    qa_dir = PROJECT / "Temp/QA_V2" / character_id
    log_dir = PROJECT / "Logs/CharacterAnimationQA"
    persistent_dir = REPORT_DIR / "visual_strips"
    qa_dir.mkdir(parents=True, exist_ok=True)
    log_dir.mkdir(parents=True, exist_ok=True)
    persistent_dir.mkdir(parents=True, exist_ok=True)
    filename = f"qa_strip_{character_id}.png"
    canvas.save(qa_dir / filename, optimize=True)
    canvas.save(log_dir / filename, optimize=True)
    canvas.save(persistent_dir / filename, optimize=True)


HEIGHT_TOLERANCE = 10


def enforce_canonical_envelopes(frames):
    """Apply the mannequin's pose scale only after all surgical repairs."""
    return [
        normalize_full(frame, target_height=CANONICAL_HEIGHTS[index // 4][index % 4])
        for index, frame in enumerate(frames)
    ]


def harmonize_character_outfits(character_id: str):
    """Ensure cross-outfit height spread on each frame is <= 8 px."""
    outfit_sheets = {}
    for outfit in OUTFITS:
        path = GENERATED / character_id / f"movimientos_{outfit}_reconstructed.png"
        if path.exists():
            outfit_sheets[outfit] = load_canonical_sheet(path)
    if len(outfit_sheets) != 3:
        return
    modified = {outfit: False for outfit in OUTFITS}
    for idx in range(64):
        state, offset = divmod(idx, 4)
        exp_h = CANONICAL_HEIGHTS[state][offset]
        frame_heights = {}
        for outfit, frames in outfit_sheets.items():
            bbox = alpha_bbox(frames[idx])
            h = (bbox[3] - bbox[1]) if bbox else exp_h
            frame_heights[outfit] = h
        vals = list(frame_heights.values())
        if max(vals) - min(vals) > 8:
            median_h = sorted(vals)[1]
            target_h = median_h if abs(median_h - exp_h) <= HEIGHT_TOLERANCE else exp_h
            for outfit, h in frame_heights.items():
                if abs(h - target_h) > 4:
                    outfit_sheets[outfit][idx] = normalize_full(outfit_sheets[outfit][idx], target_height=target_h)
                    modified[outfit] = True
    for outfit, was_mod in modified.items():
        if was_mod:
            dest = GENERATED / character_id / f"movimientos_{outfit}_reconstructed.png"
            write_sheet(outfit_sheets[outfit], dest)


def main():
    report = {"contract": "canonical_4x16_128px", "characters": [], "totals": {}}
    outfit_count = frame_count = partial_count = fallback_count = 0
    friend_dirs = sorted((path for path in FRIENDS.iterdir() if path.is_dir()), key=lambda p: slug(p.name))

    for character_dir in friend_dirs:
        character_id = slug(character_dir.name)
        entry = {"character": character_id, "sourceFolder": character_dir.name, "outfits": []}
        for outfit in OUTFITS:
            source, source_label = find_source(character_dir, character_id, outfit)
            if source is None:
                continue
            grid, rows, cols = source
            write_source_layout_qa(character_id, outfit, grid, rows, cols)
            canonical, notes, fallbacks = canonicalize(grid, rows, cols, character_id, outfit)
            normalized, partials = normalize_frames(
                canonical,
                character_id,
                outfit,
                allow_recompose=source_label != "generated_normalized_reviewed",
            )
            derived = DERIVED_CHEF_OUTFITS.get((character_id, outfit))
            if derived is not None:
                source_outfit, style = derived
                clean_source = GENERATED / character_id / f"movimientos_{source_outfit}_reconstructed.png"
                if not clean_source.exists():
                    raise FileNotFoundError(f"Derived outfit source missing: {clean_source}")
                normalized = derive_uniform(load_canonical_sheet(clean_source), style, character_id)
                partials = []
                fallbacks = []
                notes.append(f"same_identity_uniform_transfer_from_{source_outfit}")
            derived_actions = DERIVED_ACTION_STATES.get((character_id, outfit))
            if derived_actions is not None:
                source_outfit, style, states = derived_actions
                clean_source = GENERATED / character_id / f"movimientos_{source_outfit}_reconstructed.png"
                if not clean_source.exists():
                    raise FileNotFoundError(f"Derived action source missing: {clean_source}")
                derived_frames = derive_uniform(load_canonical_sheet(clean_source), style, character_id)
                for state in states:
                    normalized[state * 4:(state + 1) * 4] = [
                        frame.copy() for frame in derived_frames[state * 4:(state + 1) * 4]
                    ]
                notes.append(f"same_identity_action_states_from_{source_outfit}")
            normalized = apply_semantic_state_repairs(character_id, outfit, normalized)
            if (character_id, outfit) in SEMANTIC_STATE_REPAIRS:
                notes.append("same_identity_semantic_state_repairs")
            normalized = apply_chef_walk_torso_repairs(character_id, outfit, normalized)
            if (character_id, outfit) in CHEF_WALK_TORSO_REPAIRS:
                notes.append("same_identity_walk_legs_with_same_outfit_chef_torso")
            normalized = apply_long_hair_back_walk_repairs(character_id, outfit, normalized)
            if (character_id, outfit) in LONG_HAIR_BACK_WALK_REPAIRS:
                notes.append("same_identity_long_hair_over_same_outfit_back_walk")
            normalized = apply_compact_chef_idle_repairs(character_id, outfit, normalized)
            if (character_id, outfit) in COMPACT_CHEF_IDLE_REPAIRS:
                notes.append("same_outfit_static_side_idles_from_reviewed_walk_art")
            normalized = apply_template_state_repairs(character_id, outfit, normalized)
            if (character_id, outfit) in TEMPLATE_STATE_REPAIRS:
                notes.append("missing_action_states_from_nearest_reviewed_body_template")
            normalized = apply_food_overlay_repairs(character_id, outfit, normalized)
            if (character_id, outfit) in FOOD_OVERLAY_REPAIRS:
                notes.append("food_pixels_restored_on_existing_plate")
            normalized = enforce_canonical_envelopes(normalized)
            notes.append("master_mannequin_pose_scale_and_four_edge_safe_area")
            destination = GENERATED / character_id / f"movimientos_{outfit}_reconstructed.png"
            write_sheet(normalized, destination)
            entry["outfits"].append({
                "outfit": outfit,
                "source": source_label,
                "sourceGeometry": f"{cols}x{rows}",
                "output": destination.relative_to(PROJECT).as_posix(),
                "frames": 64,
                "recomposedPartialFrames": partials,
                "sameIdentityFallbackStates": fallbacks,
                "notes": notes,
            })
            outfit_count += 1
            frame_count += 64
            partial_count += len(partials)
            fallback_count += len(fallbacks)
        if entry["outfits"]:
            report["characters"].append(entry)

    for entry in report["characters"]:
        harmonize_character_outfits(entry["character"])
        write_clean_qa_strip(entry["character"], entry["outfits"])

    report["totals"] = {
        "characters": len(report["characters"]),
        "outfits": outfit_count,
        "frames": frame_count,
        "recomposedPartialFrames": partial_count,
        "sameIdentityFallbackStates": fallback_count,
    }
    REPORT_DIR.mkdir(parents=True, exist_ok=True)
    report_path = REPORT_DIR / "character_reconstruction_report.json"
    report_path.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(report["totals"], ensure_ascii=False))
    print(report_path.relative_to(PROJECT).as_posix())


if __name__ == "__main__":
    main()
