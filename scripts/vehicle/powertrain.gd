class_name Powertrain
extends RefCounted
## Engine, torque converter, and gearbox.
## drive_force is the total push at the tires in Newtons, positive toward the nose (+Z).
## The truck divides that across the drive wheels. No money logic lives here.

var forward_ratios: Array[float] = []
var reverse_ratio := 2.3
var final_drive := 3.7
var idle_rpm := 680.0
var redline_rpm := 4400.0
var shift_up_rpm := 2500.0
var shift_down_rpm := 1150.0
var peak_torque := 300.0
var max_power_w := 110000.0
var curve_rpm: Array[float] = []
var curve_mul: Array[float] = []
var fuel_capacity := 76.0
var fuel_liters := 76.0
var engine_brake_nm := 70.0
var jake_brake_nm := 0.0
var has_jake := false
var creep_force := 900.0
var launch_accel := 2.3
var reverse_accel := 1.5

var gear := 1
var auto := true
var running := false
var cranking := false
var rpm := 0.0
var drive_force := 0.0
var engine_brake := false
var shift_denied := false

var _crank := 0.0
var _in_gear := 2.0
var _speed := 0.0
var _radius := 0.4
var _deny := 0.0


func setup_pickup() -> void:
	# Worn gas half-ton. Ratios are in the neighborhood of a 4-speed automatic.
	forward_ratios = [2.84, 1.55, 1.00, 0.70]
	reverse_ratio = 2.32
	final_drive = 3.73
	idle_rpm = 680.0
	redline_rpm = 4400.0
	shift_up_rpm = 2550.0
	shift_down_rpm = 1150.0
	peak_torque = 305.0
	max_power_w = 108000.0
	curve_rpm = [600.0, 1200.0, 1800.0, 2500.0, 3200.0, 3800.0, 4400.0]
	curve_mul = [0.42, 0.70, 0.88, 1.0, 0.97, 0.84, 0.48]
	fuel_capacity = 76.0
	fuel_liters = 76.0
	engine_brake_nm = 75.0
	jake_brake_nm = 0.0
	has_jake = false
	creep_force = 980.0
	launch_accel = 2.35
	reverse_accel = 1.55


func setup_service() -> void:
	# Used F-750. Six forward ratios in the neighborhood of an Allison automatic.
	forward_ratios = [3.49, 1.86, 1.41, 1.00, 0.75, 0.65]
	reverse_ratio = 4.80
	final_drive = 4.88
	idle_rpm = 650.0
	redline_rpm = 2600.0
	shift_up_rpm = 1980.0
	shift_down_rpm = 900.0
	peak_torque = 980.0
	max_power_w = 186000.0
	curve_rpm = [600.0, 900.0, 1200.0, 1500.0, 1800.0, 2100.0, 2400.0, 2600.0]
	curve_mul = [0.48, 0.78, 0.94, 1.0, 0.98, 0.86, 0.62, 0.28]
	fuel_capacity = 189.0
	fuel_liters = 189.0
	engine_brake_nm = 220.0
	jake_brake_nm = 1500.0
	has_jake = true
	creep_force = 3400.0
	launch_accel = 2.05
	reverse_accel = 1.15


func forward_gear_count() -> int:
	return forward_ratios.size()


func gear_label() -> String:
	if gear < 0:
		return "R"
	if gear == 0:
		return "N"
	if auto:
		return "D%d" % gear
	return str(gear)


func request_ignition() -> void:
	if cranking:
		return
	if running:
		running = false
		return
	if fuel_liters <= 0.05:
		return
	cranking = true
	_crank = 0.55
	rpm = 80.0


func toggle_auto() -> void:
	auto = not auto
	_in_gear = 0.0


func select_neutral() -> void:
	_set_gear(0)


func auto_range(dir: int) -> void:
	if dir > 0:
		if gear < 0:
			if absf(_speed) > 1.6:
				_deny_shift()
				return
			_set_gear(0)
		elif gear == 0:
			_engage_drive()
	elif gear > 0:
		_set_gear(0)
	elif gear == 0:
		if absf(_speed) > 1.6:
			_deny_shift()
			return
		_set_gear(-1)


func manual_shift(dir: int) -> void:
	var seq: Array[int] = [-1, 0]
	for i in forward_ratios.size():
		seq.append(i + 1)
	var idx := seq.find(gear)
	if idx < 0:
		idx = 1
	var nxt: int = seq[clampi(idx + dir, 0, seq.size() - 1)]
	if nxt == gear:
		return
	if _would_overrev(nxt) or (nxt < 0 and absf(_speed) > 1.6) or (gear < 0 and nxt > 0 and absf(_speed) > 1.6):
		_deny_shift()
		return
	_set_gear(nxt)


func step(delta: float, throttle: float, speed: float, radius: float, mass: float, max_speed: float, max_reverse: float) -> void:
	_speed = speed
	_radius = maxf(radius, 0.05)
	_deny = maxf(_deny - delta, 0.0)
	shift_denied = _deny > 0.0
	throttle = clampf(throttle, 0.0, 1.0)
	if fuel_liters <= 0.0 and (running or cranking):
		running = false
		cranking = false
	if cranking:
		_crank -= delta
		rpm = lerpf(80.0, idle_rpm, clampf(1.0 - _crank / 0.55, 0.0, 1.0))
		drive_force = 0.0
		if _crank <= 0.0:
			cranking = false
			running = true
			rpm = idle_rpm
		return
	if not running:
		rpm = move_toward(rpm, 0.0, 1100.0 * delta)
		drive_force = 0.0
		return
	if auto and gear > 1 and absf(speed) < 0.45:
		_set_gear(1)
	var kin := _kinematic(gear)
	var target := idle_rpm
	if gear == 0:
		target = lerpf(idle_rpm, redline_rpm * 0.88, throttle)
	else:
		var slip := 0.0
		if throttle > 0.08:
			var stall := 1500.0 if redline_rpm < 3200.0 else 2000.0
			slip = stall * throttle * clampf(1.0 - kin / (stall * 1.7), 0.0, 1.0)
		target = idle_rpm if throttle < 0.05 else maxf(idle_rpm, kin + slip)
		if throttle < 0.05:
			target = maxf(idle_rpm, kin)
	rpm = move_toward(rpm, target, (1500.0 + throttle * 2000.0) * delta)
	rpm = clampf(rpm, 0.0, redline_rpm + 50.0)
	_auto_shift(throttle)
	drive_force = _force(throttle, speed, mass, max_speed, max_reverse)
	_in_gear += delta


