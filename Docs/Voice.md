# Steam group privacy checks

Use two entitled accounts on separate machines and networks, with a third for host migration. Everyone needs the same 0.10.29 build and launch mode. Standard rides use protocol **19** and the two-person sample uses **32787**. Repeat on Windows and macOS in each hosting direction. Record the build, platforms, route category, action and outcome in the [Steam readiness review](SteamReadiness.md). Leave out account numbers, IP addresses, session handles, conversation content and audio. Keep the full player logs private.

## Meeting a train at the end of a line

In 0.10.29, riders arriving at a terminal, guests joining that train and people waiting for the return service share one [platform edge](../Assets/Scripts/Tokyo/TokyoTrip.cs). A train leaves towards the station it came from. Starting a shared ride from an ordinary terminal can mirror a solo walker’s position and facing across the train to retain their place on the deck. A seated passenger keeps their seat. The S line at Shinjuku still uses track 5. These are conventions in the simulation.

1. Use a standard private Tokyo group with `-noaudio`. Have A ride M from Shin-ōtsuka (新大塚) towards Ikebukuro (池袋). B should wait at Ikebukuro, near the same car. Have A sit beside a window. As the train brakes, compare both views. The passenger should move with the car and B should stand on the platform outside the doors.
2. Once stopped, have B choose A’s name in **Travel together**. In a separate run, have a new guest accept the invitation during the stop. Confirm the train has already arrived when they join. Both riders should see the same doors open. Alight while A stays seated, then board again. Check for anyone standing on the track or passing through closed doors.
3. Leave B at the platform as A departs. After the last car clears the platform neither should see the other. B should see no trace of A in the next arriving train. Repeat in the other direction at Ogikubo, then at Shinjuku on S.

The [Edit Mode cases](../Assets/Tests/EditMode/GroupArrivalTests.cs) compare both ends of every non-circular line, including a packet from immediately before the reversal. [Projection](../Assets/Scripts/Tokyo/GroupRide.cs) checks the arriving service and the portion of train still at the platform. Visibility during approach does not grant voice access. These tests do not verify two Steam clients or actual door rendering.

## Arriving on foot at Otemachi

At Ōtemachi, a host on foot [checks recent walker positions](../Assets/Scripts/RideSession.cs) and temporarily holds a separate spot for each arriving guest where space permits. The welcome carries the host’s meeting point and a single offset number. It contains no list of other passengers’ positions. The [guest checks the path](../Assets/Scripts/Tokyo/OtemachiMeet.cs) against the same floors, platform edges, pillars, gates and stair dividers. A hold ends when the guest sends a position the host accepts, leaves, or reaches the 28-second limit.

In 0.10.27, if the host’s half of a flight fills, the game follows that lane to its landing and looks for space there. On the moving Chiyoda escalator, the fallback is always upstairs. The host stays put or continues moving normally. Selecting a name in **Travel together** uses the same fallback based on recent positions available to that guest.

In 0.10.28, if the landing directly ahead fills, the game also checks up to four points along the same landing, 1.8 m and 3.6 m to either side. Each requires a clear path across the floor. If the host cannot reserve any place on foot at Ōtemachi, the guest still joins the room. The guest keeps their current Tokyo trip or the starting location prepared on entry. A notice explains that the meeting point is unavailable. Choose **Travel together** to pick a passenger from the roster once their location appears, or **Return to game** to continue independently. The game never moves the guest automatically when a spot opens.

1. Start a standard private Tokyo ride with `-noaudio`. Stand still at an open Ōtemachi platform start. Have two guests accept their invitations together. Before anyone moves, compare the three views. Each guest should stand on the same platform, facing the host’s direction, clear of the host and the other guest.
2. With enough testers, invite further guests in small batches until the room has 16 people including the host. Keep arrivals still. Look for overlapping bodies, riders on the wrong side or level, and anyone on the tracks. Repeat on both sides of Marunouchi and on the Tōzai, Chiyoda and Mita islands. Record how many people actually joined each run.
3. On the divided staircase between B1 and B2, gather near one end. Check that arrivals use the same lane first, then the connected landing. Repeat near the other end. Have a guest walk away and select the host’s name to try the same meeting manually. When someone vacates a spot on the stairs, check that a new guest can use it again.
4. Try the Chiyoda escalator while the host is still on it. If the belt fills, look for the next guest upstairs, clear of the final tread and before the gates. Record whether the host stepped off before the invitation was accepted. Repeat by a Marunouchi door and the B2 underpass above Tōzai to check platform edges and floor separation.
5. With people spread across the landing and stairs, check that later arrivals can stand to either side without crossing a gate or rail. If a guest sees the unavailable notice, make room and check that the guest stays in place until they choose to meet someone. Confirm both options on the notice work, including with a controller.

The search extends up to 3.66 m from the host or each landing reference point. Assigned positions allow at least 60 cm between walker centres and 40 cm to a platform edge. These checks apply at placement. People can move together afterwards, the prepared starting point has no reservation, and reconnecting riders keep their own journey.

