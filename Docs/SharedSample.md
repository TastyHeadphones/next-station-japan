# Would both friends ask to ride again?

Open [Shared sample](../Tools/SharedSample.html) with [SharedSample.js](../Tools/SharedSample.js) beside it. It runs offline and starts empty. Use this worksheet for the [proposed private comparison](Commercial.md#a-private-test-of-a-shared-sample) after Steam acceptance, privacy checks, the [reunion pilot](Reunion.md) and separate authorization. The public demo stays solo. Participation is free.

## Register before recruiting

Choose 8–32 independent friend pairs per sample, a minimum worthwhile increase in **percentage points**, and one hypothetical US price per person for both groups. Keep build, ticket, language mix, recruiting source, time allowance, offer description and follow-up identical. Use **Lock plan & save JSON** once. Preserve the original file with a dated protocol specifying those choices, recruitment dates and the final cutoff. The file includes the randomized order. Keep it away from recruiters and players. A local file cannot certify when a plan was made.

1. Recruit two new pairs from the same audience. No one participates twice. Ask all four separately for observation and follow-up permission. Explain deletion, private responses, possible assignments and the right to decline. Fix the order of the two pairs and the A/B order within each pair before revealing assignments.
2. Select **Assign next two pairs**. One randomly receives each sample. Use the pair selector to switch between the new slots. Keep everyone assigned, including no-shows, invitation declines and failed joins. Never replace a slot, switch arms or pool these results with individual demo testers.
3. Run ticket **02** from Tokyo on M, transfer on foot at Ōtemachi and continue to Hibiya on C. Use separate accounts and devices. For the authorized private Steam Playtest, set exactly one launch option on **both** friends' computers before starting the app. Remove the option after the session.

| Assignment | Launch option | What the pair receives |
| --- | --- | --- |
| Solo | `-nsj-otemachi-solo` | Four lines and eight tickets. Each plays alone. |
| Shared | `-nsj-otemachi-pair` | The same content. The pair may use a private two-person group. |

These options also support isolated network rehearsals. Exclude lab results. Neither flag changes the public demo. The worksheet cannot launch or inspect the game. Verify the assignment on each screen and record the session outcome. Give wrong exposure priority, followed by an unresolved join failure or declined invitation. Record a successful retry separately.

## Ask after seven days

During the 24 hours beginning **168 hours after the assigned start**, ask each friend once in private, including those who missed the session. “Would you like to request another free journey in this game?” Keep the screen private. Never share one reply with the other person. Record an explicit yes, no, unsure or preference to skip. Mark late or absent replies missing. Close the pair after 192 hours. The observer verifies timing manually. Keep any scheduling information separate, obtain permission and delete it on schedule.

**Withdraw & delete** removes both replies and the session outcome if either person withdraws. The anonymous assignment remains in the denominator with an unknown result. **Any withdrawal keeps the comparison on hold** because access can no longer be verified. This applies to restored studies too. Never replace the pair. If permission does not cover retaining the assignment, stop the comparison.

Use **Report safety issue & stop** for a privacy or safety concern. Investigate before any new study. Export after every session. Restore checks the plan, closed results, safety hold and withdrawals against the open tab. A fresh tab cannot detect stale copies. Delete superseded backups and keep the latest outside version control. There is no autosave.

## Interpret the comparison

Wait for all slots. Divide pairs with **two private yeses** by all assignments in each group, including people who requested a trip despite a failed start. Any explicit no rules out a joint request. Otherwise uncertain or absent responses and withdrawn pairs remain unknown. The difference is shared minus solo.

- The missing-response range first treats every unknown solo pair as positive and every unknown shared pair as negative, then reverses those assumptions.
- To check uneven access, the lower end also treats every pair without both people receiving the assigned experience against sharing. This prevents nonstarts from supplying a positive signal.
- Hold on any unresolved join failure, unverified session or wrong sample. Hold if observed lift, lower endpoint or delivery check misses the registered increase. Stop on a safety issue.

Even a favorable pilot only warrants replication. These checks exclude sampling error and recruitment bias. A requested journey cannot establish repeat use, wishlists or paid demand. Keep the [buyer-pair analysis](StudyReview.md#separate-buyer-pair-study) separate.

```sh
node --test Tools/test_shared_sample.cjs
node Tools/test_shared_sample_browser.cjs "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
```
