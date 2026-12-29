# Asset and dependency inventory

Tokyo 1980 uses real station and line names, fictional operators and original trains. Shiosai is entirely fictional. The game contains no operator logos, train scans, licensed songs, live timetables or recordings from a real railway.

| Asset | Source and production | License or tracking |
| --- | --- | --- |
| Tokyo station centres and approximate interstation lengths | [MLIT N02 Railway Data, 2024](https://nlftp.mlit.go.jp/ksj/gml/datalist/KsjTmplt-N02-2024.html) processed by [tokyo_network.py](Tools/tokyo_network.py) with period stop lists and romanizations | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Keep [the attribution and change notice](Licenses/Tokyo1980.txt) |
| Tile, concrete, terrazzo, metal, cloth and brick | Fifteen diffuse, normal and ARM maps in [Showa](Assets/Resources/Showa) from six Poly Haven texture sets listed in [Tokyo1980.txt](Licenses/Tokyo1980.txt) | [Poly Haven CC0](https://polyhaven.com/en/license) |
| Tokyo trains, signage, interiors, station clocks, scenery, passenger clothing and station layouts | Procedural geometry in [Tokyo](Assets/Scripts/Tokyo) and the shared commuter rig | Project work. [Historical references and reconstruction limits](Docs/Tokyo1980.md) and [Ōtemachi source notes](Docs/Otemachi.md) |
| Posters.png, Street.png and Trees.png | OpenAI ImageGen outputs created for the project. Fictional Japanese advertisements, period-inspired facade details and tree cutouts | Generated project artwork. Review incidental typography and imagery before release |
| Six passenger profiles, blinking and cloth detail | [Head geometry](Assets/Scripts/PassengerHead.cs) and [passenger shader](Assets/Resources/Showa/Passenger.shader) | Original meshes with the generated skin texture below. Aki and Ren are test aliases |
| [Commuters.png](Assets/Resources/Showa/Commuters.png) | Six fictional adult faces, created with built-in OpenAI ImageGen from the [saved prompt](Docs/Passengers.md#generated-texture-prompt) | Pre-generated project artwork. Include with the disclosure and review the in-game results |
| [EveningPaper.png](Assets/Resources/Showa/EveningPaper.png) | Original illustrated front and back of 街窓夕報 for a [folded newspaper](Assets/Scripts/Tokyo/EveningPaper.cs). On macOS run `swift Tools/evening_paper.swift FONT_DIRECTORY` with the NotoSansJP.ttf source listed below | Fictional headlines, drawings and advertisements. [Noto Sans JP license](Licenses/NotoSansJP.txt), SIL OFL 1.1 |
| [StationPlan.png](Assets/Resources/Showa/StationPlan.png) | Original Ōtemachi platform and passage schematic. Run `swift Tools/station_plan.swift FONT_DIRECTORY` on macOS, using the same OFL Noto Sans JP source as the [font rebuild](#font-rebuild). The [in-game screenshot](Docs/StationGuide.png) shows the live pin and route. See the [reconstruction notes](Docs/Otemachi.md#carry-the-station-map). |
| [CounterTicket.png](Assets/Resources/Showa/CounterTicket.png) | Original letterpress design, fictitious issuer, punched edge and souvenir seal in a three-state atlas. Rebuild with `swift Tools/counter_ticket.swift FONT_DIRECTORY` using the same Noto Sans JP source as the [font rebuild](#font-rebuild). The counter, gate and uniforms are original geometry. See [references and limits](Docs/Otemachi.md#what-the-window-is-based-on). |
| [CarriagePrint.png](Assets/Resources/Showa/CarriagePrint.png) | Original door warning, no-smoking sign, autumn inn illustration and fictional maker’s plate. Run `swift Tools/carriage_print.swift FONT_DIRECTORY` on macOS with NotoSansJP.ttf | Original illustrations and lettering using [Noto Sans JP](Licenses/NotoSansJP.txt), SIL OFL 1.1 |
| [Postmark.bytes](Assets/Resources/Postmark.bytes) | Monochrome glyph data for locally printed postcards. From the repository root on macOS run `swift Tools/postmark.swift &#124; gzip -9n > Assets/Resources/Postmark.bytes` after rebuilding the fonts. The [generator](Tools/postmark.swift) uses Shiosai800.ttf. | Same OFL 1.1 sources and notices as the bundled typeface below. The [station seals](Assets/Scripts/Tokyo/StationStamps.cs) are original drawings. |
| [Folding route guide](Assets/Scripts/Tokyo/PocketGuide.cs) | Double-sided paper geometry printed with the project’s CarriageMaps.png diagrams | Project work. Shares source data with the overhead maps |
| [Tokyo Station passenger traffic](Assets/Scripts/Tokyo/CentralTraffic.cs) | Timed pedestrian routes through reconstructed concourses and on moving escalators | Original simulation. No historical footfall data |
| Akasaka-mitsuke islands, stairs, destination signs and paired columns | [Station](Assets/Scripts/Tokyo/AkasakaStation.cs) and [walking model](Assets/Scripts/Tokyo/AkasakaWalk.cs) | Original project geometry. [Period evidence and estimated features](Docs/Akasaka.md). |
| Eight decorative shops in Tokyo’s B1 passage | [Window designs](Assets/Scripts/Tokyo/CentralShops.cs), original counters, props and lettering | Fictional displays. No real tenant logos or source photographs. |
| Tokyo Station B1 arcade, moving flights, B4 gallery and B5 islands | [Concourse geometry](Assets/Scripts/Tokyo/CentralHall.cs) and [platforms](Assets/Scripts/Tokyo/TokyoSobu.cs) with procedural lighting | Original project work. [Evidence and limits](Docs/TokyoCentral.md). No archival photographs or diagrams embedded. |
| Ōtemachi fluorescent lighting and floor reflections | [Procedural light maps](Assets/Scripts/Tokyo/OtemachiLighting.cs) and [station shader](Assets/Resources/Showa/Materials.shader). The [reference list](Docs/Otemachi.md) identifies earlier photos and estimated fittings. | Original geometry and shading. No archive photos embedded. |
| Ōtemachi pedestrian routes, gait and leather briefcases | [Station crowd](Assets/Scripts/Tokyo/OtemachiCrowd.cs), [commuter](Assets/Scripts/Commuter.cs), procedural meshes and passenger shader | Original project work. No motion capture or passenger likenesses sourced from photographs |
| Tokyo carriage glass, weather and night lighting | [Mirror camera](Assets/Scripts/Tokyo/SaloonReflection.cs), [glass](Assets/Resources/Showa/Glazing.shader), [sky](Assets/Resources/BaySky.shader) and [rain](Assets/Resources/Weather.shader) | Project code. The window view uses in-game geometry and the existing art above. |
| Tokyo and Shiosai screenshots | Unity Play Mode and native player captures in [Docs](Docs) | Captures of the game including the assets listed here |
| Nagi Railway emblem, Tide 728, livery, cabin and station signs | Project artwork in `Hud.cs`, `Carriage.cs`, `Station.cs` and `Landmarks.cs` | Original project work |
| Stations, urban blocks, river bridge, coastline, passengers and clothing | Deterministic meshes built by `Geometry.cs`, `Landscape.cs` and `Commuter.cs` | Original project work |
| Sky, water, glass, weather and lighting | Project shaders under `Assets/Resources` using Unity URP libraries | Original shader code with Unity engine includes |
| Sea air, birds, rain, footsteps, wheelsets, motors, brakes, ticket reader, door signal and Sea Glass chime | Waveforms and note sequences in `Soundscape.cs` | Original project work. No samples or recorded voices |
| Ten passenger string tables | UTF-8 source in `Assets/Resources/Passenger.txt` | Project copy and translations, awaiting native review |
| Shiosai 550 and 800 typefaces | Subsets assembled by `Tools/fonts.py` from [Manrope](https://github.com/google/fonts/tree/main/ofl/manrope), [Noto Sans JP](https://github.com/google/fonts/tree/main/ofl/notosansjp), [SC](https://github.com/google/fonts/tree/main/ofl/notosanssc) and [KR](https://github.com/google/fonts/tree/main/ofl/notosanskr) | SIL Open Font License 1.1. Modified and renamed. See the four font notices in [Licenses](Licenses) |
| TMP SDF shaders, line breaking data, style sheet and settings | Essential Resources supplied with Unity uGUI 2.7.0. Default font and sprite references replaced. | [Unity Companion License notice](Licenses/Unity-uGUI.md) |
| Project and render settings | Unity Universal 3D blank template, URP and other editor packages in [the package lock](Packages/packages-lock.json) | Unity license and individual package notices. Use with a licensed Unity editor |
| Mirror, kcp2k and modified Cecil for weaving | [Mirror 96.11.6](https://github.com/MirrorNetworking/Mirror/releases/tag/v96.11.6), subset repackaged by `Tools/mirror.py` with a KCP fix for unreliable packets arriving after disconnect. See the [test record](Docs/RoomTest.md) | [Mirror](Licenses/Mirror.txt), [KCP](Licenses/KCP.txt), [CecilX](Licenses/CecilX.txt) |
| FizzySteamworks 6.0.1 | [Chykary/FizzySteamworks](https://github.com/Chykary/FizzySteamworks) | [MIT notice](Licenses/FizzySteamworks.txt) |
| Steamworks.NET 2025.165.0 | [rlabrecque/Steamworks.NET](https://github.com/rlabrecque/Steamworks.NET) | [MIT wrapper notice](Licenses/Steamworks.NET.txt) |
| Native Steam API libraries supplied by Steamworks.NET | Valve redistributables in the plugin directory of each player | Separate Steamworks terms. Confirm the publishing account, App ID and redistribution rights before distribution. See [Valve’s SDK documentation](https://partner.steamgames.com/doc/sdk) |

The project build commands copy the notices to a sibling `Licenses` folder. Keep it with the player. This inventory does not grant rights to Unity, Steamworks, or any other third-party software.

## Carriage diagrams

[The generator](Tools/carriage_maps.swift) typesets the Japanese station names and English service titles from `Assets/Resources/Tokyo1980.txt` using the bundled Shiosai 800 typeface. The output is an original layout, with no imported operator artwork. Run `swift Tools/carriage_maps.swift` at the project root on macOS after updating service order, destinations or fonts. Keep its `.meta` file and check the [printed strip](Docs/Carriages.md) in Unity. The 4096 × 4096 sheet holds up to 32 services and is shared by all trains.

## Font rebuild

Use Python with fonttools 4.69.1. Download the variable TTFs from the four linked Google Fonts directories, retaining the accompanying OFL notices. Rename the inputs to the names below, then run `python3 Tools/fonts.py /path/to/input-directory` from the project root. The generator reads the C# files, passenger table and Tokyo route data, preserves Cyrillic and extended Latin ranges, and prints any missing characters. After changing copy, run `python3 Tools/fonts.py --check` to verify both bundled font maps against the passenger and route tables. This check needs fonttools but no source fonts. It detects missing characters even when the operating system supplies a fallback.

| File | Source SHA-256 |
| --- | --- |
| Manrope.ttf | `3ae11c49db0455a3cc33e37d380f20fdb8c7f8b41dc07625c177e3d87a9d6ae6` |
| NotoSansJP.ttf | `c2f3b4d463500a2ddcd3849cded1fceeb9fd6d1c32e6cbecd568453ba50fc68f` |
| NotoSansSC.ttf | `a3041811a78c361b1de50f953c805e0244951c21c5bd412f7232ef0d899af0da` |
| NotoSansKR.ttf | `194018e6b2b293a7964f037b25c0249ce1418bc9ab3c971060a03aa57861e252` |

The subset covers shipped text. Chat and player names can contain other Unicode characters and depend on system fallbacks. Emoji and arbitrary scripts need a broader font pass before release.
