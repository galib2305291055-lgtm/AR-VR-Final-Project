# -*- coding: utf-8 -*-
"""
Realistic residential interior for Maya + Arnold (original design).
Living room, dining, kitchen and bedroom, European-modern style:
oak floors, marble, walnut and ash wood, linen fabrics, plants.

Run in Maya's Script Editor (Python):
    exec(open(r"C:\\Users\\galib\\OneDrive\\Desktop\\AR_VR\\Maya_ArchViz_Interior\\scripts\\build_archviz.py").read())
"""
import os
import math
import random

import maya.cmds as cmds
import maya.api.OpenMaya as om

ROOT = r"C:\Users\galib\OneDrive\Desktop\AR_VR\Maya_ArchViz_Interior"
TEX = os.path.join(ROOT, "sourceimages")
SCENE = os.path.join(ROOT, "scenes", "ArchViz_Interior.ma")

H = 280.0    # ceiling height (cm)
T = 15.0     # wall thickness (cm)
random.seed(5)

# ------------------------------------------------------------------ setup
cmds.file(new=True, force=True)
for d in ("scenes", "sourceimages", "images", "scripts"):
    p = os.path.join(ROOT, d)
    if not os.path.isdir(p):
        os.makedirs(p)
cmds.workspace(ROOT, openWorkspace=True)
for rule, folder in (("scene", "scenes"), ("sourceImages", "sourceimages"), ("images", "images"), ("scripts", "scripts")):
    cmds.workspace(fileRule=[rule, folder])
cmds.workspace(saveWorkspace=True)
cmds.currentUnit(linear="cm")

ARNOLD = False
try:
    if not cmds.pluginInfo("mtoa", q=True, loaded=True):
        cmds.loadPlugin("mtoa")
    ARNOLD = True
except Exception as e:
    print("Arnold (mtoa) not available:", e)

MATS = {}
FIXTURES = [None]
MARKERS = [None]


def safe_set(attr, v):
    try:
        cmds.setAttr(attr, v)
    except Exception:
        pass


LIGHT_COUNT = [0]


def new_light(node_type, name):
    """Create a light with a unique name; returns (transform, shape) as long DAG paths."""
    LIGHT_COUNT[0] += 1
    n = cmds.shadingNode(node_type, asLight=True)
    tr = n if cmds.nodeType(n) == "transform" else cmds.listRelatives(n, parent=True, fullPath=True)[0]
    tr = cmds.rename(tr, "%s_%03d" % (name, LIGHT_COUNT[0]))
    tr = cmds.ls(tr, long=True)[0]
    shape = cmds.listRelatives(tr, shapes=True, fullPath=True)[0]
    return tr, shape


def tex(name):
    for n in (name, name + "_col"):
        p = os.path.join(TEX, n + ".png").replace("\\", "/")
        if os.path.exists(p):
            return p
    print("Missing texture:", name)
    return os.path.join(TEX, name + ".png").replace("\\", "/")


def file_node(name, repeat=(1, 1), raw=False, gain=None):
    f = cmds.shadingNode("file", asTexture=True, isColorManaged=True, name="tx_" + name)
    p = cmds.shadingNode("place2dTexture", asUtility=True, name="p2d_" + name)
    for a in ("coverage", "translateFrame", "rotateFrame", "mirrorU", "mirrorV", "stagger", "wrapU", "wrapV",
              "repeatUV", "offset", "rotateUV", "noiseUV", "vertexUvOne", "vertexUvTwo", "vertexUvThree",
              "vertexCameraOne"):
        cmds.connectAttr(p + "." + a, f + "." + a, force=True)
    cmds.connectAttr(p + ".outUV", f + ".uv", force=True)
    cmds.connectAttr(p + ".outUvFilterSize", f + ".uvFilterSize", force=True)
    cmds.setAttr(f + ".fileTextureName", tex(name), type="string")
    cmds.setAttr(p + ".repeatUV", repeat[0], repeat[1], type="double2")
    if raw:
        try:
            cmds.setAttr(f + ".ignoreColorSpaceFileRules", 1)
            cmds.setAttr(f + ".colorSpace", "Raw", type="string")
        except Exception:
            pass
        cmds.setAttr(f + ".alphaIsLuminance", 1)
    if gain:
        cmds.setAttr(f + ".colorGain", gain[0], gain[1], gain[2], type="double3")
    return f


def mat(name, color=(0.8, 0.8, 0.8), rough=0.5, metal=0.0, col=None, rep=(1, 1), gain=None,
        rough_map=None, bump=None, bump_depth=0.05, trans=0.0, thin=False, coat=0.0, sss=0.0,
        emission=0.0, spec=1.0):
    if name in MATS:
        return MATS[name]
    sh = cmds.shadingNode("standardSurface", asShader=True, name="M_" + name)
    sg = cmds.sets(renderable=True, noSurfaceShader=True, empty=True, name="M_" + name + "SG")
    cmds.connectAttr(sh + ".outColor", sg + ".surfaceShader", force=True)
    cmds.setAttr(sh + ".base", 1.0)
    cmds.setAttr(sh + ".baseColor", color[0], color[1], color[2], type="double3")
    cmds.setAttr(sh + ".specular", spec)
    cmds.setAttr(sh + ".specularRoughness", rough)
    cmds.setAttr(sh + ".metalness", metal)
    if col:
        f = file_node(col, rep, gain=gain)
        cmds.connectAttr(f + ".outColor", sh + ".baseColor", force=True)
    if rough_map:
        f = file_node(rough_map, rep, raw=True)
        cmds.connectAttr(f + ".outAlpha", sh + ".specularRoughness", force=True)
    if bump:
        f = file_node(bump, rep, raw=True)
        b = cmds.shadingNode("bump2d", asUtility=True, name="bump_" + name)
        cmds.setAttr(b + ".bumpDepth", bump_depth)
        cmds.connectAttr(f + ".outAlpha", b + ".bumpValue", force=True)
        cmds.connectAttr(b + ".outNormal", sh + ".normalCamera", force=True)
    if trans > 0:
        cmds.setAttr(sh + ".transmission", trans)
        cmds.setAttr(sh + ".transmissionColor", color[0], color[1], color[2], type="double3")
    if thin:
        cmds.setAttr(sh + ".thinWalled", 1)
    if coat > 0:
        cmds.setAttr(sh + ".coat", coat)
        cmds.setAttr(sh + ".coatRoughness", 0.04)
    if sss > 0:
        cmds.setAttr(sh + ".subsurface", sss)
        cmds.setAttr(sh + ".subsurfaceColor", color[0], color[1], color[2], type="double3")
    if emission > 0:
        cmds.setAttr(sh + ".emission", emission)
        cmds.setAttr(sh + ".emissionColor", 1.0, 0.85, 0.65, type="double3")
    MATS[name] = sg
    return sg


