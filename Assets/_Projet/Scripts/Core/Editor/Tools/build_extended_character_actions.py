#!/usr/bin/env python3
"""Build additive 4x16 extended-action sheets without touching canonical art.

Inputs are reviewed transparent source sheets per character.  The normal
sources are `*_sit_jump_raw.png` and `*_eat_talk_raw.png`; optional
`*_jump_raw.png` (4x4) and `*_chair_sit_eat_raw.png` (4x8) override the
corresponding actions.  The output contract is 4 columns x 16 rows x 128 px:
Sit, Jump, Eat and Talk in Down/Up/Left/Right order.  Existing canonical
sheets are used only to calibrate each identity's gameplay scale.
"""

from __future__ import annotations

import argparse
import hashlib
import json
from collections import deque
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


CHARACTERS = (
    "alex", "amaro", "andrea", "andres_arica", "bastian", "belial",
    "benja_bacaba", "camilo", "carlos", "conny", "dafne", "dana",
    "diego_serena", "diego_vallenar", "duvan", "erin", "jorge", "juan",
    "mario", "maty_hermano", "mauricio", "millaray", "nico", "nikol",
    "rafa", "seba", "sebas", "tori", "zack",
)
CELL = 128
COLS = 4
ROWS = 16
SOURCE_ROWS = 8
FLOOR_EXCLUSIVE = 122
SAFE_MARGIN = 4
ALPHA_THRESHOLD = 12

DIRECTIONS = ("Down", "Up", "Left", "Right")
ACTIONS = ("Sit", "Jump", "Eat", "Talk")
STATE_NAMES = tuple(f"{action} {direction}" for action in ACTIONS for direction in DIRECTIONS)
CHAIR_ROW_OVERRIDE_MAP = {
    "duvan": ((0, 1),),
    "mauricio": ((0, 3), (2, 0), (2, 1)),
}
PHASE_MAJOR_JUMP = {"juan", "mario", "maty_hermano", "mauricio", "nico"}
PHASE_MAJOR_TALK = {"juan", "mario", "maty_hermano", "mauricio", "millaray", "nico"}

# (action, source direction, repaired target direction).  These sources contain
# a valid profile in only one direction; a horizontal reflection preserves the
# exact identity and animation phase while restoring semantic facing.
MIRRORED_DIRECTION_REPAIRS = {
    "bastian": ((1, 3, 2),),
    "duvan": ((0, 3, 2), (1, 3, 2), (2, 3, 2), (3, 3, 2)),
    "millaray": ((3, 3, 2),),
    "nikol": ((1, 3, 2),),
    "rafa": ((1, 2, 3),),
    "seba": ((1, 2, 3),),
    "tori": ((1, 2, 3),),
}


def project_root() -> Path:
    return Path(__file__).resolve().parents[6]


def alpha_bbox(image: Image.Image):
    return image.getchannel("A").getbbox()


def component_boxes(image: Image.Image):
    alpha = image.getchannel("A")
    width, height = image.size
    pixels = alpha.load()
    visited = bytearray(width * height)
    components = []
    for y in range(height):
        for x in range(width):
            key = y * width + x
            if visited[key] or pixels[x, y] < ALPHA_THRESHOLD:
                continue
            queue = deque([(x, y)])
            visited[key] = 1
            points = []
            while queue:
                px, py = queue.popleft()
                points.append((px, py))
                for nx, ny in ((px - 1, py), (px + 1, py), (px, py - 1), (px, py + 1)):
                    if not (0 <= nx < width and 0 <= ny < height):
                        continue
                    nkey = ny * width + nx
                    if visited[nkey] or pixels[nx, ny] < ALPHA_THRESHOLD:
                        continue
                    visited[nkey] = 1
                    queue.append((nx, ny))
            xs = [point[0] for point in points]
            ys = [point[1] for point in points]
            components.append((len(points), (min(xs), min(ys), max(xs) + 1, max(ys) + 1), points))
    return components


def box_gap(left, right):
    horizontal = max(0, max(left[0], right[0]) - min(left[2], right[2]))
    vertical = max(0, max(left[1], right[1]) - min(left[3], right[3]))
    return max(horizontal, vertical)


