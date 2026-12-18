## Oho expression evaluator: a line-by-line port of the Python evaluator.
## Loads library.json (expressions/SCHEMA.md + poses.md tables under "poses") and moves.json, and turns one
## variant (or move) at frame f into a state Dictionary. tests/test_oho.gd checks it against tests/golden.json,
## which the Python evaluator writes, so both stay identical.
class_name StylizedVfxOhoEval
extends RefCounted

const DATA_DIR := "res://demo/oho/data/"
const SPRING_AMP := 18.0
const SPRING_PERIOD := 8.0
const SPRING_DECAY := 0.18
const INTENSITY := {1: [0.6, 0.6], 2: [1.0, 1.0], 3: [1.25, 1.5]}
const STATE_KEYS := ["dy", "pitch", "head_pitch", "head_roll", "head_yaw", "yaw", "roll", "lift", "shift_x",
	"shift_back", "spin", "leg_l", "leg_r", "leg_l_side", "leg_r_side", "lift_l", "lift_r", "antenna",
	"antenna_side", "bulb"]

var lib: Dictionary = {}
var moves: Dictionary = {}
var shape: Dictionary = {}
var height := 27.1
var fps := 30.0
var neutral: Array = []
var poses := {"body": {}, "arms": {}, "legs": {}}
var missing: Dictionary = {}

static var _shared: StylizedVfxOhoEval


## One loaded copy of the library for every Oho node in the game.
static func shared() -> StylizedVfxOhoEval:
	if _shared == null:
		_shared = StylizedVfxOhoEval.new()
		_shared.load_data()
		_shared.load_words()
	return _shared


static func _read_json(path: String) -> Variant:
	var txt := FileAccess.get_file_as_string(path)
	if txt.is_empty():
		push_error("Oho: cannot read %s" % path)
		return {}
	return JSON.parse_string(txt)


func load_data(dir: String = DATA_DIR) -> bool:
	lib = _read_json(dir + "library.json")
	var mv: Dictionary = _read_json(dir + "moves.json")
	shape = _read_json(dir + "shape.json")
	if lib.is_empty() or mv.is_empty() or shape.is_empty():
		return false
	moves = mv.get("moves", {})
	if FileAccess.file_exists(dir + "rig3d.json"):
		_load_rig3d(_read_json(dir + "rig3d.json"))
	height = float(shape.get("height", 27.1))
	fps = float(lib.get("fps", 30))
	neutral = lib.get("neutral", [])
	for k in ["body", "arms", "legs"]:
		var d := {}
		d.merge(lib.get("poses", {}).get(k, {}), true)
		d.merge(mv.get("poses", {}).get(k, {}), true)
		poses[k] = d
	return true


var words: Dictionary = {}


## words.json (expressions/words.json): feeling word -> {expression, intensity, prefer_v, modifiers}. Lowercase keys.
func load_words(dir: String = DATA_DIR) -> void:
	words.clear()
	if not FileAccess.file_exists(dir + "words.json"):
		return
	var w: Variant = _read_json(dir + "words.json")
	if not (w is Dictionary):
		return
	var lst: Variant = w.get("words", [])
	if lst is Dictionary:
		lst = lst.values()
	for o in lst:
		if o is Dictionary and o.has("word") and o.has("expression"):
			var key := str(o["word"]).to_lower()
			if not words.has(key) or str(o.get("role", "word")) == "word":
				words[key] = o


func expression_ids() -> Array:
	return lib.get("expressions", {}).keys()


func find_variant(id: String, variant: int) -> Dictionary:
	var ex: Dictionary = lib.get("expressions", {}).get(id, {})
	var vs: Array = ex.get("variants", [])
	if vs.is_empty():
		return {}
	for v in vs:
		if int(v.get("v", 0)) == variant:
			return v
	return vs[clampi(variant - 1, 0, vs.size() - 1)]


