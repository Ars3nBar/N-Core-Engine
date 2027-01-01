import os
import math
from PIL import Image, ImageDraw

os.makedirs("Assets", exist_ok=True)
sizes = [256, 128, 64, 48, 32, 16]
images = []

for s in sizes:
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pad = max(1, s // 16)
    rad = max(3, s // 5)
    bw = max(1, s // 28)

    # Графитовый корпус с янтарной рамкой
    d.rounded_rectangle((pad, pad, s - pad, s - pad), radius=rad, fill=(18, 21, 28, 255), outline=(255, 148, 36, 255), width=bw)

    # Геометрическая буква N
    x1, x2 = int(s * 0.30), int(s * 0.70)
    y1, y2 = int(s * 0.26), int(s * 0.74)
    lw = max(2, int(s * 0.11))
    amber = (255, 165, 50, 255)

    d.line([(x1, y2), (x1, y1)], fill=amber, width=lw)
    d.line([(x1, y1), (x2, y2)], fill=amber, width=lw)
    d.line([(x2, y2), (x2, y1)], fill=amber, width=lw)

    images.append(img)

images[0].save("Assets/ncore_icon.ico", format="ICO", sizes=[(sz, sz) for sz in sizes], append_images=images[1:])
print("Generated Assets/ncore_icon.ico successfully.")
