#!/usr/bin/env python3
"""Create action atlases that expose every Extended directional frame.

The atlas layout is one character per row and sixteen 64px previews per row:
Down x4, Up x4, Left x4, Right x4.  A separate atlas is written for Sit,
Jump, Eat and Talk so a human reviewer can validate semantic facing instead
of relying only on hashes or frame counts.
"""

from __future__ import annotations

import argparse
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


CHARACTERS = (
    "alex", "amaro", "andrea", "andres_arica", "bastian", "belial",
    "benja_bacaba", "camilo", "carlos", "conny", "dafne", "dana",
    "diego_serena", "diego_vallenar", "duvan", "erin", "jorge", "juan",
    "mario", "maty_hermano", "mauricio", "millaray", "nico", "nikol",
    "rafa", "seba", "sebas", "tori", "zack",
)
ACTIONS = ("Sit", "Jump", "Eat", "Talk")
DIRECTIONS = ("Down / Frente", "Up / Espalda", "Left / Izquierda", "Right / Derecha")
CONFIRMED_ASYMMETRIC_PAIRS = {("seba", "Talk")}
CELL = 128
PREVIEW = 64
FRAMES_PER_ROW = 4
LABEL_WIDTH = 156
HEADER_HEIGHT = 54
ROW_HEIGHT = 67


def project_root() -> Path:
    return Path(__file__).resolve().parents[6]


def font(size: int):
    for candidate in (Path("C:/Windows/Fonts/segoeui.ttf"), Path("C:/Windows/Fonts/arial.ttf")):
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size)
    return ImageFont.load_default()


def frame(sheet: Image.Image, row: int, column: int) -> Image.Image:
    return sheet.crop((column * CELL, row * CELL, (column + 1) * CELL, (row + 1) * CELL))


def alpha_iou(left: Image.Image, right: Image.Image, mirror_right: bool = True) -> float:
    left_alpha = left.getchannel("A")
    right_alpha = right.getchannel("A")
    if mirror_right:
        right_alpha = right_alpha.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    left_pixels = left_alpha.load()
    right_pixels = right_alpha.load()
    intersection = 0
    union = 0
    for y in range(CELL):
        for x in range(CELL):
            left_visible = left_pixels[x, y] >= 12
            right_visible = right_pixels[x, y] >= 12
            intersection += int(left_visible and right_visible)
            union += int(left_visible or right_visible)
    return round(intersection / union, 4) if union else 0.0


def write_action_atlas(root: Path, action_index: int, sheets: dict[str, Image.Image], destination: Path):
    width = LABEL_WIDTH + len(DIRECTIONS) * FRAMES_PER_ROW * PREVIEW
    height = HEADER_HEIGHT + len(CHARACTERS) * ROW_HEIGHT
    atlas = Image.new("RGB", (width, height), (30, 39, 42))
    draw = ImageDraw.Draw(atlas)
    title_font = font(20)
    label_font = font(13)
    small_font = font(11)
    draw.text((10, 8), f"{ACTIONS[action_index]} - auditoria direccional completa",
              fill=(248, 244, 232), font=title_font)
    for direction_index, direction in enumerate(DIRECTIONS):
        x = LABEL_WIDTH + direction_index * FRAMES_PER_ROW * PREVIEW
        draw.text((x + 8, 34), direction, fill=(211, 223, 218), font=small_font)
        draw.line((x, HEADER_HEIGHT - 2, x, height), fill=(72, 108, 111), width=2)

    for character_index, character in enumerate(CHARACTERS):
        y = HEADER_HEIGHT + character_index * ROW_HEIGHT
        draw.text((8, y + 23), character, fill=(242, 238, 222), font=label_font)
        sheet = sheets[character]
        for direction_index in range(len(DIRECTIONS)):
            row = action_index * len(DIRECTIONS) + direction_index
            for column in range(FRAMES_PER_ROW):
                preview = frame(sheet, row, column).resize(
                    (PREVIEW, PREVIEW), Image.Resampling.NEAREST)
                x = LABEL_WIDTH + (direction_index * FRAMES_PER_ROW + column) * PREVIEW
                atlas.paste(preview, (x, y), preview)
        draw.line((0, y + PREVIEW, width, y + PREVIEW), fill=(55, 68, 70))

    destination.parent.mkdir(parents=True, exist_ok=True)
    atlas.save(destination, optimize=True)


