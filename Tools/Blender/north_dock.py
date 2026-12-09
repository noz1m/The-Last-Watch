"""Build editable CAM 01 daylight study and the two Unity FBX meshes.

Run with Blender in background and pass the Unity study JSON, FBX directory,
and study output directory after --.
"""
import json
import math
from pathlib import Path
import random
import sys

import bpy
from mathutils import Matrix, Vector
from mathutils.noise import noise

ROOT = Path(__file__).resolve().parents[2]
TEXTURES = ROOT / "Assets/Downloaded/Poly Haven Reserve Materials"
RNG = random.Random(83)


def material(name, color, roughness, metallic=0):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1)
    result.use_nodes = True
    shader = result.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    return result, shader


def wood(material_name, tint, roughness, textured=True):
    mat, shader = material(material_name, tint, roughness)
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    if textured:
        base = nodes.new("ShaderNodeTexImage")
        base.image = bpy.data.images.load(str(TEXTURES / "wood_floor_worn/Diffuse.jpg"), check_existing=True)
        color = nodes.new("ShaderNodeMixRGB")
        color.blend_type = "MULTIPLY"
        color.inputs[0].default_value = 1
        color.inputs[2].default_value = (*tint, 1)
        links.new(base.outputs["Color"], color.inputs[1])
        links.new(color.outputs[0], shader.inputs["Base Color"])
        texture = nodes.new("ShaderNodeTexImage")
        texture.image = bpy.data.images.load(str(TEXTURES / "wood_floor_worn/nor_gl.jpg"), check_existing=True)
        texture.image.colorspace_settings.name = "Non-Color"
        normal = nodes.new("ShaderNodeNormalMap")
        normal.inputs["Strength"].default_value = .4
        links.new(texture.outputs["Color"], normal.inputs["Color"])
        links.new(normal.outputs["Normal"], shader.inputs["Normal"])
    return mat


def make_mesh(name, vertices, faces, mat):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    mesh.materials.append(mat)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def configure_bevel(obj, radius):
    bevel = obj.modifiers.new("Rounded wearing edges", "BEVEL")
    bevel.width = radius
    bevel.segments = 2
    bevel.limit_method = "ANGLE"
    bevel.harden_normals = True
    normal = obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    normal.keep_sharp = True


