# Verify a local Windows player on another PC

Use a trusted **local full QA** or **offline demo** build. This check needs Python 3.9 or newer on both machines and a Windows x64 PC with a Direct3D GPU for the two rides. The tester needs no Unity project, Steam account, network connection or Python packages.

## Prepare the kit

Run this from the repository root. Replace the example package directory with the current candidate from [Steam deployment](SteamDeployment.md). Choose a fresh kit directory and a fresh JSON filename for every run.

```sh
python3 -B Tools/check_windows.py --packages Builds/SampleTest/Packages --kit Builds/WindowsQA --report Builds/WindowsPackage.json
```

For the demo, choose the demo package directory and different output names. The command leaves both players closed. It matches the Windows ZIP and every extracted file against the manifest, checks the silent launcher, rejects unexpected paths, links and Steam editions, and verifies the native x64 binaries, engine, game version, assemblies, resources, fonts and edition. The kit holds the original Windows ZIP, manifest, two Python scripts and **Start here.txt**. Omit `--kit` to verify a package without exporting it.

The Windows checker also inspects the managed code in the player. It rejects truncated gameplay assemblies even if the ZIP matches a regenerated manifest. The silent and offline switches must be present in the validated code.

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

## Decide whether the candidate passed

Keep **WindowsQA.json** with the builder’s report. Require matching `zipSha256`, `gameplaySha256`, edition and version, exit code 0, `mode` equal to `windows-play`, and both `passed` and `windowsGameplayVerified` true. A `package-only` report cannot satisfy this check.

The player must initialize the packaged engine and a Direct3D 11 or 12 renderer, avoid recognized runtime, graphics, content and online faults, and exit cleanly twice. The guest counter must advance from zero to one to two. The registry journal must contain first `M`, then both `M` and `T`. This verifies that progress survived a process restart. The report includes the Windows build, renderer API, flags, exit codes and progress checks. It omits account names, paths, raw logs and GPU identifiers. On failure, read `stage`, `failure`, any `logFault` and the local console message. A missing report is inconclusive.

Record visible rendering or control defects separately. The saved line stamps cannot establish the exact stops, picture quality or frame rate. This test leaves Steam installation, entitlement, overlays, Cloud, multiplayer and commercial signing for the publisher’s [Steam checks](SteamReadiness.md).

Run `python3 -B Tools/check_windows_test.py` for simulated package, registry, crash, timeout and evidence checks on either OS. It never launches the game.
