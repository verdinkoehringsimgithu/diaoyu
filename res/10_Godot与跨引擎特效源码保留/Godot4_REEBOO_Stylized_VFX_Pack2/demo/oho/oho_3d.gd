## Oho, toon 3D style (the v2 smooth-toon model), for 3D scenes. Same API as Oho2D.
## The model (models/oho_toon3d.scn) carries the body skinned to the v2 bones and the goggle screen as
## its own mesh (OhoFace, on the head bone); this script poses the bones from library.json (a port of the Blender
## kit's set_state) and draws the goggles with shaders/oho_face.gdshader.
## Every frame goes through StylizedVfxOhoEval.fix_3d (shoes on the floor, mittens out of the torso), as the Blender renders do.
class_name StylizedVfxOho3D
extends Node3D

signal expression_finished(id: String, variant: int)

const MODEL := "res://demo/oho/models/oho_toon3d.scn"
## Blender armature space (Z up, Oho faces -Y) -> Godot skeleton space (Y up): (x, y, z) -> (x, z, -y).
const C := Basis(Vector3(1, 0, 0), Vector3(0, 0, -1), Vector3(0, 1, 0))
const ARM_OUT := 16.0
const CELL_M := 0.1

@export var autoplay: bool = true
@export var toon_shading: bool = true
@export var palette: String = "brand"
@export var start_move: String = "idle"
## Shoes on the floor and mittens out of the torso (StylizedVfxOhoEval.fix_3d, the same rules as the Blender renders). Off only to
## compare with the raw library pose (the headless test does, to prove its checks catch the unfixed pose).
@export var fix_3d: bool = true

var ev: StylizedVfxOhoEval
var player: StylizedVfxOhoPlayer
var model: Node3D
var skel: Skeleton3D
var face_mesh: MeshInstance3D
var body_mesh: MeshInstance3D
var face_mat: ShaderMaterial
var face_img: Image
var face_tex: ImageTexture
var bulb_mat: StandardMaterial3D
var bone := {}
var rest_global := {}
var rest_local := {}
var pose_q := {}
var pose_p := {}
var last_face: Array = []
var surface_mats: Dictionary = {}
var missing_bones: Array = []
var frames_applied := 0


func _ready() -> void:
	ev = StylizedVfxOhoEval.shared()
	player = StylizedVfxOhoPlayer.new(ev)
	player.finished.connect(func(id: String, v: int) -> void: expression_finished.emit(id, v))
	var ps: PackedScene = load(MODEL)
	if ps == null:
		push_error("StylizedVfxOho3D: cannot load %s (open the project once to import)" % MODEL)
		return
	model = ps.instantiate()
	add_child(model)
	skel = _find(model, func(n: Node) -> bool: return n is Skeleton3D)
	face_mesh = _find(model, func(n: Node) -> bool: return n is MeshInstance3D and n.name == "OhoFace")
	body_mesh = _find(model, func(n: Node) -> bool: return n is MeshInstance3D and n.name == "OhoBody")
	if skel == null or face_mesh == null or body_mesh == null:
		push_error("StylizedVfxOho3D: model is missing Skeleton3D / OhoFace / OhoBody")
		return
	for n in ["root", "body", "head", "antenna", "arm.L", "arm.R", "thumb.L", "thumb.R", "leg.L", "leg.R"]:
		var i := skel.find_bone(n)
		if i < 0:
			missing_bones.append(n)
			continue
		bone[n] = i
		rest_global[n] = skel.get_bone_global_rest(i).basis.orthonormalized()
		rest_local[n] = skel.get_bone_rest(i)
	face_img = Image.create(16, 7, false, Image.FORMAT_RGBA8)
	face_tex = ImageTexture.create_from_image(face_img)
	face_mat = ShaderMaterial.new()
	face_mat.shader = load("res://demo/oho/shaders/oho_face.gdshader")
	face_mat.set_shader_parameter("grid", face_tex)
	face_mesh.material_override = face_mat
	_setup_materials()
	if start_move != "idle":
		player.play_move(start_move)
	_apply()


func _process(delta: float) -> void:
	if autoplay and player and skel:
		player.advance(delta * ev.fps)
		_apply()


# ---------------------------------------------------------------- API (same as Oho2D)
func play_expression(id: String, variant: int = 1, intensity: int = 2, modifiers: Array = []) -> bool:
	var ok := player.play_expression(id, variant, intensity, modifiers)
	_apply()
	return ok


## A feeling word from words.json, e.g. play_word("Tense").
func play_word(word: String) -> bool:
	var ok := player.play_word(word)
	_apply()
	return ok


func idle() -> void:
	player.set_base("idle")
	player.play_move("idle")
	_apply()


func walk() -> void:
	player.play_move("walk")
	_apply()


func hop() -> void:
	player.play_move("hop")
	_apply()


func wave() -> void:
	player.play_move("wave")
	_apply()


func talk(on: bool) -> void:
	player.play_move("talk" if on else "idle")
	_apply()


func stop() -> void:
	idle()


