# Genera los iconos 3D del plano de Murdoku (PNG transparentes) con Blender.
# En Blender:  blender -b -P tools/murdoku_icons.py
# Trabaja en una escena propia y la borra al terminar: no toca lo que haya abierto.
import bpy, math, os
from mathutils import Vector

ROOT = globals().get("ROOT") or os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "Murdoku", "Objects")
ONLY = globals().get("ONLY")  # lista de nombres para repetir solo algunos

# ---------- materiales ----------
COLORS = {
    "wood": "B97A45", "dwood": "7A4A28", "lwood": "E0B27A", "red": "D1434B", "dred": "9B2335",
    "blue": "3B82C4", "dblue": "1F4E85", "sky": "9FD3F2", "green": "3F9E57", "dgreen": "25703C",
    "yellow": "F2C14E", "gold": "E0A526", "orange": "E9803A", "purple": "7E5AB5", "pink": "E58BA5",
    "white": "F4F5F8", "grey": "A9AEBB", "dgrey": "5A6070", "black": "262A38", "teal": "2E9C93",
    "terra": "C4663F", "cream": "EFE3C6", "steel": "8C97A8", "glow": "6FF0C0",
}


def mat(name):
    key = "mk_" + name
    m = bpy.data.materials.get(key)
    if m:
        return m
    h = COLORS[name]
    rgb = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    lin = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in rgb]
    m = bpy.data.materials.new(key)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*lin, 1)
    b.inputs["Roughness"].default_value = 0.35 if name in ("gold", "steel", "sky") else 0.65
    if name in ("gold", "steel"):
        b.inputs["Metallic"].default_value = 0.45
    return m


# ---------- piezas ----------
def _finish(o, color, bevel=0.0, smooth=False):
    o.data.materials.append(mat(color))
    if bevel:
        mod = o.modifiers.new("b", "BEVEL")
        mod.width = bevel
        mod.segments = 3
        mod.limit_method = "ANGLE"
    if smooth:
        for p in o.data.polygons:
            p.use_smooth = True
    return o


def box(color, pos, size, rot=(0, 0, 0), bevel=0.04):
    x, y, z = (s / 2 for s in size)
    v = [(-x, -y, -z), (x, -y, -z), (x, y, -z), (-x, y, -z), (-x, -y, z), (x, -y, z), (x, y, z), (-x, y, z)]
    f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    me = bpy.data.meshes.new("box")
    me.from_pydata(v, [], f)
    o = bpy.data.objects.new("box", me)
    bpy.context.scene.collection.objects.link(o)
    o.location = pos
    o.rotation_euler = [math.radians(a) for a in rot]
    return _finish(o, color, min(bevel, min(size) * 0.3))


def lathe(color, pos, profile, seg=32, rot=(0, 0, 0), smooth=True, bevel=0.0):
    """Sólido de revolución: profile = [(radio, z), ...] de abajo arriba."""
    v, f = [], []
    for r, z in profile:
        for i in range(seg):
            a = 2 * math.pi * i / seg
            v.append((r * math.cos(a), r * math.sin(a), z))
    for k in range(len(profile) - 1):
        for i in range(seg):
            j = (i + 1) % seg
            f.append((k * seg + i, k * seg + j, (k + 1) * seg + j, (k + 1) * seg + i))
    f.append(tuple(range(seg))[::-1])
    f.append(tuple(range((len(profile) - 1) * seg, len(profile) * seg)))
    me = bpy.data.meshes.new("lathe")
    me.from_pydata(v, [], f)
    o = bpy.data.objects.new("lathe", me)
    bpy.context.scene.collection.objects.link(o)
    o.location = pos
    o.rotation_euler = [math.radians(a) for a in rot]
    _finish(o, color, bevel, smooth)
    if smooth:
        mod = o.modifiers.new("e", "EDGE_SPLIT")
        mod.split_angle = math.radians(45)
    return o


def cyl(color, pos, r, h, rot=(0, 0, 0), seg=32, r2=None):
    r2 = r if r2 is None else r2
    return lathe(color, pos, [(r, -h / 2), (r2, h / 2)], seg, rot)


def ball(color, pos, r, scale=(1, 1, 1)):
    n = 12
    prof = [(max(0.001, r * math.sin(math.pi * k / n)), -r * math.cos(math.pi * k / n)) for k in range(n + 1)]
    o = lathe(color, pos, prof)
    o.scale = scale
    return o


def rod(color, a, b, r):
    a, b = Vector(a), Vector(b)
    d = b - a
    o = cyl(color, (a + b) / 2, r, d.length, seg=12)
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    return o