func leg_pose(name: String) -> Dictionary:
	if not poses["legs"].has(name):
		missing["legs:" + name] = true
		name = "stand"
	var L: Dictionary = poses["legs"].get(name, {})
	return {"leg_l": float(L.get("leg_l_pitch", 0)), "leg_r": float(L.get("leg_r_pitch", 0)),
		"leg_l_side": float(L.get("leg_l_roll", 0)), "leg_r_side": float(L.get("leg_r_roll", 0)),
		"lift_l": float(L.get("lift_l", 0)), "lift_r": float(L.get("lift_r", 0))}


func body_pose(name: String, legs_override: Variant = null) -> Dictionary:
	if not poses["body"].has(name):
		missing["body:" + name] = true
		name = "stand"
	var B: Dictionary = poses["body"].get(name, {})
	var d := {"dy": float(B.get("body_drop", 0.0)) * height, "pitch": float(B.get("body_pitch", 0)),
		"head_pitch": float(B.get("head_pitch", 0)), "head_roll": float(B.get("head_roll", 0)),
		"head_yaw": float(B.get("head_yaw", 0)), "yaw": float(B.get("body_yaw", 0))}
	var legs_name: String = legs_override if legs_override != null else str(B.get("legs", "stand"))
	d.merge(leg_pose(legs_name), true)
	return d


func arm_pose(name: Variant) -> Dictionary:
	var n: String = "rest" if name == null else str(name)
	if not poses["arms"].has(n):
		missing["arm:" + n] = true
		n = "rest"
	var a: Dictionary = poses["arms"].get(n, {"elevation": 16, "heading": 0, "thumb": "in"})
	return {"elev": float(a.get("elevation", 16)), "head": float(a.get("heading", 0)),
		"thumb": str(a.get("thumb", "in")), "name": n}


static func ease_t(t: float, kind: Variant) -> float:
	t = clampf(t, 0.0, 1.0)
	if kind == "linear":
		return t
	if kind == "snap":
		return 0.0 if t < 1.0 else 1.0
	return t * t * (3.0 - 2.0 * t)


## [key a, key b (or null), eased t, raw t]
static func segment(keys: Array, f: float) -> Array:
	if keys.is_empty():
		return [null, null, 0.0, 0.0]
	if f <= float(keys[0]["f"]):
		return [keys[0], null, 0.0, 0.0]
	for i in range(keys.size() - 1):
		var a: Dictionary = keys[i]
		var b: Dictionary = keys[i + 1]
		if float(a["f"]) <= f and f < float(b["f"]):
			var raw := (f - float(a["f"])) / float(float(b["f"]) - float(a["f"]))
			return [a, b, ease_t(raw, b.get("ease")), raw]
	return [keys[keys.size() - 1], null, 0.0, 0.0]


static func num(keys: Array, f: float, field: String, default: float) -> float:
	var s := segment(keys, f)
	if s[0] == null:
		return default
	var va := float(s[0].get(field, default))
	if s[1] == null:
		return va
	return lerpf(va, float(s[1].get(field, default)), s[2])


func face_at(face_keys: Variant, f: int) -> Array:
	if typeof(face_keys) != TYPE_ARRAY or face_keys.is_empty():
		return neutral
	var cur: Array = face_keys[0]["grid"]
	for k in face_keys:
		if int(k["f"]) <= f:
			cur = k["grid"]
		else:
			break
	return cur


const MODIFIERS := ["dim", "glow", "tremble", "low", "high", "still", "quick", "soft"]
const HOLD_RAMP := 4.0