## "toon" (toon diffuse/specular) or "pbr" (the glb's plain materials).
func set_style(style: String) -> void:
	toon_shading = style != "pbr"
	_setup_materials()


## Tints the body like the pixel palette rows (ink / cream steps); the goggles and the bulb keep the brand colours.
func set_palette(name_or_row: Variant) -> void:
	palette = str(name_or_row)
	_setup_materials()


func expression_ids() -> Array:
	return ev.expression_ids()


func render_frame(f: float) -> void:
	player.frame = f
	_apply()


# ---------------------------------------------------------------- materials
func _find(n: Node, pred: Callable) -> Node:
	if pred.call(n):
		return n
	for c in n.get_children():
		var r := _find(c, pred)
		if r:
			return r
	return null


func _palette_colors() -> Dictionary:
	var pj: Variant = StylizedVfxOhoEval._read_json("res://demo/oho/pixel/oho_palettes.json")
	var img: Image = (load("res://demo/oho/pixel/oho_palettes.png") as Texture2D).get_image()
	if not (pj is Dictionary) or img == null:
		return {}
	var rows: Array = pj["rows"]
	var row := rows.find(palette)
	if row < 0:
		row = int(palette) if palette.is_valid_int() else 0
	var cols: Array = pj["columns"]
	return {"ink": img.get_pixel(cols.find("ink_lit"), row), "cream": img.get_pixel(cols.find("cream"), row),
		"visor": img.get_pixel(cols.find("visor"), row)}


const TOON := {  # v2 toon steps (shadow, mid, lit, rim) per glb material
	"ink": ["#16181e", "#21242c", "#2f333e", "#a29e96"],
	"visor": ["#0b0c0f", "#0d0f13", "#111318", "#4a4d55"],
	"cream": ["#a9a69f", "#d0cdc5", "#f1eee6", "#fdfcfa"],
	"red": ["#9a2b24", "#d23d32", "#ff4a3d", "#ff8b80"],
}


func _setup_materials() -> void:
	if body_mesh == null:
		return
	var pal := _palette_colors() if palette != "brand" else {}
	var mesh := body_mesh.mesh
	bulb_mat = null
	for i in range(mesh.get_surface_count()):
		var src := mesh.surface_get_material(i)
		if src == null:
			continue
		var nm := String(src.resource_name)
		if nm == "bulb" or not toon_shading or not TOON.has(nm):
			var m: StandardMaterial3D = src.duplicate() if src is StandardMaterial3D else StandardMaterial3D.new()
			if pal.has(nm):
				m.albedo_color = pal[nm]
			if nm == "bulb":
				bulb_mat = m
			body_mesh.set_surface_override_material(i, m)
			surface_mats[nm] = m
			continue
		var t := ShaderMaterial.new()
		t.shader = load("res://demo/oho/shaders/oho_toon.gdshader")
		var steps: Array = TOON[nm]
		t.set_shader_parameter("shadow_col", Color(steps[0]))
		t.set_shader_parameter("mid_col", Color(steps[1]))
		t.set_shader_parameter("lit_col", Color(steps[2]))
		t.set_shader_parameter("rim_col", Color(steps[3]))
		t.set_shader_parameter("rim_amount", 0.0 if nm == "visor" else 0.6)
		if pal.has(nm):   # palette tint: keep the step ratios around the new mid colour
			var mc: Color = pal[nm]
			t.set_shader_parameter("shadow_col", mc.darkened(0.3))
			t.set_shader_parameter("mid_col", mc.darkened(0.12))
			t.set_shader_parameter("lit_col", mc)
		body_mesh.set_surface_override_material(i, t)
		surface_mats[nm] = t


## The bulb follows the shared mapping StylizedVfxOhoEval.bulb_look (SCHEMA.md "Bulb"): brand red at rest, toward the dark red
## step when dim, a brighter brand red plus a soft glow above 1; never salmon or white. The emission keeps the bulb's
## own colour and stays low (0.8 x glow), so tonemapping cannot push it toward pink.
func _set_bulb(level: float) -> void:
	if bulb_mat == null:
		return
	var look := StylizedVfxOhoEval.bulb_look(level)
	var g: float = look["glow"]
	bulb_mat.albedo_color = look["rgb"]
	bulb_mat.emission_enabled = g > 0.0
	bulb_mat.emission = look["rgb"]
	bulb_mat.emission_energy_multiplier = 0.8 * g


func _set_face(rows: Array) -> void:
	if rows == last_face:
		return
	last_face = rows
	face_img.fill(Color(0, 0, 0, 0))
	for r in range(mini(7, rows.size())):
		var line: String = rows[r]
		for c in range(mini(16, line.length())):
			if line[c] == "X":
				face_img.set_pixel(c, r, Color(1, 0, 0, 1))
			elif line[c] == "R":
				face_img.set_pixel(c, r, Color(0, 1, 0, 1))
	face_tex.update(face_img)


# ---------------------------------------------------------------- posing (Blender armature-space math)
static func _axis(a: Variant) -> Vector3:
	if typeof(a) == TYPE_STRING:
		return {"X": Vector3(1, 0, 0), "Y": Vector3(0, 1, 0), "Z": Vector3(0, 0, 1)}[a]
	return a


