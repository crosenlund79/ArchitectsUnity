"""Download and pack the freely licensed art used by The Architects. Resumable.

Raw files live in Library/SourceArt (never committed); packed results go to Assets/Architects/ThirdParty.
Poly Haven: CC0. Microsoft Rocketbox: MIT. Usage: python Tools/fetch_assets.py [names]   (needs: pip install pillow numpy)
"""
import concurrent.futures as cf, json, os, re, sys, urllib.parse, urllib.request
import numpy as np
from PIL import Image
Image.MAX_IMAGE_PIXELS = None

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RAW = os.path.join(ROOT, "Library", "SourceArt")
OUT = os.path.join(ROOT, "Assets", "Architects", "ThirdParty")
UA = {"User-Agent": "asset-fetch/1.0"}

MODELS = """sofa_02 ArmChair_01 CoffeeTable_01 Television_01 vintage_grandfather_clock_01 wooden_bookshelf_worn
standing_picture_frame_01 standing_picture_frame_02 side_table_01 hanging_picture_frame_01 hanging_picture_frame_02
hanging_picture_frame_03 fancy_picture_frame_01 potted_plant_01 potted_plant_02 barrel_stove ceramic_vase_01 throw_pillows_01
Ottoman_01 dining_table dining_chair_02 painted_wooden_cabinet tea_set_01 wooden_candlestick jug_01
vintage_cabinet_01 lantern_chandelier_01 electric_stove painted_wooden_table painted_wooden_chair_01 vintage_electric_kettle
pot_enamel_01 brass_pan_01 wooden_bowl_01 drawer_cabinet wall_clock plastic_broom metal_trash_can rubber_boots
steel_frame_shelves_01 metal_office_desk vintage_radio_transceiver binder_notebook book_encyclopedia_set_01
decorative_book_set_01 modern_wooden_cabinet old_bed_frame GothicBed_01 painted_wooden_nightstand vintage_wooden_drawer_01
ornate_mirror_01 alarm_clock_01 vintage_day_bed rubber_duck_toy painted_wooden_shelves dirty_football SchoolDesk_01
SchoolChair_01 Rockingchair_01 vintage_suitcase ClassicNightstand_01 metal_tool_chest covered_car steel_frame_shelves_03
wooden_table_02 bench_vice_01 old_tyre metal_jerrycan propane_tank wooden_ladder hanging_industrial_lamp cardboard_box_01
handsaw_wood sledgehammer_01 garden_gnome watering_can_metal_01 wooden_picnic_table tree_stump_01 wooden_axe planter_box_01
wooden_crate_01 power_box_01 industrial_wall_lamp painted_wooden_bench wooden_barrels_01 dead_tree_trunk fern_02 shrub_03
stone_fire_pit rock_moss_set_01 vintage_flashlight small_plastic_torch retro_multimeter vintage_video_camera medical_box
wooden_lantern_01 mantel_clock_01 vintage_oil_lamp marble_bust_01 carved_wooden_elephant cassette_player brass_vase_01
rusted_wheel_rim_01 wooden_broom rusted_spade_01 wooden_bucket_01 office_notepads modern_ceiling_lamp_01 vintage_wooden_drawer_01
wicker_basket_01 dry_branches_medium_01 boombox
treasure_chest wooden_military_crate mid_century_lounge_chair
vintage_binocular pocket_watch vintage_lighter
wheelchair_01 GreenChair_01 vintage_crutches_01 metal_stool_01 gothic_statue GothicCabinet_01 wine_barrel_01 hand_truck worn_metal_rack wooden_stool_01
chemistry_set vintage_microscope bunsen_burner desk_lamp_arm_01 standing_chalkboard_01 vintage_telephone_wall_clock filmstrip_projector_8mm old_drill_press
clipboard fire_hydrant service_pistol""".split()   # last three lines: M005

