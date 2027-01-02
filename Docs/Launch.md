# Next Station Japan 0.10.30 · Publisher checklist

**Use the local builds for evaluation. Hold the paid release.** No real Steam application, depots, customer payments or test accounts are configured. There is no evidence of buyer demand yet. The first commercial decision is whether people enjoy the four-line transfer enough to come back.

## Where to start

| When | What the publisher needs to do |
| --- | --- |
| Now | [Review the budget, rights and support plan](#decisions-and-actions-for-the-account-holder). Ride [Harajuku to Shibuya](FirstPlayable.md). Arrange [three full-game and two demo rides on Windows](WindowsQA.md). |
| Before the private Steam test | Complete Steam Direct and reserve the app and depot IDs. Share only numeric IDs. Set up signing in the build environment. [Check shared rides](#required-acceptance-checks-before-advertising-multiplayer) on separate accounts and machines. |
| Before setting a paid date | Check return visits and [willingness to pay](PriceDecision.md#paired-reminder-pilot) with actual players. Review [the single-purchase proposal](Commercial.md#independent-reviews-for-01030) against real costs. Complete the store, privacy, moderation and platform reviews. |

## What's available locally

The current paired build on the development Mac is in `Builds/Traffic.Jl2nCg5n`. Use `Players/Test/Start-solo-silent.command` for the Yamanote ride or `Players/Demo/Start-silent.command` for the subway demo. The matching [Windows test kit](WindowsQA.md#send-both-editions-together) is `WindowsQA.zip` in that directory. Its SHA-256 is `da9dc80de1d1b0e408c144f39bf6201ce55fe211431de3a0e6e77605a3c09219`. Give testers the [window observation form](WindowsQA.md#check-the-view-from-the-yamanote-train) separately. Keep the lab and Steam rehearsal folders private.

### Rail and road build

Revision `7c4c7de` includes the projected cab interior, variable traffic speeds and illuminated vehicle lenses. Compare the truck in `Day/Road.png` and `Night/Road.png`. Both views use a staged inspection camera. For this 0.10.30 revision, match the game input digest `33a7babab2c2dde431c16044357e4a9729c724aaeba503a5bdf6b00f53b09616` in `Players/LocalBuild.json` and `SteamRehearsal/Preview.json`. Earlier 0.10.30 Windows kits contain different files. Keep the original `Source/` folder for reviewing returned reports. The [Windows QA instructions](WindowsQA.md) explain how to check the three scripts against the build record.

Open `Yamanote/index.html` for the silent window footage captured on this revision. The separate `SteamListings.zip` contains English and Japanese [drafts for both editions](StorePage.md). Keep the road inspection views out of the demo listing.

| Check | Local result | Evidence in the build directory |
| --- | --- | --- |
| Both desktop editions | 1,488 Edit Mode and 103 Play Mode passes. Silent Metal startup and shutdown on Mac. Windows package verification only. | `Players/LocalBuild.json`, `MacStartup.json` |
| Save compatibility | Clean install, update from the earlier `899d408` build, rollback, restore and reinstall on both depot layouts with synthetic saves | `Test-update.json`, `Demo-update.json` |
| Host changes | All six loopback cases passed, including a seated Marunouchi host handing over to a Tōzai passenger and host crashes on both networks | `Transfers/Transfers.json` |
| Full rooms | Each room held 16 players. The seventeenth player was refused and joined from the same process after a vacancy. Both runs reported zero invalid sends. | `Tokyo-capacity.json`, `Shiosai-capacity.json` |
| Steam rehearsal | Six builds, three Windows staging previews and 24 compiled mode checks passed using synthetic IDs | `SteamRehearsal/Preview.json`, `modes.log` |

The capacity and handover checks used local processes on one Mac. Confirm invitations, entitlement, relay routing and recovery with separate accounts on real Steam before advertising groups. Windows gameplay and commercial signing remain open.

The previous solo preview and its kit are under `Builds/SoloDesktop.DuiDBF`.

### Solo desktop verification

Game revision `770d1db` uses Unity 6000.7.1f1. Both the local and synthetic-ID runs recorded 1,488 Edit Mode and 103 Play Mode passes. The game input digest in `Players/LocalBuild.json` matches `SteamRehearsal/Preview.json`. Both local Mac archives passed silent Metal startup and shutdown. The Windows archives passed package checks only.

* For both editions on each platform, the managed save rehearsal passed clean install, update, rollback, restore and reinstall. The two baselines were 0.10.29 and the earlier 0.10.30 build from `EditorSync.5TYfmG`. See [how to compare revisions](InstallRehearsal.md).
* The [Windows kit](WindowsQA.md#send-both-editions-together) was exported twice with identical bytes. The outer SHA-256 is `9d083f89b0a8dfda7bfd7ae12ae4fa41ad3764e77e9f5acc10e25ff6d76035aa`. Obtain both native reports from one test session. Check the street visually during the JY ride.
* Six rehearsal players and three Windows SteamPipe previews passed local verification. The compiled launch policy passed 24 cases across those six assemblies under Mono. The retail and demo policies kept groups disabled. The Playtest retained group support. No Steam upload, live lobby, Windows gameplay or Mac distribution signature was tested.

Earlier builds and comparisons follow. See the [previous local checks](#local-build-01030).

<details>
<summary>Earlier silent viewers and development builds</summary>

Open [A change of pace](Balance/index.html) locally. Watch **Walking → Cuff** and **Sitting → Lean**, then compare the step over the sill in both directions. On the development Mac, `Builds/BalanceTest/Review.html` includes the [continuous walks](TozaiWalk.md) at Ōtemachi and Tokyo. Start silently offline with `Start-silent.command` in `Builds/BalanceTest` or `Builds/BalanceDemo`. See the [0.10.29 checks](#local-build-01029).

Open [A glance across the platform](Glance/index.html) locally. Select **Gaze** to see the new brow and jaw movement. Choose **Scarf → Lean** or **Leaving → Sill** for the passenger in motion. On the development Mac, `Builds/GlanceTest/Review.html` also has [continuous walks](TozaiWalk.md) at Ōtemachi and Tokyo. Start silently with `Start-silent.command` in `Builds/GlanceTest` or `Builds/GlanceDemo`. See the [0.10.28 checks](#local-build-01028).

Open [Through the train doors](Drape/index.html) locally. Select **Scarf → Lean** for the movement at the bench and **Leaving → Sill** for the passenger stepping onto the platform. Use **Tickets** to check the first and returning journeys in ten languages. On the development Mac open `Builds/DrapeTest/Review.html` for the [79-second Tōzai ride](TozaiWalk.md) and original frames. Launch silently with `Start-silent.command` in `Builds/DrapeTest` or `Builds/DrapeDemo`. See the [0.10.27 checks](#local-build-01027).

For 0.10.26, compare [hand contact and passenger profiles](Contour/index.html) locally. Watch **Blue jacket → Push** and **Yellow jacket → Contact**. Verify the [returning rider task](Wayfinding.md#coming-back-after-ticket-01) separately from the first visit. Use `Builds/ContourTest/Review.html` on the development Mac. For silent offline play run `Start-silent.command` in `Builds/ContourTest` or `Builds/ContourDemo`. See the [test results](#local-build-01026).

For 0.10.25 open [the silent comparison](Tress/index.html) locally. **Footwork** compares both shoes at the door and **Tickets** shows the arrival guide. On the development Mac, use `Builds/TressTest/Review.html` for original frames and five longer clips. Run `Start-silent.command` in `Builds/TressTest` or `Builds/TressDemo`. See the [test results](#local-build-01025), [short demo task](Wayfinding.md#reading-the-arrival-guide) and [campaign assumptions](PriceDecision.md#organic-growth-and-a-holdout).

For 0.10.24 open [Keeping pace](Pace/index.html) locally. **Tickets** shows the demo guide in ten languages. On the development Mac, open `Builds/PaceTest/Review.html` for the complete clips and five views of each of the twelve passengers. Run `Start-silent.command` from `Builds/PaceTest` or `Builds/PaceDemo`. See [test results](#local-build-01024) and [pricing reviews](Commercial.md#independent-reviews-for-01024).

For 0.10.23 open [Passenger profiles](Roots/index.html) locally. Slide across the ear and choose **Moving camera** for three paired views in motion. The development Mac has five longer clips in `Builds/RootsTest/Review.html`. Launch offline with `Start-silent.command` in `Builds/RootsTest` or `Builds/RootsDemo`. See the [local results](#local-build-01023) and [wishlist scenarios](PriceDecision.md#launch-wishlists).

For 0.10.22 open [Commuters in motion](Wool/index.html) locally. Pause at **Rise** on the sitting comparison, then open **Portraits**. On the development Mac, `Builds/WoolTest/Review.html` has five additional clips including the [peer replay](Passengers.md#watching-a-companion). Launch silently with `Start-silent.command` in `Builds/WoolTest` or `Builds/WoolDemo`.

Open [On the stairs](Crossing/index.html) locally for 0.10.21. Choose **Climb** and **Descend** to see the change in posture. Choose **Footbridge** for a continuous walk in the full game. On the development Mac use `Builds/CrossingTest/Review.html` for the longer films. Launch either edition offline with `Start-silent.command` in `Builds/CrossingDemo` or `Builds/CrossingTest`.

For 0.10.20 open [Passengers in motion](Bridge/index.html) locally. Compare **Accelerate** and **Brake**, then choose **Passengers** for the close-ups. **Footbridge** follows a separate free-roam transfer in the full game. Open `Builds/BridgeTest/Review.html` for four longer Ōtemachi clips. Both `Builds/BridgeDemo` and `Builds/BridgeTest` include `Start-silent.command`.

For 0.10.19 open [The turn into the aisle](Corridor/index.html) locally. Click **Last step** and **At rest** to see the head settle. Under **Transfers**, compare **Earlier** and **Now** on the Ticket 01 replay. The development Mac has a longer review in `Builds/CorridorTest/Review.html`. Launch with `Start-silent.command` in `Builds/CorridorDemo` or `Builds/CorridorTest`.

For 0.10.18 open [On the Tōzai stairs](Sign/index.html) locally. The development Mac also has `Builds/SignTest/Review.html` with four additional full-resolution clips. Try **Toe lift** and **Heel lift**. Under **By the signs**, compare the same corridor before and after showing arrows. Launch with `Start-silent.command` in `Builds/SignDemo` or `Builds/SignTest`. Complete a solo transfer and press L or R3 at the destination to replay that ticket. During the walk, the same button brings back directions.

For 0.10.17 open [Taking a seat](Lapel/index.html) locally. Compare the shoes at frame 11. Choose **Shirts & ties** for the changed collar, or **Demo guide** to switch between English and Japanese. Start offline with `Start-silent.command` in `Builds/LapelDemo` or `Builds/LapelTest`.

For 0.10.16 open the [passenger comparison](Passage/index.html) locally and choose **Chiyoda → Compare**. [Watch the short edit](Passage/Boarding.mp4) or open `Builds/PassageTest/Boarding-1080p.mp4`. Launch offline and silently using `Start-silent.command` in `Builds/PassageDemo` or `Builds/PassageTest`.

Open `Builds/MorningRushTest/Review.html` for 0.10.15. Try **Scarf** at **43°**, then **Compare**. Follow **Steam artwork** for the six layouts and **Walk the passages** for all four platforms. The full and demo folders include a silent offline launcher.

For 0.10.14, open `Builds/PlatformFacesTest/Review.html`. Select **Grey**, **43°** and **Compare** for the short fringe, or **Check** and **82°** for the jaw. The seven silent clips include **Walking**, **Boarding** and **Turning**. Open the included `Start-silent.command` in PlatformFacesTest or PlatformFacesDemo for offline play.

For 0.10.13, open `Builds/HerringboneTest/Review.html`. Choose **Check** or **Herringbone**, then **Compare**. Try **Back** to inspect the collar. Expand the silent recordings for **At the doors**, **Turning** and **Sitting**. Use the included `Start-silent.command` on the development Mac to play offline.

For 0.10.12, open `Builds/PortraitLightTest/Review.html`. Use **Slide** for the portraits, then compare **Walking**, **Turning** and **Boarding** at half speed. The full and demo title captures are in their respective `FirstTrip/` folders. To play silently use the included `Start-silent.command` or `Start-silent.cmd` launcher.

For 0.10.11, open `Builds/SillStepTest/Review.html` locally. Choose **Boarding** or **Leaving** and step through the same instant in each build. Choose **Sitting** for both Chiyoda seats. Use `Start-silent.command` in SillStepTest or SillStepDemo for offline play.

For 0.10.10, open `Builds/SpectacleTest/Review.html`. Select **Wire rims**, **Closer look** and **Slide**. Switch to **43°** to check the edge of the lens. Choose **Shirt** to compare versions. Expand **Watch six silent passenger clips** for boarding and sitting. Use `Start-silent.command` in SpectacleTest or SpectacleDemo to play offline.

For 0.10.9, open `Builds/FootingTest/Review.html`. Choose **Both** and **Beside** to see the same seat from the two riders’ cameras. Open **How steady is the walk on a moving train?** to compare ankle positions. To play offline without sound, use `Start-silent.command` in FootingTest or FootingDemo.

For 0.10.8, open `Builds/TempleTest/Review.html`. Choose **Compare**, then **Swept wave**. Use **Closer look** on **Silk scarf**. Choose **Follow a blink in five frames** to study a face. Expand **Play six silent films from this build** to check the motion at the door and seat. To play, use `Start-silent.command` in TempleTest or TempleDemo.

For 0.10.7, open `Builds/WeightShiftTest/Review.html` and select **Compare**. Choose one of seven passenger clips. Expand **Full recordings and offline builds on this Mac** for both editions. Use `Start-silent.command` in WeightShiftTest or WeightShiftDemo to ride on the development Mac.

For 0.10.6, open `Builds/PartingTest/Review.html`. Try **From behind** on passenger 10 and **Other side** on passenger 04. Use **Stamp guide** to check the handoff between the demo and full game. To ride without sound, open `Start-silent.command` in PartingTest or PartingDemo. These are the local packages. Keep the [dummy Steam builds](SteamPlaytest.md#rehearse-packaging-before-you-have-ids) separate.

For 0.10.5, open `Builds/NewsprintTest/Review.html`. Try **Hands** on passenger 05, then **Boarding** at half speed. Compare the demo’s arrival screen and ticket 11 in ten languages. The **Full game preview** button shows two steps in the same demo. To play, open `Start-silent.command` under either Newsprint build. Both are offline packages. Protocol 18 remains in use for local group tests.

For 0.10.4, open `Builds/DaylightTest/Review.html`. Choose a passenger and compare three angles. Choose **After the stamp**, **Compare demo** and **Ticket 02** to check the free preview. The local page offers ten languages for the controller scenes and five silent films. Use `Start-silent.command` in each build to play offline. Everyone on a local group ride needs the same version, now on protocol 18.

For 0.10.3, open `Builds/TransferTest/Review.html`. Choose **Red scarf**, **View handle** and **Closer look**. Try **Silver hair** for a close comparison across versions. Choose **After the stamp** to see how **View tickets** differs from boarding the train for Ogikubo. Use `Start-silent.command` in either local build folder to play offline without audio.

For 0.10.2, open `Builds/MorningRideTest/Review.html`. Choose **Chiyoda** under **Down the aisle** and slide the divider between Light and Busy. Select **Use Normal** to see the second passenger. Try **Holding on** at half speed, then **Show 0.10.1**. Choose **Next ticket** to see how a player can continue after the stamp at Tokyo.

For 0.10.1, open `Builds/PlatformLightTest/Review.html`. Select **Wire frames** and **Hand detail**. Choose **Sitting** and play the film at half speed. Step one frame at a time or use **Show 0.10.0** to compare the same moment. A fresh checkout includes [the stills](Hands/index.html#T3). Select **Thank you** to see two seated companions exchange bows.

For 0.10.0, open `Builds/ShoulderTest/Review.html` and choose **Sitting**. Drag **Slide to compare** across the elbow of the blue jacket. Try **Wire frames** for the face and shoulder, **Boarding** for the step into the train and **Mita departure** for a strap grip. The five films are silent. A fresh checkout has the [stills and slider](Sleeves/index.html#rest).

For 0.9.9, open `Builds/IslandWatchTest/Review.html`. Pick **Wire frames** and **Hand detail** to compare versions. Pick **Boarding** or **Sitting** to cue the motion at Ōtemachi, then **Departure** to look through both sides of the same door at Ōchanomizu. On another machine, open the [stills](IslandWatch/index.html) in a local checkout.

For 0.9.8, open `Builds/PlatformStepTest/Review.html`. Choose each line to see a different passenger cross the gap. Choose **Sitting** or **Standing** for Chiyoda. The gallery has three silent films with a half-speed control. In a fresh checkout, use [Eight steps at Ōtemachi](Footwork/index.html) to inspect the stills. Start either edition offline with `Start-silent.command`.

For 0.9.7, open `Builds/CourtesyTest/Review.html` on the development Mac. Choose a passenger on the Tōzai platform or compare both riders’ screens. Use **Half speed** to check the eyes, coat and hands. The [gallery in a fresh checkout](Courtesy/index.html) includes stills. Both local editions have a `Start-silent.command` launcher for offline play.

Open `Builds/ArrivalTest/Review.html` on this Mac for the two-player journey to Kanda. Switch between the two camera views and the translated prompts. Open `Builds/ArrivalTest/Passengers.html` to inspect Ōtemachi passengers and the silent film.

Open `Builds/SweepTest/Review.html` on this Mac to compare [passengers at Ōtemachi](Passengers.md#faces-of-ōtemachi), watch the earlier film. Use **← / →** to change views. In a fresh checkout, open [the portrait gallery](Portraits/index.html) in a browser. The previous `Builds/RendezvousTest/Review.html` shows how to [keep ticket 02](Companions.md#keep-ticket-02) in ten languages.

Open the 0.9.1 gallery in `Builds/CombTest/Review.html` to [sit and stand on Chiyoda](Passengers.md#taking-a-seat-on-chiyoda) or compare the [passenger animations](Passengers.md#boarding-at-ōtemachi-in-090) at normal or reduced speed. It also links to the graphics comparison and both editions. To rebuild, see [Local builds](SteamDeployment.md#build-both-local-editions). The older `FluorTest`, `CursorTest` and `ThresholdTest` links below preserve the earlier checks.

Start either local edition with its silent launcher. Press **K** and pick ticket **02**. At Ōtemachi hold **N** or **D-pad Down** to [see the transfer](Otemachi.md#carry-the-station-map). Follow Chiyoda track 5 toward Yoyogi-uehara. Ride past Nijūbashimae and get off at Hibiya. Choose **Settings → Ride HUD (Tokyo)** to compare Compact and Full. In **Settings → Graphics** choose a preset or tune reflections, crowd size, field of view and other settings.

For [window 3](Otemachi.md#one-stop-with-a-paper-ticket), open **Start-silent.command** in either local edition on this Mac. Start the journey and follow the arrow upstairs. Face the middle clerk and press **E**. The fare is part of the game. Follow the Ogikubo signs, ride one stop and get off at Tokyo. Open **J** and hold **B**.

To try a longer journey, start the full game silently, press **K** and choose **11**. Take the yellow local from 水道橋 Suidōbashi, cross the island at 御茶ノ水 Ochanomizu and get off the orange rapid at 神田 Kanda. The [companion guide](Companions.md#start-on-the-same-platform) explains the two-person version. In the older `Builds/SignalTest/Review.html` gallery, try **Open**, **Missed**, **Wait** and **Reunite** to compare both players on separate trains. The public demo remains solo.

**To bring stamps over**, close the demo and start the full game under the same computer login. From the title screen choose **Travel journal → Copy demo stamps**. Check the recipient, choose only your own stamps with a click or Tab and Space and read the total before confirming. The demo keeps its stamps. The full game has no undo for a confirmed copy.

Press **C** during a trip to take a [postcard](Postcards.md). Open **Pause → Postcards** and look for a bilingual print with the time and line colour. Use the album’s **Open folder** button to keep a copy.

Choose **Settings → Graphics → Surface detail** and set High or Ultra. In a middle Mita car, watch a [standing passenger](Passengers.md#holding-a-strap-in-082) shift his weight as the train pulls away. From the Tōzai platform, look straight at the [carriage glass](Coachwork.md#carriage-light-and-glass-in-082), then along the side of the train. The earlier `Builds/ArrowTest/Review.html` shows eight carriage views. In the 0.8.7 gallery, drag the divider to compare the vinyl, partition and rail at Ōtemachi. Choose **Postcards** to compare both riders’ views and the two prints from Suidōbashi.

Try the [adjustable lens](Focus.md) on the Marunouchi Line. Hold Z and use the wheel to move focus between a nearby handgrip and the far end of the carriage. Watch the window as the train enters the tunnel.

Try [the ascent and the evening paper](Motion.md). Press **Tab** for third person on the Marunouchi stairs, then board near the middle of the train. Look for a reader across the aisle. Try [the carriage window](Glass.md) in either edition. Face a side window after departing Ōtemachi and use **Settings → Graphics → Reflections** to adjust the live image. For the [Akasaka-mitsuke walk](Akasaka.md), press **K** in the full build and choose ticket 15 or 16. Try a [passenger’s pocket guide](Passengers.md) on the first Tokyo journey. Sit by a window, hold **B** on a keyboard or **D-pad Up** on a controller, then release to put the diagram away. In the full build, try ticket 13 and watch commuters pass through Tokyo Station’s B1 ticket gates and ride the escalators down to B4.

</details>

| Local edition | Apple silicon ZIP | Windows x64 ZIP |
| --- | --- | --- |
| Full QA in `Builds/ReliefTest/Packages/` | `Next-Station-Japan-macOS.zip` | `Next-Station-Japan-Windows-x64.zip` |
| Offline demo in `Builds/ReliefDemo/Packages/` | `Next-Station-Japan-Demo-macOS.zip` | `Next-Station-Japan-Demo-Windows-x64.zip` |

| Item | Location relative to the repository |
| --- | --- |
| English and Japanese service guide | [Search the 29 services](../Tools/Services.html) · [How to verify](#verify-the-service-guide) |
| 0.10.30 [portrait comparison](Relief/index.html) and [publisher reviews](Commercial.md#independent-reviews-for-01030) | `Builds/ReliefTest/Review.html`, `Builds/ReliefTest/Reviews/` and `Builds/ReliefTest/StoreKit/` |
| 0.10.30 local checks and rehearsal | `Builds/ReliefTest/Verification/`, `Builds/ReliefDemo/Verification/` and `Builds/ReliefRehearsal/Preview.json` |
| 0.10.29 [passenger comparison](Balance/index.html), [ticket task](Wayfinding.md#coming-back-after-ticket-01) and [independent reviews](Commercial.md#independent-reviews-for-01029) | `Builds/BalanceTest/Review.html`, `Builds/BalanceTest/FirstTrip/`, `Builds/BalanceDemo/FirstTrip/` and `Builds/BalanceTest/Reviews/` |
| 0.10.29 local checks, artwork and rehearsal | `Builds/BalanceTest/Verification/`, `Builds/BalanceDemo/Verification/`, `Builds/BalanceTest/StoreKit/` and `Builds/BalanceRehearsal/Preview.json` |
| [Tokyo preview study](../Tools/TokyoStudy.html) | [40-viewer plan](Wayfinding.md#tokyo-station-clip), `Builds/BalanceTest/Study/index.html` and `Builds/BalanceTest/Tokyo/` |
| [Windows bundle for both editions](WindowsQA.md#send-both-editions-together) | `Builds/ReliefWindowsQA.zip` |
| [Beyond the demo](../Tools/DemoStudy.html) | [How to record 12 new riders’ answers](Commercial.md#check-whether-the-extra-interchanges-matter) |

<details>
<summary>Earlier build evidence and planning tools</summary>

| Item | Location relative to the repository |
| --- | --- |
| 0.10.28 [passenger comparison](Glance/index.html), [ticket task](Wayfinding.md#coming-back-after-ticket-01) and [independent reviews](Commercial.md#independent-reviews-for-01028) | `Builds/GlanceTest/Review.html`, `Builds/GlanceTest/FirstTrip/`, `Builds/GlanceDemo/FirstTrip/` and `Builds/GlanceTest/Reviews/` |
| 0.10.28 local checks, artwork and rehearsal | `Builds/GlanceTest/Verification/`, `Builds/GlanceDemo/Verification/`, `Builds/GlanceTest/StoreKit/` and `Builds/GlanceRehearsal/Preview.json` |
| [Tokyo preview study](../Tools/TokyoStudy.html) | [40-viewer plan](Wayfinding.md#tokyo-station-clip), `Builds/GlanceTest/Study/index.html` and `Builds/GlanceTest/Tokyo/` |
| 0.10.27 [passenger comparison](Drape/index.html), [ticket task](Wayfinding.md#coming-back-after-ticket-01) and [independent reviews](Commercial.md#independent-reviews-for-01027) | `Builds/DrapeTest/Review.html`, `Builds/DrapeTest/FirstTrip/`, `Builds/DrapeDemo/FirstTrip/` and `Builds/DrapeTest/Reviews/` |
| 0.10.27 local checks, artwork and rehearsal | `Builds/DrapeTest/Verification/`, `Builds/DrapeDemo/Verification/`, `Builds/DrapeTest/StoreKit/` and `Builds/DrapeRehearsal/Preview.json` |
| 0.10.26 [passenger comparison](Contour/index.html), [ticket task](Wayfinding.md#coming-back-after-ticket-01) and [independent reviews](Commercial.md#independent-reviews-for-01026) | `Builds/ContourTest/Review.html`, `Builds/ContourTest/FirstTrip/`, `Builds/ContourDemo/FirstTrip/` and `Builds/ContourTest/Reviews/` |
| 0.10.26 local checks, artwork and rehearsal | `Builds/ContourTest/Verification/`, `Builds/ContourDemo/Verification/`, `Builds/ContourTest/StoreKit/` and `Builds/ContourRehearsal/Preview.json` |
| 0.10.25 [silent comparisons](Tress/index.html), [store artwork](StorePage.md#boarding-artwork-for-01016) and [independent reviews](Commercial.md#independent-reviews-for-01025) | `Builds/TressTest/Study/`, `Builds/TressTest/DoorWalk/`, `Builds/TressTest/StoreKit/` and `Builds/TressTest/Reviews/` |
| 0.10.25 desktop tests and Steam rehearsal | `Builds/TressTest/Verification/`, `Builds/TressDemo/Verification/` and `Builds/TressRehearsal/Preview.json` |
| 0.10.16 [store materials](StorePage.md#boarding-artwork-for-01016) and [reviews](Commercial.md#independent-reviews-for-01016) | `Builds/PassageTest/StoreKit/` and `Builds/PassageTest/Reviews/` |
| 0.10.16 tests and packaging | `Builds/PassageTest/Verification/`, `Builds/PassageDemo/Verification/` and `Builds/PassageRehearsal/Preview.json` |
| 0.10.14 [passengers](Passengers.md#on-the-platform-at-ōtemachi) and seven silent recordings | `Builds/PlatformFacesTest/Review.html` |
| 0.10.14 tests, builds and [Windows kits](WindowsQA.md) | `Builds/PlatformFacesTest/Verification/` and `Builds/PlatformFacesDemo/Verification/` |
| 0.10.14 [commercial reviews](Commercial.md#independent-reviews-for-01014) | `Builds/PlatformFacesTest/Reviews/` |
| 0.10.13 [passengers](Passengers.md#autumn-on-the-tōzai-line) and seven silent recordings | `Builds/HerringboneTest/Review.html` |
| 0.10.13 tests, builds and [Windows kits](WindowsQA.md) | `Builds/HerringboneTest/Verification/` and `Builds/HerringboneDemo/Verification/` |
| 0.10.13 [commercial reviews](Commercial.md#independent-reviews-for-01013) | `Builds/HerringboneTest/Reviews/` |
| 0.10.12 [passengers](Passengers.md#a-passing-glance) and seven silent recordings | `Builds/PortraitLightTest/Review.html` |
| 0.10.12 tests, builds and [Windows kits](WindowsQA.md) | `Builds/PortraitLightTest/Verification/` and `Builds/PortraitLightDemo/Verification/` |
| 0.10.12 [commercial reviews](Commercial.md#independent-reviews-for-01012) | `Builds/PortraitLightTest/Reviews/` |
| 0.10.11 [doorway comparison](Passengers.md#through-the-doors) and silent clips | `Builds/SillStepTest/Review.html` |
| 0.10.11 desktop, motion and network checks | `Builds/SillStepTest/Verification/` |
| 0.10.11 [commercial reviews](Commercial.md#independent-reviews-for-01011) | `Builds/SillStepTest/Reviews/` |
| 0.10.10 [passenger viewer](Passengers.md#under-the-lights) and silent clips | `Builds/SpectacleTest/Review.html` |
| 0.10.10 [lens measurements](Passengers.md#check-the-glass-separately) | `Builds/SpectacleTest/Glass/report.json` |
| 0.10.10 desktop and network checks | `Builds/SpectacleTest/Verification/` |
| 0.10.10 [commercial reviews](Commercial.md#independent-reviews-for-01010) | `Builds/SpectacleTest/Reviews/` |
| 0.10.9 [two-player pictures](Companions.md#a-seat-for-two) | `Builds/FootingTest/Review.html` |
| 0.10.9 [walking comparison](Passengers.md#walking-on-a-moving-train), package and network reports | `Builds/FootingTest/Verification/` |
| 0.10.9 [independent reviews](Commercial.md#independent-reviews-for-0109) | `Builds/FootingTest/Reviews/` |
| 0.10.8 [passenger comparisons](Passengers.md#the-hairline-and-the-collar) and silent recordings | `Builds/TempleTest/Review.html` |
| 0.10.8 verified views, packages and test reports | `Builds/TempleTest/Verification/` |
| 0.10.7 [step comparisons](Passengers.md#from-platform-to-seat) and six films | `Builds/WeightShiftTest/Review.html` |
| 0.10.7 [companion checks](Companions.md#when-a-ticket-offer-goes-stale) and offline packages | `Builds/WeightShiftTest/Verification/` |
| 0.10.7 [independent reviews](Commercial.md#independent-reviews-for-0107) | `Builds/WeightShiftTest/Reviews/` |
| 0.10.6 [passenger comparisons](Passengers.md#at-the-platform-edge), stamp guide and films | `Builds/PartingTest/Review.html` |
| 0.10.6 [invitation checks](Companions.md#blocking-the-person-who-invited-you) and package evidence | `Builds/PartingTest/Verification/` |
| 0.10.6 [independent reviews](Commercial.md#independent-reviews-for-0106) | `Builds/PartingTest/Reviews/` |
| 0.10.5 [seated passengers](Passengers.md#the-evening-paper), the demo and five silent films | `Builds/NewsprintTest/Review.html` |
| 0.10.5 [companion seating](Companions.md#sitting-in-a-narrow-place), [save recovery](Cloud.md#passport-recovery-in-0105) and package checks | `Builds/NewsprintTest/Verification/` |
| 0.10.5 [independent reviews](Commercial.md#independent-reviews-for-0105) | `Builds/NewsprintTest/Reviews/` |
| 0.10.4 [twelve passengers](Passengers.md#twelve-passengers-in-profile), three angles and five films | `Builds/DaylightTest/Review.html` |
| 0.10.4 [joining together](Companions.md#two-friends-joining-at-once), capacity and installs | `Builds/DaylightTest/Verification/` |
| 0.10.4 [independent reviews and the demo](Commercial.md#independent-reviews-for-0104) | `Builds/DaylightTest/Reviews/` |
| 0.10.3 [briefcases and hair](Passengers.md#carrying-a-briefcase), four walkers and five films | `Builds/TransferTest/Review.html` |
| 0.10.3 [meeting on a moving train](Companions.md#meeting-on-a-moving-train), multiplayer and package checks | `Builds/TransferTest/Verification/` |
| 0.10.3 [two rounds of independent reviews](Commercial.md#independent-reviews-for-0103) | `Builds/TransferTest/Reviews/` |
| 0.10.2 [under the straps](Passengers.md#under-the-straps), three crowd levels and five films | `Builds/MorningRideTest/Review.html` |
| 0.10.2 [meeting upstairs](Companions.md#meeting-on-the-landing), group and install checks | `Builds/MorningRideTest/Verification/` |
| 0.10.2 [next ticket reviews](Commercial.md#independent-reviews-for-0102) and [second-ride pilot](SecondRide.md) | `Builds/MorningRideTest/Reviews/` |
| 0.10.1 [hands in motion](Passengers.md#hands-in-motion), five films and their earlier versions | `Builds/PlatformLightTest/Review.html` |
| 0.10.1 [seated replies](Companions.md#return-a-greeting) and gesture evidence | `Builds/PlatformLightTest/Bench/` and `Verification/` |
| 0.10.1 [subscription timing](Commercial.md#independent-reviews-for-0101) and independent reviews | `Builds/PlatformLightTest/Reviews/` |
| 0.10.0 [sleeves and glasses](Passengers.md#the-morning-commute), matched stills and silent films | `Builds/ShoulderTest/Review.html` |
| 0.10.0 [departure at Akasaka-mitsuke](Companions.md#waving-at-akasaka-mitsuke), install and room checks | `Builds/ShoulderTest/Akasaka/` and `Verification/` |
| 0.10.0 [paired refunds](Commercial.md#independent-reviews-for-0100) and two independent reviews | `Builds/ShoulderTest/Reviews/` |
| 0.9.9 [passenger comparisons](Passengers.md#free-hands-at-ōtemachi) and four silent films | `Builds/IslandWatchTest/Review.html` |
| 0.9.9 [two views of the same departure](Companions.md#across-the-island-at-ōchanomizu), install and room checks | `Builds/IslandWatchTest/River/` and `Verification/` |
| 0.9.9 [failed joins](Commercial.md#independent-reviews-for-099) and two independent reviews | `Builds/IslandWatchTest/Reviews/` |
| 0.9.8 [boarding, walking and taking a seat](Passengers.md#eight-steps-at-ōtemachi) | `Builds/PlatformStepTest/Boarding/`, `People/` and `Seat/` |
| 0.9.8 [shared island](Companions.md#across-the-island-at-ōchanomizu), group ride and install reports | `Builds/PlatformStepTest/Verification/` |
| 0.9.8 [commercial stress case](Commercial.md#independent-reviews-for-098) and separate agy and Claude reviews | `Builds/PlatformStepTest/Reviews/` |
| 0.9.7 [six waves and bows](Passengers.md#waving-and-bowing-at-ōtemachi) and four lines | `Builds/CourtesyTest/Courtesy/` and `Builds/CourtesyTest/People/` |
| 0.9.7 [quick chat on both screens](Companions.md#quick-chat-gestures) | `Builds/CourtesyTest/Bench/` |
| 0.9.7 build, test and network reports | `Builds/CourtesyTest/Verification/` |
| 0.9.7 [early closure reviews](Commercial.md#independent-closure-reviews-for-097) | `Builds/CourtesyTest/Reviews/` |
| 0.9.6 [passenger close-ups](Passengers.md#eye-movement-and-the-turn-into-the-train) and four lines | `Builds/ArrivalTest/Greetings/` and `Builds/ArrivalTest/People/` |
| 0.9.6 [waiting on the platform](Companions.md#wait-at-the-destination-in-096) and [postcards](Postcards.md#arrival-photo) | `Builds/ArrivalTest/Through/` |
| 0.9.6 reports, installation checks and network tests | `Builds/ArrivalTest/Verification/` |
| 0.9.6 [cash planning](Commercial.md#independent-funding-reviews-for-096) with separate agy and Claude reviews | `Builds/ArrivalTest/Reviews/` |
| 0.9.5 [portraits and four journey views](Portraits/index.html) | `Builds/SweepTest/Review.html` and `Builds/SweepTest/Greetings/` |
| 0.9.5 [walking, boarding and taking a seat](Passengers.md#walking-boarding-and-sitting-in-095) | `Builds/SweepTest/People/Otemachi.mp4` |
| 0.9.5 original captures from two local players | `Builds/SweepTest/Seats/` |
| 0.9.5 installation checks, test reports and network evidence | `Builds/SweepTest/Verification/` |
| 0.9.4 [meeting screen](Companions.md#keep-ticket-02) and downloads | `Builds/RendezvousTest/Review.html` |
| 0.9.4 [price pilot](PriceDecision.md#paired-reminder-pilot) and [independent reviews](Commercial.md#paired-price-reviews-for-094) | [Private prompts](../Tools/PairPrice.html) and `Builds/RendezvousTest/Reviews/` |
| 0.9.4 build, installation, network, startup and language checks | `Builds/RendezvousTest/Verification/` and `Builds/RendezvousTest/Bench/` |
| 0.9.3 [six passengers at Ōtemachi](Passengers.md#a-wave-at-ōtemachi) | `Builds/GreetingTest/Greetings/index.html` |
| 0.9.3 local downloads and companion prints | `Builds/GreetingTest/Review.html` |
| 0.9.3 Unity, installation, network and startup evidence | `Builds/GreetingTest/Verification/` |
| 0.9.2 [seating for two](Companions.md#sit-beside-a-friend-in-092) and local packages | `Builds/SeatmateTest/Review.html` |
| 0.9.2 [price reviews](Commercial.md#separate-price-reviews-for-092) by agy and Claude | `Builds/SeatmateTest/Reviews/` |
| 0.9.2 startup, installations, network checks and captures | `Builds/SeatmateTest/Verification/` and `Builds/SeatmateTest/Bench/` |
| 0.9.1 seat film, passenger comparisons and packages | `Builds/CombTest/Review.html` |
| 0.9.1 [independent preview reviews](Commercial.md#independent-reviews-during-091) | `Builds/CombTest/Reviews/` |
| 0.9.1 tests, startup, upgrades and rollbacks | `Builds/CombTest/Verification/` |
| 0.9.0 passenger films, stills and packages | `Builds/FootfallTest/Review.html` |
| 0.9.0 [independent reviews](Commercial.md#independent-reviews-of-090) | `Builds/FootfallTest/Reviews/` |
| 0.9.0 build, startup, upgrades and rollbacks | `Builds/FootfallTest/Verification/` |
| 0.8.9 local gallery and packages | `Builds/FluorTest/Review.html` |
| 0.8.9 build, startup, upgrades and rollbacks | `Builds/FluorTest/Verification/` |
| 0.8.8 local gallery and packages | `Builds/CursorTest/Review.html` |
| 0.8.7 comparison gallery | `Builds/ThresholdTest/Review.html` |
| [Four lines in one visit](StationWalk/index.html) | `Builds/FluorTest/Walk/index.html` and [movement trace](StationWalk/path.csv) |
| [Floor reflections in 0.8.6](Otemachi.md#a-softer-reflection-on-the-station-floor) | `Builds/MitaTest/Verification/Polish.json` |
| [Walk, board and depart](TozaiWalk.md) | `Builds/ThresholdTest/Uncut/Uncut.mp4` · 79 seconds, no audio |
| [Silent footage from all four lines](Coachwork.md#watch-in-motion) | `Builds/ThresholdTest/Motion/Otemachi.mp4` · Scripted camera, 26 seconds |
| [Passing commuters](Passengers.md#passing-commuters-in-087) | `Builds/ThresholdTest/Verification/Walkers.json` · 8 fixed views compared with 0.8.6 |
| [Standing passengers](Passengers.md#holding-a-strap-in-083) | `Builds/ThresholdTest/Straps/Straps.mp4` · 16 seconds, silent · `Builds/ThresholdTest/Straps/report.json` |
| [Carriage windows and platform reflections](Coachwork.md#passengers-through-the-glass-in-087) | `Builds/ThresholdTest/Verification/Windows.json` · eight exterior views compared with 0.8.6 |
| [Matched carriage views](Coachwork.md#what-changed-in-the-captures) | `Builds/ThresholdTest/Review.html#platforms` and `Builds/ThresholdTest/Verification/Aisles.json` |
| [Train exteriors at Ōtemachi](Coachwork.md) | `Builds/ThresholdTest/Review.html#platforms` and `Builds/ThresholdTest/Verification/Livery.json` |
| [Platform edges and ceilings in 0.7.6](PlatformEdge.md) | `Builds/DetailTest/Review.html#platforms` and `Builds/DetailTest/Verification/EdgePixels.json` |
| [Outdoor platform finishes](Paving.md) | `Builds/HonedTest/Verification/Paving.json` and `Builds/HonedTest/Review.html#paving` |
| [Carriage finishes](Bench.md) | `Builds/ThresholdTest/Review.html#platforms` and `Builds/ThresholdTest/Verification/CarriagePixels.json` |
| [Two riders in one frame](Postcards.md#two-riders-in-one-frame) | `Builds/ThresholdTest/Review.html#bench` and `Builds/ThresholdTest/Verification/Bench.json` |
| [Choose demo stamps](DemoStamps.md) | `Builds/ThresholdTest/Review.html#marks` and `Builds/ThresholdTest/Import/report.json` |
| Demo photos and transfers | [Instructions](Ochanomizu.md#preview-ticket-11-in-the-demo) and `Builds/CursorTest/Cards/report.json` |
| Signal interruption and recovery | [Instructions](Companions.md#when-the-signal-pauses) and `Builds/HonedTest/Verification/Split.json` (0.7.2 images) and `Builds/ThresholdTest/Verification/BoardGap.json` |
| Private solo preview | [English and Japanese guide](../Tools/Transfers.html) · five transfers, no account or billing |
| Solo price study | [Protocol](Wayfinding.md#solo-price-study) and [offline worksheet](../Tools/Wayfinding.html) · one price per participant, no billing |
| Private Playtest study | [Launch choices](SteamPlaytest.md#ticket-02-for-two-friends), [protocol](SharedSample.md) and [worksheet](../Tools/SharedSample.html) |
| Ticket 02 local Mac rehearsal | `Builds/ThresholdTest/Private/Read first.txt` and `Builds/ThresholdTest/Verification/sample.json` |
| Ticket 02 walk and both journals | `Builds/ThresholdTest/Verification/Whole.json` |
| 0.7.0 silent video of the track 5 transfer and boarding | `Builds/ArrowTest/Track5.mp4` · 1080p at 30 fps, 24 seconds with cuts |
| Ōtemachi graphics comparison | [Method](Otemachi.md#compare-the-four-platforms) and `Builds/CombTest/Presets/index.html` |
| Missed train, both players | [Route](Companions.md#if-one-of-you-misses-the-train) and `Builds/SignalTest/Verification/Reunion.json` |
| Observation plan for new pairs | [Instructions](Reunion.md) and [offline worksheet](../Tools/Reunion.html) |
| 0.6.0 silent Ōtemachi trip, 24 seconds | `Builds/CounterTest/Window.mp4` |
| 0.5.8 silent postcard film, 24 seconds | `Builds/PostcardTest/Postcards.mp4` |
| Portable Windows tests | [Instructions](WindowsQA.md) and `Builds/ReliefTest/WindowsQA/` or `Builds/ReliefDemo/WindowsQA/` |
| Compare approved studies locally | [Study review](../Tools/StudyReview.html) and [preregistration guide](StudyReview.md) |
| 0.5.7 silent departure, 24 seconds | `Builds/FocusTest/Focus.mp4` |
| 0.8.8 upgrade and rollback | [Rehearsal](InstallRehearsal.md) and `Builds/CursorTest/Verification/Test.json` and `Demo.json` |
| Price comparison and spending decision | [Guide](PriceDecision.md) and [worksheet](../Tools/Revenue.html#paid) |
| 0.5.6 silent passenger film, 24 seconds | `Builds/StrideTest/Passengers.mp4` |
| 0.5.5 silent window preview, 25 seconds | `Builds/WindowTest/Windows.mp4` |
| First-time rider pilot | [Instructions](Wayfinding.md) and [offline worksheet](../Tools/Wayfinding.html) |
| 0.8.7 independent review files | `Builds/ThresholdTest/Reviews/agy.md` and `Builds/ThresholdTest/Reviews/Claude.md` |
| 0.8.5 independent review files | `Builds/TailorTest/Reviews/agy.md` and `Builds/TailorTest/Reviews/Claude.md` |
| 0.8.4 independent review files | `Builds/GazeTest/Reviews/agy.md` and `Builds/GazeTest/Reviews/Claude.md` |
| 0.8.3 independent review files | `Builds/VistaTest/Reviews/agy.md` and `Builds/VistaTest/Reviews/Claude.md` |
| 0.8.2 independent review files | `Builds/LumenTest/Reviews/agy.md` and `Builds/LumenTest/Reviews/Claude.md` |
| 0.8.1 independent review files | `Builds/GripTest/Reviews/agy.md` and `Builds/GripTest/Reviews/Claude.md` |
| 0.8.8 Unity reports, silent startup and local network checks | `Builds/CursorTest/Verification/` |
| End-of-demo study | [Extra routes](../Tools/NextTrip.html#routes) or [Yamanote in the rain](../Tools/NextTrip.html#weather) and the [study instructions](Commercial.md#window-review-for-055) |
| 0.5.4 silent transfer preview, 20 seconds | `Builds/AkasakaTest/Akasaka.mp4` |
| Offline pilot after the first demo stamp | [Two floors](../Tools/NextTrip.html#walk) or [Extra services](../Tools/NextTrip.html#rail) and [study instructions](Commercial.md#akasaka-mitsuke-review-for-054) |
| 0.5.3 passenger gallery, guide and independent reviews | `Builds/PassengerMapTest/Review.html` |
| 0.5.2 Tokyo comparisons, ticket screens and review sequences | `Builds/CentralTest/Review.html` |
| Silent 71-second walk from the subway to track 1 | `Builds/CentralTest/Tokyo.mp4` |
| Unpriced first-look test for participants | [River first](../Tools/FirstLook.html#A) or [Arcade first](../Tools/FirstLook.html#B) from the local checkout |
| 0.5.2 brief, five original images and independent responses | `Builds/CentralTest/Reviews/` |
| 0.5.1 Ōtemachi comparisons, graphics presets and frame intervals | `Builds/LightingTest/Review.html` |
| Silent 29-second Ōtemachi walk through all four lines | `Builds/LightingTest/Otemachi.mp4` |
| 0.5.0 companion views, portraits and ten graphics menus | `Builds/CompanionTest/Review.html` |
| Silent 15-second edit from two local players at Tokyo Station | `Builds/CompanionTest/Companions.mp4` |
| 0.5.0 brief and independent reviews | `Builds/CompanionTest/Reviews/` |
| Private companion trial with eight pairs | [Observer form](../Tools/PairTrial.html) and [protocol](Companions.md#observer-protocol) |
| 0.4.9 crowd comparisons | `Builds/InterchangeTest/Review.html` |
| Silent 31-second tour of all four Ōtemachi lines | `Builds/InterchangeTest/Otemachi.mp4` |
| 0.4.8 cabin comparisons | `Builds/CarriageTest/Review.html` |
| Silent 25-second capture of a ride, a printed map, seating and the rain | `Builds/CarriageTest/Saloon.mp4` |
| 0.4.7 room test, localized messages and downloads | `Builds/GroupTest47/Review.html` |
| Live Steam evidence to collect | [Scorecard](../Tools/SteamReadiness.html) and [instructions](SteamReadiness.md) |
| Separate multiplayer trial | [Private Steam Playtest](SteamPlaytest.md) and [first trip for two](Playtest-journey.txt) |
| 0.4.6 graphics comparisons and river views | `Builds/RiverTest/Review.html` |
| 30-second silent film of Ōchanomizu, the eastern footbridge and three moving trains | `Builds/RiverTest/River.mp4` |
| 22-second silent gameplay edit with the passenger editor and carriage | `Builds/PassengerTest/Passengers.mp4` |
| 0.4.5 brief and independent reviews | `Builds/PassengerTest/Reviews/` |
| 0.4.4 silent gameplay edit of ticket 09 | `Builds/WestTest/Shinjuku.mp4` |
| 0.4.1 Ōtemachi, camera control and quick chat captures | `Builds/GroupTest/Captures/` |
| Templates for consented observations, prices and wishlist scenarios | [Offline study](../Tools/Playtest.html), [observer guide](Playtest.md) and [study protocol](Commercial.md#run-the-ōtemachi-demo-study) |
| Offline subscription rehearsal | [Archive Club](../Tools/ArchiveClub.html) |
| 0.4.0 preview footage, 33 seconds, silent | `Builds/SteamTest/Passenger-trailer.mp4` |
| 0.4.0 comparison of four camera positions | `Builds/SteamTest/Compare.html` |
| 0.4.0 uncaptioned Unity game captures, including views with the normal HUD | `Builds/SteamTest/Captures/` |
| Capsule, title, icon and hero candidates | `Builds/SteamTest/Artwork/` |
| 0.3.0 common brief and original independent replies | `Builds/SteamTest/Reviews/` |

</details>

**For silent testing**, extract a current local ZIP and run the included `Start-silent.command` on Mac or `Start-silent.cmd` on Windows. Keep the script beside the extracted game. It starts in offline mode with sound effects, voice playback and microphone capture disabled. Opening the game executable directly can play sound.

Build outputs stay outside Git. Extract the entire ZIP to play. Keep the notices and guides with the player. The commercial builder has a separate validation path. Never send a QA ZIP or a sample ID build to customers. See the [Steam deployment guide](SteamDeployment.md) and [separate demo workflow](DemoDeployment.md) for reproducible commands, IDs, package contents, platform signing and SteamPipe testing.

## What the tests establish

### Local build 0.10.30

* Both build runs passed 1,487 Edit Mode and 103 Play Mode tests in Unity 6000.7.0f1. All 695 product files matched the checkout. The extracted full and demo Mac players launched silently with Metal. Updates and rollbacks passed against 0.10.29 on both platform file sets. Native Windows gameplay remains unverified.
* The [portrait viewer](Passengers.md#faces-on-the-tōzai-line) compares 36 pairs of frames. Two profiles initially exceeded the 1.15 mm detail transition limit. Adjusting the mesh brought both within it. Both viewer versions passed at four widths. The first boarding take changed resolution and was discarded. The replacement decoded through 720 frames without audio.
* The station walk covered 768.59 m in 5,244 steps across all four lines. Both editions captured 40 title and ticket views. The demo captured 112 arrival views.
* Tokyo and Shiosai each restored 16 local players after refusing a seventeenth. The shared journey, private pair and two host-loss exercises passed. Six Steam rehearsal players and three Windows previews passed offline checks. Production checks rejected the synthetic IDs. Real account invitations, relays and payments remain untested.

<details>
<summary>Earlier test results and limitations</summary>

### Local build 0.10.29

* Unity 6000.7.0f1 passed 1,481 Edit Mode and 103 Play Mode tests. All 390 Python tests and 13 Node test scripts passed. Fifteen offline browser suites passed at four widths each.
* [A change of pace](Passengers.md#a-change-of-pace) compares two walking speeds, four shorter movements and 36 portrait views. The walking shots matched over 360 original images. Both viewers passed at 1,366, 860, 375 and 320 pixels. Five longer films decoded through 2,130 frames. Both [continuous walks](TozaiWalk.md) decoded in full without audio. The fixed camera timing cannot establish performance on a target machine.
* An early test caught passengers cutting short a bow. Restoring the weight shift fixed the bow and kept the walking hand on its intended path. Another test caught a cuff that barely turned on the forward swing. The revised motion passed all 23 focused tests. See `Builds/BalanceTest/Verification/BeforeBow/` and `BeforeWrist/` for the earlier failures.
* The walk covered 768.59 m in 5,244 steps across all four lines. Each edition has 40 title and ticket views in ten languages. The demo also has 112 arrival and 75 album views. The [Tokyo preview study](Wayfinding.md#tokyo-station-clip) uses two stills from the same recording. There are no human results yet.
* Tokyo and Shiosai each filled with a host and 15 guests over loopback, refused a seventeenth participant and reopened a place after a departure. The shared journey, private pair and two host-loss exercises passed. A waiting passenger can now [meet a train as it reverses](Voice.md#meeting-a-train-at-the-end-of-a-line) on the same platform as the rider.
* Both extracted Mac players passed ad hoc signature checks and started silently with Metal. [Update, rollback and recovery](InstallRehearsal.md) passed against 0.10.28 on both platform file sets. The [Windows kits](WindowsQA.md) passed inspection and correctly rejected package checks as proof of gameplay.
* An interruption after compilation required resuming packaging from the retained binaries. Six Steam rehearsal players and three Windows depot previews passed offline checks against the same source fingerprint as the local editions. Production checks rejected the rehearsal IDs. Real payments, invitations, Steam relays and uploads remain untested.

### Local build 0.10.28

* Unity 6000.7.0f1 passed 1,473 Edit Mode and 101 Play Mode tests. All 378 Python tests and 13 Node test scripts passed. Fifteen offline browser suites passed at four widths each.
* [A glance across the platform](Passengers.md#a-glance-across-the-platform) compares 36 matched portraits, two six-second glances and four 75-frame movements. The two viewers passed at 1,366, 860, 375 and 320 pixels. All 720 original gaze frames passed hash checks. The five silent 1080p films decoded through 2,130 frames. The [79-second Ōtemachi ride and 60-second Tokyo walk](TozaiWalk.md) passed separate 720p checks. These scripted samples use fixed timing. Measure performance independently.
* The scripted walk covered 768.59 m in 5,244 steps across all four lines. Both editions captured [40 title and ticket views](Wayfinding.md#the-title-invitation) in ten languages. The demo captured 112 arrival and 75 album views. The [Tokyo preview study](Wayfinding.md#tokyo-station-clip) has no participant results.
* A host and 15 guests filled Tokyo and Shiosai separately over loopback. Each room refused a seventeenth rider, then admitted that rider after a vacancy. Neither run logged an invalid KCP send. The shared journey, private pair and two host-loss exercises passed. A guest can now [stay on their own journey](Voice.md#arriving-on-foot-at-otemachi) if a crowded landing has no safe space.
* Both extracted Mac players passed ad hoc signature checks and started silently with Metal. [Update, rollback and recovery](InstallRehearsal.md) passed against 0.10.27 for both editions and operating systems. The [Windows kits](WindowsQA.md) passed package inspection and rejected those reports as proof of native gameplay.
* Six Steam rehearsal players and three Windows depot previews passed offline. The rehearsal and local builds share a source fingerprint. The production check rejected rehearsal IDs. No real payments, invitations, Steam relays or uploads were tested.
* An early Play Mode run caught a 5.87 mm shift in the hairline between detail levels. Holding the part in place restored the existing 5 mm limit. Packaging then caught stale versions on three guides. Both builds ran again from clean copies with the corrected guides. Future runs [check all three editions](../Tools/steam_release.py) before import. See `Builds/GlanceTest/Verification/BeforeHairline/` and `GuideMismatch/` for the earlier failures.

### Local build 0.10.27

* Unity 6000.7.0f1 passed 1,466 Edit Mode and 97 Play Mode tests. The tools passed 367 Python and 67 Node tests. Fourteen offline tools passed browser exercises at four widths.
* [The passenger study](Passengers.md#through-the-train-doors) compares 36 views of twelve people and four 75-frame movements. Both viewers passed at 1,366, 860, 375 and 320 pixels. Five silent 1080p films decoded through 2,130 frames. The separate [79-second walk](TozaiWalk.md) recorded 2,370 consecutive 720p frames without audio. These staged sequences use a fixed time step. Measure performance separately on representative hardware. Close-ups still show angular hair and stiff hands.
* The scripted walk covered 768.59 m in 5,244 steps across all four lines. Each edition captured [40 title and ticket views](Wayfinding.md#the-title-invitation) in ten languages. The demo also passed 112 arrival and 75 album views. Test whether new players understand the difference between track numbers and stop counts.
* A host and 15 guests filled both Tokyo and Shiosai in separate loopback runs. Each group refused the seventeenth rider and later admitted that rider after a vacancy. Neither test logged invalid KCP sends. The shared journey, private pair sample and both host-loss exercises passed. See [arrivals on crowded stairs](Voice.md#arriving-on-foot-at-otemachi) for the limits of landing placement. When a flight and its landing both fill, bodies can still overlap.
* Both extracted Mac players passed ad hoc signature verification and launched silently with Metal. [Update, rollback and recovery](InstallRehearsal.md) passed with 0.10.26 on both file sets. Both Windows archives passed inspection. The [Windows reviewer](WindowsQA.md) rejected package checks as evidence of native play.
* Six Steam rehearsal players and three Windows previews passed offline. The local and rehearsal reports share the same game source hash. The production check refused the synthetic IDs. No live Steam accounts, payments, invitations, relays or uploads were tested.
* The first clean import emptied Unity’s generated URP runtime list. The [input check](../Tools/steam_release.py) now accepts the exact empty-list variant and rejects other changes to that file. Two earlier Play Mode failures caught restricted tie swing and finger curl. Both passed after correcting the tie and relaxed hand. Unity’s performance reader reported malformed XML while two test jobs ran together. All 1,466 Edit Mode tests passed again in isolation without that error. See `Builds/DrapeTest/Verification/Serial.xml`, `Serial.log`, `Import.diff` and `PreviousAnimation/`.

### Local build 0.10.26

* Unity 6000.7.0f1 passed 1,451 Edit Mode and 94 Play Mode cases. The tool suites passed 359 Python and 67 Node tests. Thirteen offline tools passed at four browser widths. The new `--work-dir` option for [both builders](SteamDeployment.md#build-both-local-editions) has separate tests for location, isolation and cleanup.
* [The passenger comparison](Passengers.md#getting-up-from-the-bench) covers twelve people from three angles and two 75-frame views of the bench. The station walk crossed all four lines in 5,244 steps over 768.59 m. Each edition recorded 22 first and returning views including both English previews. The demo also passed 112 arrival views and 75 album views. These are automated checks with virtual controls. See the [next-trip task](Wayfinding.md#coming-back-after-ticket-01) for untested assumptions.
* Both local rooms reached 16 players, refused the seventeenth and admitted the same guest after a vacancy. There were no invalid KCP sends. The shared journey, sample and both host-loss exercises passed on loopback. Separate tests cover [placing guests on foot](Voice.md#arriving-on-foot-at-otemachi). The capacity tests measure roster visibility. They do not prove that every avatar is separated on a narrow flight. Use matching protocol 19 for standard rides and 32787 for the two-player sample.
* Both comparison viewers passed at 1,366, 860, 375 and 320 pixels. Five silent 1080p films covered 2,130 frames. The additional [79-second Tōzai walk](TozaiWalk.md) captured 2,370 consecutive 720p frames with no audio. The replay used scripted inputs and a fixed time step. Use separate measurements for frame rate on player hardware.
* Both Mac packages passed ad hoc signature checks and started silently on Metal. Both Windows archives passed package inspection. The [Windows review](WindowsQA.md) correctly rejected package checks in place of native playthroughs. Both editions passed [upgrade, rollback, restoration and reinstall](InstallRehearsal.md) with 0.10.25 on both file sets.
* Six Steam rehearsal builds and three Windows previews passed with synthetic IDs. The production check rejected the rehearsal IDs. No Steam upload, payment, license, invitation or relay test took place.
* Temporary Unity projects lost package files during an initial Windows compilation, a separate camera build and the first Steam rehearsal. The rehearsal failed when UberPost could not read ScreenCoordOverride.hlsl. The rerun on the project drive passed the affected departure test. The Windows and rehearsal failure records are kept under `Builds/ContourTest/Verification/`. The earlier attempts produced the same game inputs for the loopback tests. The reruns used a separate temporary project root on the larger drive. Only game inputs are covered by the build fingerprint.

### Local build 0.10.25

* Unity 6000.7.0f1 passed 1,424 Edit Mode and 94 Play Mode cases. The tool suites passed 355 Python and 67 Node tests. Five additional [campaign calculation tests](Tress/Demand.test.cjs) passed. Thirteen existing offline tools and the campaign worksheet passed browser exercises at 1,280, 860, 375 and 320 pixels.
* Concurrent Unity sessions reported a performance XML read error. All 1,424 Edit Mode cases passed again in isolation without that error. See `Builds/TressTest/Verification/Serial.xml`. The passenger shader still warns about a possible negative base in the glasses outline calculation. Current frames use positive lens dimensions and absolute coordinates. Check the rims on Windows hardware.
* Both [comparison viewers](Passengers.md#stepping-off-the-train) passed at widths of 1,366, 860, 375 and 320 pixels. All 36 portrait pairs loaded. The three staged train door clips have 300 paired frames. The five silent 1080p films decoded through all 2,130 frames. The scripted 5,244-step walk connected all four lines over 768.59 m.
* In the demo, 112 receipt, guide and walker views plus 75 ticket album views passed. Test the [controller guide](Wayfinding.md#reading-the-arrival-guide) separately with new riders and real hardware. The [independent reviews](Commercial.md#independent-reviews-for-01025) used still images and hypothetical economics.
* The local multiplayer lab completed both journeys and recovered after losing the host in both worlds. Tokyo and Shiosai each admitted 16 local players, refused a seventeenth and admitted that same guest when a player left. Tests for [late messages](Voice.md#messages-after-removal-or-recovery) exercised the registered message handlers. Steam identities, relay behaviour, cross-platform joins and real-world latency remain unverified.
* Both Mac archives passed signature integrity checks and silent Metal startup. Windows archive contents passed inspection. The review tool rejected these checks as evidence of a [native Windows playthrough](WindowsQA.md). Both editions passed the [upgrade, rollback and reinstall checks](InstallRehearsal.md) with 0.10.24 on both file sets.
* Six Steam builds and three local previews used synthetic IDs. Verification passed for rehearsals and the production check rejected them. No upload or Steam license test took place.

### Local build 0.10.24

* Unity 6000.7.0f1 passed 1,415 Edit Mode and 94 Play Mode tests. The tools passed 355 Python and 67 Node tests. Both [silent viewers](Passengers.md#keeping-pace) passed at widths of 1,366, 860, 375 and 320 pixels. The lab compared 270 frames of walking and alighting and 150 frames of the bench sequence.
* A 5,244-step walk connected all four lines over 768.59 m. Five 1080p clips cover 2,130 frames of crowd movement, boarding, taking a seat and a simulated peer at the doorway.
* The offline demo check recorded 102 views, including all four transfer examples and both layouts in ten languages. It used virtual keyboard and controller input. [Independent reviews](Commercial.md#independent-reviews-for-01024) covered seven stills and the purchase proposal. Check physical devices, mouse selection and comprehension with new players.
* Tokyo and Shiosai each filled a local room with 16 players, refused a seventeenth player and admitted the same player after a departure. The local tests also exercised shared journeys and host loss. [Live Steam tests](SteamPlaytest.md) remain outstanding.
* Both Mac packages passed ad hoc signature checks and started offline with sound disabled. Windows file checks passed. [Native Windows testing](WindowsQA.md) is still required. Upgrade and rollback used 0.10.23. The full game [recovered a fresh profile](InstallRehearsal.md#recover-a-fresh-profile) using simulated remote storage for both platforms.
* The six Steam rehearsal builds and three Windows previews used synthetic IDs. The production check rejected those IDs. No Steam upload took place.

### Local build 0.10.23

* Unity 6000.7.0f1 passed 1,402 Edit Mode and 94 Play Mode cases. The tools passed 355 Python and 67 Node tests. Both [portrait viewers](Passengers.md#passenger-profiles) passed at widths of 1,366, 860, 375 and 320 pixels. The two sides of the 270-frame film matched at all 21 sampled camera and head positions.
* The 5,244-step walk reached all four lines over 768.59 m. Four silent 1080p clips cover 1,890 frames of walking, seating and boarding. The local peer replay adds 240 frames at the doorway. The [independent reviews](Commercial.md#independent-reviews-for-01023) cover paired stills and the purchase proposal.
* A host and 15 local guests filled each world, refused one more guest and admitted that guest after a departure. The first Shiosai run recorded the refusal but timed out before confirming five seconds of stable membership. An unchanged repeat completed the full sequence. The local lab exercised shared journeys and host loss. [Test overlapping invitations](SteamPlaytest.md) with separate accounts and machines before advertising Steam multiplayer.
* Both Mac archives passed ad hoc signing checks and started offline with audio disabled. The Windows archives passed inspection. [Run the players on Windows](WindowsQA.md) before signing off. Upgrade and rollback used 0.10.22. The [clean profile test](InstallRehearsal.md#recover-a-fresh-profile) recovered the full journal and stamps from simulated remote storage on both platform file sets.
* Six Steam rehearsal players and three Windows previews use synthetic IDs. The rehearsal passes the private test and fails production validation as intended. Real IDs, store approval, signing and live account checks are outstanding.

### Local build 0.10.22

* Unity 6000.7.0f1 passed 1,386 Edit Mode and 94 Play Mode cases. The tools passed 353 Python tests and 67 Node tests. The [comparison viewer](Wool/index.html) and extended review passed at 1,366, 860, 375 and 320 pixels. Twelve portraits have three views each. All three paired clips are silent and four seconds long.
* The scripted 5,244-step walk reached all four lines over 768.59 m. Four 1080p clips show 1,890 frames of walking, boarding, sitting and turning. The [separate replay](Passengers.md#watching-a-companion) checks another 240 frames, including a walking update just before the remote rider steps through the doorway in each direction.
* A host and 15 local guests filled each world, refused one more guest and accepted the retry after a departure. The paired ride, two-player sample and host-loss checks exercise local networking. Retest with entitled accounts on separate machines before advertising Steam multiplayer.
* Both Mac archives passed ad hoc signing checks and started offline with audio disabled. The Windows archives passed inspection. Run the [native checks](WindowsQA.md) on target hardware. Upgrade and rollback used 0.10.21 as the previous build.
* The six Steam rehearsal players and three Windows previews use synthetic IDs. They cannot establish access or be released. Keep the [one-time purchase proposal](Commercial.md#independent-reviews-for-01022) provisional.

### Local build 0.10.21

* Unity 6000.7.0f1 passed 1,377 Edit Mode and 94 Play Mode tests. Both fonts cover 1,508 resource characters. The tools passed 353 Python tests and 67 Node tests. The [comparison viewer](Crossing/index.html) works at 1,366, 860, 375 and 320 pixels. The [wording study](Wayfinding.md#ochanomizu-wording-study) is ready for volunteers. Its automated tests used synthetic answers.
* The scripted [Ōtemachi walk](Passengers.md#four-steps-to-the-landing) visited the four lines over 768.59 m in 5,244 steps. The [Ōchanomizu walk](Ochanomizu.md#from-the-local-to-the-rapid) covered 85.872 m in 1,500 frames, ending at the open door. The four longer films of walking, boarding, sitting and turning contain 1,890 frames in total.
* Tokyo and Shiosai each accepted 16 local peers, refused a seventeenth and admitted the same guest after a departure. Seat claims now expire after four seconds of silence even if the server has yet to run its next cleanup. Delayed messages cannot restore an old claim. Repeat the [blocked invitation check](Voice.md#block-a-sender-during-admission-in-01020) on separate Steam accounts.
* Both Mac archives passed ad hoc signature and silent offline startup checks. The Windows kits passed package inspection. Complete the [native rides](WindowsQA.md) on Windows. The local upgrade and rollback rehearsal used 0.10.20 as the previous release.
* Rechecked all six rehearsal players and three Windows previews against an export of the staged source. The [combined check](SteamDeployment.md#check-products-together) accepted the set in rehearsal mode and rejected the synthetic IDs in ordinary mode. No upload, entitlement, live Steam connection or payment was attempted.

### Local build 0.10.20

* Unity 6000.7.0f1 passed 1,366 Edit Mode and 94 Play Mode cases. The tools passed 343 Python and 62 Node tests. The [silent viewer](Bridge/index.html), the local review, the price calculator and the wayfinding study passed muted browser checks at 320, 375, 860 and 1,366 pixels (1,280 for the last two).
* The [seated comparison](Passengers.md#riding-the-chiyoda-line) and repeat capture agree on all twelve measured positions and loads. The local review includes the four longer clips, totalling 1,890 frames. The three-angle portrait set covers twelve fictional riders. Hair and faces remain visibly modelled in close-up.
* The 5,244-step Ōtemachi walk reached all four lines over 768.59 m. The separate [Ōchanomizu crossing](Ochanomizu.md#from-the-local-to-the-rapid) followed 85.872 m of continuous movement. Find the original capture, frame log and checks in `Builds/BridgeTest/Transfer/`. Both captures follow scripted routes.
* Both 16-player loopback groups rejected a seventeenth person, then admitted that guest after a rider left. Both host-loss checks, a shared journey and the two-person sample passed. Repeat the [blocked invitation check](Voice.md#block-a-sender-during-admission-in-01020) on separate Steam accounts.
* Both Mac archives passed ad hoc signature and silent offline startup checks. Both Windows packages passed inspection and the checker declined to count either result as gameplay. Upgrade, rollback, restore and reinstall checks used 0.10.19 as the previous build.
* Six rehearsal players and three Windows SteamPipe previews used placeholder IDs. No upload, customer billing or live Steam test occurred. [The independent reviews](Commercial.md#independent-reviews-for-01020) support more evaluation before launch. The proposed offer remains one purchase with recurring billing off.

### Local build 0.10.19

* Unity 6000.7.0f1 passed 1,354 Edit Mode and 94 Play Mode tests. The tools passed 337 Python and 62 Node tests. The [solo pilot](Wayfinding.md#second-boarding-in-the-solo-pilot), [comparison](Corridor/index.html) and local review passed muted browser checks at four widths.
* [The turn into the aisle](Passengers.md#the-turn-into-the-aisle) compares the earlier and current routines in the same scene. See `Builds/CorridorTest/Verification/Aisle.log` for head angles and `Aisle` for all 240 source frames. The four extended silent clips contain 1,890 checked frames. The 36 portraits cover 12 profiles and three angles. They remain visibly modelled.
* A 768.59 m walk connected all four lines in 5,244 steps. Open `Builds/CorridorTest/Walk/index.html` to see the 16 landmarks. An additional walk captured 25 matched views around the [new signs](Otemachi.md#leaving-the-tozai-stairs). Both editions exercised L and virtual R3 replays of ticket 01, restored directions without moving, and retained one stamp after the second replay. The demo also recorded 62 arrival and luggage views and the full game recorded 42.
* On both routes a host and 15 local guests filled a room. The same refused guest joined after a departure. Both host-loss cases, the normal journey and the restricted two-person sample passed on loopback. [Steam text changes](Voice.md#changing-text-filters-during-a-ride) were simulated. Test the real callbacks with separate accounts.
* Both Apple silicon archives passed ad hoc signature checks and started silently offline with Metal. Both Windows x64 archives passed package checks. Both package reports were correctly refused as proof of a Windows playthrough. Use [the Windows instructions](WindowsQA.md) to check the kit scripts and two rides per edition. Upgrade, rollback, restoration and reinstall used synthetic saves.
* The [rehearsal](SteamPlaytest.md) used placeholder IDs for six local players and three Windows SteamPipe previews. No Steam content was uploaded. Real IDs, signing, hardware checks, live Steam rides, permissions and demand validation remain open. See [the two commercial reviews](Commercial.md#independent-reviews-for-01019) before proposing a price.

### Local build 0.10.18

* Unity passed 1,341 Edit Mode and 93 Play Mode tests. All 333 Python and 59 JavaScript tests passed. The [comparison viewer](Sign/index.html) and [first-ride form](Wayfinding.md#second-boarding-in-the-solo-pilot) passed offline at four browser widths.
* In both editions a hidden, silent Mac test player completed ticket 01, replayed with L and restored directions with R3 without moving. Another R3 replay reached Tokyo with walking directions folded away. The journal kept one stamp. See `Signs/report.json` in each build folder. The [Mac probe](../Tools/check_platforms.py) accepts `--by-signs` or `--demo-by-signs`. Only the isolated test project accepts a virtual pad without focus. Test physical controllers separately.
* The demo recorded 75 guide views and 62 arrival and luggage views. The full game recorded 42 arrival and luggage views. The [ticket 11 guide](Sign/en.webp) now follows the same trip as the preview. Check readability with native speakers.
* Both local routes reached 16 players, refused guest 17 and admitted that same guest after a departure. The journey, restricted sample and two host-loss trials passed. The [privacy tests](Voice.md#blocking-the-host-during-a-ride) bring forward the membership check after a block. Steam callback order and real network conditions remain untested.
* An automated 768.59 m walk connected all four Ōtemachi lines in 5,244 movement steps. See `Builds/SignTest/Walk/index.html` for the route and 16 landmarks. The [store kit](StorePage.md#boarding-artwork-for-01016) contains seven in-game screenshots.
* Both Mac archives started with Metal, audio disabled and the offline flag. The local ad hoc signatures passed integrity checks. Upgrade, rollback, restoration and reinstallation checks used synthetic journals on local copies. The Windows kits passed file validation only.
* Six offline builds with synthetic IDs and three Windows SteamPipe previews passed verification. These are private rehearsal outputs. Use the local ZIPs for QA. Keep [native Windows playthroughs](WindowsQA.md), live Steam review, production signing and demand checks open.

### Local build 0.10.17

* Unity passed 1,333 Edit Mode and 92 Play Mode tests. The 332 Python tests and 20 observation worksheet tests passed. Both the comparison and the [pilot](Wayfinding.md#second-boarding-in-the-solo-pilot) ran offline at four browser widths. No findings about actual buyers can be drawn from those tests.
* The [two-client bench trials](Passengers.md#taking-a-seat) each checked 69 views. The four silent clips cover 1,890 frames. The walk between all four platforms covered 768.59 m in the game. The updated demo produced 75 guide captures and 62 views covering arrival, controls and other scenes. Desktop captures used the Mac player and virtual controls.
* Both 16-player rooms refused a seventeenth player, then admitted the same player after a vacancy. The local journey, sample and two simulated host interruptions passed. The [rapid host handoff](Voice.md#when-the-original-host-wins-a-second-election) has simulated Steam membership coverage only.
* Both local editions passed file and installation checks, including rollback to 0.10.16, restore, reinstall and silent startup on macOS. The Windows checks refused package reports as gameplay evidence. The Steam rehearsal verified six players and three Windows previews against the source export using placeholder IDs. No branch was uploaded to Steam. Native Windows playthroughs, signed distribution, independent language review, real Steam sessions and demand tests remain open.

### Local build 0.10.16

* 1,320 Edit Mode, 92 Play Mode and 332 Python tests passed. [Queue checks](Passengers.md#room-to-board) cover both sides of all four lines. Compare twelve matched platform views or inspect the five silent recordings in `Builds/PassageTest/`.
* Local Tokyo and Shiosai rooms each admitted 16 players, refused an extra guest and let them retry after a vacancy. The journey, sample and both host interruption scenarios passed. These trials used local processes. Internet play, Steam invitations and voice still need separate machines.
* Both editions passed local archive, update, rollback, restore, reinstall and silent Mac startup checks. Each exported Windows kit passed its isolated package checks and the review tool rejected a package report submitted as a playthrough. [Native Windows playthroughs](WindowsQA.md) are outstanding.
* The [rehearsal](SteamPlaytest.md#rehearse-packaging-before-you-have-ids) verified six players and three Windows previews against a clean source export. It used placeholder IDs. No Steam upload, customer billing or sales test took place.

### Local build 0.10.15

The project passed 1,311 Edit Mode tests, 92 Play Mode tests and 328 Python tests. The [bench test](Passengers.md#first-visible-movement-on-the-bench) reproduced both jumps with the previous rule, then passed 69 views with the correction. The ordinary 69-view run and a separate run with packet loss, delay and four mid-motion pauses passed. Tokyo and Shiosai each admitted 16 people, refused the seventeenth and let the refused player retry after a vacancy.

The first sample trial reported the guest finishing before its next-line marker. The runner timed the files individually in alphabetical order. It now timestamps one directory scan together. The repeated trial passed with both players choosing track 5 for Hibiya. The regression test still rejects an inverted order across distinct scans.

Both local editions passed archive, upgrade, rollback, restore and reinstall checks. Both extracted Mac players started silently. Windows validation rejected file-only reports as gameplay evidence. The two-person trials used local clients. Live Steam access, native Windows and paid demand remain unverified.

### Local build 0.10.14

* The [passenger comparison](Passengers.md#on-the-platform-at-ōtemachi) covers twelve faces at three angles. The new [silent film](PlatformFaces/Passenger.mp4) shows a walk on Tōzai, boarding on Marunouchi and seats on Chiyoda. The two galleries and [paired pricing study](PriceDecision.md#paired-reminder-pilot) were checked down to a width of 320 pixels.
* The local project passed 1,297 Edit Mode tests and 92 Play Mode tests in Unity 6000.7.0f1. All 323 Python tests and ten JavaScript test scripts passed. Both fonts covered 1,504 characters.
* Both 16-player rooms refused a seventeenth player and admitted that same player after a departure. [Walking continuity](Passengers.md#walking-between-lines) has coverage at five interchanges. The [Steam invitation tests](../Assets/Tests/EditMode/SteamInvitePreviewTests.cs) include two blocked rooms followed by an anonymous repeat of the first. Repeat on live accounts before publishing.
* The first native bench run missed the host’s view of a friend rising while several editor builds and other players were running. The host reported a longest frame of 1.201 seconds, a 1.341-second gap between updates and six eligible samples without intermediate movement. See `BenchFirstAttempt.log`. On a repeat with the same build, both observers saw the other rider sit down and get up, and all 69 views passed. A separate run passed both movements with delay, packet loss and four forced pauses. The ticket-expiry trial passed with a forced interruption, a new confirmation and 69 captured views. These observations cannot distinguish a skipped movement from a sampling miss under simultaneous stalls.
* The journey, sample, Akasaka and river checks passed, as did recovery after host loss in Tokyo and Shiosai. These were local clients on one Mac.
* Both editions passed the install, update, rollback, restore and reinstall checks for each platform using test saves. Both extracted Mac apps passed ad hoc signature checks and started silently in Metal. The two Windows kits passed file checks. The review tool correctly rejected both package reports as proof of gameplay.
* The separate rehearsal built six players across the full game, demo and Playtest and verified three Windows previews with placeholder IDs. Nothing was sent to Steam.
* Native Windows rides, live Steam groups, publisher signatures and real customer data remain outstanding. The local archives and separate Steam rehearsal are for testing only.

### Local build 0.10.13

* Unity 6000.7.0f1 passed 1,275 Edit Mode and 91 Play Mode tests. All 323 Python tests and ten JavaScript test scripts passed. Both fonts covered 1,504 characters. The [two versions of the gallery](Passengers.md#autumn-on-the-tōzai-line) and the [operating cost worksheet](PriceDecision.md#monthly-upkeep) were checked at 1,366, 860, 375 and 320 pixels. The seven recordings cover 3,330 frames per version. The [17-second cut](Tailoring/Passenger.mp4) has no audio track.
* The second player’s [missed seat movement](Passengers.md#when-a-friend-takes-a-seat) was reproduced on 0.10.12. Both players saw the movement in 0.10.13 with four forced pauses, including one lasting 1.67 seconds. The delay test used 70 ms one way, 20 ms jitter and one dropped packet in 25. These are controlled local tests. [Readiness after losing ownership](Voice.md#when-the-old-host-returns) needs a second check with Steam accounts.
* Both local 16-person rides rejected the extra guest, then accepted that guest after a departure. The full ride, private sample, two host-loss trials, Akasaka-mitsuke and Ōchanomizu used Mac loopback.
* Full and demo packages are for local evaluation. The extracted Apple silicon players were checked with sound off. Windows play, publisher signing, Steam invitations and real purchases remain unverified. The offline Steam rehearsal uses placeholder IDs. Nothing was uploaded to Steam.

### Local build 0.10.12

* The local and Steam rehearsal projects each passed 1,242 Edit Mode and 91 Play Mode tests in Unity 6000.7.0f1. All 319 Python tests and ten JavaScript test scripts passed. Both fonts covered 1,504 characters. Both [portrait viewers](Passengers.md#a-passing-glance) passed interaction checks at 1,366, 860, 375 and 320 pixels. The seven matched recordings have 3,330 frames per build. The 630-frame [preview](Glances/Passenger.mp4) has no sound track.
* We compared the ordinary title in ten languages in the game and the demo. With a fresh journal, **K** opened ticket 01, **Esc** returned and **Enter** started a free ride. The keyboard trial left the journal unchanged. Repeat with physical controllers. Keep this [observation](Wayfinding.md#the-title-invitation) separate from the assigned ticket 02 study.
* [Seating](../Assets/Scripts/CompanionBench.cs) checks the intended cushion after alignment. The prompt and input both consult visible, unblocked riders. The host still resolves simultaneous and unseen claims. [Steam recovery](../Assets/Scripts/SteamRides.cs) gives an elected owner its remaining retry if the listener fails. The local group, private sample, both host-loss cases, Akasaka-mitsuke and Ōchanomizu passed. The two 16-player rooms refused an extra guest and admitted a replacement after a departure.
* **Seat movement can disappear during a stall.** Three first attempts missed part of the remote bend or rise while builds and captures ran concurrently. The largest update gaps per run were 0.692, 1.464 and 1.661 seconds. Remote interpolation expires at 0.350 seconds. The same binaries passed the ordinary, delayed and interrupted-ticket trials when staggered. See `BenchFirstAttempt.txt` (excerpt only), `DelayedFirstAttempt.log`, `ExpiryFirstAttempt.log` and the three JSON reports under `Verification/`. Test low frame rates on separate machines before making a performance claim.
* Each extracted Mac player passed a silent offline Metal startup. Both editions passed archive and install rehearsals. Both Windows kits correctly rejected package-only reports as evidence of play. All six Steam rehearsal players and three Windows preview scripts passed offline verification with placeholder IDs. There was no upload. Native Windows rides, publisher signing, real Steam service checks and paid demand are still open.

### Local build 0.10.11

* Two Unity 6000.7.0f1 projects each passed 1,217 Edit Mode and 91 Play Mode tests. All 315 Python tests and ten JavaScript test scripts passed. Both fonts covered 1,504 characters. The [return worksheet](Wayfinding.md#seven-day-return) and both versions of [Through the doors](Doorway/index.html) passed offline browser checks down to 320 pixels wide.
* The [doorway study](Passengers.md#through-the-doors) covers all four lines and both directions at a fixed offset. Local and remote positions matched to within 0.3 mm in four projection scenarios. Sharp turns take longer. Retest approaches late in a dwell with real players. Seven current clips decoded without audio across 3,330 frames. The 240-frame previous-build comparison used the same Tōzai probe. The Chiyoda seat recording now checks both places before use.
* Both local 16-player rooms refused the extra guest and admitted that guest after a departure. The four-player journey, private sample, both host-loss trials, Akasaka-mitsuke and Ōchanomizu passed. Five local invitation cases checked cancellation and late replies. Repeat [the Steam test](Voice.md#back-during-an-invitation) with separate accounts.
* The previous bench and delayed greeting failures occurred during concurrent tests. The [relay](../Tools/companion_relay.py) now forwards packets independently of controller I/O. The [trial](../Assets/Tests/NetworkLab/CompanionLab.cs) checks fresh consecutive poses before each bend and reports missed frames. Both tests passed on their first runs with the same loss and delay settings as before. Peak relay delay was 135 ms on this run, compared with 1,486 ms during the earlier failed greeting. Host load varies. This does not identify the exact cause of the earlier missed seat pose. A separate 5.4-second interruption expired the old ticket and a new approval worked once.
* Both editions passed upgrade from 0.10.10, rollback, restore and reinstall checks. Extracted Mac players passed ad hoc signing checks and silent startup on Metal. Both Windows kits passed package validation. The review correctly rejected package reports in place of Windows gameplay evidence.
* All 695 product inputs matched the Git snapshot. Six Steam rehearsal players and three Windows SteamPipe previews passed offline verification with placeholder IDs. No Steam upload, real-account test or paid launch took place.

### Local build 0.10.10

* Two Unity 6000.7.0f1 projects each passed 1,207 Edit Mode and 91 Play Mode tests. All 311 Python tests and ten JavaScript test scripts passed. Both fonts covered 1,504 characters. The revenue tool and both versions of [Under the lights](Optics/index.html) passed offline browser checks down to 320 pixels wide.
* The [lens test](Passengers.md#check-the-glass-separately) passed all twelve views with a minimum difference of 644 pixels above the control. An initial 82° view hid most of one lens behind hair. We used 0°, 43° and 60° to test the glass in isolation and kept the wider angles in the 108 matched views per version. All six silent passenger films decoded successfully, covering 3,090 frames. These checks establish visibility and playback. The characters still need human review in motion.
* Both local 16-player rooms refused a seventeenth rider and admitted a replacement after a departure. The four-player journey, private sample, Akasaka-mitsuke and Ōchanomizu transfers and both host-loss trials passed. The first bench trial missed the second lowering motion and the first delayed trial failed during the greeting. Both passed on fresh runs with the same players and limits. Retest timing under load before release. A separate 5.4-second outage expired the old ticket. A fresh approval succeeded once.
* Both editions passed upgrade from 0.10.9, rollback, restore and reinstall checks. Both extracted Mac players passed ad hoc signature checks and silent startup on Metal. Both Windows packages passed structural checks. The review rejected package-only evidence in place of Windows gameplay for both editions.
* The build matched all 695 source inputs in the Git snapshot. Six Steam rehearsal players and three Windows SteamPipe previews passed offline verification with placeholder IDs. Live Steam invitations, display names, reconnects and host changes still need separate accounts and networks. No build was uploaded to Steam.

### Local build 0.10.9

* Both Unity 6000.7.0f1 projects passed 1,198 Edit Mode and 91 Play Mode tests. All 308 Python tests and ten JavaScript test scripts passed. Both fonts covered 1,504 characters. The revenue tool and the two versions of [A seat for two](Footing/index.html) passed offline browser checks down to 320 pixels wide.
* The [ankle test](Passengers.md#walking-on-a-moving-train) compared 240 frames per build. A walking rider’s steps now agree across moving views. The test uses synthetic poses. Appearance and historical sources are unchanged.
* Both local 16-player rooms refused an extra guest and accepted the retry after a departure. Each rider saw 15 others. The four-player ride, private sample, delayed companion ride, Akasaka-mitsuke, Ōchanomizu and both host-loss trials passed. Steam identity and host changes still require live testing.
* During the 5.4-second interruption, the stale ticket expired. A new review succeeded exactly once. The first report counted two camera prints against the background screenshot queue. After correcting that expectation and adding a regression test, a fresh run verified 48 host and 19 guest screenshots and two prints. The largest queue held two captures. No gameplay deadline was extended.
* Full and demo packages passed upgrade from 0.10.8, rollback, restore and reinstall checks. Both extracted Mac players passed ad hoc signature checks and silent startup on Metal. Both Windows kits passed package checks. The review rejected both package reports as substitutes for Windows gameplay.
* The [offline rehearsal](SteamPlaytest.md#rehearse-packaging-before-you-have-ids) verified six players and three Windows previews. All 693 build inputs matched the staged Git archive. No upload to Steam, distribution signing or real account test took place.

### Local build 0.10.8

* Both Unity 6000.7.0f1 projects passed 1,186 Edit Mode and 90 Play Mode tests. The tools passed 304 Python tests and ten JavaScript test scripts. Both fonts covered 1,504 characters.
* [Faces at Ōtemachi](Temple/index.html) compares eight pairs from 108 matched views per version. The first render still hid part of the cheek and showed the blouse through the scarf. The final render uses a stronger sweep toward the ear and a shallower fold above the lapel. Camera angle can still hide the far side of a face. Hair edges and some clothing folds remain visibly modelled.
* The local viewer adds 60 eye poses, five per passenger, and six silent films. The first probe measured 53.45% closure for one half-shut frame outside its three-point tolerance. Moving the sample one millisecond earlier passed all twelve closing and opening checks without changing the animation. The six films have 3,090 frames in total and share their pose and camera records with 0.10.7. The gallery controls passed at 320, 375, 860 and 1,366 pixels.
* Tokyo and Shiosai each admitted 16 local players, refused a seventeenth and admitted the waiting guest after a vacancy. The four-player ride, private sample and both host-loss exercises passed. These were loopback tests on one Mac. The 0.10.7 timing misses under load still need investigation before advertising online play.
* Both editions passed archive, update from 0.10.7, rollback, reinstall and silent startup checks on Apple silicon. The Windows kits passed their package checks. Both package-only reports were correctly rejected as evidence of [Windows gameplay](WindowsQA.md).
* The [offline Steam rehearsal](SteamPlaytest.md#rehearse-packaging-before-you-have-ids) verified six players and three Windows previews. All 693 build inputs matched a Git archive. No live accounts or Steam services were used. Publisher signing, notarization, native Windows and internet tests remain open.

### Local build 0.10.7

* Each of two independent Unity 6000.7.0f1 runs passed 1,182 Edit Mode and 90 Play Mode tests. The tools passed 304 Python tests and the JavaScript commercial checks. The [seven silent comparisons](WeightShift/index.html) and local review page passed browser checks at 320, 375, 860 and 1,366 pixels.
* Six recordings cover 3,090 frames in each version, including a new fixed camera showing both feet as a passenger turns to sit. The versions share camera and pose timings. The current build has 72 portrait angles, 24 seated views, 12 greetings and ten languages of controller prompts. The simulated controller produced 62 demo views and 42 full game views. Repeating the full game sequence produced small pixel differences.
* On one Mac, both 16-player rooms passed admission, refusal and retry. The four-player trip, private sample, host loss and delayed bench checks passed. Two transfer tests produced four and twelve verified views. Both the regular companion run and the run with a forced 5.4-second network interruption produced 69 verified views each. The [outage check](Companions.md#when-a-ticket-offer-goes-stale) required a stale invitation to fail and a fresh offer to receive consent.
* **Repeat under load before release.** Earlier runs missed the host’s companion at the meeting, the pair at the shutter, a seated transition during the outage test and the guest outside the train at the river transfer. Repeats with less competing work passed. The logs do not establish the cause. Keep the unsuccessful runs alongside the passes in `Builds/WeightShiftTest/Verification`.
* Both offline editions passed package checks, update from 0.10.6, rollback and reinstall. The extracted Mac editions passed ad hoc signature checks and started silently on Metal. [Windows gameplay](WindowsQA.md) still needs a native test.
* The [offline rehearsal](SteamPlaytest.md#rehearse-packaging-before-you-have-ids) verified six builds and three Windows previews. All 693 build inputs matched a clean Git archive. No live Steam test, upload or distribution signing took place.

### Local build 0.10.6

* Unity 6000.7.0f1 passed 1,169 Edit Mode and 90 Play Mode tests in each of the two projects. The tools passed 293 Python tests. The [stills viewer](Parting/index.html) and local film viewer passed interaction checks at 320, 375, 860 and 1,366 pixels.
* Each version has 72 matching shots of twelve commuters at Ōtemachi. The current build also has 24 seated views, 12 greetings and 2,940 frames of silent movement. Both film sets have matching pose and time records. The full game’s 42 controller shots were rendered twice with small pixel differences. The demo produced 62 shots. The guides cover ten languages. These checks use simulated controller input.
* Two 16-player rooms passed admission, refusal and retry on one Mac. The four-player trip, private sample, loss of the host, two transfers and the delayed bench scenario passed. In the first companion run, the host failed the single-acceptance check after capturing the ticket in multiple languages. A repeat with the same executable passed and saved 69 pictures. The first log cannot establish why it failed. Keep testing under load before release.
* Both local editions passed archive, update from 0.10.5, rollback and clean install checks. Both extracted Mac builds passed strict ad hoc signature checks and started silently on Metal. Only a native [Windows test](WindowsQA.md) can confirm gameplay there.
* [Offline Steam packaging](SteamPlaytest.md#rehearse-packaging-before-you-have-ids) checked six builds of the same revision and three Windows previews. See `Builds/PartingRehearsal/Preview.json`. The synthetic identifiers have no connection to a customer account. Steam entitlement, invitations, public rides, Cloud and real-network behaviour remain unverified.

### Local build 0.10.5

* Unity 6000.7.0f1 passed 1,159 Edit Mode and 90 Play Mode tests. The local tools passed 281 Python tests. The [comparison viewer](Newsprint/index.html) passed interaction checks from 320 to 1,366 pixels wide.
* The test player rendered 24 matched seat views per version, 36 portrait views, 12 greetings and five silent films with 2,940 frames. The book and platform checks cover ten languages. The full player produced 42 views twice with small pixel differences between runs. The demo produced 62 views, including the shortcut and illustrated example. Its isolated copy routes a named virtual controller to the hidden test window. Live hardware and controller focus still need testing.
* Two 16-player rooms on one Mac passed admission, refusal and retry. The four-player trip, delayed seat test, group sample, host-loss tests and both transfer rehearsals passed. The new narrow-seat fallback and damaged-passport recovery have local regression tests. Steam account and network behaviour remain unverified.
* Both editions passed package, checksum, clean install, update from 0.10.4 and rollback checks. Both extracted Mac players passed silent startup on Metal and ad hoc signature verification. The Windows packages still require a native [playthrough](WindowsQA.md).

### Local build 0.10.4

* Unity 6000.7.0f1 passed 1,141 Edit Mode and 87 Play Mode tests. The local tools passed 276 Python tests.
* Thirty-six staged looks from each version cover twelve passengers. Both editions produced 42 ticket and walking views, including controller checks in ten languages. The full-game probe ran twice. The images vary slightly with rendering and background motion. The five films decoded 2,940 frames with no audio tracks. The galleries passed interaction tests at 1,366, 860, 375 and 320 pixels.
* The four-player rehearsal verified that both new arrivals saw each other in distinct positions aboard the same moving train. The two-player sample reached the transfer at Ōtemachi. Tokyo and Shiosai each passed 16-player capacity, refusal, retry and host-loss checks. The delayed companion ride and the 69 bench, four Akasaka-mitsuke and twelve Ōchanomizu views passed on one Mac.
* Both editions passed ZIP, checksum, clean install, update and rollback checks against 0.10.3. The extracted Mac players started silently on Metal. Staging checks now inspect Steam account, language, invitation and entitlement imports and the corresponding native exports. These checks cannot prove account ownership. Windows package checks passed in isolation and were rejected as evidence of actual Windows gameplay. Native Windows execution, separate live Steam accounts and real networks remain outstanding.

### Local build 0.10.3

* Unity 6000.7.0f1 passed 1,128 Edit Mode and 87 Play Mode tests. The tools passed 271 Python tests.
* The [passenger review](Onward/index.html) adds twelve briefcase views and a controller test of the stamp, platform and next ticket in ten languages. A separate 23 images cover the carriage and ticket controls. All 720 sampled palm positions stayed within 1 mm of their rings. The five films decoded all 2,940 frames with no audio tracks. Both galleries passed interaction checks at 1,366, 860, 375 and 320 pixels.
* The three-player ride tested welcome and roster meetings upstairs and aboard a moving train. The two-player sample reached the connection at Ōtemachi. Both 16-player rooms passed admission, overflow and retry. Both host-loss checks and a ride with delayed and dropped packets passed. Local pairs also produced 69 companion views, four at Akasaka-mitsuke and twelve at Ōchanomizu. All players ran on one Mac.
* Both editions passed archive integrity, install, update and rollback checks against 0.10.2. The Mac checks now inspect how the arm64 executable links to UnityPlayer and verify both Mono support libraries. Both extracted players started silently on Metal. The portable Windows checks passed locally and rejected both package-only reports as gameplay evidence. Native Windows runs and live Steam tests remain outstanding.

### Local build 0.10.2

* Unity 6000.7.0f1 passed 1,113 Edit Mode and 86 Play Mode tests. The local tools passed 266 Python tests.
* The [23 captures](SaloonLife/index.html) include three ticket views and five images per line. The four runs sampled 720 moving hand positions. Each was within 1 mm of its ring. The five films decoded all 2,940 frames without an audio track. The two galleries passed interaction checks at widths of 1,366, 860, 375 and 320 pixels.
* The three-player trip checked the welcome and roster meeting at Awajichō, a late join and removal. The two-player sample verified admission and a change at Ōtemachi. Both 16-player rooms passed overflow and retry. Both abrupt host-loss checks and the companion trial with delayed and dropped packets passed. The two native players produced 69 views in the bench test. Akasaka-mitsuke and Ōchanomizu added four and twelve views respectively. These used local connections on one Mac.
* The full and demo ZIPs passed file, checksum, update and rollback checks against 0.10.1. Both extracted Mac players launched silently on Metal. Both Windows kits passed archive checks. Neither package report was accepted as proof of a Windows playthrough. Actual Windows gameplay and Steam, including separate accounts and networks, remain open.

### Local build 0.10.1

* Unity 6000.7.0f1 passed 1,091 Edit Mode and 85 Play Mode tests. The first drafts exceeded the hairline change allowed between detail levels and reduced the forearm swing below 45 mm. The final build passed both original limits and added checks for a closed palm, thumb rotation and finger motion during the entire sit and rise. All 262 Python tests and offline browser checks passed.
* Both [viewers](Hands/index.html) passed at 1,366, 860, 375 and 320 pixels. The new films contain 2,940 frames with no audio streams. The local viewer switches between builds at the same frame in each of five films. The recordings use fixed time steps and scripted cameras.
* Two native companion trials each verified 69 captures. The separate delayed, lossy connection also passed. Each test now observes separate gestures and a return to rest. The previous missed signal cannot be diagnosed from the old log. Check real devices under load before advertising online play.
* Both 16-player rooms refused the extra client and admitted it after a departure. Both host-loss cases passed. The island trials covered four captures at Akasaka-mitsuke and twelve at Ōchanomizu. All multiplayer results are local to one Mac.
* Both local packages passed checksums, archive checks and install rehearsals from 0.10.0. The [package checks](SteamDeployment.md) compare the saved product identity in both player files and check the compiled save keys. Both extracted Mac players started with audio disabled. The [Windows kits](WindowsQA.md) still need two rides per edition on a PC. No real Steam application or payment was used.

### Local build 0.10.0

* Unity 6000.7.0f1 passed **1,087 Edit Mode and 82 Play Mode tests**. The first sleeve revision exposed a raised shoulder seam and outdated forearm measurements. The final tests check the continuous sleeve, including its bend in the colour and depth-normal passes. All 258 Python tests and the offline browser checks passed.
* Five films decoded to **2,940 frames** with no audio streams. Both viewers passed at 1,366, 860, 375 and 320 pixels. Each has 16 views including six matched portraits, six matched movement frames, two strap sequences and two pairs of simultaneous journey views. These recordings use staged cameras and fixed time steps.
* Both local rooms held 16 players, refused an extra guest and admitted that guest after a departure. The delayed connection test and both host-loss cases passed. The two-player runs verified 12 captures at Ōchanomizu and four at Akasaka-mitsuke. One companion run missed the seated thank-you gesture on the guest side. The same test then passed twice, with all 69 captures verified on each run. Keep the first log in `Verification/bench-first.log`. The cause remains unknown. Recheck seated greetings with two devices under load.
* Both local editions passed checksums, package verification and the install, update, rollback, restore and reinstall rehearsals on archive contents. Both extracted Mac players started silently with Metal and passed strict ad hoc signature checks. The [Windows kits](WindowsQA.md) passed package checks. Both rejected a package report as proof of gameplay. Two rides per edition on Windows are still needed.
* The [release checklist](SteamReadiness.md) now ties both demo checks to one distinct demo App ID and build. Earlier complete records reopen those checks while preserving history. No Steam product IDs were used.

### Local build 0.9.9

* Unity 6000.7.0f1 passed 1,078 Edit Mode and 78 Play Mode tests. The eight [render tests](../Assets/Tests/PlayMode/PassengerSurfaceTests.cs) measure movement in both colour and depth normals. The 255 Python checks include tests for failed departure evidence and unexpected Shiosai progress.
* Four silent films decoded to 2,460 frames in all. Twelve matched portraits, twelve movement stills and twelve paired island views appear in both galleries. Local browser checks cover navigation, image decoding, zoom and film cues from 320 to 1366 pixels.
* Both 16-player local rooms refused a seventeenth arrival and accepted the same person after a departure. The two-player journey produced 69 paired-session captures. The separate delayed connection test and both host-loss cases passed. The [departure rehearsal](../Assets/Tests/NetworkLab/RiverJourney.cs) uses local processes on one Mac. No Steam account, internet or voice trial is implied.
* Both local editions passed archive checks. The extracted Mac players started silently. Windows still needs [two rides per edition](WindowsQA.md) and an independent review of the resulting reports. These local builds have no Steam IDs.

### Local build 0.9.8

* Unity 6000.7.0f1 passed 1,074 Edit Mode and 69 Play Mode tests. All 245 Python checks passed, including 88 packaging tests. The existing Mac commercial signing template includes the JIT entitlement. The staging check now detects its absence. Those commercial signature tests used simulated command outputs. Neither local Mac edition has a publisher signature.
* The three silent films decoded to 720, 720 and 300 frames. All 16 gallery stills matched the corresponding full-size captures before compression. Both galleries passed at 1,366, 860, 375 and 320 pixels, including all eight scenes. Recorded frame rate does not measure live performance.
* Two local peers observed each other on both sides of the Ōchanomizu island. Nine focused cases check placement in the doorway and on moving trains. The separate shared seat trial recorded 69 images. Its impaired repeat passed with a configured 50–90 ms delay and 283 dropped packets across the two directions. Both 16-player rooms refused the next guest and restored all 240 directed peer relationships after a departure and retry. Both host crash cases passed. These were local tests on one Mac.
* The Mac and Windows archives passed local file checks and 20 simulated installation steps including updates from 0.9.7. Both extracted Mac editions started offline with sound disabled. The Windows review rejected both package reports as proof of play. Windows gameplay, separate Steam accounts, real internet connections and target hardware performance still need verification.

### Local build 0.9.7

* Unity 6000.7.0f1 passed 1,059 Edit Mode and 69 Play Mode tests. All 243 Python tests passed, including 86 for packaging. [Steam library checks](SteamDeployment.md) now match nine lobby and networking functions against native exports. These checks cannot establish connectivity to Steam.
* Both Mac archives passed signature checks and started silently with Metal after extraction. The Windows archives passed file checks. Both Windows review attempts rejected package-only evidence as expected. Twenty local installation, upgrade, rollback and reinstall checks covered the two editions and platforms, including updates from 0.9.6.
* Two game clients on one Mac exchanged gestures standing and sitting. Muting suppressed both the message and its gesture. The impaired repeat scheduled 50–90 ms of delay each way and dropped 141 guest packets and 142 host packets. In separate Tokyo and Shiosai rooms, 16 local players connected, a 17th was refused, and all 240 directed peer relationships returned after a departure and retry. Both host crash tests passed.
* The two silent films each decode to 720 frames. Six close views were staged at Ōtemachi. The 69 two-player captures came from Tokyo and the ticket 11 journey. Both versions of the gallery passed at widths of 1,366, 860, 375 and 320 pixels. Remote Steam play, Windows gameplay and sustained performance on target hardware still need testing.

### Local build 0.9.6

* The [new portraits](Portraits/index.html) and [34-second comparison film](Passengers.md#eye-movement-and-the-turn-into-the-train) cover six faces, walking, the turn after boarding and reading on the bench. The checks cover the 1,020-frame silent film, matching rail times and camera positions, and layouts from 320 to 1,366 pixels wide. Hair and clothing still look modeled close up.
* Unity 6000.7.0f1 passed 1,055 Edit Mode and 67 Play Mode cases. All 240 Python tests passed. The readiness, funding and membership tools passed offline browser checks at four widths. The [Steam test plan](SteamReadiness.md) now asks for three separate accounts to check switching between groups.
* On one Mac, Tokyo and Shiosai each reached 16 players, refused the 17th, and restored all 240 peer relationships after one rider left and the refused player retried. Both host crash exercises passed. The two-player seat test passed with a configured 50–90 ms delay each way and 276 dropped packets. See `CapacityTokyo.json`, `CapacityShiosai.json`, `TokyoCrash.json`, `ShiosaiCrash.json` and `DelayedBench.json` in `Builds/ArrivalTest/Verification/`.
* Both editions passed package verification. The two Apple silicon apps passed strict ad hoc signature checks and silent Metal startup from their ZIPs. All 20 file installation checks passed, including upgrades from 0.9.5. [Windows testing](WindowsQA.md) correctly rejected both package-only records as playthrough evidence. The Windows builds still need to be played on Windows.
* In the [two-player test](Companions.md#wait-at-the-destination-in-096) each rider alighted independently at Kanda, saved a [two-seal postcard](Postcards.md#arrival-photo), turned away and reloaded one journal stamp. `Final.json` covers 50 images, including the translated camera cue. A preliminary run had lost eligibility between the screenshot and the shutter. The probe now waits up to four seconds for a fresh confirmation after screen capture. The game keeps its normal signal timeout.
* The [Steam timeout tests](Voice.md#late-steam-replies-in-096) cover late callbacks in simulation. Steam logins, cross-machine invitations, relay traffic, sleep and resume with real accounts, and voice remain unverified.

### Local build 0.9.5

The [passenger gallery](Portraits/index.html) compares six players at rest with their 0.9.3 portraits and four matched journey views from 0.9.4 and 0.9.5. The forehead, hair, collars, ties and scarves changed. Walking arms follow the stride, the free hand trails the turn into the train, and seated passengers can shift a palm along the thigh. Hair, ears, fingers and shoulder seams still look artificial in close views.

* The scripted [film](Passengers.md#walking-boarding-and-sitting-in-095) combines two 720-frame rides and the 300-frame seat test. Its 1,020 output frames contain no audio stream. Both galleries passed framing, keyboard and layout checks at 320, 375, 860 and 1366 pixels.
* Unity 6000.7.0f1 passed 1,041 Edit Mode and 66 Play Mode tests. All 239 Python tests passed. See `Verification/Film.json` for the movie checksums and `Grip/report.json` for the two moving hand-strap tests.
* Two local players passed the shared seat test and saved 52 images. A second pair finished despite a configured delay of 50–90 ms in each direction and 275 dropped packets. On Tokyo and Shiosai the 17th player was refused, then joined after another passenger left. Each group restored all 240 peer relationships. These checks took place on one Mac without voice or Steam.
* Both editions passed archive checks, 20 combined file installation scenarios and silent startup from the extracted Apple silicon ZIPs. The Mac builds have local ad hoc signatures. The [Windows kits](WindowsQA.md) verify package contents. Both still need playthroughs on Windows. Neither product has publisher credentials or a Steam release date.

### Local build 0.9.4

The [meeting screen](Companions.md#keep-ticket-02) protects the current journey if the other rider changes destination or a train cannot be joined. The host chose Ren in Tokyo, Ren switched to ticket 13 at Ōtemachi and the host retained ticket 02. The passenger models are the same as in 0.9.3.

* Unity 6000.7.0f1 passed 1,040 Edit Mode and 63 Play Mode tests. The build tools passed 239 Python tests. The local comparison page opened all ten translations and all nine stages at 320, 375, 860 and 1366 pixels.
* Two local players finished the bench trip under normal conditions and again through a relay set to 50–90 ms of delay each way with 276 packets dropped. A separate 5.4-second interruption during boarding ended with both riders aboard. Check `Bench.json`, `DelayedBench.json` and `Interrupted.json`. The 52 PNGs come from the first run.
* Tokyo and Shiosai each filled 16 places, refused a seventeenth rider, then admitted that rider on retry after a departure. All 240 peer relationships returned in each room. The lab also exercised host loss. These processes ran on one Mac. Live Steam lobbies, voice, remote hardware and internet play remain unverified.
* Both editions passed archive checks and 20 combined installation, upgrade, rollback, restore and reinstall scenarios across the two platforms. Extracted Apple silicon builds started silently with Metal and passed ad hoc signature checks. Each [Windows kit](WindowsQA.md) rejected a package-only report as gameplay evidence. Both editions still need real Windows playthroughs.
* The [commercial preview check](SteamDeployment.md) now compares the preview with its original build evidence. Local packages contain no live Steam configuration. [Archive Club](../Tools/ArchiveClub.html) remains an offline simulation. It preserves an already paid term during a dispute over an older purchase, even when the renewal receipt arrives after cancellation.

### Local build 0.9.3

The six playable faces now respond to the same wave that raises the arm. [The matched captures](Passengers.md#a-wave-at-ōtemachi) show the start and full lift at Ōtemachi on Tōzai. In the two-player rehearsal, the host and guest each photographed the greeting on ticket 11. See `Bench/portrait-host.png` and `Bench/portrait-guest.png` in `Builds/GreetingTest`. Photographic realism remains an art goal.

* Unity passed 1,034 Edit Mode and 61 Play Mode tests. The tool suite passed 233 Python tests. The two profile galleries and local comparison page also passed navigation and layout checks at 320, 375, 860 and 1366 pixels.
* The bench rehearsal passed in normal conditions and with 50–90 ms of delay each way and 277 simulated packet drops. Tokyo and Shiosai each admitted 16 local players, refused another and admitted that player on retry after a departure. All 240 peer relationships returned. These are local processes, with no test of public Steam connectivity.
* The full and demo packages cover Apple silicon and Windows x64. Use the new [Windows QA kits](WindowsQA.md) for this version. The Windows players still need a run on real hardware. Ad hoc Mac signatures are for local testing only. Steam, store publication and payments remain disabled here.

### Local build 0.9.2

The isolated Unity build passed 1,034 Edit Mode and 59 Play Mode tests. All 229 Python tests passed. Both editions built for Apple silicon and Windows x64. The four archives passed file and checksum verification. Both extracted Mac applications passed ad hoc signature checks and started silently. The installation rehearsal between 0.9.1 and 0.9.2 covered clean install, update, rollback, restoration and reinstall for both products on both file layouts. This checks files and save fixtures. It does not test Steam delivery.

* [Both seats](Companions.md#sit-beside-a-friend-in-092) were visible on the same scheduled local. Both players observed the other lowering and rising. A separate run with delay and loss passed the same movement checks. Inspect all 41 original views in `Bench/`. These runs used two local processes on one Mac.
* On Tokyo and Shiosai independently, 16 local players saw 240 directed peer relationships. A 17th player was refused and joined in the same process after a departure. The capacity trials reported zero invalid KCP sends. Real Steam access, authentication, lobby ownership, Internet performance and voice remain open.
* With a 5.4-second interruption at the doors, the host boarded alone. Fresh positions let the guest join the same service (`BoardGap.json`). After both planned and abrupt host departures on each route, a replacement host reunited with the rider. Losing that replacement led to continued solo play on cancellation or timeout. The local lab supplied the election result. Steam must still select the correct owner in a live lobby. See `tokyo.json`, `shiosai.json` and their `-crash` variants.
* [The Windows review](WindowsQA.md#review-the-returned-reports) compares a returned report with the exact ZIP. It rejected both of our package checks as evidence of gameplay. `RejectedPackageOnly.json` is the expected failure in each edition. Obtain two real rides on a Windows PC per edition. Review the reports together with the tester's observations.
* The [membership simulation](../Tools/ArchiveClub.html) now distinguishes the original payment date from the arrival of a delayed report. A previous payment can restore the balance of its term after cancellation without restarting renewal. [The calculator](../Tools/Revenue.html) separates the base result from optional pack costs and its contingency. The membership, pricing and pair-study pages passed offline interaction checks at 320, 375, 860 and 1280 pixels. No payments or renewals were enabled.

### Local build 0.9.1

The isolated build passed 1,016 Edit Mode and 59 Play Mode tests. The most detailed head with spectacles now has 5,864 vertices. An earlier version exceeded the 6,000 limit and failed Play Mode. The [mesh checks](../Assets/Tests/PlayMode/PassengerTailorTests.cs) cover all twelve faces and both levels of detail.

The [camera tests](../Assets/Tests/EditMode/TokyoBenchMotionTests.cs) also sweep the look angle from 28° to 74° midway through standing up, on both benches. This covers a jump that appeared between 42° and 43°. The new [seat check](Passengers.md#replay-the-seat-action) uses the normal sit and stand commands in both camera views. It covers a partial bend and the final pose in each direction. The four-line film holds the cameras and timing fixed between 0.9.0 and 0.9.1. The [previous film](Passengers.md#compare-two-versions-in-motion) shows the change to walking and boarding. None of these fixed-step recordings measures real-time performance.

### Local build 0.9.0

The isolated Unity suites passed 994 Edit Mode and 59 Play Mode cases. The new [passenger film](Passengers.md#compare-two-versions-in-motion) follows a queue, a turn inside the train, walking and seated passengers. The 0.8.9 and 0.9.0 captures use matching cameras and timetable positions. The [new regression tests](../Assets/Tests/EditMode/CommuterBalanceTests.cs) verify that the supporting foot stays planted through both directions of a turn.

Both editions built for Apple silicon and Windows x64. Verification covers silent Mac startup and Windows package contents. Windows execution and live Steam tests still require separate validation. Multiplayer evidence below comes from earlier builds.

### Local build 0.8.9

The isolated Unity run passed 973 Edit Mode and 59 Play Mode tests. The four players built with zero errors and warnings. Both Mac archives started silently on Metal. File checks covered both Windows editions. A Windows playthrough and hardware measurements remain outstanding.

The [visual comparison](OtemachiLight/README.md) uses 34 camera pairs and 28 preset and lighting views. The Ōtemachi walk reproduced the published 768.59 m route. Checks on moving trains followed palm position for 240 frames on each of two lines. The multiplayer evidence below is from earlier builds.

### Local build 0.8.8

The isolated build passed 962 Edit Mode and 59 Play Mode tests. The four local players built with zero errors and warnings. Both Mac archives opened silently after extraction. The two Windows kits passed their file checks. The [save rehearsal](InstallRehearsal.md) passed 20 steps. All 216 Python checks passed, including 79 packaging and seven local builder tests.

The network lab completed 14 route and connection scenarios plus the impaired bench, boarding interruption and two-seat sample. The [room tests](RoomTest.md) use the packaged full player. These local runs do not test the Steam relay. For Steam, we built the game, demo and Playtest on both platforms with synthetic IDs, verified the player receipts and staged three Windows previews locally. See `Builds/CursorTest/Verification/Preview.json`. No signing identity, partner credentials or Steam uploads were used.

- **Graphics.** Compare [the tiled platform and B1 transfer corridor](Otemachi.md#porcelain-and-fluorescent-light) and the 28 platform frames. The four-line walk reproduced the same movement trace. Ten localized settings panels loaded. Timeout and Cancel restored the original 1280 × 720 window, and the confirmed 1024 × 576 choice survived restart. The short graphics timings include other jobs running on this Mac.
- **Controller.** The demo passed [75 native captures](Ochanomizu.md#verification-on-mac) and selected a row using a virtual controller without positioning a test pointer. Repeat the selector and enlarged-ticket checks on physical controllers.
- **Remote passengers.** The [boarding cases](Companions.md#watch-a-friend-board-in-088) cover the projected crossing and interruptions. Check the resulting motion on separate computers with a real connection.
- **Local builder.** Unity changed texture metadata and service settings during the first import. The first run stopped before packaging. The builder now imports into a disposable copy, checks the untouched source again during the run and keeps the logs outside the copy. The native library checks catch missing Steam functions. They cannot establish a live Steam connection.

### Earlier local results

- **0.8.7 doors.** Watch [32 to 33.2 seconds](TozaiWalk.md#cross-the-sill) in the silent Tōzai take. In the previous version one frame moved 2.63 m and turned about 88°. The new recording’s largest change between frames was 8.84 cm and 3.68° at 30 fps. Try boarding and leaving on both sides with the shoulder camera, then set Camera sway to Off to compare the immediate transition. Only the local view follows this path.
- **0.8.7 jackets.** Compare the [shoulder and sleeve](Passengers.md#passing-commuters-in-087) across eight fixed views. Check the join beside the Chiyoda passenger’s collar and the jacket under the standing rider’s arm on Mita. Look for sharp seams while turning or waving.
- **0.8.7 demo.** The [transfer guide](Ochanomizu.md#preview-ticket-11-in-the-demo) now switches button prompts when the input changes. The native demo checks passed 74 images, including the first photo, transfer guide and ticket 12 using a virtual gamepad. Repeat with a real pad. The stamp-copy trial covered 19 images and ten languages in a separate save.
- **0.8.7 invitations.** The new [invitation checks](Voice.md#check-invitation-input-in-087) exercise a controller press over Browse when an offer appears, a held mouse button when a sender arrives and changes to the offer between frames. Reproduce these with real Steam users before release.
- **0.8.7 companion ticket.** Both clients showed ticket 11 for track 4 at boarding. The host’s position update was 110 ms old at frame 2350. The guest’s was 136 ms old at frame 2304. Both image checks used the same frames. Both riders saved a print and stood again. The full report is `Builds/ThresholdTest/Verification/Bench.json`.
- **0.8.7 map check.** The first full trip stopped at the B1 map after both players received track 5. The test checked the cue after capturing the map and could resume in a different frame. The log did not isolate the cause. The [revised probe](../Tools/SampleTripProbe.cs) checks the visible map, transfer, track and freshness before taking the image, and requires the same frame after capture. Both riders passed the map check on the repeat, reached Hibiya and reloaded one stamp each. See `WholeFirst.log` and `WholeRepeat.log` in `Builds/ThresholdTest/Verification/`.


- **0.8.6 station walk.** Follow the [sixteen-photo route](Otemachi.md#four-lines-in-one-visit) from Marunouchi to the Mita island. The 768.59 m trace covers both return climbs and finishes with all four platform marks on one walking tour. It measures in-game distance. For the historical model, keep the limitation that the 9 × 165 m dimensions come from 1972.
- **0.8.6 commuters and floors.** Review the [matched faces](Passengers.md#passing-commuters-in-086) and compare ceiling lights reflected in terrazzo. The average colour difference between High reflections and off fell 17–23% in the sampled strips. The Mita geometry also changed. Watch people on both sides of the head detail switch in motion.
- **0.8.6 transfer guide.** On the fourth demo page check that the first five numbered keys open the indicated rows. In the [reading trial](Wayfinding.md#can-a-rider-find-and-read-a-ticket-in-085), record mouse, keyboard and controller results separately. The 71 Mac stills cover ten languages.
- **0.8.6 companion ticket.** Both native clients showed ticket 11 for track 4. The [new capture checks](Companions.md#ticket-11-boarding-checks-in-086) recorded the host at frame 2445 and the guest at 2538, matching their respective image frames. Position ages were 23 ms and 0 ms. This trial does not establish that every timing issue is resolved.
- **0.8.6 onward track.** In the first full-trip test at Ōtemachi the guest recorded track 5 and the host recorded 0 after a previous check had found 5. Both later read 5 in B1. The [new test](SteamPlaytest.md#check-the-transfer-cue-in-086) samples and records in one frame. The revised short test and full journey both passed. Both passengers recorded track 5 and each saved a stamp at Hibiya. Compare `WholeFirst.log` with `WholeRepeat.log` in `Builds/MitaTest/Verification/`. Keep real-network acceptance testing open.

- **0.8.5 passenger detail.** The new [eight-view comparison](Passengers.md#passing-commuters-in-085) checks the hair, collar and sleeve separately. Inspect the near and far outlines of commuters as they pass the stairs. Test in motion before choosing close-ups for the store page.
- **0.8.5 transfer guide.** Earn one transfer stamp in the demo, open **K → P** and go to page four. Select a row on either side to [read an enlarged ticket](Ochanomizu.md#preview-ticket-11-in-the-demo). The 71 images cover all ten languages. Use the [ticket reading trial](Wayfinding.md#can-a-rider-find-and-read-a-ticket-in-085) to separate finding a row from understanding it.
- **0.8.5 invitation safety.** Repeat [the late sender check](Voice.md#late-invitation-details-in-085) using real Steam friends. A second callback can supply the inviter when the first contains only a lobby ID. Check that a blocked sender loses the offer and retry option.
- **0.8.5 station evidence.** The [Mita construction record](Otemachi.md) gives a narrower and shorter island than this build. Keep the reconstruction caveat on the store page. The [79-second recording](TozaiWalk.md) covers 49.89 m before boarding and 9.70 m down the aisle. The boarding viewpoint still changes abruptly.

- **0.8.5 companion ticket.** The first Mac capture at the doors recorded the host’s partner ticket as 0. The guest read 11 and both read 11 after boarding. The unchanged repeat passed all 41 views. Compare `BenchFirst.log` and `BenchRepeat.log` under `Builds/TailorTest/Verification/`. The probe reads after capture. It did not log the age of the last position at that point, so a delayed update remains a hypothesis. Check the HUD on the captured frame and record position age when repeating this trial under load. Preserve suppression of stale boarding information.
- **0.8.4 continuous capture.** The [79-second take](TozaiWalk.md) passed the 2,370-frame check, including boarding and departure. The camera jumps 2.63 m and turns 88° when entering the train. Review comfort during that step.
- **0.8.4 meeting board.** One heavily loaded local run stopped on the Japanese guest’s B1 meeting board check. An unchanged repeat passed that checkpoint on both clients. The first log does not isolate which condition failed. The [capture tool](../Tools/SampleTripProbe.cs) now checks the captured frame directly and records elapsed readback time and pose age on failure. A separate run with the revised capture tool passed all ten host languages, the Japanese guest check and both track plans. Repeat under load on separate devices before release.
- **0.8.4 commuters.** Eight matched [platform views](Passengers.md#where-passengers-look-in-084) changed at both eye and collar height. The difference test checks the image regions only. Inspect blinking, gaze shifts, weight and glasses during a normal walk.
- **0.8.4 invitations.** Check [switching groups](Voice.md#switching-groups-in-084) with three real accounts. Acceptance now keeps the current group while Steam reports zero people in a destination. A confirmed opening can still be claimed by another player during the switch.
- **0.8.4 transfer guide.** Check both sides in [the demo](Ochanomizu.md#preview-ticket-11-in-the-demo). Each of ten routes now has a short tip in every supported language. Ask first-time riders which stairs, signs or stops they expect before opening the route map.

- **0.8.3 passenger spacing.** The [placement checks](Passengers.md#holding-a-strap-in-083) cover every middle car on the four Ōtemachi services. They project seat centres from both doorways and preserve at least 1.10 m along a bench between standing and seated positions. Review hands and coats in motion.
- **0.8.3 continuous capture.** The [silent walk](TozaiWalk.md) travelled 49.89 m through the Tōzai hall and stairs. All 960 frames and the encoded film passed. The door started opening at frame 803, with a boarding prompt at 846. This records scripted movement. Test unassisted navigation with new players.
- **0.8.3 public rides.** A [public owner can supply the rider count](Voice.md#public-ride-counts-in-083) when the Steam roster is unavailable to a prospective guest. Listings cannot grant admission. Repeat the browser, invitation and host change checks on Steam using three accounts.

- **0.8.2 carriage views.** The [new poses](Passengers.md#checking-the-new-poses) use five stances. Look at the shoes, cuffs and fingers in motion. The 480-frame Mita and Chiyoda study measured a point in each rider’s palm. It cannot establish contact along every finger. In the [Tōzai window comparison](Coachwork.md#carriage-light-and-glass-in-082), the distance between the average RGB colours of two small patches over the sleeve and bench fell from 14.76 to 6.18. Check whether the reflection still looks like another passenger when walking past the window.
- **0.8.2 test interruptions.** An early render showed isolated hands. The passenger poses were adjusted before the final captures. The build wrapper also kept waiting after the editor had exited cleanly. The build logs supplied the completion confirmation.
- **Local update and rollback.** The [0.8.6 → 0.8.7 rehearsal](InstallRehearsal.md) covered both desktop file sets for both editions. After rollback, restore and clean reinstall, the full game retained 47 journal entries and the demo retained 14. Both retained nine journeys, three seaside stamps and the paper ticket in local and simulated remote storage. Steam patch delivery and native Windows gameplay still need separate checks.
- **0.8.2 Steam invitations.** A solo passenger should stop before joining a room that reports a conflicting member limit or more riders than the mode supports. A compatible full room can still return a refusal and offer a 90-second retry. Test [both outcomes through Steam](Voice.md#check-capacity-before-joining-an-invited-ride). Local tests use simulated lobby data.
- **0.8.1 graphics.** The [standing passengers](Passengers.md#holding-a-strap-in-081) appear in middle cars on the four Ōtemachi services. Watch the 16-second silent clip at normal speed before checking the stills. The 480 frames measure the centre of the hand against the animated loop. Check fingers, cuffs, shoe contact, empty seats and the point at which an approaching player makes a standing figure disappear. Inspect the platform reflection in the Tōzai glass from several angles.
- **0.8.1 test interruptions.** The first compile caught an unsupported assertion in a test. Three bundled guides retained the previous version heading. We corrected the guides and repeated the package checks. The offline browser runner now waits for the page and the asynchronous test result. The HUD probe initially got a 2560 × 1600 window when it requested 1280 × 800. It now requires a stable frame at the requested size. Both passengers saved their stamps on the first full rehearsal, but the guest’s arrival PNG failed verification. See `Builds/GripTest/Verification/FirstPair.log`. The private test checks the window before each capture and can request a fresh 1280 × 720 frame. It still rejects mismatched PNGs.
- **Steam admission.** A retry after a full room retains the known inviter. Check that blocking this person prevents the retry, including while Steam reports membership changes. Test a fresh invitation after the earlier invitation has expired. These cases still need live accounts.
- **0.8.0 carriage checks.** The four subway services now have different seating arrangements, passenger poses and overhead advertisements. The [paired camera views](Coachwork.md#october-in-the-carriages) show where pixels changed. Inspect the faces, sight lines and body contact in motion before selecting store footage. The new artwork is original. It does not establish what actually hung above those seats in 1980.
- **0.8.0 test interruptions.** The first compile needed a qualified colour reference. The first Play Mode run exposed a test reading a rack mesh after Unity had released its CPU copy. The revised check uses a read-only editor snapshot and leaves the runtime mesh settings intact. The local journey check initially exceeded the 12-second process exit deadline after both players reported success. A rerun of that scenario passed with the same deadline. All 14 local scenarios passed across the two runs. See `Builds/AutumnTest/Verification/FirstRoom/`.
- The first long two-player run lost contact after the players identified the same service at Tokyo. On the second, the guest hit a ten-second connection timeout during admission. See `FirstPair.log` and `SecondPair.log` in the same verification folder. Other builds were running at the time. The logs do not isolate the cause. Repeat under load on two physical computers before advertising connection reliability.
- Check [host changes during reconnection](Voice.md) using live accounts. A missing owner while the lobby roster catches up now uses the remaining retry budget. A rider who has left the lobby, a blocked successor or an exhausted budget must still prevent the connection.
- **0.7.9 test interruptions.** During the first Play Mode run Unity exited in the Apple Metal buffer upload path while creating a sign at Ōtemachi. This Mac was under memory pressure. The trace in `Builds/RailTest/Verification/PlayModeFirst.log` does not establish why the editor stopped. An isolated rerun passed all 52 cases. Repeat a sustained ride with transfers on lower-memory Macs before setting minimum requirements.
- Three four-player tests first stopped while the host waited for guests, before control could change hands. In Tokyo the first two guests took 14.81 seconds of the 16-second limit to join. See `Builds/RailTest/Verification/FirstRoom/` for logs. On the same build with no concurrent Unity builds, planned host changes in Tokyo and Shiosai and a simulated host crash on Shiosai passed with unchanged time limits. All 14 local scenarios passed across the two passes. Test sign-in and group formation on slower computers before promising reliable host changes.
- In the 0.7.9 [demo preview](Ochanomizu.md#preview-ticket-11-in-the-demo) check, the hidden player continued past the original 65-second launcher timeout. It finished all 61 captures. The final completion marker, order, dimensions, hashes and control assertions passed. See `Verification/TransferPages.log` and `Cards/report.json` in the 0.7.9 local build. All 61 views also passed in 0.8.0. The launcher now gives this capture the same 180 seconds as the platform run.
- Check the [changing roster](Voice.md#when-the-passenger-list-changes) before opening public groups. After a rider leaves, a replacement in the same row must never receive their pending block, mute or management action.

- At Ōtemachi, both 0.8.7 clients identified the track 5 train by the same scheduled arrival, 4978.665 simulation seconds. Both reported that service again after boarding. It waits 43 seconds before departure. When the [test](../Tools/SampleTripProbe.cs) checked the boarding prompts, the host received an update in that frame. The guest’s latest update was 48 ms old. These ages describe the last local update. Network latency requires a separate measurement. The 1.5-second freshness rule is unchanged.

- [Eight exterior views](Coachwork.md#window-reflections-in-083) match camera poses, times, graphics settings and resolution at Ōtemachi. Compare the faint platform sign in the Marunouchi window with the front view through the Tōzai glass. The [motion study](Coachwork.md#watch-in-motion) uses a fixed time step. Check performance separately.
- The public Steam room browser now requests a fresh listing when joining or retrying. Local tests cover route, build, capacity, closure, cancellation, late events and timeouts. [Real Steam testing](Voice.md) is still required for changes between the metadata reply and actual admission.

- In the 0.7.6 comparison at Ōtemachi, all eight [matched platform views](PlatformEdge.md) showed changes at door thresholds and ceiling fittings. This is a visual check. The hardware, materials and wear are estimated.
- [Steam session checks](Voice.md#check-the-steam-account-boundary-in-076) cover account and app changes, a missing SDK at socket shutdown and a frozen trip after the identity changes. Confirm the real behaviour with two accounts, including recovery from an ordinary network interruption.

- The [stamp check](DemoStamps.md#reproduce-the-mac-check) used a temporary Mac profile across five launches. The selection opened empty in ten languages, after cancellation and after a partial copy. Enter left an empty selection untouched. The keyboard could move focus and change the selected marks. The player copied two marks, then four, restarted and verified the original demo. The 19 images include ten translations and a 4∶3 review. The probe called the game methods directly. Repeat by hand in both desktop editions and check account changes with [two Steam accounts](SteamReadiness.md).
- [Voice range](Voice.md) tests check riders on separate floors, including open stairways at Tokyo and Shinjuku. No microphone or speaker test ran on this Mac.
- A [matched comparison](Paving.md) checks sixteen Mac captures per version across 0.7.1 and 0.7.2. The dry patch beside the yellow local had identical pixels with planar reflections enabled and disabled in 0.7.2. Rain, the river and polished indoor floors still have reflections. Nine Edit Mode cases check the resulting surfaces, including the Ōchanomizu stairs.
- On ticket 11 two connected Mac clients sat 64 cm apart. Both switched from first person to the shared camera and saved a [postcard](Postcards.md#two-riders-in-one-frame) with a green companion seal and red postmark. The [41 views](Companions.md#postcards-in-074) include each saved print. A separate seating rehearsal uses 70 ms delay each way and 20 ms jitter. Look up the measured packet drops in `Builds/ThresholdTest/Verification/BenchImpaired.json`.
- All eight [carriage comparisons](Bench.md) used matching cameras at Ultra. The upper end of the floor brightness range dropped on all four lines. The [wave test](../Assets/Tests/PlayMode/CommuterGaitTests.cs) sampled 600 poses beside another seat. Check motion, hands and seams on real hardware.
- The [Ōtemachi crowd estimate](StationCrowds.md) uses annual boardings and alightings from Tokyo’s 1980 statistical yearbook. It applies to platform walking circuits. The shared passages and exact peak-hour loads still need period evidence.
- A scripted 5.4-second network interruption at the open doors of ticket 11 cleared the marker, offered a solo choice and then hid the stale avatar. The host boarded alone. Once updates resumed, the guest could join and the host could step back. The guest joined the host on the same service. In 0.8.7 the relay dropped 189 packets from guest to host and 239 in the reverse direction during the interruption. The totals across the run were 311 and 359 respectively. Both clients reported boarding service 966.838. See `Builds/ThresholdTest/Verification/BoardGap.json`. The previous 0.8.6 run recorded 314 and 349 drops overall. The [37 captures](Companions.md#boarding-alone-in-072) are from the 0.7.2 windowed test. Real Steam transport, failed reliable sends, host changes and recovery need two-account testing. Exercise consent and blocking after reconnecting.
- The demo [preview trial](../Tools/check_journey11.py) checked the lock on an empty journal, used a temporary first stamp, opened three photos, the five-transfer guide and the service comparison in ten languages and checked that the same selection and stamp survived. There is no multiplayer or checkout in the demo.

- The 0.8.7 [two-seat lab](SteamPlaytest.md#reproduce-the-local-admission-test) refused a normal guest while the room had space, accepted one guest with the correct sample, then refused an extra guest. The admitted pair chose ticket 02 and stepped off at Ōtemachi with directions to Chiyoda track 5. The old train’s clock disappeared on the first platform and stayed hidden in the passage. In 0.8.7, the repeat windowed run followed the companion panel path through the B1 hall to track 5, stayed on the train at Nijūbashimae and checked each journal at Hibiya. Both players opened and released the map without moving or changing ticket progress. The 39 frames show the departing train, clear track, next arrival and open doors on track 5, both maps, the meeting instructions in ten languages, two readings of the departure countdown and the change in both companion panels as each rider boarded. The pair walked through the Ōtemachi Building passage to the north Chiyoda stairs and boarded at two separate doors on the same service. Neither run tests real Steam access, invitations or relay connections.
- The separate offline preview covers 189 views, including ten settings screens, twenty views after alighting in Compact and Full, all eight ticket maps, wall plates, stairs, three directions at the B1 junction, 70 [boarding views](Otemachi.md#check-the-boarding-instructions), four close views of the track marker before and after crossing the Chiyoda island, and ten languages for both start screens, ticket 02, the host panel and two invitation warnings. These views used scripted input, with the Steam interface simulated and networking off. The packaging check requires both sample switches in the Playtest and rejects them in retail and demo packages. The [study worksheet](SharedSample.md) passed six model tests and offline Chromium checks at 320, 375, 860 and 1280 pixels. It contains no participant data.

- The [passenger lighting comparison](Otemachi.md#light-on-commuters) covers eight matched pairs across four platforms. Camera positions, commuter numbers and viewing directions match. Look at the faces and jackets while moving the divider in the earlier `Builds/SignalTest/Review.html` gallery.
- The [price calculator](PriceDecision.md) now prevents contradictory zero and full refund rates. Its tests use made-up examples. No one paid for this trial.

- The [river comparison](Ochanomizu.md#compare-the-river-platform) uses matching camera settings in 0.6.1 and 0.6.2. A separate [track lookup test](../Assets/Tests/EditMode/InterchangeTrackTests.cs) checks every ticket against the numbers used by the station signs.
- In the [missed-departure rehearsal](Companions.md#missed-departure-check), two scripted players caught consecutive locals, waited at Ochanomizu and took the same rapid to Kanda. The first rapid opened at Aki’s door with a wait instruction. The next opened with a boarding instruction once Ren joined Aki. The earlier 0.6.3 gallery shows both decisions, 18 pairs of frames, a ticket, both sides of the wait and Graphics in all ten languages.
- The first 0.7.7 Mac lab build failed when Unity reported a .NET memory logging diagnostic as a build error. A new build completed with zero errors or warnings. Five shorter scenarios also failed to assemble their groups during concurrent builds. These covered the route and western transfer, planned handoffs on both networks and abrupt host loss on Shiosai. In the first long ride both players reached track 5, but the guest failed the open-door check. The next attempt lost contact for ten seconds before arrival at Ōtemachi. The first failure does not isolate which boarding condition failed. With Unity editors idle and other multiplayer jobs paused, both passengers boarded on track 5 and saved their own stamp at Hibiya. See the three runs in `Builds/EnamelTest/Verification/TripAttempts.txt`. This comparison cannot establish the cause. Recheck under load and on separate computers before promising reliable multiplayer.
- In 0.7.6 several simultaneous builds and rides coincided with failures on the central and Akasaka transfers, Tokyo crash recovery, a boarding interruption and the long ticket 02 trip. The first long run lost the connection after boarding the second train. On the repeat both riders reached Hibiya, saved one stamp apiece and verified it after loading. The 14 shorter cases and the boarding interruption passed across the original and lower-concurrency runs using the same time limits. Inspect `Builds/EnamelTest/Verification/FirstAttempts/` for the initial logs. Test constrained PCs separately.
- In 0.7.7, all fourteen shorter local network scenarios passed after retesting the five group startup failures in sequence. See `Builds/EnamelTest/Verification/Scenarios.json`. Both full rooms admitted the previously refused seventeenth process after a departure. [Measurements](RoomTest.md) cover local KCP only. The first handoff and simulated crash timeouts from 0.7.3 are preserved in `Builds/BenchTest/Verification/First/`.
- In earlier builds, when multiple builds and test players ran at once, several local startup checks timed out. A two-player capture recorded track 0 on one side of the transfer. Another lost contact for ten seconds. All 14 shorter network scenarios passed in the combined set of original and individual runs. Retain the original timeouts and test stalls under load on separate computers before advertising reliable online play.
- The [companion arrow](Companions.md#change-at-ōtemachi-on-ticket-02) now has an outlined shaft. While one passenger is inside and the other is outside, check both viewpoints, whether the first rider understands the optional return to the platform and whether either rider loses the other’s name. Test both doors with people who have never seen the walkthrough.
- The [text bounds check](../Tools/check_hud.py) measured 4,040 labels across 240 combinations of layout, language, screen and window size. No labels went off screen or overlapped by more than a pixel. The smallest type measured 9 pixels at 960 × 540, 10 at 1024 × 768, 13 at 1280 × 800 and 17 at 1920 × 1080. The French transfer now uses 9 pixels at 960 × 540, up from 8. Check readability on physical displays. See `Builds/ThresholdTest/Verification/HudFit.json`.
- The separate Mac window trial restored 1280 × 720 after timeout and cancellation. After restarting, the player retained the confirmed 1024 × 576 window, 74° field of view and Light crowds (limit 12). The [timing check](Otemachi.md#sample-frame-intervals) recorded 1,920 intervals across four presets and four scenes. Selecting Full from the controller cursor saved the HUD preference. The trial verified it on restart and switched back to Compact. See `Builds/ThresholdTest/Verification/Graphics.log`. Use the frame sample for comparisons on this machine only.
- The 0.6.0 [counter test](Otemachi.md#reproduce-the-trip) captured 22 native frames across two offline Mac launches. The ticket gained a notch through the gate and reappeared in the journal after restart. Rolling back and upgrading again [preserved the souvenir](InstallRehearsal.md) in both synthetic journals.
- Six [boarding tests](../Assets/Tests/EditMode/CompanionDoorTests.cs) exercise joining a moving companion at the same door across all 16 transfer starts. [Package verification](SteamDeployment.md#check-the-first-journey-instructions) now catches an out-of-date guide even when the ZIP and content match.

- Unity 6000.7.0f1 passed **932 Edit Mode and 59 Play Mode tests**. Tests include network-wide train phases, late arrivals, seat conflicts, message consent, a continuous walk between the four lines, the Tōzai underpass, journal progress and graphics previews. One Play Mode test walks against a pillar at Ōtemachi and verifies the return to a clear third-person view. New [passenger checks](Motion.md) cover shoes on the treads, clearance under transfer signs, running at full speed, seated posture and the folded paper. The [visibility tests](Companions.md#visibility-and-blocking) check that one block stops the host from forwarding new poses either way.
- The [window checks](Glass.md) covered all four reflection levels and every car on three services in rain or snow. In the three-player rehearsal, blocking the reader hid both the avatar and the paper guide. The guest restored them and saw them return to the platform layer in Tokyo.
- Three [Steam name tests](../Assets/Tests/EditMode/SteamLobbyTests.cs) check late display names, changes and account matching. Thirteen [arrival tests](../Assets/Tests/EditMode/SteamArrivalTests.cs) cover delayed Steam lobby membership, a changed owner or room, duplicate identities, exclusions and timeouts. Real Steam callbacks and reconnects still need verification. Fifteen [first connection tests](../Assets/Tests/EditMode/SteamFirstOwnerTests.cs) cover a delayed owner and a change of host before admission. Check the 12-second wait, cancellation and a single switch to a different host in a live room using protocol 17.
- The [pocket guide](Passengers.md) shows the current Tokyo line first and three other lines available in that edition. Tests checked every line in both editions. A virtual keyboard and controller exercised opening, releasing, pausing and standing up. In the local three-player ride the guest saw the host raise and fold the Marunouchi guide while staying seated. Use matching 0.8.7 players with **protocol 17** for all shared rides.
- At Tokyo Station, tests checked traffic in both directions through the B1 gates, clearance from walls and other commuters, and shoe positions on moving escalator treads. Check recognition and readability at ordinary viewing distances, with **Station crowds** at both Normal and Busy.
- The [source font check](../ASSETS.md#font-rebuild) verified 1,490 passenger and route characters. [Packaging](SteamDeployment.md#check-bundled-text-and-fonts) separately checks both embedded weights against the shipped tables and language selector. Inspect the ten translations in context with fluent players.
- The [carriage test](Carriages.md) used a virtual keyboard in Play Mode. Holding Z restored a seated passenger’s eye position at 21°, releasing it restored the aisle camera, and pausing cleared the zoom. The ticket, seat and saved field of view were preserved. The ten graphics menus came from a [native Mac test player](../Tools/check_mac_window.py). The player resized from 1280 × 720 to 960 × 540 and restored the initial size on both timeout and cancellation. The player saved 1024 × 576 with Busy crowds, 70°, 2 m focus and f/2.8 and loaded those settings after restart. Check borderless mode, scaling, focus loss, switching monitors and Windows behaviour on target hardware.
- The 0.5.8 [native player](Postcards.md#verification) printed four different postcards and read them after restart. The menu test covered ten languages. The red, yellow and teal route stripes matched the PNGs. Confirm actual keyboard and controller use, opening the folder and removing files on both platforms.
- The 0.5.7 build stripped the depth-of-field shader. Discard its timing comparison. The new [camera checks](Focus.md#desktop-builds) cover the packaged variants and a rendered Mac image at fixed camera settings.
- Eleven [arrival cases](../Assets/Tests/EditMode/GroupArrivalTests.cs) check that delayed passengers on consecutive legs of one train keep their seat and remain visible. Repeat on real Steam connections, including turnbacks and the Yamanote loop.
- The [Mac frame sample](Otemachi.md#sample-frame-intervals) covered 1,920 intervals across four moving views and four presets. At Ultra the 95th percentile was 16.42 ms on the Marunouchi platform, 9.43 ms in the Chiyoda passage, 8.12 ms at the Marunouchi window and 7.19 ms in the rain on the Yamanote Line. The player was hidden at 1280 × 720. Profile visible windows on target machines before recommending hardware.
- New [lighting tests](Otemachi.md#lighting-and-reflections) verify five platform meshes, two halls and twelve flights. They confirm that the same light maps and reflection target survive changing lines. Inspect the graphics gallery, including sunlight on the river and reflective floors, on target GPUs. Check for shimmer and missing reflections during rapid turns.
- The [network delay test](Companions.md#testing-network-delay) passed 32 pairing observations, four two-way visibility checks and 16 observations through boarding with a simulated one-in-25 loss schedule. The room refresh tests use simulated Steam membership delays. Neither test exercises Steam Datagram Relay.
- The [relay and voice safeguards](Voice.md) have synthetic tests. Steam group connections require direct ICE to be disabled and the setting verified before a socket opens. Voice requires mutual consent, stops on focus loss and discards residual capture after release. Confirm the actual Steam route separately with sound off, then test speech only on authorized audio hardware.
- The [full journey](Companions.md#full-journey-in-059) reached Kanda with one saved ticket stamp per passenger. The 0.5.9 gallery uses 39 native images.
- The 0.5.9 [companion run](Companions.md#verification) captured 31 views in two hidden Mac windows. Both players verified the same train after a guest changed the route while the host had the previous offer open. The English host and Japanese guest kept ticket 02 while finding each other. Mute, block and voluntary cancellation each removed the marker. Physical controllers, real Steam identities, international networks and human comprehension remain unverified.
- The [observer form](../Tools/PairTrial.html) passed 11 automated checks and an offline Chromium test at 320, 375, 860 and 1280 pixels. The test exercised permission, file import, withdrawal and both safety holds with synthetic responses. No players took part. The form saves only on explicit export.
- The [station tests](StationCrowds.md) cover the four crowd levels, pedestrian routes and both directions of all four Ōtemachi lines. Two local players recorded ten views of a single departure from opposite sides. The moving train can be obscured by the second train. Check recognition of friends with people playing on separate machines.
- All sixteen ticket paths passed collision-aware movement tests. The scene test used an isolated save for Nihombashi → Ōtemachi → Tokyo. It checked that the route remained unstamped on the train and was stamped after alighting. Check the walking arrow against station signs with first-time players. Its distance is an estimate.
- At [Tokyo Station](TokyoCentral.md) the scene test completed tickets 13 and 14 with an isolated journal. Both stamps appeared after the final exit from the train. Two local processes passed fourteen observations, including meeting on the long descent while on different services and standing on opposite islands. Run both tickets with first-time players. Check the B1 turns and the split for tracks 4 and 1 with the guide hidden.
- At [Akasaka-mitsuke](Akasaka.md) the scene test completed tickets 15 and 16, retaining older stamps after a reload. Two local players passed 14 observations across both levels, including meeting on the stairs, separation through the floor and boarding together. Repeat both transfers with and without the arrow.
- An incoming Steam invitation checks the lobby and route before the prompt, again on acceptance and once more after entry. A scene test verifies that an unsuccessful solo retry replaces the full-room prompt without losing a ticket. The tests simulate Steam callbacks. Verify [group switching and cancellation](SteamReadiness.md) on real accounts. A successful check does not reserve a place.
- Two local passengers met one metre apart in the Shinjuku taxi passage, met again at the second gate and stayed on different levels as the host reached B5. Each process checked the other passenger’s changed face and jacket at the taxi passage and the second gate. A separate two-process test used the local group transport. The guest opened a preview at Ōtemachi, chose to start at Nihombashi and retained the route after the host withdrew. It did not exercise a Steam invitation.
- Windows x64 and Apple silicon full and offline demo players built with **zero errors and zero warnings** and passed archive checks. Both extracted Mac apps passed strict ad hoc signature checks and started with Metal in silent batch mode. The [native Mac language files](SteamDeployment.md#mac-language-resources-and-signing-order) cover all ten languages. Both demos omit the microphone usage description. Windows launcher bytes were checked. Windows execution, borderless transitions and target frame rates require hardware testing.
- In the [Ōchanomizu](Ochanomizu.md) rehearsal, two local players approached from the rapid and local trains. Each process checked four views of the other passenger across the track change. The scene test checked the subway daylight interval and the camera’s position inside the moving local car. For a human check, try ticket 11 without the guide and ticket 12 with it.
- The [progress tests](Cloud.md) use a replacement for the Steam cache. They cover partial reads, write failures, recovery, identity changes and an older reader encountering new stamps. Verify actual Cloud behavior on two installations before claiming support.
- Two separate 16-process Mac tests ran the Tokyo and Shiosai worlds. In each group, the host and 15 clients each activated 15 remote avatars. Both groups refused a seventeenth player for ten seconds, dropped to fifteen after a departure and admitted that same waiting player on retry. Each [loopback run](RoomTest.md) verified exact peer IDs and recorded zero invalid KCP sends. A separate scene test retained the guest’s solo ticket through a simulated refusal. Test invitations, Relay, voice and sustained frame times on real hardware.
- A [three-player test](../README.md#shared-journey-rehearsal) used an isolated Mac test build. A guest received a Japanese greeting from an English-speaking host, tested mute and bilateral chat blocking, met the host in an Ōtemachi passage and lost a seat claim while staying on the train. A late guest joined the moving service and continued offline after removal. Both remaining passengers got off at Tokyo. Steam-specific membership rules still need a separate test.
- The [handoff tests](../README.md#host-changes-and-offline-recovery) check graceful departure, forced process termination, manual reassignment, a passenger in a menu, removal propagation, retained mutes and both manual and timed return to solo. Steam lobby membership, user identities and elections are simulated. KCP clients reconnect to a real replacement host. The independent transport tests exercise stale events, cancellation and timeouts without opening Steam sockets.
- **Settings → My passenger** offers six updated faces and six jacket colours in both editions. Play Mode checked hand and foot positions across all six outfits, mesh reuse across 16 passengers and keeping the camera and ticket when cancelling, saving or reloading a look. Review the textured faces, hairstyles, eyewear and tailoring in motion. These are stylized models.
- The 0.4.6 gallery includes Ōchanomizu renders from one paused viewpoint. The Graphics Play Mode test exercised all four quality levels, then previewed a 78° field of view, zero sway and +0.3 EV. Leaving without applying restored the previous settings and the same passenger remained on the platform. Repeat on a physical controller and verify display changes on Windows.
- The Steam game, Steam demo and Playtest used separate synthetic IDs and output directories. We recorded the same source snapshot for all three, then ran a fresh pair of Unity test suites before building the six players. The shared reports cover that snapshot. Both desktop players for each edition built with zero errors and zero warnings. The packaging tool checked startup scenes, assemblies and streamed textures. It checked the layout and format of [19 native Windows files](SteamDeployment.md#windows-x64-native-files) per edition. It compared ZIP entries to depot files, including digests and executable bits. Automated tests rejected candidates that diverged from the reviewed preview. The tool checked the source fingerprint and fresh test reports before creating a Windows preview for each edition. No SteamCMD calls, uploads, publisher account changes or real billing occurred. These test builds are excluded from the playable packages.
- The bilingual transfer preview, service guide, revenue, pair observation, demo study and subscription pages passed offline browser scenarios at 320, 375, 860 and 1280 pixels. Review the [refund mix and final-term calculations](Commercial.md#what-demand-must-support) using actual costs before deciding on a price. The subscription simulation keeps a cancelled payment pending until the result is known and tracks renewal separately from a charge reversal.
- The local tools passed **77 packaging tests, 16 pair sample checks, 11 capacity tests, 22 loopback relay tests, 12 missed-connection checks, 6 installer checks, 17 platform and carriage image checks, 7 floor comparison tests, 5 station guide tests, 6 continuous walk checks, 5 HUD report checks and 23 Windows QA tool tests**. The revenue, study, readiness and entitlement suites also passed. The [Steam checklist](SteamReadiness.md) starts with 19 checks for a Playtest and adds seven for the paid game. Each product needs its own test record. The entitlement tool simulates an agreement lifecycle. Its offline browser rehearsal passed on Chromium at four widths from 320 to 1280 pixels. The model tests include 9,000 simulated transitions. The separate playtest study also passed its local import, metric, isolation and browser checks at the same four widths. It starts empty. A release would require an actual supported, authorized service and further testing.

</details>

## Independent commercial reviews

[Read the 0.10.30 assessments](Commercial.md#independent-reviews-for-01030). Both reviewers recommend showing the transfer first. Test the offer with new riders before committing to a paid date.

<details>
<summary>Previous commercial reviews</summary>

[Read the independent 0.10.29 assessments](Commercial.md#independent-reviews-for-01029). Both reviewers saw value in walkable transfers. Confirm whether players come back after earning their first stamp. Check the [two-image Tokyo card and film](Wayfinding.md#tokyo-station-clip) for confusion about the demo. Keep subscriptions disabled. Neither trial price has been validated.

[Read the independent 0.10.28 assessments](Commercial.md#independent-reviews-for-01028). Both recommend testing solo play and keeping subscriptions off. The [Tokyo Station comparison](Wayfinding.md#tokyo-station-clip) checks whether viewers can explain what the full game adds. Use a separate study for $9.99 and $12.99. Neither price has been validated.

[Read the separate 0.10.27 assessments](Commercial.md#independent-reviews-for-01027). Both reviewers advise keeping the demo intact and subscriptions off. Test whether players can describe a reason to buy using [Beyond the demo](../Tools/DemoStudy.html). Use a separate study for $9.99 versus $12.99. Neither price has been validated.

[Read the 0.10.26 findings](Commercial.md#independent-reviews-for-01026). Both reviewers favor testing a $12.99 one-time purchase and keeping subscriptions off. They questioned whether the extra interchanges justify upgrading. Verify the ticket labels and the [choice after the first stamp](Wayfinding.md#coming-back-after-ticket-01) with actual players before drawing conclusions about demand.

[The 0.10.14 reviews](Commercial.md#independent-reviews-for-01014) explain why a failed join can affect a pair’s answer to the price question. Record access before showing any offer and keep the [reminder pilot](PriceDecision.md#paired-reminder-pilot) separate from actual orders.

[The 0.10.13 reviews](Commercial.md#independent-reviews-for-01013) compare the monthly cost of a recurring archive with a single purchase. Keep the subscription off. Track refunds and retained purchases separately from stated interest.

[The 0.10.12 reviews](Commercial.md#independent-reviews-for-01012) ask whether the first ticket helps a player without crowding out free exploration. Use a separate group for that comparison. Neither review provides real sales or retention data.

[The 0.10.11 reviews](Commercial.md#independent-reviews-for-01011) examined the effect of missing and conflicting reports. Use [the seven-day study](Wayfinding.md#seven-day-return) only after private access and network checks. Keep it separate from price interviews.

[The 0.10.10 reviews](Commercial.md#independent-reviews-for-01010) checked the source amounts for retained and refunded orders separately. Both recommend testing the ability of pairs to complete rides on different networks before increasing multiplayer marketing. Keep paid demand and a second purchase unproven until there are real receipts.

[The 0.10.9 reviews](Commercial.md#independent-reviews-for-0109) found that changing one visitor count reverses the apparent price advantage in the synthetic example. Check eligibility, discounts, settled receipts, costs and refunds against the source records. Leave the launch price undecided and defer subscriptions and the archive pack.

[The 0.10.7 reviews](Commercial.md#independent-reviews-for-0107) examine the monthly and annual service costs separately. Both reviewers recommend holding the membership and testing the one-time price. The owner still needs real post-demo behaviour, paid orders and refunds to judge demand.

[The 0.10.6 reviews](Commercial.md#independent-reviews-for-0106) identify the new stamp instructions and propose separate pilot checks for discovery, transfer and value. Both retain a single purchase with multiplayer included. Neither review establishes buyer demand.

[The 0.10.5 reviews](Commercial.md#independent-reviews-for-0105) cover the visible guide and the risk of promoting untested online play. Both recommend one purchase and multiplayer included. Neither supplies evidence that the example budget can be recovered. Keep recurring charges disabled and the paid launch on hold.

[agy and Claude reviewed 0.10.4 independently](Commercial.md#independent-reviews-for-0104), including the first stamp and preview in the demo. Test the complete purchase at $12.99 against $9.99. Keep multiplayer included. Leave the archive pack and recurring billing disabled. Record whether players discover the full network and the option to travel together before changing the free journeys.

[agy and Claude independently reviewed 0.10.3 twice](Commercial.md#independent-reviews-for-0103). Both recommend holding sales and subscriptions. In the [second-ride pilot](SecondRide.md), observe what people do when the stamp fades and A boards a train headed the other way. A preselected ticket does not count as playing again.

[agy and Claude reviewed the 0.10.2 ticket flow separately](Commercial.md#independent-reviews-for-0102). Use the [moderator sheet](SecondRide.md) to distinguish finding the next trip, choosing it, returning a week later and expressing purchase interest.

[agy and Claude evaluated the subscription's final service months separately in 0.10.1](Commercial.md#independent-reviews-for-0101). Compare committed spending with costs that can end as soon as paid access expires. Both reviewers recommend keeping the subscription off and testing demand for a one-time purchase first.

[agy and Claude checked paired refunds independently in 0.10.0](Commercial.md#independent-reviews-for-0100). Keep the one-time purchase with group play included. Both would defer the paid archive and recurring plan. The additional friend effect is an optional stress test in [Revenue](../Tools/Revenue.html). No sales or player outcomes have been observed.

[agy and Claude separately checked the cost of failed joins in 0.9.9](Commercial.md#independent-reviews-for-099). Both suggest leading with the solo journey. Measure the percentage of pairs who connect on the first try separately from eventual success after retries. At the sample $12.99 price, the example needs 481 more gross orders per 10,000 to offset the loss. Keep membership billing disabled and the archive pack on hold.

[The two independent 0.9.8 reviews](Commercial.md#independent-reviews-for-098) recommend testing demand for the base game and holding paid extras. Unavoidable notice costs and lost sales can reverse the apparent savings from ending prepaid access early. Keep billing disabled.

[The 0.9.7 reviews by agy and Claude](Commercial.md#independent-closure-reviews-for-097) favour the one-time game with multiplayer included. Test pairs on independent networks before setting a price. Keep subscriptions disabled. The theoretical savings from early closure rely on immediately avoidable expenses and omit the cost of lost trust.

[agy and Claude reviewed the 0.9.6 funding example separately](Commercial.md#independent-funding-reviews-for-096). Both favour a closed test with pairs. Defer paid extras. The illustrative subscription case needs 6,741 starts with renewals to cover costs and contingency, and $22,870 in opening cash at that volume before the first payout. Neither number establishes demand.

[agy and Claude independently reviewed the 0.9.4 paired study](Commercial.md#paired-price-reviews-for-094). Both favour testing a one-time purchase. The [pilot](PriceDecision.md#paired-reminder-pilot) requires consent and a real private Steam session first. The two-copy totals are $19.98 and $25.98 before tax. Keep survey interest separate from actual orders and refunds.

[agy and Claude separately reviewed the 0.9.2 price scenarios](Commercial.md#separate-price-reviews-for-092). Both advise testing the base purchase before funding extras. Having two people test a free invitation does not establish two sales. At the example costs, the higher price must retain about 75.2% of the lower price's order volume. There are no order measurements yet.

In [0.8.7](Commercial.md#independent-reviews-of-087) agy and Claude each inspected 44 stills. Both preferred $9.99 once and deferred paid extras. Both identified the controller sequence for ticket 12 and noticed the cursor over the caption. Check the [continuous boarding clip](Boarding.mp4) with players. The stills left doubts about the doorway and the ×10 clock. Neither review measures demand.

In [0.8.6](Commercial.md#independent-reviews-of-086) agy and Claude independently reviewed all 38 stills. Both recommended $9.99 once and keeping the archive disabled. Both read the enlarged tickets and identified the keyboard shortcuts. Check that players using a controller can also find them. The faces still drew criticism and only Claude preferred the new Mita portrait. Neither review measures willingness to pay.

In [0.8.5](Commercial.md#independent-reviews-of-085) agy and Claude separately inspected 38 stills. Both preferred $9.99 once, deferred expansions and opposed launch subscriptions. Both chose the enlarged Shinjuku ticket as a stronger reason to buy than the cross-platform change. Test whether people can find it unaided. agy preferred the Mita platform for the store and Claude preferred the view leaving for Takebashi. Neither review measures purchase behaviour or performance in play.

In [0.8.4](Commercial.md#independent-reviews-of-084) both reviewers understood the transfer guide and boarding sequence from stills. agy chose the Mita platform and $9.99. Claude chose the Tōzai aisle and $12.99. Both opposed launching the archive subscription. Test the two scenes and prices separately. Watch people board in person before advertising a seamless walk into the car.

In [0.8.3](Commercial.md#independent-reviews-of-083), agy and Claude preferred the revised Marunouchi, Chiyoda and Mita interiors and tied the Tōzai pair. Glass clarity, character motion and the value of the additional routes still need work. agy chose the [Tōzai approach](TozaiWalk.png) for the store and Claude chose the [Mita platform](MitaPlatform.png). Both recommend testing a $9.99 one-time purchase and deferring other products. These reviews covered still images only.

In [0.8.2](Commercial.md#independent-reviews-of-082), agy and Claude independently selected [the Mita platform](MitaPlatform.png) for the store. Both preferred the previous Marunouchi and Chiyoda aisle views. Check the space around seated riders and preserve visible glass along the red train. Test [stamp ownership on a shared computer](Wayfinding.md#two-riders-sharing-one-login-in-082). Use real player evidence before deciding a price. Keep subscriptions disabled.

In [0.8.1](Commercial.md#independent-reviews-of-081), agy and Claude independently selected all four newer interiors as looking more occupied and the open Mita doorway as the strongest introduction. They flagged rider poses, the window reflection and confusion about progress on a shared computer. Both favoured testing a $9.99 single purchase first. Neither had sales data or played the game. Run the [offer comprehension check](Wayfinding.md#reading-the-offer-in-081) independently of the first-ride study. Keep subscriptions off.

In [0.8.0](Commercial.md#independent-reviews-of-080), both reviewers picked the new Marunouchi, Chiyoda and Tōzai interiors as looking more occupied. They tied the Mita pair and chose the open Mita doorway as the best explanation of the game. Check repeated faces, apparent body overlaps and reflections before choosing store imagery. Both support testing a one-time $9.99 purchase and leaving subscriptions off. Neither tested with human players.

In [0.7.9](Commercial.md#independent-reviews-of-079), both reviewers preferred the new Tōzai view. They still saw repetitive seating, posters and inconsistent reflections. agy wanted to see more route variety before considering $9.99. Claude leaned toward $12.99 after resolving presentation and shared-save issues. Keep both prices in the separate study, leave recurring billing off and check whether new riders understand the guest journal on a family computer. Neither review measured willingness to pay.

In [0.7.8](Commercial.md#independent-reviews-of-078), agy and Claude each preferred all four revised exterior images. Both flagged the reflected hands in the Tōzai window. Check the effect in motion before choosing store media. agy favoured a free demo first. Claude would consider a paid game after resolving the visual and shared-save questions. Neither endorsed a subscription. No players have tested the proposed prices.

In [0.7.7](Commercial.md#a-solo-purchase-in-077), agy and Claude independently chose the updated finishes in all four pairs. Both saw less difference down the platform and questioned the bright streak above the windows. Both favoured testing a $9.99 solo purchase before charging for anything else. Verify that new riders understand the four added interchanges and where copied stamps go. These were screenshot critiques. Neither reviewer tested Steam, played the game or measured demand.

In [0.7.6](Commercial.md#the-platform-comparison-in-076), agy and Claude separately preferred both new renders in a blind comparison. Each favoured a $9.99 single purchase as the initial solo hypothesis. Both questioned the prominence of planned multiplayer. Keep the public pitch focused on playable routes until the [live checks](#required-acceptance-checks-before-advertising-multiplayer) pass. These were AI reviews of stills. No purchase, return visit or customer preference was measured.


In [0.7.5](Commercial.md#taking-stamps-into-the-full-game-in-075), agy and Claude each reviewed 15 pictures and then 18 revised examples. Both could account for the two selected stamps and the four remaining ones. Test whether riders understand that local and rapid services can share track, find the action on their own and choose the correct profile. Neither reviewer tested a Steam account or established a selling price.

In [0.7.4](Commercial.md#what-the-postcard-adds-in-074), agy and Claude separately reviewed 17 stills after a first pass on 15. They favoured the new interiors and wave pose. Both questioned whether a friend would buy a second copy. Test solo interest and real two-account trips before pricing. Keep subscriptions out of the launch offer.

In [0.7.3](Commercial.md#what-players-can-discover-in-073), agy and Claude each reviewed thirteen frames. Both identified the adjacent seat and the shared seating status, preferred the new upholstery and favoured a $9.99 single-purchase test. agy wanted to measure demo interest. Claude highlighted the cost of two purchases before friends can try the ride together. Test the existing separate paired Playtest before designing another access option. The reviews establish neither real Steam compatibility nor willingness to pay. [Check whether players find the details](Wayfinding.md#finding-the-details-in-073) without pointing out the button.

In [0.7.2](Commercial.md#a-private-ride-in-the-072-preview), agy and Claude each reviewed twelve frames. Both identified the per-player purchase and separate journals, understood boarding during the deliberate outage, preferred the matte platform and favoured testing $9.99 upfront. Both would hold the paid release. Explain the scope of the 29 services and validate demand with actual players. These reviews give no conversion or revenue estimate.


In [0.7.1](Commercial.md#the-offer-after-one-stamp-in-071), both reviewers understood the revised offer and solo boarding option. Both wanted to return to the free tickets. Measure independent preview discovery and pair completion before committing to promotion.

In [0.7.0](Commercial.md#reading-the-doorway-in-070), agy and Claude each identified who boarded, the friend’s direction through the window and the option to step back. Neither could verify a stamp from a sequence ending at the second boarding. Both questioned how much value the full game adds after eight free tickets. Keep the demo fixed during testing, compare $9.99 and $12.99 privately and hold recurring billing. The [price study](Wayfinding.md#solo-price-study) has 120 assignments per price and no purchase data.

In [0.6.9](Commercial.md#boarding-together-in-069), agy and Claude placed both passengers correctly in all three boarding frames. Both misread the direction marker. Check what happens if one person wants to get off again, and whether players can tell which stop completes their ticket. Both recommended testing the solo demo at a $12.99 full-game offer against the $9.99 baseline. They reviewed screenshots. Neither price has been validated with buyers.

In [0.6.8](Commercial.md#the-walk-to-chiyoda-in-068), agy and Claude found the correct platform and open train. Both saw the countdown disappear on foot. Only Claude still inferred a deadline. Both questioned how to tell if a friend had boarded. Test this with separate screens. Both proposed a $9.99 one-time price test. Screenshots cannot establish buyer demand or recurring revenue.

In [0.6.7](Commercial.md#recognizing-two-trains-in-067) both reviewers correctly identified the two trains. Both flagged the countdown still visible when leaving the first train. Check whether people mistake it for a transfer deadline. Both proposed testing $9.99 for the full network. No sales or first-time passenger results are available.

For [0.6.6](Commercial.md#waiting-on-track-5-in-066), both reviewers understood the route, the wait instruction and the open door action. Both mistook the departing train for the next one in still images. Test that distinction in motion before using a platform screenshot for promotion. The reviewers disagreed about price, so keep both prices as research questions.

In the [0.6.5 reviews](Commercial.md#the-transfer-at-track-5-in-065), both reviewers found the train and exit stop, then flagged the boarding instruction when the doors on track 5 are still closed. The 0.6.6 update changes both that cue and the B1 route. Test them with [new players attempting the transfer unaided](Wayfinding.md). Neither reviewer saw a reason to start billing a subscription.

The [0.6.4 reviews](Commercial.md#two-tickets-to-hibiya-in-064) identify Steam invitations as a likely barrier to trying a ride with a friend. Run the [acceptance checks](#required-acceptance-checks-before-advertising-multiplayer) before recruiting. Neither reviewer recommended taking money yet. The private worksheet measures whether both friends request another free trip. The [paid evidence review](PriceDecision.md) requires separate data.

The [0.6.3 reviews](Commercial.md#two-open-doors-in-063) agree about which rapid to take. Neither reviewer chose the new commuter close-up for the store. Both questioned asking two friends to purchase without a chance to play together first. Keep the offline demo and test the [shared sample proposal](Commercial.md#a-private-test-of-a-shared-sample) privately after live networking and safety checks pass.

The [track 4 reviews](Commercial.md#track-4-in-062) identified track 4 and each clock correctly from the screenshots. Both picked the daytime island scene and flagged the temptation to board a rapid before a friend arrives. Include this situation in the [pair pilot](Reunion.md).

The [0.6.1 reviews](Commercial.md#missed-connections-in-061) both chose the platform view into an open yellow train. Each reviewer questioned the case for a recurring fee. Use [the missed-connection pilot](Reunion.md) to observe whether friends can find one another on their own. Test purchase intent separately.

The separate [0.6.0 reviews](Commercial.md#window-3-in-060) favored a single purchase and the complete one-stop trip in the demo. agy preferred the platform shot and Claude the moment of issue. Both reported that the prompts competed with the paper and route. The revised captures show the resulting changes. Neither test established demand.

The [two-player review](Commercial.md#first-trip-for-two-in-059) found that a single prompt could suggest that waving boarded both people. agy and Claude each recommended separating these actions. The revised display asks each player to board. Test the change with consenting pairs on real Steam accounts. The two reviewers have seen local screenshots. Neither sale price nor demand is established.

The [postcard review](Commercial.md#postcard-review-for-058) favours the Ōtemachi platform and keeping the album in both editions. agy and Claude reviewed the same five captures independently. Postcards are a feature of the purchase. No sales data supports a separate price, subscription or launch forecast.

The [0.5.7 price review](Commercial.md#price-and-spending-review-for-057) checked the same illustrative budget twice. Both reviewers favoured a single purchase and highlighted the risk of requiring every friend to have access. Observe real invitations and repeat trips before spending on promotion. Leave [paid cohorts](PriceDecision.md) blank until verified data exists. The choice between $9.99 and $12.99 remains open.

The [0.5.6 review](Commercial.md#passenger-and-offer-review-for-056) favoured a one-time $9.99 test and the card featuring 25 more services. agy and Claude each flagged the lack of live Steam testing. The revised English and Japanese cards disclose shared station interiors and name the full-game line in the night view. The reviews are judgments based on images. Demand is still unknown.

For 0.5.5 both reviewers recommended testing $9.99 once and questioned the incremental value after the free demo. agy highlighted stiff passengers. Claude found the bridge reflection ambiguous. Both want a behavioral comparison between paid route coverage and scenery. The [end-of-demo study](Commercial.md#window-review-for-055) offers both cards in English and Japanese. No players have been surveyed.

For 0.5.4 both reviewers chose [the central stair between two trains](AkasakaStairs.jpg). agy favoured $9.99. Claude recommended testing $12.99 against that baseline. Both advised holding subscriptions. Use the [two optional prompts](Commercial.md#akasaka-mitsuke-review-for-054) after a demo transfer to learn which journey interests people. The offline pilot cannot establish willingness to pay.

For 0.5.3 both reviewers examined game captures independently. agy chose the pocket guide and Claude chose the seated reader. Both flagged repeated station layouts and questioned a higher price or a recurring charge. Try the [two openings and separate demo study](Commercial.md#passenger-review-for-053). The recommendations are hypotheses. No buyers have tested either offer.

In 0.5.2 agy and Claude separately reviewed a brief and five stills. Both favour testing a $9.99 single purchase, withholding subscriptions and leading with the solo experience. agy preferred the river first and proposed three free journeys. Claude chose the arcade and suggested five. Neither played or saw sales data. The [decision record](Commercial.md#visual-review-for-052) explains how to compare the two orders while keeping the current eight-ticket demo intact.

### Earlier companion review

For 0.5.0, agy and Claude each received the same written commercial brief in separate sessions. Neither tested the build or examined customer data. Both identified the friction of requiring both friends to buy, particularly after a generous solo demo. Both recommend leaving Archive Club off. agy favours a restricted guest pass and a $9.99 starting price. Claude proposes testing a two-copy offer alongside $12.99. No offer, price or change to the demo has been approved. See the [decision record](Commercial.md#companion-review-for-050) and the original responses in the local gallery.

### Earlier review of 0.4.5

For 0.4.5, agy and Claude reviewed the same written brief in separate sessions. Both questioned whether eight free Ōtemachi tickets and the coastal trip leave enough reason to buy. Both proposed trying a smaller demo and testing a guest option for friends. The current demo stays offline and keeps all eight tickets. The [commercial plan](Commercial.md) covers the proposed experiment, its limitations and the cost assumptions.

- **agy** would prioritize station variety, compare two Ōtemachi tickets and a coastal sample against the current demo, then measure paid upgrades.
- **Claude** would prioritize live Steam QA and test three tickets plus the coast against the current demo. The proposed wishlist measure can inform a pilot. A small difference in a pilot cannot settle the paid release decision.

Both advise holding subscriptions. Neither inspected the build or measured buyer demand. Their order counts use rounded contributions. Use the full-precision [calculator](../Tools/Revenue.html) for decisions.

### Earlier comparison

agy and Claude independently reviewed the same 0.3.0 product brief in separate command-line sessions. The brief supplied scope, risks, budget constraints and proposed prices. Neither reviewer tested a player, inspected the current code, accessed Steamworks or surveyed customers. Their numbers are proposals to test.

| Review | Commercial position | Proposed early evidence |
| --- | --- | --- |
| agy | Target $7.99–9.99 with an Ōtemachi demo, clear objectives and included group rides. Avoid launch subscriptions. | 7,500 wishlists over 90 days, 25 minutes median demo playtime and 25% demo-to-wishlist conversion. |
| Claude | Consider $12.99 in Early Access or $14.99 after more distinctive stations and reliable multiplayer. Avoid launch subscriptions. | 8,000 wishlists in ten weeks, 25 minutes median demo playtime and evidence of repeat group play. |

The shared concern was repetition. Both builds contain eight guided Ōtemachi transfers. The full game adds tickets 09 and 10 through Shinjuku, 11 and 12 at Ōchanomizu, 13 and 14 at Tokyo and 15 and 16 at Akasaka-mitsuke. These earlier reviews predate the Tokyo walk. Compare a free walk with a guided journey and ask whether people return for another without prompting. Show the full walk before asking about willingness to pay. Both reviewers identified several more carefully built stations as a stronger reason to pay. Neither review predicts success. Use the [commercial plan](Commercial.md) for experiments and the [calculator](../Tools/Revenue.html) for break-even sensitivity. Their illustrative budgets differ. Count labor, cash costs and refunds consistently before comparing prices.

</details>

## Decisions and actions for the account holder

1. **Set the commercial boundary.** Confirm the publisher, rights to each asset and territory, title clearance, support address and a realistic development and marketing budget. Decide whether a complete purchase with no recurring fee is sustainable. Replace the example costs and platform share with actual terms. Do not market an exact historical replica. The [station evidence](Otemachi.md) distinguishes measured sections and estimates.
2. **Register the product.** Complete [Steam Direct](https://partner.steamgames.com/steamdirect) with the legal account holder, including agreements, payment, bank, tax and identity checks. Reserve the main App ID and platform depots, then the associated [demo](https://partner.steamgames.com/doc/store/application/demos) and [Steam Playtest](https://partner.steamgames.com/doc/features/playtest) if used. Only the numeric IDs are needed to prepare the builds. Keep credentials, codes, signing keys and tax paperwork out of the repository and chat.
3. **Authorize skilled review.** Arrange native-language QA, a period reference review, platform tests and consenting multiplayer testers. Review a privacy and moderation notice for voice, text, Steam identities, local blocks and saves. Assign someone to receive reports and handle abuse and refunds. Set an incident response time and retention policy before opening public lobbies. Do not request private chat or voice recordings by default.
4. **Prepare distribution.** Supply the publisher’s signing identities through the secure build environment. Sign and notarize the Mac build, verify Windows publisher identity, configure Cloud quotas, launch paths and package access. Review the [store copy and content survey draft](StorePage.md), disclose applicable pre-generated AI content, check artwork and approve only tested platforms, languages and features.
5. **Test demand before setting a paid date.** Run [a private trial](SteamPlaytest.md) with pairs of friends using the same Playtest. Record early exits, failed joins and returns after a week. Approve the demo and Coming Soon page, recruit testers, observe real starts, completed walks, session length and repeat visits, and test the proposed prices. Start with the five-rider pilot. Only fund the [240-rider solo study](Wayfinding.md#solo-price-study) if there are enough participants and observer hours. Run the separate [paired reminder pilot](PriceDecision.md#paired-reminder-pilot) only after live invitations work. Preserve missing answers and distinguish a stated intention from a purchase. Include people who stop early. No analytics service is installed. Use voluntary testing and authorized Steamworks reports. Hold the release if expected orders cannot cover the agreed budget.
6. **Control publication.** Review a private Steam beta, clean installs, updates and rollback first. Approve regional prices, reports, support coverage, and final release copy. Submit store presence and game build for [Valve review](https://partner.steamgames.com/doc/store/review_process). Observe the earliest date on your Steamworks dashboard, then authorize the [release](https://partner.steamgames.com/doc/store/releasing) yourself. Keep funds available for refunds and support.

## Required acceptance checks before advertising multiplayer

| Session | Test to record with build ID, devices, networks and result |
| --- | --- |
| Two separate Steam accounts | Launch from a clean library, accept and decline invites from running and closed games, discover only compatible public groups, verify private rooms stay hidden. |
| Shared ticket | Compare the starting station and directions on both screens. Change both appearances and confirm they persist across the gates. Join at the origin by choice, let one passenger miss a train and recover, then finish separately. Reopen each account to verify its own stamps. |
| Companion | Pair in each direction. Decline, let a request expire, mute, block, disable text, stop sharing, then change hosts. Confirm each marker vanishes for both. Check the warning before moving during an active ticket. |
| Shared train | Board, sit, open and fold the pocket guide while the other passenger watches, then wave and stand. Challenge one seat, join a moving train and meet again from another line. Compare doors at both ends of a long leg, both directions of a loop, and different Ōtemachi entrances. |
| Akasaka-mitsuke | [Wave across the lower island](Companions.md#waving-at-akasaka-mitsuke) from both sides. Repeat on approach and departure. Watch through the panes and check that a departing rider never appears on the next train. |
| Ōchanomizu | [Watch a friend board across the island](Companions.md#across-the-island-at-ōchanomizu). While they step across the sill, walk between JB and JC. Repeat facing the other direction, from both local and rapid services. Check departure, the bend, reappearance and blocked riders. |
| Real networks | Follow the [silent relay check](Voice.md#verify-the-steam-route-with-sound-off) on both machines at join and after host transfer. Test cross-platform joins, latency, interrupted connection, sleep, host exit, ownership change, reconnect and safe return to offline play. |
| Transfer of control | Select a guest through Manage, confirm the old host can stay, then force an exit during a moving ride. Verify new owner readiness, seats, exclusion history, mutes, invitation privacy and camera continuity. Repeat with a removed or blocked owner and a second loss. |
| Full room | Exercise 4, 8 and 16 active people. Verify [pre-join capacity checks](Voice.md#check-capacity-before-joining-an-invited-ride). Have the refused 17th guest retry after a vacancy. In a separate run block the inviter before the vacancy. Check that **Try again** disappears when the blocked sender is identified, including when Steam supplies the sender in a later callback. Record frame times, peak memory and host bandwidth during a long trip and several line changes. |
| Privacy and moderation | Confirm voice is off at entry. Test opt-in and focus loss on separate authorized audio hardware. Verify proximity boundaries, overlay, chat-off, mute, bilateral blocks, removal, unblock after a host block, and account switching. Confirm stale identity filters cannot apply to a new guest. |
| Saves and recovery | Verify Cloud and local saves with two devices, different accounts, network loss, incompatible builds and offline starts. Confirm demo saves remain separate. |
| Solo fallback | Confirm no Steam, no internet, disabled Cloud or unavailable lobbies never prevent a complete offline journey. |

Treat repeatable crashes, privacy failures, lost progress or inability to finish a route as release blockers. Review complaints about sameness, realism and navigation before committing more content spend. Until the checks pass, keep online claims conditional.


## Verify the service guide

Open [Where can I ride?](../Tools/Services.html) locally. The [generator](../Tools/service_data.py) reads the game’s [October network](../Assets/Resources/Tokyo1980.txt). The 531 stops across 29 services count shared stations once per service. The Yamanote circuit counts Tokyo once. The four services in the demo have 88 stops by that measure. The guide lists the fictional three-station Shiosai Line separately.

From the project root, run these checks with a local Chrome or Chromium executable.

```sh
python3 -B Tools/service_data.py
node Tools/test_services_browser.cjs "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
```

The first command compares the data byte for byte. To update it after an intentional route change, review the totals and use `--write`. The [browser test](../Tools/test_services_browser.cjs) opens each service, checks all twelve service and station combinations where passengers can walk between lines, then checks filters, English and Japanese search, empty results and layout at four widths. The local record is `Builds/TailorTest/Verification/Services.log`. Check the [five walking transfers](../Tools/Transfers.html) separately when any ticket changes.
