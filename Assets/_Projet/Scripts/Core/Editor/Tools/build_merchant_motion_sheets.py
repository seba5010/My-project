#!/usr/bin/env python3
"""Normalize reviewed merchant animation sources into Unity's 4x16 contract.

Each merchant supplies two transparent 4-column by 8-row review sheets:
directional locomotion and semantic actions.  Cells may be rectangular and may
use different source resolutions.  This tool crops each logical cell, removes
isolated alpha noise, normalizes the painted pose to a 128x128 cell, anchors
every pose on the canonical floor and writes both the runtime sheet and the
legacy named alias without touching their Unity metas.
"""

from __future__ import annotations

import argparse
import hashlib
import json
from collections import deque
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


MERCHANTS = ("amelia", "bruno", "elena", "lucas", "marina", "sofia", "tomas")
CELL = 128
COLS = 4
ROWS = 16
ACTION_ROWS = 8
FLOOR_EXCLUSIVE = 122
SAFE_MARGIN = 4
ALPHA_THRESHOLD = 12

STATE_NAMES = (
    "Idle Down", "Walk Down", "Idle Up", "Walk Up",
    "Idle Left", "Walk Left", "Idle Right", "Walk Right",
    "Cook Down", "Cook Up", "Cook Left", "Cook Right",
    "Think", "Pickup", "Carry Serve", "Celebrate",
)

# Same mannequin envelope used by reconstruct_character_frames.py.  Pickup is
# intentionally shorter because the character crouches; all other states keep
# a stable upright head/foot relationship.
CANONICAL_HEIGHTS = (
    (102, 102, 102, 102),
    (102, 102, 102, 102),
    (106, 106, 106, 106),
    (102, 102, 102, 102),
    (106, 106, 106, 106),
    (106, 106, 104, 104),
    (110, 108, 108, 110),
    (104, 106, 106, 108),
    (106, 106, 106, 106),
    (106, 106, 106, 106),
    (106, 106, 106, 106),
    (114, 114, 114, 114),
    (110, 110, 112, 108),
    (96, 84, 84, 102),
    (114, 114, 112, 114),
    (118, 118, 118, 118),
)


def project_root() -> Path:
    return Path(__file__).resolve().parents[6]


def alpha_bbox(image: Image.Image):
    return image.getchannel("A").getbbox()


def _component_boxes(image: Image.Image):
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


def _box_gap(left, right):
    horizontal = max(0, max(left[0], right[0]) - min(left[2], right[2]))
    vertical = max(0, max(left[1], right[1]) - min(left[3], right[3]))
    return max(horizontal, vertical)


def clean_cell(cell: Image.Image) -> Image.Image:
    """Keep the pose nearest the logical-cell centre and its nearby props.

    Image generators often paint hair or boots a few pixels outside the
    nominal row.  Those pieces enter the neighbouring crop as disconnected
    components.  Selecting by centrality, then retaining only components near
    the selected body, prevents a previous row's boots or a next row's head
    from becoming part of the current frame.
    """
    cell = cell.convert("RGBA")
    pixels = cell.load()
    for y in range(cell.height):
        for x in range(cell.width):
            if pixels[x, y][3] < ALPHA_THRESHOLD:
                pixels[x, y] = (0, 0, 0, 0)

    components = _component_boxes(cell)
    if not components:
        raise ValueError("empty logical cell")
    center_x = cell.width / 2
    center_y = cell.height / 2

    # The character's connected silhouette is always the dominant component.
    # Choosing by proximity to the cell centre can accidentally promote a boot
    # fragment leaking from the preceding row when source row spacing is uneven.
    main = max(components, key=lambda component: component[0])
    keep = []
    for component in components:
        area, box, _ = component
        component_x = (box[0] + box[2]) / 2
        component_y = (box[1] + box[3]) / 2
        distance = ((component_x - center_x) ** 2 + (component_y - center_y) ** 2) ** 0.5
        main_box = main[1]
        vertically_owned = box[1] >= main_box[1] - 2 and ((box[1] + box[3]) / 2) <= main_box[3] + 14
        if component is main or (
            area >= 3 and vertically_owned and _box_gap(box, main_box) <= 14
            and distance <= max(cell.width, cell.height) * 0.54
        ):
            keep.append(component)

    result = Image.new("RGBA", cell.size, (0, 0, 0, 0))
    source = cell.load()
    target = result.load()
    for _, _, points in keep:
        for x, y in points:
            target[x, y] = source[x, y]
    return result