func _auto_shift(throttle: float) -> void:
	if not auto or gear <= 0 or _in_gear < 0.85:
		return
	# Shift on road speed (gear rpm), not the converter's flared engine rpm.
	var kin := _kinematic(gear)
	var up_at := lerpf(shift_up_rpm * 0.7, shift_up_rpm, throttle)
	if throttle > 0.9 and kin < shift_down_rpm and gear > 1:
		_set_gear(gear - 1)
		return
	if kin >= up_at and gear < forward_ratios.size() and absf(_speed) > 3.0:
		_set_gear(gear + 1)
		return
	if gear > 1 and kin <= shift_down_rpm:
		_set_gear(gear - 1)


func _force(throttle: float, speed: float, mass: float, max_speed: float, max_reverse: float) -> float:
	if gear == 0:
		return 0.0
	if not auto and throttle < 0.06 and absf(speed) < 0.85:
		return 0.0
	var ratio := _ratio(gear)
	var kin := _kinematic(gear)
	var braking := false
	var tq := 0.0
	if throttle < 0.05 and kin > idle_rpm + 140.0:
		var nm := engine_brake_nm
		if engine_brake and has_jake:
			nm = jake_brake_nm
		tq = -nm * clampf((kin - idle_rpm) / 650.0, 0.0, 1.0)
		braking = true
	else:
		tq = _engine_torque(rpm, throttle)
	var converter := 1.0
	if not braking and throttle > 0.12 and kin + 40.0 < rpm:
		converter = clampf(rpm / maxf(kin, 240.0), 1.0, 1.42)
	var signed := tq * ratio * 0.86 * converter / _radius
	if gear < 0:
		signed = -signed
	if not braking and auto and gear > 0 and throttle < 0.12 and speed > -0.3 and speed < 1.6:
		signed = maxf(signed, creep_force * (1.0 - clampf(speed / 1.6, 0.0, 1.0)))
	if not braking and auto and gear < 0 and throttle < 0.12 and speed < 0.3 and speed > -1.3:
		signed = minf(signed, -creep_force * 0.65 * (1.0 - clampf(-speed / 1.3, 0.0, 1.0)))
	var brake_cap := mass * reverse_accel
	if braking:
		brake_cap = mass * (2.1 if engine_brake and has_jake else 0.55)
	signed = clampf(signed, -brake_cap, mass * launch_accel)
	if gear > 0 and speed > max_speed:
		signed = minf(signed, 0.0)
	if gear < 0 and speed < -max_reverse:
		signed = maxf(signed, 0.0)
	if gear > 0 and speed < -1.6:
		signed = 0.0
	if gear < 0 and speed > 1.6:
		signed = 0.0
	return signed


func _engine_torque(at_rpm: float, throttle: float) -> float:
	var tq := peak_torque * _torque_mul(at_rpm) * throttle
	var omega := maxf(at_rpm, 250.0) * TAU / 60.0
	if tq * omega > max_power_w:
		tq = max_power_w / omega
	if at_rpm >= redline_rpm:
		return 0.0
	if at_rpm > redline_rpm - 220.0:
		tq *= (redline_rpm - at_rpm) / 220.0
	return maxf(tq, 0.0)


func _torque_mul(at_rpm: float) -> float:
	if curve_rpm.is_empty():
		return 0.0
	if at_rpm <= curve_rpm[0]:
		return curve_mul[0]
	for i in range(1, curve_rpm.size()):
		if at_rpm <= curve_rpm[i]:
			var span: float = curve_rpm[i] - curve_rpm[i - 1]
			var t := 0.0 if span <= 0.001 else (at_rpm - curve_rpm[i - 1]) / span
			return lerpf(curve_mul[i - 1], curve_mul[i], t)
	return curve_mul[-1]


func _engage_drive() -> void:
	for g in range(1, forward_ratios.size() + 1):
		if not _would_overrev(g):
			_set_gear(g)
			return
	_deny_shift()


func _would_overrev(g: int) -> bool:
	if g == 0:
		return false
	return _kinematic(g) > redline_rpm * 1.02


func _kinematic(g: int) -> float:
	if g == 0:
		return 0.0
	return absf(_speed) / _radius * _ratio(g) * 60.0 / TAU


func _ratio(g: int) -> float:
	if g > 0 and g <= forward_ratios.size():
		return forward_ratios[g - 1] * final_drive
	if g < 0:
		return reverse_ratio * final_drive
	return 0.0


func _set_gear(g: int) -> void:
	gear = g
	_in_gear = 0.0
	if running and g != 0:
		rpm = clampf(maxf(idle_rpm, _kinematic(g)), idle_rpm, redline_rpm)


func _deny_shift() -> void:
	_deny = 0.35
	shift_denied = true
