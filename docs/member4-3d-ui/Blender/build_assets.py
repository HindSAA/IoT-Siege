"""Build the IoT Siege member-4 low-poly asset pack with Blender 5.3.

Run with:
  blender.exe --background --factory-startup --python build_assets.py

All game attacks are represented as non-functional visual effects only.
"""

from pathlib import Path
import json
import math
import bpy
from mathutils import Vector


HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
MODELS = ROOT / "Models"
PREVIEWS = ROOT / "Previews"
MODELS.mkdir(parents=True, exist_ok=True)
PREVIEWS.mkdir(parents=True, exist_ok=True)

BLUE = (0.08, 0.52, 0.95, 1)
BLUE_LIGHT = (0.26, 0.72, 1.0, 1)
RED = (0.95, 0.20, 0.28, 1)
AMBER = (1.0, 0.56, 0.16, 1)
GREEN = (0.15, 0.78, 0.48, 1)
CYAN = (0.24, 0.86, 1.0, 1)
NAVY = (0.035, 0.07, 0.13, 1)
STEEL = (0.15, 0.22, 0.31, 1)
MID = (0.29, 0.38, 0.49, 1)
SAND = (0.65, 0.57, 0.42, 1)
CREAM = (0.88, 0.82, 0.69, 1)
WHITE = (0.88, 0.94, 1.0, 1)
BLACK = (0.025, 0.04, 0.065, 1)

MATS = {}
ASSETS = []
CURRENT_COLLECTION = None
CURRENT_ROOT = None
CURRENT_OBJECTS = []


def material(name, color, metallic=0.0, roughness=0.68, alpha=1.0, emission=0.0):
    key = (name, tuple(color), metallic, roughness, alpha, emission)
    if key in MATS:
        return MATS[key]
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = color
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Alpha"].default_value = alpha
    if "Emission Color" in bsdf.inputs:
        bsdf.inputs["Emission Color"].default_value = color
        bsdf.inputs["Emission Strength"].default_value = emission
    elif "Emission" in bsdf.inputs:
        bsdf.inputs["Emission"].default_value = color
    if alpha < 1 and hasattr(mat, "surface_render_method"):
        mat.surface_render_method = "DITHERED"
    MATS[key] = mat
    return mat


def track(obj, name=None, parent=True):
    if name:
        obj.name = name
    for coll in list(obj.users_collection):
        if coll != CURRENT_COLLECTION:
            coll.objects.unlink(obj)
    if CURRENT_COLLECTION and obj.name not in CURRENT_COLLECTION.objects:
        CURRENT_COLLECTION.objects.link(obj)
    if parent and CURRENT_ROOT and obj != CURRENT_ROOT:
        obj.parent = CURRENT_ROOT
    CURRENT_OBJECTS.append(obj)
    return obj


def as_material(mat):
    if isinstance(mat, (tuple, list)):
        color = tuple(mat)
        tag = "".join(f"{int(max(0, min(1, c)) * 255):02X}" for c in color[:3])
        return material("Palette_" + tag, color, emission=0.10)
    return mat


def set_mat(obj, mat):
    mat = as_material(mat)
    if mat:
        obj.data.materials.clear()
        obj.data.materials.append(mat)
    return obj


def box(name, loc, size, mat, bevel=0.035):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    obj = bpy.context.object
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    set_mat(obj, mat)
    if bevel:
        mod = obj.modifiers.new("Low-poly edge bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 1
        mod.profile = 0.5
    return track(obj, name)


def cylinder(name, loc, radius, depth, mat, vertices=12, rot=(0, 0, 0), bevel=0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = set_mat(bpy.context.object, mat)
    if bevel:
        mod = obj.modifiers.new("Edge bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 1
    return track(obj, name)


def sphere(name, loc, scale, mat, segments=12, rings=8):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=1, location=loc)
    obj = bpy.context.object
    obj.scale = scale
    set_mat(obj, mat)
    return track(obj, name)


def ico(name, loc, scale, mat, subdivisions=1):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivisions, radius=1, location=loc)
    obj = bpy.context.object
    obj.scale = scale
    set_mat(obj, mat)
    return track(obj, name)


def torus(name, loc, major, minor, mat, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_segments=24, minor_segments=6, major_radius=major, minor_radius=minor, location=loc, rotation=rot)
    return track(set_mat(bpy.context.object, mat), name)


def cone(name, loc, radius1, radius2, depth, mat, vertices=8):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius1, radius2=radius2, depth=depth, location=loc)
    return track(set_mat(bpy.context.object, mat), name)


def rod(name, a, b, radius, mat, vertices=8):
    start, end = Vector(a), Vector(b)
    direction = end - start
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=direction.length, location=(start + end) / 2)
    obj = bpy.context.object
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = direction.to_track_quat("Z", "Y")
    set_mat(obj, mat)
    return track(obj, name)


def label(name, body, loc, size, mat, rot=(math.pi / 2, 0, 0), align="CENTER"):
    bpy.ops.object.text_add(location=loc, rotation=rot)
    obj = bpy.context.object
    obj.data.body = body
    obj.data.size = size
    obj.data.align_x = align
    obj.data.align_y = "CENTER"
    obj.data.extrude = 0.001
    obj.data.bevel_depth = 0.0005
    obj.data.space_character = 1.05
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.convert(target="MESH")
    return track(bpy.context.object, name)