## library "modifiers" (port of oho_eval.apply_modifiers): structural ones change a copy of the variant, hold ones
## (dim, glow, tremble, low, high) are stored in "_mods" and applied inside hold_range by eval_track.
static func apply_modifiers(v: Dictionary, modifiers: Array) -> Dictionary:
	var mods: Array = []
	for m in modifiers:
		if str(m) in MODIFIERS:
			mods.append(str(m))
	if mods.is_empty():
		return v
	var c: Dictionary = v.duplicate(true)
	if "quick" in mods:
		for tr in ["face", "body", "antenna", "bulb", "sound"]:
			if typeof(c.get(tr)) == TYPE_ARRAY:
				var byf := {}
				for k in c[tr]:
					k["f"] = int(round(float(k["f"]) * 0.8))
					byf[k["f"]] = k
				var fs := byf.keys()
				fs.sort()
				var arr: Array = []
				for f in fs:
					arr.append(byf[f])
				c[tr] = arr
		c["duration_frames"] = int(round(float(c["duration_frames"]) * 0.8))
		if c.has("hold_range") and c["hold_range"] != null:
			c["hold_range"] = [int(round(float(c["hold_range"][0]) * 0.8)), int(round(float(c["hold_range"][1]) * 0.8))]
	if "soft" in mods:
		for tr in ["body", "antenna", "bulb"]:
			for k in c.get(tr, []):
				if k.get("ease") == "snap":
					k.erase("ease")
		c["_soft"] = true
	if "still" in mods:
		for k in c.get("body", []):
			k["tremble_amp"] = 0
		for k in c.get("antenna", []):
			k["spring"] = 0.0
			k.erase("buzz_hz")
			k.erase("buzz_amp")
	var hm: Array = []
	for m in mods:
		if m in ["dim", "glow", "tremble", "low", "high"]:
			hm.append(m)
	c["_mods"] = hm
	return c


static func hold_span(v: Dictionary) -> Variant:
	var h: Variant = v.get("hold_range")
	if h != null and typeof(h) == TYPE_ARRAY and h.size() >= 2:
		return h
	var fk: Variant = v.get("face")
	if typeof(fk) != TYPE_ARRAY or fk.size() < 2:
		return null
	var icon: Array = fk[0]["grid"]
	var idx: Array = []
	for i in range(fk.size()):
		if fk[i]["grid"] != icon:
			idx.append(i)
	if idx.is_empty():
		return null
	var last: int = idx[idx.size() - 1]
	var end: int = int(fk[last + 1]["f"]) - 1 if last + 1 < fk.size() else int(v["duration_frames"]) - 1
	return [int(fk[idx[0]]["f"]), end]


static func hold_weight(v: Dictionary, f: float) -> float:
	var h: Variant = hold_span(v)
	if h == null:
		return 0.0
	var a := float(h[0])
	var b := float(h[1])
	return clampf((f - a + 1.0) / HOLD_RAMP, 0.0, 1.0) * clampf((b - f + 1.0) / HOLD_RAMP, 0.0, 1.0)


