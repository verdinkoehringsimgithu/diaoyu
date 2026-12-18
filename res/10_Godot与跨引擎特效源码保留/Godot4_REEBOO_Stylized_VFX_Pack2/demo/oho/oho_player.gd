## Playback shared by Oho2D and StylizedVfxOho3D (same API on both nodes). Holds the base move (idle / walk / talk loop),
## plays one expression or one-shot move on top of it, and reports when it ends.
class_name StylizedVfxOhoPlayer
extends RefCounted

signal finished(id: String, variant: int)

var ev: StylizedVfxOhoEval
var base_name := "idle"          # looping move under everything
var cur: Dictionary = {}         # the track being played (a library variant or a move)
var cur_id := ""
var cur_variant := 0
var cur_is_expression := false
var intensity := 2
var frame := 0.0                 # frames since the track started (30 fps)
var speed := 1.0


func _init(evaluator: StylizedVfxOhoEval) -> void:
	ev = evaluator
	_play_base()


func _play_base() -> void:
	cur = ev.moves.get(base_name, ev.moves.get("idle", {}))
	cur_id = base_name
	cur_variant = 0
	cur_is_expression = false
	frame = 0.0


func play_expression(id: String, variant: int = 1, p_intensity: int = 2, modifiers: Array = []) -> bool:
	var v := ev.find_variant(id, variant)
	if v.is_empty():
		push_warning("Oho: unknown expression '%s'" % id)
		return false
	cur = StylizedVfxOhoEval.apply_modifiers(v, modifiers)
	cur_id = id
	cur_variant = int(v.get("v", variant))
	cur_is_expression = true
	intensity = clampi(p_intensity, 1, 3)
	frame = 0.0
	return true


## A feeling word from words.json ("Happy", "Tense", ...): its expression, intensity, preferred variant, modifiers.
func play_word(word: String) -> bool:
	var e: Dictionary = ev.words.get(word.to_lower(), {})
	if e.is_empty():
		push_warning("Oho: unknown word '%s'" % word)
		return false
	var pv: Variant = e.get("prefer_v")
	var vv: int = int(pv) if pv != null else 1 + (randi() % 3)
	var mods: Array = e.get("modifiers", []) if typeof(e.get("modifiers")) == TYPE_ARRAY else []
	return play_expression(str(e["expression"]), vv, int(e.get("intensity", 2)), mods)


func play_move(name: String) -> bool:
	if not ev.moves.has(name):
		push_warning("Oho: unknown move '%s'" % name)
		return false
	if bool(ev.moves[name].get("loop", false)):
		base_name = name
		_play_base()
	else:
		cur = ev.moves[name]
		cur_id = name
		cur_variant = 0
		cur_is_expression = false
		frame = 0.0
	return true


func set_base(name: String) -> void:
	base_name = name if ev.moves.has(name) else "idle"
	if not cur_is_expression and (cur_id == "" or bool(ev.moves.get(cur_id, {}).get("loop", false))):
		_play_base()


func is_base() -> bool:
	return cur_id == base_name and not cur_is_expression


func view() -> String:
	return str(cur.get("view", "front"))


## Advance by `frames` (30 fps frames). Emits `finished` and falls back to the base move at the end of a one-shot.
func advance(frames: float) -> void:
	frame += frames * speed
	var dur := float(cur.get("duration_frames", 60))
	if frame >= dur:
		if bool(cur.get("loop", false)):
			frame = fmod(frame, dur)
		else:
			var id := cur_id
			var vv := cur_variant
			_play_base()
			finished.emit(id, vv)


## Frame to sample now. Pixel moves hold their drawings (pixel_frames); everything else samples every frame.
func sample_frame(pixel: bool) -> float:
	var f := frame
	if pixel:
		f = floor(f)
		var pf: Array = cur.get("pixel_frames", [])
		if not pf.is_empty() and not cur_is_expression:
			var pick := float(pf[0])
			for x in pf:
				if float(x) <= f:
					pick = float(x)
			f = pick
	return minf(f, float(cur.get("duration_frames", 60)) - 1.0)


func state(pixel: bool) -> Dictionary:
	return ev.evaluate(cur, sample_frame(pixel), intensity if cur_is_expression else 2)
