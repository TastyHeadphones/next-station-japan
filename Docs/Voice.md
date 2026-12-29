# Steam group privacy checks

Use two entitled accounts on separate machines and networks, with matching builds. Repeat on Windows and macOS in each hosting direction. Record the build, platforms, route category, action and outcome in the [Steam readiness review](SteamReadiness.md). Leave out account numbers, IP addresses, session handles, conversation content and audio. Keep the full player logs private.

## Verify the Steam route with sound off

1. Launch through Steam with `-noaudio`. Leave the microphone disconnected. Host a private group and accept the invitation from the other machine. Confirm that both passengers see one another and can move.
2. Check the latest Unity `Player.log` on each machine for **Steam group route at connection** near the successful join. This records the Steam socket's connection event. The host's own local player has no remote socket.
3. Use **Manage → Make host** and verify a fresh route observation after reconnection. Repeat in a public room, then force a host exit with at least two guests remaining.

| Observation | What to do |
| --- | --- |
| `relay with POP` | Steam reported a relayed connection and identified a relay point of presence. Record this category for both endpoints. |
| `relay without POP` | Steam reported a relay but no relay site. Investigate the live connection before marking Steam Datagram Relay verified. |
| `unconfirmed`, `loopback` or missing | Leave Relay verification open. Confirm the correct product, accounts, networks and fresh join. Check both players' logs and repeat. |

The log describes one moment. If a route changes or evidence is ambiguous, a developer can check the connected socket with [GetConnectionInfo](https://partner.steamgames.com/doc/api/ISteamNetworkingSockets#GetConnectionInfo). Check the relayed flag, a nonzero relay POP and the connection state during travel. The relayed flag alone can also indicate TURN. Keep addresses and the SDK's debug description out of reports. A LAN run, local KCP test or successful lobby search cannot establish the live route.

## Diagnose unavailable rides

The game sets Steam's ICE candidate policy to **Disable** for this game process and reads back the 32-bit zero before opening a Steam group socket. This prevents direct ICE address exchange. It leaves Steam Datagram Relay available. The SDK setting uses [Steam networking configuration](https://partner.steamgames.com/doc/api/ISteamNetworkingUtils#SetConfigValue) and [Valve's ICE constants](https://github.com/ValveSoftware/GameNetworkingSockets/blob/master/include/steam/steamnetworkingtypes.h). The setting alone cannot confirm the route Steam actually selected.

If **Ride unavailable or full** appears, check for **Could not disable and verify Steam ICE** in the same launch. That warning means the privacy check failed. The game refuses the Steam ride before opening a socket. Verify the packaged Steamworks library, Steam client login and matching application build. Preserve the privacy setting and report persistent failures. Without the warning, check capacity, the invite, host availability and version compatibility. After an unsuccessful handoff, verify that the current trip continues solo.

## Check nearby voice separately

Only run the following checks on authorized audio hardware with consenting participants. The silent launch above must never open a microphone or play voice. Use a separate, audio-enabled session for this trial.

1. Begin on the same platform within a few metres. **Travel together → Chat & privacy → Nearby voice chat** starts off. With only one person opted in, verify no speech is delivered. Enable it for both.
2. Release **V** in the ride, then press and hold it to talk. Release it to stop. Repeat rapidly. No audio captured after release should be forwarded into the next press. [Steam may briefly continue capture after StopVoiceRecording](https://partner.steamgames.com/doc/api/ISteamUser#StopVoiceRecording).
3. While speaking, open a menu, open the Steam overlay, switch applications and disable voice in separate trials. Return with **V** still down. Recording must stay off until the passenger releases the key and makes a fresh press during the ride.
4. Walk beyond 12 metres, then approach again. Check both directions. Mute should prevent incoming speech. Block should stop communication both ways and hide the blocked passenger locally. Repeat after a disconnect and a host transfer. Confirm voice requires fresh opt-in after reconnecting.

The host forwards compressed voice and checks consent, filters and position. A host can inspect traffic it receives. Proximity governs delivery and cannot guarantee a private conversation. [RideVoiceCaptureTests](../Assets/Tests/EditMode/RideVoiceCaptureTests.cs) and [SteamRelayPolicyTests](../Assets/Tests/EditMode/SteamRelayPolicyTests.cs) use synthetic inputs. Live Steam and device checks are still required.
