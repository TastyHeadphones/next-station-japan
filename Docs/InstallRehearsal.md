# Rehearse a desktop update offline

Use [check_install.py](../Tools/check_install.py) before a Steam branch change. It installs two [verified packages](SteamDeployment.md) in a temporary library and exercises the packaged save routines after each version change. It never starts the game, Unity Editor or Steam. The only persistent output is an optional JSON report. **Use only trusted builds.** The console probe runs managed code from both packages with the current user's permissions.

The **0.10.30 Relief** full game and demo passed all five stages against **0.10.29 Balance** on both the macOS and Windows file sets. The full game recovered 47 journal entries with zero writes to the mock remote store. See `Builds/ReliefTest/Verification/Test.json` and `Demo.json`. [Windows playthroughs](WindowsQA.md) still need Windows hardware.

## Unity patch update within 0.10.30

Use `--qa-revisions` to compare two local builds of the same edition with the same game and editor versions. Supply the older package as `--previous` and the newer one as `--current` using the recorded build order. The check records both gameplay assembly hashes in that order and rejects identical assemblies on any tested platform. A difference establishes distinct files. It does not date them or establish a gameplay change by itself. Steam packages are excluded.

Use `--engine-patch` when upgrading the editor at a fixed game version. It reads the Unity version from the verified players and requires a newer final patch or revision in the same Unity series. The normal command still requires an increasing game version. Both modes reject mixed Unity versions inside a desktop package. Reports identify the Unity version at each step.

The local TempleWave and EditorSync runs compared Unity 6000.7.0f1 with 6000.7.1f1 for both editions. The update replaced 142 Windows files and 140 Mac files in each edition. The managed save probes produced identical bytes across platforms at every step and recovered 47 journal entries in the full game and 14 in the demo. The full game also restored a fresh profile from two simulated Cloud files with zero remote writes. These checks run against disposable installs. Native Windows gameplay and real Steam Cloud still need separate tests.

Direct upgrades from 0.10.29 Balance to the new 0.10.30 packages passed the same five steps for both editions and platforms. The local EditorSync folder holds `Test-Upgrade.json` and `Demo-Upgrade.json` for those runs, alongside `Test-Patch.json` and `Demo-Patch.json` for the same-version comparison.

To repeat the patch comparison with the retained local packages, use new report names each time.

```sh
run=Builds/EditorSync.5TYfmG
for edition in Test Demo
do
  python3 -B Tools/check_install.py --engine-patch \
    --previous "Builds/TempleWave/$edition/Packages" \
    --current "$run/Players/$edition/Packages" \
    --report "$run/$edition-PatchRepeat.json" || exit 1
done
```

## Recover a fresh profile

