# Can friends recover after missing a train?

Open [Missed connections](../Tools/Reunion.html) locally with [Reunion.js](../Tools/Reunion.js) alongside it. No server, account or network connection is needed. The worksheet starts empty. This is a separate pilot from the [eight-pair consent trial](Companions.md#observer-protocol).

## Lock the plan before recruitment

Use eight new pairs with the guide. If you have two otherwise matched configurations, you can instead compare eight guide pairs with eight using the earlier HUD. Verify both configurations yourself. This tool cannot change the game. Keep the build, language mix, invitation method, text permissions, devices and conditions comparable. Keep voice off.

Each configuration has four pairs per ticket. The host misses the first train twice and the guest twice on each route. **Lock plan & save JSON** shuffles two balanced blocks. Keep the original private with a dated record of the tested configurations and recruitment rules. The worksheet cannot authenticate files or prove registration. Use slots in order, one new pair per slot. Never replace a failed start or change the order.

## Run one observation

1. Keep the worksheet out of view. Explain the purpose, access, deletion date and right to decline or withdraw. Ask each friend separately for permission. Use **No start** for an absence or refusal to be observed. Reveal the assignment only after permission. In-game pairing remains voluntary.
2. Use separate devices, networks and accounts on the same authorized private test build. Start a 20-minute limit at invitation. Ask both to begin the assigned ticket, pair and identify each other before departure. A failed join or declined pairing is an observed failure. Leave later checks unseen.
3. Privately ask the delayed rider to stay on the platform as the other departs. Read the task on the worksheet. Do not suggest a train, platform direction or shortcut. Tap **First train left** at separation, **Late rider alighted** at the interchange and **Reunited** when both identify each other within five metres on the correct onward platform and exchange a wave. You can enter whole seconds manually. Leave uncertain times blank.
4. Verify both aboard the same onward departure on both screens. A matching ticket number alone is insufficient. Check each independently earns a receipt at the destination within the time limit. Record coaching, roster moves or restarts even if they recover. Record the first obstacle. At timeout, mark any observed unfinished objective **No**. Use **Interrupted** for an unknown outcome.
5. Ask either person to end the link and check both screens. Normal group labels may remain. **Stop all sessions immediately** if either active ticket disappeared unexpectedly or a companion marker or cue survived revocation. Confirm the safety failure even if reported later. Verify the fix before a fresh study.

| Ticket | First ride | Onward ride |
| --- | --- | --- |
| 02 | M from Tokyo to Ōtemachi | Walk to C and ride via Nijūbashimae to Hibiya |
| 11 | JB from Suidōbashi to Ochanomizu | Cross the island to JC for Kanda |

## Optional private follow-up

The 0.6.1 screenshot reviews raised questions about trust in the location marker and countdown, and whether shared travel motivates a purchase. A screenshot cannot answer either question. Run this follow-up before closing the slot, including after unsuccessful attempts when possible. Stop immediately on any safety failure.

Keep the screen private. Interview the friends separately before either hears the other's answers. Ask each for permission to record three optional responses. Open **Host** or **Guest** under **Private follow-up** and confirm that person's agreement. Without permission, leave their section empty. Skip the price question until both interviews are over.

1. Ask “What, if anything, would be your main reason to buy this game?” Give no examples. Choose **Shared trips** only if the passenger independently names riding with another person as the main reason. Distinguish another reason, no reason and uncertainty.
2. Ask how reliable the marker felt for locating the other passenger. Then ask separately about the countdown for boarding the other passenger's train. Record each person's perception even if it differs from what you saw.
3. Use **Unsure** for uncertainty, **Did not see** for an unseen cue and **Prefer not to say** for an explicit skip. Leave unanswered or unasked items **Not recorded**. Never save verbatim answers.

The dashboard counts **16 planned people per configuration**. Completed and interrupted sessions contribute responses. Other places, including withdrawals and legacy records with no answers, remain unrecorded. The comparison shows pooled totals until all slots close. Responses within a pair may be correlated.

The pair table counts each of eight planned pairs per configuration once. One explicit report of unreliability suffices for a concern. Both must report reliability to rule it out. Both must name shared travel for a joint yes, while one definite alternative or no reason rules it out. All other combinations stay unknown. Review uncertainty and unseen cues alongside concerns. These measures are descriptive and separate from the usability score, price question and paid demand. The reviewers' larger proposed studies use different samples and endpoints.

## Interpret the pilot

A pass requires all eight checks including unaided recovery, both stamps and safe revocation. Use all eight allocated pairs per configuration. No starts, interruptions and withdrawals stay unknown and never increase successes. The first-barrier tally includes interrupted observations. Timing medians include only timed, confirmed splits and reunions from finished evaluations, including assisted ones. **Fast** counts unaided reunions within 126 seconds of delayed alighting, roughly one [model service interval](../Assets/Scripts/Tokyo/RailClock.cs). This is descriptive. Compare each route separately because the walks differ substantially.

Below seven guide passes, investigate failures before scaling up. In a comparison require more guide passes than standard even if all unknown standard outcomes were successes. Otherwise hold the comparison. One pair changes a group's result by 12.5 percentage points. Even a favorable pilot needs a larger independent test.

The optional price question uses one hypothetical price per person across the whole study. Ask each privately after play, including unsuccessful sessions, with separate permission. Record only the combined result if both answer. The missing range counts all unknowns first as neither and then as both. Stated intent cannot establish purchase demand. Keep Playtest free. Use the [separate authorized buyer study](StudyReview.md#separate-buyer-pair-study) for retained seats and contribution per assigned pair.

## Protect the observations

Export after each session and before closing. The running stopwatch is excluded. **Restore** replaces this tab after validation and confirmation. **Withdraw & delete** removes both responses and keeps any anonymous safety hold. The same tab rejects older files that would reverse a withdrawal or hold. A new tab cannot know past decisions. Delete superseded backups and keep authorized copies private outside version control. No names, chat logs, timestamps, IDs or recordings are needed.

**Delete host answers** or **Delete guest answers** removes only that person's three private answers. The combined price answer and shared observations remain. For withdrawal of overall permission use **Withdraw & delete**. A validated version 1 backup opens with every private question unrecorded and no permission inferred. New exports use version 2. Do not use the new questions midway through an existing comparison without documenting the change and separating the results.

Run the synthetic checks from the repository root. The optional browser check uses a temporary profile and a muted headless browser.

```sh
node --test Tools/test_reunion.cjs
node Tools/test_reunion_browser.cjs "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
```
