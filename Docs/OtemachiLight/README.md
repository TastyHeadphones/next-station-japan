# Ōtemachi under fluorescent light

These four images are 1920 × 1080 captures of the 0.8.9 Unity player on Apple silicon, with Ultra selected. They show a reconstruction of October 1980. The archive links below open the reference photographs. No photograph of the station has been used as a backdrop.

## Along the Tōzai island

Stand opposite the 大手町 sign on track 4. Look just above the sign, then turn to look along the wall. The bright strip moves across the faces of the tiles, breaking at the recessed joints. The ends of the island and the track bed get much less light than the walking surface.

![Two rows of fluorescent lights above the Tōzai platform and glazed tile courses across the rails](Tozai.png)

The [1966 Ōtemachi photograph](https://metroarchive.jp/pic_year/year1960/%E9%96%8B%E9%80%9A%E9%96%93%E8%BF%91%E3%81%AE%E5%A4%A7%E6%89%8B%E7%94%BA%E9%A7%85.html) shows staggered horizontal joints and a distinct band of reflected light behind the rails. The simulation uses those courses only on the Tōzai track wall. The 158 × 81 mm module, glaze colour and assumption that these finishes remained in October 1980 are estimates.

The [1980 opening at Shintomichō](https://metroarchive.jp/pic_year/year1980/%E9%8A%80%E5%BA%A7%E4%B8%80%E4%B8%81%E7%9B%AE%EF%BD%9E%E6%96%B0%E5%AF%8C%E7%94%BA%E9%96%8B%E9%80%9A%E5%BC%8F.html) provides a second comparison for the bright run of lamps over the platform beside a darker ceiling over the train. It shows a different station in black and white. The lamp colours and intensities in the game are artistic choices.

## Inside a Chiyoda car

![Chiyoda passengers sitting under double rows of tubes and standing at triangular grips](Chiyoda.png)

Compare the rounded triangular handgrips, fan guards, twin lighting runs and woodgrain with [the 1971 photograph of a 6000 series interior](https://metroarchive.jp/pic_year/year1970/6000%E7%B3%BB%E8%BB%8A%E4%B8%A1%E3%81%AE%E5%86%85%E9%83%A8.html). A [photographer’s account of the grip design](https://buffet37-zero.doorblog.jp/?p=20) traces the shape back to the prototype. Only the Chiyoda model has this grip. The wrist follows the straight lower bar as it swings. Both lighting rows use eight fittings in the model. Notice the darker sockets, seams above the aisle, window channels, folded straps and the soft shadow under the racks.

On Marunouchi, compare the pinkish lining, grey-green floor and red benches with [photographs of a preserved 500 series car](https://o-totsupura.hatenablog.jp/entry/71017433). Later views of the [Tōzai 5000 series](https://railsound.sakura.ne.jp/sndhtm/east/sub/sub5k.html) and [preserved Mita cars](https://o-totsupura.hatenablog.jp/entry/2025/08/30/185842) helped distinguish the light panels and seating. Later repairs limit what can be inferred about 1980. The operators and car designs remain fictional. Dimensions, trim and wear vary from the historic vehicles.

## On the platform

![A passenger with a side part and glasses walking beside a Chiyoda train](Commuter.png)

The passengers in [a December 1980 photograph at Shinjuku](https://commons.wikimedia.org/wiki/File:Oer_7000_hanging_sign.jpg) are small in the frame. [Kawaguchi’s September 1978 photograph at Shinjuku](https://www.shashasha.co/jp/print/only-yesterday-sinjyuku-st-1978-sep-356-%C3%97-432-mm) gives a closer view of swept hair. The new geometry breaks up the edge of the fringe, tapers the sideburns and shapes the ear. Light catches individual locks above the temple. Passengers are original characters. The repeated walks, clothing folds and hand poses can still look stiff in close views.

## Through the former bank passage

![An open shutter, service door and hydrant cabinet beside the walking route through B1](Bank.jpg)

At the former bank turn, walk toward Tōzai and look right for 消火栓. Farther along, look back at the shutter guides and the dark ceramic skirting. The [1977 survey published in 1982](https://www.jstage.jst.go.jp/article/aijsaxx/316/0/316_KJ00004647101/_pdf/-char/ja#page=7) helps place the junction. The [January 1975 ministry circular](https://www.mlit.go.jp/notice/noticedata/sgml/107/82000002/82000002.html) and [underground rail fire provisions](https://www.mlit.go.jp/notice/noticedata/sgml/107/82000001/82000001.html) explain the choice of equipment. They cannot establish the retrofit at a particular site. The 16 cabinets, 11 louvred service doors and five raised shutters on B1 and B2 are model placements. They leave the transfer signs and walking route clear.

## Repeat the checks

On the development Mac, open `Builds/FluorTest/Review.html`. Drag the divider across the same view in 0.8.8 and 0.8.9. The two wall views, eight carriage views and eight commuter views use fixed cameras. The 16 walking views follow the same [recorded path](../StationWalk/path.csv) across all four lines in 5,244 steps of the simulation. It measures 768.59 m in the model. People can move independently between captures.

From a checkout with the project’s Unity editor installed, run each probe with a fresh destination. They use a separate silent offline player and leave the game scenes unchanged.

```sh
python3 -B Tools/check_platforms.py --wall --captures Builds/TrackWall
python3 -B Tools/check_platforms.py --saloon --captures Builds/Carriages
python3 -B Tools/check_platforms.py --walkers --captures Builds/Commuters
python3 -B Tools/check_station_walk.py --captures Builds/Walk
```

The first command records both Tōzai cameras and image hashes. The two silent films in the local gallery run at a fixed 30 frames per second. The 16-second film checks the grip centre against the moving palm on Mita and Chiyoda for 240 frames each. It does not measure individual finger contact or real-time performance.