## view_yaw: the yaw of a 3D camera seen from Oho (+ = screen right; a camera 30 deg to his right is -30): the facing
## and the front is kept within FACING_CAP = 43 deg (soft knee from 33 deg). NAN = front view only (hard 45 deg clamp).
func eval_track(v: Dictionary, f: float, intensity: int = 2, view_yaw: float = NAN) -> Dictionary:
	var kk: Array = INTENSITY.get(intensity, [1.0, 1.0])
	var ko: float = kk[0]
	var kt: float = kk[1]
	if v.get("_soft", false):
		ko *= 0.8
	var body: Array = v.get("body", [])
	if body.is_empty():
		body = [{"f": 0, "pose": "stand"}]
	var s := segment(body, f)
	var a: Dictionary = s[0]
	var b: Variant = s[1]
	var t: float = s[2]
	var pa := body_pose(str(a.get("pose", "stand")), a.get("legs"))
	var pb := pa if b == null else body_pose(str(b.get("pose", "stand")), b.get("legs"))
	var st := {}
	for k in pa:
		st[k] = lerpf(pa[k], pb[k], t)
	st["pitch"] += num(body, f, "lean", 0.0) * ko
	st["head_roll"] += num(body, f, "tilt", 0.0) * ko
	st["head_yaw"] += num(body, f, "turn", 0.0) * ko
	st["head_pitch"] += num(body, f, "nod", 0.0) * ko
	var lift := num(body, f, "lift", 0.0) * ko
	st["lift"] = minf(maxf(lift, 0.0), 0.16) * height
	st["dy"] += minf(lift, 0.0) * height
	st["roll"] = num(body, f, "sway", 0.0) * ko
	st["spin"] = num(body, f, "spin", 0.0) * ko
	st["shift_x"] = num(body, f, "shift_x", 0.0) * ko * height
	st["shift_back"] = num(body, f, "shift_back", 0.0) * ko * height
	var hz := float(a.get("tremble_hz", 0.0))
	var amp := float(a.get("tremble_amp", 0.0)) * kt
	st["tremble"] = amp * sin(TAU * hz * f / fps) if (hz > 0.0 and amp > 0.0) else 0.0
	st["roll"] += st["tremble"]
	for side in ["arm_l", "arm_r"]:
		var A := arm_pose(a.get(side, "rest"))
		var Bp := A if b == null else arm_pose(b.get(side, "rest"))
		st[side] = {"elev": lerpf(A["elev"], Bp["elev"], t), "head": lerpf(A["head"], Bp["head"], t),
			"thumb": Bp["thumb"] if t >= 0.5 else A["thumb"],
			"name": Bp["name"] if (b != null and t >= 0.5) else A["name"]}
	var ant: Array = v.get("antenna", [])
	if ant.is_empty():
		ant = [{"f": 0, "bend": 0}]
	var bend := num(ant, f, "bend", 0.0) * ko
	var side_t := num(ant, f, "side", 0.0) * ko
	var prev := 0.0
	for k in ant:
		if float(k["f"]) > f:
			break
		var sp := float(k.get("spring", 0.0))
		if sp > 0.0:
			var dt := f - float(k["f"])
			var sign := 1.0 if float(k.get("bend", 0.0)) >= prev else -1.0
			bend += sign * sp * SPRING_AMP * ko * exp(-SPRING_DECAY * dt) * sin(TAU * dt / SPRING_PERIOD)
		prev = float(k.get("bend", 0.0))
	var ka: Variant = segment(ant, f)[0]
	var bhz := float(ka.get("buzz_hz", 0.0)) if ka != null else 0.0
	if bhz > 0.0:
		bend += float(ka.get("buzz_amp", 0.0)) * sin(TAU * bhz * f / fps)
	st["antenna"] = bend
	st["antenna_side"] = side_t
	var face_total: float = st["yaw"] + st["head_yaw"] + st["spin"]
	if absf(face_total) > 45.0:
		st["head_yaw"] -= face_total - signf(face_total) * 45.0
		face_total = signf(face_total) * 45.0
	if not is_nan(view_yaw):
		# 3D: effective cap FACING_CAP (43 deg, soft knee from 33) from the front and from the camera (oho_eval.py)
		var capped := soft_limit(face_total)
		st["head_yaw"] += capped - face_total
		face_total = capped
		var rel := face_total - view_yaw
		st["head_yaw"] += soft_limit(rel) - rel
	var bulb: Array = v.get("bulb", [])
	if bulb.is_empty():
		bulb = [{"f": 0, "level": 1.0}]
	var lvl := 1.0 + (num(bulb, f, "level", 1.0) - 1.0) * ko
	var fa: Variant = segment(bulb, f)[0]
	var fhz := float(fa.get("flicker_hz", 0.0)) if fa != null else 0.0
	if fhz > 0.0 and sin(TAU * fhz * f / fps) < 0.0:
		lvl = 1.0
	var mods: Array = v.get("_mods", [])
	if not mods.is_empty():
		var w := hold_weight(v, f)
		if "tremble" in mods:
			st["roll"] += w * 0.8 * kt * sin(TAU * 8.0 * f / fps)
		if "low" in mods:
			st["head_pitch"] += 5.0 * w
			st["dy"] += -0.005 * height * w
		if "high" in mods:
			st["head_pitch"] -= 5.0 * w
			st["pitch"] -= 2.0 * w
		if "dim" in mods:
			lvl = maxf(minf(lvl, 0.3), lvl - 0.25 * w)
		if "glow" in mods:
			lvl = minf(2.0, lvl + 0.25 * w)
	st["bulb"] = clampf(lvl, 0.0, 2.0)
	return st


## fix3d: apply fix_3d (ground + arm clearance) for 3D renderers; the 2D styles draw the unfixed state.
func evaluate(v: Dictionary, f: float, intensity: int = 2, view_yaw: float = NAN, fix3d: bool = false) -> Dictionary:
	var st := eval_track(v, f, intensity, view_yaw)
	st["face"] = face_at(v.get("face"), int(floor(f)))
	st["f"] = f
	if fix3d:
		fix_3d(st)
	return st


