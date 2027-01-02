# Steam playtest readiness

Open [SteamReadiness.html](../Tools/SteamReadiness.html) directly in a desktop browser. Keep [SteamReadiness.js](../Tools/SteamReadiness.js) alongside it. The page starts empty, makes no network requests, has no microphone access and stores no history after you close it. **Export JSON before leaving.** A scorecard records human decisions. It cannot authenticate evidence, check Steamworks or publish a game.

## Start a review

1. Choose **Steam Playtest** or **Base game · private branch**. Enter the assigned numeric App ID and Steam build ID. Select Windows only or Windows and Apple silicon. Start a new scorecard whenever this app, its build or the tested platforms change. A Playtest file cannot authorize the base game. If only the associated demo changes, [retest both demo checks](#match-the-demo-to-the-paid-build-in-0100) on the existing base game scorecard.
2. Select **Record**. Choose **Pass**, **Fail** or **Blocked**. Use **Blocked** if a prerequisite prevents testing. Leave untouched checks unreviewed. Give each observation a date and an evidence reference such as `QA-17`. Use 2–8 letters followed by a hyphen and a positive number of up to six digits.
3. Keep the corresponding report, build manifest, platform details, expected and observed behavior, measurements and responsible reviewer in an approved private location. Record only the reference and anonymous test slots here. Keep names, Steam identities, addresses, raw saves, voice, chat, credentials and keys out of the scorecard. Use consenting testers and expendable saves.
4. Select **Retest** after a change. A pass requires all conditions in that row and a fresh reference. Retests append to history. The latest result counts. A later issue reopens **Critical incidents**. Resolve every recorded failure or blocker and review incidents again before advancing. Date the review on or after the latest resolving retest across all checks. Restoring an older file keeps earlier sign-offs in history and reopens the review if its date predates a fix. Record one complete cohort per measurement, including unsuccessful attempts, instead of adding favorable subsets.
5. **Print report** includes the full applicable checklist and its history, regardless of the active filter. **Restore** previews the app, build, scope and counts before replacing the session. It validates the structure and recomputes every gate. Files are unsigned, so check the source and original records. Invalid files leave the session intact. Keep backups outside the repository and apply the agreed retention policy.

## Machine, account and network slots

Assign one number per physical machine (1–32), separate numbers for authorized accounts (1–32) and numbers for networks (1–8). Use **W** for Windows and **M** for Apple silicon. Use the same slots throughout this candidate. The examples below explain the notation only.

| Check | Example | What to verify |
| --- | --- | --- |
| Steam Relay | `W1/A1/N1 M2/A2/N2` | Independent machines, accounts and networks. Verify the actual relay path. |
| Steam Cloud | `W1/A1/N1 M2/A1/N1` | Same account, two devices. Finish Steam sync before switching. Follow the [Cloud procedure](Cloud.md). |
| Account isolation | `W1/A1/N1 W1/A2/N1` | Two accounts on one device in sequence. Restart between them. |
| Demo stamp copy | `W1/A1/N1 W1/A2/N1 M2/A1/N2 M2/A2/N2` | Two authorized accounts in sequence under one OS login on each target. For Windows only, use the first two slots. |
| Windows-only handoff | `W1/A1/N1 W2/A2/N2 W3/A3/N2` | Host, successor and remaining guest. Test repeated loss separately with a fourth seat. |
| Unexpected host loss | `W1/A1/N1 M2/A2/N2 W3/A3/N1 M4/A4/N2` | Host, first successor, reconnecting observer and another eligible guest. |

The page checks the slot pattern and platform coverage for each pass. It cannot tell whether two numbers represent separate people or networks. [Loopback testing](RoomTest.md) and simulated membership do not verify these checks. Voice testing belongs on separately authorized hardware only.

## Shared journey on a real Steam build

The worksheet rejects sample App ID 480 and the nine placeholder app and depot numbers from the [offline rehearsal](../Tools/steam_rehearsal.py) for both the candidate and linked demo. It checks saved files too. A valid number still needs an ownership check in Steamworks. Build numbers are independent.

Use three entitled accounts on separate machines across two networks in standard mode. Record a private QA reference and verify all five observations before passing **Shared journey**.

1. Join a moving train and compare the next stop and door side in both loop directions.
2. Have a platform observer watch someone board and leave. Verify that closed doors prevent crossing.
3. Have both guests try the same seat. Confirm that everyone sees the same occupant and that the seat frees up when they stand.
4. Meet on foot at Ōtemachi from different lines. Check visibility from separate floors and at the meeting point.
5. [Meet a reversing train](Voice.md#meeting-a-train-at-the-end-of-a-line) with one guest waiting and one joining during the stop. Compare the rider and door positions across all three screens.

An older pass without these observations remains in history. Each outdated check reopens independently. A previously complete review missing both the shared journey and host loss updates reopens at 17/19 for Playtest or 24/26 for the base game. Record a new reference after the retest. Loopback tests alone cannot satisfy this check.

## Recheck multiplayer evidence in 0.9.6

In 0.9.6, four revised checks meant that a complete 0.9.5 scorecard for the **same Steam build** reopened at 15/19 for Playtest or 22/26 for the base game. In 0.10.0 the two demo checks also reopen, leaving that base game scorecard at 20/26. **History** and the printed report keep the earlier observations. Repeat the outstanding checks with fresh references. For a different Steam build, start a new scorecard. If a required outcome could not be observed, record **Blocked**.

- **Invites & visibility** now requires three independent accounts and machines. A hosts B. C hosts a separate group and invites B. Follow the [switching procedure](Voice.md#switching-groups-in-084). A question mark before accepting does not establish that the vacancy check failed. Separately [block an identified inviter](Voice.md#late-invitation-details-in-085). The offer must close when the game sees the block and stay closed after unblocking. Check a fresh invitation.
- **Relay & interruption** requires [relay with POP](Voice.md#verify-the-steam-route-with-sound-off) at both ends, with each account hosting in turn. Confirm movement and fresh companion consent after reconnect. Test a short network interruption, sleep and a longer outage separately. Confirm the passenger can continue the ticket solo after timeout without a late join. Leave ambiguous route evidence open.
- **Moderation & consent** requires two paired guests and a host witness. Try mute, block and disabling text separately. Each must end directions on both screens. Undoing it must leave the link off until both agree again. A [block](Companions.md#visibility-and-blocking) also clears the old location, ticket offer and meeting shortcut for the blocker. The other guest’s last pose can persist up to four seconds. Check both directions for fresh updates after unblocking.
- **Voice privacy** now records permission and focus, communication filters, floor separation and distance separately. Follow the [separate procedure](#voice-privacy-across-floors) on authorized hardware. A silent run cannot pass this check.

## Launch, invites and full rooms

Launch, invites and capacity require individual scenario confirmations. Older backups retain their evidence in **History**. A previous pass without these confirmations needs a new review and evidence reference.

- **Launch and recovery.** On the [Steam Playtest](SteamPlaytest.md), verify that unavailable Steam, forced offline startup and an account with only the base game each prevent play. Check a successful launch with Steam initialized, matching App ID and subscribed Playtest access. Then interrupt connectivity after admission and complete a solo journey. For the installed **base game**, start with Steam closed and no internet, finish a journey and verify local progress after restarting.
- **Invites.** Test both Tokyo → Shiosai and Shiosai → Tokyo. Confirm that acceptance leads to the invited world. Start a solo Tokyo transfer ticket and note the current step. Separately decline, let the invitation expire and attempt a failed join. Confirm that the ticket survives each attempt.
- **Switching groups.** Accept an invitation during **Find public ride**. Repeat from an active group and cancel during **Connecting**. Check full, expired, incompatible and unreachable destinations. The current group should survive a failed destination check. The 90-second retry is for an actual refusal. With a valid destination, confirm a switch and fill its last place during the join. The check cannot reserve a slot. Verify the player can continue solo if admission then fails.
- **Capacity.** List 17 independent machine/account pairs with the refused guest last. Keep that tester on the same account and machine in both worlds. In each, collect measurements at 4, 8 and 16 passengers. Have guest 17 try to join the full room. Free one seat, then have that guest retry the same group within 90 seconds without restarting. Repeat the refusal separately and let the [90-second retry period](../Assets/Scripts/SteamLobbyPolicy.cs) expire. Verify that retry disappears and no automatic join occurs. Include an invitation from a full Shiosai room during a solo Tokyo ticket. Verify the ticket and current step after refusal and timeout.

## Moderation and host migration

For both products, use a private standard ride through Steam with `-noaudio` and at least two networks. The two-person sample cannot exercise these scenarios. These three checks have required separate confirmations since 0.8.0. Prior passes without those confirmations remain in **History** and require a retest.

- **Moderation & consent** requires three accounts. Verify chat off, one-way mute and a two-way block that survives reconnect. Unblock and check the unaffected witness. [Change the roster](Voice.md#when-the-passenger-list-changes) during a pending action. Neither a replacement guest nor the same account returning to the row should receive it. Remove a guest and confirm that retries and changing host cannot defeat removal.
- **Planned handoff** requires three accounts. Use **Manage → Make host**. Only the elected host should have management controls. The former host remains a guest. Repeat with an entrant still awaiting admission and verify they cannot take over. Check seats, group privacy, mute and exclusion history, fresh consent for voice and companion guidance, and [new relay observations](Voice.md#verify-the-steam-route-with-sound-off).
- **Unexpected host loss** requires four accounts. Force a departure in motion and [lose the successor during the observer’s first reconnect](Voice.md#test-a-host-departure-during-reconnect). Confirm the observer is still a member while Steam names the missing owner. Check **2 / 2**, camera, seat, ticket and movement after election. Repeat with [a dead host still listed as ready](Voice.md#when-the-dead-host-still-looks-ready). Verify the replacement takes over before another stale dial and the two riders see each other’s new movements. Earlier four-part host loss passes stay in history and require a fresh reference. Separately test a blocked or excluded successor, loss of the observer’s own membership and exhaustion without a third retry. Record **Blocked** if the developer cannot confirm callback order on Steam. A normal handoff or local simulation cannot establish this race.

## Voice privacy across floors

Follow the [separate voice procedure](Voice.md#check-nearby-voice-separately) only on authorized audio hardware with consenting testers. Check both directions. Keep one passenger in the B2 passage at Ōtemachi and another directly below on the B3 Tōzai platform, then aboard a stopped train there. Expect silence across the floor even if companion indicators remain visible. Reunite on the platform and verify that new speech resumes without replaying queued audio.

The Tokyo height cutoff is **3 m or more**. As a control, two walkers on the same long open transfer stairway at Tokyo Station or Shinjuku can still talk across that height difference while less than 12 m apart. At **12 m or more**, speech stops. Record outcomes without recording speech.

## Match the demo to the paid build in 0.10.0

When passing **Demo boundary** or **Demo stamp copy**, read the associated demo’s own **App ID** and **build ID** from Steamworks. Enter both on each pass. Check that every target actually installed that build. The base game App ID and the sample App ID 480 are invalid here. Use **Blocked** if the demo is unavailable. Playtest has no demo fields.

Both passes must refer to the same demo. Recording a pass for a different demo reopens the other passed check. Switching back still requires fresh evidence. Cancelling the entry leaves the record unchanged. A change cannot clear a failure or blocker. The heading and restore preview show the most recently passed demo’s IDs. History and print retain the earlier IDs. A complete pre-0.10.0 base game file without demo IDs reopens at **24/26** if its other checks meet current criteria.

Before release, compare both builds with the intended Steam branches. The offline page cannot detect a new upload. If the demo has changed and testing must wait, record **Blocked** to withdraw the prior sign-off immediately. After testing, resolve any blocker and repeat **Critical incidents**.

## Demo stamp copy

This **base game** check is separate from **Demo boundary**. Keep both Steam build IDs and the change in stamp counts in the private report. Use the [associated demo](DemoDeployment.md) and the installed full game. A local QA run can rehearse the steps but cannot verify real Steam account isolation.

Repeat all three confirmations on each selected platform. Use one real machine per platform, keep the same disposable OS login and restart the game between Steam accounts. Use two authorized Steam accounts with access to the full game. Earn a mix of overlapping and missing Tokyo and Shiosai marks. If reusing the accounts across machines, finish synchronization and earn a different missing mark on the second target.

1. **Decline.** From the full game's title open **Travel journal → Copy demo stamps**. Compare the recipient and proposed additions with the actual journals. Cancel and check that both journals remain unchanged.
2. **Accept.** Reopen the offer on that account. Leave one missing mark unchecked and choose **Copy stamps**. Restart. Verify that only the checked marks appeared and that the next offer contains the skipped mark alone. Copy it and restart again. Confirm all prior marks and demo originals survived, journey counts stayed unchanged and there is no duplicate offer. Compare with the [manual walkthrough](WindowsQA.md#copy-demo-stamps-by-hand).
3. **Switch accounts.** Finish [Cloud synchronization](Cloud.md#copying-local-demo-stamps), close the game and relaunch with the second Steam account. Verify its own original progress. The same local demo stamps may be offered. Decline and restart. Confirm the second account received no automatic additions and the first account retained the accepted marks.

During a separate trial, let a pending Cloud update complete with the offer open. Confirming an outdated preview must leave both saves alone. Reopen the journal to see the amended list. Report any misleading empty selection message when a checked mark is still visible.

If a platform, second account or eligible demo save is unavailable, record **Blocked**. Never include the displayed recipient name or a raw save in the scorecard.

## How to use the decisions

- **Invite a private group** after the internal publisher, rights, privacy, package, clean-install and product-specific recovery checks. See [Steam distribution](SteamDeployment.md).
- **Widen testing** after real invites, Relay, shared journeys, moderation, handoff, capacity and Cloud recovery checks. Any unresolved problem keeps the decision on hold. A Playtest candidate ends at 19 checks.
- **Consider paid release** only on a separately tested base game candidate. Seven further checks bring the total to **26**. They cover the demo boundary, [stamp copying](#demo-stamp-copy), joins, return play, paid value, costs and store readiness. The [commercial plan](Commercial.md) proposes at least 98% successful joins in 100 or more eligible attempts and 30% seven-day group return among at least 100 eligible testers. These are internal minimums. They do not establish demand, technical reliability or Valve approval.

The independent 0.4.5 reviews raised two risks. Claude emphasized live multiplayer verification. agy emphasized distinctive places worth paying for. Both questioned the demo split and advised holding subscriptions. Keep the current offline demo boundary until an experiment supports changing it. Use the [demo study](../Tools/Playtest.html) for independent observations and the [calculator](../Tools/Revenue.html) for full-precision unit economics. A wishlist or a review brief cannot establish a sale.

**Owner review due** means every applicable check has a recorded pass. Reconcile those records with the [publisher checklist](Launch.md) before proceeding.

## Local checks

Run `node Tools/test_steam_readiness.cjs`. Optionally append the full path to a locally installed Chrome or Chromium executable to test the interface at four widths in an isolated, muted headless browser. All fixtures are synthetic.
