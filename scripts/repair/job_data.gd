class_name JobData
extends RefCounted
## Chapter 1 jobs in data/jobs/catalog.json.

static var _jobs: Array = []
static var _by_id := {}
static var _loaded := false

const CATEGORY_ORDER: PackedStringArray = [
	"hydraulic",
	"pm",
	"no_start",
	"brakes",
	"starter_alternator",
	"cooling",
	"steering",
	"battery",
	"tires",
	"mast_chain",
	"lpg_fuel",
]


static func has_job(job_id: String) -> bool:
	_ensure()
	return _by_id.has(job_id)


static func get_job(job_id: String) -> Dictionary:
	_ensure()
	return _by_id.get(job_id, {})


static func jobs() -> Array:
	_ensure()
	return _jobs


static func category_weight(category: String) -> int:
	var total := 0
	for job in jobs():
		if str(job["category"]) == category:
			total += int(job["weight"])
	return total


## Board cards whose forklift power matches. Higher weight is more common.
static func pick(power: String, count: int) -> Array:
	var pool: Array = []
	for job in jobs():
		# The crane truck is not in this chapter. Those jobs stay in the catalog for later.
		if bool(job.get("needs_crane", false)):
			continue
		var need := str(job["power"])
		if need == "any" or need == power:
			pool.append(job)
	var picked: Array = []
	for _i in count:
		if pool.is_empty():
			break
		var total := 0
		for job in pool:
			total += int(job["weight"])
		if total <= 0:
			break
		var roll := randi() % total
		var cursor := 0
		for index in pool.size():
			cursor += int(pool[index]["weight"])
			if roll < cursor:
				picked.append(str(pool[index]["id"]))
				pool.remove_at(index)
				break
	return picked


static func missing_tool_names(job_id: String) -> PackedStringArray:
	var names := PackedStringArray()
	var job := get_job(job_id)
	if job.is_empty():
		return names
	for tool_id in job.get("tools", []):
		var key := str(tool_id)
		if ToolInventory.has_tool(key):
			continue
		names.append(ToolRegistry.display_name(key))
	return names


static func _ensure() -> void:
	if _loaded:
		return
	_loaded = true
	var parsed = JSON.parse_string(FileAccess.get_file_as_string("res://data/jobs/catalog.json"))
	if not parsed is Dictionary:
		push_error("Job catalog did not parse")
		return
	for raw in parsed["jobs"]:
		var job: Dictionary = (raw as Dictionary).duplicate(true)
		var job_id := str(job["id"])
		job["weight"] = int(job["weight"])
		_jobs.append(job)
		_by_id[job_id] = job