The [placement cases](../Assets/Tests/EditMode/OtemachiMeetTests.cs) simulate 15 pending guests and read their serialized welcomes in reverse order. Additional cases check four bearings that exhaust the first landing search, a completely occupied meeting area and a vacancy after a walker’s position expires. The [compatibility cases](../Assets/Tests/EditMode/SteamLobbyTests.cs) check rejection of protocols 18 and 32786. Neither establishes real Steam delivery order or full-room behaviour. Keep live checks open until observed.

**Mixed builds.** Steam [checks the game version as well as the protocol](../Assets/Scripts/SteamRides.cs), so different releases cannot join each other through Steam. The local KCP lab checks the world and protocol. Builds from 0.10.26 to 0.10.29 understand the same meeting point and offset. A 0.10.26 host cannot assign landing positions. A 0.10.27 host searches only around the first landing reference. Guests before 0.10.28 may move onto another walker if the host cannot reserve a place. Builds before 0.10.29 may see different doors open at a terminal. Use matching builds for comparisons.

## Messages after removal or recovery

Mirror can deliver several messages before closing a connection. In 0.10.25, once the client processes a removal or starts recovery, [RideSession](../Assets/Scripts/RideSession.cs) ignores further ride updates from that connection, including chat, voice, positions, seat decisions, roster changes and timetable updates. [AcceptingRideMessages](../Assets/Scripts/SteamRides.cs) requires an online ride with no removal, departure or account loss pending. The client remembers the first Welcome until disconnect so a second Welcome cannot reopen the ride. Messages already shown before removal may remain until cleanup.

1. Use three consenting testers with `-noaudio` in a standard private Steam ride. Have A host and B and C join. With text enabled, check that C sees B move and receives a short test message.
2. While B continues moving and sends another message, have A choose **Manage → Remove** for C and confirm. On C, expect **Connection lost. Continuing offline.** Check that the trip continues, the roster and chat clear, and no one reappears. A and B should stay connected. C should make no automatic retry.
3. In a fresh room, repeat with **Manage → Make host** for B instead of removal. On C, check that the old roster and chat stay cleared during recovery. After rejoining, check for one entry per other rider, a fresh message from B and normal movement. Pairing requires fresh consent.

The two [Edit Mode cases](../Assets/Tests/EditMode/SteamArrivalTests.cs) in `QueuedMessagesCannotChangeARetiredRideBeforeMirrorDisconnects` deliver serialized messages through Mirror’s registered handlers before and after a removal notice or simulated recovery. They check weather, roster size, chat count, cleanup and retry counts. They use no Steam connection or voice data. On Steam, have a developer check whether an old message actually reached `RideSession.Received` after the state change and before disconnect. Record only the order, message type and decision. If that sequence never occurs, leave late delivery unverified even if the trip looks correct.

## Blocking the host during a ride

The host receives positions to resolve seat claims. In 0.10.18, [applying a block](../Assets/Scripts/PassengerPrivacy.cs) brings the membership check forward, even if saving fails. A [Steam relationship update](../Assets/Scripts/SteamRides.cs) for a peer or the host also triggers a check, even before the host appears in the roster. If the host is blocked, the guest returns to solo travel before sending another position. Packets already sent may still arrive.

On a private branch with `-noaudio`, have a moving guest mute the host, confirm the ride continues, then block the host in the game. Repeat using Steam’s own block control. Confirm the guest keeps their trip, leaves the group and makes no automatic return. With a third account, check that blocking another guest leaves the ride connected. Have a developer verify the order of the block, membership check and next position send without recording coordinates. The [offline cases](../Assets/Tests/EditMode/SteamFirstOwnerTests.cs) cannot establish Steam callback timing. Leave that check open until observed live.

## When the original host wins a second election

On a private Steam test branch, use a host and two eligible guests. Transfer the host role, then have the chosen successor leave immediately. Record the lobby owner, who still has a listening socket and whether the third participant can join. Repeat with a stable successor and with an interrupted original host. Keep these results separate from ordinary crash recovery.

If Steam returns ownership before the original server sees the change, that server may still be listening. Its previous handoff cleared the readiness flag. [The next member check](../Assets/Scripts/SteamRides.cs) now restores a missing flag only while the original account still owns the lobby, belongs to it and runs a live server in the online state. The flag must stay down during removal or recovery, after an account change or if the socket closes. Verify a newcomer can connect after the fast return and check for duplicate hosts.

Eight [simulated cases](../Assets/Tests/EditMode/SteamArrivalTests.cs) passed in 0.10.17. They use a local membership directory. Live Steam election, socket timing and a join from a different network remain untested.

## Repeated invitation after a refusal

Fill an invited room and have the rejected friend keep the retry card open. Deliver the same room link again. Also test the reverse order, with an anonymous link first and a named invitation arriving late. The original expiry stays fixed and there should be no second offer. Block the inviter during that retry and immediately repeat the URL. It should stay dismissed for the two-second echo window. A different eligible friend can still invite you. A later anonymous URL cannot identify the original sender. [Regression tests](../Assets/Tests/EditMode/SteamInvitePreviewTests.cs) cover these cases without the live overlay.

