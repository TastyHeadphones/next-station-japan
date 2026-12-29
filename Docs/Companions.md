# Find your travel companion

Two people can agree to see each other’s direction and distance during a group ride. This works on Tokyo and Shiosai. You can be on different tickets, share the host’s route or explore without a ticket.

![Looking down the Tokyo platform toward a companion in a yellow jacket](TravelCompanion.jpg)

## A first trip for two

1. Join the same group. In Tokyo, try transfer ticket **02** together. Each of you should see the Marunouchi platform at 東京 Tokyo. Let one person walk a few metres down the platform.
2. Press **P** or click the **right stick**. You can also choose **Travel together → Travel companion**. Select one person from the list, check their name and location, then choose **Invite**. Up to five eligible people appear on each page.
3. Your friend sees a request. They have 30 seconds to open the same panel and choose **Accept invitation** or **Decline**. You can cancel while waiting. After a decline, give them time to decide whether to invite you back.
4. Choose **Continue**. The coloured dot matches your companion’s jacket. The arrow points toward them relative to your camera. The distance is measured in a straight line. Watch for **Above you** or **Below you** in the transfer halls. Use stairs and bridges to change levels or platforms. Follow signs when a pillar, wall or train blocks the view.
5. Try waving with **G** or the left bumper. Board the same service and walk toward the same carriage. If one person misses the train, agree on the next meeting point with **Q** or the right bumper. When the game can no longer put you in the same scene, the display switches to their last fresh station or journey description. A missing update replaces that location with an ellipsis after four seconds.
6. Open **Travel companion** and select **Stop sharing** to remove the marker for both players. Your train, seat, ticket and earned stamps stay with you.

![A guest receives the request in Japanese](CompanionInvite.png)

### Keeping the ticket

Inviting someone as a companion never moves either player. The older shortcut on the **Travel together** roster still lets a Tokyo passenger join another person’s location. If you have an active transfer ticket, the shortcut asks for confirmation before moving. Choose **Travel companion** to keep walking on your own, or **Cancel** to go back. **Move and end ticket** abandons the attempt.

### Consent and privacy

The host checks both passengers’ text permissions and filters before forwarding an invitation. Muting, blocking, turning off text chat or disconnecting ends a link. Undoing a mute or block does not restore it. Pair again if the host changes. Voice remains a separate choice. A passenger can have one outstanding request or one companion. There is a two-second interval between requests from the same sender and a 30-second cooldown on inviting someone again after a decline, withdrawal or expiry.

The group already exchanges poses to draw avatars. Pairing adds an on-screen aid using that data. Only the two endpoints receive the companion notices, with the host processing the requests. Stopping the marker leaves ordinary group visibility, roster locations and nearby name labels in place. Use the privacy controls to limit contact or leave the group to stop sending game positions. No contact list or pairing history is saved.

## Visibility and blocking

In 0.5.6 the host waits for both passengers’ preferences for the current pair of identities before forwarding live positions, poses, gestures and ticket updates. A mute suppresses incoming chat and voice. A block hides the other model locally and ends live pose forwarding in both directions once the host receives it. The other person can see the last pose until it times out, up to four seconds after the last update. Reopening visibility does not renew an invitation.

The host still receives positions and arbitrates seats. Joining a Tokyo session provides the host’s navigation data so the guest can start nearby. It omits the host’s seat, appearance, gestures and ticket. The coastal start needs no host position. Roster membership is still visible. A guest blocking the host leaves the session and a host can remove a blocked guest. To stop sending your location to the host, leave the session.

[Ten policy tests](../Assets/Tests/EditMode/RidePosePrivacyTests.cs) cover both directions, connection reuse, initial visibility and join data. The 0.5.6 [local gallery](Launch.md) pairs English and Japanese images at five points in the walk. The headless, delayed and windowed rehearsals each checked 32 companion outcomes plus disappearance and restoration on both screens. The test host and guest use simulated identities.

## Verification

The [server tests](../Assets/Tests/EditMode/CompanionPairsTests.cs) check mutual permission, expiry, concurrent requests, revocation and identity reuse. The [client tests](../Assets/Tests/EditMode/CompanionLinkTests.cs) exercise crossed requests, late confirmations, bearings, floor differences and translations. [Scene tests](../Assets/Tests/PlayMode/CompanionPanelTests.cs) check a seated passenger with a virtual keyboard and a roster entry disappearing during confirmation.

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

For a human trial, use different networks and repeat in each direction. Try a late invitation while the recipient switches menus, let a request expire, then change hosts and make sure a new invitation is necessary. Repeat at Ōtemachi on different floors and on Shiosai. Confirm that someone outside the pair never sees a marker for the pair.

## Testing network delay

Use the [local network lab](../README.md#shared-journey-rehearsal) for this test. Keep the report path new and the host port free.

```sh
python3 -B Tools/check_journey.py --case companion --impaired --port 28441 \
  --exe "$NSJ_BUILD_ROOT/macOS/Next Station Japan.app/Contents/MacOS/Next Station: Japan" \
  --report "$NSJ_BUILD_ROOT/companion-impaired.json"
```

The guest uses a temporary loopback port. The [test relay](../Tools/companion_relay.py) schedules each direction independently at 50–90 ms per datagram and drops one in every 25. Different delays can reorder packets. Run `python3 -B Tools/companion_relay_test.py` to check the schedule and socket cleanup.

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
