# A seat on the Marunouchi Line

At 大手町 Ōtemachi, walk up to the open doors and board with **E** or **A**. Look above the opposite doorway. Hold **Z**, the right mouse button or the left trigger to read the card. A closer view slows the look controls. Release to return to the camera you chose. Pausing cancels the close-up.

![The printed Ōtemachi to Tokyo stops above the doors](RouteCard.jpg)

Read down each column. The Marunouchi diagram runs from 池袋 Ikebukuro on the left to 荻窪 Ogikubo on the right. Find 大手町, then 東京 one stop to the right. The diagram stays fixed in both directions. Check the platform destination or journey display for your direction.

## Travelling with others

Walk along the aisle past the doorway and face an empty part of the bench. Press **E** or **A** when the seat prompt appears. Use **Tab** or **Y** for an aisle view and turn the camera. Stand with the same interaction button. At a narrow gangway, the shoulder camera pulls closer and can return to eye level until there is room.

![A seated passenger and a Tōzai platform through the window](AisleSeat.jpg)

The local passenger layout is fixed for each line and car. All clients and the host use the same seat reservations. The game renders seated commuters across four nearby cars to contain the rendering cost. The [seating tests](../Assets/Tests/EditMode/TokyoPassengerTests.cs) check the benches and boarding approaches across the services. In a shared ride, the host also resolves simultaneous requests for the same seat.

## What the references establish

Tokyo Metro describes the red 500 series and its long service on the line. The museum dates its successor to 1988. Restored examples from different years show different door windows, handles and route diagrams. [Tokyo Metro](https://www.tokyometro.jp/news/2016/156421.html) · [Subway Museum](https://chikahaku.jp/event/2024/special-2024_0604-0901.html) · [Photographs of the restored cars](https://trafficnews.jp/post/79109/2)

The simulation uses an original two-tone car, different company names and a new route diagram set in the project typeface. The small cars have guarded ceiling fans, ivory hand rings, inset door pockets, paper advertisements and ribbed gangways. Window proportions, lighting, paint colours, equipment placement and the number of passengers are estimates. These references do not establish the exact state of a particular car in October 1980.

The [map generator](../Tools/carriage_maps.swift) follows the order of the [service data](../Assets/Resources/Tokyo1980.txt), including the return to Tokyo at the end of the Yamanote loop. The full game has 29 service patterns. The demo retains the original diagram numbers for its four lines. Rebuild the texture when route data changes. The test checks atlas dimensions, indices and sample stop rules. A reader still needs to check the final lettering in the game.

## Verification on this Mac

The silent film in `Builds/CarriageTest/Saloon.mp4` shows a platform approach, aisle walk, close-up, seated camera, doors and rainy window. It combines separate Unity Play Mode journeys. The final Sōbu view is in the full test build. The web gallery also compares 0.4.7 and 0.4.8 from the same camera positions.

The [close-up test](../Assets/Tests/PlayMode/CarriageTests.cs) exercises a virtual keyboard. The [display tests](../Assets/Tests/EditMode/WindowSizeTests.cs) use simulated screen sizes and operating system responses. In a disposable editor copy, the desktop menu was also exercised with a simulated window and captured in all ten languages. The [Mac window test](../Tools/check_mac_window.py) uses a separate offline player. It opens a hidden native window with a disabled audio mixer and its own preferences. The [probe](../Tools/WindowProbe.cs) checks that the game creates no audio sources. It requests 960 × 540, waits for the 15-second timeout and checks for the original 1280 × 720 window. It repeats the resize with explicit cancellation, confirms 1024 × 576 and a changed field of view, then checks both after restarting. Run it from the repository root in a Mac desktop session with enough room for a 1280 × 720 window.

```sh
python3 -B Tools/check_mac_window.py --report NativeWindow.log --menus Menus --portraits Portraits
```

The optional folders must be new. They receive the ten graphics menus and front and side views of each passenger in the actual interface.

The probe invokes the game's display actions directly. Test the actual buttons on a physical controller, monitor switching, borderless mode and Windows separately. Never infer a frame rate from the offline film.
