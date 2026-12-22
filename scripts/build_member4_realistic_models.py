"""Generate upgraded, game-ready Member 4 hard-surface models with Blender.

Run from the repository root:
  blender.exe -b --python scripts/build_member4_realistic_models.py

The source GLBs are preserved. This creates separate Unity-ready variants and a
Blender source master / contact-sheet render for review.
"""

import bpy
import math
import os
from mathutils import Vector


ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
UNITY_MODELS = os.path.join(ROOT, "unity", "Assets", "Models", "Member4_Realistic")
MASTER_DIR = os.path.join(ROOT, "docs", "member4-3d-ui", "Models")
PREVIEW_DIR = os.path.join(ROOT, "docs", "member4-3d-ui", "Previews")
MASTER_BLEND = os.path.join(MASTER_DIR, "IoTSiege_Member4_Realistic_Master.blend")
PREVIEW_PNG = os.path.join(PREVIEW_DIR, "member4_realistic_asset_sheet.png")

os.makedirs(UNITY_MODELS, exist_ok=True)
os.makedirs(MASTER_DIR, exist_ok=True)
os.makedirs(PREVIEW_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for collection in list(bpy.data.collections):
        if collection.name != "Collection":
            bpy.data.collections.remove(collection)


clear_scene()
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 1280
scene.render.resolution_y = 720
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.film_transparent = False
scene.render.resolution_percentage = 100
scene.render.engine = "BLENDER_EEVEE"
scene.render.image_settings.color_mode = "RGBA"
scene.world.color = (0.012, 0.02, 0.035)
scene.view_settings.view_transform = "AgX"
scene.view_settings.look = "AgX - Medium High Contrast"


def principled(name, color, metallic=0.0, roughness=0.4, emission=None, strength=0.0, alpha=1.0):
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*color, alpha)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    shader = nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, alpha)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    if "Coat Weight" in shader.inputs:
        shader.inputs["Coat Weight"].default_value = 0.22 if metallic < 0.5 else 0.08
        shader.inputs["Coat Roughness"].default_value = 0.24
    if emission:
        key = "Emission Color" if "Emission Color" in shader.inputs else "Emission"
        shader.inputs[key].default_value = (*emission, 1.0)
        shader.inputs["Emission Strength"].default_value = strength
    if alpha < 0.999:
        shader.inputs["Alpha"].default_value = alpha
        material.surface_render_method = "DITHERED"
    return material


MAT = {
    "ceramic": principled("Ceramic | warm white", (0.72, 0.78, 0.82), 0.12, 0.26),
    "ceramic_dark": principled("Ceramic | graphite", (0.038, 0.055, 0.075), 0.36, 0.3),
    "alloy": principled("Anodized aluminum | titanium", (0.31, 0.39, 0.46), 0.82, 0.24),
    "steel": principled("Brushed steel", (0.52, 0.59, 0.65), 0.92, 0.2),
    "black": principled("Carbon composite", (0.018, 0.027, 0.038), 0.52, 0.32),
    "blue": principled("Defender enamel | cobalt", (0.025, 0.19, 0.39), 0.62, 0.24),
    "blue_light": principled("Cyan emitter", (0.02, 0.43, 0.55), 0.32, 0.2, (0.03, 0.65, 1.0), 2.2),
    "red": principled("Threat enamel | carmine", (0.43, 0.042, 0.065), 0.5, 0.26),
    "red_light": principled("Threat emitter", (0.8, 0.055, 0.095), 0.25, 0.2, (1.0, 0.025, 0.06), 2.0),
    "green_light": principled("Status emitter | green", (0.03, 0.34, 0.18), 0.1, 0.2, (0.03, 1.0, 0.28), 1.8),
    "amber_light": principled("Status emitter | amber", (0.55, 0.22, 0.025), 0.16, 0.22, (1.0, 0.38, 0.025), 1.5),
    "lens": principled("Optical glass | sapphire", (0.008, 0.055, 0.14), 0.62, 0.11, (0.015, 0.19, 0.58), 0.55),
    "glass": principled("Shield glass | cyan", (0.04, 0.38, 0.52), 0.28, 0.18, (0.02, 0.35, 0.55), 0.45, 0.24),
    "concrete": principled("Fortress concrete", (0.34, 0.38, 0.39), 0.12, 0.72),
    "concrete_light": principled("Fortress limestone", (0.53, 0.52, 0.46), 0.06, 0.68),
    "brass": principled("Brass fittings", (0.52, 0.31, 0.085), 0.82, 0.24),
    "rubber": principled("Tire rubber", (0.022, 0.027, 0.03), 0.02, 0.78),
    "soil": principled("Potting soil", (0.075, 0.043, 0.026), 0.0, 0.95),
    "leaf": principled("Foliage | deep green", (0.045, 0.19, 0.09), 0.0, 0.72),
    "leaf_light": principled("Foliage | new growth", (0.17, 0.34, 0.12), 0.0, 0.66),
    "book": principled("Book cover | oxblood", (0.2, 0.035, 0.047), 0.08, 0.5),
    "pages": principled("Book pages", (0.73, 0.66, 0.51), 0.0, 0.86),
    "flag": principled("Captured flag | signal red", (0.72, 0.025, 0.06), 0.12, 0.38, (0.35, 0.005, 0.018), 0.7),
    "gold": principled("Warm status gold", (0.78, 0.44, 0.1), 0.62, 0.26, (0.45, 0.17, 0.02), 0.55),
}

current_collection = None


def place(obj):
    if current_collection:
        for collection in list(obj.users_collection):
            collection.objects.unlink(obj)
        current_collection.objects.link(obj)
    return obj


def rounded_box(name, location, dimensions, material, bevel=0.04, segments=3):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
    obj = place(bpy.context.object)
    obj.name = name
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if material:
        obj.data.materials.append(material)
    if bevel > 0:
        modifier = obj.modifiers.new("Machined edge radii", "BEVEL")
        modifier.width = bevel
        modifier.segments = segments
        modifier.limit_method = "ANGLE"
        normal = obj.modifiers.new("Corner weighted normals", "WEIGHTED_NORMAL")
        normal.keep_sharp = True
        normal.weight = 35
    return obj


def cylinder(name, location, radius, depth, material, vertices=32, rotation=None, bevel=0.01):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location,
                                       rotation=rotation or (0, 0, 0))
    obj = place(bpy.context.object)
    obj.name = name
    if material:
        obj.data.materials.append(material)
    for polygon in obj.data.polygons:
        if len(polygon.vertices) <= 4:
            polygon.use_smooth = True
    if bevel:
        modifier = obj.modifiers.new("Turned edge break", "BEVEL")
        modifier.width = bevel
        modifier.segments = 2
        modifier.limit_method = "ANGLE"
        obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    return obj


