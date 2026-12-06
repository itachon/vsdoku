"""Genera el avatar 3D modular del perfil y lo exporta a Unity.

    blender -b -P tools/avatar_3d.py

Cada variante es un objeto "Parte_indice" (los índices siguen a AvatarParts en Profile.cs),
todos sobre el mismo esqueleto, con la animación "Idle". El juego activa los que tocan y
pinta los materiales por su nombre. Z arriba, el personaje mira a -Y, altura 2 m.
"""
import math
import os
import random

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

try:
    HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    HERE = r"E:\vsdoku\vsdoku\tools"
OUT = os.path.join(HERE, "..", "Assets", "Resources", "Avatar3D", "avatar.fbx")

# ---------------------------------------------------------------- escena propia
SCENE = "VSDokuAvatar"
old = bpy.data.scenes.get(SCENE)
if old:
    for o in list(old.collection.all_objects):
        bpy.data.objects.remove(o, do_unlink=True)
    scene = old
else:
    scene = bpy.data.scenes.new(SCENE)
bpy.context.window.scene = scene
for coll in (bpy.data.meshes, bpy.data.armatures, bpy.data.actions, bpy.data.materials):
    for d in list(coll):
        if d.users == 0:
            coll.remove(d)

# ---------------------------------------------------------------- materiales
COLORS = {
    "Skin": "#F7CBA4", "Hair": "#3D2A1E", "Brow": "#2E2019", "Iris": "#5A3A24", "Pupil": "#120C0A",
    "EyeWhite": "#FBFAF8", "Glint": "#FFFFFF", "Lash": "#241713", "Lip": "#C9706A", "MouthDark": "#571C22",
    "Teeth": "#FFFDF8", "Outfit": "#4F6BED", "OutfitDark": "#3B52BE", "Pants": "#33405C", "Shoe": "#262A36",
    "Sole": "#ECEEF2", "Frame": "#232734", "Lens": "#1A1F2B", "Cheek": "#F09A8C",
    "PantsDark": "#262F47", "ShoeDark": "#181B24", "Trim": "#F4F4F6", "Hat": "#D9485F", "HatDark": "#A93447",
    "Glove": "#D9485F", "Bag": "#F08C2E", "BagDark": "#B8661B", "Gold": "#F2C531", "Print": "#F4F4F6",
}


def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def material(name):
    m = bpy.data.materials.get(name)
    if not m:
        m = bpy.data.materials.new(name)
    h = COLORS[name].lstrip("#")
    rgb = [srgb_to_linear(int(h[i:i + 2], 16) / 255) for i in (0, 2, 4)]
    m.diffuse_color = (*rgb, 1)
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*rgb, 1)
    bsdf.inputs["Roughness"].default_value = 0.25 if name in ("EyeWhite", "Iris", "Pupil", "Frame", "Lens") else 0.6
    if name == "Glint":
        bsdf.inputs["Emission Color"].default_value = (1, 1, 1, 1)
        bsdf.inputs["Emission Strength"].default_value = 1.0
    return m


# ---------------------------------------------------------------- mallas básicas
def new_object(name, verts, faces, mat, smooth=True):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(material(mat))
    for p in me.polygons:
        p.use_smooth = smooth
    o = bpy.data.objects.new(name, me)
    scene.collection.objects.link(o)
    return o


def grid_faces(rows, cols, closed=True):
    faces = []
    for r in range(rows - 1):
        for c in range(cols if closed else cols - 1):
            a, b = r * cols + c, r * cols + (c + 1) % cols
            faces.append((a, b, b + cols, a + cols))
    return faces


def loft(name, rings, mat, seg=24, caps=True):
    """rings: [(centro, rx, ry)] apilados a lo largo del recorrido."""
    verts = []
    for i, (c, rx, ry) in enumerate(rings):
        c = Vector(c)
        d = (Vector(rings[min(i + 1, len(rings) - 1)][0]) - Vector(rings[max(i - 1, 0)][0])).normalized()
        side = Vector((1, 0, 0))
        side = (side - d * side.dot(d)).normalized()
        front = d.cross(side).normalized()
        for s in range(seg):
            a = 2 * math.pi * s / seg
            verts.append(c + side * (math.cos(a) * rx) + front * (math.sin(a) * ry))
    faces = grid_faces(len(rings), seg)
    if caps:
        faces.append(tuple(range(seg))[::-1])
        faces.append(tuple(range((len(rings) - 1) * seg, len(rings) * seg)))
    return new_object(name, verts, faces, mat)


def tube(name, points, radii, mat, seg=10):
    """Trazo redondeado por una lista de puntos (cejas, labios, monturas, mechones)."""
    pts = [Vector(p) for p in points]
    if isinstance(radii, (int, float)):
        radii = [radii] * len(pts)
    rings = []
    first = (pts[0] - pts[1]).normalized()
    last = (pts[-1] - pts[-2]).normalized()
    rings.append((pts[0] + first * radii[0] * 0.8, radii[0] * 0.35, radii[0] * 0.35))
    rings += [(p, r, r) for p, r in zip(pts, radii)]
    rings.append((pts[-1] + last * radii[-1] * 0.8, radii[-1] * 0.35, radii[-1] * 0.35))
    verts = []
    prev_side = None
    for i, (c, r, _) in enumerate(rings):
        d = (rings[min(i + 1, len(rings) - 1)][0] - rings[max(i - 1, 0)][0]).normalized()
        ref = prev_side or (Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0)))
        side = (ref - d * ref.dot(d)).normalized()
        prev_side = side
        other = d.cross(side)
        for s in range(seg):
            a = 2 * math.pi * s / seg
            verts.append(c + (side * math.cos(a) + other * math.sin(a)) * r)
    faces = grid_faces(len(rings), seg)
    faces.append(tuple(range(seg))[::-1])
    faces.append(tuple(range((len(rings) - 1) * seg, len(rings) * seg)))
    return new_object(name, verts, faces, mat)


def blob(name, center, radius, mat, scale=(1, 1, 1), rot=(0, 0, 0), sub=3):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=radius)
    m = Matrix.LocRotScale(Vector(center), Euler(rot), Vector(scale))
    bmesh.ops.transform(bm, matrix=m, verts=bm.verts)
    verts = [v.co.copy() for v in bm.verts]
    bm.verts.index_update()
    faces = [tuple(v.index for v in f.verts) for f in bm.faces]
    bm.free()
    return new_object(name, verts, faces, mat)


def apply_modifiers(o):
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    old_me = o.data
    o.modifiers.clear()
    o.data = me
    bpy.data.meshes.remove(old_me)


def join(name, objs):
    """Une objetos en el primero, conservando materiales y grupos de vértices."""
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    objs[0].name = name
    objs[0].data.name = name
    return objs[0]


def sculpt(objs, voxel=0.012, smooth=8, faces=3500):
    """Funde piezas en una sola superficie suave (pelo, barba): aspecto de figura moldeada."""
    o = join("tmp", objs)
    mod = o.modifiers.new("remesh", "REMESH")
    mod.mode = "VOXEL"
    mod.voxel_size = voxel
    sm = o.modifiers.new("smooth", "SMOOTH")
    sm.iterations = smooth
    sm.factor = 0.6
    apply_modifiers(o)
    count = len(o.data.polygons) * 2
    if count > faces:
        dec = o.modifiers.new("dec", "DECIMATE")
        dec.ratio = faces / count
        apply_modifiers(o)
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def spow(v, e):
    return math.copysign(abs(v) ** e, v)


# ---------------------------------------------------------------- cabeza
HZ, TOP, DEPTH, WIDTH = 1.52, 0.38, 0.31, 0.335
# ancho, mentón (alto inferior), potencia del perfil inferior, afinado hacia la barbilla
FACES = [
    (1.00, 0.360, 2.3, 0.14),   # ovalada
    (1.06, 0.335, 2.1, 0.02),   # redonda
    (1.01, 0.350, 3.4, 0.04),   # cuadrada
    (0.93, 0.415, 2.4, 0.12),   # alargada
    (1.03, 0.370, 2.0, 0.34),   # corazón
]


def head_dims(z, face):
    """Semiancho y semifondo de la sección de la cabeza a la altura z."""
    wide, chin, power, taper = FACES[face]
    d = z - HZ
    zn = max(-1.0, min(1.0, d / (TOP if d >= 0 else chin)))
    p = 2.25 if d >= 0 else power
    r = max(0.0, 1 - abs(zn) ** p) ** (1 / p)
    low = max(0.0, -zn)
    return WIDTH * wide * r * (1 - taper * low * low), DEPTH * r * (1 - 0.06 * low * low)


def head_point(th, zn, face=0, grow=0.0):
    """th: giro (0 = frente, +90 = +X); zn: altura normalizada -1..1."""
    chin = FACES[face][1]
    z = HZ + zn * (TOP if zn >= 0 else chin)
    w, d = head_dims(z, face)
    e = 2 / 2.2
    p = Vector((w * spow(math.sin(th), e), -d * spow(math.cos(th), e), z))
    if grow:
        n = Vector((p.x / WIDTH ** 2, p.y / DEPTH ** 2, (p.z - HZ) / TOP ** 2)).normalized()
        p += n * grow
    return p


def front_y(x, z, lift=0.0):
    """Superficie frontal de la cara (la más saliente de las cinco formas), adelantada 'lift'."""
    best = 0.0
    for f in range(len(FACES)):
        w, d = head_dims(z, f)
        if w <= abs(x):
            continue
        q = 2.2
        best = min(best, -d * (1 - (abs(x) / w) ** q) ** (1 / q))
    return best - lift


