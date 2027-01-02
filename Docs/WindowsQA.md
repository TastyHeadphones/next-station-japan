# Verify a local Windows player on another PC

Use a trusted **local full QA** or **offline demo** build. This check needs Python 3.9 or newer on both machines and a Windows x64 PC with a Direct3D GPU for the rides. The tester needs no Unity project, Steam account, network connection or Python packages.

The current paired kit checks three rides in the full game and two in the demo. The runner checks the full player assembly for the solo launch option. Older full players without that option still take two rides, including earlier 0.10.30 builds. Keep the original runner scripts for the [review of the returned reports](#review-the-returned-reports).

Keep the [separate Steam staging rehearsal](SteamPlaytest.md) out of the kits. Its placeholder IDs cannot establish that a Windows player runs or that a Steam account has access. The offline rides do not test [group compatibility](InstallRehearsal.md#check-group-compatibility).

| File | Mode | What a pass establishes |
| --- | --- | --- |
| Builder’s `Verification/WindowsPackage.json` | `package-only` | The local archive passed file checks. Confirm the version and `kitExported: true` before sending a kit. |
| Tester’s `WindowsQA.json` | `windows-play` | The Windows runner observed every required clean exit and the expected saved progress. Only this mode can report `windowsGameplayVerified: true`. |
| Builder’s `WindowsReview.json` | `windows-review` | The returned report matches the builder’s original package and passes the ride checks. The reviewer leaves the game closed. |

Check `passed: true` and `stage: complete` for each file. Try reviewing each package-only report as a negative control. The reviewer must reject both. A successful export alone leaves Windows gameplay unverified.

Earlier `Verification/WindowsPackage.json` reports are under `Builds/MitaTest` and `Builds/MitaDemo` for 0.8.6, `Builds/TailorTest` and `Builds/TailorDemo` for 0.8.5 and `Builds/GazeTest` and `Builds/GazeDemo` for 0.8.4. Both 0.8.3 Mac archive checks under `Builds/VistaTest` and `Builds/VistaDemo` passed and exported kits. The earlier 0.8.2 checks under `Builds/LumenTest` and `Builds/LumenDemo` also passed and exported both kits.

## Send both editions together

For one tester on one Windows PC, make a single ZIP from the original local build. Run from the trusted checkout and retain it for the return review.

```sh
run=Builds/Traffic.Jl2nCg5n/Players
python3 -B Tools/windows_kit.py --full "$run/Test" --demo "$run/Demo" --out Builds/WindowsQA.zip
```

For unrenamed local builds use `--full Builds/Trial/Test --demo Builds/Trial/Demo`. The exporter looks for `LocalBuild.json` under the full build’s `Verification/` directory or alongside the two build directories. Use `--record PATH` if you archived it elsewhere. The tool rechecks both Windows ZIPs against that shared build and each original `Verification/WindowsPackage.json`. It includes only the two ZIPs, separate manifests, three scripts from the trusted checkout, a checksum list and instructions. Keep the individual kits intact.

Keep the source snapshot with the build. The paired exporter and report review check the three scripts against `windowsRunnerSha256` in `LocalBuild.json` and the two shared runners against both package reports. A change to any script requires a fresh build record. For earlier kits without these pins use their original trusted checkout for review. Never copy new hashes into old evidence. The checks detect drift and depend on a trusted source and build record.

Give the tester the **outer ZIP SHA-256** printed by the exporter over a separate trusted channel. On Windows, open PowerShell and run the first command. Stop if the hash differs. Extract the ZIP to a **new** directory, open PowerShell there and run the second command.

```powershell
Get-FileHash .\WindowsQA.zip -Algorithm SHA256 | Format-List Hash
py -3 -B .\Tools\windows_kit.py --play
```

Use **one fresh standard Windows login** for all rides. Leave the inner ZIPs closed. The runner checks the files and both guest profiles before opening the full game. Follow [steps 3–5](#ride-on-windows), then repeat steps 3–4 in the demo. Both games save real progress. If a check stops, preserve the files and console message. Retry with a fresh login and extraction.

Return **Full-WindowsQA.json** and **Demo-WindowsQA.json** together from one run. The publisher should save both unchanged under `Builds/Returned` and use the trusted checkout that exported the kit.

```sh
run=Builds/Traffic.Jl2nCg5n/Players
python3 -B Tools/windows_kit.py --full "$run/Test" --demo "$run/Demo" \
  --review Builds/Returned --out Builds/WindowsPairReview.json
```

The review checks both original packages, their Unity versions, the exported script and package hashes, and every required ride. Both reports must share a random session ID and Windows build number. The full game must finish before the demo starts. A fresh ID is generated per invocation without reading a machine identifier. This catches accidental mixing. Unsigned reports cannot authenticate a machine or tester. The review runs no player and records the hashes of the original reports. Retain both reports and the review.

Older kits and single-edition runs can still use the [individual review commands](#review-the-returned-reports) from their own checkout. They cannot establish a paired run.

### Check the view from the Yamanote train

For the [rail and road build](Launch.md#rail-and-road-build), give the tester [RideView.html](../Tools/RideView.html) alongside the original ZIP. Leave the ZIP intact. Read the form before the third full game ride. At normal speed, watch the sliding doors, traffic, rails and street movement on arrival. Finish both editions. If a ride fails, keep the failure report and describe what happened separately.

Open the form locally in Edge or Chrome and choose the original `Full-WindowsQA.json`. Mark anything you missed, even if the game recorded all the stamps. For a defect include the side of the train and where it happened. Save once and return `RideView.json` with both original reports. No data is sent by the form.

On the development Mac place the three files together in `Builds/Returned`. Run this from the checkout containing the observation tool and the same three Windows scripts as the build.

```sh
run=Builds/Traffic.Jl2nCg5n/Players
python3 -B Tools/ride_view.py --full "$run/Test" --demo "$run/Demo" \
  --review Builds/Returned --out Builds/RideViewReview.json
```

This repeats the paired review and matches the observation to the exact bytes of the full report. Exit code 0 means the observer confirmed all five items. Code 1 flags a defect or a missed check. Read the original notes and repeat the affected ride with a fresh test login. Code 2 means the review failed to run or the evidence was invalid. A valid paired run alone cannot establish visual quality.

## Prepare the kit

Use the separate kits below if the two editions need different testers. The [stamp copy check](#copy-demo-stamps-by-hand) still requires both players on the same Windows login.

To prepare fresh kits from the [local packages](SteamDeployment.md), run these commands from the repository root. The example uses separate output paths so the original kits and reports stay intact. Choose a fresh kit directory and a fresh JSON filename for every run.

```sh
python3 -B Tools/check_windows.py --packages Builds/ReliefTest/Packages --kit Builds/WindowsQA-01030 --report Builds/WindowsPackage-01030.json
python3 -B Tools/check_windows.py --packages Builds/ReliefDemo/Packages --kit Builds/WindowsDemoQA-01030 --report Builds/WindowsDemoPackage-01030.json
```

The first command prepares the 0.10.30 full build and the second prepares the demo. Keep the kits separate. Each command leaves both players closed. It matches the Windows ZIP and extracted files against the manifest, checks the silent launcher, rejects unexpected paths, links and Steam editions, and verifies the native x64 binaries, engine, game version, assemblies, resources, fonts and edition. Windows package checks also reject reserved device names, names ending with a space or period, file and folder collisions, and paths that differ only in case. The kit holds the original Windows ZIP, manifest, two Python scripts and **Start here.txt**. Omit `--kit` to verify a package without exporting it.

The checker also inspects the managed code in the player. It rejects truncated gameplay assemblies even if the ZIP matches a regenerated manifest. It checks the packaged journey guide’s edition, version and key instructions, the silent switch in both editions and the offline switch in the full game. The demo is offline by design.

Copy the kit to the test PC through a trusted channel. Keep the builder’s JSON and the exact source revision used for export. Give the tester the `zipSha256` and both `runnerSha256` values separately. The ZIP digest covers the player archive only.

## Ride on Windows

1. Use a disposable, standard Windows test user or a clean VM snapshot with GPU support. Close any running copies of the game. The checker reads the game’s registry branch without write access. **The game saves real offline progress.** Existing journeys, Tokyo journal entries, newer journal slots or Shiosai stamps stop the check before launch. A passenger can collect an Asanagi stamp without ever boarding, so a zero journey count alone is insufficient. Use a fresh profile for retries. The demo and full game have separate guest progress.
2. Open PowerShell in the copied folder. Compare the ZIP digest in **Start here.txt** with the builder’s digest. Run the following command and compare each script hash with the builder’s matching `runnerSha256` entry, ignoring letter case. Stop if either differs.

   ```powershell
   Get-FileHash .\Tools\check_windows.py, .\Tools\steam_release.py | Format-List Path,Hash
   ```

   Run the play command in **Start here.txt**. The following shows its form. Replace the quoted placeholder before use.

   ```powershell
   py -3 -B .\Tools\check_windows.py --packages . --play --sha256 "PUBLISHER_WINDOWS_ZIP_SHA256" --report WindowsQA.json
   ```
3. Press **Enter** at the title. Take the red Marunouchi train from Ōtemachi to Tokyo. **E** boards when the doors are open. **F** advances to departure and then approach. Press **E** to get off at the next stop. If the train left before boarding, **F** brings up the next one. Press **Esc → Main menu → Quit**.
4. The same installed player opens again. Choose **Travel journal**, check the Marunouchi stamp, then select the blue Tōzai line. Ride from Ōtemachi to Nihombashi and get off. Quit the same way. Each run has a five-minute limit. The checker terminates its child on timeout or interruption.
5. In full builds with the solo shortcut, wait for a third launch. Select **Harajuku → Shibuya** (JY) at the title. Board at Harajuku. Watch the road through the sliding doors at normal speed into Shibuya. Note any street jump, missing car, flickering rail or stall and where you saw it. Alight at Shibuya and quit. The checks confirm the Yamanote stamp and saved count. Only an observer can verify the view, the shortcut used and the exact stops.

The full solo runs add `-nsj-solo`. All runs launch the executable directly with `-noaudio -nsj-offline` and request a 1280 × 720 window. The tool never changes system sound controls, simulates input or uploads results. The silent batch launcher is checked as data. The temporary installation and player logs are removed at the end.

For the [stamp copy check](#copy-demo-stamps-by-hand), complete the timed rides in both editions under one fresh Windows login. Leave **Copy demo stamps** and the Shiosai stamp desks alone during those runs. Then complete ticket 02 in the demo only and check its preview before copying.

## Check ticket 02 by hand after the timed rides

Wait until **WindowsQA.json** records a successful run. The timed rides require exact stamp counts. For this separate check, extract the entire verified ZIP to a fresh folder and run `Windows\Start-silent.cmd`. This opens the same edition with audio and Steam disabled. Use the same disposable Windows profile. The extra journey changes its saves.

1. From the title press **K**, choose **02 Hibiya** and select **Start journey**. If you plan to test copying stamps, do this in the demo only and leave ticket 01 for a separate profile. Board the red Marunouchi train toward Ikebukuro at Tokyo and get off at Ōtemachi.
2. On foot, hold **N** or **D-pad Down**. Find the red position marker, your floor and the dotted path to Chiyoda track **5**. Release to return to the station. Walk up into B1 and check **No time limit**. Reopen the map and compare the position and direction with the signs. From the B1 junction face the Ōtemachi Building passage. Check that the arrow leads straight ahead and the small triangle stays on the position marker. The timetable should keep running.
3. At the green Chiyoda island, walk toward track **6** without boarding. Look for **Wrong direction**. The map should still point to **5**. Cross the island to track 5 and confirm the warning clears. Wait there long enough to see a train leave. Check for **Train leaving**, **Wait for next train** and **Next train arriving**, in that order. Look for dark side lamps on the moving train, then red lamps alongside the open doors. Check that **Board train** disappears at the closing warning and stays hidden while the next train approaches. Move beside an open doorway on track 5. Confirm that both the ticket and the action key now allow boarding toward Yoyogi-uehara.
4. Stand near a door at Nijūbashimae. With doors open, check **Stay on the train**, one stop remaining and a decreasing departure countdown. There should be no instruction to get off. Stay aboard without pressing **E** or skipping time. After departure the timer should change to arrival at Hibiya. Get off there and check the ticket 02 stamp.
5. Let the receipt fade at Hibiya. Check **Replay 02 using station signs** and **View tickets**. At an open door, **E** or **A** should leave you on the platform. Check **Space** or **RT** is labelled for free roam. Use **K** or **D-pad ↑** to browse another ticket, then back out without starting it.
6. Press **L** or click the right stick (**R3**). Confirm ticket **02** restarts at Tokyo, even after browsing another ticket. At Ōtemachi the walking arrow and distance should be hidden. Check the track number and destination. Hold **N** or **D-pad Down** to see the map. Release the map, then press **L** or **R3** during the transfer for **Show arrows**. The arrow and distance should return without moving you. Finish at Hibiya and check the stamp count stays the same.

Record each outcome separately with the edition, ZIP digest, language, screen size and input device. Note clipped labels, an unreadable map, missing warnings or conflicting prompts. The checker does not observe these steps.

## Check the returning title card

Use a separate fresh profile in each edition. Keep this test away from the timed rides and stamp copy checks.

1. At the title, press **K**. Check ticket **01**, then **Esc**. Open the same ticket from the **View ticket** card, start the journey and travel from Nihombashi via Ōtemachi to Tokyo. With only 01 stamped, the **arrival platform** should suggest **02 Hibiya** in both editions. Try replaying 01 without arrows. Boarding cues and train times should still work.
2. Return to the main menu, quit and restart the same edition. Check the **title** suggestion against the table. Only 01 should be stamped.

| Edition | Ticket card | Transfer |
| --- | --- | --- |
| Full | **13** · Ōtemachi → Tokyo → Shimbashi | M track 1 → JO track 1. Pass the shop windows and go downstairs. |
| Demo | **02** · Tokyo → Ōtemachi → Hibiya | M track 2 → C track 5. Follow the green rings through B1. |

Try the card, **K** and **Transfer tickets** separately. Each should open that ticket for review. Back out with **Esc** or **B**. Check the title still offers the same ride. A review must never start a trip or change the journal. At the title, **Enter** should still begin free roam.

On the title, look for **New interchange** only on 13. Its change at Tokyo is new to this journal. The change on 02 returns to Ōtemachi. Open the ticket and read it before starting. Each coloured segment should show the number of stops. Look for a separate track label beside the service name. Ticket **01** has one stop on each leg and no numbered boarding track at Nihombashi.

* **13** starts back at Ōtemachi. The note should explain that 01 ended at Tokyo and 13 changes trains there. Ride one stop toward Ogikubo, then one stop on JO toward Kurihama. Get off at Shimbashi.
* **02** starts at Tokyo. Ride one stop toward Ikebukuro. The green rings through B1 should lead to track 5 for Yoyogi-uehara. Ride two stops to Hibiya.

On Mac, `Tools/check_platforms.py --first-trip` and `--demo-first-trip` each require **40 distinct 1920 × 1080 images** for 0.10.30. In each edition’s `FirstTrip/` folder, inspect four views in each of ten languages. Compare `en.png`, `Ticket01.png`, `en-return.png` and either `Ticket13.png` or `Ticket02.png`. Other ticket filenames include the language, such as `Ticket13-ja.png`. Check for clipped directions or confusion between tracks and stops at 1280 × 720 on Windows. The probe tests **K** and **Esc** against an in-memory stamp. Only restarting with a real save tests persistence. For comparison, each edition has 40 views in `Builds/GlanceTest/FirstTrip/` and `Builds/GlanceDemo/FirstTrip/` from 0.10.28 and in `Builds/DrapeTest/FirstTrip/` and `Builds/DrapeDemo/FirstTrip/` from 0.10.27. The 0.10.26 references in `Builds/ContourTest/FirstTrip/` and `Builds/ContourDemo/FirstTrip/` have 22 images each, with ticket interiors in English only.

## Check the demo preview

In the offline demo, the two timed rides earn service stamps only. Confirm **Full game preview** is absent before earning a transfer ticket stamp and while ticket 02 is active.

1. After completing ticket 02, reopen **Transfer tickets** with **K**. Note the stamp count. Select **Full game preview** or press **P**.
2. Turn the pages with the on-screen arrows, left and right arrow keys or controller shoulder buttons. The three photos follow the yellow local at Suidōbashi, the crossing from track 3 to 4 at Ochanomizu and the orange rapid to Kanda.
3. Check page four, **Change trains on foot**. Side A shows 02 in both editions and 09, 11, 13 and 15 in the full game. Choose **Turn to side B**. Match 01, 10, 12, 14 and 16 to the same five stations. Check that only 01 on [side B](TransferReturn.png) is playable in the demo and the button now reads **Turn to side A**. Try reversing the guide with **F** and controller **X**. Check that turning to a photo and back resets the guide to side A. Wrap around in both directions.
4. On side A, press the gold key **2** to enlarge [ticket 09](ShinjukuTicket.png). Look for the change from track 2 to 5 at Shinjuku. Press **Esc**, turn the guide over and press **3** to open [ticket 12](OchanomizuTicket.png). Check that the change at Ōchanomizu is from track 2 to 1. The two-digit number at the right identifies the ticket. It is independent of the shortcut at the left.
5. With the mouse, point at the stamp and then the ticket number in the same row. The highlight should follow the entire row. Click to enlarge it. Test both edges of the first and last rows near the header and flip controls. **Esc** should return to the same side.
6. From page one and from side B of page four, choose **What’s included?**, press **D** or use the top controller face button (**Y**). The offline demo offers four Tokyo services and eight tickets. The full game adds eight tickets and has 12 subway and 17 other rail services. Check that both editions include Shiosai. Follow the ticket 11 diagram from Suidōbashi on the yellow local to Ochanomizu. Cross from track 3 to 4 on the same island, take the orange rapid to **Kanda** and check **Get off for stamp**. Verify the same-login stamp copy instructions and the warning that the offline guest save is shared and never syncs.
7. While viewing the details, try **F** and an arrow key. **Back to preview**, **Esc** or controller **B** should return to the same page and side, including side B. Check the distinction between riding through Tokyo Station and changing there on foot. Go back again and confirm the same ticket is selected, the count is unchanged and only eight tickets are playable. Viewing the bridge stamp should never earn it. In the full build, ticket 11 should be playable and the demo preview button absent.

### Try all four rows on the arrival platform

In the demo, let the ticket receipt fade. Stay on the platform. Press **P** or **RB** for **Full game preview**. The arrival leaflet has four rows. The ticket book has five because it also includes Ōtemachi.

| Arrival key | Change trains at | Printed ticket | Mac reference in `Builds/ReliefDemo/Onward/` |
| --- | --- | --- | --- |
| **1** | Shinjuku | 09 | `en-transfer1.png` |
| **2** | Ochanomizu | 11 | `en-example.png` |
| **3** | Tokyo | 13 | `en-transfer3.png` |
| **4** | Akasaka-mitsuke | 15 | `en-transfer4.png` |

1. Open with **RB**. Compare `en-guide.png`. Look for **↑ ↓ Station** with no highlighted row, green **A** or ticket number in the header. The bottom actions should read **B Return to game** and **Y View example · Ticket 11**. Check the route and buttons fit at 1280 × 720.
2. Press **A** once. Shinjuku should highlight without opening. Expect **A View ticket** and **No. 09** beside **↑ ↓ Station** as in `en-preview.png`. Press **A** again to open 09. Check **B Back to preview** returns to the highlighted row.
3. **Y** jumps to 11. Press **B** and then D-pad Down. Expect Tokyo and **No. 13**. Open with **A**, return with **B** and repeat Down through 15, 09 and 11. Compare the number in the header with each print. Check that focus survives closing each print and wraps in both directions. Press **B** from the list to return to the platform.
4. Open with **P** and tap **Enter**. Stay on the leaflet. Check **1–4 View ticket** against `en-keyboard.png`. Try each key above, returning with **Esc** between rows. Test the stamp and the far end of a row with the mouse. Both should highlight and open the same ticket. Clicking the **1–4 View ticket** header opens 09.
5. **P** on the leaflet also opens 11. Check that the orange rapid leaves from the same island without climbing the footbridge and that the stamp is at Kanda. Press **Esc** for **Back to preview**, then **Esc** for **Return to game**. Confirm the same platform, selected ticket and stamps. No print should start a full-game ride or add a stamp.

The 0.10.30 Mac probe (`Tools/check_platforms.py --demo-onward`) expects 112 views, ten per language plus twelve walker views. For comparison, the `Onward/` folders in `Builds/GlanceDemo` (0.10.28), `Builds/DrapeDemo` (0.10.27), `Builds/ContourDemo` (0.10.26) and `Builds/TressDemo` (0.10.25) each contain 112 stills. The 102 in `Builds/PaceDemo/Onward` from 0.10.24 omit the unselected guide. The 62 in `Builds/RootsDemo/Onward` are from 0.10.23. The probe uses virtual input. Repeat both guides on real Windows hardware.

### Repeat with a physical controller

Use a controller that the game recognizes. Record the model, input mode and whether any external remapping is active. Test direct commands before moving the pointer.

1. In the demo ticket book, open the first photograph with **P**. Connecting an idle controller should leave **Esc** and **D** visible. Tap **LB** once to reach side A. Check that **LB**, **RB**, **B** and **Y** appear and stay visible on release. The five gold keys give way to a single highlighted row with a green **A**. The header here reads **A Enlarge row** and the exit reads **B Back**. Press **X** for side B.
2. Use the D-pad or either stick to move down twice. Press **A** on the highlighted third row. Expect ticket **12**, flanked by **10** and **14**. Use **RB** to reach 14, 16 and then 01. Press **LB** to wrap back to 16. The guide must stay on side B. Check the ticket number and interchange against the arrows at every step.
3. Press **←** to reach 14 and restore keyboard hints. Press **Esc** and check that gold **1–5** are back. Move the stick, then move the mouse. The active prompts should follow each change. Move a stick again and disconnect the controller. The keyboard prompts should return. Reconnect for the final check. None of these changes should start a journey.
4. With the controller, open a row again. **B** returns to side B. **Y** opens details. Try both shoulder buttons while reading details. **B** should still return to side B. Go back once more and check the original selection and stamp count.

Check legibility in each advertised language on Windows and record untested combinations. Compare the [four controller references](Ochanomizu.md#verification-on-mac) from 0.8.8 in `Builds/CursorTest/Cards/`. The Mac probe uses a virtual device. It cannot confirm Windows controller behavior.

For 0.8.6, see `Builds/MitaTest/Cards/`, including `en-Transfers.png`, `en-Alternates.png`, `en-Enlarged.png` and `ja-Enlarged.png`. Use `Builds/TailorTest/Cards/` for 0.8.5 before the row key labels, `Builds/GazeTest/Cards/` for 0.8.4 and `Builds/VistaTest/Cards/` for 0.8.3. The 0.7.6 reference in `Builds/DetailTest/Cards/` has the previous fourth photo. Neither the preview nor screenshots can verify the [two-person Steam trial](SteamPlaytest.md#try-sitting-together).

## Copy demo stamps by hand

Use the same disposable OS account throughout. Extract the two verified ZIPs into separate folders and open one player at a time with `Windows\Start-silent.cmd`. On Mac use `macOS/Start-silent.command`. The steps assume M, T and JY in the full game, M and T in the demo, and ticket 02 in the demo only. On Mac or an older full build, earn any missing service stamps manually.

1. In the demo, choose **Other journeys → Start journey**. At Asanagi, buy a day pass, enter the gate and use **E** at the red 印 desk. Pause to check Shiosai stamp **01**. Quit without boarding.
2. In the full game, choose **Travel journal → Copy demo stamps** at the title or press **I** in the journal. Look for **Select stamps to copy** and **Offline guest · This computer only**. Verify the warning explains that everyone using this computer login shares the guest save and it never syncs. Expect three **unchecked** choices for Chiyoda **C**, ticket **02** and Shiosai **01**. **M** and **T** should be absent because the full journal already has them. Check **3/29 → 3/29** under **Tokyo rail services**. Press **Enter**. Expect **Select at least one stamp** and no change to either journal.
3. Press **Tab**. Expect an outline around **C** with no check. Press **Space** to select it and check **3/29 → 4/29**. Move to the next stamp and back with **Tab** and **Shift+Tab**. Choose **Cancel** or press **Esc**. Reopen the list. All three boxes must be empty again.
4. Click ticket **02** and Shiosai **01**. Expect **3/29 → 3/29**. Choose **Copy stamps** or press **Enter/Return**. Expect **Stamps copied** and two additions. Reopen the offer. Even the last stamp **C** must start unchecked. If available, use the controller pointer and **A** to check **C**, then select **Copy stamps**.
5. Restart the full game. Confirm **M**, **T**, **JY**, **C** and ticket **02** are present and there is no repeat offer. Start Shiosai and pause. Check **01** is stamped and **Journey complete** is still **3**. Reopen the demo and confirm all its marks remain.
6. Earn an additional mark in the demo, such as **Ōtemachi on foot** or the [paper ticket](Otemachi.md#reproduce-the-trip). Close the demo, reopen the full game and confirm only the new mark is offered, still unchecked. Repeat with a separate clean OS login and check that no other user's stamps appear.

Record the results separately from the timed runs. If the [review closes unexpectedly](DemoStamps.md#if-the-review-closes), check the recipient and remaining choices again. The [Steam account and Cloud checks](Cloud.md#copying-local-demo-stamps) need an authorized private branch.

## Watch a doorway at Ōtemachi

After the timed rides and stamp checks, launch each edition silently. Set **Graphics → Station crowds → Busy**. Start at Ōtemachi and find a passenger waiting beside a door near the stairs. Stand a few metres back at an angle with both shoes and the gap visible. Watch a full stop without skipping time. If you arrive late, wait for the next train.

* Watch the person stepping out first. One shoe should settle inside the car while the other clears the gap. Look for a glance down, a soft landing on the platform and a smooth turn toward the stairs. Watch for sliding, floating or a toe passing through the sill.
* Follow the waiting passenger in. Expect smaller arm swings in the queue, then a longer reach across the gap. The passenger should clear the door before turning in the aisle.
* Repeat on each of the four lines. Record the edition, line, track, graphics preset and any visible jump. These checks cover background commuters. Check the [player’s own crossing](SteamDeployment.md#check-boarding-in-both-editions) separately.

## Check the hands when standing up

In each edition, use the silent launcher after the save checks. Set **Camera sway** to **100%**, board a Chiyoda train at Ōtemachi and press **Tab** for third person. Stand beside a free bench away from the doors. Frame the knees from the side, press **E** at **Take a seat**, then **E** at **Stand up**. Keep the movement keys released.

* Watch for each palm to settle on the thigh. As the chest moves forward, both hands should follow the knees and lift clear in sequence. Look for fingers disappearing into the trousers, a hovering hand or a dark mark left after release.
* Repeat on the other side. Press **G** just before standing. The waving hand should remain free while the other hand braces.
* For comparison, check frames 44–48 and 119–123 in `SeatTurn/SeatTurn.mp4` under `Builds/DrapeTest`, `Builds/GlanceTest`, `Builds/BalanceTest` and `Builds/ReliefTest`. The earlier Mac clip in `Builds/TressTest` shows the hands sinking into the trousers at frame 44. These fixed camera views do not verify Windows rendering.

## Watch the scarf while turning

In **Settings → My passenger**, select appearance **02** or **05**. Choose **Walk** and rotate the preview with **Q** or **E** to see the front and side. The knot should stay at the collar while the longer end swings farther than the short end. Check the border at the folded corners for cracks, flicker or a gap in the shadow. Compare appearance **01**. Its tie knot and tucked tip should stay in place.

On a platform, watch a commuter wearing a scarf through a turn and a stop. Look for the ends to settle without cutting through the jacket. Apply **02** or **05** to your own passenger and repeat the [bench check](#check-the-hands-when-standing-up) with the collar in view. Record the camera angle and graphics preset for any clipping.

## Inspect the hand straps in both editions

After the timed rides and stamp checks, use the silent launcher and watch a standing commuter holding a strap during a Mita departure and a Chiyoda approach. Check that the hand follows the ring as it swings and that the wrist and elbow move smoothly. Record the graphics preset, carriage, framerate and any visible gaps or clipping. Compare `Departure.jpg` and `Approach.jpg` under `Builds/ThresholdTest/Straps/` once captured. Earlier references use the same filenames under `Builds/MitaTest/Straps/` for 0.8.6, `Builds/TailorTest/Straps/` for 0.8.5, `Builds/GazeTest` for 0.8.4, `Builds/VistaTest` for 0.8.3, `Builds/LumenTest` for 0.8.2 and `Builds/GripTest` for 0.8.1. Check the renderer and quality in each `Straps/report.json`. Windows rendering needs its own check.

In both editions, walk slowly toward and away from a stationary commuter on the Ōtemachi platform. Check the face, glasses and hair as you move out past eight metres and back within 6.5 metres. Pause between those distances and take a small step in each direction. The head should keep the same appearance without flickering between detail levels. Repeat beside a seated passenger in a carriage.

Repeat the 0.8.5 tailoring check. Watch the lower edge of a coat as a commuter walks past, then inspect a seated rider from the side. Check for the bench showing through the coat, a moving hem cutting into a thigh or a sleeve disappearing into the torso. Record the camera angle and movement that reproduce any defect.

## Walk the four Ōtemachi platforms in both editions

After the stamp checks, use the silent launcher and start **Ōtemachi on foot**. Open the [numbered guide](StationWalk/index.html) from a local checkout for reference. Take the stairs from Marunouchi track 1 up to B1, descend to Tōzai track 3 on B3, return up the same stairs and continue west to Chiyoda. Finish at the Mita island on B2. Record any blocked passage, sudden change in position or disagreement between the signs and map.

Press **Tab** for third person. On a Marunouchi stair and in the Tōzai underpass, walk up and down, stop midway, then take a step back. Watch the planted shoe, rising toe and weight shift onto the next tread. Record sliding, clipping, sudden knee snaps or a jump at the landing. Compare the [stair reference](Motion.md#the-stairs-at-ōtemachi).

Check the stairs and both edges of the Mita island. The island has measured 9 m by 165 m in the game since 0.8.6, down from 9.5 m by 170 m. Try approaching the platform end, moving around the columns and walking back toward a doorway. Compare the floor with reflections on High and Off. On the Tōzai platform, compare the [track 4 boarding sequence](TozaiWalk.md) separately. These checks change progress and must stay outside the timed rides.

## Inspect outdoor platforms in the full game

Use the silent launcher after the timed rides. Start ticket 11 and look down while walking along the platform at Suidōbashi. At Ochanomizu, climb the footbridge stairs and turn slowly on the landing. Check the surfaces for flickering treads, bright mirror images and missing safety strips. Return to the original island and ride the rapid to Kanda. Compare the outdoor paving there with the underground Ginza platform at Kanda using the route selector. Record the graphics preset and any artifacts. These are manual graphics checks.

## Review the returned reports

Have the tester return each original report over a trusted channel. Keep them separate. The examples use **WindowsQA.json** in the corresponding `Verification/` directory. For paired kits substitute **Full-WindowsQA.json** and **Demo-WindowsQA.json** in the respective `--review` arguments. Run these commands from the trusted checkout against the builder’s retained packages. The review runs on macOS or Windows without launching the player or accessing the registry.

```sh
python3 -B Tools/check_windows.py --packages Builds/ReliefTest/Packages --review Builds/ReliefTest/Verification/WindowsQA.json --report Builds/ReliefTest/Verification/WindowsReview.json
python3 -B Tools/check_windows.py --packages Builds/ReliefDemo/Packages --review Builds/ReliefDemo/Verification/WindowsQA.json --report Builds/ReliefDemo/Verification/WindowsReview.json
```

Require exit code 0 for each command. Review extracts and verifies the Windows ZIP again, then compares the archive name, edition, version, Unity engine and SHA-256 digests of the ZIP, manifest and gameplay assembly. It checks the original run’s mode, completion, UTC time order, Windows build, silent offline flags and both ride records. It rejects package checks, earlier review summaries and evidence from different ZIPs, including repacks with the same version. For a retry, keep the originals and choose fresh filenames.

From 0.10.19 onward, review requires both script hashes in `runnerSha256`. Use the trusted checkout that exported the kit, with the same file bytes including line endings. This catches newer ZIPs tested with an older runner or a mismatched packaging helper. Earlier reports without these hashes remain reviewable against their original packages.

For players from 0.9.9 onward, the tester’s report must include `"shiosaiStamps": [0, 0, 0]`. The checker reads the tested edition’s guest stamp mask before launch and after each exit. A missing save key counts as zero. An older report without this field can still be reviewed against its original pre-0.9.9 package.

A successful `windows-review` record includes `reviewedSha256`, the digest of the returned file, and leaves `windowsGameplayVerified` false. Keep all three records. On failure check `stage`, `failure` and any `reviewIssue`. A report is unsigned. The review checks consistency and cannot authenticate the tester, machine or reported observations.

## Decide whether the candidate passed

Compare the package identity in the review with the builder’s original export record. If a target lacks a passing playthrough and matching review, leave that edition’s Windows execution check open.

The player must initialize the packaged engine and a Direct3D 11 or 12 renderer, avoid recognized runtime, graphics, content and online faults, and exit cleanly on every ride. Check every graphics initialization in each log. A later software or null renderer, an incomplete block or a change of Direct3D version during one run invalidates the result. A second valid initialization of the same API is allowed. The guest counter must advance from zero to one to two. The registry journal must contain first `M`, then both `M` and `T`. In the solo full run the third exit requires three journeys and all of `M`, `T` and `JY`. This verifies that progress survived a process restart. The report includes the Windows build, renderer API, flags, exit codes and progress checks. It omits account names, paths, raw logs and GPU identifiers. On failure, read `stage`, `failure`, any `logFault` and the local console message. A missing report is inconclusive.

Keep the ticket 02 observations and edition-specific checks with the report. The saved service stamps cannot establish the exact stops, map behaviour, picture quality or frame rate. Steam installation, entitlement, overlays, Cloud, multiplayer and commercial signing remain separate [publisher checks](SteamReadiness.md).

Run `python3 -B -m unittest Tools.check_windows_test Tools.windows_kit_test` for simulated single and paired package, registry, crash, timeout and evidence checks on either OS. It never launches the game.
