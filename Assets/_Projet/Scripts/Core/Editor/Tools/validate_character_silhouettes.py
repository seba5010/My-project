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
CELL = 128
FLOOR_EXCLUSIVE = 122
SAFE_MARGIN = 4
HEIGHT_TOLERANCE = 2

# Two-times the reviewed master mannequin rects, reordered to the runtime's
# canonical states: Idle/Walk for D,U,L,R, Cook D/U/L/R, Think, Pickup,
# Carry/Serve and Celebrate. Celebrate has no mannequin row, so it receives
# the same safe 118 px envelope as the tallest reviewed action.
CANONICAL_HEIGHTS = (
    (106, 106, 106, 106),  # Idle Down
    (106, 106, 106, 106),  # Walk Down
    (110, 110, 110, 110),  # Idle Up
    (106, 106, 106, 106),  # Walk Up
    (110, 110, 110, 110),  # Idle Left
    (110, 110, 108, 108),  # Walk Left
    (114, 112, 112, 114),  # Idle Right
    (108, 110, 110, 112),  # Walk Right
    (110, 110, 110, 110),  # Cook Down
    (110, 110, 110, 110),  # Cook Up
    (110, 110, 110, 110),  # Cook Left
    (118, 118, 118, 118),  # Cook Right
    (114, 114, 116, 112),  # Think
    (100, 88, 88, 106),    # Pickup
    (118, 118, 116, 118),  # Carry / Serve
    (118, 118, 118, 118),  # Celebrate
)


def frame_bbox(sheet: Image.Image, index: int):
    x = index % 4 * CELL
    y = index // 4 * CELL
    return sheet.crop((x, y, x + CELL, y + CELL)).getchannel("A").getbbox()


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
        "characters": len({path.parent.name for path in sheets}),
        "sheets": len(sheets),
        "frames": len(sheets) * 64,
        "failures": len(failures),
        "failureReasons": dict(sorted(reasons.items())),
        "examples": failures[:40],
    }
    print(json.dumps(summary, ensure_ascii=False, indent=2))
    if failures:
        print(f"VERDICT: FAIL -- {len(failures)} incumplimientos de geometría canónica")
        return 1
    print("VERDICT: PASS")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
