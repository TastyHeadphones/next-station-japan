# Local room capacity test

Use the full local QA player. The commercial game, Playtest and both demos disable the local host and guest switches. Reserve UDP port 27831 for a single run. The [test script](../Tools/check_local.py) uses KCP on loopback and starts up to 17 headless player processes. All run with `-batchmode -noaudio -nographics -nsj-offline`. The test never starts the Unity editor or requests a microphone.

```sh
player="Builds/CursorTest/Packages/content/macOS/Next Station Japan.app/Contents/MacOS/Next Station: Japan"
python3 -B Tools/check_local.py --exe "$player" --capacity --hold 10 --tokyo --report 16tokyo.json
python3 -B Tools/check_local.py --exe "$player" --capacity --hold 10 --report 16shiosai.json
```

For Windows, point `--exe` at the local `Next Station Japan.exe`. For a smaller test use `--players 2` through `--players 16` in place of `--capacity`. Capacity mode enforces at least five seconds of observation so a stopped pose stream can exceed the four-second avatar expiry interval.

## Pass conditions

1. The host accepts fifteen guests in waves of three. Each process reports its own ID and the exact IDs of active remote avatars with current, projectable poses. The [game](../Assets/Scripts/Social.cs) sends a local diagnostic every second and on roster changes. The [checker](../Tools/check_local.py) rejects stale rosters, missing or duplicate IDs and repeated joins. A full room has 16 × 15 = 240 directed observations. These count game objects, without examining individual pixels.
2. A seventeenth process requests admission. The host must record a full room and the guest must receive the localized refusal. The guest stays connected to no other passenger. It cannot receive an introduction, schedule or successful welcome. Existing rosters must stay intact throughout the hold. Two extra transport connections can negotiate a refusal. Only sixteen players including the host can enter a ride.
3. One admitted passenger exits. All fifteen survivors must see exactly fourteen others for at least one second. The checker signals the refused guest to retry through the same action as **Try again** and checks its process ID. Every survivor must synchronize with the new arrival. A successful run has no invalid KCP sends. The retry signal and roster logs are for local QA builds only.
4. For a manual trial, try to join from a solo ticket. Choose **Continue offline** and verify your location and ticket are intact. Repeat and let the 90-second offer expire. It never reserves a place. On Steam, also test invitations between different worlds, a lobby with unavailable metadata, blocked users, delayed replies after cancellation and a room closing between attempts.

## Packaged macOS QA results

**0.8.8 passed on both routes.** The refused guest stayed in the same process through the vacancy and retry. Both runs reported 240 visible relationships, 240 during refusal, 210 after departure and 240 after retry. See `Builds/CursorTest/Verification/16tokyo.json` and `16shiosai.json` and their matching logs. The local page `Builds/CursorTest/Review.html` links to the current captures and raw test evidence.

Times are cumulative seconds from process launch through the observation. Versions 0.4.7 through 0.8.8 use ten-second holds and the same guest. Earlier versions used seven seconds and launched a fresh replacement. Other Unity builds ran during the 0.4.9 and 0.5.0 checks. The 0.7.6 tests shared a Mac with another local ride and other workloads. Its resident memory samples were unusually low. Repeat the measurements on a clean machine before estimating memory requirements. Treat these timings as evidence of the event sequence only.

