# Shipping Next Station Japan on Steam

The [desktop builder](../Assets/Editor/DesktopBuild.cs) has separate entry points for local QA, the offline demo and commercial Steam players. The [packaging tool](../Tools/steam_release.py) runs locally and never logs into Steam, uploads a depot, sets a branch live or changes prices. A successful packaging run proves local file checks only. It cannot establish ownership of an App ID, billing approval, online play quality, market demand or Valve acceptance.

The dual-platform verifier compares compiled gameplay and networking across the Mac and Windows players, excluding independent build identifiers and debug records. The local QA edition also requires its KCP transport files and assembly registrations. A regression test mixed 0.5.7 Windows gameplay into 0.5.8 and recreated the archive and manifest. The previous check accepted it. The current check rejects it. A Windows-only build has no counterpart for comparison, and matching old code on both sides can still pass. Keep original receipts and test each exact package.

The current Windows and Mac targets share three Unity texture streams. The verifier compares the hashes of `resources.assets.resS`, `sharedassets0.assets.resS` and `globalgamemanagers.assets.resS` across both targets. The [Steam set check](../Tools/check_steam_set.py) also compares these streams across the full game, Playtest and demo, including Windows-only sets. It compares the corresponding `.assets` files only within the same platform because Unity serializes them differently by target.

If a comparison fails, check the source revision and import settings, then rebuild the affected editions together. Regenerating ZIPs and checksums cannot reconcile different textures. If an edition gains deliberately different art or a platform uses a different compression format, revise the shared file list and regression cases for that change. Identical stale content across every package still requires a visual check against the intended revision.

