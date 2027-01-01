# Passengers at Ōtemachi · 0.10.30

## Hair above the ear

In the latest local build, the short bob on passenger 05 curves forward at the temple and turns back above the ear. The four longer cuts use shorter, staggered tips along that sweep. These changes reuse the existing mesh. The [1980 Ogikubo photograph](https://www.kyokai-dori.com/photograph/02.jpg) shows a short cut in profile. The exact shape of the wave is an interpretation.

Compare the earlier build on the left and the revised profile on the right in `Builds/TempleWave/ProfileComparison.png`. The local `Profiles` folder contains all twelve riders from three angles. To reproduce those views, run `python3 -B Tools/check_platforms.py --profiles --captures Builds/FreshProfiles` on a Mac with the pinned editor and a new output directory. Check passenger 05 at 82 degrees for the edge over the ear and passenger 08 at 43 degrees for clearance around the glasses. The older viewer below predates this pass. Some ends still look angular up close.

## Faces on the Tōzai Line

Open [Faces on the Tōzai Line](Relief/index.html) locally. Move the divider or use **Earlier** and **Now** to compare the same passenger under the same lamps. The first six are selectable in the game. Each can wear six coat colours. The other six are local commuters. All are fictional.

| Passenger | Look for |
| --- | --- |
| 05 · Profile | The sweep of the bob now crosses the upper ear, leaving the lobe visible. Check the transition from the nose to the upper lip. |
| 04 · Hair ×2 | The reflected strip light breaks up across the grey strands. Compare the same section in the three-quarter view. |
| 01 · Eyes ×2 | Follow the spectacle arm back to the ear. Compare the folds inside the rim and the shape of the temple behind it. |

The [mesh](../Assets/Scripts/PassengerHead.cs) uses 36 more vertices at close range to turn the surface under the nose. The most detailed head with glasses uses 5,990 vertices. The distant mesh keeps its original count. [Tests](../Assets/Tests/EditMode/PassengerFaceTests.cs) compare the tip and base through the change in detail and limit the difference at the new midpoint to 1.15 mm. The [hair shader](../Assets/Resources/Showa/Passenger.shader) varies the highlight along groups of strands and picks up a little reflected light at the edges.

The [1980 street photographs from Ogikubo](https://www.kyokai-dori.com/photoalbum/20051018-107.html) informed the existing hairstyles, glasses and clothing. No photographic likenesses were added. The profiles and hair still look angular at arm’s length, particularly against a bright wall. The divider and magnification are inspection tools outside the game.

**Motion comparisons.** In the new viewer both sides use the 0.10.29 animation. Watch the second tracking shot of passenger 05 at three seconds. For changes to the walk, bench and doorway movements themselves, use [A change of pace](Balance/index.html). The development Mac also has the original game frames in `Builds/ReliefTest/Profiles/` and links from `Builds/ReliefTest/Review.html`.

## A change of pace

Open [the silent viewer](Balance/index.html) locally and choose **Walking**. In the first three seconds, passenger 01 walks at 1.24 m/s. The second shot follows passenger 05 at 0.92 m/s. Select **1×** for normal speed or step by one frame. The left side shows 0.10.28 and the right shows 0.10.29. The **Portraits** tab keeps the earlier 0.10.27 head comparison for reference.

| Watch | Where to look |
| --- | --- |
| [Walking](Balance/Stride.mp4) | Watch the right elbow open as the arm swings back and fold as the hand comes forward. The cuff rolls in as the hand clears the jacket. The shoulders follow the transfer from one leg to the other. |
| [Taking a seat](Balance/Sit.mp4) | The knee above the tucked heel takes the weight first. Follow that shoulder, then watch the other hand open before the fingers touch the thigh. |
| [Standing](Balance/Stand.mp4) | The hands unload in sequence and the elbows clear the coat. The camera follows the same seat motion on both sides. |
| [Boarding](Balance/Enter.mp4) and [leaving](Balance/Exit.mp4) | Follow the unoccupied hand during the turn and the last step. These two comparisons replay a remote passenger. In the local crowd film, look for the extra reach as the leading foot crosses the gap. |

The [walking rig](../Assets/Scripts/Commuter.cs) drives arm motion from the hips and the current stride. The shoulder over a resting hand takes the load just before the other palm slides. Passengers holding a newspaper, map, case or strap keep their specific grips. The [bench rig](../Assets/Scripts/Tokyo/TokyoBenchMotion.cs) carries the fingers in the frame of the thigh once the palm takes the load. It uses the same curve in reverse if the rider stands during the movement.

These are fictional people. The [1980 Ogikubo street photographs](https://www.kyokai-dori.com/photoalbum/20051018-107.html) provided visual references for the coats, collars and hair. The poses and timing are animated interpretations. Close-ups still reveal angular hair, stiff fingertips and repeated faces. This build does not reach photorealism.

The staged walking comparison uses the same frame samples, camera angles and distances in both builds. The station clock stays still while the observer tracks the passenger. To record 180 original frames on a Mac, run `python3 -B Tools/check_platforms.py --stride --captures Builds/StrideTrial`. The [capture checks](../Tools/check_platforms.py) compare distances every half-second and at each final frame. The native images, logs and hashes are in `Builds/BalanceTest/Stride/` on the development Mac. Open `Builds/BalanceTest/Review.html` for the longer crowd and carriage films.

## A glance across the platform

Open [the silent comparison](Glance/index.html) locally. In **Gaze**, step forward from frame 26 of the first shot. The eyes shift first. One brow rises a little higher than the other and the forehead settles. Switch to **07 · Turned** for the movement of the cheek and jaw between breaths. [Watch both takes side by side](Glance/Gaze.mp4) with 0.10.27 on the left and 0.10.28 on the right. Each passenger has six seconds on screen at normal speed.

The [1980 Ogikubo street photographs](https://www.kyokai-dori.com/photoalbum/20051018-107.html) inform the hairstyles, eyewear and way people wore coats and collars. Compare the [side view](https://www.kyokai-dori.com/photograph/02.jpg) with the fringe and exposed ear in **Portraits**. The photographs come from another Tokyo neighbourhood. These are fictional faces. The movements are an interpretation of how the passengers might wait, walk and sit.

| Watch | What changes in 0.10.28 |
| --- | --- |
| 02, front | The fine locks bend towards the forehead. A darker underside softens the pale band at their roots. The centre of the part holds its place as the camera moves away. |
| 07, three-quarter | Seven rings of 24 points each carry the ear rim back towards the cheek. The old mesh had five rings of 16. Light now falls off across the fold while a faint shadow marks the join. The close head stays below 6,000 vertices. |
| [Glance and blink](Glance/Gaze.mp4) | The [animation](../Assets/Scripts/Commuter.cs) waits 64 ms before lifting the brow and lets it relax over 490 ms. Readers keep scanning the page without the extra lift. The [face shader](../Assets/Resources/Showa/Passenger.shader) moves the lower lip and jaw together by up to 1.68 mm as the passenger breathes. |

Try [sitting](Glance/Sit.mp4), [standing](Glance/Stand.mp4), [boarding](Glance/Enter.mp4) and [stepping out](Glance/Exit.mp4). The body timing, foot placement and recorded poses match 0.10.27. The new facial motion plays over the existing body animation. At this distance the effect is subtle. The hair still breaks into angular sections in profile and the hands can look stiff. These captures do not establish photorealism.

On the development Mac, open `Builds/GlanceTest/Review.html` for the longer walking and carriage sequences. To repeat the two staged close-ups with a fixed camera, run `python3 -B Tools/check_platforms.py --glance --captures Builds/GlanceTrial` on a Mac. The capture samples a stationary passenger at 30 Hz with the world clock held still. The two versions use the same seeds, times and lens angles. The [checks](../Tools/check_platforms.py) require all 360 original frames in each run. The displayed film crops the originals and puts them side by side.

## Through the train doors

Open [the silent comparison](Drape/index.html) locally. In **Portraits**, move the divider across the hair at the temples of 02 and 05. Check 08 with glasses and 11 from the side. The [1980 Ogikubo street series](https://www.kyokai-dori.com/photoalbum/20051018-107.html) includes [short swept hair in profile](https://www.kyokai-dori.com/photograph/02.jpg), [coats and silhouettes in the street](https://www.kyokai-dori.com/photograph/05.jpg) and [a crowd on foot](https://www.kyokai-dori.com/photograph/07.jpg). These photographs are from another Tokyo neighbourhood. They guided the interpretation of the period. The faces and costumes are fictional. The gestures and timing are animated interpretations.

The [bob cuts](../Assets/Scripts/PassengerHead.cs) now carry three tapered wisps towards each ear. Their placement follows the height of the hairline on that side. On the return under a bob, a second set of fine strands follows the length of the hair. The [shader](../Assets/Resources/Showa/Passenger.shader) filters the two patterns separately before blending them. The first attempt twisted the texture into small whorls.

| View | Where to look |
| --- | --- |
| **Scarf → Lean** | The two coloured bands are woven along the sloping cut. Follow the tip over the blouse as the passenger bends and stands. The lower end moves farther than the one underneath. |
| **Tie → Rise** | The ends hang inside the lapels. The point moves less than the wide blade as the seated passenger leans forward. |
| **Boarding → Sill** | Watch the wrist as the passenger changes support. The free arm gives slightly before recovering. The hand carrying a case keeps the handle. |
| **Leaving → Stride** | Follow the hands and coat past the edge of the car. Check the return to a loose curl as the next foot lands. |

The two seat views and two doorway views compare 75 frames each. The doorway is a replay of a simulated companion using the local movement code. The walking route through the four lines is a separate test. On the development Mac use `Builds/DrapeTest/Review.html` for the original views and **Clips** for six films. In **Tickets** switch between the journeys offered before and after a first stamp in ten languages.

The [seat transition](../Assets/Scripts/Tokyo/TokyoBenchMotion.cs) accounts for the differing timing of the weight shift while lowering or standing. The [rig](../Assets/Scripts/Commuter.cs) samples the swing at the current point in a stride. Guests can join halfway through a movement without waiting for a simulated spring to settle. [Surface tests](../Assets/Tests/PlayMode/PassengerSurfaceTests.cs) measure the rendered displacement of each hem and the fixed knot. The [reviews](Commercial.md#independent-reviews-for-01027) still found angular ears, visible strand edges and stiff poses. Inspect the hair in motion as well as in stills. Keep Drape and Contour together for the comparisons below.

## Getting up from the bench

Open [the comparison](Contour/index.html) locally. Choose **Blue jacket** and press **Push**. On the left both hands disappear into the trousers. On the right they stay on the knees as the passenger leans forward. Choose **Yellow jacket** to check the opposite side of the aisle. Step through **Contact** to see the movement in reverse order as the passenger sits down.

The [bench motion](../Assets/Scripts/Tokyo/TokyoBenchMotion.cs) used to solve the arms before the final lean and knee movement. It now follows the thighs after that movement, bringing the palms and their shadows up together. The hands release at slightly different times. An arm that is waving remains free. The [tests](../Assets/Tests/EditMode/CommuterBalanceTests.cs) cover both sides of the bench and the six selectable body profiles. The two silent 75-frame clips compare the same Chiyoda bench turn in 0.10.25 and 0.10.26. Their recorded timestamps and camera samples match. The staged views repeat the same poses to expose clipping. They cannot establish how varied a whole carriage feels in play.

### Profiles and shirt collars

Select **Portraits**, then **07** and **Profile**. Compare the contact below the earlobe and the outline from the jaw to the chin. **01** shows glasses. The side view in [an Ogikubo shop](https://www.kyokai-dori.com/photograph/10.jpg) and the turned heads in [a crowd outside](https://www.kyokai-dori.com/photograph/04.jpg) are references from the [1980 street series](https://www.kyokai-dori.com/photoalbum/20051018-107.html). They help judge proportions around the ear, temple, shirt and neck. They do not identify Ōtemachi passengers. The faces are fictional. No pixels from these pictures are in the game.

The [head mesh](../Assets/Scripts/PassengerHead.cs) curves in under the cheekbone and narrows below the angle of the jaw at both detail levels. At close range the outer rim rolls over the inner ear, with a notch above the lobe. The [shader](../Assets/Resources/Showa/Passenger.shader) shades the skin behind it. Each cotton collar carries stitching along the curved edge. The neck shadow now follows the raised stand and falls toward the tie. The old and new 36-view sets use the same twelve faces, station and three camera angles. Background activity can change. Keep the Tress and Contour folders together.

For full-size stills, choose **Platform**, **Seated** or **Hands** in `Builds/ContourTest/Review.html` on the development Mac. **Clips** has six silent films. Use **Gates to train · 79 s** for [a continuous scripted walk](TozaiWalk.md) at 720p. Jump to **Crossing** at 32 seconds or **Reading** at 40 seconds. The other five films cover the crowd, doorway and bench at 1080p. The [reviewers](Commercial.md#independent-reviews-for-01026) still saw stiff hand poses, hard edges in the hair and seams around scarves. The previous [doorway study](Tress/index.html) isolates the walking and boarding changes from 0.10.25.

## Stepping off the train

Open [the comparison](Tress/index.html) locally. **Portraits** starts with passenger 10. Drag the divider over the parting on the silver cut. Try passengers 01, 05 and 09 for a dark fringe, glasses and a low side part. All twelve fictional adults have front, three-quarter and profile views. **Earlier** uses the previous Mac capture. The background crowd can differ. These are in-game meshes in staged poses on the Tōzai platform.

The [1980 Ogikubo album](https://www.kyokai-dori.com/photoalbum/20051018-107.html) includes [glasses beside the temple](https://www.kyokai-dori.com/photograph/02.jpg) and [a side view in a shop](https://www.kyokai-dori.com/photograph/10.jpg). I used them to judge how hair meets skin around a parting and how the ends sit around the frames. These are street references elsewhere in Tokyo. The passengers retain original faces and clothes. No one in the photos was reproduced.

The inner edge of the cut now fits the width and curvature of each forehead. The short ends sit above the skin. Light follows the averaged direction through adjoining sections of hair, including the join at the back, and the shadow on the skin follows the passenger’s own hairline. Only close heads use the extra vertex data. The [two independent readers](Commercial.md#independent-reviews-for-01025) could still identify hard fringe edges and flat ears. The remaining issues also include rigid collars and a faceted jaw at some angles. Keep the marketing claim to a historical interpretation.

### Comparing movement at the door

* [Alighting](Tress/Exit.mp4) shows the passenger in yellow stepping off. One shoe supports the body on the raised floor. The passenger looks down before transferring weight, then lifts the gaze on the platform. The deepest downward angle of the **head** in the close sample increased from 4.36° to 10.95°.
* [Footwork](Tress/Sill.mp4) shows the same action at 60 samples per second, played back at 30. The close sample begins at the start of the step. Both sole centres stayed above the gap. Their smallest sampled height over it was 52.9 mm before and 51.6 mm now. The changes target which foot bears the load and when it lands. The separate rig tests also check the heel and toe through the exit and the transition into normal walking in both directions on all four lines.
* [Boarding](Tress/Board.mp4) shows a rider in green. The range of the right hand along the body’s forward axis fell from 53.45 to 27.65 cm in frames 11–40, then from 57.37 to 53.10 cm in frames 41–70 as the stride opens up.

The recordings isolate a single crowd member in a test scene. Both sides run the same 0.10.25 models, with 0.10.24 crowd and boarding code substituted on the left. All 300 pairs agree on camera pose, path origin, speed and distance at recorded precision. The change applies to station crowds. The player and network companions use their own movements. It does not change train timing or introduce a new pose in the network protocol.

On the development Mac, `Builds/TressTest/Review.html` adds the original 1080p views of each face, seated posture and hands. **Clips** shows the crowds, boarding, bench sequences and a simulated companion at the doorway. The frame samples and measurements are under `Study` and `Verification/Movement.json`.

## Keeping pace

Open [the comparison](Pace/index.html) locally. At **Sleeve**, watch the blue jacket at the hip. At **Brisk walk**, compare the green sleeve. A shorter stride now reduces the swing of the free arm while the shoulder still moves against the hips. The forearm swings slightly out to clear the coat, then inward in front of the body. A hand carrying a case or holding a strap keeps its assigned position.

The [1980 Ogikubo photographs](https://www.kyokai-dori.com/photoalbum/20051018-107.html) show [how coats hang on pedestrians](https://www.kyokai-dori.com/photograph/05.jpg) and [a close view of glasses and hair](https://www.kyokai-dori.com/photograph/02.jpg). This street is elsewhere in Tokyo. The pictures provide visual references for fictional adults. They cannot establish gait speed, station layout or an individual passenger’s appearance at Ōtemachi. This pass retains the [0.10.23 heads](#passenger-profiles) and wardrobe. Hair edges, fingers and the fit of the jacket around the seated hip remain visible limitations.

| Staged walk | Earlier right hand travel | Current right hand travel |
| --- | ---: | ---: |
| Queue at 0.54 m/s | 53.4 cm | 30.9 cm |
| Brisk walk at 1.36 m/s | 59.9 cm | 52.9 cm |

Each distance is the range of the hand’s forward coordinate relative to the body over three seconds. The [walking](Pace/Walk.mp4) and [alighting](Pace/Exit.mp4) comparisons use a single staged commuter in a test scene. The left side uses the previous movement code in the same 0.10.24 player. All 270 camera samples matched at the recorded precision. Both walks have matching body origins. These measurements show a change in the animation. They do not measure how human it looks.

**Alighting.** The rider starts moving 0.21 seconds earlier and builds speed over 0.42 seconds. In the filmed example the largest change of speed between successive 30 fps frames fell from 1.27 to 0.15 m/s. The rider still reaches the platform edge at the scheduled time. Steps follow distance through the turns and the last 0.55 seconds ease into the queue. The boarding path is unchanged. The lab checks both directions and all four doors on each of the four lines.

**[Sitting and standing](Pace/Rise.mp4).** The rider inclines up to another 6.4 degrees before rising. Panning through the back of the bench used to reverse the body turn mid-step. It now follows the same side until the foot lands. In the separate first and third person checks, the lateral camera position changed by 2–5 mm during the weight shift. All four sampled endpoints match the previous build.

On the development Mac, open **Portraits** in `Builds/PaceTest/Review.html`. Each of the twelve passengers has three platform views and two seated views. Select an image to inspect the original 1080p frame. Choose **Clips** to see the regular station crowds, all four boarding sequences, the player taking a seat and a simulated companion moving through the doors. The paired captures, lab script and measurements are in `Study` and `Verification` beside that file.

## Passenger profiles

Open [Passenger profiles](Roots/index.html) locally. Start at **82°** with passenger 10. Drag the divider over the cheek and ear. Choose **Earlier** or **Now** for an unobstructed view. Try the same comparison with glasses and with a dark bob. The gallery pairs 36 views of twelve fictional passengers with [the previous release](Wool/index.html). Keep the two folders together when copying the gallery.

The [1980 Ogikubo album](https://www.kyokai-dori.com/photoalbum/20051018-107.html) shows [a frame running back toward the ear](https://www.kyokai-dori.com/photograph/02.jpg) and [a side view in a shop](https://www.kyokai-dori.com/photograph/10.jpg). These were useful for comparing how much of the temple shows between a fringe and the ear, where short hairs end and how the head sits above a collar. The pictures are from another part of Tokyo. No person or photographic texture was copied from them.

Light now falls more evenly across the front and base of the ear. The rim keeps its own shading. Hair tips at the temple taper in colour and end at different heights and angles. The close model uses the existing face textures, wardrobe and strand count. An earlier attempt exceeded the 6,000-vertex limit with glasses. The revised version stays under it.

[Moving camera](Roots/Turn.mp4) shows three 90-frame arcs at 30 fps. In this lab comparison the earlier side substitutes the 0.10.22 passenger head and shader. Both sides use the same poses in the 0.10.23 player, with 21 paired camera and head samples. This makes it easier to spot dark seams without comparing two different steps or blinks. **Clips** in `Builds/RootsTest/Review.html` adds walking, sitting, boarding and the doorway replay. Choose **Turning** and jump to **Blue · sit** or **Yellow · rise** to follow the feet on opposite sides of the aisle. Use **Peer replay** to pause on the approach and step forward one frame at a time. Each clip offers quarter, half and normal speed. Movement timing is unchanged in this revision.

The models still have hard edges around some fringes and uneven colour under the hair near the glasses. From the front the change is slight. See [two independent readings](Commercial.md#independent-reviews-for-01023) of the paired stills.

## The final stride

Open the [silent viewer](Wool/index.html) locally. Start with [Sitting](Wool/Seat.mp4) and pause on **Rise**. The light used to break sharply across the rounded sleeve. The jacket and sleeve now share the same lighting over the shoulder as the arm swings. The effect fades as the arm reaches up. [Stairs](Wool/Stairs.mp4) uses the same camera and body angles as the previous version at twelve sampled moments. [Boarding](Wool/Door.mp4) shows the same coat from behind, where the difference is subtle. These are local game captures. The two halves compare jacket shading.

**Portraits** shows twelve fictional adults looking ahead, at 43° and at 82°. The [1980 Ogikubo collection](https://www.kyokai-dori.com/photoalbum/20051018-107.html) includes [a side view at an optician’s](https://www.kyokai-dori.com/photograph/02.jpg) and [pedestrians in coats](https://www.kyokai-dori.com/photograph/05.jpg). The pictures help check the silhouette from ear to collar and how the coat slopes into the upper arm. The photographs come from another Tokyo neighbourhood. No pixels or identities were transferred. The faces and hair in this build use the existing artwork. Temple edges, ears, stripe alignment and stiff collars still give away the models.

### Watching a companion

When a rider sits down, boards or gets out, the observer normally sees walking 100 ms behind the latest packet. Switching straight to that packet could skip the last half step. The observer now continues from the visible position and heading when the gap is at most 35 cm and both locations pass the platform, doorway or carriage checks. Seat ownership and the actual passenger position still follow the server.

* In the two-packet tests, a 26 cm step and 24° turn previously left 13 cm and 12° to travel. The revised start matches the sampled position within 1 mm and the angle within 0.001°. Tests cover boarding and alighting at Ōtemachi and Ōchanomizu, both sides of a Marunouchi bench and a larger correction that skips smoothing.
* On the development Mac choose **Clips → Peer replay** in `Builds/WoolTest/Review.html`. It sends a 16 cm step and 24° turn just before boarding and alighting at Ōtemachi. At 15 packets per second, the first crossing frame is 8 cm and 12° into that step. The camera records 30 frames per second. Each shot ends at the confirmed position. The replay is local and does not test internet latency.
* To repeat the doorway check, use `python3 -B Tools/check_platforms.py --door-walk "$(command -v ffmpeg)" --captures Builds/PeerReplay` from a fresh checkout on the Mac. The lab uses a muted offline player and a fixed camera.

## Four steps to the landing

[Step through the comparison](Crossing/index.html) or watch the [silent film](Crossing/Stairs.mp4). On the left, the commuter has the same posture whether climbing or descending. On the right, he brings his chest forward on the way up and watches the next few steps on the way down. He starts looking ahead before the last step. The degree of lean varies by rider.

The camera follows the last four treads twice. In the first frame of each direction the earlier torso inclined about 6.6° forward. The new poses measured 9.4° climbing and 3.7° descending. On descent the head angled down 17.7° compared with 11.4° earlier. These are rig measurements on one staged character. Each route supplies the length of its flight so the gaze can lift as a rider approaches the landing, including on the longer Ōchanomizu stairs. The same code drives visible remote passengers.

[Tokyo street photographs from 1980](https://www.kyokai-dori.com/photoalbum/20051018-107.html) informed the existing hair outlines, glasses and clothing. The faces are fictional, and the poses are hand-authored. The shirt collar, edge of the hair and jacket shoulder still look stiff in profile. The album cannot establish a particular commuter’s gait.

On the development Mac open `Builds/CrossingTest/Review.html` and choose **Clips** to inspect walking, boarding, sitting and turning. The extra captures check the existing motions. This revision changes stair movement. The frame measurements are in `Builds/CrossingTest/Verification/Stairs.log`.

## Riding the Chiyoda Line

[Watch the sleeper](Bridge/Sway.mp4) or open the [frame viewer](Bridge/index.html) locally. The same character sits in the same place twice. The left view keeps the ordinary breathing and head motion. On the right the rider also responds to the forces that move the hand straps. The two seconds of acceleration and two seconds of braking are compressed for inspection, with a cut past cruising speed. The carriage and camera stay fixed.

| Comparison at 30 frames per second | Head movement along the track relative to the fixed case |
| --- | ---: |
| Start | 0 mm |
| Frame 31, pulling away | −45.5 mm |
| Frame 91, braking | +45.1 mm |
| End | 0 mm |

The passenger leans from the hips. Someone looking down at a paper follows it more closely than someone watching the aisle. The sleeper yields the most. Both benches use the same carriage coordinates even on a bend. Tests check both shoes, hips and the resting hand as the force reverses. This response applies to seated background passengers and leaves the player camera alone.

To repeat this comparison on a Mac, run `python3 -B Tools/check_platforms.py --sway /path/to/ffmpeg --captures Builds/SeatLoadCheck` with the installed encoder and an unused destination. The silent source reel shows the stationary and loaded views in sequence. The viewer crops the same windows and aligns them side by side. The check compares both rest poses, the sign and amplitude of the two peak responses and the sampled train inputs.

### Along the forehead

| 0.10.19 | 0.10.20 |
| --- | --- |
| ![Earlier part on the Tōzai platform](Bridge/oldp0-0.webp) | ![Varied wisps at the edge of the part](Bridge/newp0-0.webp) |

Compare **Passengers** in the viewer at 0°, 43° and 82°. A group of hairs turns in at the forehead, where the inside edge of the cap now closes closer to the scalp. Highlights vary along the direction of the comb. Fine detail fades with distance. The [1980 section of the Ogikubo street album](https://www.kyokai-dori.com/photoalbum/20051018-107.html) shows the sweep over the ear in an [optician’s shop](https://www.kyokai-dori.com/photograph/02.jpg) and silhouettes of short cuts against coats [in the street](https://www.kyokai-dori.com/photograph/04.jpg). These are Tokyo references from another neighbourhood. The faces are fictional. We used no photographic pixels from this album in the game. Ear contours, the silver fringe and strands along the temples can still look hard at this zoom.

Choose **Clips** in `Builds/BridgeTest/Review.html` for platform walking, boarding across the four lines, sitting and turning. The earlier [boarding turn](#the-turn-into-the-aisle) and [stair work](#on-the-station-stairs) carry forward.

## The turn into the aisle

[Watch the four-second comparison](Corridor/Aisle.mp4) or open [the viewer](Corridor/index.html) locally. Start with **First glance**. In the second shot, switch between **Last step** and **At rest**. Both sides use the current passenger mesh, carriage and lighting. The left side uses the earlier movement routine. The right side uses 0.10.19. These are staged close-ups inside a Chiyoda train. The camera is closer than a normal ride.

The [boarding motion](../Assets/Scripts/Commuter.cs) turned off ordinary eye and neck tracking as the passenger turned. At rest, the head jumped back to its normal direction in a single frame. Now the eyes find the aisle on the first step. During the last step the neck eases back to the passenger's usual focus. The eyelids still blink independently. The [Play Mode check](../Assets/Tests/PlayMode/CommuterGaitTests.cs) tests both directions and four animation seeds.

| Change in head direction entering the first idle frame at 30 fps | 0.10.18 | 0.10.19 |
| --- | ---: | ---: |
| First shot, turning away | 5.39° | 0.06° |
| Second shot, turning toward the camera | 5.40° | 0.15° |

These are two samples of a 1.48-second turn. The first and last shots use different passengers. The measurements come from the direction of the head joint in consecutive frames. They do not measure whether players perceive the passengers as lifelike.

### How the glasses fit

| 0.10.18 | 0.10.19 |
| --- | --- |
| ![Brown frames before fitting](Corridor/oldp0-82.webp) | ![The arm curves down behind the right ear](Corridor/newp0-82.webp) |

Choose **Passengers** and compare the four frames at 43° and 82°. Each arm tapers from the hinge, rests over the ear and turns in behind it. The top edge catches the carriage light. The width now follows the head. Sharing the bends keeps both rims, the bridge and the arms at 168 vertices altogether. The [fit tests](../Assets/Tests/EditMode/PassengerFaceTests.cs) check both sides at both detail levels.

The [Ogikubo album from 1980](https://www.kyokai-dori.com/photoalbum/20051018-107.html) includes [a profile in an optical shop](https://www.kyokai-dori.com/photograph/02.jpg) and [street clothing](https://www.kyokai-dori.com/photograph/04.jpg). The small images help judge the outline of hair, glasses and collars. The arms and hinges are inferred. The commuters are fictional. No album pixels are in the game. The hair clumps, skin texture, jawlines and jacket folds still look artificial at close range.

On the development Mac, open `Builds/CorridorTest/Review.html` for the close-ups, [transfer comparison](Otemachi.md#leaving-the-tozai-stairs) and four silent clips. `Aisle` contains 240 source frames. `Profiles` and `Previous/Profiles` hold 36 portraits apiece. `Verification/Aisle.log` records the direction changes. The arm fitting and boarding turn are new. Walking, sitting and standing retain their earlier footwork, checked again in this build.

## On the station stairs

[Open the silent comparison locally](Sign/index.html). Try **Toe lift**, step forward to **Foot down**, then select **Heel lift** to see the return trip. The [four-second clip](Sign/Stairs.mp4) uses one Tōzai stairway at Ōtemachi. Both halves use the current models, lighting and camera. The left half runs the walking routine from 0.10.17. The right half shows the new motion. This close camera and the comparison actor were staged for inspection.

The [ankle](../Assets/Scripts/Commuter.cs) now rotates during the free part of the step. The heel stays low as the toe clears the uphill edge. On descent the toe reaches down first. The shoe levels before taking weight. The [Play Mode test](../Assets/Tests/PlayMode/CommuterGaitTests.cs) samples five points on each sole at 31 instants for six body types, alternating the leading foot. It checks both directions on 160 and 165 mm risers. During the middle of the step the toe and heel differ in height by 40 to 67 mm. The planted sole stays within 1 mm of its tread in these cases.

### Above the ear

| 0.10.17 | 0.10.18 |
| --- | --- |
| ![Earlier silver crop](Sign/earlier9.webp) | ![New ear folds and finer temple hair](Sign/now9.webp) |

In **Profiles**, choose **Silver hair** and **Glasses**. The [ear mesh](../Assets/Scripts/PassengerHead.cs) leans back above the canal and has a raised inner fork, a recess beneath the outer rim and a fuller lobe. I adjusted the front edge after a test view showed a gap beside the temple. The [shader](../Assets/Resources/Showa/Passenger.shader) softens the short hair around the temple and shades the pinna in its own coordinates. The [geometry checks](../Assets/Tests/EditMode/PassengerFaceTests.cs) measure the clearance on both sides of twelve heads.

I used the [1980 Ogikubo street album](https://www.kyokai-dori.com/photoalbum/20051018-107.html), including [one street view](https://www.kyokai-dori.com/photograph/02.jpg), to judge the shapes of short haircuts and how much ear they leave visible. The ear shapes and faces are fictional. No photographic pixels were imported from the album. The hair still separates into visible bands and the edges of the ears and jaws look angular up close. The images are work in progress.

On the development Mac, open `Builds/SignTest/Review.html` and select **Passengers in motion**. Pick a line or camera and step through the contact frames. The two sets of 36 matched portraits are in `Builds/SignTest/Profiles` and `Previous/Profiles` under the same folder. See `Stairs` for 240 source frames and `SeatTurn`, `Seat`, `People` and `Boarding` for silent motion checks. Sitting and boarding use the earlier motion described below.

## Taking a seat

[Open the comparison locally](Lapel/index.html). In **Bench turn**, click **Feet** and step through frames 2–6 and 9–13. The left half shows 0.10.16 and the right half shows 0.10.17. The [silent comparison](Lapel/Turn.mp4) combines both shots into one stream. It shows each side of the Chiyoda carriage once at 30 frames per second. The viewer starts paused and offers quarter speed.

The free shoe used to stay parallel to the floor throughout a backward step. The [turn](../Assets/Scripts/Tokyo/TokyoBenchMotion.cs) now lifts the toe and rolls toward the ball of the foot before the heel comes down. The same motion reverses as the passenger stands up. The centre of the sole follows the original arc, which rises 49 mm. [Balance checks](../Assets/Tests/EditMode/CommuterBalanceTests.cs) sample both feet on each side of the carriage at five starting headings.

Two local clients completed the standard and delayed first-frame bench trials. Each produced 69 checked views. In the delayed trial the first frame after a pause of about 1.43 s on sitting and 1.57 s on rising held the original position. Both players then completed the movement. See `Builds/LapelTest/Verification/Bench.json` and `FirstDraw.json`.

### The shirt under the jacket

| Before | After |
| --- | --- |
| ![Old collar and knot on a pale checked suit](Lapel/a8-0.webp) | ![Long points tucked under the jacket, stripe turning across the knot](Lapel/b8-0.webp) |

Select **Shirts & ties** for four versions of the shirt, each seen head-on and at 32°. I used the [1980 street photographs](https://www.kyokai-dori.com/photoalbum/20051018-107.html) for silhouettes and a [photograph dated 30 May 1980](https://globe.asahi.com/article/11660787) for the relationship between a folded white collar, knot and dark lapel. No likeness or photographic pixels from those images were imported. The patterns, colours and cuts are interpretations. This pass retains the existing faces and hairstyles.

The [shirt points](../Assets/Scripts/PassengerTailor.cs) roll over the stand and tuck under the jacket. Each point carries the seam distance along its leading edge. The [shader](../Assets/Resources/Showa/Passenger.shader) weaves stripes into the silk, changes their direction at the knot and softens them as the image shrinks. Separate stripe strips used to bridge the dimple. The [tests](../Assets/Tests/EditMode/PassengerShoulderTests.cs) check the tips against the surface of each jacket, the shirt below the knot and the existing body mesh budget. The collar and shoulders still show angular edges at close range.

Look under `Builds/LapelTest/` for the full-resolution views in `Tailoring`, `Profiles`, `BenchViews` and `Press`, and the four silent clips in `SeatTurn`, `Seat`, `People` and `Boarding`. The earlier two portrait sets are in `Previous`.

## Room to board

[Open the comparison locally](Passage/index.html) and select **Chiyoda → Waiting → Compare**. At 11.23 seconds into the stop the passenger in the brown jacket used to walk through the man waiting with a case. Now he steps further away from the train and passes behind the queue. Select **Passing** and **Boarding** to follow him. The same change applies on the Tōzai and Mita islands. On the Marunouchi side platforms the doors are farther apart and the columns occupy the alternative path.

| 0.10.15 · Chiyoda track 5 | 0.10.16 · Same camera and instant |
| --- | --- |
| ![The brown jacket overlaps the grey suit](Passage/C-24-before.webp) | ![The man in brown walks behind the queue](Passage/C-24-after.webp) |

[Watch the silent ride](Passage/Boarding.mp4) from the Tōzai stairs through the platform crowds to a Marunouchi carriage. The cut combines separate takes. To see the full walk between platforms, open `Builds/PassageTest/Walk/index.html`. The 768.59 m length measures the route inside the game. It is not a survey of the historical passages.

The [paths](../Assets/Scripts/Tokyo/OtemachiExchange.cs) preserve the timetable. At the Chiyoda instant above, the distance between passenger centres increased from about 21 cm to 1.22 m. The [tests](../Assets/Tests/EditMode/OtemachiExchangeTests.cs) sample all 28 pairs of eight door passengers 120 times per second throughout a stop. They check both directions on all four lines with the offline and timetable intervals. Each sample needs at least 73 cm of separation. This covers those scripted paths only. A traveller may still cross close to the camera, and bags and sleeves can extend into the gap.

## The morning rush at Ōtemachi

These images come from the same three views in the isolated Mac player. In `Builds/MorningRushTest/Review.html`, compare twelve passengers at three angles. Expand the seven silent recordings to step through a turn onto a seat or the crossing at the door. The game runs offline with `Start-silent.command`.

| Look for | 0.10.14 | 0.10.15 |
| --- | --- | --- |
| Gaps above the brow | ![Bob with a row of dark points](MorningRush/Face1-43-before.webp) | ![Two layers with warm reflected light](MorningRush/Face1-43-after.webp) |
| The short grey fringe | ![Silver hair from the front](MorningRush/Face9-0-before.webp) | ![Brushed ends along the forehead](MorningRush/Face9-0-after.webp) |
| Sideburn and the shadow below the ear | ![Glasses and edge of collar](MorningRush/Face0-43-before.webp) | ![Separated locks and moving jaw shadow](MorningRush/Face0-43-after.webp) |

The [1980 Ogikubo series](https://www.kyokai-dori.com/photoalbum/20051018-107.html) shows [the line of a collar against the hair](https://www.kyokai-dori.com/photograph/04.jpg) and [a short cut in profile](https://www.kyokai-dori.com/photograph/02.jpg). I used the photographs as visual references for fictional characters. They provide no measurements of Ōtemachi itself.

The [close head mesh](../Assets/Scripts/PassengerHead.cs) now splits each of 104 locks into two curved ribbons with a shared anchor. No triangles bridge the visible tips. The close and distant vertex budgets stay fixed. The [passenger shader](../Assets/Resources/Showa/Passenger.shader) brings some of the underlying skin colour into the thin tips and shades the throat using its position after the neck turns. Some angular contours remain at the temple and at the join under the chin. The original two portrait sheets, clothing and faces have not been replaced.

### First visible movement on the bench

A guest can commit a seat change after the host has drawn the remote model. If that host then stalls before the next frame, an old rule cancelled the bend because the animation clock was still at zero. The [remote motion history](../Assets/Scripts/PassengerMotion.cs) can now keep a confirmed starting position for at most 100 ms while the receive queue drains. It still requires a new, matching observation to move. A different car, lost visibility, a walking passenger or an expired hold cancels the animation.

In separate temporary players with the earlier condition restored, stalling at this point moved the model 1.024 m on sitting and 0.988 m on standing in one frame. In the revised player both first frames stayed at the original position, then fresh updates advanced the movements. See `Verification/oldpath.log`, `oldrise.log`, `FirstDraw.json` and `FirstDraw/` under `Builds/MorningRushTest`. This reproduces a defect consistent with the previous missed rise. The older log did not record the order of events.

Run the [companion trial](../Tools/check_journey.py) with `--case companion --bench --bench-first-draw --captures DIR` and the isolated graphics-enabled companion executable. The test sleeps only the host after a change has arrived, before its first draw. Each direction needs a pending frame, an unchanged frame, a fresh update and actual hip travel. Run the regular and mid-motion pause trials separately.


## On the platform at Ōtemachi

[Watch the silent film](PlatformFaces/Passenger.mp4) or open [the twelve portraits](PlatformFaces/index.html) locally. Choose a passenger, then **0°** (Front), **43°** or **82°**. In **Compare**, drag across the face. Use the arrow keys to move between people. **Detail** enlarges the selected view. The full-size frames show the Tōzai platform behind the passenger.

| Close view | 0.10.13 | 0.10.14 |
| --- | --- | --- |
| Nose and lower lip | ![Earlier short-haired passenger](PlatformFaces/Face2-82-before.webp) | ![Revised silhouette in profile](PlatformFaces/Face2-82-after.webp) |
| Behind the glasses | ![Earlier ear and jaw](PlatformFaces/Face0-43-before.webp) | ![Curved ear behind glasses](PlatformFaces/Face0-43-after.webp) |
| Silver hair at the temple | ![Dark band at the roots](PlatformFaces/Face9-43-before.webp) | ![Short ends turned toward the brow](PlatformFaces/Face9-43-after.webp) |

In the [1980 street series from Ogikubo](https://www.kyokai-dori.com/photoalbum/20051018-107.html), the [man in profile in the optical shop](https://www.kyokai-dori.com/photograph/02.jpg) shows the shape of a swept part, the arm of the glasses and the space between ear, jaw and shirt. [A man in a patterned shirt](https://www.kyokai-dori.com/photograph/07.jpg) shows a high forehead and a close cut over the ear. The [street scene](https://www.kyokai-dori.com/photograph/04.jpg) shows the fall of a jacket collar against the nape. The figures are fictional. No pixels or identities were taken from these photographs. The series does not show the Ōtemachi platforms or establish how people there moved.

The [face mesh](../Assets/Scripts/PassengerHead.cs) rounds the tip of the nose, draws the chin back from the lips and tucks the ear into the temple. The fine ends of the fringe taper closer to the forehead. The [neck](../Assets/Scripts/PassengerTailor.cs) has two more cross sections. As the head turns, the upper rings follow part of its rotation while the shirt stays fixed. The [shader](../Assets/Resources/Showa/Passenger.shader) moves the jaw shadow with the head. The existing two portrait sheets supply the skin. The ends of the hair still form clumps. A distinct seam remains where the head meets the throat in some poses.

### Walking between lines

The [walking pose](../Assets/Scripts/Commuter.cs) now adds a small pitch movement in time with the stride. It eases away as a rider looks at the gap or takes weight inside the train. The neck keeps following the head on the bench and during the turn to sit. The [Play Mode check](../Assets/Tests/PlayMode/PassengerTailorTests.cs) samples the actual shader rotation on the jacket at 96 points across six outfits.

Previously, crossing an internal track boundary could make a friend jump ahead by the full interpolation delay. [PassengerMotion](../Assets/Scripts/PassengerMotion.cs) keeps the previous walking samples when the old and new positions can both be drawn on the same floor. The new route, direction and stop take effect immediately. A different train, stale signal, invalid position or jump still clears the old steps. The [tests](../Assets/Tests/EditMode/PassengerMotionTests.cs) walk across Ōtemachi, Shinjuku, Tokyo, Akasaka-mitsuke and Ochanomizu and through two train arrivals. At 15 updates per second, the test expects two 10 cm advances across a 20 cm sample interval.

Open `Builds/PlatformFacesTest/Review.html` on the development Mac to compare seven recordings. Pause and switch versions at the same frame. Try **Walking**, **Boarding** and **Turning** at half speed. The two sets of 144 views each include 36 face angles, 36 hair angles, 36 outfits and angles, 24 seated views and 12 greetings. An additional 12 pairs per version isolate the effect of the lenses. These checks cover consistency and movement. They cannot establish photographic realism.

## Autumn on the Tōzai Line

[Watch the 17-second silent cut](Tailoring/Passenger.mp4) or open [the fabric comparison](Tailoring/index.html) in a local browser. Choose a coat and an angle, then drag **Compare** across the lapel. **Full frame** opens the original camera view. On the development Mac, `Builds/HerringboneTest/Review.html` adds a second colour per coat and seven silent recordings with frame controls for both builds.

| Ōtemachi | 0.10.12 | 0.10.13 |
| --- | --- | --- |
| Weave above the breast pocket | ![Earlier cream coat](Tailoring/Face5-32-before.webp) | ![Herringbone and diagonal lapel](Tailoring/Face5-32-after.webp) |
| Check at the notch | ![Earlier ochre jacket](Tailoring/Face2-0-before.webp) | ![Smaller check around the notch](Tailoring/Face2-0-after.webp) |
| Back of the collar | ![Gap looking down into the neck](Tailoring/Face0-156-before.webp) | ![Collar seated on the shoulder](Tailoring/Face0-156-after.webp) |

The [Ogikubo shopping street album from 1980](https://www.kyokai-dori.com/photoalbum/20051018-107.html) shows [hair, glasses and collars](https://www.kyokai-dori.com/photograph/02.jpg), [checked outerwear](https://www.kyokai-dori.com/photograph/04.jpg) and [a patterned shirt](https://www.kyokai-dori.com/photograph/07.jpg). These views guided the scale of the patterns and how much collar to show. The people and fabric designs are fictional. The pictures cannot establish what a particular passenger wore at Ōtemachi in October.

The [coat mesh](../Assets/Scripts/PassengerTailor.cs) now carries a distance from the lapel edge. The [fabric shader](../Assets/Resources/Showa/Passenger.shader) follows that edge around the notch, turns the weave with the lapel and fades fine lines with distance. The collar now returns toward the neck. All six cuts were photographed in Unity at 0°, 32° and 156° in two colours per build. The first colour is shown here. The models still have angular faces and shoulders, repeated folds and visible joins. This pass retains the previous face and hair artwork.

### When a friend takes a seat

We reproduced the previous build’s missing bend using an instrumented two-player ride. The guest stopped drawing frames for 0.733 seconds and then saw a fully seated passenger in all 121 samples. In 0.10.13, [remote motion](../Assets/Scripts/PassengerMotion.cs) can resume after a short stall if the passenger was stationary in two recent updates and a fresh position confirms the same train and a valid movement. A paused movement can hold its last visible pose for up to 100 ms while queued messages arrive. A gap of two seconds ends recovery. No seats change hands during this visual correction.

| Observer and interrupted movement | Measured gap | Hip height during movement |
| --- | ---: | ---: |
| Guest before sitting | 0.731 s | 0.715 m |
| Host midway down | 1.500 s | 0.714 m |
| Guest before standing | 1.667 s | 0.574 m |
| Host midway up | 0.707 s | 0.595 m |

Both passengers ended standing clear of the bench. To repeat, use [the network lab](../Tools/check_journey.py) with a lab player and `--case companion --bench --bench-stalls`. The forced pauses occur only in the test observer. See `Builds/HerringboneTest/Verification/BenchStalls.json` and `prior.log` on the development Mac. The silent preview shows the ordinary animations. Walking and boarding use the previous movement curves. Slow machines and live networks still need separate tests.

## A passing glance

[Compare the portraits](Glances/index.html) in a local browser. Choose **Slide** to reveal the previous build. The same camera, passenger and time are used in each comparison. The head can turn differently in response to a glance.

| Tōzai at Ōtemachi | 0.10.11 | 0.10.12 |
| --- | --- | --- |
| At the temple | ![Old temple behind the glasses](Glances/Face3-43-before.webp) | ![New cheek texture behind the glasses](Glances/Face3-43-after.webp) |
| Fringe | ![Older bob facing the camera](Glances/Face4-0-before.webp) | ![Softer light across the bob](Glances/Face4-0-after.webp) |
| Above the scarf | ![Previous curve at the nape](Glances/nape-before.webp) | ![New curve at the nape](Glances/nape-after.webp) |

The [1980 Ogikubo street photographs](https://www.kyokai-dori.com/photoalbum/20051018-107.html) show [a cheek behind glasses, hairline and shirt collar](https://www.kyokai-dori.com/photograph/02.jpg) and [coats and bags in motion](https://www.kyokai-dori.com/photograph/04.jpg). These are references for everyday Tokyo dress and proportions. The passengers are fictional. The pictures do not establish who used Ōtemachi or how they moved. This pass retains the existing wardrobe and portrait artwork.

The [head mesh](../Assets/Scripts/PassengerHead.cs) rounds the transition from the parting to the temples while preserving the hairline. The [shader](../Assets/Resources/Showa/Passenger.shader) filters fine variation from each character’s own cheek before continuing it onto the side of the face. The shadows beneath the bob carry less of the highlight from the strands above. Some fringes still look cut from a solid shape, especially on the silver hair. The ears, lower eyelids and joins under the jaw remain visible as modelled surfaces.

### Watching a movement

[Watch the silent film](Glances/Passenger.mp4) for 21 seconds of the new build. It follows a walk on Tōzai, a passenger boarding, two passengers taking seats and a reader and her neighbour on Chiyoda.

Open `Builds/PortraitLightTest/Review.html` and expand **Watch seven silent passenger clips**. Pause, choose **½ speed** or step with **−1** and **+1**. Switching versions keeps the frame. All recordings use the same 30 fps capture clock on one Mac.

* **Walking** — the eyes settle on a target in 85 ms. The [neck](../Assets/Scripts/Commuter.cs) begins to turn 95–156 ms after the start of the glance and eases to a stop. A walking rider turns less than a seated rider. Newspaper readers and sleepers keep their own poses.
* **Boarding** — as a [commuter in the queue](../Assets/Scripts/Tokyo/BoardingStride.cs) checks the gap, the chin follows the eyes by about a third of a step. The landing still follows the planted shoe. **At the doors** shows the separate path for a remote player.
* **Sitting** — in **Turning**, look at the [passenger turning toward a cushion](../Assets/Scripts/Tokyo/TokyoBenchMotion.cs). The gaze goes first, the chin dips and turns toward the leading foot, then the passenger looks up. The extra angle vanishes at both ends of the motion. **Sitting** shows the first-person and shoulder cameras.

The local comparison includes 108 views per build across profiles, hair, greetings and bench scenes, plus a separate test of 12 pairs of spectacle images. The [gaze tests](../Assets/Tests/EditMode/PassengerLensTests.cs) sample 10 seconds per seed at 120 Hz. The [mesh tests](../Assets/Tests/EditMode/PassengerFaceTests.cs) check symmetry across the wrap, the fixed hairline and the shape of the tips. None of these checks establish photographic realism.

## Through the doors

Open [Through the doors](Doorway/index.html) locally to compare the same frame in two builds. In `Builds/SillStepTest/Review.html` use **½ speed**, **−1** and **+1**. Switch versions while paused. The first 14 frames are at rest. The dot follows the centre of the passenger at the floor. The drawing is schematic.

| At the Tōzai doors | 0.10.10 | 0.10.11 |
| --- | --- | --- |
| Boarding, frame 39 | ![Straight approach before the turn](Doorway/Board-prior.webp) | ![Curved approach to the opening](Doorway/Board-current.webp) |
| Leaving, frame 165 | ![Previous step out](Doorway/Leave-prior.webp) | ![Passenger approaching the sill from inside](Doorway/Leave-current.webp) |

The [local crossing](../Assets/Scripts/Tokyo/TokyoDoorStep.cs) and [remote passenger](../Assets/Scripts/PassengerMotion.cs) now share one path. The passenger slows when approaching from the side, follows a tangent into a short circular arc and straightens before the sill. The clock still shortens the crossing near departure. The ticket, presence and train assignment change immediately. Bystanders in the platform queue have their own animation.

We sampled both builds at 60 Hz across the four Ōtemachi lines, both directions, starting 1.11 m to one side of the door centre. The initial distance from the train centre was 2.18 m outside or 0.43 m inside. The largest change in direction between successive displacements over 1 mm fell from **48.3° to 3.0°** boarding and **39.7° to 3.0°** leaving. The first sample at the end of the path moved from 1.27 to 2.27 seconds boarding and from 1.35 to 2.20 seconds leaving. These are travel directions for one approach in a normal dwell. They do not measure the rotation of individual feet or the passenger’s gaze. The brief turn can still look rushed at closing time.

The raw paths and measurement script are in `Builds/SillStepTest/Verification/{Previous.csv,Current.csv,RailCurveStudy.cs}`. The [door tests](../Assets/Tests/EditMode/TokyoDoorStepTests.cs) also check both edges of the boarding area. The [projection tests](../Assets/Tests/EditMode/PassengerMotionTests.cs) compare another rider’s view against the local position. The Tōzai recording feeds 15 updates per second to the remote rig on one Mac. It does not require a live connection.

![The woman sits beside the reader on Chiyoda](Doorway/Seat-current.webp)

**Correction to the Chiyoda recording.** The old second shot placed a staged passenger 3 cm from the seated reader. That made his paper pass through her jacket. Ordinary play already reserves his place. Both shots now check the sit and stand commands on the appropriate side before recording. Do not use the earlier second shot to judge clothing or seat clearance.

To record each view in a fresh folder, use the Mac desktop and an FFmpeg executable. The test app runs offline with its mixer disabled.

```sh
python3 -B Tools/check_platforms.py --door-walk "$(command -v ffmpeg)" --captures Builds/DoorWalkTrial
python3 -B Tools/check_platforms.py --seat-turn "$(command -v ffmpeg)" --captures Builds/SeatTurnTrial
```

## Under the lights

Try [Under the lights](Optics/index.html) in a local browser. Select **Slide** and drag across the glasses. The first four portraits compare two exposures of the same pose in 0.10.10. Only the glass is removed in the first exposure. **Parting**, **Shirt**, **Bob** and **Reader** compare 0.10.9 and 0.10.10. On the development Mac, `Builds/SpectacleTest/Review.html` also includes the original PNGs and six silent clips.

| Bare frames | Glass in place |
| --- | --- |
| ![Wire frames with the glass hidden](Optics/Glass3-0-before.webp) | ![Overhead lights reflected on the two lenses](Optics/Glass3-0-after.webp) |
| ![The outside of the round rim projects beyond the face](Optics/Glass11-0-before.webp) | ![The platform remains visible through the far rim](Optics/Glass11-0-after.webp) |

| 0.10.9 | 0.10.10 |
| --- | --- |
| ![Part above the wire frames](Optics/wave-before.webp) | ![Fine ends falling over the part](Optics/wave-after.webp) |
| ![Shirt collar below the ear](Optics/collar-before.webp) | ![The collar rises at the back and returns towards the tie](Optics/collar-after.webp) |
| ![Chestnut hair above the scarf](Optics/chestnut-before.webp) | ![Smoother crown turning in towards the nape](Optics/chestnut-after.webp) |

The [Ogikubo street archive](https://www.kyokai-dori.com/photoalbum/20051018-107.html) dates the [shop portrait](https://www.kyokai-dori.com/photograph/02.jpg), [shoppers](https://www.kyokai-dori.com/photograph/04.jpg) and [street view](https://www.kyokai-dori.com/photograph/08.jpg) to 1980. The shirt stand, the frame against the eyebrow and the hair at the temple are observations from street scenes in Tokyo. The passengers are original characters. The reflections interpret station and carriage lighting. Facial texture and proportions still come from the existing portraits.

* The [frame mesh](../Assets/Scripts/PassengerHead.cs) shares its inner edges with two transparent triangle fans, 18 triangles per lens. The [lens shader](../Assets/Resources/Showa/Spectacles.shader) transmits the scene behind each opening and reflects the banks of lights as the head turns. It uses a curved surface normal over a flat pane. The rim shadow stays on the skin. No prescription distortion is simulated.
* Only nearby wearers need the extra draw. A single glass material serves all four frames in a scene. A distant crowd mesh has no glass pass. When a passenger changes style or moves closer, the matching set of materials returns. [Play Mode tests](../Assets/Tests/PlayMode/PassengerTailorTests.cs) check the switch on all twelve styles.
* The [hair](../Assets/Scripts/PassengerHead.cs) follows a smoother curve between rows at the crown. The [collar](../Assets/Scripts/PassengerTailor.cs) rises by up to eight millimetres under the ear and rolls towards the shoulder. The ends of the fringe, the neck seam and the movement of heavy cloth still look modelled in some close views.

### Check the glass separately

Run this on the Mac in a desktop session. The temporary player runs offline with audio disabled. Use an empty destination that does not already exist.

```sh
python3 -B Tools/check_platforms.py --glass --captures Builds/LensTrial
```

[The test](../Tools/PlatformProbe.cs) holds the platform, clock, passenger and camera fixed for three exposures. It saves the view with glass and the first without it. A second exposure without glass measures variation from screen shading. Near the rims, a change of eight levels in an RGB channel counts as one changed pixel. The test requires the first difference to exceed the control by at least 80 pixels.

All twelve comparisons passed at 1920 × 1080 on Metal. The smallest excess was 644 pixels. The first trial used an 82° body turn. The bob hid most of one pair, leaving a difference of only 41 pixels above the control. The glass test now uses 0°, 43° and 60°. The separate 108-view comparison keeps 82° and the three rear angles. These numbers measure whether the glass affected the picture. They do not measure photorealism.

## Walking on a moving train

A passenger who takes a step down the aisle should cover the same distance in the eyes of someone aboard and someone on the platform. The old stride included movement of the observer’s train. [PassengerMotion](../Assets/Scripts/PassengerMotion.cs) now measures movement on the passenger’s floor and rotates that step into view. At the doors it follows the crossing relative to the landing. Sitting down, losing sight of someone or receiving a discontinuous position starts a new measurement. A rider’s initial stance follows their identity within the ride.

![Agreement between observers during a four-second walk, pause and restart](Footing/ankles.svg)

* In two separate Unity Play Mode runs, one observer saw the local floor. The other saw a projection turned through 90° and moving at 2.2 m/s. The simulated passenger walked at 1.25 m/s for 1.5 seconds, stopped for one second and walked another 1.5 seconds. Both observers received the same samples.
* After bringing the ankle joints into the same coordinates, the larger left or right discrepancy per frame had a median of **231 mm in 0.10.8** and **under 1 mm in 0.10.9**. The peak fell from 688 mm to under 1 mm across the 240 frames. Each ankle is a point on the shin, above the sole. The probe source, raw values and Unity results are in `Builds/FootingTest/Verification/FootTrial/` on the development Mac.
* The [automated test](../Assets/Tests/PlayMode/CommuterGaitTests.cs) also changes direction during the walk and compares both shin transforms. These tests measure agreement between observers. They cannot establish the naturalness of foot contact, motion over the internet or how people walked in 1980.

See [A seat for two](Footing/index.html#bench-walk) for a pair of game views and [the earlier period photographs and renders](#the-hairline-and-the-collar) for appearance. Faces, hair and tailoring are unchanged in this build. The characters still look modelled at close range.

## The hairline and the collar

Open [Faces at Ōtemachi](Temple/index.html) locally. Select **Compare** and drag the divider. Try **Swept wave** at the Tōzai platform, then follow the reader with the black frames to **Evening paper** in a Chiyoda car. On the development Mac, `Builds/TempleTest/Review.html` includes six silent films. Expand **Follow a blink in five frames**, choose a passenger and drag through the five stills. Each person blinks on their own clock. The five samples are open, closing, closed, opening and open again.

| 0.10.7 | 0.10.8 |
| --- | --- |
| ![The hair crosses the cheek](Temple/wave-before.webp) | ![The hair curves back above the cheek](Temple/wave-after.webp) |
| ![An angular edge at the lapel](Temple/scarf-before.webp) | ![Silk turned back towards the neck](Temple/scarf-after.webp) |
| ![Reader looking down in the first car](Temple/paper-before.webp) | ![Reader with a shorter temple above the black frame](Temple/paper-after.webp) |

The [Ogikubo shopping street collection](https://www.kyokai-dori.com/photoalbum/20051018-107.html) dates the [glasses, temple and shirt collar](https://www.kyokai-dori.com/photograph/02.jpg), [shoppers with bags](https://www.kyokai-dori.com/photograph/04.jpg) and [longer hair in profile](https://www.kyokai-dori.com/photograph/08.jpg) to 1980. These are street photographs in Tokyo. The passengers are original characters. The cuts and folds interpret the photographs, and the motion uses estimated timing.

* The [four longer cuts](../Assets/Scripts/PassengerHead.cs) turn back between the brow and cheek. The bend changes with the height of the lock. Both mesh resolutions use the same curve. [Four tests](../Assets/Tests/EditMode/PassengerFaceTests.cs) slice the triangles at eye and cheek height on each side. They measure clearance in head space. The camera can still see overlap when someone looks away.
* The [face material](../Assets/Resources/Showa/Passenger.shader) follows the slant of each lid and fades the reflection as the eye closes. Fine skin texture varies across the temple. The [scarf](../Assets/Scripts/PassengerTailor.cs) narrows as it returns to the knot, with room for the blouse underneath.
* The comparison uses 108 matching views per build. Both sets have 72 portrait angles, 12 greetings and 24 seated views. Each pair keeps the same pose and camera. The hair silhouette, upper sleeves and stiff cloth can still look artificial up close.

## From platform to seat

[Open the silent viewer](WeightShift/index.html) in a local browser. Select **Compare**, drag the divider, then use the arrow keys to step through the movement. **Closer** crops the frame around the passenger. The earlier and current takes share a single video frame so one side cannot run ahead of the other.

| 0.10.6 | 0.10.7 |
| --- | --- |
| ![Approach to the bench using a forward stride](WeightShift/left-before.webp) | ![Separate planted and swinging feet as the jacket turns](WeightShift/left-after.webp) |
| ![Approach to a Marunouchi door](WeightShift/red-before.webp) | ![The rider looks down to check the edge](WeightShift/red-after.webp) |
| ![Earlier walk down the island](WeightShift/walk-before.webp) | ![The free shoe swings around the supporting leg](WeightShift/walk-after.webp) |

* **Walking.** The [shoe pivot](../Assets/Scripts/Commuter.cs) follows the angle of the shoe. The heel takes the first contact and the toe stays put during push-off. The free ankle swings out by up to 21 mm.
* **Boarding.** [At the door](../Assets/Scripts/Tokyo/BoardingStride.cs), the rider looks down while approaching the gap. The longer step starts earlier. After heel contact the knees and shoulders absorb the landing and the gaze rises into the car. Test all four lines, both directions and each queue.
* **Sitting.** The [bench approach](../Assets/Scripts/Tokyo/TokyoBenchMotion.cs) uses two or four short steps. One shoe stays on the vinyl as the other swings around it. The rider still takes the seat immediately in the simulation. The pose follows that decision on both the local and remote model.

The [1980 street scenes in Ogikubo](https://www.kyokai-dori.com/photoalbum/20051018-107.html) provide visual references for [the hand by a bag](https://www.kyokai-dori.com/photograph/04.jpg) and [clothes in motion](https://www.kyokai-dori.com/photograph/08.jpg). The timing and joint angles are estimates. Facial surfaces, hair and the bend of stiff fabric still look modelled up close.

The [tests](../Assets/Tests/EditMode/CommuterBalanceTests.cs) use shoe points after the ankle rotation and track the same contact in carriage coordinates. The [new camera](../Tools/PlatformProbe.cs) stages one passenger on either side of a Chiyoda car. It freezes train time and advances the seat transition in 1/30 second steps. The regular shoulder and first-person recording still runs the actual sit and stand actions. The six recordings in `Builds/WeightShiftTest/Review.html` total 3,090 frames. Reproduce the fixed view on macOS with a fresh output path.

```sh
python3 -B Tools/check_platforms.py --seat-turn "$(command -v ffmpeg)" --captures Builds/SeatTurnStudy
```

## At the platform edge

Choose [passenger 10 from behind](Parting/index.html#rider9-180) and slide across the centre of the haircut. A stripe used to run from crown to collar. The two edges of the hair texture now meet with matching surface normals. The new cut turns in at the ear, with thirty short, tapered ends following the sides and neckline. The shirt collar and knot sit closer together.

| 0.10.5 | 0.10.6 |
| --- | --- |
| ![Earlier silver hair at the nape](Parting/Earlier-Face9-180.webp) | ![Silver hair combed from the crown with short ends at the collar](Parting/Hair-Face9-180.webp) |
| ![Earlier view over the shoulder](Parting/Earlier-Face4-133.webp) | ![The ends curl around the ear](Parting/Hair-Face4-133.webp) |
| ![Earlier side part and tie](Parting/Earlier-Face3-307.webp) | ![Softer silver highlights and a fitted collar](Parting/Hair-Face3-307.webp) |

The [Ogikubo shopping street archive](https://www.kyokai-dori.com/photoalbum/20051018-107.html) dates these Tokyo street scenes to 1980. Look at the [glasses, temple and collar](https://www.kyokai-dori.com/photograph/02.jpg), [sleeve and bag](https://www.kyokai-dori.com/photograph/04.jpg) and [clothing in the street](https://www.kyokai-dori.com/photograph/08.jpg). The twelve faces are fictional. The rear hairlines, fabric and motions are estimates. The profile still shows a hard edge near the ear and broad groups of strands. The forehead, cheeks and eyes need further work in close-up.

The [head mesh](../Assets/Scripts/PassengerHead.cs) and [material](../Assets/Resources/Showa/Passenger.shader) share the same strand direction around the back. The close model stays within its [6,000 vertex allowance](../Assets/Tests/EditMode/PassengerFaceTests.cs). The [capture tool](../Tools/check_platforms.py) checks three additional angles at a fixed position for each rider. Use a new output folder.

```sh
python3 -B Tools/check_platforms.py --hair --captures Builds/HairStudy
```

Open `Builds/PartingTest/Review.html` for six angles per passenger and five silent films. Switch versions at the same frame when a commuter dips through the door or leans forward to get up. The trip and animation timing are unchanged from 0.10.5.

## The evening paper

In [the comparison viewer](Newsprint/index.html#rider4-1), choose **Hands** and try passengers 02, 05, 08 and 11. The reader's thumb rests behind the sheet. The finger pads follow the rippled front. Choose any of the other eight passengers to compare where the hand meets the knee.

| 0.10.4 | 0.10.5 |
| --- | --- |
| ![Open fingers crossing the newspaper](Newsprint/Earlier-T1-1.webp) | ![Four pads wrap around the folded margin](Newsprint/Seated-T1-1.webp) |
| ![Hands angled towards the gap between the knees](Newsprint/Earlier-M0-1.webp) | ![Relaxed wrists following the legs on Marunouchi](Newsprint/Seated-M0-1.webp) |
| ![A dozing passenger on Chiyoda](Newsprint/Earlier-C2-0.webp) | ![Same passenger in the new resting pose](Newsprint/Seated-C2-0.webp) |

The [Ogikubo collection](https://www.kyokai-dori.com/photoalbum/20051018-107.html) dates the [spectacles and short side part](https://www.kyokai-dori.com/photograph/02.jpg) and the [sleeve and wrist by a bag](https://www.kyokai-dori.com/photograph/04.jpg) to 1980. These are street photographs in Tokyo. They inform the character designs. The faces, newspaper, seating and movements are reconstructions. The wrist motion and finger positions are estimates. The characters still show some hard finger joints, broad locks of hair and smooth skin at close range.

The [arm solver](../Assets/Scripts/Commuter.cs) works from each planted leg back to the shoulder. The hand turns independently of the shirt cuff. The shadow on the trouser leg fades before a wave or rise. The reader has two [separate grips](../Assets/Scripts/PassengerTailor.cs) cut to the curl of the [sheet](../Assets/Scripts/Tokyo/EveningPaper.cs). A free wrist lags the swinging sleeve on a walk and turns outward when braking in a doorway. The ticket book, strap and bag still use their own holds.

The local review in `Builds/NewsprintTest/Review.html` includes five silent films. Use **Boarding** and **Sitting**, then switch builds at the same frame. The 24 still pairs use the same seat, outfit, camera and clock in each build. The probe adds a posed commuter to an empty seat in a stopped car at Ōtemachi. It does not measure unscripted crowd behaviour. Reproduce the current views in a new output folder on a Mac with Metal.

```sh
python3 -B Tools/check_platforms.py --bench-views --captures Builds/SeatStudy
```

The [hand tests](../Assets/Tests/EditMode/PassengerHandTests.cs) measure mesh vertices in millimetres on both sides of the sheet. The [movement tests](../Assets/Tests/PlayMode/CommuterGaitTests.cs) check the orientation and support of both hands across six body types. The [shader test](../Assets/Tests/PlayMode/PassengerSurfaceTests.cs) checks the rendered displacement in colour and depth normals. The fabric and paper shadows approximate local contact.

## Twelve passengers in profile

In [Looking down the platform](Daylight/index.html#rider3-43), choose a face and then **Profile**. Use **Closer look** and **Slide to compare**. The same body turns through 0°, 43° and 82° while the camera follows eye height. Each pair uses the same position and animation time in two builds. The shots are from an isolated Unity player on the Tōzai platform at Ōtemachi. No retouching is applied.

| 0.10.3 | 0.10.4 |
| --- | --- |
| ![Original side of the face](Daylight/Earlier-Face2-82.webp) | ![Recess at the eye and raised rim of the ear](Daylight/Profiles-Face2-82.webp) |
| ![Earlier rim and bridge](Daylight/Earlier-Face3-43.webp) | ![Eye, cheek and nose behind wire frames](Daylight/Profiles-Face3-43.webp) |
| ![Earlier portrait with moustache](Daylight/Earlier-Face6-0.webp) | ![Reflections on the eyes and detail below the temples](Daylight/Profiles-Face6-0.webp) |

The [Ogikubo shopping street collection](https://www.kyokai-dori.com/photoalbum/20051018-107.html) dates six photographs to 1980. Compare the [wire frames, hairline and cheek](https://www.kyokai-dori.com/photograph/02.jpg) and [coat collars and bags on the street](https://www.kyokai-dori.com/photograph/08.jpg). The people in the game are fictional. The photographs informed their styling. Facial proportions and movements are artistic estimates. Hair still forms visible clumps at a side angle, and the collar and skin remain simplified.

The [head builder](../Assets/Scripts/PassengerHead.cs) moves vertices from the back of the skull under the hair to the folds of the ear. Even the closest head with glasses stays below 6,000 vertices. It also rounds the nose and carries the eye socket into the side of the face. Each eyelid and the moving highlight on the cornea now use the eye spacing of that passenger. The [shader](../Assets/Resources/Showa/Passenger.shader) carries pigment into the temple and jaw. The neck and tie knot meet the collar more closely.

In `Builds/DaylightTest/Review.html`, choose **Walking** or **Boarding**. Step through a turn to see the shoulders bank while the head stays steadier. In **Sitting**, watch the last tenth of the descent. The [bench movement](../Assets/Scripts/Tokyo/TokyoBenchMotion.cs) lets the pelvis sink up to 9 mm as the cushion takes weight. On rising, the shoulders lead the hips. The movement can reverse mid-action. Seat reservations and the camera path are unchanged.

```sh
python3 -B Tools/check_platforms.py --profiles --captures Builds/FaceStudy
```

The [capture checks](../Tools/check_platforms.py) require all 36 distinct views, the intended seed and the same standing mark. The [geometry tests](../Assets/Tests/EditMode/PassengerFaceTests.cs) cover the twelve near meshes, and [the seat tests](../Assets/Tests/EditMode/TokyoBenchMotionTests.cs) cover both sides of the aisle and switching direction at cushion contact.

## Carrying a briefcase

Watch the right sleeve in [The next train](Onward/index.html#case1). **View handle** brings the hand into view. **Closer look** enlarges it. On the development Mac, open `Builds/TransferTest/Review.html` for the five silent films. Try pausing **Boarding** just as a passenger turns through a door. During **Sitting**, follow the jacket hem where the thigh rises.

| Tōzai platform | The grip at the same point in the walk |
| --- | --- |
| ![Passenger with a red scarf walking past an open train](Onward/Case1-0.jpg) | ![The cuff stops above the knuckles and fingers curl around a leather handle](Onward/Case1-2.jpg) |

The bag used to swing on its own timer. Now the shoulder carrying the weight hangs lower, the elbow moves less and the case follows the wrist as a foot lands. The swing shortens on stairs and settles as the passenger stops. Fingers wrap around a straight leather handle. The free hand retains its own movement. The jacket pulls towards the fastening as the hem lifts. A pressed crease runs down the front of each trouser leg and the cloth bunches above the shoe.

| Silver hair in 0.10.2 | Same person, light and gesture in 0.10.3 |
| --- | --- |
| ![Earlier fringe and temple](Onward/T3-before.jpg) | ![Split locks with fine fibres along the fringe](Onward/T3-now.jpg) |

In the [1980 photographs from Ogikubo](https://www.kyokai-dori.com/photoalbum/20051018-107.html), compare [the hairline and wire frames](https://www.kyokai-dori.com/photograph/02.jpg), [a wrist resting over a bag](https://www.kyokai-dori.com/photograph/04.jpg) and [light and dark coats, bags and cases on the shopping street](https://www.kyokai-dori.com/photograph/08.jpg). These are period references from another Tokyo neighbourhood. They informed the finer roots along the forehead, crossing fibres at the tips, tailoring and hand placement. The twelve faces remain fictional. The photographs stay out of the build. The gait and cloth movement are animated estimates. The hair, skin and joints still show their 3D construction up close.

[Play Mode tests](../Assets/Tests/PlayMode/PassengerTailorTests.cs) sample all six cuts of clothing, repeated steps at two clock times, turns, stairs, stops and returning an empty hand to the crowd. Both ends of the handle had to stay within 0.1 mm of the wrist targets. This measures the attachment. Individual points of contact with the skin still need visual review.

```sh
python3 -B Tools/check_platforms.py --onward --captures Builds/OnwardCheck
```

The [capture run](../Tools/PlatformProbe.cs) creates twelve platform images of four staged walkers plus thirty views of the ticket flow in ten languages. **First step** and **Second step** show the same walker in motion. The portraits compare game versions. The local review includes 2,940 silent frames per build for comparison at matched times.

## Under the straps

[Choose any of the four lines](SaloonLife/index.html#C) in a local checkout. Slide the divider over a passenger to see who changes when you adjust **Station crowds** in Graphics. In each sampled car the Light setting has one standing rider. Normal adds a left-handed rider. Busy adds a third who reaches with the right hand. Other cars can fit up to four. Some have fewer to protect the doorways and views of seated passengers.

| Chiyoda, Light | Same seat and doorway, Busy |
| --- | --- |
| ![A reader sits on the left bench](SaloonLife/C-low.jpg) | ![More passengers hold straps along the aisle](SaloonLife/C-high.jpg) |

| Marunouchi | Tōzai | Chiyoda | Mita |
| --- | --- | --- | --- |
| ![Grey fringe and checked jacket](SaloonLife/M-face.jpg) | ![Square frames and pinstripes](SaloonLife/T-face.jpg) | ![Short bob and scarf](SaloonLife/C-face.jpg) | ![Striped tie and dark jacket](SaloonLife/I-face.jpg) |

The [1980 Ogikubo street collection](https://www.kyokai-dori.com/photoalbum/20051018-107.html) gives a clear view of [glasses, hair at the temple and a shirt collar](https://www.kyokai-dori.com/photograph/02.jpg). In [the shopping street](https://www.kyokai-dori.com/photograph/08.jpg), look at the different jacket lengths and the contrast between light and dark coats. These references guide the mix of the existing twelve fictional faces and outfits. [Lionel Derimais’s Tokyo photographs](https://www.huckmag.com/article/documenting-tokyos-subways-in-the-1980s) are from **1987** and give a later comparison for how riders stand together. None of the source photographs ship in the game. The spacing is an estimate, and close views still show modelled hair, skin and fabric.

The [carriage planner](../Assets/Scripts/Tokyo/TokyoPassengers.cs) fills actual hooks in a stable order. The original riders keep their faces and positions. The next rider plants their feet on the other side of the strap, raises the left shoulder and balances with the free hand. The elbow bends as the ring swings. Turns of the head and shifts of weight start at different times. The standing and seated riders in one car use different face IDs. The [layout tests](../Assets/Tests/EditMode/TokyoPassengerTests.cs) counted 47 additional places in 22 cars across the four trains at Busy. Only nearby cars are drawn.

### Check the moving hands

On Mac, run `python3 -B Tools/check_platforms.py --rail --captures Builds/RailCheck` with a new output folder. It runs a silent, isolated player. The [probe](../Tools/PlatformProbe.cs) completes ticket 01 and saves the keyboard receipt, controller receipt and next ticket. It then captures three crowd settings and two views of the left hand on each line. Each of the 23 images has a checksum in `report.json`.

In 0.10.2 the probe followed the same three hands through 60 instants on each of four services. All 720 checks stayed inside 1 mm of the simulated grip centre under acceleration and braking. This measures the animation anchor. The fingers can still intersect a ring. Use **Closer look** to judge the pose.

The Mac review page at `Builds/MorningRideTest/Review.html` adds five silent films. Choose **Holding on** and step through the Mita departure or the Chiyoda arrival eight seconds in. **Show 0.10.1** keeps the same frame. **Walking**, **Sitting**, **Boarding** and **Greeting** cover the other movements. Those sequences use the existing motion work. This version changes how multiple people stand and move together inside a train.

## Hands in motion

[Open the new comparisons](Hands/index.html#T3) locally. Choose **Hand detail**. Choose **Slide to compare** and drag the divider over the base of the thumb and follow the line back to the wrist. Choose **Closer look** to compare the hairline and the grey hair at the temples.

| 0.10.0 | 0.10.1 |
| --- | --- |
| ![The thumb meets the palm in a dark seam](Sleeves/T0-now.jpg) | ![A single surface curves from the palm into the thumb](Hands/T0-now.jpg) |
| ![Grey hair above the wire frames](Sleeves/T3-now.jpg) | ![Short groups of hair sweep across the forehead](Hands/T3-now.jpg) |
| ![Short dark hair at the platform](Sleeves/T2-now.jpg) | ![Finer ends break up the edge of the short cut](Hands/T2-now.jpg) |

On the development Mac, use `Builds/PlatformLightTest/Review.html`. Pause the film and press **Show 0.10.0** to switch to the same frame. Use **−1 frame** and **+1 frame** to follow a movement at 1/30 second intervals.

* **Walking** on Tōzai shows the wrist following the arm swing. The outer fingers release later than the index finger.
* **Turning** in the Mita doorway shows the free hand open for balance and settle after the turn. **Boarding** follows a step on Marunouchi.
* **Sitting** on Chiyoda shows one hand opening over the knee before the other. The fingers relax once the rider is seated. In **Standing** the movement runs in reverse.

The [1980 photographs from Ogikubo](https://www.kyokai-dori.com/photoalbum/20051018-107.html) show [short parted hair, wire glasses and the shape of a hand around a pen](https://www.kyokai-dori.com/photograph/02.jpg) and [a relaxed hand against a bag at the counter](https://www.kyokai-dori.com/photograph/04.jpg). I used these details as references for fictional commuters. The prints show another district and give no measurements for motion or colour.

The [hand tests](../Assets/Tests/EditMode/PassengerHandTests.cs) check that the thumb and palm form one closed surface on both hands, including the version holding the guide. The [movement tests](../Assets/Tests/PlayMode/CommuterGaitTests.cs) sample both directions on both sides of the carriage. The [shader tests](../Assets/Tests/PlayMode/PassengerSurfaceTests.cs) check the base, middle and end of the thumb in colour and depth normals. The figures still show visible modelling at the hair silhouette and finger joints. The film uses scripted cameras and does not measure live performance.

## The morning commute

[Open the comparison at the Chiyoda bench](Sleeves/index.html#rest) in a local checkout. Choose **Slide to compare**. Follow the outside of the blue sleeve as the passenger settles into the seat. The old forearm turned inside a separate upper sleeve. The new jacket has one continuous sleeve, so pinstripes, folds and highlights follow the bend. Each shoulder can lift with the arm while the lapels stay against the chest.

| 0.9.9 | 0.10.0 |
| --- | --- |
| ![A passenger settles into the seat, hands above the knees](IslandWatch/rest1.jpg) | ![The bent sleeve follows the elbow on the Chiyoda bench](Sleeves/rest-now.jpg) |
| ![A walker passes the Tōzai train](IslandWatch/walk1.jpg) | ![The shoulder seam moves with the arm swing](Sleeves/walk-now.jpg) |
| ![Crossing the Marunouchi threshold](IslandWatch/board1.jpg) | ![The nearer arm swings past the side of the coat](Sleeves/board-now.jpg) |
| ![The old wire frames and raised sleeve](IslandWatch/T3-now.jpg) | ![The rims shade the face and the shoulder lifts](Sleeves/T3-now.jpg) |

### Looking up from the bench

The [1980 Ogikubo series](https://www.kyokai-dori.com/photoalbum/20051018-107.html) supplies three useful comparisons. Look at how [the thin metal rims cross the eyes and the hair parts above the temple](https://www.kyokai-dori.com/photograph/02.jpg), how [the sleeve curves away from a seated person's cuff](https://www.kyokai-dori.com/photograph/04.jpg) and where [arms hang beside bags](https://www.kyokai-dori.com/photograph/08.jpg). These black-and-white photographs show a different Tokyo neighbourhood. The people, garment colours and timing in the game are interpretations. No archive images are packaged with the players.

The game places a small highlight from the carriage or station lights inside each spectacle rim and a soft shadow below it. The effect follows the head and camera. At sharp angles the lens approximation is visible. Fingertips, hair clumps and the junction between the coat and shoulder still give away the 3D models.

### Holding on as the train moves

| Mita departure | Chiyoda approach |
| --- | --- |
| ![A passenger rides with one arm raised on Mita](Sleeves/grip1.jpg) | ![The elbow responds as the Chiyoda train slows](Sleeves/brake0.jpg) |

On the development Mac, open `Builds/ShoulderTest/Review.html` and choose **Mita departure** or **Chiyoda arrival** for the strap film. Try **Boarding** to see the step across the sill. These films use the game models and staged cameras. The walking, boarding and sitting clips use the earlier trajectories. The change is in how the shoulders and cloth follow those motions.

The [render tests](../Assets/Tests/PlayMode/PassengerSurfaceTests.cs) check the elbow bend in the colour and depth-normal passes. The [outfit tests](../Assets/Tests/PlayMode/PassengerTailorTests.cs) cover raised arms, strap grips, reading, sitting and different glasses. The matched stills use identical camera and animation times. The two strap sequences show different moments in 0.10.0.

## Free hands at Ōtemachi

[Open the comparisons](IslandWatch/index.html) from a local checkout. Pick a face and choose **Hand detail**. Select **Closer look** to inspect the eyes and fringe. Each pair uses the same profile, camera, animation time and Tōzai platform. The left picture is from 0.9.8 and the right picture is from 0.9.9. On the development Mac, `Builds/IslandWatchTest/Review.html` also cues four silent films, with a half-speed option.

| 0.9.8 | 0.9.9 |
| --- | --- |
| ![A narrow wave above a pinstriped cuff](IslandWatch/T3-before.jpg) | ![The thumb moves aside as the fingers extend](IslandWatch/T3-now.jpg) |
| ![Teal coat and dark frames in the earlier build](IslandWatch/T0-before.jpg) | ![The swept fringe and open hand in the current build](IslandWatch/T0-now.jpg) |

**What to watch.** As the arms swing, the fingers of the two hands loosen at different times. The outside hand opens a little when turning in the vestibule. On the bench a palm slides along a thigh. The fingers uncurl slightly when the palm lifts, then settle into a gentler curve. A wave spreads the fingers farther, leaving the little finger slightly bent. Map reading and the right-hand strap or bag grip keep their own hand shapes.

| Walk on Tōzai | Turn on Mita | Sit on Chiyoda |
| --- | --- | --- |
| ![A passenger passing the camera](IslandWatch/walk1.jpg) | ![Turning back toward the platform](IslandWatch/turn1.jpg) | ![Resting on the bench](IslandWatch/rest1.jpg) |

### The photographs

The [Ogikubo Kyōkai-dōri shopping street archive](https://www.kyokai-dori.com/photoalbum/20051018-107.html) dates this series to 1980. The [counter view](https://www.kyokai-dori.com/photograph/04.jpg) shows the exposed ear and comb direction of a short side part, the shirt cuff and a relaxed hand near a bag. The [crowd from above](https://www.kyokai-dori.com/photograph/05.jpg) shows how the eyelids, brow shadows and hair edges vary among people looking up. Compare the [wire frames and open collars](https://www.kyokai-dori.com/photograph/02.jpg). The lighter fringe tips, narrower groups of hair at the temples and contact shadow on the face respond to those differences. The six player profiles retain their own fictional faces and autumn clothes.

These are black-and-white street scenes from another part of Tokyo. They cannot establish the colours, the exact clothes worn by Ōtemachi passengers in October or the timing of a step. The station scenes are original game renders. The photos were used as references only. The silhouette of the hair, joined sleeves, fingers and fabric are still visibly modelled at close range.

### What changed in the renderer

**Correction to the 0.9.8 movement notes.** The animation calculated lag for the ends of the hair and silk tie. The shader compared normalized vertex colours to integer material numbers, so neither movement reached the image. Both moving samples measured zero displacement on the previous shader. The four stationary controls passed even with the bug.

The [passenger shader](../Assets/Resources/Showa/Passenger.shader) now decodes the material once for every pass. The [render tests](../Assets/Tests/PlayMode/PassengerSurfaceTests.cs) measure an actual test surface in the colour and depth-normal passes. The target shifts at full input are about 6.7 mm at a hair tip, 7 mm at a tie end and 18 mm at the thumb. The roots, shirt and face controls stay still. These are shader checks at a known input. A normal step produces smaller changes. The [movement tests](../Assets/Tests/PlayMode/CommuterGaitTests.cs) also check alternate hand opening, both turn directions, seated and standing gestures and reuse after reading or sleeping.

## Eight steps at Ōtemachi

[Open the gallery](Footwork/index.html) in a local browser. Select a line with the arrow keys. Choose **Closer look** or open a frame at full size. The development Mac also has `Builds/PlatformStepTest/Review.html`, where each selection cues a silent film. Try **Half speed** on the red Marunouchi train.

| Approaching | Transferring weight |
| --- | --- |
| ![The Tōzai passenger turns from the queue, carrying a briefcase](Footwork/T1.jpg) | ![One foot enters the blue-striped train](Footwork/T2.jpg) |
| ![The trailing shoe rests on the platform edge at Marunouchi](Footwork/M1.jpg) | ![The forward shoe reaches the green floor inside the car](Footwork/M2.jpg) |
| ![Bending toward the Chiyoda bench](Footwork/seat1.jpg) | ![Settled on the cushion beside the newspaper reader](Footwork/seat2.jpg) |

**Boarding.** The four platforms appear in the order Tōzai, Marunouchi, Chiyoda and Mita, six seconds each. The [eight steps](../Assets/Scripts/Tokyo/BoardingStride.cs) include the turn out of the queue and the two short closing steps. Each landing has a position and bearing relative to the station. The body can turn while the supporting foot stays still. The leading foot clears the sill and comes down on the vinyl, 13.5 mm above the reference floor in the model. Once inside, the passenger turns in four small steps. These distances describe the game geometry.

**Walking and sitting.** The second film follows the same cameras and rail times as 0.9.7. In the 0.9.8 film, watch the briefcase respond to the step. For the first rendered movement of the tie and hair, see the [0.9.9 correction](#what-changed-in-the-renderer). The third film shows the [seat action](../Assets/Scripts/Tokyo/TokyoBenchMotion.cs) from outside the character, then through their eyes. The passenger lowers their gaze, places each heel separately and shifts weight onto the cushion. Both shoes settle before the hands finish moving. All footage uses the game’s passenger models in a silent test player with a scripted camera.

**Period cues.** The [1980 photographs in the Ogikubo collection](https://www.kyokai-dori.com/photoalbum/20051018-107.html) show a [swept fringe and contrasting collars](https://www.kyokai-dori.com/photograph/02.jpg) and [short, uneven ends over the temples](https://www.kyokai-dori.com/photograph/08.jpg). These informed the hair parts, temple shape and fall of the fringe. Faces and outfits are fictional. The step timing and secondary movement of hair and cloth are interpretations. Individual locks, sleeve joins and the hands are still visibly sculpted up close. Different lines now draw different boarding passengers, while someone following a transfer circuit keeps the same appearance.

**Checks.** The [leg tests](../Assets/Tests/EditMode/CommuterBalanceTests.cs) sample both directions and four doors per direction on each line at 90 Hz. They check the shoe after ankle rotation, including drift below 0.55 mm while planted, clearance over the modelled gap and support during the turn. Bench checks cover six profiles and both sides of the car. The [distance check](../Assets/Tests/PlayMode/PassengerTailorTests.cs) caught a 5.51 mm change at the roots during development. Both meshes now use the same part at the hairline and the original 5 mm limit passes.

To repeat on macOS, supply an FFmpeg executable and three new output directories. The films record 30 frames per simulated second. Use a separate real-time run to measure performance.

```sh
python3 -B Tools/check_platforms.py --boarding /absolute/path/to/ffmpeg --captures Builds/Doors-098
python3 -B Tools/check_platforms.py --people /absolute/path/to/ffmpeg --captures Builds/People-098
python3 -B Tools/check_platforms.py --bench /absolute/path/to/ffmpeg --captures Builds/Seat-098
```

## Waving and bowing at Ōtemachi

[Compare six riders](Courtesy/index.html) in a local browser. Use the arrow keys to move between faces and open either image to inspect the full frame. On the development Mac, `Builds/CourtesyTest/Review.html` adds a silent film, half speed and a second view of walking, boarding and riding across the four lines.

| Hello on the Tōzai platform | Thank you, same camera |
| --- | --- |
| ![Grey-haired passenger raising his right hand](Courtesy/T3-wave.jpg) | ![His eyes lower and he bends forward at the waist](Courtesy/T3-bow.jpg) |
| ![Short bob and green jacket in the station light](Courtesy/T4-wave.jpg) | ![Hair, scarf and shoulders moving with the bow](Courtesy/T4-bow.jpg) |

The first film gives each passenger four seconds. Watch the eyes drop, then the shoulders. At full motion it takes 0.55 seconds to bend, a quarter of a second to pause and 0.85 seconds to straighten. Standing adds up to 15° at the waist. [Seated riders](Courtesy/bench-thanks-host.jpg) add 8° and keep their hands near their knees. Walking turns the bow into a nod so the stride can continue. Sitting down and crossing a train door take priority.

The [1980 Ogikubo collection](https://www.kyokai-dori.com/photoalbum/20051018-107.html), including [the shop portrait](https://www.kyokai-dori.com/photograph/02.jpg), provided references for everyday dress, hair and the shadows around the eyes. The faces are fictional. Fine lines around the eyes, patterned ties, shadows under the collar and creases beside the buttons are drawn by the [passenger shader](../Assets/Resources/Showa/Passenger.shader). The movement and fabric are interpretations. The archive does not document the gestures of these particular travellers. Hair still separates into solid locks and close views reveal joins at the shoulders and thumbs.

These are staged shots of the [gameplay model](../Assets/Scripts/Commuter.cs) at Ōtemachi. For the actual exchange between two local game clients, see [quick chat gestures](Companions.md#quick-chat-gestures). To reproduce the two 720-frame films on a Mac, choose empty output paths that do not already exist.

```sh
python3 -B Tools/check_platforms.py --courtesy /absolute/path/to/ffmpeg --captures Builds/Courtesy-097
python3 -B Tools/check_platforms.py --people /absolute/path/to/ffmpeg --captures Builds/People-097
```

## Eye movement and the turn into the train

[Open the comparison](Portraits/index.html) in a local checkout. On the development Mac, open `Builds/ArrivalTest/Passengers.html` or the silent film `Builds/ArrivalTest/People/Otemachi.mp4`. The left side is 0.9.5 and the right side is 0.9.6. The last ten seconds show the current seat action from two angles. Use **Full frame** to check the other people in the scene.

| Tōzai, 0.9.5 | Tōzai, 0.9.6 |
| --- | --- |
| ![Brown bob and green jacket](Portraits/T4.jpg) | ![Shortened ends and a lower turn at the temple](Portraits/ArrivalT4.jpg) |
| ![Wire frames on the platform](Portraits/T3.jpg) | ![Silver fringe, wire frames and shoulder seam](Portraits/ArrivalT3.jpg) |

The [Ogikubo photographs from 1980](https://www.kyokai-dori.com/photoalbum/20051018-107.html) informed the hair and facial details. Compare the [uneven ends across the brow](https://www.kyokai-dori.com/photograph/08.jpg) and [hair around glasses](https://www.kyokai-dori.com/photograph/02.jpg). The heavier locks now finish closer to the rest of the cut, with a longer curve into the cheek. A narrow shadow and lighter pressed edge mark the shoulder seam. These are original models. No portrait from the archive appears in the game. The hair still reads as sections in close view, especially in silhouette.

| Film time | What to check |
| --- | --- |
| 0–6 s | [Tōzai](Portraits/Arrival0126.jpg). Follow the eyes and shoulder. Each person blinks at varying intervals, with a quick close and a slower recovery. |
| 6–12 s | [Marunouchi](Portraits/Arrival0347.jpg). As the rider turns inside the doors, the eyes dip first. They return to the aisle before the chin rises and the feet settle. |
| 12–18 s | [Chiyoda](Portraits/Arrival0450.jpg). The reader now moves her head through a smaller arc above the paper. The upper lids lower slightly when the eyes look down. |
| 18–24 s | [Mita](Portraits/Arrival0605.jpg). The folded guide has its own pose. Check the hands against the guide as the train moves. |
| 24–34 s | Chiyoda. Check the bend and return to the aisle in third person and through the rider’s eyes. |

The [eye tests](../Assets/Tests/EditMode/PassengerLensTests.cs) sample a minute of blinks. The [turn test](../Assets/Tests/PlayMode/CommuterGaitTests.cs) checks eye and head movement in both directions. These are authored motions. Still photographs informed appearance and posture. They cannot establish movement timing. The two 720-frame recordings use matching camera positions and rail times at the start and end of each segment. The local gallery and movie contain game captures only.

## Faces of Ōtemachi

Open [Faces of Ōtemachi](Portraits/index.html) in a local checkout and select **See the earlier comparison** to inspect 0.9.5. Select **04** for grey hair above wire frames or **05** for a short bob. Use the arrow keys to switch views and **Full frame** to see the shoulders. Open either image to inspect the original framing.

| Tōzai, 0.9.3 | Tōzai, 0.9.5 |
| --- | --- |
| ![Passenger in a blue jacket with round glasses](Greetings/T3-idle.jpg) | ![Finer grey strands over the brow and a burgundy tie set into the collar](Portraits/T3.jpg) |
| ![Passenger in green with short dark hair](Greetings/T4-idle.jpg) | ![Swept fringe, cheek and scarf in the new build](Portraits/T4.jpg) |

The [1980 Ogikubo photo collection](https://www.kyokai-dori.com/photoalbum/20051018-107.html) shows [hair sweeping across an uneven hairline](https://www.kyokai-dori.com/photograph/08.jpg) and [waves over the temple beside a pair of glasses](https://www.kyokai-dori.com/photograph/02.jpg). The [Shinjuku platform on 27 October 1980](https://www.regasu-shinjuku.or.jp/photodb/det.html?data_id=9062) and [the station on 10 November](https://www.regasu-shinjuku.or.jp/photodb/det.html?data_id=9121) informed the pale collars and tie openings. In [a 1980 platform photograph at Tokyo Station](https://www.jihyo.co.jp/webservice/photoarchive.html), passengers face different directions and some lower their heads. These are references from elsewhere in Tokyo. The original fictional faces remain in use. Exact dyes, facial proportions, gait and timing are interpretations.

The [head mesh](../Assets/Scripts/PassengerHead.cs) places sixteen fine sections across the front of each close hairstyle. They arc back into the cut and leave clearance above the glasses. Smoother lighting normals help a highlight run across several locks. A gradual [texture transition](../Assets/Resources/Showa/Passenger.shader) retains detail above the eyebrows. The [tailoring](../Assets/Scripts/PassengerTailor.cs) tucks the knot into the collar, varies the width and lean of the tie and gathers the scarf. The hair can still look rigid, especially at the crown. Skin tone changes near the ears and the join between shoulder and sleeve remain visible.

### Walking, boarding and sitting in 0.9.5

On the development Mac, open `Builds/SweepTest/Review.html` or play `Builds/SweepTest/People/Otemachi.mp4`. The first 24 seconds compare 0.9.4 and 0.9.5. The last ten seconds show the new seat action from two cameras. The movie is silent.

| Seconds | Where to look |
| --- | --- |
| 0–6 | [Tōzai](Portraits/0126.jpg). The shoulder changes height as weight transfers. The forearm lags slightly behind it. |
| 6–12 | [Marunouchi](Portraits/0347.jpg). Watch the free hand catch up as the passenger finishes turning inside the doors. |
| 12–18 | [Chiyoda](Portraits/0450.jpg). The passenger looking across the train eases a palm along the thigh, keeping the other hand supported. The reader holds the paper. |
| 18–24 | [Mita](Portraits/0605.jpg). Watch the collar and knot above the passenger’s folded guide. |
| 24–34 | Chiyoda. Watch the same seat action from behind the player, then from the player’s viewpoint. |

The [animation tests](../Assets/Tests/PlayMode/CommuterGaitTests.cs) follow the wrist relative to its sleeve, check both turning directions, and sample both seated hands and both shoes for twelve seconds per pose. The [face tests](../Assets/Tests/EditMode/PassengerFaceTests.cs) check the texture coordinates and tapered ends across twelve heads. Close heads stay under 6,000 vertices. Distant heads keep the lighter shape.

All recordings used the isolated Metal player at 1920 × 1080 on Ultra. The start and end camera positions and times match for each of the four six-second segments. **Closer look** enlarges the same area of each still. In the film the crops move together to follow the passenger. The underlying clips run for 720 frames each. The seat test adds 300 frames. A separate 480-frame hand-strap check is in `Builds/SweepTest/Grip/Straps.mp4`. Scripted captures cannot measure real-time performance.

## A wave at Ōtemachi

Stand on the Tōzai platform. Press **G** or the left shoulder button. With **Tab** or controller **Y**, check the raised arm from behind. A second player looking back at you can see the expression. For a front view together, sit side by side, switch to the shared view and wave just before the other player takes a postcard.

[Compare six faces](Greetings/index.html) from a local checkout. Use **← / →** to switch passengers and **Closer look** for a tighter crop. The development Mac has the original PNGs under `Builds/GreetingTest/Greetings/`.

| At rest | Waving |
| --- | --- |
| ![Grey hair and glasses, at rest](Greetings/T3-idle.jpg) | ![Grey hair and glasses, waving](Greetings/T3-wave.jpg) |
| ![Short dark bob, at rest](Greetings/T4-idle.jpg) | ![Short dark bob, waving](Greetings/T4-wave.jpg) |

The [1980 Ogikubo street photographs](https://www.kyokai-dori.com/photoalbum/20051018-107.html) include [a quiet expression](https://www.kyokai-dori.com/photograph/04.jpg), [smiles beside the shop counter](https://www.kyokai-dori.com/photograph/05.jpg) and [a tilted head and rounded bob](https://www.kyokai-dori.com/photograph/07.jpg). These are visual references from elsewhere in Tokyo. The six characters are fictional. Their expressions, hair and clothing are interpretations. The period photos are not textures.

The [head](../Assets/Scripts/Commuter.cs) follows the lift of the arm. The [shader](../Assets/Resources/Showa/Passenger.shader) raises the mouth corners, rounds the cheek and lifts the brow. The original blink continues. The expression eases out with the hand. Readers, sleeping passengers and studio portraits keep their usual faces. Local and remote passengers use the same gesture signal. The model looks ahead without tracking any particular viewer.

The matched captures show two scripted poses at the same animation time and place. The passenger stands 68 cm in front of the observer. The camera uses a 50° vertical field of view. The timetable is stopped, graphics are on Ultra, and the crowd setting is Normal. The stills cannot establish smoothness. The hairline has hard edges, the fingers are stiff and the skin can still look flat. The standing and seated [Play Mode tests](../Assets/Tests/PlayMode/CommuterGaitTests.cs) check that the expression resets and that the mesh and material are reused.

To capture fresh pairs in an isolated silent Metal player, use a new folder on macOS.

```sh
python3 -B Tools/check_platforms.py --greetings --captures Builds/GreetingCheck
```

## Taking a seat on Chiyoda

With **Camera sway** enabled in Graphics, board a Chiyoda train at Ōtemachi and walk along the red bench away from the doors. Press **Tab** for third person. Face an empty place and press **E** when the seat prompt appears. Watch the passenger turn, bend at the knees and lower onto the cushion. Press **E** again to stand. On a controller use **Y** to switch views and **A** for the action.

[See the turn into the seat](OtemachiPeople/ChiyodaBend.jpg) · [Compare the seated pose](OtemachiPeople/ChiyodaBench.jpg)

![The player on a Chiyoda bench with a commuter reading the paper](OtemachiPeople/ChiyodaBench.jpg)

On the development Mac, the ten-second film in `Builds/CombTest/Bench/Bench.mp4` shows the shoulder view first. At five seconds the view switches to first person on the other bench. [The camera](../Assets/Scripts/Tokyo/TokyoCarCamera.cs) lowers as it approaches the straps. In an early recording a ring blocked the passenger at frame 39. After standing up, the lens ended up behind the bars of the luggage rack at frame 140. The repeat recording clears both. A separate check caught the camera switching to first person when looking steeply down during the rise. The shoulder camera now eases into its limit while keeping the full input angle for first person.

The [movement](../Assets/Scripts/Tokyo/TokyoBenchMotion.cs) takes 1.22 seconds to sit and 1.10 to rise. Pressing the action button again reverses it. Walking away, changing the view or opening the map ends the transition. With **Camera sway** off the pose changes immediately. The seat is claimed or released as soon as you press the button. In 0.9.2 a [nearby player](Companions.md#sit-beside-a-friend-in-092) on a shared Tokyo ride can see the passenger turn, sit and stand. Each screen uses its own motion setting. The movement follows the train through a bend. It can end early if updates stop or the rider starts walking.

[Two screens at the bench](Seatmates/index.html) · [First person](Seatmates/bench-joined-guest.jpg) · [Shared view](Seatmates/bench-seated-host.jpg) · [Postcard](Seatmates/portrait-guest.jpg)

The two-player captures are from the Chūō–Sōbu Local at Suidōbashi. They check the movement on an actual shared ride. The Chiyoda film above shows the local action at Ōtemachi. Version 0.9.2 keeps the 0.9.1 character art.

### Hair, tailoring and hands

The [1980 photographs from Shinjuku and Ogikubo](#dress-and-faces) informed both passes. In close views, individual sections of [hair](../Assets/Scripts/PassengerHead.cs) now sweep across the crown and overlap the fringe. Look at the grey temples on Marunouchi and the fuller fringe of the reader on Mita. The coat narrows into a fuller sleeve and sits closer to the neck. The [hands](../Assets/Scripts/PassengerTailor.cs) use different finger lengths and bends. The reader holds a thumb on one side of the folded guide and the other fingers on the far side.

![A seated Mita passenger holding a folded guide](OtemachiPeople/MitaGuide.jpg)

The lighting on skin, rigid hair and the seam between the arm and shoulder remain visible signs of a model. These shots show original game characters. They do not identify specific riders or document who was at Ōtemachi that day.

### Replay the seat action

Play `Builds/CombTest/People/Otemachi.mp4` to see both passes side by side. The first 24 seconds show matching crops of the original 0.8.9 film and 0.9.1. The final ten seconds show the new seat action.

Open `Builds/CombTest/Review.html` for the new seat film, the 26 paired views from 0.9.0 and 0.9.1 and a separate strap test. The [older comparison](#compare-two-versions-in-motion) isolates the walking and boarding changes from 0.8.9. The seat probe checks a partial bend, a seated hold, a partial rise and a standing hold from each perspective. It runs the same interaction as the player. To record it again with a local FFmpeg executable on Mac, choose an unused output folder.

```sh
python3 -B Tools/check_platforms.py --bench "$(command -v ffmpeg)" --captures Builds/SeatFilm
```

## Boarding at Ōtemachi in 0.9.0

Stand on Marunouchi track 1, a little to one side of a middle door. Wait for the arriving passengers to clear. The waiting commuter looks towards the opening, walks along the edge and turns into the doorway. Inside, watch each shoe as the passenger turns to face the platform. The supporting foot stays in place while the other foot comes around.

[Open the approach](OtemachiPeople/0267.jpg) · [Open the settled stance](OtemachiPeople/0347.jpg)

![A passenger turns towards the platform inside a Marunouchi train](OtemachiPeople/0347.jpg)

The [door route](../Assets/Scripts/Tokyo/OtemachiExchange.cs) uses two straight sections joined by an arc. The curve fits on the platform side. The traveller starts and stops gradually. Distance along that path determines leg movement, including when two players view a commuter from different positions. The final turn takes four short steps over 1.48 seconds. This change concerns the Ōtemachi background crowd. Player controls, seats and train schedules are unchanged.

### Dress and faces

![A commuter in a tan jacket passes a Tōzai train](OtemachiPeople/0126.jpg)

The [Shinjuku History Museum rush-hour photograph of 27 October 1980](https://www.regasu-shinjuku.or.jp/photodb/det.html?data_id=9062) shows dark jackets and contrasting collars. Another [Shinjuku photograph from 10 November 1980](https://www.regasu-shinjuku.or.jp/photodb/det.html?data_id=9121) helped with lapel widths and trouser fullness. The [1980 photographs near Ogikubo Station](https://www.kyokai-dori.com/photoalbum/20051018-107.html) give closer views of faces, ear coverage, fringes and the hairline at the neck. Compare [the swept style](https://www.kyokai-dori.com/photograph/04.jpg), [rounded sides](https://www.kyokai-dori.com/photograph/07.jpg) and [shorter temples](https://www.kyokai-dori.com/photograph/10.jpg).

These are comparisons from elsewhere in Tokyo. The people, colours, measurements and movements are artistic reconstructions. The game retains its [original fictional face textures](#generated-texture-prompt). No faces were extracted from the photographs. Each of twelve profiles now has its own cheek, jaw, eyelid and brow geometry. Look near the lower eyelid for a narrow reflection and at the hair around the ear for the difference between a close cut and a fuller bob. Hair still has a solid silhouette and close views can reveal the arm joints and stiff fingers.

### Walking and sitting

On Tōzai, watch the hips shift over the supporting foot while the opposite shoulder moves forward. The coat hem now lifts with the thigh. The trouser leg briefly showed through the jacket in an early capture, especially on frames 83 and 84. The corrected version clears the hem in those same views.

![Two seated commuters beside the Ōtemachi sign on Chiyoda](OtemachiPeople/0369.jpg)

Across the aisle on Chiyoda, a passenger reads a guide beside another looking towards the door. Their ankle positions vary with their stance. The gaze shifts first and the shoulders follow. The [pose code](../Assets/Scripts/Commuter.cs) also handles the quieter movements of resting riders. These are seated poses and gestures. The player changed directly to a seated state in 0.9.0. The next build added the [sit and rise movement](#taking-a-seat-on-chiyoda).

### Compare two versions in motion

On the development Mac, open `Builds/FootfallTest/Review.html`. Choose a line, pause and switch between 0.8.9 and 0.9.0. Step one frame at a time or watch at quarter speed. Both 24-second films use the same camera path, timetable and Ultra settings. The animated poses change, so different silhouettes at the same instant are expected.

| Seconds | View | What to look for |
| --- | --- | --- |
| 0–6 | Tōzai | Foot placement, shoulder motion, jacket hem and hairline |
| 6–12 | Marunouchi | Approach, threshold, braking and turn |
| 12–18 | Chiyoda | Posture and head movement on the red bench |
| 18–24 | Mita | Elbows, hands, folded guide and gaze |

To reproduce the film on Mac, supply a local FFmpeg executable and a fresh output directory.

```sh
python3 -B Tools/check_platforms.py --people "$(command -v ffmpeg)" --captures Builds/PassengerFilm
```

The [probe](../Tools/PlatformProbe.cs) records the silent offline player. It checks the graphics setting, passenger density, station, open doors and riding state. It records 720 frames at a fixed time step. This is a motion check, not a performance measurement. The [door tests](../Assets/Tests/EditMode/OtemachiExchangeTests.cs) cover all 32 combinations of line, direction and lane. The [stance tests](../Assets/Tests/EditMode/CommuterBalanceTests.cs) check shoe position and weight transfer.

## Passing commuters in 0.8.7

On the development Mac, open `Builds/ThresholdTest/Review.html#platforms` and select **Passengers → Close-up**. In the blue jacket on Marunouchi (**M1**), follow a stripe from the collar towards the platform. The shoulder now curves farther over the arm. The dark groove that used to cut into the top of the sleeve starts lower down. On Mita (**I0**), look at the outline of the black jacket against the paving. The small second bump at the shoulder is gone in this pose.

![A grey-haired commuter in a blue jacket passing the Marunouchi train at Ōtemachi](MarunouchiPassenger.png)

The [jacket mesh](../Assets/Scripts/PassengerTailor.cs) extends over the rotating sleeve. The sleeve cap sits lower, and the folds narrow towards the inside of the elbow. The existing joints still drive the arm. On the tan jacket on Chiyoda (**C1**), a diagonal join remains visible where the two pieces meet. Check it while the arm swings and again when a passenger reaches for a strap [inside the train](Coachwork.md#passengers-through-the-glass-in-087). The cloth does not simulate stretching or collisions.

### Compare both parts of the arm

The eight pairs use matching commuter IDs and cameras on Metal at 1920 × 1080, Ultra, Busy crowds, a 50° field of view and a stopped simulation. Run the [comparison](../Tools/platform_pixels.py) from the project root to reproduce `Builds/ThresholdTest/Verification/Walkers.json`.

```sh
python3 -B Tools/platform_pixels.py --shoulders Builds/MitaTest/Riders Builds/ThresholdTest/Riders
```

| Fixed sample | Size in pixels | Lowest share changed | Highest share changed |
| --- | ---: | ---: | ---: |
| Shoulder | 96 × 72 | 17.5% · T1 | 66.3% · C0 |
| Upper sleeve | 76 × 84 | 33.0% · I0 | 94.3% · C1 |

The two rectangles follow the same arm without overlapping. A pixel counts when any RGB channel differs by at least two levels. The samples include nearby shadows and some background. A change to the face alone cannot pass the comparison.

Seven [mesh tests](../Assets/Tests/EditMode/PassengerShoulderTests.cs) passed in the 0.8.7 Edit Mode run. They check the sleeve profile on both arms across six styles and five positions in the stride, then sample the elbow every 5 mm. Neither the stills nor the mesh tests can judge a full gesture in motion.

## Passing commuters in 0.8.6

Open `Builds/MitaTest/Review.html#platforms` on the development Mac and select **Passengers → Close-up**. On Mita, look at the mouth of the woman with the red scarf and briefcase (**I0**). In 0.8.5, the colour of the lower lip extended down the chin. Move the divider across her face to see the shorter lip and the shadow beneath it. On Chiyoda (**C1**), follow the hairline from the part to the arm of the glasses. On Marunouchi (**M1**), compare the silver fringe against the red train.

The [0.8.5 reviews](Commercial.md#independent-reviews-of-085) called out waxy skin and stiff hair. The [face model](../Assets/Scripts/PassengerHead.cs) now keeps the image scale more even above and below the mouth. The lower lip projects less, and the corners have a slight tilt. The hair follows a less regular outline at the temples with thinner roots against the forehead. The [shader](../Assets/Resources/Showa/Passenger.shader) narrows the highlights on the cheeks, retains small highlights on the nose and lip and lets shadowed skin keep more of its original colour.

The [face test](../Assets/Tests/EditMode/PassengerFaceTests.cs) checks the mouth and chin texture coordinates on all twelve faces at both levels of detail. It passed alongside the [hairline and glasses checks](../Assets/Tests/PlayMode/PassengerTailorTests.cs). The same portraits and haircuts recur. The lips have a fixed expression, and the hair turns with the head. Check the fringe at walking speed as well as in the stills.

### Compare the face regions

The eight pairs use matching camera records and commuter IDs, with Busy crowds, Ultra settings, a 50° field of view and the simulation stopped at 1920 × 1080 on Metal. Run this from the project root to reproduce `Builds/MitaTest/Verification/Walkers.json` from the saved images.

```sh
python3 -B Tools/platform_pixels.py --portrait Builds/MitaTest/PreviousRiders Builds/MitaTest/Riders
```

| Sample | Size in pixels | Lowest share changed | Highest share changed |
| --- | ---: | ---: | ---: |
| Hair | 76 × 33 | 75.0% · T1 | 91.1% · I1 |
| Eyes | 68 × 26 | 77.8% · C1 | 91.9% · I1 |
| Mouth | 50 × 24 | 86.2% · M0 | 96.8% · I0 |

A pixel counts when any RGB channel differs by at least two levels between 0.8.5 and 0.8.6. In **I0**, the average absolute difference over the mouth was 5.46 levels per channel on a 0–255 scale. The fixed samples include nearby skin, glasses or shadows. They show where the render changed. They cannot establish whether the result looks more natural. The [Mita island and floor finish](Coachwork.md#passengers-through-the-glass-in-086) also changed between these captures.

## Passing commuters in 0.8.5

Set **Station crowds** to Busy and **Surface detail** to Balanced or higher in **Settings → Graphics**. Stand beside a platform sign on the Marunouchi Line. Watch the light on a moving shoulder and the way the collar sits below the jaw. On Mita, look for the red scarf and the crease where it tucks into the jacket.

The [haircuts](../Assets/Scripts/PassengerHead.cs) vary the part, crown and exposed forehead across six player profiles and six additional background faces. Close up, the fringe breaks into uneven groups of tapered locks. The simpler distant head keeps the same part and omits the fine locks. Hair stays attached to the head as it turns. The same faces and cuts recur in a crowd.

The [jackets](../Assets/Scripts/PassengerTailor.cs) have shaped shoulders, turned lapels, raised collar points and a scarf or knotted tie. The [cloth shader](../Assets/Resources/Showa/Passenger.shader) changes the direction of the weave across the lapel and adds fine stripes or checks to some patterns. These details fade between 2.5 and 6 metres. The [walking pose](../Assets/Scripts/Commuter.cs) brings each shoulder forward with the arm. The front hem lifts over a raised thigh. These movements follow the pose, so a cuff can still cross a jacket or bag. The clothing is an original interpretation of period dress.

### Compare the same commuter

On the development Mac, open `Builds/TailorTest/Review.html#platforms`, choose **Passengers** and select **Close-up**. Move the divider across **M1** for silver hair against the red carriage, **C1** for the fringe and tie knot, **I0** for the scarf and **T0** for the shoulder and sleeve. Try the full frame as well. A fine detail visible at twice the size may disappear during a walk.

The two sets use the same eight cameras and commuter IDs in 0.8.4 and 0.8.5. The Mac player used Metal at 1920 × 1080, Ultra, Busy crowds and a 50° field of view with the simulation stopped. To check the saved frames from the project root, run

```sh
python3 -B Tools/platform_pixels.py --tailoring Builds/TailorTest/PreviousRiders Builds/TailorTest/Riders
```

The [comparison tool](../Tools/platform_pixels.py) checks the capture records and image hashes. `Builds/TailorTest/Verification/Walkers.json` records the share of each fixed rectangle that changed by at least two levels in any RGB channel. The sleeve sample switches sides with the camera. These areas can include hair, glasses, fabric and background together.

| Area | Size in pixels | Lowest change | Highest change |
| --- | ---: | ---: | ---: |
| Hair | 76 × 33 | 62.2% · M1 | 96.8% · I1 |
| Collar | 82 × 46 | 63.2% · M1 | 93.1% · M0 |
| Sleeve | 102 × 86 | 15.3% · I0 | 88.4% · T0 |

The figures show where the image changed. They cannot tell whether a haircut looks natural. The [mesh tests](../Assets/Tests/PlayMode/PassengerTailorTests.cs) check twelve distinct hairlines, space above the brow and four matching points on each near and distant cut within 5 mm. Check the fringe against the glasses while a commuter turns, then step back to watch the change to the simpler head. Use the [carriage views](Coachwork.md#passengers-through-the-glass-in-085) to check the same clothes under a different light.

## A paper guide on the Marunouchi Line

Start a Tokyo ride, step into the car and sit down. Hold **B** on the keyboard or **D-pad Up** on a controller. Your passenger lifts a paper guide. Release to look up again. You keep your seat, ticket and camera preference. Watch your stop. The train keeps running.

![A passenger on the red bench reads a creased paper route guide](Reading.jpg)

## Reading the print

The first strip is the line you boarded. On a Marunouchi train, the other three are Tōzai, Chiyoda and Mita. When you switch to Tōzai, blue moves to the top. The diagrams follow the line’s published order in the game regardless of direction. Check the train's destination before changing. The paper doesn't show a live position.

![The four Ōtemachi route diagrams from the reader’s seat](PocketGuide.jpg)

[The guide](../Assets/Scripts/Tokyo/PocketGuide.cs) shares the station artwork with the overhead diagrams. Both sides of the paper curve along a centre fold with clear margins for the thumbs. Each train prints four different rows. The selection starts with the current service, then checks interchanges at Ōtemachi, Ochanomizu, Tokyo and Shinjuku, followed by other stops. Any spare row uses another available line. The demo can only select its four lines. The full game uses all 29 services across its guides. Shiosai is separate.

The first-person reading view fits the sheet to the screen. The original view returns on release, even in third person. Opening a menu hides the guide. A wave takes priority. One seated commuter in a populated car is assigned the same diagrams. During a group ride a second player sees your hands and guide. The host validates your seated pose and each client selects the artwork locally. A stale update, a block or a departure clears the pose.

## Where passengers look in 0.8.4

On a Mita train, look across the aisle at someone reading the newspaper. Set **Surface detail** to Balanced or higher. From a couple of metres away, watch the eyes move along the page and return to the start. Compare the reader with someone holding a strap. On the platform, watch a commuter look down on the stairs. The portrait in **My passenger** stays open-eyed.

The [animation](../Assets/Scripts/Commuter.cs) gives each passenger a repeatable rhythm. A reader looks down and scans four positions, spending 0.36 seconds at each step. A glance shifts over about 85 milliseconds. Blink intervals vary from about 3.1 to 5.1 seconds, and the dozing pose keeps the lids closed. These are scripted gestures. The eyes do not follow individual printed words or track the player.

The [passenger shader](../Assets/Resources/Showa/Passenger.shader) moves the eyelids and shifts a small area of the face texture inside each eye. The glint fades as the lids close. Look for softer shade beneath the fringe, around the eyes and over the collar, and darker roots between groups of hair strands. At Balanced and above, fine hair detail, the eye shift and the glint fade between 2.5 and 6 m from the camera. The blink uses the head geometry and has a separate distance limit.

### Nearby and distant faces

The [Tokyo train and platform crowds](../Assets/Scripts/Tokyo/TokyoPassengers.cs) and [Ōtemachi walkers](../Assets/Scripts/Tokyo/OtemachiCrowd.cs) switch to a simpler head **beyond 8 m** from the player’s position. The detailed head returns **inside 6.5 m**. Between those distances the previous choice holds, so a small step back and forth does not repeatedly switch the hair outline. Moving the camera closer without moving the player can change the shading independently.

The [distant head](../Assets/Scripts/PassengerHead.cs) keeps the face texture, major contours and glasses while omitting fine folds, individual locks and animated eye movement. Each style reuses its own meshes. Player avatars and fitting-room portraits keep the full head. Look for a sudden change in a fringe or glasses while passing a commuter in either direction. Check people seen through the carriage window as well.

### Check the animation

Compare the [platform views](Otemachi.md#passing-other-passengers) with the aisle shots in `Builds/GazeTest/Interior` (0.8.3) and `Builds/GazeTest/Saloon` (0.8.4). Use **I0** for Mita and **C0** for Chiyoda. Still frames can show a shadow or a closed lid. Check a moving passenger for several seconds to judge whether a glance, blink and head turn work together.

The [gaze tests](../Assets/Tests/EditMode/PassengerLensTests.cs) sample repeatability, different blink times, reading and sleep. The [mesh tests](../Assets/Tests/PlayMode/PassengerTailorTests.cs) check the two distance thresholds, shared meshes, face textures, glasses and the full-detail player and portrait. They cannot establish whether a face looks natural or whether the change improves frame times on a particular machine.

The 0.8.4 comparison uses the same eight cameras as 0.8.3. At least 87% of the eye-area pixels and 91% of the collar-area pixels changed by two or more levels in one colour channel in each pair. Those percentages describe small rectangles at 1920 × 1080, including any hair and glasses in them. Use the slider and watch the walk in motion to judge the result.

To repeat with the two captures on the development Mac, run this from the project root.

```sh
python3 -B Tools/platform_pixels.py --walkers Builds/GazeTest/PreviousRiders Builds/GazeTest/Riders
```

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

For the 0.8.6 motion review, use `Builds/MitaTest/Straps/Straps.mp4` and its accompanying `report.json` on the development Mac. The earlier recordings remain in `Builds/TailorTest/Straps/` (0.8.5), `Builds/GazeTest/Straps/` (0.8.4) and `Builds/VistaTest/Straps/` (0.8.3). Check the fingertips, cuffs and shoe contact as the train pulls away and slows down. The grip measurement tracks one point in the palm. It cannot detect every overlap between a finger and the tube.

To record a fresh study on macOS with Unity and FFmpeg installed, give [the capture tool](../Tools/check_platforms.py) a new output directory.

```sh
python3 -B Tools/check_platforms.py --captures Builds/MitaRepeat --straps "$(command -v ffmpeg)"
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
