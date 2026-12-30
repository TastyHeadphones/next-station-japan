# Train finishes at Ōtemachi

Stand beside an open door on the Marunouchi platform and look along the windows. A folded metal lip catches a thin line of light. Above the window, the fluorescent reflection changes shape as you walk. Follow the Tōzai signs and look below the blue stripe on the next train. The lower panels have a shallow horizontal rib.

![Marunouchi train with cream bands, window sills and ceiling lights reflected in the red paint](Enamel.png)

![Tōzai window bay and pressed lower panel next to an open door](Alloy.png)

The trains and finishes are original interpretations for the game. These images are from the 0.8.1 Mac player. They do not establish the precise materials, colours or weathering of a particular car in October 1980. See [the station references and uncertainties](Otemachi.md).

## What the historical records support

| Line | Reference for the period | What differs in the game |
| --- | --- | --- |
| 丸ノ内線 Marunouchi | The original 300 series had a scarlet body and a stainless wave. [Tokyo Metro, historical vehicles, p. 4](https://www.tokyometro.jp/news/images_h/metroNews20180326_40.pdf#page=4) | The two straight cream bands are a fictional livery. |
| 東西線 Tōzai | The 5000 series introduced in 1964 used 20-metre cars with four doors per side. [Subway Museum exhibition notes](https://www.tokyometro.jp/news/images_h/metronews20170221_18.pdf) | The model follows that length and door count. The space between doors, window shapes and rib profile are estimates. |
| 千代田線 Chiyoda | The production 6000 series entered service in 1971 with aluminium bodies. [Tokyo Metro, 6000 series retrospective](https://www.tokyometro.jp/news/2018/193936.html) | The game shares a brushed finish and shallow ribs across several trains. The surface pattern is an artistic choice. |
| 三田線 Mita | The 6000 series changed from red to blue bands in 1972. The operator shows the later extra blue marking around the headlights in the section beginning in 1988. [Tokyo transport bureau, 三田線 gallery](https://www.kotsu.metro.tokyo.jp/pickup_information/gallery/subway.html) | The side band reflects the earlier blue scheme. The cab, lamps and trim are original designs. |

These sources cover rolling stock. The station still needs a dated plan and matching photographs of the 1980 transfer passages to establish the exact finishes and sight lines.

## October in the carriages

On Chiyoda, face down the aisle with the jazz poster in front of you. The map reader and her neighbour sit on the left. On Mita a newspaper reader sits on the right. These views use matching camera positions for each version. They are staged comparisons of the game in October 1980. The people and adverts are fictional.

The first carriage used to repeat its framed inn advert throughout the train. Four more [illustrations](../Assets/Resources/Showa/CarriagePrint.png) join it in 0.8.0. Look for the brass trumpet, persimmons, lighthouse or camera. The wall frames stay in the shared carriage mesh. Each coach carries the printed inserts with its [luggage](../Assets/Scripts/Tokyo/CarriageRack.cs), so the displays follow the car around bends. The full sheet uses the original material and texture slot. Several smaller adverts between the straps still repeat.

The [seating plan](../Assets/Scripts/Tokyo/TokyoPassengers.cs) controls both the figures and the offer to sit. It uses line, coach and seat number, independent of the direction of travel. Some passengers glance along the aisle and others lower their heads. Reading the paper or map takes precedence. The contact shadow follows the different position of each heel. The six passenger models still recur.

In the [comparison gallery](../README.md) on the development Mac, open `Builds/AutumnTest/Review.html#platforms` and use the divider. The interior pairs compare 0.7.9 to 0.8.0. Run this command from the repository root to check the two regions in each aisle.

```sh
python3 -B Tools/platform_pixels.py --aisles Builds/AutumnTest/Interior Builds/AutumnTest/Saloon
```

| Aisle | Hanging advert area changed | Bench area changed |
| --- | ---: | ---: |
| Marunouchi | 76.3% | 54.1% |
| Tōzai | 56.3% | 49.5% |
| Chiyoda | 56.0% | 35.0% |
| Mita | 55.8% | 49.7% |

The two boxes cover separate parts of each 1920 × 1080 image. A change of two levels in any RGB channel counts. The [checker](../Tools/platform_pixels.py) verifies camera records and frame hashes before the comparison. The percentages establish a visible change in both regions. Inspect hands, shoes, posture, repeated faces and available seats separately in motion.

## Holding a strap in 0.8.1

Set **Settings → Graphics → Station crowds** to **Busy** and board a middle car. On Mita, watch the man facing you as the train starts. On Chiyoda, look past the map reader to the raised right hand across the aisle. The passenger keeps both feet on the floor while the elbow bends and the fingers follow the loop. Moving close to the passenger clears space for you to walk or sit. **Off** removes standing passengers and leaves the seats as they were.

The [arm](../Assets/Scripts/Commuter.cs) follows the same pitch and roll as the [straps](../Assets/Scripts/Tokyo/ShowaTrain.cs) on the moving train. The [curled hand](../Assets/Scripts/PassengerTailor.cs) grips the tube at the bottom of the hoop. Only background passengers use this pose and the [six additional faces](Passengers.md#background-passenger-texture-prompt). The six playable profiles and existing saves are unchanged.

The four aisle views use the same camera positions and angles as 0.8.0, with the doors open at Ōtemachi and the clock stopped. The first-person captures use Metal, Ultra, 1920 × 1080 and a 66° field of view. In `Builds/GripTest/Verification/Aisles.json`, each percentage counts pixels that changed by at least two levels in any RGB channel between 0.8.0 and 0.8.1.

| Aisle | Lower edge of strap row | Passenger area |
| --- | ---: | ---: |
| Marunouchi | 9.7% | 47.5% |
| Tōzai | 9.7% | 17.0% |
| Chiyoda | 11.7% | 45.0% |
| Mita | 14.1% | 40.2% |

The stills show where the view changed. To repeat that comparison with the saved frames, run the first command. To check the grip during acceleration and braking, use the second command on a Mac with Unity, FFmpeg with libx264 and a fresh capture directory.

```sh
python3 -B Tools/platform_pixels.py --straps Builds/GripTest/Interior Builds/GripTest/Saloon
python3 -B Tools/check_platforms.py --straps /path/to/ffmpeg --captures Builds/StrapStudy
```

The [motion check](Passengers.md#motion-check) passed all 480 frames of `Builds/GripTest/Straps/Straps.mp4`. The largest distance from the palm reference point to the calculated tube centre was 0.0004 mm during the Mita departure and 0.0002 mm during the Chiyoda approach. Both were below the 1 mm limit. Inspect the fingertips and cuff separately in the 16-second silent recording.

### Do passengers touch the rails?

[Both reviewers of 0.8.0](Commercial.md#independent-reviews-of-080) saw possible overlaps in the aisle pictures. The seats are close together in perspective. The 0.8.1 [editor check](../Tools/SeatClearance.cs) measured seated passengers and their handheld papers along the length of the train. It excluded standing passengers and floor shadows. Each of 90 occupied seats was sampled at eight times, 1.75 seconds apart. The ranges include all eight poses and allow for the thickness of the partition rail.

| Line | Seats | Smallest gap to partition rail | Smallest gap between riders on the same side |
| --- | ---: | ---: | ---: |
| Marunouchi | 18 | 142.6 cm | 23.3 cm |
| Tōzai | 24 | 17.4 cm | 20.4 cm |
| Chiyoda | 30 | 18.2 cm | 21.5 cm |
| Mita | 18 | 17.2 cm | 238.8 cm |

No measured meshes crossed. The Mita riders in this layout sit on separate benches. These are gaps along one axis before shader effects. The check cannot tell whether the composition looks convincing or what happens between poses. Try moving sideways beside the reader in the Tōzai shot to check the apparent overlap with the foreground post.

To repeat, put a copy of `Tools/SeatClearance.cs` in `Assets/Scripts/Tokyo/` in an isolated project copy. Run Unity with `-batchmode -nographics -noaudio -nsj-offline -quit -projectPath /path/to/copy -executeMethod Shiosai.SeatClearance.Measure -logFile /path/to/check.log`. Compare the lines beginning with `[Clearance]` with `Builds/GripTest/Verification/SeatClearance.log`. Review the rail dimensions again if the carriage construction changes.

## Four ways to recognise your train

On Chiyoda, look through the open gangways at the wood-grain panels on the far wall. Both the uninterrupted view and the use of wood-grain laminates are recorded in the [Metro Archive’s 1971 description of the 6000 series](https://metroarchive.jp/pic_year/year1970/6000%E7%B3%BB%E8%BB%8A%E4%B8%A1%E3%81%AE%E5%86%85%E9%83%A8.html). The game generates its own vertical grain in the material. The shade of the wood, the wine-red fabric and the raised end grips are interpretations.

![A standing passenger holds a strap across from the map reader in the Chiyoda car](ChiyodaAisle.png)

Marunouchi has ceiling fans above red benches and three doorways on a side. Tōzai keeps blue seats, grey-brown vinyl and a low partition. Mita uses green upholstery, pale panels and two narrow rails above the seat ends. These combinations help identify a line during a transfer. They do not establish the 1980 upholstery colours. Each train carries its own wall and seat colours even when two services share a platform.

![A passenger facing the camera holds a strap beside the green Mita benches](MitaAisle.png)

The [passenger pool](../Assets/Scripts/Tokyo/TokyoPassengers.cs) reuses up to sixteen seated passengers and four standing passengers over four visible cars. Clothing follows the line, coach number and seat. At Akasaka-mitsuke the train across the platform uses the same seating rule. Returning to a car restores its occupants. A guide and an evening paper can appear in different seats from one coach to the next. Faces, poses and the four overhead advertisements still repeat.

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

Open `Builds/GripTest/Motion/Otemachi.mp4` on the development Mac. The 26-second silent study has four shots in the offline 0.8.1 Mac player. Descend the Tōzai stairs, look along the Chiyoda and Mita trains, then board the Marunouchi train. The cuts change lines. To walk the actual connections, follow the [continuous route](Otemachi.md#walk-the-interchange).

To record a new study on Mac with Unity and an FFmpeg binary that includes libx264, run the command below from the project root. Supply the executable path and choose a new output folder. Capture advances the simulation in fixed 1/30 second steps. Use the [separate frame samples](Otemachi.md#compare-the-four-platforms) to evaluate performance.

```sh
python3 -B Tools/check_platforms.py --reel /path/to/ffmpeg --captures Builds/WindowStudy
```

## Repeat the comparison

On the development Mac, open `Builds/GripTest/Review.html#platforms`. Use the divider to compare the two versions. **M**, **T**, **C** and **I** identify Marunouchi, Tōzai, Chiyoda and Mita. **0** faces the window and **1** looks along the train. Marunouchi has the train on the right in the lengthwise view.

The [camera probe](../Tools/PlatformProbe.cs) ran against 0.7.8 and 0.8.1 at 1920 × 1080 on Metal with Ultra selected, a 58° field of view, platform crowds off, open doors and a stopped simulation. It checks that the camera stands clear of obstacles. All eight pairs have matching camera records.

For a fresh comparison, start at the project root on a Mac with the matching Unity editor. The second archive supplies capture tools compatible with the 0.7.8 code and the same exterior camera positions as 0.8.1. Each test player runs offline with audio disabled. The temporary folder keeps the images for inspection.

```sh
set -eu
work=$(mktemp -d)
mkdir "$work/previous"
git archive 458c34a3e49eeddd2799043684d0e0b77d5815d0 | tar -xf - -C "$work/previous"
git archive e72789657c21a1020fa0d1555322988b8438331f -- Tools/PlatformProbe.cs Tools/check_platforms.py | tar -xf - -C "$work/previous"
python3 -B "$work/previous/Tools/check_platforms.py" --livery --captures "$work/before"
python3 -B Tools/check_platforms.py --livery --captures "$work/after"
python3 -B Tools/platform_pixels.py --livery "$work/before" "$work/after"
printf 'Screenshots saved in %s\n' "$work"
```

To check the saved images without launching either player, run this command in the original development checkout.

```sh
python3 -B Tools/platform_pixels.py --livery Builds/GripTest/Before Builds/GripTest/Body
```

The [comparison tool](../Tools/platform_pixels.py) verifies the image hashes, view names, camera records and render settings. It checks a fixed region on each car. A pixel counts as changed when at least one of its RGB channels differs by two or more levels. In `Builds/GripTest/Verification/Livery.json`, the share of changed pixels ranged from 86.0% in C1 to 98.9% in M0. This measures visible differences across versions. It cannot measure realism, frame rate or player preference.

The same report samples four small patches of metal near the tops of the windows. It counts adjacent horizontal pixel pairs that differ by at least five brightness levels on a 0–255 scale, using 20% red, 70% green and 10% blue. In 0.7.7 the counts were 1,070 on Marunouchi, 663 on Tōzai, 1,044 on Chiyoda and 980 on Mita. All four fell to zero in 0.7.8. The corresponding counts in 0.8.1 are 0, 1, 3 and 3. This checks the particular areas where the broken highlight had appeared. Inspect the rest of the frame for lost texture.

In **T0**, look at the traveller reflected over the blue seats. The material now preserves more of the coat and limits glare from the cuffs. The report compares the mean RGB values of two 30 × 75 pixel rectangles, one over the reflected sleeve and one over the adjacent bench. The distance between those colours increased from 8.10 to 14.76 on the stored RGB scale. Other changes in the scene can affect that difference. Watch the figure in motion before choosing store images.

Use the separate [interior comparison](Bench.md) for seats and flooring. The earlier [platform comparison](PlatformEdge.md) covers the track edge and overhead fittings.
