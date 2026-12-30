# A paper guide on the Marunouchi Line

Start a Tokyo ride, step into the car and sit down. Hold **B** on the keyboard or **D-pad Up** on a controller. Your passenger lifts a paper guide. Release to look up again. You keep your seat, ticket and camera preference. Watch your stop. The train keeps running.

![A passenger on the red bench reads a creased paper route guide](Reading.jpg)

## Reading the print

The first strip is the line you boarded. On a Marunouchi train, the other three are Tōzai, Chiyoda and Mita. When you switch to Tōzai, blue moves to the top. The diagrams follow the line’s published order in the game regardless of direction. Check the train's destination before changing. The paper doesn't show a live position.

![The four Ōtemachi route diagrams from the reader’s seat](PocketGuide.jpg)

[The guide](../Assets/Scripts/Tokyo/PocketGuide.cs) shares the station artwork with the overhead diagrams. Both sides of the paper curve along a centre fold with clear margins for the thumbs. Each train prints four different rows. The selection starts with the current service, then checks interchanges at Ōtemachi, Ochanomizu, Tokyo and Shinjuku, followed by other stops. Any spare row uses another available line. The demo can only select its four lines. The full game uses all 29 services across its guides. Shiosai is separate.

The first-person reading view fits the sheet to the screen. The original view returns on release, even in third person. Opening a menu hides the guide. A wave takes priority. One seated commuter in a populated car is assigned the same diagrams. During a group ride a second player sees your hands and guide. The host validates your seated pose and each client selects the artwork locally. A stale update, a block or a departure clears the pose.

## Holding a strap in 0.8.2

