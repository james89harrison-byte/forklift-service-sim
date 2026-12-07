"""Builds the shared shop bay in Unreal 5 and writes three 1920x1080 stills.

Run by RUN_ME.bat:  UnrealEditor.exe ForkliftBakeoff.uproject -ExecutePythonScript=<this file>
Log: <project>/bakeoff_build.log     Shots: <bakeoff>/shots/unreal_*.png

Tunable knobs are the UPPER_CASE constants right below.
"""
import itertools, json, math, os, time, traceback
import unreal

# ------------------------------------------------------------------ knobs
SKY_INTENSITY = 70.0       # emissive multiplier for the HDRI sky dome
LIGHT_PANEL_EMISSIVE = 15.0  # ceiling light panels
SUN_LUX = 250.0
SPOT_LUMENS = {"BayLightA": 10000.0, "BayLightB": 10000.0, "BayLightC": 9000.0, "BayLightD": 9000.0}
EXPOSURE_MIN_EV, EXPOSURE_MAX_EV, EXPOSURE_BIAS = 3.0, 12.0, -0.5
FOG_DENSITY = 0.004
WARMUP_TICKS, WARMUP_SECONDS = 150, 25.0     # frames to let Lumen / TSR settle before each shot
W, H = 1920, 1080

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.path.join(HERE, "..", ".."))
BAKEOFF = os.path.abspath(os.path.join(PROJECT, "..", ".."))
SHOTS = os.path.join(BAKEOFF, "shots")
ASSETS = os.path.join(BAKEOFF, "assets")
SRC = os.path.join(PROJECT, "SourceAssets")
LOG = os.path.join(PROJECT, "bakeoff_build.log")
GAME = "/Game/Bakeoff"


def _sp(o, k, v):
    try:
        o.set_editor_property(k, v)
    except Exception as e:
        log("prop %s not set: %s" % (k, e))


def log(msg):
    line = "[bakeoff] %s" % msg
    unreal.log(line)
    try:
        with open(LOG, "a", encoding="utf-8") as f:
            f.write(time.strftime("%H:%M:%S ") + str(msg) + "\n")
    except Exception:
        pass


# ------------------------------------------------------------------ helpers
def eal():
    return unreal.EditorAssetLibrary


def ensure_dir(p):
    os.makedirs(p, exist_ok=True)


def import_files(files, dest, options_fn=None):
    """files: list of absolute paths. Returns list of imported asset paths."""
    tasks = []
    for f in files:
        t = unreal.AssetImportTask()
        t.set_editor_property("filename", f)
        t.set_editor_property("destination_path", dest)
        t.set_editor_property("automated", True)
        t.set_editor_property("replace_existing", True)
        t.set_editor_property("replace_existing_settings", True)
        t.set_editor_property("save", True)
        if options_fn:
            options_fn(t)
        tasks.append(t)
    unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks(tasks)
    out = []
    for t in tasks:
        for p in t.get_editor_property("imported_object_paths"):
            out.append(str(p))
    return out


def import_texture(path, name, srgb, compression, flip_green=False):
    dest = GAME + "/Textures/" + name  # every set is diff_2k/arm_2k/nor_gl_2k; a shared folder made them overwrite
    paths = import_files([path], dest)
    if not paths:
        raise RuntimeError("texture import failed: %s" % path)
    tex = eal().load_asset(paths[0])
    tex.set_editor_property("srgb", srgb)
    tex.set_editor_property("compression_settings", compression)
    if flip_green:
        tex.set_editor_property("flip_green_channel", True)
    eal().save_loaded_asset(tex)
    return tex


def new_material(name):
    tools = unreal.AssetToolsHelpers.get_asset_tools()
    path = GAME + "/Materials"
    if eal().does_asset_exist("%s/%s" % (path, name)):
        eal().delete_asset("%s/%s" % (path, name))
    return tools.create_asset(name, path, unreal.Material, unreal.MaterialFactoryNew())


def tex_node(mat, tex, sampler, x, y):
    mel = unreal.MaterialEditingLibrary
    n = mel.create_material_expression(mat, unreal.MaterialExpressionTextureSample, x, y)
    n.set_editor_property("texture", tex)
    n.set_editor_property("sampler_type", sampler)
    return n


def make_pbr_material(name, spec, metallic):
    mel = unreal.MaterialEditingLibrary
    MP = unreal.MaterialProperty
    mat = new_material(name)
    d = tex_node(mat, import_texture(os.path.join(BAKEOFF, spec["albedo"].replace("res://", "")), name + "_diff", True,
                                     unreal.TextureCompressionSettings.TC_DEFAULT),
                 unreal.MaterialSamplerType.SAMPLERTYPE_COLOR, -900, -400)
    a = tex_node(mat, import_texture(os.path.join(BAKEOFF, spec["arm"].replace("res://", "")), name + "_arm", False,
                                     unreal.TextureCompressionSettings.TC_MASKS),
                 unreal.MaterialSamplerType.SAMPLERTYPE_MASKS, -900, -100)
    nr = tex_node(mat, import_texture(os.path.join(BAKEOFF, spec["normal"].replace("res://", "")), name + "_nor", False,
                                      unreal.TextureCompressionSettings.TC_NORMALMAP, flip_green=True),
                  unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL, -900, 200)
    mel.connect_material_property(d, "RGB", MP.MP_BASE_COLOR)
    mel.connect_material_property(a, "R", MP.MP_AMBIENT_OCCLUSION)
    mel.connect_material_property(a, "G", MP.MP_ROUGHNESS)
    if metallic > 0.5:
        mel.connect_material_property(a, "B", MP.MP_METALLIC)
    else:
        c = mel.create_material_expression(mat, unreal.MaterialExpressionConstant, -500, 100)
        c.set_editor_property("r", 0.0)
        mel.connect_material_property(c, "", MP.MP_METALLIC)
    mel.connect_material_property(nr, "RGB", MP.MP_NORMAL)
    mel.recompile_material(mat)
    eal().save_loaded_asset(mat)
    return mat