def prism(color, pts, depth, y=0.0, bevel=0.02):
    """Polígono en el plano XZ extruido a lo largo de Y."""
    n = len(pts)
    v = [(x, y - depth / 2, z) for x, z in pts] + [(x, y + depth / 2, z) for x, z in pts]
    f = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    f += [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)]
    me = bpy.data.meshes.new("prism")
    me.from_pydata(v, [], f)
    o = bpy.data.objects.new("prism", me)
    bpy.context.scene.collection.objects.link(o)
    return _finish(o, color, bevel)


def legs(color, w, d, h, r=0.07, z0=0.0):
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(color, (sx * w / 2, sy * d / 2, z0 + h / 2), (r * 2, r * 2, h))


# ---------- objetos (frente hacia -Y, suelo en z=0) ----------
def silla():
    legs("dwood", 1.0, 1.0, 0.9)
    box("wood", (0, 0, 0.95), (1.25, 1.25, 0.16))
    for x in (-0.5, 0.5):
        box("dwood", (x, 0.52, 1.6), (0.14, 0.14, 1.3))
    for z in (1.55, 2.05):
        box("wood", (0, 0.52, z), (1.1, 0.12, 0.28))


def alfombra():
    box("dred", (0, 0, 0.03), (2.6, 1.9, 0.06))
    box("gold", (0, 0, 0.07), (2.2, 1.5, 0.04))
    box("red", (0, 0, 0.10), (1.9, 1.2, 0.04))
    box("cream", (0, 0, 0.13), (0.6, 0.6, 0.03), rot=(0, 0, 45))
    for i in range(9):
        y = -0.85 + i * 0.212
        for x in (-1.42, 1.42):
            box("cream", (x, y, 0.03), (0.24, 0.07, 0.04))


def mesa():
    legs("dwood", 1.9, 1.0, 1.1, 0.09)
    box("wood", (0, 0, 1.2), (2.3, 1.4, 0.18))
    lathe("blue", (0.35, 0, 1.29), [(0.12, 0), (0.24, 0.16), (0.12, 0.38), (0.15, 0.45)])
    ball("red", (-0.45, -0.1, 1.46), 0.18)


def planta():
    lathe("terra", (0, 0, 0), [(0.42, 0), (0.62, 0.8)], smooth=False, bevel=0.03)
    cyl("terra", (0, 0, 0.85), 0.68, 0.16)
    cyl("dwood", (0, 0, 0.94), 0.55, 0.04)
    for i in range(9):
        a = i * 2.4
        tilt = 0.25 + 0.55 * ((i % 3) / 2)
        length = 1.35 - 0.18 * (i % 3)
        d = Vector((math.cos(a) * math.sin(tilt), math.sin(a) * math.sin(tilt), math.cos(tilt)))
        c = Vector((0, 0, 0.95)) + d * length * 0.55
        leaf = ball("green" if i % 2 else "dgreen", c, length / 2, (0.34, 0.14, 1.0))
        leaf.rotation_mode = "QUATERNION"
        leaf.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d)


def pupitre():
    for x in (-0.85, 0.85):
        for y in (-0.45, 0.45):
            rod("steel", (x, y, 0), (x, y, 1.15), 0.07)
    box("lwood", (0, 0, 1.28), (2.1, 1.25, 0.14), rot=(8, 0, 0))
    box("wood", (0, 0.1, 1.0), (1.8, 0.9, 0.1))
    box("blue", (-0.35, -0.05, 1.41), (0.65, 0.75, 0.1), rot=(8, 0, 12))
    rod("yellow", (0.3, -0.35, 1.37), (0.75, 0.25, 1.46), 0.05)


def colchoneta():
    for i, c in enumerate(("blue", "dblue", "blue", "dblue")):
        box(c, (-0.99 + i * 0.66, 0, 0.18), (0.64, 1.5, 0.36), bevel=0.12)


def pizarra():
    for x in (-1.0, 1.0):
        rod("dwood", (x, 0.1, 0), (x, 0.1, 2.0), 0.08)
        box("dwood", (x, 0.1, 0.05), (0.18, 0.9, 0.1))
    box("wood", (0, 0.1, 1.45), (2.5, 0.14, 1.6))
    box("dgreen", (0, 0.0, 1.45), (2.25, 0.1, 1.36))
    for x, z, w in ((-0.4, 1.85, 1.0), (-0.1, 1.5, 1.5), (-0.55, 1.15, 0.7)):
        box("white", (x, -0.07, z), (w, 0.03, 0.07))
    box("wood", (0, -0.06, 0.62), (2.3, 0.28, 0.08))


