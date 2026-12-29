# A seat beside the door

At Ōtemachi, board a Marunouchi train and step away from the doorway. Face the nearest red bench. Hold **Z**, the right mouse button or the left trigger to look closely at the fabric where it curves around the front edge. Release, face a free place and press **E** or **A** when **Take a seat** appears. Press again to stand.

## The same bench in two builds

**0.7.2** · Follow the straight piping to the end panel beside the open door.

![The earlier red Marunouchi bench with raised strips across the cushion and back](BenchBefore.png)

**0.7.3** · Look for seams that follow the rounded cushion and backrest. A dark gasket, steel rim and small fasteners frame the cream end panel.

![The same bench and doorway with a rounded front edge, softer seams and a metal fitting on the pole](Bench.png)

The [carriage model](../Assets/Scripts/Tokyo/ShowaTrain.cs) keeps the seat height and aisle clearance. The [material](../Assets/Resources/Showa/Materials.shader) wraps the weave over the curve. At High or Ultra, look for short stitches beside the seams and a soft highlight along the fabric. The colours, upholstery and fittings are artistic choices for the fictional fleet. The [period references](Carriages.md#what-the-references-establish) leave the exact trim of individual cars in October 1980 uncertain.

## Sit together

Follow the [companion steps](Companions.md#find-each-other) and board the same Tokyo car. Have one person sit first. If **Seat beside your friend** appears, walk along the aisle and face the suggested place. Look for the small green triangle over the cushion. Press **E** or **A** when the action reads **Sit together**. Check for **Sitting together** on both screens. The suggestion leaves the place open to other riders.

![Blue benches and seated passengers on both sides of the Mita aisle at Ōtemachi](MitaAisle.png)

## Reproduce the eight views

On a Mac desktop with the [project’s Unity version](../ProjectSettings/ProjectVersion.txt) installed, run the first command from the 0.7.2 project root and the second from 0.7.3. Choose two new output directories.

```sh
python3 -B Tools/check_platforms.py --saloon --captures /tmp/nsj-bench-072
python3 -B Tools/check_platforms.py --saloon --captures /tmp/nsj-bench-073
```

The [probe](../Tools/PlatformProbe.cs) boards each train in a temporary silent, offline Mac player. It freezes the clock with the doors open, hides the HUD and captures first-person views on Metal at Ultra, 1920 × 1080 and 66°. Frame **0** looks along the aisle. Frame **1** moves 1.55 m along it and looks down at the bench.

| Line | Files | What to look for |
| --- | --- | --- |
| Marunouchi | `M0.png`, `M1.png` | Red upholstery, three doors per side, close view to the left |
| Tōzai, Chiyoda, Mita | `T0.png`, `T1.png`, `C0.png`, `C1.png`, `I0.png`, `I1.png` | Blue upholstery, four doors per side, close view to the right |

Compare matching filenames across versions. The local sets in `Builds/BenchTest/Earlier` and `Builds/BenchTest/Saloon` have identical camera records in `report.json`. Each report lists SHA-256 hashes for its eight PNGs. Check seating and prompts during play separately. These stills hide the interface.
