# Next Station Japan 0.6.7 · Publisher checklist

**Use the local builds for evaluation. Hold the paid release.** No real Steam application, depots, customer payments or test accounts are configured. There is no evidence of buyer demand yet. The first commercial decision is whether people enjoy the four-line transfer enough to come back.

## What's available locally

Start either local edition with its silent launcher. Press **K** and pick ticket **02**. At Ōtemachi hold **N** or **D-pad Down** to [see the transfer](Otemachi.md#carry-the-station-map). Follow Chiyoda track 5 toward Yoyogi-uehara. Ride past Nijūbashimae and get off at Hibiya. In **Settings → Graphics** choose a preset or tune reflections, crowd size, field of view and other settings.

For [window 3](Otemachi.md#one-stop-with-a-paper-ticket), open **Start-silent.command** in either local edition on this Mac. Start the journey and follow the arrow upstairs. Face the middle clerk and press **E**. The fare is part of the game. Follow the Ogikubo signs, ride one stop and get off at Tokyo. Open **J** and hold **B**.

To try a longer journey, start the full game silently, press **K** and choose **11**. Take the yellow local from 水道橋 Suidōbashi, cross the island at 御茶ノ水 Ochanomizu and get off the orange rapid at 神田 Kanda. The [companion guide](Companions.md#start-on-the-same-platform) explains the two-person version. In the older `Builds/SignalTest/Review.html` gallery, try **Open**, **Missed**, **Wait** and **Reunite** to compare both players on separate trains. The public demo remains solo.

Press **C** during a trip to take a [postcard](Postcards.md). Open **Pause → Postcards** and look for a bilingual print with the time and line colour. Use the album’s **Open folder** button to keep a copy.

Try the [adjustable lens](Focus.md) on the Marunouchi Line. Hold Z and use the wheel to move focus between a nearby handgrip and the far end of the carriage. Watch the window as the train enters the tunnel.

Try [the ascent and the evening paper](Motion.md). Press **Tab** for third person on the Marunouchi stairs, then board near the middle of the train. Look for a reader across the aisle. Try [the carriage window](Glass.md) in either edition. Face a side window after departing Ōtemachi and use **Settings → Graphics → Reflections** to adjust the live image. For the [Akasaka-mitsuke walk](Akasaka.md), press **K** in the full build and choose ticket 15 or 16. Try a [passenger’s pocket guide](Passengers.md) on the first Tokyo journey. Sit by a window, hold **B** on a keyboard or **D-pad Up** on a controller, then release to put the diagram away. In the full build, try ticket 13 and watch commuters pass through Tokyo Station’s B1 ticket gates and ride the escalators down to B4.

| Local edition | Apple silicon ZIP | Windows x64 ZIP |
| --- | --- | --- |
| Full QA in `Builds/TrainTest/Packages/` | `Next-Station-Japan-macOS.zip` | `Next-Station-Japan-Windows-x64.zip` |
| Offline demo in `Builds/TrainDemo/Packages/` | `Next-Station-Japan-Demo-macOS.zip` | `Next-Station-Japan-Demo-Windows-x64.zip` |

| Item | Location relative to the repository |
| --- | --- |
| 0.6.7 local gallery and packages | `Builds/TrainTest/Review.html` |
| Private Playtest study | [Launch choices](SteamPlaytest.md#ticket-02-for-two-friends), [protocol](SharedSample.md) and [worksheet](../Tools/SharedSample.html) |
| Ticket 02 local Mac rehearsal | `Builds/TrainTest/Private/Read first.txt` and `Builds/TrainTest/Verification/sample.json` |
| Ticket 02 walk and both journals | `Builds/TrainTest/Verification/Whole.json` |
| Silent video of the track 5 transfer and boarding | `Builds/TrainTest/Track5.mp4` · 1080p at 30 fps, 24 seconds with cuts |
| Ōtemachi graphics comparison | [Method](Otemachi.md#compare-the-four-platforms) and `Builds/TrainTest/Presets/index.html` |
| Missed train, both players | [Route](Companions.md#if-one-of-you-misses-the-train) and `Builds/SignalTest/Verification/Reunion.json` |
| Observation plan for new pairs | [Instructions](Reunion.md) and [offline worksheet](../Tools/Reunion.html) |
| 0.6.0 silent Ōtemachi trip, 24 seconds | `Builds/CounterTest/Window.mp4` |
| 0.5.8 silent postcard film, 24 seconds | `Builds/PostcardTest/Postcards.mp4` |
| Portable Windows tests | [Instructions](WindowsQA.md) and `Builds/TrainTest/WindowsQA/` or `Builds/TrainDemo/WindowsQA/` |
| Compare approved studies locally | [Study review](../Tools/StudyReview.html) and [preregistration guide](StudyReview.md) |
| 0.5.7 silent departure, 24 seconds | `Builds/FocusTest/Focus.mp4` |
| 0.6.7 upgrade and rollback | [Rehearsal](InstallRehearsal.md) and `Builds/TrainTest/Verification/Test.json` and `Demo.json` |
| Price comparison and spending decision | [Guide](PriceDecision.md) and [worksheet](../Tools/Revenue.html#paid) |
| 0.5.6 silent passenger film, 24 seconds | `Builds/StrideTest/Passengers.mp4` |
| 0.5.5 silent window preview, 25 seconds | `Builds/WindowTest/Windows.mp4` |
| First-time rider pilot | [Instructions](Wayfinding.md) and [offline worksheet](../Tools/Wayfinding.html) |
| 0.6.7 independent review files | `Builds/TrainTest/Reviews/agy.md` and `Builds/TrainTest/Reviews/Claude.md` |
| Unity reports, silent startup and local network checks | `Builds/TrainTest/Verification/` |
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

**For silent testing**, extract a current local ZIP and run the included `Start-silent.command` on Mac or `Start-silent.cmd` on Windows. Keep the script beside the extracted game. It starts in offline mode with sound effects, voice playback and microphone capture disabled. Opening the game executable directly can play sound.

Build outputs stay outside Git. Extract the entire ZIP to play. Keep the notices and guides with the player. The commercial builder has a separate validation path. Never send a QA ZIP or a sample ID build to customers. See the [Steam deployment guide](SteamDeployment.md) and [separate demo workflow](DemoDeployment.md) for reproducible commands, IDs, package contents, platform signing and SteamPipe testing.

## What the tests establish

- The 0.6.7 [two-seat lab](SteamPlaytest.md#reproduce-the-local-admission-test) refused a normal guest while the room had space, accepted one guest with the correct sample, then refused an extra guest. The admitted pair both chose ticket 02 and stepped off at Ōtemachi with directions to Chiyoda track 5. A separate windowed run followed the companion panel path through the B1 hall to track 5, stayed on the train at Nijūbashimae and checked each journal at Hibiya. Both players opened and released the map without moving or changing ticket progress. The 35 frames show the departing train, clear track, next arrival and open doors on track 5, both maps, the meeting instructions in ten languages and two readings of the departure countdown. The pair walked through the Ōtemachi Building passage to the north Chiyoda stairs and boarded at two separate doors on the same service. Neither run tests real Steam access, invitations or relay connections.
- The separate offline preview covers 159 views, including all eight ticket maps, wall plates, stairs, three directions at the B1 junction, 70 [boarding views](Otemachi.md#check-the-boarding-instructions), four close views of the track marker before and after crossing the Chiyoda island, and ten languages for both start screens, ticket 02, the host panel and two invitation warnings. These views used scripted input, with the Steam interface simulated and networking off. The packaging check requires both sample switches in the Playtest and rejects them in retail and demo packages. The [study worksheet](SharedSample.md) passed six model tests and offline Chromium checks at 320, 375, 860 and 1280 pixels. It contains no participant data.

- The [passenger lighting comparison](Otemachi.md#light-on-commuters) covers eight matched pairs across four platforms. Camera positions, commuter numbers and viewing directions match. Look at the faces and jackets while moving the divider in the earlier `Builds/SignalTest/Review.html` gallery.
- The [price calculator](PriceDecision.md) now prevents contradictory zero and full refund rates. Its tests use made-up examples. No one paid for this trial.

- The [river comparison](Ochanomizu.md#compare-the-river-platform) uses matching camera settings in 0.6.1 and 0.6.2. A separate [track lookup test](../Assets/Tests/EditMode/InterchangeTrackTests.cs) checks every ticket against the numbers used by the station signs.
- In the [missed-departure rehearsal](Companions.md#missed-departure-check), two scripted players caught consecutive locals, waited at Ochanomizu and took the same rapid to Kanda. The first rapid opened at Aki’s door with a wait instruction. The next opened with a boarding instruction once Ren joined Aki. The earlier 0.6.3 gallery shows both decisions, 18 pairs of frames, a ticket, both sides of the wait and Graphics in all ten languages.
- The separate Mac window trial restored 1280 × 720 after timeout and cancellation. Applying 1024 × 576, a 70° field of view and a crowd of 36 survived a restart. See `Builds/TrainTest/Verification/Graphics.log`. The other players and build jobs were running concurrently. Frame rates in these captures are unsuitable for hardware recommendations.
- The 0.6.0 [counter test](Otemachi.md#reproduce-the-trip) captured 22 native frames across two offline Mac launches. The ticket gained a notch through the gate and reappeared in the journal after restart. Rolling back and upgrading again [preserved the souvenir](InstallRehearsal.md) in both synthetic journals.
- Six [boarding tests](../Assets/Tests/EditMode/CompanionDoorTests.cs) exercise joining a moving companion at the same door across all 16 transfer starts. [Package verification](SteamDeployment.md#check-the-first-journey-instructions) now catches an out-of-date guide even when the ZIP and content match.

- Unity 6000.7.0f1 passed **658 Edit Mode and 47 Play Mode tests**. Tests include network-wide train phases, late arrivals, seat conflicts, message consent, a continuous walk between the four lines, the Tōzai underpass, journal progress and graphics previews. One Play Mode test walks against a pillar at Ōtemachi and verifies the return to a clear third-person view. New [passenger checks](Motion.md) cover shoes on the treads, clearance under transfer signs, running at full speed, seated posture and the folded paper. The [visibility tests](Companions.md#visibility-and-blocking) check that one block stops the host from forwarding new poses either way.
- The [window checks](Glass.md) covered all four reflection levels and every car on three services in rain or snow. In the three-player rehearsal, blocking the reader hid both the avatar and the paper guide. The guest restored them and saw them return to the platform layer in Tokyo.
- Thirteen [arrival tests](../Assets/Tests/EditMode/SteamArrivalTests.cs) cover delayed Steam lobby membership, a changed owner or room, duplicate identities, exclusions and timeouts. Real Steam callbacks and reconnects still need verification. Fifteen [first connection tests](../Assets/Tests/EditMode/SteamFirstOwnerTests.cs) cover a delayed owner and a change of host before admission. Check the 12-second wait, cancellation and a single switch to a different host in a live room using protocol 17.
- The [pocket guide](Passengers.md) shows the current Tokyo line first and three other lines available in that edition. Tests checked every line in both editions. A virtual keyboard and controller exercised opening, releasing, pausing and standing up. In the local three-player ride the guest saw the host raise and fold the Marunouchi guide while staying seated. Use matching 0.6.7 players with **protocol 17** for all shared rides.
- At Tokyo Station, tests checked traffic in both directions through the B1 gates, clearance from walls and other commuters, and shoe positions on moving escalator treads. Check recognition and readability at ordinary viewing distances, with **Station crowds** at both Normal and Busy.
- The [source font check](../ASSETS.md#font-rebuild) verified 1,412 passenger and route characters. [Packaging](SteamDeployment.md#check-bundled-text-and-fonts) separately checks both embedded weights against the shipped tables and language selector. Inspect the ten translations in context with fluent players.
- The [carriage test](Carriages.md) used a virtual keyboard in Play Mode. Holding Z restored a seated passenger’s eye position at 21°, releasing it restored the aisle camera, and pausing cleared the zoom. The ticket, seat and saved field of view were preserved. The ten graphics menus and forty ticket captures came from a [native Mac test player](../Tools/check_mac_window.py). The player resized from 1280 × 720 to 960 × 540 and restored the initial size on both timeout and cancellation. The player saved 1024 × 576 with Light foot traffic, 74°, 2 m focus and f/2.8 and loaded those settings after restart. Check borderless mode, scaling, focus loss, switching monitors and Windows behaviour on target hardware.
- The 0.5.8 [native player](Postcards.md#verification) printed four different postcards and read them after restart. The menu test covered ten languages. The red, yellow and teal route stripes matched the PNGs. Confirm actual keyboard and controller use, opening the folder and removing files on both platforms.
- The 0.5.7 build stripped the depth-of-field shader. Discard its timing comparison. The new [camera checks](Focus.md#desktop-builds) cover the packaged variants and a rendered Mac image at fixed camera settings.
- Eleven [arrival cases](../Assets/Tests/EditMode/GroupArrivalTests.cs) check that delayed passengers on consecutive legs of one train keep their seat and remain visible. Repeat on real Steam connections, including turnbacks and the Yamanote loop.
- The separate [Mac frame sample](Otemachi.md#sample-frame-intervals) covered 1,920 intervals across four moving views and four presets. At Ultra the 95th percentile was 7.98 ms on the red platform, 6.79 ms in the Chiyoda passage, 3.69 ms at the red train window and 3.31 ms in the rain on the Yamanote Line. The player was hidden at 1280 × 720 while other builds ran. Profile visible windows on target machines before recommending hardware.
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
- The Steam game, Steam demo and Playtest used separate synthetic IDs in isolated directories. Both desktop players for each edition built with zero errors and zero warnings. The packaging tool checked startup scenes, assemblies and streamed textures. It checked the layout and format of [19 native Windows files](SteamDeployment.md#windows-x64-native-files) per edition. It compared ZIP entries to depot files, including digests and executable bits. Automated tests rejected candidates that diverged from the reviewed preview. The tool checked the source fingerprint and fresh test reports before creating a Windows preview for each edition. No SteamCMD calls, uploads, publisher account changes or real billing occurred. These test builds are excluded from the playable packages.
- The revenue, pair observation, demo study and subscription pages passed offline browser scenarios at 320, 375, 860 and 1280 pixels. Review the [refund mix and final-term calculations](Commercial.md#what-demand-must-support) using actual costs before deciding on a price. The subscription simulation keeps a cancelled payment pending until the result is known and tracks renewal separately from a charge reversal.
- The local tools passed **67 packaging tests, 13 pair sample checks, 11 capacity tests, 9 loopback relay tests, 12 missed-connection checks, 6 installer checks, 5 floor image checks and 22 Windows QA tool tests**. The revenue, study, readiness and entitlement suites also passed. The [Steam checklist](SteamReadiness.md) starts with 19 checks for a Playtest and adds six for the paid game. Each product needs its own test record. The entitlement tool simulates an agreement lifecycle. Its offline browser rehearsal passed on Chromium at four widths from 320 to 1280 pixels. The model tests include 9,000 simulated transitions. The separate playtest study also passed its local import, metric, isolation and browser checks at the same four widths. It starts empty. A release would require an actual supported, authorized service and further testing.

## Independent commercial reviews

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

## Decisions and actions for the account holder

1. **Set the commercial boundary.** Confirm the publisher, rights to each asset and territory, title clearance, support address and a realistic development and marketing budget. Decide whether a complete purchase with no recurring fee is sustainable. Replace the example costs and platform share with actual terms. Do not market an exact historical replica. The [station evidence](Otemachi.md) distinguishes measured sections and estimates.
2. **Register the product.** Complete [Steam Direct](https://partner.steamgames.com/steamdirect) with the legal account holder, including agreements, payment, bank, tax and identity checks. Reserve the main App ID and platform depots, then the associated [demo](https://partner.steamgames.com/doc/store/application/demos) and [Steam Playtest](https://partner.steamgames.com/doc/features/playtest) if used. Only the numeric IDs are needed to prepare the builds. Keep credentials, codes, signing keys and tax paperwork out of the repository and chat.
3. **Authorize skilled review.** Arrange native-language QA, a period reference review, platform tests and consenting multiplayer testers. Review a privacy and moderation notice for voice, text, Steam identities, local blocks and saves. Assign someone to receive reports and handle abuse and refunds. Set an incident response time and retention policy before opening public lobbies. Do not request private chat or voice recordings by default.
4. **Prepare distribution.** Supply the publisher’s signing identities through the secure build environment. Sign and notarize the Mac build, verify Windows publisher identity, configure Cloud quotas, launch paths and package access. Review the [store copy and content survey draft](StorePage.md), disclose applicable pre-generated AI content, check artwork and approve only tested platforms, languages and features.
5. **Test demand before setting a paid date.** Run [a private trial](SteamPlaytest.md) with pairs of friends using the same Playtest. Record early exits, failed joins and returns after a week. Approve the demo and Coming Soon page, recruit testers, observe real starts, completed walks, session length and repeat visits, and test the proposed prices. Include people who stop early. No analytics service is installed. Use voluntary testing and authorized Steamworks reports. Hold the release if expected orders cannot cover the agreed budget.
6. **Control publication.** Review a private Steam beta, clean installs, updates and rollback first. Approve regional prices, reports, support coverage, and final release copy. Submit store presence and game build for [Valve review](https://partner.steamgames.com/doc/store/review_process). Observe the earliest date on your Steamworks dashboard, then authorize the [release](https://partner.steamgames.com/doc/store/releasing) yourself. Keep funds available for refunds and support.

## Required acceptance checks before advertising multiplayer

| Session | Test to record with build ID, devices, networks and result |
| --- | --- |
| Two separate Steam accounts | Launch from a clean library, accept and decline invites from running and closed games, discover only compatible public groups, verify private rooms stay hidden. |
| Shared ticket | Compare the starting station and directions on both screens. Change both appearances and confirm they persist across the gates. Join at the origin by choice, let one passenger miss a train and recover, then finish separately. Reopen each account to verify its own stamps. |
| Companion | Pair in each direction. Decline, let a request expire, mute, block, disable text, stop sharing, then change hosts. Confirm each marker vanishes for both. Check the warning before moving during an active ticket. |
| Shared train | Board, sit, open and fold the pocket guide while the other passenger watches, then wave and stand. Challenge one seat, join a moving train and meet again from another line. Compare doors at both ends of a long leg, both directions of a loop, and different Ōtemachi entrances. |
| Real networks | Follow the [silent relay check](Voice.md#verify-the-steam-route-with-sound-off) on both machines at join and after host transfer. Test cross-platform joins, latency, interrupted connection, sleep, host exit, ownership change, reconnect and safe return to offline play. |
| Transfer of control | Select a guest through Manage, confirm the old host can stay, then force an exit during a moving ride. Verify new owner readiness, seats, exclusion history, mutes, invitation privacy and camera continuity. Repeat with a removed or blocked owner and a second loss. |
| Full room | Exercise 4, 8 and 16 active people. Check the 17th is refused gracefully. Record frame times, peak memory and host bandwidth during a long trip and several line changes. |
| Privacy and moderation | Confirm voice is off at entry. Test opt-in and focus loss on separate authorized audio hardware. Verify proximity boundaries, overlay, chat-off, mute, bilateral blocks, removal, unblock after a host block, and account switching. Confirm stale identity filters cannot apply to a new guest. |
| Saves and recovery | Verify Cloud and local saves with two devices, different accounts, network loss, incompatible builds and offline starts. Confirm demo saves remain separate. |
| Solo fallback | Confirm no Steam, no internet, disabled Cloud or unavailable lobbies never prevent a complete offline journey. |

Treat repeatable crashes, privacy failures, lost progress or inability to finish a route as release blockers. Review complaints about sameness, realism and navigation before committing more content spend. Until the checks pass, keep online claims conditional.
