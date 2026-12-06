extends RefCounted
## Days, weeks, and months. A month is 28 days. Year 1 starts on Monday of week 1.

var day := 1


func advance() -> bool:
	var before := month_serial()
	day += 1
	return month_serial() != before


func week_index() -> int:
	return int((day - 1) / Economy.DAYS_PER_WEEK)


func month_serial() -> int:
	return int((day - 1) / _span()) + 1


func month_number() -> int:
	return int((month_serial() - 1) % 12) + 1


func text() -> String:
	var index := day - 1
	var span := _span()
	var serial := int(index / span) + 1
	var year := int((serial - 1) / 12) + 1
	var month := int((serial - 1) % 12) + 1
	var in_month := index % span
	var week := int(in_month / Economy.DAYS_PER_WEEK) + 1
	var names := ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"]
	var weekday: String = names[in_month % Economy.DAYS_PER_WEEK]
	return "%s  Week %d  Month %d  Year %d" % [weekday, week, month, year]


func _span() -> int:
	return Economy.DAYS_PER_WEEK * Economy.WEEKS_PER_MONTH