def build_materials():
    mat("Plaster", (0.86, 0.84, 0.80), 0.9, bump="plaster_bump", rep=(3, 3), bump_depth=0.02)
    mat("PaintSage", (0.52, 0.58, 0.52), 0.9, bump="plaster_bump", rep=(3, 3), bump_depth=0.02)
    mat("Ceiling", (0.92, 0.92, 0.90), 0.95)
    mat("Skirting", (0.93, 0.93, 0.91), 0.35)
    mat("OakFloor", (1, 1, 1), 0.5, col="oak_floor", rough_map="oak_floor_rough", bump="oak_floor_bump",
        rep=(1, 1), bump_depth=0.08)
    mat("OakFloorWarm", (1, 1, 1), 0.5, col="oak_floor_warm", rough_map="oak_floor_warm_rough",
        bump="oak_floor_warm_bump", rep=(1, 1), bump_depth=0.08)
    mat("MarbleWhite", (1, 1, 1), 0.12, col="marble_white", rough_map="marble_white_rough", coat=0.3)
    mat("MarbleBlack", (1, 1, 1), 0.15, col="marble_black", rough_map="marble_black_rough", coat=0.4)
    mat("Walnut", (1, 1, 1), 0.4, col="walnut", rough_map="walnut_rough", coat=0.15)
    mat("Ash", (1, 1, 1), 0.45, col="ash")
    mat("LinenSand", (1, 1, 1), 0.85, col="fabric", gain=(0.78, 0.70, 0.60), bump="fabric_bump", rep=(4, 4),
        bump_depth=0.03, spec=0.3)
    mat("LinenGrey", (1, 1, 1), 0.85, col="fabric", gain=(0.55, 0.56, 0.57), bump="fabric_bump", rep=(4, 4),
        bump_depth=0.03, spec=0.3)
    mat("LinenWhite", (1, 1, 1), 0.85, col="fabric", gain=(0.92, 0.91, 0.88), bump="fabric_bump", rep=(4, 4),
        bump_depth=0.03, spec=0.3)
    mat("VelvetGreen", (1, 1, 1), 0.6, col="fabric", gain=(0.16, 0.30, 0.24), bump="fabric_bump", rep=(4, 4),
        bump_depth=0.02, spec=0.5)
    mat("Terracotta", (1, 1, 1), 0.85, col="fabric", gain=(0.62, 0.33, 0.22), bump="knit_bump", rep=(2, 2),
        bump_depth=0.05, spec=0.3)
    mat("Rug", (1, 1, 1), 0.95, col="rug", bump="rug_bump", bump_depth=0.05, spec=0.2)
    mat("Curtain", (0.93, 0.92, 0.88), 0.8, trans=0.45, thin=True, spec=0.2)
    mat("Glass", (1, 1, 1), 0.0, trans=1.0, thin=True)
    mat("FrostedGlass", (0.98, 0.96, 0.92), 0.35, trans=0.85, thin=True)
    mat("Brass", (0.86, 0.68, 0.40), 0.22, metal=1.0)
    mat("BlackMetal", (0.04, 0.04, 0.04), 0.35, metal=1.0)
    mat("Steel", (0.80, 0.80, 0.80), 0.18, metal=1.0)
    mat("Aluminium", (0.20, 0.20, 0.21), 0.3, metal=1.0)
    mat("Lacquer", (0.90, 0.89, 0.86), 0.3, coat=0.5)
    mat("LacquerSage", (0.47, 0.54, 0.48), 0.35, coat=0.4)
    mat("Screen", (0.01, 0.01, 0.01), 0.05, coat=1.0)
    mat("BlackGlass", (0.01, 0.01, 0.01), 0.04, coat=1.0)
    mat("Ceramic", (0.92, 0.90, 0.86), 0.25, coat=0.6)
    mat("CeramicDark", (0.12, 0.12, 0.13), 0.4)
    mat("Clay", (0.66, 0.42, 0.30), 0.85)
    mat("Soil", (0.10, 0.07, 0.05), 1.0)
    mat("Leaf", (1, 1, 1), 0.45, col="leaf", sss=0.2, thin=True)
    mat("Stem", (0.20, 0.28, 0.12), 0.7)
    mat("Grass", (0.20, 0.30, 0.12), 0.9)
    mat("LampShade", (0.95, 0.90, 0.80), 0.8, trans=0.35, thin=True, spec=0.1)
    mat("Bulb", (1, 1, 1), 0.5, emission=6.0)
    mat("Canvas01", (1, 1, 1), 0.8, col="art_01", spec=0.2)
    mat("Canvas02", (1, 1, 1), 0.8, col="art_02", spec=0.2)
    mat("Canvas03", (1, 1, 1), 0.8, col="art_03", spec=0.2)
    mat("Subway", (1, 1, 1), 0.15, col="subway", bump="subway_bump", rep=(2, 1), bump_depth=0.1, coat=0.3)
    for i, c in enumerate([(0.55, 0.15, 0.12), (0.12, 0.22, 0.38), (0.75, 0.68, 0.52), (0.18, 0.30, 0.22),
                           (0.85, 0.82, 0.76), (0.30, 0.18, 0.12), (0.62, 0.48, 0.25)]):
        mat("Book%d" % i, c, 0.6)


# ------------------------------------------------------------------ geometry helpers

def assign(o, m):
    cmds.sets(o, edit=True, forceElement=MATS[m])


def world_uv(o, size_cm, tile=100.0):
    try:
        cmds.polyAutoProjection(o + ".f[*]", lm=0, pb=0, ibd=False, cm=False, l=0, sc=1, o=1, p=6, ps=0.2, ws=0)
        s = max(size_cm) / tile
        cmds.polyEditUV(o + ".map[*]", pu=0, pv=0, su=s, sv=s)
    except Exception:
        pass


def box(name, sx, sy, sz, x, y, z, m, bevel=0.6, rx=0, ry=0, rz=0, tile=100.0, segs=2, uv="world"):
    o = cmds.polyCube(w=sx, h=sy, d=sz, name=name)[0]
    if bevel > 0:
        b = min(bevel, min(sx, sy, sz) * 0.3)
        cmds.polyBevel3(o, offset=b, offsetAsFraction=False, segments=segs, autoFit=True, chamfer=True,
                        mitering=0, worldSpace=True)
    if uv == "world":
        world_uv(o, (sx, sy, sz), tile)
    else:
        cmds.polyProjection(o + ".f[*]", type="Planar", md=uv, ibd=True)
    cmds.xform(o, t=(x, y, z), ro=(rx, ry, rz))
    assign(o, m)
    cmds.delete(o, ch=True)
    return o


def soft(name, sx, sy, sz, x, y, z, m, rx=0, ry=0, rz=0, div=(4, 2, 4), level=2):
    """Rounded upholstery block (cushion, mattress, pillow)."""
    o = cmds.polyCube(w=sx, h=sy, d=sz, sx=div[0], sy=div[1], sz=div[2], name=name)[0]
    cmds.polySmooth(o, dv=level)
    world_uv(o, (sx, sy, sz), 60.0)
    cmds.xform(o, t=(x, y, z), ro=(rx, ry, rz))
    assign(o, m)
    cmds.delete(o, ch=True)
    return o


def cyl(name, r, h, x, y, z, m, sa=32, rx=0, ry=0, rz=0, bevel=0.0):
    o = cmds.polyCylinder(r=r, h=h, sx=sa, sy=1, sz=1, name=name)[0]
    if bevel > 0:
        cmds.polyBevel3(o + ".e[0:%d]" % (sa * 2 - 1), offset=min(bevel, h * 0.3, r * 0.3),
                        offsetAsFraction=False, segments=2, autoFit=True, worldSpace=True)
    world_uv(o, (2 * r, h, 2 * r), 60.0)
    cmds.xform(o, t=(x, y, z), ro=(rx, ry, rz))
    assign(o, m)
    cmds.delete(o, ch=True)
    return o


def sphere(name, r, x, y, z, m, sy=1.0):
    o = cmds.polySphere(r=r, sx=32, sy=20, name=name)[0]
    cmds.xform(o, t=(x, y, z), s=(1, sy, 1))
    assign(o, m)
    cmds.delete(o, ch=True)
    return o


def pipe(name, r, h, t, x, y, z, m):
    o = cmds.polyPipe(r=r, h=h, t=t, sa=40, name=name)[0]
    cmds.xform(o, t=(x, y, z))
    assign(o, m)
    cmds.delete(o, ch=True)
    return o


def deform(o, fn):
    cmds.delete(o, ch=True)  # bake history first so the edit is not overwritten
    sel = om.MSelectionList()
    sel.add(o)
    mesh = om.MFnMesh(sel.getDagPath(0))
    pts = mesh.getPoints(om.MSpace.kObject)
    for i in range(len(pts)):
        p = pts[i]
        pts[i] = om.MPoint(*fn(p.x, p.y, p.z))
    mesh.setPoints(pts, om.MSpace.kObject)