static func facing_total(st: Dictionary) -> float:
	return float(st["yaw"]) + float(st["head_yaw"]) + float(st.get("spin", 0.0))


const MAX_FACING := 45.0
const FACING_CAP := 43.0  # 3D renders: effective cap, a 2 deg margin under the 45 deg rule (oho_eval.FACING_CAP)
const FACING_KNEE := 10.0


## |x| <= limit - knee unchanged; beyond it the value approaches the limit smoothly (oho_eval.soft_limit).
static func soft_limit(x: float, limit: float = FACING_CAP, knee: float = FACING_KNEE) -> float:
	var a := absf(x)
	var k0 := limit - knee
	if a <= k0:
		return x
	return signf(x) * (k0 + knee * tanh((a - k0) / knee))


# ---------------------------------------------------------------- bulb colour (oho_eval.bulb_look, SCHEMA.md "Bulb")
const BULB_RED := Color(1.0, 74.0 / 255.0, 61.0 / 255.0)
const BULB_DIM := Color(122.0 / 255.0, 34.0 / 255.0, 28.0 / 255.0)
const BULB_HI := Color(1.0, 92.0 / 255.0, 76.0 / 255.0)
const DIM_SPAN := 0.6


## Rounds halves to the even integer, as the Python round() does (so the colours match oho_eval.bulb_look exactly).
static func _round_even(x: float) -> int:
	var f := floorf(x)
	var d := x - f
	if d > 0.5:
		return int(f) + 1
	if d < 0.5:
		return int(f)
	return int(f) if int(f) % 2 == 0 else int(f) + 1


## The bulb at a level 0..2, the same for every style: {"dim", "glow", "rgb" (Color, sRGB rounded to 8 bit), "step"}.
static func bulb_look(level: float) -> Dictionary:
	var lv := clampf(level, 0.0, 2.0)
	var dim := clampf((1.0 - lv) / DIM_SPAN, 0.0, 1.0)
	var glow := clampf(lv - 1.0, 0.0, 1.0)
	var tgt := BULB_DIM if dim > 0.0 else BULB_HI
	var t := dim if dim > 0.0 else glow
	var rgb := Color8(_round_even(BULB_RED.r8 + (tgt.r8 - BULB_RED.r8) * t), _round_even(BULB_RED.g8 + (tgt.g8 - BULB_RED.g8) * t),
		_round_even(BULB_RED.b8 + (tgt.b8 - BULB_RED.b8) * t))
	var step := "red"
	if dim >= 0.75:
		step = "bulb_dim"
	elif dim >= 0.25:
		step = "bulb_half"
	elif glow >= 0.5:
		step = "bulb_glow"
	return {"dim": dim, "glow": glow, "rgb": rgb, "step": step}



# ---------------------------------------------------------------- 3D rig fixes (port of oho_eval.fix_3d, REVIEW.md issue 6)
# Shoes kept on / above the floor and mittens out of the torso, from the state alone. Blender armature space (Z up,
# Oho faces -Y, his left +X), metres; data/rig3d.json comes from the model. See the Python
# section comment for the rules. StylizedVfxOho3D applies ground_lift (root up), hike_l / hike_r (world up per leg) and the
# corrected arm_l / arm_r angles.
const CELL_BU := 0.1
const ARM3D_MARGIN := 0.008
const ARM3D_LEN := 0.41
const ARM3D_BISECT := 6

var rig3d: Dictionary = {}
var _shoe := {}            # side -> PackedVector3Array (hull points)
var _arm_cl := {}          # side -> Array of [is_thumb, centre, radius, PackedVector3Array]
var _torso: Array = []     # [kind (0 blob, 1 box), centre, size / half, e, n, taper]
var _torso_bounds: Array = []
var _arm_cache := {}


static func _v3(a: Array) -> Vector3:
	return Vector3(float(a[0]), float(a[1]), float(a[2]))


