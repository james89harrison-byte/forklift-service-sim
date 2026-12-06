class_name LookTarget
extends RefCounted
## Tooltip for the part or fastener under the crosshair.
## Condition comes from the job already applied to the session.


static func card(session: RepairSession, part_id: String, fastener_id: String) -> Dictionary:
	if session == null or session.tree == null or not session.tree.has(part_id):
		return {"ok": false, "text": ""}
	var state: Dictionary = session.tree.state(part_id)
	var condition := session.condition_of(part_id)
	var name := str(state["name"])
	var tool_id := ""
	var owned := true
	if fastener_id != "" and state["fasteners"].has(fastener_id):
		var bolt: Dictionary = state["fasteners"][fastener_id]
		name = str(bolt["name"])
		var picked := _owned_tool(str(bolt["tool"]), bolt.get("also", []))
		tool_id = str(picked["id"])
		owned = bool(picked["owned"])
	else:
		var tools: Array = state["install_tools"] if bool(state["removed"]) else state["remove_tools"]
		var picked_part := _first_tool(tools)
		tool_id = str(picked_part["id"])
		owned = bool(picked_part["owned"])
	var tool_name := ToolRegistry.display_name(tool_id)
	var tool_line := "Tool: %s" % tool_name if owned else "Requires: %s" % tool_name
	var text := "%s\nCondition %d%%\n%s" % [name, condition, tool_line]
	return {
		"ok": true,
		"part_id": part_id,
		"fastener_id": fastener_id,
		"name": name,
		"condition": condition,
		"tool_id": tool_id,
		"tool_name": tool_name,
		"owned": owned,
		"text": text,
	}


static func _owned_tool(primary: String, extras: Array) -> Dictionary:
	if ToolInventory.has_tool(primary):
		return {"id": primary, "owned": true}
	for raw in extras:
		var extra := str(raw)
		if extra != "" and ToolInventory.has_tool(extra):
			return {"id": extra, "owned": true}
	return {"id": primary, "owned": false}


static func _first_tool(tools: Array) -> Dictionary:
	if tools.is_empty():
		return _owned_tool("hand_tools", [])
	var missing := ""
	for raw in tools:
		var tool_id := str(raw)
		if tool_id == "":
			continue
		if not ToolInventory.has_tool(tool_id):
			missing = tool_id
			break
	if missing != "":
		return {"id": missing, "owned": false}
	return {"id": str(tools[0]), "owned": true}