def make_emissive_material(name, color, mult):
    mel = unreal.MaterialEditingLibrary
    mat = new_material(name)
    c = mel.create_material_expression(mat, unreal.MaterialExpressionConstant3Vector, -400, 0)
    c.set_editor_property("constant", unreal.LinearColor(color[0] * mult, color[1] * mult, color[2] * mult, 1.0))
    mel.connect_material_property(c, "", unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    mel.connect_material_property(c, "", unreal.MaterialProperty.MP_BASE_COLOR)
    mel.recompile_material(mat)
    eal().save_loaded_asset(mat)
    return mat


def make_sky_material(hdr_tex, intensity=None):
    mel = unreal.MaterialEditingLibrary
    mat = new_material("M_HdriSky")
    mat.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_UNLIT)
    mat.set_editor_property("two_sided", True)
    t = tex_node(mat, hdr_tex, unreal.MaterialSamplerType.SAMPLERTYPE_LINEAR_COLOR, -800, 0)
    if isinstance(hdr_tex, unreal.TextureCube):
        # Interchange imports a 2:1 HDR as a cubemap; sample it by view direction
        cv = mel.create_material_expression(mat, unreal.MaterialExpressionCameraVectorWS, -1300, 0)
        neg = mel.create_material_expression(mat, unreal.MaterialExpressionConstant, -1300, 120)
        neg.set_editor_property("r", -1.0)
        dirn = mel.create_material_expression(mat, unreal.MaterialExpressionMultiply, -1050, 0)
        mel.connect_material_expressions(cv, "", dirn, "A")
        mel.connect_material_expressions(neg, "", dirn, "B")
        mel.connect_material_expressions(dirn, "", t, "UVs")
        log("sky: cubemap sampled by view direction")
    k = mel.create_material_expression(mat, unreal.MaterialExpressionConstant, -800, 250)
    k.set_editor_property("r", SKY_INTENSITY if intensity is None else intensity)
    m = mel.create_material_expression(mat, unreal.MaterialExpressionMultiply, -450, 100)
    mel.connect_material_expressions(t, "RGB", m, "A")
    mel.connect_material_expressions(k, "", m, "B")
    mel.connect_material_property(m, "", unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    mel.recompile_material(mat)
    eal().save_loaded_asset(mat)
    return mat


# ------------------------------------------------------------------ axis calibration
def mat3_mul(A, B):
    return [[sum(A[i][k] * B[k][j] for k in range(3)) for j in range(3)] for i in range(3)]


def mat3_t(A):
    return [[A[j][i] for j in range(3)] for i in range(3)]


def mat_vec(M, v):
    return [sum(M[i][k] * v[k] for k in range(3)) for i in range(3)]


def calibrate(meta, ue_bounds):
    """Find signed permutation M (glTF xyz -> UE xyz) and scale s from imported mesh bounds.
    meta: name -> {min,max} metres in glTF space.  ue_bounds: name -> (origin, extent) in UE cm."""
    best = None
    names = [n for n in meta if n in ue_bounds]
    if not names:
        return None
    gsum = sum(sum((meta[n]["max"][i] - meta[n]["min"][i]) / 2.0 for i in range(3)) for n in names)
    usum = sum(sum(ue_bounds[n][1]) for n in names)
    scale = usum / gsum if gsum > 0 else 100.0
    for perm in itertools.permutations(range(3)):
        for signs in itertools.product((1, -1), repeat=3):
            M = [[0.0] * 3 for _ in range(3)]
            for i in range(3):
                M[i][perm[i]] = float(signs[i])
            err = 0.0
            for n in names:
                c = [(meta[n]["min"][i] + meta[n]["max"][i]) / 2.0 for i in range(3)]
                e = [(meta[n]["max"][i] - meta[n]["min"][i]) / 2.0 for i in range(3)]
                pc = mat_vec(M, c)
                pe = [abs(x) for x in mat_vec(M, e)]
                o, ue = ue_bounds[n]
                err += sum((scale * pc[i] - o[i]) ** 2 for i in range(3)) + sum((scale * pe[i] - ue[i]) ** 2 for i in range(3))
            if best is None or err < best[0]:
                best = (err, M)
    return best[1], scale, best[0]


def det3(M):
    return (M[0][0] * (M[1][1] * M[2][2] - M[1][2] * M[2][1]) - M[0][1] * (M[1][0] * M[2][2] - M[1][2] * M[2][0])
            + M[0][2] * (M[1][0] * M[2][1] - M[1][1] * M[2][0]))


# ------------------------------------------------------------------ build
def build():
    ensure_dir(SHOTS)
    scene = json.load(open(os.path.join(BAKEOFF, "scene.json"), encoding="utf-8"))
    meta = json.load(open(os.path.join(SRC, "shop_meta.json"), encoding="utf-8"))
    log("project=%s bakeoff=%s" % (PROJECT, BAKEOFF))

    ues = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
    actors = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    ues.new_level(GAME + "/Maps/ShopBay")
    _acts = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    _old = _acts.get_all_level_actors()
    for _a in _old:
        try:
            _acts.destroy_actor(_a)
        except Exception:
            pass
    log("cleared %d old actors" % len(_old))

    # -- import
    shop_paths = import_files([os.path.join(SRC, "shop_flat.glb")], GAME + "/Shop")
    fork_paths = import_files([os.path.join(SRC, "forklift_flat.glb")], GAME + "/Forklift")
    log("imported shop assets=%d forklift assets=%d" % (len(shop_paths), len(fork_paths)))
    shop_meshes, fork_meshes = {}, []
    for p in eal().list_assets(GAME + "/Shop", recursive=True, include_folder=False):
        a = eal().load_asset(p)
        if isinstance(a, unreal.StaticMesh):
            shop_meshes[str(a.get_name())] = a
    for p in eal().list_assets(GAME + "/Forklift", recursive=True, include_folder=False):
        a = eal().load_asset(p)
        if isinstance(a, unreal.StaticMesh):
            fork_meshes.append(a)
    log("static meshes: shop=%d forklift=%d" % (len(shop_meshes), len(fork_meshes)))
    if not shop_meshes or not fork_meshes:
        raise RuntimeError("glTF import produced no static meshes - is the Interchange/glTF plugin enabled?")

    def norm(n):
        n = n.replace("SM_", "")
        return n

    ue_bounds = {}
    for n, mesh in shop_meshes.items():
        b = mesh.get_bounds()
        key = norm(n)
        ue_bounds[key] = ([b.origin.x, b.origin.y, b.origin.z], [b.box_extent.x, b.box_extent.y, b.box_extent.z])
    cal = calibrate(meta, ue_bounds)
    if cal is None:
        log("WARNING: mesh names did not match shop_meta.json; falling back to README axis map")
        M, S = [[0, 0, 1], [1, 0, 0], [0, 1, 0]], 100.0
    else:
        M, S, err = cal
        log("axis map glTF->UE: %s scale=%.2f det=%d fit_error=%.1f" % (M, S, round(det3(M)), err))

    def P(v):  # scene metres (Y up) -> UE cm
        r = mat_vec(M, v)
        return unreal.Vector(r[0] * S, r[1] * S, r[2] * S)

    # -- materials
    tx = scene["textures"]
    mats = {
        "concrete": make_pbr_material("M_Concrete", tx["concrete"], 0.0),
        "metal_wall": make_pbr_material("M_MetalWall", tx["metal_wall"], 1.0),
        "wood": make_pbr_material("M_Wood", tx["wood"], 0.0),
        "metal_chest": make_pbr_material("M_MetalChest", tx["metal_chest"], 1.0),
        "light": make_emissive_material("M_LightPanel", (1.0, 0.95, 0.86), LIGHT_PANEL_EMISSIVE),
    }

    def kind_for(n):
        if n.startswith("Floor"): return "concrete"
        if n.startswith("BenchTop") or n.startswith("BenchShelf"): return "wood"
        if n.startswith("Chest") or n.startswith("Bench"): return "metal_chest"
        if n.startswith("Light"): return "light"
        return "metal_wall"

    # -- recompute shop normals/tangents (imported ones came in inverted)
    _sms = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)
    for _n, _mesh in shop_meshes.items():
        try:
            _bs = _sms.get_lod_build_settings(_mesh, 0)
            _bs.set_editor_property("recompute_normals", True)
            _bs.set_editor_property("recompute_tangents", True)
            _sms.set_lod_build_settings(_mesh, 0, _bs)
        except Exception as e:
            log("normals %s err %s" % (_n, e))
    log("recomputed normals on %d shop meshes" % len(shop_meshes))

    # -- shop actors (vertices already carry world position)
    for n, mesh in shop_meshes.items():
        a = actors.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(0, 0, 0))
        a.set_actor_label("Shop_" + n)
        c = a.static_mesh_component
        c.set_static_mesh(mesh)
        c.set_material(0, mats[kind_for(norm(n))])
        if kind_for(norm(n)) == "light":
            c.set_cast_shadow(False)  # panels sit on the spot lights; a shadowing panel blocks them
        _o, _e = a.get_actor_bounds(False)
        log("bounds %s z=[%.0f..%.0f] x=[%.0f..%.0f] y=[%.0f..%.0f]" % (n, _o.z - _e.z, _o.z + _e.z, _o.x - _e.x, _o.x + _e.x, _o.y - _e.y, _o.y + _e.y))

    # -- forklift: rotation conjugated into UE axes so handedness is handled
    f = scene["forklift"]
    th = math.radians(float(f["rotation_euler_deg"][1]))
    Ry = [[math.cos(th), 0, math.sin(th)], [0, 1, 0], [-math.sin(th), 0, math.cos(th)]]
    Aue = mat3_mul(mat3_mul(M, Ry), mat3_t(M))
    cols = [[Aue[r][c] for r in range(3)] for c in range(3)]  # images of local X,Y,Z
    rot = unreal.MathLibrary.make_rotation_from_axes(unreal.Vector(*cols[0]), unreal.Vector(*cols[1]), unreal.Vector(*cols[2]))
    loc = P(f["position"])
    log("forklift loc=%s rot=%s" % (loc, rot))
    for m in fork_meshes:
        a = actors.spawn_actor_from_class(unreal.StaticMeshActor, loc, rot)
        a.set_actor_label("Forklift_" + str(m.get_name()))
        a.static_mesh_component.set_static_mesh(m)

    # -- sky dome from the HDRI
    # -- kill imported emissive on forklift materials (glTF emissive came in hot)
    _mel = unreal.MaterialEditingLibrary
    for _m in fork_meshes:
        for _sm in _m.get_editor_property("static_materials"):
            _mi = _sm.get_editor_property("material_interface")
            if _mi is None:
                continue
            try:
                _vn = [str(x) for x in _mel.get_vector_parameter_names(_mi)]
                _sn = [str(x) for x in _mel.get_scalar_parameter_names(_mi)]
            except Exception as e:
                log("mat %s params err %s" % (_mi.get_name(), e)); continue
            _hot = [x for x in _vn + _sn if "emiss" in x.lower()]
            log("mat %s emissive params=%s" % (_mi.get_name(), _hot))
            if isinstance(_mi, unreal.MaterialInstanceConstant):
                for x in _vn:
                    if "emiss" in x.lower():
                        _mel.set_material_instance_vector_parameter_value(_mi, x, unreal.LinearColor(0, 0, 0, 1))
                for x in _sn:
                    if "emiss" in x.lower():
                        _mel.set_material_instance_scalar_parameter_value(_mi, x, 0.0)
                _mel.update_material_instance(_mi)
            log("   type=%s parent=%s" % (type(_mi).__name__, _mi.get_base_material().get_name() if hasattr(_mi, "get_base_material") else "?"))
            try:
                log("   EmissiveFactor now=%s Strength now=%s" % (_mel.get_material_instance_vector_parameter_value(_mi, "EmissiveFactor"), _mel.get_material_instance_scalar_parameter_value(_mi, "EmissiveStrength")))
            except Exception as e:
                log("   readback err %s" % e)

    hdr = import_texture(os.path.join(ASSETS, "hdri", "machine_shop_01_2k.hdr"), "hdri", False,
                         unreal.TextureCompressionSettings.TC_HDR)
    sky_mat = make_sky_material(hdr)
    dome = actors.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(0, 0, 0),
                                         unreal.Rotator(0, float(scene["hdri"]["rotation_y_deg"]), 0))
    dome.set_actor_label("HdriSkyDome")
    dc = dome.static_mesh_component
    dc.set_static_mesh(eal().load_asset("/Engine/BasicShapes/Sphere.Sphere"))
    dc.set_material(0, sky_mat)
    dome.set_actor_scale3d(unreal.Vector(6000, 6000, 6000))
    dc.set_cast_shadow(False)
    try:
        _sp(dc, "affect_distance_field_lighting", False)
    except Exception:
        pass

    # -- lights
    for spec in scene["lights"]:
        if spec["type"] == "directional":
            frm, to = P(spec["from"]), P(spec["to"])
            r = unreal.MathLibrary.find_look_at_rotation(frm, to)
            a = actors.spawn_actor_from_class(unreal.DirectionalLight, frm, r)
            a.set_actor_label(spec["name"])
            lc = a.get_component_by_class(unreal.DirectionalLightComponent)
            _sp(lc, "intensity", SUN_LUX)
            col = spec["color"]
            _sp(lc, "light_color", unreal.Color(int(col[0] * 255), int(col[1] * 255), int(col[2] * 255), 255))
            _sp(lc, "light_source_angle", float(spec["angular_deg"]))
            _sp(lc, "cast_shadows", True)
        else:
            pos, to = P(spec["position"]), P(spec["to"])
            r = unreal.MathLibrary.find_look_at_rotation(pos, to)
            a = actors.spawn_actor_from_class(unreal.SpotLight, pos, r)
            a.set_actor_label(spec["name"])
            lc = a.get_component_by_class(unreal.SpotLightComponent)
            _sp(lc, "intensity_units", unreal.LightUnits.LUMENS)
            _sp(lc, "intensity", SPOT_LUMENS.get(spec["name"], 12000.0))
            col = spec["color"]
            _sp(lc, "light_color", unreal.Color(int(col[0] * 255), int(col[1] * 255), int(col[2] * 255), 255))
            _sp(lc, "outer_cone_angle", float(spec["angle_deg"]))
            _sp(lc, "inner_cone_angle", 40.0)
            _sp(lc, "attenuation_radius", 1500.0)
            _sp(lc, "use_inverse_squared_falloff", True)
            _sp(lc, "cast_shadows", True)

    # shadowless bay fill, stands in for Godot/Unity's flat ambient (James: "tone it down")
    for _fx, _fy in ((0, -250), (0, 250)):
        _f = actors.spawn_actor_from_class(unreal.PointLight, unreal.Vector(_fx, _fy, 330))
        _f.set_actor_label("BayFill")
        _fc = _f.get_component_by_class(unreal.PointLightComponent)
        _sp(_fc, "intensity_units", unreal.LightUnits.LUMENS)
        _sp(_fc, "intensity", 12000.0)
        _sp(_fc, "light_color", unreal.Color(222, 230, 240, 255))
        _sp(_fc, "attenuation_radius", 1100.0)
        _sp(_fc, "source_radius", 150.0)
        _sp(_fc, "cast_shadows", False)
        _sp(_fc, "specular_scale", 0.2)

    sl = actors.spawn_actor_from_class(unreal.SkyLight, unreal.Vector(0, 0, 300))
    sl.set_actor_label("SkyLight")
    slc = sl.get_component_by_class(unreal.SkyLightComponent)
    _sp(slc, "source_type", unreal.SkyLightSourceType.SLS_CAPTURED_SCENE)
    _sp(slc, "real_time_capture", True)
    _sp(slc, "intensity", 2.0)

    fog = actors.spawn_actor_from_class(unreal.ExponentialHeightFog, unreal.Vector(0, 0, 150))
    fc = fog.get_component_by_class(unreal.ExponentialHeightFogComponent)
    _sp(fc, "fog_density", FOG_DENSITY)
    _sp(fc, "fog_height_falloff", 0.05)
    _sp(fc, "fog_inscattering_luminance", unreal.LinearColor(0.62, 0.66, 0.70, 1.0))
    _sp(fc, "enable_volumetric_fog", True)
    _sp(fc, "fog_max_opacity", 0.4)

    ppv = actors.spawn_actor_from_class(unreal.PostProcessVolume, unreal.Vector(0, 0, 0))
    _sp(ppv, "unbound", True)
    ps = ppv.get_editor_property("settings")
    apply_pp(ps)
    _sp(ppv, "settings", ps)

    ues.save_current_level()
    for _a in unreal.EditorLevelLibrary.get_all_level_actors():
        log("actor %s [%s] at %s" % (_a.get_actor_label(), type(_a).__name__, _a.get_actor_location()))
    log("level built and saved")
    return scene, P