def group(name, objs, x=0, y=0, z=0, ry=0, parent=None):
    g = cmds.group(objs, name=name)
    cmds.xform(g, piv=(0, 0, 0), ws=True)
    cmds.xform(g, t=(x, y, z), ro=(0, ry, 0))
    if parent:
        cmds.parent(g, parent)
    return g


# ------------------------------------------------------------------ architecture

ROOMS = [
    # name, x0, z0, width(x), depth(z), floor, wall, {side: (build, kind, center, width, height, sill)}
    ("LivingRoom", 0, 0, 600, 500, "OakFloor", "Plaster", {
        "S": (True, "window", 0.5, 200, 160, 70), "W": (True, "window", 0.5, 160, 160, 70),
        "N": (True, "door", 0.25, 95, 215, 0), "E": (True, "open", 0.5, 320, 240, 0)}),
    ("Dining", 600, 0, 400, 500, "OakFloor", "Plaster", {
        "S": (True, "window", 0.5, 160, 160, 70), "W": (False,), "N": (True, None),
        "E": (True, "open", 0.4, 200, 240, 0)}),
    ("Kitchen", 1000, 0, 350, 500, "OakFloor", "Plaster", {
        "S": (True, None), "W": (False,), "N": (True, "window", 0.5, 120, 100, 115),
        "E": (True, "window", 0.5, 140, 160, 70)}),
    ("Bedroom", 0, 500, 500, 400, "OakFloorWarm", "PaintSage", {
        "S": (False,), "W": (True, None), "N": (True, "window", 0.5, 160, 160, 70),
        "E": (True, "window", 0.5, 120, 160, 70)}),
]

WINDOWS = []   # (centre, along-axis vector, width, sill, height, outward normal)


def wall_seg(parent, name, start, d, a, b, y0, y1, t, m):
    if b - a < 0.5 or y1 - y0 < 0.5:
        return None
    c = [start[0] + d[0] * (a + b) / 2.0, (y0 + y1) / 2.0, start[2] + d[2] * (a + b) / 2.0]
    along_x = abs(d[0]) > 0.5
    sx, sz = (b - a, t) if along_x else (t, b - a)
    o = box(name, sx, y1 - y0, sz, c[0], c[1], c[2], m, bevel=0.0, tile=150.0)
    cmds.parent(o, parent)
    return o


def skirting(parent, start, d, a, b, t, normal_sign):
    along_x = abs(d[0]) > 0.5
    for side in (-1, 1):
        off = side * (t / 2.0 + 0.75)
        c = [start[0] + d[0] * (a + b) / 2.0, 6.0, start[2] + d[2] * (a + b) / 2.0]
        if along_x:
            c[2] += off
            o = box("Skirting", b - a, 12, 1.5, c[0], c[1], c[2], "Skirting", bevel=0.3)
        else:
            c[0] += off
            o = box("Skirting", 1.5, 12, b - a, c[0], c[1], c[2], "Skirting", bevel=0.3)
        cmds.parent(o, parent)


def build_wall(parent, name, start, d, length, spec, m, outward):
    if not spec[0]:
        return
    g = cmds.group(empty=True, name=name, parent=parent)
    s0, s1 = -T / 2.0, length + T / 2.0
    kind = spec[1] if len(spec) > 1 else None
    if kind is None:
        wall_seg(g, "Wall", start, d, s0, s1, 0, H, T, m)
        skirting(g, start, d, 0, length, T, 1)
        return
    _, _, cen, w, h, sill = spec
    o0 = cen * length - w / 2.0
    o1 = cen * length + w / 2.0
    bottom = sill if kind == "window" else 0.0
    top = min(H, bottom + h)
    wall_seg(g, "WallA", start, d, s0, o0, 0, H, T, m)
    wall_seg(g, "WallB", start, d, o1, s1, 0, H, T, m)
    wall_seg(g, "Lintel", start, d, o0, o1, top, H, T, m)
    wall_seg(g, "Sill", start, d, o0, o1, 0, bottom, T, m)
    skirting(g, start, d, 0, o0, T, 1)
    skirting(g, start, d, o1, length, T, 1)
    if kind == "window":
        centre = (start[0] + d[0] * cen * length, bottom, start[2] + d[2] * cen * length)
        WINDOWS.append((centre, d, w, bottom, top - bottom, outward, g))
        build_window(g, centre, d, w, bottom, top - bottom)
    elif kind == "door":
        build_door(g, start, d, o0, o1, top)


def build_window(parent, centre, d, w, sill, h):
    along_x = abs(d[0]) > 0.5
    ry = 0 if along_x else 90
    objs = []
    fr = 5.0
    # frame (black aluminium), glazing and marble sill
    objs.append(box("WinFrameTop", w, fr, 8, 0, sill + h - fr / 2, 0, "Aluminium", bevel=0.4))
    objs.append(box("WinFrameBot", w, fr, 8, 0, sill + fr / 2, 0, "Aluminium", bevel=0.4))
    objs.append(box("WinFrameL", fr, h, 8, -w / 2 + fr / 2, sill + h / 2, 0, "Aluminium", bevel=0.4))
    objs.append(box("WinFrameR", fr, h, 8, w / 2 - fr / 2, sill + h / 2, 0, "Aluminium", bevel=0.4))
    objs.append(box("WinMullion", 4, h, 6, 0, sill + h / 2, 0, "Aluminium", bevel=0.3))
    objs.append(box("Glass", w - 2 * fr, h - 2 * fr, 0.6, 0, sill + h / 2, 0, "Glass", bevel=0.0))
    if sill > 1:
        objs.append(box("WindowSill", w + 10, 3, T + 8, 0, sill - 1.5, 0, "MarbleWhite", bevel=0.5))
    g = group("Window", objs, centre[0], 0, centre[2], ry, parent)
    return g


def build_door(parent, start, d, o0, o1, top):
    along_x = abs(d[0]) > 0.5
    ry = 0 if along_x else 90
    w = o1 - o0
    cx = start[0] + d[0] * (o0 + o1) / 2.0
    cz = start[2] + d[2] * (o0 + o1) / 2.0
    objs = []
    cas = 7.0
    for side in (-1, 1):
        objs.append(box("CasingSide", cas, top + cas, T + 4, side * (w / 2 + cas / 2), (top + cas) / 2, 0,
                        "Skirting", bevel=0.5))
    objs.append(box("CasingTop", w + 2 * cas, cas, T + 4, 0, top + cas / 2, 0, "Skirting", bevel=0.5))
    # door leaf, opened ~70 degrees into the bedroom
    leaf = [box("DoorLeaf", w - 2, top - 2, 4, (w - 2) / 2, (top - 2) / 2 + 1, 0, "Lacquer", bevel=0.4)]
    for py in (top * 0.28, top * 0.72):
        leaf.append(box("DoorPanel", w - 22, top * 0.36, 1.0, (w - 2) / 2, py, 2.3, "Lacquer", bevel=0.4))
    leaf.append(cyl("Handle", 1.0, 14, w - 10, 105, 5, "Brass", rz=90))
    leaf.append(cyl("Rose", 2.8, 1.2, w - 6, 105, 2.6, "Brass", rx=90))
    hinge = group("DoorLeaf", leaf, -w / 2 + 1, 0, 0, 0)
    objs.append(hinge)
    group("Door", objs, cx, 0, cz, ry, parent)