TEXTURES = {  # asset: resolution
    "weathered_plank_siding": "2k", "worn_plaster_wall": "2k", "painted_plaster_wall": "1k", "old_wooden_floor_01": "2k",
    "wood_floor_worn": "2k", "old_linoleum_flooring_01": "2k", "floor_tiles_06": "1k", "long_white_tiles": "1k",
    "grey_roof_tiles": "2k", "red_brick": "1k", "leafy_grass": "2k", "forest_leaves_03": "2k", "gravel_road": "2k",
    "brown_mud_leaves_01": "2k", "asphalt_02": "2k", "garage_floor": "2k", "raw_plank_wall": "2k", "dirty_carpet": "1k",
    "wood_peeling_paint_weathered": "1k", "fine_grained_wood": "1k", "wood_table_worn": "1k", "fabric_pattern_05": "1k",
    "quatrefoil_jacquard_fabric": "1k", "rusty_painted_metal": "1k", "pine_bark": "1k", "dark_wood": "1k",
    "decrepit_wallpaper": "2k", "corrugated_iron": "1k", "fabric_leather_01": "1k",
    "old_stone_wall": "2k", "stone_tiles_02": "2k", "roof_slates_03": "1k", "old_planks_02": "2k", "terrazzo_tiles": "1k",   # M005
}
FOLIAGE = {"fir_tree_01": "1k", "grass_medium_01": "1k", "shrub_01": "1k"}   # textures only; meshes are built in the Editor

RB = "https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/master/"
AVATARS = {  # M002: 1960s clothing. Investigators by name, occupants by role
    "Ruth": ("Professions/Business_Female_03", "f016"), "Tomas": ("Adults/Male_Adult_05", "m009"), "Ade": ("Professions/Business_Male_05", "m016"),
    "Harald": ("Adults/Male_Adult_03", "m004"), "Margaret": ("Professions/Business_Female_02", "f015"), "Evelyn": ("Adults/Female_Adult_11", "f011"),
    "Guest": ("Professions/Business_Male_04", "m015"), "Farmer": ("Professions/Gardener_Male_01", "m106"), "Housewife": ("Adults/Female_Adult_09", "f009"),
    "Girl": ("Adults/Female_Adult_02", "f002"),
    # M005: people who can be hired later
    "Nora": ("Professions/Medical_Female_02", "f153"), "Clara": ("Professions/Business_Female_01", "f014"), "Wilma": ("Adults/Female_Adult_14", "f017"),
    "Colm": ("Professions/Business_Male_01", "m005"), "Jack": ("Professions/Business_Male_06", "m025"), "Otto": ("Professions/Business_Male_07", "m018")}
OPACITY = {"Ruth", "Tomas", "Harald", "Margaret", "Evelyn", "Farmer", "Housewife", "Girl", "Nora", "Clara", "Wilma", "Colm"}
GLASSES = {"Margaret"}
ANIMS = ["static/m_idle_neutral_01", "static/m_idle_neutral_03", "static/m_idle_breathe_01", "static/m_idle_look_around_01", "static/m_idle_nervous_01",
         "static/m_crouch_idle", "static/m_crouch_gestic", "static/m_work_mid", "static/m_work_table", "static/m_take_picture", "static/m_try_door_inwards",
         "static/m_listen_door", "static/f_idle_neutral_01", "static/f_idle_look_around_01", "static/f_crouch_idle", "static/m_documents_note",
         "xy/m_walk_neutral_01", "xy/m_walk_neutral", "xy/m_walk_fast_01", "xy/m_run_slow_01", "xy/m_run_injured", "xy/m_walk_bruised", "xy/m_walk_drunk", "xy/f_walk_neutral_01", "xy/f_walk_fast_01",
         "xy/f_run_slow_01", "xy/f_walk_injured", "xy/m_crouch_in", "xy/m_crouch_out",
         "static/m_cell_phone_listen_01", "static/m_gestic_talk_neutral_01", "static/f_gestic_talk_neutral_01", "static/m_knock_door", "static/m_gestic_presentation_right_01",
         "static/m_idle_angry_01", "static/m_documents_check", "static/f_documents_note", "static/f_take_picture", "static/m_wave_01", "static/f_idle_nervous_01",
         "static/m_gestic_listen_neutral_01", "static/f_gestic_listen_neutral_01", "static/f_crouch_gestic", "xy/m_run_fast_01", "xy/m_walk_slow_01", "xy/f_walk_neutral_02"]

def get(url):
    for i in range(4):
        try: return urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=180).read()
        except Exception as e:
            if i == 3: raise RuntimeError(f"{url}: {e}")

