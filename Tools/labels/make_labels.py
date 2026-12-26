"""Draws Assets/Vapor/Art/VaporLabels.png: 8 store stickers, 2 columns x 4 rows of 256 x 64. Needs Pillow; the font ships with macOS."""
import os
from PIL import Image, ImageDraw, ImageFont
LABELS = [("NEW", "#FF2E63"), ("ON SALE", "#2FA84F"), ("MADE BY AGENTS", "#6C3BF5"), ("EARLY ACCESS", "#1479D9"),
          ("NOT A CLONE", "#D9480F"), ("0 PLAYERS", "#495057"), ("FREE", "#0B8A6A"), ("BEST SELLER", "#C28A00")]
S = 4
sheet = Image.new("RGBA", (512, 256), (255, 255, 255, 0))
for i, (text, colour) in enumerate(LABELS):
    cell = Image.new("RGBA", (256 * S, 64 * S), (255, 255, 255, 0)); d = ImageDraw.Draw(cell)
    size = 38 * S
    while True:
        font = ImageFont.truetype("/System/Library/Fonts/Supplemental/Arial Bold.ttf", size)
        wide = d.textlength(text, font=font)
        if wide <= 212 * S: break
        size -= 1
    d.rounded_rectangle((6 * S, 6 * S, 6 * S + wide + 30 * S, 58 * S), 12 * S, fill="white")
    d.rounded_rectangle((10 * S, 10 * S, 2 * S + wide + 30 * S, 54 * S), 9 * S, fill=colour)
    d.text((6 * S + (wide + 30 * S) / 2, 32 * S), text, font=font, fill="white", anchor="mm")
    sheet.paste(cell.resize((256, 64), Image.LANCZOS), (i % 2 * 256, i // 2 * 64))
sheet.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Vapor/Art/VaporLabels.png"))