func _load_rig3d(r: Variant) -> void:
	if not (r is Dictionary) or not r.has("bones"):
		push_error("Oho: data/rig3d.json is not valid")
		return
	rig3d = r
	for side in ["L", "R"]:
		var pv := PackedVector3Array()
		for p in r["shoe_hull"][side]:
			pv.append(_v3(p))
		_shoe[side] = pv
		var cls: Array = []
		for cl in r["arm_points"][side]:
			var pts := PackedVector3Array()
			for p in cl["pts"]:
				pts.append(_v3(p))
			cls.append([cl["bone"] == "thumb", _v3(cl["c"]), float(cl["r"]), pts])
		_arm_cl[side] = cls
	_torso.clear()
	for part in r["torso"]:
		if part["kind"] == "blob":
			_torso.append([0, _v3(part["c"]), _v3(part["size"]), float(part["e"]), float(part["n"]),
				Vector2(float(part["taper"][0]), float(part["taper"][1]))])
		else:
			_torso.append([1, _v3(part["c"]), _v3(part["half"])])
	_torso_bounds.clear()
	for b in r["torso_bounds"]:
		_torso_bounds.append([_v3(b["c"]), _v3(b["half"])])


func bone_head(n: String) -> Vector3:
	return _v3(rig3d["bones"][n])


static func _rot(axis: Vector3, deg: float) -> Basis:
	return Basis(axis.normalized(), deg_to_rad(deg))


static func _frame3(a: Vector3, t: Vector3) -> Basis:
	a = a.normalized()
	t = (t - a * a.dot(t)).normalized()
	return Basis(a, t, a.cross(t))


static func _about(h: Vector3, R: Basis) -> Transform3D:
	return Transform3D(R, h - R * h)


static func arm_rest_dir(s: float) -> Vector3:
	return _rot(Vector3(0, 1, 0), -s * 16.0) * Vector3(0, 0, -1)


static func arm_dir(s: float, elev: float, head: float) -> Vector3:
	var a := deg_to_rad(elev)
	var h := deg_to_rad(head)
	return Vector3(s * sin(a) * cos(h), -sin(a) * sin(h), -cos(a))


static func arm_angles(s: float, d: Vector3) -> Vector2:
	d = d.normalized()
	var elev := rad_to_deg(acos(clampf(-d.z, -1.0, 1.0)))
	var head := rad_to_deg(atan2(-d.y, s * d.x)) if absf(d.x) + absf(d.y) > 1e-9 else 0.0
	return Vector2(elev, head)


static func thumb_vec(s: float, d: Vector3, thumb: String) -> Vector3:
	var tv := Vector3(0, -1, 0)
	if thumb == "up":
		tv = Vector3(0, 0, 1)
	elif thumb == "out":
		tv = Vector3(s, 0, 0)
	if absf(d.normalized().dot(tv.normalized())) > 0.98:
		tv = Vector3(0, -1, 0)
	return tv


## Body-space transforms [arm bone, thumb bone] for arm direction d (oho_toon3d._pose_arm).
func arm_transforms(side: String, d: Vector3, thumb: String) -> Array:
	var s := 1.0 if side == "L" else -1.0
	var R := _frame3(d, thumb_vec(s, d, thumb)) * _frame3(arm_rest_dir(s), Vector3(0, -1, 0)).transposed()
	var xa := _about(bone_head("arm." + side), R)
	var xt := xa
	if thumb == "up" or thumb == "out":
		var ax := arm_rest_dir(s).cross(Vector3(0, -1, 0)).normalized()
		xt = xa * _about(bone_head("thumb." + side), _rot(ax, 90.0))
	return [xa, xt]


static func _sdf_box(p: Vector3, c: Vector3, h: Vector3) -> float:
	var q := (p - c).abs() - h
	return Vector3(maxf(q.x, 0.0), maxf(q.y, 0.0), maxf(q.z, 0.0)).length() + minf(maxf(q.x, maxf(q.y, q.z)), 0.0)