def apply_pp(ps):
    def setp(k, v):
        try:
            ps.set_editor_property(k, v)
        except Exception as e:
            log("pp %s not set: %s" % (k, e))
    setp("override_auto_exposure_method", True)
    setp("auto_exposure_method", unreal.AutoExposureMethod.AEM_HISTOGRAM)
    setp("override_auto_exposure_min_brightness", True)
    setp("auto_exposure_min_brightness", EXPOSURE_MIN_EV)
    setp("override_auto_exposure_max_brightness", True)
    setp("auto_exposure_max_brightness", EXPOSURE_MAX_EV)
    setp("override_auto_exposure_bias", True)
    setp("auto_exposure_bias", EXPOSURE_BIAS)
    setp("override_auto_exposure_speed_up", True)
    setp("auto_exposure_speed_up", 50.0)
    setp("override_auto_exposure_speed_down", True)
    setp("auto_exposure_speed_down", 50.0)
    setp("override_bloom_intensity", True)
    setp("bloom_intensity", 0.15)
    # flatter look to match Godot/Unity (James: "tone it down")
    setp("override_local_exposure_highlight_contrast_scale", True)
    setp("local_exposure_highlight_contrast_scale", 0.55)
    setp("override_local_exposure_shadow_contrast_scale", True)
    setp("local_exposure_shadow_contrast_scale", 0.55)
    setp("override_lumen_skylight_leaking", True)
    setp("lumen_skylight_leaking", 0.35)
    setp("override_color_saturation", True)
    setp("color_saturation", unreal.Vector4(0.9, 0.9, 0.9, 1.0))
    setp("override_bloom_threshold", True)
    setp("bloom_threshold", 1.0)
    setp("override_dynamic_global_illumination_method", True)
    setp("dynamic_global_illumination_method", unreal.DynamicGlobalIlluminationMethod.LUMEN)
    setp("override_reflection_method", True)
    setp("reflection_method", unreal.ReflectionMethod.LUMEN)


