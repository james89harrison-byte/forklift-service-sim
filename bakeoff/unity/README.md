# Unity 6.3 LTS (HDRP)

The editor was downloaded (6000.3.10f1, the current Unity 6 LTS Linux tarball) and started with `-batchmode -nographics -quit`. No `UNITY_EMAIL`, `UNITY_PASSWORD`, or `UNITY_LICENSE` is set in this environment. The log ends with:

```
[Licensing::Module] Error: 'com.unity.editor.headless' was not found.
No valid Unity Editor license found. Please activate your license.
```

The editor was not signed in, and no account was created. Nothing from Unity was rendered.

## What James does on his PC

1. Install **Unity 6000.3.10f1 LTS** with the Personal license he already has. HDRP 17.3.0 ships with that editor.
2. Unity Hub → Add project → this `bakeoff/unity` folder. Let the package manager resolve `com.unity.render-pipelines.high-definition` 17.3.0 and `com.unity.cloud.gltfast` 6.21.0. Both are public registry packages. No purchase.
3. **Window → Rendering → HDRP Wizard → Fix All**, so the pipeline asset and the global settings exist.
4. Menu **Bakeoff → Build Scene And Capture**, then press **Play**.

The truck-city scene uses the same Play-mode path: **Bakeoff → Build Truck City And Capture**, then Play. That writes `bakeoff/shots/unity_truck_city_1.png`, `_2`, and `_3`. It loads `bakeoff/shared/truck_city.glb`, the `vehicle` entry in `truck_city.json` (`shared/vehicles/lightbody_utility/lightbody_city.glb`), and the cameras in that same file. The sun is 450 lux, the sky is `sky_day_2k.hdr`, and the volume tonemap is ACES. Exposure is automatic. The project is HDRP. There is no `capture_urp_city.sh` or `BuildTruckCityBatch`.

Play mode runs `BakeoffPlayCapture`, which writes:

- `bakeoff/shots/unity_1_wide.png`
- `bakeoff/shots/unity_2_three_quarter.png`
- `bakeoff/shots/unity_3_engine.png`

The script reads `bakeoff/scene.json` and loads `bakeoff/assets/shop_bay.glb` and `bakeoff/assets/forklift_open.glb` from disk (glTFast). Godot light energy is not lux. The script converts it with the constants at the top of `Assets/Editor/BakeoffBuild.cs` (about 6000 lux per Godot sun unit, about 1800 lumens per Godot spot unit). HDRP's filmic tonemapper here is **ACES**. Godot's shot used **AgX**. Match the Godot PNGs by eye if the exposure is off: the volume's Fixed Exposure starts at EV 12.

If Play writes black frames, the HDRP wizard did not finish. Fix All, then Play again. `Camera.Render` outside Play mode does not draw an HDRP frame, which is why capture is on Play.

## Unattended render (GameCI)

On a machine with a license, the same editor command is:

```bash
Unity -batchmode -projectPath bakeoff/unity -executeMethod BakeoffBuild.BuildSceneBatch -logFile -
```

That builds the scene and enters Play mode so the capture component can write the PNGs. It still needs a license.

For GitHub Actions, add these secrets and run a GameCI job against `bakeoff/unity` with Unity **6000.3.10f1**:

- `UNITY_EMAIL`
- `UNITY_PASSWORD`
- `UNITY_LICENSE` (the Personal `.ulf` from Unity Hub, or the license file GameCI's activation step returns)

Do not put the license in the repo. This environment cannot activate one.