def box(name, at, size, mat, radius=.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(mat)
    if radius:
        configure_bevel(obj, radius)
    return obj


def join(objects, name):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        for modifier in list(obj.modifiers):
            bpy.ops.object.modifier_apply(modifier=modifier.name)
    if len(objects) > 1:
        bpy.ops.object.join()
    result = bpy.context.object
    result.name = name
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    return result


def beam(name, start, end, thickness, mat):
    start, end = Vector(start), Vector(end)
    direction = end - start
    obj = box(name, (start + end) * .5, (thickness, thickness, direction.length), mat, .009)
    obj.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
    return obj


def dock_mesh(timber, metal):
    parts = []
    for index in range(70):
        platform = index >= 60
        y = (11.7 + (index - 60) * .4) if platform else (-11.8 + index * .4)
        board = box("Silvered plank", (RNG.uniform(-.01, .01), y, -.069),
                    ((7 if platform else 2.6) - RNG.uniform(0, .04),
                     RNG.uniform(.370, .393), .138), timber, RNG.uniform(.009, .015))
        # Give each board a different stretch and offset along the same texture grain.
        for loop in board.data.uv_layers.active.data:
            uv = loop.uv.copy()
            loop.uv = (uv.x * (2.5 if platform else 1.15) + index * .17, uv.y * .48 + index * .37)
        parts.append(board)
    for x in (-1.03, 1.03):
        parts.append(box("Longitudinal support", (x, -.23, -.22), (.18, 23.6, .23), timber, .02))
        for y in (-9.3, -3.4, 2.6, 8.7):
            parts.append(beam("Support knee", (x, y - .49, -.96), (x, y + .32, -.29), .125, timber))
    for x in (-1.16, 1.16):
        for y in (-10.6, -7.5, -4.4, -1.3, 1.8, 4.9, 8, 11.1, 13.9):
            parts.append(box("Recessed bolt", (x, y, .006), (.049, .049, .013), metal, .005))
    return join(parts, "North Dock Deck")


# Half-width and sheer describe the stern, body and stem in metres.
STATIONS = [
    (-2.09, .49, .37), (-1.86, .594, .351), (-1.52, .69, .327),
    (-1.10, .757, .307), (-.61, .808, .302), (-.13, .828, .300),
    (.38, .804, .309), (.83, .735, .326), (1.25, .608, .362),
    (1.60, .451, .408), (1.88, .273, .466), (2.08, .096, .527), (2.15, .021, .55),
]


def rowboat(paint, timber, oiled, metal):
    hull_items = []
    layers = (0, .24, .49, .74, 1)

    def profile(station, side, layer, inside=False, lip=0):
        y, width, top = station
        keel = -.23 + .20 * (abs(y) / 2.15) ** 2
        if inside:
            keel += .25
        x = side * max(.009, width * (.63 + .37 * math.sin(layer * math.pi / 2)) - (.045 if inside else 0) + lip)
        return x, y, keel + (top - keel) * layer

    def strip(name, side, lower, upper, inner, mat, overlap=False):
        vertices = [profile(station, side, layer, inner, margin)
                    for station in STATIONS for layer, margin in ((lower, .007 if overlap else 0), (upper, 0))]
        reverse = (side < 0) ^ inner
        faces = []
        for i in range(len(STATIONS) - 1):
            j = 2 * i
            polygon = (j, j + 2, j + 3, j + 1)
            faces.append(polygon[::-1] if reverse else polygon)
        obj = make_mesh(name, vertices, faces, mat)
        for face in obj.data.polygons:
            face.use_smooth = True
        return obj

    for side in (-1, 1):
        for n in range(len(layers) - 1):
            hull_items.append(strip("Lapstrake", side, layers[n], layers[n + 1], False, paint, overlap=True))
        hull_items.append(strip("Inner hull", side, 0, 1, True, oiled))
        outer = [profile(station, side, 1, lip=.023) for station in STATIONS]
        inner = [profile(station, side, 1, True) for station in STATIONS]
        face_vertices = outer + inner
        count = len(STATIONS)
        faces = [(i, i + 1, i + 1 + count, i + count) for i in range(count - 1)]
        if side < 0:
            faces = [face[::-1] for face in faces]
        rail = make_mesh("Rounded gunwale", face_vertices, faces, timber)
        shell = rail.modifiers.new("Gunwale thickness", "SOLIDIFY")
        shell.thickness = .032
        configure_bevel(rail, .008)
        hull_items.append(rail)
    for inside, mat in ((False, paint), (True, oiled)):
        points = [profile(station, side, 0, inside) for station in STATIONS for side in (-1, 1)]
        faces = [(j, j + 1, j + 3, j + 2) for j in range(0, len(points) - 2, 2)]
        hull_items.append(make_mesh("Bilge floor", points, faces if inside else [face[::-1] for face in faces], mat))
    for i in (0, -1):
        station = STATIONS[i]
        points = [profile(station, side, layer) for side, layer in ((-1, 0), (1, 0), (1, 1), (-1, 1))]
        hull_items.append(make_mesh("Keel end", points, [(0, 1, 2, 3) if i == 0 else (3, 2, 1, 0)], paint))
    for i, (y, width) in enumerate(zip((-1.36, -.17, 1.09), (1.18, 1.5, 1.16))):
        hull_items.append(box("Rounded thwart", (0, y, .204), (width, .26 if i != 1 else .32, .064), oiled, .021))
    for x in (-.18, .13):
        hull_items.append(beam("Oar shaft", (x, -1.12, .258), (x + .11, .91, .259), .032, timber))
        hull_items.append(box("Oar blade", (x + .11, .84, .264), (.15, .39, .028), oiled, .013))
    for x in (-.84, .84):
        hull_items.append(box("Oarlock fitting", (x, .02, .32), (.076, .089, .043), metal, .012))
    result = join(hull_items, "North Dock Rowboat")
    # Use longitudinal texture coordinates for the hull and thwarts created from profiles.
    if not result.data.uv_layers:
        result.data.uv_layers.new()
    for polygon in result.data.polygons:
        for i in polygon.loop_indices:
            point = result.data.vertices[result.data.loops[i].vertex_index].co
            result.data.uv_layers.active.data[i].uv = ((point.y + 2.2) * .68, point.x * .48 + point.z * .98)
    return result


def export_fbx(obj, path):
    # This Unity importer maps Blender +Y to the dock's -Z. Reflect the
    # export copy so the waterward platform and bow retain their positions.
    export = obj.copy()
    export.data = obj.data.copy()
    bpy.context.collection.objects.link(export)
    export.data.transform(Matrix.Diagonal((1, -1, 1, 1)))
    export.data.flip_normals()
    export.data.update()
    bpy.ops.object.select_all(action="DESELECT")
    export.select_set(True)
    bpy.context.view_layer.objects.active = export
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, axis_forward="-Z",
                             axis_up="Y", add_leaf_bones=False, bake_space_transform=True, path_mode="STRIP")
    mesh = export.data
    bpy.data.objects.remove(export, do_unlink=True)
    bpy.data.meshes.remove(mesh)


