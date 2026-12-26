"""Tiny SVG drawing kit shared by all icons.

Icons are drawn in a loose ~128 unit space. The renderer measures each one and
rescales it to fill its cell, so @S@ (the outline width) is substituted late to
keep the outline the same thickness on every icon.
"""
import math
import re

INK = "#1B1430"
RED, ORANGE, YELLOW, GREEN = "#FF4757", "#FF8A2B", "#FFD02E", "#3FD05F"
TEAL, BLUE, PURPLE, PINK = "#22D3C5", "#3A9BFF", "#9A5BFF", "#FF6FB5"
WHITE, STEEL, BROWN, SKIN = "#FFFFFF", "#B9C6E4", "#B5703C", "#FFD3A8"
_n = 0


def _num(tag):
    global _n
    _n += 1
    return f"{tag}{_n}"


def darker(hexcol, k=0.76):
    """Shadow tone: darker, and pushed slightly towards violet."""
    r, g, b = (int(hexcol[i:i + 2], 16) for i in (1, 3, 5))
    ink = (0x3A, 0x18, 0x78)
    return "#%02X%02X%02X" % tuple(round(c * k + i * (1 - k)) for c, i in zip((r, g, b), ink))


def _shape(el, fill, shade, rot, outline):
    """Fill + lower-right shadow (light always comes from the top left) + outline."""
    t = f' transform="rotate({rot[0]} {rot[1]} {rot[2]})"' if rot else ""
    out = ""
    if shade:
        a = math.radians(-rot[0]) if rot else 0
        dx = -shade * (math.cos(a) - math.sin(a))
        dy = -shade * (math.sin(a) + math.cos(a))
        cid = _num("c")
        out += (f'<clipPath id="{cid}">{el}</clipPath><g clip-path="url(#{cid})">'
                f'<g fill="{darker(fill)}">{el}</g>'
                f'<g fill="{fill}" transform="translate({dx:.2f} {dy:.2f})">{el}</g></g>')
    else:
        out += f'<g fill="{fill}">{el}</g>'
    if outline:
        out += f'<g fill="none" stroke="{INK}" stroke-width="@S@">{el}</g>'
    return f"<g{t}>{out}</g>"


def p(d, fill, shade=6, rot=None, o=True):
    return _shape(f'<path d="{d}"/>', fill, shade, rot, o)


def r(x, y, w, h, rad, fill, shade=6, rot=None, o=True):
    return _shape(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rad}"/>', fill, shade, rot, o)


def e(cx, cy, rx, ry, fill, shade=6, rot=None, o=True):
    return _shape(f'<ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="{ry}"/>', fill, shade, rot, o)


def c(cx, cy, rad, fill, shade=6, o=True):
    return e(cx, cy, rad, rad, fill, shade, None, o)


def poly(pts, fill, shade=6, o=True):
    return p("M" + " L".join(f"{x:.2f} {y:.2f}" for x, y in pts) + "Z", fill, shade, None, o)


def line(d, col=INK, w="@S@"):
    """Plain stroke. Default width is the outline width."""
    return f'<path d="{d}" fill="none" stroke="{col}" stroke-width="{w}"/>'


def tube(d, col, w):
    """Coloured stroke with the standard outline on both sides."""
    return line(d, INK, f"@S+{w}@") + line(d, col, w)


def dot(cx, cy, rad, col=INK):
    return f'<circle cx="{cx}" cy="{cy}" r="{rad}" fill="{col}"/>'


def flat(d, col):
    return f'<path d="{d}" fill="{col}"/>'


def clip(d, body):
    """Body clipped to path d (for stripes and patterns inside a shape)."""
    cid = _num("k")
    return f'<clipPath id="{cid}"><path d="{d}"/></clipPath><g clip-path="url(#{cid})">{body}</g>'


def turn(deg, body, cx=64, cy=64):
    return f'<g transform="rotate({deg} {cx} {cy})">{body}</g>'


def eye(cx, cy, rad=7):
    return dot(cx, cy, rad) + dot(cx - rad * .3, cy - rad * .35, rad * .36, "#FFFFFF")


def tired_eye(cx, cy, rad, white, lid, pupil=0.42):
    """Round eye with the upper lid half closed: the house expression."""
    return (c(cx, cy, rad, white, 0) + dot(cx, cy + rad * .3, rad * pupil)
            + flat(f"M{cx-rad} {cy}A{rad} {rad} 0 0 1 {cx+rad} {cy}Z", lid)
            + line(f"M{cx-rad} {cy}A{rad} {rad} 0 0 1 {cx+rad} {cy}Z"))


def shine(d, w=5):
    return line(d, "#FFFFFF", w)


def star(cx, cy, ro, ri, n=5, a0=-90):
    return [(cx + (ro if i % 2 == 0 else ri) * math.cos(math.radians(a0 + i * 180 / n)),
             cy + (ro if i % 2 == 0 else ri) * math.sin(math.radians(a0 + i * 180 / n)))
            for i in range(2 * n)]


def finish(body, scale, tx, ty, stroke, px, box):
    def sub(m):
        return f"{stroke * (2 if m.group(1) else 1) / scale + float(m.group(1) or 0):.3f}"
    body = re.sub(r"@S(?:\+([\d.]+))?@", sub, body)
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{px}" height="{px}" viewBox="0 0 {box} {box}">'
            f'<g stroke-linejoin="round" stroke-linecap="round" '
            f'transform="translate({tx:.3f} {ty:.3f}) scale({scale:.4f})">{body}</g></svg>')
