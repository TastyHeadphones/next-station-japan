# Private Steam Playtest

Use a free, separate Steam Playtest to rehearse shared journeys with invited testers. The publisher controls access in Steamworks. Keep public signup closed for the first group and set the Playtest to **Not Playable** when the test ends. [Valve’s Steam Playtest guide](https://partner.steamgames.com/doc/features/playtest)

## Rehearse packaging before you have IDs

On the development Mac, use a clean checkout and a new output directory. The [rehearsal tool](../Tools/steam_rehearsal.py) supplies dummy identifiers, runs both Unity suites once and builds the full game, demo and Playtest on Windows x64 and Apple silicon. It creates Windows previews without an upload script. The editor runs silently and the tool never launches these players. Keep the entire output folder for the recheck.

```sh
unity_editor="/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity"
python3 -B Tools/steam_rehearsal.py --unity "$unity_editor" --out Builds/SteamTrial
python3 -B Tools/steam_rehearsal.py --out Builds/SteamTrial --verify-only
```

Run the second command from the same source revision. It checks the report against the build inputs, test records, six players, receipts and three previews. Extra files under ProjectSettings can change the input digest. The [checkout rules](../.gitattributes) preserve CRLF endings for the CecilX and Mirror notices. Both files ship with the player and are compared byte for byte. Each Mac build has a local ad hoc signature. **Do not upload, distribute or play the dummy builds.** Use the [paired Windows kit](WindowsQA.md#send-both-editions-together) or the separate offline packages for local rides. Steam entitlements, real invitations, publisher signing and native Windows play still need separate checks.

The local 0.10.30 rehearsal at `c4928f2` used Unity 6000.7.1f1. It passed 1,488 Edit Mode and 103 Play Mode tests, verified six players and three Windows previews, then passed the separate product check. The source fingerprint in `Builds/EditorSync.5TYfmG/SteamRehearsal/Preview.json` matches `Players/LocalBuild.json` under the same EditorSync directory and starts with `af2ae5eebecd`. These are offline results. Keep all synthetic IDs and players out of Steamworks.

For the earlier 0.10.30 revision built with Unity 6000.7.0f1 at `fada77a`, the local rehearsal directory is `Builds/WaveSteamRehearsal`. Verify it from the matching clean source. Its input digest starts with `22d167607af5`. An earlier build has the same version number. Keep each rehearsal in its own directory.

The rehearsal compares the three [shared texture streams](SteamDeployment.md) across all six players before staging previews and again during verification. It also compares serialized asset files across editions on the same operating system. The Mac checks use the actual retained bundles. Only the Windows players have depot previews. To check the three Windows products and their App and depot references separately, run the following from the same clean checkout.

```sh
trial=Builds/EditorSync.5TYfmG/SteamRehearsal
python3 -B Tools/check_steam_set.py --rehearsal --full "$trial/Steam" \
  --demo "$trial/SteamDemo" --playtest "$trial/SteamPlaytest"
```

For the earlier 0.10.30 candidate, substitute `Builds/ReliefRehearsal` for `Builds/SteamTrial` in both commands. The first command [checks the temporary Unity project](SteamDeployment.md#check-the-temporary-unity-project) as it builds. The second verifies retained evidence after the temporary copy is removed. Compare `sourceSha256` in `Preview.json` with the local builder’s `LocalBuild.json`.

On separate networks with entitled accounts, repeat [Back during an invitation](Voice.md#back-during-an-invitation) and the [name filter test](Voice.md#names-on-joining-and-returning). After access and connectivity checks, the [seven-day return study](Wayfinding.md#seven-day-return) needs twenty separate friend pairs.

To recheck the rollback baseline, use `--out Builds/BalanceRehearsal --verify-only` from a clean 0.10.29 checkout. Earlier runs use `Builds/GlanceRehearsal` for 0.10.28, `Builds/DrapeRehearsal` for 0.10.27, `Builds/ContourRehearsal` for 0.10.26 and `Builds/TressRehearsal` for 0.10.25. Use the corresponding checkout for each. See [Launch](Launch.md) for recorded results.

The 0.10.10 rehearsal is in `Builds/GazeRehearsal`. Use `--out Builds/GazeRehearsal --verify-only` from a clean checkout of that revision on the development Mac. The rehearsal uses placeholder IDs. The local and rehearsal projects each passed 1,207 Edit Mode and 91 Play Mode tests. Repeat the [name filter test](Voice.md#names-on-joining-and-returning) with real accounts, including a reconnection.

The 0.10.9 rehearsal is in `Builds/FootingRehearsal`. Use `--out Builds/FootingRehearsal --verify-only` from a clean checkout of this revision on the development Mac. The two projects each passed 1,198 Edit Mode and 91 Play Mode tests. All 693 inputs matched. These six players and three Windows upload previews use placeholder IDs. The [late guest test](Voice.md#a-guest-arrives-during-a-host-change) still requires real accounts.

The 0.10.8 rehearsal is in `Builds/TempleRehearsal`. Use `--out Builds/TempleRehearsal --verify-only` from a clean checkout of that revision on the development Mac. All six builds share 1,186 Edit Mode and 90 Play Mode passes. The rehearsal and `Builds/TempleTest/Verification/LocalBuild.json` share the same source digest. All 693 inputs matched the clean archive.

The 0.10.7 rehearsal is in `Builds/WeightShiftRehearsal`. Run `--out Builds/WeightShiftRehearsal --verify-only` from a clean checkout of that revision on the development Mac. The six players share 1,182 Edit Mode and 90 Play Mode passes. All 693 build inputs matched the Git archive and the offline build recorded in `Builds/WeightShiftTest/Verification/LocalBuild.json`.

The 0.10.6 rehearsal is in `Builds/PartingRehearsal`. Use `--out Builds/PartingRehearsal --verify-only` from the same clean source revision, pointing to the existing folder. Its six builds share 1,169 Edit Mode and 90 Play Mode passes. The same source digest appears in `Builds/PartingTest/Verification/LocalBuild.json`.

## Earlier rehearsals

**Local rehearsal only.** For 0.8.7, check `Builds/ThresholdTest/Verification/Preview.json` for three separate products. Match the full game, offline demo and Playtest to their Windows x64 and Apple silicon build receipts and confirm each Windows preview passed. Check the preview separately before counting any player as verified.

The 0.8.6 rehearsal used synthetic IDs in `Builds/MitaTest/Verification/Preview.json`. The XML reports in that folder record 908 Edit Mode and 59 Play Mode passes.

The 0.8.5 rehearsal used synthetic IDs in `Builds/TailorTest/Verification/Preview.json`. The XML reports in that folder record 901 Edit Mode and 59 Play Mode passes.

The 0.8.4 rehearsal in `Builds/GazeTest/Verification/Preview.json` used synthetic IDs for all three editions. The XML reports in that folder record 888 Edit Mode and 58 Play Mode passes.

The 0.8.3 XML reports under `Builds/VistaTest/Verification` record 869 Edit Mode and 56 Play Mode tests passed.

The 0.8.1 rehearsal in `Builds/GripTest/Verification/Preview.json` matched all six desktop players with separate receipts and verified three Windows previews locally. The shared test run had 850 Edit Mode and 54 Play Mode passes.

The 0.8.0 rehearsal recorded each build start before a shared run of 844 Edit Mode and 53 Play Mode tests. The six players used the same source files with separate receipts. All three Windows previews verified locally. No package was sent to Steam.

In the 0.7.6 rehearsal at `Builds/DetailTest/Verification/Preview.json`, each product passed 801 Edit Mode and 51 Play Mode tests. All three Windows previews passed and the desktop players matched their build records. The earlier 0.7.5 evidence is in `Builds/StampTest/Verification/Preview.json`.

The local rehearsal uses synthetic IDs. The Mac build still needs publisher signing and notarization. No real IDs, Steam sign-in, upload or live access test are recorded. Never submit the dummy VDFs or distribute those ZIPs.

## Separate access from invitations

Give both people access to the same Playtest before the scheduled session. A Steam access grant lets them install the test. An in-game lobby invitation lets them join the same group. Only a subsequent **Travel companion** request enables the mutual marker. Run the [eight-pair pilot](Companions.md#observer-protocol) with separately arranged access so these three steps can be evaluated independently.

**Two invitations in quick succession.** With a third account, send a second offer as the first lobby closes, the first invitation expires or its sender is blocked. A second, valid offer should appear with its own world and require a fresh acceptance. A valid first card should stay put if another offer arrives. Repeat while the first card is waiting on lobby details. Keep the blocked sender blocked when testing a second offer from that sender. Automated tests vary callback order before the next network update. Record actual results with Steam separately.

Use **the same 0.10.30 build and launch mode** on every machine. Standard rides use protocol **19** and the private two-person sample uses **32787**. The 0.10.29 rollback uses the same protocol numbers. Verify [mixed versions cannot join the same Steam lobby](InstallRehearsal.md#check-group-compatibility) even when the protocol matches. If versions differ, update and restart both clients before sending a fresh invitation. The local `Builds/BalanceTest` and `Builds/BalanceDemo` ZIPs are for offline evaluation and cannot grant access to the Steam Playtest. The Playtest never offers **Copy demo stamps**, including in its full-network mode.

Before the first session, [check invitation input](Voice.md#check-invitation-input-in-087) with a controller and mouse. A press intended for **Find public ride** must never accept a newly arrived invitation. Have the guest read the room and sender on the card and make a fresh choice.

Keep the optional Steam Playtest Friend Invites setting off for this first fixed group. Valve describes it as experimental, with a 30-day Steam friendship requirement and outstanding invitations that survive pausing. Keep access free. [Valve’s Steam Playtest guide](https://partner.steamgames.com/doc/features/playtest)

## Ticket 02 for two friends

There are three ways to launch the **same Playtest**. With no special option, the full 16-person trial remains available. The [private comparison](SharedSample.md) uses one of the following Steam launch options on both accounts. End the running game before changing the option. These are supervised study choices. Participants could change them, so confirm the ticket and mode on both displays before the trip. Never treat a flag as proof of a grant or a study assignment.

| Option | Start screen | Expected behaviour |
| --- | --- | --- |
| `-nsj-otemachi-solo` | Solo trip, 02 | Each rider chooses Start journey. The Playtest still checks access. No room, invitation processing or network transport. |
| `-nsj-otemachi-pair` | Private trip for two, 02 | One passenger chooses Travel together and hosts a private ride. The other waits for a Steam invitation instead of creating a second room. |

Both modes use four lines and eight tickets. Stamps stay local under separate keys for each account and mode. Blocks and chat consent remain with the account. Neither mode syncs the journal to the ordinary Playtest cloud. The two options together select solo. Clear them to return to normal. The commercial game, local full QA packages and both offline demos omit both switches.

**First departure.** Start with both players already in the Playtest. The host opens Invite friends. The guest accepts in Steam, then accepts in the game, opens Host’s ticket 02 and chooses Start journey. The pair can also opt into shared directions with P or a right-stick click and a second acceptance. The timetable keeps running. Wait for two passengers on the ticket before boarding. If the invitation never arrives, check that both people launched the pair version, confirm the overlay works and retry from the host’s existing room. Keep a failed join in the study log. Travelling alone never counts as a successful join.

**Transfer.** Ride from Tokyo to Ōtemachi. On foot, hold **N** or **D-pad Down** to see your own position and the dotted path to Chiyoda track 5. Release to look up. Board toward Yoyogi-uehara. At Nijūbashimae check **Stay on the train** and let the doors close. Get off at Hibiya and check each journal. Neither player earns the other’s stamps. The map leaves the timetable running and shared travel disables advancing time.

**Check the controls separately from the study.** On the stairs to B1, compare the walker in third person and the other rider’s view. Watch both feet when stopping and reversing. At Hibiya, neither study option nor a shared ride should offer a replay. In ordinary solo play with both options cleared, **L** or **R3** on the arrival platform replays the completed ticket using station signs. During the transfer, press the same control to restore the walking arrows in place. In a group, **R3** should still open companion controls.

**Test before recruitment.** Rehearse with two separate entitled Steam accounts on separate networks. Check both cold and running invitations, guest refusal, late arrival, full seat, retry, owner departure, reconnection, mute, block, removal and ordinary Playtest isolation. Check that the solo app ignores lobby launches and the pair room never appears in search. Remove the switches and confirm that normal progress returns. Log failure at the invitation, in-game acceptance, ticket selection, boarding, change or arrival step. Follow the [launch checks](Launch.md#required-acceptance-checks-before-advertising-multiplayer) and the [reunion pilot](Reunion.md) before assigning the study.

### Reproduce the local admission test

Use a fresh **LabMac** player from [DesktopBuild](../Assets/Editor/DesktopBuild.cs). The command uses a silent KCP loopback connection. It starts a normal guest while a seat is free, admits a matching guest and tries an extra guest after both seats fill. The guest chooses the host’s ticket 02 directly. Both opt into shared directions, board the same train, alight and see Chiyoda track 5 for Hibiya. No Steam APIs are needed.

```sh
lab="Builds/NetworkLab/macOS/Next Station Japan.app/Contents/MacOS/Next Station: Japan"
python3 -B Tools/check_journey.py --case sample --exe "$lab" --port 28719 --report sample.json
```

### Check the transfer cue in 0.8.6

After both riders leave the Marunouchi train at Ōtemachi, expect `host.sample.next` and `guest.sample.next` to read **`C 5 日比谷`**. In one early 0.8.6 windowed run both riders had passed a track 5 check. The guest then recorded `C 5 日比谷` and the host recorded `C 0 日比谷`. The earlier probe could resume on a later frame and read the track again. The log cannot establish why the value changed or what the host saw on screen.

The [revised probe](../Assets/Tests/NetworkLab/SampleJourney.cs) checks that the passengers remain paired, on foot and in the transfer phase. It allows up to 12 seconds for a live **Change** cue with a positive track. It checks that the number is 5 and writes that same reading before yielding. A different positive track fails immediately. Missing guidance cannot pass as a confirmed transfer. This check applies to both headless and windowed runs.

### Reproduce the complete ride

On a Mac desktop with the project’s Unity version installed, use two fresh output paths. The [window test](../Tools/check_companion_window.py) adds the [second leg](../Tools/SampleTripProbe.cs) in a temporary copy of the project with audio disabled and separate preferences. It creates two hidden players. Keep the session running for about ten minutes. Timing depends on the machine and train departures.

```sh
python3 -B Tools/check_companion_window.py --sample --port 28749 \
  --captures Builds/Ticket02/Trip --report Builds/Ticket02/Whole.json
```

Both passengers accept companion guidance first. The guest then opens ticket 02 from the companion panel. The test checks the same service at each boarding, the walk through the passage and each saved journal at Hibiya. The headless admission check independently verifies the roster.

**Door crossings in 0.8.7.** Both riders use the normal `UseTokyoAction()` path four times. They [board at Tokyo and alight at Ōtemachi](../Assets/Tests/NetworkLab/SampleJourney.cs), then [board at Chiyoda track 5 and alight at Hibiya](../Tools/SampleTripProbe.cs). Each action has a six-second limit for the local crossing to clear. The Chiyoda checks also require the step to start. Compare `second-one` and `second-both` on both machines. The host boards first and the guest waits for both displays to confirm the split. The shared ride state changes at the successful action. The screenshots cannot verify the motion between frames or whether another machine saw each footstep.

**0.8.7 observation.** On the first run the host failed a map check after taking the B1 screenshot. The diagnostic could not establish which condition failed. In the revised run, the test verified the active map, track 5, companion, timestamp and language on the frame captured. Both riders released the map in place. Both identified service 4978.665 before and after boarding. At the boarding prompt the host’s partner update arrived in that frame and the guest’s was 48 ms old. Both stayed aboard at Nijūbashimae and each reloaded one ticket stamp at Hibiya. The full 39-image check passed. A separate live test is still needed on Steam.

For 0.8.7, expect 39 images in `Builds/ThresholdTest/Trip` and matching hashes in `Builds/ThresholdTest/Verification/Whole.json`. Check both `sample.next` values above, then inspect the two `study.ready` records and compare each arrival with both `study.service` records. At track 5 both peers must identify the same train by its scheduled arrival and have a position update less than 1.5 seconds old in the boarding frame. Reports through 0.7.7 predate this boarding check.

**0.8.6 result.** The first pair reached Hibiya and saved their stamps, but the host’s earlier zero failed the transfer check. The revised short test and full trip both recorded `C 5 日比谷` for both riders. At the next boarding both clients received an update in the frame checked, agreed on service 4978.665 and confirmed it again aboard. Both stayed on at Nijūbashimae and each reloaded one stamp at Hibiya. The full repeat passed all 39 image checks in `Builds/MitaTest/Verification/Whole.json`. Local simulation does not establish how often the original discrepancy occurs over Steam.

For comparison, both 0.8.5 passengers in `Builds/TailorTest/Verification/Whole.json` reported `C 5 日比谷` and boarded the service that arrived at 4978.665 simulation seconds.

In `Builds/GripTest/Verification/Whole.json`, both 0.8.1 clients identified the track 5 arrival at 4851.774 simulation seconds. Both boarded, stayed aboard at Nijūbashimae and verified their own stamp at Hibiya. All 39 captures passed at 1280 × 720. The [earlier interruption](Launch.md#what-the-tests-establish) occurred while verifying an arrival image after both saves. The revised private probe checks the requested window size before taking a new image.

The 0.8.0 pair completed the transfer on the third attempt, boarded the same train and each kept one ticket 02 stamp at Hibiya. Both journals and 39 frames passed in `Builds/AutumnTest/Verification/Whole.json`. The [earlier timeouts](Launch.md#what-the-tests-establish) still warrant testing on slower machines.

The 0.7.7 windowed run completed on its third attempt with other multiplayer jobs paused and Unity editors idle. The first had a guest boarding check failure and the second lost contact. See [test limits](Launch.md#what-the-tests-establish). Compare `Builds/EnamelTest/Verification/Whole.json` with the files in `Builds/EnamelTest/Trip`. The report should list 39 distinct, hash-checked images. Compare both riders’ views at `second-open`, `second-one` and `second-both`. The first passenger aboard should see that their companion is still outside. Confirm both screens agree after the other boards. Inspect the host’s meeting instructions in all ten languages and the English and Japanese `second-hall-plan` views. The temporary project simulates holding and releasing the map. Check the north route via the Ōtemachi Building passage. Compare `second-platform`, `second-empty`, `second-incoming` and `second-open`. Each passenger should see the old train leaving, the empty track, the next arrival and finally a boarding action at their own open door. The verifier checks language, track, cue, action and countdown at all four points. At Nijūbashimae compare `second-through` with `second-through-later` for each passenger. The departure time should count down over about five seconds with no instruction to get off. The test checks both clocks and both passengers’ progress. Image hashes cannot detect clipped text, and the scripted path cannot tell us whether new riders find track 5 unaided. Record those observations separately with the [first-time rider worksheet](Wayfinding.md).

For manual evaluation on this Mac, look for `Builds/ThresholdTest/Private/Solo.command` with the local Host and Join launchers for two Apple silicon Macs on an isolated, trusted LAN. Read the included instructions first. The local lab uses UDP, has no Steam account authentication and must stay off the public internet. Keep this internal diagnostic build out of depots. The live Steam build needs a real invitation. Never report lab observations as human responses.

## Try sitting together

**Local reference.** For 0.8.7, check `Builds/ThresholdTest/Verification/Bench.json` against the views and prints in `Builds/ThresholdTest/Bench`. Check [both boarding frames](Companions.md#ticket-11-boarding-checks-in-086) and compare `portrait-host.png` and `portrait-guest.png` with each rider’s saved card.

In the 0.7.6 report `Builds/DetailTest/Verification/Bench.json`, two scripted passengers on ticket 11 agreed on seats 0.64 m apart. Each made a local postcard with two seals and both stood again. The 0.7.5 results are under `Builds/StampTest`. A local KCP run cannot establish whether people discover the cue or whether the seats agree over Steam.

**What to observe through Steam.** After the [access checks](#verify-real-access-before-inviting-testers), run a separate, silent trial with two consenting people on different devices, networks and entitled accounts. Use the standard Playtest without the Ōtemachi options. Ticket 11 falls outside the eight-ticket sample.

1. Invite a friend to a private Tokyo ride. Have both accept [companion guidance](Companions.md#find-each-other) and board the same car of the yellow local at Suidōbashi on ticket 11. Ask only “Can you sit next to each other before the next stop?” Give no directions until the attempt ends.
2. Observe both screens. Once one person sits, look for **Seat beside your friend** on the other display. With room on that bench, approaching the space and facing it should offer **Sit together**. **E** or **A** takes the seat. Check for **Sitting together** on both displays.
3. If both agree to a photo, release the guide and close-up controls. In first person, follow the camera cue with **Tab** or **Y** to frame both riders. When it changes to **C / L3**, each rider can press **C** or click the left stick to save a local postcard. After the save message, check **Postcards** in the pause menu for both passengers and two seals. The shared timetable keeps running. Stand up, confirm the shared status clears, change at Ōchanomizu and check each ticket at Kanda.
4. Record whether both sat unaided, whether they needed help, or why the attempt ended. Keep failed joins, no space, missed trains and unknown outcomes separate. Repeat with the guest sitting first. In a separate staff check, have another passenger take the suggested seat. Confirm that nobody is displaced or shown sitting in the same spot. End pairing and verify the suggestion disappears while each person keeps their ticket.

During a separate movement check, face the back of the seat while rising and pan slowly through that bearing. Compare the passenger and observer views on both sides of the aisle. The chest should move forward before the hips lift. Watch for a sudden half turn, a sliding shoe or a stale seat claim. Repeat with the guest rising first.

The [seat suggestion](../Assets/Scripts/CompanionBench.cs) reserves nothing. Keep public claims on hold until the live checks pass. Record the Playtest build and platform alongside the observations. Do not count a successful rehearsal as a purchase or a repeat-play request.

## Prepare a separate app

1. Create the associated Playtest from the base game’s Steamworks dashboard. Confirm its App ID, package grants, install folder, platform depots and [Cloud quotas](Cloud.md) are separate. Set the launch paths to `Next Station Japan.exe` on Windows and `Next Station Japan.app` on macOS, without development arguments.
2. Export the assigned numeric IDs named below. If the demo has an ID, export `NSJ_STEAM_DEMO_APP_ID` too. Otherwise leave it unset. All App IDs and Playtest depot IDs must differ. The build rejects 480. Keep credentials and signing keys outside the checkout.

## Build the players

Run from the repository root on a Mac with the [pinned Unity editor](../ProjectSettings/ProjectVersion.txt), both desktop Mono modules and Python 3.9 or newer. Finish importing and close the editor first. Start a fresh run if project inputs change.

```sh
set -eu
: "${NSJ_STEAM_APP_ID:?Set the base game App ID}"
: "${NSJ_STEAM_PLAYTEST_APP_ID:?Set the Playtest App ID}"
: "${NSJ_STEAM_PLAYTEST_WINDOWS_DEPOT_ID:?Set the Playtest Windows depot ID}"
: "${NSJ_STEAM_PLAYTEST_MAC_DEPOT_ID:?Set the Playtest Mac depot ID}"
export NSJ_STEAM_APP_ID NSJ_STEAM_PLAYTEST_APP_ID
export NSJ_BUILD_ROOT="$PWD/Builds/SteamPlaytest-$(git rev-parse --short HEAD)-$(date -u +%Y%m%dT%H%M%SZ)"
UNITY="/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity"

python3 -B Tools/steam_release_test.py
python3 -B Tools/steam_release.py begin --builds "$NSJ_BUILD_ROOT"
for suite in EditMode PlayMode; do
  "$UNITY" -batchmode -noaudio -nsj-offline -projectPath "$PWD" \
    -runTests -testPlatform "$suite" -testFilter Shiosai \
    -testResults "$NSJ_BUILD_ROOT/Verification/$suite.xml" \
    -logFile "$NSJ_BUILD_ROOT/$suite.log"
done
"$UNITY" -batchmode -noaudio -nsj-offline -quit -projectPath "$PWD" \
  -buildTarget StandaloneWindows64 -executeMethod Shiosai.Editor.DesktopBuild.SteamPlaytestWindows \
  -logFile "$NSJ_BUILD_ROOT/Windows.log"
"$UNITY" -batchmode -noaudio -nsj-offline -quit -projectPath "$PWD" \
  -buildTarget StandaloneOSX -executeMethod Shiosai.Editor.DesktopBuild.SteamPlaytestMac \
  -logFile "$NSJ_BUILD_ROOT/macOS.log"
```

Keep the original player folders under `$NSJ_BUILD_ROOT`, `Verification/SteamRun.json`, both XML reports and the original `SteamPlaytestWindows.json` and `SteamPlaytestmacOS.json` receipts. The [builder](../Assets/Editor/DesktopBuild.cs) applies both `NSJ_STEAM_RELEASE` and `NSJ_STEAM_PLAYTEST`. Each receipt binds the platform, versions, App ID and assembly hash with `playtest` set to true.

## Stage a local preview

Follow the [signing and notarization steps](SteamDeployment.md#sign-and-verify-on-the-target-systems) before staging. In the same shell, run the following commands.

```sh
python3 -B Tools/steam_release.py steam-playtest --builds "$NSJ_BUILD_ROOT" \
  --windows-depot "$NSJ_STEAM_PLAYTEST_WINDOWS_DEPOT_ID" \
  --mac-depot "$NSJ_STEAM_PLAYTEST_MAC_DEPOT_ID" \
  --out "$NSJ_BUILD_ROOT/Preview"
python3 -B Tools/steam_release.py verify --out "$NSJ_BUILD_ROOT/Preview" --builds "$NSJ_BUILD_ROOT"
```

The [builder check](SteamDeployment.md#recheck-the-builders-evidence) compares the depot with the retained player files as well as the Playtest receipt. For Windows alone, omit the Mac variable check and build, then replace `--mac-depot` and its value with `--windows-only`. This leaves Mac distribution checks outstanding.

Check `Preview/manifest.json` for `steam-playtest`, the Playtest `appId`, the base `fullAppId` and the intended depots. Inspect `scripts/app_preview.vdf` and the staged contents. Only an authorized publisher should proceed through [SteamPipe preview and private distribution](SteamDeployment.md#stage-steampipe) on the **Playtest app**. Generating an upload script requires `--upload-script`, a fresh output directory and the [matching preview](SteamDeployment.md#match-a-candidate-to-its-reviewed-preview) in `$NSJ_BUILD_ROOT/Preview` or at `--reviewed-preview PATH`. Recheck with `python3 -B Tools/steam_release.py verify --out "$NSJ_BUILD_ROOT/Candidate" --builds "$NSJ_BUILD_ROOT" --reviewed-preview "$NSJ_BUILD_ROOT/Preview"` when using those folder names.

## Check arrivals on a crowded staircase

In a standard private Playtest on 0.10.30, station the host on the shared Tōzai and Mita stairs at Ōtemachi. Have guests join close together while others remain on the flight. When the flight fills, check that later guests have separate places on the connected landing, B2 from the lower half or B1 from the upper half. Repeat on the Chiyoda up escalator. Extra arrivals should use B1, clear of the moving belt. Check that nobody stacks, crosses a divider or displaces the host. Free space on the flight and try a new join.

Record the host’s location, number of actual joins and which landing each guest sees. If there are too few people to fill the stairs, leave the overflow case open. The two-person sample and offline [position tests](../Assets/Tests/EditMode/OtemachiMeetTests.cs) cannot establish live group behaviour.

## Verify real access before inviting testers

- Test a clean Steam install with a Playtest grant and with a base-game-only account. Confirm the first can launch the Playtest and the second cannot play. The [startup check](../Assets/Scripts/SteamRides.cs) compares the running App ID with `nsj-steam.txt` and asks Steam for [BIsSubscribed](https://partner.steamgames.com/doc/api/ISteamApps#BIsSubscribed). This client-side check alone cannot prove access control.
- A forced `-nsj-offline` launch should show access instructions and **Quit** only. Separately, interrupt an admitted session and check solo recovery. Verify that the Playtest’s saves and groups stay separate from the base game.
- Test loss of the [Steam account identity](Cloud.md) separately from a network outage. If Steam reports a different user or App ID to the running player, expect a restart notice and **Quit** only. Verify that no prior journal, invitation or group is accessible. Relaunch from the library and confirm the new account must have its own Playtest grant.
- For the first online check, launch through Steam with `-noaudio` on both machines. Follow the [silent route check](Voice.md#verify-the-steam-route-with-sound-off) at connection and after a host change. A failure to disable and verify direct ICE stops the ride before a socket opens. The local UDP relay tests cannot confirm an actual Steam relay route.
- In a standard private ride, [check arrivals at Ōtemachi](Voice.md#arriving-on-foot-at-otemachi) with two guests joining together. Repeat up to 16 people on an open platform, then [fill a stair flight](#check-arrivals-on-a-crowded-staircase) and try a narrow doorway separately. Keep the number of actual Steam joins separate from simulated positions. The two-person sample can only check one guest.
- In a private standard ride with three testers, [check messages after removal or recovery](Voice.md#messages-after-removal-or-recovery). Remove a guest during chat, then repeat in a fresh room with a host change instead. Verify that the old connection cannot restore the roster or change the journey. Record the player outcome separately from any confirmed late delivery.
- With three entitled accounts in the standard Playtest, [disconnect the new host while another passenger reconnects](Voice.md#test-a-host-departure-during-reconnect). Check the remaining retry, management privileges, exclusions and solo fallback. The two-person sample cannot exercise this sequence. Leave Steam callback ordering unverified unless observed live.
- In the standard 16-person mode, [test an outdated public search result](Voice.md#check-public-ride-selection-in-079). Close the room before the guest selects it and check that the guest can continue their solo ticket. Repeat with a room that fills, free a place and retry. The private two-person sample should have no public search.
- [Check public occupancy](Voice.md#public-ride-counts-in-083) in both Tokyo and Shiosai. From a third account outside the room, search again after a guest joins, leaves and takes over as host. Confirm the number includes the host. Invitations may show **?/16** or **?/2** when Steam supplies no count.
- [Check invitation capacity](Voice.md#check-capacity-before-joining-an-invited-ride) before joining. With a free place and a confirmed wrong limit, a solo guest should never enter the lobby. A compatible full lobby can return a refusal with **Try again**. Verify the original solo ticket in both cases.
- [Check an invitation with a late sender](Voice.md#late-invitation-details-in-085) during a cold launch and while playing. Block the inviting guest with the card open. Once Steam reports the block the offer should disappear, leaving the original ride intact. Verify an invitation from a different friend in the same room still works.
- Repeat the full-room test with [an overlay invitation from a guest](Voice.md#check-a-blocked-invitation-after-a-full-room-refusal). Block the inviter in Steam before retrying. Confirm **Try again** disappears, the solo ticket survives and the passenger never enters that room. After unblocking, repeat with a fresh invitation.
- With the Steam Overlay unavailable, choose **Invite friends**. Check that the multiplayer panel shows **Enable the Steam Overlay or try again shortly** for six seconds. Once the overlay is ready, retry from the same room. The dialog should open immediately and the hint should clear.
- While already in a group, [test switching to a private ride](Voice.md#switching-groups-in-084). If the first Steam response omits the count, verify a later confirmed vacancy permits the switch. If the count stays unknown after two extra responses, expect **Ride unavailable or full**. A known full destination should show **This ride is full**. Both failures should preserve the current group. Record any case you cannot reproduce as untested.
- [Block the host during a ride](Voice.md#blocking-the-host-during-a-ride) in the game and separately through Steam. Verify the guest returns to solo travel before the next position send once the game learns of the block. Check that muting the host leaves the guest connected.
- In a standard ride with a host and two guests, have one guest block the other. Interrupt only the first guest’s connection. Confirm the host and second guest stay connected. After the first guest rejoins, verify the block still prevents shared locations and chat in both directions. Check the [transport tests](../Assets/Tests/EditMode/TransportLifecycleTests.cs) separately for rejected reliable sends. A manual disconnect cannot prove how Steam handles a full send queue.
- Sit together on a Tokyo train. Have one passenger hold **B** or **D-pad Up** to open the [pocket guide](Passengers.md). Confirm the other sees the same passenger unfold it and put it away without losing the seat. Repeat after changing appearances. Try ticket 13 to check visibility among commuters at the B1 gates and escalators.
- Keep the [voice trial](Voice.md#check-nearby-voice-separately) separate, with consenting testers on authorized equipment. Confirm opt-in on both machines, a fresh push-to-talk press after focus loss and renewed consent after reconnecting.
- Start a [Steam readiness scorecard](SteamReadiness.md) for the actual Playtest App ID, build ID and platforms. After internal sign-off, have two entitled testers on different networks follow [ticket 11](Playtest-journey.txt). Record invitation, Relay, transfer, retry and save results before expanding the group. Review the paid build separately.
