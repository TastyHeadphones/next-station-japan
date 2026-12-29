# Verify a local Windows player on another PC

Use a trusted **local full QA** or **offline demo** build. This check needs Python 3.9 or newer on both machines and a Windows x64 PC with a Direct3D GPU for the two rides. The tester needs no Unity project, Steam account, network connection or Python packages.

The 0.7.9 Windows packages passed the offline archive checks for both editions on this Mac. Windows execution is still unverified. For 0.7.9, look for the kits in `Builds/RailTest/WindowsQA/` and `Builds/RailDemo/WindowsQA/`. Check each edition’s `Verification/WindowsPackage.json` for the correct version, `passed: true`, `mode: package-only` and `windowsGameplayVerified: false`. Each candidate still needs its own two rides on Windows.

## Prepare the kit

To prepare fresh kits from the [local packages](SteamDeployment.md), run these commands from the repository root. The example uses separate output paths so the original kits and reports stay intact. Choose a fresh kit directory and a fresh JSON filename for every run.

```sh
python3 -B Tools/check_windows.py --packages Builds/RailTest/Packages --kit Builds/WindowsQA-079 --report Builds/WindowsPackage-079.json
python3 -B Tools/check_windows.py --packages Builds/RailDemo/Packages --kit Builds/WindowsDemoQA-079 --report Builds/WindowsDemoPackage-079.json
```

The first command prepares the 0.7.9 full build and the second prepares the demo. Keep the kits separate. Each command leaves both players closed. It matches the Windows ZIP and extracted files against the manifest, checks the silent launcher, rejects unexpected paths, links and Steam editions, and verifies the native x64 binaries, engine, game version, assemblies, resources, fonts and edition. Windows package checks also reject reserved device names, names ending with a space or period, file and folder collisions, and paths that differ only in case. The kit holds the original Windows ZIP, manifest, two Python scripts and **Start here.txt**. Omit `--kit` to verify a package without exporting it.

The checker also inspects the managed code in the player. It rejects truncated gameplay assemblies even if the ZIP matches a regenerated manifest. It checks the silent switch in both editions and the offline switch in the full game. The demo is offline by design.

Copy the kit to the test PC through a trusted channel. Retain the builder’s JSON with the release records and give the tester the `zipSha256` value separately. The digest binds the test to one archive. It does not establish who supplied the scripts.

## Ride on Windows

1. Use a disposable, standard Windows test user or a clean VM snapshot with GPU support. Close any running copies of the game. The checker reads the game’s registry branch without write access. **The game saves real offline progress.** Existing journeys, stamps in the Tokyo journal or newer journal slots stop the check before launch. Use a fresh profile for retries. The demo and full game have separate guest progress.
2. Open PowerShell in the copied folder. Check the digest in **Start here.txt** against the builder’s digest, then run the exact command in that file. The following shows its form. Replace the quoted placeholder before use.

   ```powershell
   py -3 -B .\Tools\check_windows.py --packages . --play --sha256 "PUBLISHER_WINDOWS_ZIP_SHA256" --report WindowsQA.json
   ```
3. Press **Enter** at the title. Take the red Marunouchi train from Ōtemachi to Tokyo. **E** boards when the doors are open. **F** advances to departure and then approach. Press **E** to get off at the next stop. If the train left before boarding, **F** brings up the next one. Press **Esc → Main menu → Quit**.
4. The same installed player opens again. Choose **Travel journal**, check the Marunouchi stamp, then select the blue Tōzai line. Ride from Ōtemachi to Nihombashi and get off. Quit the same way. Each run has a five-minute limit. The checker terminates its child on timeout or interruption.

Both runs launch the executable directly with `-noaudio -nsj-offline` and request a 1280 × 720 window. The tool never changes system sound controls, simulates input or uploads results. The silent batch launcher is checked as data. The temporary installation and player logs are removed at the end.

