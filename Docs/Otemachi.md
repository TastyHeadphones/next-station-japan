# 大手町  Ōtemachi on foot · 0.10.19

**October 1980 is the date portrayed.** No complete set of photographs and plans dated to that month could be verified. The reconstruction draws on a September 1977 passage survey and a December 1978 wayfinding study. A second account of pedestrian movements in December 1978 provides a check on the west end of the Tōzai Line. The screenshots show the playable Unity model. The source notes below distinguish the evidence from the reconstruction.

## Leaving the Tozai stairs

[Compare the same walk](Corridor/index.html) locally under **Transfers**. In **Ticket 01**, use **Earlier** and **Now**. From the divided staircase the near Ōtemachi board hid the directions behind it. The new B1 sign uses both faces. From Tōzai, turn right for Marunouchi or walk ahead for Chiyoda and Mita. From the other side, continue toward Tōzai or turn left for Marunouchi. A second sign confirms Marunouchi after the turn. The last pair of overlapping boards on the B2 promenade also shares a housing.

| 0.10.18 | 0.10.19 |
| --- | --- |
| ![The name board obscures the route](Corridor/oldhud.webp) | ![A right turn for Marunouchi and straight ahead for Chiyoda and Mita](Corridor/newhud.webp) |

The [B1 direction tests](../Assets/Tests/EditMode/OtemachiGuideTests.cs) check the nearest line sign from five approaches. We also walked the same 25 camera positions in both builds. The path records match exactly. The last adjustment moved the B1 board two metres west so the entire Mita label fits in the 1920 × 1080 third-person replay above. Other field-of-view settings may show less. The boards are gameplay interpretations. Their placement is unverified for 1980.

## Earlier changes