def build_architecture():
    house = cmds.group(empty=True, name="House")
    for name, x, z, w, dpt, floor_m, wall_m, sides in ROOMS:
        r = cmds.group(empty=True, name=name + "_Architecture", parent=house)
        # floor (UVs = 2 m per texture tile)
        fl = cmds.polyPlane(w=w, h=dpt, sx=1, sy=1, name=name + "_Floor")[0]
        cmds.polyEditUV(fl + ".map[*]", pu=0, pv=0, su=w / 160.0, sv=dpt / 160.0)
        cmds.xform(fl, t=(x + w / 2.0, 0, z + dpt / 2.0))
        assign(fl, floor_m)
        cmds.parent(fl, r)
        ce = cmds.polyPlane(w=w, h=dpt, sx=1, sy=1, name=name + "_Ceiling")[0]
        cmds.xform(ce, t=(x + w / 2.0, H, z + dpt / 2.0), ro=(180, 0, 0))
        assign(ce, "Ceiling")
        cmds.parent(ce, r)
        build_wall(r, "South", (x, 0, z), (1, 0, 0), w, sides["S"], wall_m, (0, 0, -1))
        build_wall(r, "North", (x, 0, z + dpt), (1, 0, 0), w, sides["N"], wall_m, (0, 0, 1))
        build_wall(r, "West", (x, 0, z), (0, 0, 1), dpt, sides["W"], wall_m, (-1, 0, 0))
        build_wall(r, "East", (x + w, 0, z), (0, 0, 1), dpt, sides["E"], wall_m, (1, 0, 0))
    # roof slab + ground outside
    roof = box("Roof", 1400, 20, 950, 675, H + 10, 450, "Ceiling", bevel=0)
    ground = cmds.polyPlane(w=6000, h=6000, name="Ground")[0]
    cmds.xform(ground, t=(675, -1, 450))
    assign(ground, "Grass")
    cmds.parent(roof, ground, house)
    return house


# ------------------------------------------------------------------ furniture & decor

def legs(prefix, w, d, h, inset, m, r=1.6):
    return [cyl(prefix + "Leg", r, h, sx * (w / 2 - inset), h / 2, sz * (d / 2 - inset), m, sa=16)
            for sx in (-1, 1) for sz in (-1, 1)]


def sofa():
    o = []
    o += legs("Sofa", 220, 88, 12, 8, "Walnut", 2.0)
    o.append(box("SofaBase", 228, 28, 92, 0, 26, 0, "LinenSand", bevel=3))
    for i, sx in enumerate((-71, 0, 71)):
        o.append(soft("SeatCushion", 70, 16, 72, sx, 47, 6, "LinenSand"))
        o.append(soft("BackCushion", 70, 46, 20, sx, 72, -32, "LinenSand", rx=-10))
    for sx in (-104, 104):
        o.append(soft("Arm", 20, 50, 92, sx, 37, 0, "LinenSand", div=(2, 3, 4)))
    o.append(soft("Pillow", 44, 44, 14, -80, 70, -14, "VelvetGreen", rx=-15, ry=12, rz=6))
    o.append(soft("Pillow", 44, 44, 14, 78, 70, -14, "Terracotta", rx=-15, ry=-10, rz=-5))
    throw = cmds.polyPlane(w=60, h=110, sx=10, sy=20, name="Throw")[0]
    deform(throw, lambda x, y, z: (x, 6 * math.sin(z / 18.0) * 0.4 - (0 if z < 20 else (z - 20) * 0.9), z))
    cmds.xform(throw, t=(-60, 56, 10), ro=(0, 8, 0))
    assign(throw, "LinenWhite")
    o.append(throw)
    return o


def armchair():
    o = []
    o += legs("Chair", 70, 70, 16, 6, "Walnut", 1.8)
    o.append(box("ChairBase", 78, 24, 80, 0, 28, 0, "VelvetGreen", bevel=3))
    o.append(soft("ChairSeat", 60, 14, 66, 0, 46, 5, "VelvetGreen"))
    o.append(soft("ChairBack", 78, 50, 16, 0, 70, -32, "VelvetGreen", rx=-12))
    for sx in (-35, 35):
        o.append(soft("ChairArm", 12, 30, 78, sx, 52, 0, "VelvetGreen", div=(2, 2, 4)))
    return o


def coffee_table():
    o = [cyl("CTTop", 55, 4, 0, 40, 0, "MarbleWhite", sa=64, bevel=1.0)]
    for i in range(3):
        a = i * 2 * math.pi / 3
        o.append(cyl("CTLeg", 1.6, 38, 38 * math.cos(a), 19, 38 * math.sin(a), "Brass", sa=16))
    o.append(pipe("CTRing", 39, 1.0, 1.2, 0, 10, 0, "Brass"))
    o.append(box("Book", 24, 3, 32, 10, 43.5, -10, "Book1", bevel=0.3, ry=15))
    o.append(box("Book", 22, 2.5, 30, 10, 46.2, -10, "Book4", bevel=0.3, ry=8))
    o.append(cyl("Bowl", 12, 7, -22, 45.5, 12, "CeramicDark", bevel=1.0))
    o.append(box("TVRemote", 5, 1.6, 17, 25, 42.8, 18, "BlackMetal", bevel=0.6, ry=-20))
    return o


def side_table():
    return [cyl("STTop", 24, 3, 0, 55, 0, "MarbleBlack", bevel=0.8),
            cyl("STStem", 2.2, 54, 0, 27, 0, "BlackMetal"),
            cyl("STBase", 16, 2, 0, 1, 0, "BlackMetal", bevel=0.6)]


def lamp_light(name, x, y, z, exposure=13.5, radius=4.0, temp=3300):
    tr, shape = new_light("pointLight", name)
    safe_set(shape + ".decayRate", 2)
    marker = cmds.group(empty=True, name="LM_" + name)
    cmds.xform(marker, t=(x, y, z))
    tr = cmds.parent(tr, marker)[0]
    tr = cmds.ls(tr, long=True)[0]
    shape = cmds.listRelatives(tr, shapes=True, fullPath=True)[0]
    cmds.xform(tr, t=(0, 0, 0), os=True)
    if ARNOLD:
        for a, v in (("aiExposure", exposure), ("aiRadius", radius), ("aiUseColorTemperature", 1),
                     ("aiColorTemperature", temp), ("aiSamples", 2)):
            try:
                cmds.setAttr(shape + "." + a, v)
            except Exception:
                pass
    return marker


def floor_lamp():
    o = [cyl("LampBase", 16, 2.5, 0, 1.25, 0, "MarbleBlack", bevel=0.8),
         cyl("LampPole", 1.2, 150, 0, 76, 0, "Brass", sa=16),
         pipe("LampShade", 22, 18, 0.3, 0, 158, 0, "LampShade"),
         sphere("Bulb", 3.0, 0, 156, 0, "Bulb"),
         lamp_light("FloorLampLight", 0, 156, 0, 14.0)]
    return o


def table_lamp(prefix):
    return [sphere(prefix + "LampBody", 10, 0, 12, 0, "Ceramic", sy=1.1),
            cyl(prefix + "LampNeck", 1.2, 14, 0, 28, 0, "Brass", sa=16),
            pipe(prefix + "LampShade", 14, 13, 0.3, 0, 40, 0, "LampShade"),
            sphere(prefix + "Bulb", 2.2, 0, 38, 0, "Bulb"),
            lamp_light(prefix + "LampLight", 0, 38, 0, 12.5, 3.0)]


