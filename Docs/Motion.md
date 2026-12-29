# A seat opposite the evening paper

Board the Marunouchi train at Ōtemachi. From the centre of the train, walk along the aisle until you see a reader holding a newspaper. Face an empty seat opposite and press **E** when the seat prompt appears. Compare the print with the [pocket guide](Passengers.md) held by another passenger.

![The evening edition and a route guide in the red Marunouchi carriage](EveningRide.jpg)

The railway company and newspaper are fictional. The train illustration, headlines and advertisements are original artwork in the style of an evening edition. The masthead reads **街窓夕報**. Both sides use the same printed sheet in every carriage. A reader is part of the background cast. The player can hold the route guide with **B**.

## The stairs at Ōtemachi

Press **Tab** for third person and follow the overhead arrows on the Marunouchi platform. Watch one foot stay on the tread while the other advances. Stop midway, turn to look across the landing, then take one step back. Try the same in the Tōzai underpass.

![A passenger walking beneath the transfer sign as other commuters use the tiled flight](OtemachiSteps.jpg)

The camera dips below the edge of the overhead sign. The [stair calculation](../Assets/Scripts/Tokyo/CommuterStairs.cs) uses the tread width, rise and direction from the station model. It follows the traveller's motion independently of the direction they look. The underpass has a half-tread offset between the continuous walking ramp and the visible nosing. Both the player and nearby peers use the same correction. This changes their rendered poses only. The camera, route and network still use continuous station coordinates. Moving escalator belts use their existing passenger behavior. The new stair placement is specific to Ōtemachi.

## Animation and rendering

The [passenger rig](../Assets/Scripts/Commuter.cs) estimates pace from distance over time. It uses shorter ground contact during a sprint, an airborne phase, a higher heel lift and more forward lean. The shoulders counter the leg swing. Turning to look sideways keeps the legs closer to the travel direction. Running backwards plays the stride in reverse. On the bench, the height of the seat and the thickness of the floor set the knee bend for each passenger's proportions. The palms reach towards the thighs or a point on the paper.

![A folded broadsheet viewed from the opposite side of the aisle](Newsprint.jpg)

[The paper](../Assets/Scripts/Tokyo/EveningPaper.cs) has separately printed faces, a curved spine and curled edges. It uses one mesh shared by the pool. The hands take their targets from the paper as it moves with the reader's breathing. It appears in the [carriage reflections](Glass.md). The [cloth shader](../Assets/Resources/Showa/Passenger.shader) lifts the front of the jacket over a raised thigh and draws chalk stripes or checks on selected profiles. All passengers retain the same customizations and network messages.

## Local evidence

Open `Builds/StrideTest/Review.html` for matched 0.5.5 and 0.5.6 frames. The camera position changes where the old camera intersected the sign. The character studies show game meshes on a plain background to make differences in pose visible. They are separate from gameplay shots. The 24-second silent film in `Builds/StrideTest/Passengers.mp4` uses four scripted views in Unity Play Mode. The first two follow the platform and stairs, then it cuts to the train aisle and the opposite seat.

[Pose tests](../Assets/Tests/PlayMode/CommuterGaitTests.cs) sample both shoes through the rig and shader ankle transform, check planted stance and flight at running speed, and verify contacts, shared geometry and hand placement. [Stair tests](../Assets/Tests/PlayMode/PassengerStairTests.cs) sample ascent and reversal, a passenger viewed from a different line, underpass stones, escalator exclusion and the shoulder camera. These tests do not establish that every pose meets a photorealistic standard. Inspect transitions, hands, faces, stairs in other stations and groups in crowded trains during human playtests.