def mesh_obj(name, verts, faces, mat):
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(as_material(mat))
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    CURRENT_COLLECTION.objects.link(obj)
    if CURRENT_ROOT:
        obj.parent = CURRENT_ROOT
    CURRENT_OBJECTS.append(obj)
    return obj


def begin_asset(name, category, dimensions, position):
    global CURRENT_COLLECTION, CURRENT_ROOT, CURRENT_OBJECTS
    CURRENT_COLLECTION = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(CURRENT_COLLECTION)
    CURRENT_OBJECTS = []
    CURRENT_ROOT = bpy.data.objects.new(name + "_ROOT", None)
    CURRENT_ROOT.empty_display_type = "PLAIN_AXES"
    CURRENT_ROOT.empty_display_size = 0.18
    CURRENT_COLLECTION.objects.link(CURRENT_ROOT)
    CURRENT_OBJECTS.append(CURRENT_ROOT)
    CURRENT_ROOT.location = position
    CURRENT_ROOT["asset_category"] = category
    CURRENT_ROOT["unit_scale_m"] = 1.0
    CURRENT_ROOT["pivot"] = "bottom_center"
    CURRENT_ROOT["front_axis"] = "-Y"
    ASSETS.append({"name": name, "category": category, "dimensions_m": dimensions, "collection": CURRENT_COLLECTION.name})
    return CURRENT_ROOT


def finish_asset():
    global CURRENT_COLLECTION, CURRENT_ROOT, CURRENT_OBJECTS
    asset = ASSETS[-1]
    path = MODELS / (asset["name"] + ".glb")
    original_loc = CURRENT_ROOT.location.copy()
    CURRENT_ROOT.location = (0, 0, 0)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in CURRENT_OBJECTS:
        if obj.name in bpy.context.view_layer.objects:
            obj.select_set(True)
    bpy.context.view_layer.objects.active = CURRENT_ROOT
    bpy.ops.export_scene.gltf(
        filepath=str(path),
        export_format="GLB",
        use_selection=True,
        export_apply=True,
        export_animations=True,
    )
    CURRENT_ROOT.location = original_loc
    asset["file"] = str(path.relative_to(ROOT)).replace("\\", "/")
    CURRENT_COLLECTION = None
    CURRENT_ROOT = None
    CURRENT_OBJECTS = []


def animate(obj, frames):
    for frame, value in frames:
        obj.location = value
        obj.keyframe_insert(data_path="location", frame=frame)


def add_port_gate(x, port, service, status, y=-0.43, z=0.46):
    status_mat = {"EXPOSED": material("Risk Red", RED, emission=0.35), "REVIEW": material("Risk Amber", AMBER, emission=0.28), "SAFE": material("Risk Green", GREEN, emission=0.22)}[status]
    frame = material("Gate Frame", (0.13, 0.20, 0.29, 1), metallic=0.18)
    dark = material("Gate Interior", BLACK)
    box("Port gate shadow", (x, y - 0.016, z), (0.34, 0.05, 0.38), dark, 0.012)
    box("Gate left jamb", (x - 0.20, y, z), (0.07, 0.08, 0.46), frame, 0.012)
    box("Gate right jamb", (x + 0.20, y, z), (0.07, 0.08, 0.46), frame, 0.012)
    box("Gate lintel", (x, y, z + 0.23), (0.47, 0.08, 0.07), status_mat, 0.012)
    # A bright narrow opening reads as a lit gate from the AR camera.
    for i in range(3):
        box("Gate status slat", (x - 0.09 + i * 0.09, y - 0.055, z), (0.035, 0.018, 0.26), status_mat, 0.005)
    plate = material("Port plate", (0.07, 0.12, 0.19, 1))
    box("Port number plate", (x, y - 0.005, z + 0.32), (0.49, 0.035, 0.14), plate, 0.012)
    label("Port service label", f"{port} / {service.upper()}", (x, y - 0.032, z + 0.32), 0.055, WHITE)


def make_router(position=(0, 0, 0), name="Router_Device"):
    begin_asset(name, "device", (1.35, 0.78, 1.18), position)
    shell = material("Router Shell", (0.19, 0.27, 0.36, 1), metallic=0.22)
    dark = material("Router Face", (0.055, 0.085, 0.13, 1), metallic=0.12)
    box("Router base", (0, 0, 0.21), (1.32, 0.72, 0.36), shell, 0.08)
    box("Router front face", (0, -0.371, 0.20), (1.08, 0.025, 0.18), dark, 0.018)
    for i, c in enumerate((BLUE_LIGHT, GREEN, AMBER, RED)):
        sphere("Router indicator", (-0.35 + i * 0.23, -0.397, 0.21), (0.035, 0.018, 0.035), material("LED " + str(i), c, emission=0.4), 10, 6)
    for x in (-0.43, 0.43):
        rod("Router antenna", (x, 0.22, 0.36), (x * 1.08, 0.26, 1.12), 0.035, shell, 8)
        sphere("Antenna cap", (x * 1.08, 0.26, 1.12), (0.05, 0.05, 0.055), BLUE_LIGHT, 8, 5)
    box("Router top stripe", (0, 0, 0.405), (0.58, 0.035, 0.035), BLUE, 0.01)
    finish_asset()