def armario():
    box("dwood", (0, 0, 1.35), (1.7, 0.9, 2.4))
    for x in (-0.4, 0.4):
        box("wood", (x, -0.47, 1.35), (0.74, 0.08, 2.15))
    for x in (-0.1, 0.1):
        ball("gold", (x, -0.55, 1.35), 0.07)
    box("wood", (0, 0, 2.62), (1.9, 1.05, 0.18))
    for x in (-0.65, 0.65):
        box("dwood", (x, -0.3, 0.07), (0.2, 0.2, 0.16))


def camilla():
    for x in (-0.95, 0.95):
        for y in (-0.4, 0.4):
            rod("steel", (x, y, 0.2), (x, y, 0.9), 0.06)
            cyl("black", (x, y, 0.16), 0.16, 0.12, rot=(90, 0, 0))
    box("steel", (0, 0, 0.92), (2.4, 1.05, 0.14))
    box("white", (0, 0, 1.12), (2.3, 0.98, 0.26), bevel=0.1)
    box("sky", (0.4, 0, 1.17), (1.45, 1.03, 0.22), bevel=0.08)
    box("white", (-0.82, 0, 1.34), (0.5, 0.7, 0.2), bevel=0.09)


def sillon():
    for x in (-0.65, 0.65):
        for y in (-0.5, 0.5):
            box("dwood", (x, y, 0.1), (0.18, 0.18, 0.22))
    box("teal", (0, 0, 0.5), (1.7, 1.4, 0.6), bevel=0.16)
    box("teal", (0, 0.55, 1.3), (1.5, 0.42, 1.3), bevel=0.2)
    for x in (-0.82, 0.82):
        box("teal", (x, -0.05, 0.95), (0.4, 1.35, 0.55), bevel=0.18)
    box("sky", (0, -0.15, 0.87), (1.15, 1.05, 0.24), bevel=0.11)


def vitrina():
    box("white", (0, 0, 0.35), (1.8, 0.8, 0.7))
    box("sky", (0, 0.05, 1.55), (1.7, 0.7, 1.7))
    box("white", (0, 0, 2.48), (1.85, 0.85, 0.16))
    for x in (-0.85, 0, 0.85):
        box("white", (x, -0.33, 1.55), (0.1, 0.1, 1.7))
    box("white", (0, -0.32, 1.55), (1.7, 0.08, 0.08))
    for x, z, c in ((-0.55, 1.78, "red"), (-0.28, 1.78, "yellow"), (0.35, 1.78, "green"), (0.6, 1.05, "blue"), (-0.45, 1.05, "orange")):
        cyl(c, (x, -0.36, z), 0.11, 0.34)
        cyl("white", (x, -0.36, z + 0.21), 0.07, 0.1)


def monitor():
    cyl("dgrey", (0, 0, 0.06), 0.65, 0.12)
    rod("dgrey", (0, 0.1, 0.1), (0, 0.1, 0.9), 0.1)
    box("dgrey", (0, 0.05, 1.55), (2.2, 0.25, 1.45), bevel=0.1)
    box("black", (0, -0.09, 1.55), (1.95, 0.04, 1.2))
    pts = [(-0.9, 1.5), (-0.45, 1.5), (-0.28, 1.95), (-0.02, 1.1), (0.2, 1.75), (0.35, 1.5), (0.9, 1.5)]
    for a, b in zip(pts, pts[1:]):
        rod("glow", (a[0], -0.13, a[1]), (b[0], -0.13, b[1]), 0.045)


def tumbona():
    for x in (-0.55, 0.55):
        rod("dwood", (x, -1.0, 0), (x, -0.8, 0.65), 0.07)
        rod("dwood", (x, 0.4, 0), (x, 0.2, 0.65), 0.07)
        rod("wood", (x, -1.15, 0.65), (x, 0.4, 0.65), 0.09)
        rod("wood", (x, 0.3, 0.65), (x, 1.15, 1.65), 0.09)
    for i, c in enumerate(("orange", "white", "orange", "white", "orange")):
        box(c, (0, -0.95 + i * 0.3, 0.74), (1.1, 0.3, 0.1))
    for i, c in enumerate(("white", "orange", "white", "orange")):
        box(c, (0, 0.5 + i * 0.19, 0.86 + i * 0.225), (1.1, 0.3, 0.1), rot=(50, 0, 0))


def taburete():
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        rod("dwood", (0.7 * math.cos(a), 0.7 * math.sin(a), 0), (0.35 * math.cos(a), 0.35 * math.sin(a), 1.55), 0.08)
    lathe("steel", (0, 0, 0.5), [(0.58, 0), (0.58, 0.08)])
    cyl("wood", (0, 0, 1.6), 0.6, 0.18)
    lathe("red", (0, 0, 1.68), [(0.55, 0), (0.52, 0.14), (0.3, 0.2)])