def cylinder_between(name, start, end, radius, material, vertices=24):
    start, end = Vector(start), Vector(end)
    direction = end - start
    obj = cylinder(name, (start + end) / 2, radius, direction.length, material, vertices)
    obj.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
    return obj


def sphere(name, location, scale, material, segments=20, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=1.0, location=location)
    obj = place(bpy.context.object)
    obj.name = name
    obj.scale = scale
    obj.data.materials.append(material)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def torus(name, location, major_radius, minor_radius, material, rotation=None, major_segments=48, minor_segments=10):
    bpy.ops.mesh.primitive_torus_add(major_segments=major_segments, minor_segments=minor_segments,
                                    location=location, major_radius=major_radius, minor_radius=minor_radius,
                                    rotation=rotation or (0, 0, 0))
    obj = place(bpy.context.object)
    obj.name = name
    obj.data.materials.append(material)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def text_mesh(name, text, location, size, material, rotation=(math.pi / 2, 0, 0), align="CENTER"):
    bpy.ops.object.text_add(location=location, rotation=rotation)
    obj = place(bpy.context.object)
    obj.name = name
    obj.data.body = text
    obj.data.size = size
    obj.data.align_x = align
    obj.data.extrude = 0.001
    obj.data.bevel_depth = 0.0005
    obj.data.materials.append(material)
    bpy.ops.object.convert(target="MESH")
    return bpy.context.object


def screw(name, location, radius=0.027, material=None, rotation=None):
    material = material or MAT["steel"]
    cylinder(name, location, radius, 0.012, material, 16, rotation, 0.002)
    # A narrow slot catches a little light and makes the fastener read at gameplay distance.
    rounded_box(name + " slot", (location[0], location[1] - 0.006, location[2]),
                (radius * 1.05, 0.003, 0.006), MAT["black"], 0.001, 1)


def new_asset(slug):
    global current_collection
    collection = bpy.data.collections.new(slug)
    scene.collection.children.link(collection)
    current_collection = collection
    return collection


def merge_meshes(objects, name):
    objects = [obj for obj in objects if obj and obj.type == "MESH"]
    if len(objects) < 2:
        if objects:
            objects[0].name = name
        return objects[0] if objects else None
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    joined = bpy.context.object
    joined.name = name
    return joined


def export_asset(collection, filename):
    bpy.ops.object.select_all(action="DESELECT")
    objects = list(collection.objects)
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    filepath = os.path.join(UNITY_MODELS, filename + ".glb")
    bpy.ops.export_scene.gltf(filepath=filepath, export_format="GLB", use_selection=True,
                              export_apply=True, export_materials="EXPORT", export_texcoords=True,
                              export_normals=True, export_yup=True)
    print("Exported", filepath, "objects:", len(objects))


def build_router():
    c = new_asset("Router_Device")
    body = MAT["ceramic_dark"]
    rounded_box("Router | sealed lower chassis", (0, 0, 0.23), (1.62, 1.02, 0.34), body, 0.11, 6)
    rounded_box("Router | anodized top shell", (0, 0, 0.425), (1.51, 0.92, 0.13), MAT["alloy"], 0.08, 5)
    rounded_box("Router | blue status spine", (0, 0.09, 0.497), (0.94, 0.12, 0.018), MAT["blue"], 0.015, 3)
    rounded_box("Router | thermal vent bed", (0, 0.28, 0.497), (0.82, 0.21, 0.017), MAT["black"], 0.03, 3)
    for i in range(13):
        x = -0.35 + i * 0.058
        rounded_box("Router | micro vent", (x, 0.28, 0.508), (0.014, 0.145, 0.008), MAT["steel"], 0.004, 2)
    # Articulated dual-band antennas with metal sockets, insulating collars and a soft-touch shell.
    for side in (-1, 1):
        x = side * 0.57
        cylinder("Router | antenna socket", (x, 0.35, 0.51), 0.105, 0.06, MAT["black"], 32)
        cylinder("Router | antenna ferrule", (x, 0.35, 0.565), 0.077, 0.06, MAT["steel"], 32)
        cylinder_between("Router | antenna mast", (x, 0.35, 0.59), (x + side * 0.04, 0.35, 1.27), 0.033, MAT["black"])
        cylinder_between("Router | mast band", (x + side * 0.02, 0.35, 0.77), (x + side * 0.021, 0.35, 0.81), 0.039, MAT["blue"])
        sphere("Router | antenna cap", (x + side * 0.04, 0.35, 1.28), (0.036, 0.036, 0.052), MAT["black"])
    # WAN/LAN ports along the front edge.
    for i in range(5):
        x = -0.51 + i * 0.255
        rounded_box("Router | RJ45 port bezel", (x, -0.516, 0.27), (0.19, 0.025, 0.12), MAT["steel"], 0.022, 3)
        rounded_box("Router | RJ45 port void", (x, -0.533, 0.275), (0.135, 0.012, 0.069), MAT["black"], 0.008, 2)
        rounded_box("Router | port contact", (x, -0.542, 0.28), (0.078, 0.004, 0.009), MAT["brass"], 0.002, 1)
    for i, mat in enumerate((MAT["green_light"], MAT["blue_light"], MAT["amber_light"])):
        sphere("Router | status diode", (-0.56 + i * 0.11, -0.525, 0.44), (0.022, 0.016, 0.018), mat, 12, 8)
    for x in (-0.68, 0.68):
        for y in (-0.36, 0.36):
            screw("Router | lid fastener", (x, y, 0.49), 0.025)
    text_mesh("Router | model marking", "IOT  /  AX-04", (0, -0.48, 0.31), 0.085, MAT["ceramic"])
    return c