For the [stamp copy check](#copy-demo-stamps-by-hand), complete the timed rides in both editions under one fresh Windows login. Leave **Copy demo stamps** alone during those runs. Then complete ticket 02 in the demo only and check its preview before copying.

## Check ticket 02 by hand after the timed rides

Wait until **WindowsQA.json** records a successful run. The two timed rides require exact stamp counts. For this separate check, extract the entire verified ZIP to a fresh folder and run `Windows\Start-silent.cmd`. This opens the same edition with audio and Steam disabled. Use the same disposable Windows profile. The extra journey changes its saves.

1. Open **Transfer tickets** with **K**, choose **02** and select **Start journey**. Board the red Marunouchi train toward Ikebukuro at Tokyo and get off at Ōtemachi.
2. On foot, hold **N** or **D-pad Down**. Find the red position marker, your floor and the dotted path to Chiyoda track **5**. Release to return to the station. Walk up into B1 and reopen the map. Check the position and direction against the signs. From the B1 junction face the Ōtemachi Building passage. Check that the arrow leads straight ahead and the small triangle stays on the position marker. The timetable should keep running.
3. At the green Chiyoda island, walk toward track **6** without boarding. Look for **Wrong direction**. The map should still point to **5**. Cross the island to track 5 and confirm the warning clears. Wait there long enough to see a train leave. Check for **Train leaving**, **Wait for next train** and **Next train arriving**, in that order. Look for dark side lamps on the moving train, then red lamps alongside the open doors. Check that **Board train** disappears at the closing warning and stays hidden while the next train approaches. Move beside an open doorway on track 5. Confirm that both the ticket and the action key now allow boarding toward Yoyogi-uehara.
4. Stand near a door at Nijūbashimae. With doors open, check **Stay on the train**, one stop remaining and a decreasing departure countdown. There should be no instruction to get off. Stay aboard without pressing **E** or skipping time. After departure the timer should change to arrival at Hibiya. Get off there and check the ticket 02 stamp.

Record each outcome separately with the edition, ZIP digest, language, screen size and input device. Note clipped labels, an unreadable map, missing warnings or conflicting prompts. The checker does not observe these steps.

## Check the demo preview

In the offline demo, the two timed rides earn service stamps only. Confirm **Full game preview** is absent before earning a transfer ticket stamp and while ticket 02 is active.

1. After completing ticket 02, reopen **Transfer tickets** with **K**. Note the stamp count. Select **Full game preview** or press **P**.
2. Turn the pages with the on-screen arrows, left and right arrow keys or controller shoulder buttons. The three photos follow the yellow local at Suidōbashi, the crossing from track 3 to 4 at Ochanomizu and the orange rapid to Kanda.
3. Check page four, **Change trains on foot**. Verify that 02 Ōtemachi is in both editions and the four extra walks are full-game only. Match 09 Shinjuku, 11 Ochanomizu, 13 Tokyo and 15 Akasaka-mitsuke to the correct rows. Choose **Other 5 tickets**. Repeat with **F** and controller **X**. Verify that side B shows 01 in both editions and 10, 12, 14 and 16 in the full game. Open Details and go back. Side B should still be visible. Compare [the reverse](TransferReturn.png). Check the distinction between riding through Tokyo Station and changing there on foot. Wrap around in both directions. The guide should replace the photo completely each time.
4. From pages one and four, choose **What’s included?**, press **D** or use the top controller face button (**Y**). Compare the [details screen](TicketDetails.png). The offline demo offers four Tokyo services and eight tickets. The full game includes all eight plus eight more and covers 12 subway and 17 other rail services. The local should stop at Ōchanomizu, Suidōbashi, Iidabashi, Ichigaya and Yotsuya. The rapid should serve only the two endpoints on that stretch. Confirm that both editions include Shiosai and that the text explains copying selected stamps under the same computer login while preserving the originals.
5. While viewing the details, try an arrow key. **Back to preview**, **Esc** or controller **B** should return to the same page, including the transfer guide. Go back again and confirm the same ticket is selected, the count is unchanged and only eight tickets are playable. Viewing the bridge stamp should never earn it. In the full build, ticket 11 should be playable and the demo preview button absent.

Check legibility in each advertised language on Windows and record untested combinations. Compare with the corresponding 0.7.9 Mac views under `Builds/RailTest/Cards/`, including `en-Transfers.png` and `en-Alternates.png`. The 0.7.6 reference in `Builds/DetailTest/Cards/` has the previous fourth photo. Neither the preview nor screenshots can verify the [two-person Steam trial](SteamPlaytest.md#try-sitting-together).

## Copy demo stamps by hand

Use the same disposable OS account throughout. Extract the two verified ZIPs into separate folders and open one player at a time with `Windows\Start-silent.cmd`. On Mac use `macOS/Start-silent.command`. The steps assume the two timed rides in each edition and ticket 02 in the demo only. On Mac, earn the same marks manually.

1. In the demo, choose **Other journeys → Start journey**. At Asanagi, buy a day pass, enter the gate and use **E** at the red 印 desk. Pause to check Shiosai stamp **01**. Quit without boarding.
2. In the full game, choose **Travel journal → Copy demo stamps** at the title or press **I** in the journal. Check the recipient is **Offline guest · This computer only**. Expect three additions for Chiyoda **C**, ticket **02** and Shiosai **01**. The **Tokyo rail services** row should show **2/29 → 3/29**. The two existing marks **M** and **T** should be absent from the additions.
3. Select **Cancel** or press **Esc**. Check the full journal still has two services and no transfer stamps. Reopen the offer, clear all checks and press **Enter**. Expect **Select at least one stamp** and no change to either journal.
4. Select only ticket **02** and Shiosai **01**. Expect **2/29 → 2/29**. Choose **Copy stamps** or press **Enter/Return**. Expect **Stamps copied** and two additions. Reopen the offer and copy **C**, the only remaining mark. Try the controller pointer and **A** for this step if available.
5. Restart the full game. Confirm **M**, **T**, **C** and ticket **02** are present and there is no repeat offer. Start Shiosai and pause. Check **01** is stamped and **Journey complete** is still **2**. Reopen the demo and confirm all its marks remain.
6. Earn an additional mark in the demo, such as **Ōtemachi on foot** or the [paper ticket](Otemachi.md#reproduce-the-trip). Close the demo, reopen the full game and confirm only the new mark is offered. Repeat with a separate clean OS login and check that no other user's stamps appear.

Record the results separately from the timed runs. If the [review closes unexpectedly](DemoStamps.md#if-the-review-closes), check the recipient and remaining choices again. The [Steam account and Cloud checks](Cloud.md#copying-local-demo-stamps) need an authorized private branch.

## Inspect outdoor platforms in the full game

Use the silent launcher after the timed rides. Start ticket 11 and look down while walking along the platform at Suidōbashi. At Ochanomizu, climb the footbridge stairs and turn slowly on the landing. Check the surfaces for flickering treads, bright mirror images and missing safety strips. Return to the original island and ride the rapid to Kanda. Compare the outdoor paving there with the underground Ginza platform at Kanda using the route selector. Record the graphics preset and any artifacts. These are manual graphics checks.

## Decide whether the candidate passed

Keep **WindowsQA.json** with the builder’s report. Require matching `zipSha256`, `gameplaySha256`, edition and version, exit code 0, `mode` equal to `windows-play`, and both `passed` and `windowsGameplayVerified` true. A `package-only` report cannot satisfy this check.

The player must initialize the packaged engine and a Direct3D 11 or 12 renderer, avoid recognized runtime, graphics, content and online faults, and exit cleanly twice. The guest counter must advance from zero to one to two. The registry journal must contain first `M`, then both `M` and `T`. This verifies that progress survived a process restart. The report includes the Windows build, renderer API, flags, exit codes and progress checks. It omits account names, paths, raw logs and GPU identifiers. On failure, read `stage`, `failure`, any `logFault` and the local console message. A missing report is inconclusive.

Keep the ticket 02 observations and edition-specific checks with the report. The saved service stamps cannot establish the exact stops, map behaviour, picture quality or frame rate. Steam installation, entitlement, overlays, Cloud, multiplayer and commercial signing remain separate [publisher checks](SteamReadiness.md).

Run `python3 -B Tools/check_windows_test.py` for simulated package, registry, crash, timeout and evidence checks on either OS. It never launches the game.