| Version | Mode | 16 steady | 17th refused | 15 remaining | 16 restored | Summed RSS at steady / overflow / restored (MiB) |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 0.8.8 | Tokyo at Ōtemachi | 18.7 | 30.0 | 33.3 | 43.7 | 3503 / 3800 / 3564 |
| 0.8.8 | Shiosai | 17.9 | 29.1 | 32.4 | 42.9 | 4553 / 4863 / 4583 |
| 0.8.7 | Tokyo at Ōtemachi | 18.7 | 29.8 | 33.1 | 43.6 | 3198 / 2868 / 2079 |
| 0.8.7 | Shiosai | 18.0 | 29.3 | 32.6 | 43.0 | 2707 / 2993 / 2591 |
| 0.8.6 | Tokyo at Ōtemachi | 18.5 | 29.8 | 33.1 | 43.4 | 4652 / 4941 / 4658 |
| 0.8.6 | Shiosai | 17.8 | 29.1 | 32.4 | 42.9 | 4660 / 4455 / 4236 |
| 0.8.5 | Tokyo at Ōtemachi | 18.3 | 29.6 | 32.9 | 43.5 | 3552 / 3464 / 3260 |
| 0.8.5 | Shiosai | 17.8 | 28.8 | 32.2 | 42.8 | 4553 / 4605 / 4051 |
| 0.8.4 | Tokyo at Ōtemachi | 18.7 | 29.8 | 33.1 | 43.6 | 3900 / 4029 / 3604 |
| 0.8.4 | Shiosai | 17.8 | 29.0 | 32.4 | 43.0 | 3961 / 3646 / 3418 |
| 0.8.3 | Tokyo at Ōtemachi | 18.6 | 30.1 | 34.1 | 44.6 | 4272 / 1421 / 1070 |
| 0.8.3 | Shiosai | 18.6 | 30.1 | 33.4 | 44.1 | 1081 / 1209 / 1171 |
| 0.8.2 | Tokyo at Ōtemachi | 18.7 | 30.0 | 33.3 | 43.8 | 3485 / 3541 / 3023 |
| 0.8.2 | Shiosai | 17.7 | 28.9 | 32.2 | 42.7 | 4593 / 4449 / 4198 |
| 0.8.1 | Tokyo at Ōtemachi | 19.2 | 30.5 | 33.9 | 44.4 | 2565 / 1338 / 830 |
| 0.8.1 | Shiosai | 17.6 | 28.7 | 32.1 | 42.8 | 2857 / 3182 / 2843 |
| 0.8.0 | Tokyo at Ōtemachi | 18.8 | 30.1 | 33.4 | 43.8 | 2642 / 2447 / 1725 |
| 0.8.0 | Shiosai | 17.9 | 29.1 | 32.5 | 42.9 | 2852 / 2832 / 2450 |
| 0.7.9 | Tokyo at Ōtemachi | 20.9 | 32.6 | 36.1 | 46.7 | 748 / 752 / 725 |
| 0.7.9 | Shiosai | 19.8 | 31.5 | 35.1 | 45.8 | 689 / 590 / 546 |
| 0.7.8 | Tokyo at Ōtemachi | 18.5 | 29.5 | 32.8 | 43.2 | 3418 / 3376 / 3148 |
| 0.7.8 | Shiosai | 17.6 | 28.6 | 32.0 | 42.5 | 3028 / 2802 / 2614 |
| 0.7.7 | Tokyo at Ōtemachi | 18.3 | 29.3 | 32.6 | 43.0 | 3415 / 3684 / 3422 |
| 0.7.7 | Shiosai | 17.3 | 28.4 | 31.7 | 42.5 | 4055 / 3988 / 3731 |
| 0.7.6 | Tokyo at Ōtemachi | 28.9 | 42.8 | 46.5 | 56.9 | 672 / 683 / 651 |
| 0.7.6 | Shiosai | 21.3 | 42.9 | 47.3 | 57.9 | 413 / 462 / 363 |
| 0.7.5 | Tokyo at Ōtemachi | 18.5 | 29.6 | 33.0 | 43.5 | 4371 / 4361 / 4094 |
| 0.7.5 | Shiosai | 17.6 | 28.7 | 32.0 | 42.4 | 4503 / 4812 / 4534 |
| 0.7.4 | Tokyo at Ōtemachi | 18.5 | 29.6 | 33.0 | 43.4 | 4283 / 4441 / 4165 |
| 0.7.4 | Shiosai | 17.6 | 28.8 | 32.0 | 42.5 | 4550 / 4450 / 3649 |
| 0.7.3 | Tokyo at Ōtemachi | 21.6 | 33.5 | 37.2 | 47.9 | 750 / 760 / 751 |
| 0.7.3 | Shiosai | 19.2 | 30.9 | 34.3 | 44.8 | 590 / 677 / 556 |
| 0.7.2 | Tokyo at Ōtemachi | 20.7 | 32.2 | 35.5 | 46.2 | 1218 / 1233 / 1013 |
| 0.7.2 | Shiosai | 18.6 | 29.9 | 33.2 | 43.9 | 994 / 1071 / 940 |
| 0.7.1 | Tokyo at Ōtemachi | 20.3 | 31.6 | 34.9 | 45.4 | 1308 / 1369 / 1344 |
| 0.7.1 | Shiosai | 17.9 | 29.2 | 32.5 | 42.9 | 2440 / 2154 / 1411 |
| 0.7.0 | Tokyo at Ōtemachi | 94.8 | 110.2 | 116.5 | 128.6 | 620 / 627 / 597 |
| 0.7.0 | Shiosai | 37.5 | 51.5 | 57.9 | 68.6 | 470 / 455 / 401 |
| 0.6.9 | Tokyo at Ōtemachi | 24.1 | 35.6 | 43.4 | 54.2 | 2856 / 620 / 660 |
| 0.6.9 | Shiosai | 18.6 | 32.6 | 38.5 | 55.1 | 406 / 392 / 314 |
| 0.6.8 | Tokyo at Ōtemachi | 20.5 | 32.1 | 35.5 | 46.0 | 1064 / 1095 / 1293 |
| 0.6.8 | Shiosai | 19.3 | 31.0 | 34.5 | 45.1 | 786 / 528 / 517 |
| 0.6.7 | Tokyo at Ōtemachi | 20.6 | 32.3 | 35.7 | 46.2 | 1184 / 1397 / 1604 |
| 0.6.7 | Shiosai | 20.9 | 32.5 | 35.9 | 46.8 | 597 / 604 / 557 |
| 0.6.6 | Tokyo at Ōtemachi | 24.6 | 41.2 | 45.5 | 56.1 | 702 / 750 / 726 |
| 0.6.6 | Shiosai | 26.5 | 38.1 | 41.4 | 52.0 | 998 / 1237 / 1339 |
| 0.6.5 | Tokyo at Ōtemachi | 19.4 | 30.4 | 33.7 | 44.4 | 2406 / 2753 / 2480 |
| 0.6.5 | Shiosai | 17.8 | 28.9 | 32.2 | 42.9 | 4235 / 4526 / 4264 |
| 0.6.4 | Tokyo at Ōtemachi | 20.0 | 32.1 | 35.4 | 46.1 | 883 / 995 / 1153 |
| 0.6.4 | Shiosai | 17.6 | 28.6 | 32.0 | 42.6 | 4297 / 4598 / 4332 |
| 0.6.3 | Tokyo at Ōtemachi | 18.8 | 30.1 | 33.4 | 44.1 | 2034 / 1795 / 1227 |
| 0.6.3 | Shiosai | 18.3 | 29.3 | 32.6 | 43.0 | 2010 / 2341 / 2007 |
| 0.6.2 | Tokyo at Ōtemachi | 19.9 | 31.8 | 35.1 | 45.6 | 821 / 912 / 905 |
| 0.6.2 | Shiosai | 18.8 | 29.9 | 33.2 | 43.6 | 1567 / 1694 / 1372 |
| 0.6.1 | Tokyo at Ōtemachi | 21.6 | 33.2 | 36.6 | 47.3 | 1178 / 1223 / 887 |
| 0.6.1 | Shiosai | 19.4 | 31.4 | 35.5 | 46.1 | 578 / 502 / 495 |
| 0.6.0 | Tokyo at Ōtemachi | 19.4 | 30.9 | 34.1 | 44.9 | 2454 / 2729 / 1447 |
| 0.6.0 | Shiosai | 18.1 | 29.2 | 32.5 | 43.2 | 2782 / 3014 / 2813 |
| 0.5.9 | Tokyo at Ōtemachi | 18.6 | 29.9 | 33.1 | 43.7 | 1444 / 1480 / 1219 |
| 0.5.9 | Shiosai | 18.6 | 29.6 | 32.9 | 43.4 | 1910 / 2242 / 1584 |
| 0.5.8 | Tokyo at Ōtemachi | 19.1 | 30.4 | 33.7 | 44.3 | 1240 / 1473 / 1051 |
| 0.5.8 | Shiosai | 18.8 | 30.5 | 33.7 | 44.3 | 887 / 1000 / 1128 |
| 0.5.7 | Tokyo at Ōtemachi | 19.2 | 30.7 | 34.2 | 44.7 | 1585 / 1255 / 1066 |
| 0.5.7 | Shiosai | 20.4 | 34.2 | 37.5 | 48.1 | 545 / 641 / 660 |
| 0.5.6 | Tokyo at Ōtemachi | 18.2 | 29.5 | 32.7 | 43.5 | 2650 / 2759 / 1580 |
| 0.5.6 | Shiosai | 17.5 | 28.7 | 32.0 | 42.7 | 2644 / 2815 / 2692 |
| 0.5.5 | Tokyo at Ōtemachi | 19.2 | 30.6 | 33.9 | 44.1 | 1487 / 1380 / 906 |
| 0.5.5 | Shiosai | 20.2 | 31.5 | 34.9 | 45.3 | 1012 / 1071 / 1000 |
| 0.5.4 | Tokyo at Ōtemachi | 19.0 | 30.4 | 33.7 | 44.2 | 2264 / 1444 / 1132 |
| 0.5.4 | Shiosai | 17.9 | 29.2 | 32.4 | 43.2 | 2399 / 2404 / 1270 |
| 0.5.3 | Tokyo at Ōtemachi | 19.0 | 30.3 | 33.6 | 44.3 | 2067 / 1396 / 1282 |
| 0.5.3 | Shiosai | 18.1 | 29.7 | 33.2 | 43.7 | 2345 / 561 / 749 |
| 0.5.2 | Tokyo at Ōtemachi | 19.6 | 31.1 | 34.3 | 44.9 | 818 / 933 / 786 |
| 0.5.2 | Shiosai | 19.6 | 31.2 | 34.5 | 45.0 | 991 / 1229 / 1105 |
| 0.5.1 | Tokyo at Ōtemachi | 53.7 | 74.7 | 80.5 | 91.9 | 521 / 603 / 570 |
| 0.5.1 | Shiosai | 34.3 | 49.3 | 52.9 | 63.4 | 443 / 462 / 439 |
| 0.5.0 | Tokyo at Ōtemachi | 34.7 | 46.3 | 50.7 | 61.6 | 636 / 635 / 581 |
| 0.5.0 | Shiosai | 39.4 | 55.4 | 59.7 | 70.4 | 373 / 398 / 353 |
| 0.4.9 | Tokyo at Ōtemachi | 26.0 | 39.1 | 43.3 | 54.1 | 627 / 664 / 627 |
| 0.4.9 | Shiosai | 33.3 | 45.4 | 49.3 | 60.4 | 406 / 454 / 435 |
| 0.4.8 | Tokyo at Ōtemachi | 18.2 | 29.5 | 32.8 | 43.3 | 2351 / 2123 / 1351 |
| 0.4.8 | Shiosai | 17.6 | 28.7 | 32.0 | 42.3 | 2643 / 2945 / 1845 |
| 0.4.7 | Tokyo at Ōtemachi | 18.5 | 29.8 | 33.0 | 43.2 | 2148 / 1452 / 1568 |
| 0.4.7 | Shiosai | 17.1 | 28.2 | 31.5 | 42.2 | 2651 / 2245 / 2045 |
| 0.4.6 | Tokyo at Ōtemachi | 13.8 | 22.1 | 27.5 | 35.8 | 2108 / 1338 / 1558 |
| 0.4.6 | Shiosai | 14.5 | 22.6 | 28.0 | 36.3 | 2288 / 2586 / 2136 |
| 0.4.5 | Tokyo at Ōtemachi | 15.3 | 23.4 | 29.0 | 37.5 | 2011 / 1265 / 1494 |
| 0.4.5 | Shiosai | 13.8 | 21.8 | 27.2 | 35.5 | 2727 / 1130 / 1038 |
| 0.4.4 | Tokyo at Ōtemachi | 13.7 | 21.8 | 27.3 | 35.3 | 4339 / 4613 / 4344 |
| 0.4.4 | Shiosai | 13.5 | 21.6 | 27.1 | 35.1 | 4247 / 4527 / 4292 |

