# Genera el gato y el corazón de Meowdoku con Blender:  blender -b -P tools/meowdoku_icons.py
# Reutiliza las piezas, materiales y cámara de murdoku_icons.py (sin volver a generar sus iconos).
import bpy, math, os, shutil
from mathutils import Vector

ROOT = globals().get("ROOT") or os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
_base = os.path.join(ROOT, "tools", "murdoku_icons.py")
M = {"__file__": _base, "__name__": "mk_base", "ROOT": ROOT}
exec(compile(open(_base, encoding="utf-8").read().replace("\nrun()\n", "\n"), _base, "exec"), M)
M["COLORS"].update({"cat": "F29A3F", "catdark": "C96F1F", "muzzle": "FFF1DC", "nose": "E86A8A"})
box, ball, rod, prism = M["box"], M["ball"], M["rod"], M["prism"]


def gato():
    """Cabeza de gato mirando a -Y."""
    ball("cat", (0, 0, 0), 1.0, (1.12, 0.8, 0.95))
    for s in (-1, 1):
        prism("cat", [(s * 1.05, 0.28), (s * 0.28, 0.82), (s * 0.95, 1.38)][::s], 0.34, y=0.0, bevel=0.08)
        prism("nose", [(s * 0.9, 0.58), (s * 0.54, 0.84), (s * 0.87, 1.14)][::s], 0.06, y=-0.19, bevel=0.02)
        ball("white", (s * 0.45, -0.7, 0.18), 0.26, (1, 0.45, 1.1))
        ball("black", (s * 0.43, -0.82, 0.16), 0.17, (0.85, 0.4, 1.15))
        ball("white", (s * 0.43 + 0.06, -0.9, 0.25), 0.055)
        ball("muzzle", (s * 0.2, -0.7, -0.32), 0.3, (1.1, 0.6, 0.85))
        for dz in (0.04, -0.14, -0.32):
            rod("white", (s * 0.52, -0.82, -0.26 + dz * 0.35), (s * 1.35, -0.62, -0.2 + dz), 0.022)
    ball("nose", (0, -0.93, -0.16), 0.13, (1.2, 0.6, 0.8))
    rod("black", (0, -0.9, -0.25), (0, -0.9, -0.42), 0.025)
    for s in (-1, 1):
        rod("black", (0, -0.9, -0.42), (s * 0.17, -0.87, -0.49), 0.025)
    for x, z in ((-0.26, 0.74), (0, 0.8), (0.26, 0.74)):
        rod("catdark", (x, -0.55, z - 0.12), (x * 1.1, -0.42, z + 0.1), 0.06)


def corazon():
    pts = []
    for i in range(48):
        t = 2 * math.pi * i / 48
        x = 16 * math.sin(t) ** 3
        z = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append((x / 12, z / 12))
    prism("red", pts[::-1], 0.5, bevel=0.14)


ITEMS = {"gato": (gato, Vector((0, -1.0, 0.12))), "corazon": (corazon, Vector((-0.2, -1.0, 0.15)))}


def run():
    out = os.path.join(ROOT, "Assets", "Resources", "Meowdoku")
    os.makedirs(out, exist_ok=True)
    window = bpy.context.window
    previous = window.scene if window else bpy.context.scene
    scene = bpy.data.scenes.new("MeowdokuIcons")
    if window:
        window.scene = scene
    try:
        cam = M["setup"](scene)
        for name, (build, direction) in ITEMS.items():
            build()
            direction = direction.normalized()
            cam.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
            M["frame"](scene, cam)
            scene.render.filepath = os.path.join(out, name + ".png")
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
    # la tarjeta del selector usa el mismo gato
    shutil.copyfile(os.path.join(out, "gato.png"), os.path.join(ROOT, "Assets", "Resources", "UI", "Icons", "meowdoku.png"))
    print("Iconos en", out)


run()
