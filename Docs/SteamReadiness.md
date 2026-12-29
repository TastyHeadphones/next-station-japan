# Steam playtest readiness

Open [SteamReadiness.html](../Tools/SteamReadiness.html) directly in a desktop browser. Keep [SteamReadiness.js](../Tools/SteamReadiness.js) alongside it. The page starts empty, makes no network requests, has no microphone access and stores no history after you close it. **Export JSON before leaving.** A scorecard records human decisions. It cannot authenticate evidence, check Steamworks or publish a game.

## Start a review

1. Choose **Steam Playtest** or **Base game · private branch**. Enter the assigned numeric App ID and Steam build ID. Select Windows only or Windows and Apple silicon. Start a new scorecard whenever the app, build or tested platforms change. A Playtest file cannot authorize the base game.
2. Select **Record**. Choose **Pass**, **Fail** or **Blocked**. Use **Blocked** if a prerequisite prevents testing. Leave untouched checks unreviewed. Give each observation a date and an evidence reference such as `QA-17`. Use 2–8 letters followed by a hyphen and a positive number of up to six digits.
3. Keep the corresponding report, build manifest, platform details, expected and observed behavior, measurements and responsible reviewer in an approved private location. Record only the reference and anonymous test slots here. Keep names, Steam identities, addresses, raw saves, voice, chat, credentials and keys out of the scorecard. Use consenting testers and expendable saves.
4. Select **Retest** after a change. A pass requires all conditions in that row and a fresh reference. Retests append to history. The latest result counts. A later issue reopens **Critical incidents**. Resolve every recorded failure or blocker and review incidents again before advancing. Record one complete cohort per measurement, including unsuccessful attempts, instead of adding favorable subsets.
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

The page checks the slot pattern and platform coverage for each pass. It cannot tell whether two numbers represent separate people or networks. [Loopback testing](RoomTest.md) and simulated membership do not verify these checks. Voice testing belongs on separately authorized hardware only.

## Launch, invites and full rooms

Launch, invites and capacity require individual scenario confirmations. Older backups retain their evidence in **History**. A previous pass without these confirmations needs a new review and evidence reference.

- **Launch and recovery.** On the [Steam Playtest](SteamPlaytest.md), verify that unavailable Steam, forced offline startup and an account with only the base game each prevent play. Check a successful launch with Steam initialized, matching App ID and subscribed Playtest access. Then interrupt connectivity after admission and complete a solo journey. For the installed **base game**, start with Steam closed and no internet, finish a journey and verify local progress after restarting.
- **Invites.** Test both Tokyo → Shiosai and Shiosai → Tokyo. Confirm that acceptance leads to the invited world. Start a solo Tokyo transfer ticket and note the current step. Separately decline, let the invitation expire and attempt a failed join. Confirm that the ticket survives each attempt.
- **Switching groups.** Accept an invitation during **Find public ride**. Repeat from an active group and cancel during **Connecting**. Check full, expired, incompatible and unreachable destinations. The current group should survive a failed destination check. The 90-second retry is for an actual refusal. With a valid destination, confirm a switch and fill its last place during the join. The check cannot reserve a slot. Verify the player can continue solo if admission then fails.
- **Capacity.** List 17 independent machine/account pairs with the refused guest last. Keep that tester on the same account and machine in both worlds. In each, collect measurements at 4, 8 and 16 passengers. Have guest 17 try to join the full room. Free one seat, then have that guest retry the same group within 90 seconds without restarting. Repeat the refusal separately and let the [90-second retry period](../Assets/Scripts/SteamLobbyPolicy.cs) expire. Verify that retry disappears and no automatic join occurs. Include an invitation from a full Shiosai room during a solo Tokyo ticket. Verify the ticket and current step after refusal and timeout.

## Voice privacy across floors

Follow the [separate voice procedure](Voice.md#check-nearby-voice-separately) only on authorized audio hardware with consenting testers. Check both directions. Keep one passenger in the B2 passage at Ōtemachi and another directly below on the B3 Tōzai platform, then aboard a stopped train there. Expect silence across the floor even if companion indicators remain visible. Reunite on the platform and verify that new speech resumes without replaying queued audio.

The Tokyo height cutoff is **3 m or more**. As a control, two walkers on the same long open transfer stairway at Tokyo Station or Shinjuku can still talk across that height difference while less than 12 m apart. At **12 m or more**, speech stops. Record outcomes without recording speech.

## Demo stamp copy

This **base game** check is separate from **Demo boundary**. An earlier scorecard with all 25 checks passed restores with this check outstanding. Keep both Steam build IDs and the change in stamp counts in the private report. Use the [associated demo](DemoDeployment.md) and the installed full game. A local QA run can rehearse the steps but cannot verify real Steam account isolation.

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
