"""Draws every picture the tablet app uses (3x size, so it stays sharp). Needs rsvg-convert, Pillow, NumPy and SciPy.
File names tell Unity how to import them:  *_b<N>.png = stretchable, <N> px corners;  guide_* = camera outlines (traced from real photos);  bg_* = full-screen picture."""
import os, subprocess
import numpy as np
from PIL import Image, ImageFilter
from scipy.ndimage import gaussian_filter
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
K = 3


def svg(name, w, h, body, scale=K):
    p = os.path.join(OUT, name + ".png")
    s = f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{body}</svg>'
    subprocess.run(["rsvg-convert", "-w", str(int(w * scale)), "-h", str(int(h * scale)), "-o", p], input=s.encode(), check=True)
    a = np.asarray(Image.open(p).convert("RGBA")).copy()
    return p, a


def white(name, w, h, body):
    """White picture with see-through background; Unity gives it its colour."""
    p, a = svg(name, w, h, body)
    a[..., :3] = 255
    Image.fromarray(a).save(p)


for r in (16, 10, 8):                                   # rounded boxes and outlines
    s = r * 2 + 8
    white(f"box{r}_b{(r + 2) * K}", s, s, f'<rect width="{s}" height="{s}" rx="{r}" fill="#fff"/>')
    for t in (1, 2):
        white(f"line{r}_{t}_b{(r + 2) * K}", s, s,
              f'<rect x="{t/2}" y="{t/2}" width="{s-t}" height="{s-t}" rx="{r-t/2}" fill="none" stroke="#fff" stroke-width="{t}"/>')
white("circle", 32, 32, '<circle cx="16" cy="16" r="15.5" fill="#fff"/>')

S = 96 * K                                              # soft shadow
im = Image.new("L", (S, S), 0)
im.paste(255, (32 * K, 32 * K, S - 32 * K, S - 32 * K))
sh = im.filter(ImageFilter.GaussianBlur(11 * K))
Image.merge("RGBA", [Image.new("L", (S, S), 255)] * 3 + [sh]).resize((96, 96)).save(os.path.join(OUT, "shadow_b46.png"))

ln = 'fill="none" stroke="#fff" stroke-linecap="round" stroke-linejoin="round"'
white("icon_camera", 28, 28, f'<g {ln} stroke-width="2.2"><rect x="3" y="8" width="22" height="15" rx="3.5"/><path d="M10 8 L11.8 5 H16.2 L18 8"/><circle cx="14" cy="15.5" r="4"/></g>')
white("icon_down", 14, 14, f'<path d="M3 5 L7 9 L11 5" {ln} stroke-width="1.8"/>')
white("icon_basket", 30, 30, f'<path d="M4 11 H26 L23.5 25 H6.5 Z M9 11 L12.5 4.5 M21 11 L17.5 4.5 M11.5 15.5 V20.5 M15 15.5 V20.5 M18.5 15.5 V20.5" {ln} stroke-width="1.9"/>')
white("icon_washer", 30, 30, f'<path d="M7 3.5 H23 Q25 3.5 25 5.5 V24.5 Q25 26.5 23 26.5 H7 Q5 26.5 5 24.5 V5.5 Q5 3.5 7 3.5 Z M8.5 7.5 H12 M21 7.5 H21.2 M10 17.6 Q12.5 15.6 15 17.4 T20 17.2" {ln} stroke-width="1.9"/><circle cx="15" cy="17.2" r="5.7" {ln} stroke-width="1.9"/>')

white("icon_close", 24, 24, f'<path d="M6 6 L18 18 M18 6 L6 18" {ln} stroke-width="2.2"/>')
white("icon_check", 20, 20, f'<path d="M4 10.5 L8.5 15 L16 6" {ln} stroke-width="2.4"/>')
white("icon_alert", 20, 20, f'<path d="M10 4.5 V11.5 M10 15.4 V15.5" {ln} stroke-width="2.6"/>')
white("icon_flip", 28, 28, f'<path d="M7 10 A8 8 0 0 1 21.5 11 M21 18 A8 8 0 0 1 6.5 17 M21.8 6 V11.2 H16.6 M6.2 22 V16.8 H11.4" {ln} stroke-width="2.1"/>')
white("icon_photos", 28, 28, f'<g {ln} stroke-width="2.1"><rect x="4" y="5" width="20" height="18" rx="3"/><circle cx="10" cy="11" r="1.9"/><path d="M4.5 20 L11 15 L15 18 L19 13.5 L23.5 18"/></g>')
white("shutter", 76, 76, '<circle cx="38" cy="38" r="35.5" fill="none" stroke="#fff" stroke-width="4"/><circle cx="38" cy="38" r="28.5" fill="#fff"/>')