def build_ip_camera():
    c = new_asset("IP_Camera")
    # Reinforced wall shoe and articulated bracket.
    rounded_box("Camera | wall shoe", (0, 0.05, 0.13), (0.54, 0.44, 0.18), MAT["alloy"], 0.075, 5)
    for x in (-0.18, 0.18):
        screw("Camera | wall screw", (x, -0.18, 0.17), 0.027)
    cylinder("Camera | pivot hinge", (0, 0.08, 0.28), 0.12, 0.39, MAT["black"], 32, (0, math.pi / 2, 0))
    cylinder_between("Camera | cantilever arm", (0, 0.07, 0.30), (0, 0.02, 0.76), 0.065, MAT["steel"])
    cylinder("Camera | gimbal yoke", (0, -0.01, 0.76), 0.105, 0.45, MAT["black"], 32, (0, math.pi / 2, 0))
    # Weather-sealed camera barrel, sun hood and multi-coat lens stack.
    rounded_box("Camera | armored housing", (0, -0.10, 0.92), (0.83, 0.78, 0.56), MAT["ceramic_dark"], 0.19, 8)
    rounded_box("Camera | upper alloy lid", (0, -0.09, 1.205), (0.69, 0.61, 0.10), MAT["alloy"], 0.055, 5)
    cylinder("Camera | lens housing", (0, -0.512, 0.91), 0.23, 0.16, MAT["black"], 48, (math.pi / 2, 0, 0), 0.018)
    cylinder("Camera | focus ring", (0, -0.607, 0.91), 0.183, 0.044, MAT["steel"], 48, (math.pi / 2, 0, 0), 0.009)
    cylinder("Camera | optical barrel", (0, -0.635, 0.91), 0.145, 0.04, MAT["blue"], 48, (math.pi / 2, 0, 0), 0.006)
    cylinder("Camera | sapphire lens", (0, -0.661, 0.91), 0.11, 0.018, MAT["lens"], 48, (math.pi / 2, 0, 0), 0.003)
    torus("Camera | weather seal", (0, -0.671, 0.91), 0.122, 0.009, MAT["black"], (math.pi / 2, 0, 0))
    # IR emitter array, status indicator and thermal cut lines.
    for i in range(8):
        angle = i * math.tau / 8
        sphere("Camera | IR illuminator", (math.cos(angle) * 0.174, -0.64, 0.91 + math.sin(angle) * 0.174),
               (0.018, 0.013, 0.018), MAT["red_light"], 12, 8)
    for i in range(9):
        x = -0.26 + i * 0.065
        rounded_box("Camera | heat sink fin", (x, -0.17, 1.27), (0.025, 0.35, 0.026), MAT["steel"], 0.009, 2)
    sphere("Camera | network status", (0.31, -0.515, 1.05), (0.026, 0.015, 0.026), MAT["green_light"], 12, 8)
    for x in (-0.31, 0.31):
        screw("Camera | housing fastener", (x, -0.49, 0.70), 0.022)
    text_mesh("Camera | ID label", "CAM 04", (0.0, -0.505, 0.675), 0.075, MAT["ceramic"])
    return c


def build_smart_plug():
    c = new_asset("Smart_Plug")
    rounded_box("Smart plug | fire-retardant shell", (0, 0, 0.66), (0.80, 0.62, 1.25), MAT["ceramic"], 0.16, 8)
    rounded_box("Smart plug | front face", (0, -0.31, 0.68), (0.66, 0.055, 1.08), MAT["ceramic_dark"], 0.13, 8)
    # Dual recessed contacts and brass earth contact.
    for x in (-0.12, 0.12):
        cylinder("Smart plug | recessed pin socket", (x, -0.356, 0.75), 0.082, 0.025, MAT["black"], 32, (math.pi / 2, 0, 0), 0.006)
        torus("Smart plug | socket ring", (x, -0.373, 0.75), 0.061, 0.009, MAT["alloy"], (math.pi / 2, 0, 0), 32, 8)
        cylinder("Smart plug | contact base", (x, -0.384, 0.75), 0.026, 0.010, MAT["brass"], 20, (math.pi / 2, 0, 0), 0.002)
    cylinder("Smart plug | earth socket", (0, -0.362, 0.50), 0.055, 0.024, MAT["black"], 24, (math.pi / 2, 0, 0), 0.004)
    # Ground pins emerge from the rear face.
    for x in (-0.14, 0.14):
        cylinder_between("Smart plug | EU pin", (x, 0.25, 0.72), (x, 0.57, 0.72), 0.048, MAT["alloy"], 24)
        torus("Smart plug | pin shoulder", (x, 0.31, 0.72), 0.051, 0.008, MAT["brass"], (math.pi / 2, 0, 0), 24, 8)
    # Recessed tactile switch and Wi-Fi indicator.
    rounded_box("Smart plug | side rocker", (0.414, 0.02, 0.7), (0.025, 0.21, 0.32), MAT["alloy"], 0.014, 3)
    sphere("Smart plug | pairing indicator", (0.0, -0.365, 1.10), (0.03, 0.018, 0.03), MAT["blue_light"], 12, 8)
    text_mesh("Smart plug | face legend", "SMART  /  16A", (0, -0.35, 0.40), 0.07, MAT["ceramic"])
    text_mesh("Smart plug | side serial", "SIEGE 04", (0.419, -0.01, 0.58), 0.047, MAT["black"], (math.pi / 2, 0, math.pi / 2))
    for x in (-0.29, 0.29):
        screw("Smart plug | face screws", (x, -0.345, 1.13), 0.018)
    return c


def build_speaker():
    c = new_asset("Smart_Speaker")
    cylinder("Speaker | weighted base", (0, 0, 0.12), 0.48, 0.24, MAT["black"], 64, bevel=0.045)
    cylinder("Speaker | isolation ring", (0, 0, 0.245), 0.45, 0.06, MAT["alloy"], 64, bevel=0.015)
    cylinder("Speaker | acoustic body", (0, 0, 0.83), 0.445, 1.14, MAT["ceramic_dark"], 64, bevel=0.055)
    cylinder("Speaker | top cap", (0, 0, 1.42), 0.45, 0.12, MAT["black"], 64, bevel=0.035)
    cylinder("Speaker | touch surface", (0, 0, 1.493), 0.37, 0.025, MAT["ceramic_dark"], 64, bevel=0.008)
    # Dense acoustic grille perforations wrap the canister; shallow dots catch directional highlights.
    perforations = []
    for row in range(13):
        z = 0.36 + row * 0.078
        offset = (row % 2) * (math.pi / 24)
        for col in range(48):
            angle = col * math.tau / 48 + offset
            radius = 0.449
            perforations.append(sphere("Speaker | grille perforation", (math.sin(angle) * radius, math.cos(angle) * radius, z),
                                       (0.010, 0.010, 0.011), MAT["rubber"], 8, 6))
    merge_meshes(perforations, "Speaker | perforated acoustic grille")
    torus("Speaker | touch ring", (0, 0, 1.511), 0.31, 0.012, MAT["blue_light"], None, 64, 8)
    for i in range(4):
        angle = i * math.pi / 2
        sphere("Speaker | capacitive control", (math.sin(angle) * 0.22, math.cos(angle) * 0.22, 1.515),
               (0.018, 0.018, 0.008), MAT["steel"], 12, 8)
    cylinder("Speaker | microphone array", (0, 0, 1.535), 0.045, 0.01, MAT["steel"], 20, bevel=0.003)
    for i in range(6):
        angle = i * math.tau / 6
        sphere("Speaker | lower status LED", (math.sin(angle) * 0.458, math.cos(angle) * 0.458, 0.32),
               (0.018, 0.018, 0.013), MAT["blue_light"], 10, 6)
    return c


