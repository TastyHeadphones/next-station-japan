# Dry and wet platforms in 0.7.2

Look between the columns and the yellow Chūō–Sōbu local at 水道橋 Suidōbashi. Both images show the same dry platform from the same position at 1920 × 1080 on Metal, using the Ultra preset (`Detail3`).

**0.7.2** • The sunlit strip follows the canopy edge. You can see the aggregate and slab joints in the shade.

![Matte concrete beside the open train doors at Suidōbashi](Paving.png)

**0.7.1** • Long white reflections from the roof lights ran across the dry floor.

![The same view with the roof lights and yellow train reflected in the paving](PavingBefore.png)

## What changes with the weather

The [platforms](../Assets/Scripts/Tokyo/TokyoPlatform.cs) use concrete outdoors and retain terrazzo underground. The [shader](../Assets/Resources/Showa/Materials.shader) combines 1.2 × 1.8 m slab joints with colour, surface relief, occlusion and roughness from Poly Haven’s [Concrete Floor](https://polyhaven.com/a/concrete_floor) scan, released under [CC0](https://polyhaven.com/license). The slab dimensions, tint and wear are artistic estimates for 1980.

Rain darkens exposed concrete. Low spots catch soft reflections, with less wetting beneath the canopy. Snow lightens exposed patches and suppresses the reflective film. These patterns approximate exposure without simulating drainage or accumulation.

The [reflection camera](../Assets/Scripts/Tokyo/TokyoJourney.cs) skips dry and snowy outdoor decks. With reflections enabled, the Kanda River takes priority when visible. Polished underground floors can still reflect the station lights.

## Check the captures

From the project root on a Mac desktop with the project’s Unity version installed, choose a new output directory.

```sh
python3 -B Tools/check_paving.py --captures /tmp/nsj-paving-072
```

The [runner](../Tools/check_paving.py) builds a temporary offline player with audio disabled. The [probe](../Tools/PlatformPavingProbe.cs) pauses the simulation, hides the HUD and captures 16 PNG views and three JPEGs. The runner checks the reflection camera and writes camera settings, hashes and measurements to `report.json`. Compare `DryEnd`, `RainEnd` and `SnowEnd` at the exposed end of the platform.

The separate comparison in `Builds/HonedTest/Verification/Paving.json` measures the mean absolute difference per RGB channel in matching crops on a 0–255 scale.

| Comparison | Difference |
| --- | ---: |
| Dry Suidōbashi, 0.7.1 to 0.7.2 | 19.346 |
| Rain at the platform end, 0.7.1 to 0.7.2 | 7.189 |
| Underground at Ōtemachi, 0.7.1 to 0.7.2 | 0.186 |
| Dry floor with reflections on versus off, 0.7.1 | 6.846 |
| Dry floor with reflections on versus off, 0.7.2 | 0.000 |

The zero applies to the sampled floor area. The 0.7.2 run in `Builds/HonedTest/Paving/report.json` also measured **44.789** for dry versus rain and **12.699** for dry versus snow in the exposed area. Weather changes the lighting too. These measurements check rendering behaviour and cannot establish historical accuracy or frame rate.