def make_camera(position=(0, 0, 0), name="IP_Camera"):
    begin_asset(name, "device", (0.92, 0.72, 0.78), position)
    shell = material("Camera Shell", (0.72, 0.79, 0.84, 1), metallic=0.12)
    dark = material("Lens Housing", (0.07, 0.12, 0.18, 1), metallic=0.3)
    lens = material("Lens Glass", (0.08, 0.52, 0.74, 1), metallic=0.35, emission=0.22)
    box("Camera foot", (0, 0.08, 0.08), (0.34, 0.28, 0.14), STEEL, 0.035)
    rod("Camera mount", (0, 0.05, 0.14), (0, 0.05, 0.43), 0.055, MID)
    box("Camera body", (0, -0.03, 0.49), (0.82, 0.54, 0.40), shell, 0.09)
    cylinder("Camera lens rim", (0, -0.32, 0.50), 0.17, 0.08, dark, 16, rot=(math.pi / 2, 0, 0))
    sphere("Camera lens", (0, -0.375, 0.50), (0.115, 0.045, 0.115), lens, 12, 8)
    box("Camera status light", (0.30, -0.31, 0.64), (0.08, 0.025, 0.04), GREEN, 0.01)
    for i in range(5):
        box("Camera vent", (-0.26 + i * 0.13, 0.0, 0.708), (0.045, 0.22, 0.012), MID, 0.004)
    finish_asset()


def make_plug(position=(0, 0, 0), name="Smart_Plug"):
    begin_asset(name, "device", (0.60, 0.56, 0.75), position)
    body = material("Plug Ceramic", (0.87, 0.89, 0.88, 1), metallic=0.02)
    face = material("Plug Face", (0.10, 0.17, 0.24, 1), metallic=0.12)
    box("Plug body", (0, 0, 0.40), (0.54, 0.44, 0.66), body, 0.11)
    box("Plug faceplate", (0, -0.227, 0.41), (0.36, 0.025, 0.42), face, 0.05)
    sphere("Plug button", (0, -0.255, 0.50), (0.07, 0.025, 0.07), BLUE_LIGHT, 10, 6)
    sphere("Plug LED", (0.14, -0.255, 0.31), (0.025, 0.015, 0.025), GREEN, 8, 5)
    for x in (-0.14, 0.14):
        cylinder("Plug prong", (x, 0.25, 0.48), 0.035, 0.20, material("Plug Pins", (0.68, 0.73, 0.76, 1), metallic=0.75), 8, rot=(math.pi / 2, 0, 0))
    finish_asset()


def make_speaker(position=(0, 0, 0), name="Smart_Speaker"):
    begin_asset(name, "device", (0.78, 0.72, 1.02), position)
    body = material("Speaker Fabric", (0.18, 0.25, 0.34, 1), metallic=0.08)
    dark = material("Speaker Top", (0.05, 0.09, 0.14, 1))
    cyl = cylinder("Speaker body", (0, 0, 0.47), 0.36, 0.90, body, 16, bevel=0.05)
    torus("Speaker crown light", (0, 0, 0.92), 0.25, 0.025, BLUE_LIGHT)
    cylinder("Speaker top", (0, 0, 0.925), 0.30, 0.05, dark, 16)
    for row in range(4):
        for col in range(5):
            theta = math.radians(-75 + col * 37.5)
            z = 0.30 + row * 0.105
            x = 0.366 * math.sin(theta)
            y = -0.366 * math.cos(theta)
            sphere("Speaker grille perforation", (x, y, z), (0.018, 0.018, 0.018), MID, 6, 4)
    torus("Speaker base ring", (0, 0, 0.045), 0.27, 0.028, STEEL)
    finish_asset()


def make_fortress(position=(0, 0, 0), name="Port_House_Fortress"):
    begin_asset(name, "fortress", (2.2, 1.45, 1.92), position)
    stone = material("Fortress Graphite", (0.16, 0.24, 0.33, 1), metallic=0.18)
    roof = material("Fortress Roof", (0.07, 0.13, 0.22, 1), metallic=0.12)
    trim = material("Cool Trim", (0.37, 0.50, 0.63, 1), metallic=0.25)
    blue_flag = material("Blue Flag", BLUE)
    # Floating port-house deck and rear keep.
    box("Fortress deck", (0, 0, 0.10), (2.08, 1.26, 0.20), roof, 0.07)
    box("Keep body", (0, 0.16, 0.77), (1.75, 0.86, 1.18), stone, 0.07)
    box("Keep roof slab", (0, 0.16, 1.40), (1.96, 1.05, 0.17), roof, 0.05)
    for x in (-0.82, 0.82):
        box("Corner tower", (x, 0.20, 1.55), (0.24, 0.30, 0.24), trim, 0.035)
        cone("Corner cap", (x, 0.20, 1.73), 0.17, 0.015, 0.16, roof, 4)
    # Three readable port gates, color-coded by risk from the brief.
    add_port_gate(-0.57, "23", "TELNET", "EXPOSED")
    add_port_gate(0.0, "80", "HTTP", "REVIEW")
    add_port_gate(0.57, "443", "HTTPS", "SAFE")
    box("Owner sign", (0, -0.48, 1.11), (0.86, 0.06, 0.18), material("Sign Panel", (0.04, 0.09, 0.15, 1)), 0.02)
    label("Fortress owner sign", "HQ / BLUE", (0, -0.52, 1.11), 0.082, WHITE)
    box("IP plaque", (0, -0.48, 0.16), (1.20, 0.055, 0.12), material("IP Panel", (0.05, 0.09, 0.14, 1)), 0.02)
    label("Fortress IP", "192.168.56.1", (0, -0.515, 0.16), 0.064, CYAN)
    # Flag pole and cloth are separate so the status flag can be recolored by the team.
    rod("Flag pole", (0.93, 0.26, 1.0), (0.93, 0.26, 1.82), 0.024, trim, 8)
    flag = mesh_obj("Owner flag", [(0.95, 0.26, 1.78), (1.35, 0.26, 1.68), (0.95, 0.26, 1.46)], [(0, 1, 2)], blue_flag)
    flag.data.materials[0].use_nodes = True
    flag.rotation_euler[1] = -0.06
    for frame, angle in ((1, -0.06), (15, 0.06), (30, -0.03), (45, 0.08), (60, -0.06)):
        flag.rotation_euler[1] = angle
        flag.keyframe_insert(data_path="rotation_euler", frame=frame)
    # Short battlements make this read as a stylized base rather than hardware packaging.
    for x in (-0.66, -0.22, 0.22, 0.66):
        box("Battlement", (x, 0.57, 1.52), (0.20, 0.16, 0.22), trim, 0.025)
    finish_asset()


