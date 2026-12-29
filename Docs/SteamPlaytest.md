# Private Steam Playtest

Use a free, separate Steam Playtest to rehearse shared journeys with invited testers. The publisher controls access in Steamworks. Keep public signup closed for the first group and set the Playtest to **Not Playable** when the test ends. [Valve’s Steam Playtest guide](https://partner.steamgames.com/doc/features/playtest)

**Local rehearsal only.** The 0.5.3 Playtest rehearsal used synthetic IDs. Windows x64 and Apple silicon players built with zero errors and zero warnings after 414 Edit Mode and 26 Play Mode tests passed. The Windows preview passed the package checks. The Mac build still needs publisher signing and notarization. The local evidence belongs in `Builds/PassengerMapTest/Verification/Preview.json`, which Git ignores. No real IDs, Steam sign-in, upload or live access test are recorded. Never submit the dummy VDFs or distribute those ZIPs.

## Separate access from invitations

Give both people access to the same Playtest before the scheduled session. A Steam access grant lets them install the test. An in-game lobby invitation lets them join the same group. Only a subsequent **Travel companion** request enables the mutual marker. Run the [eight-pair pilot](Companions.md#observer-protocol) with separately arranged access so these three steps can be evaluated independently.

Use matching **0.5.3 builds with protocol 16**. The local `PassengerMapTest` and `PassengerMapDemo` ZIPs are for offline evaluation and cannot grant access to the Steam Playtest.

Keep the optional Steam Playtest Friend Invites setting off for this first fixed group. Valve describes it as experimental, with a 30-day Steam friendship requirement and outstanding invitations that survive pausing. Keep access free. [Valve’s Steam Playtest guide](https://partner.steamgames.com/doc/features/playtest)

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
  -buildTarget StandaloneWindows64 -executeMethod Shiosai.Editor.DesktopBuild.SteamPlaytestWindows \
  -logFile "$NSJ_BUILD_ROOT/Windows.log"
"$UNITY" -batchmode -noaudio -nsj-offline -quit -projectPath "$PWD" \
  -buildTarget StandaloneOSX -executeMethod Shiosai.Editor.DesktopBuild.SteamPlaytestMac \
  -logFile "$NSJ_BUILD_ROOT/macOS.log"
```

Keep `Verification/SteamRun.json`, both XML reports and the original `SteamPlaytestWindows.json` and `SteamPlaytestmacOS.json` receipts. The [builder](../Assets/Editor/DesktopBuild.cs) applies both `NSJ_STEAM_RELEASE` and `NSJ_STEAM_PLAYTEST`. Each receipt binds the platform, versions, App ID and assembly hash with `playtest` set to true.

## Stage a local preview

Follow the [signing and notarization steps](SteamDeployment.md#sign-and-verify-on-the-target-systems) before staging. In the same shell, run the following commands.

```sh
python3 -B Tools/steam_release.py steam-playtest --builds "$NSJ_BUILD_ROOT" \
  --windows-depot "$NSJ_STEAM_PLAYTEST_WINDOWS_DEPOT_ID" \
  --mac-depot "$NSJ_STEAM_PLAYTEST_MAC_DEPOT_ID" \
  --out "$NSJ_BUILD_ROOT/Preview"
python3 -B Tools/steam_release.py verify --out "$NSJ_BUILD_ROOT/Preview"
```

For Windows alone, omit the Mac variable check and build, then replace `--mac-depot` and its value with `--windows-only`. This leaves Mac distribution checks outstanding.

Check `Preview/manifest.json` for `steam-playtest`, the Playtest `appId`, the base `fullAppId` and the intended depots. Inspect `scripts/app_preview.vdf` and the staged contents. Only an authorized publisher should proceed through [SteamPipe preview and private distribution](SteamDeployment.md#stage-steampipe) on the **Playtest app**. Generating an upload script requires `--upload-script`, a fresh output directory and the [matching preview](SteamDeployment.md#match-a-candidate-to-its-reviewed-preview) in `$NSJ_BUILD_ROOT/Preview` or at `--reviewed-preview PATH`. Recheck with `python3 -B Tools/steam_release.py verify --out "$NSJ_BUILD_ROOT/Candidate" --reviewed-preview "$NSJ_BUILD_ROOT/Preview"` when using those folder names.

## Verify real access before inviting testers

- Test a clean Steam install with a Playtest grant and with a base-game-only account. Confirm the first can launch the Playtest and the second cannot play. The [startup check](../Assets/Scripts/SteamRides.cs) compares the running App ID with `nsj-steam.txt` and asks Steam for [BIsSubscribed](https://partner.steamgames.com/doc/api/ISteamApps#BIsSubscribed). This client-side check alone cannot prove access control.
- A forced `-nsj-offline` launch should show access instructions and **Quit** only. Separately, interrupt an admitted session and check solo recovery. Verify that the Playtest’s saves and groups stay separate from the base game.
- For the first online check, launch through Steam with `-noaudio` on both machines. Follow the [silent route check](Voice.md#verify-the-steam-route-with-sound-off) at connection and after a host change. A failure to disable and verify direct ICE stops the ride before a socket opens. The local UDP relay tests cannot confirm an actual Steam relay route.
- Sit together on a Tokyo train. Have one passenger hold **B** or **D-pad Up** to open the [pocket guide](Passengers.md). Confirm the other sees the same passenger unfold it and put it away without losing the seat. Repeat after changing appearances. Try ticket 13 to check visibility among commuters at the B1 gates and escalators.
- Keep the [voice trial](Voice.md#check-nearby-voice-separately) separate, with consenting testers on authorized equipment. Confirm opt-in on both machines, a fresh push-to-talk press after focus loss and renewed consent after reconnecting.
- Start a [Steam readiness scorecard](SteamReadiness.md) for the actual Playtest App ID, build ID and platforms. After internal sign-off, have two entitled testers on different networks follow [ticket 11](Playtest-journey.txt). Record invitation, Relay, transfer, retry and save results before expanding the group. Review the paid build separately.