# ------------------------------------------------------------------ capture (tick state machine)
class Capturer:
    def __init__(self, scene, P):
        self.scene, self.P = scene, P
        self.shots = scene["cameras"]
        self.idx = 0
        self.ticks = 0
        self.t0 = time.time()
        self.done = False
        world = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()
        self.world = world
        self.rt = unreal.RenderingLibrary.create_render_target2d(
            world, W, H, unreal.TextureRenderTargetFormat.RTF_RGBA8_SRGB)
        actors = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
        self.actor = actors.spawn_actor_from_class(unreal.SceneCapture2D, unreal.Vector(0, 0, 0))
        self.actor.set_actor_label("BakeoffCapture")
        c = self.actor.get_component_by_class(unreal.SceneCaptureComponent2D)
        self.comp = c
        c.set_editor_property("texture_target", self.rt)
        c.set_editor_property("capture_source", unreal.SceneCaptureSource.SCS_FINAL_COLOR_LDR)
        c.set_editor_property("capture_every_frame", True)
        c.set_editor_property("capture_on_movement", False)
        try:
            c.set_editor_property("always_persist_rendering_state", True)
        except Exception as e:
            log("always_persist_rendering_state unavailable: %s" % e)
        ps = c.get_editor_property("post_process_settings")
        _PP(ps)
        c.set_editor_property("post_process_settings", ps)
        c.set_editor_property("post_process_blend_weight", 1.0)
        self.aim()
        log("capture started")
        self.handle = unreal.register_slate_post_tick_callback(self.tick)

    def aim(self):
        s = self.shots[self.idx]
        pos, tgt = self.P(s["position"]), self.P(s["look_at"])
        self.actor.set_actor_location_and_rotation(pos, unreal.MathLibrary.find_look_at_rotation(pos, tgt), False, True)
        vfov = math.radians(float(s["fov_deg"]))
        hfov = math.degrees(2.0 * math.atan(math.tan(vfov / 2.0) * W / float(H)))
        self.comp.set_editor_property("fov_angle", hfov)
        self.ticks = 0
        self.t0 = time.time()
        log("shot %s: hfov=%.2f pos=%s" % (s["name"], hfov, pos))

    def export(self, name):
        path = os.path.join(SHOTS, "unreal_%s.png" % name)
        try:
            opts = unreal.ImageWriteOptions()
            opts.set_editor_property("format", unreal.DesiredImageFormat.PNG)
            opts.set_editor_property("overwrite_file", True)
            _sp(opts, "async_", False)
            unreal.ImageWriteBlueprintLibrary.export_to_disk(self.rt, path, opts)
        except Exception as e:
            log("export_to_disk failed (%s); trying export_render_target" % e)
            unreal.RenderingLibrary.export_render_target(self.world, self.rt, SHOTS, "unreal_%s.hdr" % name)
        log("wrote %s exists=%s" % (path, os.path.exists(path)))

    def tick(self, delta):
        try:
            if self.done:
                return
            self.ticks += 1
            self.comp.capture_scene()
            if self.ticks < WARMUP_TICKS or time.time() - self.t0 < WARMUP_SECONDS:
                return
            self.export(self.shots[self.idx]["name"])
            self.idx += 1
            if self.idx >= len(self.shots):
                self.done = True
                unreal.unregister_slate_post_tick_callback(self.handle)
                try:
                    with open(os.path.join(SHOTS, "unreal_renderer.txt"), "w") as f:
                        f.write("engine=Unreal %s\nrhi=DX12 SM6\nfeatures=Lumen GI+reflections, VSM, TSR, fog, histogram exposure\n"
                                % unreal.SystemLibrary.get_engine_version())
                except Exception:
                    pass
                log("BAKEOFF_UNREAL_OK")
                unreal.SystemLibrary.execute_console_command(self.world, "QUIT_EDITOR")
            else:
                self.aim()
        except Exception:
            log("tick error:\n" + traceback.format_exc())
            self.done = True