def make_drone(position=(0, 0, 0), name="Scout_Drone", scale=1.0, animate_root=True):
    begin_asset(name, "attack_visual", (1.35 * scale, 1.35 * scale, 0.70 * scale), position)
    shell = material("Drone Shell", (0.12, 0.20, 0.30, 1), metallic=0.25)
    blue_glow = material("Drone Blue Signal", BLUE_LIGHT, metallic=0.2, emission=0.5)
    center = (0, 0, 0.48 * scale)
    body = box("Drone core", center, (0.42 * scale, 0.38 * scale, 0.18 * scale), shell, 0.06 * scale)
    sphere("Drone camera", (0, -0.22 * scale, 0.47 * scale), (0.095 * scale, 0.045 * scale, 0.095 * scale), blue_glow, 10, 6)
    rotors = []
    for x in (-0.48, 0.48):
        for y in (-0.42, 0.42):
            rod("Drone arm", center, (x, y, 0.52 * scale), 0.028 * scale, trim if 'trim' in globals() else MID, 8)
            cylinder("Rotor hub", (x, y, 0.55 * scale), 0.07 * scale, 0.05 * scale, shell, 10)
            blade = box("Rotor blade", (x, y, 0.59 * scale), (0.36 * scale, 0.045 * scale, 0.02 * scale), blue_glow, 0.012 * scale)
            blade.parent = body
            rotors.append(blade)
            for frame, angle in ((1, 0), (15, math.pi / 2), (30, math.pi), (45, 3 * math.pi / 2), (60, 2 * math.pi)):
                blade.rotation_euler[2] = angle
                blade.keyframe_insert(data_path="rotation_euler", frame=frame)
    torus("Drone scanner ring", (0, 0, 0.70 * scale), 0.24 * scale, 0.018 * scale, CYAN)
    if animate_root:
        animate(CURRENT_ROOT, [(1, Vector(position)), (30, Vector(position) + Vector((0.06, 0, 0.14 * scale))), (60, Vector(position))])
    finish_asset()


def make_swarm(position=(0, 0, 0)):
    begin_asset("Drone_Swarm", "attack_visual", (2.8, 2.8, 1.8), position)
    core = material("Swarm Core", (0.10, 0.19, 0.29, 1), metallic=0.22)
    light = material("Swarm Signal", RED, emission=0.45)
    # Five stylized micro-drones orbit a single non-functional signal core.
    for i in range(5):
        angle = i * math.tau / 5
        x, y, z = math.cos(angle) * 0.88, math.sin(angle) * 0.88, 0.65 + 0.12 * (i % 2)
        ico("Swarm micro-drone", (x, y, z), (0.22, 0.20, 0.10), core, 1)
        sphere("Swarm red lens", (x, y - 0.15, z), (0.04, 0.025, 0.04), light, 8, 5)
        for a in range(4):
            theta = math.pi / 2 * a
            sphere("Swarm rotor", (x + math.cos(theta) * 0.21, y + math.sin(theta) * 0.19, z + 0.035), (0.09, 0.035, 0.018), MID, 8, 5)
    ico("Swarm signal core", (0, 0, 0.62), (0.24, 0.24, 0.24), light, 1)
    torus("Swarm radius ring", (0, 0, 0.08), 1.28, 0.018, material("Swarm Ring", RED, emission=0.25))
    # The swarm drifts as one visual attack cue; it performs no network action.
    animate(CURRENT_ROOT, [
        (1, Vector(position)),
        (16, Vector(position) + Vector((-0.12, 0, 0.06))),
        (31, Vector(position) + Vector((0.15, 0, 0.14))),
        (46, Vector(position) + Vector((-0.08, 0, 0.18))),
        (60, Vector(position)),
    ])
    for frame, angle in ((1, 0), (16, math.radians(6)), (31, math.radians(-5)), (46, math.radians(4)), (60, 0)):
        CURRENT_ROOT.rotation_euler[2] = angle
        CURRENT_ROOT.keyframe_insert(data_path="rotation_euler", frame=frame)
    CURRENT_ROOT.rotation_euler[2] = 0
    finish_asset()