def on_face(x, z, lift=0.0):
    return Vector((x, front_y(x, z, lift), z))


def make_head(i):
    rows, cols = 46, 64
    verts = []
    for r in range(rows):
        zn = -math.cos(math.pi * r / (rows - 1))
        for c in range(cols):
            verts.append(head_point(2 * math.pi * c / cols, zn, i))
    return new_object(f"Face_{i}", verts, grid_faces(rows, cols), "Skin")


# ---------------------------------------------------------------- ojos y cara
EYE_X, EYE_Z = 0.122, 1.508
# semiancho, semialto, radio del iris
EYES = [(0.060, 0.064, 0.041), (0.070, 0.082, 0.052), (0.073, 0.047, 0.036),
        (0.043, 0.046, 0.031), (0.062, 0.0, 0.0), (0.063, 0.050, 0.038)]


def eye_frame(s):
    """Centro del ojo sobre la cara y orientación de la superficie."""
    c = on_face(s * EYE_X, EYE_Z)
    tilt_z = math.atan2(front_y(s * (EYE_X + 0.01), EYE_Z) - front_y(s * (EYE_X - 0.01), EYE_Z), 0.02 * s) * s
    return c, tilt_z


def disc_on_face(name, cx, cz, rx, rz, lift, bulge, mat, clip=None, seg=32, rings=6):
    """Casquete abombado pegado a la cara; clip(z) recorta (párpado)."""
    verts = [on_face(cx, cz if clip is None else min(cz, clip), lift + bulge)]
    for r in range(1, rings + 1):
        t = r / rings
        for s in range(seg):
            a = 2 * math.pi * s / seg
            x, z = cx + math.cos(a) * rx * t, cz + math.sin(a) * rz * t
            if clip is not None:
                z = min(z, clip)
            verts.append(on_face(x, z, lift + bulge * (1 - t * t)))
    faces = [(0, 1 + s, 1 + (s + 1) % seg) for s in range(seg)]
    for r in range(rings - 1):
        a, b = 1 + r * seg, 1 + (r + 1) * seg
        faces += [(a + s, b + s, b + (s + 1) % seg, a + (s + 1) % seg) for s in range(seg)]
    return new_object(name, verts, faces, mat)


def make_eyes(i):
    rx, rz, ri = EYES[i]
    parts, lashes = [], []
    for s in (-1, 1):
        x = s * EYE_X
        if i == 4:  # sonrientes: arco cerrado
            pts = [on_face(x + rx * math.cos(a), EYE_Z - 0.018 + 0.05 * math.sin(a), 0.014)
                   for a in [math.pi * k / 10 for k in range(11)]]
            parts.append(tube("e", pts, [0.008] + [0.012] * 9 + [0.008], "Lash"))
            lashes.append(tube("l", [pts[0] if s > 0 else pts[-1], on_face(x + s * (rx + 0.03), EYE_Z + 0.012, 0.012)],
                               [0.007, 0.002], "Lash", 6))
            continue
        clip = EYE_Z + rz * 0.2 if i == 5 else None
        parts.append(disc_on_face("e", x, EYE_Z, rx, rz, 0.004, 0.016, "EyeWhite", clip))
        iz = EYE_Z - (0.006 if i == 5 else 0.002)
        ix = x - s * 0.004
        parts.append(disc_on_face("e", ix, iz, ri, ri * 1.05, 0.0225, 0.004, "Iris", clip))
        parts.append(disc_on_face("e", ix, iz, ri * 0.58, ri * 0.62, 0.0275, 0.002, "Pupil", clip))
        gz = min(iz + ri * 0.38, (clip or 9) - 0.008)
        parts.append(disc_on_face("e", ix + ri * 0.34, gz, ri * 0.25, ri * 0.25, 0.031, 0.001, "Glint", None, 12, 2))
        parts.append(disc_on_face("e", ix - ri * 0.38, iz - ri * 0.4, ri * 0.11, ri * 0.11, 0.0305, 0.001, "Glint", None, 8, 2))
        # línea del párpado superior
        angles = [math.pi * (0.04 + 0.92 * k / 12) for k in range(13)]
        top = [on_face(x + (rx + 0.002) * math.cos(a),
                       min(EYE_Z + (rz + 0.002) * math.sin(a), (clip or 9) + 0.002), 0.017) for a in angles]
        parts.append(tube("e", top, [0.004] + [0.0075] * 11 + [0.004], "Lash", 8))
        # pestañas (solo mujer)
        base_a = 0.14 if s > 0 else math.pi - 0.14
        for k, off in enumerate((0.0, 0.34)):
            a = base_a + s * off
            p0 = on_face(x + rx * math.cos(a), min(EYE_Z + rz * math.sin(a), clip or 9), 0.019)
            p1 = on_face(x + (rx + 0.028) * math.cos(a), min(EYE_Z + (rz + 0.03) * math.sin(a), (clip or 9) + 0.022), 0.024)
            lashes.append(tube("l", [p0, p0.lerp(p1, 0.5) + Vector((0, -0.004, 0.004)), p1], [0.006, 0.0045, 0.0015], "Lash", 6))
    return join(f"Eyes_{i}", parts), join(f"Lash_{i}", lashes)


# interior, medio, exterior (x, z), grosor
BROWS = [((0.056, 1.598), (0.120, 1.628), (0.188, 1.603), 0.0105),
         ((0.056, 1.610), (0.120, 1.612), (0.190, 1.610), 0.0115),
         ((0.052, 1.602), (0.118, 1.624), (0.192, 1.606), 0.0180),
         ((0.058, 1.592), (0.135, 1.650), (0.188, 1.607), 0.0095),
         ((0.050, 1.588), (0.118, 1.616), (0.190, 1.632), 0.0140)]


def bezier(a, b, c, n=12):
    return [tuple((1 - t) ** 2 * a[k] + 2 * (1 - t) * t * (2 * b[k] - (a[k] + c[k]) / 2) + t * t * c[k] for k in range(2))
            for t in [i / n for i in range(n + 1)]]


def face_curve(name, a, b, c, radii, mat, lift=0.008, n=12):
    pts = [on_face(x, z, lift) for x, z in bezier(a, b, c, n)]
    r = [radii[min(len(radii) - 1, int(i / n * len(radii)))] for i in range(n + 1)]
    return tube(name, pts, r, mat, 8)


def make_brows(i):
    a, b, c, r = BROWS[i]
    parts = []
    for s in (-1, 1):
        pts = [on_face(s * x, z, 0.012) for x, z in bezier(a, b, c)]
        radii = [r * (0.75 + 0.35 * math.sin(math.pi * k / 12)) * (1 - 0.3 * k / 12) for k in range(13)]
        parts.append(tube("b", pts, radii, "Brow", 8))
    return join(f"Brows_{i}", parts)


def make_nose(i):
    z = 1.435
    y = front_y(0, z)
    if i == 0:  # pequeña
        parts = [blob("n", (0, y + 0.006, z), 0.027, "Skin", (1.1, 0.9, 0.85))]
    elif i == 1:  # redonda
        parts = [blob("n", (0, y - 0.002, z - 0.006), 0.044, "Skin", (1.1, 0.95, 0.95))]
    elif i == 2:  # recta
        parts = [tube("n", [on_face(0, 1.500, -0.002), on_face(0, 1.462, 0.018), Vector((0, y - 0.030, z - 0.006))],
                      [0.012, 0.018, 0.026], "Skin", 14)]
    elif i == 3:  # ancha
        parts = [blob("n", (0, y + 0.004, z - 0.004), 0.034, "Skin", (1.2, 0.95, 0.85))]
        parts += [blob("n", (s * 0.038, y + 0.014, z - 0.012), 0.022, "Skin", (1.1, 0.9, 0.85)) for s in (-1, 1)]
    else:  # respingada
        parts = [tube("n", [on_face(0, 1.482, -0.004), Vector((0, y - 0.016, z)), Vector((0, y - 0.034, z + 0.008))],
                      [0.010, 0.018, 0.022], "Skin", 14)]
    return join(f"Nose_{i}", parts)


def mouth_patch(name, top_fn, bot_fn, half, lift, mat, n=24, rows=6, bulge=0.0):
    """Relleno entre dos curvas z(x) sobre la cara."""
    verts = []
    for r in range(rows):
        t = r / (rows - 1)
        for k in range(n + 1):
            u = -1 + 2 * k / n
            x = u * half
            z = bot_fn(u) + (top_fn(u) - bot_fn(u)) * t
            verts.append(on_face(x, z, lift + bulge * math.sin(math.pi * t) * (1 - u * u)))
    return new_object(name, verts, grid_faces(rows, n + 1, closed=False), mat)