def clean_cell(cell: Image.Image) -> Image.Image:
    cell = cell.convert("RGBA")
    pixels = cell.load()
    for y in range(cell.height):
        for x in range(cell.width):
            if pixels[x, y][3] < ALPHA_THRESHOLD:
                pixels[x, y] = (0, 0, 0, 0)

    components = component_boxes(cell)
    if not components:
        raise ValueError("empty logical cell")
    main = max(components, key=lambda component: component[0])
    main_box = main[1]
    result = Image.new("RGBA", cell.size, (0, 0, 0, 0))
    source = cell.load()
    target = result.load()
    for component in components:
        area, box, points = component
        center_x = (box[0] + box[2]) / 2
        center_y = (box[1] + box[3]) / 2
        owned = (
            component is main or
            # Tiny detached details (for example a spoon) may be close to the
            # character.  A larger gap is almost always spill from a visually
            # staggered neighbouring row and must be rejected.
            (area >= 2 and box_gap(box, main_box) <= 10 and
             abs(center_x - cell.width / 2) <= cell.width * 0.48 and
             abs(center_y - cell.height / 2) <= cell.height * 0.55)
        )
        if owned:
            for x, y in points:
                target[x, y] = source[x, y]
    return result


def zero_runs(values, minimum_length=2):
    runs = []
    start = None
    for index, value in enumerate(values):
        if value == 0 and start is None:
            start = index
        elif value != 0 and start is not None:
            if index - start >= minimum_length:
                runs.append((start, index - 1))
            start = None
    if start is not None and len(values) - start >= minimum_length:
        runs.append((start, len(values) - 1))
    return runs


def column_bounds(source: Image.Image):
    alpha = source.getchannel("A")
    histogram = [sum(alpha.getpixel((x, y)) >= ALPHA_THRESHOLD for y in range(source.height))
                 for x in range(source.width)]
    interior = [run for run in zero_runs(histogram) if run[0] > 0 and run[1] < source.width - 1]
    if len(interior) < 3:
        return [round(index * source.width / COLS) for index in range(COLS + 1)]
    selected = []
    available = list(interior)
    for column in range(1, COLS):
        expected = column * source.width / COLS
        candidate = min(available, key=lambda run: abs((run[0] + run[1]) / 2 - expected))
        selected.append(candidate)
        available.remove(candidate)
    selected.sort()
    return [0] + [round((run[0] + run[1]) / 2) for run in selected] + [source.width]


def row_bounds(source: Image.Image, source_rows: int):
    """Locate the generator's real transparent gutters instead of assuming even rows."""
    alpha = source.getchannel("A")
    histogram = [sum(alpha.getpixel((x, y)) >= ALPHA_THRESHOLD for x in range(source.width))
                 for y in range(source.height)]
    interior = [run for run in zero_runs(histogram) if run[0] > 0 and run[1] < source.height - 1]
    if len(interior) < source_rows - 1:
        return [round(index * source.height / source_rows) for index in range(source_rows + 1)]
    selected = []
    available = list(interior)
    for row in range(1, source_rows):
        expected = row * source.height / source_rows
        candidate = min(available, key=lambda run: abs((run[0] + run[1]) / 2 - expected))
        selected.append(candidate)
        available.remove(candidate)
    selected.sort()
    return [0] + [round((run[0] + run[1]) / 2) for run in selected] + [source.height]