def make_sapper(position=(0, 0, 0)):
    begin_asset("Sapper_Bot", "attack_visual", (0.95, 0.78, 0.68), position)
    shell = material("Sapper Shell", (0.22, 0.17, 0.22, 1), metallic=0.22)
    signal = material("Sapper Signal", RED, emission=0.45)
    body = ico("Sapper body", (0, 0, 0.28), (0.28, 0.35, 0.20), shell, 2)
    sphere("Sapper sensor", (0, -0.31, 0.30), (0.095, 0.035, 0.095), signal, 10, 6)
    for i in range(6):
        a = i * math.tau / 6
        x, y = math.cos(a) * 0.18, math.sin(a) * 0.20
        rod("Sapper leg", (x, y, 0.27), (x * 1.8, y * 1.8, 0.05), 0.025, MID)
        ico("Sapper foot", (x * 1.8, y * 1.8, 0.05), (0.06, 0.05, 0.045), shell, 1)
    box("CVE marker", (0, 0.10, 0.53), (0.44, 0.12, 0.13), signal, 0.025)
    label("Sapper CVE marker", "CVE", (0, 0.025, 0.53), 0.07, WHITE, rot=(math.pi / 2, 0, 0))
    torus("Sapper pulse", (0, 0, 0.04), 0.46, 0.014, signal)
    animate(CURRENT_ROOT, [(1, Vector(position)), (30, Vector(position) + Vector((0, -0.22, 0))), (60, Vector(position) + Vector((0, -0.4, 0)))])
    finish_asset()


def make_shield(position=(0, 0, 0)):
    begin_asset("Shield_Dome", "defense_visual", (2.2, 2.2, 1.55), position)
    rim = material("Shield Rim", BLUE_LIGHT, metallic=0.18, emission=0.45)
    dome = material("Shield Glass", (0.18, 0.62, 0.98, 0.22), metallic=0.1, roughness=0.25, alpha=0.22, emission=0.12)
    torus("Shield base ring", (0, 0, 0.04), 1.05, 0.045, rim)
    sphere("Shield dome", (0, 0, 0.04), (1.05, 1.05, 1.05), dome, 20, 12)
    # A lower dark ring hides the lower half so the visible silhouette reads as a dome.
    cylinder("Shield lower cap", (0, 0, -0.15), 1.10, 0.35, material("Shield Cutout", (0.035, 0.07, 0.13, 1)), 32)
    torus("Shield pulse line", (0, 0, 0.48), 0.92, 0.014, CYAN)
    CURRENT_ROOT.scale = (0.92, 0.92, 0.92)
    for frame, value in ((1, 0.90), (18, 1.0), (36, 0.94), (54, 1.0), (60, 0.92)):
        CURRENT_ROOT.scale = (value, value, value)
        CURRENT_ROOT.keyframe_insert(data_path="scale", frame=frame)
    finish_asset()


def make_firewall(position=(0, 0, 0)):
    begin_asset("Firewall_Wall", "defense_visual", (2.6, 0.54, 1.8), position)
    post = material("Firewall Post", (0.11, 0.22, 0.36, 1), metallic=0.2)
    glow = material("Firewall Energy", (0.10, 0.63, 1.0, 0.3), metallic=0.08, roughness=0.25, alpha=0.3, emission=0.25)
    edge = material("Firewall Edge", BLUE_LIGHT, emission=0.55)
    for x in (-1.12, 1.12):
        box("Firewall post", (x, 0, 0.82), (0.20, 0.34, 1.64), post, 0.05)
        sphere("Firewall node", (x, -0.20, 1.61), (0.10, 0.06, 0.10), edge, 10, 6)
    box("Firewall energy field", (0, 0, 0.84), (2.06, 0.11, 1.45), glow, 0.02)
    for z in (0.12, 0.45, 0.78, 1.11, 1.44):
        box("Firewall scan line", (0, -0.075, z), (2.0, 0.018, 0.025), edge, 0.006)
    for x in (-0.84, -0.42, 0, 0.42, 0.84):
        sphere("Firewall packet node", (x, -0.11, 0.82 + 0.22 * math.sin(x * 5)), (0.045, 0.03, 0.045), CYAN, 8, 5)
    spark_mat = material("Firewall Sparks", (1.0, 0.60, 0.20, 1), emission=0.85)
    for i in range(6):
        x = -0.9 + i * 0.36
        z = 0.24 + (i % 3) * 0.40
        spark = ico("Firewall spark", (x, -0.18, z), (0.035, 0.035, 0.035), spark_mat, 1)
        base = spark.location.copy()
        pulse = ((1, 1.0), (12, 0.65), (24, 0.20), (36, 1.0), (48, 0.55), (60, 1.0))
        for frame, factor in pulse:
            spark.location = base + Vector((0.12 * math.sin(frame * 0.16 + i), 0, 0.12 * math.cos(frame * 0.13 + i)))
            spark.scale = (0.035 * factor, 0.035 * factor, 0.035 * factor)
            spark.keyframe_insert(data_path="location", frame=frame)
            spark.keyframe_insert(data_path="scale", frame=frame)
    for frame, x in ((1, -0.08), (30, 0.08), (60, -0.08)):
        CURRENT_ROOT.location.x = position[0] + x
        CURRENT_ROOT.keyframe_insert(data_path="location", frame=frame)
    CURRENT_ROOT.location = position
    finish_asset()