def make_mouth(i):
    z = 1.345
    parts = []
    if i == 0:  # sonrisa
        parts.append(face_curve("m", (-0.078, z + 0.016), (0, z - 0.030), (0.078, z + 0.016),
                                [0.006, 0.009, 0.0105, 0.0105, 0.009, 0.006], "Lip", 0.006, 18))
    elif i == 1:  # risa
        top = lambda u: z + 0.016 - 0.006 * (1 - u * u)
        bot = lambda u: z + 0.016 - 0.082 * max(0.0, 1 - u * u) ** 0.75
        parts.append(mouth_patch("m", top, bot, 0.088, 0.004, "MouthDark"))
        parts.append(mouth_patch("m", lambda u: top(u) - 0.001, lambda u: top(u) - 0.022 * (1 - u * u), 0.083, 0.008, "Teeth"))
        parts.append(mouth_patch("m", lambda u: bot(u / 1.6) + 0.030 * (1 - u * u), lambda u: bot(u / 1.6) + 0.004, 0.055, 0.008, "Lip"))
        rim = [on_face(u * 0.088, bot(u), 0.007) for u in [-1 + k / 10 for k in range(21)]]
        parts.append(tube("m", rim, 0.0065, "Lip", 8))
        parts.append(tube("m", [on_face(u * 0.088, top(u), 0.008) for u in [-1 + k / 10 for k in range(21)]], 0.0065, "Lip", 8))
    elif i == 2:  # seria
        parts.append(face_curve("m", (-0.058, z), (0, z + 0.002), (0.058, z), [0.006, 0.0095, 0.0095, 0.006], "Lip"))
    elif i == 3:  # labios
        upper_top = lambda u: z + 0.030 * (1 - u * u) - 0.008 * math.exp(-(u * 4) ** 2)
        mid = lambda u: z - 0.003 * (1 - u * u)
        parts.append(mouth_patch("m", upper_top, mid, 0.068, 0.003, "Lip", bulge=0.012))
        parts.append(mouth_patch("m", mid, lambda u: z - 0.040 * (1 - u * u), 0.068, 0.003, "Lip", bulge=0.016))
        parts.append(tube("m", [on_face(u * 0.066, mid(u), 0.011) for u in [-1 + k / 10 for k in range(21)]], 0.0028, "MouthDark", 6))
    elif i == 4:  # ladeada
        parts.append(face_curve("m", (-0.062, z - 0.004), (0.014, z - 0.020), (0.074, z + 0.028),
                                [0.006, 0.0095, 0.0105, 0.007], "Lip", 0.006, 18))
    else:  # sorpresa
        parts.append(disc_on_face("m", 0, z - 0.008, 0.036, 0.044, 0.003, 0.002, "MouthDark"))
        ring = [on_face(0.036 * math.cos(a), z - 0.008 + 0.044 * math.sin(a), 0.007)
                for a in [2 * math.pi * k / 28 for k in range(29)]]
        parts.append(tube("m", ring, 0.0095, "Lip", 8))
    return join(f"Mouth_{i}", parts)


def make_cheeks():
    return join("Cheeks_0", [disc_on_face("c", s * 0.19, 1.425, 0.050, 0.030, 0.0015, 0.001, "Cheek") for s in (-1, 1)])


def make_ears(i):
    size = [1.0, 0.76, 1.34, 1.18, 1.0][i]
    out = 0.034 if i == 3 else 0.006
    parts = []
    for s in (-1, 1):
        x = s * (head_dims(1.49, 0)[0] + out)
        yaw = -s * (0.65 if i == 3 else 0.25)
        center = Vector((x, 0.015, 1.485))
        if i == 4:  # puntiagudas
            path = [center + Vector((-s * 0.012, 0, -0.045)), center + Vector((s * 0.012, 0, 0.0)),
                    center + Vector((s * 0.055, 0.012, 0.065)), center + Vector((s * 0.10, 0.025, 0.135))]
            parts.append(tube("r", path, [0.030, 0.050, 0.027, 0.004], "Skin", 14))
        else:
            parts.append(blob("r", center, 0.07 * size, "Skin", (0.55, 0.48, 1.05), (0, 0, yaw)))
        ring = [center + Vector((s * 0.030 * size + s * 0.012 * math.cos(a), -0.030 * size - 0.002 + 0.018 * math.cos(a) * size,
                                 0.040 * size * math.sin(a))) for a in [math.pi * (-0.55 + 1.2 * k / 10) for k in range(11)]]
        parts.append(tube("r", ring, 0.009 * size, "Skin", 8))
    return join(f"Ears_{i}", parts)


# ---------------------------------------------------------------- pelo
def hairline(th, front, side, back):
    """Altura normalizada del nacimiento del pelo según el giro (0 = frente)."""
    a = abs((th + math.pi) % (2 * math.pi) - math.pi)
    keys = [(0.0, front), (0.55, front - 0.03), (0.95, front - 0.18), (1.25, side), (1.75, side), (2.3, back), (math.pi, back)]
    for (a0, v0), (a1, v1) in zip(keys, keys[1:]):
        if a <= a1:
            t = (a - a0) / (a1 - a0)
            t = t * t * (3 - 2 * t)
            return v0 + (v1 - v0) * t
    return back


def hair_shell(line, thick, name="h", cols=72, rows=22, sweep=0.0):
    """Casquete cerrado desde la coronilla hasta la línea del pelo."""
    verts = []
    for layer in (0, 1):
        for r in range(rows):
            t = r / (rows - 1)
            for c in range(cols):
                th = 2 * math.pi * c / cols
                low = line(th)
                zn = math.cos(t * math.acos(max(-1.0, min(1.0, low))))
                if layer == 0:
                    extra = sweep * max(0.0, math.sin(th * 0.9 + 0.7)) * math.sin(math.pi * min(1.0, t * 1.1))
                    g = thick * (1 - 0.55 * t ** 6) + extra
                    verts.append(head_point(th, zn, 1, g))
                else:
                    verts.append(head_point(th, zn, 3, -0.015))
    n = rows * cols
    faces = grid_faces(rows, cols) + [tuple(v + n for v in f)[::-1] for f in grid_faces(rows, cols)]
    for c in range(cols):
        a, b = (rows - 1) * cols + c, (rows - 1) * cols + (c + 1) % cols
        faces.append((a, b, b + n, a + n))
    return new_object(name, verts, faces, "Hair")


def lock(points, radii, steps=6):
    """Mechón: recorrido suavizado (Catmull-Rom) por los puntos dados."""
    p = [Vector(v) for v in points]
    ext = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]
    path, rad = [], []
    for i in range(len(p) - 1):
        a, b, c, d = ext[i:i + 4]
        for k in range(steps):
            t = k / steps
            path.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
            rad.append(radii[i] + (radii[i + 1] - radii[i]) * t)
    path.append(p[-1])
    rad.append(radii[-1])
    return tube("h", path, rad, "Hair", 12)


def curtain(bottom, flare, thick=0.052):
    """Caída del pelo largo: mechones desde la coronilla por los lados y la espalda."""
    parts = []
    n = 17
    for k in range(n):
        th = math.radians(78 + (282 - 78) * k / (n - 1))
        top = head_point(th, 0.55, 1, 0.015)
        mid = head_point(th, -0.05, 1, 0.045)
        d = Vector((mid.x, mid.y, 0)).normalized()
        low = Vector((mid.x * 0.98, mid.y * 0.95, (mid.z + bottom) / 2)) + d * flare * 0.5
        end = Vector((mid.x * 0.90, mid.y * 0.84, bottom)) + d * flare
        parts.append(lock([top, mid, low, end], [thick * 0.8, thick, thick * 1.12, thick * 0.92]))
    return parts


def make_hair(i):
    rnd = random.Random(11 + i)
    if i == 0:  # corto
        parts = [hair_shell(lambda th: hairline(th, 0.56, 0.20, -0.36), 0.036, sweep=0.012)]
        for k in range(4):
            th = -0.62 + k * 0.36
            parts.append(lock([head_point(th, 0.88, 1, 0.012), head_point(th + 0.16, 0.74, 1, 0.034), head_point(th + 0.36, 0.58, 1, 0.020)],
                              [0.062, 0.058, 0.016]))
        o = sculpt(parts, 0.010, 10)
    elif i == 1:  # de lado
        parts = [hair_shell(lambda th: hairline(th, 0.60, 0.12, -0.38) - 0.12 * math.exp(-((th - 0.75) ** 2) * 3) if th < math.pi
                            else hairline(th, 0.60, 0.12, -0.38), 0.040)]
        for k in range(5):  # mechones peinados de la raya hacia el otro lado
            zn = 0.60 + k * 0.062
            parts.append(lock([head_point(-0.95, zn, 1, 0.022), head_point(-0.25, zn + 0.07, 1, 0.050 - k * 0.004),
                               head_point(0.45, zn + 0.01, 1, 0.052 - k * 0.004), head_point(1.10, zn - 0.24, 1, 0.022)],
                              [0.024, 0.046, 0.044, 0.014]))
        o = sculpt(parts, 0.010, 9)
    elif i == 2:  # rizado
        line = lambda th: hairline(th, 0.55, 0.02, -0.40)
        parts = [hair_shell(line, 0.055)]
        golden = math.pi * (3 - math.sqrt(5))
        for k in range(230):
            zn = 1 - 2 * (k + 0.5) / 230
            th = (k * golden) % (2 * math.pi)
            if zn < line(th) + 0.03:
                continue
            parts.append(blob("h", head_point(th, zn, 1, 0.072 + rnd.uniform(-0.012, 0.018)), rnd.uniform(0.052, 0.068), "Hair", sub=2))
        o = sculpt(parts, 0.011, 2, 7000)
    elif i in (3, 4):  # melena / largo
        parts = [hair_shell(lambda th: hairline(th, 0.54, -0.05, -0.50), 0.045, sweep=0.018)]
        parts += curtain(1.24, 0.035) if i == 3 else curtain(0.90, 0.02)
        end = 1.27 if i == 3 else 1.02
        for s in (-1, 1):  # mechones que enmarcan la cara
            parts.append(lock([head_point(s * 0.20, 0.78, 1, 0.030), head_point(s * 0.95, 0.42, 1, 0.038),
                               head_point(s * 1.28, -0.12, 1, 0.045), Vector((s * 0.31, -0.10, end))],
                              [0.040, 0.050, 0.044, 0.018]))
        o = sculpt(parts, 0.012, 7, 6000)
    elif i == 5:  # coleta
        parts = [hair_shell(lambda th: hairline(th, 0.58, 0.14, -0.34), 0.036, sweep=0.012)]
        base = head_point(math.pi * 0.86, 0.52, 1, 0.03)
        parts.append(blob("h", base, 0.07, "Hair"))
        parts.append(lock([base, base + Vector((0.07, 0.11, 0.02)), base + Vector((0.14, 0.14, -0.14)),
                           base + Vector((0.17, 0.09, -0.36)), base + Vector((0.14, 0.06, -0.50))],
                          [0.060, 0.095, 0.092, 0.055, 0.012]))
        o = sculpt(parts, 0.011, 6, 4500)
        band = [base + Vector((0.035, 0.055, 0.012)) + Vector((0.062 * math.cos(a), -0.033 * math.cos(a), 0.062 * math.sin(a)))
                for a in [2 * math.pi * k / 20 for k in range(21)]]
        o = join("tmp", [o, tube("band", band, 0.016, "Outfit", 8)])
    else:  # moño
        parts = [hair_shell(lambda th: hairline(th, 0.58, 0.14, -0.34), 0.034, sweep=0.010)]
        top = Vector((0, 0.08, HZ + TOP + 0.085))
        parts.append(blob("h", top, 0.125, "Hair", (1.05, 1.0, 0.92)))
        swirl = [top + Vector((r * math.cos(a), r * math.sin(a), h)) for a, r, h in
                 [(j * 0.55, 0.125 - j * 0.0045, -0.045 + j * 0.0065) for j in range(22)]]
        parts.append(lock(swirl, [0.026] * 22, 3))
        o = sculpt(parts, 0.009, 4, 5000)
    o.name = o.data.name = f"Hair_{i}"
    return o