def normalize_frame(cell: Image.Image, target_height: int) -> Image.Image:
    cell = clean_cell(cell)
    bbox = alpha_bbox(cell)
    if bbox is None:
        raise ValueError("cell became empty after cleanup")
    painted = cell.crop(bbox)
    scale = target_height / painted.height
    target_width = max(1, round(painted.width * scale))
    if target_width > CELL - 2 * SAFE_MARGIN:
        target_width = CELL - 2 * SAFE_MARGIN
        target_height = max(1, round(painted.height * target_width / painted.width))
    painted = painted.resize((target_width, target_height), Image.Resampling.LANCZOS)

    # Clear Lanczos residue below the alpha contract before measuring/placing.
    alpha = painted.getchannel("A").point(lambda value: 0 if value < 3 else value)
    painted.putalpha(alpha)
    tight = alpha_bbox(painted)
    if tight is None:
        raise ValueError("normalized frame has no alpha")
    painted = painted.crop(tight)

    result = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    x = (CELL - painted.width) // 2
    y = FLOOR_EXCLUSIVE - painted.height
    if x < SAFE_MARGIN or y < SAFE_MARGIN:
        raise ValueError(f"pose exceeds safe area after normalization: {painted.size} at {(x, y)}")
    result.alpha_composite(painted, (x, y))
    return result