def make_ghost(position=(0, 0, 0)):
    begin_asset("Ghost_Reveal", "recon_visual", (1.25, 1.25, 1.5), position)
    ghost = material("Ghost Cyan", (0.22, 0.86, 1.0, 0.28), metallic=0.08, roughness=0.25, alpha=0.28, emission=0.28)
    outline = material("Ghost Outline", CYAN, emission=0.55)
    sphere("Ghost device silhouette", (0, 0, 0.58), (0.48, 0.31, 0.52), ghost, 12, 8)
    box("Ghost router face", (0, -0.30, 0.46), (0.68, 0.08, 0.19), ghost, 0.04)
    for x in (-0.24, 0.24):
        rod("Ghost antenna", (x, 0.12, 0.78), (x, 0.12, 1.30), 0.026, outline)
    for radius in (0.52, 0.72):
        torus("Reveal radar ring", (0, 0, 0.08), radius, 0.012, outline)
    label("Ghost question mark", "?", (0, -0.37, 1.12), 0.30, WHITE)
    animate(CURRENT_ROOT, [(1, Vector(position)), (20, Vector(position) + Vector((0, 0, 0.10))), (40, Vector(position)), (60, Vector(position) + Vector((0, 0, 0.10)))])
    finish_asset()


def make_hidden_clock(position=(0, 0, 0)):
    begin_asset("Hidden_Clock", "hiding_object", (1.15, 0.55, 1.20), position)
    wood = material("Clock Wood", (0.38, 0.22, 0.12, 1))
    face = material("Clock Face", (0.93, 0.86, 0.68, 1))
    dark = material("Clock Markers", (0.13, 0.17, 0.22, 1))
    box("Clock base", (0, 0.10, 0.12), (0.75, 0.40, 0.18), wood, 0.045)
    cylinder("Clock body", (0, 0, 0.65), 0.50, 0.17, wood, 20, rot=(math.pi / 2, 0, 0), bevel=0.025)
    cylinder("Clock dial", (0, -0.098, 0.65), 0.42, 0.03, face, 20, rot=(math.pi / 2, 0, 0))
    cylinder("Clock hub", (0, -0.122, 0.65), 0.035, 0.025, dark, 10, rot=(math.pi / 2, 0, 0))
    rod("Clock hour hand", (0, -0.145, 0.65), (0.02, -0.145, 0.89), 0.018, dark, 6)
    rod("Clock minute hand", (0, -0.15, 0.65), (-0.21, -0.15, 0.55), 0.012, dark, 6)
    for i in range(12):
        a = i * math.tau / 12
        sphere("Clock hour marker", (0.34 * math.sin(a), -0.125, 0.65 + 0.34 * math.cos(a)), (0.024, 0.012, 0.024), dark, 6, 4)
    # Hidden mini-device remains faint until the scan reveals it.
    box("Hidden clock device", (0.60, 0.03, 0.18), (0.30, 0.24, 0.17), material("Clock Hidden Device", (0.10, 0.40, 0.58, 0.45), alpha=0.45), 0.025)
    torus("Clock ghost marker", (0, -0.16, 0.65), 0.56, 0.014, CYAN)
    finish_asset()


def make_hidden_plant(position=(0, 0, 0)):
    begin_asset("Hidden_Plant", "hiding_object", (1.20, 1.05, 1.65), position)
    pot = material("Terracotta", (0.67, 0.27, 0.15, 1))
    soil = material("Pot Soil", (0.20, 0.14, 0.09, 1))
    leaves = material("Plant Leaves", (0.15, 0.52, 0.32, 1))
    cone("Plant pot", (0, 0, 0.31), 0.43, 0.31, 0.58, pot, 10)
    cylinder("Plant soil", (0, 0, 0.61), 0.32, 0.06, soil, 12)
    for i in range(7):
        a = i * math.tau / 7
        tip = (0.42 * math.cos(a), 0.32 * math.sin(a), 1.16 + 0.13 * (i % 2))
        base = (0, 0, 0.62)
        rod("Plant stem", base, tip, 0.025, material("Stem", (0.18, 0.36, 0.20, 1)), 6)
        leaf = sphere("Plant leaf", (0.26 * math.cos(a), 0.18 * math.sin(a), 0.96 + 0.12 * (i % 2)), (0.15, 0.09, 0.29), leaves, 10, 6)
        leaf.rotation_euler[1] = -0.45 * math.cos(a)
        leaf.rotation_euler[0] = 0.40 * math.sin(a)
    # A small hidden plug silhouette sits inside the foliage.
    box("Hidden plant device", (0.04, -0.25, 0.72), (0.23, 0.13, 0.25), material("Plant Device", (0.08, 0.45, 0.65, 0.42), alpha=0.42), 0.03)
    torus("Plant reveal halo", (0, 0, 0.05), 0.55, 0.015, CYAN)
    finish_asset()