# ---------------------------------------------------------------- barba y lentes
def mustache(thick=1.0):
    parts = []
    for s in (-1, 1):
        pts = [on_face(s * 0.004, 1.392, 0.020), on_face(s * 0.050, 1.386, 0.018), on_face(s * 0.100, 1.358, 0.008)]
        parts.append(tube("w", pts, [0.021 * thick, 0.018 * thick, 0.004], "Hair", 10))
    return parts


def jaw_shell(top_fn, thick, spread, face):
    cols, rows = 48, 18
    verts = []
    for layer in (0, 1):
        for r in range(rows):
            t = r / (rows - 1)
            for c in range(cols):
                th = -spread + 2 * spread * c / (cols - 1)
                top = top_fn(th)
                zn = top + (-1.0 - top) * t
                edge = min(1.0, min(c, cols - 1 - c) / 5) * min(1.0, 0.25 + r / 4)
                verts.append(head_point(th, zn, face, thick * edge if layer == 0 else -0.015))
    n = rows * cols
    base = grid_faces(rows, cols, closed=False)
    faces = base + [tuple(v + n for v in f)[::-1] for f in base]
    border = ([c for c in range(cols)] + [r * cols + cols - 1 for r in range(1, rows)]
              + [(rows - 1) * cols + c for c in range(cols - 2, -1, -1)] + [r * cols for r in range(rows - 2, 0, -1)])
    for a, b in zip(border, border[1:] + border[:1]):
        faces.append((a, b, b + n, a + n))
    return new_object("w", verts, faces, "Hair")


def make_beard(i, face):
    top = lambda th: -0.60 + 0.38 * min(1.0, abs(th) / 1.2) ** 2 - (0.05 if abs(th) < 0.42 else 0.0)
    if i == 1:  # bigote
        o = join("tmp", mustache(1.15))
    elif i == 2:  # perilla
        goatee = jaw_shell(lambda th: -0.70 + 0.06 * (th / 0.42) ** 2, 0.026, 0.42, face)
        o = join("tmp", [goatee] + mustache(0.9))
    elif i == 3:  # corta
        o = join("tmp", [jaw_shell(top, 0.017, 1.32, face)] + mustache(0.8))
    else:  # completa
        parts = [jaw_shell(top, 0.034, 1.36, face)]
        for k in range(9):
            th = -0.8 + 0.2 * k
            parts.append(blob("w", head_point(th, -0.91, face, 0.008), 0.043, "Hair", sub=2))
        shell = sculpt(parts, 0.010, 4, 3500)
        o = join("tmp", [shell] + mustache(1.2))
    o.name = o.data.name = f"Beard_{i}_{face}"
    return o


def make_glasses(i):
    parts = []
    y = front_y(EYE_X, EYE_Z) - 0.060
    z = EYE_Z - 0.004

    def rim(cx):
        pts = []
        for k in range(41):
            a = 2 * math.pi * k / 40
            if i == 1:
                x, dz = 0.088 * math.cos(a), 0.088 * math.sin(a)
            else:
                e = 0.5 if i == 2 else 0.65
                x, dz = 0.096 * spow(math.cos(a), e), 0.068 * spow(math.sin(a), e)
            pts.append(Vector((cx + x, y + 0.9 * x * x * (1 if cx * x > 0 else 0.2), z + dz)))
        return pts

    for s in (-1, 1):
        cx = s * (EYE_X + 0.006)
        pts = rim(cx)
        parts.append(tube("g", pts, 0.0085 if i == 1 else 0.0105, "Frame", 8))
        if i == 3:
            center = Vector((cx, y - 0.008, z))
            verts = [center] + [p.lerp(center, 0.02) for p in pts[:-1]]
            faces = [(0, 1 + k, 1 + (k + 1) % 40) for k in range(40)]
            parts.append(new_object("g", verts, faces, "Lens"))
            parts.append(tube("g", [Vector((cx - 0.045, y - 0.012, z + 0.018)), Vector((cx - 0.01, y - 0.012, z + 0.038))],
                              0.006, "Glint", 6))
        # patilla hacia la oreja
        x_out = s * (EYE_X + 0.10)
        parts.append(tube("g", [Vector((x_out, y + 0.02, z + 0.02)), Vector((s * 0.33, -0.16, z + 0.018)),
                                Vector((s * 0.352, 0.01, z + 0.006)), Vector((s * 0.342, 0.07, z - 0.04))],
                          0.0075, "Frame", 8))
    parts.append(tube("g", [Vector((-0.036, y, z + 0.022)), Vector((0, y - 0.012, z + 0.040)), Vector((0.036, y, z + 0.022))],
                      0.0075, "Frame", 8))
    return join(f"Glasses_{i}", parts)


# ---------------------------------------------------------------- cuerpo
def weight(o, fn):
    """fn(co) -> {hueso: peso}"""
    groups = {}
    for v in o.data.vertices:
        for bone, w in fn(v.co).items():
            if w <= 0:
                continue
            g = groups.get(bone) or o.vertex_groups.get(bone) or o.vertex_groups.new(name=bone)
            groups[bone] = g
            g.add([v.index], w, "REPLACE")
    return o


def rigid(o, bone):
    return weight(o, lambda co: {bone: 1.0})


def ramp(v, a, b):
    t = max(0.0, min(1.0, (v - a) / (b - a)))
    return t * t * (3 - 2 * t)


def torso_weights(co):
    chest = ramp(co.z, 0.80, 0.96)
    spine = ramp(co.z, 0.66, 0.78) * (1 - chest)
    return {"chest": chest, "spine": spine, "hips": max(0.0, 1 - chest - spine)}


SHOULDER_Z, ELBOW_Z, WRIST_Z = 1.035, 0.82, 0.62


def arm_points(s, shoulder, hip):
    out = max(shoulder, hip)
    return (Vector((s * (shoulder - 0.045), 0.012, SHOULDER_Z)),
            Vector((s * (shoulder + (out - shoulder) * 0.5 + 0.045), 0.012, ELBOW_Z)),
            Vector((s * (out + 0.085), -0.004, WRIST_Z)))


# hombros, pecho, cintura, cadera, fondo, brazo, pierna
BUILDS = {
    0: [(0.220, 0.185, 0.160, 0.175, 0.125, 0.052, 0.078),   # delgada
        (0.248, 0.215, 0.188, 0.200, 0.145, 0.062, 0.092),   # media
        (0.285, 0.265, 0.268, 0.255, 0.200, 0.078, 0.112),   # robusta
        (0.300, 0.250, 0.185, 0.200, 0.158, 0.078, 0.098)],  # atlética
    1: [(0.192, 0.165, 0.128, 0.185, 0.118, 0.045, 0.076),
        (0.215, 0.192, 0.152, 0.218, 0.138, 0.055, 0.092),
        (0.255, 0.245, 0.232, 0.272, 0.192, 0.072, 0.114),
        (0.240, 0.202, 0.150, 0.218, 0.140, 0.062, 0.096)],
}
# esqueleto de referencia (complexión media); las demás desplazan los brazos poco
RIG_SHOULDER, RIG_HIP = 0.232, 0.209


CY = 0.012          # eje del torso
TOPS, BOTTOMS, SHOES, GLOVES, BACKS = 6, 4, 3, 3, 4   # gloves y back: el 0 es «nada»
SIDES = ((1, "L"), (-1, "R"))


def dims(sex, build):
    return BUILDS[sex][build]


def neck_radius(sex, build):
    return (0.066 if sex == 1 else 0.082) + {0: -0.008, 1: 0.0, 2: 0.016, 3: 0.012}[build]


def pants_weights(co):
    side = "leg.L" if co.x > 0 else "leg.R"
    f = ramp(co.z, 0.46, 0.60)
    return {"hips": f, side: 1 - f}