def fetch(url, path, size=None):
    if os.path.exists(path) and (size is None or os.path.getsize(path) == size): return path
    os.makedirs(os.path.dirname(path), exist_ok=True)
    data = get(url); open(path + ".part", "wb").write(data); os.replace(path + ".part", path)
    return path

def files(asset):
    return json.load(open(fetch("https://api.polyhaven.com/files/" + asset, os.path.join(RAW, "meta", asset + ".json"))))

def grey(path, size=None):
    im = Image.open(path)
    a = np.asarray(im, np.float32)
    a = a / (65535.0 if im.mode.startswith("I") else 255.0)
    return a[..., 0] if a.ndim == 3 else a

def save_mask(dst, metal, ao, rough):
    m = np.zeros(rough.shape + (4,), np.float32); m[..., 0] = metal; m[..., 1] = ao; m[..., 3] = 1 - rough
    im = Image.fromarray((m * 255 + .5).astype(np.uint8), "RGBA")
    if im.width > 1024: im = im.resize((1024, 1024 * im.height // im.width), Image.BOX)
    im.save(dst, optimize=True)

def jpg(src, dst, q=90, size=None):
    im = Image.open(src)
    if im.mode.startswith("I"): im = Image.fromarray((np.asarray(im, np.float32) / 257).astype(np.uint8))
    im = im.convert("RGB")
    if size and im.width > size: im = im.resize((size, size * im.height // im.width), Image.LANCZOS)
    im.save(dst, quality=q)

def pack_set(paths, out, name):
    """paths: map kind -> file. Writes <name>_diff.(jpg|png), _nor.jpg, _mask.png"""
    os.makedirs(out, exist_ok=True)
    diff = paths.get("diff"); p = lambda s: os.path.join(out, name + s)
    if diff:
        if "alpha" in paths:
            a = Image.open(diff).convert("RGB"); al = Image.fromarray((grey(paths["alpha"]) * 255).astype(np.uint8)).resize(a.size)
            a.putalpha(al); a.save(p("_diff.png"))
        elif Image.open(diff).mode == "RGBA" and np.asarray(Image.open(diff))[..., 3].min() < 250: Image.open(diff).save(p("_diff.png"))
        else: jpg(diff, p("_diff.jpg"))
    if "nor" in paths: jpg(paths["nor"], p("_nor.jpg"), 93)
    if "arm" in paths:
        a = np.asarray(Image.open(paths["arm"]).convert("RGB"), np.float32) / 255; save_mask(p("_mask.png"), a[..., 2], a[..., 0], a[..., 1])
    elif "rough" in paths:
        r = grey(paths["rough"]); z = lambda k, d: grey(paths[k]) if k in paths and grey(paths[k]).shape == r.shape else np.full(r.shape, d, np.float32)
        save_mask(p("_mask.png"), z("metal", 0), z("ao", 1), r)

KIND = [("nor", r"_nor_gl"), ("arm", r"_arm"), ("diff", r"_(diff|diffuse|col|albedo|color)"), ("rough", r"_(rough|roughness)"),
        ("metal", r"_(metal|metallic|metalness)"), ("ao", r"_ao"), ("alpha", r"_(alpha|opacity|mask)")]
def classify(fn):
    base = re.sub(r"_[1248]k$", "", os.path.splitext(fn)[0])
    for rx, k in [(rx + r"$", k) for k, rx in KIND] + [(rx + r"(?=_)", k) for k, rx in KIND]:
        m = re.search(rx, base, re.I)
        if m: return k, (base[:m.start()] + base[m.end():])
    return None, base

def model(name, mesh=True, res="1k"):
    f = files(name); out = os.path.join(OUT, "PolyHaven", "Models" if mesh else "Foliage", name)
    e = f["fbx"][res]["fbx"]; raw = os.path.join(RAW, name)
    sets = {}
    for rel, inc in e["include"].items():
        url = inc["url"]
        if url.endswith(".exr"): url, rel = url.replace("/exr/", "/jpg/")[:-4] + ".jpg", rel[:-4] + ".jpg"   # same map, 8 bit
        path = fetch(url, os.path.join(raw, os.path.basename(rel)))
        k, b = classify(os.path.basename(rel))
        if k: sets.setdefault(b, {})[k] = path
    for b, s in sets.items(): pack_set(s, out, b)
    if mesh:
        src = fetch(e["url"], os.path.join(raw, name + ".fbx"), e.get("size")); os.makedirs(out, exist_ok=True)
        open(os.path.join(out, name + ".fbx"), "wb").write(open(src, "rb").read())
    return f"{name}: " + ", ".join(f"{b}[{'/'.join(s)}]" for b, s in sets.items())

def texture(name, res):
    f = files(name); s = {}
    for kind, keys in [("diff", ["Diffuse", "diffuse", "Color", "col_01", "col_1", "col1", "coll1"]), ("nor", ["nor_gl"]), ("arm", ["arm"]), ("rough", ["Rough"]), ("ao", ["AO"]), ("metal", ["Metal"])]:
        for k in keys:
            if k in f:
                e = f[k][res].get("jpg") or f[k][res]["png"]; s[kind] = fetch(e["url"], os.path.join(RAW, name, os.path.basename(e["url"])), e.get("size")); break
    pack_set(s, os.path.join(OUT, "PolyHaven", "Textures"), name); return name

def avatar(name):
    path, pre = AVATARS[name]; base = f"Assets/Avatars/{path}/"; leaf = path.split("/")[1]; raw = os.path.join(RAW, "rocketbox", leaf)
    out = os.path.join(OUT, "Rocketbox", "Avatars", name); os.makedirs(out, exist_ok=True)
    open(os.path.join(out, name + ".fbx"), "wb").write(open(fetch(RB + base + f"Export/{leaf}.fbx", os.path.join(raw, leaf + ".fbx")), "rb").read())
    T = lambda t: fetch(RB + base + f"Textures/{pre}_{t}.tga", os.path.join(raw, f"{pre}_{t}.tga"))
    for part in ("body", "head"):
        jpg(T(part + "_color"), os.path.join(out, part + "_diff.jpg"), 92); jpg(T(part + "_normal"), os.path.join(out, part + "_nor.jpg"), 94)
        s = np.asarray(Image.open(T(part + "_specular")).convert("L").resize((1024, 1024)), np.float32) / 255
        save_mask(os.path.join(out, part + "_mask.png"), np.zeros_like(s), np.ones_like(s), 1 - np.clip(s * .55 + (.12 if part == "head" else .02), 0, .7))
    if name in OPACITY: Image.open(T("opacity_color")).save(os.path.join(out, "opacity_diff.png"))
    if name in GLASSES:
        Image.open(T("glasses_opacity_color")).save(os.path.join(out, "glasses_diff.png")); jpg(T("glasses_normal"), os.path.join(out, "glasses_nor.jpg"), 94)
    return name

def anim(a):
    d, n = a.split("/"); leaf = n + ".max.fbx"; out = os.path.join(OUT, "Rocketbox", "Animations"); os.makedirs(out, exist_ok=True)
    src = fetch(RB + urllib.parse.quote(f"Assets/Animations/all_animations_max_motextr_{d}/{leaf}"), os.path.join(RAW, "rocketbox", "anim", n + ".fbx"))
    open(os.path.join(out, n + ".fbx"), "wb").write(open(src, "rb").read()); return n

if __name__ == "__main__":
    only = set(sys.argv[1:])   # names to fetch; nothing means everything
    jobs = [(model, (m,)) for m in dict.fromkeys(MODELS)] + [(texture, t) for t in TEXTURES.items()] + \
           [(model, (m, False, r)) for m, r in FOLIAGE.items()] + [(avatar, (a,)) for a in AVATARS] + [(anim, (a,)) for a in ANIMS]
    if only: jobs = [j for j in jobs if (j[1][0] if isinstance(j[1], (tuple, list)) else j[1]) in only]
    bad = 0
    with cf.ThreadPoolExecutor(8) as ex:
        fs = {ex.submit(f, *a): a for f, a in jobs}
        for x in cf.as_completed(fs):
            try: print(x.result())
            except Exception as e: bad += 1; print("FAILED", fs[x], repr(e)[:300])
    print("done, failed:", bad)
    os.makedirs(OUT, exist_ok=True); fetch("https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/master/LICENSE.md", os.path.join(OUT, "Rocketbox", "LICENSE.md"))
