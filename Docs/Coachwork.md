# Train finishes at Ōtemachi

Stand beside an open door on the Marunouchi platform and look along the windows. A folded metal lip catches a thin line of light. Above the window, the fluorescent reflection changes shape as you walk. Follow the Tōzai signs and look below the blue stripe on the next train. The lower panels have a shallow horizontal rib.

![Marunouchi train with cream bands, window sills and ceiling lights reflected in the red paint](Enamel.png)

![Tōzai window bay and pressed lower panel next to an open door](Alloy.png)

The trains and finishes are original interpretations for the game. These images are from the 0.7.8 Mac player. They do not establish the precise materials, colours or weathering of a particular car in October 1980. See [the station references and uncertainties](Otemachi.md).

## What the historical records support

| Line | Reference for the period | What differs in the game |
| --- | --- | --- |
| 丸ノ内線 Marunouchi | The original 300 series had a scarlet body and a stainless wave. [Tokyo Metro, historical vehicles, p. 4](https://www.tokyometro.jp/news/images_h/metroNews20180326_40.pdf#page=4) | The two straight cream bands are a fictional livery. |
| 東西線 Tōzai | The 5000 series introduced in 1964 used 20-metre cars with four doors per side. [Subway Museum exhibition notes](https://www.tokyometro.jp/news/images_h/metronews20170221_18.pdf) | The model follows that length and door count. The space between doors, window shapes and rib profile are estimates. |
| 千代田線 Chiyoda | The production 6000 series entered service in 1971 with aluminium bodies. [Tokyo Metro, 6000 series retrospective](https://www.tokyometro.jp/news/2018/193936.html) | The game shares a brushed finish and shallow ribs across several trains. The surface pattern is an artistic choice. |
| 三田線 Mita | The 6000 series changed from red to blue bands in 1972. The operator shows the later extra blue marking around the headlights in the section beginning in 1988. [Tokyo transport bureau, 三田線 gallery](https://www.kotsu.metro.tokyo.jp/pickup_information/gallery/subway.html) | The side band reflects the earlier blue scheme. The cab, lamps and trim are original designs. |

These sources cover rolling stock. The station still needs a dated plan and matching photographs of the 1980 transfer passages to establish the exact finishes and sight lines.

## Compare the settings

Open **Settings → Graphics**. Hold **Space** or the right trigger to see the same view without the panel. Compare the same door under the same light.

| Preset | What to look for |
| --- | --- |
| Low | Window trim, lower kick strip, painted bands and the space left clear at each doorway |
| Balanced | Dirt collecting below the rail, at the door jambs and along the bottom of the car |
| High and Ultra | Brushed grain and shallow ribs on the alloy panels, small variations in the paint and broad reflections from the platform |

The [car model](../Assets/Scripts/Tokyo/ShowaTrain.cs) places a metal sill with a dark return below each window bay. The [mesh builder](../Assets/Scripts/Tokyo/ShowaMesh.cs) records door spacing for each car. The [material](../Assets/Resources/Showa/Materials.shader) uses distances in the moving car’s coordinates. The ribs are a surface effect that fades at a distance. The broad light follows the panel normal, so small scratches no longer split the ceiling light into white streaks.

With **Reflections** on High or Ultra, the [glass camera](../Assets/Scripts/Tokyo/SaloonReflection.cs) looks back at the actual platform when you face a nearby train on your track at Ōtemachi. Look for passengers, pillars and signs. The [window shader](../Assets/Resources/Showa/Glazing.shader) adds a second faint reflection. At High or Ultra detail the paint also picks up a blurred version of that view. Turning toward the aisle after boarding switches the same camera to the saloon.

The camera approximates the whole side with one plane. The sliding doors are inset, so their reflection can be slightly displaced. The effect fades when you turn parallel to the train or move away. At lower reflection settings, outdoors and at other stations, the exterior uses an approximation. This is separate from the floor reflection.

## Watch in motion

Open `Builds/SatinTest/Motion/Otemachi.mp4` on the development Mac. The 26-second silent study has four shots in the offline Mac player. Descend the Tōzai stairs, look along the Chiyoda and Mita trains, then board the Marunouchi train. The cuts change lines. To walk the actual connections, follow the [continuous route](Otemachi.md#walk-the-interchange).

To record a new study on Mac with Unity and an FFmpeg binary that includes libx264, run the command below from the project root. Supply the executable path and choose a new output folder. Capture advances the simulation in fixed 1/30 second steps. Use the [separate frame samples](Otemachi.md#compare-the-four-platforms) to evaluate performance.

```sh
python3 -B Tools/check_platforms.py --reel /path/to/ffmpeg --captures Builds/WindowStudy
```

## Repeat the comparison

On the development Mac, open `Builds/SatinTest/Review.html#platforms`. Use the divider to compare the two versions. **M**, **T**, **C** and **I** identify Marunouchi, Tōzai, Chiyoda and Mita. **0** faces the window and **1** looks along the train. Marunouchi has the train on the right in the lengthwise view.

The [camera probe](../Tools/PlatformProbe.cs) ran against 0.7.7 and 0.7.8 at 1920 × 1080 on Metal with Ultra selected, a 58° field of view, platform crowds off, open doors and a stopped simulation. It checks that the camera stands clear of obstacles. All eight pairs have matching camera records.

For a fresh comparison, start at the project root on a Mac with the matching Unity editor. The earlier source snapshot receives the current capture tools so the cameras match. Each test player runs offline with audio disabled. The temporary folder keeps the images for inspection.

```sh
set -eu
work=$(mktemp -d)
mkdir "$work/previous"
git archive d6ddaec72f9b583130c17baf53788a2c1ae2bc06 | tar -xf - -C "$work/previous"
cp Tools/PlatformProbe.cs Tools/check_platforms.py "$work/previous/Tools/"
python3 -B "$work/previous/Tools/check_platforms.py" --livery --captures "$work/before"
python3 -B Tools/check_platforms.py --livery --captures "$work/after"
python3 -B Tools/platform_pixels.py --livery "$work/before" "$work/after"
printf 'Screenshots saved in %s\n' "$work"
```

To check the saved images without launching either player, run this command in the original development checkout.

```sh
python3 -B Tools/platform_pixels.py --livery Builds/SatinTest/Before Builds/SatinTest/Body
```

The [comparison tool](../Tools/platform_pixels.py) verifies the image hashes, view names, camera records and render settings. It checks a fixed region on each car. A pixel counts as changed when at least one of its RGB channels differs by two or more levels. Between 66.7% and 89.0% of the sampled pixels changed across the eight views. This measures whether the finish is visible. It cannot measure realism, frame rate or player preference.

The same report samples four small patches of metal near the tops of the windows. It counts adjacent horizontal pixel pairs that differ by at least five brightness levels on a 0–255 scale, using 20% red, 70% green and 10% blue. In 0.7.7 the counts were 1,070 on Marunouchi, 663 on Tōzai, 1,044 on Chiyoda and 980 on Mita. All four fell to zero in 0.7.8. This checks the particular areas where the broken highlight had appeared. Inspect the rest of the frame for lost texture.

Use the separate [interior comparison](Bench.md) for seats and flooring. The earlier [platform comparison](PlatformEdge.md) covers the track edge and overhead fittings.