def build_fortress():
    c = new_asset("Port_House_Fortress")
    concrete, light = MAT["concrete"], MAT["concrete_light"]
    # Fortified port house: service wing, main gate, rooftop command tower and realistic fittings.
    rounded_box("Port house | foundation slab", (0, 0, 0.24), (8.2, 6.6, 0.48), MAT["black"], 0.14, 5)
    rounded_box("Port house | lower masonry", (0, 0.0, 1.55), (7.5, 5.9, 2.25), concrete, 0.11, 4)
    rounded_box("Port house | upper story", (0, 0.15, 3.15), (6.1, 4.95, 1.55), light, 0.1, 4)
    rounded_box("Port house | roof cap", (0, 0.12, 4.03), (7.15, 5.7, 0.32), MAT["alloy"], 0.12, 5)
    # Armor plates and corner posts.
    for x in (-3.58, 3.58):
        rounded_box("Port house | armored corner", (x, -2.99, 1.60), (0.36, 0.16, 2.35), MAT["steel"], 0.035, 3)
    for x in (-2.9, -1.8, 1.8, 2.9):
        rounded_box("Port house | facade pilaster", (x, -3.0, 2.3), (0.14, 0.13, 1.48), light, 0.018, 2)
    # Recessed loading gate, segmented shutter and frame.
    rounded_box("Port house | gate recess", (0, -3.03, 1.45), (2.45, 0.18, 1.83), MAT["black"], 0.035, 3)
    rounded_box("Port house | security shutter", (0, -3.15, 1.44), (2.08, 0.08, 1.55), MAT["alloy"], 0.025, 3)
    for z in range(9):
        rounded_box("Port house | rolling shutter seam", (0, -3.198, 0.77 + z * 0.165), (1.98, 0.012, 0.022), MAT["black"], 0.003, 1)
    for x in (-1.24, 1.24):
        rounded_box("Port house | gate jamb", (x, -3.20, 1.5), (0.15, 0.17, 2.05), MAT["steel"], 0.025, 3)
        for z in (0.72, 2.28):
            sphere("Port house | gate lock diode", (x, -3.30, z), (0.035, 0.015, 0.035), MAT["blue_light"], 12, 8)
    # High windows with deep reveals and metal mullions.
    for x in (-2.25, -0.95, 0.95, 2.25):
        rounded_box("Port house | glazing reveal", (x, -2.54, 3.29), (0.82, 0.13, 0.72), MAT["black"], 0.035, 3)
        rounded_box("Port house | ballistic glass", (x, -2.63, 3.29), (0.65, 0.04, 0.56), MAT["lens"], 0.018, 2)
        rounded_box("Port house | window mullion", (x, -2.66, 3.29), (0.035, 0.02, 0.60), MAT["steel"], 0.006, 2)
    # Roof rails, comms mast, sensor dome and ventilation fan.
    for y in (-2.3, 2.3):
        rounded_box("Port house | parapet rail", (0, y, 4.32), (6.8, 0.10, 0.26), MAT["steel"], 0.035, 3)
    for x in (-3.1, 3.1):
        for y in (-2.25, 2.25):
            cylinder("Port house | roof bollard", (x, y, 4.52), 0.085, 0.36, MAT["steel"], 24)
    cylinder("Port house | comms base", (2.55, 1.55, 4.40), 0.32, 0.15, MAT["black"], 32)
    cylinder_between("Port house | radio mast", (2.55, 1.55, 4.43), (2.55, 1.55, 5.75), 0.025, MAT["steel"])
    for z in (4.82, 5.10, 5.38):
        cylinder("Port house | mast ferrule", (2.55, 1.55, z), 0.055, 0.035, MAT["blue"], 20)
    sphere("Port house | radome", (-2.5, 1.25, 4.79), (0.48, 0.48, 0.33), MAT["ceramic"], 32, 16)
    cylinder("Port house | rooftop exhaust", (-0.9, 1.4, 4.48), 0.43, 0.15, MAT["black"], 40)
    for i in range(10):
        angle = i * math.tau / 10
        rounded_box("Port house | exhaust grille", (-0.9 + math.cos(angle) * 0.24, 1.4 + math.sin(angle) * 0.24, 4.57),
                    (0.08, 0.025, 0.02), MAT["steel"], 0.008, 2)
    # Perimeter status strips and access plate.
    rounded_box("Port house | defender line", (0, -3.10, 0.39), (6.65, 0.08, 0.045), MAT["blue_light"], 0.015, 2)
    text_mesh("Port house | facility marking", "PORT HOUSE  /  GH-04", (0, -3.11, 2.52), 0.15, MAT["steel"])
    for x in (-3.0, 3.0):
        rounded_box("Port house | service door", (x, -3.05, 1.5), (0.48, 0.12, 1.7), MAT["alloy"], 0.035, 3)
        rounded_box("Port house | door panel", (x, -3.13, 1.5), (0.34, 0.02, 1.49), concrete, 0.025, 3)
        cylinder("Port house | handle", (x + 0.10, -3.17, 1.48), 0.027, 0.05, MAT["brass"], 16, (math.pi / 2, 0, 0))
    return c


def build_scout_drone():
    c = new_asset("Scout_Drone")
    rounded_box("Scout drone | carbon core", (0, 0, 0.55), (0.68, 0.58, 0.24), MAT["black"], 0.13, 7)
    rounded_box("Scout drone | armored battery lid", (0, 0.04, 0.69), (0.48, 0.38, 0.10), MAT["blue"], 0.07, 5)
    # Four machined arms, motor cans, propeller hubs and two-blade rotors.
    for sx in (-1, 1):
        for sy in (-1, 1):
            start = (sx * 0.18, sy * 0.15, 0.55)
            end = (sx * 0.80, sy * 0.67, 0.62)
            cylinder_between("Scout drone | carbon boom", start, end, 0.045, MAT["alloy"])
            sphere("Scout drone | arm collar", (sx * 0.53, sy * 0.44, 0.60), (0.10, 0.10, 0.10), MAT["black"], 16, 10)
            cylinder("Scout drone | brushless motor", (sx * 0.88, sy * 0.75, 0.66), 0.16, 0.20, MAT["steel"], 40)
            cylinder("Scout drone | rotor cap", (sx * 0.88, sy * 0.75, 0.78), 0.065, 0.08, MAT["blue"], 24)
            for blade in range(2):
                angle = blade * math.pi + (0.28 if sx == sy else -0.28)
                blade_obj = rounded_box("Scout drone | carbon propeller", (sx * 0.88 + math.cos(angle) * 0.34, sy * 0.75 + math.sin(angle) * 0.34, 0.83),
                                        (0.56, 0.07, 0.025), MAT["black"], 0.025, 4)
                blade_obj.rotation_euler[2] = angle
            sphere("Scout drone | navigation lamp", (sx * 0.88, sy * 0.75, 0.84), (0.035, 0.035, 0.018), MAT["red_light"] if sx > 0 else MAT["green_light"], 12, 8)
    # Stabilized sensor gimbal under the nose.
    cylinder_between("Scout drone | gimbal stem", (0, -0.12, 0.48), (0, -0.18, 0.22), 0.055, MAT["steel"])
    sphere("Scout drone | camera gimbal", (0, -0.21, 0.15), (0.19, 0.20, 0.15), MAT["alloy"], 24, 14)
    cylinder("Scout drone | optical sensor ring", (0, -0.388, 0.16), 0.086, 0.035, MAT["black"], 32, (math.pi / 2, 0, 0))
    cylinder("Scout drone | optical glass", (0, -0.411, 0.16), 0.06, 0.016, MAT["lens"], 32, (math.pi / 2, 0, 0))
    for x in (-0.48, 0.48):
        cylinder_between("Scout drone | landing skid", (x, -0.34, 0.48), (x, 0.34, 0.48), 0.028, MAT["black"])
        cylinder_between("Scout drone | landing leg", (x * 0.74, 0, 0.56), (x, 0, 0.38), 0.035, MAT["steel"])
    rounded_box("Scout drone | serial label", (0, -0.16, 0.67), (0.25, 0.014, 0.06), MAT["steel"], 0.008, 2)
    return c