def arm_weights(side):
    def fn(co):
        f = 1 - ramp(co.z, ELBOW_Z - 0.04, ELBOW_Z + 0.04)
        return {"forearm." + side: f, "arm." + side: 1 - f}
    return fn


def torso_rings(sex, build, grow=0.0):
    """(z, semiancho, semifondo) del torso vestido."""
    shoulder, chest, waist, hip, depth, _, _ = dims(sex, build)
    neck = neck_radius(sex, build)
    bust = depth * (1.10 if sex == 1 else 1.0)
    rings = [(0.645, hip * 0.985, depth), (0.66, hip * 1.015, depth * 1.03), (0.72, (hip + waist) / 2, depth * 0.94),
             (0.79, waist, depth * 0.90), (0.88, (waist + chest) / 2 + 0.006, depth * 0.97), (0.95, chest, bust),
             (1.01, (chest + shoulder) / 2, depth * 0.96), (1.055, shoulder * 0.90, depth * 0.84),
             (1.09, shoulder * 0.66, depth * 0.68), (1.115, neck * 1.55, neck * 1.45), (1.126, neck * 1.12, neck * 1.08)]
    return [(z, w + grow, d + grow) for z, w, d in rings]


def torso_at(rings, z):
    z = max(rings[0][0], min(rings[-1][0], z))
    for (z0, w0, d0), (z1, w1, d1) in zip(rings, rings[1:]):
        if z <= z1:
            t = (z - z0) / (z1 - z0)
            return w0 + (w1 - w0) * t, d0 + (d1 - d0) * t
    return rings[-1][1], rings[-1][2]


def torso_front(rings, x, z, lift=0.006, back=False):
    w, d = torso_at(rings, z)
    u = min(0.97, abs(x) / w)
    y = d * math.sqrt(1 - u * u) + lift
    return Vector((x, CY + y if back else CY - y, z))


def torso(rings, mat, zmax=9.0, seg=30):
    return weight(loft("p", [((0, CY, z), w, d) for z, w, d in rings if z <= zmax], mat, seg, caps=False), torso_weights)


def ring_tube(rx, ry, z, radius, mat, bone="chest", cy=CY, dip=0.0, seg=24):
    pts = []
    for k in range(seg + 1):
        a = 2 * math.pi * k / seg
        front = max(0.0, -math.sin(a))
        pts.append(Vector((rx * math.cos(a), cy + ry * math.sin(a), z - dip * front ** 4)))
    return rigid(tube("p", pts, radius, mat, 6), bone)


def cylindrical_uv(o):
    """Coordenadas en reposo para los estampados: u = recorrido alrededor del cuerpo, v = altura."""
    me = o.data
    uv = me.uv_layers[0] if me.uv_layers else me.uv_layers.new(name="UVMap")
    for loop in me.loops:
        co = me.vertices[loop.vertex_index].co
        uv.data[loop.index].uv = (math.atan2(co.x, -(co.y - CY)) * 0.22, co.z)
    return o


# ---- cuerpo desnudo: cuello, brazos, manos y piernas (la ropa va aparte)
def make_body(sex, build):
    shoulder, chest, waist, hip, depth, arm, leg = dims(sex, build)
    neck = neck_radius(sex, build)
    parts = []
    n = loft("p", [((0, CY, 1.04), neck * 1.2, neck * 1.1), ((0, CY, 1.12), neck, neck * 0.95),
                   ((0, CY, 1.26), neck, neck * 0.95)], "Skin", 20)
    parts.append(weight(n, lambda co: {"neck": ramp(co.z, 1.08, 1.16), "chest": 1 - ramp(co.z, 1.08, 1.16)}))

    for s, side in SIDES:
        a, b, c = arm_points(s, shoulder, hip)
        skin = loft("p", [(a + Vector((-s * 0.022, 0, 0.030)), arm * 0.40, arm * 0.40), (a, arm * 0.96, arm * 0.96),
                          (a.lerp(b, 0.35), arm * 0.93, arm * 0.93), (a.lerp(b, 0.7), arm * 0.84, arm * 0.84),
                          (b, arm * 0.78, arm * 0.78), (b.lerp(c, 0.5), arm * 0.70, arm * 0.70), (c, arm * 0.56, arm * 0.56)],
                    "Skin", 16)
        parts.append(weight(skin, arm_weights(side)))
        hand = arm * 0.92
        d = (c - b).normalized()
        parts.append(rigid(blob("h", c + d * hand * 0.85, hand, "Skin", (0.78, 0.66, 1.12), (0, -s * 0.25, 0)), "forearm." + side))
        parts.append(rigid(tube("h", [c + d * hand * 0.35 + Vector((-s * 0.008, -hand * 0.45, 0)),
                                      c + d * hand * 1.05 + Vector((-s * 0.020, -hand * 0.82, 0))],
                                [hand * 0.34, hand * 0.28], "Skin", 8), "forearm." + side))
        x = s * hip * 0.52
        limb = loft("p", [((x * 0.96, CY, 0.62), leg * 0.82, leg * 0.82), ((x, CY, 0.46), leg * 0.72, leg * 0.72),
                          ((x * 1.03, CY, 0.30), leg * 0.60, leg * 0.60), ((x * 1.06, CY, 0.115), leg * 0.48, leg * 0.48),
                          ((x * 1.06, CY, 0.07), leg * 0.44, leg * 0.44)], "Skin", 14)
        parts.append(weight(limb, pants_weights))
    return join(f"Body_{sex}_{build}", parts)


# ---- prendas superiores
def sleeves(sex, build, long, grow=1.0, cuff="OutfitDark"):
    shoulder, _, _, hip, _, arm, _ = dims(sex, build)
    parts = []
    for s, side in SIDES:
        a, b, c = arm_points(s, shoulder, hip)
        rings = [(a + Vector((-s * 0.030, 0, 0.042)), arm * 0.30, arm * 0.34),
                 (a + Vector((-s * 0.014, 0, 0.030)), arm * 0.98 * grow, arm * 1.04 * grow),
                 (a, arm * 1.28 * grow, arm * 1.30 * grow), (a.lerp(b, 0.35), arm * 1.24 * grow, arm * 1.24 * grow)]
        if long:
            rings += [(a.lerp(b, 0.75), arm * 1.12 * grow, arm * 1.12 * grow), (b, arm * 1.08 * grow, arm * 1.08 * grow),
                      (b.lerp(c, 0.5), arm * 0.98 * grow, arm * 0.98 * grow), (b.lerp(c, 0.88), arm * 0.86 * grow, arm * 0.86 * grow)]
            parts.append(weight(loft("p", rings, "Outfit", 16), arm_weights(side)))
            end = loft("p", [(b.lerp(c, 0.84), arm * 0.90 * grow, arm * 0.90 * grow), (b.lerp(c, 0.97), arm * 0.74, arm * 0.74)], cuff, 16)
            parts.append(rigid(end, "forearm." + side))
        else:
            rings += [(a.lerp(b, 0.68), arm * 1.14 * grow, arm * 1.14 * grow), (a.lerp(b, 0.72), arm * 1.00, arm * 1.00)]
            parts.append(rigid(loft("p", rings, "Outfit", 16), "arm." + side))
    return parts


def surface_strip(rings, pts, radius, mat, lift=0.006, back=False):
    path = [torso_front(rings, x, z, lift, back) for x, z in pts]
    return weight(tube("p", path, radius, mat, 6), torso_weights)


def number_patch(rings, text, z, size, lift):
    curve = bpy.data.curves.new("num", "FONT")
    curve.body = text
    curve.size = size
    curve.align_x = "CENTER"
    curve.align_y = "CENTER"
    curve.offset = size * 0.018   # trazo grueso
    o = bpy.data.objects.new("num", curve)
    scene.collection.objects.link(o)
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.curves.remove(curve)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    for _ in range(2):  # subdividir para que se amolde al torso
        bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=1, use_grid_fill=True)
        bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.verts.index_update()
    verts = [torso_front(rings, v.co.x, z + v.co.y, lift) for v in bm.verts]
    faces = [tuple(v.index for v in f.verts) for f in bm.faces]
    bm.free()
    bpy.data.meshes.remove(me)
    return weight(new_object("p", verts, faces, "Print", smooth=False), torso_weights)


