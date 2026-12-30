# From the Tōzai gates to track 4

**Watch 32 seconds of the walk at Ōtemachi.** On the development Mac open `Builds/VistaTest/Uncut/Uncut.mp4`. The silent take starts in the B2 ticket hall and follows the stairs to the B3 platform. At the end, a train for Nakano stops and the passenger can press **E** to board.

![Tōzai train drawing up to the player on track 4](TozaiWalk.png)

| Time | What to watch |
| --- | --- |
| 0 s | Pass through the gates under the bilingual Tōzai sign. |
| 4.57 s | Step onto the stairs. Watch the sign above the landing and the passengers on the stairs. |
| 10.80 s | Reach the platform. Look for track 4 and the train approaching on the right. |
| 26 s | The train stops. Watch for the doors to open at 26.77 seconds. |
| 28.20 s | The boarding prompt appears. The train’s destination and departure countdown are visible. |

![The boarding prompt and departure countdown at the open door](TozaiPrompt.png)

## What the capture shows

The [recording script](../Tools/UncutProbe.cs) sets up an arriving train before the first frame, walks one continuous path with the passenger’s collision checks, then stops at the open door. The passenger controls are hidden until the last four seconds. The ×10 beside the [station clock](../Assets/Scripts/Tokyo/TokyoInterface.cs) applies to the simulated time of day. The [train](../Assets/Scripts/Tokyo/TokyoJourney.cs), countdown and footsteps advance at the usual game speed. The take ends before boarding. Normal play allows free movement and different train timings.

For 0.8.3 the eye travelled 49.89 m and descended 5.28 m. All 960 frames follow the game clock at 30 frames per second. The largest movement in one frame was 6.8 cm. The steps and station layout are [historical reconstructions](Otemachi.md), with estimates where records are incomplete. The recording uses Ultra at 1280 × 720 on Metal. Fixed recording intervals show the intended pace. They cannot establish performance or whether players can find this route without help.

## Verify or repeat

Use a fresh capture directory. Point the command at a local FFmpeg executable with libx264. The [runner](../Tools/check_uncut.py) uses an isolated Unity player, disables sound, checks consecutive samples and decodes the exported video. It saves the movie, the per-frame trace in `walk.csv` and hashes in `report.json`. The [tests](../Tools/check_uncut_test.py) exercise a complete synthetic trace and reject missing or altered samples.

```sh
python3 -B Tools/check_uncut_test.py
python3 -B Tools/check_uncut.py --ffmpeg /path/to/ffmpeg --captures Builds/TozaiTrial
```