def tv_wall():
    o = [box("TVPanel", 260, H - 2, 3, 0, H / 2.0, 1.5, "MarbleBlack", bevel=0.3)]
    o += legs("TVUnit", 200, 40, 14, 6, "Brass", 1.4)
    o.append(box("TVUnit", 210, 34, 42, 0, 31, 24, "Walnut", bevel=0.8))
    for sx in (-70, 0, 70):
        o.append(box("TVUnitFront", 68, 30, 1, sx, 31, 45.4, "Walnut", bevel=0.4))
    o.append(box("TVFrame", 145, 83, 3, 0, 128, 6, "BlackMetal", bevel=0.4))
    o.append(box("TVScreen", 142, 80, 0.4, 0, 128, 7.6, "Screen", bevel=0))
    o.append(cyl("Vase", 7, 30, -80, 63, 26, "CeramicDark", bevel=1.0))
    o.append(box("Speaker", 22, 12, 18, 80, 54, 26, "Lacquer", bevel=1.5))
    return o


def bookshelf():
    o = [box("ShelfSideL", 3, 200, 35, -48.5, 100, 0, "Walnut", bevel=0.4),
         box("ShelfSideR", 3, 200, 35, 48.5, 100, 0, "Walnut", bevel=0.4),
         box("ShelfBack", 100, 200, 1.5, 0, 100, -16.5, "Walnut", bevel=0)]
    for i in range(6):
        y = 2 + i * 39
        o.append(box("Shelf", 94, 2.5, 33, 0, y, 0, "Walnut", bevel=0.3))
        if i < 5:
            x = -44.0
            while x < 20 + random.uniform(-15, 15):
                bw = random.uniform(2.2, 4.5)
                bh = random.uniform(22, 30)
                o.append(box("Book", bw, bh, random.uniform(17, 23), x + bw / 2, y + 1.25 + bh / 2,
                             random.uniform(-2, 2), "Book%d" % random.randint(0, 6), bevel=0.3))
                x += bw + 0.3
            if i % 2 == 0:
                o.append(cyl("ShelfVase", 6, 16, 33, y + 9.25, 0, "Ceramic", bevel=0.8))
            else:
                o.append(sphere("ShelfOrb", 6, 33, y + 7.25, 0, "Brass"))
    return o


def leaf(name, length, width, bend, cup=0.15):
    lf = cmds.polyPlane(w=1, h=1, sx=4, sy=8, name=name)[0]

    def f(x, y, z):
        t = z + 0.5                      # 0 at base, 1 at tip
        wv = math.sin(math.pi * min(max(t, 0.0), 1.0) ** 0.8) * width
        nx = x * wv
        return (nx, -bend * t * t * length + cup * abs(nx), t * length)

    deform(lf, f)
    assign(lf, "Leaf")
    cmds.delete(lf, ch=True)
    return lf


def plant(prefix, height=120, pot_r=20, kind="broad"):
    o = [cyl(prefix + "Pot", pot_r, pot_r * 1.6, 0, pot_r * 0.8, 0, "Clay" if kind == "broad" else "Ceramic", bevel=1.0),
         cyl(prefix + "Soil", pot_r - 1.5, 1, 0, pot_r * 1.6 - 1.5, 0, "Soil")]
    n = 14 if kind == "broad" else 40
    for i in range(n):
        a = random.uniform(0, 360)
        tilt = random.uniform(10, 55)
        h = random.uniform(0.45, 1.0) * height
        stem = cyl(prefix + "Stem", 0.5 if kind == "broad" else 0.3, h, 0, h / 2, 0, "Stem", sa=8)
        cmds.xform(stem, piv=(0, 0, 0), ws=True)
        cmds.xform(stem, t=(0, pot_r * 1.6, 0), ro=(tilt, a, 0))
        if kind == "broad":
            lf = leaf(prefix + "Leaf", random.uniform(28, 40), random.uniform(14, 20), random.uniform(0.15, 0.35))
        else:
            lf = leaf(prefix + "Leaf", random.uniform(9, 13), random.uniform(2.5, 3.5), 0.1)
        tip_y = pot_r * 1.6 + h * math.cos(math.radians(tilt))
        tip_r = h * math.sin(math.radians(tilt))
        tx = tip_r * math.sin(math.radians(a))
        tz = tip_r * math.cos(math.radians(a))
        cmds.xform(lf, t=(tx, tip_y, tz), ro=(-random.uniform(10, 40), a, random.uniform(-20, 20)))
        o += [stem, lf]
    return o


def art(prefix, canvas_mat, w, h):
    return [box(prefix + "Frame", w + 6, h + 6, 3.5, 0, 0, 1.75, "Ash", bevel=0.4),
            box(prefix + "Mat", w + 1, h + 1, 0.5, 0, 0, 3.6, "LinenWhite", bevel=0),
            box(prefix + "Canvas", w - 8, h - 8, 0.4, 0, 0, 3.9, canvas_mat, bevel=0, uv="z")]


def rug(w, d):
    o = cmds.polyCube(w=w, h=1.2, d=d, name="Rug")[0]
    cmds.polyBevel3(o, offset=0.5, offsetAsFraction=False, segments=2, autoFit=True, worldSpace=True)
    cmds.polyProjection(o + ".f[*]", type="Planar", md="y", ibd=True)
    cmds.xform(o, t=(0, 0.6, 0))
    assign(o, "Rug")
    cmds.delete(o, ch=True)
    return [o]


def curtains_for_windows():
    out = []
    for (c, d, w, sill, h, outward, parent) in WINDOWS:
        along_x = abs(d[0]) > 0.5
        top = sill + h + 15
        length = min(top - 1.0, H - 5)
        for side in (-1, 1):
            cw = 70.0
            pl = cmds.polyPlane(w=cw, h=length, sx=60, sy=6, ax=(0, 0, 1), name="Curtain")[0]
            ph = random.uniform(0, 3)
            deform(pl, lambda x, y, z, ph=ph: (x, y, z + 4.0 * math.sin(x / 5.5 + ph)))
            assign(pl, "Curtain")
            cmds.delete(pl, ch=True)
            off = side * (w / 2.0 + cw / 2.0 - 15)
            inward = -1  # put curtains on the room side of the wall
            cx = c[0] + (d[0] * off) - outward[0] * (T / 2.0 + 9)
            cz = c[2] + (d[2] * off) - outward[2] * (T / 2.0 + 9)
            cmds.xform(pl, t=(cx, top - length / 2.0, cz), ro=(0, 0 if along_x else 90, 0))
            out.append(pl)
        rod = cyl("CurtainRod", 1.2, w + 170, 0, 0, 0, "BlackMetal", rz=90, sa=16)
        cmds.xform(rod, t=(c[0] - outward[0] * (T / 2.0 + 9), top + 4, c[2] - outward[2] * (T / 2.0 + 9)),
                   ro=(90, 90 if along_x else 0, 0))
        out.append(rod)
    group("Curtains", out)


def dining_table():
    o = [box("DTTop", 200, 5, 95, 0, 73.5, 0, "Walnut", bevel=1.2)]
    for sx in (-70, 70):
        o.append(box("DTLeg", 8, 71, 70, sx, 35.5, 0, "Walnut", bevel=0.8))
    o.append(box("DTRail", 140, 6, 6, 0, 20, 0, "Walnut", bevel=0.6))
    o.append(cyl("Bowl", 18, 8, 0, 80, 0, "Ceramic", bevel=1.5))
    for i, (bx, bz) in enumerate(((-6, 3), (5, -4), (2, 6))):
        o.append(sphere("Fruit", 4.5, bx, 84, bz, "Terracotta" if i != 1 else "Stem"))
    for sx in (-60, 60):
        o.append(cyl("Candle", 2.2, 22, sx, 87, 0, "Ceramic"))
        o.append(cyl("Candlestick", 4, 6, sx, 79, 0, "Brass", bevel=0.5))
    return o


