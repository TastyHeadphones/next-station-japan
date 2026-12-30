# 御茶ノ水 · Ōchanomizu and the Kanda River

![The Kanda River seen through a Marunouchi car window, captured in Unity](Kanda.png)

## From the local to the rapid

[Follow one crossing in the full game](Crossing/Transfer.mp4) or open the [chapter viewer](Crossing/index.html) locally and choose **Footbridge**. Start on track 3 beside the yellow train. Go up the east stairs, follow the sign for tracks 1 and 2 and come down to the orange rapid at track 1. For a shorter change, ticket 11 stays on one island.

On ticket 11, arrive from Suidōbashi on track 3 and cross the island to track 4 for Kanda. For the free-roam walk from the same train, take the stairs towards the orange 1. **四ツ谷 Yotsuya** is the next stop of the rapid bound for **高尾 Takao**. Both bridges now show track numbers, next stops in Japanese and roman letters, and arrows pointing towards the opposite island. These signs follow the in-game timetable and station palette. Their exact placement and lettering in October 1980 remain unverified.

Choose **Signs & guide** in the viewer for the changes to both landings and the demo leaflet. The [separate wording study](Wayfinding.md#ochanomizu-wording-study) keeps the older bridge shots fixed in both groups. The new guide appears in the ten interface languages.

The silent film follows a scripted walk through the normal movement and boarding checks. It stops at the open door before boarding. The [capture tool](../Tools/check_river.py) checks 1,500 frames at 30 fps, including continuous positions, both changes in height and the boarding prompt. The camera is guided, so this cannot say whether a new player finds the way.

At normal density two people circulate over each bridge, and at the highest density four do. They use existing platform slots, separate lanes and both flights of 26 steps. Each passenger walks a continuous loop with rounded turns at the landings and below the stairs. Tests follow both ends through midnight. This is an interpretation of foot traffic, without historical passenger counts or surveyed pedestrian paths.

## Three views from the train

In **Lines & stations**, choose **御茶ノ水 · Ochanomizu**. For a first look, try **Daytime**, **Clear** and **Autumn** in **Settings**. Take a window seat and let the train run at normal speed. The subway crosses the river in just a few seconds.

| Line | Ride | Where to look |
| --- | --- | --- |
| JC · Chūō Rapid | Track 4 toward 神田 Kanda and 東京 Tokyo | Look left as the local line climbs across your path. Beyond the station roof, look for the high arch of 聖橋. |
| JB · Chūō–Sōbu Local | Track 3 toward 秋葉原 Akihabara | Watch the tracks separate, then follow the curve over the river and through the green steel arch above the road. |
| M · Marunouchi | Toward 淡路町 Awajichō and 荻窪 Ogikubo | Look right just after departure for Hijiribashi, or left toward the Sōbu crossing. Ride back toward 池袋 Ikebukuro for the reverse view. |

**The demo includes the M crossing.** The rapid and local trains you see from the subway are scenery in the demo. The full network lets you ride both and walk between their platforms. The M station is across the river. Use **Lines & stations** to switch between the national railway and subway here. The outside walk between them is beyond the playable station.

## Change trains on foot

The two island platforms each serve one direction. For a same-direction change, step off and walk across the island to the opposite edge. For a reversal, take either staircase marked **聖橋口** at the east end or **御茶ノ水橋口** at the west end. Cross the covered footbridge and descend to the other island.

| Full-game transfer ticket | First ride | Change at 御茶ノ水 | Final stop |
| --- | --- | --- | --- |
| 11 · Hijiribashi stamp | JB from 水道橋 Suidōbashi | Track 3 → 4 | JC to 神田 Kanda |
| 12 · Matsuzumichō stamp | JB from 秋葉原 Akihabara | Track 2 → 1 | JC to 四ツ谷 Yotsuya |

Choose **Transfer tickets** before starting a stamp journey. Alight at both the interchange and the printed destination. The tracks follow the [documented platform directions](https://stationjr.nengu.jp/JR_higashinihon/st0025.html). JC, JB and M are guide abbreviations. The [October 1980 network](Tokyo1980.md) uses fictional company names and modified trains.

## Preview ticket 11 in the demo

Complete any of the eight transfer tickets in the offline demo to earn your first transfer stamp. Finish any transfer or paper ticket in progress, then open **Transfer tickets**. On the keyboard, **K** opens the ticket book and **P** opens **Full game preview**. With a mouse, click **Full game preview**.

**Using a controller in 0.8.8** · In the ticket book, move left or right with the D-pad or either stick to choose a playable journey. The gold ticket is selected. **A** starts that journey. To browse the preview instead, press **Y**. If you switch from the mouse or keyboard by pressing **A**, the first press reveals the button prompts. A fresh press activates the highlighted choice.

The three photographs follow the [yellow local from Suidōbashi](PadLocal.png), the change at Ōchanomizu and the orange rapid at Kanda. Turn pages with the on-screen arrows, **←** and **→**, left or right on the controller, or the shoulder buttons **LB** and **RB**. To go straight from the first photo to the guide, turn one page left.

![Page two of the demo preview shows the yellow local and orange rapid on opposite sides of the same island at Ōchanomizu. Walk from track 3 to track 4.](Preview11.png)

Page four, **Change trains on foot**, opens on side A. Read the middle station in each row to find the interchange. The gold keys **1–5** or the controller’s green **A** open [enlarged tickets](#read-the-enlarged-tickets). The underline at the top right marks which side you are reading. The two digits on the right identify the ticket. The right column names the onward service. For ticket 02 at Ōtemachi, look for **C · Chiyoda** and follow the green rings toward track 5. The demo also lets you ride through Tokyo Station on the Marunouchi Line. Changing there on foot requires the full game.

**Read the small diagram from left to right.** The first dot is the train you leave. The second is the one you catch. A flat line means you can walk across the same platform. Steps show where the walk goes up or down. The drawing simplifies each route. It shows neither distance nor individual stair counts. The tip beside it gives you something to look for along the way.

![Five transfer examples on page four. The first row shows Tokyo to Hibiya via Ōtemachi. The four lower rows show the extra walks in the full game.](TransferGuide.png)

| Ticket | Walk | What to look for | Availability |
| --- | --- | --- | --- |
| 02 | Ōtemachi · M → C | Green rings to track 5 | Demo and full game |
| 09 | Shinjuku · M → S | Cross the [west plaza](ShinjukuWalk.md), find the 新線 gates and descend to B5 | Full game |
| 11 | Ōchanomizu · JB → JC | Cross from track 3 to 4 on one island, without stairs | Full game |
| 13 | Tokyo · M → JO | Pass the [shop windows](TokyoCentral.md#behind-the-glass) and head down to track 1 on B5 | Full game |
| 15 | Akasaka-mitsuke · M → G | Pass the [paired columns](Akasaka.md) on the upper island to reach the gold train | Full game |

Choose **Turn to side B**, press **F** or use gamepad **X**. The controller highlight stays at the same interchange while the journeys change. On side B, **Turn to side A** takes you back. The guide shows ten examples in total, two from the eight demo tickets and all eight additional full-game tickets. To start a trip, leave the preview and select a playable ticket.

![Side B shows the second example for each interchange](TransferReturn.png)

| Ticket | Change trains at | Start | Destination | Availability |
| --- | --- | --- | --- | --- |
| 01 | Ōtemachi · T → M | Nihombashi | Tokyo | Demo and full game |
| 10 | Shinjuku · S → M | Shinjuku-sanchōme | Nakano-sakaue | Full game |
| 12 | Ōchanomizu · JB → JC | Akihabara | Yotsuya | Full game |
| 14 | Tokyo · JO → M | Shin-nihombashi | Ginza | Full game |
| 16 | Akasaka-mitsuke · G → M | Aoyama-itchōme | Yotsuya | Full game |

## Read the enlarged tickets

On the keyboard, press the **gold number** above the magnifier to enlarge that row. The keys stay in place when you turn the guide over. For example, **2** opens ticket **09** on side A and **10** on side B.

With a mouse, click anywhere on the row, including its stamp or ticket number. Clicking **Enlarge row** at the top opens the first example.

In the [controller view](PadTransfers.png), tap up or down on the D-pad or either stick. The gold band moves one row at a time. Hold to repeat. Look for the single green **A** on the highlighted row, then press **A** to read that ticket. For Ōchanomizu, start at the top of side A and move down twice. Press **A** for ticket **11**, or turn the guide over with **X** and press **A** for **12**.

**Compare two walks.** Open ticket **09** at Shinjuku. The arrows at the bottom now name the neighboring tickets. Move right, press **RB** or use **→** to see ticket **11** at Ōchanomizu. Here you only have to cross one island. **LB** or **←** takes you back to Shinjuku. You can browse all five tickets on this side without closing the enlarged view. **Back to preview**, **Esc** or controller **B** returns to the same side. The controller highlights the last example you read. Your playable ticket and stamps stay unchanged.

**Side A, row 2 · Ticket 09.** Travel one stop from Nakano-sakaue on the Marunouchi Line. At Shinjuku leave track 2, cross the [west plaza](ShinjukuWalk.md) and descend to track 5 on B5. The right side of the ticket says **東大島 Higashi-ōjima**. Use that name to choose the train. Stay aboard at Shinjuku-sanchōme, then get off at **曙橋 Akebonobashi** for the stamp.

![Ticket 09 shows the Shinjuku change, the direction of Higashi-ōjima and one intermediate stop before Akebonobashi.](ShinjukuTicket.png)

**Side B, row 3 · Ticket 12.** Start at Akihabara. At Ōchanomizu leave the yellow local on track 2 and walk straight across to track 1. Look for **高尾 Takao** on the orange rapid. Your stop is **四ツ谷 Yotsuya**, 4.2 km away with no stops in between. Each distance covers one train ride, rounded to 0.1 km in the game. The walk is separate.

![Ticket 12 in Japanese shows the walk across a single platform from track 2 to track 1, then a one-stop rapid ride to Yotsuya.](OchanomizuTicket.png)

The [controller view of ticket 12](PadEnlarged.png) shows Shinjuku on the left and Tokyo on the right. Compare Ōchanomizu’s two tickets, 11 and 12. Both walks are level, on different islands. At Akasaka-mitsuke, ticket 15 stays on the same level while ticket 16 takes you upstairs from B2 to B1 for the red train.

## Check what’s included

From a photo or either side of the guide, choose **What’s included?**, press **D** or use the top controller face button (**Y**). **Back to preview**, **Esc** or controller **B** returns to the same page and side. Turning to a photo and returning to page four resets the guide to side A. Go back once more to return to the selected ticket.

The five stations on the right illustrate how the journal counts [29 Tokyo services](Tokyo1980.md#coverage). Between Ōchanomizu and Yotsuya, the yellow local also calls at Suidōbashi, Iidabashi and Ichigaya. The orange rapid skips all three. Each earns its own service stamp. The full game offers 12 subway services, including two branches, and 17 other rail services.

![What’s included? The local stops at all five stations. The rapid stops only at Ōchanomizu and Yotsuya on this section.](TicketDetails.png)

Both editions include the seaside Shiosai Line. All 16 full-game tickets can be completed solo, including the eight from the demo. Looking through the preview leaves the tickets and stamps unchanged. The full game can [copy individual stamps](DemoStamps.md) under the same computer login. The list opens unchecked each time. Select only stamps you earned. The originals stay in the offline demo. Journey totals and postcards are never copied. Everyone using that login shares the full game's **Offline guest** save. It stays on this computer and never syncs.

The [three stills](../Assets/Resources/Journey11) show the [platform finish](Paving.md) captured in 0.7.2 Mac players with the HUD hidden. The game draws the transfer guide from [ticket examples](../Assets/Scripts/Tokyo/Journey11.cs).

### Verification on Mac

The 0.8.8 [offline demo check](../Tools/check_journey11.py) passed. All **75 distinct 1920 × 1080 Metal images** matched the hashes in `Builds/CursorTest/Cards/report.json`. They show the English selector, seven views in each of ten languages and four English controller views. The captures below show where to look.

| Native capture | Visible selection or action |
| --- | --- |
| [en-PadSelector.png](PadSelector.png) | Ticket 02 selected, Y for preview and A to start. |
| [en-PadLocal.png](PadLocal.png) | LB and RB turn pages, Y opens details and B returns to the ticket book. |
| [en-PadTransfers.png](PadTransfers.png) | Side A underlined, one gold band across row 3, one green A beside ticket 11 and X to turn over. |
| [en-PadEnlarged.png](PadEnlarged.png) | Side B ticket 12, with 10 to its left and 14 to its right. The route text stays clear of the pointer. |

The [probe](../Tools/Journey11Probe.cs) uses a virtual controller in a hidden window. Only that device can operate the ticket controls while the test window lacks focus. Check the [directional input tests](../Assets/Tests/EditMode/JourneyPreviewTests.cs) for held sticks, drift and keyboard takeover. These checks cannot establish physical controller support.

### Check a physical controller

1. In a fresh 0.8.8 demo profile, earn ticket 02. At **Transfer tickets**, note the selected journey and stamp count. Test left and right taps, then a sustained hold. Check that releasing the stick stops movement. Press a keyboard arrow, then **A**. The controller prompts should return without starting a journey. Restore your original selection. Use **Y**, then **LB**. Expect the first row of side A.
2. Move down twice with the D-pad. Press **X**, then **A**. Expect ticket 12. Press **RB** for 14 and **B** to return to row 4 on side B. Repeat with each stick. Check that up from the first row wraps to the last and a slight sideways wobble during a vertical hold keeps the guide open.
3. Move the mouse and check that the gold keys return. Open a row by clicking its stamp, then use the keyboard arrows. Switch back to the controller. Confirm **B** restores the last row and **Y** opens details without changing sides. Disconnect the controller and check the keyboard prompts. Exit the preview and verify that the original playable ticket and stamp count are unchanged.

Record the device, platform, language and display size. Keep [Windows checks](WindowsQA.md#check-the-demo-preview) and [unaided rider observations](Wayfinding.md#controller-discovery-in-087) separate from the automated captures.

### Earlier preview checks

The 0.8.7 offline demo check passed on Mac. All 74 distinct 1920 × 1080 Metal captures match the hashes in `Builds/ThresholdTest/Cards/report.json`. That version showed A on every row. A test hook placed the cursor on the middle row. The probe opened ticket 12, changed input devices and cycled in both directions without leaving side B.

All 71 earlier 0.8.6 views match the hashes in `Builds/MitaTest/Cards/report.json`. That version added numbered keys to each row. The 0.8.5 guide had a single shortcut hint at the top.

The 0.8.5 demo check recorded 71 distinct 1920 × 1080 Metal views. All image hashes match `Builds/TailorTest/Cards/report.json`. The set contains the English selector and seven views per language across ten languages. Each set has three photos, two guide sides, the details and one enlarged example. Its `en-Enlarged.png` and `ja-Enlarged.png` show the same two routes as the examples above.

The probe used number keys to enlarge the rows and checked that backing out preserved the guide side, selected ticket and journal. The preview tests compare levels, tracks, rail distances, direction and intermediate stops with the full game. Check [stamp copying](WindowsQA.md#copy-demo-stamps-by-hand) separately.

The 0.8.4 set in `Builds/GazeTest/Cards/` recorded 61 views before enlargement. Compare its walking diagrams and cues with the earlier guide in `Builds/VistaTest/Cards/` (0.8.3). The 0.8.2 report in `Builds/LumenTest/Cards/` lists 61 views. Compare the side labels and guest notice with the earlier 0.7.9 set in `Builds/RailTest/Cards/`. The verified 0.7.6 set in `Builds/DetailTest/Cards/` has the previous fourth photo. [Live Steam testing](SteamPlaytest.md#try-sitting-together) remains separate.

## Reading the photographs

The strongest evidence for the station itself comes from a [February 1973 photographic series](https://dagashi.wpx.jp/rail/rail44.html). Compare the [river-side rapid track](https://dagashi.wpx.jp/rail/railpic/0081m0045ochanomizu01.jpg), [red train against the arch](https://dagashi.wpx.jp/rail/railpic/0081m0045ochanomizu03.jpg) and [enclosed stair and footbridge](https://dagashi.wpx.jp/rail/railpic/0081m0045ochanomizu04.jpg). The views of the [platform roofs](https://dagashi.wpx.jp/rail/railpic/0081m0045ochanomizu05.jpg) and [street behind them](https://dagashi.wpx.jp/rail/railpic/0081m0045ochanomizu06.jpg) informed the narrow building fronts, rooftop lettering and aerials. The 1983 office headquarters and 2013 redevelopment are absent.

[Meiji University's station history](https://www.meiji.ac.jp/koho/meiji/mkmht000000n13hi-att/mkmht000000n13wt.pdf) traces the relocated station to the 1932 extension. [Shōwakan's February 1934 catalogue entry](https://search.showakan.go.jp/search/photo/detail.php?id=90021853) places the platforms beside Hijiribashi. Its [June 1964 entry](https://search.showakan.go.jp/search/photo/detail.php?id=90050816) identifies the Sōbu train above the subway when looking east. The [spring 1974 photographs](https://dagashi.wpx.jp/rail/rail58.html) show the rapid and local departing side by side.

## Five bridges

**聖橋 · Hijiribashi, east of the platforms.** The little openings above the big arch are part of Mamoru Yamada and Katsutake Naruse's 1927 design. The river arch is concrete. Steel girders carry the road over the railway behind concrete facing. The model uses plain mortar because the scored stone finish, revised balustrades and decorative lighting came in 1989–91. [CFK restoration history](https://www.cfk.co.jp/topics/473), [original elevation and sections](https://www.cfk.co.jp/application/files/2315/5022/1291/2.jpg), [finish comparison](https://www.cfk.co.jp/application/files/8415/5022/8749/2.jpg).

The model keeps the 36.3 m arch and 22 m deck width. Published total lengths differ. [JSCE](https://www.jsce.or.jp/branch/kanto/04_isan/h29/h29_1.html) gives 79.3 m, [Nihon University](https://www.civil.cst.nihon-u.ac.jp/civil-engineering/am0845/) gives 92.47 m and [Chiyoda's inventory](https://www.city.chiyoda.lg.jp/documents/4200/44-hijiribashi-r707.pdf#page=2) includes the side sections. Both road decks in the game span 73 m between the model banks and have short approach ramps.

**お茶の水橋 · Ochanomizu-bashi, west of the platforms.** This 1931 green steel bridge has an 80 m overall length, a 22 m width and a 30.48 m central span. Its [engineering record](https://www.library-jsce.jp/archives/jscelib/committee/2003/bridge/G7-015.htm) and [drawing](https://www.library-jsce.jp/archives/jscelib/committee/2003/bridge/Draw/G7-015.jpg) inform the rigid frame and roadway. The model uses [seven girders at 3.505 m spacing](https://www.kougiken.jp/04_seika/pdfsystem/30_koukyou/30_03.pdf#page=51). Compare the [archival river view](https://www.library-jsce.jp/archives/jscelib/committee/2003/bridge/Photo/G7-015-2.jpg) and [later municipal photographs](https://www.city.chiyoda.lg.jp/koho/machizukuri/kekan/documents/43ochanomizubashi.pdf).

**丸ノ内線 · The low subway crossing.** The shallow tunnel meets the river valley here. Two tracks emerge between the banks on a 36 m steel through box girder. The sides sit below window level, giving passengers a brief view. [Metro archive construction record](https://metroarchive.jp/pic_year/year1950/50n22-001.html), [bridge profile](https://www.doboku-watching.com/index.php?kijiId=2102), [Institute of Technologists structural notes](https://www.iot.ac.jp/building/ohgaki/%E6%9D%B1%E4%BA%AC%E3%81%AE%E6%A9%8B/).

**神田川橋梁 · The high Sōbu crossing.** In [Kiichiro Yoshimoto's 1984 view from Shōheibashi](https://kiichiroyoshimoto.jp/?p=3413), the steel legs spread like 八 toward opposite banks, leaving the channel open. The original 56 m bridge crosses at [27°30′](https://www.doboku-watching.com/index.php?Kiji_Detail=&kijiId=1005). The model adapts the [1932 bridge layout](https://www.library-jsce.jp/archives/jscelib/committee/2003/bridge/Draw/G4-010.jpg) and [pier drawing](https://www.library-jsce.jp/archives/jscelib/committee/2003/bridge/Draw/G4-010-1.jpg) to a wider, simplified channel.

**松住町架道橋 · Matsuzumichō.** The next span toward Akihabara crosses the road. Its triangular steel web distinguishes this 1932 tied arch from Hijiribashi's open concrete arches. The game rounds the published 71.96 m span to 72 m. [Towa Engineering](https://towa-ce.co.jp/704/), [JSCE record](https://www.library-jsce.jp/archives/jscelib/committee/2003/bridge/A2-004.htm), [archival photograph](https://www.library-jsce.jp/archives/jscelib/committee/2003/bridge/Photo/A2-004-1.jpg).

## The two banks

Across the river, Tokyo Medical and Dental University's wards and laboratories follow the [campus location](https://www.tmd.ac.jp/med/mzoo/jsp82/ochanomizu.html) and [faculty history](https://www.tmd.ac.jp/archive-tmdu/kouhou/igakubu_A3.pdf#page=13). The eight-storey ward opened in 1959, further clinical buildings followed in the 1960s and the second treatment building was completed in 1978. East of the bridge, the trees partly hide the dark walls and sweeping roof of 湯島聖堂, Yushima Seidō. Its main hall was rebuilt in 1935. [Reconstruction history](https://www.kobelco-kenki.co.jp/news/kpress/archive/vol263/monuments.html), [1993 repair study and elevation](https://jtccm.or.jp/sites/default/files/books_pdf/1993/Vol29%2CNo10%2C1993.pdf#page=13).

On the station side, look for the dome and bell tower of ニコライ堂, Nikolai-dō. [Shōwakan's September 1964 catalogue](https://search.showakan.go.jp/search/photo/detail.php?id=90050903) records the distant view from the bridge. [Cultural Heritage Online](https://online.bunka.go.jp/db/heritages/detail/584577) dates the restoration to 1929. The [Japan Travel Bureau Foundation](https://tabi.jtb.or.jp/res/130120-) describes the building's form.

## Where the reconstruction is approximate

The scene uses one model of the valley for all three lines. The two 208 × 9.6 m islands, 4 m footbridge rises, canopy bays, signs, clocks and stair positions are gameplay estimates. No complete October 1980 station survey or dated photographic inventory was available. Track gradients, river width, bridge approaches, fittings, paint, street plots and sight lines vary from the historical site. The model straightens the subway crossing and lengthens the Sōbu approach. Passing train timings are simulated.

The season setting changes foliage colours while the rail network stays in October 1980. Weather and light are player choices. Shop fronts, adverts, vehicles and stamp illustrations are original interpretations. The buildings are exterior scenery. No reference photographs are bundled as game textures.

## Compare the river platform

![Track 4 in the native player, looking across toward the yellow train](TrackFour.jpg)

The 0.6.2 platform has a folded edge and fasteners on the overhead signs, service cables and warning plates under the trackside railing, and a parapet, drainage pipes and streaks on the opposite embankment. These are details of the interpretation. The locations and finishes of the fittings remain estimates. The skyline, foliage and people still use simplified geometry.

The same [station coordinates](../Assets/Scripts/Tokyo/KandaRail.cs) position the buildings, train and passengers, including through the curved approach. Both islands reuse the existing commuter pool. In Settings → Graphics, Off shows no background commuters on these platforms. Light, Normal and Busy show up to 3, 6 and 9 people per island. This does not hide other players or remove seated riders.

To repeat the comparison on a Mac, use a fresh directory on each revision with the same [capture tool](../Tools/check_riverside.py) and [temporary probe](../Tools/RiversideProbe.cs).

```sh
python3 -B Tools/check_riverside.py --captures /tmp/nsj-river-views
```

The camera shows track 4 with and without commuters, the far bank, dusk, a rainy night and track 1. Each 1920 × 1080 view uses the native player, Ultra, a stationary first-person camera and a paused simulation. No audio or HUD is present. The local `Builds/TrackTest/Review.html` compares both revisions. The reports under `Before` and `After` record the settings, coordinates and image hashes. Compare matching camera records before interpreting the pictures. Neither the report nor the screenshot measures sustained frame rate.