def ground(study):
    mat, shader = material("Shore · stone, needles and path", (.16, .21, .10), .91)
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    attr = nodes.new("ShaderNodeVertexColor")
    attr.layer_name = "ShoreColor"
    wave = nodes.new("ShaderNodeTexNoise")
    wave.inputs["Scale"].default_value = 135
    wave.inputs["Detail"].default_value = 3
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = .35
    bump.inputs["Distance"].default_value = .07
    links.new(wave.outputs["Fac"], bump.inputs["Height"])
    links.new(bump.outputs[0], shader.inputs["Normal"])
    ground_texture = nodes.new("ShaderNodeTexImage")
    ground_texture.image = bpy.data.images.load(str(TEXTURES / "forrest_ground_03/Diffuse.jpg"), check_existing=True)
    coords = nodes.new("ShaderNodeTexCoord")
    scale = nodes.new("ShaderNodeVectorMath")
    scale.operation = "SCALE"
    scale.inputs["Scale"].default_value = .37
    links.new(coords.outputs["Object"], scale.inputs[0])
    links.new(scale.outputs["Vector"], ground_texture.inputs["Vector"])
    mixed = nodes.new("ShaderNodeMixRGB")
    mixed.blend_type = "MULTIPLY"
    mixed.inputs[0].default_value = .56
    links.new(attr.outputs["Color"], mixed.inputs[1])
    links.new(ground_texture.outputs["Color"], mixed.inputs[2])
    links.new(mixed.outputs[0], shader.inputs["Base Color"])
    width, length = study["width"], study["length"]
    vertices = [(x * 2 - (width - 1), z * 2 - 65, study["height"][z * width + x])
                for z in range(length) for x in range(width)]
    faces = [(z * width + x, z * width + x + 1, (z + 1) * width + x + 1, (z + 1) * width + x)
             for z in range(length - 1) for x in range(width - 1)]
    obj = make_mesh("Unity terrain · 2 m sampling", vertices, faces, mat)
    colors = obj.data.color_attributes.new(name="ShoreColor", type="FLOAT_COLOR", domain="POINT")
    shore = study["water"]
    for i, (x, y, z) in enumerate(vertices):
        detail = noise(Vector((x * .19, y * .19, 1.0))) * .32
        path_width = abs(x - math.sin(max(0, -y - 12) * .17) * 2)
        if z < shore + .35:
            c = (.15, .143, .10)
        elif -37 < y < -10 and path_width < 1.8:
            c = (.24, .175, .103)
        else:
            c = (.083 + max(0, .2 - (z - shore) * .12), .123, .044)
        colors.data[i].color = (*(value * (1 + detail) for value in c), 1)
    for poly in obj.data.polygons:
        poly.use_smooth = True


def xyz(point):
    return Vector((point["x"], point["z"], point["y"]))


def spruce_proxy(bark, needles):
    parts = []
    bpy.ops.mesh.primitive_cone_add(vertices=7, radius1=.24, radius2=.055, depth=8.8, location=(0, 0, 4.4))
    trunk = bpy.context.object
    trunk.data.materials.append(bark)
    parts.append(trunk)
    verts = []
    faces = []
    for row in range(13):
        level = 2.0 + row * .56
        spread = 2.25 * (1 - row / 13) ** .79
        for branch in range(9):
            angle = (branch + row * .41) * math.tau / 9
            direction = Vector((math.cos(angle), math.sin(angle), 0))
            sideways = Vector((-direction.y, direction.x, 0))
            length = spread * RNG.uniform(.69, 1.28)
            root = Vector((0, 0, level + .58))
            for twig in (.42, .66, .91):
                base = root + direction * length * (twig - .25)
                tip = root + direction * length * twig + Vector((0, 0, -.42 * twig))
                width = sideways * length * .34 * (1 - twig * .57)
                n = len(verts)
                verts.extend((base, tip * .70 + base * .30 + width, tip, tip * .70 + base * .30 - width))
                faces.extend(((n, n+1, n+2), (n, n+2, n+3)))
    needles_obj = make_mesh("Layered needle sprays", verts, faces, needles)
    layer = needles_obj.data.uv_layers.new()
    uv = ((.30, .72), (.43, .81), (.30, .96), (.18, .81))
    for loop in needles_obj.data.loops:
        layer.data[loop.index].uv = uv[loop.vertex_index % 4]
    parts.append(needles_obj)
    result = join(parts, "Spruce study prototype")
    return result


