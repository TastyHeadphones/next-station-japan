# Leaving Ōtemachi

![The evening paper in focus between other passengers on the Marunouchi Line](Departure.jpg)

Board at 大手町 and stand by the doors. The labels slide apart with the glass. Look up past the window as the train pulls away. The handgrips lean as the train picks up speed, then settle while the platform disappears. A few passengers have left luggage overhead.

## Take the same photograph twice

1. Open **Settings → Graphics**. Try **Focus distance** at 2 m and **Aperture** at f/2.8. Hold Space or the right trigger to hide the panel. Apply to keep the settings or cancel to undo the preview.
2. Face along the row of straps. Hold **Z**, the right mouse button or the left trigger. While holding, roll the wheel, tap **[** or **]**, or press left or right on the D-pad. Move from 1.8 m to 6 m without changing your angle.
3. Release the close look to return to the saved focus. Use **H** to hide the interface for a clear shot. For a transfer, try **Off** to keep both the signs overhead and the platform ahead sharp.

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
