# Tokyo in October 1980

The playable network uses the names of real lines and stations. The three fictional operators are 東都鉄道 for the national routes, 帝京地下鉄 for the seven former Eidan lines and 京央市電 for the three municipal lines. The historically appropriate national operator was JNR. [JR East dates its formation to 1987](https://www.jreast.co.jp/company/about/history/1980/).

![A red commuter train at Tokyo in Unity Play Mode](Tokyo1980.png)

## Take a short trip

Start at 大手町 on the Marunouchi Line. With the train to your right, walk forward up the south stairs and turn right beyond the ticket boxes. Follow the coloured rings to the [other three lines on foot](Otemachi.md). To take a short train trip, board the red train toward 荻窪 for 東京. Walk into a doorway or use **E**. Walk down the car to reach a seat. In solo play press **F** to bring departure forward and again for the final approach. Stand and step off once the doors open.

For a longer ride use the Chūō Rapid heading west from 御茶ノ水. Watch the cutting and the bridge from a window. The Yamanote runs continuously around its circuit. A train at the end of an open line reverses direction. At Ōtemachi, cross the island or use the end bridges to change direction. **R** selects the other direction at other intermediate stations.

For the three views of the Kanda River choose the Marunouchi service toward 淡路町, or either national railway service heading east from 御茶ノ水. In the full build, tickets 11 and 12 connect the yellow local with the orange rapid across either island. The footbridges reach the opposite direction. See the [station and bridge sources](Ochanomizu.md).

In the full build, change between 丸ノ内線 and 新宿線 at **新宿** on foot. Ticket 09 starts at 中野坂上, before 西新宿 was added. Follow 西口 through the two gate halls and past the taxi rank. Ticket 10 starts at 新宿三丁目 on the Shinjuku Line and takes the route the other way. See the [platform records](Shinjuku.md) and [west passage evidence](ShinjukuWalk.md). The playable route turns back on track 5 at Shinjuku, with the crossover implied outside the station.

In the full build, tickets 13 and 14 connect the Marunouchi island with the suburban railway at [Tokyo Station](TokyoCentral.md). Tickets 15 and 16 take you between the Ginza and Marunouchi lines at [Akasaka-mitsuke](Akasaka.md). Walk across an island to keep the same direction or change floors to go the other way.

![Line and stop selector with the connections from Tokyo](Atlas1980.png)

## Coverage

The table contains **531 selectable calls and 396 distinct Japanese name strings across 29 patterns**. The repeated closing Tokyo row of the Yamanote only supplies the last leg. The name count includes both 市ケ谷 and [市ヶ谷 on the Shinjuku Line](https://www.kotsu.metro.tokyo.jp/subway/stations/ichigaya.html). Several interchanges include a street walk or crossing gates. The interface lets the player change between the respective labels.

| Subway service | Playable endpoints |
| --- | --- |
| Marunouchi and branch | 池袋 – 荻窪 and 中野坂上 – 方南町 |
| Ginza | 浅草 – 渋谷 |
| Hibiya | 北千住 – 中目黒 |
| Tōzai | 中野 – 西船橋 |
| Chiyoda and branch | 綾瀬 – 代々木上原 and 綾瀬 – 北綾瀬 |
| Yūrakuchō | 池袋 – 新富町 |
| Hanzōmon | 渋谷 – 永田町 |
| Asakusa | 西馬込 – 押上 |
| Mita | 三田 – 西高島平 |
| Shinjuku | 新宿 – 東大島 |

The month makes a difference. The municipal [line chronology](https://www.kotsu.metro.tokyo.jp/about/ayumi/subway.html) dates the Shinjuku to Iwamotochō opening to March 16, 1980 and the change from 江戸橋 to 日本橋 to 1989. The [Metro archive chronology](https://metroarchive.jp/year.html/) and [Yūrakuchō archive](https://metroarchive.jp/content/yurakucho.html/) cover the extension to 新富町. [Tōkyū's history of the Hanzōmon Line](https://www.tokyu.co.jp/history/chapter04_2_4/) records the early extension to Nagatachō. The Hanzōmon Line does not serve Ōtemachi in this snapshot. Modern station codes are internal identifiers and stay off the period signs.

| National railway pattern | Playable section |
| --- | --- |
| Yamanote | 東京 – 池袋 – 新宿 – 品川 – 東京 |
| Chūō Rapid | 東京 – 高尾 |
| Chūō–Sōbu Local | 三鷹 – 千葉 |
| Keihin–Tōhoku and Negishi | 大宮 – 大船 |
| Akabane | 池袋 – 赤羽 |
| Yokosuka and Sōbu Rapid | 千葉 – 東京 – 久里浜 |
| Tōkaidō | 東京 – 熱海 |
| Jōban Rapid and Local | 上野 – 取手 and 綾瀬 – 我孫子 |
| Nambu | 川崎 – 立川 |
| Musashino | 府中本町 – 西船橋 |
| Yokohama | 東神奈川 – 八王子 |
| Ōme | 立川 – 奥多摩 |
| Itsukaichi | 拝島 – 武蔵五日市 |
| Tōhoku Main | 上野 – 小山 |
| Hachikō | 八王子 – 高麗川 |
| Takasaki | 上野 – 高崎 |

This is a selection of metropolitan services. Long-distance operations, the Shinkansen, freight lines, private suburban networks, through services beyond the listed sections and individual variants of the 1980 timetable remain outside the model. The southern Hachikō section uses a short train without pantographs. [JR East's line history](https://www.jreast.co.jp/press/2024/hachioji/20240920_hc03.pdf#page=4) places electrification in 1996.

## Platform reconstructions

[TokyoLayout.cs](../Assets/Scripts/Tokyo/TokyoLayout.cs) defines seven individual subway layouts at Tokyo, Shinjuku and Ōtemachi. Each has its own widths, stair positions, column spacing across the platform, sign numbers and kiosk location. The two upper landings are walkable. The ticket controls, adjustment window and shop are scenery. Tokyo journeys begin inside the gates.

| Place | Specific details | References |
| --- | --- | --- |
| 赤坂見附 | Two stacked islands shared by the Ginza and Marunouchi lines in the full game. Paired columns and a staircase at each end. | [Construction section, directions and estimates](Akasaka.md) |
| 東京 | Marunouchi island with paired tiled posts, north and south stairs, cream and burgundy finishes and a walk to the two underground national railway islands in the full build | [Current station guide](https://www.tokyometro.jp/station/tokyo/yardmap/index_print.html), [Marunouchi construction archive](https://metroarchive.jp/ebook_marunouchi_ge/), [area history](https://tokyo-omy.jp/pdf/MARUNOUCHI_The_First_Hundred_Years_jp.pdf#page=65) |
| 新宿 | Separate Marunouchi and Shinjuku islands, different train lengths and stair positions, east and west directions, gate banks, columns and advertising recesses | [Metro station guide](https://www.tokyometro.jp/station/shinjuku/index.html), [Shinjuku Line platform description](https://ekitabi.sakura.ne.jp/koei/tshinjuku/shinjuku.htm) |
| 大手町 | Two facing Marunouchi platforms and three islands for Tōzai, Chiyoda and Mita. [Walking routes and historical sources](Otemachi.md) | [Archive](https://metroarchive.jp/otemachi/), [present-day guide](https://www.tokyometro.jp/station/otemachi/yardmap/index_print.html), [later Tōzai improvements](https://www.tokyometro.jp/safety/customer/service/pdf/tozai_line_panph_2013.pdf#page=4) |

![Tōzai Line at Ōtemachi with the island platform and steel columns](Otemachi1980.png)

![Shinjuku on the Marunouchi Line](Shinjuku1980.png)

The historical material and contemporary diagrams establish useful landmarks. The present-day guides include later construction. Exact 1980 survey dimensions, platform numbers over time, stair and passage locations, tile colours, advertisements and finishes have not been verified against a complete set of period plans. Some directions are simplified. At Ōtemachi there are continuous walking routes between the four lines. The full build adds walks at [Shinjuku](ShinjukuWalk.md), [Ōchanomizu](Ochanomizu.md) and [Tokyo](TokyoCentral.md). Other transfers use the line selector. Complete street exits remain outside the reconstruction. Other stations share modular side or island designs. Platform types and daylight transitions outside the hubs need further checking.

## Train and scenery

The multi-car meshes use different lengths, door counts and liveries. The round lamp, divided windscreens, cream band, roll signs and saloon fixtures take cues from period rolling stock. The original bodies, markings and interiors are shared across several routes. See the [Marunouchi car history](https://www.tokyometro.jp/news/images_h/metroNews20180326_40.pdf) and [construction background](https://metroarchive.jp/content/kikakuten_202312/08). Advertisements, trees and facade textures are new illustrations generated for the project. No archive photographs or station diagrams are embedded.

![Car interior with moquette benches, window sashes and hand straps](Marunouchi1980.png)

The renderer uses three-dimensional station meshes, normal-mapped surfaces, a reflected platform view, transparent sliding doors, a day and weather cycle, and local scenery blocks. The [engineering history of the Marunouchi Line](https://www.jcca.or.jp/kaishi/278/278_toku2.pdf) and [Ochanomizu period photographs](https://heidibahn2.blog.fc2.com/blog-entry-170.html) informed the cuttings, bridge and riverbank. The station diagram uses geographic coordinates. The playable track runs along a straight local axis, with recycled city blocks, tunnel segments, foliage and rural sections. Curves, gradients, individual buildings, scenery changes and platform approaches are interpretive. Clock timing uses a simulated speed profile and dwell times of 31 or 43 seconds. This is a playable historical study, with simplified commuters and scenery that still need visual refinement.

![The Chūō Rapid at Ochanomizu](Chuo1980.png)

## Regenerate the route data

The game runs entirely from [Tokyo1980.txt](../Assets/Resources/Tokyo1980.txt). Building the game does not require a download. The optional Python generator takes the [MLIT 2024 Railway Data N02](https://nlftp.mlit.go.jp/ksj/gml/datalist/KsjTmplt-N02-2024.html), under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Keep [the attribution and data modifications](../Licenses/Tokyo1980.txt) with any redistribution.

1. Obtain [N02-24_GML.zip](https://nlftp.mlit.go.jp/ksj/gml/data/N02/N02-24/N02-24_GML.zip) and verify its SHA-256 against `504eefd4411cd0fd3ad9a50f35da2f5da07949d5144ded7630df0972f8deaac7`.
2. Run `python3 Tools/tokyo_network.py /path/to/N02-24_GML.zip` from the repository root using Python 3.9 or newer.
3. Inspect the text diff. Rebuild both font subsets if a new character is introduced, then run the Tokyo tests. [Asset inventory](../ASSETS.md) has the font inputs.

[The generator](../Tools/tokyo_network.py) uses curated station sequences and romanizations. It projects modern station centroids to approximate local metres and searches a graph of modern track segments. Seven discontinuous or implausible paths use the straight-line distance multiplied by 1.075. The generator prints these estimates. The coordinates and lengths approximate the historical route. They cannot establish a precise 1980 alignment or verify all stop patterns. A row beginning with `@` defines a service. Each stop row gives the Japanese label, romanization, east and north coordinates, a platform flag and metres from the previous call. The first flag is U for underground or D for daylight. The second is I for island or S for side.

## Ride from Harajuku to Shibuya

In the full game, choose the Yamanote Line (山手線), start at 原宿 and board toward 渋谷. Stand a little to one side of the join between the sliding doors. Look out as the train accelerates. The cars in the nearer and farther lanes travel in opposite directions. Watch a car alongside the train as the sleepers, wire supports and shopfronts pass at different speeds.

The train has individual wheels, flanges, axles, bearing covers and suspension. The wheels and rails share the same spacing. The [Yamanote rolling stock archive](https://www.uraken.net/rail/kokutetsu/103/yamanote_01.html) provides a period comparison for the green cars. The [Harajuku–Shibuya freight corridor](https://trafficnews.jp/photo/123170) informed the parallel track scenery. The additional tracks between Yoyogi and Ebisu are scenery only. The [Ogikubo shopping street album](https://www.kyokai-dori.com/photoalbum/20051018-107.html) includes 1980 street scenes elsewhere in Tokyo. The roadway, setbacks, vehicles and repeated shopfronts are artistic estimates. Traffic runs in continuous lanes without simulated junctions.

### Cab windows

The three front panes show a projected partition, side window, seat and control desk. Their apparent depth changes with the viewpoint. These details are artistic estimates for exterior viewing. The cab remains closed to passengers.

For an inspection shot, run `python3 -B Tools/check_platforms.py --cab-close --captures Builds/CabCheck` on a Mac with a fresh output path. Compare `Train.png` with the standard `--road` capture from the same revision. The close camera is only available in the test player. Check the window seals, the wiper arms against the glass and the view past the desk. Neither exterior camera represents a passenger viewpoint.

### Street details from the carriage

The 24 vehicles now include four passenger-car designs and a small delivery truck. Look for the pale blue cab, round headlamps and produce crates tied beneath an olive cover. Each lane has at least one truck. Its design is an artistic estimate. Compare the long luggage rack and upright rear glass on the cream wagon with the sloping rear window on the taxi. Door handles, mirror stems, wheel trim and enamel signs are part of the scenery meshes. Utility covers and patches are placed within the lane markings. The sign designs are fictional.

Cars pass in loose groups with wider gaps between them. Each vehicle varies its speed gradually against the shared clock. Headlights and red tail lights brighten at dusk and in wet weather. Two warm pools of light follow each vehicle across the asphalt, lane paint and utility covers. They widen and fade over 19 metres. The road shader reads the front positions of visible vehicles in both directions. The effect is limited to the road surface, so it does not light the train or cast shadows on nearby buildings.

Compare `--road-night` and `--road` in [the capture tool](../Tools/check_platforms.py) using separate output folders. Both check all four lanes, including vehicles on opposite sides of the scenery loop boundary. The test samples 720 half-second intervals per lane on the standard grid and the circular Yamanote grid, including a one-day clock jump. During the 0.05 seconds across the Shibuya arrival the street stayed fixed and the nearest vehicle advanced 0.323 metres in its lane.

To check the moving headlights, use [the beam comparison](../Tools/check_beams.py) with the original 1080p truck camera. Both folders need `Day` and `Night` subfolders from `--road` and `--road-night`. On the development Mac run `python3 -B Tools/check_beams.py Builds/Traffic.Jl2nCg5n Builds/Beams.zQ3QcLCB`. The first folder contains the earlier version with glowing lenses only. The check compares two patches of road ahead of the truck and checks for unwanted brightening in daylight and on the rails and buildings at night. If the truck or the camera moves, review the sampling areas before relying on this comparison.

From the train window, look for alternating spike heads on the plates beneath each rail. The adjoining roads show tire wear and darker patches between wheel paths. Rain darkens the asphalt and increases its sheen. The fasteners and road surfaces are visual approximations.

The earlier fixed-speed traffic build checked 1,006 directed links across 29 services and 114 simulated shared-clock resumes. At the Shibuya arrival sample the street moved 0 m and the tracked car moved −0.455 m over 0.05 seconds. The two door-window frames were 24.5 m apart in route space. The 360-frame film uses a fixed simulation step. It cannot establish real-time performance.

The staged road view follows the nearest delivery truck for inspection. A one-second movement check confirms that it holds its lane and travels in the expected direction after subtracting train movement.

### Silent camera check

On the Mac test build, use `python3 -B Tools/check_platforms.py --road --captures Builds/RoadCheck` with a fresh destination. The [capture script](../Tools/PlatformProbe.cs) stages three exterior views for inspection and three passenger views. Only the window views represent the normal riding camera. At the middle of the run the train covers 24.5 metres between the two left window images. The script checks that a road vehicle keeps its lane and moves independently of the train.

Replace `--road` with `--road-film /path/to/ffmpeg` to include a 12-second silent film. The three shots follow the train from beside the track, show the view through the door window and look down the road. The film uses a fixed simulation step. It does not measure live frame rate.

### Street continuity at arrivals

The street grid uses distance along the whole line. Passing a station resets the train’s distance for the next leg while buildings and road traffic keep their positions. On the Yamanote loop the scenery and traffic each repeat a whole number of times around the route. Special bridges and tunnel portals still use their own station offsets.

The silent Mac trial compared street and traffic coordinates on both sides of 1,006 directed links across 29 lines. It also compared 114 shared-clock resumes around the loop and at turnbacks with a rider already on the departing service. These are calculation checks. The rendered arrival check at Shibuya followed one shopfront and one vehicle over 50 milliseconds. The shopfront held position and the car travelled 0.455 metres. The report records these measurements under `continuity`. Live Steam recovery still needs separate testing.

### Ride timing at Shibuya

On a Mac with the pinned editor, run `python3 -B Tools/check_platforms.py --road-timing --captures Builds/RoadTiming` with a new output folder. The isolated player runs silently and offline in a 1920 × 1080 window. Each preset uses its own internal render scale. The test seeks between samples, then lets the train run normally. It checks 24 active road vehicles at the start of each sample and counts main camera draws. The first station sample includes the arrival update.

One short, uncapped Apple M6 Metal run on 0.10.30 recorded 14,203 intervals. Values below are elapsed milliseconds. The first three columns of timings show the 95th percentile. The last column isolates one frame.

| Preset | Cruise, 120 m | Approach | Stopped, 2 s | Arrival frame |
| --- | ---: | ---: | ---: | ---: |
| Low | 3.27 | 2.80 | 2.36 | 15.05 |
| Balanced | 5.09 | 4.79 | 4.61 | 9.12 |
| High | 5.54 | 5.28 | 4.96 | 15.45 |
| Ultra | 8.32 | 7.16 | 7.16 | 15.79 |

The largest interval was 17.49 ms during Ultra cruise. The arrival frame was the longest station interval on each preset. Repeat with a visible window and sustained rides before using these numbers to set hardware requirements. This background test measures elapsed time between game updates and includes system load. GPU execution time, screen presentation and native Windows performance remain unmeasured.
