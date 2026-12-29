# A closer look at Ōtemachi

Open **Settings → Graphics**, choose **High** or **Ultra** and apply. In first person, stand just inside the painted line and look down at an open door. Follow the grooves along the platform, then look up at the pipes beside the lights.

![The Marunouchi train with its doors open at the grooved platform edge](PlatformEdge.png)

The platform has a metal return under the lip. The [mesh](../Assets/Scripts/Tokyo/ShowaMesh.cs) uses a continuous top face for each boarding edge. The [material](../Assets/Resources/Showa/Materials.shader) draws slab joints, grip grooves, weathering and fasteners on that face. Both sides of an island share the same orientation relative to the track. The surface stops at the platform boundary, with no change to the walkable area or door positions.

![Ceiling trim, pipes and vent supports over track 3 toward Nishi-funabashi](PlatformCeiling.png)

The [platform builder](../Assets/Scripts/Tokyo/OtemachiStructure.cs) fits vents, conduit brackets and column collars to each platform. Ceiling shadows follow the fittings. Small perforations fade as they become too fine to resolve. Look for shimmer, especially along the light fittings as you walk toward track 3. Compare Low and Ultra on your intended display.

**Evidence and limits.** See the [historical sources and route notes](Otemachi.md). The Metro Archive dates its [Tōzai platform construction photo](https://metroarchive.jp/pic_year/year1960/開通間近の大手町駅.html) to 1966. It shows a row of cylindrical columns and a long run of lighting before opening. The platform edge, fittings, spacing, colours and wear in 1980 are artistic estimates. The two images above are native Unity captures. They cannot establish the exact finish of the platforms in October 1980. The still camera also hides problems that might appear in motion.

## Compare 0.7.5 and 0.7.6

On the development Mac, open `Builds/DetailTest/Review.html#platforms`. Pick a line and a view, then drag the divider or focus the slider and use the arrow keys. The first eight options cover platforms. The next eight show [carriage finishes](Bench.md) against 0.7.3.

The platform trial used the same [capture code](../Tools/PlatformProbe.cs) with each version, Metal at 1920 × 1080, Ultra, a 66° field of view, the same stopped timetable and platform crowds disabled. The reports match camera position, orientation and platform side across each pair. The close-up looks toward an open door. The second view looks along the ceiling. These are development players. The probe is outside the shipping assemblies.

To repeat, use separate clean checkouts of the two revisions. In the older checkout use the newer copies of `Tools/PlatformProbe.cs` and `Tools/check_platforms.py`. Choose new capture directories on the same Mac and run one check at a time.

```sh
# In the older checkout
python3 -B Tools/check_platforms.py --edge --captures "$HOME/NSJ-075-platform"

# In the newer checkout
python3 -B Tools/check_platforms.py --edge --captures "$HOME/NSJ-076-platform"
python3 -B Tools/platform_pixels.py --edge "$HOME/NSJ-075-platform" "$HOME/NSJ-076-platform"
python3 -B Tools/platform_pixels_test.py
```

The [pixel check](../Tools/platform_pixels.py) verifies capture hashes and matching camera records before comparing fixed rectangles at each threshold and around the overhead fittings. In all eight pairs at least 0.1% of pixels changed by two or more levels in at least one RGB channel. The local result is in `Builds/DetailTest/Verification/EdgePixels.json`. That check detects an unchanged render. Evaluate realism and comfort separately, with the train moving and commuters present.