def barril():
    lathe("wood", (0, 0, 0), [(0.62, 0), (0.78, 0.45), (0.84, 0.95), (0.78, 1.45), (0.62, 1.9)], seg=20, smooth=False, bevel=0.02)
    for z, r in ((0.25, 0.73), (0.62, 0.83), (1.28, 0.83), (1.65, 0.73)):
        lathe("dgrey", (0, 0, z), [(r, 0), (r, 0.12)])
    cyl("dwood", (0, 0, 1.92), 0.55, 0.05)


def ancla():
    def ring(c, cx, cz, r, th, a0, a1, n=20):
        p = [(cx + r * math.cos(a0 + (a1 - a0) * i / n), 0, cz + r * math.sin(a0 + (a1 - a0) * i / n)) for i in range(n + 1)]
        for a, b in zip(p, p[1:]):
            rod(c, a, b, th)
            ball(c, b, th)
    ring("dblue", 0, 2.35, 0.27, 0.11, 0, 2 * math.pi)
    rod("dblue", (0, 0, 0.25), (0, 0, 2.1), 0.15)
    rod("dblue", (-0.65, 0, 1.75), (0.65, 0, 1.75), 0.12)
    ring("dblue", 0, 1.15, 0.95, 0.15, math.radians(195), math.radians(345))
    for s in (-1, 1):
        prism("dblue", [(s * 1.22, 1.25), (s * 0.68, 0.85), (s * 1.12, 0.65)][::s], 0.22)


def banco():
    for x in (-0.95, 0.95):
        box("black", (x, -0.35, 0.4), (0.16, 0.16, 0.8))
        box("black", (x, 0.4, 0.95), (0.16, 0.16, 1.9))
        box("black", (x, 0.02, 0.75), (0.16, 0.95, 0.14))
    for y in (-0.33, 0.0, 0.3):
        box("wood", (0, y, 0.88), (2.4, 0.28, 0.12))
    for z in (1.35, 1.75):
        box("wood", (0, 0.31, z), (2.4, 0.12, 0.3))


def tapiz():
    rod("dwood", (-1.15, 0, 2.5), (1.15, 0, 2.5), 0.08)
    for x in (-1.2, 1.2):
        ball("gold", (x, 0, 2.5), 0.14)
    box("purple", (0, 0, 1.45), (1.9, 0.1, 2.0))
    box("gold", (0, -0.05, 1.45), (1.6, 0.06, 1.7))
    box("dred", (0, -0.08, 1.45), (1.38, 0.06, 1.48))
    box("cream", (0, -0.12, 1.45), (0.62, 0.05, 0.62), rot=(0, 45, 0))
    ball("teal", (0, -0.16, 1.45), 0.2, (1, 0.3, 1))
    for i in range(9):
        rod("gold", (-0.88 + i * 0.22, 0, 0.45), (-0.88 + i * 0.22, 0, 0.15), 0.045)


def estatua():
    box("grey", (0, 0, 0.35), (1.25, 1.25, 0.7))
    box("white", (0, 0, 0.76), (1.45, 1.45, 0.14))
    lathe("white", (0, 0, 0.8), [(0.4, 0), (0.28, 0.45), (0.5, 0.95), (0.18, 1.12), (0.16, 1.25)])
    ball("white", (0, 0, 2.28), 0.3)
    for s in (-1, 1):
        rod("white", (s * 0.45, 0, 1.72), (s * 0.62, -0.15, 1.15), 0.11)


def vasija():
    lathe("terra", (0, 0, 0), [(0.42, 0), (0.78, 0.45), (0.88, 0.95), (0.62, 1.5), (0.3, 1.8), (0.3, 2.05), (0.48, 2.2)])
    for z, r, c in ((0.72, 0.87, "black"), (1.1, 0.86, "cream"), (1.25, 0.8, "black")):
        lathe(c, (0, 0, z), [(r, 0), (r - 0.02, 0.09)])
    for s in (-1, 1):
        rod("terra", (s * 0.3, 0, 2.02), (s * 0.8, 0, 1.75), 0.08)
        rod("terra", (s * 0.8, 0, 1.75), (s * 0.68, 0, 1.38), 0.08)


