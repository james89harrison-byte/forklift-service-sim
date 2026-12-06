extends CanvasLayer
## Laptop page for rates, the ledger, parts, and the tool catalog.

func show_text(body: String) -> void:
	var label := get_node_or_null("Body") as Label
	if label != null:
		label.text = body