def make_top(i, sex, build):
    """0 camiseta, 1 manga larga, 2 sudadera, 3 chaqueta, 4 deportiva, 5 tirantes."""
    shoulder, chest, waist, hip, depth, arm, _ = dims(sex, build)
    neck = neck_radius(sex, build)
    female = sex == 1
    grow = {2: 0.016, 3: 0.012}.get(i, 0.0)
    rings = torso_rings(sex, build, grow)
    vee = 0.0 if female else 0.055
    parts = []

    if i == 5:  # tirantes: hombros al aire
        under = torso_rings(sex, build, -0.006)
        parts.append(torso(under, "Skin"))
        cut = 0.985
        w, d = torso_at(rings, cut)
        low = [r for r in rings if r[0] < cut] + [(cut, w, d)]
        parts.append(torso(low, "Outfit"))
        parts.append(ring_tube(w, d, cut, 0.010, "OutfitDark", dip=0.02))
        for s in (-1, 1):
            x = s * shoulder * 0.46
            front = [torso_front(rings, x, z, 0.004) for z in (0.975, 1.02, 1.06, 1.09)]
            back = [torso_front(rings, x, z, 0.004, True) for z in (1.09, 1.06, 1.02, 0.975)]
            parts.append(weight(tube("p", front + back, 0.017, "Outfit", 8), torso_weights))
    else:
        parts.append(torso(rings, "Outfit"))
        parts += sleeves(sex, build, long=i in (1, 2, 3), grow={2: 1.12, 3: 1.08}.get(i, 1.0))
        if i in (0, 4):
            parts.append(ring_tube(neck * 1.16, neck * 1.12, 1.125, 0.016, "Print" if i == 4 else "OutfitDark", dip=vee))
        elif i == 1:
            parts.append(ring_tube(neck * 1.14, neck * 1.10, 1.128, 0.020, "OutfitDark"))

    if i == 2:  # sudadera: capucha, bolsillo, cordones y pretina
        parts.append(ring_tube(neck * 1.42, neck * 1.36, 1.122, 0.032, "Outfit", dip=0.045))
        hood = blob("p", (0, CY + depth * 0.82, 1.055), 0.10, "OutfitDark", (1.35, 0.75, 1.0))
        parts.append(rigid(hood, "chest"))
        pocket = [(-0.62, 0.70), (-0.44, 0.80), (0.0, 0.80), (0.44, 0.80), (0.62, 0.70)]
        parts.append(surface_strip(rings, [(x * waist, z) for x, z in pocket], 0.009, "OutfitDark", 0.004))
        for s in (-1, 1):
            parts.append(surface_strip(rings, [(s * 0.030, 1.07), (s * 0.040, 1.00), (s * 0.044, 0.92)], 0.007, "Trim", 0.014))
        w, d = torso_at(rings, 0.662)
        parts.append(ring_tube(w * 0.99, d * 0.99, 0.662, 0.020, "OutfitDark", "hips", seg=30))
    elif i == 3:  # chaqueta: camiseta clara debajo, cremallera, solapas y bolsillos
        panel = [torso_front(rings, 0.0, z, 0.002) for z in (0.93, 1.00, 1.06, 1.11)]
        parts.append(weight(tube("p", panel, [0.008, 0.040, 0.052, 0.045], "Trim", 10), torso_weights))
        parts.append(surface_strip(rings, [(0.0, z) for z in (0.655, 0.72, 0.79, 0.86, 0.93)], 0.006, "Frame", 0.006))
        for s in (-1, 1):
            parts.append(surface_strip(rings, [(s * 0.012, 0.93), (s * 0.055, 1.01), (s * 0.080, 1.07), (s * 0.070, 1.11)],
                                       0.018, "OutfitDark", 0.008))
            parts.append(surface_strip(rings, [(s * waist * 0.45, 0.75), (s * waist * 0.75, 0.76)], 0.008, "OutfitDark", 0.004))
        w, d = torso_at(rings, 0.662)
        parts.append(ring_tube(w * 0.99, d * 0.99, 0.662, 0.016, "OutfitDark", "hips", seg=30))
    elif i == 4:  # deportiva con el 77 y franjas
        parts.append(number_patch(rings, "77", 0.885, 0.155, 0.012 + (0.006 if female else 0.0)))
        for z in (0.690, 0.720):
            w, d = torso_at(rings, z)
            parts.append(ring_tube(w + 0.001, d + 0.001, z, 0.007, "Print", "hips", seg=30))

    return cylindrical_uv(join(f"Top_{i}_{sex}_{build}", parts))


# ---- prendas inferiores
def make_bottom(i, sex, build):
    """0 pantalón, 1 short, 2 falda, 3 buzo deportivo."""
    shoulder, chest, waist, hip, depth, arm, leg = dims(sex, build)
    pelvis = loft("p", [((0, CY, 0.52), hip * 0.66, depth * 0.62), ((0, CY, 0.58), hip * 0.97, depth * 0.95),
                        ((0, CY, 0.67), hip * 0.95, depth * 0.97)], "Pants", 30)
    parts = []
    if i == 2:  # falda
        rings = [(0.668, hip * 0.97, depth * 0.99), (0.60, hip * 1.08, depth * 1.10), (0.50, hip * 1.22, depth * 1.26),
                 (0.40, hip * 1.34, depth * 1.40)]
        skirt = loft("p", [((0, CY, z), w, d) for z, w, d in rings], "Pants", 36, caps=False)

        def skirt_weights(co):
            f = 0.45 * (1 - ramp(co.z, 0.40, 0.62))
            return {"hips": 1 - f, ("leg.L" if co.x > 0 else "leg.R"): f}

        parts.append(weight(skirt, skirt_weights))
        parts.append(ring_tube(hip * 1.34, depth * 1.40, 0.40, 0.011, "PantsDark", "hips", seg=36))
        parts.append(ring_tube(hip * 0.97, depth * 0.99, 0.665, 0.014, "PantsDark", "hips", seg=30))
        return join(f"Bottom_{i}_{sex}_{build}", parts)

    trousers = [pelvis]
    wide = 1.10 if i == 3 else 1.0
    for s, side in SIDES:
        x = s * hip * 0.52
        rings = [((x * 0.96, CY, 0.62), leg * 1.02, leg * 1.02)]
        if i == 1:
            rings += [((x, CY, 0.46), leg * 0.98, leg * 0.98), ((x * 1.01, CY, 0.40), leg * 0.96, leg * 0.96)]
        else:
            rings += [((x, CY, 0.46), leg * 0.94 * wide, leg * 0.94 * wide), ((x * 1.03, CY, 0.30), leg * 0.80 * wide, leg * 0.80 * wide),
                      ((x * 1.06, CY, 0.115), leg * 0.74, leg * 0.74), ((x * 1.06, CY, 0.10), leg * 0.60, leg * 0.60)]
        trousers.append(loft("p", rings, "Pants", 20))
    pants = sculpt(trousers, 0.011, 4, 2200)
    parts.append(weight(pants, pants_weights))
    for s, side in SIDES:
        x = s * hip * 0.52
        if i == 1:  # dobladillo
            hem = [Vector((x * 1.01 + leg * 0.94 * math.cos(a), CY + leg * 0.94 * math.sin(a), 0.405))
                   for a in [2 * math.pi * k / 20 for k in range(21)]]
            parts.append(weight(tube("p", hem, 0.010, "PantsDark", 6), pants_weights))
        if i == 3:  # franja lateral y puños
            side_pts = [Vector((x * k + s * leg * r, CY, z)) for k, r, z in
                        ((0.96, 1.02, 0.62), (1.0, 1.03, 0.46), (1.03, 0.89, 0.30), (1.06, 0.76, 0.16))]
            parts.append(weight(tube("p", side_pts, 0.012, "Trim", 6), pants_weights))
            cuff = loft("p", [((x * 1.06, CY, 0.165), leg * 0.80, leg * 0.80), ((x * 1.06, CY, 0.11), leg * 0.74, leg * 0.74)],
                        "PantsDark", 20)
            parts.append(weight(cuff, pants_weights))
    return join(f"Bottom_{i}_{sex}_{build}", parts)


# ---- calzado
def make_shoes(i, sex, build):
    """0 zapatillas, 1 botas, 2 zapatos."""
    _, _, _, hip, _, _, leg = dims(sex, build)
    parts = []
    for s, side in SIDES:
        sx = s * hip * 0.52 * 1.07
        low = 0.88 if i == 2 else 1.0
        shoe = loft("p", [((sx, 0.092, 0.060 * low), 0.040, 0.036 * low), ((sx, 0.065, 0.070 * low), 0.072, 0.056 * low),
                          ((sx, 0.000, 0.076 * low), 0.080, 0.060 * low), ((sx, -0.075, 0.062 * low), 0.082, 0.047 * low),
                          ((sx, -0.135, 0.052 * low), 0.070, 0.036 * low), ((sx, -0.162, 0.046 * low), 0.030, 0.018)],
                    "Shoe", 18)
        parts.append(rigid(shoe, "leg." + side))
        thick = {0: 1.0, 1: 1.25, 2: 0.6}[i]
        sole = loft("p", [((sx, 0.100, 0.022), 0.035, 0.018 * thick), ((sx, 0.065, 0.022), 0.078, 0.022 * thick),
                          ((sx, -0.075, 0.022), 0.088, 0.022 * thick), ((sx, -0.140, 0.022), 0.074, 0.022 * thick),
                          ((sx, -0.172, 0.024), 0.030, 0.014 * thick)], "ShoeDark" if i else "Sole", 18)
        parts.append(rigid(sole, "leg." + side))
        r = max(0.066, leg * 0.92)
        if i == 1:  # caña de la bota
            shaft = loft("p", [((sx, 0.02, 0.07), r * 0.96, r), ((sx, CY, 0.17), r * 0.94, r * 0.94),
                               ((sx * 0.99, CY, 0.265), r * 1.02, r * 1.02)], "Shoe", 20)
            parts.append(rigid(shaft, "leg." + side))
            top = [Vector((sx * 0.99 + r * 1.02 * math.cos(a), CY + r * 1.02 * math.sin(a), 0.265))
                   for a in [2 * math.pi * k / 20 for k in range(21)]]
            parts.append(rigid(tube("p", top, 0.016, "Trim", 6), "leg." + side))
        elif i == 0:  # cordones
            for k in range(3):
                y = -0.045 - k * 0.028
                parts.append(rigid(tube("p", [Vector((sx - 0.030, y, 0.108 - k * 0.007)), Vector((sx, y - 0.004, 0.117 - k * 0.008)),
                                              Vector((sx + 0.030, y, 0.108 - k * 0.007))], 0.006, "Trim", 6), "leg." + side))
    return join(f"Shoes_{i}_{sex}_{build}", parts)