def build_drone_swarm():
    c = new_asset("Drone_Swarm")
    for index, (x, y, z, yaw) in enumerate(((-0.70, 0.15, 0.50, 0.2), (0.70, 0.12, 0.62, 1.3),
                                             (0, -0.48, 0.92, 2.6), (-0.15, 0.66, 1.06, 0.7))):
        base_x, base_y, base_z = x, y, z
        body = rounded_box("Swarm drone %02d | shell" % index, (x, y, z), (0.40, 0.34, 0.13), MAT["red"] if index % 2 == 0 else MAT["black"], 0.07, 5)
        body.rotation_euler[2] = yaw
        sphere("Swarm drone %02d | sensor" % index, (x, y - 0.16, z - 0.005), (0.055, 0.025, 0.045), MAT["lens"], 16, 10)
        for sx in (-1, 1):
            for sy in (-1, 1):
                mx, my = x + sx * 0.27, y + sy * 0.22
                cylinder_between("Swarm drone %02d | rotor arm" % index, (x, y, z), (mx, my, z + 0.035), 0.021, MAT["steel"], 16)
                cylinder("Swarm drone %02d | rotor motor" % index, (mx, my, z + 0.07), 0.07, 0.08, MAT["alloy"], 20)
                blade = rounded_box("Swarm drone %02d | prop blade" % index, (mx, my, z + 0.12), (0.25, 0.035, 0.012), MAT["black"], 0.01, 2)
                blade.rotation_euler[2] = yaw + (sx * sy) * 0.8
                sphere("Swarm drone %02d | threat LED" % index, (mx, my, z + 0.17), (0.022, 0.022, 0.012), MAT["red_light"], 10, 6)
        for sx in (-0.13, 0.13):
            cylinder_between("Swarm drone %02d | landing foot" % index, (x + sx, y, z - 0.06), (x + sx, y, z - 0.21), 0.018, MAT["steel"], 14)
    return c


def build_sapper():
    c = new_asset("Sapper_Bot")
    # Track assemblies and road wheels.
    for side in (-1, 1):
        x = side * 0.48
        rounded_box("Sapper | continuous track belt", (x, 0.02, 0.35), (0.25, 1.20, 0.42), MAT["rubber"], 0.17, 8)
        for y in (-0.42, -0.21, 0, 0.21, 0.42):
            cylinder("Sapper | road wheel", (x + side * 0.135, y, 0.35), 0.145, 0.055, MAT["steel"], 24, (0, math.pi / 2, 0))
            cylinder("Sapper | wheel hub", (x + side * 0.17, y, 0.35), 0.053, 0.025, MAT["blue"], 20, (0, math.pi / 2, 0))
        for y in (-0.48, 0.48):
            sphere("Sapper | idler sprocket", (x + side * 0.14, y, 0.35), (0.09, 0.09, 0.09), MAT["black"], 16, 10)
    rounded_box("Sapper | armored chassis", (0, 0.02, 0.72), (0.95, 1.05, 0.50), MAT["red"], 0.15, 8)
    rounded_box("Sapper | upper electronics pod", (0, 0.08, 1.04), (0.65, 0.65, 0.22), MAT["black"], 0.10, 7)
    rounded_box("Sapper | replaceable front armor", (0, -0.53, 0.76), (0.66, 0.12, 0.35), MAT["alloy"], 0.055, 5)
    # Threat optics and a compact non-functional breaching claw silhouette.
    sphere("Sapper | stereo optic left", (-0.17, -0.611, 0.93), (0.058, 0.024, 0.058), MAT["red_light"], 16, 10)
    sphere("Sapper | stereo optic right", (0.17, -0.611, 0.93), (0.058, 0.024, 0.058), MAT["lens"], 16, 10)
    cylinder_between("Sapper | tool actuator", (0, -0.56, 0.62), (0, -0.92, 0.43), 0.075, MAT["steel"])
    cylinder("Sapper | wrist pivot", (0, -0.91, 0.40), 0.13, 0.19, MAT["alloy"], 24, (math.pi / 2, 0, 0))
    for side in (-1, 1):
        cylinder_between("Sapper | claw prong", (side * 0.065, -1.0, 0.4), (side * 0.15, -1.25, 0.3), 0.028, MAT["steel"], 16)
        cylinder_between("Sapper | claw tine", (side * 0.15, -1.25, 0.3), (side * 0.05, -1.38, 0.28), 0.024, MAT["red"], 16)
    for side in (-1, 1):
        rounded_box("Sapper | side armor plate", (side * 0.60, 0.05, 0.73), (0.08, 0.72, 0.28), MAT["red"], 0.035, 4)
        text_mesh("Sapper | side label", "S-04", (side * 0.648, 0.11, 0.73), 0.09, MAT["ceramic"], (math.pi / 2, 0, math.pi / 2))
    return c