static func _sdf_blob(p: Vector3, part: Array) -> float:
	var ctr: Vector3 = part[1]
	var sz: Vector3 = part[2]
	var e: float = part[3]
	var n: float = part[4]
	var tp: Vector2 = part[5]
	var a := sz.x
	var bb := sz.y
	var c := sz.z
	var x := p.x - ctr.x
	var y := p.y - ctr.y
	var z := p.z - ctr.z
	var uu := (z + c) / (2.0 * c)
	var u := clampf(uu, 0.0, 1.0)
	var du := 1.0 / (2.0 * c) if (uu > 0.0 and uu < 1.0) else 0.0
	var sx := 1.0 + (tp.x - 1.0) * u
	var sy := 1.0 + (tp.y - 1.0) * u
	var qx := x / sx
	var qy := y / sy
	var qz := z
	var ax := absf(qx) / a
	var ay := absf(qy) / bb
	var az := absf(qz) / c
	var S := pow(ax, e) + pow(ay, e)
	var g := (pow(S, n / e) if S > 0.0 else 0.0) + pow(az, n)
	if g <= 1e-12:
		return -1.0
	var G := pow(g, 1.0 / n)
	var k := G / (n * g)
	var dS := (n / e) * pow(S, n / e - 1.0) if S > 0.0 else 0.0
	var gqx := k * dS * e * pow(ax, e - 1.0) * signf(qx) / a if ax > 0.0 else 0.0
	var gqy := k * dS * e * pow(ay, e - 1.0) * signf(qy) / bb if ay > 0.0 else 0.0
	var gqz := k * n * pow(az, n - 1.0) * signf(qz) / c if az > 0.0 else 0.0
	var gx := gqx / sx
	var gy := gqy / sy
	var gz := gqz - gqx * x * (tp.x - 1.0) * du / (sx * sx) - gqy * y * (tp.y - 1.0) * du / (sy * sy)
	var gl := sqrt(gx * gx + gy * gy + gz * gz)
	return (G - 1.0) / gl if gl > 1e-9 else (G - 1.0)


## Signed distance (m, body rest space, < 0 = inside) to the torso parts of rig3d.json (they contain the torso mesh).
func torso_sdf(p: Vector3) -> float:
	var best := 9.0
	for part in _torso:
		var d: float = _sdf_blob(p, part) if part[0] == 0 else _sdf_box(p, part[1], part[2])
		best = minf(best, d)
	return best


func _torso_box_dist(p: Vector3) -> float:
	var best := 9.0
	for b in _torso_bounds:
		best = minf(best, _sdf_box(p, b[0], b[1]))
	return best


## Min signed distance (m) of the arm + thumb sample points to the torso; need: stop at the first point below it.
func arm_clearance(side: String, d: Vector3, thumb: String, need: float = NAN) -> float:
	var xs := arm_transforms(side, d, thumb)
	var worst := 9.0
	for cl in _arm_cl[side]:
		var x: Transform3D = xs[1] if cl[0] else xs[0]
		if _torso_box_dist(x * (cl[1] as Vector3)) - float(cl[2]) > minf(worst, ARM3D_MARGIN):
			continue
		var pts: PackedVector3Array = x * (cl[3] as PackedVector3Array)
		for p in pts:
			var v := torso_sdf(p)
			if v < worst:
				worst = v
				if not is_nan(need) and worst < need:
					return worst
	return worst


## oho_toon3d.set_arm(clear) on the shared model: [elev, head, fix_deg, clearance before (or NAN), after (or NAN)].
func solve_arm(side: String, elev: float, head: float, thumb: String) -> Array:
	var key := [side, elev, head, thumb]
	if _arm_cache.has(key):
		return _arm_cache[key]
	if _arm_cache.size() > 20000:
		_arm_cache.clear()
	var s := 1.0 if side == "L" else -1.0
	var d := arm_dir(s, elev, head)
	var out: Array
	if (d - arm_rest_dir(s)).length_squared() < 1e-12 and (thumb == "in" or thumb == "none"):
		out = [elev, head, 0.0, NAN, NAN]
	else:
		var c0 := arm_clearance(side, d, thumb)
		if c0 >= ARM3D_MARGIN:
			out = [elev, head, 0.0, c0, c0]
		else:
			var h := bone_head("arm." + side) + d * ARM3D_LEN
			var r := Vector3(h.x, h.y, 0.0)
			r = r.normalized() if absf(r.x) + absf(r.y) > 1e-6 else Vector3(s, 0, 0)
			var lo := 0.0
			var hi := -1.0
			for t in [0.25, 0.5, 1.0, 2.0, 4.0]:
				if arm_clearance(side, (d + r * t).normalized(), thumb, ARM3D_MARGIN) >= ARM3D_MARGIN:
					hi = t
					break
				lo = t
			if hi < 0.0:
				hi = 4.0
			else:
				for i in range(ARM3D_BISECT):
					var mid := (lo + hi) / 2.0
					if arm_clearance(side, (d + r * mid).normalized(), thumb, ARM3D_MARGIN) >= ARM3D_MARGIN:
						hi = mid
					else:
						lo = mid
			var dn := (d + r * hi).normalized()
			var c := arm_clearance(side, dn, thumb)
			var eh := arm_angles(s, dn)
			out = [eh.x, eh.y, rad_to_deg(acos(clampf(d.normalized().dot(dn), -1.0, 1.0))), c0, c]
	_arm_cache[key] = out
	return out


