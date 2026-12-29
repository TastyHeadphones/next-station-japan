# Ōtemachi demo study · Observer’s guide

Open [Playtest.html](../Tools/Playtest.html) locally with its two JavaScript files alongside it. **View example** lets you rehearse with synthetic data. **Back to my study** restores your observations. The tool reads no game saves or Steam accounts, makes no network calls and forgets the study when you close or reload the tab.

## Observe one first session

1. Use the same build, route task and store description for a study. Record the build and protocol separately. Recruit unfamiliar players for two groups. A person can join either the navigation pilot or the demo study once. Keep staff, repeat runs and practice sessions out of both groups.
2. Explain who can see the anonymous counts, how long you will keep them and the right to stop. Request permission before observing. Ask separately about seven-day follow-up. Leave names, account IDs, contact details, recordings, exact dates and free text out of the study. Never link a sheet number to a person.
3. Ask what role the player expects before starting. For the demo group, randomly assign one hypothetical price **before play** and withhold it until the end. Use the [commercial protocol](Commercial.md#run-the-ōtemachi-demo-study) for recruitment and price balancing.
4. Ask the player to change from the Marunouchi Line to the Tōzai Line at Ōtemachi on foot and board the train. Observe their first choice on the title screen. Record a ticket start separately from a free walk. Keep a missed transfer, an early exit or a crash in the results. A menu jump cannot complete the walk.
5. Time active play from gaining control until stopping. Record any use of the arrow, signs or a facilitator’s hint. Watch for a second trip without prompting. Ask about a return within seven days. Show the assigned offer only once, after play, if the player stays for it. Allow a decline or no answer.
6. Use **Add session**. Check permission and independence before submitting. Select **Save study** after applying changes and before replacing, reloading or closing the study. Keep downloads outside version control and delete them under the agreed plan.

## Read the results

**Overview** checks the navigation pilot after at least 30 free starts with Japanese and English both represented. The planning targets are 80% completing the transfer without a hint or guide arrow and 90% expecting passenger play. A qualifying transfer needs `solo` plus `signs` or `neither`. Every free start remains in the denominator, including unknown navigation, later arrow use and early exits. Ticket starts and unknown starts appear separately. Demo depth uses all demo sessions, including completed transfers with help.

**Trips & returns** compares first choices within each group. “Unaided” means no facilitator hint. Use the navigation breakdown to check which in-game clues players used. The second-trip rate excludes unobserved choices and displays their count. Players select their own activity, so differences cannot establish that a ticket caused a better result.

For seven-day returns, enter cumulative **group totals** from a separate consented follow-up. Apply pilot and demo totals individually. Count a person at most once per measure.

| Count | Include |
| --- | --- |
| Eligible | Participants who agreed to follow-up and whose full seven-day observation window has closed |
| Observed | Eligible participants with a confirmed outcome, including confirmed nonreturns |
| Returned | Observed participants who played again on a later day within seven days of the first session |

A second trip during the first session and a stated intention to return are separate measures. A missed follow-up is an unknown outcome. For example, 12 returns among 30 observed out of 40 eligible give 40% observed return and 75% coverage. With ten unknown outcomes, the eligible group’s return rate could be 30% to 55%. This range covers missing outcomes only. The Wilson interval describes sampling uncertainty among known outcomes. Neither corrects for selection bias.

Use whole counts with `returned ≤ observed ≤ eligible ≤ group size`. Clear all three inputs and apply to erase a group’s totals. Removing a session clears that group’s follow-up counts because there is no individual link. Reconcile them before re-entering totals.

**Price test** includes only demo players with a known assignment. It counts unseen offers and skipped questions separately. Its missing range treats both categories as all no, then all yes, across assigned players. The comparison requires 100 actual yes or no responses per offer. Review language balance, early exits and missing assignments before interpreting it. Version 1 responses appear under **Unknown assignments**. Stated purchase intent does not establish sales.

## Import and export

**Save study** produces a version 2 JSON backup containing `rows`, `reach` and `followup`. Each of `followup.pilot` and `followup.demo` contains `eligible`, `observed` and `returned` as decimal strings or three empty strings. **Session log → Export observations CSV** saves rows alone. **Import file** validates a file before you replace the entire study. A CSV import clears demand and follow-up inputs. Use a JSON backup to restore both.

Version 1 JSON and CSV files remain readable. The original ten columns are preserved. The four appended fields default to `unknown`, except pilots receive `assigned=none`. Existing answers stay visible. A recorded offer alone cannot establish an earlier random assignment. An older observation cannot establish a free start. A subsequent save uses version 2.

Use **Get blank CSV** for the exact header. Supply 1 to 10,000 UTF-8 rows in one file up to 4 MB. Use a period for decimal values. Include all columns in order.

```csv
row,cohort,language,minutes,transfer,expectation,return7,issue,price,intent,start,aid,second,assigned
```

| Column | Accepted values |
| --- | --- |
| `row` | Unique sheet number from 1 to 999999 without leading zeros |
| `cohort` | `pilot` or `demo` |
| `language` | `ja`, `en` or `other` for the language of the test |
| `minutes` | 0 to 1440 with at most two decimal places |
| `transfer` | `solo` without a hint, `helped` after a hint, or `missed` for any incomplete attempt |
| `expectation` | `passenger`, `driver` or `unknown` |
| `return7` | `yes`, `no` or `unanswered` for stated intent |
| `issue` | One of `none`, `signs`, `lost`, `repeat`, `quality`, `technical`, `price`, `other` or `unknown` |
| `price` | Offer actually shown in USD, one of `7.99`, `9.99`, `12.99`, `14.99` or `none` |
| `intent` | `yes`, `no` or `unanswered` for a shown offer. Use `none` if no offer was shown |
| `start` | `ticket`, `free` or `unknown` for first activity |
| `aid` | `signs`, `guide` for the arrow, `both`, `neither` or `unknown` |
| `second` | `yes` if the player voluntarily started another trip, `no` if they stopped or only continued after prompting, `unknown` if unobserved |
| `assigned` | One of the four prices, `none` if unassigned or `unknown` for missing assignment records |

Pilots use `none` for all three price fields. When a demo player leaves before seeing the assigned offer, keep the assignment and use `none` for both `price` and `intent`. A displayed price must match a known assignment. Investigate mismatches in the original study records before import. Do not change a participant’s response to make a row pass.