Rehearse **0.10.29 → 0.10.30 → 0.10.29 → 0.10.30**, then reinstall 0.10.30. Run the [two commands](#run) separately and check all five stages on both platform file sets. After reinstall expect 47 journal entries in the full game and 14 in the demo, with nine journeys and three seaside stamps in each.

After the clean reinstall, the full game probe opens a blank profile with only two simulated remote files. It checks the result through the packaged save routines, reopens the local copy and rejects any write to remote storage. Check `remoteOnlyRecovery` on the last step for all 47 entries and zero writes. The offline demo skips this check. Real Steam Cloud setup, account isolation, conflicts and sync on another machine still require entitled accounts.

Separately, keep a real 0.10.29 save with only transfer ticket **01** stamped in each edition. After updating, [check the returning title card](WindowsQA.md#check-the-returning-title-card). Expect **13 Shimbashi** in the full game and **02 Hibiya** in the demo. Open the suggested ticket with **K** and return without starting it. Both versions should retain that suggestion through rollback and restore. In both versions check that the ticket shows each leg’s stop count separately from its track number. Confirm only 01 is stamped after each restart.

In the demo, check that the stamp still unlocks the ticket book preview. Finish that ticket again to [test the four arrival rows](WindowsQA.md#try-all-four-rows-on-the-arrival-platform). Since 0.10.25, **RB** should open the leaflet with no station selected. Press **A** to focus Shinjuku and check **View ticket** beside **No. 09**. Return to the platform and confirm the collected stamps are unchanged.

## Check group compatibility

Run this separately on an authorized [Steam test branch](SteamPlaytest.md). The installer tests files and journals only. Both 0.10.29 and 0.10.30 use protocol **19** for standard groups and **32787** for the private Ōtemachi pair sample. The game also checks the version in the Steam lobby tag. For comparison, 0.10.25 used **18** and **32786** respectively. The demo is offline.

Use the same app, build and launch mode on both machines. Try [joining a host on foot at Ōtemachi](Voice.md#arriving-on-foot-at-otemachi). Roll back only one participant and verify that the game rejects a Steam lobby with a mismatched version, even by invitation. A local protocol check alone cannot establish this. A standard Playtest guest must also stay out of a pair session. Bring both players back to the same build and mode, create a new group and check that a fresh invitation works.

## Earlier update checks

The **0.10.29 Balance** full game and demo passed all five stages against **0.10.28 Glance** on both the macOS and Windows file sets. The full game recovered 47 journal entries with zero writes to the mock remote store. See `Builds/BalanceTest/Verification/Test.json` and `Demo.json`. [Windows playthroughs](WindowsQA.md) still need Windows hardware.

The **0.10.28 Glance** full build and demo passed all five local file checks against **0.10.27 Drape** on macOS and Windows archives. The full build recovered 47 entries from the simulated remote store with zero remote writes. See `Builds/GlanceTest/Verification/Test.json` and `Demo.json`. Native Windows runs, Steam Cloud and real lobby invitations remain outstanding.

The **0.10.27 Drape** full build and demo passed all five stages against **0.10.26 Contour** on both sets of files. The final full build recovered all 47 entries with no simulated remote writes. See `Builds/DrapeTest/Verification/Test.json` and `Demo.json` on the development Mac. [Windows playthroughs](WindowsQA.md) still need Windows hardware.

Both 0.10.26 editions passed all five stages on the macOS and Windows file sets using 0.10.25 for rollback. Recovery from the simulated remote files restored all 47 entries in the full game with no remote writes. See `Builds/ContourTest/Verification/Test.json` and `Demo.json`. These checks ran locally on the development Mac. [Windows playthroughs](WindowsQA.md) still need Windows hardware.

The **0.10.24 → 0.10.25** reports in `Builds/TressTest/Verification/` cover all five stages on both platform file sets. After reinstall, `Test.json` records 47 entries and `Demo.json` records 14. Both retain nine journeys and all three seaside stamps. Both full-game file sets recovered all 47 entries from the simulated remote store with zero writes.

The **0.10.23 → 0.10.24 → 0.10.23 → 0.10.24** check used Roots and Pace. The development Mac completed all five stages for both editions on the Windows and Mac file sets. In `Builds/PaceTest/Verification/`, `Test.json` records 47 journal entries and `Demo.json` records 14 after reinstall. Both retained nine journeys and all three seaside stamps. Both full-game file sets recovered 47 entries with zero simulated writes.

Rehearse **0.8.7 → 0.8.8 → 0.8.7 → 0.8.8** followed by a clean reinstall of 0.8.8. Use separate synthetic journals for the full game and demo. On a Mac, the check runs the packaged managed code from both Windows x64 and Apple silicon file sets. The [native Windows rides](WindowsQA.md) remain a separate check.

The 0.8.8 file checks passed all 20 steps on the development Mac. Both editions retained their separate test journals through rollback, restore and clean install. See `Builds/CursorTest/Verification/Test.json` for the full game and `Demo.json` in the same folder for the demo. Require both platform file sets in each report. From update onward look for the paper ticket in both stores. Expect one fewer entry at update because the test earns Chiyoda during rollback. From rollback onward require the counts below, writable slot 0, nine journeys and three seaside stamps. The table gives separate output filenames for reruns.

| Edition | 0.8.7 package folder | 0.8.8 package folder | Rerun report in `Builds/` | Expected entries |
| --- | --- | --- | --- | --- |
| Local full | `ThresholdTest` | `CursorTest` | `FullUpdate-088.json` | 47 |
| Offline demo | `ThresholdDemo` | `CursorDemo` | `DemoUpdate-088.json` | 14 |

The full journal covers 29 Tokyo services, 16 transfer tickets, the Ōtemachi walk and the paper ticket. The demo includes four services, eight transfer tickets and the same two souvenirs. The three Shiosai stamp bits use a separate passport.

**Check older demo saves by hand.** The [Mac copy test](DemoStamps.md#reproduce-the-mac-check) uses a matching pair of editions. The save rehearsal keeps the editions separate. Under a disposable OS login, [test the copy action](WindowsQA.md#copy-demo-stamps-by-hand) using a 0.8.7 demo save and the 0.8.8 full game. Check that no stamps are selected. Select a subset, confirm the copy and check that the other stamps remain available and unchecked. Roll the full game back to 0.8.7. It should offer only the missing stamps, still unchecked. **Cancel** without saving. Update to 0.8.8 again and check the same remaining marks appear unchecked.

To test the former default separately, roll back to 0.8.2. That version should select all missing stamps. Cancel the copy and confirm an update to 0.8.8 restores the empty selection.

The service row reads **Tokyo rail services** in 0.8.2 through 0.8.8, **Rail services** in 0.7.9 and **Lines** in 0.7.5. The [demo marker](SteamDeployment.md#offline-ōtemachi-demo) and the copy action both date to 0.7.5. A rollback to 0.7.4 should retain copied progress without offering another copy. Test the [demo preview](WindowsQA.md#check-the-demo-preview) and [two-person postcards](SteamPlaytest.md#try-sitting-together) separately.

**Check the change in the players.** Open the [demo preview](DemoDeployment.md#check-the-local-demo-before-steam-testing) after each update. In 0.8.7 use the controller pointer to choose a row. In 0.8.8 tap down twice on the D-pad and look for a single gold row. The stamp should persist across versions. In the full game check that the same journal opens after each change.

## Earlier rehearsals

The 0.8.5 → 0.8.6 reports are `Builds/MitaTest/Verification/Test.json` and `Demo.json`. Both Windows and macOS file sets completed five phases. After reinstall the full journal had 47 entries and the demo had 14. All four results retained writable slot 0, nine journeys, all three seaside stamps and the paper ticket in the local and simulated remote stores.

The earlier 0.8.4 → 0.8.5 results are in `Test.json` for the full game and `Demo.json` for the demo under `Builds/TailorTest/Verification/`. In both editions and on both sets of files, the paper ticket survived every step from update through reinstall in both the local export and the simulated remote file. The writable slot stayed at 0. Both editions retained nine journeys and all three seaside stamps from rollback onward.

For comparison, see the 0.8.3 → 0.8.4 reports in `Builds/GazeTest/Verification/`.

The 0.8.2 → 0.8.3 rehearsal in `Builds/VistaTest/Verification/` covered update, rollback, restore and clean reinstall for both editions and platform file sets. From rollback onward the reports record 47 full-game entries or 14 demo entries, writable slot 0, nine journeys and all three seaside stamps.

The 0.8.1 → 0.8.2 → 0.8.1 → 0.8.2 rehearsal and clean reinstall passed for both platform file sets in both editions. The reports in `Builds/LumenTest/Verification/` record 47 full-game and 14 demo journal entries from rollback onward, with nine journeys, three seaside stamps and writable slot 0. The save rehearsal does not open the stamp chooser.

The 0.8.0 → 0.8.1 → 0.8.0 → 0.8.1 rehearsal and clean reinstall passed for both platform file sets and both editions. The reports in `Builds/GripTest/Verification/` show writable slot 0, the paper ticket in both stores, nine journeys and all three seaside stamps after rollback.

Both editions also passed the earlier 0.7.9 → 0.8.0 → 0.7.9 → 0.8.0 rehearsal and a clean reinstall of 0.8.0. The reports are under `Builds/AutumnTest/Verification/`.

**Earlier evidence.** Both editions passed 0.7.7 → 0.7.8 → 0.7.7 → 0.7.8 and a clean reinstall of 0.7.8. See `Builds/SatinTest/Verification/`. Both editions passed 0.7.6 → 0.7.7 → 0.7.6 → 0.7.7 and a clean reinstall of 0.7.7. See `Builds/EnamelTest/Verification/`. Both local editions passed 0.7.5 → 0.7.6 → 0.7.5 → 0.7.6 and a clean reinstall of 0.7.6. See `Builds/DetailTest/Verification/`. Both also passed 0.7.4 → 0.7.5 → 0.7.4 → 0.7.5 and a clean reinstall of 0.7.5. See `Builds/StampTest/Verification/`. The 0.7.3 → 0.7.4 rehearsal under `Builds/PortraitTest/Verification/` and 0.7.2 → 0.7.3 under `Builds/BenchTest/Verification/` also passed update, rollback, restore and reinstall. Both platform file sets retained the paper ticket, nine journeys and three seaside stamps. The 0.7.1 → 0.7.2 reports under `Builds/HonedTest/Verification/` also recorded writable slot 0 and `stampBits` equal to 7.

The earlier 0.6.0 fixture includes the stamped paper ticket `@P`. On both platforms in each edition, 0.5.9 preserved the newer synthetic remote file and used local slot 1. On return, 0.6.0 recovered the souvenir and the newly earned Chiyoda stamp in slot 0. The reinstall exported 47 tokens in the full game and 14 in the demo. The reports distinguish the local paper entry from the simulated cloud copy. The [native Mac run](Otemachi.md#reproduce-the-trip) also earned the paper by walking through the gate and riding to Tokyo.

## Run

Choose an earlier working package and the proposed replacement with a higher dotted numeric version. Use the same edition, App ID, depot IDs and platform set. Supply complete package folders containing `manifest.json`, `content` and the archives. Separate runs cover the game, demo and Steam Playtest. Local QA packages work without commercial IDs. For commercial releases, [verify each package on its builder](SteamDeployment.md#recheck-the-builders-evidence) first. The rollback test checks the portable archives independently and does not compare them with the original player folders.

From the repository root on macOS, for example, run

```sh
python3 -B Tools/check_install_test.py
python3 -B Tools/check_install.py --previous Builds/BalanceTest/Packages --current Builds/ReliefTest/Packages --report Builds/FullUpdate-01030.json
python3 -B Tools/check_install.py --previous Builds/BalanceDemo/Packages --current Builds/ReliefDemo/Packages --report Builds/DemoUpdate-01030.json
```

The [paired Windows kit](WindowsQA.md#send-both-editions-together) covers two editions of a single version. Rollback requires two versions of the same edition. On Windows use two Windows-only packages produced with `--windows-only`. A Mac app contains a colon in its executable name, which Windows cannot store directly. For example, in PowerShell use

```powershell
py -3 -B Tools/check_install.py --previous Builds/Previous/Preview --current Builds/Candidate/Preview --report Builds/WindowsUpdate-01030.json
```

Python 3.9 or later and the pinned editor's standalone Mono tools are needed. If automatic discovery fails, pass `--mono-home PATH` pointing to the `MonoBleedingEdge` directory with `bin/mono` or `bin/mono.exe`, `lib/mono/4.5/mcs.exe` and `lib/mono/4.5/Facades/netstandard.dll`. On macOS these tools live under `Unity.app/Contents/Resources/Scripting`. The destination of `--report` must be a new file outside both packages. By default all packaged depots run. Use `--platform Windows` or `--platform macOS` to narrow the rehearsal after both packages pass full verification.

## What constitutes a pass

Each phase checks every installed file's SHA-256 and executable bits against the intended depot, preserving a simulated passenger note in a library path with spaces and Japanese characters. Only obsolete files from the prior manifest are removed. Each save check starts in a fresh Mono process. When both depots run, their synthetic save files must be byte-identical at every phase.

| Phase | Files and progress |
| --- | --- |
| Clean | Install the earlier depot, merge different local and simulated remote stamps, and retain the larger journey count. |
| Update | Replace changed files, add new files, remove retired files and reload the old journal. Add every route and ticket except line C. Any lost stable ID fails the run. |
| Rollback | Restore the earlier depot and earn C. When the earlier reader encounters newer IDs, it must preserve the original journal, use numbered local slot 1 and leave the simulated remote file untouched. In this case `Unverified` is expected. |
| Restore | Upgrade again. Combine all entries, including C and every newer ticket, in slot 0. The passport must contain all three stamps and nine journeys. |
| Reinstall | Remove every managed file, verify only the simulated passenger note remains, then reinstall the new depot from scratch and reload the complete progress. |

The [console probe](../Tools/SaveRehearsal.cs) reads the installed route table and constructs the network without native Unity resource calls. It invokes the installed `TransferTickets`, `TravelJournal` and `CloudProgress` code. A separate unknown-ticket case exercises preservation even when both builds have identical catalogs. A disposable directory substitutes for preferences, and an in-memory store substitutes for Steam Remote Storage. Demo runs exercise the underlying save format only. The demo keeps Cloud disabled.

A successful exit creates evidence for a **file-level rehearsal**. Keep the report with the trusted package manifests. Investigate failures before switching a branch. Actual Steam patch delivery, OS preferences, signatures, launching, interrupted updates and [Cloud conflicts](Cloud.md) remain private-branch checks on clean target machines with expendable accounts.