def butaca():
    box("dwood", (0, 0, 0.12), (1.5, 1.2, 0.24))
    box("dred", (0, 0.02, 0.55), (1.55, 1.2, 0.65), bevel=0.14)
    box("red", (0, -0.1, 0.98), (1.15, 1.0, 0.24), bevel=0.11)
    box("red", (0, 0.52, 1.5), (1.4, 0.35, 1.25), bevel=0.17)
    cyl("red", (0, 0.52, 2.0), 0.55, 0.34, rot=(90, 0, 0))
    for x in (-0.74, 0.74):
        box("wood", (x, -0.05, 1.12), (0.28, 1.2, 0.18), bevel=0.08)
        box("dred", (x, -0.05, 0.85), (0.22, 1.1, 0.4))


def tarima():
    box("dwood", (0, 0, 0.18), (2.6, 1.7, 0.36))
    for i in range(6):
        box("lwood" if i % 2 else "wood", (-1.1 + i * 0.44, 0, 0.42), (0.43, 1.72, 0.12))
    box("wood", (0, -1.05, 0.12), (1.0, 0.4, 0.24))


def piano():
    box("black", (0, 0.35, 1.1), (2.4, 0.75, 2.0), bevel=0.08)
    box("black", (0, 0.3, 2.16), (2.55, 0.9, 0.14))
    box("black", (0, -0.25, 0.95), (2.4, 0.55, 0.18))
    box("white", (0, -0.3, 1.07), (2.15, 0.42, 0.1))
    for i in range(10):
        if i % 7 not in (2, 6):
            box("black", (-0.86 + i * 0.2, -0.2, 1.15), (0.1, 0.24, 0.09))
    for x in (-1.1, 1.1):
        box("black", (x, -0.35, 0.45), (0.18, 0.22, 0.9))
    box("cream", (0, -0.07, 1.6), (0.9, 0.05, 0.55))
    for x in (-0.18, 0.18):
        box("gold", (x, -0.05, 0.2), (0.12, 0.2, 0.08))


def espejo():
    for x in (-0.55, 0.55):
        box("dwood", (x, 0, 0.07), (0.2, 0.95, 0.14))
        rod("dwood", (x * 1.5, 0, 0.1), (x * 1.5, 0, 1.4), 0.08)
    gold = ball("gold", (0, 0, 1.55), 1.0, (0.82, 0.14, 1.18))
    ball("sky", (0, -0.09, 1.55), 1.0, (0.66, 0.08, 1.0))
    for x, z, h in ((-0.2, 1.85, 0.7), (0.02, 1.7, 0.4)):
        box("white", (x, -0.18, z), (0.09, 0.02, h), rot=(0, 35, 0))


def hamaca():
    for s in (-1, 1):
        rod("dwood", (s * 1.45, 0, 0), (s * 1.45, 0, 1.75), 0.11)
        box("dwood", (s * 1.45, 0, 0.06), (0.25, 0.95, 0.12))
    n = 12
    for i in range(n):
        x0, x1 = -1.05 + 2.1 * i / n, -1.05 + 2.1 * (i + 1) / n
        z0, z1 = (1.15 - 0.65 * (1 - (x / 1.05) ** 2) for x in (x0, x1))
        a = -math.degrees(math.atan2(z1 - z0, x1 - x0))
        box("orange" if i % 2 else "yellow", ((x0 + x1) / 2, 0, (z0 + z1) / 2),
            (math.hypot(x1 - x0, z1 - z0) + 0.03, 0.95, 0.1), rot=(0, a, 0), bevel=0.01)
    for s in (-1, 1):
        for y in (-0.45, 0, 0.45):
            rod("cream", (s * 1.45, 0, 1.65), (s * 1.05, y, 1.15), 0.03)


def manta():
    box("teal", (0, 0, 0.07), (2.4, 1.9, 0.14), bevel=0.06)
    for x in (-0.7, 0.1):
        box("cream", (x, 0, 0.15), (0.16, 1.9, 0.02))
    for y in (-0.45, 0.45):
        box("cream", (0, y, 0.16), (2.4, 0.16, 0.02))
    box("dgreen", (0.9, 0, 0.24), (0.6, 1.92, 0.2), bevel=0.09)


def arbol():
    cyl("dwood", (0, 0, 0.55), 0.24, 1.1, r2=0.18)
    for z, r, h, c in ((0.75, 1.1, 1.1, "dgreen"), (1.35, 0.88, 1.0, "green"), (1.9, 0.64, 0.9, "dgreen")):
        lathe(c, (0, 0, z), [(r, 0), (0.02, h)], seg=12, smooth=False, bevel=0.04)


def tienda():
    prism("orange", [(-1.25, 0), (1.25, 0), (0, 1.75)], 1.9)
    prism("black", [(-0.55, 0.02), (0.55, 0.02), (0, 1.05)], 0.06, y=-0.96)
    prism("yellow", [(-0.55, 0.02), (-0.12, 0.02), (0, 1.05)], 0.06, y=-1.0)
    rod("dwood", (0, -1.0, 1.7), (0, -1.0, 2.1), 0.05)
    rod("dwood", (0, 1.0, 1.7), (0, 1.0, 2.1), 0.05)