def dining_chair():
    o = []
    for sx in (-20, 20):
        for sz in (-19, 19):
            lg = cyl("DCLeg", 1.6, 46, sx, 23, sz, "Ash", sa=12)
            o.append(lg)
    o.append(box("DCSeatFrame", 46, 4, 44, 0, 46, 0, "Ash", bevel=0.6))
    o.append(soft("DCSeat", 44, 6, 42, 0, 50, 1, "LinenGrey", div=(3, 1, 3)))
    for sx in (-20, 20):
        o.append(box("DCBackPost", 3, 40, 3, sx, 66, -20, "Ash", bevel=0.5, rx=-8))
    o.append(soft("DCBack", 44, 20, 5, 0, 78, -22, "LinenGrey", rx=-8, div=(3, 2, 1)))
    return o


def pendant(prefix, drop):
    return [cyl(prefix + "Cord", 0.3, drop, 0, H - drop / 2.0, 0, "BlackMetal", sa=8),
            cyl(prefix + "Canopy", 5, 2, 0, H - 1, 0, "Brass"),
            sphere(prefix + "Globe", 14, 0, H - drop - 12, 0, "FrostedGlass"),
            lamp_light(prefix + "Light", 0, H - drop - 12, 0, 14.0, 5.0)]


def sideboard():
    o = legs("SB", 170, 40, 18, 6, "Brass", 1.3)
    o.append(box("SBBody", 180, 62, 45, 0, 49, 0, "Walnut", bevel=0.8))
    for sx in (-60, 0, 60):
        o.append(box("SBFront", 58, 58, 1, sx, 49, 22.8, "Walnut", bevel=0.4))
        o.append(box("SBHandle", 14, 1.2, 1.5, sx, 70, 24, "Brass", bevel=0.3))
    o.append(cyl("SBVase", 9, 38, -55, 99, 0, "Ceramic", bevel=1.0))
    o.append(box("SBTray", 40, 2, 25, 40, 81, 0, "MarbleWhite", bevel=0.5))
    return o


def base_cabinets(length, with_sink_at=None, with_hob_at=None):
    o = [box("Plinth", length, 10, 55, 0, 5, -2.5, "Aluminium", bevel=0)]
    n = max(1, int(round(length / 60.0)))
    dw = length / n
    for i in range(n):
        x = -length / 2.0 + dw * (i + 0.5)
        o.append(box("CabDoor", dw - 0.4, 76, 2, x, 48, 28, "LacquerSage", bevel=0.3))
        o.append(box("CabHandle", dw * 0.6, 1.2, 2, x, 84, 29.5, "Brass", bevel=0.4))
    o.append(box("CabBody", length, 76, 56, 0, 48, -1, "LacquerSage", bevel=0))
    o.append(box("Countertop", length + 2, 3, 64, 0, 87.5, 1, "MarbleWhite", bevel=0.4))
    if with_sink_at is not None:
        o.append(box("Sink", 60, 1, 42, with_sink_at, 89.1, 2, "Steel", bevel=0.5))
        o.append(cyl("Tap", 1.6, 34, with_sink_at, 106, -22, "Brass", sa=16))
        o.append(cyl("Spout", 1.4, 22, with_sink_at, 122, -12, "Brass", rx=90, sa=16))
        o.append(cyl("TapLever", 0.8, 8, with_sink_at + 5, 112, -22, "Brass", rz=70, sa=12))
    if with_hob_at is not None:
        o.append(box("Hob", 60, 0.6, 50, with_hob_at, 89.3, 2, "BlackGlass", bevel=0.2))
        for hx, hz in ((-15, -10), (15, -10), (-15, 12), (15, 12)):
            o.append(pipe("Ring", 7, 0.1, 0.3, with_hob_at + hx, 89.7, hz, "Steel"))
    return o


def kitchen():
    out = []
    # north run (sink under the window)
    out.append(group("Counter_North", base_cabinets(350, with_sink_at=0), 1175, 0, 470, 180))
    # backsplash
    out.append(box("Backsplash", 350, 25, 1, 1175, 102.5, 492, "Subway", bevel=0, tile=60))
    # south run with fridge column, hob and upper cabinets
    sc = base_cabinets(270, with_hob_at=70)
    out.append(group("Counter_South", sc, 1215, 0, 30, 0))
    out.append(box("FridgeColumn", 78, 230, 62, 1048, 115, 31, "LacquerSage", bevel=0.5))
    out.append(box("FridgeHandle", 2, 120, 3, 1082, 120, 63.5, "Brass", bevel=0.5))
    out.append(box("UpperCabs", 270, 75, 35, 1215, 197.5, 17.5, "LacquerSage", bevel=0.4))
    out.append(box("Backsplash", 270, 60, 1, 1215, 119, 8, "Subway", bevel=0, tile=60))
    out.append(box("Hood", 70, 30, 40, 1285, 145, 22, "Steel", bevel=1.5))
    # island with waterfall marble
    isl = [box("IslandBody", 170, 86, 70, 0, 43, 0, "Walnut", bevel=0.5),
           box("IslandTop", 190, 4, 95, 0, 88, 0, "MarbleWhite", bevel=0.5),
           box("IslandFallL", 4, 86, 95, -93, 43, 0, "MarbleWhite", bevel=0.5),
           box("IslandFallR", 4, 86, 95, 93, 43, 0, "MarbleWhite", bevel=0.5),
           cyl("FruitBowl", 15, 7, 30, 93.5, 0, "CeramicDark", bevel=1.0),
           box("Board", 40, 2, 25, -40, 91, 5, "Ash", bevel=0.6)]
    out.append(group("Island", isl, 1175, 0, 250, 0))
    for sx in (-55, 0, 55):
        st = [cyl("StoolSeat", 19, 5, 0, 70, 0, "Walnut", bevel=1.0),
              pipe("StoolRing", 15, 0.8, 1.0, 0, 28, 0, "Brass")]
        for i in range(4):
            a = i * math.pi / 2 + math.pi / 4
            lg = cyl("StoolLeg", 1.2, 70, 14 * math.cos(a), 34, 14 * math.sin(a), "BlackMetal", sa=12)
            st.append(lg)
        out.append(group("Stool", st, 1175 + sx, 0, 330, 0))
    for sx in (-50, 50):
        out.append(group("IslandPendant", pendant("IP", 95), 1175 + sx, 0, 250, 0))
    out.append(group("KitchenPlant", plant("KP", 45, 10, "fine"), 1320, 90, 450, 0))
    return out


def bed():
    o = [box("BedFrame", 196, 26, 216, 0, 17, 0, "Walnut", bevel=1.0)]
    o += legs("Bed", 180, 200, 6, 12, "Walnut", 2.5)
    o.append(soft("Mattress", 182, 24, 200, 0, 42, 4, "LinenWhite", div=(6, 2, 6)))
    duvet = cmds.polyCube(w=200, h=8, d=150, sx=20, sy=1, sz=16, name="Duvet")[0]
    deform(duvet, lambda x, y, z: (min(max(x, -96.0), 96.0), y - max(0.0, abs(x) - 88) * 2.2 + 1.2 * math.sin(z / 9.0 + x / 23.0), z))
    cmds.polySmooth(duvet, dv=1)
    cmds.xform(duvet, t=(0, 57, 30))
    assign(duvet, "LinenGrey")
    cmds.delete(duvet, ch=True)
    o.append(duvet)
    o.append(soft("DuvetFold", 196, 7, 30, 0, 60, -55, "LinenWhite", div=(6, 1, 2)))
    o.append(soft("Throw", 200, 3, 45, 0, 62, 70, "Terracotta", div=(6, 1, 2)))
    for sx in (-45, 45):
        o.append(soft("Pillow", 72, 16, 45, sx, 62, -82, "LinenWhite", rx=-25))
    o.append(soft("Cushion", 50, 30, 12, 0, 66, -68, "VelvetGreen", rx=-15))
    # upholstered channel headboard
    for i in range(6):
        o.append(soft("HeadboardChannel", 32, 110, 10, -80 + i * 32, 85, -110, "LinenSand", div=(2, 4, 1)))
    return o


