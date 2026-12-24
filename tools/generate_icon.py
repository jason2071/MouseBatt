"""Generate the Mercury SE widget icon in PNG and multi-size ICO formats."""

from pathlib import Path
from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "MouseBatteryWidget" / "Assets"
ASSETS.mkdir(parents=True, exist_ok=True)

size = 1024
image = Image.new("RGBA", (size, size), (0, 0, 0, 0))
draw = ImageDraw.Draw(image)

navy = (24, 33, 45, 255)
navy_inner = (24, 33, 45, 255)
white = (242, 247, 251, 255)
mint = (67, 222, 165, 255)

# Dark tile with generous corners stays clear in Explorer's icon sizes.
draw.rounded_rectangle((40, 40, 984, 984), radius=230, fill=navy)

# Mouse silhouette, scroll wheel, and battery gauge.
draw.rounded_rectangle((263, 136, 761, 886), radius=249, fill=white)
draw.rounded_rectangle((331, 204, 693, 818), radius=181, fill=navy_inner)
draw.rounded_rectangle((469, 267, 555, 431), radius=43, fill=mint)
draw.line((512, 204, 512, 237), fill=white, width=22)
draw.rounded_rectangle((374, 643, 650, 730), radius=36, fill=mint)
draw.rounded_rectangle((653, 666, 683, 707), radius=12, fill=mint)

image.save(ASSETS / "mercury-battery.png")
image.save(
    ASSETS / "mercury-battery.ico",
    format="ICO",
    sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)],
)
print(ASSETS / "mercury-battery.ico")
