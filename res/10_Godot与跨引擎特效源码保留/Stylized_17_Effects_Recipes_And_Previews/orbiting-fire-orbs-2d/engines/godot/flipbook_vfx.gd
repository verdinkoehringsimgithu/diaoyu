# Godot 4: attach to a Sprite2D (for 3D: change the first line to "extends Sprite3D") whose texture is the flipbook sheet.
# NOT TESTED by the author in Godot.
# Fill the values from flipbook/<name>.json. For the *_black sheet use a CanvasItemMaterial with Blend Mode = Add.
extends Sprite2D

@export var cols := 8
@export var rows := 8
@export var frames := 64
@export var frame_ms := 50.0
@export var loop := false
var t := 0.0

func _ready() -> void:
	hframes = cols
	vframes = rows
	frame = 0

func _process(delta: float) -> void:
	t += delta * 1000.0
	var i := int(t / frame_ms)
	if i >= frames:
		if not loop:
			queue_free()
			return
		t = 0.0
		i = 0
	frame = i