func _rest_pose() -> void:
	for n in bone:
		pose_q[n] = Quaternion.IDENTITY
		pose_p[n] = Vector3.ZERO


func _turn(n: String, axis_b: Variant, deg: float) -> void:
	if absf(deg) < 1e-7 or not bone.has(n):
		return
	var R0: Basis = rest_global[n]
	var ax := (C * _axis(axis_b)).normalized()
	var delta := (R0.inverse() * Basis(ax, deg_to_rad(deg)) * R0).get_rotation_quaternion()
	pose_q[n] = delta * pose_q[n]


func _move(n: String, v_b: Vector3) -> void:
	if not bone.has(n):
		return
	var R0: Basis = rest_global[n]
	pose_p[n] = rest_local[n].basis * (R0.inverse() * (C * v_b))


static func _frame3(a: Vector3, t: Vector3) -> Basis:
	a = a.normalized()
	t = (t - a * a.dot(t)).normalized()
	return Basis(a, t, a.cross(t))


func _rest_dir(s: float) -> Vector3:
	return Basis(Vector3(0, 1, 0), deg_to_rad(-s * ARM_OUT)) * Vector3(0, 0, -1)


func _aim(n: String, s: float, d: Vector3, thumb: Vector3) -> void:
	if not bone.has(n):
		return
	var Rb := _frame3(d, thumb) * _frame3(_rest_dir(s), Vector3(0, -1, 0)).transposed()
	var Rg := C * Rb * C.inverse()
	var R0: Basis = rest_global[n]
	pose_q[n] = (R0.inverse() * Rg * R0).get_rotation_quaternion()


func _set_arm(side: String, elev: float, head: float, thumb: String) -> void:
	var s := 1.0 if side == "L" else -1.0
	var a := deg_to_rad(elev)
	var h := deg_to_rad(head)
	var d := Vector3(s * sin(a) * cos(h), -sin(a) * sin(h), -cos(a))
	if (d - _rest_dir(s)).length() < 1e-6 and thumb in ["in", "none"]:
		return
	var tv := Vector3(0, -1, 0)
	if thumb == "up":
		tv = Vector3(0, 0, 1)
	elif thumb == "out":
		tv = Vector3(s, 0, 0)
	if absf(d.normalized().dot(tv.normalized())) > 0.98:
		tv = Vector3(0, -1, 0)
	_aim("arm." + side, s, d, tv)
	if thumb in ["up", "out"]:
		var ra := _rest_dir(s)
		_turn("thumb." + side, ra.cross(Vector3(0, -1, 0)).normalized(), 90.0)


func set_state(st: Dictionary) -> void:
	_rest_pose()
	_move("root", Vector3(st.get("shift_x", 0.0), st.get("shift_back", 0.0), st["lift"]) * CELL_M)
	_turn("root", "Z", st.get("spin", 0.0))
	_turn("root", "Y", st["roll"])
	_move("body", Vector3(0, 0, st["dy"] * CELL_M))
	_turn("body", "Z", st["yaw"])
	_turn("body", "X", st["pitch"])
	_turn("head", "Z", st["head_yaw"])
	_turn("head", "Y", st["head_roll"])
	_turn("head", "X", st["head_pitch"])
	_turn("antenna", "X", st["antenna"])
	_turn("antenna", "Y", st.get("antenna_side", 0.0))
	# ground fix (StylizedVfxOhoEval.fix_3d): the root rises when he is rolled, else a dipping leg is hiked at the hip (world up)
	var gl := float(st.get("ground_lift", 0.0))
	if gl != 0.0:
		_move("root", Vector3(st.get("shift_x", 0.0), st.get("shift_back", 0.0), st["lift"] + gl) * CELL_M)
	var rr := ev.root_rot(st)
	for side in ["L", "R"]:
		var s := 1.0 if side == "L" else -1.0
		var lg: String = "leg_" + str(side).to_lower()
		_turn("leg." + side, "X", -st[lg])
		_turn("leg." + side, "Y", -s * st[lg + "_side"])
		var hk := float(st.get("hike_" + str(side).to_lower(), 0.0))
		if hk != 0.0:
			_move("leg." + side, rr.transposed() * Vector3(0, 0, hk * CELL_M))
		var a: Dictionary = st["arm_" + side.to_lower()]
		_set_arm(side, a["elev"], a["head"], a["thumb"])
	for n in bone:
		var i: int = bone[n]
		var rl: Transform3D = rest_local[n]
		skel.set_bone_pose_rotation(i, rl.basis.get_rotation_quaternion() * pose_q[n])
		skel.set_bone_pose_position(i, rl.origin + pose_p[n])


func _apply() -> void:
	if player == null or skel == null:
		return
	var st := player.state(false)
	if fix_3d:
		ev.fix_3d(st)
	set_state(st)
	_set_face(st["face"])
	_set_bulb(st["bulb"])
	frames_applied += 1
