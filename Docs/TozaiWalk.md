# From the Tōzai gates to a departing train

**Follow a passenger for 79 seconds at Ōtemachi.** The 0.8.6 recording on the development Mac is `Builds/MitaTest/Uncut/Uncut.mp4`. The silent take follows the B2 ticket hall and stairs to track 4 on B3. Board a Nakano-bound train, walk past two readers and watch the platform slide by on the way to Takebashi.

![Tōzai train drawing up to the player on track 4](TozaiWalk.png)

| Approximate time | What to watch |
| --- | --- |
| 0 s | Pass through the gates under the bilingual Tōzai sign. |
| 4.6 s | Step onto the stairs. Watch the sign above the landing and the passengers on the stairs. |
| 10.8 s | Reach the platform. Look for track 4 and the train approaching on the right. |
| 26 s | The train stops. The doors start to open at 26.8 s. |
| 28 s | Check the destination and departure countdown. The boarding prompt becomes available at 28.2 s. |
| 32 s | Board through the open doorway. The game turns the passenger towards the centre of the car. |
| 40 s | Look left at the passenger in a green jacket holding a pocket guide. |
| 45 s | Look right at the reader in a teal scarf holding a folded newspaper. |
| 54–66 s | Face the platform through the next doorway. |
| 66.3–67.8 s | The doors slide shut. |
| 69.1 s | Watch the platform through the glass as the train pulls out. |
| 74–79 s | The passenger display returns for the first moving stretch towards Takebashi. |

![The boarding prompt and departure countdown at the open door](TozaiPrompt.png)

## What the capture shows

The [recording script](../Tools/UncutProbe.cs) sets up an arriving service before recording. From the first frame the game advances normally, with no further time adjustments. The ×10 beside the [station clock](../Assets/Scripts/Tokyo/TokyoInterface.cs) applies to the simulated time of day. The train and countdown run at the usual game speed. The script follows a set route through the game's collision checks. The passenger display is visible from 28 to 33 seconds and again from 74 seconds.

At 32 seconds the script calls the [same action as the E key](../Assets/Scripts/CompanionBench.cs). [Boarding](../Assets/Scripts/Tokyo/TokyoTrip.cs) instantly places the passenger in the aisle and turns them. The take retains this change in full. The report measures the 2.63 m step and roughly 88° turn separately from walking distance and camera movement.

![Passing the newspaper reader inside the Nakano-bound train at 45 seconds](TozaiReader.png)

The [trace check](../Tools/check_uncut.py) found a single boarding action at frame 960. The 0.8.6 passenger walked 49.89 m before boarding and 9.70 m along the aisle, for 59.59 m in total. The doors closed fully at frame 2,035. The train moved off at frame 2,072 and travelled 19.79 m before the cut, reaching 5.68 m/s. The 0.8.6 export contains 2,370 frames at 30 fps and no audio stream. Both the movie and the trace match the SHA-256 values in `Builds/MitaTest/Uncut/report.json`.

**Compare the readers at 40 and 45 seconds.** The 0.8.5 take in `Builds/TailorTest/Uncut` and the 0.8.4 take in `Builds/GazeTest/Uncut` use the same route. All three `walk.csv` files have identical hashes. The image sequences differ. Compare how the sleeves meet the wrists and how the paper sits in each passenger’s hands. The trace checks where the props appear in the frame. It cannot tell whether those poses look natural.

The 0.8.3 take in `Builds/VistaTest/Uncut` ended at the prompt. Over 960 frames the eye travelled 49.89 m and descended 5.28 m. Its largest movement in one frame was 6.8 cm. The [station reconstruction](Otemachi.md) includes estimates where historical records are incomplete. Fixed recording intervals show the intended pace. They cannot establish hardware performance or whether players can find this route without help.

## Follow the other platforms

Open [Ōtemachi on foot](StationWalk/index.html) from a local checkout. Choose **English** or **日本語**, then select a number or press **←** and **→**. View **08** shows Tōzai track **3**. The film above boards from track **4** on the other side of the island. In the guide, turn back upstairs, continue west to Chiyoda and finish at Mita.

The 16 images follow one 768.59 m walk through the game, including the return passages. The guide rounds distances to the nearest metre. It is for play only. Keep `walk.js` and the numbered JPEGs beside `index.html` when copying the guide. The corresponding Mac capture, route trace and report are under `Builds/MitaTest/Walk/`.

## Verify or repeat

Use a fresh capture directory and a local FFmpeg executable with libx264. The [runner](../Tools/check_uncut.py) builds an isolated Mac player with audio disabled. It records Ultra at 1280 × 720 on Metal, then decodes the exported video to verify 2,370 frames at 30 fps with no audio stream. The temporary image sequence has a 1.2 GB limit and the encoder has a 500 MB limit. Allow separate space for the Unity project and build.

```sh
python3 -B Tools/check_uncut_test.py
python3 -B Tools/check_uncut.py --ffmpeg /path/to/ffmpeg --captures Builds/TozaiTrial
```

Keep `Uncut.mp4`, the per-frame trace `walk.csv` and the hashes and measurements in `report.json` together. The five [trace tests](../Tools/check_uncut_test.py) passed for 0.8.6. They include missing samples, extra camera jumps and premature departures. See `Builds/MitaTest/Verification/UncutTests.log` for this run and `Builds/TailorTest/Verification/UncutTests.log` for 0.8.5.

**Reading the trace.** The report counts from frame zero. The CSV’s `frame` column uses the player’s frame counter. Subtract the first row’s value before looking up a frame in the report. In the trace, `board` means the boarding prompt is available and `used` marks the frame that applies the action. Once aboard, use `travel` and `speed` for the train's motion in metres and metres per second. The carriage stays fixed in the passenger's coordinate system.

The reader checks project the centre of each active reading prop into the camera view. The doorway check tracks the centre of the platform-side opening through departure. Inspect the movie as well to check for obstructions and judge whether the pages and the closing doors are easy to see.