def remove_locomotion_row_bleed(frame: Image.Image) -> Image.Image:
    """Drop detached pixels inherited from an adjacent locomotion row.

    Generated review sheets occasionally let the previous row's boot shadow
    cross the mathematical row boundary.  Resampling separates that fragment
    from the actual character.  Locomotion has no airborne props, so a detached
    component wholly above the dominant body cannot be intentional artwork.
    """
    components = _component_boxes(frame)
    result = frame.copy()
    if components:
        main = max(components, key=lambda component: component[0])
        main_top = main[1][1]
        main_bottom = main[1][3]
        for component in components:
            _, box, _ = component
            if component is not main and (box[3] <= main_top or box[1] >= main_bottom):
                pixels = result.load()
                for y in range(max(0, box[1] - 1), min(CELL, box[3] + 1)):
                    for x in range(max(0, box[0] - 1), min(CELL, box[2] + 1)):
                        pixels[x, y] = (0, 0, 0, 0)

    # A one-pixel antialias bridge can keep a leaked boot sole connected to the
    # head.  Detect only the very specific signature: a short, wide cap at the
    # top, a narrow neck within 16 rows, then a second wide mass (the body).
    alpha = result.getchannel("A")
    counts = [sum(alpha.getpixel((x, y)) >= ALPHA_THRESHOLD for x in range(CELL)) for y in range(CELL)]
    occupied = [y for y, count in enumerate(counts) if count]
    if occupied:
        start = occupied[0]
        search_end = min(CELL - 2, start + 16)
        for valley in range(start + 3, search_end + 1):
            before_peak = max(counts[start:valley], default=0)
            after_peak = max(counts[valley + 1:min(CELL, valley + 13)], default=0)
            if before_peak >= 24 and counts[valley] <= 8 and after_peak >= 20:
                cut = valley
                while cut + 1 < CELL and counts[cut + 1] <= 8:
                    cut += 1
                pixels = result.load()
                for y in range(0, cut + 1):
                    for x in range(CELL):
                        pixels[x, y] = (0, 0, 0, 0)
                break

    # Removing a leaked sole can expose the true foot line a few pixels above
    # the contract.  Re-anchor without resizing so anatomy stays unchanged.
    bbox = alpha_bbox(result)
    if bbox is None:
        raise ValueError("locomotion cleanup removed the complete frame")
    painted = result.crop(bbox)
    anchored = Image.new("RGBA", frame.size, (0, 0, 0, 0))
    anchored.alpha_composite(painted, ((CELL - painted.width) // 2, FLOOR_EXCLUSIVE - painted.height))
    return anchored


def _zero_runs(values, minimum_length=2):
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
    histogram = []
    for x in range(source.width):
        histogram.append(sum(1 for y in range(source.height) if alpha.getpixel((x, y)) >= ALPHA_THRESHOLD))
    runs = _zero_runs(histogram)
    if len(runs) < 5:
        return [round(index * source.width / COLS) for index in range(COLS + 1)]

    # The artwork supplies one empty run at each outer edge and three between
    # columns.  Choose the three interior gaps nearest the quarter positions;
    # this also handles Amelia's deliberately asymmetric export.
    interior = [run for run in runs if run[0] > 0 and run[1] < source.width - 1]
    selected = []
    available = list(interior)
    for column in range(1, COLS):
        expected = column * source.width / COLS
        candidate = min(available, key=lambda run: abs(((run[0] + run[1]) / 2) - expected))
        selected.append(candidate)
        available.remove(candidate)
    selected.sort()
    return [0] + [round((run[0] + run[1]) / 2) for run in selected] + [source.width]


def split_eight_row_source(source: Image.Image, canonical_state_offset: int):
    source = source.convert("RGBA")
    x_bounds = column_bounds(source)
    y_bounds = [round(index * source.height / ACTION_ROWS) for index in range(ACTION_ROWS + 1)]
    frames = []
    for source_row in range(ACTION_ROWS):
        canonical_state = source_row + canonical_state_offset
        for column in range(COLS):
            cell = source.crop((x_bounds[column], y_bounds[source_row], x_bounds[column + 1], y_bounds[source_row + 1]))
            frame = normalize_frame(cell, CANONICAL_HEIGHTS[canonical_state][column])
            if canonical_state_offset == 0:
                frame = remove_locomotion_row_bleed(frame)
            frames.append(frame)
    return frames


def split_locomotion(source: Image.Image):
    return split_eight_row_source(source, 0)


def split_actions(source: Image.Image):
    return split_eight_row_source(source, 8)


def frame_hash(frame: Image.Image) -> str:
    return hashlib.sha256(frame.tobytes()).hexdigest()


def validate_frames(merchant: str, frames):
    failures = []
    hashes = [frame_hash(frame) for frame in frames]
    if len(frames) != 64:
        failures.append(f"expected 64 frames, found {len(frames)}")
    if len(set(hashes)) < 56:
        failures.append(f"insufficient global diversity: {len(set(hashes))}/64 unique frames")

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
        if bbox[0] < SAFE_MARGIN or bbox[2] > CELL - SAFE_MARGIN:
            failures.append(f"frame {index:02d} violates horizontal safe margin: {bbox}")
        if bbox[1] < SAFE_MARGIN:
            failures.append(f"frame {index:02d} violates top safe margin: {bbox}")
        if bbox[3] != FLOOR_EXCLUSIVE:
            failures.append(f"frame {index:02d} floor is {bbox[3]}, expected {FLOOR_EXCLUSIVE}")

    # Semantic rows must not be byte-identical copies of their directional idle.
    semantic_pairs = ((8, 0), (9, 2), (10, 4), (11, 6), (12, 0), (13, 0), (14, 0), (15, 0))
    for action_state, idle_state in semantic_pairs:
        action_hashes = set(hashes[action_state * COLS:(action_state + 1) * COLS])
        idle_hashes = set(hashes[idle_state * COLS:(idle_state + 1) * COLS])
        if action_hashes == idle_hashes or action_hashes.issubset(idle_hashes):
            failures.append(f"{STATE_NAMES[action_state]} recycles {STATE_NAMES[idle_state]}")

    return {
        "merchant": merchant,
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


def qa_font(size: int):
    for path in (Path("C:/Windows/Fonts/segoeui.ttf"), Path("C:/Windows/Fonts/arial.ttf")):
        if path.exists():
            return ImageFont.truetype(str(path), size)
    return ImageFont.load_default()


def write_qa_strip(merchant: str, frames, destination: Path):
    label_width = 154
    header = 46
    row_height = CELL + 8
    canvas = Image.new("RGB", (label_width + COLS * CELL, header + ROWS * row_height), (37, 47, 49))
    draw = ImageDraw.Draw(canvas)
    draw.text((12, 10), f"{merchant} - QA 4x16", fill=(255, 255, 255), font=qa_font(20))
    for row, state_name in enumerate(STATE_NAMES):
        y = header + row * row_height
        draw.text((8, y + 48), state_name, fill=(236, 236, 230), font=qa_font(15))
        for column in range(COLS):
            x = label_width + column * CELL
            frame = frames[row * COLS + column]
            canvas.paste(frame, (x, y), frame)
            draw.rectangle((x + SAFE_MARGIN, y + SAFE_MARGIN, x + CELL - SAFE_MARGIN - 1, y + FLOOR_EXCLUSIVE - 1), outline=(42, 105, 111))
            draw.line((x, y + FLOOR_EXCLUSIVE, x + CELL - 1, y + FLOOR_EXCLUSIVE), fill=(232, 55, 48), width=2)
    destination.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(destination, optimize=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--source-dir", type=Path, required=True)
    parser.add_argument("--project-root", type=Path, default=project_root())
    parser.add_argument("--check-only", action="store_true")
    args = parser.parse_args()

    root = args.project_root.resolve()
    qa_root = root / "Assets/_Projet/Documentation/QA/Characters/Merchants/20261028"
    report = {"contract": "merchant_canonical_4x16_128px", "merchants": []}

    for merchant in MERCHANTS:
        locomotion_path = args.source_dir / f"{merchant}_locomotion_raw.png"
        action_path = args.source_dir / f"{merchant}_actions_raw.png"
        if not locomotion_path.exists():
            raise FileNotFoundError(locomotion_path)
        if not action_path.exists():
            raise FileNotFoundError(action_path)
        with Image.open(locomotion_path) as source:
            locomotion = split_locomotion(source)
        with Image.open(action_path) as source:
            actions = split_actions(source)
        frames = locomotion + actions
        result = validate_frames(merchant, frames)
        report["merchants"].append(result)
        if result["status"] != "PASS":
            raise RuntimeError(f"{merchant} validation failed: {result['failures']}")

        if not args.check_only:
            output_dir = root / "Assets/_Projet/Generated/CharacterSprites" / merchant
            runtime = output_dir / "movimientos_rnormal_reconstructed.png"
            named_alias = output_dir / f"movimientos_{merchant}_rnormal_reconstructed.png"
            write_sheet(frames, runtime)
            write_sheet(frames, named_alias)
            write_qa_strip(merchant, frames, root / "Temp/QA_V2" / merchant / f"qa_strip_{merchant}.png")
            write_qa_strip(merchant, frames, qa_root / "visual_strips" / f"qa_strip_{merchant}.png")

    report["status"] = "PASS"
    report["totals"] = {
        "merchants": len(report["merchants"]),
        "frames": sum(entry["frames"] for entry in report["merchants"]),
        "minimumUniqueFrames": min(entry["uniqueFrames"] for entry in report["merchants"]),
    }
    qa_root.mkdir(parents=True, exist_ok=True)
    report_path = qa_root / "merchant_animation_validation.json"
    report_path.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(report["totals"], ensure_ascii=False))
    print(f"VERDICT: {report['status']}")


if __name__ == "__main__":
    main()
