# Local room capacity test

Use the full local QA player. The commercial game and both demos disable the local host and guest switches. Reserve UDP port 27831 for a single run. The [test script](../Tools/check_local.py) uses KCP on loopback and starts up to 17 headless player processes. All run with `-batchmode -noaudio -nographics -nsj-offline`. The test never starts the Unity editor or requests a microphone.

```sh
player="Builds/RiverTest/Packages/content/macOS/Next Station Japan.app/Contents/MacOS/Next Station: Japan"
python3 -B Tools/check_local.py --exe "$player" --capacity --hold 7 --tokyo
python3 -B Tools/check_local.py --exe "$player" --capacity --hold 7
```

For Windows, point `--exe` at the local `Next Station Japan.exe`. For a smaller test use `--players 2` through `--players 16` in place of `--capacity`. Capacity mode enforces at least five seconds of observation so a stopped pose stream can exceed the four-second avatar expiry interval.

## Pass conditions

1. The host starts with fifteen guests joining in waves of three. Each player must log a successful join, synchronize fifteen avatars and report fifteen visible peers in the correct mode. [Social.cs](../Assets/Scripts/Social.cs) counts active avatar objects with recent, projectable poses. The script derives the 240 directed relationships from these counts. The test does not inspect individual pixels or compare every peer ID.
2. A fresh guest attempts to join the full room. Mirror must log its explicit server-full rejection for a loopback client. Throughout the observation window the extra guest stays alive with no successful join, peer introduction or avatar activity. The original players must show no join or visibility changes. The join log follows acceptance of the game's Welcome message. The check uses those application events and the server decision, without inspecting packets.
3. The script stops the refused guest and then one admitted guest. All fifteen survivors must see fourteen others for one second. A separate new guest then joins. Each survivor must log a new peer, synchronize an avatar and restore visibility to fifteen. The new guest must also see fifteen peers. The script checks for early process exits, assertion and exception markers, further capacity refusals and host sends to unrelated invalid connections.

## Packaged macOS QA results

**0.4.6 passed both routes.** Both runs recorded 240 visible relationships, refusal of the extra guest with all original players unchanged for seven seconds, a drop to 210 relationships after one guest left, then a return to 240 with a fresh guest. The local summaries are `Builds/RiverTest/Verification/16tokyo.log` and `16shiosai.log`. The script removes the individual player logs when it exits.

Times are cumulative seconds from launch through the end of each observation period. All versions used seven-second holds for each full room and for refusal.

| Version | Mode | 16 steady | 17th refused | 15 remaining | 16 restored | Summed RSS at steady / overflow / restored (MiB) |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 0.4.6 | Tokyo at Ōtemachi | 13.8 | 22.1 | 27.5 | 35.8 | 2108 / 1338 / 1558 |
| 0.4.6 | Shiosai | 14.5 | 22.6 | 28.0 | 36.3 | 2288 / 2586 / 2136 |
| 0.4.5 | Tokyo at Ōtemachi | 15.3 | 23.4 | 29.0 | 37.5 | 2011 / 1265 / 1494 |
| 0.4.5 | Shiosai | 13.8 | 21.8 | 27.2 | 35.5 | 2727 / 1130 / 1038 |
| 0.4.4 | Tokyo at Ōtemachi | 13.7 | 21.8 | 27.3 | 35.3 | 4339 / 4613 / 4344 |
| 0.4.4 | Shiosai | 13.5 | 21.6 | 27.1 | 35.1 | 4247 / 4527 / 4292 |

RSS is the sum of resident memory snapshots from `ps` across 16, 17 and 16 processes respectively. Shared pages can count multiple times, and residency can change under memory pressure. The 0.4.5 and 0.4.6 checks overlapped local builds and isolated lab sessions on other ports. Use these times to reproduce the sequence. Reserve a separate run on an idle machine for benchmarks. The lower 0.4.5 samples alone do not establish memory savings.

The packaged `Shiosai.dll` SHA-256 values identify the gameplay assemblies for these runs. The 0.4.6 digest matches the local package manifest and the original Mac player.

| Version | Build directory | SHA-256 |
| --- | --- | --- |
| 0.4.6 | `Builds/RiverTest` | `4028d5fc585de3bdea0ca66f3c7932f4cd0d7479622ff224245b31841d0d3796` |
| 0.4.5 | `Builds/PassengerTest` | `ae797457f9fd6c7dce7c6635861cdecf54a44139fb80f308122d54b1a9ff424f` |
| 0.4.4 | `Builds/WestTest` | `722287d555ce0490867b28f4ef80258db417f79884896541ae6ae1bd2f9d99ff` |

## Warnings and remaining tests

All six runs reported 25 KCP `RawSend invalid connectionId` warnings apiece, all for the refused connection. In the bundled KCP transport, `KcpPeer.SendDisconnect` sends five packets. A disconnect arriving after removal can reach `KcpServer.ProcessMessage` as unrecognized input and trigger five attempted replies before registration. That behavior is consistent with the warning count. The summaries cannot establish the exact packet sequence. Recheck the behavior when updating Mirror.

Repeat on each release candidate. This is a short loopback admission and avatar test. It gives no measurements of graphics performance, sustained memory use, WAN latency, Steam relay, lobby limits, recovery or voice. Test the same refusal and replacement sequence on an authorized private Steam branch with distinct accounts on different networks. Confirm the refused player sees a clear message and can join after a slot opens. Run a longer session with movement, seating, transfers and host handoff before signing off online play.