def make_hidden_book(position=(0, 0, 0)):
    begin_asset("Hidden_Book", "hiding_object", (1.15, 0.88, 0.62), position)
    cover = material("Book Cover", (0.22, 0.31, 0.49, 1))
    pages = material("Book Pages", (0.86, 0.80, 0.65, 1))
    box("Book lower", (0, 0, 0.12), (1.02, 0.72, 0.18), cover, 0.035)
    box("Book page block", (0.0, -0.01, 0.25), (0.91, 0.64, 0.10), pages, 0.015)
    box("Book upper cover", (0, 0, 0.34), (1.02, 0.72, 0.10), cover, 0.03)
    box("Book spine", (-0.48, 0, 0.24), (0.10, 0.73, 0.30), material("Book Spine", (0.12, 0.21, 0.34, 1)), 0.022)
    box("Hidden book camera", (0.25, -0.23, 0.43), (0.19, 0.10, 0.06), CYAN, 0.015)
    sphere("Book camera lens", (0.25, -0.29, 0.43), (0.035, 0.022, 0.035), BLUE_LIGHT, 8, 5)
    torus("Book reveal halo", (0, 0, 0.04), 0.57, 0.014, CYAN)
    finish_asset()


def make_captured(position=(0, 0, 0)):
    begin_asset("Captured_Flag_VFX", "status_effect", (1.55, 1.10, 1.65), position)
    device = material("Captured Device Shell", (0.16, 0.23, 0.33, 1), metallic=0.18)
    red_glow = material("Captured Red Glow", RED, emission=0.45)
    box("Captured base", (0, 0, 0.18), (1.15, 0.76, 0.34), device, 0.07)
    box("Captured front", (0, -0.39, 0.20), (0.88, 0.025, 0.18), BLACK, 0.01)
    for i in range(3):
        sphere("Captured red LED", (-0.18 + i * 0.18, -0.42, 0.20), (0.045, 0.02, 0.045), red_glow, 8, 5)
    rod("Captured flag pole", (0.52, 0.23, 0.29), (0.52, 0.23, 1.45), 0.022, MID)
    mesh_obj("Captured red flag", [(0.54, 0.23, 1.42), (0.97, 0.23, 1.32), (0.54, 0.23, 1.12)], [(0, 1, 2)], red_glow)
    # Smoke is a small stylized puff trail, not a simulation.
    smoke = material("Captured Smoke", (0.40, 0.45, 0.52, 0.40), alpha=0.40)
    for i in range(5):
        puff = sphere("Captured smoke puff", (-0.30 + 0.08 * i, 0.15, 0.46 + i * 0.18), (0.13 + i * 0.018, 0.12 + i * 0.014, 0.14 + i * 0.01), smoke, 10, 6)
        base_location = puff.location.copy()
        base_scale = puff.scale.copy()
        for frame, rise, size in ((1, 0, 1), (16, 0.18, 1.10), (31, 0.32, 0.94), (46, 0.17, 1.12), (60, 0, 1)):
            puff.location = base_location + Vector((0.035 * math.sin(frame * 0.12 + i), 0, rise))
            puff.scale = base_scale * size
            puff.keyframe_insert(data_path="location", frame=frame)
            puff.keyframe_insert(data_path="scale", frame=frame)
    spark = material("Capture Sparks", (1.0, 0.32, 0.14, 1), emission=0.9)
    for i in range(4):
        x = -0.38 + i * 0.25
        ember = ico("Capture ember", (x, -0.43, 0.31), (0.025, 0.025, 0.025), spark, 1)
        base = ember.location.copy()
        for frame, lift, size in ((1, 0, 0.7), (10, 0.12, 1.0), (20, 0.25, 0.2), (30, 0.02, 0.8), (40, 0.17, 0.35), (60, 0, 0.7)):
            ember.location = base + Vector((0.025 * math.sin(frame * 0.2 + i), 0, lift))
            ember.scale = (0.025 * size, 0.025 * size, 0.025 * size)
            ember.keyframe_insert(data_path="location", frame=frame)
            ember.keyframe_insert(data_path="scale", frame=frame)
    torus("Capture status ring", (0, 0, 0.04), 0.72, 0.025, red_glow)
    finish_asset()