def scene_name():
    name = (os.environ.get("BAKEOFF_SCENE") or "bay").strip() or "bay"
    if name not in ("bay", "truck_city"):
        raise RuntimeError("BAKEOFF_SCENE must be bay or truck_city, got %s" % name)
    return name


def shelve_textures(folder, prefix=""):
    """Move every imported texture into /Game/Bakeoff/Textures/<name> so names cannot collide."""
    for src in list(eal().list_assets(folder, recursive=True, include_folder=False)):
        asset = eal().load_asset(src)
        if not isinstance(asset, unreal.Texture):
            continue
        name = prefix + str(asset.get_name())
        dest = "%s/Textures/%s/%s" % (GAME, name, name)
        if str(src) == dest:
            continue
        if eal().does_asset_exist(dest):
            eal().delete_asset(dest)
        if eal().rename_asset(str(src), dest):
            log("texture %s -> %s" % (name, dest))
        else:
            log("texture rename failed: %s" % src)


def recompute_mesh_normals(meshes):
    sms = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)
    count = 0
    items = meshes.items() if isinstance(meshes, dict) else [(str(m.get_name()), m) for m in meshes]
    for name, mesh in items:
        try:
            settings = sms.get_lod_build_settings(mesh, 0)
            settings.set_editor_property("recompute_normals", True)
            settings.set_editor_property("recompute_tangents", True)
            sms.set_lod_build_settings(mesh, 0, settings)
            count += 1
        except Exception as e:
            log("normals %s err %s" % (name, e))
    log("recomputed normals on %d meshes" % count)


