# 赤坂見附 · Akasaka-mitsuke

![Stairs between the red and gold trains, with signs for Asakusa and Ikebukuro](AkasakaStairs.jpg)

In the full build, press **K** for the transfer tickets. Start with **15** for a short crossing. Try **16** to climb from the lower platform. Hold **B** or **D-pad Up** on the train to check the stops. Press **H** to hide the guidance and navigate by the overhead signs. Both routes stay in the same station as you walk.

| Floor | Gold · Ginza | Red · Marunouchi |
| --- | --- | --- |
| B1 | 1　渋谷 Shibuya | 2　荻窪 Ogikubo |
| B2 | 3　浅草 Asakusa | 4　池袋 Ikebukuro |

**15　国会議事堂前 → 赤坂見附 → 青山一丁目**
From Kokkai-gijidōmae, ride the red train towards Ogikubo. Get off at Akasaka-mitsuke on track 2. Walk between the tiled columns to track 1 across the island. Board the gold train for Shibuya and get off at Aoyama-itchōme.

**16　青山一丁目 → 赤坂見附 → 四ツ谷**
From Aoyama-itchōme, take the gold train towards Asakusa. Leave it at Akasaka-mitsuke on track 3. Turn along the island and take either stairway up to tracks 1 and 2. Find the red train for Ogikubo. Ride one stop and step off at Yotsuya for the stamp.

![Paired pillars under the Shibuya and Ogikubo signs on B1](Akasaka.jpg)

## What the sources establish

The [Metro Archive account of the Ogikubo extension](https://metroarchive.jp/content/ebook_ogikubo.html/) describes the two lines sharing platforms for transfers in the same direction by 1959. The station cross-section credited to the Marunouchi construction history and the [later interior photograph](https://trafficnews.jp/photo/82639) show how the enlargement left two columns side by side. The model keeps that irregular row and opens a route around it.

[An account of the two levels](https://toyokeizai.net/articles/-/230526?display=b), a [later boarding guide](https://wadattsu261.com/content/akasakamitsuke-metroginza-marunouchihome-info/) and [Tokyo Metro’s accessibility diagrams](https://www.tokyometro.jp/safety/barrierfree/progress/marunouchi/index.html) help place the directions and track numbers. The [1970s archive photograph](https://metroarchive.jp/pic_year/year1970/n091-13-32.html) shows an entrance. It cannot establish the interior finishes in October 1980.

No complete, dimensioned 1980 interior plan was available for this build. Platform lengths and heights, stair positions, lighting, clocks, teal and amber trim, posters and service timing are artistic estimates. The walk covers the two subway islands. It ends before the street exits and does not include the connecting route to Nagatachō. The two train designs and commercial artwork are fictional. The images here are captures of the game.

## How the transfer works

The [station model](../Assets/Scripts/Tokyo/AkasakaStation.cs) and [walking rules](../Assets/Scripts/Tokyo/AkasakaWalk.cs) share one coordinate system. Each platform is 116 m long in the game. The tracks sit 10.9 m apart. Each stair has a 4.8 m rise over a 9.6 m run. The camera and both trains stay in place as the active line or level changes. In a group ride, passengers can see one another through the stair openings. Solid floors separate passengers on opposite levels.

The [scene test](../Assets/Tests/PlayMode/AkasakaJourneyTests.cs) plays both tickets and reloads an older journal between trips. The [two-player rehearsal](../Assets/Tests/NetworkLab/AkasakaJourney.cs) checks deck changes, door state, separation by floor and boarding in two local processes. This test uses KCP on the same computer. Steam invitations and remote play still require an entitled test group.

For the local 0.5.4 build, open `Builds/AkasakaTest/Review.html`. Its silent film follows ticket 16 from the gold train to the red one in a continuous scripted walk. The comparison slider includes the former generic platforms and eight [Tokyo Station](TokyoCentral.md) window displays.
