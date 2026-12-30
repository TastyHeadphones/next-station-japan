# A seat beside the door

At Ōtemachi, board a Marunouchi train and step away from the doorway. Face the nearest red bench. Hold **Z**, the right mouse button or the left trigger to look closely at the fabric where it curves around the front edge. Release, face a free place and press **E** or **A** when **Take a seat** appears. Press again to stand.

## The same bench in two builds

**0.7.3** · Look at the bright floor, the shadow along the cream partition and the block at the base of the pole.

![Earlier carriage with bright reflections and a square support under the bench partition](BenchBefore.png)

**Bench finish introduced in 0.7.4** · Light from the ceiling leaves softer streaks on the worn vinyl. The pole picks up bands of light and ends in a tapered socket beside a brushed metal strip. The partition has a lighter edge.

![Revised steel pole, cream partition, rounded red seats and worn floor beside the doorway](Bench.png)

The [carriage model](../Assets/Scripts/Tokyo/ShowaTrain.cs) keeps the seat height and aisle clearance. The [material](../Assets/Resources/Showa/Materials.shader) uses fine wear on the vinyl at every preset. High and Ultra previously added a metal tread pattern to this surface. At these settings, check the softer reflections and the short stitches along the upholstery seams. The colours and fittings are artistic choices for the fictional fleet. The [period references](Carriages.md#what-the-references-establish) leave the exact trim of individual cars in October 1980 uncertain.

## Sit together

Follow the [companion steps](Companions.md#find-each-other) and board the same Tokyo car. Have one person sit first. If **Seat beside your friend** appears, walk along the aisle and face the suggested place. Look for the small green triangle over the cushion. Press **E** or **A** when the action reads **Sit together**. Check for **Sitting together** on both screens. The suggestion leaves the place open to other riders. Try a [portrait together](Postcards.md#two-riders-in-one-frame) before standing up.

![Green benches and seated passengers on both sides of the Mita aisle at Ōtemachi](MitaAisle.png)

## Reproduce the eight views

On a Mac desktop with the [project’s Unity version](../ProjectSettings/ProjectVersion.txt) installed, run the first command from the 0.7.3 project root and the remaining commands from 0.7.4. Choose two new output directories.

```sh
python3 -B Tools/check_platforms.py --saloon --captures /tmp/nsj-bench-073
python3 -B Tools/check_platforms.py --saloon --captures /tmp/nsj-bench-074
python3 -B Tools/platform_pixels.py /tmp/nsj-bench-073 /tmp/nsj-bench-074
```

The [probe](../Tools/PlatformProbe.cs) boards each train in a temporary silent, offline Mac player. It freezes the clock with the doors open, hides the HUD and captures first-person views on Metal at Ultra, 1920 × 1080 and 66°. Frame **0** looks along the aisle. Frame **1** moves 1.55 m along it and looks down at the bench.

| Line | Files | What to look for |
| --- | --- | --- |
| Marunouchi | `M0.png`, `M1.png` | Red upholstery, three doors per side, close view to the left |
| Tōzai | `T0.png`, `T1.png` | Blue upholstery and a low end panel |
| Chiyoda | `C0.png`, `C1.png` | Wine-red upholstery and wood-grain panels |
| Mita | `I0.png`, `I1.png` | Green upholstery and two horizontal rails |

Compare matching filenames across versions. The original sets in `Builds/PortraitTest/Earlier` and `Builds/PortraitTest/Saloon` have identical camera records in `report.json`. Each report lists SHA-256 hashes for its eight PNGs. Check seating and prompts during play separately. These stills hide the interface.

In the eight matched floor samples, the 95th percentile of brightness fell from 159–169 to 109–116 on a 0–255 scale. These values describe the captured pixels. The floor became darker overall as well. Check visibility in motion on a real display. The [comparison tool](../Tools/platform_pixels.py) reports changed pixels and nearest-rank percentiles using 20% red, 70% green and 10% blue. See `Builds/PortraitTest/Verification/CarriagePixels.json`. The separate analysis in `Coach.json` reproduced all 48 percentile values and sampled panel shadows and rail contrast.

## Repeat the comparison in 0.8.7

For the 0.8.7 gallery, compare the 0.8.6 aisle views in `Builds/ThresholdTest/Interior` with the new captures in `Builds/ThresholdTest/Saloon`. Look at the space between standing passengers and seated knees from both sides of the aisle in play. A still can hide the distance between them.

For the longer comparison against the original floor, use the 0.7.3 reference in `Builds/ThresholdTest/Earlier`. Match the eight camera records in both reports before comparing the pixels. Check the output below against `Builds/ThresholdTest/Verification/CarriagePixels.json` and the 48 floor percentiles in `Coach.json`.

The previous floor comparison under `Builds/LumenTest` covers 0.7.3 and 0.8.2. The 0.7.5 and 0.7.6 carriage repeats are under `Builds/StampTest` and `Builds/DetailTest` respectively. In `Builds/LumenTest`, the separate `Before` and `Body` folders use the same filenames for exterior views of the trains in 0.7.8 and 0.8.2.

```sh
python3 -B Tools/platform_pixels.py Builds/ThresholdTest/Earlier Builds/ThresholdTest/Saloon
```