def apply_pp_outdoor(ps):
    """Histogram auto exposure for the outdoor street. Not the bay's EV 3..12 clamp."""
    def setp(k, v):
        try:
            ps.set_editor_property(k, v)
        except Exception as e:
            log("pp %s not set: %s" % (k, e))
    setp("override_auto_exposure_method", True)
    setp("auto_exposure_method", unreal.AutoExposureMethod.AEM_HISTOGRAM)
    setp("override_auto_exposure_min_brightness", True)
    setp("auto_exposure_min_brightness", 0.0)
    setp("override_auto_exposure_max_brightness", True)
    setp("auto_exposure_max_brightness", 16.0)
    setp("override_auto_exposure_bias", True)
    setp("auto_exposure_bias", 0.0)
    setp("override_auto_exposure_speed_up", True)
    setp("auto_exposure_speed_up", 50.0)
    setp("override_auto_exposure_speed_down", True)
    setp("auto_exposure_speed_down", 50.0)
    setp("override_bloom_intensity", True)
    setp("bloom_intensity", 0.12)
    setp("override_bloom_threshold", True)
    setp("bloom_threshold", 1.0)
    setp("override_dynamic_global_illumination_method", True)
    setp("dynamic_global_illumination_method", unreal.DynamicGlobalIlluminationMethod.LUMEN)
    setp("override_reflection_method", True)
    setp("reflection_method", unreal.ReflectionMethod.LUMEN)


