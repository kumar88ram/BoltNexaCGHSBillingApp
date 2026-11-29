from PIL import Image, ImageDraw, ImageFont, ImageFilter
import math

size = 256
img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
draw = ImageDraw.Draw(img)

# Draw rounded rectangle background with gradient
bg = Image.new("RGBA", (size, size), (0, 0, 0, 0))
bg_draw = ImageDraw.Draw(bg)

# Background gradient: Slate Dark #0F172A to Teal #0F766E
for y in range(size):
    factor = y / float(size)
    r = int(15 * (1 - factor) + 15 * factor)
    g = int(23 * (1 - factor) + 118 * factor)
    b = int(42 * (1 - factor) + 110 * factor)
    bg_draw.line([(0, y), (size, y)], fill=(r, g, b, 255))

# Create mask for rounded squircle
mask = Image.new("L", (size, size), 0)
mask_draw = ImageDraw.Draw(mask)
corner_radius = 56
mask_draw.rounded_rectangle([(8, 8), (size - 8, size - 8)], radius=corner_radius, fill=255)

# Composite background
img.paste(bg, (0, 0), mask)

# Inner border highlight
border_img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
border_draw = ImageDraw.Draw(border_img)
border_draw.rounded_rectangle([(8, 8), (size - 8, size - 8)], radius=corner_radius, outline=(45, 212, 191, 180), width=4)
img = Image.alpha_composite(img, border_img)

# Draw stylized Medical Cross + Lightning Bolt in center
overlay = Image.new("RGBA", (size, size), (0, 0, 0, 0))
o_draw = ImageDraw.Draw(overlay)

# Medical Cross (Clean, soft rounded)
cx, cy = size // 2, size // 2
arm_w = 40
arm_l = 68
c_color = (255, 255, 255, 230)

# Vertical bar
o_draw.rounded_rectangle([(cx - arm_w//2, cy - arm_l), (cx + arm_w//2, cy + arm_l)], radius=12, fill=c_color)
# Horizontal bar
o_draw.rounded_rectangle([(cx - arm_l, cy - arm_w//2), (cx + arm_l, cy + arm_w//2)], radius=12, fill=c_color)

# Lightning Bolt across center (BoltNexa signature)
# Gold / Cyan electric bolt polygon
bolt_points = [
    (cx + 8, cy - 82),     # Top tip
    (cx - 32, cy - 8),     # Left mid
    (cx - 4, cy - 8),      # Mid notch
    (cx - 24, cy + 84),    # Bottom tip
    (cx + 28, cy + 6),     # Right mid
    (cx + 4, cy + 6),      # Mid notch right
    (cx + 36, cy - 82),    # Return
]

bolt_color = (245, 158, 11, 255)  # Amber gold
bolt_glow = (251, 191, 36, 120)

# Draw subtle shadow for bolt
shadow_points = [(x + 2, y + 3) for x, y in bolt_points]
o_draw.polygon(shadow_points, fill=(15, 23, 42, 160))
# Draw bolt
o_draw.polygon(bolt_points, fill=bolt_color)
o_draw.line(bolt_points + [bolt_points[0]], fill=(254, 240, 138, 255), width=2)

img = Image.alpha_composite(img, overlay)

# Save PNG
png_path = "BoltNexaCghsBilling/Assets/app_icon.png"
img.save(png_path, "PNG")

# Save multi-size ICO
ico_path = "BoltNexaCghsBilling/Assets/app_icon.ico"
sizes = [(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (16, 16)]
img.save(ico_path, format="ICO", sizes=sizes)

print(f"Generated {png_path} and {ico_path} successfully!")
