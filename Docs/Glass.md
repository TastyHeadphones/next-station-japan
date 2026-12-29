# Through the carriage window

Board the red train at [Ōtemachi](Otemachi.md). Stand by a side window and watch the glass as the platform lights give way to the tunnel. Turn slowly. Your reflection turns with you. Change your coat in the passenger editor to make yourself easy to spot.

![A passenger in a blue-green jacket and two seated travellers reflected in the window of the Marunouchi train](CarriageGlass.jpg)

## Four views to try

| Where | What to look for |
| --- | --- |
| On foot at Ōtemachi | Face the train from the platform. Compare the pillars in the window at High with the simpler glass at Balanced. Look for the curved metal trim by the lower corners. |
| Marunouchi Line from Ōtemachi | The straps, window frames and advertisements above the opposite seats appear in the dark glass. Try facing the other side of the car, then look straight down the aisle. |
| Marunouchi Line from Ōchanomizu toward Awajichō | Look right before departure. In the short gap between tunnels, daylight briefly replaces the reflected cabin with the arch of Hijiribashi and the Kanda River. Try late afternoon. Both subway views are in the free demo. |
| Yamanote Line from Shinjuku | In the full game, select night and rain. Compare the lights behind the moving trees with the reader reflected in the glass. |

![A short view through the Marunouchi window of the arch and its reflection in the Kanda River](BridgeWindow.jpg)

## Settings and cost

Under **Settings → Graphics**, change **Reflections** independently of the overall preset. Apply keeps the preview. Cancel restores the earlier setting. On a slower machine, try Balanced or Off before reducing the resolution of the whole scene.

| Reflections | Live saloon view | Floor or river view |
| --- | ---: | ---: |
| Off | Disabled | Disabled |
| Balanced | 480 × 270 | 480 × 270 |
| High | 832 × 468 | 960 × 540 |
| Ultra | 1152 × 648 | 1440 × 810 |

The [platform view](Coachwork.md#compare-the-settings) uses the same image sizes at High and Ultra. Balanced enables the live saloon image only. Window and floor reflections can be active together at Ōtemachi.

The window uses one [camera](../Assets/Scripts/Tokyo/SaloonReflection.cs) mirrored across the side you face. It follows the car under your feet, including around the Sōbu curve. As you turn down the aisle the view fades to a cheaper approximation. Off retains the basic [glass material](../Assets/Resources/Showa/Glazing.shader) and releases the cabin image. Surface detail controls fine rain effects separately. A river crossing can require both cameras.

The [night windows](../Assets/Resources/Showa/Materials.shader) use the project's painted façades. The sky and lights respond to time and weather. The [weather mask](../Assets/Resources/Weather.shader) uses carriage coordinates and platform canopies. Rain drift follows the train's speed and direction. Reflections show visible riders and their guides. A blocked passenger is hidden from this view too.

![Rain on a Yamanote window with warm office lights beyond the reflected passengers](AfterDark.jpg)

## What the captures establish

The local gallery at `Builds/WindowTest/Review.html` compares 0.5.4 and 0.5.5 from matching camera positions. Its last three comparisons hold the other controls fixed and change only Reflections. The silent 25-second film in `Builds/WindowTest/Windows.mp4` cuts between five scripted Unity Play Mode views. It includes two full-game scenes after the 15-second mark. The images here are game captures.

The [scene tests](../Assets/Tests/PlayMode/SaloonReflectionTests.cs) check a nonblank mirror at three resolutions, camera reuse, hiding the first-person body after drawing it, a clear running tunnel and precipitation coordinates for every car on three services. The local three-player run also verified the passenger and paper guide changing render layers when boarding and leaving. It checked visibility flags when the reader was blocked.

The city, lighting and passengers remain artistic interpretations. The same avatar recurs because the camera operator kept the same appearance. Distant interiors, weather and evening skies are imagined. Read the [station notes](Otemachi.md) before drawing conclusions about 1980. The supplied captures cannot establish historical accuracy, sustained performance, Windows compatibility or live Steam behavior.