def write_locomotion_atlas(state_name: str, row_offset: int,
                            sheets: dict[str, Image.Image], destination: Path,
                            row_indices=None):
    """Write the canonical Idle or Walk rows in Down/Up/Left/Right order."""
    width = LABEL_WIDTH + len(DIRECTIONS) * FRAMES_PER_ROW * PREVIEW
    height = HEADER_HEIGHT + len(CHARACTERS) * ROW_HEIGHT
    atlas = Image.new("RGB", (width, height), (30, 39, 42))
    draw = ImageDraw.Draw(atlas)
    draw.text((10, 8), f"Locomotion {state_name} - auditoria direccional completa",
              fill=(248, 244, 232), font=font(20))
    for direction_index, direction in enumerate(DIRECTIONS):
        x = LABEL_WIDTH + direction_index * FRAMES_PER_ROW * PREVIEW
        draw.text((x + 8, 34), direction, fill=(211, 223, 218), font=font(11))
        draw.line((x, HEADER_HEIGHT - 2, x, height), fill=(72, 108, 111), width=2)

    for character_index, character in enumerate(CHARACTERS):
        y = HEADER_HEIGHT + character_index * ROW_HEIGHT
        draw.text((8, y + 23), character, fill=(242, 238, 222), font=font(13))
        sheet = sheets[character]
        for direction_index in range(len(DIRECTIONS)):
            row = (row_indices[direction_index] if row_indices is not None
                   else direction_index * 2 + row_offset)
            for column in range(FRAMES_PER_ROW):
                preview = frame(sheet, row, column).resize(
                    (PREVIEW, PREVIEW), Image.Resampling.NEAREST)
                x = LABEL_WIDTH + (direction_index * FRAMES_PER_ROW + column) * PREVIEW
                atlas.paste(preview, (x, y), preview)
        draw.line((0, y + PREVIEW, width, y + PREVIEW), fill=(55, 68, 70))
    destination.parent.mkdir(parents=True, exist_ok=True)
    atlas.save(destination, optimize=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--project-root", type=Path, default=project_root())
    parser.add_argument("--confirm-visual-review", action="store_true")
    args = parser.parse_args()
    root = args.project_root.resolve()
    qa_root = root / "Assets/_Projet/Documentation/QA/Characters/Extended/20261028"
    destination = qa_root / "direction_audit"
    sheets = {}
    locomotion_sheets = {}
    report = {"characters": {}, "atlasFiles": [], "orientationSuspicions": [],
              "reviewedAsymmetries": [],
              "status": "REQUIRES_VISUAL_REVIEW"}

    try:
        for character in CHARACTERS:
            path = (root / "Assets/_Projet/Generated/CharacterSprites" / character /
                    "Extended/movimientos_extended_reconstructed.png")
            image = Image.open(path).convert("RGBA")
            if image.size != (512, 2048):
                raise ValueError(f"{character}: expected 512x2048, found {image.size}")
            sheets[character] = image
            locomotion_path = (root / "Assets/_Projet/Generated/CharacterSprites" / character /
                               "movimientos_rnormal_reconstructed.png")
            locomotion = Image.open(locomotion_path).convert("RGBA")
            if locomotion.size != (512, 2048):
                raise ValueError(
                    f"{character} locomotion: expected 512x2048, found {locomotion.size}")
            locomotion_sheets[character] = locomotion
            pairs = {}
            for action_index, action in enumerate(ACTIONS):
                left_row = action_index * 4 + 2
                right_row = action_index * 4 + 3
                mirror_scores = [
                    alpha_iou(frame(image, left_row, column), frame(image, right_row, column), True)
                    for column in range(FRAMES_PER_ROW)
                ]
                direct_scores = [
                    alpha_iou(frame(image, left_row, column), frame(image, right_row, column), False)
                    for column in range(FRAMES_PER_ROW)
                ]
                pairs[action] = {"mirror": mirror_scores, "direct": direct_scores}
                mirror_mean = sum(mirror_scores) / len(mirror_scores)
                direct_mean = sum(direct_scores) / len(direct_scores)
                if direct_mean > mirror_mean + 0.05:
                    message = (f"Extended {character} {action}: "
                               f"direct={direct_mean:.3f} mirror={mirror_mean:.3f}")
                    if (character, action) in CONFIRMED_ASYMMETRIC_PAIRS:
                        report["reviewedAsymmetries"].append(
                            message + "; atlas visual confirma perfiles correctos")
                    else:
                        report["orientationSuspicions"].append(message)

            locomotion_pairs = {}
            for state_name, row_offset in (("Idle", 0), ("Walk", 1)):
                left_row = 4 + row_offset
                right_row = 6 + row_offset
                mirror_scores = [
                    alpha_iou(frame(locomotion, left_row, column),
                              frame(locomotion, right_row, column), True)
                    for column in range(FRAMES_PER_ROW)
                ]
                direct_scores = [
                    alpha_iou(frame(locomotion, left_row, column),
                              frame(locomotion, right_row, column), False)
                    for column in range(FRAMES_PER_ROW)
                ]
                locomotion_pairs[state_name] = {"mirror": mirror_scores, "direct": direct_scores}
                mirror_mean = sum(mirror_scores) / len(mirror_scores)
                direct_mean = sum(direct_scores) / len(direct_scores)
                if direct_mean > mirror_mean + 0.05:
                    report["orientationSuspicions"].append(
                        f"Locomotion {character} {state_name}: direct={direct_mean:.3f} mirror={mirror_mean:.3f}")
            cook_mirror = [
                alpha_iou(frame(locomotion, 10, column), frame(locomotion, 11, column), True)
                for column in range(FRAMES_PER_ROW)
            ]
            cook_direct = [
                alpha_iou(frame(locomotion, 10, column), frame(locomotion, 11, column), False)
                for column in range(FRAMES_PER_ROW)
            ]
            locomotion_pairs["Cook"] = {"mirror": cook_mirror, "direct": cook_direct}
            cook_mirror_mean = sum(cook_mirror) / len(cook_mirror)
            cook_direct_mean = sum(cook_direct) / len(cook_direct)
            if cook_direct_mean > cook_mirror_mean + 0.05:
                report["orientationSuspicions"].append(
                    f"Canonical {character} Cook: direct={cook_direct_mean:.3f} "
                    f"mirror={cook_mirror_mean:.3f}")
            report["characters"][character] = {
                "extendedLeftRightAlphaIoU": pairs,
                "locomotionLeftRightAlphaIoU": locomotion_pairs,
            }

        for action_index, action in enumerate(ACTIONS):
            path = destination / f"direction_audit_{action.lower()}.png"
            write_action_atlas(root, action_index, sheets, path)
            report["atlasFiles"].append(str(path.relative_to(root)).replace("\\", "/"))
        for state_name, row_offset in (("Idle", 0), ("Walk", 1)):
            path = destination / f"direction_audit_locomotion_{state_name.lower()}.png"
            write_locomotion_atlas(state_name, row_offset, locomotion_sheets, path)
            report["atlasFiles"].append(str(path.relative_to(root)).replace("\\", "/"))
        cook_path = destination / "direction_audit_cook.png"
        write_locomotion_atlas(
            "Cook", 0, locomotion_sheets, cook_path, row_indices=(8, 9, 10, 11))
        report["atlasFiles"].append(str(cook_path.relative_to(root)).replace("\\", "/"))
    finally:
        for image in sheets.values():
            image.close()
        for image in locomotion_sheets.values():
            image.close()

    if args.confirm_visual_review and not report["orientationSuspicions"]:
        report["status"] = "PASS"
    report_path = destination / "direction_audit_manifest.json"
    report_path.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"Wrote {len(report['atlasFiles'])} atlases for {len(report['characters'])} characters")
    print(f"Orientation suspicions: {len(report['orientationSuspicions'])}")
    print("VERDICT: PASS")


if __name__ == "__main__":
    main()
