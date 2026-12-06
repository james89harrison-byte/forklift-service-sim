extends GdUnitTestSuite
## Enter, cycle the camera, and exit. The same F press must not climb back in.


func test_exit_from_cab_hood_and_chase() -> void:
	for camera in ["CAB", "HOOD", "CHASE"]:
		var boarding := Boarding.new()
		var entered := boarding.decide(false, 0.0, false, camera)
		assert_that("%s:%s" % [camera, entered]).is_equal("%s:enter" % camera)
		boarding.commit(entered)
		boarding.release_f()
		var left := boarding.decide(true, 0.0, false, camera)
		assert_that("%s:%s" % [camera, left]).is_equal("%s:exit" % camera)
		boarding.commit(left)
		assert_that(boarding.decide(false, 0.0, false, camera)).is_equal("held")


func test_same_press_does_not_reenter_or_exit() -> void:
	var boarding := Boarding.new()
	var entered := boarding.decide(false, 0.0, false, "CAB")
	assert_that(entered).is_equal("enter")
	boarding.commit(entered)
	assert_that(boarding.decide(true, 0.0, false, "CAB")).is_equal("held")
	boarding.release_f()
	var left := boarding.decide(true, 0.0, false, "HOOD")
	assert_that(left).is_equal("exit")
	boarding.commit(left)
	assert_that(boarding.decide(false, 0.0, false, "HOOD")).is_equal("held")
	boarding.release_f()
	assert_that(boarding.decide(false, 0.0, false, "HOOD")).is_equal("enter")


func test_exit_refused_when_the_truck_is_not_slow() -> void:
	var boarding := Boarding.new()
	boarding.commit(boarding.decide(false, 0.0, false))
	boarding.release_f()
	var fast := boarding.decide(true, Boarding.EXIT_SPEED_MPS, false, "CHASE")
	assert_that(fast).is_equal("too_fast")
	boarding.commit(fast)
	assert_that(boarding.hint).is_equal(Boarding.SLOW_HINT)
	var slow := boarding.decide(true, Boarding.EXIT_SPEED_MPS - 0.01, false, "CAB")
	assert_that(slow).is_equal("exit")


func test_crane_hook_only_while_on_foot() -> void:
	var boarding := Boarding.new()
	assert_that(boarding.decide(false, 0.0, true, "CAB")).is_equal("hook")
	boarding.commit(boarding.decide(false, 0.0, false))
	boarding.release_f()
	assert_that(boarding.decide(true, 0.0, true, "CAB")).is_equal("exit")


func test_exit_spot_is_beside_the_door_on_the_ground() -> void:
	var center := Vector3(0.0, 1.15, 0.15)
	var half := Vector3(1.025, 0.85, 2.65)
	var outside := Vector3(2.05, 0.05, 1.25)
	var kept := Boarding.beside_door(outside, center, half, 0.4, 0.2)
	assert_that(kept.is_equal_approx(outside)).is_true()
	var inside := Vector3(0.4, 0.7, 1.2)
	var pushed := Boarding.beside_door(inside, center, half, 0.4, 0.2)
	assert_that(pushed.x > center.x + half.x + 0.4).is_true()
	var feet := Boarding.feet_on_ground(Vector3(2.05, -0.4, 1.25), 0.0)
	assert_float(feet.y).is_equal_approx(Boarding.FOOT_LIFT, 0.001)
	assert_float(feet.x).is_equal_approx(2.05, 0.001)