def make_factor_material(name, color, metallic, roughness, emissive=None, opacity=None):
    mel = unreal.MaterialEditingLibrary
    mat = new_material(name)
    base = mel.create_material_expression(mat, unreal.MaterialExpressionConstant3Vector, -500, 0)
    base.set_editor_property("constant", unreal.LinearColor(color[0], color[1], color[2], 1.0))
    mel.connect_material_property(base, "", unreal.MaterialProperty.MP_BASE_COLOR)
    met = mel.create_material_expression(mat, unreal.MaterialExpressionConstant, -500, 220)
    met.set_editor_property("r", metallic)
    mel.connect_material_property(met, "", unreal.MaterialProperty.MP_METALLIC)
    rough = mel.create_material_expression(mat, unreal.MaterialExpressionConstant, -500, 380)
    rough.set_editor_property("r", roughness)
    mel.connect_material_property(rough, "", unreal.MaterialProperty.MP_ROUGHNESS)
    if emissive is not None:
        emit = mel.create_material_expression(mat, unreal.MaterialExpressionConstant3Vector, -500, 540)
        emit.set_editor_property("constant", unreal.LinearColor(emissive[0], emissive[1], emissive[2], 1.0))
        mel.connect_material_property(emit, "", unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    if opacity is not None:
        mat.set_editor_property("blend_mode", unreal.BlendMode.BLEND_TRANSLUCENT)
        op = mel.create_material_expression(mat, unreal.MaterialExpressionConstant, -500, 700)
        op.set_editor_property("r", opacity)
        mel.connect_material_property(op, "", unreal.MaterialProperty.MP_OPACITY)
    mel.recompile_material(mat)
    eal().save_loaded_asset(mat)
    return mat


def make_paint_material(name, color, metallic, roughness):
    """Painted metal: a flat color, plus a weak Metal Plate normal so it is not a flat shader."""
    mel = unreal.MaterialEditingLibrary
    mat = new_material(name)
    base = mel.create_material_expression(mat, unreal.MaterialExpressionConstant3Vector, -700, -200)
    base.set_editor_property("constant", unreal.LinearColor(color[0], color[1], color[2], 1.0))
    mel.connect_material_property(base, "", unreal.MaterialProperty.MP_BASE_COLOR)
    met = mel.create_material_expression(mat, unreal.MaterialExpressionConstant, -500, 80)
    met.set_editor_property("r", metallic)
    mel.connect_material_property(met, "", unreal.MaterialProperty.MP_METALLIC)
    rough = mel.create_material_expression(mat, unreal.MaterialExpressionConstant, -500, 220)
    rough.set_editor_property("r", roughness)
    mel.connect_material_property(rough, "", unreal.MaterialProperty.MP_ROUGHNESS)
    nor = import_texture(
        os.path.join(BAKEOFF, "assets", "textures", "metal_plate", "nor_gl_2k.jpg"),
        name + "_nor",
        False,
        unreal.TextureCompressionSettings.TC_NORMALMAP,
        flip_green=True,
    )
    sample = tex_node(mat, nor, unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL, -900, 400)
    flat = mel.create_material_expression(mat, unreal.MaterialExpressionConstant3Vector, -900, 650)
    flat.set_editor_property("constant", unreal.LinearColor(0.0, 0.0, 1.0, 1.0))
    blend = mel.create_material_expression(mat, unreal.MaterialExpressionLinearInterpolate, -450, 500)
    strength = mel.create_material_expression(mat, unreal.MaterialExpressionConstant, -700, 800)
    strength.set_editor_property("r", 0.22)
    mel.connect_material_expressions(flat, "", blend, "A")
    mel.connect_material_expressions(sample, "RGB", blend, "B")
    mel.connect_material_expressions(strength, "", blend, "Alpha")
    mel.connect_material_property(blend, "", unreal.MaterialProperty.MP_NORMAL)
    mel.recompile_material(mat)
    eal().save_loaded_asset(mat)
    return mat


def make_albedo_material(name, path):
    mel = unreal.MaterialEditingLibrary
    mat = new_material(name)
    tex = import_texture(path, name + "_diff", True, unreal.TextureCompressionSettings.TC_DEFAULT)
    sample = tex_node(mat, tex, unreal.MaterialSamplerType.SAMPLERTYPE_COLOR, -600, 0)
    mel.connect_material_property(sample, "RGB", unreal.MaterialProperty.MP_BASE_COLOR)
    rough = mel.create_material_expression(mat, unreal.MaterialExpressionConstant, -400, 250)
    rough.set_editor_property("r", 0.45)
    mel.connect_material_property(rough, "", unreal.MaterialProperty.MP_ROUGHNESS)
    mel.recompile_material(mat)
    eal().save_loaded_asset(mat)
    return mat


def _truck_city_materials(scene):
    """Same unique-folder PBR import the bay uses, keyed by mesh name."""
    tx = scene.get("textures") or {}
    out = {}

    def textured(mesh_name, key, metallic):
        if key not in tx:
            log("missing texture set %s" % key)
            return
        out[mesh_name] = make_pbr_material("M_" + mesh_name, tx[key], metallic)

    textured("Road", "asphalt", 0.0)
    textured("Walk", "pavement", 0.0)
    textured("Curb", "pavement", 0.0)
    textured("Brick", "brick", 0.0)
    textured("Plaster", "plaster", 0.0)
    textured("Panel", "panel", 0.0)
    textured("TruckTire", "rubber", 0.0)
    textured("Pole", "wood", 0.0)
    out["LaneW"] = make_factor_material("M_LaneWhite", (0.85, 0.85, 0.82), 0.0, 0.55)
    out["LaneY"] = make_factor_material("M_LaneYellow", (0.78, 0.62, 0.12), 0.0, 0.5)
    out["TruckPaint"] = make_paint_material("M_TruckPaint", (0.90, 0.88, 0.82), 0.08, 0.42)
    out["TruckBox"] = make_paint_material("M_TruckBox", (0.93, 0.91, 0.86), 0.06, 0.46)
    out["TruckStripe"] = make_factor_material("M_TruckStripe", (0.12, 0.18, 0.26), 0.05, 0.5)
    glass = make_factor_material("M_Glass", (0.62, 0.74, 0.80), 0.0, 0.05, opacity=0.35)
    out["TruckGlass"] = glass
    out["BldgGlass"] = glass
    out["BldgShade"] = make_factor_material("M_Shade", (0.035, 0.04, 0.045), 0.0, 0.9)
    out["TruckTrim"] = make_factor_material("M_Trim", (0.16, 0.17, 0.18), 0.55, 0.42)
    out["TruckRim"] = make_factor_material("M_Rim", (0.62, 0.63, 0.60), 0.72, 0.38)
    out["Frame"] = make_factor_material("M_Frame", (0.22, 0.23, 0.24), 0.45, 0.48)
    out["Awning"] = make_factor_material("M_Awning", (0.28, 0.16, 0.12), 0.0, 0.7)
    out["TruckLampW"] = make_factor_material("M_Headlamp", (1.0, 0.95, 0.8), 0.0, 0.25, (1.2, 1.05, 0.7))
    out["TruckLampR"] = make_factor_material("M_Taillamp", (0.7, 0.05, 0.03), 0.0, 0.3, (0.8, 0.02, 0.0))
    out["TruckLampA"] = make_factor_material("M_Marker", (1.0, 0.45, 0.05), 0.0, 0.35, (1.0, 0.35, 0.02))
    out["TruckMark"] = make_albedo_material("M_Northline", os.path.join(BAKEOFF, "shared", "textures", "northline_mark.png"))
    out["SignFace"] = make_albedo_material("M_CedarAve", os.path.join(BAKEOFF, "shared", "textures", "cedar_ave.png"))
    return out


def _mark_glass(asset):
    if asset is None:
        return
    name = str(asset.get_name()).lower()
    if "glass" not in name and "transper" not in name and "transparent" not in name:
        return
    if not isinstance(asset, unreal.Material):
        log("glass material is not a Material: %s" % asset.get_name())
        return
    _sp(asset, "blend_mode", unreal.BlendMode.BLEND_TRANSLUCENT)
    _sp(asset, "two_sided", True)
    eal().save_loaded_asset(asset)
    log("glass blend %s" % asset.get_name())


def _place_lightbody(scene, actors, P):
    """The utility pickup is its own glb. Textures get a Lightbody_ prefix so they cannot overwrite the street."""
    spec = scene.get("vehicle")
    if not spec:
        log("truck_city has no vehicle")
        return
    src = os.path.join(BAKEOFF, spec["file"].replace("res://", ""))
    dest = GAME + "/Lightbody"
    import_files([src], dest)
    shelve_textures(dest, "Lightbody_")
    for path in eal().list_assets(dest, recursive=True, include_folder=False):
        asset = eal().load_asset(path)
        if isinstance(asset, unreal.Material):
            _mark_glass(asset)
    meshes = []
    for path in eal().list_assets(dest, recursive=True, include_folder=False):
        asset = eal().load_asset(path)
        if isinstance(asset, unreal.StaticMesh):
            meshes.append(asset)
    log("lightbody static meshes=%d" % len(meshes))
    if not meshes:
        raise RuntimeError("lightbody glb imported no static meshes: %s" % src)
    recompute_mesh_normals({str(mesh.get_name()): mesh for mesh in meshes})
    loc = P(spec["position"])
    yaw = float(spec.get("rotation_euler_deg", [0, 0, 0])[1])
    scale = spec.get("scale") or [1, 1, 1]
    for mesh in meshes:
        actor = actors.spawn_actor_from_class(unreal.StaticMeshActor, loc, unreal.Rotator(0, yaw, 0))
        actor.set_actor_label("Lightbody_" + str(mesh.get_name()))
        actor.set_actor_scale3d(unreal.Vector(float(scale[0]), float(scale[1]), float(scale[2])))
        actor.static_mesh_component.set_static_mesh(mesh)
        try:
            for slot in mesh.get_editor_property("static_materials"):
                _mark_glass(slot.get_editor_property("material_interface"))
        except Exception as e:
            log("lightbody glass slots: %s" % e)


def build_truck_city():
    """Outdoor street. No BayFill. Sun is hard-set to 450 lux."""
    ensure_dir(SHOTS)
    shared = os.path.join(BAKEOFF, "shared")
    scene = json.load(open(os.path.join(shared, "truck_city.json"), encoding="utf-8"))
    meta = json.load(open(os.path.join(shared, "truck_city_meta.json"), encoding="utf-8"))
    log("TRUCK_CITY project=%s" % PROJECT)
    ues = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
    actors = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    ues.new_level(GAME + "/Maps/TruckCity")
    for old in list(actors.get_all_level_actors()):
        try:
            actors.destroy_actor(old)
        except Exception:
            pass

    import_files([os.path.join(shared, "truck_city.glb")], GAME + "/TruckCity")
    shelve_textures(GAME + "/TruckCity")
    meshes = {}
    for path in eal().list_assets(GAME + "/TruckCity", recursive=True, include_folder=False):
        asset = eal().load_asset(path)
        if isinstance(asset, unreal.StaticMesh):
            meshes[str(asset.get_name()).replace("SM_", "")] = asset
    log("truck_city static meshes=%d" % len(meshes))
    if not meshes:
        raise RuntimeError("truck_city.glb imported no static meshes")
    recompute_mesh_normals(meshes)
    ue_bounds = {}
    for name, mesh in meshes.items():
        bounds = mesh.get_bounds()
        ue_bounds[name] = (
            [bounds.origin.x, bounds.origin.y, bounds.origin.z],
            [bounds.box_extent.x, bounds.box_extent.y, bounds.box_extent.z],
        )
    cal = calibrate(meta, ue_bounds)
    if cal is None:
        log("WARNING: truck_city mesh names did not match; using the README axis map")
        M, S = [[0, 0, 1], [1, 0, 0], [0, 1, 0]], 100.0
    else:
        M, S, err = cal
        log("truck_city axis map %s scale=%.2f det=%d fit_error=%.1f" % (M, S, round(det3(M)), err))

    def P(v):
        r = mat_vec(M, v)
        return unreal.Vector(r[0] * S, r[1] * S, r[2] * S)

    city_mats = _truck_city_materials(scene)
    for name, mesh in meshes.items():
        actor = actors.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(0, 0, 0))
        actor.set_actor_label("City_" + name)
        actor.static_mesh_component.set_static_mesh(mesh)
        key = name.replace("SM_", "")
        if key in city_mats:
            actor.static_mesh_component.set_material(0, city_mats[key])

    _place_lightbody(scene, actors, P)

    hdr = import_texture(
        os.path.join(shared, "sky_day_2k.hdr"),
        "sky_day",
        False,
        unreal.TextureCompressionSettings.TC_HDR,
    )
    sky_mat = make_sky_material(hdr, 320.0)  # outdoor: brighter day sky
    dome = actors.spawn_actor_from_class(
        unreal.StaticMeshActor,
        unreal.Vector(0, 0, 0),
        unreal.Rotator(0, float(scene["hdri"]["rotation_y_deg"]), 0),
    )
    dome.set_actor_label("HdriSkyDome")
    dome_comp = dome.static_mesh_component
    dome_comp.set_static_mesh(eal().load_asset("/Engine/BasicShapes/Sphere.Sphere"))
    dome_comp.set_material(0, sky_mat)
    dome.set_actor_scale3d(unreal.Vector(3000, 3000, 3000))  # 8000 (4 km) rendered black in the capture
    dome_comp.set_cast_shadow(False)

    sun_lux = 450.0  # same sun:sky ratio as the bay; 3000 lux made the HDRI sky expose to black
    for spec in scene["lights"]:
        if spec["type"] != "directional":
            log("skip non-sun light %s" % spec.get("name"))
            continue
        frm, to = P(spec["from"]), P(spec["to"])
        actor = actors.spawn_actor_from_class(
            unreal.DirectionalLight, frm, unreal.MathLibrary.find_look_at_rotation(frm, to)
        )
        actor.set_actor_label(spec["name"])
        light = actor.get_component_by_class(unreal.DirectionalLightComponent)
        _sp(light, "intensity", sun_lux)
        col = spec["color"]
        _sp(light, "light_color", unreal.Color(int(col[0] * 255), int(col[1] * 255), int(col[2] * 255), 255))
        _sp(light, "light_source_angle", float(spec["angular_deg"]))
        _sp(light, "cast_shadows", True)
    log("outdoor sun %.0f lux, no BayFill" % sun_lux)

    sky_light = actors.spawn_actor_from_class(unreal.SkyLight, unreal.Vector(0, 0, 400))
    sky_light.set_actor_label("SkyLight")
    sky_comp = sky_light.get_component_by_class(unreal.SkyLightComponent)
    _sp(sky_comp, "source_type", unreal.SkyLightSourceType.SLS_CAPTURED_SCENE)
    _sp(sky_comp, "real_time_capture", True)
    _sp(sky_comp, "intensity", 2.5)

    fog = actors.spawn_actor_from_class(unreal.ExponentialHeightFog, unreal.Vector(0, 0, 0))
    fog_comp = fog.get_component_by_class(unreal.ExponentialHeightFogComponent)
    _sp(fog_comp, "fog_density", 0.002)
    _sp(fog_comp, "fog_height_falloff", 0.02)
    _sp(fog_comp, "fog_inscattering_luminance", unreal.LinearColor(0.78, 0.74, 0.66, 1.0))
    _sp(fog_comp, "enable_volumetric_fog", False)
    _sp(fog_comp, "fog_max_opacity", 0.55)

    volume = actors.spawn_actor_from_class(unreal.PostProcessVolume, unreal.Vector(0, 0, 0))
    _sp(volume, "unbound", True)
    settings = volume.get_editor_property("settings")
    apply_pp_outdoor(settings)
    _sp(volume, "settings", settings)
    ues.save_current_level()
    log("truck_city level saved")
    return scene, P


_keep = None
_PP = apply_pp


def main():
    global _keep, _PP
    try:
        open(LOG, "w").close()
        try:
            unreal.get_default_object(unreal.EditorPerformanceSettings).set_editor_property("throttle_cpu_when_not_foreground", False)
        except Exception as e:
            log("could not disable background throttling: %s" % e)
        for q in ("ShadowQuality", "GlobalIlluminationQuality", "ReflectionQuality", "PostProcessQuality",
                  "TextureQuality", "EffectsQuality"):
            unreal.SystemLibrary.execute_console_command(None, "sg.%s 3" % q)
        which = scene_name()
        log("BAKEOFF_SCENE=%s" % which)
        if which == "truck_city":
            _PP = apply_pp_outdoor
            scene, P = build_truck_city()
        else:
            _PP = apply_pp
            scene, P = build()
        _keep = Capturer(scene, P)
    except Exception:
        log("BUILD FAILED:\n" + traceback.format_exc())


main()
