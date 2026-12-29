# A paper guide on the Marunouchi Line

Start a Tokyo ride, step into the car and sit down. Hold **B** on the keyboard or **D-pad Up** on a controller. Your passenger lifts a paper guide. Release to look up again. You keep your seat, ticket and camera preference. Watch your stop. The train keeps running.

![A passenger on the red bench reads a creased paper route guide](Reading.jpg)

## Reading the print

The first strip is the line you boarded. On a Marunouchi train, the other three are Tōzai, Chiyoda and Mita. When you switch to Tōzai, blue moves to the top. The diagrams follow the line’s published order in the game regardless of direction. Check the train's destination before changing. The paper doesn't show a live position.

![The four Ōtemachi route diagrams from the reader’s seat](PocketGuide.jpg)

[The guide](../Assets/Scripts/Tokyo/PocketGuide.cs) shares the station artwork with the overhead diagrams. Both sides of the paper curve along a centre fold with clear margins for the thumbs. Each train prints four different rows. The selection starts with the current service, then checks interchanges at Ōtemachi, Ochanomizu, Tokyo and Shinjuku, followed by other stops. Any spare row uses another available line. The demo can only select its four lines. The full game uses all 29 services across its guides. Shiosai is separate.

The first-person reading view fits the sheet to the screen. The original view returns on release, even in third person. Opening a menu hides the guide. A wave takes priority. One seated commuter in a populated car is assigned the same diagrams. During a group ride a second player sees your hands and guide. The host validates your seated pose and each client selects the artwork locally. A stale update, a block or a departure clears the pose.

## Through Tokyo Station

![Two streams of pedestrians passing the camera and book shops](TokyoCrowd.jpg)

Choose **Settings → Graphics → Station crowds**. Light, Normal and Busy allow up to 12, 24 and 32 walkers in this concourse. The busiest setting at [Ōtemachi](StationCrowds.md) allows 36. Off keeps seated riders and other players in view. Graphics presets leave this choice intact.

Follow a briefcase from the shops past the gates to the long escalators. Riders stand on the moving steps. A second group passes between the shops and a shorter circuit stays near the windows. Routes repeat. The [walkers](../Assets/Scripts/Tokyo/CentralTraffic.cs) are scenery and can pass through the player. They disappear close to the camera and on distant floors. They never reserve a seat or block a gate. This is an interpretation of passenger traffic. The dimensions, positions of shops, walking patterns and printed guide are estimates or original designs. See the [station sources](TokyoCentral.md) and [Ōtemachi record](Otemachi.md).

## What to check before shipping

- Compare the same six adults from the front and side in the local gallery. The [head](../Assets/Scripts/PassengerHead.cs) uses a texture for skin detail with individually placed features, moving eyelids and modelled hair. Check jaw contours, hands, lapels, glasses and scarf edges in motion. Hair and clothing remain stylized.
- [Guide tests](../Assets/Tests/PlayMode/PocketGuideTests.cs) cover the line permutations, a virtual keyboard and controller, camera restoration, the seated pose and a shared mesh. A separate local network test recorded a guest seeing diagram indices 0, 3, 4 and 8 and seeing the guide fold while the host stayed seated. Repeat this on two real Steam accounts. Check station-name legibility at the lowest supported resolution with a Japanese reader.
- [Traffic tests](../Assets/Tests/EditMode/CentralTrafficTests.cs) sampled the 32 routes at 30 Hz for four minutes. They check gate clearance, moving-step alignment and at least 67 cm between sampled body centres. Sleeves, bags and player paths can still overlap.
- The 23-second local film is six cuts from Unity Play Mode at 1920 × 1080. The scripted camera starts at Ōtemachi, looks down at the guide, shows the reader and continues through the Tokyo arcade, gates and stairs. There are no audio tracks. The three Tokyo Station shots show full-game areas. Use a separate unedited playthrough to judge timing.

## Generated texture prompt

The built-in OpenAI ImageGen tool produced [Commuters.png](../Assets/Resources/Showa/Commuters.png), a 1536 × 1024 texture for six fictional adults. No reference portraits were supplied. The game loads a local texture. Review the artwork, the in-game result and the [draft disclosure](StorePage.md) before publication.

Production character texture reference sheet for an original 3D Tokyo railway game. A landscape 3:2 sheet, EXACTLY 3 columns by 2 rows of equal square edge-to-edge tiles. Each tile is a very tightly cropped square full-face high resolution photographic albedo reference of a different fictional Japanese adult of October 1980. The six people must be distinct, nobody famous. Top row left to right: reserved 38 year old man with a long jaw and softly defined brow, 29 year old woman with kind eyes and subtle coral lipstick, stocky 43 year old man with tanned skin and square chin. Bottom row left to right: thin 64 year old man with grey brows and visible age lines, 39 year old woman with slight smile and warm understated lipstick, 25 year old clean shaven man with prominent dark eyebrows. Identical scale, absolutely straight-on symmetrical orthographic camera, straight at lens, no tilt. Natural relaxed faces, closed lips, brown eyes open. Very tight face crop from forehead to just under chin, both cheeks almost touch the sides. Hair swept completely back out of frame. No glasses on anyone, no accessories, no hats, no facial hair, no visible shirts, absolutely no lettering or graphics, no borders or frames. Soft flat omnidirectional white studio illumination as for a cross-polarised photogrammetry scan, authentic unretouched pores, delicate skin colour variation, real wrinkles, natural brows, detailed eyelids, no painted effects or hard shadows. Human everyday commuters. No beauty filter. Sharp focus throughout.
