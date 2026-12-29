# Leaving Ōtemachi

![The evening paper in focus between other passengers on the Marunouchi Line](Departure.jpg)

Board at 大手町 and stand by the doors. The labels slide apart with the glass. Look up past the window as the train pulls away. The handgrips lean as the train picks up speed, then settle while the platform disappears. A few passengers have left luggage overhead.

## Take the same photograph twice

1. Open **Settings → Graphics**. Try **Focus distance** at 2 m and **Aperture** at f/2.8. Hold Space or the right trigger to hide the panel. Apply to keep the settings or cancel to undo the preview.
2. Face along the row of straps. Hold **Z**, the right mouse button or the left trigger. While holding, roll the wheel, tap **[** or **]**, or press left or right on the D-pad. Move from 1.8 m to 6 m without changing your angle.
3. Release the close look to return to the saved focus. Use **H** to hide the interface or **C** to [print the view](Postcards.md) directly. For a transfer, try **Off** to keep both the signs overhead and the platform ahead sharp.

| 1.8 m | 6 m |
| --- | --- |
| ![Near strap in focus](Focus.jpg) | ![Focus moved toward the end of the car](FocusFar.jpg) |

The distance has fifteen steps from 0.45 to 50 metres plus Off. A smaller f-number gives a shallower field of focus. Compare f/1.8 and f/8 at the same distance. Exposure has its own control. The pocket guide and passenger preview stay sharp. Existing saves start with focus off. The full game and demo share the controls.

## Inside the carriage

The [camera](../Assets/Scripts/Atmosphere.cs) uses URP Bokeh and a 24 mm frame height. The active vertical field of view sets the focal length, so depth separation grows as you zoom in. The effect uses the scene depth. Fine edges and transparent windows can show halos, especially at wide apertures. Check the glass with the effect off as well.

The [carriage fittings](../Assets/Scripts/Tokyo/CarriageRack.cs) include cases, rolled bags and hats on the player's train. The [original printed cards](../Tools/carriage_print.swift) include a pinch warning, a no-smoking sign, a lakeside inn and a fictional builder's plate. They are artistic interpretations. No period print was scanned. The [strap shader](../Assets/Resources/Showa/Materials.shader) shares the pivot motion across the visible, shadow and depth passes. Travel direction, acceleration and distance set the swing. Individual straps do not simulate collisions.

![Platform giving way to the tunnel wall through the window](MarunouchiPortal.jpg)

An opening between the track beds allowed the sky to appear underground at the end of the platform. The [station model](../Assets/Scripts/Tokyo/OtemachiStructure.cs) now closes the gap around the train openings at both ends of all four lines. This fixes the sight line. The [historical limits](Otemachi.md#where-the-model-makes-estimates) still apply.

## Reproduce the checks

- [Edit Mode](../Assets/Tests/EditMode/PassengerLensTests.cs) covers saved preferences and motion. [Play Mode](../Assets/Tests/PlayMode/FocusRideTests.cs) exercises the controls and examines a rendered frame 15 seconds after departure from Ōtemachi. The old geometry produced 11,455 sky-coloured pixels in the 20,440-pixel test area. The corrected view passed the limit of 250. This checks one specific view.
- On macOS run `python3 -B Tools/check_mac_window.py --lens /tmp/nsj-lens.json` with an unused destination. See [sampling conditions](Otemachi.md#sample-frame-intervals). The timing test runs in a separate process from the window confirmation tests.
- Open `Builds/FocusTest/Review.html` locally to compare 0.5.6 and 0.5.7, inspect the full-size captures, or watch `Focus.mp4`. The 24-second edit joins five scripted shots from Unity Play Mode at 1920 × 1080 and 30 frames per second. It has no audio track.

## Desktop builds

The original 0.5.7 Mac and Windows build logs show that URP removed every variant of the bokeh pass. The game constructed its camera profile at runtime. The editor showed the effect and the standalone player could save its settings, but the player could not render the blur. Discard the 0.5.7 lens timings. The 0.5.8 camera clones an [authored profile](../Assets/Resources/PassengerCamera.asset) that includes bokeh, grain, vignette and bloom. The desktop builder checks for both bloom variants before building.

For a fresh build, save the full game build logs as `Mac.log` and `Windows.log` with the Unity editor’s `-logFile` argument. Run the first check with the matching full package and any other editions made with the same assets. Run the second on a Mac with a new output path.

```sh
python3 -B Tools/check_camera_build.py --logs /path/to/logs Builds/PostcardTest/Packages/content Builds/PostcardDemo/Packages/content
python3 -B Tools/check_mac_window.py --postcards /tmp/nsj-camera-test
```

The [build check](../Tools/check_camera_build.py) requires all five bokeh passes for both shader stages on Metal, Direct3D 11 and Direct3D 12. It checks the grain textures, camera profile and postcard lettering in the serialized player data. It compares four data files per platform against the first build. Incremental build logs can omit compilation details, so retain a clean build as the reference.

The [native test](../Tools/PostcardProbe.cs) captures matched views at High and compares changes in the green channel against another untreated frame. It checks the lens at 0.6 m, a monochrome film, coarse grain and the return to the original settings. The very near focus deliberately puts most of the car out of focus. The test also fails when a stripped-pass warning appears. Rendering on a Windows GPU still needs a native check.
