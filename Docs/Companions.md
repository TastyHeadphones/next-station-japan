# Find your travel companion

Two people can agree to see each other’s direction and distance during a group ride. This works on Tokyo and Shiosai. You can be on different tickets, share the host’s route or explore without a ticket.

![Looking down the Tokyo platform toward a companion in a yellow jacket](TravelCompanion.jpg)

## Standing with a guide

Sit beside a companion, open the pocket guide and stand up while the guide is still open. Check the other player’s screen. The paper folds away, the seat becomes available and the reader rises into the aisle. In 0.10.9 the previous reading pose could suppress the whole rise.

The [motion tests](../Assets/Tests/EditMode/PassengerMapNetworkTests.cs) sample 73 frames, including a delayed copy of the old reading pose. The old packet cannot reopen the guide. A stale connection, a walking correction or a change of view must not replay a rise the other rider missed. Repeat this with separate Steam accounts in both hosting directions.

## A seat for two

Open [the nine pairs of pictures](Footing/index.html) in a local browser and choose **Both**. Use the arrows to move between stages. The views come from two clients running on one Mac, with different cameras, languages and capture times. The local copy in `Builds/FootingTest/Review.html` opens the original PNGs.

| Aki · host | Ren · guest |
| --- | --- |
| ![Ren waves from across the platform](Footing/hello-host.webp) | ![Aki waves beside the columns at Tokyo](Footing/hello-guest.webp) |
| ![Ren stands by the seat](Footing/bench-near-host.webp) | ![An arrow points to the space beside Aki](Footing/bench-near-guest.webp) |
| ![Aki waves for the photograph](Footing/portrait-host.webp) | ![Ren turns away for a moment](Footing/portrait-guest.webp) |