def hemisphere_mesh(name, radius, location, material, segments=48, rings=14):
    vertices = []
    faces = []
    for ring in range(rings + 1):
        theta = (math.pi / 2) * ring / rings
        for seg in range(segments):
            phi = math.tau * seg / segments
            vertices.append((math.cos(phi) * math.cos(theta) * radius,
                             math.sin(phi) * math.cos(theta) * radius,
                             math.sin(theta) * radius))
    for ring in range(rings):
        for seg in range(segments):
            a = ring * segments + seg
            b = ring * segments + (seg + 1) % segments
            c = (ring + 1) * segments + (seg + 1) % segments
            d = (ring + 1) * segments + seg
            faces.append((a, b, c, d))
    mesh = bpy.data.meshes.new(name + " mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(material)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    current_collection.objects.link(obj)
    obj.location = location
    for polygon in mesh.polygons:
        polygon.use_smooth = True
    solidify = obj.modifiers.new("Thin laminated barrier", "SOLIDIFY")
    solidify.thickness = 0.018
    return obj


def build_shield():
    c = new_asset("Shield_Dome")
    cylinder("Shield | armored emitter plinth", (0, 0, 0.18), 2.25, 0.36, MAT["black"], 64, bevel=0.075)
    torus("Shield | lower emitter ring", (0, 0, 0.39), 2.08, 0.045, MAT["blue_light"])
    torus("Shield | upper emitter ring", (0, 0, 0.54), 1.84, 0.023, MAT["steel"])
    hemisphere_mesh("Shield | translucent field membrane", 1.86, (0, 0, 0.52), MAT["glass"])
    # Segmented ribs follow the dome meridians, leaving most of the clear surface visible.
    ribs = []
    for i in range(12):
        angle = i * math.tau / 12
        points = []
        for j in range(18):
            theta = (math.pi / 2) * j / 17
            r = 1.88
            points.append((math.cos(angle) * math.cos(theta) * r,
                           math.sin(angle) * math.cos(theta) * r,
                           0.52 + math.sin(theta) * r))
        for j in range(len(points) - 1):
            ribs.append(cylinder_between("Shield | titanium meridian rib", points[j], points[j + 1], 0.018, MAT["blue"], 10))
    merge_meshes(ribs, "Shield | continuous titanium meridian frame")
    sphere("Shield | crown node", (0, 0, 2.44), (0.12, 0.12, 0.10), MAT["blue_light"], 20, 12)
    for i in range(8):
        angle = i * math.tau / 8
        x, y = math.cos(angle) * 2.1, math.sin(angle) * 2.1
        cylinder("Shield | emitter bollard", (x, y, 0.54), 0.075, 0.43, MAT["alloy"], 20)
        sphere("Shield | emitter lens", (x, y, 0.77), (0.07, 0.07, 0.06), MAT["blue_light"], 16, 10)
    return c


def build_firewall():
    c = new_asset("Firewall_Wall")
    rounded_box("Firewall | armored base", (0, 0, 0.20), (5.7, 1.25, 0.40), MAT["black"], 0.12, 6)
    for panel in range(3):
        x = (panel - 1) * 1.72
        rounded_box("Firewall | shield panel frame", (x, 0.03, 1.56), (1.61, 0.16, 2.37), MAT["alloy"], 0.10, 6)
        rounded_box("Firewall | translucent barrier", (x, -0.07, 1.56), (1.34, 0.04, 2.11), MAT["glass"], 0.07, 5)
        rounded_box("Firewall | panel cap", (x, -0.08, 2.66), (1.41, 0.09, 0.10), MAT["steel"], 0.035, 4)
        for z in (0.70, 2.42):
            sphere("Firewall | panel node", (x, -0.14, z), (0.075, 0.04, 0.075), MAT["blue_light"], 16, 10)
        for row in range(7):
            rounded_box("Firewall | data lattice", (x, -0.105, 0.78 + row * 0.25), (1.19, 0.014, 0.018), MAT["blue_light"], 0.005, 2)
        for col in (-0.46, 0, 0.46):
            rounded_box("Firewall | glass mullion", (x + col, -0.112, 1.55), (0.018, 0.015, 1.95), MAT["blue"], 0.006, 2)
    for x in (-2.25, 2.25):
        rounded_box("Firewall | end brace", (x, 0.08, 1.50), (0.15, 0.25, 2.48), MAT["steel"], 0.045, 4)
    for i in range(12):
        x = -2.6 + i * 0.47
        rounded_box("Firewall | base status pixel", (x, -0.64, 0.21), (0.11, 0.025, 0.025), MAT["blue_light"], 0.007, 2)
    return c


def build_ghost_reveal():
    c = new_asset("Ghost_Reveal")
    cylinder("Reveal | portable scan base", (0, 0, 0.16), 1.08, 0.29, MAT["black"], 64, bevel=0.065)
    torus("Reveal | scan emitter ring", (0, 0, 0.32), 0.88, 0.035, MAT["blue_light"])
    cylinder("Reveal | instrument housing", (0, 0, 0.45), 0.53, 0.22, MAT["alloy"], 48, bevel=0.045)
    cylinder("Reveal | mast collar", (0, 0, 0.61), 0.26, 0.16, MAT["black"], 32)
    cylinder_between("Reveal | sensor mast", (0, 0, 0.65), (0, 0, 1.85), 0.045, MAT["steel"])
    torus("Reveal | radar ring low", (0, 0, 1.1), 0.56, 0.018, MAT["blue_light"])
    torus("Reveal | radar ring high", (0, 0, 1.65), 0.81, 0.015, MAT["blue_light"])
    sphere("Reveal | radar bulb", (0, 0, 1.95), (0.13, 0.13, 0.13), MAT["blue_light"], 20, 12)
    for i in range(8):
        angle = i * math.tau / 8
        cylinder_between("Reveal | antenna rod", (math.cos(angle) * 0.70, math.sin(angle) * 0.70, 0.35),
                         (math.cos(angle) * 0.70, math.sin(angle) * 0.70, 0.58), 0.018, MAT["steel"], 12)
        sphere("Reveal | perimeter LED", (math.cos(angle) * 0.88, math.sin(angle) * 0.88, 0.34),
               (0.035, 0.035, 0.02), MAT["blue_light"], 10, 6)
    for i in range(12):
        angle = i * math.tau / 12
        cylinder_between("Reveal | dial engraving", (math.cos(angle) * 0.38, math.sin(angle) * 0.38, 0.57),
                         (math.cos(angle) * 0.47, math.sin(angle) * 0.47, 0.57), 0.008, MAT["ceramic"], 8)
    return c


def build_clock():
    c = new_asset("Hidden_Clock")
    # A plausible smart clock with brushed bezel, a recessed dial and a status window.
    rounded_box("Clock | weighted plinth", (0, 0, 0.13), (1.04, 0.48, 0.25), MAT["black"], 0.10, 6)
    rounded_box("Clock | walnut enclosure", (0, 0.03, 0.92), (0.98, 0.32, 1.43), MAT["ceramic_dark"], 0.15, 8)
    rounded_box("Clock | rear enclosure", (0, 0.19, 0.92), (0.88, 0.16, 1.28), MAT["alloy"], 0.09, 6)
    # A circular dial lies in the X-Z plane facing the viewer (-Y).
    cylinder("Clock | dial bezel", (0, -0.17, 1.03), 0.43, 0.11, MAT["brass"], 64, (math.pi / 2, 0, 0), 0.025)
    cylinder("Clock | enamel face", (0, -0.235, 1.03), 0.365, 0.035, MAT["ceramic"], 64, (math.pi / 2, 0, 0), 0.008)
    cylinder("Clock | inner dial", (0, -0.258, 1.03), 0.325, 0.012, MAT["ceramic_light"] if "ceramic_light" in MAT else MAT["ceramic"], 64, (math.pi / 2, 0, 0), 0.003)
    for i in range(60):
        angle = i * math.tau / 60
        radius = 0.295
        x, z = math.sin(angle) * radius, 1.03 + math.cos(angle) * radius
        mark = rounded_box("Clock | minute index", (x, -0.273, z), (0.012 if i % 5 else 0.027, 0.007, 0.026 if i % 5 else 0.042),
                           MAT["brass"] if i % 5 == 0 else MAT["alloy"], 0.003, 2)
        mark.rotation_euler[1] = angle
    # Raised hands at an illustrative time.
    cylinder_between("Clock | minute hand", (0, -0.29, 1.03), (0.10, -0.29, 1.25), 0.012, MAT["black"], 12)
    cylinder_between("Clock | hour hand", (0, -0.295, 1.03), (-0.15, -0.295, 0.98), 0.019, MAT["black"], 12)
    sphere("Clock | hand pin", (0, -0.31, 1.03), (0.03, 0.016, 0.03), MAT["brass"], 16, 10)
    rounded_box("Clock | low energy display bezel", (0, -0.18, 0.36), (0.48, 0.13, 0.16), MAT["black"], 0.045, 4)
    rounded_box("Clock | low energy display", (0, -0.253, 0.36), (0.32, 0.018, 0.075), MAT["blue_light"], 0.015, 3)
    for x in (-0.33, 0.33):
        screw("Clock | case screw", (x, -0.18, 0.48), 0.018)
    return c


def build_plant():
    c = new_asset("Hidden_Plant")
    # Ceramic tapered planter with rolled rim, visible soil and layered leaves.
    cylinder("Plant | planter foot", (0, 0, 0.12), 0.39, 0.20, MAT["black"], 40, bevel=0.025)
    bpy.ops.mesh.primitive_cone_add(vertices=48, radius1=0.39, radius2=0.55, depth=0.86, location=(0, 0, 0.62))
    pot = place(bpy.context.object)
    pot.name = "Plant | glazed ceramic pot"
    pot.data.materials.append(MAT["concrete_light"] if "concrete_light" in MAT else MAT["ceramic"])
    for polygon in pot.data.polygons:
        polygon.use_smooth = True
    torus("Plant | rolled planter lip", (0, 0, 1.05), 0.54, 0.055, MAT["ceramic"])
    cylinder("Plant | rich soil", (0, 0, 1.03), 0.48, 0.035, MAT["soil"], 48, bevel=0.006)

    # Tapered leaf blades with a center rib; slight curvature keeps the silhouette organic.
    def leaf(name, base, tip, width, material, bend):
        base, tip = Vector(base), Vector(tip)
        side = Vector((-bend[1], bend[0], 0)).normalized() * width
        mid = (base + tip) * 0.5 + Vector((bend[0], bend[1], 0))
        verts = [base, mid - side, tip, mid + side, mid + Vector((0, 0, 0.018))]
        faces = [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)]
        mesh = bpy.data.meshes.new(name + " mesh")
        mesh.from_pydata(verts, [], faces)
        mesh.materials.append(material)
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        current_collection.objects.link(obj)
        solid = obj.modifiers.new("Leaf thickness", "SOLIDIFY")
        solid.thickness = 0.012
        bevel = obj.modifiers.new("Soft leaf edge", "BEVEL")
        bevel.width = 0.008
        bevel.segments = 2
        return obj

    count = 14
    for i in range(count):
        angle = i * math.tau / count
        radial = Vector((math.cos(angle), math.sin(angle), 0))
        base = radial * (0.10 + 0.06 * (i % 3)) + Vector((0, 0, 1.02 + (i % 3) * 0.045))
        tip_height = 2.00 + (i % 5) * 0.16
        reach = 0.35 + (i % 4) * 0.06
        tip = radial * reach + Vector((0, 0, tip_height))
        width = 0.095 + (i % 4) * 0.018
        leaf("Plant | broad leaf", base, tip, width, MAT["leaf"] if i % 3 else MAT["leaf_light"], (radial.x * 0.11, radial.y * 0.11))
        cylinder_between("Plant | leaf midrib", base, (base + tip) * 0.55, 0.008, MAT["leaf_light"], 8)
    for i in range(5):
        angle = i * math.tau / 5
        cylinder_between("Plant | stem", (math.cos(angle) * 0.06, math.sin(angle) * 0.06, 1.04),
                         (math.cos(angle) * 0.16, math.sin(angle) * 0.16, 2.26 + (i % 3) * 0.12), 0.022, MAT["leaf"], 12)
    return c


