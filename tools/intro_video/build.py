"""Genera index.html (composición HyperFrames) y el sonido de la intro de araucadev / versudoku.

Uso:  python build.py
      npx hyperframes render -o intro.mp4
      ffmpeg -y -i intro.mp4 -c:v libx264 -profile:v baseline -level 4.0 -bf 0 -pix_fmt yuv420p -crf 20 -c:a aac -b:a 128k -movflags +faststart ../../Assets/Resources/Intro/intro.mp4

El perfil baseline es necesario: sin él Unity avisa de marcas de tiempo erróneas.
"""
import math
import os
import shutil
import struct
import wave

HERE = os.path.dirname(os.path.abspath(__file__))
FONTS = os.path.join(HERE, "..", "..", "Assets", "Resources", "UI", "Fonts")
DURATION = 5.5

os.makedirs(os.path.join(HERE, "assets", "fonts"), exist_ok=True)
for f in ("SpaceGrotesk-Bold.ttf", "Inter-SemiBold.ttf"):
    shutil.copy(os.path.join(FONTS, f), os.path.join(HERE, "assets", "fonts", f))


def sound():
    """Campanas suaves: dos al aparecer la marca, tres al aparecer el juego."""
    rate = 44100
    data = [0.0] * int(rate * DURATION)
    notes = [(0.25, 392.0), (0.75, 587.33), (2.55, 523.25), (2.75, 659.25), (2.95, 783.99), (3.85, 1046.5)]
    for start, freq in notes:
        first = int(start * rate)
        for i in range(int(1.4 * rate)):
            if first + i >= len(data):
                break
            t = i / rate
            env = min(1.0, t / 0.008) * math.exp(-t * 3.6)
            data[first + i] += 0.2 * env * (math.sin(2 * math.pi * freq * t) + 0.25 * math.sin(4 * math.pi * freq * t))
    for i in range(int(0.3 * rate)):  # sin chasquido al final
        data[-1 - i] *= i / (0.3 * rate)
    with wave.open(os.path.join(HERE, "assets", "chime.wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, v)) * 32767)) for v in data))


def araucaria():
    """Araucaria: tronco recto y pisos de ramas curvadas hacia arriba, copa en paraguas."""
    parts = ['<path class="trunk" d="M186 430 L194 92 L206 92 L214 430 Z"/>']
    # (altura de nacimiento, medio ancho)
    for y, w in ((300, 150), (240, 172), (182, 150), (132, 112), (96, 64)):
        branch = []
        for s in (-1, 1):
            ex, ey = 200 + s * w, y - 46
            branch.append(f'<path d="M200 {y} C {200 + s * w * 0.45} {y + 22}, {200 + s * w * 0.85} {y + 8}, {ex} {ey}"/>')
            branch.append(f'<circle cx="{ex}" cy="{ey}" r="19"/>')
        parts.append('<g class="tier">' + "".join(branch) + "</g>")
    parts.append('<circle class="top" cx="200" cy="76" r="24"/>')
    return '<svg id="tree" viewBox="0 0 400 440" width="520" height="572">' + "".join(parts) + "</svg>"


def board():
    cells = []
    for r in range(9):
        for c in range(9):
            v = (r * 3 + r // 3 + c) % 9 + 1  # solución válida de sudoku
            shown = (r * 5 + c * 7 + r * c) % 9 < 4
            cls = "cell"
            if c in (2, 5):
                cls += " br"
            if r in (2, 5):
                cls += " bb"
            if r // 3 == 1 and c // 3 == 1:
                cls += " mid"
            text = f'<span class="digit{" alt" if (r + c) % 4 == 0 else ""}">{v}</span>' if shown else ""
            cells.append(f'<div class="{cls}">{text}</div>')
    return '<div id="board">' + "".join(cells) + "</div>"


HTML = """<!doctype html>
<html lang="es">
<head>
<meta charset="UTF-8" />
<meta name="viewport" content="width=1080, height=1920" />
<script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
<style>
  @font-face { font-family: "Display"; src: url("assets/fonts/SpaceGrotesk-Bold.ttf"); }
  @font-face { font-family: "Body"; src: url("assets/fonts/Inter-SemiBold.ttf"); }
  * { margin: 0; padding: 0; box-sizing: border-box; }
  html, body { width: 1080px; height: 1920px; overflow: hidden; background: #10231C; }
  #root { position: relative; width: 100%; height: 100%; overflow: hidden; background: #10231C; }
  .scene { position: absolute; inset: 0; display: flex; flex-direction: column; align-items: center; justify-content: center; }
  #tree path { fill: none; stroke: #5FD39A; stroke-width: 17; stroke-linecap: round; }
  #tree path.trunk { fill: #E9F6EF; stroke: none; }
  #tree circle { fill: #5FD39A; }
  #company { margin-top: 56px; font: 124px "Display"; color: #F4FBF7; letter-spacing: -0.02em; }
  #presents { margin-top: 20px; font: 40px "Body"; color: #8FB8A6; letter-spacing: 0.42em; text-indent: 0.42em; }
  #wipe { position: absolute; left: 540px; top: 960px; width: 100px; height: 100px; margin: -50px; border-radius: 50%; background: #F7F7FB; }
  #board { display: grid; grid-template-columns: repeat(9, 90px); grid-auto-rows: 90px; border: 7px solid #1B1F3B; border-radius: 22px; overflow: hidden; background: #fff; box-shadow: 0 34px 80px rgba(67, 56, 202, 0.22); }
  .cell { border-right: 2px solid #C7CCE8; border-bottom: 2px solid #C7CCE8; display: flex; align-items: center; justify-content: center; font: 52px "Display"; color: #1B1F3B; }
  .cell.br { border-right: 6px solid #1B1F3B; }
  .cell.bb { border-bottom: 6px solid #1B1F3B; }
  .cell.mid { background: #EEF0FF; }
  .digit { display: inline-block; }
  .digit.alt { color: #4F46E5; }
  #game { margin-top: 90px; font: 156px "Display"; color: #1B1F3B; letter-spacing: -0.035em; }
  #line { margin-top: 18px; width: 300px; height: 16px; border-radius: 8px; background: #4F46E5; }
</style>
</head>
<body>
<div id="root" data-composition-id="main" data-start="0" data-duration="__DURATION__" data-width="1080" data-height="1920">
  <div id="brand-scene" class="clip" data-start="0" data-duration="2.7" data-track-index="0">
    <div class="scene" id="brand">
      __TREE__
      <div id="company">araucadev</div>
      <div id="presents">PRESENTA</div>
    </div>
  </div>
  <div id="game-scene" class="clip" data-start="2.2" data-duration="3.3" data-track-index="1">
    <div id="wipe"></div>
    <div class="scene">
      __BOARD__
      <div id="game">versudoku</div>
      <div id="line"></div>
    </div>
  </div>
  <audio id="chime" src="assets/chime.wav" data-start="0" data-duration="__DURATION__" data-track-index="2"></audio>
</div>
<script>
  const tl = gsap.timeline({ paused: true });
  tl.fromTo("#tree .trunk", { scaleY: 0, svgOrigin: "200 430" }, { scaleY: 1, duration: 0.5, ease: "power2.out" }, 0.1);
  tl.fromTo("#tree .tier", { scale: 0, svgOrigin: (i) => "200 " + [300, 240, 182, 132, 96][i] }, { scale: 1, duration: 0.45, stagger: 0.09, ease: "back.out(1.6)" }, 0.3);
  tl.fromTo("#tree .top", { scale: 0, svgOrigin: "200 76" }, { scale: 1, duration: 0.3, ease: "back.out(2)" }, 0.8);
  tl.fromTo("#company", { opacity: 0, y: 60 }, { opacity: 1, y: 0, duration: 0.5, ease: "power3.out" }, 0.65);
  tl.fromTo("#presents", { opacity: 0 }, { opacity: 1, duration: 0.4 }, 1.15);
  tl.to("#brand", { opacity: 0, scale: 0.92, duration: 0.35, ease: "power2.in" }, 2.05);
  tl.fromTo("#wipe", { scale: 0 }, { scale: 24, duration: 0.5, ease: "power2.in" }, 2.2);
  tl.fromTo("#board", { opacity: 0, scale: 0.85 }, { opacity: 1, scale: 1, duration: 0.45, ease: "back.out(1.4)" }, 2.65);
  tl.fromTo(".digit", { opacity: 0, scale: 0 }, { opacity: 1, scale: 1, duration: 0.25, stagger: { amount: 0.85, from: "start" }, ease: "back.out(2.5)" }, 2.9);
  tl.fromTo("#game", { opacity: 0, y: 70 }, { opacity: 1, y: 0, duration: 0.5, ease: "power3.out" }, 3.8);
  tl.fromTo("#line", { scaleX: 0 }, { scaleX: 1, duration: 0.45, ease: "power3.out" }, 4.1);
  window.__timelines = window.__timelines || {};
  window.__timelines["main"] = tl;
  tl.seek(0);
</script>
</body>
</html>
"""

sound()
out = HTML.replace("__DURATION__", str(DURATION)).replace("__TREE__", araucaria()).replace("__BOARD__", board())
with open(os.path.join(HERE, "index.html"), "w", encoding="utf-8", newline="\n") as f:
    f.write(out)
print("ok")