def litera():
    for x in (-1.15, 1.15):
        for y in (-0.55, 0.55):
            box("dwood", (x, y, 1.2), (0.16, 0.16, 2.4))
    for z in (0.55, 1.65):
        box("wood", (0, 0, z), (2.3, 1.2, 0.18))
        box("white", (0, 0, z + 0.18), (2.15, 1.08, 0.2), bevel=0.09)
        box("blue", (0.35, 0, z + 0.22), (1.5, 1.12, 0.18), bevel=0.07)
        box("white", (-0.75, 0, z + 0.36), (0.45, 0.7, 0.16), bevel=0.07)
    box("wood", (0.3, -0.58, 2.15), (1.6, 0.08, 0.14))
    for x in (0.65, 1.0):
        rod("lwood", (x, -0.68, 0.05), (x, -0.68, 1.8), 0.045)
    for z in (0.4, 0.8, 1.2, 1.6):
        rod("lwood", (0.65, -0.68, z), (1.0, -0.68, z), 0.04)


def asiento():
    box("dgrey", (0, 0.05, 0.3), (1.0, 0.9, 0.6))
    box("blue", (0, -0.05, 0.75), (1.5, 1.3, 0.35), bevel=0.15)
    box("blue", (0, 0.55, 1.6), (1.5, 0.36, 1.6), rot=(-8, 0, 0), bevel=0.17)
    box("white", (0, 0.4, 2.15), (0.9, 0.12, 0.45), rot=(-8, 0, 0), bevel=0.05)
    for x in (-0.86, 0.86):
        box("dblue", (x, 0.05, 1.15), (0.24, 1.15, 0.2), bevel=0.09)
        box("dgrey", (x, 0.35, 0.9), (0.14, 0.2, 0.45))


def baul():
    box("wood", (0, 0, 0.55), (2.1, 1.2, 1.1))
    cyl("wood", (0, 0, 1.1), 0.6, 2.1, rot=(0, 90, 0))
    for x in (-0.7, 0.7):
        box("black", (x, 0, 0.55), (0.22, 1.26, 1.12))
        cyl("black", (x, 0, 1.1), 0.63, 0.22, rot=(0, 90, 0))
    box("gold", (0, -0.63, 0.95), (0.36, 0.1, 0.42))
    box("black", (0, -0.69, 0.92), (0.08, 0.04, 0.16))


def lampara():
    cyl("gold", (0, 0, 0.08), 0.55, 0.16)
    rod("gold", (0, 0, 0.1), (0, 0, 1.75), 0.08)
    ball("gold", (0, 0, 0.7), 0.17)
    lathe("yellow", (0, 0, 1.55), [(0.9, 0), (0.45, 0.85)])
    lathe("gold", (0, 0, 1.55), [(0.93, 0), (0.9, 0.09)])
    ball("gold", (0, 0, 2.48), 0.11)


def capsula():
    cyl("dgrey", (0, 0, 0.15), 0.95, 0.3)
    lathe("white", (0, 0, 0.3), [(0.72, 0), (0.85, 0.35), (0.85, 1.55), (0.68, 2.05), (0.3, 2.3)])
    ball("sky", (0, -0.7, 1.35), 0.55, (0.85, 0.45, 1.3))
    for z in (0.62, 2.1):
        lathe("blue", (0, 0, z), [(0.88 if z < 1 else 0.68, 0), (0.88 if z < 1 else 0.64, 0.12)])
    ball("glow", (0, 0, 2.66), 0.12)
    rod("steel", (0, 0, 2.5), (0, 0, 2.66), 0.04)


def consola():
    box("dgrey", (0, 0.15, 0.55), (2.2, 0.9, 1.1))
    box("steel", (0, -0.1, 1.2), (2.35, 1.25, 0.16), rot=(18, 0, 0))
    for i, c in enumerate(("red", "yellow", "glow", "blue", "orange")):
        cyl(c, (-0.76 + i * 0.38, -0.42, 1.19), 0.12, 0.12, rot=(18, 0, 0))
    for x in (-0.55, 0.55):
        box("dgrey", (x, 0.45, 1.75), (1.0, 0.15, 0.7))
        box("black", (x, 0.36, 1.75), (0.85, 0.03, 0.55))
        for k, w in enumerate((0.6, 0.4, 0.5)):
            box("glow", (x - 0.38 + w / 2, 0.33, 1.92 - k * 0.17), (w, 0.02, 0.06))


