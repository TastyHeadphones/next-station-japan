# Train finishes at Ōtemachi

Stand beside an open door on the Marunouchi platform and look along the windows. A folded metal lip catches a thin line of light. Above the window, the fluorescent reflection changes shape as you walk. Follow the Tōzai signs and look below the blue stripe on the next train. The lower panels have a shallow horizontal rib.

![Marunouchi train with cream bands, window sills and ceiling lights reflected in the red paint](Enamel.png)

![Tōzai window bay and pressed lower panel next to an open door](Alloy.png)

The trains and finishes are original interpretations for the game. The Mac player views above show the two window angles used in the comparisons below. They do not establish the precise materials, colours or weathering of a particular car in October 1980. See [the station references and uncertainties](Otemachi.md).

## Passengers through the glass in 0.8.7

In the Tōzai exterior view (**T0**), look just left of the window post. The seated passenger’s striped jacket now has a small diagonal seam below the shoulder. The faint sleeve reflected over the blue seat farther left looks very similar in both versions. The distance between the average RGB colours of the sleeve and bench samples changed from 7.809 to 7.870.

Inside the Mita train (**I0**), follow the standing man’s raised arm from the strap down to his jacket. The fold under the arm is shallower. A join is still visible above the elbow. Compare it with the [passing commuters](Passengers.md#passing-commuters-in-087) and check that the sleeve stays clear of the torso throughout a turn.

The 0.8.6 and 0.8.7 camera records match on Metal at 1920 × 1080, Ultra, with open doors and the simulation stopped. The exterior views use 58° with platform crowds off. The aisle views use 66°. The table gives the share of each fixed rectangle that changed by at least two levels in any RGB channel. The first two columns include the car body and reflections. The last two include seats, straps and other passengers. These broad samples cannot isolate the jacket or measure the fit of a sleeve.

| Line | Facing the window | Along the car | Lower edge of strap row | Passenger area |
| --- | ---: | ---: | ---: | ---: |
| Marunouchi | 19.2% | 20.2% | 8.1% | 22.8% |
| Tōzai | 23.0% | 23.6% | 8.3% | 13.7% |
| Chiyoda | 23.3% | 21.9% | 9.4% | 22.6% |
| Mita | 23.2% | 21.8% | 9.6% | 22.9% |

Run these checks from the project root against the saved captures. The exterior check samples both views on each line. The interior check measures the four views down the aisle.

```sh
python3 -B Tools/platform_pixels.py --livery Builds/MitaTest/Body Builds/ThresholdTest/Body
python3 -B Tools/platform_pixels.py --straps Builds/MitaTest/Saloon Builds/ThresholdTest/Saloon
```

## Passengers through the glass in 0.8.6

Open `Builds/MitaTest/Review.html#platforms` on the development Mac. Start with **Passengers** to inspect the [fringe, eyes and lower lip](Passengers.md#passing-commuters-in-086). Switch to **Exterior** and look along the Mita train (**I1**). Follow the ceiling lamps across a window and down to their reflection on the platform. Try **Cabin** to see the people under the carriage lights.

The 0.8.5 and 0.8.6 camera records match. The exterior views use a 58° field of view with platform crowds off. The interior views use 66°. Both show open doors with the simulation stopped at 1920 × 1080 on Metal, Ultra settings. The first two columns below cover fixed areas of the car side. The other two cover parts of the four aisle views. A pixel counts when at least one RGB channel changes by two or more levels.

| Line | Facing the window | Along the car | Lower edge of strap row | Passenger area |
| --- | ---: | ---: | ---: | ---: |
| Marunouchi | 20.1% | 21.5% | 8.5% | 22.0% |
| Tōzai | 23.5% | 29.2% | 8.6% | 12.8% |
| Chiyoda | 23.4% | 30.0% | 9.2% | 19.8% |
| Mita | 25.4% | 39.2% | 13.4% | 19.4% |

In the Tōzai **T0** view, the distance between the average RGB colours in two 30 × 75 pixel samples of the reflected sleeve and blue seat rose from 6.256 to 7.809. The sleeve stands out more at that spot. Walk beside the door to check whether the reflection can be mistaken for someone inside. The larger regions in the table include bodywork, people and their surroundings, so the counts cannot isolate a change to the glass.

### How much light returns from the floor?

Stand on the platform, select **High** in **Settings → Graphics**, then change only **Reflections** to Off. The [terrazzo material](../Assets/Resources/Showa/Materials.shader) breaks up the reflected strips of ceiling light with patches of worn wax. At High and Ultra surface detail, the fine scuffs stay fixed on the slabs as you turn. The large white streaks should soften while the doorway and lamps are still visible with reflections on.

The [floor check](../Tools/check_polish.py) compares High with the same settings minus reflections **within each release**. Each number below is the average absolute difference per RGB channel in a strip of platform, on a 0–255 scale. The last column counts the share of pixels in that strip that still changed by two or more levels in any channel in 0.8.6.

| Platform | 0.8.5 | 0.8.6 | Reduction in response | Pixels responding in 0.8.6 |
| --- | ---: | ---: | ---: | ---: |
| Marunouchi | 7.772 | 6.428 | 17.3% | 85.8% |
| Tōzai | 8.654 | 7.094 | 18.0% | 87.7% |
| Chiyoda | 6.477 | 5.226 | 19.3% | 94.3% |
| Mita | 6.308 | 4.888 | 22.5% | 79.1% |

The four preset cameras stayed in place. The [Mita island](../Assets/Scripts/Tokyo/OtemachiPlan.cs) changed from 9.5 × 170 m to 9 × 165 m, so even the same camera can see different scenery. See the [station record](Otemachi.md) for historical limits. The measurements describe the response of those screen areas to the switch. They cannot establish a physical reflectance value or the condition of the floor in 1980.

To reproduce `Windows.json`, `Aisles.json` and `Polish.json` in `Builds/MitaTest/Verification`, run these commands from the project root. They read saved images and print JSON. The last command validates both sets of 28 preset captures, including the separate Low and Balanced surface detail pair with reflections disabled.

```sh
python3 -B Tools/platform_pixels.py --livery Builds/MitaTest/Previous Builds/MitaTest/Body
python3 -B Tools/platform_pixels.py --straps Builds/MitaTest/Interior Builds/MitaTest/Saloon
python3 -B Tools/check_polish.py Builds/TailorTest/Presets Builds/MitaTest/Presets
```

## Passengers through the glass in 0.8.5

Open `Builds/TailorTest/Review.html#platforms` on the development Mac. Choose **Passengers** and look at the [new haircuts and clothing](Passengers.md#passing-commuters-in-085) up close. Switch to **Exterior** for the same line. In **T0**, look for a faint sleeve over the blue seat. Switch to **Cabin** and follow the nearest passenger’s jacket from the collar to the shoulder. Compare the scarf on Chiyoda with the jacket on Mita.

The carriage finishes carry over from 0.8.4. The eight exterior pairs and eight interior pairs provide a second view of the people under carriage lighting and behind glass. Only the four aisle views have strap and passenger samples. All use fixed cameras with the train stopped, doors open, Ultra settings and Metal at 1920 × 1080. The exterior view uses a 58° field of view and platform crowds off. The interior view uses 66°.

| Line | Facing the window | Along the car | Lower edge of strap row | Passenger area |
| --- | ---: | ---: | ---: | ---: |
| Marunouchi | 19.6% | 20.5% | 9.4% | 21.5% |
| Tōzai | 23.9% | 23.6% | 9.0% | 14.3% |
| Chiyoda | 23.7% | 21.9% | 9.5% | 23.2% |
| Mita | 23.7% | 21.7% | 11.8% | 20.6% |

Each percentage counts pixels in a fixed rectangle that changed by at least two levels in one or more RGB channels. The first two columns come from `Builds/TailorTest/Verification/Windows.json`, the last two from `Aisles.json`. In **T0**, the distance between mean RGB colours in the two 30 × 75 pixel sleeve and seat samples rose from 6.121 to 6.256. The exterior rectangles also include paint and metal. Small colour changes, reflections and the people inside can all affect the counts. A moving view is needed to judge whether the reflected sleeve reads as a reflection.

To repeat the 0.8.4 to 0.8.5 comparison from saved frames, run the following commands at the project root.

```sh
python3 -B Tools/platform_pixels.py --livery Builds/TailorTest/Previous Builds/TailorTest/Body
python3 -B Tools/platform_pixels.py --straps Builds/TailorTest/Interior Builds/TailorTest/Saloon
```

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

In the 0.8.1 captures, **Settings → Graphics → Station crowds** was set to **Busy**. On Mita, a man faced the camera as the train started. On Chiyoda, a raised right hand was visible across the aisle from the map reader. The passenger kept both feet on the floor while the elbow bent and the fingers followed the loop. Moving close to the passenger clears space for you to walk or sit. **Off** removes standing passengers and leaves the seats as they were.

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

Repeating the check in 0.8.2 gave the same gaps. No measured meshes crossed. The Mita riders in this layout sit on separate benches. These are gaps along one axis before shader effects. The check cannot tell whether the composition looks convincing or what happens between poses. Try moving sideways beside the reader in the Tōzai shot to check the apparent overlap with the foreground post.

In 0.8.3 the smallest rail gap measured 143.3 cm on Marunouchi and 16.1 cm on Chiyoda. The closest pair on the same side on Marunouchi sat 26.2 cm apart. The other gaps matched the table to the nearest millimetre.

To repeat, put a copy of `Tools/SeatClearance.cs` in `Assets/Scripts/Tokyo/` in an isolated project copy. Run Unity with `-batchmode -nographics -noaudio -nsj-offline -quit -projectPath /path/to/copy -executeMethod Shiosai.SeatClearance.Measure -logFile /path/to/check.log`. Compare the lines beginning with `[Clearance]` with `Builds/VistaTest/Verification/SeatClearance.log`. Review the rail dimensions again if the carriage construction changes.

## Carriage light and glass in 0.8.2

Face the Tōzai window beside the open door. In [the view above](Alloy.png), look for the faint reflection over the blue bench, just left of the grey-haired passenger. Turn to look down track 3. As the viewing angle becomes more oblique, the [glass](../Assets/Resources/Showa/Glazing.shader) reflects a larger share of the platform light. A weaker, slightly displaced image comes from the second surface of the pane. Looking almost parallel to the car fades out the [reflection camera](../Assets/Scripts/Tokyo/SaloonReflection.cs) to avoid an abrupt cut.

The [0.8.1 reviewers](Commercial.md#independent-reviews-of-081) questioned a figure that looked transparent. In the nearly head-on **T0** view, the distance between the average RGB colours of the reflected sleeve and the adjacent blue bench fell from **14.76 to 6.18** in 0.8.2. The two samples each cover 30 × 75 pixels. This means less contrast at that spot. It leaves open whether a moving observer can distinguish a reflection from a person inside. Compare **T1** and walk along the windows to judge the effect from other angles.

Inside, set **Surface detail** to High or Ultra. The [passenger lighting](../Assets/Resources/Showa/Passenger.shader) follows both rows of ceiling tubes, with soft light from the opposite wall and cooler daylight on outdoor sections. [Contact shadows](../Assets/Resources/Showa/Footfall.shader) darken the floor beneath each heel and toe. Watch the [standing passengers](Passengers.md#holding-a-strap-in-082) shift their weight beside occupied benches. Compare the space around the shoes and the light on the sleeves as the car accelerates.

### What changed in the captures

The development Mac stores the reports under `Builds/LumenTest/Verification`. **Windows.json** compares eight exterior views from 0.8.1 and 0.8.2. **Aisles.json** compares the same releases inside the four cars. Each cell gives the percentage of pixels that changed by at least two levels in any RGB channel. The exterior rectangles cover the car body. Only **T0** has the separate glass samples described above.

| Line | Exterior facing the window | Exterior looking along the car | Lower edge of strap row | Passenger area |
| --- | ---: | ---: | ---: | ---: |
| Marunouchi | 19.2% | 21.2% | 12.1% | 53.7% |
| Tōzai | 24.0% | 28.8% | 12.0% | 31.4% |
| Chiyoda | 23.7% | 27.6% | 12.9% | 59.4% |
| Mita | 23.7% | 27.6% | 20.4% | 64.4% |

These are matched, stationary 1920 × 1080 Metal captures at Ultra, with a 58° field of view outside and 66° inside. Passenger positions, clothing, shadows and lighting can all change the same pixels. The percentages cannot isolate the effect of lighting or establish a preference for either version.

**Coach.json** uses an earlier baseline, 0.7.3. Across eight interior views the 95th percentile of floor brightness fell from 159.0–168.6 to 99.6–116.5 on a 0–255 scale. In the four bench views, the brightness difference between wall strips close to and above the backrest fell from 56.42–58.20 to 10.35–10.90. The median spread between the 90th and 10th percentiles across the handrail rose from 3.7–3.9 to 83.0–85.1. These small, fixed areas include changes made over several releases. They do not measure shoe contact directly.

To repeat the comparisons from saved images, run the commands in order from the project root. The first uses the 0.8.1 exterior in `GripTest/Body`. The second uses the 0.8.1 interior in `LumenTest/Interior`. The last reproduces the [floor measurements](Bench.md) for comparison with `Coach.json`. The extra wall and rail checks are recorded separately in that report.

```sh
python3 -B Tools/platform_pixels.py --livery Builds/GripTest/Body Builds/LumenTest/Body
python3 -B Tools/platform_pixels.py --straps Builds/LumenTest/Interior Builds/LumenTest/Saloon
python3 -B Tools/platform_pixels.py Builds/LumenTest/Earlier Builds/LumenTest/Saloon
```

## Window reflections in 0.8.3

In the [Marunouchi view along the car](Enamel.png) (**M1**), look above the crossbar of the nearest window on the right. A pale band and a dark red patch near the left edge of the pane stand out more clearly than in 0.8.2. You can still see the hanging rings, the cream doors opposite and the red bench. The [glass shader](../Assets/Resources/Showa/Glazing.shader) gives both the platform lights and darker silhouettes more weight as you turn to look along the train.

The [Tōzai view straight through the window](Alloy.png) (**T0**) looks much the same in both releases. A faint warm reflection lies over the blue bench to the left of the grey-haired passenger. The distance between the two 30 × 75 pixel colour samples on the reflected sleeve and the bench changed from **6.176 to 6.226**. That small change tells us little about reflections seen at an angle. Walk past the open door and watch the same pane as you turn.

On the development Mac, `Builds/VistaTest/Verification/Windows.json` compares eight exterior views from 0.8.2 and 0.8.3. `Aisles.json` covers four interior views. The cameras match across releases, with open doors, a stopped simulation and Ultra settings at 1920 × 1080 on Metal. The field of view is 58° outside and 66° inside.

| Line | Facing the window | Looking along the car | Lower edge of strap row | Passenger area |
| --- | ---: | ---: | ---: | ---: |
| Marunouchi | 19.3% | 20.6% | 12.5% | 35.4% |
| Tōzai | 23.4% | 25.4% | 11.7% | 20.1% |
| Chiyoda | 23.4% | 23.7% | 12.9% | 55.9% |
| Mita | 23.2% | 23.8% | 22.0% | 59.7% |

Each percentage counts pixels that changed by at least two levels in any RGB channel. The exterior rectangles include the bodywork. The interior samples include passengers and their surroundings. These figures cannot isolate the glass, measure realism or predict performance.

The separate `Coach.json` comparison starts in **0.7.3**. Across eight views, the 95th percentile of floor brightness fell from 159.0–168.6 to 96.9–116.5 on a 0–255 scale. Across the four bench views, the brightness difference between the wall strips above the seat fell from 56.42–58.20 to 10.10–11.00. The median spread from the 10th to the 90th percentile across the handrail rose from 3.7–3.9 to 83.0–85.1.

To repeat the first two comparisons, use the saved 0.8.2 frames in `Previous` and `Interior`. The third command checks the [floor](Bench.md) against 0.7.3. The wall and rail readings are separate checks in `Coach.json`.

```sh
python3 -B Tools/platform_pixels.py --livery Builds/VistaTest/Previous Builds/VistaTest/Body
python3 -B Tools/platform_pixels.py --straps Builds/VistaTest/Interior Builds/VistaTest/Saloon
python3 -B Tools/platform_pixels.py Builds/VistaTest/Earlier Builds/VistaTest/Saloon
```

## Four ways to recognise your train

On Chiyoda, look through the open gangways at the wood-grain panels on the far wall. Both the uninterrupted view and the use of wood-grain laminates are recorded in the [Metro Archive’s 1971 description of the 6000 series](https://metroarchive.jp/pic_year/year1970/6000%E7%B3%BB%E8%BB%8A%E4%B8%A1%E3%81%AE%E5%86%85%E9%83%A8.html). The game generates its own vertical grain in the material. The shade of the wood, the wine-red fabric and the raised end grips are interpretations.

![A woman in a russet scarf holds a strap on the left of the Chiyoda aisle with a seated reader behind her](ChiyodaAisle.png)

Marunouchi has ceiling fans above red benches and three doorways on a side. Tōzai keeps blue seats, grey-brown vinyl and a low partition. Mita uses green upholstery, pale panels and two narrow rails above the seat ends. These combinations help identify a line during a transfer. They do not establish the 1980 upholstery colours. Each train carries its own wall and seat colours even when two services share a platform.

![A grey-haired man seen from behind beside the green Mita benches partly hides the newspaper reader](MitaAisle.png)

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

For a continuous ride at Ōtemachi, use `Builds/MitaTest/Uncut/Uncut.mp4` on the development Mac. The [79-second silent recording](TozaiWalk.md) includes the descent to track 4, the arrival, the game's boarding transition, a short walk through the car and the departure. Compare the readers at 45 seconds with the earlier takes in `Builds/TailorTest/Uncut/` (0.8.5) and `Builds/GazeTest/Uncut/` (0.8.4).

For the 26-second platform study, open `Builds/MitaTest/Motion/Otemachi.mp4`. The four shots descend the Tōzai stairs, look along the Chiyoda and Mita trains, then board the Marunouchi train. The cuts change lines. To walk the actual connections, follow the [continuous route](Otemachi.md#walk-the-interchange).

Open `Builds/ThresholdTest/Straps/Straps.mp4` to review a Mita departure and a Chiyoda approach. The largest distance between the palm reference point and the target was 0.0002 mm on Mita and 0.0004 mm on Chiyoda over 240 frames each. These match the 0.8.5 readings. Check the [fingers and cuffs](Passengers.md#checking-the-new-poses) by eye. All three 0.8.6 recordings used the Mac player at Ultra on Metal with audio off.

To record a new study on Mac with Unity and an FFmpeg binary that includes libx264, run the command below from the project root. Supply the executable path and choose a new output folder. Capture advances the simulation in fixed 1/30 second steps. Use the [separate frame samples](Otemachi.md#compare-the-four-platforms) to evaluate performance.

```sh
python3 -B Tools/check_platforms.py --reel /path/to/ffmpeg --captures Builds/WindowStudy
```

## Repeat the comparison

On the development Mac, open `Builds/ThresholdTest/Review.html#platforms`. Use the divider to compare 0.8.6 with 0.8.7. **M**, **T**, **C** and **I** identify Marunouchi, Tōzai, Chiyoda and Mita. In the exterior set, **0** faces the window and **1** looks along the train. Marunouchi has the train on the right in the lengthwise view.

### Longer comparison from 0.7.8

The [camera probe](../Tools/PlatformProbe.cs) uses the same exterior settings with the older 0.7.8 player. It checks that the camera stands clear of obstacles. All eight pairs have matching camera records. This comparison uses the `Before` folder in place of `Previous`.

For a fresh comparison, start at the project root on a Mac with the matching Unity editor. The second archive supplies capture tools compatible with the 0.7.8 code and the same exterior camera positions. Each test player runs offline with audio disabled. The temporary folder keeps the images for inspection.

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
python3 -B Tools/platform_pixels.py --livery Builds/MitaTest/Before Builds/MitaTest/Body
```

The [comparison tool](../Tools/platform_pixels.py) verifies the image hashes, view names, camera records and render settings. It checks a fixed region on each car. A pixel counts as changed when at least one of its RGB channels differs by two or more levels. In `Builds/MitaTest/Verification/Livery.json`, the share of changed pixels ranged from 86.0% in T1 to 98.6% in M0. For the earlier comparison through 0.8.5, `Builds/TailorTest/Verification/Livery.json` recorded 85.8% in T1 to 98.7% in M0. Both start in 0.7.8, before several changes to the exterior. They cannot measure realism, frame rate or player preference.

The exterior reports sample four small patches of metal near the tops of the windows. The first four columns below count adjacent horizontal pixel pairs that differ by at least five brightness levels on a 0–255 scale, using 20% red, 70% green and 10% blue. The last column gives the separate RGB distance between the reflected sleeve and blue bench in **T0**.

| Release | Marunouchi M1 | Tōzai T1 | Chiyoda C1 | Mita I1 | Tōzai T0 distance |
| --- | ---: | ---: | ---: | ---: | ---: |
| 0.7.7 | 1,070 | 663 | 1,044 | 980 | — |
| 0.7.8 | 0 | 0 | 0 | 0 | 8.10 |
| 0.8.1 | 0 | 1 | 3 | 3 | 14.76 |
| 0.8.2 | 0 | 1 | 3 | 2 | 6.18 |
| [0.8.3](#window-reflections-in-083) | 0 | 1 | 2 | 2 | 6.23 |
| 0.8.4 | 0 | 0 | 2 | 2 | 6.12 |
| [0.8.5](#passengers-through-the-glass-in-085) | 0 | 1 | 3 | 2 | 6.26 |
| [0.8.6](#passengers-through-the-glass-in-086) | 0 | 1 | 3 | 1 | 7.81 |
| [0.8.7](#passengers-through-the-glass-in-087) | 0 | 1 | 3 | 2 | 7.87 |

The metal samples cover the particular areas where the broken highlight appeared. Inspect the rest of the frame for lost texture and watch the reflected figure in motion before choosing store images.

Use the separate [interior comparison](Bench.md) for seats and flooring. The earlier [platform comparison](PlatformEdge.md) covers the track edge and overhead fittings.
