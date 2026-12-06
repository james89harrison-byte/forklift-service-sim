extends CanvasLayer
## Full-screen page for the paycheck stub and the startup list.

func show_text(body: String) -> void:
	var label := get_node_or_null("Card/Body") as Label
	if label != null:
		label.text = body