def tanque():
    for x in (-0.55, 0.55):
        for y in (-0.4, 0.4):
            box("dgrey", (x, y, 0.18), (0.18, 0.18, 0.36))
    lathe("steel", (0, 0, 0.35), [(0.55, 0), (0.82, 0.18), (0.82, 1.65), (0.6, 1.95), (0.2, 2.05)])
    for z in (0.65, 1.7):
        lathe("dgrey", (0, 0, z), [(0.85, 0), (0.85, 0.12)])
    box("black", (0, -0.82, 1.2), (0.26, 0.08, 0.85))
    box("glow", (0, -0.87, 1.05), (0.17, 0.04, 0.5))
    cyl("red", (0, 0, 2.55), 0.26, 0.08)
    rod("dgrey", (0, 0, 2.35), (0, 0, 2.55), 0.07)


def trono():
    box("gold", (0, 0, 0.12), (1.9, 1.55, 0.24))
    box("gold", (0, 0.05, 0.62), (1.5, 1.2, 0.76))
    box("red", (0, -0.08, 1.08), (1.2, 1.0, 0.22), bevel=0.1)
    prism("gold", [(-0.75, 1.0), (0.75, 1.0), (0.75, 2.5), (0, 3.0), (-0.75, 2.5)], 0.28, y=0.6, bevel=0.06)
    box("red", (0, 0.42, 1.85), (1.05, 0.14, 1.25), bevel=0.06)
    ball("sky", (0, 0.42, 2.67), 0.15)
    for x in (-0.78, 0.78):
        box("gold", (x, -0.05, 1.32), (0.24, 1.2, 0.18), bevel=0.08)
        box("gold", (x, -0.5, 1.1), (0.18, 0.18, 0.4))
        ball("gold", (x, -0.62, 1.45), 0.17)
        ball("gold", (x, 0.6, 2.68), 0.18)


def armadura():
    cyl("dwood", (0, 0, 0.08), 0.8, 0.16)
    for s in (-1, 1):
        cyl("steel", (s * 0.26, 0, 0.7), 0.17, 1.05, r2=0.22)
        box("dgrey", (s * 0.26, -0.12, 0.24), (0.34, 0.56, 0.18), bevel=0.08)
        rod("steel", (s * 0.55, 0, 2.0), (s * 0.78, -0.08, 1.25), 0.15)
        ball("steel", (s * 0.56, 0, 2.02), 0.28)
    lathe("steel", (0, 0, 1.2), [(0.5, 0), (0.38, 0.22), (0.58, 0.78), (0.4, 0.95)])
    lathe("gold", (0, 0, 1.35), [(0.46, 0), (0.43, 0.13)])
    lathe("steel", (0, 0, 2.22), [(0.3, 0), (0.37, 0.18), (0.33, 0.52), (0.12, 0.68)])
    box("black", (0, -0.35, 2.53), (0.44, 0.08, 0.09))
    box("black", (0, -0.35, 2.38), (0.08, 0.08, 0.22))
    ball("red", (0, 0.08, 3.05), 0.22, (0.5, 1.2, 1))


def cofre():
    box("dwood", (0, 0, 0.45), (2.0, 1.25, 0.9))
    box("dwood", (0, 0.75, 1.45), (2.0, 0.28, 1.1), rot=(-22, 0, 0))
    for x in (-0.82, 0.82):
        box("gold", (x, 0, 0.45), (0.2, 1.3, 0.94))
        box("gold", (x, 0.74, 1.45), (0.2, 0.34, 1.12), rot=(-22, 0, 0))
    box("gold", (0, -0.64, 0.7), (0.32, 0.08, 0.36))
    for i in range(22):
        x = -0.65 + (i * 0.37) % 1.3
        y = -0.4 + (i * 0.23) % 0.75
        cyl("yellow" if i % 3 else "gold", (x, y, 0.93 + 0.012 * i), 0.17, 0.06, rot=((i * 13) % 30 - 15, (i * 29) % 30 - 15, 0))
    ball("red", (-0.2, -0.1, 1.22), 0.16)
    ball("sky", (0.35, 0.1, 1.2), 0.13)


# La ventana va tumbada sobre la pared del plano: se ve desde arriba y es 4 veces más ancha que alta.
def ventana():
    box("black", (0, 0, 0.05), (4.0, 1.0, 0.1), bevel=0.05)
    box("white", (0, 0, 0.15), (3.8, 0.8, 0.14), bevel=0.05)
    for x in (-1.22, 0, 1.22):
        box("sky", (x, 0, 0.26), (1.08, 0.56, 0.1), bevel=0.03)
        box("white", (x - 0.18, 0.02, 0.32), (0.1, 0.5, 0.02), rot=(0, 0, -35), bevel=0)
        box("white", (x + 0.04, -0.01, 0.32), (0.05, 0.38, 0.02), rot=(0, 0, -35), bevel=0)


