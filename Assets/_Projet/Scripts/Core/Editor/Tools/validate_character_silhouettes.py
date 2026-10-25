#!/usr/bin/env python3
"""Deterministic geometry gate for the canonical character sheets.

This validator deliberately checks the four sides of every visible silhouette.
It is independent from Unity's 128 px sprite rect and therefore catches the
per-frame enlargement that a non-empty-cell check cannot detect.
"""

from __future__ import annotations

import json
from collections import Counter, defaultdict
from pathlib import Path

from PIL import Image


PROJECT = Path(__file__).resolve().parents[6]
GENERATED = PROJECT / "Assets/_Projet/Generated/CharacterSprites"
REPORT_DIR = PROJECT / "Assets/_Projet/Documentation/QA/Characters/Codex/20261025"
CELL = 128
FLOOR_EXCLUSIVE = 122
SAFE_MARGIN = 4
HEIGHT_TOLERANCE = 2
SPLIT_COMPONENT_MIN_PIXELS = 80
SPLIT_COMPONENT_RATIO = 0.18

# Two-times the reviewed master mannequin rects, reordered to the runtime's
# canonical states: Idle/Walk for D,U,L,R, Cook D/U/L/R, Think, Pickup,
# Carry/Serve and Celebrate. Celebrate has no mannequin row, so it receives
# the same safe 118 px envelope as the tallest reviewed action.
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


def frame_bbox(sheet: Image.Image, index: int):
    x = index % 4 * CELL
    y = index // 4 * CELL
    return sheet.crop((x, y, x + CELL, y + CELL)).getchannel("A").getbbox()


def component_sizes(sheet: Image.Image, index: int) -> list[int]:
    """Return 8-connected alpha component sizes for one canonical cell."""
    x = index % 4 * CELL
    y = index // 4 * CELL
    alpha = sheet.crop((x, y, x + CELL, y + CELL)).getchannel("A").tobytes()
    visited = bytearray(CELL * CELL)
    sizes: list[int] = []
    for seed, value in enumerate(alpha):
        if value < 32 or visited[seed]:
            continue
        visited[seed] = 1
        stack = [seed]
        size = 0
        while stack:
            current = stack.pop()
            size += 1
            cx, cy = current % CELL, current // CELL
            for ny in range(max(0, cy - 1), min(CELL, cy + 2)):
                row = ny * CELL
                for nx in range(max(0, cx - 1), min(CELL, cx + 2)):
                    neighbour = row + nx
                    if not visited[neighbour] and alpha[neighbour] >= 32:
                        visited[neighbour] = 1
                        stack.append(neighbour)
        sizes.append(size)
    return sorted(sizes, reverse=True)


def main() -> int:
    sheets = sorted(GENERATED.glob("*/movimientos_*_reconstructed.png"))
    failures: list[dict] = []
    reasons = Counter()
    outfit_heights: dict[tuple[str, int], list[tuple[str, int]]] = defaultdict(list)

    for path in sheets:
        character = path.parent.name
        outfit = path.stem.removeprefix("movimientos_").removesuffix("_reconstructed")
        with Image.open(path) as source:
            sheet = source.convert("RGBA")
            if sheet.size != (CELL * 4, CELL * 16):
                failures.append({"character": character, "outfit": outfit, "frame": None,
                                 "reason": "sheet_size", "actual": list(sheet.size)})
                reasons["sheet_size"] += 1
                continue
            for index in range(64):
                bbox = frame_bbox(sheet, index)
                state, offset = divmod(index, 4)
                if bbox is None:
                    failures.append({"character": character, "outfit": outfit, "frame": index,
                                     "reason": "empty"})
                    reasons["empty"] += 1
                    continue
                left, top, right, bottom = bbox
                width, height = right - left, bottom - top
                expected = CANONICAL_HEIGHTS[state][offset]
                outfit_heights[(character, index)].append((outfit, height))
                checks = (
                    (left < SAFE_MARGIN, "left_margin", left),
                    (right > CELL - SAFE_MARGIN, "right_margin", CELL - right),
                    (top < SAFE_MARGIN, "top_margin", top),
                    (bottom != FLOOR_EXCLUSIVE, "floor", bottom),
                    (height > expected + HEIGHT_TOLERANCE, "overscale", height),
                    (height < round(expected * 0.70), "underscale", height),
                    (width > CELL - SAFE_MARGIN * 2, "width", width),
                )
                for failed, reason, actual in checks:
                    if failed:
                        failures.append({
                            "character": character,
                            "outfit": outfit,
                            "frame": index,
                            "state": state,
                            "sample": offset,
                            "reason": reason,
                            "actual": actual,
                            "expectedHeight": expected,
                            "bbox": list(bbox),
                        })
                        reasons[reason] += 1

                # Locomotion has no detached trays, bowls or celebration hands.
                # A second large alpha island therefore indicates the exact
                # packed-sheet failure that split Erin's head from the torso.
                if state < 8:
                    components = component_sizes(sheet, index)
                    if (
                        len(components) > 1
                        and components[1] >= SPLIT_COMPONENT_MIN_PIXELS
                        and components[1] / components[0] >= SPLIT_COMPONENT_RATIO
                    ):
                        failures.append({
                            "character": character,
                            "outfit": outfit,
                            "frame": index,
                            "state": state,
                            "sample": offset,
                            "reason": "split_locomotion",
                            "actual": components[:4],
                        })
                        reasons["split_locomotion"] += 1

    for (character, index), values in outfit_heights.items():
        heights = [height for _, height in values]
        if len(heights) == 3 and max(heights) - min(heights) > 10:
            failures.append({
                "character": character,
                "outfit": "cross-outfit",
                "frame": index,
                "reason": "outfit_scale_spread",
                "actual": dict(values),
            })
            reasons["outfit_scale_spread"] += 1

    summary = {
        "verdict": "FAIL" if failures else "PASS",
        "contract": {
            "cellPixels": CELL,
            "floorExclusiveY": FLOOR_EXCLUSIVE,
            "safeMarginPixels": SAFE_MARGIN,
            "heightTolerancePixels": HEIGHT_TOLERANCE,
        },
        "characters": len({path.parent.name for path in sheets}),
        "sheets": len(sheets),
        "frames": len(sheets) * 64,
        "failures": len(failures),
        "failureReasons": dict(sorted(reasons.items())),
        "examples": failures[:40],
    }
    REPORT_DIR.mkdir(parents=True, exist_ok=True)
    report_path = REPORT_DIR / "character_silhouette_validation.json"
    report_path.write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(summary, ensure_ascii=False, indent=2))
    print(f"REPORT: {report_path.relative_to(PROJECT).as_posix()}")
    if failures:
        print(f"VERDICT: FAIL -- {len(failures)} incumplimientos de geometría canónica")
        return 1
    print("VERDICT: PASS")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
