"""Draw every deck page. Run: uv run --with resvg-py star-citizen/icons/pages.py"""
import re
from pathlib import Path

import resvg_py

HERE = Path(__file__).parent
RED, CYAN, AMBER, GREEN, VIOLET, WHITE = "#F0594E", "#5CC8E8", "#F2A93B", "#7BD88F", "#A78BFA", "#C9D3DC"

SCM, NAV = ("SCM", "delapouite_starfighter"), ("NAV", "lorc_ringed-planet")
MINE, SALV = ("MINING", "lorc_mining"), ("SALVAGE", "sbed_circular-saw")
TABS = [SCM, NAV, MINE, SALV]
PING = ("PING", "lorc_radar-sweep")
SCAN = ("SCAN", "delapouite_radar-cross-section")
WINGS = ("WINGS", "lorc_steelwing-emblem")
MOBI, CAMERA = ("MOBIGLAS", "delapouite_smartphone"), ("CAMERA", "delapouite_photo-camera")

# page: (color, index of the lit tab or None, buttons after the tabs)
PAGES = {
    "SCM: combat": (RED, 0, [
        ("GUNS", "lorc_bullets"), ("MISSILES", "lorc_missile-swarm"), ("GIMBAL", "delapouite_convergence-target"), PING,
        ("COUPLED", "lorc_cog-lock"), ("G-SAFE", "lorc_heavy-lightning"), WINGS, SCAN]),
    "NAV: travel": (CYAN, 1, [
        ("QUANTUM", "lorc_rocket-flight"), ("STAR MAP", "lorc_compass"), SCAN, PING,
        ("LANDING", "delapouite_control-tower"), ("GEAR", "lorc_anchor"), ("VTOL", "delapouite_rocket-thruster"), WINGS]),
    "MINING": (AMBER, 2, [
        ("LASER", "lorc_laser-blast"), ("BOOST 1", "delapouite_health-capsule"), ("BOOST 2", "delapouite_health-capsule"),
        ("BOOST 3", "delapouite_health-capsule"), ("MODULE", "lorc_microchip"),
        ("JETTISON", "delapouite_cargo-crate"), SCAN, PING]),
    "SALVAGE": (GREEN, 3, [
        ("ALL", "lorc_laser-sparks"), ("LEFT", "lorc_laser-blast"), ("RIGHT", "lorc_laser-blast"),
        ("FRACTURE", "lorc_earth-crack"), ("DISINTEG", "delapouite_melting-metal"),
        ("GIMBAL", "delapouite_convergence-target"), ("AXIS", "delapouite_expand"), PING]),
    "SHIP: systems": (VIOLET, None, [
        ("READY", "delapouite_spaceship"), ("POWER", "lorc_power-lightning"), ("SHIELDS", "lorc_energy-shield"),
        ("WEAPONS", "sbed_chaingun"), ("THRUST", "delapouite_rocket-thruster"), ("DOORS", "skoll_steel-door"),
        ("LOCK", "lorc_padlock"), ("LIGHTS", "delapouite_fog-light"), ("LANDING", "delapouite_control-tower"),
        MOBI, CAMERA, ("EXIT SEAT", "delapouite_exit-door")]),
    "ON FOOT": (WHITE, None, [
        ("PRIMARY 1", "skoll_machine-gun"), ("PRIMARY 2", "skoll_winchester-rifle"), ("SIDEARM", "skoll_glock"),
        ("GADGET", "delapouite_toolbox"), ("RELOAD", "delapouite_machine-gun-magazine"),
        ("FIRE MODE", "lorc_bullets"), ("MEDPEN", "lorc_syringe"), ("HELMET", "delapouite_astronaut-helmet"),
        ("LIGHT", "delapouite_flashlight"), ("WIPE", "delapouite_full-motorcycle-helmet"), MOBI, CAMERA]),
}


def button(x, y, label, icon, color, lit=False):
    svg = (HERE / "src" / "game-icons" / f"{icon}.svg").read_text(encoding="utf-8")
    body = re.search(r"<svg[^>]*>(.*)</svg>", svg, re.S).group(1)
    body = re.sub(r'<path d="M0 0h512v512H0z"[^>]*/>', "", body)
    body = re.sub(r'fill="#[0-9a-fA-F]+"', "", body)
    if label == "RIGHT":
        body = f'<g transform="translate(512 0) scale(-1 1)">{body}</g>'
    back, ink, mark = (color, "#0B0F14", "#0B0F14") if lit else ("#0B0F14", "#E8EDF2", color)
    size = 13 if len(label) < 9 else 12
    return (f'<g transform="translate({x} {y})"><rect width="90" height="90" fill="{back}"/>'
            f'<rect y="87" width="90" height="3" fill="{color}"/>'
            f'<g transform="translate(21 9) scale({48 / 512})" fill="{mark}">{body}</g>'
            f'<text x="45" y="77" fill="{ink}" font-family="Bahnschrift, Segoe UI" font-weight="600" '
            f'font-size="{size}" letter-spacing="0.5" text-anchor="middle">{label}</text></g>')


TAB_COLORS = [RED, CYAN, AMBER, GREEN]
out = []
for n, (name, (color, tab, rest)) in enumerate(PAGES.items()):
    ox, oy = 20 + n % 3 * 420, 20 + n // 3 * 345
    out.append(f'<text x="{ox}" y="{oy + 14}" fill="{color}" font-family="Bahnschrift, Segoe UI" '
               f'font-weight="600" font-size="17">{name}</text>')
    cells = [(*t, TAB_COLORS[i], i == tab) for i, t in enumerate(TABS)] if tab is not None else []
    cells += [(*b, color, False) for b in rest]
    assert len(cells) == 12, name
    out += [button(ox + i % 4 * 98, oy + 26 + i // 4 * 98, *c) for i, c in enumerate(cells)]
svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="1264" height="705">'
       f'<rect width="1264" height="705" fill="#2A3037"/>{"".join(out)}</svg>')
(HERE / "pages.png").write_bytes(bytes(resvg_py.svg_to_bytes(svg_string=svg, zoom=1.5)))