RSS is the sum of resident memory snapshots from `ps` across 16, 17 and 16 processes respectively. Shared pages can count multiple times, and residency can change under memory pressure. The 0.4.5 through 0.4.8 and the 0.5.1, 0.6.1 and 0.6.2 checks overlapped local builds and isolated lab sessions on other ports. Use these times to reproduce the sequence. Reserve a separate run on an idle machine for benchmarks. The lower 0.4.5 samples alone do not establish memory savings.

The packaged `Shiosai.dll` SHA-256 values identify the gameplay assemblies for these runs. The 0.8.8 digest matches the local package manifest and the original Mac player.

| Version | Build directory | SHA-256 |
| --- | --- | --- |
| 0.8.8 | `Builds/CursorTest` | `01dd0d13aa3e6d11aed65ef1a9ede1ccabf8416292b8280615cec057c970b313` |
| 0.8.7 | `Builds/ThresholdTest` | `ece2fb76e717e8d2f0fa622029799a6259537781c61cdc6feaad57f5b6e162a7` |
| 0.8.6 | `Builds/MitaTest` | `79dfd34278a8b2d565dd07d72b9c27627547b6cc81e409a744bdac21f7345629` |
| 0.8.5 | `Builds/TailorTest` | `b725b48b6cd0cddb5c6b5f27d965d945291c398232c30f91ab84c3e34f80101c` |
| 0.8.4 | `Builds/GazeTest` | `938ea75e27d9a5601d9363734b06f24b2d29f02b6a60ad8762244f2492d07e40` |
| 0.8.3 | `Builds/VistaTest` | `7adf09376b73a59c8cbda7e19f7539ec3684d213b8b3947c34e30e09c1e7560d` |
| 0.8.2 | `Builds/LumenTest` | `42e47808ba90055a6810016bbe180506326632b218ca80c403a51bf58aaa00bd` |
| 0.8.1 | `Builds/GripTest` | `cedfc98c97dddafc203605c494aa79ecf3378dcbfd220730857d77aeb4986e59` |
| 0.8.0 | `Builds/AutumnTest` | `2be36cdb4981b8e8837f4f0479b9b268fdff3212f4a725b280a5b221bcd66b45` |
| 0.7.9 | `Builds/RailTest` | `0dd66257f37ef8ed32741b3aa36597d18da670432c22e320070c6ad107dab563` |
| 0.7.8 | `Builds/SatinTest` | `46ebcc1a04f37bec93142e1447e605fc8c1ac3f5c7be0fc0e6274bb1ae4a180d` |
| 0.7.7 | `Builds/EnamelTest` | `b2c026fe3d48296319b6d326458f7a3bd2836b13ef3c2124360cacceee8c8ebe` |
| 0.7.6 | `Builds/DetailTest` | `02d38908628eaa819f14f39244dbb125a746808fdd6d19969d05eb7781de8f6e` |
| 0.7.5 | `Builds/StampTest` | `73f3301a7b992d40c7e9a690432ffef85a47a7a1971590180c043a344684057c` |
| 0.7.4 | `Builds/PortraitTest` | `7353814f8057f9fe6d2a0752cd39536490325553d49e283502261e9447777ad4` |
| 0.7.3 | `Builds/BenchTest` | `4ef297949baebe1a96f3d00bba6c3ddd0ee2e7323e7d3256be49ede58dd9b2db` |
| 0.7.2 | `Builds/HonedTest` | `206b561707920380ff8f9a24308a6a5104c0d4f77efb6626ec7240cae5e4fd58` |
| 0.7.1 | `Builds/RelayTest` | `60ded6ecfb88c63d1ae3da9f115f67362ad1b02278e1182bd600f98e7a772713` |
| 0.7.0 | `Builds/ArrowTest` | `fcf3174e6e590254b2c7a53357d258334cbae4abea424a787dfe9dd2eacb7219` |
| 0.6.9 | `Builds/IslandTest` | `fdd208ce427fd63a96882b0a95f4bcaf95ed89d3bdbd533982d5565f3a44a9b2` |
| 0.6.8 | `Builds/GuideTest` | `79ac3765b83cc6441a1844ccdf2f69a017b58104a74ab3afef99716e3a8c7ce9` |
| 0.6.7 | `Builds/TrainTest` | `a52c862e82b0b898891aa5922253542e466195388f513921ae45281819a4c305` |
| 0.6.6 | `Builds/BoardTest` | `28f1dba5c6a1b0d259b4e39fed728c1cad2dcd5096b6d91db0d9b36adf45f639` |
| 0.6.5 | `Builds/RideTest` | `7b93656ad5dd27d06049898dca4dd16f42136eacf59f1e4f9dbb2c7edb093a99` |
| 0.6.4 | `Builds/SampleTest` | `26bf38e6bf3e851218fcf46d9b52667a4e86bbefa1ca13f6051bbc1b1568198f` |
| 0.6.3 | `Builds/SignalTest` | `307d65ed5d65cba4a1fe64c693d9a678f9711efbf313fa254f8a43e4c9909f4e` |
| 0.6.2 | `Builds/TrackTest` | `5f5092670c1cc57ceb41504fdc9a8dfdeae5462c580a882c45e8ebca23bff3df` |
| 0.6.1 | `Builds/MeetTest` | `28de7d22c080e128a82c65ecf633b7b1d81642842fb8e054296a67561ad4b97c` |
| 0.6.0 | `Builds/CounterTest` | `8a14d69ed9f0897fc7a5fc2d982363aba201dbfde21ed362c29aa2254b125124` |
| 0.5.9 | `Builds/PairTest` | `148df7a04d6b38a925e0c4fd7fa0172280120d8c4714835fde4c96177939b00e` |
| 0.5.8 | `Builds/PostcardTest` | `3b2f60455c5196df07c0cbb96ccd232d0610d1f9db545abd0f393c5365833050` |
| 0.5.7 | `Builds/FocusTest` | `abcc485d09b57c3eca1349405fcf54cefdabeb3fdd7eceb1d5e71b4c43dd9593` |
| 0.5.6 | `Builds/StrideTest` | `58393a157f295ac7205ec819a13fd872c0fe67e9a848df8019fd75e69c576c9e` |
| 0.5.5 | `Builds/WindowTest` | `bc53ef49268dfba47b7794cbeb1068c45523efe68d8290afdbcd0e7748d4ce58` |
| 0.5.4 | `Builds/AkasakaTest` | `deb24c9be108bb25c065a410eb1c65f017a268ab484b736da383fa5b7017bc24` |
| 0.5.3 | `Builds/PassengerMapTest` | `8b405520084406510eb55192c1efa00f53dbb7d6fa38d4dfe67a1c37d7223afb` |
| 0.5.2 | `Builds/CentralTest` | `9bad1df4d7972a711cf8afd80655882e79f39f5c4d5d99cb79b5458d5112152e` |
| 0.5.1 | `Builds/LightingTest` | `419c45c47fd7fe5d61e5bf6aa293074f6853a9e79e19c9d91ce2bf473f362ee4` |
| 0.5.0 | `Builds/CompanionTest` | `152fb7359fe829db8bdeaab9e8c035a0d7379ab6d78bf77132b85ca30533bfa2` |
| 0.4.9 | `Builds/InterchangeTest` | `9d46c792a956e7a4b8bde2801d10d6e2265fd9b6c650549bff0100af0d999549` |
| 0.4.8 | `Builds/CarriageTest` | `f2008aadfd66f625cbdd7a1a86cf300a49a52c98d8c926f05004a9ba6ec7b603` |
| 0.4.7 | `Builds/GroupTest47` | `0d90dc6ca65c8c82f3dce68504399874379f863d79b8d6b96119a73908ed4d9c` |
| 0.4.6 | `Builds/RiverTest` | `4028d5fc585de3bdea0ca66f3c7932f4cd0d7479622ff224245b31841d0d3796` |
| 0.4.5 | `Builds/PassengerTest` | `ae797457f9fd6c7dce7c6635861cdecf54a44139fb80f308122d54b1a9ff424f` |
| 0.4.4 | `Builds/WestTest` | `722287d555ce0490867b28f4ef80258db417f79884896541ae6ae1bd2f9d99ff` |

