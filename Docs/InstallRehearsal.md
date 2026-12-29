# Rehearse a desktop update offline

Use [check_install.py](../Tools/check_install.py) before a Steam branch change. It installs two [verified packages](SteamDeployment.md) in a temporary library and exercises the packaged save routines after each version change. It never starts the game, Unity Editor or Steam. The only persistent output is an optional JSON report. **Use only trusted builds.** The console probe runs managed code from both packages with the current user's permissions.

Both local editions passed **0.7.1 → 0.7.2 → 0.7.1 → 0.7.2** followed by a clean reinstall of 0.7.2. The Mac ran the packaged managed code for both the Windows x64 and Apple silicon file sets. The [native Windows rides](WindowsQA.md) remain a separate check.

The local release scripts write both reports under `Builds/HonedTest/Verification/`. Check `Test.json` for the full game and `Demo.json` for the demo. Each report should cover both platform file sets. The table gives fresh filenames for an independent rerun after copying the packages to `Builds/`.

| Edition | 0.7.1 package folder | 0.7.2 package folder | Rerun report in `Builds/` | Expected entries |
| --- | --- | --- | --- | --- |
| Local full | `RelayTest` | `HonedTest` | `FullUpdate-072.json` | 47 |
| Offline demo | `RelayDemo` | `HonedDemo` | `DemoUpdate-072.json` | 14 |

From update through reinstall, both versions used writable slot 0. The paper ticket survived in the local export and simulated remote file. The fixture adds the ninth journey during rollback. Each final passport kept three stamps (`stampBits` equal to 7) and nine journeys.

The full journal covers 29 Tokyo services, 16 transfer tickets, the Ōtemachi walk and the paper ticket. The demo includes four services, eight transfer tickets and the same two souvenirs. Its [ticket 11 preview](WindowsQA.md#check-the-demo-preview) grows from three photographs to four in 0.7.2. It adds no playable ticket or stamp. Check the preview separately in the player.

The earlier 0.6.0 fixture includes the stamped paper ticket `@P`. On both platforms in each edition, 0.5.9 preserved the newer synthetic remote file and used local slot 1. On return, 0.6.0 recovered the souvenir and the newly earned Chiyoda stamp in slot 0. The reinstall exported 47 tokens in the full game and 14 in the demo. The reports distinguish the local paper entry from the simulated cloud copy. The [native Mac run](Otemachi.md#reproduce-the-trip) also earned the paper by walking through the gate and riding to Tokyo.

## Run

Choose an earlier working package and the proposed replacement with a higher dotted numeric version. Use the same edition, App ID, depot IDs and platform set. Supply complete package folders containing `manifest.json`, `content` and the archives. Separate runs cover the game, demo and Steam Playtest. Local QA packages work without commercial IDs.

From the repository root on macOS, for example, run

```sh
python3 -B Tools/check_install_test.py
python3 -B Tools/check_install.py --previous Builds/RelayTest/Packages --current Builds/HonedTest/Packages --report Builds/FullUpdate-072.json
python3 -B Tools/check_install.py --previous Builds/RelayDemo/Packages --current Builds/HonedDemo/Packages --report Builds/DemoUpdate-072.json
```

On Windows use two Windows-only packages produced with `--windows-only`. A Mac app contains a colon in its executable name, which Windows cannot store directly. For example, in PowerShell use

```powershell
py -3 -B Tools/check_install.py --previous Builds/Previous/Preview --current Builds/Candidate/Preview --report Builds/WindowsUpdate-072.json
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