**New in 0.9.1** · [Take a seat on Chiyoda](Passengers.md#taking-a-seat-on-chiyoda) in first or third person. Watch the reader on Mita hold the folded guide.

**Boarding in 0.9.0** · [Watch passengers board a Marunouchi train and read on Chiyoda](Passengers.md#boarding-at-ōtemachi-in-090). Compare the movement of their shoes, shoulders and eyes in the silent films.

**Lighting in 0.8.9** · [Walk from the Tōzai lamps to a Chiyoda carriage](OtemachiLight/README.md). See how the 1966 track wall, a 1971 train interior and two photographs from 1980 informed the work. The notes distinguish Ōtemachi from the comparison stations.

![The central Chiyoda stairs and escalator with directions to the other three lines](OtemachiChiyoda.png)

The [station crowd notes](StationCrowds.md#what-moves) give the fiscal 1980 counts behind the different levels of platform activity. They explain which routes still use estimated spacing.

## Porcelain and fluorescent light

Stand on Marunouchi track 1 facing the transfer stairs. On **Settings → Graphics → Surface detail**, switch between **Balanced** and **High**. Look above the adverts, then at the pillar next to the train. At High and Ultra, bright patches follow the ceiling tubes and fall away in the grout. The [material](../Assets/Resources/Showa/Materials.shader) now uses the joints in the tile scan itself. The finer highlights soften as the tiles recede. The glaze and wear are artistic estimates.

![Fluorescent highlights on the Marunouchi wall and tiled column](MarunouchiGlaze.jpg)

Climb to B1 and turn toward the signs for the other three lines. At the corner, look at the vertical tile edges above the brown stripe. For comparison, see [the same corner in 0.8.7](StationWalk/03.jpg). The 0.8.8 local walk in `Builds/CursorTest/Walk/index.html` includes all 16 views. The 5,244 steps and the stops on each line match the [earlier trace](StationWalk/path.csv) byte for byte.

![The B1 transfer passage on the way to Tōzai, Chiyoda and Mita](BankGlaze.jpg)

## Four lines in one visit

**New in 0.8.7.** At an open door, press **E** or controller **A**. Watch the doorway slide past, then look down the aisle. In the [Tōzai recording](TozaiWalk.md#cross-the-sill) this takes 1.2 seconds. Try the reverse at an open door before leaving the station. Turning **Camera sway** off in Graphics makes the transition immediate.

![The door frame passes as you step onto the Tōzai train](DoorSill.png)

Open [the illustrated walk](StationWalk/index.html) from a local copy of this project. Choose English or 日本語, then follow the level diagram with the arrow keys. Each image opens at full size. The game lets you take other routes, stop or board a train at any time.

| View | Route |
| --- | --- |
| [01](StationWalk/01.jpg) to [05](StationWalk/05.jpg) | From Marunouchi track 1 climb to B1, turn west, then head south along the former bank passage. |
| [06](StationWalk/06.jpg) to [08](StationWalk/08.jpg) | Turn east. Descend to B2 and look for the blue signs. Take the next stairs to the Tōzai island on B3. |
| [09](StationWalk/09.jpg) to [12](StationWalk/12.jpg) | Return up the same stairs, cross the B2 promenade and climb to B1. Continue west, then turn north and descend to Chiyoda track 5 on B2. |
| [13](StationWalk/13.jpg) to [16](StationWalk/16.jpg) | Retrace the middle stairs and keep going south. Turn west at the connecting corridor, then south again down to Mita track 2. |

The [camera probe](../Tools/StationWalkProbe.cs) starts one ordinary walking tour. It sends short walking inputs through the collision system and follows the platform stamp counter. The trip and interchange objects stay the same from the first image to the last. It covers **768.59 m in 5,244 steps** including the stairs, returns and short sideways movements to see around columns. The steps are simulation increments. Several run per rendered frame, so the trace cannot measure walking time. The player was silent and offline on macOS at 1920 × 1080 with Ultra selected.

The offline browser check opened all 16 views in both languages at widths of 320, 375, 860 and 1280 pixels. It matched the picture, floor, distance, selected line and address for each of the 128 combinations. Check the guide on real touch screens before relying on it during a playtest.

The [trace](StationWalk/path.csv) records each step in station coordinates. To capture another run or check the committed images and path, use the project root on a Mac with the matching Unity editor.

```sh
python3 -B Tools/check_station_walk.py --captures Builds/StationWalkTrial
python3 -B Tools/check_station_walk_test.py
```

The Mita width now places both the walking edges and train centres. Its six-car train leaves 22.5 m at each end. The [end door tests](../Assets/Tests/EditMode/OtemachiTrackTests.cs) board, alight and walk past both stair mouths on both tracks. The change removes the outer pair of columns. The hall centreline, stairs and gate positions remain reconstructions.

## One stop with a paper ticket

![The counter, Tokyo fare and freshly issued ticket in the Mac test player](Window.jpg)

1. Choose **Start journey**. Follow the arrow toward the Tokyo end of the Marunouchi platform and climb the stairs. The prompt beside the open train also lets you board immediately and skip the ticket.
2. Walk through the row of gates, turn right and look back toward the lit center window in the B1 hall. Stand within about two metres of the clerk and face the opening. Press **E** or the lower controller face button. The 80 yen printed on the ticket is part of the simulation. There is no charge or wallet.
3. Return through a gap in the row under the **荻窪方面 Ogikubo** sign. A semicircular notch appears in the ticket. Walk down to the platform. Tokyo is the next stop on that train. Ogikubo is its terminus.
4. Step through an open train door or press **E** beside it. Get off at **東京 Tokyo**. The first arrival adds a stamped paper ticket to your journal. Passing the stop, taking another train or walking around the gate does not earn it. You can step back through a door before departure and board again.
5. Hold **B** or **D-pad Up** while standing to see the paper. While seated, that control opens the existing route map. To view the saved ticket later, open **J** and hold **B** or the right bumper. Press **H** to hide the ride interface.

This trip is available in the full game and the offline demo. It is separate from the numbered transfers under **K**. Each passenger collects their own ticket. Other passengers do not receive journal data. Starting another route replaces an unfinished trip. Only the stamped souvenir is saved.

### What the window is based on

- Figure 20 on printed page 678 shows the earlier Ōtemachi ticket hall. Its straight counter edge, divided openings and overhead lighting informed the model. The picture predates the game by 24 years. [Mitsubishi Electric, October 1956](https://www.giho.mitsubishielectric.co.jp/giho/pdf/1956/5610.pdf#page=40)
- The [Ogikubo ticket office](https://metroarchive.jp/pic_year/year1960/n017-03-15.html) provides an earlier staffed example on the same line. The [date press](https://metroarchive.jp/pic_year/year_uncertain/ダッチングマシン.html) illustrates the mechanism for dating hard tickets. The operator also records [change-giving ticket machines](https://metroarchive.jp/pic_year/year1960/n003-04-26.html) by 1960. The model shows one plausible staffed window.
- A B-size ticket measures 57.5 by 25 mm. [Kanto Transport Printing](https://ticket-print.co.jp/about/) describes the stock and short-distance use. A [collector’s description of a Nagatachō ticket](https://www.tetsudo.com/blog/user/ISABUROUSHINPEI/13.html) and a [historical fare table](https://jikokuhyo.train-times.net/data/tokyometro_fare) inform the green stock and 80 yen value. The [museum’s November 1980 issue](https://www.edohakuarchives.jp/detail-160446.html) is commemorative.
- The counter layout, staffing and clothing, machine, fictional company 帝京地下鉄, ticket pattern, serial number, date of 1 October, notch and souvenir seal are interpretations. No verified October 1980 close-up of this counter or Ōtemachi ticket was located. The seal is a game reward. The open bay, lamps and desk shadows are rendered in 3D. High and Ultra add reflected light and contact shading around the tray and cast base.

### Reproduce the trip

Run `python3 -B Tools/check_mac_window.py --counter /tmp/nsj-ticket-proof` on a Mac with the pinned editor and a fresh output path. A temporary player with its mixer disabled walks the station, takes the paper with a virtual keyboard, boards and alights. A second run opens the saved ticket. The two launches produce 22 captures including ten interface languages. The test advances the timetable for the ride.

The [movement tests](../Assets/Tests/EditMode/CounterTests.cs) also follow the compass from the default spawn, exercise two lanes, bypass the barrier, try the other platform and pass Tokyo. The 0.6.0 film in `Builds/CounterTest/Window.mp4` uses seven shots in the Mac player. It cuts out parts of the walk and ride, and holds the ticket on screen for readability.

## Carry the station map

Hold **N** or **D-pad Down** on foot. The red pin marks your position, the small triangle shows which way you face and the strip below the map gives your floor. Release to look up. Trains keep running. You can also use six wall maps, each marked with its own location.

![Ticket 02 at Ōtemachi, with a dotted route from Marunouchi to Chiyoda track 5](StationGuide.png)

Try **K → 02**. Take the Marunouchi train from Tokyo toward Ikebukuro. Step off at Ōtemachi. Climb from B2 to B1 and follow the dotted route west through the Ōtemachi Building passage to the north Chiyoda stairs. From the B1 junction near the Marunouchi stairs, the ticket now points ahead with about 283 m left. The previous route took a longer path via the middle stairs because the guide connected the two outer staircases to the wrong ends of the platform. On the island, look for **5 代々木上原 Yoyogi-uehara**. If you reach the opposite edge, the guide takes you around the columns. When travelling with a friend, check for a wait instruction before boarding.

**Hibiya is where you get off.** Stay on the train at 二重橋前 Nijūbashimae. The shrinking bar and clock show the time until departure. Step off at 日比谷 Hibiya for your stamp.

The [printed diagram](../Assets/Resources/Showa/StationPlan.png) is an original schematic of the playable station. It separates the B1 passages, B2 platforms and B3 Tōzai island for readability. The [route](../Assets/Scripts/Tokyo/OtemachiGuide.cs) follows the station’s connected passages and stairs. The remaining distance uses the model’s dimensions. See [historical records](#what-the-historical-record-supports) for the measurements and limits of the reconstruction.

### Read the platform signs

On this Mac, open **Signs** in the earlier `Builds/IslandTest/Review.html` to compare the same viewpoint in 0.6.8 and 0.6.9. Choose **Chiyoda** or **Marunouchi** and drag the divider.

At the foot of the Chiyoda stairs, look up the length of the island. The suspended signs over the two edges carry different numbers. Look for **5 · 代々木上原 Yoyogi-uehara** to reach Hibiya. Turn around and the other face of the same sign still names that train. If you are looking across the rails, check the smaller number beside the station name.

The game has 58 double-sided lightboxes and 96 wall plates across four lines. Each lightbox has a metal case, suspension rods, an illuminated face and a ring in the line colour. The [scene test](../Assets/Tests/PlayMode/PassengerStairTests.cs) checks the two faces against the adjacent track and checks the number on each wall. The [spacing test](../Assets/Tests/EditMode/OtemachiGuideTests.cs) covers stair clearances and the nominal angular height of the number from two door positions. The count, dimensions, finishes and spacing are design estimates. These tests establish consistency with the game map. They cannot verify the exact 1980 installation.

### Check the boarding instructions

Use the train on the side named by your ticket. A departing train can still be in sight when the clock starts counting down to the next arrival. Check the meeting card too if you are waiting for a companion.

| Ticket instruction | When it appears |
| --- | --- |
| Train leaving · Wait for the next | The old train still overlaps the platform. The clock already shows the next arrival. |
| Wait for next train | Your track is clear at the platform. |
| Next train arriving | The front of the next train has reached the platform. The doors remain closed. |
| Wait for the doors to open | The train has arrived and the doors are still opening. |
| Walk to an open door | The doors on your track are open and you are outside boarding range. |
| Board train | You are at a usable door on the correct side, with at least five seconds before departure. Press E or A. |
| Doors closing | Less than five seconds remain. Stand clear. |

**Watch the side lamps.** The red lenses light when the doors begin to move apart. They go dark once the doors close fully. The [Japan Private Railway Association’s explanation of 車側灯](https://www.mintetsu.or.jp/knowledge/term/16378.html) describes the underlying signal. The individual housings, positions and number of lamps on these fictional cars are artistic choices. A red lamp can stay on during closing. Only use **Board train** as the cue to get on.

The [track tests](../Assets/Tests/EditMode/OtemachiTrackTests.cs) compare the signed distance to the two train ends with each platform on both timetables. In [Play Mode](../Assets/Tests/PlayMode/CarriageTests.cs) the test inspects the actual door transforms and lit faces on each car, including the side that opens. The local Mac video in `Builds/ArrowTest/Track5.mp4` cuts from the B1 junction to track 5 and skips parts of the wait. All 720 frames were rendered in the silent game with scripted input at Ultra.

To reproduce the [silent Mac check](../Tools/check_boarding.py), use a new capture directory.

```bash
python3 -B Tools/check_boarding.py --captures /tmp/nsj-boarding-views
```

The [test player](../Tools/BoardingProbe.cs) walks to the wrong edge of the Chiyoda island on tickets 02 and 05, checks the map and crosses around a column. It stops the solo timetable at seven moments on ticket 02 to capture all ten languages. It also captures the moment after alighting in both display modes for each language. Check the resulting 97 images for legibility, including the three views from the B1 junction. Looking west, Chiyoda and Mita are straight ahead. Look east for Marunouchi or south for Tōzai. The separate [two-passenger rehearsal](SteamPlaytest.md#reproduce-the-local-admission-test) uses the running timetable and the north stairs.

## Read the transfer on foot

Open **Settings → Ride HUD (Tokyo)**. Compact keeps the next step near the top of the screen and the interaction key by your feet. Full adds the numbered ticket and more controls. **H** hides both layouts. The separate **Graphics** menu controls image quality.

![Two local passengers making the change from the Marunouchi Line to track 5](Transfer.png)

On ticket 02, stepping off the Marunouchi train starts the walk. The arrow points toward your next turn. The gold distance is your route to the track. The smaller green distance on the companion panel is the distance to your partner. Walk at your own pace. The train clock disappears on the way to track 5, even if you first step onto the track 6 side. Trains continue to run. When you reach the correct edge, the clock shows the train serving it.

## Walk the interchange

[Watch the continuous walk](TozaiWalk.md) from the Tōzai gates to track 4. The recording checks the stair descent and the moment the boarding prompt appears.

At the B1 junction, a single suspended housing carries different directions on each face. The [sign tests](../Assets/Tests/EditMode/OtemachiGuideTests.cs) check both sides against the playable paths. Metal service panels and framed diagrams of the four routes break up the advertisements. Their exact placement is an interpretation. At High and Ultra the reflected lights soften over areas of worn floor polish.

Choose **Start journey** or open **Travel journal → Ōtemachi on foot** to collect a stamp for reaching all four platforms in one walk. From the red Marunouchi train, hold **W** to walk toward the Tokyo end, up the stairs and between the ticket boxes. Turn right into the passage. The signs use open coloured circles, Japanese line names and English labels. Look for the red 現在地 marker on the wall diagrams. **H** hides the interface. **Shift** lets you walk faster.

| To reach | Route in the game |
| --- | --- |
| 東西線 Tōzai | From the south Marunouchi hall, follow the light blue rings. Turn left into the former bank passage. At its far end, turn left, step to either side of the centre handrail and go down the divided stairs. Turn left at the foot and right through the ticket boxes. The platform is one more flight down at B3. |
| 千代田線 Chiyoda | From Marunouchi, continue past the bank turn toward 大手町ビル. Follow the passage round its two bends, then turn left for the north stairs. From Tōzai, climb the divided stairs, turn slightly right and follow the broad passage straight to the green and blue signs. Turn right for the central Chiyoda stairs. |
| 三田線 Mita | At that same green and blue sign, turn left for the blue rings. Turn right at the cross passage, then left at the Mita gates. The island is at B2. |
| 丸ノ内線 Marunouchi | Take the green and blue junction back toward Tōzai. Turn left before the divided stairs and right at the end of the bank passage. The two stairways in the ticket hall lead to 池袋 Ikebukuro and 荻窪 Ogikubo. Either end bridge lets you change sides. |

To explore the **Tōzai promenade**, stay outside the west ticket gates at B2. Walk east beside the gates and the platform stairwell. Keep to either side of the centre handrail, descend the short flight beneath the Marunouchi tracks and climb back to the same level. Continue toward the east ticket gates for the other staircase to the Tōzai island.

Walk up to a train door and press **E** or step across the threshold when it is open. Cross any of the three island platforms to take the opposite service. In solo play **F** calls the next train if you have just missed one. No transfer menu is required at Ōtemachi. At other interchanges the line selector is still available with **M**.

![The Tokyo end of the Marunouchi platform](OtemachiMarunouchi.png)

[Station crowds](StationCrowds.md) adds people to the ticket lanes, stairs, bridges and platforms. Follow the signs when transferring. Some commuters are heading the other way.

## What the historical record supports

| Location | Evidence applied to the model |
| --- | --- |
| Passage connections and sight lines | [Fukushima, Araki and Kawada, pp. 76–78](https://www.jstage.jst.go.jp/article/aijsaxx/317/0/317_KJ00003749465/_pdf#page=2) show seven candidate study locations in figure 1. The researchers chose locations 3, 4 and 7 at Ōtemachi and surveyed sign positions, orientations and visibility. Section 2-5 dates their experiments to December 1978. The published overview helps check connections. The detailed working drawings at 1:250 scale are absent, so the B1 faces and their wording remain estimates. |
| Four-line signage | The [Public Works Research Institute report 1333, p. 91](https://thesis.pwri.go.jp/files/doken_shiryou_1333_00.pdf#page=95) records an interview about finding the four lines. The next topic on that page describes the Yūrakuchō Line. We excluded those design rules as evidence for the Ōtemachi installation. |
| Width of the former bank passage | The transport ministry’s [Ōtemachi Tower plans, pp. 26–27](https://www.mlit.go.jp/toshi/content/001351569.pdf#page=2) identify the Tōzai–Marunouchi transfer route and record its widening from 4 to 8 m. The long segment in [the game](../Assets/Scripts/Tokyo/OtemachiPlan.cs) is 5.6 m wide. The report does not establish the extent of the 4 m section in October 1980. The 5.6 m dimension reported for the Chiyoda concourse below is a separate measurement. |
| Former Fuji Bank junction | Araki, Sugimoto and Tsutiya published their [study of sign recognition](https://www.jstage.jst.go.jp/article/aijsaxx/316/0/316_KJ00004647101/_article/-char/en) in 1982. [Figure 10, p. 85 and section 3-2, p. 86](https://www.jstage.jst.go.jp/article/aijsaxx/316/0/316_KJ00004647101/_pdf/-char/ja#page=7) document a 55 m section with a plan and 17 views from September 1977. The model follows the side branch, offset, central handrail, intermediate landing and concentration of signs near decisions. Individual photo locations and steps are approximate. |
| Marunouchi | The [Marunouchi construction history, lower volume](https://metroarchive.jp/ebook_marunouchi_ge/) pp. 211, 214–215 and 221, especially photos 15 and 16, informed the two facing platforms, 4.8 m structural height, exposed beams, brown column finishes, wall seats, steel sign frames, ticket windows and Tokyo-end announcement booth. |
| Chiyoda interiors | The [Metro Archive’s 1971 photograph and caption](https://metroarchive.jp/pic_year/year1970/6000%E7%B3%BB%E8%BB%8A%E4%B8%A1%E3%81%AE%E5%86%85%E9%83%A8.html) document woodgrain panels and an unobstructed passage between cars on the 6000 series. The fictional cars use lighter panels. Their fabric colour, floor reflections and degree of wear remain estimates. |
| Original Marunouchi lighting | An October 1956 engineering article documents the Ōtemachi installation. Figure 20 shows continuous rows at the ticket hall, figure 21 shows the platform and figure 22 covers an entrance staircase. It reports 220 lux on the platform under both ceiling heights. [Mitsubishi Electric technical journal, p. 678, figures 20–22](https://www.giho.mitsubishielectric.co.jp/giho/pdf/1956/5610.pdf#page=40) |
| Chiyoda and connecting passages | The [Chiyoda construction history](https://metroarchive.jp/ebook_chiyodasen/) pp. 559 and 679–680, figure 79 and photo 12, describes a 210 m island 7.4–10 m wide, stairs at the ends and centre, and escalators. The model uses a constant 9.34 m width, derived from the reported area of 1,961.8 m². It uses the documented 5 m Ōtemachi Building passage, 8.2 m link toward Tōzai and roughly 5.6 m north–south concourse. The location and upward direction of the single working escalator are design choices. |
| Tōzai | The [Tōzai construction history](https://metroarchive.jp/ebook_tozaisen/index_h5.html) pp. 563–564 and 575–576 records a B3 island, B2 circulation, the former bank connection, lacquered tubular columns, aluminium ceiling treatments and granite steps. The game represents the interchange portion of the longer promenade. The [station photo archive](https://metroarchive.jp/otemachi/) includes records from the Tōzai and Chiyoda openings. |
| Ōte opening | [Figure 11, left diagram on p. 87](https://www.jstage.jst.go.jp/article/aijsaxx/340/0/340_KJ00003751071/_pdf#page=7) labels the opening at 大手町 大手口 as 500 cm wide. This diagram plots where people looked for directions. The 560 cm annotation on the right belongs to Sukiyabashi. The five-metre measurement applies only at the opening. Its precise alignment to the playable passage is unresolved. |
| Tōzai west exit | Okuyama and colleagues published [the survey method and observation areas on p. 83](https://www.jstage.jst.go.jp/article/aijsaxx/340/0/340_KJ00003751071/_pdf/-char/ja#page=3) in 1984. They worked from plans at 1∶200 with entrances, signs and ticket offices marked. [Figures 4–5 on p. 84](https://www.jstage.jst.go.jp/article/aijsaxx/340/0/340_KJ00003751071/_pdf/-char/ja#page=4) show how pedestrians moved through area 7. Use these for the [west hall comparison](StationCrowds.md#west-hall-comparison). The original plans and survey paths are absent from the game assets. |
| Tōzai promenade | Tatsuya Edakubo’s [2019 account and annotated section from the Tōzai construction history](https://danro.bar/12743561-2/) show why the passage between the ticket halls dips beneath the Marunouchi tunnel and rises again. The section establishes the crossing. The article’s photographs show the renovated passage. |
| Mita | The [municipal chronology](https://www.kotsu.metro.tokyo.jp/about/ayumi/subway.html) dates the service. The [December 1972 engineering account, printed p. 47, table 1](https://jcmanet.or.jp/bunken/wp-content/uploads/1972/jcma-1972_12.pdf#page=55) lists a B2 island 9 m wide and 165 m long at 大手町, seven entrances and four escalators. It describes the common structure with Chiyoda. The 0.8.6 [platform model](../Assets/Scripts/Tokyo/OtemachiPlan.cs) adopts those island dimensions in place of the previous 9.5 × 170 m estimate. The construction record does not confirm the dimensions in October 1980 or the exact locations of stairs, gates and finishes. The [modern diagram](https://www.kotsu.metro.tokyo.jp/subway/stations/otemachi.html) is useful for comparing levels only. |
| Hanzōmon construction | The [March 1980 construction report, printed pp. 21 and 23–24](https://jcmanet.or.jp/bunken/wp-content/uploads/1980/jcma-1980_03.pdf#page=31) places the end of passenger service at Nagatachō. Table 2 and the description of 大手町四工区 identify work on two tunnels crossing the Tōzai, Chiyoda and Mita lines. That supports the four passenger lines in this scene. The report does not locate temporary walls or diversion signs in October. |
| Signs | The [1972 pictures and later design history](https://www.ecomo.or.jp/barrierfree/benkyo/result/pdf/20150528_001.pdf#page=1), the 1973 work described in the Chiyoda history and [Tokyo Metro’s account of sign design](https://www.tokyometro.jp/corporate/newsletter/metroNews20150317_54.pdf#page=1) informed the hanging clock, coloured rings and arrow panels. The bilingual wording and wall diagrams are original navigation aids for this game. |
| District connections | [Kasuya, figure 6 and text on p. 25](https://www.jstage.jst.go.jp/article/jares/34/2/34_18/_pdf#page=8) give a retrospective view of the underground network in 1972. The Gyōkō-dōri parking conversion dates from 1997. Keep that later route out of the 1980 walk. This district diagram cannot locate individual stair landings or ticket gates. |
| Limits of the network | The [station development diagrams](https://www.jttri.or.jp/docs/0526_shiryo-2.pdf#page=39) distinguish the four earlier lines from the later Hanzōmon extension and redevelopments. The model excludes the fifth line, modern station codes and platform doors. |

![Reconstructed junction near the bank passage, looking toward Tōzai](OtemachiPassage.png)

## Where the model makes estimates

The north–south and east–west axes are straightened. Relative platform positions use the [modern railway alignment data](../Licenses/Tokyo1980.txt) as a starting point. Exact tunnel alignments, walks between measured sections, vertical separations, individual stair positions, platform numbering, surface wear and 1980 advertisements remain estimates. All platforms use a 5.28 m difference between adjacent levels for the walking model. The operators, trains and advertising are fictional. The reference photos and original drawings are not packaged as artwork.

The model shifts the crossing east of the straightened Marunouchi axis to clear the west Tōzai stairwell. Each short flight has six 160 mm risers and 320 mm treads. The 0.96 m drop, 11.2 m between slopes, low ceiling, handrails, trim and lighting are reconstruction estimates. The two Mercury sculptures described in the later account are omitted.

The through routes, stairs and gates are walkable. Street exits, adjacent building interiors and the rest of the walk to Tokyo Station are outside the model. Window 3 issues the optional paper fare for Tokyo. The other ticket windows are scenery and the transfer gates remain open. The train on the active line follows a simulated service interval. Walking into another line selects its service. The time of day and the passenger's view carry across the change. The people use the game's stylized rig.

![Mita island looking toward the south](OtemachiMita.png)

The two enamel railway scenes in the Tōzai dip are original decorative artwork. The ticket trays, lock plates, louvres, lights and sign placement are artistic estimates. They have no effect on the surveyed passage alignment or on walkable space.

## Lighting and reflections

![Light and tile detail in the B2 pedestrian passage](OtemachiLightHall.jpg)

The 1956 photographs provide an earlier reference for the direction of the lamp runs and reflections on the floor. The game uses original twin-tube fittings. The archive shows acrylic covers in the ticket hall. We have no evidence that the same covers, lamp output or spacing survived into October 1980. The model approximates the appearance. Screen brightness cannot establish illuminance in lux.

Each platform, transfer hall and staircase has a [local light map](../Assets/Scripts/Tokyo/OtemachiLighting.cs). It stores the strength and direction of the light from the tube positions along with a highlight near each fitting. The map moves with the station when the traveller changes lines. The floor material shares the live camera texture so reflected trains and passengers move with the scene. The existing contact masks still darken column bases and counters. Low leaves the additional lighting off. Balanced adds the light maps. High and Ultra also shade pressed panels, grout and wear.

For comparison, start on the Marunouchi platform and look past the brown columns toward the open train doors. Turn **Reflections** off, then switch to High. Look for the doorway in the polished floor. Follow the route to the Tōzai underpass. The lower lamps should stay with the lowered ceiling. Check both directions after a transfer, including the Mita ceiling and the Chiyoda escalator. Test rapidly turning near the stairs, where a planar mirror is disabled.

The [Edit Mode tests](../Assets/Tests/EditMode/OtemachiLightingTests.cs) check fixture directions, footprint limits and overlapping sources. The [scene test](../Assets/Tests/PlayMode/OtemachiFixturesTests.cs) checks five platform sections, two hall meshes and twelve flights while changing lines and quality presets. The visual comparison in `Builds/LightingTest/Review.html` uses a fixed camera and a 1920 × 1080 render target. The film uses scripted movement at fixed time steps.

### Passing other passengers

In 0.8.6, select **Settings → Graphics → Station crowds → Busy** and set **Surface detail** to Balanced or above. Stand to one side of the central Chiyoda stairs. Watch a commuter’s eyes as they approach the steps, then turn towards the platform lights. Compare the shadow under the hairline with the small highlight in each eye. On the train, look for the [different rhythms of a reader and a standing passenger](Passengers.md#where-passengers-look-in-084).

The [station crowd](../Assets/Scripts/Tokyo/OtemachiCrowd.cs) measures each walker’s position against the player’s feet, including the height difference on stairs. Beyond 8 m it uses a lighter head without animated eyes. On the way back, full detail returns below 6.5 m. The gap helps avoid repeated switches near the boundary. Watch for a change in the hair outline at either threshold. The finer eye and hair shading fades separately with distance from the camera. These are rendering choices. They do not change the [historical traffic estimates](StationCrowds.md#what-moves) or which corridors people use.

For a close comparison, use `Builds/MitaTest/PreviousRiders` (0.8.5) and `Builds/MitaTest/Riders` (0.8.6). Compare each folder’s `report.json` for the same commuter, position and viewing angles before inspecting the two images per line. Start with `C0.png` and `C1.png` for Chiyoda. Follow the silhouette from the hair above the ear to the collar and the top of the sleeve. The [capture procedure](#light-on-commuters) stops the clock. Check blinking, changing distance and movement separately in play.

In 0.6.4 the highlights on a nearby passenger’s hair follow the comb direction on the model. Fine skin detail falls away as it becomes smaller than a pixel. The [shader](../Assets/Resources/Showa/Passenger.shader) keeps the effect confined to the passenger. Use `Builds/SampleTest/Review.html` to compare eight matching 0.6.3 and 0.6.4 views. In each shot the cropped head area changed more than a reference patch. See `Verification/Shading.json` in the same folder for the pixel differences. The two reviewers disagreed on whether the change was perceptible. The faces and hair remain stylized.

When two friends walk through the same spot, the camera can pass through a head or shoulder. The other person’s mesh and handheld map now disappear when the lens enters that space. A five-centimetre margin prevents flicker as they separate. This changes rendering only. Neither person loses the other’s directions, voice settings or place on the train.

### Light on commuters

![The Marunouchi wall and the passenger’s red scarf at Ōtemachi](RedScarf.jpg)

At Balanced surface detail and above, skin, hair and cloth use the same fluorescent light map as the platform. The map follows the platform through a change of line. The two Marunouchi platforms share the same lamp spacing. Both sides sample their nearest row. The effect fades at the edge of the platform and above the stairs. The carriage, portrait editor and other stations retain their own lighting.

Use the divider in `Builds/SignalTest/Review.html` to compare 0.6.2 and 0.6.3. The eight views use existing people from the station simulation. The [capture tool](../Tools/PlatformProbe.cs) places the observer near the traveller. It does not move the traveller or add a portrait pose. Repeat the current set in a fresh folder on this Mac with the game closed.

```sh
python3 -B Tools/check_platforms.py --walkers --captures /tmp/nsj-walkers
```

The player runs silently at 1920 × 1080 with Ultra quality, a 50° field of view, Busy crowds, camera sway off and the simulation paused. The report records the camera position, viewing angle, commuter index and file checksum. Matching these poses makes visual comparison possible. The characters are still stylized.

In the 0.6.3 Mac trial all eight sampled jacket and face areas changed more than patches of the background. The first comparison at Low had a small difference on Chiyoda, averaging 0.57 levels per channel on a scale of 0 to 255. The same difference appeared between two captures of 0.6.2. Each of the four new Low images then matched the second 0.6.2 run byte for byte. The crop bounds, channel differences and Low checksums are in `Builds/SignalTest/Verification/Lighting.json`.

### Outside the carriages

In 0.8.6, stand near the train on your track and turn slowly toward its windows. With High or Ultra reflections, look for the columns and passers-by in the glass. Step back or turn parallel to the car to see the effect fade. Check whether a reflection can be mistaken for someone inside. Compare the rounded rubber seals, brushed metal and the red paint in the [matched views and silent film](Coachwork.md#watch-in-motion).

### Inside the carriages

Under **Settings → Graphics**, select **High** or **Ultra** and board a train at Ōtemachi. Face down the aisle, then turn towards the first seat by an open door. The wear on the floor runs both along the aisle and across each threshold. The shadows stop at the ends of the benches. Look for the shadow at the foot of each rail and the highlight on the rolled edge of the seat. The finishes and wear are artistic estimates. No photograph establishes that exact pattern in October 1980.

![The open Chiyoda carriage looking along the aisle](ChiyodaAisle.png)

In `Builds/ArrowTest/Review.html` choose **Carriages**. Compare 0.6.9 on the left with 0.7.0 on the right. The menu has an aisle view and a seat view for each of the four lines. Both builds used Ultra at 1920 × 1080 with a 66° field of view, the clock stopped, and the HUD hidden. The [capture script](../Tools/check_platforms.py) accepts `--saloon` for these eight views. Compare the recorded positions and angles in `Earlier/report.json` and `Saloon/report.json` before attributing a change to the materials.

To check for changes in the aisle and doorway floors, run this command from the project root with both sets of frames present.

```bash
python3 -B Tools/platform_pixels.py Builds/ArrowTest/Earlier Builds/ArrowTest/Saloon
```

The [comparison](../Tools/platform_pixels.py) verifies matching camera records and image hashes before measuring the floor. It uses the other side of the image for the Marunouchi doorway. The report in `Verification/Carriages.json` confirms a visible difference in all eight areas. The amount of change cannot tell you which looks more realistic.

### Platform edges and overhead fittings

In 0.7.6, look down by an open door. The [platform surface](../Assets/Resources/Showa/Materials.shader) has recessed strips beside the track, joints between the blocks and a worn painted stripe. At High or Ultra surface detail, look closely at the fasteners along the rim. Look up over the train for the narrow conduits and angled ventilation slats beside the paired fluorescent tubes. These are [modelled details](../Assets/Scripts/Tokyo/OtemachiStructure.cs). Their placement and wear are artistic estimates.

Compare `Builds/DetailTest/Before` (0.7.5) and `Builds/DetailTest/Edge` (0.7.6). Each folder has two images per line. **M0**, **T0**, **C0** and **I0** show the threshold. The corresponding **1** views show the fittings above. Both sets used the same camera records, a stationary train with open doors, Ultra quality, no crowds and a hidden interface at 1920 × 1080 on Metal. The selected areas changed in all eight pairs. See `Builds/DetailTest/Verification/EdgePixels.json`. These comparisons cannot establish historical accuracy.

Use the first command to capture a fresh set on a Mac. The second checks the archived pair, including camera positions and image hashes.

```sh
python3 -B Tools/check_platforms.py --edge --captures /tmp/nsj-otemachi-edge-076
python3 -B Tools/platform_pixels.py --edge Builds/DetailTest/Before Builds/DetailTest/Edge
```

### A softer reflection on the station floor

In the 0.8.6 gallery, choose **High** and compare the floor with reflections off. Notice the light from the tubes just beyond the stairs. Abrasion now spreads and softens the reflected light on station terrazzo. The [shader](../Assets/Resources/Showa/Materials.shader) anchors the variation to the surface. The rain treatment on outdoor platforms is separate.

The [comparison tool](../Tools/check_polish.py) measures the mean absolute RGB difference in the same strip with reflections on and off. Compared with 0.8.5, that difference fell by 17.3% on Marunouchi, 18.0% on Tōzai, 19.3% on Chiyoda and 22.5% on Mita. Reflections remained visible on all four platforms. All four camera positions matched. Mita also has different geometry, so its measurement includes a change in scenery. These percentages describe image differences, not physical reflectance.

```sh
python3 -B Tools/check_polish.py Builds/TailorTest/Presets Builds/MitaTest/Presets
```

### Compare the four platforms

![Chiyoda at High, with the green train, transfer signs and escalator reflected in the platform floor](ChiyodaStudy.jpg)

For 0.8.8, open `Builds/CursorTest/Presets/index.html` on the development Mac. The earlier 0.8.3 gallery is in `Builds/VistaTest/Presets/`. Choose a platform and drag the divider to compare two quality presets. **Floor detail** magnifies the same area on both sides. Each PNG link opens the original frame. The gallery works offline.

- **Floor reflections** holds the other controls at High. Look for the red train in the Marunouchi floor and the three transfer signs on Chiyoda. Reflections off still leaves a highlight from each light fitting.
- **Surface · Low to Balanced** and **Surface · Balanced to High** keep the rest of the settings at High with reflections off. For the second pair, choose **Wall detail 2×**. Drag the divider along the wall above the posters. The button returns to the floor for the other comparisons.
- **Shadows** sets the directional sunlight shadows. Underground, the fixtures and local shading account for much of the light and shade. Try Reflections and Surface detail there first.

To reproduce all 28 captures in a new folder on a Mac desktop, run the following from the repository root.

```sh
python3 -B Tools/check_platforms.py --captures /tmp/nsj-otemachi-views
```

The [probe](../Tools/PlatformProbe.cs) runs only in a temporary macOS player with the mixer disabled. It fixes the first-person viewpoint and train position, pauses the simulation and checks scale, detail, reflection state and image dimensions. [Floor checks](../Tools/platform_pixels.py) compare strips of paving in the two controlled pairs. They catch unchanged output. A visible change alone cannot establish accurate lighting or a faithful historical reconstruction.

For each preset the table in the viewer shows the median and 95th percentile of 120 frame intervals after 32 warm-up frames. The hidden Metal player runs uncapped at 1920 × 1080 with normal crowds and the interface hidden. No file encoding is timed. Use these short observations to compare the cost of the settings on the test machine. Measure a visible, moving journey before setting minimum hardware requirements.

### Sample frame intervals

Run this from a local Mac checkout using new output paths. The probe builds in a temporary project with a separate app identifier and disabled sound. The first launch checks camera renders and times a short pan at each preset. The following two launches exercise the window settings and verify persistence.

```sh
python3 -B Tools/check_mac_window.py --timings Frames.json --menus Menus --report Window.log
```

For 0.8.7 the same Mac ran four consecutive passes in the order 0.8.7, 0.8.6, 0.8.6 and 0.8.7. Open `Timings.json`, `ReferenceA.json`, `ReferenceB.json` and `TimingsAlone.json` in `Builds/ThresholdTest/Verification/` in that order. Each pass sampled the same four views on all four presets. Each cell below gives the range across the two Ultra runs of that build, in milliseconds per frame.

| Version | Platform median | Platform 95th | Passage median | Passage 95th |
| --- | ---: | ---: | ---: | ---: |
| 0.8.7 | 8.07–8.48 | 11.97–16.42 | 4.71–4.76 | 7.83–9.43 |
| 0.8.6 | 7.86–7.98 | 11.76–12.14 | 4.62–4.67 | 7.15–8.32 |

The two views include commuters. The local two-player trip continued during all four passes. These short runs measure the whole scene. They cannot isolate the sleeve geometry or predict sustained performance. The frame counter in the settings capture was taken while other tests were active.

**0.8.7 on the development Mac.** The offline Metal player ran hidden at 1280 × 720, uncapped with Busy crowds. The table gives median / 95th percentile in milliseconds per frame, based on 120 intervals per view after 36 warm-up frames. The [timing probe](../Tools/WindowProbe.cs) checked the exterior reflection during the platform pan at High and Ultra. It also checked that the other scenes had cleared that image.

| Preset | Marunouchi platform | Chiyoda passage | Marunouchi window | Yamanote in rain |
| --- | ---: | ---: | ---: | ---: |
| Low | 1.91 / 2.78 | 1.19 / 2.35 | 0.87 / 1.06 | 0.86 / 1.95 |
| Balanced | 4.25 / 9.12 | 2.33 / 7.09 | 1.52 / 4.21 | 1.46 / 4.58 |
| High | 5.70 / 11.42 | 2.86 / 6.97 | 1.92 / 5.65 | 1.77 / 2.82 |
| Ultra | 8.48 / 16.42 | 4.76 / 9.43 | 3.38 / 8.12 | 3.22 / 7.19 |

Try Balanced reflections first if the platform slows down. That retains the live cabin view when riding. The short samples in `Builds/ThresholdTest/Verification/Timings.json` include the whole preset and other activity on this machine. Compare them with a visible, extended session on the intended hardware before setting defaults or minimum specifications. In the separate [settings test](CameraControls.png), timeout and cancellation restored 1280 × 720, then confirmation kept the 1024 × 576 window and 70° field of view through a restart.

For 0.8.6 the same Mac ran four consecutive passes in the order 0.8.6, 0.8.5, 0.8.5 and 0.8.6. Open `Timings.json`, `ReferenceA.json`, `ReferenceB.json` and `TimingsAlone.json` in `Builds/MitaTest/Verification/` in that order. Each pass sampled the same four views on all four presets. Each cell below gives the range across the two Ultra runs of that build, in milliseconds per frame.

| Version | Platform median | Platform 95th | Passage median | Passage 95th |
| --- | ---: | ---: | ---: | ---: |
| 0.8.6 | 8.45–8.51 | 11.30–14.05 | 4.60–4.75 | 8.03–9.70 |
| 0.8.5 | 7.92–8.13 | 11.54–11.75 | 4.49–4.55 | 7.13–7.57 |

The two views include commuters. Two other players were running the local journey test during all four passes. These short runs measure the whole scene. They cannot isolate the new floor or face shading or predict sustained performance. The frame counter in the settings capture was taken while other tests were active.

**0.8.6 on the development Mac.** The offline Metal player ran hidden at 1280 × 720, uncapped with Busy crowds. The table gives median / 95th percentile in milliseconds per frame, based on 120 intervals per view after 36 warm-up frames. The [timing probe](../Tools/WindowProbe.cs) checked the exterior reflection during the platform pan at High and Ultra. It also checked that the other scenes had cleared that image.

| Preset | Marunouchi platform | Chiyoda passage | Marunouchi window | Yamanote in rain |
| --- | ---: | ---: | ---: | ---: |
| Low | 1.87 / 2.97 | 1.10 / 1.65 | 0.84 / 1.01 | 0.84 / 0.99 |
| Balanced | 4.17 / 8.72 | 2.27 / 4.19 | 1.51 / 2.59 | 1.40 / 2.75 |
| High | 5.62 / 10.99 | 2.91 / 6.13 | 1.90 / 4.71 | 1.83 / 4.25 |
| Ultra | 8.51 / 14.05 | 4.75 / 9.70 | 3.42 / 5.47 | 3.19 / 6.54 |

Try Balanced reflections first if the platform slows down. That retains the live cabin view when riding. The short samples in `Builds/MitaTest/Verification/Timings.json` include the whole preset and other activity on this machine. Compare them with a visible, extended session on the intended hardware before setting defaults or minimum specifications. In the separate [settings test](CameraControls.png), timeout and cancellation restored 1280 × 720, then confirmation kept the 1024 × 576 window and 70° field of view through a restart.

For 0.8.5 the same Mac ran four consecutive passes in the order 0.8.5, 0.8.4, 0.8.4 and 0.8.5. Open `Timings.json`, `ReferenceA.json`, `ReferenceB.json` and `TimingsAlone.json` in `Builds/TailorTest/Verification/` in that order. Each pass sampled the same four views on all four presets. Each cell below gives the range across the two Ultra runs of that build, in milliseconds per frame.

| Version | Platform median | Platform 95th | Passage median | Passage 95th |
| --- | ---: | ---: | ---: | ---: |
| 0.8.5 | 7.14–7.28 | 8.78–8.80 | 4.29–4.36 | 5.48–5.54 |
| 0.8.4 | 7.22–7.23 | 8.78–8.84 | 4.32–4.33 | 5.56–5.57 |

The two views include commuters. These short runs measure the whole scene. They cannot isolate the new cloth shading or predict sustained performance. The frame counter in the settings capture was taken while other tests were active.

**0.8.5 on the development Mac.** The offline Metal player ran hidden at 1280 × 720, uncapped with Busy crowds. The table gives median / 95th percentile in milliseconds per frame, based on 120 intervals per view after 36 warm-up frames. The [timing probe](../Tools/WindowProbe.cs) checked the exterior reflection during the platform pan at High and Ultra. It also checked that the other scenes had cleared that image.

| Preset | Marunouchi platform | Chiyoda passage | Marunouchi window | Yamanote in rain |
| --- | ---: | ---: | ---: | ---: |
| Low | 1.89 / 2.68 | 1.13 / 1.63 | 0.85 / 1.00 | 0.84 / 0.97 |
| Balanced | 4.06 / 4.80 | 2.17 / 3.21 | 1.49 / 1.67 | 1.41 / 1.58 |
| High | 5.61 / 6.76 | 2.68 / 3.91 | 1.87 / 2.04 | 1.74 / 1.96 |
| Ultra | 7.28 / 8.78 | 4.36 / 5.48 | 3.37 / 3.60 | 3.13 / 3.40 |

Try Balanced reflections first if the platform slows down. That retains the live cabin view when riding. The short samples in `Builds/TailorTest/Verification/Timings.json` include the whole preset and other activity on this machine. Compare them with a visible, extended session on the intended hardware before setting defaults or minimum specifications. In the separate [settings test](CameraControls.png), timeout and cancellation restored 1280 × 720, then confirmation kept the 1024 × 576 window and 74° field of view through a restart.

**0.8.4 on the development Mac.**

The four consecutive passes used builds 0.8.4, 0.8.3, 0.8.3 and 0.8.4, in that order. Open `Timings.json`, `ReferenceA.json`, `ReferenceB.json` and `TimingsAlone.json` in `Builds/GazeTest/Verification/` for the intervals. Both builds used the same 16 camera and preset combinations. Other processes, including two local passengers, were running.

At Ultra on the platform the medians overlapped (8.00–8.15 ms for 0.8.4 and 8.07–8.16 ms for 0.8.3). The 95th percentiles were slightly slower in 0.8.4 on the platform (10.85–10.92 vs 10.40–10.61 ms) and in the Chiyoda passage (7.52–7.67 vs 6.95–6.97 ms). The lighter head meshes reduce vertex counts. These trials do not establish an overall speedup or isolate the cost of eye animation.

The offline Metal player ran hidden at 1280 × 720, uncapped with Busy crowds. The table gives median / 95th percentile in milliseconds per frame, based on 120 intervals per view after 36 warm-up frames. The [timing probe](../Tools/WindowProbe.cs) checked the exterior reflection during the platform pan at High and Ultra. It also checked that the other scenes had cleared that image.

| Preset | Marunouchi platform | Chiyoda passage | Marunouchi window | Yamanote in rain |
| --- | ---: | ---: | ---: | ---: |
| Low | 1.92 / 4.81 | 1.22 / 2.75 | 0.83 / 1.01 | 0.86 / 1.00 |
| Balanced | 4.13 / 7.63 | 2.21 / 3.41 | 1.49 / 1.72 | 1.42 / 2.45 |
| High | 5.83 / 9.14 | 2.86 / 4.79 | 1.91 / 3.70 | 1.75 / 2.10 |
| Ultra | 8.15 / 10.85 | 4.53 / 7.67 | 3.40 / 5.24 | 3.22 / 5.25 |

Try Balanced reflections first if the platform slows down. That retains the live cabin view when riding. The short samples in `Builds/GazeTest/Verification/Timings.json` include the whole preset and other activity on this machine. Compare them with a visible, extended session on the intended hardware before setting defaults or minimum specifications. In the separate [settings test](CameraControls.png), timeout and cancellation restored 1280 × 720, then confirmation kept the 1024 × 576 window and 70° field of view through a restart.

**0.8.3 on the development Mac.** The offline Metal player ran hidden at 1280 × 720, uncapped with Busy crowds. The table gives median / 95th percentile in milliseconds per frame, based on 120 intervals per view after 36 warm-up frames. The [timing probe](../Tools/WindowProbe.cs) checked the exterior reflection during the platform pan at High and Ultra. It also checked that the other scenes had cleared that image.

| Preset | Marunouchi platform | Chiyoda passage | Marunouchi window | Yamanote in rain |
| --- | ---: | ---: | ---: | ---: |
| Low | 2.50 / 4.64 | 1.58 / 3.39 | 0.89 / 1.59 | 0.92 / 2.67 |
| Balanced | 5.35 / 8.66 | 2.94 / 5.40 | 1.58 / 3.27 | 1.52 / 3.73 |
| High | 7.85 / 12.18 | 3.74 / 7.35 | 2.12 / 4.68 | 1.96 / 4.52 |
| Ultra | 10.66 / 15.74 | 5.19 / 9.20 | 3.91 / 7.96 | 3.64 / 6.73 |

Try Balanced reflections first if the platform slows down. That retains the live cabin view when riding. The short samples in `Builds/VistaTest/Verification/Timings.json` include the whole preset and other activity on this machine. Compare them with a visible, extended session on the intended hardware before setting defaults or minimum specifications. In the separate [settings test](CameraControls.png), timeout and cancellation restored 1280 × 720, then confirmation kept the 1024 × 576 window and 74° field of view through a restart.

**Second 0.8.3 run.** The first sample overlapped package verification. With that task complete, a separate 1,920-interval run in `TimingsAlone.json` measured Ultra 95th percentiles of 13.61, 8.33, 4.49 and 3.43 ms in the same column order. The platform still took longer than the 0.8.2 sample. These short runs use the same scene and camera settings but do not control machine load or thermals. Measure the platform again during a sustained visible session before drawing conclusions about the change.

**0.8.2 on the development Mac.** The offline Metal player ran hidden at 1280 × 720, uncapped with Busy crowds. The table gives median / 95th percentile in milliseconds per frame, based on 120 intervals per view after 36 warm-up frames. The [timing probe](../Tools/WindowProbe.cs) checked the exterior reflection during the platform pan at High and Ultra. It also checked that the other scenes had cleared that image.

| Preset | Marunouchi platform | Chiyoda passage | Marunouchi window | Yamanote in rain |
| --- | ---: | ---: | ---: | ---: |
| Low | 1.91 / 2.74 | 1.27 / 1.81 | 0.86 / 0.97 | 0.85 / 1.00 |
| Balanced | 4.27 / 5.07 | 2.17 / 3.23 | 1.49 / 1.67 | 1.39 / 1.54 |
| High | 6.04 / 8.11 | 2.79 / 3.81 | 1.87 / 2.06 | 1.76 / 1.98 |
| Ultra | 7.63 / 10.30 | 4.29 / 5.69 | 3.38 / 3.56 | 3.14 / 3.39 |

Try Balanced reflections first if the platform slows down. That retains the live cabin view when riding. The short samples in `Builds/LumenTest/Verification/Timings.json` include the whole preset and other activity on this machine. Compare them with a visible, extended session on the intended hardware before setting defaults or minimum specifications. In the separate [settings test](CameraControls.png), timeout and cancellation restored 1280 × 720, then confirmation kept the 1024 × 576 window and 70° field of view through a restart.

**0.8.1 on the development Mac.** The offline Metal player ran hidden at 1280 × 720, uncapped with Busy crowds. The table gives median / 95th percentile in milliseconds per frame, based on 120 intervals per view after 36 warm-up frames. The [timing probe](../Tools/WindowProbe.cs) checked the exterior reflection during the platform pan at High and Ultra. It also checked that the other scenes had cleared that image.

| Preset | Marunouchi platform | Chiyoda passage | Marunouchi window | Yamanote in rain |
| --- | ---: | ---: | ---: | ---: |
| Low | 1.99 / 2.89 | 1.27 / 1.74 | 0.87 / 1.05 | 0.85 / 1.02 |
| Balanced | 4.28 / 5.18 | 2.25 / 3.24 | 1.50 / 1.70 | 1.38 / 1.62 |
| High | 5.75 / 6.71 | 2.77 / 3.71 | 1.88 / 2.08 | 1.75 / 2.00 |
| Ultra | 7.49 / 9.05 | 4.40 / 5.73 | 3.40 / 3.60 | 3.19 / 3.42 |

Try Balanced reflections first if the platform slows down. That retains the live cabin view when riding. The short samples in `Builds/GripTest/Verification/Timings.json` include the whole preset and other activity on this machine. Compare them with a visible, extended session on the intended hardware before setting defaults or minimum specifications. In the separate [settings test](CameraControls.png), timeout and cancellation restored 1280 × 720, then confirmation kept the 1024 × 576 window and 74° field of view through a restart.

**0.8.0 on the development Mac.** The offline Metal player ran hidden at 1280 × 720, uncapped with Busy crowds. The table gives median / 95th percentile in milliseconds per frame, based on 120 intervals per view after 36 warm-up frames. The [timing probe](../Tools/WindowProbe.cs) checked the exterior reflection during the platform pan at High and Ultra. It also checked that the other scenes had cleared that image.

| Preset | Marunouchi platform | Chiyoda passage | Marunouchi window | Yamanote in rain |
| --- | ---: | ---: | ---: | ---: |
| Low | 2.68 / 5.05 | 1.67 / 2.40 | 0.87 / 1.28 | 0.88 / 1.89 |
| Balanced | 4.74 / 10.37 | 2.90 / 4.99 | 1.47 / 5.25 | 1.43 / 4.20 |
| High | 7.16 / 12.68 | 3.39 / 8.11 | 2.02 / 4.40 | 1.85 / 4.00 |
| Ultra | 8.88 / 14.42 | 4.90 / 8.55 | 3.47 / 5.97 | 3.25 / 7.17 |

Try Balanced reflections first if the platform slows down. That retains the live cabin view when riding. The short samples in `Builds/AutumnTest/Verification/Timings.json` include the whole preset and other activity on this machine. Compare them with a visible, extended session on the intended hardware before setting defaults or minimum specifications. In the separate [settings test](CameraControls.png), timeout and cancellation restored 1280 × 720, then confirmation kept the 1024 × 576 window and 70° field of view through a restart.

**0.7.9 on the development Mac.** The offline Metal player ran hidden at 1280 × 720, uncapped with Busy crowds. The table gives median / 95th percentile in milliseconds per frame, based on 120 intervals per view after 36 warm-up frames. The [timing probe](../Tools/WindowProbe.cs) checked the exterior reflection during the platform pan at High and Ultra. It also checked that the other scenes had cleared that image.

| Preset | Marunouchi platform | Chiyoda passage | Marunouchi window | Yamanote in rain |
| --- | ---: | ---: | ---: | ---: |
| Low | 2.76 / 6.86 | 1.53 / 4.09 | 0.90 / 1.77 | 0.91 / 1.83 |
| Balanced | 5.00 / 12.35 | 2.68 / 10.74 | 1.60 / 4.70 | 1.57 / 3.85 |
| High | 7.33 / 12.74 | 3.72 / 11.02 | 2.06 / 9.39 | 1.97 / 4.00 |
| Ultra | 12.32 / 31.30 | 6.65 / 17.54 | 3.75 / 15.57 | 4.31 / 16.60 |

Try Balanced reflections first if the platform slows down. That retains the live cabin view when riding. The short samples in `Builds/RailTest/Verification/Timings.json` include the whole preset and other activity on this machine. Compare them with a visible, extended session on the intended hardware before setting defaults or minimum specifications. In the separate [settings test](CameraControls.png), timeout and cancellation restored 1280 × 720, then confirmation kept the 1024 × 576 window and 74° field of view through a restart.

**0.7.8 on the development Mac.** The offline Metal player ran hidden at 1280 × 720, uncapped with Busy crowds. The table gives median / 95th percentile in milliseconds per frame, based on 120 intervals per view after 36 warm-up frames. The [timing probe](../Tools/WindowProbe.cs) checked the exterior reflection during the platform pan at High and Ultra. It also checked that the other scenes had cleared that image.

| Preset | Marunouchi platform | Chiyoda passage | Marunouchi window | Yamanote in rain |
| --- | ---: | ---: | ---: | ---: |
| Low | 1.89 / 2.76 | 1.17 / 1.59 | 0.85 / 0.98 | 0.85 / 1.01 |
| Balanced | 4.12 / 4.95 | 2.24 / 3.28 | 1.48 / 1.69 | 1.39 / 1.55 |
| High | 5.67 / 6.50 | 2.75 / 3.73 | 1.89 / 2.10 | 1.72 / 1.95 |
| Ultra | 7.30 / 8.77 | 4.28 / 5.57 | 3.41 / 3.64 | 3.20 / 4.27 |

Try Balanced reflections first if the platform slows down. That retains the live cabin view when riding. The short samples in `Builds/SatinTest/Verification/Timings.json` include the whole preset and other activity on this machine. Compare them with a visible, extended session on the intended hardware before setting defaults or minimum specifications. In the separate [settings test](CameraControls.png), timeout and cancellation restored 1280 × 720, then confirmation kept the 1024 × 576 window and 70° field of view through a restart.

**0.7.7 on the development Mac.** The hidden Metal player ran at 1280 × 720 with Busy crowds, the HUD hidden and no frame cap. Each cell gives the median and 95th percentile in milliseconds across 120 intervals after 36 warm-up frames. This test records the time between updates while panning the camera. It includes CPU scheduling and does not establish visible frame rate or sustained performance.

| Preset | Marunouchi platform | Chiyoda passage | Marunouchi window | Yamanote in rain |
| --- | ---: | ---: | ---: | ---: |
| Low | 1.86 / 2.74 | 1.17 / 1.58 | 0.85 / 1.01 | 0.84 / 1.01 |
| Balanced | 4.02 / 4.85 | 2.18 / 3.16 | 1.48 / 1.70 | 1.37 / 1.58 |
| High | 4.94 / 5.79 | 2.76 / 3.74 | 1.87 / 2.07 | 1.74 / 1.95 |
| Ultra | 6.19 / 7.24 | 4.25 / 5.49 | 3.38 / 3.61 | 3.11 / 3.42 |

The platform was the slowest of the four short pans at every preset. For the raw samples see `Builds/EnamelTest/Verification/Timings.json`. Test the same journey in a visible window on target hardware before setting minimum specifications.

A separate capped menu test at High showed 4 FPS in the first English screenshot during concurrent builds and 57 FPS when repeated with the editors closed. These are two individual readings. They do not isolate the effect of rendering quality. Both sets of ten localized screens are in `Builds/EnamelTest/GraphicsUnderLoad` and `Builds/EnamelTest/Graphics`. Both runs restored the prior window after cancellation and timeout and retained the confirmed settings through a restart.

These are 0.5.1 frame intervals in milliseconds. The native Metal test player ran hidden at 1280 × 720, with Busy crowds and the HUD hidden. Each cell gives the median and 95th percentile from 120 uncapped intervals after 36 warm-up frames.

| Preset | Marunouchi platform | Chiyoda passage |
| --- | ---: | ---: |
| Low | 3.93 / 13.49 | 2.42 / 8.27 |
| Balanced | 7.90 / 21.04 | 3.80 / 12.63 |
| High | 10.89 / 20.65 | 5.75 / 13.73 |
| Ultra | 13.72 / 28.57 | 8.99 / 20.68 |

The interval budget at 60 FPS is 16.67 ms. At Ultra, two platform intervals exceeded 33.33 ms. Other builds ran concurrently. These times include scheduling delays. They do not measure visible presentation or sustained play. Recheck in the foreground, on the intended hardware, at multiple resolutions and during real group rides. The archive in `Builds/LightingTest/Verification/Frames.json` has all the raw intervals.

The 0.5.3 run repeated the same two 1280 × 720 views and 120 intervals per preset. Values again show median and 95th percentile in milliseconds. See `Builds/PassengerMapTest/Verification/Frames.json`.

| Preset | Marunouchi platform | Chiyoda passage |
| --- | ---: | ---: |
| Low | 1.82 / 3.03 | 1.07 / 2.40 |
| Balanced | 4.35 / 6.33 | 2.12 / 3.42 |
| High | 5.24 / 7.21 | 2.55 / 4.18 |
| Ultra | 7.01 / 9.06 | 4.57 / 6.43 |

The recorded intervals were shorter than in the earlier run. Other processes, including Unity builds, ran concurrently. Differences in system load and the short measurement windows prevent attributing the change to a graphics optimization. Use a visible, extended ride on each target machine before setting minimum requirements.

In 0.5.4, the hidden Mac test player again recorded 120 intervals per preset and view at 1280 × 720, with Busy foot traffic. Each cell shows median / 95th percentile in milliseconds. Other Unity builds were running. The longer intervals call for a separate test under controlled conditions. These short captures cannot establish a sustained frame rate. The raw data is in `Builds/AkasakaTest/Verification/Frames.json`.

| Preset | Marunouchi platform | Chiyoda passage |
| --- | ---: | ---: |
| Low | 2.34 / 6.54 | 1.46 / 5.21 |
| Balanced | 5.13 / 12.28 | 2.84 / 6.72 |
| High | 7.14 / 14.52 | 3.31 / 8.92 |
| Ultra | 9.07 / 15.80 | 5.55 / 9.71 |

In 0.5.5, the same hidden 1280 × 720 Metal player also boarded two moving trains. These four views used Busy crowds, an uncapped frame rate, a 36-frame warm-up and 120 intervals per cell. Each cell gives the median and 95th percentile in milliseconds. Background work differed between runs. The timings include the full preset and cannot isolate the cost of the mirror or predict visible performance. See `Builds/WindowTest/Verification/Frames.json`.

| Preset | Red platform | Chiyoda passage | Red train window | Yamanote night rain |
| --- | ---: | ---: | ---: | ---: |
| Low | 1.72 / 2.44 | 1.01 / 1.61 | 0.81 / 0.92 | 0.82 / 0.99 |
| Balanced | 3.84 / 4.59 | 2.02 / 3.07 | 1.42 / 1.59 | 1.29 / 1.48 |
| High | 4.62 / 5.83 | 2.63 / 3.83 | 1.77 / 1.96 | 1.62 / 1.81 |
| Ultra | 5.90 / 7.46 | 4.02 / 5.30 | 3.24 / 3.44 | 2.95 / 3.20 |

In 0.5.6 the hidden 1280 × 720 Metal player repeated the four views with Busy crowds while other builds ran on this Mac. After 36 warm-up frames it measured 120 intervals per view and preset. Values give median / 95th percentile in milliseconds. Use the [passenger comparisons](Motion.md) to assess the poses separately. These intervals include scheduling and cannot predict a sustained frame rate. The raw samples are in `Builds/StrideTest/Verification/Frames.json`.

| Preset | Red platform | Chiyoda passage | Red train window | Yamanote night rain |
| --- | ---: | ---: | ---: | ---: |
| Low | 3.22 / 4.49 | 1.94 / 2.91 | 0.87 / 2.28 | 0.87 / 2.10 |
| Balanced | 5.97 / 7.53 | 3.02 / 4.62 | 1.55 / 2.89 | 1.40 / 3.03 |
| High | 6.58 / 8.58 | 4.23 / 6.26 | 1.95 / 4.09 | 1.86 / 3.53 |
| Ultra | 8.28 / 11.86 | 5.66 / 8.95 | 3.84 / 5.49 | 3.21 / 5.17 |

### Focus timing in 0.5.8

**Correction.** Discard the 0.5.7 timings. Its build logs show that URP stripped the blur shader. The [0.5.8 camera checks](Focus.md#desktop-builds) verify the retained passes on both targets and the effect on pixels in a standalone Mac player.

A separate [lens run](Focus.md#reproduce-the-checks) used the native Metal player at 1280 × 720 on High with Busy crowds, after the other builds had finished. The hidden window ran uncapped. The camera panned over a paused scene. Each of two cycles per scene measured Off, 2 m, 2 m and Off at f/2.8. Each pass recorded 120 real frame intervals after 36 warm-up frames. The table pools 480 intervals per cell in milliseconds. The 95th percentile uses the nearest rank.

| Scene | Off median | Off 95th | 2 m median | 2 m 95th |
| --- | ---: | ---: | ---: | ---: |
| Marunouchi platform | 4.351 | 5.142 | 4.528 | 5.343 |
| Marunouchi bench | 1.803 | 2.459 | 1.980 | 2.599 |

These samples include system scheduling and do not isolate GPU time, moving crowds, visible presentation or long sessions. The separate four-preset run included simultaneous builds. See `Builds/PostcardTest/Verification/Lens.json` and `Frames.json` for individual samples.

### Tunnel entrances

The [carriage view](Focus.md#inside-the-carriage) exposed daylight through a gap around the tracks as the train left Ōtemachi. The model now closes the space between and beside the bores at both ends of the four platforms. The new walls use the existing track clearances. They are estimates.

## Implementation and checks

[OtemachiMeet.cs](../Assets/Scripts/Tokyo/OtemachiMeet.cs) uses the station’s shared coordinates for group travel. A matching X and Z alone cannot identify a walking surface. It checks the floor, deck, landing, stair lane and clearances before selecting a position 0.68 or 1.02 metres from the other passenger. This accounts for the station structure and the chosen passenger. It does not reserve space against a third arrival. The normal four-line walk needs no roster or menu.

[OtemachiPlan.cs](../Assets/Scripts/Tokyo/OtemachiPlan.cs) defines the station in metres. [OtemachiWalk.cs](../Assets/Scripts/Tokyo/OtemachiWalk.cs) uses those bounds for movement. [OtemachiStructure.cs](../Assets/Scripts/Tokyo/OtemachiStructure.cs) and [OtemachiConcourse.cs](../Assets/Scripts/Tokyo/OtemachiConcourse.cs) create the platforms, openings, stairs, signs and halls.

[Edit Mode checks](../Assets/Tests/EditMode/OtemachiTests.cs) walk the circuit, cross the north bridge, ride the escalator and board both sides of each island. The [scene test](../Assets/Tests/PlayMode/TokyoJourneyTests.cs) starts on a train trip from Tokyo, walks through the bank passage and descends to Tōzai while keeping the same journey and passenger view.

The [underpass checks](../Assets/Tests/EditMode/OtemachiUnderpassTests.cs) enter from the Tōzai island and test both lanes, the return trip, handrail collisions and the heights accepted for fellow passengers in a group ride.
