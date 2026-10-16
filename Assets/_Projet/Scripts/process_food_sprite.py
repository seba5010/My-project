import sys
from PIL import Image, ImageOps, ImageFilter
import numpy as np

def convert_to_food_sprite(input_path, output_path, target_size=(64, 64), padding=4):
    img = Image.open(input_path).convert("RGBA")
    data = np.array(img)
    
    # Detect background: if borders are near white or very light gray
    # Sample 4 corners
    corners = [data[0, 0], data[0, -1], data[-1, 0], data[-1, -1]]
    is_white_bg = all(np.mean(c[:3]) > 235 for c in corners)
    
    if is_white_bg:
        # Create alpha mask where RGB > 240 is transparent, with smooth transition
        rgb = data[:, :, :3].astype(np.float32)
        # Distance to white
        dist = np.sqrt(np.sum((255 - rgb) ** 2, axis=2))
        alpha = np.clip((dist - 10) * 15, 0, 255).astype(np.uint8)
        data[:, :, 3] = np.minimum(data[:, :, 3], alpha)
        img = Image.fromarray(data, mode="RGBA")
    
    # Get bounding box of content
    bbox = img.getbbox()
    if bbox:
        img = img.crop(bbox)
    
    # Target inner size
    max_w = target_size[0] - padding * 2
    max_h = target_size[1] - padding * 2
    
    img.thumbnail((max_w, max_h), Image.Resampling.LANCZOS)
    
    # Create final canvas
    canvas = Image.new("RGBA", target_size, (0, 0, 0, 0))
    paste_x = (target_size[0] - img.width) // 2
    paste_y = (target_size[1] - img.height) // 2
    canvas.paste(img, (paste_x, paste_y), img)
    
    canvas.save(output_path, "PNG")
    print(f"Saved {output_path}: size={canvas.size}, colors={len(set(canvas.getdata()))}")

if __name__ == "__main__":
    if len(sys.argv) > 2:
        convert_to_food_sprite(sys.argv[1], sys.argv[2])