The [0.8.2 reviews](Commercial.md#independent-reviews-of-082) identified a problem with the placement rule. Standing passengers had room for their feet but could hide a seated reader from view. The earlier comparisons remain in `Builds/LumenTest/Review.html`.

## Holding a strap in 0.8.3

At Ōtemachi, board a middle car on the Mita Line. Look down the aisle as the train pulls away. On the left, a grey-haired man holds the loop. Across the aisle, another passenger reads the newspaper. Watch the man’s shoulders turn as the strap swings. His right hand follows the loop while his weight settles over one leg.

![Standing Mita passenger on the left, newspaper reader seated on the right](MitaAisle.png)

On Chiyoda, look for the woman facing down the aisle on the right. Both passengers on the left bench are visible. Compare the angle of her shoes and the position of her free hand with the man on Mita. Across the four lines, riders use five stances. One foot stays ahead of the other as the hips shift. Some riders glance across the aisle, others look up toward the signs. The left arm hangs loose, bends near a pocket or rests across the front of the jacket.

![A woman in a russet scarf holds the strap opposite two seated Chiyoda passengers](ChiyodaAisle.png)

On the Marunouchi, Tōzai, Chiyoda and Mita lines, **Settings → Graphics → Station crowds** also controls how many cars have a standing passenger. Busy allows one in each interior car. Light and Normal spread them farther apart. Off removes them and leaves the seated passengers in place. [Standing passengers](../Assets/Scripts/Tokyo/TokyoPassengers.cs) keep clear of the doors and disappear when a player moves into their space. They never claim a seat. Holding a strap is an animation for background passengers only.

The game compares straps on both sides of the car. It favours more space along the bench and checks sightlines to seated passengers from the two nearest doorways. Each stance stays more than 1.48 m from either door centre and at least 1.10 m along the bench from a seated background passenger on the same side. A passenger can still disappear behind another from some angles. The choice stays fixed as you turn or walk past. The result is reused until the car, line or crowd setting changes.

### Light in the aisle

Set **Surface detail** to High or Ultra and look at the folds of a coat beside the window. The [passenger shader](../Assets/Resources/Showa/Passenger.shader) approximates light from the two rows of ceiling tubes, with a softer contribution from the opposite wall and cooler daylight on open-air sections. The [lighting](../Assets/Scripts/Tokyo/TokyoWorld.cs) moves with the nearest car. At floor level, [contact shadows](../Assets/Resources/Showa/Footfall.shader) follow the staggered heels and toes. Check both shoes from the side as the train brakes. These shadows approximate the shape of the soles.

### Checking the new poses

The earlier brief and [independent reviews](Commercial.md#independent-reviews-of-081) cover the 0.8.1 stills. Those reviewers saw the foreground passenger facing down the aisle before the changes to stance and lighting. The revised views need a fresh review in motion.

The [placement tests](../Assets/Tests/EditMode/TokyoPassengerTests.cs) check door and seat clearance across all four lines. They also check that a standing passenger in the sampled central car occupies a clear section across Light, Normal and Busy settings. The tests project seat positions from the two door centres to check visibility. They do not check every sleeve or every possible viewing angle. The [pose tests](../Assets/Tests/PlayMode/PassengerTailorTests.cs) sample both sides of the car, tracking heels, toes, weight shifts, gaze, hand position and grip alignment. They also check that the original player head and hand return when the background pose is removed.

For the 0.8.3 motion review, use `Builds/VistaTest/Straps/Straps.mp4` and its accompanying `report.json` on the development Mac. Check the fingertips, cuffs and shoe contact as the train pulls away and slows down. The grip measurement tracks one point in the palm. It cannot detect every overlap between a finger and the tube.

To record a fresh study on macOS with Unity and FFmpeg installed, give [the capture tool](../Tools/check_platforms.py) a new output directory.

```sh
python3 Tools/check_platforms.py --captures Builds/LumenRepeat --straps "$(command -v ffmpeg)"
```

## Holding a strap in 0.8.1

The [hand mesh](../Assets/Scripts/PassengerTailor.cs) shares the coat sleeve and shirt cuff with the regular right arm. Four fingers curl around the 18 mm thick loop and the thumb rests across them. The [arm](../Assets/Scripts/Commuter.cs) follows the bottom of the loop using the same [train motion](../Assets/Scripts/Tokyo/TokyoTrip.cs) as the hanging straps. The arm bends at the elbow and the hand turns with the loop.

Version 0.8.1 introduced six more fictional adult faces for seated and standing passengers and the Ōtemachi crowd. The [head models](../Assets/Scripts/PassengerHead.cs) vary in width, hair and eyewear. These six faces are for background characters only. The six player profiles, online appearances and existing saves are unchanged.

### Motion check

The 0.8.1 [camera study](../Tools/PlatformProbe.cs) passed all 480 frames. The local recording at `Builds/GripTest/Straps/Straps.mp4` runs for 16 silent seconds at 1920 × 1080 on Metal with Ultra graphics and Busy crowds. A scripted camera captured 240 frames per shot at a fixed 30 frames per second. The following measurements come from the adjacent `report.json` and apply only to the original 0.8.1 poses.

| Shot | Speed at start and end | Peak strap pitch magnitude | Largest grip point error |
| --- | --- | --- | --- |
| Mita departure | 0.000 → 2.806 m/s | 0.0797 rad | 0.0004 mm |
| Chiyoda approach | 5.352 → 0.094 m/s | 0.0976 rad | 0.0002 mm |

The check requires the hand renderer to be active, the target to stay in frame and the palm’s reference point to stay within 1 mm of the calculated tube centre. Check fingertips and sleeve overlap by eye. The recording uses a fixed time step and cannot establish real-time performance.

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

## Background passenger texture prompt

The built-in OpenAI ImageGen tool produced [Straphangers.png](../Assets/Resources/Showa/Straphangers.png), a second 1536 × 1024 sheet for six fictional adults. Only background passengers use this local texture. The original prompt follows verbatim.

A production character texture sheet for an original realistic 3D Japanese railway game, six distinct completely fictional Japanese adults with natural lived-in faces. No celebrities. Landscape 3:2 image, EXACTLY three columns by two rows of square tiles edge-to-edge. Each square tile is a tightly cropped straight-on photographic diffuse skin texture of one face. Fill each tile completely. The faces all look directly forward, eyes open, lips together, expression relaxed. Top row left to right: a 56 year old man with broad brows, a few sunspots and a neat small dark salt-and-pepper moustache, a 54 year old woman with fine smile lines and natural brown-red lipstick, a 34 year old square-jawed outdoor worker with high cheekbones and faint stubble. Bottom row left to right: a thin 71 year old man with light grey eyebrows and wrinkled skin, a serious 28 year old woman with arched eyebrows and subtle coral lipstick, an earnest 22 year old man with freckles and straight black eyebrows. Japan, October 1980. Consistent scale. Absolutely straight-on symmetrical camera, no tilt. Very tight full face crop from the middle of the forehead to the bottom of the chin, cheeks nearly touch sides of each square. Hair brushed back completely out of sight. No glasses, no jewelry, no accessories, no visible clothing. Soft flat omnidirectional white studio light like cross-polarised skin photography. No cast shadows. Matte, even exposure with subtle colour and pore detail, not glamour portraits, no airbrushing or retouching. No dividers, no spacing, no borders, no lettering.
