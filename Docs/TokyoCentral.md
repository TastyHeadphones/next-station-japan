# Tokyo Station · From the red subway to the blue train

![B1 passage with a tea counter, barber shop and newsstand](TokyoShops.jpg)

In the **full build**, press **K** and choose **13**. Ride the Marunouchi Line from 大手町 Ōtemachi towards Ogikubo. Get off at 東京 Tokyo. The next train leaves from the fifth basement. The entire change is on foot.

1. **B2 → B1**. Head to the south stairs, towards 銀座 Ginza. Climb from the [red subway island](TokyoPlatform.md), pass the ticket boxes and turn left. Look for the shops between the rows of pale columns.
2. **B1**. Walk through the arcade and the second bank of gates. Turn left for the long descent. Take the middle stairs or stand on the downward escalator. If you start rising, return to the landing and switch lanes.
3. **B4**. At the suspended blue sign, turn **right for 1, 新橋 Shimbashi**. Turning left takes you to the island for **4, 千葉 Chiba** via 新日本橋 Shin-nihombashi. The two middle tracks are scenery.
4. **B5**. Go downstairs and walk to an open door on the outside edge of the island. Board with **E**. Get off at Shimbashi to stamp the locomotive on your ticket.

For the **Ginza clock stamp**, take ticket **14** from Shin-nihombashi. At Tokyo, follow 丸ノ内線 back up the south stairs. Pass through the B4 gallery and ride the up escalator. At B1, turn right through the gates and arcade, then right at the red subway landing. Take the Marunouchi train towards Ogikubo and get off at Ginza. **H** hides the guide. A ride to the right station earns the stamp when you step off.

![Through platforms at Tokyo with paired green bands on the piers](TokyoSobu.jpg)

## Behind the glass

![The camera display near the newsstand](CameraShop.jpg)

On B1, look for the newsstand, coffee counter, camera shop, florist, confectioner, barber, ceramics and clocks. Each [window display](../Assets/Scripts/Tokyo/CentralShops.cs) has its own lettering, shelves and merchandise. The shops are scenery. You can walk along the displays and watch the commuters, but you cannot enter or buy anything. These fictional tenants do not document the actual businesses present in 1980.

## Evidence and reconstruction

| Record | What informed this model |
| --- | --- |
| [Obayashi construction history](https://www.obayashi.co.jp/chronicle/100yrs/t3c1s99.html) and [1972 platform photograph](https://www.obayashi.co.jp/company/history/year_1972.html) | Five underground floors, two islands and four tracks. The platform photo informed the square piers with twin green bands, overhead grid and dark hanging track signs. |
| [1972 civil engineering paper, figures 1 and 2](https://www.jstage.jst.go.jp/article/coj1963/10/1/10_65/_pdf/-char/ja#page=1) | The roughly 44 m wide excavation went about 28 m down. The 735 m project length includes approaches. These are civil works dimensions. The original design allowed for 15 cars. |
| [Opening chronology](https://jnrera.minim.ne.jp/nenpyou/shouwa_JNR/s_47_5.html) and [JR East station history](https://media.jreast.co.jp/articles/5529) | The direct B1–B4 connection, lower distribution level, station sign between the inner tracks and through service in October 1980. The national railway platforms opened in July 1972. |
| [1956 subway concourse](https://metroarchive.jp/pic_year/year1950/e12-22.html) and [manual ticket gates](https://metroarchive.jp/wp/wp-content/uploads/2012/12/50N8-005-2.jpg) | Light round columns, dark bases, glazed displays, strip lighting and chrome gate rails. Earlier photographs give design cues. The shops, merchandise and their arrangement are original. |

**Limits.** No complete October 1980 passenger floor plan was available for this reconstruction. The aligned axes, walking distances, stair placement, gate count, individual finishes, advertisements and timetable are estimates. Operators and rolling stock are fictional. The surface terminal, other national lines and further underground connections remain outside this walk. The offline demo has the metro platform only.

## Scale and continuity

The [walk](../Assets/Scripts/Tokyo/CentralWalk.cs) uses metres, with B1 as height zero. The subway floor is 4 m below it. The [arcade](../Assets/Scripts/Tokyo/CentralHall.cs) is roughly 64 × 12 m. The stairs and two moving flights descend 14 m over a 28 m run, passing the intermediate levels without stops. At the foot, a 28.8 × 10 m gallery splits into two short descents. The [B5 islands](../Assets/Scripts/Tokyo/TokyoSobu.cs) are 18 m apart centre to centre, each 10.8 m wide and shortened for ten-car services. The floor is 18 m below B1. These measurements describe the game.

The current service changes out of view in the long shaft. The hall stays in place. Walking, the shoulder camera, the ticket arrow and meeting another passenger use the same station frame. [Movement tests](../Assets/Tests/EditMode/CentralWalkTests.cs) check the junctions, escalators and invalid positions. [Scene tests](../Assets/Tests/PlayMode/CentralJourneyTests.cs) follow the arrow in both directions, check the camera during the change and reload both stamps from an isolated journal.

Run the [network lab](../README.md#shared-journey-rehearsal) with `--case central` and a separate report path. [Two local players](../Assets/Tests/NetworkLab/CentralJourney.cs) observe each other in seven positions each, including the shaft while their active lines differ and the opposite islands. This checks local movement, heading and proximity. Steam invitations, relay performance and voice still need a live session.

The local `Builds/CentralTest/Tokyo.mp4` follows a scripted passenger from the B2 stair approach to an open B5 door in a single silent take. It omits both train rides. Fixed-rate Unity capture does not measure performance.