## When the old host returns

With three accounts in a private test, interrupt the host’s transport while keeping its lobby membership. Confirm the old host withdraws its own ready flag. Repeat with an ownership change that arrives before the disconnect. Elect the former host again. No client should try the old listener before the new one starts and advertises readiness. Check the removed-account case separately. A departed member should make no lobby write. [The local tests](../Assets/Tests/EditMode/SteamArrivalTests.cs) cover these decisions. Steam callback order and propagation still need testing with real accounts.

## When the next host cannot listen

With three eligible testers in a private room, have the owner leave. Check that one new owner accepts connections and both remaining players can still meet in the same carriage. Repeat with the first successor unable to start its listener. If recovery time remains, it can use the remaining retry. Confirm that removal or lost membership ends recovery and that nobody reconnects to a room they left. The [recovery tests](../Assets/Tests/EditMode/SteamArrivalTests.cs) cover the decisions locally. Steam election and networking still require live accounts.

## Back during an invitation

1. While solo, open **Travel together**, select a route and open **Safety**. Accept a real invitation from a known friend. The offer should replace Safety.
2. Press Back once while the game checks the invitation. Wait for the late reply. Verify there is no connection, no roster entry on the host and no automatic travel.
3. Repeat, cancelling on the visible offer. Check that declining preserves the route and earlier search results. Close Travel together during a pending check and verify it stays closed.
4. Finally join normally. Check that the expected account appears only once and the earlier invitation cannot reopen the previous group.

The [0.10.11 regression tests](../Assets/Tests/EditMode/SteamInvitePreviewTests.cs) exercise the menu and delayed check locally. The Steam overlay and membership still need a live test.

## Names on joining and returning

Check two accounts with different local name filters. Invite a third rider, then have that rider disconnect and return. Check what each recipient sees when the rider first appears and again after the roster refreshes. A recipient must never see the host’s unfiltered copy of the rider’s display name.

In 0.10.10, the [Steam introduction](../Assets/Scripts/SteamRides.cs) carries the connection ID and Steam ID. Each recipient resolves the display name locally. This still shares the account ID for verification. The [Mirror round trip](../Assets/Tests/EditMode/SteamArrivalTests.cs) checks the initial greeting and a new connection ID on return. Real Steam filtering still needs the account test above.

### Changing text filters during a ride

In 0.10.19, a Steam dictionary change or a relationship change for someone on the roster or in the last five chat lines refreshes names after the membership and block checks. The local chat history holds up to five rendered lines, each including a name. The game clears these lines because they used the previous filter. An unsent draft stays in the text box. An explicit unblock refreshes the name while keeping newer messages.

On a private branch with two consenting testers and `-noaudio`, put an innocuous word from one tester’s display name in the other tester’s custom Steam filter. Verify the roster, nameplate and companion panel update without rejoining when Steam delivers the dictionary change. Check the chat history and draft. Repeat by changing whether Steam treats that rider as a friend when friends are exempt. Repeat after the sender leaves while their last message remains in the five-line history. A block must still take precedence. Leave these checks open if Steam does not deliver the relevant event. The [offline cases](../Assets/Tests/EditMode/SteamFirstOwnerTests.cs) simulate both notifications and the local filter. They cannot establish callback timing or dictionary coverage for a particular language.

## A guest arrives during a host change

Use a third test account to start joining while the host leaves or loses the lobby. The late connection must receive no welcome or passenger identity from the old host, even if the cached roster still contains both accounts. The remaining players can try a new invitation from the replacement host once it is online. Check both logs and confirm that the abandoned connection cannot send chat to the room.

[The host](../Assets/Scripts/SteamRides.cs) can introduce its own local connection while starting the ride. A guest needs an online owner with a current membership. The [arrival tests](../Assets/Tests/EditMode/SteamArrivalTests.cs) exercise callback order with a simulated directory. Repeat with live accounts before opening public rides.

## Late Steam replies in 0.9.6

If **Connection timed out** appears on a first join, check that your solo ticket is still active. Ask for a fresh invitation or search again. **Try again** for a full room requires a timely refusal. A late message cannot admit you or open that retry window.

The [lobby checks](../Assets/Scripts/SteamLobbyPolicy.cs) apply a separate deadline to each step. A reply must arrive and be processed **before** its deadline, even if the game resumes with replies queued.

| Step | Time available | Check after the deadline |
| --- | --- | --- |
| Create or join a lobby | 16 seconds per request | No new connection starts. Release any late membership unless the current ride or a fresh attempt still needs it. |
| Search public rides | 22 seconds | A stale list cannot replace the results of a new search. The separate listing refresh before joining still has ten seconds. |
| Wait for the first host | 12 seconds | A late owner cannot start the first connection. A first-time guest cannot become host. |
| Connect to the game host | 28 seconds per attempt | A late welcome or full notice cannot change the outcome. A late disconnect cannot restart a first join. |