white("icon_hanger", 34, 30, f'<g transform="translate(1 1)" {ln} stroke-width="2.4"><path d="M12.6 6.2 a3.5 3.5 0 1 1 5.2 3.05 c-1.15 0.65 -1.8 1.4 -1.8 2.75"/><path d="M16 12 L3.3 20.7 c-1.7 1.2 -0.9 3.8 1.2 3.8 h23 c2.1 0 2.9 -2.6 1.2 -3.8 L16 12 Z"/></g>')
white("pill_b57", 40, 40, '<rect width="40" height="40" rx="19" fill="#fff"/>')

svg("lens", 330, 148, '''<g fill="none" stroke="#c3ceda"><circle cx="196" cy="74" r="138" opacity="0.14"/><circle cx="196" cy="74" r="110" opacity="0.22"/>
<circle cx="196" cy="74" r="84" stroke-width="12" opacity="0.13"/><circle cx="196" cy="74" r="66" stroke-width="1.5" opacity="0.5"/></g>
<circle cx="196" cy="74" r="65" fill="#aeb9c6"/>
<path d="M112 34 V20 H126 M266 20 H280 V34 M280 114 V128 H266 M126 128 H112 V114" fill="none" stroke="#eef2f6" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round"/>''')

# background: soft water-light pattern
def caustic(seed, freq, blur, table, chan):
    m = "1 0 0 0 0" if chan == 0 else "0 1 0 0 0"
    return f'''<filter id="f{seed}" x="0" y="0" width="100%" height="100%" color-interpolation-filters="sRGB">
<feTurbulence type="fractalNoise" baseFrequency="{freq}" numOctaves="2" seed="{seed}"/>
<feColorMatrix type="matrix" values="0 0 0 0 0.97  0 0 0 0 0.985  0 0 0 0 1  {m}"/>
<feComponentTransfer><feFuncA type="table" tableValues="{table}"/></feComponentTransfer><feGaussianBlur stdDeviation="{blur}"/></filter>'''
p, a = svg("bg_water", 1280, 800, f'''<defs><linearGradient id="b" x1="0" y1="0" x2="1" y2="1"><stop offset="0%" stop-color="#bfc8d2"/><stop offset="55%" stop-color="#a6b1be"/><stop offset="100%" stop-color="#8b98a7"/></linearGradient>
{caustic(21, "0.0058 0.0075", 1.6, "0 0 0 0 0 0.05 0.25 1 0.25 0.05 0 0 0 0 0", 0)}{caustic(6, "0.0085 0.011", 1.1, "0 0 0 0 0 0.03 0.2 1 0.2 0.03 0 0 0 0 0", 1)}</defs>
<rect width="1280" height="800" fill="url(#b)"/><rect width="1280" height="800" filter="url(#f21)" opacity="0.22"/><rect width="1280" height="800" filter="url(#f6)" opacity="0.13"/>
<rect width="1280" height="800" fill="#a0acba" opacity="0.2"/>''', 1.6)
# only the lines are kept, as a very light grey on white; a little fixed noise prevents visible steps between the greys
a = np.asarray(Image.open(p).convert("L").filter(ImageFilter.GaussianBlur(3))).astype(float)
lines = gaussian_filter(a, 1.5) - gaussian_filter(a, 112)
lines = np.clip(lines / lines.std(), -0.3, 3.2)
lines = (lines - lines.min()) / (lines.max() - lines.min())
v = (1 - 0.036 * lines)[..., None] * np.array([0.998, 0.9995, 1.0]) * 255
noise = np.random.default_rng(4).uniform(-0.5, 0.5, a.shape)[..., None]
Image.fromarray(np.clip(np.round(v + noise), 0, 255).astype(np.uint8)).save(p)
b = np.stack([gaussian_filter(v[..., k], 40) for k in range(3)], -1)
Image.fromarray(np.round(b).astype(np.uint8)).resize((512, 320), Image.LANCZOS).save(os.path.join(OUT, "bg_water_blurred.png"))
