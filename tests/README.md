# Tests

`bash tools/verify.sh` is the run that has to pass. It runs every `tests/*.gd` file.

## What a test is

A `SceneTree` script. Godot runs it with:

```bash
godot --headless --path . --script res://tests/your_test.gd
```

The script loads what it needs, checks behavior, and exits. On success it prints one line that ends in `_OK`, such as `MILESTONE1_OK`, then `quit(0)`. On failure it `quit(1)`. Verify fails if a test exits non-zero, if that line is missing, or if `tests/` contains no `.gd` files.

Keep the rules you are checking in `scripts/`. The test should call those, not re-implement them.

Current scripts:

| File | Proves |
|---|---|
| `tests/first_person_test.gd` | Eye-height camera, hidden body mesh, center ray on a truck and the tool store. Prints `FIRST_PERSON_OK`. |
| `tests/milestone1_test.gd` | On foot, buy the pickup, drive, crane side. Prints `MILESTONE1_OK`. |
| `tests/milestone2_test.gd` | Job board, diagnosis, part swap, invoice, crane. Prints `MILESTONE2_OK`. |
| `tests/repair_test.gd` | Part order, tools, readings, two faults, comeback, cleaning. Prints `REPAIR_OK`. |
| `tests/mechanic_view_test.gd` | Highlight ray, per-bolt removal order, torque per bolt, inspect revealing a fault. Prints `MECHANIC_VIEW_OK`. |
| `tests/jobs_test.gd` | Every catalog job: diagnosis, the swap, invoice math. Prints `JOBS_OK`. |
| `tests/tool_store_test.gd` | Tool catalog prices, repair-gate coverage, and the store screen. Prints `TOOL_STORE_OK`. |
| `tests/chapter0_test.gd` | Hourly paycheck, the startup gate, and the switch into business mode. Prints `CHAPTER0_OK`. |

## gdUnit4

Not installed. These tests are not gdUnit4 suites. See [AGENTS.md](../AGENTS.md) for why, and for the command verify will use if `addons/gdUnit4` is added later.

## Performance numbers

Not a `tests/` script. Open `scenes/perf/perf_test.tscn` and press **F6**. Budget and the output files are described in [AGENTS.md](../AGENTS.md).
