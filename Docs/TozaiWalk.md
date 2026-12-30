# From the Tōzai gates to a departing train

**Follow a passenger for 79 seconds at Ōtemachi.** The 0.8.4 recording on the development Mac is `Builds/GazeTest/Uncut/Uncut.mp4`. The silent take follows the B2 ticket hall and stairs to track 4 on B3. Board a Nakano-bound train, walk past two readers and watch the platform slide by on the way to Takebashi.

![Tōzai train drawing up to the player on track 4](TozaiWalk.png)

| Approximate time | What to watch |
| --- | --- |
| 0 s | Pass through the gates under the bilingual Tōzai sign. |
| 4.6 s | Step onto the stairs. Watch the sign above the landing and the passengers on the stairs. |
| 10.8 s | Reach the platform. Look for track 4 and the train approaching on the right. |
| 26 s | The train stops and the doors start to open shortly afterwards. |
| 28 s | Check the destination, departure countdown and boarding prompt. |
| 32 s | Board through the open doorway. The game turns the passenger towards the centre of the car. |
| 35–50 s | Look across the aisle at a pocket guide and a folded evening newspaper. |
| 54–66 s | Face the platform through the next doorway. |
| 66–69 s | The doors slide shut. Watch the platform through the glass as the train pulls out. |
| 74–79 s | The passenger display returns for the first moving stretch towards Takebashi. |

![The boarding prompt and departure countdown at the open door](TozaiPrompt.png)

## What the capture shows

The [recording script](../Tools/UncutProbe.cs) sets up an arriving service before recording. From the first frame the game advances normally, with no further time adjustments. The ×10 beside the [station clock](../Assets/Scripts/Tokyo/TokyoInterface.cs) applies to the simulated time of day. The train and countdown run at the usual game speed. The script follows a set route through the game's collision checks. The passenger display is visible from 28 to 33 seconds and again from 74 seconds.

At 32 seconds the script calls the [same action as the E key](../Assets/Scripts/CompanionBench.cs). [Boarding](../Assets/Scripts/Tokyo/TokyoTrip.cs) instantly places the passenger in the aisle and turns them. The take retains this change in full. The report measures the 2.63 m step and roughly 88° turn separately from walking distance and camera movement.

![Passing the newspaper reader inside the Nakano-bound train at 45 seconds](TozaiReader.png)

The 0.8.4 player recorded 59.59 m of walking including 9.70 m down the aisle. At 30 frames per second the doors shut fully at frame 2,035. The train moved off at frame 2,072 and travelled 19.79 m before the cut. The [trace check](../Tools/check_uncut.py) found the boarding action once at frame 960. The encoded file contains all 2,370 frames and no audio stream.

The earlier 0.8.3 take in `Builds/VistaTest/Uncut` ended at the prompt. Over 960 frames the eye travelled 49.89 m and descended 5.28 m. Its largest movement in one frame was 6.8 cm. The [station reconstruction](Otemachi.md) includes estimates where historical records are incomplete. Fixed recording intervals show the intended pace. They cannot establish hardware performance or whether players can find this route without help.

## Verify or repeat

Use a fresh capture directory and a local FFmpeg executable with libx264. The [runner](../Tools/check_uncut.py) builds an isolated Mac player with audio disabled. It records Ultra at 1280 × 720 on Metal, then decodes the exported video to verify 2,370 frames at 30 fps with no audio stream. The temporary image sequence has a 1.2 GB limit and the encoder has a 500 MB limit. Allow separate space for the Unity project and build.

```sh
python3 -B Tools/check_uncut_test.py
python3 -B Tools/check_uncut.py --ffmpeg /path/to/ffmpeg --captures Builds/TozaiTrial
```

Keep `Uncut.mp4`, the per-frame trace `walk.csv` and the hashes and measurements in `report.json` together. The [tests](../Tools/check_uncut_test.py) check that missing samples, extra camera jumps and premature departures fail verification. In the trace, `board` means the boarding prompt is available and `used` marks the frame that applies the action. Once aboard, use `travel` and `speed` for the train's motion in metres and metres per second. The carriage stays fixed in the passenger's coordinate system.

The reader checks project each active reading prop's centre into the camera view. The doorway check tracks the centre of the platform-side opening through departure. Inspect the movie as well to check for obstructions and judge whether the pages and the closing doors are easy to see.
