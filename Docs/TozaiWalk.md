# From the Tōzai gates to a departing train

**Follow a passenger for 79 seconds at Ōtemachi.** On the development Mac, open `Builds/BalanceTest/Review.html` and select **Clips → Gates to train · 79 s**. The 0.10.29 recording is `Builds/BalanceTest/Uncut/Uncut.mp4`. The silent take follows the B2 ticket hall and stairs to track 4 on B3. Board a Nakano-bound train, walk past two readers and watch the platform slide by on the way to Takebashi.

The 0.10.29 export passed a full decode of 2,370 frames at 30 fps with no audio track. The scripted rider crossed the sill at frame 979, walked 9.547 m along the aisle and was aboard for departure at frame 2,072. Watch the guide and newspaper readers at 40 and 45 seconds. The older stills and measurements below are retained for comparison.

![Tōzai train drawing up to the player on track 4](TozaiWalk.png)

| Approximate time | What to watch |
| --- | --- |
| 0 s | Pass through the gates under the bilingual Tōzai sign. |
| 4.6 s | Step onto the stairs. Watch the sign above the landing and the passengers on the stairs. |
| 10.8 s | Reach the platform. Look for track 4 and the train approaching on the right. |
| 26 s | The train stops. The doors start to open at 26.8 s. |
| 28 s | Check the destination and departure countdown. The boarding prompt becomes available at 28.2 s. |
| 32 s | Board through the open doorway. Step over the sill and turn towards the centre of the car over the next 1.2 seconds. |
| 40 s | Look left at the passenger in a green jacket holding a pocket guide. |
| 45 s | Look right at the reader in a teal scarf holding a folded newspaper. |
| 54–66 s | Face the platform through the next doorway. |
| 66.3–67.8 s | The doors slide shut. |
| 69.1 s | Watch the platform through the glass as the train pulls out. |
| 74–79 s | The passenger display returns for the first moving stretch towards Takebashi. |

![The boarding prompt and departure countdown at the open door](TozaiPrompt.png)

## Changing at Tokyo Station

Choose **Clips → Tokyo Station · 60 s** in the same viewer. This second recording shows the walk between the two train rides on [ticket 13](TokyoCentral.md). The demo train calls at Tokyo. The walk from the Marunouchi platform to the Yokosuka and Sōbu Rapid platform is in the full game only.

The camera follows the south stairs from B2, crosses the shopping arcade and passes the gates. It descends to B5 for track 1 and stops at the open door. The trip covers 150.624 m in 1,800 consecutive frames at 30 fps. The camera moves briskly at a scripted pace. Allow more time to find your own way. The film ends before boarding.