def build_book():
    c = new_asset("Hidden_Book")
    # Closed field manual with separate page block, board covers, spine and tooling.
    rounded_box("Book | page block", (0, 0, 0.20), (1.13, 0.78, 0.24), MAT["pages"], 0.035, 4)
    rounded_box("Book | lower cover board", (0, 0.03, 0.085), (1.22, 0.86, 0.11), MAT["book"], 0.05, 5)
    rounded_box("Book | upper cover board", (0, 0.03, 0.345), (1.22, 0.86, 0.105), MAT["book"], 0.05, 5)
    rounded_box("Book | spine", (-0.60, 0.03, 0.215), (0.13, 0.84, 0.28), MAT["brass"], 0.035, 4)
    # Page ruling and layered page edge lines on the open side.
    for i in range(8):
        z = 0.115 + i * 0.024
        rounded_box("Book | page edge", (0.012, -0.365, z), (0.95, 0.012, 0.005), MAT["concrete_light"], 0.001, 1)
    for x in (-0.53, 0.52):
        rounded_box("Book | cover corner emboss", (x, -0.32, 0.402), (0.12, 0.12, 0.012), MAT["brass"], 0.025, 4)
    rounded_box("Book | title plaque", (0.05, -0.12, 0.405), (0.52, 0.32, 0.018), MAT["black"], 0.035, 4)
    text_mesh("Book | title", "NETWORK\nDEFENSE", (0.05, -0.145, 0.418), 0.10, MAT["gold"], (0, 0, 0))
    text_mesh("Book | spine title", "FIELD MANUAL", (-0.671, 0.03, 0.20), 0.064, MAT["gold"], (math.pi / 2, 0, math.pi / 2))
    for i in range(5):
        rounded_box("Book | page marker", (0.47, -0.41, 0.16 + i * 0.025), (0.14, 0.035, 0.008), MAT["blue_light"] if i == 4 else MAT["brass"], 0.003, 2)
    return c