Run the [camera asset checks](Focus.md#desktop-builds) against the final players and prepare a [Windows QA kit](WindowsQA.md) for each local edition. Before a branch change, [rehearse the update and rollback offline](InstallRehearsal.md) with two verified versions. Keep the report beside the package receipts. Repeat on the private Steam branch with clean target machines and isolated test saves.

For a free shared test, follow the [Steam Playtest workflow](SteamPlaytest.md) and [verification guide](SteamReadiness.md). Use a fresh build directory and dedicated app and depot IDs for every product.

## Solo release and shared testing

The first Steam full-game build uses the ordinary Steam account profile and keeps the standard route catalogue. The title replaces **Travel together** with **Harajuku → Shibuya**. Steam identity, account checks, overlay pause and eligible journal sync still run when Steam is available. Never set `-nsj-offline` as a retail launch option. It deliberately bypasses Steam and uses the local profile.

The local full-game option `-nsj-solo` mirrors the retail menu and rejects group launches. Use it with `-nsj-offline -noaudio` for a silent local preview. The demo keeps its walking tour and separate save keys. The private Playtest and lab retain standard groups and the assigned two-person sample. Invitations cannot override a solo assignment.

Run `python3 -B Tools/check_ride_modes.py "$SDK"` where `SDK` is the editor’s `Contents/Resources/Scripting/DotNetSdk` directory. This compiles the launch policy in isolation for six sets of build symbols. For a trusted local rehearsal from that same clean checkout, add `--rehearsal /path/to/SteamRehearsal`. This rechecks the evidence and runs the mode decisions from each verified player assembly under Mono. It does not open the players or connect to Steam. On an installed retail candidate check account changes, saves after restart, overlay pause, rejected invitation launches, the free ride and the walking tour. Run the [live checks](Launch.md#required-acceptance-checks-before-advertising-multiplayer) on the Playtest before enabling groups in a future retail build. Retest the changed build on a private branch before making any multiplayer claim.

## Accounts and lead time

The publishing account holder must complete the distribution agreement, bank, tax and identity checks and obtain a product App ID. Valve lists a USD 100 Steam Direct fee per product. For the first few titles, allow at least 21 days after paying the app fee and at least two weeks with a public Coming Soon page. Tax verification can take up to 30 days. Check the actual dashboard for your earliest eligible release date. [Steam Direct](https://partner.steamgames.com/steamdirect) and [onboarding](https://partner.steamgames.com/doc/gettingstarted/onboarding)

Set up one depot per operating system and attach the same game depots to the store and Developer Comp packages. Use the same game App ID on both platforms. Obtain the two depot IDs from Steamworks. Configure platform-specific launch options relative to the install directory, without development arguments. [Steam depots](https://partner.steamgames.com/doc/store/application/depots) and [launch options](https://partner.steamgames.com/doc/sdk/uploading)

| OS | Executable field | Verify before listing |
| --- | --- | --- |
| Windows x64 | `Next Station Japan.exe` | A clean 64-bit PC launches and joins a game without Unity installed |
| macOS | `Next Station Japan.app` | Apple silicon, microphone consent, Steam Overlay and notarization. Only advertise the architectures actually tested |

Leave the sample ID 480 for development. Exclude `steam_appid.txt` from shipping content. The commercial player checks the ID from Steam against its own build-time expectation before enabling Steam services. The expectation never overrides the Steam client. Offline mode remains playable. [Steam API initialization](https://partner.steamgames.com/doc/sdk/api#initialization_and_shutdown)

## Build both local editions

On macOS with Python 3.9 or later, install the [pinned Unity editor](../ProjectSettings/ProjectVersion.txt) with the Mac and Windows Mono desktop modules. Choose a fresh output folder and allow space on the system disk for a temporary project.

```sh
python3 -B Tools/local_build_test.py
python3 -B Tools/local_build.py --out Builds/Trial --lab
```

To keep the temporary Unity project and its Library on a particular drive, add `--work-dir Builds` to either `Tools/local_build.py` or `Tools/steam_rehearsal.py` when that directory exists on the intended drive. Choose a private local directory with space for imports, outside the source assets and packages. Each invocation creates and removes its own subdirectory. Omitting the option uses the system temporary directory. Archive and report paths still come from `--out`.

The [builder](../Tools/local_build.py) copies the saved project files into a temporary folder. It runs Edit Mode and Play Mode with audio disabled and the game offline, then builds and verifies two editions for each platform. The optional `--lab` adds a separate Mac network test player in `Lab/`. Keep it private. No IDs or Steam account are used.

- In `Builds/Trial/Test/` and `Builds/Trial/Demo/`, use **Start-silent.command** or extract the appropriate ZIP in **Packages**. Each edition includes a [Windows QA kit](WindowsQA.md). For one tester, [export both editions in one ZIP](WindowsQA.md#send-both-editions-together) with `python3 -B Tools/windows_kit.py --full Builds/Trial/Test --demo Builds/Trial/Demo --out Builds/TrialWindowsQA.zip`. Either route still needs real Windows hardware.
- Check `Logs/` if an editor step stops. Retain a failed run for diagnosis and choose a new output directory to retry. Editing game inputs during the run invalidates it.
- `LocalBuild.json` appears only after both editions pass verification. It records the project fingerprint, editor version, test counts and archive hashes. Check the archive contents again with `python3 -B Tools/steam_release.py verify --out Builds/Trial/Test/Packages` and repeat for Demo.

### Check the temporary Unity project

For 0.10.30, compare the local builder’s `LocalBuild.json` with `Builds/ReliefRehearsal/Preview.json` from the [offline Steam rehearsal](SteamPlaytest.md#rehearse-packaging-before-you-have-ids). Require the same version, editor and `sourceSha256`. The local report calls the editor field `editor` and the rehearsal calls it `unity`. Keep the full and demo packages separate as `Builds/ReliefTest` and `Builds/ReliefDemo` for [Windows checks](WindowsQA.md) and [rollback to Balance](InstallRehearsal.md).

Before Unity import, both builders check all three journey guides against the product names and version in the project. The commercial `begin` command checks them too. Correct every reported guide and start again from a fresh folder.

Both builders compare the complete temporary copy with the recorded source digest **before the first import**. After each test suite and each player build they recheck the files in the project passed to Unity. In this copy only, the editor can rewrite `.meta` files and `ProjectSettings/UnityConnectSettings.asset` and generate files under `ProjectSettings/Packages/`. The separate top-level `Packages/` source remains covered.

Unity 6000.7 can clear a generated list in `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`. The [verifier](../Tools/steam_release.py) accepts the recorded bytes or exactly one substitution under `m_RuntimeSettings`, replacing the nonempty list of numeric `rid` entries with `m_List: []`. The source file must still match its recorded hash. Any other byte change, including a different nonempty list, fails. On a mismatch, inspect the named job and files and restart from clean inputs. The checks sample files between editor jobs and cannot detect a change reverted within one job.

## Prepare players

Use the Unity editor pinned in [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt) with both desktop Mono modules and Python 3.9 or newer. Close any other editor using this checkout first. The examples use a macOS builder. Supply your own Steamworks IDs in the shell. They are numeric identifiers. Keep account passwords, Steam Guard codes, certificates and publisher keys out of the project.

For QA run the local `Windows` and `Mac` methods from the [README](../README.md#automated-tests-and-builds). Put Unity's `EditMode.xml` and `PlayMode.xml` in `$NSJ_BUILD_ROOT/Verification`. Validate and package those local players with the following commands. Choose a new output folder each run.

```sh
python3 -B Tools/steam_release_test.py
python3 -B Tools/steam_release.py local --builds "$NSJ_BUILD_ROOT" --out "$NSJ_BUILD_ROOT/Packages"
python3 -B Tools/steam_release.py verify --out "$NSJ_BUILD_ROOT/Packages"
```

The local command expects the full game's loopback test switches. All packaging modes reject the separate network lab player, including a leftover `Shiosai.NetworkLab.dll` or registration in Unity's assembly list. Keep the lab in its own output root. All modes check the selected project version against the actual player data and require matching current guides and license files. Regenerate outdated players before staging. Use `verify` to check an existing package against its recorded contents. Use the corresponding Git revision to verify older QA archives that predate the launchers.

The local full game and offline demo ZIPs include a generated `Start-silent.command` on macOS or `Start-silent.cmd` on Windows. These launch the adjacent extracted game with `-noaudio -nsj-offline`. The scripts are added only to local ZIPs. They stay outside the signed app, content directories and Steam packages. Verification checks the script contents, relative path and permissions.

For every edition, `verify` reads each packaged game file without extracting it and compares its path, size and SHA-256 to the corresponding depot file. Missing, duplicate, extra and linked ZIP entries fail verification. Run the Mac check on macOS to compare executable permissions with the staged files. Mac ZIPs may also contain AppleDouble metadata under `__MACOSX` for existing paths. The tool checks the metadata names, header and CRC. Review extended attributes separately before sharing.

### Check the complete Unity player

Keep the entire Unity data directory together when transferring a build for signing. Windows uses `Next Station Japan_Data`. Mac uses `Next Station Japan.app/Contents/Resources/Data`. Each `.assets` file needs its companion `.assets.resS` file. Losing the latter can remove most of the textures while leaving the executable and game code intact.

Staging and `verify` check the serialized scene and resource lengths, target platform, texture offsets and byte counts, managed DLL registrations, core Mono libraries and Mirror startup registration. The checks derive texture lengths from the individual build. They assume the one-scene Mono layout, serialization format 26 and 16-byte stream alignment verified in this project's Unity 6000.7.0f1 and 6000.7.1f1 players. Recheck these assumptions when changing the engine, scripting backend, scene layout or Mirror version.

**Keep each platform's Steamworks.NET assembly with its own player.** Both files can have the same name and size. The verifier follows the native imports for Steam initialization and nine multiplayer functions in `Managed/com.rlabrecque.steamworks.net.dll`. The [pinned package](../Packages/manifest.json) uses `steam_api64` on Windows x64 and `steam_api` on macOS. If this check fails, restore the player from the matching build. Review these names when upgrading Steamworks.NET.

Staging and `verify` inspect the Windows x64 export table and the Apple silicon export trie. Along with 12 startup, ownership and callback entry points, both require the nine functions for lobby creation and joining, relay configuration, P2P connection setup and sending and receiving messages. This catches an SDK mix-up that could otherwise survive startup and fail on the first shared ride. These offline checks establish that the named functions are present. Use separate Steam accounts to verify that invitations, relay connections and actual rides work.

If a dependency check fails, restore the complete output from the same build or rebuild into a fresh folder. A file of the correct size can still contain the wrong data. Review the signed preview and test a clean install on both operating systems before approving distribution.

### Verify an archived Mac player

Preview review and the [rollback rehearsal](InstallRehearsal.md) both run `verify`. For a Mac depot it checks the app identifier, version, executable name and Unity version in `Info.plist`. It also checks the arm64 image in the launcher, Unity and Mono libraries, Steam plug-in and Burst bundle, including the slice inside a universal binary. This catches missing executables, swapped libraries and truncated segments even when the archive checksums were regenerated. Recheck these assumptions if the native build layout changes.

These checks read the files offline. Keep the signing, notarization and Gatekeeper checks at staging, and launch the installed build on a clean Mac before approving it.

### Launch the local Mac archives silently

Use only your own trusted, unmodified [local builder](../Tools/local_build.py) output on an Apple silicon Mac. Keep the game closed and use a test login. The extracted apps use their ordinary local preference domains. The [startup check](../Tools/check_mac_start.py) launches the packaged binaries directly in batch mode with `-noaudio -nsj-offline`.

```sh
python3 -B Tools/check_mac_start_test.py
python3 -B Tools/check_mac_start.py --builds Builds/Trial --report Builds/Trial/MacStartup.json
```

Choose a new report path for each run. Both editions must match the same build record and pass extraction, permission and signature checks before either starts. Each player must initialize Metal, remain running for seven seconds, and shut down cleanly when sent a termination request. The check scans the final log for faults and verifies the demo journal marker. It does not test interactive controls, signing for distribution, Windows gameplay or Steam.

The local 0.10.30 builds on Unity 6000.7.1f1 passed twice with matching results in `Builds/EditorSync.5TYfmG/MacStartupVerified.json`. The [Steam rehearsal](SteamPlaytest.md#rehearse-packaging-before-you-have-ids) under the same EditorSync directory matched its source fingerprint. The earlier `WaveSteamRehearsal` uses 6000.7.0f1.

### Check the first journey instructions

Each product's guide must match the edition, player version and expected menu actions. The demo heading includes both the October 1980 setting and the version from 0.7.7 onward. Older demos may omit the version. The two desktop depots must carry identical guides. The verifier recognizes one exact legacy local guide in the 0.5.8 archive that was labelled 0.5.7 and reports a warning. The exception is restricted to reading that archive. New builds must pass the current checks.

### Check the preview resources

All editions share the same Unity resource collection. From 0.7.7, staging and `verify` require one resource key and one 1920 × 1080 texture header each for `Journey11/Local`, `Journey11/Crossing` and `Journey11/Rapid`. The old `Journey11/Together` key and texture must both be absent. The game draws page four from station and ticket data. Older packages keep their original resources during rollback. These checks cover the serialized names and dimensions. Use the [demo preview check](WindowsQA.md#check-the-demo-preview) to confirm that each photograph and the transfer guide render in the right place.

Compare the 0.8.8 demo with the [75 Mac preview views](Ochanomizu.md#verification-on-mac) in `Builds/CursorTest/Cards/`. Check the numbered shortcuts on both sides, then [switch to a physical controller](WindowsQA.md#repeat-with-a-physical-controller). Check that the green **A** opens the highlighted example and **LB** and **RB** cycle through just that side’s five rows. Only tickets 01–08 should remain playable. Use `Builds/MitaTest/Cards/` for the 0.8.6 layout before the new prompts.

### Check boarding in both editions

Run these checks on the local 0.8.8 players in `Builds/CursorTest` and `Builds/CursorDemo` after packaging. Repeat on each installed Steam candidate. Use a disposable profile outside the timed Windows rides.

1. In **Settings → Graphics**, set **Camera sway** to **100%** and apply. At Ōtemachi, face an open doorway from a little to one side. Press **E** to board. Check that the view lines up with the opening and moves continuously into the aisle. Turn your head as you cross. At the next stop, walk out onto the platform.
2. Repeat at **50%** in third person. Expect the camera to come forward to eye level for the crossing and ease back once clear. Check both sides of the train for clipping or a second boarding action.
3. Apply **Off** before the next crossing. Expect an instant change of viewpoint on entering and leaving. The train must still be stopped with its doors open. Confirm the first completed ride earns the expected service stamp and repeat rides on the same service add no duplicates.

The [doorway movement](../Assets/Scripts/Tokyo/TokyoDoorStep.cs) applies to the local passenger in Tokyo. The boarding action takes effect at the open door. The visual crossing can shorten near departure. Check remote passenger positions and the Shiosai Line separately. A package report cannot show camera motion.

### Check bundled text and fonts

Every packaging mode checks both Shiosai font weights in the player's `resources.assets` before archiving it. Each font must supply a nonzero glyph with a nonempty outline for every non-whitespace character in `Passenger.txt`, `Tokyo1980.txt` and the ten language selector labels. Installed fonts cannot fill gaps during this check. Staging also compares both text files and both TrueType files with the checkout. Standalone `verify` repeats the coverage check using the packaged files.

The font check uses only the Python standard library. The reader expects this project's Unity 6000.7 dynamic font layout and the shared Unicode and Windows format 4 character map produced by [fonts.py](../Tools/fonts.py). Revisit it when changing font formats or adding characters beyond the Basic Multilingual Plane. Inspect the rendered menus and signs on both platforms for typography and clipping. Player names and free-form chat can contain additional characters.

For missing glyphs, use a Python environment with fontTools and run `python3 Tools/fonts.py FONT_DIRECTORY` from the repository root. Supply the original variable fonts named `Manrope.ttf`, `NotoSansJP.ttf`, `NotoSansSC.ttf` and `NotoSansKR.ttf`. Run `python3 Tools/fonts.py --check` for a source check of the passenger and route tables. Rebuild every affected player before staging again.

### Offline Ōtemachi demo

Use `DemoWindows` and `DemoMac` for a separate QA build. These methods set `NSJ_OTEMACHI_DEMO` for the player only, default to `Builds/Demo` and copy [Demo-journey.txt](Demo-journey.txt). Use a fresh build root. The following example runs the shared project tests, builds both players and produces local archives. For Windows alone, omit the Mac build and add `--windows-only` to the demo packaging command.

```sh
set -eu
UNITY="/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity"
export NSJ_BUILD_ROOT="$PWD/Builds/Demo-$(git rev-parse --short HEAD)"
mkdir -p "$NSJ_BUILD_ROOT/Verification"
for suite in EditMode PlayMode; do
  "$UNITY" -batchmode -noaudio -nsj-offline -projectPath "$PWD" \
    -runTests -testPlatform "$suite" -testFilter Shiosai \
    -testResults "$NSJ_BUILD_ROOT/Verification/$suite.xml" \
    -logFile "$NSJ_BUILD_ROOT/$suite.log"
done
"$UNITY" -batchmode -noaudio -nsj-offline -quit -projectPath "$PWD" \
  -buildTarget StandaloneWindows64 -executeMethod Shiosai.Editor.DesktopBuild.DemoWindows \
  -logFile "$NSJ_BUILD_ROOT/Windows.log"
"$UNITY" -batchmode -noaudio -nsj-offline -quit -projectPath "$PWD" \
  -buildTarget StandaloneOSX -executeMethod Shiosai.Editor.DesktopBuild.DemoMac \
  -logFile "$NSJ_BUILD_ROOT/macOS.log"
python3 -B Tools/steam_release.py demo --builds "$NSJ_BUILD_ROOT" --out "$NSJ_BUILD_ROOT/Packages"
python3 -B Tools/steam_release.py verify --out "$NSJ_BUILD_ROOT/Packages"
```

The `demo` command checks the guide, rejects Steam identity files and compiled host/client flags, and produces `Next-Station-Japan-Demo-*.zip` archives without SteamPipe scripts.

From 0.7.5 the full game can read the local demo journal. The packager checks the following strings in the compiled gameplay assembly for **both** desktop targets. A marker appended outside the managed payload fails verification.

| Player | `OtemachiDemo` preference prefix | `nsj-demo-journal-v1` marker |
| --- | --- | --- |
| Offline demo and Steam demo | Required | Required |
| Local full game and Steam full game | Required | Forbidden |
| Steam Playtest | Forbidden | Forbidden |

The verifier uses the packaged version for [rollback checks](InstallRehearsal.md). Through 0.7.4 only the demo contains the prefix and no player contains the marker.

Test both extracted demo players. Confirm the selector and journal offer exactly the full Marunouchi, Tōzai, Chiyoda and Mita routes. Walk all three transfers from Marunouchi, ride a stop and get off to earn a stamp. Try the Shiosai day pass, gate and station stamps. Restart and confirm the demo has its own progress with no lobby, voice or Steam Cloud access.

Keep the Unity company and product names (`Shiosai Works` and `Next Station: Japan`) and Mac bundle identifier (`jp.shiosai.nextstation`) consistent across both editions. Use separate install directories. Under the same disposable OS account, run the [manual stamp copy check](WindowsQA.md#copy-demo-stamps-by-hand) on Windows and macOS. Use the silent launcher for the appropriate OS. Verify that only an explicit confirmation in the full game adds the missing stamps. File checks alone cannot establish this behaviour.

Staging and `verify` check both `app.info` and Unity’s serialized company and product names in `globalgamemanagers`. For players from 0.7.5 onward, they also check the compiled save keys in `Shiosai.dll`. These include the journal and numbered slots, journey and stamp counters, the appropriate edition’s profile names and, in online editions, both Cloud filenames. The full game must contain both demo lookup keys. A missing key can make existing progress appear empty after an update. Investigate any mismatch before distributing a player. For an intentional change, plan a migration and [rehearse the update and rollback](InstallRehearsal.md). The presence of a key cannot prove which profile the running game uses.

For 0.8.7, compare the local `Builds/ThresholdDemo` and `Builds/ThresholdTest` players with the [offline Mac example](DemoStamps.md#reading-the-numbers). Confirm all missing stamps start unchecked. Pressing **Enter** alone must leave both journals unchanged. Select a ticket without a service and check that copying it leaves the **Tokyo rail services** counter unchanged. Reopen the list and confirm that even a single remaining mark requires a new selection. [Roll back to 0.8.6](InstallRehearsal.md) with `Builds/MitaDemo` and `Builds/MitaTest` and check the same default. Earlier comparisons use 0.8.5 under `Builds/TailorDemo` and `Builds/TailorTest`, and 0.8.4 under `Builds/GazeDemo` and `Builds/GazeTest`. The 0.8.2 players under `Builds/LumenDemo` and `Builds/LumenTest` used the former default of selecting every missing stamp. Before release, test [changes during review](DemoStamps.md#if-the-review-closes) on the private branch and record [two-account tests](SteamReadiness.md#demo-stamp-copy) on each target.

Use the separate [Steam demo workflow](DemoDeployment.md) for distribution testing. No Steam demo App ID or signup has been configured. Keep these ZIPs for local testing. A public demo needs a separate associated App ID, its own depots, a reviewed distribution build path, a matching Content Survey and the Steamworks demo checklist. Never substitute the base game's IDs. [Valve's demo setup](https://partner.steamgames.com/doc/store/application/demos)

### Commercial release

**On a fresh checkout**, run the local Mac and Windows build checks in the same isolated working copy before recording a commercial fingerprint. The first Windows target switch in Unity 6000.7.0f1 can rewrite UnityConnectSettings and generate dedicated server settings. Even a change to whitespace in texture metadata changes the digest. In the 0.6.6 rehearsal, the first staging attempt stopped on a changed digest. After inspecting the generated files, we started a new run on the imported projects and repeated both test suites and both player builds for each edition. If a fingerprint changes, inspect the diff before restarting. Never edit a saved fingerprint to make an older build pass.

For a **commercial** candidate, finish package restoration and any Unity import changes first, then start from a clean revision and a fresh output root. Update the bundle version and player guide together. Set `NSJ_STEAM_APP_ID`, `NSJ_WINDOWS_DEPOT` and `NSJ_MAC_DEPOT` to the assigned values. Run this block in a fresh shell script from the repository root.

```sh
set -eu
: "${NSJ_STEAM_APP_ID:?Set the actual game App ID}"
: "${NSJ_WINDOWS_DEPOT:?Set the Windows depot ID}"
: "${NSJ_MAC_DEPOT:?Set the Mac depot ID}"
UNITY="/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity"
export NSJ_STEAM_APP_ID
export NSJ_BUILD_ROOT="$PWD/Builds/Steam-$(git rev-parse --short HEAD)-$(date -u +%Y%m%dT%H%M%SZ)"
python3 -B Tools/steam_release.py begin --builds "$NSJ_BUILD_ROOT"
for suite in EditMode PlayMode; do
  "$UNITY" -batchmode -noaudio -nsj-offline -projectPath "$PWD" \
    -runTests -testPlatform "$suite" -testFilter Shiosai \
    -testResults "$NSJ_BUILD_ROOT/Verification/$suite.xml" \
    -logFile "$NSJ_BUILD_ROOT/$suite.log"
done
"$UNITY" -batchmode -noaudio -nsj-offline -quit -projectPath "$PWD" \
  -buildTarget StandaloneWindows64 -executeMethod Shiosai.Editor.DesktopBuild.SteamWindows \
  -logFile "$NSJ_BUILD_ROOT/Windows.log"
"$UNITY" -batchmode -noaudio -nsj-offline -quit -projectPath "$PWD" \
  -buildTarget StandaloneOSX -executeMethod Shiosai.Editor.DesktopBuild.SteamMac \
  -logFile "$NSJ_BUILD_ROOT/macOS.log"
```

`begin` records the UTC start time and a digest of the file names and contents in `Assets`, `Packages`, `ProjectSettings`, `Licenses`, `Docs/First-journey.txt`, `Docs/Demo-journey.txt` and `Docs/Playtest-journey.txt` in `Verification/SteamRun.json`. It refuses an old player or previous verification records. Keep the builder clock synchronized. Commercial staging checks the digest again and requires the XML test windows to fall between this start and the first build receipt's modification time. Preserve the original files and timestamps. If a test fails, an import rewrites source files or a receipt is missing, resolve the cause and start a fresh run. Local and demo staging accept the shared test reports without this commercial freshness check.

[ReleaseBuild.cs](../Assets/Editor/ReleaseBuild.cs) uses a [per-build define](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/BuildPlayerOptions-extraScriptingDefines.html) named `NSJ_STEAM_RELEASE` and adds `nsj-steam.txt` via [Unity's StreamingAssets build callback](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Build.BuildPlayerContext.AddAdditionalPathToStreamingAssets.html). Commercial builds disable the local host and client switches. Preserve each `Verification/Steam*.json` receipt alongside the build folders. The receipt binds the expected ID, platform, project version, Unity version and gameplay assembly digest. This detects accidental build mixing. It does not authenticate an account, prove a purchase or establish which Git revision the XML tests exercised.

## Sign and verify on the target systems

### Windows x64 native files

Keep all 19 native files emitted by this Unity build. The launcher imports `UnityPlayer.dll` and `VCRUNTIME140.dll`. The engine also imports `DSTORAGE.dll`, `MSVCP140.dll` and `VCRUNTIME140_1.dll`. An installed developer runtime can hide missing libraries on the build PC. Retain Unity's complete Visual C++ runtime set, DirectStorage pair, D3D12 core, Mono helpers, crash handler, Steam and Burst plug-ins in their original locations.

Staging and standalone `verify` check the expected native paths, x64 PE32+ file types, section and certificate table bounds, entry points, exported module names where present, and the Unity engine version on the launcher, player and crash handler. Recheck `WINDOWS_NATIVE` and these layout assumptions after an engine or native plug-in upgrade. Replace damaged files with a complete fresh build.

Have the publisher sign and timestamp the player using its release process. The packaging tool cannot verify signature authenticity or publisher identity. Check both on a clean Windows PC and test the installed game's launch, save path, Steam Overlay, controller navigation, frame pacing and clean uninstall.

### Mac language resources and signing order

The direct Mac builder creates ten language folders under `Contents/Resources` for `en`, `zh-Hans`, `ru`, `es-ES`, `pt-BR`, `de`, `fr`, `ja`, `pl` and `ko`. Each `InfoPlist.strings` keeps the display name **Next Station Japan**. Full and Playtest players include [localized microphone usage descriptions](../Assets/Editor/MacLanguages.txt) for optional nearby voice chat. Both demos omit the usage key from the base plist and all localized files. This leaves the shared commercial entitlement template unchanged. Confirm the demos never request access. Mac language preferences control the OS prompt independently of the game's language menu. [Apple’s localized property lists](https://developer.apple.com/library/archive/documentation/General/Reference/InfoPlistKeyReference/Articles/AboutInformationPropertyListFiles.html) and [Finder display names](https://developer.apple.com/library/archive/documentation/General/Reference/InfoPlistKeyReference/Articles/CoreFoundationKeys.html)

[MacBundle.cs](../Assets/Editor/MacBundle.cs) supplies transient metadata for Unity Localization 2.0.0’s order-1 preprocessor, then removes it at order 2 before the package’s Xcode-only postprocessor runs. Recheck that order after a package upgrade. The direct builder adds the resources after Unity returns, reseals the outer ad hoc signature on macOS and runs strict verification before issuing a commercial receipt. Build on macOS for these checks. Staging compares all ten language files with the passenger language list and the current translations. Rebuild older apps before staging them with this tool. Do not edit a signed release to retrofit translations. [Unity build preprocessing](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/build/ipreprocessbuildwithreport) and [Apple code signing](https://developer.apple.com/library/archive/documentation/Security/Conceptual/CodeSigningGuide/Procedures/Procedures.html)

On macOS, Valve requires new releases to be 64-bit and notarized. Review [Valve's Mac guidance](https://partner.steamgames.com/doc/store/application/platforms) with [Unity's signing instructions](https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/apple-mac/macos-delivery/macos-building-notarization/macoscodesigning). A local ad hoc signature is insufficient. The [entitlement template](../Steam/macOS.entitlements) is specific to the Steam build. Review it against the actual Unity Mono runtime, Steam Overlay and [microphone access](https://developer.apple.com/documentation/BundleResources/Entitlements/com.apple.security.device.audio-input). Keep the hardened runtime enabled and limit exceptions to those the game requires. [Apple hardened runtime](https://developer.apple.com/documentation/security/hardened-runtime)

Sign nested libraries, native plug-ins and bundles first, then the outer app, using the publisher's Developer ID Application identity and secure timestamps. Apply the reviewed entitlements to the app executable. **Check the signed app before notarization.** Run `codesign --display --entitlements - --xml "$NSJ_BUILD_ROOT/macOS/Next Station Japan.app"` and compare it with the [template](../Steam/macOS.entitlements). For the game, Playtest and Steam demo, commercial staging requires `com.apple.security.cs.allow-jit` for Mono alongside the Steam Overlay and audio keys. All four must be Boolean true. If a key is missing, correct the signing step and sign again. Local QA builds retain their ad hoc signature checks.

Submit the signed application for Apple notarization and staple the accepted ticket to the final app before packaging. Record the submission ID privately. [Apple notarization](https://developer.apple.com/documentation/security/notarizing-macos-software-before-distribution) and [verification](https://developer.apple.com/documentation/security/resolving-common-notarization-issues)

## Stage SteamPipe

The staging tool compares the chosen App ID with the corresponding exported value. It rejects an ID already configured for another product. If you export the [game, demo and Playtest depot variables](../Tools/steam_release.py), it also catches a depot assigned to a different product or operating system and a mismatch with the selected depot. These comparisons need no connection. You still need to check the assignments in Steamworks. Verification of an existing package reads the saved manifest independently of the environment.

In the same shell environment, point `NSJ_BUILD_ROOT` at the signed output. Staging verifies both nonempty passing Unity test assemblies, the app identity and receipts, licenses, guide, native libraries and required player data. The Mac checks include the bundle identifier and version, executable name and permissions, arm64 binaries, signature, Developer ID, Steam and microphone entitlements, stapled ticket and Gatekeeper assessment.

The version and target checks use the serialized metadata and Mono assembly literals observed in this project's pinned Unity release. Recheck these assumptions on engine upgrades. Staging rejects links, unexpected documents and common credential, lab and debugging files. Review the complete manifest and the actual contents for private material before transfer. File names cannot detect secrets embedded in an otherwise allowed file. The test window, local digests and receipts guard against accidental mixups. They do not authenticate a build or test run. Keep the builder and the original evidence under publisher control.

```sh
python3 -B Tools/steam_release.py steam --builds "$NSJ_BUILD_ROOT" \
  --windows-depot "$NSJ_WINDOWS_DEPOT" --mac-depot "$NSJ_MAC_DEPOT" \
  --out "$NSJ_BUILD_ROOT/Preview"
python3 -B Tools/steam_release.py verify --out "$NSJ_BUILD_ROOT/Preview"
```

The output includes `content/Windows`, `content/macOS`, OS-specific depot VDFs, `scripts/app_preview.vdf`, ZIP archives, `manifest.json` and `SHA256SUMS`. The ZIPs and verification files sit outside the depot mappings. The `verify` command checks the expected platform and ZIP sets, checksums and SteamPipe instructions against the manifest, including preview mode and any explicitly requested upload script. The optional `--windows-only` flag omits the Mac depot. Omit `--mac-depot` in that case. This option can validate a Windows candidate independently and gives no evidence of macOS readiness.

### Check products together

When staging more than one edition from the same revision, keep each product’s original `Windows` and, when staged, `macOS` players with its `Verification` and `Preview` directories in its own build root. Check those roots together before upload. Omit the demo or Playtest flag if that product is outside this release.

```sh
python3 -B Tools/check_steam_set.py --full "$NSJ_BUILD_ROOT" --demo "$NSJ_DEMO_ROOT" --playtest "$NSJ_PLAYTEST_ROOT"
```

This repeats the [builder checks](#recheck-the-builders-evidence) for each preview and compares the source hashes, version, referenced base and demo apps and assigned IDs across products. Repeat with `--candidates` after staging the matching `Candidate` directories. For an offline rehearsal only, pass `--rehearsal` with the rehearsal’s `Steam`, `SteamDemo` and `SteamPlaytest` roots. The ordinary check rejects the project’s rehearsal IDs. Confirm ownership and assignment separately in Steamworks.

### Recheck the builder’s evidence

For the game, demo and Playtest, portable `verify` requires an explicit preview or upload mode, a run start and source digest, and separate Edit Mode and Play Mode summaries with positive pass counts and distinct XML digests. A copied package alone can establish only that the summaries are present and well formed. Keep private notes and account details out of `SteamRun.json`. Staging accepts only the two fields written by `begin`.

On the original builder checkout, add `--builds` to compare the preview with the retained evidence before handoff. Use the same build root and source tree as the commercial run.

```sh
python3 -B Tools/steam_release.py verify --out "$NSJ_BUILD_ROOT/Preview" --builds "$NSJ_BUILD_ROOT"
```

Commercial staging and `verify --builds` recalculate the source fingerprint, reopen both XML reports and match their time window, counts and digests. The platform receipts cover the engine, version, App ID and gameplay assembly. Since 0.10.28 the verifier also compares file paths and SHA-256 digests for the entire staged depot against the original player for each included platform. This catches, for example, a stale texture stream in a repacked ZIP even when the gameplay assembly still matches.

Keep the original signed and stapled Mac player unchanged after staging. The comparison ignores timestamps, Finder `.DS_Store` files and Unity’s top-level `Next Station Japan_BackUpThisFolder_ButDontShipItWithYourGame` directory. If files differ, inspect the named paths and stage a fresh preview from the intended build. Keep a trusted copy of the evidence. These local records are unsigned and cannot establish the authenticity of the originals.

For a candidate, use `--out "$NSJ_BUILD_ROOT/Candidate"` with both `--builds "$NSJ_BUILD_ROOT"` and `--reviewed-preview "$NSJ_BUILD_ROOT/Preview"`. Verify the publisher signature, Steam installation and real account access separately. Local QA and rollback packages continue to use plain `verify` without the original build folders.

### Match a candidate to its reviewed preview

Offline rehearsal IDs work only in previews. The individual builder and verifier reject upload candidates using any of the nine rehearsal numbers, including linked game or demo IDs. Rebuild with the assigned IDs and review a fresh preview. Editing a manifest cannot update a compiled App ID.

Keep the preview folder intact. For the game, demo and Playtest, `--upload-script` requires a verified preview-only package at `$NSJ_BUILD_ROOT/Preview` by default. If you staged elsewhere, pass `--reviewed-preview PATH` to the candidate command. Use the same product, app, depots, version, test reports, source run, player files and preview scripts. A change requires a fresh preview and review. ZIP container timestamps can differ between runs.

The candidate's `reviewedPreview` record pins the preview manifest SHA-256 and a digest of the shared release inputs. Plain `verify` checks those inputs against the stored digest. Add `--reviewed-preview` to also verify the original folder and exact manifest. These local checks detect mixups. They cannot establish that a human approved a preview or that SteamCMD ran. Keep a trusted copy of the approved manifest. Restage any older upload candidate that lacks this record.

1. Have the authorized builder install the Steamworks SDK ContentBuilder tools separately. Sign in to SteamCMD interactively outside the checkout. Run `run_app_build` with the absolute path to `scripts/app_preview.vdf`. Preview mode writes its file manifest and logs to `output/`. Verify the install paths and depot assignments against both the local manifests and Steamworks. [Valve SteamPipe documentation](https://partner.steamgames.com/doc/sdk/uploading)
2. After approval, rerun the same staging command with `--upload-script` and a fresh output path such as `$NSJ_BUILD_ROOT/Candidate`. Run `python3 -B Tools/steam_release.py verify --out "$NSJ_BUILD_ROOT/Candidate" --builds "$NSJ_BUILD_ROOT" --reviewed-preview "$NSJ_BUILD_ROOT/Preview"`. Only the explicit candidate mode generates `scripts/app_upload.vdf`. Neither VDF selects a live branch. The builder can then run `run_app_build` on the upload VDF to transfer the reviewed content.
3. Assign the resulting build to a password-protected Steam beta branch. Test clean installs and an update from the previous build using separately entitled Steam accounts on different networks. Archive the Steam build ID, depot manifest IDs, local SHA-256 report, test revision, operating systems, hardware and results. Test a rollback to the previous known-good build on this branch.
4. Exercise public discovery, private invitations while playing and from a cold launch, synchronized trains and transfers, late join, disconnect, migration, a full 16-player session, [capacity checks before joining and full-room retries](Voice.md#check-capacity-before-joining-an-invited-ride), moderation, Steam relay, cloud save restoration and opt-in voice with consenting testers. Verify actual supporter entitlements only if approved products exist. Confirm a returning player can use offline mode with Steam closed. Never use the local network harness as proof of Steam behavior.
5. On the private branch, [test blocked invitations](Voice.md#late-invitation-details-in-085) with three entitled accounts and `-noaudio`. Have a guest invite a third person, who blocks the guest while the offer is open. Once the game sees the block, the card should close without a click. Check that the recipient keeps their ticket and any existing group, that unblocking leaves the old offer closed and that a fresh invitation from the host works. Repeat on cold launch and during play. Record the notification order without account or room identifiers. Leave any unobserved order unverified.
6. During the [17-account trial](Voice.md#check-a-blocked-invitation-after-a-full-room-refusal), block the sender after a full-room refusal. Verify **Try again** disappears when the game sees the block and freeing a place within 90 seconds cannot revive the offer.
7. Submit the store presence first. Include actual game screenshots, honest platform and feature claims, supported languages, AI-generated content disclosures, customer support details and regional pricing. Complete the game build checklist with the intended build on the default branch and the matching package depots. Allow time for review and fixes. The authorized publisher controls the final release in Steamworks. [Review process](https://partner.steamgames.com/doc/store/review_process) and [release checklist](https://partner.steamgames.com/doc/store/releasing)
