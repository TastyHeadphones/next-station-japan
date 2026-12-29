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

On the combined boarding and alighting measure, Ōtemachi's Tōzai platforms were the busiest in fiscal 1980. Chiyoda came second. Marunouchi and Mita were almost level. See the Tokyo Metropolitan Government’s [1980 Statistical Yearbook, table 79, printed pages 200–202](https://www.toukei.metro.tokyo.lg.jp/tnenkan/1980/tn80qa0092.pdf#page=1). The original table reports thousands of boardings and alightings. Their sum counts movements and can count one person more than once.

| Ōtemachi line | Boardings (thousands) | Alightings (thousands) | Combined movements relative to Tōzai |
| --- | ---: | ---: | ---: |
| Marunouchi | 12,778 | 12,446 | 55.3% |
| Tōzai | 22,606 | 22,972 | 100% |
| Chiyoda | 16,549 | 16,310 | 72.1% |
| Mita | 12,373 | 12,546 | 54.7% |

Version 0.7.4 uses these ratios to space background walkers on the eight circuits serving individual lines. The Tōzai routes keep their existing spacing of roughly one walker per 10.6 seconds at full density. Each quieter route scales its target by the ratio above and rounds to a whole number of walkers. The [circuit test](../Assets/Tests/EditMode/OtemachiTrafficTests.cs) checks the population by following each walker's position through a complete loop.

The model approximates relative bustle. The yearbook gives no count for a particular stairway, departure or hour in October. The two circuits through the shared passages, train door exchanges and walking speeds retain their own timing. Distance, occlusion and the crowd setting also affect what you see.

Ten [walking circuits](../Assets/Scripts/Tokyo/OtemachiTraffic.cs) cover both ends of the Marunouchi platforms, the island platforms, Chiyoda escalator, ticket lanes, divided bank stairs and Tōzai underpass. Walkers take shorter steps on stairs and stand on the escalator. The [door routes](../Assets/Scripts/Tokyo/OtemachiExchange.cs) use the train’s actual door spacing. An arriving passenger can walk up to the gates, return and queue for a later train. At Busy, up to four door positions per direction are active on the current line.

### West hall comparison

At the west end of the Tōzai platform, go upstairs to B2. Follow the signs for Marunouchi to the divided staircase. Turn around and watch a complete group arrive at the landing. The [two shared circuits](../Assets/Scripts/Tokyo/OtemachiTraffic.cs) bring walkers down one side and back up the other. The platform circuits continue east through the dip.

In [Okuyama et al., pp. 83–84](https://www.jstage.jst.go.jp/article/aijsaxx/340/0/340_KJ00003751071/_pdf/-char/ja#page=3), the observers worked on weekdays from 11 a.m. to 3 p.m. between 10 and 25 December 1978. Figure 4 starts at entry B of the Tōzai west exit. Figure 5 shows the space occupied by the main walking paths. Compare where groups diverge and cross in those drawings against the repeated turn beside the game’s ticket office. The simulation uses fixed paths. The survey includes more destinations and gives no October 1980 rush-hour count. The drawings have not been used to set the dimensions of the Mita platform.

### Passengers in view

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