def build_flag():
    c = new_asset("Captured_Flag_VFX")
    cylinder("Flag | weighted foot", (0, 0, 0.12), 0.47, 0.22, MAT["black"], 48, bevel=0.05)
    torus("Flag | foot trim", (0, 0, 0.24), 0.37, 0.022, MAT["red_light"])
    cylinder_between("Flag | polished mast", (0, 0, 0.24), (0, 0, 2.85), 0.035, MAT["steel"])
    sphere("Flag | mast finial", (0, 0, 2.92), (0.08, 0.08, 0.09), MAT["brass"], 20, 12)
    # Slightly wind-curved cloth mesh with a reinforced hem and capture insignia.
    nx, nz = 18, 10
    verts = []
    faces = []
    for row in range(nz + 1):
        z = 2.72 - row * 0.17
        for col in range(nx + 1):
            x = 0.03 + col * 0.17
            y = -0.02 + math.sin(col * 0.42 + row * 0.18) * 0.09 + (col / nx) ** 2 * 0.08
            verts.append((x, y, z))
    for row in range(nz):
        for col in range(nx):
            a = row * (nx + 1) + col
            faces.append((a, a + 1, a + nx + 2, a + nx + 1))
    mesh = bpy.data.meshes.new("Flag | stitched cloth mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(MAT["flag"])
    mesh.update()
    cloth = bpy.data.objects.new("Flag | captured banner", mesh)
    current_collection.objects.link(cloth)
    solid = cloth.modifiers.new("Cloth double face", "SOLIDIFY")
    solid.thickness = 0.012
    for polygon in mesh.polygons:
        polygon.use_smooth = True
    rounded_box("Flag | reinforced top seam", (0.03 + (nx * 0.17) / 2, 0.0, 2.70), (nx * 0.17, 0.055, 0.07), MAT["alloy"], 0.025, 3)
    # Capture glyph is a high-contrast diamond and crosshair rather than text-heavy art.
    cylinder("Flag | capture badge backing", (0.76, -0.02, 2.00), 0.29, 0.025, MAT["black"], 48, (math.pi / 2, 0, 0))
    torus("Flag | capture badge ring", (0.76, -0.045, 2.00), 0.22, 0.024, MAT["gold"], (math.pi / 2, 0, 0))
    rounded_box("Flag | capture glyph vertical", (0.76, -0.065, 2.00), (0.035, 0.02, 0.24), MAT["ceramic"], 0.01, 2)
    rounded_box("Flag | capture glyph horizontal", (0.76, -0.065, 2.00), (0.24, 0.02, 0.035), MAT["ceramic"], 0.01, 2)
    for i in range(5):
        sphere("Flag | mast pulse", (0, 0, 0.36 + i * 0.12), (0.05, 0.05, 0.02), MAT["red_light"], 12, 8)
    return c


BUILDERS = [
    ("Router_Device", build_router),
    ("IP_Camera", build_ip_camera),
    ("Smart_Plug", build_smart_plug),
    ("Smart_Speaker", build_speaker),
    ("Port_House_Fortress", build_fortress),
    ("Scout_Drone", build_scout_drone),
    ("Drone_Swarm", build_drone_swarm),
    ("Sapper_Bot", build_sapper),
    ("Shield_Dome", build_shield),
    ("Firewall_Wall", build_firewall),
    ("Ghost_Reveal", build_ghost_reveal),
    ("Hidden_Clock", build_clock),
    ("Hidden_Plant", build_plant),
    ("Hidden_Book", build_book),
    ("Captured_Flag_VFX", build_flag),
]


asset_collections = []
for filename, builder in BUILDERS:
    collection = builder()
    asset_collections.append((filename, collection))
    export_asset(collection, filename)

# Keep an editable, organized Blender master with a renderable overview scene.
current_collection = None
preview = bpy.data.collections.new("PREVIEW | asset sheet stage")
scene.collection.children.link(preview)
current_collection = preview
platform_mat = principled("Preview stage | basalt", (0.018, 0.027, 0.042), 0.46, 0.35)
trim_mat = principled("Preview stage | cyan trim", (0.02, 0.26, 0.34), 0.35, 0.22, (0.02, 0.35, 0.66), 1.5)
rounded_box("Preview | gallery floor", (0, 0, -0.38), (35.5, 21.5, 0.65), platform_mat, 0.3, 8)
rounded_box("Preview | lower reveal", (0, 0, -0.75), (36.4, 22.3, 0.16), MAT["black"], 0.08, 5)
rounded_box("Preview | front cyan line", (0, -10.5, -0.025), (34.8, 0.035, 0.04), trim_mat, 0.012, 2)

for index, (filename, collection) in enumerate(asset_collections):
    row = index // 5
    col = index % 5
    location = Vector(((col - 2) * 6.7, (1 - row) * 5.8, 0.03))
    pedestal = cylinder("Preview | display pedestal", (location.x, location.y, -0.02), 1.42, 0.12,
                        MAT["black"], 64, bevel=0.025)
    torus("Preview | luminous plinth rim", (location.x, location.y, 0.045), 1.28, 0.018, trim_mat)
    instance = bpy.data.objects.new("Preview instance | " + filename, None)
    preview.objects.link(instance)
    instance.instance_type = "COLLECTION"
    instance.instance_collection = collection
    instance.location = location

world = scene.world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.018, 0.028, 0.045, 1.0)
world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.23


def area_light(name, location, energy, color, size, target=(0, 0, 0.8)):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = energy
    data.color = color
    data.shape = "DISK"
    data.size = size
    obj = bpy.data.objects.new(name, data)
    preview.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()
    return obj


area_light("Preview | cool key", (1, -11, 18), 5200, (0.64, 0.79, 1.0), 10)
area_light("Preview | blue rim", (-17, 2, 10), 3600, (0.14, 0.39, 1.0), 9)
area_light("Preview | warm rim", (16, 8, 12), 2900, (1.0, 0.36, 0.18), 8)
area_light("Preview | overhead softbox", (0, 12, 17), 4500, (0.7, 0.88, 1.0), 12)

camera_data = bpy.data.cameras.new("Preview | asset sheet camera")
camera = bpy.data.objects.new("Preview | asset sheet camera", camera_data)
preview.objects.link(camera)
camera.location = (22.0, -34.0, 27.0)
camera.rotation_euler = (Vector((0, 0, 0.55)) - camera.location).to_track_quat("-Z", "Y").to_euler()
camera_data.type = "ORTHO"
camera_data.ortho_scale = 39.5
scene.camera = camera
scene.render.filepath = PREVIEW_PNG
if hasattr(scene, "eevee"):
    try:
        scene.eevee.taa_render_samples = 48
    except Exception:
        pass
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"

bpy.ops.wm.save_as_mainfile(filepath=MASTER_BLEND)
bpy.ops.render.render(write_still=True)
print("Saved editable master:", MASTER_BLEND)
print("Rendered contact sheet:", PREVIEW_PNG)
print("Generated", len(asset_collections), "realistic Member 4 models.")
