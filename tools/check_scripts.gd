extends SceneTree
## Compile every project script. tools/verify.sh runs this headless.
## godot --headless --path . --script res://tools/check_scripts.gd


func _initialize() -> void:
	var files := PackedStringArray()
	_collect("res://", files)
	files.sort()
	if files.is_empty():
		push_error("script check found zero .gd files")
		quit(1)
		return
	var failed := 0
	for path in files:
		if path == "res://tools/check_scripts.gd":
			print("CHECK_OK ", path)
			continue
		var resource := load(path)
		if resource == null or not (resource is GDScript):
			push_error("script check failed to compile %s" % path)
			print("CHECK_FAIL ", path)
			failed += 1
			continue
		var script := resource as GDScript
		var err := script.reload()
		if err != OK:
			push_error("script check reload %s returned %s" % [path, error_string(err)])
			print("CHECK_FAIL ", path)
			failed += 1
			continue
		print("CHECK_OK ", path)
	print("SCRIPT_CHECK_COUNT %d" % files.size())
	if failed > 0:
		push_error("script check failed: %d" % failed)
		quit(1)
		return
	print("SCRIPT_CHECK_OK")
	quit(0)


func _collect(dir_path: String, into: PackedStringArray) -> void:
	var dir := DirAccess.open(dir_path)
	if dir == null:
		push_error("script check cannot open %s" % dir_path)
		return
	for entry in dir.get_directories():
		if entry.begins_with("."):
			continue
		_collect(dir_path.path_join(entry), into)
	for entry in dir.get_files():
		if entry.ends_with(".gd"):
			into.append(dir_path.path_join(entry))