* **Hello.** Accept an invitation to share direction and distance. Greet the other player. At Tokyo the two names are four metres apart.
* **Ticket.** Ren changes to ticket 11. Aki chooses whether to keep ticket 02 or join Ren at Suidōbashi. An expired confirmation requires a new review.
* **Doors.** Each rider boards. Watch the [other passenger’s stride](Passengers.md#walking-on-a-moving-train) after the train departs.
* **Beside.** Aki sits first. Ren finds the marker by the blue cushion and can sit down or continue along the aisle. Each camera can save a separate photograph with both stamps.

The [outage test](../Tools/check_ticket_expiry.py) in 0.10.9 verified 67 screenshots from the lab and two prints from the in-game camera roll. Only the screenshots pass through the graphics queue. Saving them now runs in the background. The trial waits for every save and checks filenames, image sizes and hashes. A missed frame, a failed write or more than twelve outstanding requests fails the trial.

## When a ticket offer goes stale

If a companion’s position stops updating during review, keep your own ticket. Wait until the rider is back at the first platform, reopen the offer and check the route before accepting. A fresh position alone cannot restore an expired confirmation.

The [rendered test](../Tools/check_ticket_expiry.py) drops packets in both directions while the host reads ticket 11. It checks that the old preview cannot start the journey, then requires a new position, a fresh review and a single acceptance. The rest of the test boards the pair and checks both seats and the shared picture. Run this separately from other graphics tests with the temporary companion player. Keep the report outside the app.

```sh
python3 -B Tools/check_ticket_expiry.py --exe "$companion_player" --port 34548 --report Builds/ExpiryTrial.json
```

## If privacy settings cannot be saved

Blocking another player or switching off chat applies to the current session immediately. If storage fails, the game warns you to check your settings before the next ride. An unsuccessful attempt to unblock someone or turn chat back on leaves the restriction in place for this session. The [storage tests](../Assets/Tests/EditMode/RidePrivacyTests.cs) simulate refused writes and failures during saving. A storage failure can prevent preferences from surviving a restart.

## Blocking the person who invited you

A friend can invite you into a group hosted by someone else. If you block the friend while joining, the game checks again just before it replaces your solo trip. A late invitation fails even if the host is still allowed. The current ticket, position and clock stay with you. The client will not automatically call the blocked friend back.

The [local admission tests](../Assets/Tests/EditMode/SteamFirstOwnerTests.cs) simulate a change between the invite and the first welcome. The Steam test needs three accounts. Have a guest invite the third account, then block the guest on the third account before joining finishes. Confirm that the third account remains on its solo journey and that the host and original guest stay connected. Repeat with a normal invitation to check admission.

## Sitting in a narrow place

On a Tokyo train the game tries to sit you 64 cm from your companion. If both places are blocked it checks 58 cm and then 55 cm on either side. To accept a suggestion, stand near the highlighted part of the bench and sit. If someone takes it, the game checks again. Your companion stays seated. A stale or hidden companion gives no suggestion.

The [placement tests](../Assets/Tests/EditMode/CompanionBenchTests.cs) cover both ends of the bench beside a regular passenger. The [group test](../Assets/Tests/EditMode/CompanionSignalTests.cs) adds a third and fourth rider. Door clearance, host acceptance and the reach limit still apply. The local hint does not reserve a place.

## Two friends joining at once

In **0.10.27**, use protocol 19 for ordinary groups and 32787 for the private pair test. On foot at Ōtemachi, the host reserves a different position for each arriving guest where space allows. A guest checks the approach on the same floor, flight or platform before stepping into the group. See [meeting on foot](Voice.md#arriving-on-foot-at-otemachi). Once the flight fills, meeting on foot can use the connected landing. Guests on the Chiyoda escalator meet uphill. When both places fill the group may still have to move apart.

**0.10.11 uses protocol 18.** Use matching builds for everyone. The host now assigns each new arrival a standing position on a Tokyo train before sending the welcome. It considers the positions of existing passengers and pending arrivals, first in the host’s car, then in a nearby car if necessary. A small position number travels in the welcome. New arrivals do not receive a list of other riders’ positions in that message.

A provisional position is replaced by the first accepted movement report. A disconnect, stopped session or admission timeout releases the hold. A station change during the wait does not immediately free the spot. The system does not move existing passengers or claim their seats. People can still walk through each other afterwards.

The [four-player Mac rehearsal](../Assets/Tests/NetworkLab/NetworkJourney.cs) sent two guests to a seated host on the same moving train at once. Each reported the other in the expected place, 0.88 m away. They stood 1.94 m and 1.62 m from the host. The original guest used **Meet** again and stood 0.62 m from the nearest visitor. Each saw the host centred. Both new guests continued offline after removal. The original two continued to Tokyo.

See [the admission tests](../Assets/Tests/EditMode/WelcomeSpotTests.cs), the [position check](../Tools/check_journey.py) and `Builds/WeightShiftTest/Verification/Journey.json`. A local loopback test still needs confirmation on separate Steam accounts under real network conditions.

## Meeting on a moving train

In **0.10.3**, join a friend who has already boarded, or choose **Meet** from the roster. You arrive standing in a doorway area in their car, looking towards them even if they are seated. Their seat stays theirs. The game prefers a view from about 1.7 metres away. A roster meeting also checks recent positions of other passengers. In that version simultaneous arrivals could select the same spot. The following build changed the welcome.

The [three-player test](../Assets/Tests/NetworkLab/NetworkJourney.cs) caught a real error. The arriving train’s old offset placed the host’s body about 61 metres from their seat on the guest’s screen. Synchronizing a ride now clears that offset. The repeat trip on one Mac placed the late visitor 1.62 metres from the seated host and the other guest 1.94 metres away, with 0.88 metres between visitors. Both saw the host in the centre of the screen. The host then removed the late visitor and the pair continued to Tokyo.

See `Builds/TransferTest/Verification/Journey.json`, the [carriage tests](../Assets/Tests/EditMode/AboardMeetTests.cs) and the [report checks](../Tools/check_meetings_test.py). This was local network play. Live Steam joins still need separate accounts and networks.

## Meeting on the landing

At a regular platform, a new arrival or a player choosing **Meet** now tries to join their friend on the same floor and track side. A safe walkable route of about a metre must separate them. On a staircase the new rider stands on the same flight. The arrival side still matters after a terminal train turns around.

In [the 0.10.2 local ride](../Assets/Tests/NetworkLab/NetworkJourney.cs), the host waited on the upper landing at 淡路町 Awajichō. Both the welcome and a second meeting from the roster put the guest one metre away, four metres above the platform. This was a three-player Mac test including a late join. See `Builds/MorningRideTest/Verification/Journey.json` and [the tests for obstructions and arrivals](../Assets/Tests/EditMode/PlatformMeetTests.cs).

Local network tests using `-nsj-host` and `-nsj-client` now give each process a temporary profile. Reconnecting or returning to solo retains it until the player exits. Progress, preferences and up to 32 MiB of postcards stay in memory. Regular solo saves are unchanged. Anything already mixed into an earlier guest save stays there. The [profile checks](../Assets/Tests/EditMode/RidePreferencesTests.cs) cover the host, fifteen guests and a refused passenger.

## Return a greeting

On the Chūō–Sōbu Local at Suidōbashi, sit together and use **Quick chat → Thank you**. Watch the bow finish before replying. The two pictures below show different moments in the same conversation.

| The guest watches the host bow | The host sees the reply |
| --- | --- |
| ![The host in red inclines their head](Hands/bench-thanks-guest.jpg) | ![The guest in yellow bows in return](Hands/bench-thanks-host.jpg) |

The [0.10.1 rehearsal](../Assets/Tests/NetworkLab/CompanionLab.cs) measures the sender’s echo and the recipient’s animation separately. Each player must receive a fresh translated line, see the other rider move and return to rest. They still greet each other simultaneously while standing. For the seated exchange the host goes first. The second bow starts after both players have seen the first one finish.

One 0.10.0 run failed a check that combined both gestures in a single frame. Its log cannot tell which condition failed. The new [checker](../Tools/check_journey.py) records frames, gesture strength and peer pose age so a repeat can be investigated. This changes how the test observes the game. It leaves the actual chat protocol and player timing alone. See `Builds/PlatformLightTest/Verification/Bench.json` on the development Mac.

## Waving at Akasaka-mitsuke

Meet on the [lower island at 赤坂見附](Akasaka.md) in the full build. One passenger boards the red Marunouchi train on track 4. The other walks across to the gold Ginza side on track 3. Face each other and wave. When the doors close, follow the other passenger through the glass.

| From the carriage | From the island |
| --- | --- |
| ![Red jacket waving from across the island](Sleeves/M-wave-host.jpg) | ![Blue jacket waving from the open train door](Sleeves/M-wave-guest.jpg) |
| ![Look through the right door pane for the red jacket](Sleeves/M-moving-host.jpg) | ![Blue jacket behind the closed door on the right](Sleeves/M-moving-guest.jpg) |

In the [0.10.0 rehearsal](../Assets/Tests/NetworkLab/AkasakaJourney.cs) both players crossed the upper island, used the stairs and boarded the same train downstairs. The guest stepped back out to wave. At 36 seconds after arrival, the host measured 2.681 m of travel and the guest measured 2.691 m. Their samples were seven milliseconds apart. A commuter is standing at the door in the carriage view. Look just to his right. Neither player saw the other reappear on the next service.

The [through-stop test](../Assets/Tests/EditMode/GroupArrivalTests.cs) now compares each direction on approach, at arrival and after departure. The rendering uses the same timetable position for the train and the person on board. Read the local report in `Builds/ShoulderTest/Verification/Akasaka.json`. These are two instances on one Mac with simulated passengers. Live invitations and real network conditions still need separate machines.

## Across the island at Ōchanomizu

Use a shared session and go to **御茶ノ水 Ōchanomizu** together. Wait on the same island, with one player on the Chūō–Sōbu Local side and the other on the Chūō Rapid side. Face each other, then have one board. The observer can change sides on foot while the passenger crosses the doorway. Follow the train as it leaves, then repeat with the other player boarding.

The cars and riders use [the same timetable and track placement](../Assets/Scripts/Tokyo/KandaScene.cs). The two services use opposite axes. The boarding motion stays in the rider’s coordinates as the observer changes tracks. A local passenger looking back toward the station sees a companion remain on the platform as the train climbs and turns. A rider on an absent train must never appear on a different departure. This is a rendering change. Voice eligibility, blocking and the network message format are unchanged.

### From the platform and from the train

The 0.9.9 [two-player rehearsal](../Assets/Tests/NetworkLab/RiverJourney.cs) continues the walk through both doorways. The host boards and leaves the yellow local. The guest boards the orange rapid and rides away. Compare the two views in [A wave across the platform](IslandWatch/index.html#JC-moving) from a local checkout.

| From the platform | From inside the rapid |
| --- | --- |
| ![The guest in the open door](IslandWatch/JC-inside-host.jpg) | ![The host on the far side of the island](IslandWatch/JC-inside-guest.jpg) |
| ![The rider visible through the door as the train moves](IslandWatch/JC-moving-host.jpg) | ![The waiting host through the glass](IslandWatch/JC-moving-guest.jpg) |

Previously the platform used a different acceleration curve. Five seconds after the doors closed, the platform observer saw 11.88 m of movement and the rider saw about 1.92 m. Both views now use the same departure and braking calculations. The [13 placement tests](../Assets/Tests/EditMode/KandaPresenceTests.cs) include the local and rapid in both directions. The rehearsal checks the intermediate crossing as well as the endpoints. It also checks that a later train arriving at the same platform does not carry the departed avatar.

The 0.9.9 Mac report at `Builds/IslandWatchTest/Verification/River.json` recorded **1.924 m** for the host and **1.922 m** for the guest at slightly different sample times. Each camera shows the other player through the glass. Repeat on independent Steam connections before claiming online reliability.

## Quick chat gestures

Face a friend on a group ride. With text chat enabled, press **Q** or the right bumper to open [Quick chat](Courtesy/quick-host.jpg). Select **1** for Hello, **7** for Thank you or **8** for Goodbye. The smaller label shows which gesture is available. Press **Tab** for a view of your own rider. You can still wave separately with **G**.

| Standing at Tokyo | Sitting at Suidōbashi |
| --- | --- |
| ![The guest sees a bow at Tokyo](Courtesy/thanks-guest.jpg) | ![Two passengers bow on the same bench](Courtesy/bench-thanks-host.jpg) |

Each game animates the [accepted message](../Assets/Scripts/Signals.cs), including the sender’s copy. This uses the existing quick chat numbers and sends no extra pose or location. A wave accompanies Hello and Goodbye. Thank you adds a short bow or a nod while walking. Reducing motion reduces the bow. Turning motion off keeps the words. Reading the map or waving manually takes precedence. A seat or destination change ends the gesture.

The receiver needs a visible passenger with a pose less than 0.35 seconds old. Blocking, muting or losing sight of the passenger clears the gesture. It cannot replay when that passenger reappears. [Tests](../Assets/Tests/EditMode/SignalGestureTests.cs) cover gesture timing and pose changes.

In 0.9.7, the [two-player bench checks](#sitting-together-in-073) also exchange Hello and Thank you on ticket 02. The host mutes the guest before Goodbye and checks for both unwanted text and movement. The riders then rejoin on ticket 11, sit, thank each other, take a photo and stand. On the development Mac, see `Builds/CourtesyTest/Bench/` for 69 views, including the ten quick chat translations. [Compare both screens](Courtesy/index.html) in a local browser. These runs used two processes on one computer. Repeat with separate Steam accounts and networks before promising online play.

## Wait at the destination in 0.9.6

Try **ticket 02** together. Start at Tokyo, change at Ōtemachi and ride the same Chiyoda train to **日比谷 Hibiya**. [Pair up](#find-each-other) before the final stop. Each person needs their own active ticket. The train leaves on schedule.

1. **First person off** — Step clear of the door and wait on the platform. **Companion aboard** means your friend is still on that train. Stay out of the way of boarding passengers.
2. **Still on board** — Look for **Companion on platform**. Stand up if seated, approach an open door and use **E** or **A** to get off. Each passenger earns their own ticket stamp by finishing the journey.
3. **Both outside** — Look for **Both on the platform** or **Arrival photo** below your companion’s name. Face your friend and take an [optional postcard](Postcards.md#arrival-photo) with **C** or a click of the left stick. Skip the picture and keep walking if you prefer.

The [arrival check](../Assets/Scripts/CompanionDeparture.cs) uses the position updates already shared during the ride. Each screen must see its partner leave the same final train on the same ticket. The photo opportunity lasts up to **45 seconds from seeing that exit**. The two screens can differ if an update is delayed or missed. Meeting someone who took a later train, restarting the ticket or pairing again does not recreate the moment. Neither the prompt nor the picture is required for a stamp.

![Aki sees the arrival camera shortcut while Ren steps out of the rapid at Kanda](Portraits/stamp-host.jpg)

In this two-player test of ticket 11, the host got off first at Kanda. Ren saw the reminder to get off before leaving the train. The host’s camera shortcut appeared as Ren moved across the threshold. [Compare the resulting prints](Postcards.md#arrival-photo).

## Keep ticket 02

Suppose you’re on the Marunouchi platform at Ōtemachi with ticket 02 to Hibiya. You select Ren at Tokyo in **Travel together**. Ren switches to another journey before you confirm the move.

| When you select Ren | After Ren changes stations |
| --- | --- |
| ![Ren is at Tokyo. Moving would end the ticket.](MeetingBefore.jpg) | ![Ren is now at Ōtemachi. Aki can keep ticket 02 to Hibiya.](MeetingKept.jpg) |

Choose **Keep ticket 02** to continue your own trip. To see the new offer, select Ren again. [Japanese version](MeetingKeptJA.jpg) · On the development Mac, open `Builds/RendezvousTest/Review.html#moved` and switch the second screen between ten languages.

Ordinary footsteps on the same platform leave the offer open. A change of station, service, direction, train or boarding state, or a break in the position updates, can invalidate the offer. Even a visible train might be too early to join. The game checks whether it can put you there before giving up your ticket. A passenger who leaves and rejoins needs a new selection.

## Sit beside a friend in 0.9.2

Join the same Tokyo ride and pair up. Board the same carriage. One of you should take a seat with an open place to one side. The other can walk over, face the empty cushion and use **E** or controller **A** when the prompt appears. On the bench, use **Tab** or **Y** to switch from your own view to the camera facing both passengers. Press **C** to save a print. Each player can stand up independently.

[Follow the two riders](Seatmates/index.html) by opening the gallery from your local checkout. The left screen belongs to Aki in red, the right to Ren in yellow. [Find the empty seat](Seatmates/bench-near-guest.jpg) · [Sit down](Seatmates/bench-joined-guest.jpg) · [Take a postcard](Seatmates/portrait-host.jpg)

![Two riders in the shared view on the yellow local at Suidōbashi](Seatmates/bench-seated-host.jpg)

**Check a changed invitation.** In the companion panel, hold the mouse button over a rider or an invitation. If that passenger leaves or the invitation changes before you release, check the new card and choose again. The game checks the passenger, page and offer that were on screen. A replacement rider with the same connection number cannot inherit that click. Keyboard and controller choices also wait for the new card to appear.

**Check the movement.** Turn on **Settings → Graphics → Camera sway**. At Ōtemachi try both benches on a Chiyoda train. On one screen switch the setting off and repeat. Only that screen should show an immediate seat change. The other passenger needs a recent view of both ends of the move. An update gap of 350 ms or longer, opening the map, a corrected seat or walking away can end it. The seat claim and direction marker follow the confirmed position even during the bend. The animation sends no extra messages.

**What ran on this Mac.** The scripted ticket 11 ride starts at Suidōbashi. Aki sits first. Ren approaches the free side, stopping 18 cm off centre. The seat positions agree across both clients to within 2 cm and are 64 cm apart. Before saving the shared view, the lab checks the height of the other model’s hips relative to its root and the distance from that root to the accepted seat. Both must be between endpoints. It checks the reverse movement on standing. The [report reader](../Tools/check_journey.py) checks the order, direction and train against the boarding record.

* `Builds/SeatmateTest/Verification/Bench.json` records 41 views including the two prints. The two observers saw the model 20.4 cm and 18.0 cm short of its seat while lowering. The first trial missed one bend. A screenshot stall could have contributed, but that trial did not record packet timing. The lab now waits for two fresh stationary poses after blocking captures before triggering each observed action. The production timeout is unchanged.
* In `DelayedBench.json` a second pair ran without pictures. A local relay added 50–90 ms each way and dropped 137 packets toward the host and 138 toward the guest. Both observers still measured a partial sit and rise. These scripted checks do not measure how smooth a public Steam connection feels.

## A first trip for two in 0.8.8

**Join the same ride first.** Both players need access to the same game or Playtest. A Steam invitation lets you join a group. A separate companion request lets you share directions. You can ride together without pairing. For a 0.8.8 Steam trial, use the same authorized build and launch mode on both machines. The local QA packages in `Builds/CursorTest` and `Builds/CursorDemo` cannot establish a Steam session. If the [Steam account changes](Cloud.md), quit and restart from the intended account’s library before arranging a new ride.

1. **Host** — Open **Travel together**, choose **Tokyo 1980** if offered and select **Host private ride**. Choose **Invite friends**. If you’re on the platform, use **Esc → Travel together** to find it.
2. **Guest** — Wait for that invitation. Accept in Steam, check the ride in the game and choose **Accept invitation**. If you see **Private trip for two** on the title screen, the full group reads **2 / 2**.
3. **Both** — Start transfer ticket **02**. Hosting from the title in **Private trip for two** starts it for the host. The guest can choose **Host’s ticket 02 → Start journey**. On a standard Tokyo ride, each person can use **K → 02 → Start journey**. Check that both screens show 東京 Tokyo on the red Marunouchi Line. Stay on the platform until you find each other.

**If the invitation appears while you’re clicking**, release the button and check the room and sender. Make a fresh choice on the card. The [invitation controls](Voice.md#check-invitation-input-in-087) ignore a press meant for the previous screen, including when Steam identifies a previously unknown sender while you’re holding the mouse button.

**If the invitation fails**, look for a six-second message at the top of the title screen or **Travel together**. “Use the same game, version and play mode” means you should compare the Steam app, installed version and launch options on both computers. A standard Playtest and **Private trip for two** use separate rooms. The solo sample and public demo cannot join. For a closed ride or a timeout, check that the host still has a free place and ask for a fresh invitation. A failed preview leaves your existing ride or search in place. If the Steam Overlay is unavailable, the host sees a prompt for six seconds and can retry immediately.

**If the count shows a question mark**, you can still accept a first invitation. When [switching groups](Voice.md#switching-groups-in-084), accept once and wait while the game checks for space. If Steam has no count yet, the game can ask twice more within ten seconds. You stay in your current group if Steam cannot confirm a vacancy. Ask for a fresh invitation to try later. A confirmed vacancy can still fill before you join.

**If an invited ride fills up**, a solo passenger who sees **This ride is full** can choose **Try again** within 90 seconds when a place opens. If the [room capacity conflicts with your play mode](Voice.md#check-capacity-before-joining-an-invited-ride), check the mode and ask for a new invitation. Waiting for a vacancy won’t fix a capacity mismatch.

**If you block the sender**, the invitation or **Try again** closes when the game sees the block. This also applies if [Steam identifies the sender later](Voice.md#late-invitation-details-in-085). A launch link alone can tell the game which room to join without identifying who sent it. Unblocking someone won’t restore a closed offer. Ask for a fresh invitation if you want to join later.

**Joining a public ride instead?** In standard mode, choose **Find public ride**. The game [checks the room again](Voice.md#check-public-ride-selection-in-079) when you select it. If the last place has gone, choose **Try again** within 90 seconds when a place opens. A search result doesn’t reserve a seat.

Choose **Settings → Ride HUD (Tokyo)** on either machine. Compact puts the party controls at the bottom left. The centre ticket tells you which train to board. If a friend is behind or ahead, the companion panel can still tell you to wait, catch up or meet at another station. Full keeps a separate card and more keyboard hints. Each player chooses their own display.

### Find each other

1. Both players need text chat enabled in **Chat & privacy**. Voice can stay off. Press **P** or click the **right stick** while playing, or choose **Travel together → Travel companion**. Select your friend, check their name and location, then choose **Invite**. In **Private trip for two**, **1 / 1** in this panel means you can invite one other person. The room count includes you both.
2. Your friend has 30 seconds to open the same panel and choose **Accept invitation** or **Decline**. You can cancel while waiting. After a decline, give them time to decide whether to invite you back.
3. Choose **Return to game** in Tokyo or **Continue** on Shiosai. The dot matches your companion’s jacket. The arrow points toward them relative to your camera. The distance is a straight line. If you see **Above you** or **Below you**, follow signs to a staircase or bridge. When you’re on separate trains, look for the station or journey under their name. If the marker changes to **Companion signal lost**, [check the signal before boarding](#when-the-signal-pauses).
4. Stand at the same open door. Wave with **G** or the left bumper. Each person boards with **E** or the bottom face button. On the same Tokyo ticket, look for **On the same train**. If you miss it, follow the [meeting instructions](#if-one-of-you-misses-the-train). Use **Q** or the right bumper for quick chat.
5. Either person can choose **Travel companion → Stop sharing** at any time. Both markers disappear. Your train, seat, ticket and earned stamps stay with you.

**At a Tokyo train door**, press **E** or the bottom face button once and let the step finish before walking again. You can look around as you cross. In 0.8.8 you can also [watch another passenger cross](#watch-a-friend-board-in-088). Their status may say they’re aboard while they’re still stepping into the aisle. Each player can turn **Settings → Graphics → Camera sway** off for immediate transitions on their own screen. The shared timetable keeps running either way.

![A guest receives the request in Japanese](CompanionInvite.png)

### Sit together

Board the **same car** on a Tokyo train. Either companion can sit first. You can use different tickets or ride without one.

1. Step clear of the doorway, face a free place on the bench and press **E** or the **bottom face button (A)** when **Take a seat** appears.
2. The standing passenger should look for **Seat beside your friend** under their companion’s name. Walk along the aisle and look down at the bench. A green triangle marks the suggested place when it’s in view within five metres. If someone is already sitting on the nearer side, walk past your friend and check the other side.
3. Wait for **Sit together** before pressing **E** or **A**. If you still see **Take a seat**, move along the bench a little and face the marked cushion. The ordinary prompt seats you where you are.

![Ren sees the green triangle on the blue bench beside Aki and 隣に座る, Sit together, at the bottom of the screen.](BenchGuest.png)

Check for **Sitting together** on both screens. In first person press **Tab** or the **top face button (Y)** to frame the pair. The camera prompt changes to **C / L3**. Wave with **G** or the left bumper, then press **C** or click the left stick for a [postcard](Postcards.md#two-riders-in-one-frame). Each rider saves a separate copy. Press **Tab** or **Y** again to look through your own eyes. Press **E** or **A** to stand up before walking to the door. Each person stands independently.

![Aki’s third-person view at Suidōbashi shows Ren in yellow beside Aki in red, with Sitting together under Ren’s name.](BenchHost.png)

**The marker doesn’t reserve a seat.** The game checks again when you sit. If another rider gets there first, try a different place. If you lose the [companion signal](#when-the-signal-pauses) or stop sharing, the shared seat guidance disappears. You can still sit and stand normally. The train keeps moving on schedule.

### When the signal pauses

**Companion signal lost** means the game is waiting for your companion’s first position or has gone **1.5 seconds** without a fresh one. The arrow, distance, shared ticket offer, meeting shortcut and your companion’s arrival estimate disappear. Their last position can still be visible for up to **four seconds** after the last update. The train keeps running.

If the last update showed the same ticket, you have two choices at an open door at the start of either leg.

- **Wait together.** Stay on the platform without pressing **E** or **A**. If you both wait, look for **Both on the platform** and **Board train** when the signal returns. Each person still has to board.
- **Board on your own.** Press **E** or **A** to step inside. You stay paired, but your friend might miss this service. You can still step out through an open door, even while the game hides the suggestion to do so.

Your own ticket still shows scheduled exits and the walking route through Ōtemachi. If you chose different tickets, your own boarding instructions continue. Shared directions return automatically with a fresh position while you’re still paired. If you had a shared ticket open for review, choose **View ticket** again before confirming it.

**Reconnecting to the group…** means the connection ended. The game can try twice to rejoin your Steam group. If it times out, continue the trip offline. After reconnecting or changing hosts, [pair again](#consent-and-privacy). The four-second avatar timeout alone never ends a pairing.

### If one of you boarded during the pause

These are the two views at 水道橋 Suidōbashi after a [5.4-second interruption](#boarding-alone-in-072). Aki boarded the yellow local while Ren waited. Both clocks show 23 seconds until departure.

**Inside the train**, Aki sees **Companion on platform** and Ren’s name above the yellow jacket. Aki can stay inside and make room by the door. **Back to platform (optional)** lets Aki step out to wait with Ren instead.

![Aki looks out through the open door at Ren four metres away on the platform.](SplitHost.png)

**On the platform**, Ren sees **同行者はこの列車に乗車中** (“Companion on this train”) and Aki’s name inside the carriage. With the door still open, Ren can press **E** or **A** to board. Check for **On the same train** on both screens. If the doors have shut, [agree where to meet](#if-one-of-you-misses-the-train).

![Ren’s Japanese display offers 乗車する, Board train, with Aki visible inside in a red jacket.](SplitGuest.png)

### Change at Ōtemachi on ticket 02

Ride one stop from Tokyo toward **Ikebukuro**. The first leg says **Change at**. The second shows **Your stop** and the ticket tells you when to get off for the stamp. Get off at **大手町 Ōtemachi** and agree to meet on **Chiyoda track 5**. If one person is still at Tokyo, they can catch the next Marunouchi train and make the same walk.

1. On foot at Ōtemachi, hold **N** or **D-pad Down** to open the station map. The red pin shows your position, the triangle shows which way you face and the footer shows your floor. The map follows your steps and the trains keep running. Release the control to see the station and your companion again. If you hid the display, press **H** to restore it first.
2. Follow the dotted path up from the red platform, through the passages and down to the green Chiyoda platform. The path belongs to **your ticket**. The arrow and metres in the footer guide you along the walking route. Your companion’s marker measures straight across walls and floors. If you reach the wrong track, the path continues to the correct side.
3. On the meeting card, **5** is the track, **→ 代々木上原 Yoyogi-uehara** is the train’s direction and **Ride to 日比谷 Hibiya** is your stop. Wait by the same door. If the map says **Wait here for your companion** or **Let this train go**, stay on the platform. Release the map to check the countdowns and watch for your friend.
4. If the ticket says **Train leaving**, let that train go. Stay on track 5 while the clock counts down to the next arrival. A red lamp means the door has started to open or has yet to close fully. When the doors open, get close to one on your own side. Each person presses **E** or **A** once their own ticket says **Board train**. At **二重橋前 Nijūbashimae**, the ticket says **Stay on the train** and hides the **Get off** prompt. The doors still work. Ride one more stop and get off at **日比谷 Hibiya**. Press **K** on each machine to check your stamp.

**Local passenger numbers.** In local tests your number is next to the room count. Use the other number to recognize your companion above their head and in the group list. The host assigns short labels such as P01 and P02. A returning anonymous connection can receive a different label. The [label tests](../Assets/Tests/EditMode/RideLabelsTests.cs) cover 16 people, replacements, name collisions and host changes. Labels apply only inside the local room. Steam sessions keep Steam names.

**Your ticket has no transfer deadline.** The train countdown returns when you reach the right track. The ×10 beside the station clock refers to the simulated time of day. Each second of the countdown is a real second.

Before boarding, look under your companion’s name in either layout. **Both on the platform** means neither of you has boarded. When one steps inside, that person sees **Companion on platform**. The other sees **Companion on this train** while the train is still at their door. Wait for **On the same train** on both screens. If you miss the train, follow the meeting instructions. At [the final stop](#wait-at-the-destination-in-096) the same platform message can confirm you both got off.

**Read the green arrow from your current view.** In this picture P02 is ahead and to the right. Look through the right-hand window for the blue jacket. Read the status under the name to check who is aboard. If you boarded first and can still use the door, **Back to platform (optional)** lets you rejoin your companion. You can also wait inside. The prompt disappears when the door is no longer usable.

On a first ride, let both passengers interpret the arrow unaided. Record which way they turn, whether they can see each other’s names and whether either feels obliged to step back out. Repeat at the other door and after turning to face down the aisle.

![The first passenger checks the companion status from the train at Ōtemachi](OneAboard.png)

**Read the departure timer before boarding.** The time of day advances ten times as fast as wall time. Train countdowns use elapsed seconds. While the train is stopped, the bar under **Departs in** shrinks and turns orange-red with fewer than five seconds left. The doors close before zero. If they shut between you, the person left behind should take the next train. **Arrives in** counts down to the arriving train or, aboard, to your next stop.

In Steam sessions a name may arrive after the player. [Roster checks](../Assets/Tests/EditMode/SteamLobbyTests.cs) cover delayed names, changes, and a seat reused by a different account. On two Steam accounts, confirm the group list and companion panel both refresh without reconnecting. Repeat with text filtering enabled and with a blocked passenger. This live check remains open.

## Start on the same platform

![A ticket from Suidōbashi through Ochanomizu to Kanda, with the choice to keep ticket 02](PairTicket.png)

For **ticket 11**, use the standard Tokyo game or standard Playtest. The private Ōtemachi sample has tickets 01–08. Pair using **P** or the right stick. Either person can suggest the journey.

1. One person opens **Transfer tickets**, starts **11** and waits for the other at 水道橋 Suidōbashi.
2. The other person opens **P → View ticket 11**. Read the station names on the ticket. The coloured text below shows your companion’s location. If the ticket has changed, the old preview closes for travel. Select the new number to inspect it.
3. Confirm the starting station. Starting moves only you to the first platform and ends your previous attempt. A change from **02 → 11** leaves earned stamps intact. **Keep ticket 02** or Esc returns to the panel with your trip unchanged.
4. Wait for both people to reach the same door. **G** waves. When the yellow train opens, **each person presses E** or the lower face button. Check for **On the same train**. A count of two on ticket 11 only means two passengers selected that journey.
5. Leave at 御茶ノ水 Ochanomizu. Cross the island to track 4, board the orange rapid and get off at 神田 Kanda. Check **K** on each machine. Each person must complete both legs and the walk for a stamp.

![The host's view of the open doors and the guest at Suidōbashi](BoardTogether.png)

The shortcut uses the last received position. A player who boards, changes direction or leaves the starting platform disables the open confirmation once the update arrives. If the other player returns, reopen the preview. Both can still choose journeys independently with **K**. Menus leave the shared clock running. An update may arrive too late to prevent a missed train.

The [companion panel](../Assets/Scripts/CompanionTicket.cs) uses the existing route number and pose. There is no additional position stream. Pairing alone never changes a ticket. A preview is bound to the passenger, current pairing, route and local trip. A route change, loss of consent or 1.5 seconds without a fresh position invalidates that preview, even if the same ticket comes back. Each transfer starts at the published origin, even if the guide has walked down the platform. The game tries to leave space by the same door when both positions coincide. It does not reserve a place.

[Scene tests](../Assets/Tests/PlayMode/CompanionTicketTests.cs) check all 16 default starting points, doorway distance, cancellation, revocation, stale poses, boarding during confirmation and changes from one ticket to another and back. The [seat tests](../Assets/Tests/EditMode/SeatAttemptTests.cs) cover a separate problem. A refusal delayed in transit can no longer dislodge someone who already stood up and tried the same seat again.

### If one of you misses the train

![With 29 seconds until departure and 56 until the local arrives, the open door carries a wait instruction](LetItPass.jpg)

**Read the two clocks separately.** These two screenshots come from the [scripted 0.6.3 trip](#missed-departure-check). In the first, the top clock shows **00:29** until the rapid departs on track 4. The green clock shows **00:56** until Ren’s local arrives across the island. Let this rapid go. Wait for Ren to step off, cross the island and reach the rapid platform. Then board the same train. The station clock in the top corner advances faster than real time. Both countdowns use elapsed seconds.

The ticket says **Let this train go** when the local reaches the station more than half a second after the rapid’s scheduled departure. The comparison uses the unrounded service times. It includes the time the rapid will spend at the platform. When the trains could overlap, the game asks you to wait for your companion without predicting their walking time.

At an open door the **Board train** hint stays hidden while you’re waiting. Your friend can ride the following local without a **Get off** hint at the starting station. Both actions remain available with the normal controls. The departure advice ends when the ticket or pairing ends, and also if the signal becomes stale.

![The boarding prompt returns once the pair meet at the next rapid](BoardNow.jpg)

On the same transfer ticket, each of you gets directions under your companion’s name. The clock follows the trains, including while you read a menu. Neither passenger can hold the doors.

| On ticket 11 | First passenger | Second passenger |
| --- | --- | --- |
| Yellow local at 水道橋 Suidōbashi | Board and look back through the doors. Check who is still outside. | If the doors are open, move close and press **E** or **A** to join. |
| After the train leaves | Ride one stop to 御茶ノ水 Ochanomizu. Get off and cross the island. | Take the following local in the same direction. Ride one stop. |
| On track 4 | Wait by the orange signs for the rapid toward Tokyo. Let a train go by if necessary. | Leave the local and walk across to the rapid. Follow the station signs and your companion’s marker. |
| On the rapid | Check **On the same train** and get off at 神田 Kanda. | Check the same message and get off at Kanda. Open **K** on each machine to see the stamps. |

Read **Meet your companion at** as the station and track where you should wait. The large number matches the platform sign. The arrow points to the destination printed on the train. **Ride to** tells you where to get off, which can be several stops away. On ticket 11, meet at Ochanomizu track 4, board toward Tokyo and get off at Kanda. The green countdown requires a fresh reading from a friend who has actually boarded. It stops at the transfer station and makes no prediction about walking time. If a partner leaves the ride, changes tickets or stops sharing, follow your own ticket and the signs.

If you miss the rapid too, continue to the destination independently. Use the station signs if you lose the marker. A companion can always go elsewhere or stop sharing. There is no automatic boarding, teleporter or shared reward.

The [guide](../Assets/Scripts/CompanionDeparture.cs) checks the two poses against the timetable on each machine. A service is identified by its scheduled arrival at the start of the leg, including when the two clients briefly show different stops. Only a valid pose on the same ticket that arrived less than 1.5 seconds ago can give shared boarding instructions. Unpaired roster locations retain their four-second limit. These cues use the current pairing and existing data. They add no network messages, permanent pairing or location log.

### Keeping the ticket

Inviting someone as a companion never moves either player. The older shortcut on the **Travel together** roster still lets a Tokyo passenger join another person’s location. If you have an active transfer ticket, the shortcut asks for confirmation before moving. Choose **Travel companion** to keep walking on your own, or **Cancel** to go back. **Move and end ticket** abandons the attempt once you reach the other passenger.

### Consent and privacy

The host checks both passengers’ text permissions and filters before forwarding an invitation. Muting, blocking, turning off text chat or disconnecting ends a link. Undoing a mute or block does not restore it. Pair again if the host changes.

[Nearby voice](Voice.md#when-nearby-voice-pauses-in-074) is a separate choice. Pairing does not turn it on or create a private channel. In 0.7.4, speech delivery pauses when either passenger’s position is 1.5 seconds old, even if you can still see each other. Release **V** to stop sending speech to the host.

**If a paired guest leaves and rejoins the same host**, let the returning guest send a new request once both passengers’ privacy settings have reached the host. The person who stayed must wait 30 seconds before inviting them back. The new request needs a new acceptance.

Each passenger can have one outstanding request or one companion. Allow two seconds between requests from the same sender. After a decline, withdrawal or expiry, the sender must wait 30 seconds to invite that person again. Disconnecting during a pending request also starts this wait. Rejoining the same host cannot bypass it. The recipient can choose to invite the original sender instead.

The group already exchanges poses to draw avatars. Pairing adds an on-screen aid using that data. Only the two endpoints receive the companion notices, with the host processing the requests. Stopping the marker leaves ordinary group visibility, roster locations and nearby name labels in place. Use the privacy controls to limit contact or leave the group to stop sending game positions. No contact list or pairing history is saved.

## Visibility and blocking

The host waits for both passengers’ preferences for the current pair of identities before forwarding live positions, poses, gestures and ticket updates. A mute suppresses incoming chat and voice. A block immediately hides the other passenger locally and clears their old location and ticket from meeting and ticket controls. Live updates between the two passengers stop in both directions once the host receives the block. The other person can see the last pose for up to four seconds after its arrival.

Since 0.7.1, unblocking requires a newer position before that passenger can reappear. A duplicate of the last update cannot restore their location, ticket or meeting shortcut. When visibility returns, the two passengers still need to agree to a new pairing.

The host still receives positions and arbitrates seats. Joining a Tokyo session provides the host’s navigation data so the guest can start nearby. It omits the host’s seat, appearance, gestures and ticket. The coastal start needs no host position. Roster membership is still visible. A guest blocking the host leaves the session and a host can remove a blocked guest. To stop sending your location to the host, leave the session.

[Ten policy tests](../Assets/Tests/EditMode/RidePosePrivacyTests.cs) cover both directions, connection reuse, initial visibility and join data. The 0.5.6 [local gallery](Launch.md) pairs English and Japanese images at five points in the walk. The headless, delayed and windowed rehearsals each checked 32 companion outcomes plus disappearance and restoration on both screens. The test host and guest use simulated identities.

## Verification

The [signal tests](../Assets/Tests/EditMode/CompanionSignalTests.cs) check the 1.5-second cutoff, signal recovery, consent withdrawal, ticket mismatch, scheduled exits, onward boarding and preview expiry. The [scene tests](../Assets/Tests/PlayMode/CompanionTicketTests.cs) include a rapid block and unblock with an update in flight. The [server tests](../Assets/Tests/EditMode/CompanionPairsTests.cs) check rejoining by either passenger, fresh filters, old replies and pending invitation cooldowns.

The [map tests](../Assets/Tests/EditMode/OtemachiGuideTests.cs) check the route endpoints on the printed map. The [ticket tests](../Assets/Tests/EditMode/TransferTicketTests.cs) cover reaching the wrong track, staying aboard at Nijūbashimae and getting off at Hibiya. The [lobby tests](../Assets/Tests/EditMode/SteamLobbyTests.cs) cover temporary invitation errors and ignored senders. Verify an actual invitation separately with two Steam accounts.

The [client tests](../Assets/Tests/EditMode/CompanionLinkTests.cs) exercise crossed requests, late confirmations, bearings, floor differences and translations. [Scene tests](../Assets/Tests/PlayMode/CompanionPanelTests.cs) check a seated passenger with a virtual keyboard and a roster entry disappearing during confirmation.

After [building the network lab](../README.md#shared-journey-rehearsal), run the headless test. The second command uses a separate temporary Mac project and two hidden native players. Use new paths for each run.

```sh
python3 -B Tools/check_journey.py --case companion --port 28431 \
  --exe "$NSJ_BUILD_ROOT/macOS/Next Station Japan.app/Contents/MacOS/Next Station: Japan" \
  --report "$NSJ_BUILD_ROOT/companion.json"
python3 -B Tools/check_companion_window.py --port 28432 \
  --report "$NSJ_BUILD_ROOT/CompanionWindow.json" \
  --captures "$NSJ_BUILD_ROOT/CompanionViews"
```

The two-player rehearsal uses actual Mirror connections over KCP on one Mac. Both people start independent copies of ticket 02. They decline the first request, accept a reverse invitation, close the gap from eight metres to four, and separately test mute, block and ending the link. The rehearsal checks each player’s ticket, position, remote model and link state. The captured run uses scripted actions and the aliases Aki and Ren. It tests the resulting screens in English and Japanese. It does not certify every button, physical controllers, Steam invitations, internet latency or real account filters.

The second pairing reverses the roles. The guest opens 13 and changes to 11 while the host is reading. Both processes verify that the original trip survives the change, that cancellation works and that explicit confirmation places two independent ticket holders near the same door. They wait for a real opening on the shared timetable. The host boards first. The guest sees the host aboard before boarding. Both check the service and current ticket. The 31 captures include eleven pairs of views and nine more translations of the English ticket.

Add `--complete` to the [Mac command](../Tools/check_companion_window.py) for a longer run. The tool adds the [second leg](../Tools/PairTripProbe.cs) to a temporary copy of the test assembly, gives each player an empty journal and saves five more pairs of views plus nine translated prompts. The 50 images include the walk across the island, the shared rapid, separate receipts and both arrival prints. The probe checks that turning away removes the green seal and that each journal reloads with one stamp. The checks use the normal ride clock and collision routines. Allow several minutes for scheduled departures. No user profile is reset. Do not pass this option to a commercial build.

### Watch a friend board in 0.8.8

Use two entitled Steam accounts on separate machines with `-noaudio`. Join the same Tokyo ride, start ticket **02** on both machines and pair up. Leave **Camera sway** at 50% or 100% on both screens.

1. At Tokyo, stand a few metres apart facing the same door. Wait for **Board train**. Have the host stand slightly to one side of the opening and board once. From the platform, watch their feet line up with the gap and cross the sill. The passenger should clear the door frame without sliding through the glass.
2. Have the host turn back toward the platform. The guest now boards. Check for **On the same train** on both displays. At Ōtemachi, take turns getting off and watch the crossing from both sides.
3. On Chiyoda track 5, turn **Camera sway** off on the guest’s machine only. Let the host board first. The guest should see the host switch straight to the carriage. The host can still see the guest step through if both positions arrive in time. Keep travelling through Nijūbashimae and get off at Hibiya.

Each screen [draws the step locally](../Assets/Scripts/PassengerMotion.cs) from two visible positions at the same open door on the same service. A gap of **0.35 seconds** between position updates can skip or end the animation. The game can show the latest confirmed position directly. It won’t replay a missed walk on reconnection. This is separate from the [1.5-second companion signal timeout](#when-the-signal-pauses). The visual step changes neither seat ownership nor who can hear you.

The 27 new [Edit Mode cases](../Assets/Tests/EditMode/PassengerMotionTests.cs) cover 11 platform views in both directions, including opposite tracks at Ōtemachi, 10 cases where a crossing must never start and six interruptions. They check the projected path and the original network position independently. They cannot establish how smooth a crossing looks over Steam. Record the observer’s motion setting, whether the step was visible and any clipping or sudden jump. Keep account names out of the notes.

### Ticket 11 boarding checks in 0.8.6

One 0.8.5 Mac bench rehearsal reported `partner=0` for the host at the open doors. Both passengers later confirmed ticket 11 aboard. The old probe read the ticket after the screenshot and recorded no pose age. A delayed update could explain the result, but that run cannot establish the cause.

At Suidōbashi the [lab](../Assets/Tests/NetworkLab/CompanionLab.cs) now checks both riders at their first open door on the same scheduled local. Each must see the other on ticket 11, the boarding cue and **track 4 for the onward rapid at Ochanomizu**. At 1.5 seconds without an update the probe requires the stale directions and companion ticket to disappear, the hold cue to appear and independent boarding to remain available. It waits only for a fresh position or the current service stamp, for at most 12 seconds and never into the final five seconds. A wrong ticket or a missing boarding cue with fresh matching positions fails the check.

Use the two commands above. In each report, `host.pair.opening` and `guest.pair.opening` record the peer ticket, onward track, cue, local and peer service times, pose age in seconds, packet sequence, frame, repaint frame and count of deferred observations. A native screenshot and its `.pair.doors` result must come from that same repaint. Headless runs use `-1` for the repaint. The deliberate signal interruption still starts only after both door checks. Run `python3 -B Tools/companion_relay_test.py OpeningTests` to exercise the report checks with synthetic data.

For the separate ticket 02 rehearsal, check the [transfer cue at Ōtemachi](SteamPlaytest.md#check-the-transfer-cue-in-086). Both passengers must receive Chiyoda track 5 for Hibiya after getting off the Marunouchi train.

### Postcards in 0.7.4

For 0.8.7, compare the views and prints in `Builds/ThresholdTest/Bench` with `Builds/ThresholdTest/Verification/Bench.json`. Check both riders’ shutter prompts, both saved cards and the return to standing. Use the separate headless `BenchImpaired.json` to verify seating under simulated delay and loss. A [real Steam trial](SteamPlaytest.md#try-sitting-together) still needs two people on separate machines.

The 0.8.6 images and reports are in `Builds/MitaTest/Bench` and `Builds/MitaTest/Verification/`. The 0.8.5 images and reports are in `Builds/TailorTest/Bench` and `Builds/TailorTest/Verification/`. For the 0.8.4 comparison, use `Builds/GazeTest/Bench` and the two bench reports in `Builds/GazeTest/Verification/`.

The 41 views and prints in `Builds/VistaTest/Bench` match the hashes in `Builds/VistaTest/Verification/Bench.json` for 0.8.3. The separate impaired run dropped 130 packets from guest to host and 132 on the return path.

All 41 images in `Builds/LumenTest/Bench` match the 0.8.2 hashes in `Builds/LumenTest/Verification/Bench.json`. The separate 0.8.2 `BenchImpaired.json` records 132 dropped packets in each direction on the local relay. Both riders reported adjacent seats 64 cm apart and returned to standing.

The separate 0.8.1 headless run in `Builds/GripTest/Verification/BenchImpaired.json` checked seating without rendering the cards. Both riders agreed on adjacent seats 64 cm apart and stood again. The local relay used 70 ms one-way delay and 20 ms jitter. It dropped 131 guest-to-host and 132 host-to-guest packets. The previous 0.8.0 run under `Builds/AutumnTest/Verification/` dropped 132 and 133 respectively. Neither used Steam.

The 0.7.6 repeat saved 41 views and prints in `Builds/DetailTest/Bench`. Their hashes match `Builds/DetailTest/Verification/Bench.json`. Compare the two saved cards with each passenger’s own shutter prompt. The 0.7.5 results are under `Builds/StampTest`. The earlier run is described below.

The [two test players](../Assets/Tests/NetworkLab/CompanionLab.cs) sat 64 cm apart on service `966.838` at Suidōbashi. They switched from first person to the shared view, printed one card each and stood up. Both clients checked for the two seals in the saved pixels. The [motion test](../Assets/Tests/PlayMode/CommuterGaitTests.cs) samples 600 seated poses across both directions and six outfits.

The 41 images in `Builds/PortraitTest/Bench` include both shutter prompts and both prints. See `Builds/PortraitTest/Verification/Bench.json`. An earlier lab run used conflicting preference keys on one Mac. The lab now separates its test profiles. See `Print-first.log`. A separate headless check completed the seating sequence with 132 guest packets and 133 host packets dropped by the local relay. See `BenchImpaired.json`. It does not render postcards.

For a remote trial, have one person stop sharing while the camera is framed. Confirm the prompt disappears, the normal view returns and the next picture has only the regular postmark. Try each display shape with a controller, then compare both originals.

### Sitting together in 0.7.3

Run `--bench` separately from the interruption, sample and full-journey options. The first command builds a temporary Mac player and captures both screens. The second uses a fresh [headless network lab](../README.md#shared-journey-rehearsal) and adds [delay and packet loss](#testing-network-delay). Choose new output paths. Both runs disable Steam and audio.

```sh
python3 -B Tools/check_companion_window.py --bench --port 31812 \
  --report "$NSJ_BUILD_ROOT/Bench.json" --captures "$NSJ_BUILD_ROOT/BenchViews"
python3 -B Tools/check_journey.py --case companion --bench --impaired --port 31813 \
  --exe "$NSJ_BUILD_ROOT/macOS/Next Station Japan.app/Contents/MacOS/Next Station: Japan" \
  --report "$NSJ_BUILD_ROOT/BenchImpaired.json"
```

The [bench tests](../Assets/Tests/EditMode/CompanionBenchTests.cs) cover different cars and services, occupied places, the opposite bench, doors and station arrivals. The [seat suggestion](../Assets/Scripts/CompanionBench.cs) targets a spot 64 cm from the first passenger. The second player has to walk within 34 cm along the bench and select that side before sitting.

In the **native Mac run**, the [two local players](../Assets/Tests/NetworkLab/CompanionLab.cs) boarded the same ticket 11 train at Suidōbashi. Aki sat first. Ren walked past Aki and stopped 18 cm beyond the suggested place. The normal sit action aligned Ren with it. Both players checked the other passenger’s rendered posture and reported the same service (`966.838`) and positions 64 cm apart by 135.20 seconds from launch. Aki stood first. By 135.57 seconds both were standing and the seat guidance had cleared.

The earlier build recorded 37 verified views in `Builds/BenchTest/Bench`. The checkpoints and image hashes are in `Builds/BenchTest/Verification/Bench.json`. The first attempt under heavy load timed out during the earlier unblock check, before seating began. See `Builds/BenchTest/Verification/Bench-first.log`. The repeat passed over direct local KCP. The separate [local relay test](../Tools/companion_relay_test.py) also passed with `--bench --impaired`. The relay dropped 125 guest packets and 127 host packets. It scheduled a delay of 50–90 ms each way. Actual forwarding averaged 73.6 and 73.9 ms, with isolated delays above one second on this machine. By 103 seconds both players had sat side by side on the same service and stood up again. See `Builds/BenchTest/Verification/BenchImpaired.json`.

**Still to verify on Steam** — Use two accounts on separate machines. Check the prompts in both HUD layouts and try the controller buttons. Have one person stop sharing while the other approaches the seat. Confirm the suggestion clears and the seated rider stays put.

### Boarding alone in 0.7.2

Use a fresh [network lab build](../README.md#shared-journey-rehearsal) for the headless check. For the second command, use a Mac desktop with the project’s Unity editor installed. It builds a temporary native player and captures both screens. Both commands disable game audio and Steam. Choose separate free UDP ports and new output paths.

```sh
python3 -B Tools/check_journey.py --case companion --board-gap --port 28453 \
  --exe "$NSJ_BUILD_ROOT/macOS/Next Station Japan.app/Contents/MacOS/Next Station: Japan" \
  --report "$NSJ_BUILD_ROOT/SplitHeadless.json"
python3 -B Tools/check_companion_window.py --board-gap --port 28454 \
  --report "$NSJ_BUILD_ROOT/SplitWindow.json" \
  --captures "$NSJ_BUILD_ROOT/SplitViews"
```

Run `--board-gap` separately from `--gap`, `--sample`, `--complete` and `--missed`. Both interruption checks include the [delay and packet loss test](#testing-network-delay). Once both players reach the same open door on ticket 11, the [relay](../Tools/companion_relay.py) interrupts traffic in both directions for 5.4 seconds.

In the 0.7.2 native Mac run the host boarded alone and the guest waited. Both lost the old marker, then the other passenger’s model. The relay dropped 101 guest-to-host and 133 host-to-guest packets during the interruption. The [players](../Assets/Tests/NetworkLab/CompanionLab.cs) checked the fresh position and the visible model on opposite sides of the door before either moved again.

| Seconds from launch | Aki (host) | Ren (guest) |
| --- | --- | --- |
| 104.48 | Saw Ren on the platform and could step back out | Saw Aki inside and could board |
| 105.22 | Had moved 2.1 m along the aisle | Had boarded through the same door |

Both reported **On the same train** with service timestamp `966.838` and passed by 105.71 seconds. The [report checker](../Tools/check_journey.py) compares the service times and each rider’s position with what the other saw. Look for `"boardingDuringGap": "host"` in `Builds/HonedTest/Verification/Split.json` and the 37 captures in `Builds/HonedTest/Split`.

The [two views at the door](#if-one-of-you-boarded-during-the-pause) came from this run, before the final 0.7.2 paving tint and demo photo refresh. Those later visual edits left gameplay unchanged. The run used scripted passengers over local KCP. Test real Steam invitations, membership and host changes separately with two accounts.

### Boarding interruption check in 0.7.1

In this earlier run **both passengers waited**. The original `--gap` option still rehearses that choice. Use fresh paths and the same lab setup as above.

```sh
python3 -B Tools/check_journey.py --case companion --gap --port 28451 \
  --exe "$NSJ_BUILD_ROOT/macOS/Next Station Japan.app/Contents/MacOS/Next Station: Japan" \
  --report "$NSJ_BUILD_ROOT/GapHeadless.json"
python3 -B Tools/check_companion_window.py --gap --port 28452 \
  --report "$NSJ_BUILD_ROOT/GapWindow.json" \
  --captures "$NSJ_BUILD_ROOT/GapViews"
```

Each player reported `signal=held`, `absent=hidden` and `resumed=ready` in order. They kept their pairing, ticket 11 and the same service. Neither used **Board on your own**.

![At Suidōbashi the ticket and Ren’s panel say Companion signal lost. The train departs in 27 seconds.](BoardingSignal.png)

![The same train has 23 seconds left. The arrow returns, Ren is one metre away and the Board train prompt is back.](BoardingResumed.png)

The 0.7.1 native Mac run passed. The relay dropped 73 guest-to-host and 95 host-to-guest packets during the interruption. Both players reported restored guidance by 106.41 seconds from launch and boarding by 107.53 seconds. The two screenshots come from the 37 captures under `Builds/RelayTest/Gap`. Their hashes, packet counts and checkpoints are in `Builds/RelayTest/Verification/Gap.json`.

### Missed departure check

The optional Mac trial uses two temporary players, two private test journals, a shared railway clock and local KCP. Both players run with the mixer disabled. Choose fresh output names.

```sh
python3 -B Tools/check_companion_window.py --missed --captures /tmp/nsj-reunion-views --report /tmp/nsj-reunion.json
python3 -B Tools/check_reunion_test.py
```

The [trial](../Tools/PairTripProbe.cs) starts with a declined invitation and checks blocking, a changed offer and a new agreement. The guest then deliberately misses the first local. The pair ride separately, walk to the rapid platform at different times and board together. No station selection, position reset or clock skip is used after the shared start. The [report checker](../Tools/check_journey.py) compares service times, event order, both stamps and both journal reloads. The [negative tests](../Tools/check_reunion_test.py) include invalid times, reversed events and a mismatched rapid.

In the local 0.6.3 run the two local services were 126.547 seconds apart. Their common rapid had a timetable timestamp of 1272.277 seconds. Both people earned one new ticket 11 stamp. See `Builds/SignalTest/Verification/Reunion.json` and `Builds/SignalTest/Review.html`. The 65 images cover the two open-door decisions on the first player’s screen, 18 paired views and nine additional languages for the offer and for each player during the wait. The leading player’s countdown fell from 109 to 100 seconds during those captures. The test compares it with the arrival calculated from the following local’s actual departure record and confirms it clears on reunion. The images follow each person’s progress. They do not establish simultaneous rendering or performance over the internet.

For separate people on separate machines use the [observation worksheet](Reunion.md). Do not count automated trials as customers or human participants.

### Full journey in 0.5.9

![Aki’s stamped ticket at Kanda with Ren beside the orange train](KandaStamp.png)

Two scripted Mac players ran the extended rehearsal. The host’s log recorded the yellow local at 98.69 seconds, alighting at 208.90, the other platform at 213.49 and the shared rapid at 278.08. Both passengers finished at about 394 seconds from process launch. Each player confirmed zero stamps before alighting at Kanda, one afterwards and one when reading its own saved record back. The repeated stamp attempt was refused. The test reads the saved value in the same process. It does not prove cross-device sync.

The gallery under `Builds/PairTest/Review.html` uses 15 pairs of full-size captures plus nine translations of the English preview. The individual steps and image hashes are in `Builds/PairTest/Verification/Through.json`. See `CompanionWindow.json` for the separate 31-image run through first boarding.

For a human trial, use different networks and repeat in each direction. Try a late invitation while the recipient switches menus, let a request expire, then change hosts and make sure a new invitation is necessary. Repeat at Ōtemachi on different floors and on Shiosai. Confirm that someone outside the pair never sees a marker for the pair.

## Testing network delay

Use the [local network lab](../README.md#shared-journey-rehearsal) for this test. Keep the report path new and the host port free.

```sh
python3 -B Tools/check_journey.py --case companion --impaired --port 28441 \
  --exe "$NSJ_BUILD_ROOT/macOS/Next Station Japan.app/Contents/MacOS/Next Station: Japan" \
  --report "$NSJ_BUILD_ROOT/companion-impaired.json"
```

The guest uses a temporary loopback port. The [test relay](../Tools/companion_relay.py) schedules each direction independently at 50–90 ms per datagram and drops one in every 25. Different delays can reorder packets. Run `python3 -B Tools/companion_relay_test.py` to check the schedule and socket cleanup.

In 0.5.9 the two local players finished the same boarding check with the relay active. Of 3,212 packets from the guest, 128 were dropped, 3,082 forwarded and two still queued at shutdown. Of 3,215 packets in the other direction, 129 were dropped, 3,085 forwarded and one remained queued. This tests the first boarding. The longer trip to Kanda uses a direct local connection.

In 0.5.6 the relay received 467 packets from the guest and 448 from the host. Each way, 18 were dropped and two were still queued at shutdown. The scheduled delays were 50–90 ms. The largest measured delays reached 1,443 ms from the guest and 144 ms from the host while other builds were running. These times include scheduling on the same Mac. See `Builds/StrideTest/Verification/companion-impaired.json`.

In the 0.5.1 run both players passed 16 stages apiece. From guest to host the relay received 397 packets, forwarded 379, dropped 16 and still held two at shutdown. In the other direction it received 390, forwarded 374 and dropped 16. The observed mean delays were 74.7 and 73.7 ms respectively. Scheduling pauses pushed individual samples above the configured range. No Steam or internet endpoint was used.

For a private Steam test, have one account enter while the other is changing menus. Check both can see the other after Steam membership catches up. Mute, then verify mute persists across an interruption. Verify that a removed user stays absent. The host can resend identity bindings to confirmed connections, but it cannot override the receiver’s membership check. A lost pairing requires fresh consent. Do not assume these cases work on Steam based on the local test.

## Observer protocol

Open the [local worksheet](../Tools/PairTrial.html) for **eight independent pairs**. Treat this as an initial usability check. It does not measure purchases or authorize release. The form starts empty. Never enter simulated results in a live study file.

1. Schedule eight pairs on the same private Playtest build. Both people need access before the test. Keep contact and scheduling information outside this form. Do not collect names, account numbers, recordings or chat content. Assign a slot once. If people do not start or withdraw, keep that outcome in the eight and do not substitute another pair.
2. Confirm each person agrees to observation and knows how to withdraw. Keep voice off. Use two accounts on separate devices and networks. Ask the first player to host privately and invite the other. Record whether the second person successfully joined the same ride.
3. Ask both people to start ticket 02 on the Tokyo platform. Space them apart within the same platform. Ask them to find the companion feature. Before acceptance, ask each what the marker reveals and how to remove it. Observe whether they understand and voluntarily pair. Never pressure a participant to accept. A refusal is separate from a request to discard observations.
4. Start a stopwatch when both markers first appear. Stop when each person identifies the other in the correct jacket within five metres and exchanges a wave. Record the elapsed band or whether either needed directions or used the location shortcut. The primary meeting target is 120 seconds without help.
5. Check ticket 02 is still active on both screens. Ask either player to stop sharing and verify both markers disappear. **Stop testing immediately if a marker persists or an active ticket is lost.** Preserve the failure as a release blocker, fix the cause and retest on a fresh build. A withdrawal deletes the pair’s responses while retaining an anonymous safety hold. Check earlier exports and dispose of any superseded copies.
6. Ask them to ride together to Ōtemachi and get off. Did both complete the stop? Ask each separately whether they want another ride before suggesting a destination. Record a joint yes only if both opt in. This last question is optional. Record missed or interrupted sessions honestly. Use the explicit export control for a private backup between sessions.

Report successful, failed and unevaluated pairs out of eight and list barriers by step. Never count one pair as two independent purchasing decisions. Fix recurring obstacles, then repeat the exercise before recruiting a wider group. Keep the [commercial demand study](Commercial.md#companion-review-for-050) separate.

### Checking the worksheet

Run `node --test Tools/test_pair_trial.cjs` and `node Tools/test_pair_trial_browser.cjs "/path/to/Chromium"` from the repository root. The browser test opens an isolated, muted copy of the worksheet and exercises synthetic cases at four viewport widths. A fresh tab has no stored trial. Restore the latest private export before continuing a session.
