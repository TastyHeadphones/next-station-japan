# Changing trains at Ōtemachi

Stand back from the red train as it opens its doors. Watch the first passengers step down and others wait to one side. Walk toward the stairs at the Tokyo end. Pass the ticket boxes, turn right and follow the light blue rings to the Tōzai Line. The [walking guide](Otemachi.md#walk-the-interchange) continues to Chiyoda and Mita.

![A waiting passenger leaves room for an arriving commuter on the Marunouchi platform](OtemachiDoors.jpg)

## Choose a quieter or busier station

From the title screen or pause menu, open **Settings → Graphics → Station crowds**. Hold **Space** or the right trigger for a full preview. **Apply** saves on this device. **Cancel** or **Esc** restores your last choice.

| Setting | Maximum nearby walkers at Ōtemachi |
| --- | ---: |
| Off | 0 |
| Light | 12 |
| Normal | 24 |
| Busy | 36 |

Changing Low, Balanced, High or Ultra keeps your crowd choice. Older saves start at Normal. Foot traffic also scales in Shinjuku, other Tokyo stations and Shiosai. The exact number in view depends on the station, train and time. Off leaves seated passengers and friends in place. It has no effect on a room’s capacity.

![Two streams of passengers use the divided stairs in the bank passage](OtemachiStairs.jpg)

## What moves

Ten [walking circuits](../Assets/Scripts/Tokyo/OtemachiTraffic.cs) cover both ends of the Marunouchi platforms, the island platforms, Chiyoda escalator, ticket lanes, divided bank stairs and Tōzai underpass. Walkers take shorter steps on stairs and stand on the escalator. The [door routes](../Assets/Scripts/Tokyo/OtemachiExchange.cs) use the train’s actual door spacing. An arriving passenger can walk up to the gates, return and queue for a later train. At Busy, up to four door positions per direction are active on the current line.

The [station renderer](../Assets/Scripts/Tokyo/OtemachiCrowd.cs) reuses nearby figures. Background travellers do not occupy reservable seats or block the player. Their routes repeat, and people can overlap when paths cross. The clothes, faces, briefcases, walking speeds and crowd sizes are artistic choices. The [historical notes](Otemachi.md#what-the-historical-record-supports) identify the plans and photos available for the building.

## Two players across the tracks

In a shared ride, stand on opposite Marunouchi platforms at Ōtemachi. Pick different coat colours and wave. One rider steps inside and walks along the car while the other stays on the platform. The same rider should move with the car as the train leaves. Closed doors, pillars or the other train can block the view. When the service clears the station the players stay connected.

To repeat the automated test, [build the local lab player](../README.md#shared-journey-rehearsal). Use a new directory for each set of photographs. Omit the last argument to run without graphics.

```sh
python3 -B Tools/check_journey.py \
  --exe "$NSJ_BUILD_ROOT/macOS/Next Station Japan.app/Contents/MacOS/Next Station: Japan" \
  --case platform --report "$NSJ_BUILD_ROOT/platform.json" \
  --captures "$NSJ_BUILD_ROOT/PlatformViews"
```

Both local processes exchange poses over KCP, with sound and Steam disabled. The [test](../Assets/Tests/NetworkLab/PlatformJourney.cs) checks the actual station, moving train, doors and remote avatar in each scene. Five paired captures show the two cameras during waiting, boarding, movement down the aisle, departure and clearance. The test checks framing before clearance. Only a human can judge whether a face is recognizable through the glass. Run it separately from large process tests to avoid missing the short departure window.

The [track tests](../Assets/Tests/EditMode/OtemachiTrackTests.cs) cover all four lines in both directions. Other checks exercise [gate and door timing](../Assets/Tests/EditMode/OtemachiExchangeTests.cs), [route continuity](../Assets/Tests/EditMode/OtemachiTrafficTests.cs), [shoe placement](../Assets/Tests/PlayMode/CommuterGaitTests.cs), [preview and reuse](../Assets/Tests/PlayMode/StationCrowdTests.cs) and [previous saves](../Assets/Tests/EditMode/StationCrowdSettingsTests.cs).

## Local gallery

Open `Builds/InterchangeTest/Review.html` after the internal build has been assembled. Its silent 30.9-second film combines eight scripted Unity Play Mode shots at 1920 × 1080. The comparison slider uses matched cameras and times. The ten language captures came from a native Mac test player. The film is recorded one frame at a time and cannot establish a frame rate on a customer’s device.