## Warnings and remaining tests

The six runs before 0.4.7 reported 25 KCP `RawSend invalid connectionId` warnings each for the refused connection. The [local kcp2k patch](../Tools/mirror.py) drops unreliable datagrams from unknown endpoints before allocating a new connection. Only a reliable hello can begin a handshake. The [regression tests](../Assets/Tests/EditMode/KcpLifecycleTests.cs) cover this path. All eighty-four 0.4.7 through 0.8.8 room tests recorded zero invalid sends. Repeat them after transport upgrades.

The 0.7.0 Tokyo room opened slowly while other builds were running. Separate two-player checks on the same Mac also hit startup deadlines, stale guidance and a ten-second disconnect under load. The room counts above cannot establish resilience to those stalls. For the next hardware test, keep host and guest logs and record frame time, memory use, packet gaps and operating system load on both machines. Repeat the Ōtemachi transfer and reassignment of a vacant seat with the original timeout settings.

Repeat on each release candidate. This is a short loopback admission and avatar test. It gives no measurements of graphics performance, sustained memory use, WAN latency, Steam relay, lobby limits, recovery or voice. Test the same refusal and replacement sequence on an authorized private Steam branch with distinct accounts on different networks. Confirm the refused player sees a clear message and can join after a slot opens. Run a longer session with movement, seating, transfers and host handoff before signing off online play.