For a passenger already admitted, [recovery](../Assets/Scripts/RideRecovery.cs) allows two retries. The first waits two seconds and the second five. Each allows up to twelve more seconds for an eligible host to become ready. If the first retry failed and the directory still lists the same remote host, the second retry spends the first five seconds of that twelve-second window checking for a replacement every quarter second. A ready replacement can take over during those checks. The cutoff stays fixed. A host first seen at or after that cutoff cannot start another connection. If recovery ends, expect **Connection lost. Continuing offline.**

**Check on Steam with sound off.** Use `-noaudio` on both machines. Have a developer verify a delayed reply against the deadline on the waiting machine, then repeat with an on-time reply. Check the host roster for a stranded place, retry the same room and confirm the players can see each other move only after fresh admission. Repeat during a [host change](#test-a-host-departure-during-reconnect). The [lobby tests](../Assets/Tests/EditMode/SteamLobbyTests.cs) and [first-owner tests](../Assets/Tests/EditMode/SteamFirstOwnerTests.cs) simulate boundary times. Leave live callback ordering and membership cleanup unverified until observed on Steam.

## Messages arriving together in 0.9.4

When several updates arrive in one frame, each sender has room for up to three voice packets and two chat lines. A voice slot returns every 19 ms. A chat slot returns every 650 ms and is shared between typed text and quick chat. Excess messages are dropped. Permission, proximity where applicable, mute and block checks still apply to each recipient. There is no replay after unmuting.

The [policy tests](../Assets/Tests/EditMode/RidePrivacyTests.cs) use synthetic timestamps. They exercise irregular delivery without using a microphone or playing sound. Audible quality, device handling and cross-network delivery remain unverified. Keep voice out of advertised features pending separate tests.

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

## Test a host departure during reconnect

In 0.8.0, Steam can still name the previous host after removing them from the member list. An admitted passenger reconnecting at that moment can use the remaining retry to find the new host. There are **two retries per interruption**. A first-time guest waiting for admission can follow one change of host and cannot take over the room.

1. Launch four entitled Steam accounts with `-noaudio` in a standard private ride. Keep D available as an eligible successor and witness throughout. Have host A choose **Manage → Make host** for B while C rides a train. First let everyone reconnect. Only B should have management controls. Check the roster, movement and a fresh relay observation.
2. Start again with A hosting, then transfer to B. Close B’s game abruptly as C starts the first reconnect to B, before C is readmitted. Leave A, C and D in the lobby. If B disappears from the roster while still listed as owner, C should reach **2 / 2** and rejoin the eligible successor or host if elected. Check that all survivors can move, the ticket remains active and only the elected host can manage passengers.
3. In separate runs, remove C before transfer, then try a transfer where C has blocked B. C must never regain access through the retry or connect to a blocked host. Without a usable successor, recovery must end in solo travel. Voice stays off and companion guidance needs fresh consent.

Have a developer confirm the ordering on C in [AssessMembership](../Assets/Scripts/SteamLobbyPolicy.cs) during the first reconnect (`Stage.Connecting`, `Retries == 1`). Record only whether C was still a member, B was still named as owner and B was missing from the roster. If that ordering cannot be confirmed, leave the race unverified. A successful handoff alone does not establish it. The 20 [SteamFirstOwnerTests](../Assets/Tests/EditMode/SteamFirstOwnerTests.cs) passed in `Builds/AutumnTest/Verification/EditMode.xml` using a simulated directory. They cannot establish Steam’s callback timing or route.

### When the dead host still looks ready

Use a fresh four-account private ride. Seat C on a moving train with D nearby. Record the active ticket, seat and camera view. Close host A abruptly without a handoff. Keep B, C and D in the lobby.

1. On C, verify that a first reconnect to A failed. At the first eligible poll of retry two in [ConnectToOwner](../Assets/Scripts/RideRecovery.cs), verify that A is still the owner, present in the roster and advertised as listening. This differs from the missing member above.
2. Observe a ready successor during the five-second hold. C must follow the election without dialing A again. Check that only the new host can manage riders and verify the new relay connection. If C becomes host, verify another survivor’s connection to C.
3. Before moving, verify C’s ticket, seat and camera. Then have D move to another door on the same car and stop. C must see the correct door and stop. Have C stand and walk to D. D must see the seat vacate and C approach. A running clock or a moving train alone also occurs in solo play.

Mark **Blocked** if the required timing did not occur. Mark **Failed** if it occurred and the ride lost synchronization. Record the sequence and a private test reference without account IDs or network addresses. The silent lab command with `--case tokyo-crash --election-delay 10` reproduces a stale directory locally and cannot certify Steam timing.

## Check the Steam account boundary in 0.7.6

The game binds a Steam session to the account and app selected at launch. It rechecks them before processing incoming ride packets, before gameplay input and around Steam callbacks. If Steam reports a changed or missing identity, the game stops the ride and voice, skips the final cloud sync and shows a restart notice. Choose **Quit**, press **Esc** or **Enter**, or use the bottom or right face button on the controller. Relaunch from the intended Steam library. Switching back cannot unlock the old session.

The [offline Mac probe](../Tools/check_profile_notice.py) simulated an account change on ticket 02 in 0.7.6. It checked that the clock was advancing beforehand, then verified that the journey and journal stayed frozen after the original identity returned. All ten notices are in `Builds/DetailTest/Profile`. This test never logs in to Steam.

The 0.7.9 and 0.8.1 repeats used synthetic local identities. The trip and journal stayed frozen after the switch, including when the original ID returned. See `Builds/GripTest/Profile/report.json` for 0.8.1, `Builds/VistaTest/Profile/report.json` for 0.8.3, `Builds/GazeTest/Profile/report.json` for 0.8.4 and `Builds/TailorTest/Profile/report.json` for 0.8.5.

The 0.8.6 comparison is in `Builds/MitaTest/Profile/report.json`. For 0.8.7, check `Builds/ThresholdTest/Profile/report.json` once generated and inspect the restart notice in all ten languages. To repeat the check, use a fresh output directory with `python3 -B Tools/check_profile_notice.py --captures Builds/ProfileRetest-087`.

Detection depends on the identity reported by the local Steam client. If the client still reports the original account, the game cannot detect a switch. Progress already saved locally stays with the original profile. Unsaved trip activity may be lost. Reopen the original account to check pending cloud progress. Launches without Steam, including the offline demo, have no Steam identity to monitor.

1. With `-noaudio`, test a short network interruption while keeping the same Steam account signed in. The restart notice should stay hidden while Steam still reports the original identity. Ordinary ride recovery or a return to solo travel can occur.
2. If the Steam client permits an account change with the game running, try it while hosting, as a guest and while a private invitation is pending. Confirm that the former account's messages, privacy controls and journal are inaccessible and that the remote rider loses the connection. Steam may close the game itself. Record that separately from seeing the in-game notice.
3. Relaunch each account and check its own blocks, chat preference, stamps and journal. Voice should start off. [SteamLobbyTests](../Assets/Tests/EditMode/SteamLobbyTests.cs) and [TransportLifecycleTests](../Assets/Tests/EditMode/TransportLifecycleTests.cs) simulate identity changes and packet delivery. [RoomNoticeTests](../Assets/Tests/PlayMode/RoomNoticeTests.cs) checks that an active offline test trip stays frozen after a simulated switch. Live Steam accounts are still needed to verify client shutdown, remote disconnection and cloud isolation.

## Diagnose unavailable rides

The game sets Steam's ICE candidate policy to **Disable** for this game process and reads back the 32-bit zero before opening a Steam group socket. This prevents direct ICE address exchange. It leaves Steam Datagram Relay available. The SDK setting uses [Steam networking configuration](https://partner.steamgames.com/doc/api/ISteamNetworkingUtils#SetConfigValue) and [Valve's ICE constants](https://github.com/ValveSoftware/GameNetworkingSockets/blob/master/include/steam/steamnetworkingtypes.h). The setting alone cannot confirm the route Steam actually selected.

If **Ride unavailable or full** appears, check for **Could not disable and verify Steam ICE** in the same launch. That warning means the privacy check failed. The game refuses the Steam ride before opening a socket. Verify the packaged Steamworks library, Steam client login and matching application build. Preserve the privacy setting and report persistent failures. Without the warning, check capacity, the invite, host availability and version compatibility. After an unsuccessful handoff, verify that the current trip continues solo.

## When the passenger list changes

Each visible row remembers the rider and available actions that were on screen. If someone disconnects during a click, the replacement does not inherit it. A change in line, stop, direction or boarding status cancels the pending meeting action. Moving along the same platform or changing position in the carriage leaves it valid. The [roster guard](../Assets/Scripts/GroupManagement.cs) uses the current visit, including when the same account returns.

In a consenting private test, host with two guests and hold the mouse down on the first guest’s **Block** button. Have that guest leave. Release the mouse over the remaining rider in that row. Their moderation state should stay unchanged. Redraw the roster and repeat a deliberate click. Check controller navigation, page changes, a returning guest and an expired meeting location. [Automated cases](../Assets/Tests/EditMode/GroupActionTests.cs) cover the row decisions. The actual mouse and controller sequence still needs a live check.

## Check capacity before joining an invited ride

Use separate entitled accounts on a private Steam branch with `-noaudio`. Run the standard 16-person mode. Start a solo transfer ticket and note its step. Repeat in Tokyo and Shiosai. A developer should observe the refreshed limit and count in [CheckInvitation](../Assets/Scripts/SteamRides.cs) and whether the guest calls `JoinLobby`. Do not record lobby or passenger IDs.

1. **Wrong limit.** Use an authorized test host that can change its own private lobby limit. Invite the solo guest, then change the limit to 15 before the guest accepts in the game. Keep a free place and leave the app, build and route unchanged. Confirm the guest actually receives the changed limit. Expect **Use the same game, version and play mode.** The guest should never call `JoinLobby`, appear on the host’s roster or see a full-room retry. Check the solo ticket is intact. A different build or play mode tests a different rule.
2. **Compatible but full.** Use the normal 16-place host. Invite the solo guest before the last place fills. Fill it, then accept in the game. A compatible 16/16 allows Steam to attempt admission. An explicit full-room refusal should show **This ride is full** and **Try again** for 90 seconds. Free a place and verify the same guest can retry. In a separate trial change the limit before retrying and check that the guest stops before another join.
3. **Already in a group.** Repeat from an active group. A known full destination should leave the original group connected without attempting admission. If the first refresh gives no count, follow the [group switch checks](#switching-groups-in-084).

For solo invitations, [the capacity check](../Assets/Scripts/SteamLobbyPolicy.cs) rejects a known wrong limit or more passengers than the mode supports. Unknown pre-join counts can still lead to an admission attempt. Membership and capacity are checked again after entry. If Steam does not return the intended data or a test host cannot vary the limit, leave that case unverified. [Local policy tests](../Assets/Tests/EditMode/SteamLobbyTests.cs) cannot establish the order of Steam callbacks.

## Switching groups in 0.8.4

Steam allows a passenger to hold only one regular lobby membership. A zero member count can mean the client has no data. [Valve on lobby types](https://partner.steamgames.com/doc/api/ISteamMatchmaking#ELobbyType) and [member counts](https://partner.steamgames.com/doc/api/ISteamMatchmaking#GetNumLobbyMembers)

After you accept an invitation in the game, your group stays connected while the destination is checked. If Steam confirms the route and build but reports zero members and no conflicting limit, the game [requests fresh details](../Assets/Scripts/SteamLobbyPolicy.cs) after half a second. If the count is still missing, it tries once more after another second. Both checks fit within the original ten seconds. A solo traveller accepting a first invitation, including a guest joining the private pair, skips these extra checks. Private groups still publish no passenger counts.

Use three entitled accounts with `-noaudio`. A hosts a ride with B. C hosts a separate private ride and invites B. Repeat with the pair launch option on all three machines. Have a developer observe the target lobby responses in [CheckInvitation](../Assets/Scripts/SteamRides.cs) without recording identifiers.

1. Leave the offer open, then decline. B should remain with A. Repeat and cancel during **Connecting**. A late response must leave B in the original group.
2. Accept while the count shows **?**. If a fresh response confirms the same game, build, route, expected limit and a free place, B can switch to C. Check B actually joins and can move. A vacancy is never reserved.
3. If all three responses report zero, expect **Ride unavailable or full**. A full destination should show **This ride is full**. If Steam stops responding, the check can time out. In each case B should still be travelling with A. If B chooses to leave A independently, C can send a fresh invitation for an ordinary solo admission.

The [automated tests](../Assets/Tests/EditMode/SteamLobbyTests.cs) simulate missing counts and late replies. A question mark in the preview says nothing about the next response. Record the delayed-count case as unverified unless you see the sequence after acceptance.

## Check invitation input in 0.8.7

The controller can register a press before Steam delivers an invitation in the same frame. In **Travel together**, part of **Find public ride** occupies the same screen area as **Accept invitation**. The [input check](../Assets/Scripts/SteamLobbyPolicy.cs) requires the game to display the current offer before a press can accept or decline it. A change of room, sender, route, group switch warning or confirmation state requires a fresh display. Closing the card also clears pending input before the underlying controls can respond.

Use two entitled accounts with `-noaudio`. Keep the receiving player outside a group for the first check and use the standard Playtest.

1. Move the controller pointer over the lower half of **Find public ride**. Press **A** as the invitation appears. If the press preceded the first display of the card, the game must wait for a fresh choice. Confirm that a deliberate press on the displayed **Accept invitation** still starts the normal destination check.
2. Hold the mouse button over the same area while the card appears. Release over **Accept invitation**. No acceptance should occur. Repeat during a [late sender update](#late-invitation-details-in-085) if Steam delivers one.
3. Let an invitation expire while holding a click on **Accept invitation**. Releasing over the underlying menu must neither start a search nor host a ride. Repeat while already in a group and check that the player stays with the original passengers.

The [Edit Mode tests](../Assets/Tests/EditMode/SteamInvitePreviewTests.cs) simulate the overlapping button areas with the game’s controller cursor, a held click, a replacement card and a missing repaint. They cannot establish live callback timing. Record the order of display and input only. Leave attempts with uncertain ordering unverified.

## Late invitation details in 0.8.5

A launch link can identify a room without saying who invited you. If Steam later names a friend for the same room, the game checks that person against Steam and in-game blocks. This works while an offer is on screen, while joining and during a full-room retry. The first known sender stays attached. A late name cannot accept an invitation, extend its deadline or change a public search result.

Use three entitled accounts in standard mode with `-noaudio`. A hosts a private ride and B joins. Have B invite C. This separates a block on the sender from a block on the host.

1. C accepts in Steam but leaves the in-game offer open. Confirm the card names B. C blocks B through Steam. When the game observes that block, the card should close without a click. Check that C's trip survives and A sees no new member. Unblocking B should leave the old offer closed.
2. Repeat with C already hosting a separate ride. If a block arrives during **Connecting**, before the destination check succeeds, C should keep the original group. If Steam has already started joining the new room, C may briefly appear on that roster. Record when the block became visible to the game.
3. Try both a cold launch and an invitation during play. Have a developer check whether [the invitation handler](../Assets/Scripts/SteamRides.cs) receives a senderless offer and a matching named callback, and in which order. Record only the order and stage. If the blocked callback arrives first, an immediate anonymous repeat of that room should stay hidden. A separate invitation from A should still work.

The game ignores a senderless repeat of each recently blocked room for two seconds. With two blocked senders in different rooms, try both invitations in quick succession and then both anonymous repeats in reverse order. Neither repeat should open an offer. A named invitation from an eligible friend should still work. The game remembers 16 room IDs without sender names. On overflow it holds anonymous links until the evicted entry would have expired. A link alone cannot establish who sent it. Different friends can invite you to the same room, so a matching room alone cannot prove both notifications came from the same person. The [offline tests](../Assets/Tests/EditMode/SteamInvitePreviewTests.cs) simulate both orders. If Steam sends only one notification, leave the ordering check unverified.

## Block a sender during admission in 0.10.20

Repeat the three-account check with `-noaudio`. Have C accept in the game, then block B before C receives the host’s welcome. If the game sees the block in time, C should keep the solo ticket. A full-room response should leave no retry for that sender. For two seconds after rejection, a senderless repeat of that room should stay hidden. A fresh named invitation from A remains eligible. This guard ends after two seconds because a later link alone cannot identify the sender. Record which stage saw the block and whether Steam actually delivered a repeat. The [admission tests](../Assets/Tests/EditMode/SteamFirstOwnerTests.cs) simulate the final check before switching trips.

## Check a blocked invitation after a full-room refusal

During the [17-account capacity trial](SteamReadiness.md#launch-invites-and-full-rooms), use a standard private room and launch through Steam with `-noaudio`. Have a guest other than the host invite a solo passenger through the overlay. Fill the last place before the passenger accepts in the game.

1. After the full-room notice, block the inviter in Steam. Keep the host unchanged. Once Steam reports the block, expect **Try again** to disappear and **Ride unavailable or full** to appear without another click. Free one place within the original 90 seconds. The passenger should keep their solo ticket and never appear in the room.
2. Unblock the inviter. The old offer should stay closed. Repeat with a fresh invitation and no block. After a vacancy, the same passenger should be able to retry and join.

The game holds a known sender in memory during admission and the retry window. It rechecks blocks before requesting a retry and before joining. A launch link without an identified sender cannot support a sender check. Host and membership checks still apply. The [offline tests](../Assets/Tests/EditMode/SteamLobbyTests.cs) simulate a changed block list. They cannot verify when Steam reports that change.

## Check public ride selection in 0.7.9

Selecting a public ride or retrying a full public room now asks [Steam to refresh the lobby details](https://partner.steamgames.com/doc/api/ISteamMatchmaking#RequestLobbyData) before joining. The game waits up to ten seconds for the selected lobby and checks the game, build, route, member limit and available space. This keeps an outdated result from sending the passenger into a known incompatible group. Steam [reveals the owner only after joining](https://partner.steamgames.com/doc/api/ISteamMatchmaking#GetLobbyOwner). The refresh cannot verify the host's identity or reserve a place. The game checks membership, host eligibility and compatibility again during admission.

1. On two Steam accounts with `-noaudio`, host a public Tokyo ride and find it from the other account during a solo transfer ticket. Leave the results open, close the host's room, then select the old result. Check that the solo ticket survives and the player can search again. Repeat for Shiosai.
2. Cancel during **Connecting** and verify that a late update cannot pull the passenger into the room. Search again and confirm a fresh selection works.
3. With enough testers, fill the last place after the list appears. Check that the waiting passenger sees the full-room notice. Free one place and choose **Try again** within 90 seconds. Confirm admission and that the original passengers stay connected.

[SteamLobbyTests](../Assets/Tests/EditMode/SteamLobbyTests.cs) simulate changed and missing metadata, callbacks for another room or passenger, cancellation, timeouts and retries. Live accounts are needed to confirm the Steam client supplies the room details before admission.

## Public ride counts in 0.8.3

Steam can return zero members to a passenger who has yet to join. Previously, this could hide a public ride from search. The public host now shares the number of occupied lobby places, including the host, in the `nsj-riders` lobby field. It contains no names or account details. Private rides and the two-person sample do not publish this field.

When Steam returns zero, [public search](../Assets/Scripts/SteamRides.cs) can use an advertised count from 1 to 16. Selecting a result still requires a fresh lobby response, a matching game, build and route, and a Steam limit of 16. If neither count is usable, the result stays unavailable. A count can lag when someone joins or leaves. It cannot reserve a place or admit a passenger. The game checks the actual Steam roster after entry.

Invitations ignore the advertised count. A question mark means Steam has yet to supply a count. When switching from an active group, the game keeps the original group connected if Steam cannot confirm space in the destination.

To check on Steam, use three entitled accounts with `-noaudio`. Host a standard public ride, let one guest join and have the third passenger search again. Expect **2/16** after the update arrives. Have the host leave, wait for the remaining guest to take over and search again for **1/16**. Join from the third account and verify the same route. Repeat with a private room and confirm it stays out of search. The [local tests](../Assets/Tests/EditMode/SteamLobbyTests.cs) simulate missing counts, failed updates and a host change. A successful search alone cannot establish which count Steam supplied.

## When nearby voice pauses in 0.7.4

Nearby voice is off by default. Both passengers must opt in. You can speak with other nearby passengers whether or not you’re paired as companions. **Release V to stop sending speech to the host.** The host receives compressed voice and can inspect that traffic. Proximity limits who receives forwarded speech. It cannot guarantee a private conversation.

The [host](../Assets/Scripts/RideSession.cs) checks consent, filters, proximity and both passengers’ latest accepted positions for every voice packet. If either position is **1.5 seconds old**, forwarding between those two passengers stops. The clock starts when the host receives each position. Speech and chat cannot refresh it. Other eligible passengers can keep talking.

The [listener’s game](../Assets/Scripts/Social.cs) also checks the speaker’s position against its own local clock and the listener’s current location. It discards queued speech when the position expires, the speaker disappears or the two move out of range. You may still see an avatar for **up to four seconds** after its last position update. Once positions are fresh and the pair are back within range, new speech can play with the existing permissions. A disconnect or host change requires a fresh opt-in.

In [Tokyo stations](../Assets/Scripts/Tokyo/GroupRide.cs), a vertical gap of **three metres or more** also stops delivery. This keeps the B2 passage at Ōtemachi separate from the Tōzai platform and trains on B3. Two walkers on the same long open transfer stairway at Tokyo Station or Shinjuku can still talk within the usual 12-metre range. The height check leaves companion directions intact. It does not simulate sound through individual doors or walls.

## Check nearby voice separately

Only run the following checks on authorized audio hardware with consenting participants. The silent launch above must never open a microphone or play voice. Use a separate, audio-enabled session for this trial.

1. Begin on the same platform within a few metres. **Travel together → Chat & privacy → Nearby voice chat** starts off. With only one person opted in, verify no speech is delivered. Enable it for both.
2. Release **V** in the ride, then press and hold it to talk. Release it to stop. Repeat rapidly. No audio captured after release should be forwarded into the next press. [Steam may briefly continue capture after StopVoiceRecording](https://partner.steamgames.com/doc/api/ISteamUser#StopVoiceRecording).
3. While speaking, open a menu, open the Steam overlay, switch applications and disable voice in separate trials. Return with **V** still down. Recording must stay off until the passenger releases the key and makes a fresh press during the ride.
4. Walk out of range while speaking, then approach again. At **12 metres or more**, speech should stop. When you return, listen for new speech and check that the previous phrase does not replay. Repeat in both directions. Try the same carriage coordinates on different departures.
5. At Ōtemachi, leave one passenger in the B2 passage and walk the other down to the Tōzai platform directly below. Verify that neither hears the other, even with fresh companion directions. Move both to the same platform and check that new speech gets through. Repeat with one on B2 and the other aboard a stopped Tōzai train.
6. Mute one passenger and check that you no longer hear them. Block should stop communication both ways and hide the blocked passenger locally. Repeat after a disconnect and a host transfer. Confirm voice requires fresh opt-in after reconnecting.

### What the silent tests cover

[RideVoiceRangeTests](../Assets/Tests/EditMode/RideVoiceRangeTests.cs) use synthetic position times to isolate a stalled speaker or listener while other packets still arrive. They check the exact cutoff, fresh updates, an unaffected third passenger, mute, block and consent after rejoining. The Tokyo and Shiosai cases exercise the same distance check used for incoming and queued speech. Station cases check both directions across floors at Ōtemachi and Ochanomizu and along the open stairways at Tokyo Station and Shinjuku. A full network outage alone cannot verify the time cutoff because it also stops voice packets.

[RideVoiceCaptureTests](../Assets/Tests/EditMode/RideVoiceCaptureTests.cs) simulate push-to-talk input. [SteamRelayPolicyTests](../Assets/Tests/EditMode/SteamRelayPolicyTests.cs) check connection policy. These tests neither open a microphone nor exercise the audio mixer. Verify focus changes, microphone capture and playback separately on authorized devices with live Steam accounts.