# ---- guantes
def make_gloves(i, sex, build):
    """1 de boxeo, 2 de lana."""
    shoulder, _, _, hip, _, arm, _ = dims(sex, build)
    parts = []
    for s, side in SIDES:
        a, b, c = arm_points(s, shoulder, hip)
        d = (c - b).normalized()
        hand = arm * 0.92
        bone = "forearm." + side
        if i == 1:
            parts.append(rigid(blob("g", c + d * hand * 1.35, hand * 1.9, "Glove", (0.95, 1.0, 1.1), (0, -s * 0.25, 0)), bone))
            parts.append(rigid(blob("g", c + d * hand * 0.9 + Vector((-s * 0.040, -hand * 1.15, 0)), hand * 0.85, "Glove",
                                    (0.9, 1.0, 1.3)), bone))
            parts.append(rigid(loft("g", [(c - d * 0.055, arm * 0.86, arm * 0.86), (c + d * 0.012, arm * 1.05, arm * 1.05)],
                                    "Trim", 16), bone))
        else:
            parts.append(rigid(blob("g", c + d * hand * 0.88, hand * 1.14, "Glove", (0.82, 0.72, 1.12), (0, -s * 0.25, 0)), bone))
            parts.append(rigid(tube("g", [c + d * hand * 0.35 + Vector((-s * 0.008, -hand * 0.48, 0)),
                                          c + d * hand * 1.08 + Vector((-s * 0.022, -hand * 0.86, 0))],
                                    [hand * 0.45, hand * 0.38], "Glove", 8), bone))
            parts.append(rigid(loft("g", [(c - d * 0.040, arm * 0.74, arm * 0.74), (c + d * 0.016, arm * 0.70, arm * 0.70)],
                                    "Trim", 16), bone))
    return join(f"Gloves_{i}_{sex}_{build}", parts)


# ---- espalda
def make_back(i, sex, build):
    """1 mochila, 2 alas, 3 capa."""
    shoulder, chest, waist, hip, depth, arm, _ = dims(sex, build)
    rings = torso_rings(sex, build, 0.016)
    back = CY + depth
    parts = []
    if i == 1:
        bag = blob("b", (0, back + 0.070, 0.885), 0.16, "Bag", (shoulder * 4.2, 0.72, 1.12))
        parts.append(rigid(bag, "chest"))
        parts.append(rigid(blob("b", (0, back + 0.135, 0.815), 0.085, "BagDark", (1.5, 0.6, 1.0)), "chest"))
        for s in (-1, 1):  # correas por delante
            x = s * shoulder * 0.62
            front = [torso_front(rings, x * k, z, 0.008) for k, z in ((1.08, 0.88), (1.02, 0.95), (0.95, 1.02), (0.88, 1.07), (0.82, 1.095))]
            over = [torso_front(rings, x * 0.82, 1.095, 0.008, True), Vector((x * 0.8, back + 0.04, 1.02))]
            parts.append(weight(tube("b", front + over, 0.019, "BagDark", 8), torso_weights))
            parts.append(rigid(blob("b", front[0], 0.026, "Gold", (1.0, 0.5, 1.2), sub=2), "chest"))
    elif i == 2:
        for s in (-1, 1):
            root = Vector((s * 0.07, back + 0.05, 0.96))
            for k, (dx, dz, size) in enumerate(((0.52, 0.34, 1.0), (0.60, 0.16, 0.95), (0.56, -0.03, 0.85), (0.44, -0.19, 0.70))):
                tip = root + Vector((s * dx, 0.05, dz))
                mid = root.lerp(tip, 0.55) + Vector((0, 0.01, 0.07 - k * 0.012))
                feather = tube("b", [root, mid, root.lerp(tip, 0.85) + Vector((0, 0, 0.035 - k * 0.006)), tip],
                               [0.035 * size, 0.078 * size, 0.060 * size, 0.012], "Trim", 10)
                parts.append(rigid(feather, "chest"))
    else:
        cols, rows = 16, 14
        verts = []
        for r in range(rows):
            t = r / (rows - 1)
            z = 1.095 - t * 0.80
            half = shoulder * 0.80 + t * 0.24
            for c in range(cols + 1):
                u = -1 + 2 * c / cols
                wrap = (1 - ramp(t, 0.0, 0.18))
                y = back + 0.018 + t * 0.10 + 0.020 * math.sin(u * 9) * t - abs(u) ** 3 * (0.05 + wrap * depth * 0.9)
                verts.append(Vector((u * half, y, z)))
        cape = new_object("b", verts, grid_faces(rows, cols + 1, closed=False), "Bag")
        parts.append(weight(cape, torso_weights))
        for s in (-1, 1):
            x = s * shoulder * 0.55
            parts.append(rigid(blob("b", torso_front(rings, x, 1.065, 0.012), 0.028, "Gold", sub=2), "chest"))
        parts.append(surface_strip(rings, [(x * shoulder * 0.55, 1.065 - 0.035 * (1 - x * x)) for x in (-1, -0.5, 0, 0.5, 1)],
                                   0.007, "Gold", 0.012))
    return join(f"Back_{i}_{sex}_{build}", parts)


# ---- cabeza: gorros y accesorios
def under_hat(hair, name):
    """Copia del peinado pegada a la cabeza por arriba, para que no atraviese el gorro."""
    o = hair.copy()
    o.data = hair.data.copy()
    scene.collection.objects.link(o)
    center = Vector((0, 0.0, HZ))
    axes = Vector((WIDTH * 1.06, DEPTH, TOP))
    for v in o.data.vertices:
        t = ramp(v.co.z, HZ + 0.10, HZ + 0.19)
        if t <= 0:
            continue
        d = v.co - center
        k = math.sqrt((d.x / axes.x) ** 2 + (d.y / axes.y) ** 2 + (d.z / axes.z) ** 2)
        if k <= 0:
            continue
        limit = d.length / k + 0.016
        if d.length > limit:
            v.co = v.co.lerp(center + d.normalized() * limit, t)
    o.name = o.data.name = name
    return o


def dome(line, thick, mat):
    o = hair_shell(line, thick)
    o.data.materials[0] = material(mat)
    return o


def brim(zn, length, mat, spread=1.0, drop=0.030):
    cols, rows = 24, 5
    verts = []
    for r in range(rows):
        t = r / (rows - 1)
        for c in range(cols + 1):
            u = -1 + 2 * c / cols
            base = head_point(u * spread, zn - 0.02 * u * u, 1, 0.048)
            reach = length * t * math.sqrt(max(0.0, 1 - u * u * 0.92))
            verts.append(base + Vector((0, -reach, -drop * t * t - 0.012 * t * u * u)))
    n = len(verts)
    verts += [v + Vector((0, 0, -0.016)) for v in verts]
    base_faces = grid_faces(rows, cols + 1, closed=False)
    faces = base_faces + [tuple(v + n for v in f)[::-1] for f in base_faces]
    border = ([c for c in range(cols + 1)] + [r * (cols + 1) + cols for r in range(1, rows)]
              + [(rows - 1) * (cols + 1) + c for c in range(cols - 1, -1, -1)] + [r * (cols + 1) for r in range(rows - 2, 0, -1)])
    for a, b in zip(border, border[1:] + border[:1]):
        faces.append((a, b, b + n, a + n))
    return new_object("t", verts, faces, mat)


def band(zn_front, zn_back, grow, radius, mat):
    pts = []
    for k in range(41):
        th = 2 * math.pi * k / 40
        zn = zn_back + (zn_front - zn_back) * (1 + math.cos(th)) / 2
        pts.append(head_point(th, zn, 1, grow))
    return tube("t", pts, radius, mat, 8)


def make_hat(i):
    """1 gorra, 2 visera, 3 gorro de lana, 4 audífonos, 5 corona."""
    parts = []
    line = lambda front, back: (lambda th: back + (front - back) * (1 + math.cos(th)) / 2)
    if i == 1:
        parts.append(dome(line(0.56, 0.20), 0.072, "Hat"))
        parts.append(brim(0.56, 0.20, "HatDark", 0.85, 0.050))
        parts.append(blob("t", head_point(0, 1.0, 1, 0.075), 0.028, "HatDark", (1, 1, 0.6)))
        logo = head_point(0, 0.76, 1, 0.070)
        parts.append(blob("t", logo, 0.040, "Trim", (1.1, 0.35, 1.0)))
    elif i == 2:
        parts.append(band(0.60, 0.30, 0.050, 0.030, "Hat"))
        parts.append(brim(0.58, 0.19, "HatDark", 0.95, 0.045))
    elif i == 3:
        parts.append(dome(line(0.54, 0.10), 0.088, "Hat"))
        parts.append(band(0.56, 0.12, 0.058, 0.036, "HatDark"))
        parts.append(blob("t", head_point(0, 1.0, 1, 0.125), 0.075, "Trim"))
    elif i == 4:
        arc = []
        for k in range(25):
            a = math.pi * (-0.04 + 1.08 * k / 24)
            arc.append(Vector((0.435 * math.cos(a), 0.02, HZ - 0.02 + 0.50 * math.sin(a))))
        parts.append(tube("t", arc, 0.024, "HatDark", 8))
        for s in (-1, 1):
            x = s * 0.405
            parts.append(blob("t", (x, 0.02, 1.49), 0.115, "Hat", (0.55, 0.95, 1.1)))
            parts.append(blob("t", (x + s * 0.055, 0.02, 1.49), 0.055, "Trim", (0.40, 1.0, 1.0)))
            parts.append(blob("t", (x - s * 0.040, 0.02, 1.49), 0.095, "Frame", (0.45, 0.95, 1.08)))
    else:
        n, r, z = 36, 0.165, HZ + TOP + 0.040
        verts = []
        for k in range(n):
            a = 2 * math.pi * k / n
            peak = 0.13 if k % 6 == 0 else (0.085 if k % 6 in (1, 5) else 0.055)
            verts.append(Vector((r * math.cos(a), r * math.sin(a), z)))
            verts.append(Vector((r * 1.12 * math.cos(a), r * 1.12 * math.sin(a), z + peak)))
        faces = [(2 * k, 2 * ((k + 1) % n), 2 * ((k + 1) % n) + 1, 2 * k + 1) for k in range(n)]
        parts.append(new_object("t", verts, faces, "Gold", smooth=False))
        parts.append(tube("t", [verts[2 * (k % n)] for k in range(n + 1)], 0.016, "Gold", 8))
        for k in range(0, n, 6):
            parts.append(blob("t", verts[2 * k + 1], 0.022, "Hat", sub=2))
        a = -math.pi / 2
        parts.append(blob("t", (r * 1.03 * math.cos(a), r * 1.05 * math.sin(a), z + 0.030), 0.026, "Hat", (1, 0.6, 1), sub=2))
    o = join("tmp", parts)
    o.name = o.data.name = f"Hat_{i}"
    return o


