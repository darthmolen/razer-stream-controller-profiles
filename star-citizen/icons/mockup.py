"""Draw the icon style mockup. Run: uv run --with resvg-py star-citizen/icons/mockup.py"""
import re
from pathlib import Path

import resvg_py

HERE = Path(__file__).parent
CYAN, AMBER, GREEN, RED, GREY = "#5CC8E8", "#F2A93B", "#7BD88F", "#F0594E", "#5A6570"

# label, solid (game-icons), line (tabler), group color
BUTTONS = [
    ("PING", "lorc_radar-sweep", "radar-2", CYAN),
    ("FLIGHT", "delapouite_starfighter", "plane", CYAN),
    ("GUNS", "lorc_bullets", "crosshair", RED),
    ("SCAN", "lorc_laser-precision", "scan", CYAN),
    ("MINING", "lorc_mining", "pick", AMBER),
    ("SALVAGE", "lorc_laser-sparks", "recycle", AMBER),
    ("WINGS", "delapouite_plane-wing", "arrows-diff", CYAN),
    ("RELOAD", "delapouite_machine-gun-magazine", "rotate-clockwise", GREEN),
]
STATES = [("OFF", GREY), ("MOVING", AMBER), ("OPEN", CYAN), ("FAULT", RED)]


def glyph(kind, name, color):
    text = (HERE / "src" / kind / f"{name}.svg").read_text(encoding="utf-8")
    body = re.search(r"<svg[^>]*>(.*)</svg>", text, re.S).group(1)
    if kind == "game-icons":
        body = re.sub(r'<path d="M0 0h512v512H0z"[^>]*/>', "", body)
        body = re.sub(r'fill="#[0-9a-fA-F]+"', "", body)
        return f'<g transform="translate(21 9) scale({48 / 512})" fill="{color}">{body}</g>'
    return (f'<g transform="translate(21 9) scale(2)" fill="none" stroke="{color}" '
            f'stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round">{body}</g>')


def button(x, y, kind, name, label, color):
    ink = "#8A949E" if color == GREY else "#E8EDF2"
    return (f'<g transform="translate({x} {y})"><rect width="90" height="90" fill="#0B0F14"/>'
            f'<rect y="87" width="90" height="3" fill="{color}"/>{glyph(kind, name, color)}'
            f'<text x="45" y="77" fill="{ink}" font-family="Bahnschrift, Segoe UI" font-weight="600" '
            f'font-size="13" letter-spacing="0.8" text-anchor="middle">{label}</text></g>')


def title(y, text):
    return f'<text x="10" y="{y}" fill="#C5CDD5" font-family="Segoe UI" font-size="14">{text}</text>'


out = [title(20, "A: solid")]
out += [button(10 + i * 98, 30, "game-icons", s, n, c) for i, (n, s, _, c) in enumerate(BUTTONS)]
out.append(title(150, "B: line"))
out += [button(10 + i * 98, 160, "tabler", t, n, c) for i, (n, _, t, c) in enumerate(BUTTONS)]
out.append(title(280, "Live states, using WINGS as the example (A, then B)"))
for i, (n, c) in enumerate(STATES):
    out.append(button(10 + i * 98, 290, "game-icons", "delapouite_plane-wing", n, c))
    out.append(button(402 + i * 98, 290, "tabler", "arrows-diff", n, c))
svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="796" height="390">'
       f'<rect width="796" height="390" fill="#2A3037"/>{"".join(out)}</svg>')
png = resvg_py.svg_to_bytes(svg_string=svg, zoom=2)
(HERE / "mockup.png").write_bytes(bytes(png))