func root_rot(st: Dictionary) -> Basis:
	return _rot(Vector3(0, 1, 0), float(st["roll"])) * _rot(Vector3(0, 0, 1), float(st.get("spin", 0.0)))


func leg_transform(st: Dictionary, side: String) -> Transform3D:
	var s := 1.0 if side == "L" else -1.0
	var root := Transform3D(root_rot(st), Vector3(float(st.get("shift_x", 0.0)), float(st.get("shift_back", 0.0)), float(st["lift"])) * CELL_BU)
	var lg := "leg_" + side.to_lower()
	var Rl := _rot(Vector3(0, 1, 0), -s * float(st[lg + "_side"])) * _rot(Vector3(1, 0, 0), -float(st[lg]))
	return root * _about(bone_head("leg." + side), Rl)


## Lowest shoe point (m) of each leg before the ground fix: {"L": z, "R": z}.
## Exact minimum over the shoe's convex hull by descending its edge graph (oho_eval.shoe_min_z).
func shoe_min_z(st: Dictionary) -> Dictionary:
	var out := {}
	for side in ["L", "R"]:
		var x := leg_transform(st, side)
		var row := Vector3(x.basis.x.z, x.basis.y.z, x.basis.z.z)     # the z row of the rotation
		var pts: PackedVector3Array = _shoe[side]
		var adj: Array = rig3d["shoe_adj"][side]
		var i: int = int(rig3d["shoe_start"][side])
		var best := row.dot(pts[i])
		var moved := true
		while moved:
			moved = false
			for j in adj[i]:
				var v := row.dot(pts[int(j)])
				if v < best - 1e-12:
					best = v
					i = int(j)
					moved = true
		out[side] = best + x.origin.z
	return out


## Applies the ground and arm fixes to a state in place (oho_eval.fix_3d). Needs data/rig3d.json.
func fix_3d(st: Dictionary) -> Dictionary:
	st["ground_lift"] = 0.0
	st["hike_l"] = 0.0
	st["hike_r"] = 0.0
	if rig3d.is_empty():
		return st
	var before := shoe_min_z(st)
	var lo := minf(before["L"], before["R"])
	var fix := "none"
	if lo < 0.0:
		if absf(float(st.get("roll", 0.0))) > 0.5:
			st["ground_lift"] = -lo / CELL_BU
			fix = "root"
		else:
			for side in ["L", "R"]:
				if before[side] < 0.0:
					st["hike_" + side.to_lower()] = -float(before[side]) / CELL_BU
			fix = "hip"
	var facts := {"shoe_before": lo, "ground": fix, "arm_before": {}, "arm_after": {}}
	for side in ["L", "R"]:
		var k: String = "arm_" + str(side).to_lower()
		var a: Dictionary = st[k]
		var r := solve_arm(side, float(a["elev"]), float(a["head"]), str(a["thumb"]))
		var na := a.duplicate()
		na["elev"] = r[0]
		na["head"] = r[1]
		na["fix_deg"] = r[2]
		st[k] = na
		facts["arm_before"][side] = r[3]
		facts["arm_after"][side] = r[4]
	st["fix3d"] = facts
	return st