def place_studies(study):
    rock_mat, _ = material("Granite and moss", (.19, .20, .135), .91)
    bark, _ = material("Spruce bark", (.116, .073, .035), .91)
    needles, _ = material("Spruce needles", (.032, .080, .026), .83)
    asset_root = ROOT / "Assets/Downloaded/Poly Haven Cinematic Reserve"
    fern_root = ROOT / "Assets/Downloaded/Poly Haven Forest Understory/fern_02"

    def photo_texture(mat, path, normal=None, alpha=None):
        shader = mat.node_tree.nodes.get("Principled BSDF")
        nodes, links = mat.node_tree.nodes, mat.node_tree.links

        def image_node(image_path, linear=False):
            node = nodes.new("ShaderNodeTexImage")
            node.image = bpy.data.images.load(str(image_path), check_existing=True)
            if linear:
                node.image.colorspace_settings.name = "Non-Color"
            return node

        links.new(image_node(path).outputs["Color"], shader.inputs["Base Color"])
        if normal:
            normal_map = nodes.new("ShaderNodeNormalMap")
            links.new(image_node(normal, True).outputs["Color"], normal_map.inputs["Color"])
            links.new(normal_map.outputs[0], shader.inputs["Normal"])
        if alpha:
            links.new(image_node(alpha, True).outputs["Color"], shader.inputs["Alpha"])

    def scan(path, name, mat, width):
        previous = set(bpy.context.scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(path))
        imported = set(bpy.context.scene.objects) - previous
        meshes = [obj for obj in imported if obj.type == "MESH"]
        helpers = [obj for obj in imported if obj.type != "MESH"]
        for obj in meshes:
            matrix = obj.matrix_world.copy()
            obj.parent = None
            obj.matrix_world = matrix
            obj.data.materials.clear()
            obj.data.materials.append(mat)
        proto = join(meshes, name)
        for obj in helpers:
            if obj.name in bpy.data.objects:
                bpy.data.objects.remove(obj, do_unlink=True)
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        center = sum((Vector(corner) for corner in proto.bound_box), Vector()) / 8
        base = min(corner[2] for corner in proto.bound_box)
        ratio = width / max(proto.dimensions.x, proto.dimensions.y)
        offset = Vector((center.x, center.y, base))
        for vertex in proto.data.vertices:
            vertex.co = (vertex.co - offset) * ratio
        return proto

    fir = asset_root / "fir_tree_01"
    photo_texture(needles, fir / "fir_tree_01_twig_diff_2k.jpg", alpha=fir / "fir_tree_01_twig_alpha_2k.jpg")
    moss = asset_root / "rock_moss_set_02"
    photo_texture(rock_mat, moss / "rock_moss_set_02_diff_2k.jpg", moss / "rock_moss_set_02_nor_gl_2k.jpg")
    fern_mat, _ = material("Shore ferns", (.065, .16, .035), .83)
    photo_texture(fern_mat, fern_root / "fern_02_diff_1k.jpg", alpha=fern_root / "fern_02_alpha_1k.png")
    rock = scan(moss / "MossRockGameLOD.fbx", "Scanned shore rock", rock_mat, 1.12)
    fern = scan(fern_root / "fern_02_LOD1.fbx", "Scanned fern", fern_mat, .93)
    spruce = spruce_proxy(bark, needles)
    for key, proto in (("rocks", rock), ("trees", spruce), ("ferns", fern)):
        for point in study[key]:
            obj = proto.copy()
            obj.data = proto.data
            bpy.context.collection.objects.link(obj)
            obj.location = xyz(point)
            if key == "rocks":
                obj.location.z -= .13
            obj.rotation_euler.z = RNG.uniform(0, math.tau)
            scale = RNG.uniform(.74, 1.40)
            obj.scale = (scale,) * 3
        bpy.data.objects.remove(proto, do_unlink=True)