def make_presentation():
    global CURRENT_COLLECTION, CURRENT_ROOT, CURRENT_OBJECTS
    coll = bpy.data.collections.new("Presentation")
    bpy.context.scene.collection.children.link(coll)
    CURRENT_COLLECTION, CURRENT_ROOT, CURRENT_OBJECTS = coll, None, []
    # Studio floor and title plate.
    floor = box("Showcase floor", (5.6, 4.8, -0.08), (18.8, 15.0, 0.14), material("Studio Floor", (0.045, 0.075, 0.12, 1)), 0.0)
    # Place assets on a 5 x 3 grid; roots retain local pivots for export.
    cols = 5
    for i, asset in enumerate(ASSETS):
        root_obj = bpy.data.objects.get(asset["name"] + "_ROOT")
        if not root_obj:
            continue
        x = 0.2 + (i % cols) * 2.45
        y = 0.3 + (i // cols) * 3.05
        root_obj.location = (x, y, 0)
        # Labels belong only to the showcase, not the asset GLBs.
        bpy.ops.object.text_add(location=(x, y - 1.18, 0.01))
        txt = bpy.context.object
        txt.name = "Asset label - " + asset["name"]
        txt.data.body = asset["name"].replace("_", " ")
        txt.data.size = 0.19
        txt.data.align_x = "CENTER"
        txt.data.extrude = 0
        txt.data.materials.append(material("Showcase Labels", WHITE, emission=0.12))
        for c in list(txt.users_collection):
            if c != coll:
                c.objects.unlink(txt)
        if txt.name not in coll.objects:
            coll.objects.link(txt)
    # Explicit world heading for the source scene.
    bpy.ops.object.text_add(location=(5.1, 10.2, 0.015))
    heading = bpy.context.object
    heading.name = "Showcase title"
    heading.data.body = "IoT SIEGE  /  MEMBER 04 ASSET PACK"
    heading.data.size = 0.34
    heading.data.align_x = "CENTER"
    heading.data.materials.append(material("Title White", WHITE, emission=0.1))
    for c in list(heading.users_collection):
        if c != coll:
            c.objects.unlink(heading)
    coll.objects.link(heading)
    CURRENT_COLLECTION, CURRENT_ROOT, CURRENT_OBJECTS = None, None, []


def setup_render():
    scene = bpy.context.scene
    # Workbench keeps the preview deterministic on machines without a supported GPU.
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = 2200
    scene.render.resolution_y = 1500
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = str(PREVIEWS / "member4_3d_asset_sheet.png")
    if scene.world is None:
        scene.world = bpy.data.worlds.new("IoT Siege Studio World")
    scene.world.color = (0.045, 0.07, 0.11)
    scene.display.shading.light = "STUDIO"
    scene.display.shading.studio_light = "basic.sl"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_shadows = False
    scene.display.shading.show_cavity = False
    scene.display.shading.cavity_type = "BOTH"
    scene.display.shading.show_specular_highlight = True
    scene.view_settings.view_transform = "AgX"
    bpy.ops.object.camera_add(location=(5.6, -10.5, 18.5))
    scene.camera = bpy.context.object
    scene.camera.name = "Asset Sheet Camera"
    scene.camera.data.type = "ORTHO"
    scene.camera.data.ortho_scale = 18.5
    target = Vector((5.6, 4.6, 0.1))
    direction = target - scene.camera.location
    scene.camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    # Soft, neutral studio lighting for readable low-poly forms.
    bpy.ops.object.light_add(type="AREA", location=(2.5, -4.0, 12.0))
    key = bpy.context.object
    key.name = "Studio Key"
    key.data.energy = 2800
    key.data.shape = "DISK"
    key.data.size = 8
    key.rotation_euler = (math.radians(18), 0, math.radians(22))
    bpy.ops.object.light_add(type="AREA", location=(12.0, 7.0, 10.0))
    fill = bpy.context.object
    fill.name = "Studio Fill"
    fill.data.energy = 1700
    fill.data.size = 7
    fill.rotation_euler = (math.radians(20), 0, math.radians(195))
    scene.frame_start = 1
    scene.frame_end = 60
    scene.frame_set(1)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = 30
    # Device hardware.
    make_router(position=(0.2, 0.3, 0), name="Router_Device")
    make_camera(position=(0, 0, 0), name="IP_Camera")
    make_plug(position=(0, 0, 0), name="Smart_Plug")
    make_speaker(position=(0, 0, 0), name="Smart_Speaker")
    make_fortress(position=(0, 0, 0))
    # Attack/recon and defense visuals. These assets have no executable behavior.
    make_drone(position=(0, 0, 0))
    make_swarm(position=(0, 0, 0))
    make_sapper(position=(0, 0, 0))
    make_shield(position=(0, 0, 0))
    make_firewall(position=(0, 0, 0))
    make_ghost(position=(0, 0, 0))
    make_hidden_clock(position=(0, 0, 0))
    make_hidden_plant(position=(0, 0, 0))
    make_hidden_book(position=(0, 0, 0))
    make_captured(position=(0, 0, 0))

    make_presentation()

    # Preserve a convenient glTF pack file in addition to per-asset imports.
    all_asset_objects = []
    for asset in ASSETS:
        coll = bpy.data.collections.get(asset["collection"])
        all_asset_objects.extend(list(coll.objects))
    bpy.ops.object.select_all(action="DESELECT")
    for obj in all_asset_objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = bpy.data.objects.get("Port_House_Fortress_ROOT")
    pack = MODELS / "IoTSiege_Member4_AssetPack.glb"
    bpy.ops.export_scene.gltf(filepath=str(pack), export_format="GLB", use_selection=True, export_apply=True, export_animations=True)
    ASSETS.insert(0, {"name": "IoTSiege_Member4_AssetPack", "category": "combined_pack", "file": "Models/IoTSiege_Member4_AssetPack.glb", "dimensions_m": "multi-asset scene"})

    setup_render()
    scene = bpy.context.scene
    bpy.ops.wm.save_as_mainfile(filepath=str(MODELS / "IoTSiege_Member4_Master.blend"))
    bpy.ops.render.render(write_still=True)
    (MODELS / "asset_manifest.json").write_text(json.dumps({"title": "IoT Siege - Member 4 assets", "units": "meters", "up_axis": "Z in Blender; exported glTF uses Y-up conversion", "front_axis": "-Y", "assets": ASSETS}, indent=2), encoding="utf-8")
    print("MEMBER4_ASSET_BUILD_OK", len(ASSETS), "assets")


if __name__ == "__main__":
    main()