def nightstand(prefix):
    o = [box(prefix + "NSBody", 50, 45, 40, 0, 32.5, 0, "Walnut", bevel=0.6),
         box(prefix + "NSDrawer", 46, 18, 1, 0, 42, 20.4, "Walnut", bevel=0.4),
         box(prefix + "NSPull", 12, 1.2, 1.5, 0, 42, 21.5, "Brass", bevel=0.3)]
    o += legs(prefix + "NS", 44, 34, 10, 4, "Brass", 1.2)
    lamp = table_lamp(prefix)
    for l in lamp:
        cmds.move(0, 55, -5, l, relative=True)
    o += lamp
    o.append(box(prefix + "Book", 16, 3, 23, 12, 56.5, 8, "Book2", bevel=0.3, ry=-12))
    return o


def wardrobe():
    o = [box("WRBody", 180, 230, 60, 0, 115, 0, "Ash", bevel=0.6)]
    for i, sx in enumerate((-60, 0, 60)):
        o.append(box("WRDoor", 59, 226, 1.2, sx, 115, 30.4, "Ash", bevel=0.4))
        o.append(box("WRHandle", 1.5, 40, 2.5, sx + (26 if i < 2 else -26), 110, 31.8, "Brass", bevel=0.5))
    return o


def slat_wall(length):
    o = [box("SlatBacking", 2, H - 2, length, 0, H / 2.0, 0, "BlackMetal", bevel=0)]
    z = -length / 2.0 + 2
    while z < length / 2.0 - 2:
        o.append(box("Slat", 3, H - 4, 3.2, 2.5, H / 2.0, z, "Walnut", bevel=0.3))
        z += 6.0
    return o


def build_furniture():
    furn = cmds.group(empty=True, name="Furniture")
    # living room (TV wall on the north side, sofa facing it)
    lr = cmds.group(empty=True, name="LivingRoom_Furniture", parent=furn)
    group("TVWall", tv_wall(), 400, 0, 492.5, 180, lr)
    group("Rug", rug(300, 220), 400, 0, 300, 0, lr)
    group("Sofa", sofa(), 400, 0, 165, 0, lr)
    group("CoffeeTable", coffee_table(), 400, 0, 300, 0, lr)
    group("SideTable", side_table(), 540, 0, 160, 0, lr)
    group("Armchair", armchair(), 210, 0, 300, 70, lr)
    group("FloorLamp", floor_lamp(), 220, 0, 175, 0, lr)
    group("Bookshelf", bookshelf(), 26, 0, 410, 90, lr)
    group("Plant_Living", plant("LP", 130, 22, "broad"), 555, 0, 460, 0, lr)
    group("Plant_Corner", plant("LC", 150, 18, "fine"), 40, 0, 50, 0, lr)
    group("Art_Living", art("AL", "Canvas01", 70, 95), 7.5 + 0.1, 160, 90, 90, lr)
    # dining
    dn = cmds.group(empty=True, name="Dining_Furniture", parent=furn)
    group("DiningTable", dining_table(), 800, 0, 260, 0, dn)
    for i, sx in enumerate((-60, 0, 60)):
        group("DiningChair", dining_chair(), 800 + sx, 0, 200, 0, dn)
        group("DiningChair", dining_chair(), 800 + sx, 0, 320, 180, dn)
    for sx in (-55, 0, 55):
        group("Pendant", pendant("DP", 110), 800 + sx, 0, 260, 0, dn)
    group("Sideboard", sideboard(), 800, 0, 470, 180, dn)
    group("Art_Dining1", art("AD1", "Canvas02", 60, 80), 765, 150, 492.4, 180, dn)
    group("Art_Dining2", art("AD2", "Canvas03", 60, 80), 840, 150, 492.4, 180, dn)
    group("Plant_Dining", plant("DPL", 120, 20, "broad"), 960, 0, 460, 0, dn)
    # kitchen
    kt = cmds.group(empty=True, name="Kitchen_Furniture", parent=furn)
    for g in kitchen():
        cmds.parent(g, kt)
    # bedroom (bed against the west wall with a walnut slat feature wall)
    bd = cmds.group(empty=True, name="Bedroom_Furniture", parent=furn)
    group("SlatWall", slat_wall(300), 7.5, 0, 700, 0, bd)
    group("Rug", rug(240, 300), 160, 0, 700, 90, bd)
    group("Bed", bed(), 128, 0, 700, 90, bd)
    group("Nightstand_L", nightstand("L"), 35, 0, 565, 90, bd)
    group("Nightstand_R", nightstand("R"), 35, 0, 835, 90, bd)
    group("Wardrobe", wardrobe(), 390, 0, 538, 0, bd)
    group("ReadingChair", armchair(), 420, 0, 830, 200, bd)
    group("Plant_Bedroom", plant("BP", 110, 18, "broad"), 465, 0, 640, 0, bd)
    curtains_for_windows()
    return furn


def ceiling_fan(prefix):
    o = [cyl(prefix + "Canopy", 8, 4, 0, H - 2, 0, "Brass", bevel=0.8),
         cyl(prefix + "Downrod", 1.2, 30, 0, H - 19, 0, "Brass", sa=16)]
    rotor = [cyl("FanMotor", 11, 14, 0, 0, 0, "Brass", bevel=2.0),
             sphere("FanCap", 6, 0, -8, 0, "Brass", sy=0.6)]
    for i in range(5):
        a = i * 72.0
        r = math.radians(a)
        rotor.append(box("FanBlade", 58, 1.2, 13, 40 * math.cos(r), -2, -40 * math.sin(r), "Walnut", bevel=0.4,
                         ry=a, rx=0))
        rotor.append(box("FanIron", 16, 1.5, 4, 12 * math.cos(r), -1, -12 * math.sin(r), "Brass", bevel=0.4,
                         ry=a))
    rg = group("FanRotor", rotor, 0, H - 40, 0, 0)
    o.append(rg)
    return o


def wall_switch(name, x, z, ry, double=False):
    o = [box(name + "_Plate", 9 if not double else 15, 9, 1.0, 0, 0, 0.5, "Lacquer", bevel=0.3)]
    if double:
        o.append(box(name + "_Rocker", 3.0, 5, 1.0, -3, 0, 1.4, "Lacquer", bevel=0.4))
        o.append(box(name + "_Rocker", 3.0, 5, 1.0, 3, 0, 1.4, "Lacquer", bevel=0.4))
    else:
        o.append(box(name + "_Rocker", 4.0, 5, 1.0, 0, 0, 1.4, "Lacquer", bevel=0.4))
    return group(name, o, x, 120, z, ry)


def build_vr_extras():
    ex = cmds.group(empty=True, name="Interactive")
    group("CeilingFan_LivingRoom", ceiling_fan("FL"), 300, 0, 250, 0, ex)
    group("CeilingFan_Bedroom", ceiling_fan("FB"), 250, 0, 700, 0, ex)
    # light switches (room) and fan switches; inner wall faces at +-7.5 cm
    cmds.parent(wall_switch("Switch_LivingRoom", 216, 492.4, 180), ex)
    cmds.parent(wall_switch("FanSwitch_LivingRoom", 232, 492.4, 180), ex)
    cmds.parent(wall_switch("Switch_Dining", 625, 7.6, 0), ex)
    cmds.parent(wall_switch("Switch_Kitchen", 1342.4, 395, -90), ex)
    cmds.parent(wall_switch("Switch_Bedroom", 216, 507.6, 0), ex)
    cmds.parent(wall_switch("FanSwitch_Bedroom", 232, 507.6, 0), ex)
    # spawn point and look target for the VR rig
    sp = cmds.group(empty=True, name="Spawn_Point", parent=MARKERS[0])
    cmds.xform(sp, t=(460, 0, 110))
    lt = cmds.group(empty=True, name="Look_Target", parent=MARKERS[0])
    cmds.xform(lt, t=(400, 120, 490))
    return ex