# Vista cenital y tamaño propio: (ancho, alto) en píxeles.
TOP_VIEW = {"ventana": (256, 64)}

# El nombre del archivo es la etiqueta del objeto en minúsculas y sin acentos (ver MurdokuObject.IconName).
ITEMS = {f.__name__: f for f in (
    silla, alfombra, mesa, planta, pupitre, colchoneta, pizarra, armario, camilla, sillon, vitrina, monitor,
    tumbona, taburete, barril, ancla, banco, tapiz, estatua, vasija, butaca, tarima, piano, espejo,
    hamaca, manta, arbol, tienda, litera, asiento, baul, lampara, capsula, consola, tanque,
    trono, armadura, cofre, ventana)}


# ---------- escena y render ----------
def setup(scene):
    cam_data = bpy.data.cameras.new("mk_cam")
    cam_data.type = "ORTHO"
    cam = bpy.data.objects.new("mk_cam", cam_data)
    scene.collection.objects.link(cam)
    direction = Vector((-0.45, -1.0, 0.72)).normalized()
    cam.location = direction * 20
    cam.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    for name, energy, rot in (("mk_key", 2.6, (45, 0, -45)), ("mk_fill", 0.9, (65, 0, 55))):
        light = bpy.data.lights.new(name, "SUN")
        light.energy = energy
        light.angle = math.radians(20)
        o = bpy.data.objects.new(name, light)
        o.rotation_euler = [math.radians(a) for a in rot]
        scene.collection.objects.link(o)
    world = bpy.data.worlds.new("mk_world")
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = (1, 1, 1, 1)
    bg.inputs["Strength"].default_value = 0.5
    scene.world = world
    r = scene.render
    r.resolution_x = r.resolution_y = 256
    r.resolution_percentage = 100
    r.film_transparent = True
    r.image_settings.file_format = "PNG"
    r.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    return cam


def frame(scene, cam):
    """Centra la cámara ortográfica sobre las piezas visibles y ajusta la escala."""
    bpy.context.view_layer.update()
    inv = cam.rotation_euler.to_matrix().inverted()
    pts = []
    deps = bpy.context.evaluated_depsgraph_get()
    for o in scene.collection.objects:
        if o.type == "MESH":
            ev = o.evaluated_get(deps)
            pts += [inv @ (ev.matrix_world @ v.co) for v in ev.data.vertices]
    lo = [min(p[i] for p in pts) for i in range(3)]
    hi = [max(p[i] for p in pts) for i in range(3)]
    rot = cam.rotation_euler.to_matrix()
    cam.location = rot @ Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, hi[2] + 10))
    wide, tall = hi[0] - lo[0], hi[1] - lo[1]
    r = scene.render
    # en ORTHO la escala corresponde al lado mayor de la imagen
    cam.data.ortho_scale = max(wide, tall * r.resolution_x / r.resolution_y) * (1.0 if r.resolution_x != r.resolution_y else 1.06)


def run():
    os.makedirs(OUT, exist_ok=True)
    window = bpy.context.window
    previous = window.scene if window else bpy.context.scene
    scene = bpy.data.scenes.new("MurdokuIcons")
    if window:
        window.scene = scene
    try:
        cam = setup(scene)
        for name, build in ITEMS.items():
            if ONLY and name not in ONLY:
                continue
            build()
            width, height = TOP_VIEW.get(name, (256, 256))
            scene.render.resolution_x, scene.render.resolution_y = width, height
            direction = Vector((0, 0, 1) if name in TOP_VIEW else (-0.45, -1.0, 0.72)).normalized()
            cam.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
            frame(scene, cam)
            scene.render.filepath = os.path.join(OUT, name + ".png")
            bpy.ops.render.render(write_still=True, scene=scene.name)
            for o in [o for o in scene.collection.objects if o.type == "MESH"]:
                bpy.data.meshes.remove(o.data)
    finally:
        if window:
            window.scene = previous
        for o in list(scene.collection.objects):
            data = o.data
            bpy.data.objects.remove(o)
            if data and data.users == 0:
                (bpy.data.lights if isinstance(data, bpy.types.Light) else bpy.data.cameras).remove(data)
        world = scene.world
        bpy.data.scenes.remove(scene)
        bpy.data.worlds.remove(world)
        for m in [m for m in bpy.data.materials if m.name.startswith("mk_")]:
            bpy.data.materials.remove(m)
    print("Iconos en", OUT)


run()