def preview(study, deck, boat, timber, output):
    scene = bpy.context.scene
    ground(study)
    place_studies(study)
    for side in (-1, 1):
        for index in range(9):
            box("Existing pier pile", (side * 1.2, -11 + index * 3, -1.52), (.23, .23, 3.7), timber, .008)
    boat.location = xyz(study["boat"])
    boat.rotation_euler.z = -math.radians(study["boatYaw"])
    water, shader = material("Study water · wind ripple", (.052, .105, .108), .24)
    shader.inputs["Transmission Weight"].default_value = .62
    shader.inputs["IOR"].default_value = 1.333
    nodes, links = water.node_tree.nodes, water.node_tree.links
    coords = nodes.new("ShaderNodeTexCoord")
    ripples = nodes.new("ShaderNodeTexNoise")
    ripples.inputs["Scale"].default_value = 2.6
    ripples.inputs["Detail"].default_value = 3
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = .28
    bump.inputs["Distance"].default_value = .065
    links.new(coords.outputs["Object"], ripples.inputs["Vector"])
    links.new(ripples.outputs["Fac"], bump.inputs["Height"])
    links.new(bump.outputs[0], shader.inputs["Normal"])
    length_center = study["length"] - 66
    plane = box("Lake surface study", (0, length_center, study["water"] - .012),
                ((study["width"] - 1) * 2, (length_center + 65) * 2, .023), water)
    # Use a closed water surface whose mesh coordinates are in metres.
    plane.hide_set(False)

    camera = bpy.data.objects.new("CAM 01 · matched Unity view", bpy.data.cameras.new("CAM 01"))
    scene.collection.objects.link(camera)
    camera.location = xyz(study["camera"])
    forward, up = xyz(study["forward"]).normalized(), xyz(study["up"]).normalized()
    right = forward.cross(up).normalized()
    basis = (right, up, -forward)
    camera.rotation_euler = Matrix(basis).transposed().to_euler()
    camera.data.sensor_fit = "VERTICAL"
    camera.data.sensor_height = 24
    camera.data.lens = 12 / math.tan(math.radians(study["field"]) / 2)
    camera.data.clip_end = 350
    scene.camera = camera

    world = bpy.data.worlds.new("Soft cloud cover")
    scene.world = world
    world.use_nodes = True
    env = world.node_tree.nodes.new("ShaderNodeTexEnvironment")
    env.image = bpy.data.images.load(str(TEXTURES / "kloofendal_38d_partly_cloudy_puresky/Sky.hdr"), check_existing=True)
    background = world.node_tree.nodes.get("Background")
    background.inputs["Strength"].default_value = .48
    world.node_tree.links.new(env.outputs["Color"], background.inputs["Color"])
    key = bpy.data.lights.new("Soft break in cloud cover", "SUN")
    key.energy = .68
    key.angle = math.radians(20)
    light = bpy.data.objects.new(key.name, key)
    scene.collection.objects.link(light)
    light.rotation_euler = tuple(math.radians(v) for v in (38, -24, -22))
    fog = bpy.data.materials.new("Aerial haze beyond pier")
    fog.use_nodes = True
    fog.node_tree.nodes.clear()
    fog_node = fog.node_tree.nodes.new("ShaderNodeVolumeScatter")
    fog_node.inputs["Color"].default_value = (.69, .79, .82, 1)
    fog_node.inputs["Density"].default_value = .003
    fog_node.inputs["Anisotropy"].default_value = .18
    out = fog.node_tree.nodes.new("ShaderNodeOutputMaterial")
    fog.node_tree.links.new(fog_node.outputs[0], out.inputs["Volume"])
    box("Distant bank haze", (0, 68, 9.2), (215, 140, 23), fog)

    scene.render.engine = "CYCLES"
    scene.cycles.samples = 48
    scene.cycles.use_denoising = True
    scene.cycles.volume_bounces = 1
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.exposure = .42
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = str(output / "CAM 01 Daylight.png")
    bpy.context.preferences.filepaths.save_version = 0
    # The source FBXs declare their own texture paths; pack only the maps used
    # by the rebuilt materials, which point to the licensed local textures.
    for unused in list(bpy.data.materials):
        if unused.users == 0:
            bpy.data.materials.remove(unused)
    for image in list(bpy.data.images):
        if image.source == "FILE" and image.users == 0:
            bpy.data.images.remove(image)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(output / "North Dock.blend"))
    bpy.ops.render.render(write_still=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    study_file, models, output = map(Path, args[:3])
    study = json.loads(study_file.read_text())
    bpy.ops.wm.read_factory_settings(use_empty=True)
    timber = wood("WeatheredTimber", (.67, .55, .43), .71)
    oiled = wood("OiledWood", (.42, .30, .18), .54)
    paint, _ = material("HullPaint", (.105, .188, .104), .46)
    metal, _ = material("Galvanized", (.29, .31, .285), .43, .75)
    deck = dock_mesh(timber, metal)
    boat = rowboat(paint, timber, oiled, metal)
    if "--study-only" not in args[3:]:
        export_fbx(deck, models / "NorthDockDeck.fbx")
        export_fbx(boat, models / "NorthDockRowboat.fbx")
    print("North Dock mesh triangle counts", [(obj.name, sum(len(p.vertices) - 2 for p in obj.data.polygons)) for obj in (deck, boat)], flush=True)
    if "--models-only" not in args[3:]:
        preview(study, deck, boat, timber, output)


if __name__ == "__main__":
    main()
