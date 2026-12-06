class_name RepairAudio
extends Node
## Tick when a fastener finishes spinning.
## The audio branch assigns Tick.stream. Until then this only counts the hook.

signal tick

var ticks := 0
var player: AudioStreamPlayer


func _ready() -> void:
	player = AudioStreamPlayer.new()
	player.name = "Tick"
	add_child(player)


func play_tick() -> void:
	ticks += 1
	tick.emit()
	if player != null and player.stream != null:
		player.play()
