# Shipping the Ōtemachi demo through Steam

The demo is a separate, single-player application. It uses local demo progress and starts without initializing Steam services. The Steam build carries the demo App ID for release checks. It does not check ownership at launch, so an installed copy can still work outside Steam. The packaging tool works locally and never signs in, uploads, changes a branch or publishes a store page.

For internal ZIP testing without Steam IDs, use the [offline QA workflow](SteamDeployment.md#offline-ōtemachi-demo). The `demo` and `steam-demo` commands expect different builds.

Use the [separate Steam Playtest](SteamPlaytest.md) for pairs of friends. No invitation crosses between products.

## Configure the demo in Steamworks

1. Create the demo from the base game's Steamworks dashboard. Confirm the application type is **Demo** and the associated full game App ID is correct. Record both assigned IDs separately. [Valve's demo setup](https://partner.steamgames.com/doc/store/application/demos)
2. Give the demo a separate install directory and its own OS-specific depots. Check the demo packages include those depots. Set Windows to launch `Next Station Japan.exe` and macOS to launch `Next Station Japan.app`, without development arguments. Leave Steam Cloud disabled for this edition.
3. Prepare the store presence and Content Survey for what the demo actually contains. Show the four Tokyo lines, Ōtemachi on foot, eight transfer tickets and Shiosai. Keep the Shinjuku transfer, online rides, voice and purchases out of demo feature claims. For a standalone demo page, use a demo trailer, at least five demo screenshots and clearly marked demo art. [Demo store requirements](https://partner.steamgames.com/doc/store/application/demos)

## Build from a fresh checkout revision

Use the [pinned editor](../ProjectSettings/ProjectVersion.txt), desktop Mono modules and Python 3.9 or later. Finish importing and close the editor first. Set the four shell variables below to the IDs assigned in Steamworks. The two depot values must belong to the demo. Keep credentials, signing keys and account codes outside the project.

Run from the repository root in a macOS shell. Use a fresh directory for each demo run, separate from the full game, QA builds and network lab. For a Windows-only candidate omit the Mac depot check and `SteamDemoMac` command, then replace the `--mac-depot` option and its value with `--windows-only` at staging.

```sh
set -eu
: "${NSJ_STEAM_APP_ID:?Set the full game App ID}"
: "${NSJ_STEAM_DEMO_APP_ID:?Set the demo App ID}"
: "${NSJ_DEMO_WINDOWS_DEPOT:?Set the demo Windows depot ID}"
: "${NSJ_DEMO_MAC_DEPOT:?Set the demo Mac depot ID}"
export NSJ_STEAM_APP_ID NSJ_STEAM_DEMO_APP_ID
export NSJ_BUILD_ROOT="$PWD/Builds/SteamDemo-$(git rev-parse --short HEAD)-$(date -u +%Y%m%dT%H%M%SZ)"
UNITY="/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity"

python3 -B Tools/steam_release_test.py
python3 -B Tools/steam_release.py begin --builds "$NSJ_BUILD_ROOT"
for suite in EditMode PlayMode; do
  "$UNITY" -batchmode -noaudio -nsj-offline -projectPath "$PWD" \
    -runTests -testPlatform "$suite" -testFilter Shiosai \
    -testResults "$NSJ_BUILD_ROOT/Verification/$suite.xml" \
    -logFile "$NSJ_BUILD_ROOT/$suite.log"
done
"$UNITY" -batchmode -noaudio -nsj-offline -quit -projectPath "$PWD" \
  -buildTarget StandaloneWindows64 -executeMethod Shiosai.Editor.DesktopBuild.SteamDemoWindows \
  -logFile "$NSJ_BUILD_ROOT/Windows.log"
"$UNITY" -batchmode -noaudio -nsj-offline -quit -projectPath "$PWD" \
  -buildTarget StandaloneOSX -executeMethod Shiosai.Editor.DesktopBuild.SteamDemoMac \
  -logFile "$NSJ_BUILD_ROOT/macOS.log"
```

The [builder](../Assets/Editor/DesktopBuild.cs) sets `NSJ_OTEMACHI_DEMO` and `NSJ_STEAM_RELEASE` for each player. Keep both XML test reports, `SteamRun.json`, `SteamWindows.json` and, for Mac, `SteammacOS.json` in the original `Verification` directory. Complete both suites after `begin` and before the first build receipt. The source fingerprint covers Assets, Packages, ProjectSettings, Licenses and both [demo](Demo-journey.txt) and [full game](First-journey.txt) guides. If inputs change or evidence is missing, restart in a new directory.

## Sign and stage a local preview

Follow the [platform signing checks](SteamDeployment.md#sign-and-verify-on-the-target-systems) on the demo players. Sign and timestamp the Windows executable and verify it on a clean PC. The Mac package must pass the project's commercial signature, entitlement, notarization and Gatekeeper checks. The current shared Mac signing profile includes microphone access. Confirm the solo demo never requests microphone permission.

```sh
python3 -B Tools/steam_release.py steam-demo --builds "$NSJ_BUILD_ROOT" \
  --windows-depot "$NSJ_DEMO_WINDOWS_DEPOT" --mac-depot "$NSJ_DEMO_MAC_DEPOT" \
  --out "$NSJ_BUILD_ROOT/Preview"
python3 -B Tools/steam_release.py verify --out "$NSJ_BUILD_ROOT/Preview"
```

Both App ID variables are required at staging and must be distinct. The optional `--app-id` must match the demo variable. Check that `manifest.json` lists `steam-demo`, the demo ID in `appId`, the base ID in `fullAppId` and only the intended demo depots. Compare these values with the dashboard. Local checks cannot confirm ownership or depot assignments.

For 0.7.5 and later the tool requires both the compiled `OtemachiDemo` preference prefix and the diagnostic `nsj-demo-journal-v1`. The full game reads the same prefix to offer [optional stamp copying](Cloud.md#copying-local-demo-stamps), so the prefix alone cannot identify the demo. See the [edition checks](SteamDeployment.md#offline-ōtemachi-demo) for earlier builds.

The tool also checks the absence of local host and client flags, the demo guide, the exact demo ID in `StreamingAssets/nsj-steam.txt` and each receipt's assembly hash. Demo startup skips the full game's runtime Steam ID check. Preserve the original evidence because the offline and Steam demos can have identical gameplay assemblies.

## Check the local demo before Steam testing

Use the 0.8.7 QA packages in `Builds/ThresholdDemo/Packages/` for this rehearsal. Check `Demo-journey.txt` under both `content/Windows` and `content/macOS` against the [source guide](Demo-journey.txt). Repeat the checks on the actual Steam demo after installation.

1. Try [boarding and leaving](SteamDeployment.md#check-boarding-in-both-editions) at Ōtemachi. With **Camera sway** at 50% or 100%, look for a continuous step through an open doorway. Set it to **Off** and check that the view changes instantly. Use a playable demo route for any [store footage](StorePage.md#capture-order).
2. After earning one transfer stamp, [open the preview](WindowsQA.md#check-the-demo-preview). Check the [three photos and transfer guide](SteamDeployment.md#check-the-preview-resources). Of the five interchanges, only Ōtemachi offers a walking transfer in the demo. On side A press **2** for ticket 09. Press **Esc** to return to the guide, then **F** to turn to side B. Press **3** for ticket 12.
3. Compare the keyboard and controller layouts with the [74 reference screens](Ochanomizu.md#verification-on-mac) under `Builds/ThresholdTest/Cards/`. From ticket 12, press **RB** to see 14, **B** to return to side B and **X** to flip to side A. Exit the preview. Check the stamp count and selected ticket. No journey should have started.

With a disposable profile, [roll back to 0.8.6](InstallRehearsal.md) using `Builds/MitaDemo/Packages/`. Look for the gold number on each row and the earlier enlarged view without neighboring ticket buttons. Update and confirm the same stamp still unlocks the 0.8.7 preview.

For comparison, 0.8.5 in `Builds/TailorDemo/Packages/` supports enlargement with only a header shortcut hint. In 0.8.4 under `Builds/GazeDemo/Packages/`, expect the two-sided guide without row enlargement. Check that the original stamp remains in both versions. A separate rollback to 0.7.6 should restore that build’s fourth photo and guide. Update again and check both the new page and the original stamp.

## Review and release

1. Inspect the complete manifest and depot contents for private files. Give the authorized builder `scripts/app_preview.vdf` to preview in SteamCMD. Compare the resulting file list against the two platform directories. ZIP archives, build records and scripts stay outside the depots. [SteamPipe preview behavior](https://partner.steamgames.com/doc/sdk/uploading)
2. After approval, stage again with `--upload-script` and a fresh output path such as `$NSJ_BUILD_ROOT/Candidate`. Keep the [matching preview](SteamDeployment.md#match-a-candidate-to-its-reviewed-preview) in `$NSJ_BUILD_ROOT/Preview` or specify `--reviewed-preview PATH`. Recheck with `python3 -B Tools/steam_release.py verify --out "$NSJ_BUILD_ROOT/Candidate" --reviewed-preview "$NSJ_BUILD_ROOT/Preview"`. The additional `scripts/app_upload.vdf` requires a separate upload by the authorized builder. Neither script sets a branch live.
3. Test the Steam install on a private branch with a demo-only account and an account that also owns the full game. Verify separate install paths, offline launch, all four platforms on foot, ticket 01 through Tokyo and journal persistence after restart. Confirm that online rides, tickets 09–16 and the copy action are unavailable in the demo. Install an update and test rollback.
4. On each OS, use expendable profiles to [test copying demo stamps](WindowsQA.md#copy-demo-stamps-by-hand) in both installation orders. In the full game, confirm every mark starts unchecked. Select one and cancel. On reopening, nothing should be selected and both journals should be unchanged. Copying only a transfer or souvenir must leave the **Tokyo rail services** count unchanged. The demo must retain its originals. Test [account switching and Cloud](Cloud.md#copying-local-demo-stamps) separately on the private branch. Record each platform’s decline, copy and isolation checks under [Demo stamp copy](SteamReadiness.md#demo-stamp-copy). Leave the demo's Cloud setting off.
5. Finish the demo's store and build checklists and submit both for review. If the game is unreleased, publish its Coming Soon page before releasing the demo. After approval and the publisher's release decision, release the demo and republish the base store page. Confirm the demo download button works and the library link reaches the full game. [Valve's demo release steps](https://partner.steamgames.com/doc/store/application/demos)