# ---------------------------------------------------------------- esqueleto e idle
def make_rig():
    arm_data = bpy.data.armatures.new("Rig")
    rig = bpy.data.objects.new("Rig", arm_data)
    scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(name, head, tail, parent=None):
        b = arm_data.edit_bones.new(name)
        b.head, b.tail = Vector(head), Vector(tail)
        b.parent = arm_data.edit_bones[parent] if parent else None
        return b

    bone("root", (0, 0, 0), (0, 0, 0.12))
    bone("hips", (0, 0, 0.62), (0, 0, 0.72), "root")
    bone("spine", (0, 0, 0.72), (0, 0, 0.87), "hips")
    bone("chest", (0, 0, 0.87), (0, 0, 1.09), "spine")
    bone("neck", (0, 0, 1.09), (0, 0, 1.17), "chest")
    bone("head", (0, 0, 1.17), (0, 0, 1.70), "neck")
    ey = front_y(0.12, EYE_Z)
    bone("eyes", (0, ey, EYE_Z), (0, ey, EYE_Z + 0.08), "head")
    for s, side in ((1, "L"), (-1, "R")):
        a, b, c = arm_points(s, RIG_SHOULDER, RIG_HIP)
        bone("arm." + side, a, b, "chest")
        bone("forearm." + side, b, c, "arm." + side)
        bone("leg." + side, (s * 0.11, 0, 0.62), (s * 0.11, 0, 0.08), "hips")
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


FPS, LENGTH = 24, 144  # 6 s en bucle


def animate(rig):
    scene.render.fps = FPS
    scene.frame_start, scene.frame_end = 0, LENGTH
    action = bpy.data.actions.new("Idle")
    rig.animation_data_create()
    rig.animation_data.action = action
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"

    def local_rot(pb, rx=0.0, ry=0.0, rz=0.0):
        """Giro expresado en ejes del mundo, convertido al espacio del hueso en reposo."""
        rest = pb.bone.matrix_local.to_3x3()
        world = Euler((rx, ry, rz), "XYZ").to_matrix()
        return (rest.inverted() @ world @ rest).to_quaternion()

    bones = rig.pose.bones
    for f in range(0, LENGTH + 1, 2):
        t = f / LENGTH
        breath = 0.5 - 0.5 * math.cos(2 * math.pi * t * 2)   # dos respiraciones por ciclo
        sway = math.sin(2 * math.pi * t)
        glance = math.sin(2 * math.pi * t) ** 3
        pose = {
            "hips": (0, math.radians(1.1) * sway, 0),
            "spine": (math.radians(-0.8) * breath, math.radians(-0.7) * sway, 0),
            "chest": (math.radians(-1.2) * breath, 0, math.radians(1.5) * sway),
            "neck": (math.radians(1.0) * breath, 0, 0),
            "head": (math.radians(1.6) * math.sin(4 * math.pi * t + 1.1), math.radians(3.5) * math.sin(2 * math.pi * t + 0.9),
                     math.radians(9) * glance),
            "arm.L": (math.radians(2.0) * sway, math.radians(-3.0) * breath, 0),
            "arm.R": (math.radians(-2.0) * sway, math.radians(3.0) * breath, 0),
            "forearm.L": (math.radians(-5) * breath, 0, 0),
            "forearm.R": (math.radians(-5) * breath, 0, 0),
            "leg.L": (0, math.radians(-1.1) * sway, 0),   # compensa la cadera: los pies no resbalan
            "leg.R": (0, math.radians(-1.1) * sway, 0),
        }
        for name, rot in pose.items():
            pb = bones[name]
            pb.rotation_quaternion = local_rot(pb, *rot)
            pb.keyframe_insert("rotation_quaternion", frame=f)
        c = bones["chest"]
        c.scale = (1 + 0.022 * breath, 1 + 0.008 * breath, 1 + 0.030 * breath)
        c.keyframe_insert("scale", frame=f)
        n = bones["neck"]  # la cabeza no se infla con el pecho
        n.scale = (1 / c.scale.x, 1 / c.scale.y, 1 / c.scale.z)
        n.keyframe_insert("scale", frame=f)

    eyes = bones["eyes"]
    blinks = (40, 108, 116)
    keys = {0: 1.0, LENGTH: 1.0}
    for b in blinks:
        keys.update({b - 3: 1.0, b: 0.08, b + 1: 0.08, b + 4: 1.0})
    for f in sorted(keys):
        eyes.scale = (1, keys[f], 1)  # eje Y del hueso = vertical
        eyes.keyframe_insert("scale", frame=f)


# ---------------------------------------------------------------- montaje
def build():
    rig = make_rig()
    meshes = []

    def add(o, bone=None):
        if bone:
            rigid(o, bone)
        meshes.append(o)

    for i in range(len(FACES)):
        add(make_head(i), "head")
    for i in range(len(EYES)):
        eyes, lash = make_eyes(i)
        add(eyes, "eyes")
        add(lash, "eyes")
    for i in range(len(BROWS)):
        add(make_brows(i), "head")
    for i in range(5):
        add(make_nose(i), "head")
    for i in range(6):
        add(make_mouth(i), "head")
    for i in range(5):
        add(make_ears(i), "head")
    add(make_cheeks(), "head")
    hairs = []
    for i in range(7):  # 7 = calvo, sin malla
        hair = make_hair(i)
        if i == 4:  # el pelo largo acompaña al pecho en las puntas
            weight(hair, lambda co: {"head": ramp(co.z, 1.0, 1.35), "chest": 1 - ramp(co.z, 1.0, 1.35)})
            add(hair)
        else:
            add(hair, "head")
        hairs.append(hair)
    for i, hair in enumerate(hairs):  # mismo peinado aplastado, para llevar gorra o gorro
        add(under_hat(hair, f"HairCap_{i}"))
    for i in range(1, 6):
        add(make_hat(i), "head")
    for i in range(1, 5):
        for face in range(len(FACES)):
            add(make_beard(i, face), "head")
    for i in range(1, 4):
        add(make_glasses(i), "head")
    for sex in (0, 1):
        for b in range(4):
            add(make_body(sex, b))
            for i in range(TOPS):
                add(make_top(i, sex, b))
            for i in range(BOTTOMS):
                add(make_bottom(i, sex, b))
            for i in range(SHOES):
                add(make_shoes(i, sex, b))
            for i in range(1, GLOVES):
                add(make_gloves(i, sex, b))
            for i in range(1, BACKS):
                add(make_back(i, sex, b))
    for o in meshes:
        o.parent = rig
        mod = o.modifiers.new("Armature", "ARMATURE")
        mod.object = rig
    animate(rig)
    return rig, meshes


def export(rig, meshes):
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in [rig] + meshes:
        o.hide_set(False)
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=os.path.abspath(OUT), use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", add_leaf_bones=False,
        bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False, bake_anim_simplify_factor=0.0, mesh_smooth_type="FACE",
        use_mesh_modifiers=False)


def preview(meshes, sex=0, build_i=1, face=0, eyes=0, brows=0, nose=0, mouth=0, ears=0, hair=0, beard=0, glasses=0,
            top=0, bottom=0, shoes=0, hat=0, gloves=0, back=0):
    """Deja visibles solo las piezas de una combinación (para revisarla en Blender)."""
    body = f"{sex}_{build_i}"
    cap = "HairCap" if hat in (1, 3) else "Hair"
    show = {f"Body_{body}", f"Face_{face}", f"Eyes_{eyes}", f"Brows_{brows}", f"Nose_{nose}", f"Mouth_{mouth}",
            f"Ears_{ears}", f"{cap}_{hair}", f"Beard_{beard}_{face}", f"Glasses_{glasses}", "Cheeks_0",
            f"Top_{top}_{body}", f"Bottom_{bottom}_{body}", f"Shoes_{shoes}_{body}", f"Hat_{hat}",
            f"Gloves_{gloves}_{body}", f"Back_{back}_{body}"}
    if sex == 1:
        show.add(f"Lash_{eyes}")
    for o in meshes:
        o.hide_set(o.name not in show)
        o.hide_render = o.name not in show


if __name__ in ("__main__", "<run_path>"):
    RIG, MESHES = build()
    export(RIG, MESHES)
    preview(MESHES)
    print("objetos", len(MESHES), "triángulos", sum(len(p.vertices) - 2 for o in MESHES for p in o.data.polygons))