def export_for_unity(path):
    if not cmds.pluginInfo("fbxmaya", q=True, loaded=True):
        cmds.loadPlugin("fbxmaya")
    import maya.mel as mel
    cmds.select(["House", "Furniture", "Curtains", "Fixtures", "Markers", "Interactive"], replace=True)
    folder = os.path.dirname(path)
    if not os.path.isdir(folder):
        os.makedirs(folder)
    for cmd in ("FBXResetExport", "FBXExportSmoothingGroups -v true", "FBXExportSmoothMesh -v false",
                "FBXExportTangents -v false", "FBXExportCameras -v false", "FBXExportLights -v false",
                "FBXExportInputConnections -v false", "FBXExportEmbeddedTextures -v false",
                "FBXExportUpAxis y", "FBXExportConvertUnitString cm"):
        try:
            mel.eval(cmd)
        except Exception as e:
            print("FBX option failed:", cmd, e)
    mel.eval('FBXExport -f "%s" -s' % path.replace("\\", "/"))
    cmds.select(clear=True)
    print("Exported FBX to " + path)


# ------------------------------------------------------------------ lighting, cameras, render settings

def area_light(name, x, z, sx, sz, exposure, temp=4800):
    tr, shape = new_light("aiAreaLight", name)
    cmds.xform(tr, t=(x, H - 2, z), ro=(-90, 0, 0), s=(sx / 2.0, sz / 2.0, 1))
    for a, v in (("exposure", exposure), ("aiExposure", exposure), ("aiUseColorTemperature", 1),
                 ("aiColorTemperature", temp), ("aiSamples", 2)):
        safe_set(shape + "." + a, v)
    return tr


def room_of(x, z):
    for name, rx, rz, w, d, _f, _w, _s in ROOMS:
        if rx <= x <= rx + w and rz <= z <= rz + d:
            return name
    return "Outside"


def downlight(name, x, z, exposure=17.0):
    trim = cyl(name + "_Trim", 5, 1, x, H - 0.5, z, "Steel")
    cmds.parent(trim, FIXTURES[0])
    mk = cmds.group(empty=True, name="LM_%s_Down" % room_of(x, z))
    cmds.xform(mk, t=(x, H - 3, z))
    cmds.parent(mk, MARKERS[0])
    tr, shape = new_light("spotLight", name)
    for a, v in (("coneAngle", 80), ("penumbraAngle", 20), ("dropoff", 2), ("decayRate", 2)):
        safe_set(shape + "." + a, v)
    cmds.xform(tr, t=(x, H - 2, z), ro=(-90, 0, 0))
    for a, v in (("aiExposure", exposure), ("aiRadius", 2.5), ("aiUseColorTemperature", 1),
                 ("aiColorTemperature", 3900), ("aiSamples", 2)):
        try:
            cmds.setAttr(shape + "." + a, v)
        except Exception:
            pass
    return [tr]


def build_lighting():
    lights = cmds.group(empty=True, name="Lighting")
    if not ARNOLD:
        d = cmds.directionalLight(name="Sun", intensity=1.5)
        cmds.xform(cmds.listRelatives(d, parent=True)[0], ro=(-40, -35, 0))
        return lights
    sky_tr, sky_shape = new_light("aiSkyDomeLight", "SkyDome")
    phys = cmds.shadingNode("aiPhysicalSky", asTexture=True, name="PhysicalSky")
    for a, v in (("elevation", 32), ("azimuth", 210), ("intensity", 3.0), ("sunSize", 0.8)):
        safe_set(phys + "." + a, v)
    cmds.connectAttr(phys + ".outColor", sky_shape + ".color", force=True)
    safe_set(sky_shape + ".aiSamples", 3)
    safe_set(sky_shape + ".camera", 1.0)
    cmds.parent(sky_tr, lights)
    for (name, x, z, w, d) in (("LivingFill", 300, 250, 260, 200), ("DiningFill", 800, 250, 180, 160),
                               ("KitchenFill", 1175, 250, 150, 200), ("BedroomFill", 250, 700, 200, 160)):
        cmds.parent(area_light(name, x, z, w, d, 15.5), lights)
    dl = []
    for (x, z) in ((150, 120), (450, 120), (150, 400), (650, 120), (950, 120), (1060, 130), (1290, 130),
                   (1060, 400), (1290, 400), (120, 560), (380, 840)):
        dl += downlight("Downlight", x, z)
    group("Downlights", dl, parent=lights)
    return lights


def look_at_camera(name, pos, target, focal=22.0):
    cam, shape = cmds.camera(focalLength=focal, horizontalFilmAperture=1.417, verticalFilmAperture=0.797)
    cam = cmds.rename(cam, name)
    shape = cmds.listRelatives(cam, shapes=True)[0]
    dx, dy, dz = (target[i] - pos[i] for i in range(3))
    ry = math.degrees(math.atan2(-dx, -dz))
    rx = math.degrees(math.atan2(dy, math.sqrt(dx * dx + dz * dz)))
    cmds.xform(cam, t=pos, ro=(rx, ry, 0))
    cmds.setAttr(shape + ".renderable", 1)
    cmds.setAttr(shape + ".nearClipPlane", 1)
    cmds.setAttr(shape + ".farClipPlane", 100000)
    return cam


def build_cameras():
    cams = [look_at_camera("cam_Living", (570, 150, 40), (250, 110, 420)),
            look_at_camera("cam_LivingToDining", (80, 150, 120), (900, 110, 330)),
            look_at_camera("cam_Dining", (980, 150, 30), (700, 90, 330)),
            look_at_camera("cam_Kitchen", (1020, 150, 140), (1300, 95, 430)),
            look_at_camera("cam_Bedroom", (470, 150, 880), (60, 90, 620))]
    group("Cameras", cams)
    try:
        cmds.setAttr("perspShape.renderable", 0)
    except Exception:
        pass
    return cams


def render_settings():
    cmds.setAttr("defaultResolution.width", 1920)
    cmds.setAttr("defaultResolution.height", 1080)
    cmds.setAttr("defaultResolution.deviceAspectRatio", 1.7777)
    if not ARNOLD:
        return
    try:
        import mtoa.core as core
        core.createOptions()
    except Exception:
        pass
    cmds.setAttr("defaultRenderGlobals.currentRenderer", "arnold", type="string")
    for a, v in (("AASamples", 5), ("GIDiffuseSamples", 3), ("GISpecularSamples", 2),
                 ("GITransmissionSamples", 2), ("GIDiffuseDepth", 2), ("GISpecularDepth", 2),
                 ("GITransmissionDepth", 8)):
        try:
            cmds.setAttr("defaultArnoldRenderOptions." + a, v)
        except Exception:
            pass
    try:
        cmds.setAttr("defaultArnoldDriver.ai_translator", "png", type="string")
    except Exception:
        pass


# ------------------------------------------------------------------ build

build_materials()
FIXTURES[0] = cmds.group(empty=True, name="Fixtures")
MARKERS[0] = cmds.group(empty=True, name="Markers")
build_architecture()
build_furniture()
build_vr_extras()
build_lighting()
build_cameras()
render_settings()

cmds.select(clear=True)
cmds.viewFit(all=True)
cmds.file(rename=SCENE)
cmds.file(save=True, type="mayaAscii", force=True)
print("ArchViz interior saved to " + SCENE)

UNITY_FBX = r"C:\Users\galib\OneDrive\Desktop\AR_VR\AR-VR-Final-Project\Assets\ArchViz\Models\ArchViz_Interior.fbx"
if os.path.isdir(os.path.dirname(os.path.dirname(os.path.dirname(UNITY_FBX)))):
    export_for_unity(UNITY_FBX)