The [offline viewer study](Wayfinding.md#tokyo-station-clip) compares this take with two of its original frames. Frame 495 (16.5 seconds) shows the shopping arcade. Frame 1,696 (56.53 seconds) shows the view from B5. Keep `Tokyo.jpg`, `TokyoB5.jpg`, `Tokyo.mp4`, `walk.csv` and `report.json` in `Builds/BalanceTest/Tokyo/` on the development Mac. The files passed checksum and decode checks with no audio stream. To record another take use a fresh folder.

```sh
python3 -B Tools/check_uncut.py --central --captures Builds/TokyoTrial --ffmpeg /path/to/ffmpeg
```

## What the capture shows

The [recording script](../Tools/UncutProbe.cs) sets up an arriving service before recording. From the first frame the game advances normally, with no further time adjustments. The ×10 beside the [station clock](../Assets/Scripts/Tokyo/TokyoInterface.cs) applies to the simulated time of day. The train and countdown run at the usual game speed. The script follows a set route through the game's collision checks. The passenger display is visible from 28 to 33 seconds and again from 74 seconds.

## Cross the sill

[Watch the six-second sequence](Boarding.mp4) from second 30 through the end of second 35. This excerpt uses frames 900–1,079 of the original capture at normal speed, without an audio track.

| 32.17 s · Platform | 32.60 s · Doorway | 33.00 s · Aisle |
| --- | --- | --- |
| ![Approach the open door](DoorApproach.png) | ![Look into the car as the frame passes on the right](DoorSill.png) | ![Turn to face the standing passenger](DoorAisle.png) |

At 32 seconds the script uses the [same action as the E key](../Assets/Scripts/CompanionBench.cs). The [doorway path](../Assets/Scripts/Tokyo/TokyoDoorStep.cs) lines the local rider up with the opening, then moves across the sill. The camera turns towards the aisle. With the shoulder camera, the arm retracts before crossing and extends again inside. To leave through an open door, approach the exit and press **E** or **A**. The inverse action finishes facing the platform. Walking into an open doorway triggers the same transition.

**Camera sway.** In Settings → Graphics use 50% or 100% for the crossing. At 50% the lift of each step is smaller. Off restores instant transitions. During a crossing you can look around. Walking and a second door action resume when the step ends. A late boarding finishes more quickly to clear the door before it closes.

The [timetable](../Assets/Scripts/Tokyo/TokyoTrip.cs) commits boarding or alighting when the player acts. That choice, service and final valid position are available to companions immediately. Other clients receive the ordinary network pose. The film only verifies the first-person local path. The [automated tests](../Assets/Tests/EditMode/TokyoDoorStepTests.cs) also check both platform sides on each of the four lines, both directions of crossing, late boarding, camera clearance and shared service identity.

![Passing the newspaper reader inside the Nakano-bound train at 45 seconds](TozaiReader.png)

In 0.8.7 the [trace check](../Tools/check_uncut.py) found a single boarding action at frame 960. The eye travelled 49.89 m on foot to the door, 2.637 m through the opening and 9.548 m along the aisle. The camera passed the sill at frame 979 and reached the aisle at frame 995. The largest movement between two frames was 8.84 cm and the largest turn was 3.68°. In 0.8.6 the same input moved the viewpoint 2.63 m and turned it roughly 88° in one frame.

The doors closed fully at frame 2,035. The train moved off at frame 2,072 and travelled 19.79 m before the cut, reaching 5.68 m/s. The 0.8.7 export contains 2,370 frames at 30 fps and no audio stream. Both the movie and the trace match the SHA-256 values in `Builds/ThresholdTest/Uncut/report.json`.

**Compare the readers at 40 and 45 seconds.** The recordings in `Builds/MitaTest/Uncut` and `Builds/ThresholdTest/Uncut` follow the same route. The camera motion differs at the door and for the first few steps inside. Inspect the joins at the shoulders and the angle of the elbows. The trace checks where the props appear in the frame.

The 0.8.3 take in `Builds/VistaTest/Uncut` ended at the prompt. Over 960 frames the eye travelled 49.89 m and descended 5.28 m. Its largest movement in one frame was 6.8 cm. The [station reconstruction](Otemachi.md) includes estimates where historical records are incomplete. Fixed recording intervals show the intended pace. They cannot establish hardware performance or whether players can find this route without help.

## Follow the other platforms

Open [Ōtemachi on foot](StationWalk/index.html) from a local checkout. Choose **English** or **日本語**, then select a number or press **←** and **→**. View **08** shows Tōzai track **3**. The film above boards from track **4** on the other side of the island. In the guide, turn back upstairs, continue west to Chiyoda and finish at Mita.

The 16 images follow one 768.59 m walk through the game, including the return passages. The guide rounds distances to the nearest metre. It is for play only. Keep `walk.js` and the numbered JPEGs beside `index.html` when copying the guide. The corresponding Mac capture, route trace and report are under `Builds/ThresholdTest/Walk/`.

## Verify or repeat

Use a fresh capture directory and a local FFmpeg executable with libx264. The [runner](../Tools/check_uncut.py) builds an isolated Mac player with audio disabled. It records Ultra at 1280 × 720 on Metal, then decodes the exported video to verify 2,370 frames at 30 fps with no audio stream. The temporary image sequence has a 1.2 GB limit and the encoder has a 500 MB limit. Allow separate space for the Unity project and build.

```sh
python3 -B Tools/check_uncut_test.py
python3 -B Tools/check_uncut.py --ffmpeg /path/to/ffmpeg --captures Builds/TozaiTrial
```

Keep `Uncut.mp4`, the per-frame trace `walk.csv` and the hashes and measurements in `report.json` together. The six [trace tests](../Tools/check_uncut_test.py) passed for 0.8.7. They reject missing samples, jumps at the door, sideways travel into the jamb and early departures. See `Builds/ThresholdTest/Verification/UncutTests.log` for this run and `Builds/TailorTest/Verification/UncutTests.log` for 0.8.5.

**Reading the trace.** The report counts from frame zero. The CSV’s `frame` column uses the player’s frame counter. Subtract the first row’s value before looking up a frame in the report. In the trace, `board` means the boarding prompt is available and `used` marks the frame that applies the action. Once aboard, use `travel` and `speed` for the train's motion in metres and metres per second. The carriage stays fixed in the passenger's coordinate system.

The reader checks project the centre of each active reading prop into the camera view. The doorway check tracks the centre of the platform-side opening through departure. Inspect the movie as well to check for obstructions and judge whether the pages and the closing doors are easy to see.