def canonical_idle_heights(path: Path):
    with Image.open(path) as image:
        sheet = image.convert("RGBA")
    if sheet.size != (512, 2048):
        raise ValueError(f"canonical reference must be 512x2048: {path} is {sheet.size}")
    idle_rows = (0, 2, 4, 6)
    heights = []
    for row in idle_rows:
        samples = []
        for column in range(COLS):
            frame = sheet.crop((column * CELL, row * CELL, (column + 1) * CELL, (row + 1) * CELL))
            bbox = alpha_bbox(frame)
            if bbox:
                samples.append(bbox[3] - bbox[1])
        if not samples:
            raise ValueError(f"reference direction row {row} is empty: {path}")
        samples.sort()
        heights.append(samples[len(samples) // 2])
    return heights


def target_height(action: int, direction: int, column: int, idle_heights):
    base = idle_heights[direction]
    factors = (
        (1.00, 0.95, 0.88, 0.88),  # Sit transition to chair-seat height
        (0.82, 0.86, 0.86, 0.82),  # Jump fits elevated takeoff/apex inside 128 px
        (0.88, 0.88, 0.88, 0.88),  # Eat while seated on a chair
        (1.00, 1.00, 1.00, 1.00),  # Talk standing
    )
    return max(52, min(116, round(base * factors[action][column])))


def target_floor(action: int, column: int):
    if action == 1:
        return (FLOOR_EXCLUSIVE, 112, 100, FLOOR_EXCLUSIVE)[column]
    return FLOOR_EXCLUSIVE


def normalize_frame(cell: Image.Image, height: int, floor: int):
    cell = clean_cell(cell)
    bbox = alpha_bbox(cell)
    if bbox is None:
        raise ValueError("cell became empty after cleanup")
    painted = cell.crop(bbox)
    scale = height / painted.height
    width = max(1, round(painted.width * scale))
    if width > CELL - 2 * SAFE_MARGIN:
        width = CELL - 2 * SAFE_MARGIN
        height = max(1, round(painted.height * width / painted.width))
    painted = painted.resize((width, height), Image.Resampling.LANCZOS)
    alpha = painted.getchannel("A").point(lambda value: 0 if value < 3 else value)
    painted.putalpha(alpha)
    tight = alpha_bbox(painted)
    if tight is None:
        raise ValueError("normalized frame has no alpha")
    painted = painted.crop(tight)
    x = (CELL - painted.width) // 2
    y = floor - painted.height
    if x < SAFE_MARGIN or y < SAFE_MARGIN or floor > CELL - SAFE_MARGIN:
        raise ValueError(f"pose exceeds safe area: {painted.size} at {(x, y)}")
    result = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    result.alpha_composite(painted, (x, y))
    return result


def split_source(source: Image.Image, action_offset: int, idle_heights,
                 allow_grid_fallback=False, source_rows=SOURCE_ROWS,
                 action_map=None, row_map=None, phase_major_groups=(),
                 force_per_column=False):
    if row_map is None and source_rows % 4 != 0:
        raise ValueError(f"source rows must be grouped in four directions: {source_rows}")
    action_groups = source_rows // 4 if source_rows % 4 == 0 else 0
    if row_map is not None and len(row_map) != source_rows:
        raise ValueError(f"row map has {len(row_map)} entries for {source_rows} rows")
    if row_map is None and action_map is not None and len(action_map) != action_groups:
        raise ValueError(f"action map {action_map} does not match {action_groups} groups")
    source = source.convert("RGBA")
    x_bounds = column_bounds(source)
    y_bounds = row_bounds(source, source_rows)
    components = component_boxes(source)
    mains = [component for component in sorted(
        components, key=lambda component: component[0], reverse=True
    ) if component[0] >= 500]
    logical = {}

    def extract_logical(canvas, canvas_components, canvas_mains, fixed_column=None):
        canvas_pixels = canvas.load()
        ordered = sorted(
            canvas_mains,
            key=lambda component: (component[1][1] + component[1][3]) / 2,
        ) if fixed_column is not None else canvas_mains
        for ordered_row, main in enumerate(ordered):
            box = main[1]
            center_x = (box[0] + box[2]) / 2
            center_y = (box[1] + box[3]) / 2
            column = fixed_column if fixed_column is not None else next(
                (index for index in range(COLS)
                 if x_bounds[index] <= center_x < x_bounds[index + 1]), COLS - 1)
            row = ordered_row if fixed_column is not None else next(
                (index for index in range(source_rows)
                 if y_bounds[index] <= center_y < y_bounds[index + 1]), source_rows - 1)
            key = (row, column)
            if key in logical:
                return False
            pose = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
            pose_pixels = pose.load()
            included = [main]
            for component in canvas_components:
                if component in canvas_mains:
                    continue
                if box_gap(component[1], box) <= 10:
                    included.append(component)
            for component in included:
                for x, y in component[2]:
                    pose_pixels[x, y] = canvas_pixels[x, y]
            logical[key] = pose.crop(alpha_bbox(pose))
        return True

    # Image generation can vertically stagger airborne poses across nominal
    # row gutters.  Prefer full-canvas connected poses.  If neighbouring
    # columns touch through anti-aliasing, isolate one complete column at a
    # time so raised heads/feet are still preserved without horizontal merges.
    global_ok = (
        not force_per_column and
        len(mains) == COLS * source_rows and
        extract_logical(source, components, mains) and
        len(logical) == COLS * source_rows
    )
    if not global_ok:
        logical.clear()
        for column in range(COLS):
            column_image = source.crop((x_bounds[column], 0, x_bounds[column + 1], source.height))
            column_components = component_boxes(column_image)
            column_mains = [component for component in sorted(
                column_components, key=lambda component: component[0], reverse=True
            ) if component[0] >= 500]
            if len(column_mains) != source_rows or not extract_logical(
                    column_image, column_components, column_mains, column):
                logical.clear()
                break

    if not logical:
        if not allow_grid_fallback:
            raise ValueError("could not isolate 32 complete poses without clipping")
        for source_row in range(source_rows):
            for column in range(COLS):
                logical[(source_row, column)] = source.crop((
                    x_bounds[column], y_bounds[source_row],
                    x_bounds[column + 1], y_bounds[source_row + 1],
                ))

    missing = [(row, column) for row in range(source_rows) for column in range(COLS)
               if (row, column) not in logical]
    if missing:
        raise ValueError(f"missing logical poses: {missing}")

    frames = [None] * (source_rows * COLS)
    for source_row in range(source_rows):
        if row_map is not None:
            action, direction = row_map[source_row]
            phase_major = False
        else:
            action_group = source_row // 4
            action = action_map[action_group] if action_map is not None else action_offset + action_group
            direction = source_row % 4
            phase_major = action_group in phase_major_groups
        for column in range(COLS):
            cell = logical[(source_row, column)]
            if phase_major:
                direction = column
                phase = source_row % 4
                output_index = (source_row // 4) * 16 + direction * COLS + phase
            else:
                phase = column
                output_index = source_row * COLS + column
            frames[output_index] = normalize_frame(
                cell,
                target_height(action, direction, phase, idle_heights),
                target_floor(action, phase),
            )
    if any(item is None for item in frames):
        raise ValueError("logical source mapping left empty output frames")
    return frames


def mirrored_row(frames, source_direction: int):
    start = source_direction * COLS
    return [
        frames[start + phase].transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        for phase in range(COLS)
    ]


def repair_direction_by_mirroring(frames, action: int,
                                  source_direction: int, target_direction: int):
    source_start = (action * 4 + source_direction) * COLS
    target_start = (action * 4 + target_direction) * COLS
    for phase in range(COLS):
        frames[target_start + phase] = frames[source_start + phase].transpose(
            Image.Transpose.FLIP_LEFT_RIGHT)


def frame_hash(frame: Image.Image):
    return hashlib.sha256(frame.tobytes()).hexdigest()


def validate_frames(character: str, frames):
    failures = []
    hashes = [frame_hash(frame) for frame in frames]
    if len(frames) != 64:
        failures.append(f"expected 64 frames, found {len(frames)}")
    if len(set(hashes)) < 56:
        failures.append(f"insufficient global diversity: {len(set(hashes))}/64")
    state_unique = []
    for state in range(ROWS):
        unique = len(set(hashes[state * COLS:(state + 1) * COLS]))
        state_unique.append(unique)
        if unique < 3:
            failures.append(f"{STATE_NAMES[state]} has only {unique}/4 distinct frames")
    for index, frame in enumerate(frames):
        bbox = alpha_bbox(frame)
        if bbox is None:
            failures.append(f"frame {index:02d} is empty")
            continue
        if bbox[0] < SAFE_MARGIN or bbox[2] > CELL - SAFE_MARGIN or bbox[1] < SAFE_MARGIN:
            failures.append(f"frame {index:02d} violates safe margins: {bbox}")
        state = index // COLS
        action = state // 4
        column = index % COLS
        expected_floor = target_floor(action, column)
        if bbox[3] != expected_floor:
            failures.append(f"frame {index:02d} floor {bbox[3]} != {expected_floor}")

    # Direction pairs must be visually distinct; duplicated Left/Right rows are rejected.
    for action in range(4):
        left = set(hashes[(action * 4 + 2) * 4:(action * 4 + 3) * 4])
        right = set(hashes[(action * 4 + 3) * 4:(action * 4 + 4) * 4])
        if left == right or left.issubset(right) or right.issubset(left):
            failures.append(f"{ACTIONS[action]} Left/Right rows are duplicated")

    return {
        "character": character,
        "frames": len(frames),
        "uniqueFrames": len(set(hashes)),
        "stateUniqueFrames": dict(zip(STATE_NAMES, state_unique)),
        "status": "PASS" if not failures else "FAIL",
        "failures": failures,
    }


def write_sheet(frames, destination: Path):
    sheet = Image.new("RGBA", (COLS * CELL, ROWS * CELL), (0, 0, 0, 0))
    for index, frame in enumerate(frames):
        sheet.alpha_composite(frame, ((index % COLS) * CELL, (index // COLS) * CELL))
    destination.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(destination, optimize=True)


def repair_duvan_canonical_directions(root: Path, source_dir: Path):
    """Repair only Duvan's duplicated Left rows, preserving all other pixels."""
    from reconstruct_character_frames import CANONICAL_HEIGHTS, normalize_full

    path = (root / "Assets/_Projet/Generated/CharacterSprites/duvan/"
            "movimientos_rnormal_reconstructed.png")
    backup = source_dir / "duvan_movimientos_rnormal_before_direction_fix.png"
    with Image.open(path) as source:
        sheet = source.convert("RGBA")
    if sheet.size != (512, 2048):
        raise ValueError(f"Duvan canonical sheet must be 512x2048: {sheet.size}")
    if not backup.exists():
        backup.parent.mkdir(parents=True, exist_ok=True)
        sheet.save(backup, optimize=True)
    for target_row, source_row in ((4, 6), (5, 7), (10, 11)):
        for column in range(COLS):
            source_frame = sheet.crop((
                column * CELL, source_row * CELL,
                (column + 1) * CELL, (source_row + 1) * CELL,
            )).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            target_box = (
                column * CELL, target_row * CELL,
                (column + 1) * CELL, (target_row + 1) * CELL,
            )
            # Mirrored right poses can exceed the left row's height budget.
            height = CANONICAL_HEIGHTS[target_row][column]
            bounds = source_frame.getbbox()
            if bounds and bounds[3] - bounds[1] > height + 2:
                source_frame = normalize_full(source_frame, target_height=height)
                sheet.paste(source_frame, target_box)
            else:
                sheet.paste((0, 0, 0, 0), target_box)
                sheet.paste(source_frame, (column * CELL, target_row * CELL), source_frame)
    sheet.save(path, optimize=True)
    print("Repaired Duvan canonical Left rows: Idle, Walk, Cook")


def repair_andres_arica_cook_directions(root: Path, source_dir: Path):
    """Replace the two missing canonical lateral Cook rows for Andres Arica."""
    path = (root / "Assets/_Projet/Generated/CharacterSprites/andres_arica/"
            "movimientos_rnormal_reconstructed.png")
    override = source_dir / "andres_arica_cook_sides_override_raw.png"
    if not override.exists():
        raise FileNotFoundError(override)
    backup = source_dir / "andres_arica_movimientos_rnormal_before_cook_fix.png"
    with Image.open(path) as source:
        sheet = source.convert("RGBA")
    if sheet.size != (512, 2048):
        raise ValueError(f"Andres Arica canonical sheet must be 512x2048: {sheet.size}")
    if not backup.exists():
        backup.parent.mkdir(parents=True, exist_ok=True)
        sheet.save(backup, optimize=True)
    idle_heights = canonical_idle_heights(path)
    with Image.open(override) as source:
        repaired = split_source(
            source, 0, idle_heights, source_rows=2,
            row_map=((3, 2), (3, 3)), allow_grid_fallback=True,
            force_per_column=True,
        )
    for local_row, target_row in enumerate((10, 11)):
        for column in range(COLS):
            target_box = (
                column * CELL, target_row * CELL,
                (column + 1) * CELL, (target_row + 1) * CELL,
            )
            sheet.paste((0, 0, 0, 0), target_box)
            replacement = repaired[local_row * COLS + column]
            sheet.paste(replacement, (column * CELL, target_row * CELL), replacement)
    sheet.save(path, optimize=True)
    print("Repaired Andres Arica canonical Cook Left/Right rows")


def qa_font(size: int):
    for path in (Path("C:/Windows/Fonts/segoeui.ttf"), Path("C:/Windows/Fonts/arial.ttf")):
        if path.exists():
            return ImageFont.truetype(str(path), size)
    return ImageFont.load_default()


def write_qa(character: str, frames, destination: Path):
    label_width = 144
    header = 42
    row_height = CELL + 8
    canvas = Image.new("RGB", (label_width + COLS * CELL, header + ROWS * row_height), (35, 45, 47))
    draw = ImageDraw.Draw(canvas)
    draw.text((10, 8), f"{character} - Extended QA", fill="white", font=qa_font(19))
    for row, name in enumerate(STATE_NAMES):
        y = header + row * row_height
        draw.text((8, y + 48), name, fill=(235, 235, 230), font=qa_font(14))
        for column in range(COLS):
            x = label_width + column * CELL
            frame = frames[row * COLS + column]
            canvas.paste(frame, (x, y), frame)
            draw.rectangle((x + SAFE_MARGIN, y + SAFE_MARGIN,
                            x + CELL - SAFE_MARGIN - 1, y + FLOOR_EXCLUSIVE - 1), outline=(45, 105, 112))
            draw.line((x, y + FLOOR_EXCLUSIVE, x + CELL - 1, y + FLOOR_EXCLUSIVE), fill=(232, 55, 48), width=2)
    destination.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(destination, optimize=True)


def write_chair_fit_qa(character: str, frames, chair_paths, destination: Path):
    """Composite real PPU-16 chair art behind seated poses for visual QA only."""
    with Image.open(chair_paths[0]) as image:
        chair_front = image.convert("RGBA")
    with Image.open(chair_paths[1]) as image:
        chair_back = image.convert("RGBA")
    with Image.open(chair_paths[2]) as image:
        chair_right = image.convert("RGBA")
    chair_left = chair_right.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    chairs = (chair_front, chair_back, chair_left, chair_right)

    label_width = 156
    header = 46
    columns = 5  # final Sit frame + four seated Eat frames
    row_height = CELL + 10
    canvas = Image.new("RGB", (label_width + columns * CELL,
                               header + len(DIRECTIONS) * row_height), (35, 45, 47))
    draw = ImageDraw.Draw(canvas)
    draw.text((10, 9), f"{character} - Chair-fit QA (PPU 16)",
              fill="white", font=qa_font(19))
    column_names = ("Sit final", "Eat 1", "Eat 2", "Eat 3", "Eat 4")
    for column, name in enumerate(column_names):
        draw.text((label_width + column * CELL + 30, 27), name,
                  fill=(205, 220, 216), font=qa_font(11))

    for direction, direction_name in enumerate(DIRECTIONS):
        y = header + direction * row_height
        draw.text((8, y + 48), direction_name,
                  fill=(235, 235, 230), font=qa_font(14))
        indices = [direction * COLS + 3] + [
            (8 + direction) * COLS + column for column in range(COLS)
        ]
        chair = chairs[direction]
        chair_x = (CELL - chair.width) // 2
        chair_y = FLOOR_EXCLUSIVE - chair.height
        for column, frame_index in enumerate(indices):
            x = label_width + column * CELL
            composite = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
            composite.alpha_composite(chair, (chair_x, chair_y))
            composite.alpha_composite(frames[frame_index], (0, 0))
            canvas.paste(composite, (x, y), composite)
            draw.rectangle((x + SAFE_MARGIN, y + SAFE_MARGIN,
                            x + CELL - SAFE_MARGIN - 1, y + FLOOR_EXCLUSIVE - 1),
                           outline=(45, 105, 112))
            draw.line((x, y + FLOOR_EXCLUSIVE, x + CELL - 1,
                       y + FLOOR_EXCLUSIVE), fill=(232, 55, 48), width=2)
    destination.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(destination, optimize=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--source-dir", type=Path, required=True)
    parser.add_argument("--project-root", type=Path, default=project_root())
    parser.add_argument("--ids", nargs="*", choices=CHARACTERS)
    parser.add_argument("--check-only", action="store_true")
    parser.add_argument("--repair-canonical-directions", action="store_true")
    args = parser.parse_args()

    root = args.project_root.resolve()
    characters = tuple(args.ids) if args.ids else CHARACTERS
    if args.repair_canonical_directions and not args.check_only:
        repair_duvan_canonical_directions(root, args.source_dir.resolve())
        repair_andres_arica_cook_directions(root, args.source_dir.resolve())
    qa_root = root / "Assets/_Projet/Documentation/QA/Characters/Extended/20261028"
    chair_paths = (
        root / "Assets/_Projet/Art/Furniture/Chairs/chair_wood.png",
        root / "Assets/_Projet/Art/Furniture/Chairs/chair_wood_back.png",
        root / "Assets/_Projet/Art/Furniture/Chairs/chair_wood_side.png",
    )
    report = {"contract": "extended_4x16_128px", "characters": []}

    for character in characters:
        sit_jump = args.source_dir / f"{character}_sit_jump_raw.png"
        eat_talk = args.source_dir / f"{character}_eat_talk_raw.png"
        jump_only = args.source_dir / f"{character}_jump_raw.png"
        chair_sit_eat = args.source_dir / f"{character}_chair_sit_eat_raw.png"
        chair_sit_eat_clean = args.source_dir / f"{character}_chair_sit_eat_clean_raw.png"
        chair_eat_right = args.source_dir / f"{character}_chair_eat_right_raw.png"
        chair_row_overrides = args.source_dir / f"{character}_chair_row_overrides_raw.png"
        jump_fixed = args.source_dir / f"{character}_jump_fixed_raw.png"
        talk_override = args.source_dir / f"{character}_talk_override_raw.png"
        talk_down_override = args.source_dir / f"{character}_talk_down_override_raw.png"
        if chair_sit_eat_clean.exists():
            chair_sit_eat = chair_sit_eat_clean
        if jump_fixed.exists():
            jump_only = jump_fixed
        reference = root / "Assets/_Projet/Generated/CharacterSprites" / character / "movimientos_rnormal_reconstructed.png"
        for path in (eat_talk, reference):
            if not path.exists():
                raise FileNotFoundError(path)
        if not sit_jump.exists() and not (jump_only.exists() and chair_sit_eat.exists()):
            raise FileNotFoundError(
                f"{character} needs sit_jump, or both jump-only and chair sit/eat sources"
            )
        idle_heights = canonical_idle_heights(reference)
        try:
            first = []
            if sit_jump.exists():
                with Image.open(sit_jump) as source:
                    first = split_source(
                        source, 0, idle_heights, allow_grid_fallback=True,
                        phase_major_groups=(1,) if character in PHASE_MAJOR_JUMP else (),
                        force_per_column=character in PHASE_MAJOR_JUMP,
                    )
            with Image.open(eat_talk) as source:
                second = split_source(
                    source, 2, idle_heights,
                    allow_grid_fallback=True,
                    phase_major_groups=(1,) if character in PHASE_MAJOR_TALK else (),
                )
            if jump_only.exists():
                with Image.open(jump_only) as source:
                    if character == "nikol" and not jump_fixed.exists():
                        partial_jump = split_source(
                            source, 0, idle_heights, source_rows=3,
                            row_map=((1, 0), (1, 1), (1, 3)),
                            allow_grid_fallback=True, force_per_column=True,
                        )
                        jump_frames = (
                            partial_jump[0:8] + mirrored_row(partial_jump[8:12], 0) +
                            partial_jump[8:12]
                        )
                    else:
                        jump_frames = split_source(
                            source, 0, idle_heights, source_rows=4, action_map=(1,),
                            allow_grid_fallback=True, force_per_column=True,
                        )
            else:
                jump_frames = first[16:32]

            if character == "diego_vallenar":
                redirected = args.source_dir / "duvan_eat_talk_raw.png"
                with Image.open(redirected) as source:
                    redirected_frames = split_source(
                        source, 2, idle_heights, allow_grid_fallback=True)
                second[16:32] = redirected_frames[16:32]
            if talk_override.exists():
                with Image.open(talk_override) as source:
                    second[16:32] = split_source(
                        source, 0, idle_heights, source_rows=4, action_map=(3,),
                        allow_grid_fallback=True, force_per_column=True,
                    )
            if talk_down_override.exists():
                with Image.open(talk_down_override) as source:
                    second[16:20] = split_source(
                        source, 0, idle_heights, source_rows=1,
                        row_map=((3, 0),), allow_grid_fallback=True,
                    )

            if chair_sit_eat.exists():
                with Image.open(chair_sit_eat) as source:
                    if chair_eat_right.exists():
                        chair_frames = split_source(
                            source, 0, idle_heights, source_rows=7,
                            row_map=((0, 0), (0, 1), (0, 2), (0, 3),
                                     (2, 0), (2, 1), (2, 2)),
                            allow_grid_fallback=True,
                        )
                    else:
                        chair_frames = split_source(
                            source, 0, idle_heights, source_rows=8, action_map=(0, 2),
                            allow_grid_fallback=True,
                        )
                if chair_eat_right.exists():
                    with Image.open(chair_eat_right) as source:
                        chair_frames += split_source(
                            source, 0, idle_heights, source_rows=1,
                            row_map=((2, 3),), allow_grid_fallback=True,
                        )
                if chair_row_overrides.exists():
                    override_map = CHAIR_ROW_OVERRIDE_MAP.get(character)
                    if not override_map:
                        raise ValueError(f"no chair override map declared for {character}")
                    with Image.open(chair_row_overrides) as source:
                        override_frames = split_source(
                            source, 0, idle_heights, source_rows=len(override_map),
                            row_map=override_map, allow_grid_fallback=True,
                        )
                    for override_row, (action, direction) in enumerate(override_map):
                        target_row = direction if action == 0 else 4 + direction
                        target = target_row * COLS
                        source_start = override_row * COLS
                        chair_frames[target:target + COLS] = override_frames[
                            source_start:source_start + COLS
                        ]
                sit_frames = chair_frames[:16]
                eat_frames = chair_frames[16:32]
            else:
                sit_frames = first[:16]
                eat_frames = second[:16]
        except Exception as error:
            raise RuntimeError(f"{character}: source processing failed: {error}") from error
        frames = sit_frames + jump_frames + eat_frames + second[16:32]
        for action, source_direction, target_direction in MIRRORED_DIRECTION_REPAIRS.get(
                character, ()):
            repair_direction_by_mirroring(
                frames, action, source_direction, target_direction)
        result = validate_frames(character, frames)
        report["characters"].append(result)
        if result["status"] != "PASS":
            raise RuntimeError(f"{character} failed: {result['failures']}")
        if not args.check_only:
            output = root / "Assets/_Projet/Generated/CharacterSprites" / character / "Extended" / "movimientos_extended_reconstructed.png"
            write_sheet(frames, output)
            write_qa(character, frames, root / "Temp/QA_V2/Extended" / character / f"qa_strip_{character}_extended.png")
            write_qa(character, frames, qa_root / "visual_strips" / f"qa_strip_{character}_extended.png")
            write_chair_fit_qa(
                character, frames, chair_paths,
                root / "Temp/QA_V2/Extended" / character / f"qa_chair_fit_{character}.png",
            )
            write_chair_fit_qa(
                character, frames, chair_paths,
                qa_root / "chair_fit_strips" / f"qa_chair_fit_{character}.png",
            )

    report["status"] = "PASS"
    report["totals"] = {
        "characters": len(report["characters"]),
        "frames": sum(entry["frames"] for entry in report["characters"]),
        "minimumUniqueFrames": min(entry["uniqueFrames"] for entry in report["characters"]),
    }
    qa_root.mkdir(parents=True, exist_ok=True)
    report_path = qa_root / "extended_animation_validation.json"
    report_path.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(report["totals"], ensure_ascii=False))
    print("VERDICT: PASS")


if __name__ == "__main__":
    main()
