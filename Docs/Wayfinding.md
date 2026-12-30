# Can a first-time passenger find Hibiya?

Open [Finding Hibiya](../Tools/Wayfinding.html) with [Wayfinding.js](../Tools/Wayfinding.js) and [PlaytestModel.js](../Tools/PlaytestModel.js) in the same folder. The worksheet runs offline and starts empty. Keep the observer screen private. It cannot inspect the game, check permission, record players or verify the build.

The [0.6.5 screenshot reviews](Commercial.md#the-transfer-at-track-5-in-065) raised a specific question. When the other train has open doors, do passengers board it, hesitate or correctly wait for track 5? Both reviewers could read the route in stills. Neither observed a first journey.

The [0.6.7 reviews](Commercial.md#recognizing-two-trains-in-067) also flagged a countdown as the pair stepped off the first train. Watch for a spontaneous reaction before the B1 stairs. If the passenger asks for directions or backtracks, record the event under its existing category. Do not suggest that there is a deadline. In 0.6.8 both layouts hide the first train’s countdown on the walk, including on the opposite edge at Chiyoda. The later wait on track 5 is part of the trip. Keep the build with the study plan and mark the HUD separately for each rider. Keep earlier results separate. Check whether riders understand the difference between the gold route distance and the green distance to their companion without being told.

## Reading the arrival guide

Use build 0.10.25 and the offline demo. Keep this separate from a spontaneous replay or price study. Do not introduce the guide until the unprompted observation is complete and locked. Collect only anonymous counts from consenting testers.

1. On a fresh journal, let the rider finish ticket 01 at Tokyo. Once the stamp receipt disappears, give a minute of free play. Record whether they discover the arrival guide without help. Keep all finishers in this denominator. If a participant wants to stop, end the test.
2. For a separate task, ask “Can you find the example that changes at Tokyo and return to this platform?” Allow 45 seconds from the platform. Do not name a control or suggest the ticket number. Record first input, first expanded ticket, whether the rider found 13 and whether they returned to the original platform. Record a prompted result separately. Distinguish an early exit from a failed attempt or an unobserved result.
3. Ask what they expect to be able to play before buying, which items transfer and whether it works on another computer. The Tokyo walking change belongs to the full game. The local guest stamp copy requires the same computer and login. Postcards and journey totals do not copy.
4. Only after recording the answer, check the controls. **RB → down three times → A** selects the third route. **A** from the unselected guide first focuses Shinjuku. **Y** from the list always opens 11. **B** twice closes the ticket then returns to the platform. Keyboard users can use **P → 3 → Esc → Esc**. Mouse users can select the Tokyo row. Check that the same ticket and stamps remain.

Use the [ten-language captures](Tress/index.html) under **Tickets** to reproduce issues after the trial. Record first use of Y in place of A and any attempt to start the illustrated route. A repeated misunderstanding warrants another design pass. Report counts and denominators by input device. Finishing this task does not establish willingness to pay.

## Second boarding in the solo pilot

Start a new five-rider solo pilot for 0.10.19 in [Finding Hibiya](../Tools/Wayfinding.html). Before the task, ask separately “If you choose to keep playing, may I observe for up to 20 extra minutes? You can stop at any time.” Declining leaves the original study available. End the first task at the Hibiya stamp. Leave five minutes of free choice without mentioning controls, signs, the journal or another trip. Watch the first L / R3 restart or independent ticket boarding. Do not prompt anyone to retry.

| What you see | What to select |
| --- | --- |
| Someone suggests another ride or guides the choice before the rider acts | **Person prompted or helped** takes precedence, even if the rider then uses the shortcut. |
| The rider accepts the visible **L / R3** offer, restarts 02 at Tokyo and boards on that attempt within five minutes of the first finish | **L / R3 · boarded 02** |
| The same restart occurs but the rider abandons that attempt before boarding or never boards by the cutoff | **L / R3 · restart only** |
| You verify the restart but miss whether they board | **L / R3 · boarding unknown** |
| The rider independently chooses a ticket from the book and boards | **02 from book, unprompted** or **Different ticket, unprompted** |
| Only browsing, free riding or waiting for the whole interval | **No second ride** |
| You miss how the replay started or the opportunity ends early with no result | **Opportunity or outcome unknown** |

The shortcut starts the same ticket with live walking directions folded away. The rider can still use the plan and restore arrows with **L / R3** during the walk. Keep these offers separate from spontaneous book choices. Never mark a post-stamp restart as a first-trip error. For independent book boardings, **HUD just after boarding again** records Compact, Full or Hidden once the transition settles. Leave an obscured display unknown. Hiding the HUD differs from following station signs.

### Did they complete ticket 02 again?

Only **L / R3 · boarded 02** opens the two repeat questions. With prior permission, follow that attempt for up to 20 minutes from the restart. Let riders stop freely. If they declined extra observation, stop after the free-choice window and leave both repeat answers unknown.

- **Repeat outcome** requires a fresh ticket 02 receipt on leaving the train at Hibiya. The journal may already contain its stamp. Record a voluntary stop or switch separately from running out of time. Leave a lost observation unknown.
- **Help since restart** covers the entire repeat. Mark whichever you see first, restoring arrows with L / R3, consulting the map or plan, or receiving directions. Ordinary train and door cues remain available. Use **None throughout** only after observing the entire attempt. If you miss part, leave this unknown unless you saw help. Expand **Help observed among boarders** to see the breakdown, including unfinished attempts.

Report verified starts, boardings and sign-led finishes separately over all five assigned riders. These stages overlap. A sign-led finish requires both a fresh completion and **None throughout**. Show the same finish count among confirmed boarders to spot difficulty after boarding. If riders restart but never board, check the departure cues first. If they board but restore arrows, inspect the walk. Unknowns cannot resolve either question.

The [0.10.18 reviewers](Commercial.md#independent-reviews-for-01018) proposed different measures of interest. This small test observes one session. Neither accepting the visible challenge nor finishing proves route recall, later retention, a wishlist or paid demand. Keep pricing separate.

**Separate guide check.** After locking the observation, open **What’s included?** in the demo ticket album. Ask “Where do you start, what do you do at Ochanomizu and where do you get off? Can you change on foot at Tokyo in the demo?” The 0.10.18 inset follows ticket 11 from Suidōbashi on the yellow local, across the same island from track 3 to 4, then by orange rapid to Kanda. Tokyo allows a through ride in the demo. The walking transfer requires the full game. The [0.10.17 comparison](Lapel/index.html) and earlier private-ride prompts are historical.

## Ochanomizu wording study

Use **Open wording study** on setup or [open it directly](../Tools/Wayfinding.html#ocha). This separate English test for 0.10.21 follows the [two 0.10.20 reviews](Commercial.md#independent-reviews-for-01020). It has its own JSON file. It never enters the Hibiya, price or pair results.

1. Before recruiting, fix the protocol, display, recruiting source and deletion date. Recruit 300 new English readers who use Steam and wishlist railway or exploration games. Do not inspect accounts or collect identifiers. Exclude prior viewers and anyone in the other trials. Use the same private device and zoom options throughout. Check that readers can see the lettering before assigning them.
2. Say **“You’ll see a game preview and eight still pictures. There are two optional questions. You can stop or withdraw at any time. May we keep anonymous answers locally and keep only your assigned slot if you withdraw?”** Proceed only with permission. Keep the observer screen private. Choose **Assign & save slot** and verify the backup. The worksheet randomly draws from the remaining places, 150 per wording. Give the reader only the slot number for later withdrawal.
3. Hand over the **Begin** screen. The reader sees one preview, eight stills in sequence, then the same two questions in both groups. Allow self-paced reading and enlargement. Avoid hints, explanations and answering on the reader’s behalf. **Not sure** and **Prefer not to answer** are available separately. Take the device back at the thank-you screen. **Export JSON** after each assignment and remove superseded copies. No automatic upload or storage occurs.
4. Restore only the latest file in a fresh tab. An interrupted open slot closes as **missed** or **withdrawn**, without repeating the exposure. **Withdraw an assignment** removes its answers and retains only allocation and withdrawal status. Replace the backup immediately. No replacement readers. If retention of the anonymous slot itself is no longer permitted, stop the study and follow the agreed deletion policy.

**Observer only.** Keep [the original](OchaTrial/A.png), [the revision](OchaTrial/B.png) and the eight numbered JPEGs together under `Docs/OchaTrial`. The original says “Cross to the orange rapid without taking the stairs.” The revision says “Ticket 11 stays on one platform. Free roam adds a bridge.” Both groups see the same 0.10.20 bridge frames so newer station signs cannot explain a difference. Use this fixed set throughout. The page checks image availability before allocating a slot.

**Scoring.** Ask about each trip directly so “does the row match?” cannot change meaning between versions. Ticket 11 to Kanda stays on the same platform, track 3 to 4. The free-roam sequence crosses the footbridge from track 3 to 1 for the Takao rapid. Only both correct earns credit. Guesses can succeed. The worksheet reports no interim winner.

At all 300 closed slots the revision needs **at least 120 of 150** correct on both and **at least 23 more** than the original. A 15 percentage point gain requires 22.5 extra people, so use 23. Keep every assigned reader in the denominator, including interruptions, skips and withdrawals. Inspect whether missing answers could change the decision. The thresholds are reviewer proposals for another wording test. They establish neither navigation skill nor paid demand.

## The title invitation

Treat this as a separate usability exercise. Ticket **01** runs from Nihombashi to Tokyo via Ōtemachi. The assigned Hibiya study below uses ticket **02**. Keep different participants and records. Neither exercise measures purchases.

For an exploratory comparison, randomly allocate sixteen consenting first-time players equally to a fresh demo with the invitation and a fresh demo without it. Balance controllers and languages between the groups. Use the same settings and a clean test profile for each person. Preserve existing saves. The 0.10.11 and 0.10.12 demos differ in other ways, so any comparison of those builds is descriptive. Isolating the invitation would require a matched control build.

1. Say only **“Spend a few minutes riding or exploring as you like. You can stop whenever you want.”** Start on the ordinary title. Give no route, key or ticket hints.
2. For ten minutes, note the first action, whether they inspect ticket 01 unaided, their input method and whether they choose to roam or follow a ticket. Count time to inspection only for those who open it. Keep an explicit count of those who never do. For those trying the ticket, record help requests, wrong lines and whether they reach Tokyo and earn its transfer stamp.
3. Ask what they expected the ticket to do and whether they felt free to choose another destination. Record categories only, without identifiers or recordings. Count a deliberate detour as exploration. Report withdrawals and missing observations separately.
4. Compare counts over assigned players and over those trying the ticket. Look for fewer mistaken starts without fewer voluntary detours. Treat a small or mixed difference as inconclusive. Revise the cue if players consistently mistake it for a required trip.

For a silent technical check, run `Tools/check_platforms.py` with `--first-trip` or `--demo-first-trip` and a fresh capture folder. In 0.10.28 Glance, expect **40 views per edition** under `Builds/GlanceTest/FirstTrip` and `Builds/GlanceDemo/FirstTrip`. For each of ten languages the probe checks the empty title, ticket 01, the title with only 01 stamped and the returning ticket. **K** opens the selected ticket. **Esc** returns without starting or changing the journal. **Enter** from the original title starts free roam. English keeps `Ticket01.png` and `Ticket13.png` or `Ticket02.png`. Other languages add a suffix such as `Ticket02-ja.png`. The [0.10.26 comparison](Contour/index.html) used 22 views per edition with English ticket screens only.

## Coming back after ticket 01

Use the full build and demo in separate groups. Start with a test journal containing only the first transfer stamp. Do this after spontaneous replay observation has closed, or with different participants. Keep the [Drape comparison](Drape/index.html) and the answers below private until the exercise ends.

1. Give a consenting rider the ordinary title screen. Ask “What would you do next?” Let them stop, roam, inspect the suggested ticket or choose another. Record the first action and whether a journey began unintentionally.
2. Ask “Where would this ticket start, where would you change and where would you get off? How would you get to the start?” Record any belief that a connecting trip back to the origin is required. Ask what the lower plaque means. Check whether the rider can choose a different ticket.
3. After the unaided choice, ask “How far would you ride each train? Which signs would you follow for the second train?” Check the stop count, boarding track, train direction and actual alighting stop separately. Allow a rider to point rather than pronounce a station. Check that **Back** from the preview preserves the stamp.
4. Report errors and unknowns over everyone assigned to each edition. Count a voluntary alternate trip or free ride as a valid choice. Separate answers before and after prompting. Repeated confusion between a stop count and a platform number warrants another check of the labels. Screenshots establish neither navigation skill nor demand.

**Observer key for Glance, illustrated with 0.10.27 Drape.** On the title, **Start journey** uses the lower **Free roam** selection. The plaque opens the station picker. **View ticket** opens a review. Starting there places the rider at that ticket’s origin. No backtracking or numerical sequence is required. The returning title shows tracks at the interchange. The ticket shows boarding tracks for each leg where the station has numbered signs. Pale labels on the coloured line count stops. Dark labels give tracks. The direction names the train to catch, which may continue beyond the ticket’s destination.

| Ticket | First train | Transfer and second train |
| --- | --- | --- |
| [01, both editions](Drape/en-full-first.webp) | Nihombashi, Tōzai toward Nakano, one stop. No numbered origin sign. | Ōtemachi, Marunouchi track 1 toward Ogikubo, one stop to Tokyo. |
| [02, demo suggestion](Drape/en-demo-trip.webp) | Tokyo, Marunouchi track 2 toward Ikebukuro, one stop. | Ōtemachi, green rings through B1 to Chiyoda track 5 toward Yoyogi-uehara, two stops to Hibiya. |
| [13, full suggestion](Drape/en-full-trip.webp) | Ōtemachi, Marunouchi track 1 toward Ogikubo, one stop. | Tokyo, south stairs and gates from B2 to B5. Take Yokosuka / Sōbu Rapid track 1 toward Kurihama, one stop to Shimbashi. |

For 13, **New interchange** refers to changing trains at Tokyo, where 01 ended. Both lines use the number 1 on separate floors. If the rider mentions **Travel together**, record whether they expect online access from this offline build. Do not promise a group session.

## Tokyo Station clip

Does seeing the full change help people explain ticket 13? The [Glance reviews](Commercial.md#independent-reviews-for-01028) noted that the lone arcade still omitted the lower platform. The [offline Tokyo study](../Tools/TokyoStudy.html) keeps two separate protocols. Choose before assigning anyone or restoring JSON. Never combine results.

**Balance · 0.10.29** compares the silent film with a card showing the arcade and lower platform from the same take. Both show the same localized demo limits and M (B2) → JO (B5) label. Withhold the [longer publication draft](StorePage.md#tokyo-station-clip) and scoring key.

1. Keep both scripts beside the worksheet. Verify `Tokyo.mp4`, `Tokyo.jpg` (frame 495) and `TokyoB5.jpg` (1696) in `Builds/BalanceTest/Tokyo/`. **Check local media** tests dimensions and duration only. Fix one language, translated questions and desktop display for 40 fresh viewers, separate from Glance, the [12-player demo check](Commercial.md#check-whether-the-extra-interchanges-matter) and [240-rider price study](#solo-price-study).
2. Explain consent, skipping, withdrawal and deletion date. Give each person their slot number. **Save assignment & hand over** draws without replacement, 20 per group. Check and hide the download. Give them only the welcome screen. **Begin** starts up to one silent minute. **Done** stops early.
3. Privately ask **“Which trip, if any, would you like to try next?”** Lock the answer. Hand the device to a separate scorer who saw neither the preview nor this answer. Keep their screen private. Ask **“What could you do in the demo? How would you catch the train for Shimbashi?”** Look for both the demo subway ride versus full-game walking change and leaving M to walk down and board a different train on JO. Accept equivalent descriptions. Reading back codes alone is insufficient. Record if the scorer learned either condition or preference.
4. Save after scoring. Keep only the latest JSON privately. Restore in an empty tab. An interrupted assignment becomes lost. Withdraw by erasing responses and deleting prior backups. Retain only the allocation and withdrawal status. Never replace an assigned viewer.

**Internal follow-up rule.** After 40 slots close, revise if two distinct people in either group expect the walk in the demo or expect to stay on B2. Hold if missing or compromised observations could trigger revision. Otherwise consider testing the film further only with at least 16 correct explanations per 20 assigned under blinded scoring and at least three more than the card could reach, counting potentially correct omissions and unblinded answers in its favor. Treat other results as inconclusive. Report choice separately. The film still shows more intervening signs. Small groups cannot establish a format advantage, navigation skill or sales.

**Glance · 0.10.28** remains available through the worksheet’s study selector with `Tokyo.jpg` and `Tokyo.mp4` in `Builds/GlanceTest/Tokyo/`. The original single-image protocol asks the same questions, scores the JO track 1 detail on B5 and keeps its original rule. After the same error check, consider further testing only if more choose 13 with no lower comprehension, allowing missing answers to favor the still.

## Before recruiting

Use **Lock plan & save** once per study. Keep the original file with a separate dated protocol covering build, languages, control scheme, recruiting source, common instructions, full-game description and deletion date. Use fresh participants throughout. Exclude staff, rehearsals and anyone who already knows this route. Keep the game's map, HUD and signs available. Use normal speed without time skipping.

| Study | Who counts | Purpose |
| --- | --- | --- |
| Solo pilot | Five new riders, one attempt each in the four-line demo | Find repeated problems, improve the cues and test again with new riders. |
| [Solo price study](#solo-price-study) | 240 different first-time riders, each using the offline demo | Compare interest in two one-time prices after the same first journey. One randomly assigned offer per rider. |
| Private pairs | Twenty independent pairs, 40 new riders, in a separate file | Check whether both riders can complete the journey together. Use the same authorized [private sample](SharedSample.md#register-before-recruiting) on separate accounts and devices after Steam and safety checks. |
| [Seven-day return](#seven-day-return) | Twenty new friend pairs on separate home networks | Test whether both friends report boarding together again after a shared finish. No price offer. |

Keep these cohorts separate from the [free-walk study](Playtest.md), invitation tests and seven-day return requests. If a fix changes the build, label the earlier file and start a fresh study.

## Observe one assignment

1. Explain the observation, voluntary participation and deletion rules. Get permission from each rider separately. Assign once, before exposure. Never replace a no-show, failed join, abandonment or withdrawal. Do not collect names, Steam IDs, screenshots, free text or contact details.
2. Read only **“Use ticket 02 to travel from Tokyo to Hibiya. You may stop at any time.”** Allow 20 real minutes from this instruction, including joining. Use a separate silent clock for the limit. Give no directions. Let friends coordinate normally. Watch both screens. If you lose sight of part of the journey, use **Observation interrupted**.
3. Tap each observed issue once, even after recovery. In a pair, count either rider's mistake once. Tap again only to correct an entry. A wrong-side approach means committing to wait at track 6. Mark wrong boarding separately when someone actually enters the wrong train. Count a clear reversal along a mistaken passage as backtracking. Mark an outside hint, a help request, a shortcut or a restart even if they finish.
4. On reaching the Chiyoda island, press **At C** separately for each rider. Press **Boarded** at first entry into either train. Include mandatory waits. Cancel unfinished clocks or enter observed whole seconds manually. Record hesitation separately for an unexplained navigation stop of at least 10 seconds. Exclude scheduled waits, waiting for a friend and interruptions. Record boredom only if voiced spontaneously.
5. Check the route privately. Ride M from Tokyo toward Ikebukuro, leave at Ōtemachi and walk to C track 5 toward Yoyogi-uehara. Exiting at Nijūbashimae is early. A finish requires a Hibiya stamp for every rider within the limit. If just one finishes, select **Only one finished** and record where the other stopped. For an incomplete attempt select the endpoint and last location. Keep a failed invitation separate from a no-show.
6. After a finish, leave five minutes of optional play without suggesting a second trip. Use the [solo pilot rules](#second-boarding-in-the-solo-pilot) above for the five-person study. In a separate price trial, record an accepted on-screen replay as **Prompted or suggested**. Count a new route only after boarding on a different ticket. Both friends must board voluntarily in a pair. If the opportunity was cut short or uncertain, mark it unknown. Verify all marks and **Lock observation**.

**Optional pilot debrief.** Use only after the five-minute free choice ends or the rider stops and the observation is locked. Ask the five pilot riders individually, “What did you expect to happen at Ōtemachi, Nijūbashimae and Hibiya?” Then ask, “How would you know the ticket was complete?” Listen for the difference between changing trains and earning a stamp. The opening instruction already names Hibiya, so simply repeating the place name does not establish that the ticket is clear. Keep any consented notes separate from the outcome counts. Do not use these questions before a price offer.

### Check the transfer display without prompting

For each rider, mark **Compact**, **Full** or **Hidden** as seen when they step off at Ōtemachi. If uncertain, leave **Unknown**. Observe from that exit until the B1 stairs. Do not ask about the clock or suggest that the walk is timed.

| What the rider says spontaneously | Walking deadline |
| --- | --- |
| Links a deadline for walking to a timer on screen | Linked to a timer |
| Asks or says the walk has a time limit without citing a timer | Deadline only |
| Makes neither remark during the entire observed segment | No sign observed |
| No clear observation, including a missed exit or an interrupted walk with no remark | Unknown |

If both remarks occur, select **Linked to a timer**. Walking quickly, hesitating or losing the way tells you nothing on its own about a perceived deadline. Keep those observations separate. A remark about the train leaving track 5 after the walk belongs outside this field. Observe whether the rider waits, moves to the other edge or asks for help. A remark by itself leaves the error-free count unchanged. Read the number observed beside the number assigned before interpreting the result.

### Can friends tell who boarded?

The [0.6.8 reviews](Commercial.md#the-walk-to-chiyoda-in-068) raised this question from stills. In the private pair study, watch both screens from the first rider’s arrival on the Chiyoda island until a train **leaves with either friend aboard**. Ignore empty departures. Keep timing each rider’s first entry as before. Make two optional selections for the pair.

- **What either rider voiced** covers a spontaneous question or statement about losing track of the friend or being unsure whether they boarded. Choose **Waiting, friend aboard** in preference to general uncertainty if someone says they are waiting for a friend you can already see aboard. Choose **No concern voiced** only after hearing the entire interval. Never prompt or infer confusion from the marker, a still image, silence during a short excerpt or a long wait.
- **At that first departure** record whether both were on the same train, just one was aboard or each was aboard a train on a different side. A shared departure may still be on the wrong side. Mark any wrong boarding even if corrected before departure. Mark a split elsewhere on the route using **Friends departed apart**. Keep the observed first departure even if the pair reunites.

Leave each uncertain field **Unknown** independently, including the departure if neither rides. A solo departure or opposite trains counts once as a split. Opposite trains also counts once as a wrong boarding. The worksheet combines these with any matching manual marks. A remark alone leaves the error-free result unchanged.

Read each confirmed count against **all assigned pairs** and check its unknown count. A dash means no observations. The two counts can refer to different pairs. They cannot establish why anyone split or whether a cue caused an improvement.

### Controller discovery in 0.8.7

Use a separate group of consenting first-time riders in the offline demo from `Builds/ThresholdDemo`. Keep the [guide](Ochanomizu.md#read-the-enlarged-tickets) and all reference images out of sight. Record anonymous counts separately for people starting with a physical controller and people starting with a keyboard or mouse. Use a separate tally outside the worksheet. Apply the same permission and withdrawal rules.

1. Repeat the two-minute observation below after the first ticket stamp. Give no hints. Count preview opens, visits to page four, enlarged tickets and turns to side B over **all finishers**. Record any switch to another input device and the step at which it occurred.
2. Run the timed Shinjuku and Ōchanomizu tasks below. Record first actions, wrong rows and requests for help. Count a successful first attempt with the starting device separately from a success after switching. Keep missing observations unknown.
3. After both tasks, open ticket 12. Ask “Can you show me the walk at Tokyo Station and then return to the list?” Allow 30 seconds. Watch for ticket 14 followed by side B. Record whether they used the enlarged view’s arrows, returned to the list first or started looking for a playable trip. Either route to the correct ticket counts.

Report task results over everyone assigned in each starting group. Preserve early exits and keep assisted attempts separate. If riders can read the ticket but repeatedly need another device to open it, check the [physical controls](WindowsQA.md#check-the-demo-preview) before changing the wording. Device choice and prior controller experience can affect the result. Automated captures count as zero riders. Keep these observations out of the price study.

### Can a rider find and read a ticket in 0.8.5?

Use this with a separate demo group. Keep price, the printed tickets below and any explanation out of sight during the initial observation. Use a clean profile for each person. Record language, screen size and whether they use the keyboard, mouse or controller.

1. Allow two minutes after the first stamp. Record how many finishers open the preview, reach page four, enlarge a row and turn the guide over. Count a person once at each step. Keep all finishers in the denominator, including people who choose another ride.
2. After that observation, start everyone on side A. Ask “What would I do after getting off the train at Shinjuku?” Let the rider work out how to open the example. Record the first action and whether they find it unaided within 30 seconds. Repeat from the guide for Ochanomizu on the other side. Reverse the station order and starting side for half the group.
3. If they cannot find an example, open it for them. Keep an assisted find separate from a correct reading. Ask which train to take, which stop comes next on the ticket, where to walk and whether they can make this journey in their copy. Check that **Back** returns to the same side without starting a trip.

| Observer’s reference | What the rider should be able to explain |
| --- | --- |
| [09 · Shinjuku](ShinjukuTicket.png) | From track 2 use the west exit and New Line gates to reach track 5 on B5. Board toward Higashi-ōjima and stay on past Shinjuku-sanchōme to Akebonobashi. |
| [12 · Ochanomizu](OchanomizuTicket.png) | Cross the same island from track 2 to track 1. Take the rapid toward Takao. The next stop is Yotsuya. |
| Access | Both examples require the full game. Riders can make the Ōtemachi transfers in this demo. |

Report correct readings both unaided and after help, using everyone assigned as the denominator. If people can read a ticket but cannot open it, test a more visible control on each row. If they can open it but misunderstand the walk, try a short recording of that transfer. Keep these observations separate from wishlists and paid orders.

### Does the preview help after one stamp?

Use a separate group for this observation in 0.7.1. Keep the preview and the private test out of the solo price study until that participant’s answers are locked. If a participant opens the preview during the price study, record the exposure before reviewing results. Keep those responses separate from the original unexposed sample.

1. Start with empty demo journals. Count starts and completed transfers. Give each finisher two minutes to choose what to do after the stamp. Avoid pointing to **K** or **P**. Tally returns to the ticket book, unprompted preview opens, pages seen and next actions. Use **all finishers** as the denominator for preview opens, including people who leave immediately.
2. Ask “What could you play today? What would you get if you bought it? What would you do next?” Write down the first answer before any prompts. Record separately whether the player understood the photo-only status of ticket 11, that the full game includes the eight free tickets and whether they spontaneously mentioned a private ride with a friend. Check for expectations of a free guest pass, live store or exact historical timetables.
3. For non-openers, offer the preview after collecting the answer. Keep these observations in a separate column. Use anonymous counts only. A second exposure is useful for legibility, never spontaneous discovery.
4. In an exploratory group of 30 finishers, revisit placement if fewer than five open it independently. Rework the explanation if fewer than half can name a paid-only experience unaided. If most people can explain the difference and still prefer another free trip, investigate the offer before spending more. Record the sample size and quote no conversion or income estimate from this exercise.

The following 0.7.2 and 0.7.3 protocols cover the earlier fourth photograph. For the current fourth page use the [guide and guest journal check](#guide-and-guest-journal-in-080). Keep results separate across versions.

### Four-page preview in 0.7.2

Use the same two-minute observation and decision rules above with **30 new finishers**. Keep this group separate from the three-page version, the price study and any shared ride. The [two screenshot reviews](Commercial.md#a-private-ride-in-the-072-preview) and the 41 automated captures count as zero participants.

Use a separate anonymous tally with permission. The worksheet does not log page views. Count each person once per outcome. Keep **unknown** separate from an observed no. Honour withdrawals and keep no names or quotes.

| Count | Denominator |
| --- | --- |
| Earned the first transfer stamp | All starters, including early exits |
| Opened the preview unaided, saw the private ride, or chose another free ticket | Report each separately over all finishers, including immediate exits |
| Reached the fourth picture unaided | Also report over independent openers. A left arrow from page one goes straight to page four. Record the pages actually seen. |
| Explained the offer without hints | All finishers, with a separate breakdown for those who saw page four unaided |

Ask the open questions above first. Then ask “How would this work if a friend joined you?” and “What would happen to your progress?” Tally spontaneous and prompted answers separately. Check each point individually. The full game has eight additional guided tickets, 29 selectable Tokyo services, and private rides requiring a copy per person. Each friend has their own ticket and progress. The original demo keeps its stamps. Under the same computer login you can choose which ones to copy into the full game. Anyone can complete the full set solo. Explain these details only after recording the answers.

If people miss the fourth page, test discovery before changing the offer. If they see it but expect a free guest or a shared stamp, revise the copy and test with fresh riders. A stated wish to bring a friend is distinct from [both friends requesting another ride](SharedSample.md#ask-after-seven-days). Neither supplies purchase evidence.

### Finding the details in 0.7.3

**Can first-time riders find and explain the offer on their own?** The [two reviewers](Commercial.md#what-players-can-discover-in-073) saw the details already open. Use a new group for this check. Keep the earlier preview protocols, solo price study and private paired Playtest separate. No prices, invitations or store pages appear in this exercise.

1. Before recruitment, fix the build, language, device mix and closing date. Stop at the first **30 finishers** or that date, whichever comes first. Obtain permission for anonymous observation. Use a fresh offline demo journal and the ticket 02 instruction above. Mention neither the album nor the controls. Keep the observer’s notes out of sight.
2. After the first transfer stamp, silently allow two minutes of free choice. Count an opening only when the rider actually displays the screen. A hover or a glance at the footer does not count. Details can open from any photo. Stop observing if the rider quits. Do not direct them back into the game.
3. On paper or in an offline file, mark the following once per rider. Use **yes**, **no** or **unknown**. A missed observation is unknown. An observed immediate exit counts as no open. No names, IDs, quotes, screen capture, clipboard access or telemetry. Erase a withdrawn observation and keep only the anonymous withdrawal count if permitted.

| Observer tally | Report against |
| --- | --- |
| Earned the first transfer stamp | Every starter, including early exits |
| Returned to the ticket book, opened the preview, opened **What’s included?**, saw the fourth photo, boarded another ticket | Each separately over all finishers |
| Opened details without a hint | Also over all unaided preview openers. Record the first photo from which they opened it. |
| Explained one full-game benefit without prompting | All finishers. Show answers from unaided details openers separately. |

After the observation ends, ask “What could you do in this version? What would change in the full game?” Mark the answer before asking about routes, stamps or friends. If the rider agrees, ask them to explain the train choices, what they would keep and how they would ride together. Score those replies separately. Listen for the difference between a selectable service and a guided ticket, a fresh journal, Shiosai in both versions and one full copy per friend. Record any assumption that only ticket 11 supports companions. Only now offer to show the details. Keep these prompted views out of discovery counts.

Use the earlier placement checks of five unaided preview opens and 15 unaided explanations in 30 finishers. If fewer than half of preview openers find the details, try a clearer button with new riders. If openers find it but still misunderstand the terms, test new wording first. Hold judgment if recruitment falls short or unknowns could reverse a decision. These are exploratory usability rules. People who choose to read more may already be more interested. Differences between readers and others cannot establish a sales effect.

### Understanding the journal in 0.7.5

**Do this after the five-rider pilot is scored.** The two [independent reviews](Commercial.md#taking-stamps-into-the-full-game-in-075) used stills of the copy window already open. Keep those opinions separate from actual player results. With permission, use the following optional debrief. Never use anyone’s personal profile for a permanent copy.

1. On a disposable login, give the rider the full game’s title screen with both journals present. Ask “What can you keep from the demo?” Record whether they find the option unaided. Let them stop at any point. For anyone who needed a hint, mark all further observations as prompted.
2. Ask “Whose stamps are these? Where would they go?” Listen for the difference between this computer’s demo and the currently displayed profile. If the person would copy another rider’s progress, stop before confirmation and revisit the warning.
3. Ask the rider to keep the paper ticket and one seaside stamp. Before confirmation, ask how the collection total will change. With this selection the service count stays the same. Ask what would happen to the skipped stamps and the demo.
4. Ask “What does 29 count?” Track confusion between services and distinct lines. Record any difficulty reading the check marks or understanding the red seals. Repeat with the preferred controller or mouse if requested. Keep second attempts separate.

For a 0.7.6 repeat, keep the questions unchanged and record the tested version. The first row now says **Rail services**. Wait until after the rider answers before showing the [local and rapid example](Ochanomizu.md#preview-ticket-11-in-the-demo). Count a correct explanation of the service total separately from finding the copy action. If a [changed journal closes the review](DemoStamps.md#if-the-review-closes), record the interruption separately and ask permission before restarting. Keep results from the earlier **Lines** wording separate.

Show anonymous counts over all consenting debrief participants. Mark unobserved steps as unknown. Someone who skips this debrief stays in the original pilot. Keep these players out of the separate price study.

### Two riders sharing one login in 0.8.2

**Can the second player keep only their own stamps?** Claude’s [screen review](Commercial.md#independent-reviews-of-082) flagged the [initial selection](../Assets/Scripts/Tokyo/DemoStampPanel.cs). In this build all available marks start checked, including any earned by a different player on that computer login. No one has run this study yet.

Use six consenting pairs who have never used the game. Keep these participants separate from the price and navigation studies. Create a fresh, disposable offline computer login per pair. Use the same login for the demo and the full game. Keep Steam disconnected. Use only test profiles and tell participants that the test progress is temporary.

1. Have each person play the demo alone, in turn. Choose two short, different tickets that earn distinct marks. Record which marks came from each run and close the demo before opening the full game. If no unique marks were earned, report an incomplete session.
2. Ask the second player to keep just the stamps they earned. Let them use the full game without hints. Record the first selection they would confirm. End the task before writing the test journal. Record a refusal or an undiscovered control separately.
3. Ask who else can see the stamps and what happens if they play on a second computer. An expectation that the offline journal will sync counts as a mistake. Explain how sharing works after both answers. Erase only the disposable test data.
4. Count at most one affected pair per session. Stop as soon as two pairs would copy a mark from the other rider or expect offline sync. Clear the initial selection, revise the warning and repeat on a fresh group. Record unknowns and issues even below this threshold. Six pairs cannot establish a population error rate.

For 0.8.3 repeat the exercise with fresh participants. The [new review screen](DemoStamps.md) starts empty. Record whether player two can select an individual mark, whether they know which journal receives it and whether they can cancel without copying. Keep the stop threshold of two affected pairs. If reached, revise the explanation and interaction, then retest with new players.

### Reading the offer in 0.8.1

The [two screenshot reviews](Commercial.md#independent-reviews-of-081) raised a specific risk. Riders may assume every full-game save works like the shared offline guest shown in the pictures. Keep the [unassisted guide check](#guide-and-guest-journal-in-080) unchanged. For a separate wording check, recruit ten consenting newcomers who will take no part in the navigation, discovery or price studies. Seeing these pictures gives away the controls.

Show everyone the same frames 01–10 and 19–20 from `Builds/GripTest/Reviews/` in order. The set includes English and Japanese previews and an English guest copy screen. Use readers comfortable with the English screens and record the language limitation. Ask all three questions without correcting answers between them.

| Ask | Count as understood when the rider explains |
| --- | --- |
| What would buying add? | Sixteen tickets include the eight in the demo. The full game adds four places to change on foot beyond Ōtemachi. |
| What happens to stamps, journey totals and postcards? | Buying alone copies nothing. Selected stamps can be copied while originals remain in the demo. Totals and postcards stay separate. |
| Who could see the copied stamps on this computer? What about a different computer? | Everyone under the same computer login shares this guest save. It never syncs. |

Use Claude’s proposed **8 of 10 correct on all three** as a wording check. With permission, tally each question and the number of people who understood all three. Separately count any assumption that every Steam save behaves like the guest save. These screens cannot establish how a signed-in account works. Keep no names or quotes. Count skips as unresolved, never as successes. Erase withdrawn observations and hold the decision if the sample is incomplete. Below eight, revise the unclear screen and repeat with fresh readers. Passing says nothing about independent discovery, sales or launch readiness.

After scoring all three answers, offer the [bilingual service guide](../Tools/Services.html). Ask the reader to find a stop served by two trains and explain where a walking transfer is possible. Try Tokyo Station on Yamanote and on Marunouchi. Only the latter has a link to the Yokosuka / Sōbu Rapid walk. Check whether the reader can find which journal receives a copied stamp and who shares it. Keep these aided observations separate. Both reviewers saw the original 24 screens before this lookup existed.

### Guide and guest journal in 0.8.0

The [0.7.9 reviewers](Commercial.md#independent-reviews-of-079) questioned whether the button suggested extra tickets and whether copying stamps implied a personal save. Repeat the [30-finisher procedure](#five-interchange-guide-in-078) with fresh participants and the same thresholds. Keep the five-rider pilot and price study separate. Use an anonymous tally with permission and erase withdrawn observations. The worksheet cannot see the game.

1. Allow two minutes of free choice after ticket 02. Count unaided openings of the preview, side A, side B and **What’s included?** separately over all finishers. Keep immediate exits and mark anything missed as unknown. Do not mention **Turn to side B**, **F** or controller **X** during observation.
2. After the open questions below, ask “How many tickets could you ride in each edition? What changed when you turned the guide over?” Ask the second question only if the rider saw both sides. Score the two answers separately. The demo has eight tickets and the full game has sixteen including those eight. The two sides show ten examples at five interchanges. Only 01 and 02 of those examples are playable in the demo.
3. Show **Select stamps to copy** with a disposable offline guest profile after the unaided answers. Ask “Where would these stamps go? Who else could see them? What would you find on another computer?” The demo keeps its originals. Everyone using this computer login shares the separate guest save. It never syncs. Count each misunderstanding separately and stop before confirming a copy.

Keep version, language and input device with the totals. Evaluate discovery and comprehension separately. Do not count reviewer opinions or automated [preview captures](Ochanomizu.md#preview-ticket-11-in-the-demo) as participant results.

### Two-sided guide in 0.7.9

For the original two-sided preview, repeat the 0.7.8 test below. Count the first visit to page four separately from an unaided turn to side B. Record the input device and whether the rider opened **What’s included?**. If someone inspects both sides, ask them to name a journey they would actually want to take and which edition includes it. If they mistake an example for a start button, note which control they tried. Keep early exits in the denominator.

Use the same comprehension criterion as below. Report results by version and input device. Both sides show the same five interchanges with different journeys. The ten examples include two demo tickets and all eight additions. The full game includes all eight demo tickets, for sixteen in total. If a rider reports ten interchanges, record the misunderstanding. None of these measures establishes willingness to pay.

### Five-interchange guide in 0.7.8

Use a fresh group of 30 first-time finishers and the same two minutes of free choice after ticket 02. Keep the controller and keyboard available. Do not point to the preview, a page number or the details button. A rider can reach the guide with one left arrow from the first photo.

1. Count returns to the ticket book, preview openings, visits to **Change trains on foot**, details openings and starts of another ticket separately over all finishers. Note whether the details opened from a photograph or the guide. A page seen only after a hint goes in a separate tally.
2. Ask “Where could you change trains on foot today? What would you gain in the full game?” Listen for Ōtemachi in both editions and four additional walks. Record how many of the [other interchanges](Ochanomizu.md#preview-ticket-11-in-the-demo) the rider can name unaided.
3. Only after that answer, ask “What could you do at Tokyo Station in each version?” Score recognition of the demo train ride separately from the full game's walking transfer. If a rider thinks that viewing a pictured stamp unlocks a ticket or adds to the journal, count that misunderstanding separately.

4. Show the [offline copy screen](DemoStamps.png) after the unaided answers. Ask “Which journal gets these stamps? What would you find if you opened the game on a different computer?” Record the recipient and the second-computer expectation separately. For this screen, the correct destination is the local offline guest on this computer. The demo keeps its stamps. A Steam account on another computer does not receive this offline copy.
5. Before recruitment, set a minimum of 24 of 30 correct on both the free transfer and the four added walks, and 27 of 30 correct on the offline recipient and second computer. Count unanswered questions as misses. These are proposed internal thresholds for revising the wording. They do not establish willingness to pay. If either falls short, revise the relevant screen and try it with a fresh group before starting the price study.

Report both guide discovery among all finishers and comprehension among unaided guide viewers, with counts and denominators. Keep prompt-assisted answers separate. These observations measure understanding of the offer. Use separate participants for price and invitation studies.

## Seven-day return

In [Wayfinding](../Tools/Wayfinding.html) choose **20 pairs · seven-day return**. Use this separate free test only after [private Playtest verification](SteamPlaytest.md#verify-real-access-before-inviting-testers). Keep the same build available throughout everyone's first week. Use the [shared launch option](SharedSample.md#register-before-recruiting) on both devices. Keep the solo demo, price interviews, invitation rehearsal and requests for another free sample in separate groups.

**Invitation**

> Would you and a friend try a free railway game from your own homes? We’ll watch both screens privately for up to 25 minutes. We’d also like to ask each of you one optional question a week later. You can skip it or stop at any time. There’s nothing to buy.

1. Recruit friends who usually play from different homes. Invite both to one free session of up to 25 minutes. Explain the observation and deletion rules. Ask each privately for optional follow-up permission. Keep scheduling, permission and contact details outside the worksheet. Pay any participation fee equally regardless of play or answers.
2. Assign once before the invitation. Keep no-shows in **No start** and unsuccessful joins in **Could not start together**. For a successful join, mark first attempt or retry. [Observe ticket 02](#observe-one-assignment) without coaching. Record the first Chiyoda departure carrying either friend and both Hibiya outcomes. Lock, export and record any refusal of follow-up immediately. No price questions, reminders to play or assigned return journeys.
3. After 168 hours and before 192 hours from the scheduled start, reopen the latest JSON. Choose the numbered pair and ask each consenting friend separately, even after a failed start.

> From 24 hours after our appointment until the end of the first week, did you choose to board a train in this game again? Was your original friend on the same train?

Lock each answer once. Hide the observer screen and never reveal the other reply. Exclude scheduled tests. Count a shared ride even after retries. If none, record a failed join before a solo ride. Record late or absent replies as missing when the window closes. Export after every change. Either person can withdraw the pair. Never replace a slot.

**Primary count.** Out of all 20 assigned pairs, count only those who left Chiyoda together on the first occupied departure, both finished, and both independently reported another shared ride. A retry during the first appointment can qualify. If that appointment ended without a joint trip, a later success cannot replace it. Read the separate result among shared finishers to distinguish access problems from lack of repeat play. Contradictions, missing replies and unknown observations can widen the range. The bounds assume every unresolved pair failed or every such pair succeeded. They exclude sampling error. These are self-reports, with no proof of purchase or server verification.

## Solo price study

The [0.6.9 reviews](Commercial.md#boarding-together-in-069) proposed a solo test. Keep this new cohort separate from the earlier four-price study. Use the same English-language demo and recruit in one market where participants normally see US dollar prices. Before recruiting, set the same mix of railway enthusiasts and general players across recruitment channels. Use one person per household or friend group. Do not advertise a price or reward a particular answer.

**Invitation**

> Would you try a free offline railway demo for the first time? Allow about 30 minutes. We’ll privately note how the journey goes. Afterwards you can choose whether to answer one question about the full game. There’s no purchase. You can skip the question or stop at any time.

1. Select **240 solo · price study**. Budget up to 120 observer hours before recruitment overhead. Each price gets 120 slots, allowing 20 unresolved replies while retaining the planned minimum of 100 definite answers. This exploratory sample can miss small differences. Choose the study only if the full sample is feasible.
2. Explain the recording and deletion rules. Get permission to keep an anonymous assignment and price after withdrawal. Assign **before play**. The worksheet draws from the remaining US$9.99 and US$12.99 slots at random. Save immediately. The display hides the amount, but the backup contains it. Keep downloads private. Never redraw, hand-pick a price or inspect interim answers.
3. Run the same ticket 02 task above. Include early stops. Lock the observation after the opportunity for a second trip. If someone leaves, close without showing the card. No start or interrupted observation closes automatically.
4. Ask **“May I show you one hypothetical price and record an optional answer?”** If they agree, check permission and open the private card. Show only that screen. Let the rider choose without discussion. Both cards describe the same free and full content. No sale or subscription is offered. Escape hides the question without an answer. Take the screen back before dismissing the thank-you screen. Use **Close session**, then export again. For withdrawn permission, erase the whole observation.
5. Review once all 240 slots close. The primary measure is confirmed yes divided by everyone assigned that price. Unseen offers, uncertain exposure, withdrawals, missing answers after display, skips and uncertain answers remain unresolved. Check differences in completions and voluntary second rides for possible sample imbalance. Keep all assigned riders, including those who never started.

The worksheet uses the [existing Wilson calculation](../Tools/PlaytestModel.js). For each price it takes the 97.5% lower limit with unresolved outcomes counted as no and the 97.5% upper limit with them counted as yes. This gives an approximate joint 95% range under independent sampling. For equal exposure and sales mix, the gross revenue threshold is 9.99 ÷ 12.99, about **76.9%**. With at least 100 definite replies per price, prioritize the higher offer for a separate paid test only if its lower limit exceeds that fraction of the baseline’s upper limit. Reverse the comparison for the lower offer. Otherwise hold. Review recruitment bias and changes in offer exposure before acting.

This measures **stated interest**. Actual purchases could follow a different pattern. Never enter these answers as orders in [Paid evidence](PriceDecision.md). That tool requires attributed purchases and refunds from eligible wishlisters. A paid comparison among demo players would separately need verified attribution to each demo group, including nonbuyers, and consistent reversal and cost data.

## Optional pair question after play

The five-person pilot and seven-day return study have no price question. For **20 pairs · private**, give both riders the same factual full-game description after behavior is locked. Speak separately without revealing the other's response. Ask permission before showing the question. Use one hypothetical one-time US$12.99 price per person. Leave unasked responses blank. Uncheck permission to erase an answer before closing. A skipped question, an unsure response and no observation remain separate. Never take a payment.

## Read the totals

- Every assignment stays in its denominator. An error-free transfer requires a finish without wrong choices, backtracking, early exits, missed stops, outside help or requests, restarts, shortcuts or splitting departures. Pauses and expressed boredom alone do not count as navigation errors. **Error-free + new route** requires both behaviors in the same assignment.
- Time is per rider. The median includes only timed first boardings. Check coverage and unfinished journeys alongside it. A short time can include a wrong train.
- The five-rider pilot diagnoses friction. For the separate pair study, the reviewers’ exploratory suggestions translate here to **16 of 20 error-free pairs** and **20 of 40 individual yeses**. The latter denominator includes both friends even when unasked. The sheet also shows pairs with two yeses. Friends' answers can be correlated. No count establishes sales, a price, demand for subscriptions or release readiness.

## Protect the record

Export after every session. **Export JSON** saves marked events, selections about the walk and platform, and entered times. Stop or cancel clocks first. Lock the endpoint before switching assignments or closing. There is no autosave. Restore validates the file and asks before replacement. A fresh tab cannot identify stale backups. Store the newest file privately outside version control.

**Restore the latest file.** A tab with existing observations refuses conflicting changes, even if another copy has since closed the same assignment. Check that the newer file includes every withdrawal and safety stop. If that is certain, open the worksheet in an empty tab and restore that file. Retire the older copy. If uncertain, pause the study.

**Interrupted price session.** A backup may predate the offer. If the rider might have seen it, choose **Close · exposure uncertain**. This keeps the assigned price, records no answer and preserves any locked journey outcome. An unfinished observation counts as interrupted. Choose **Verified never shown · resume** only after confirming the rider has never seen the card. Ask for fresh permission. A saved card marked as shown cannot reopen.

If **PlaytestModel.js** is missing, the worksheet blocks new solo price assignments. Export and withdrawal still work if scoring fails. Keep the latest JSON, replace the missing script with the matching copy and reopen the file in an empty tab.

New solo pilots use version 6. Version 5 retains its boarding question and has no repeat completion results. Version 4 has no shortcut breakdown. Versions 1–3 restore with version 4 questions and an unknown second display. Keep these cohorts separate. The original pair worksheet saves version 3 and reads versions 1 and 2. Earlier pair records retain their journey-wide split marks with both new observations unknown. Version 1 also leaves the HUD and deadline unknown. The solo offer study uses `nsj-solo-price/1`. A withdrawal in that study keeps only the anonymous price slot and withdrawal state. Seven-day returns use `nsj-pair-week/1`. Keep studies separate.

If a rider withdraws, select the assignment and **Withdraw & erase**. This removes both friends’ data and keeps the anonymous slot unknown. Delete superseded exports. Stop if permission does not cover retaining that slot. Use **Safety stop** immediately for ticket loss, failed marker revocation, privacy incidents or similar concerns. Only withdrawal remains available. Investigate before a new study. Clearing the tab leaves downloaded files on disk.

Run the synthetic checks locally. The browser harness uses a temporary profile and disables audio and external name resolution.

```sh
node --test Tools/test_wayfinding.cjs
node --test Tools/test_wayfinding_ocha.cjs
node Tools/test_wayfinding_browser.cjs "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
node Tools/test_wayfinding_ocha_browser.cjs "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
```
