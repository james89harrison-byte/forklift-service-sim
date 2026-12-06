class_name Paycheck
extends RefCounted
## Hourly pay. Gross is wage times hours on the clock. There is no flat job rate.


static func build(minutes: int, wage: int, withholding_percent: int) -> Dictionary:
	var mins := maxi(minutes, 0)
	var gross := roundi(float(mins) / 60.0 * float(maxi(wage, 0)))
	var tax := roundi(float(gross) * float(maxi(withholding_percent, 0)) / 100.0)
	tax = mini(tax, gross)
	return {
		"minutes": mins,
		"hours": float(mins) / 60.0,
		"wage": maxi(wage, 0),
		"percent": maxi(withholding_percent, 0),
		"gross": gross,
		"withholding": tax,
		"net": gross - tax,
	}


static func text(stub: Dictionary, dealer: String) -> String:
	var body := "%s\nPaycheck\n\n" % dealer
	body += "Pay is hourly. A shop ticket is not a flat rate.\n\n"
	body += "Hours worked                 %.1f\n" % float(stub.get("hours", 0.0))
	body += "Hourly wage                  %s\n" % Economy.money(int(stub.get("wage", 0)))
	body += "Gross                        %s\n" % Economy.money(int(stub.get("gross", 0)))
	body += "Tax and withholding (%d%%)   %s\n" % [
		int(stub.get("percent", 0)),
		Economy.money(-int(stub.get("withholding", 0))),
	]
	body += "Net pay                      %s\n\n" % Economy.money(int(stub.get("net", 0)))
	body += "Living expenses\n"
	body += "Rent                         %s\n" % Economy.money(-int(stub.get("rent", 0)))
	body += "Food                         %s\n" % Economy.money(-int(stub.get("food", 0)))
	body += "Phone                        %s\n" % Economy.money(-int(stub.get("phone", 0)))
	body += "Living total                 %s\n\n" % Economy.money(-int(stub.get("living", 0)))
	body += "Cash this week               %s\n" % Economy.money(int(stub.get("cash_change", 0)))
	body += "\nEsc closes    Y save    U load"
	return body
