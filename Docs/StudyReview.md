# Review a study before the next spending decision

Open [Study review](../Tools/StudyReview.html) in a browser from the source checkout. Start with **Study exports**. All inputs are optional, and an empty review has no evidence. The banner names the next question to investigate. It never approves a launch, a budget or a price change.

## Bring the current evidence together

Use only current files you have permission to review. Reconcile withdrawals, missing follow-up and corrections in the original worksheets first. Check that each file refers to the intended build and study period. The tools do not authenticate observations, check permissions or identify duplicate participants.

| Export to open | What to check | What stays separate |
| --- | --- | --- |
| [Playtest](../Tools/Playtest.html) → **Save study** JSON | Free-start navigation, role expectations, demo duration and transfers, early return behavior, seven-day follow-up and ten weeks of net wishlist changes | The CSV lacks follow-up and reach. A hypothetical price response or wishlist cannot count as a paid order. |
| [Pair trial](../Tools/PairTrial.html) → JSON | Eight independent free pairs, including unsuccessful or unknown sessions. Check safety holds and the steps with the most failures. | Two people riding together are one usability observation. Wanting another ride differs from actually returning. |
| [Revenue](../Tools/Revenue.html#paid) → **Paid evidence** → **Export CSV** | Settled dollars and kept copies from eligible individual wishlisters within 30 days. Check each price separately against the modeled full budget and optional incremental outlay. | The other calculator tabs export different scenarios. An empty paid cohort can show a cost requirement but supplies no buying evidence. |

Use the original **Paid evidence** CSV. Study review recalculates the price comparison, margins and break-even requirements from the unrounded inputs. If it rejects a file, reconcile cohort totals, refund rates and handling costs in Revenue and export again. Spreadsheet rounding can invalidate the comparison.

1. **Resolve safety first.** A missing active ticket or a marker that remains visible after revocation stops recruitment, even after the pair withdraws. Fix the cause, keep the anonymous hold and verify a fresh build under the [companion protocol](Companions.md#observer-protocol).
2. **Check free sessions.** Apply the existing [study rules](Playtest.md). The pilot needs at least 30 free starts with Japanese and English represented, at least 80% unaided transfers without the guide and at least 90% expecting to play a passenger. The independent demo sample needs at least 200 players, a median session of at least 25 minutes and 70% completing a transfer. These are internal screening targets. For seven-day returns the endpoints count every missing response first as a nonreturn and then as a return. The range describes missing outcomes only. Keep pilot, demo and group returns separate.
3. **Check costs and paid exposure.** Use the [price guide](PriceDecision.md) to replace example assumptions and examine refunds and downside scenarios. Confirmed contribution is based on recorded dollars less modeled deductions. Check any claim of incremental orders against a comparable group that did not see the campaign. Avoid adding audiences, orders or receipts across these worksheets.
4. **Save review** downloads a private text summary. One export per source can be reviewed in a tab. Reopen the page to review corrected files together. The tab keeps derived counts and calculated amounts in memory. It sends no data, writes no browser storage and omits filenames, sheet rows, slots and identifiers from the summary. Small aggregates may still be sensitive. Restrict access and dispose of superseded exports and summaries after withdrawals. The review text cannot restore source observations.

## Separate buyer-pair study

**Use only if a compliant retail comparison is separately authorized and measurable.** Steam Playtest is free. Never take payment for participation or treat its invitations as sales. This tool neither creates offers nor assumes that Steam permits individual price assignment or supplies pair-level sales data. If a comparable, permitted trial is unavailable, leave buyer results empty. See the [companion business review](Commercial.md#companion-review-for-050).

### Before exposing a pair to either offer

In **Buyer pairs · 14 days**, select a fixed sample per offer with a power analysis. Specify the minimum worthwhile observed contribution gain in USD per assigned pair and the maximum acceptable drop in two-seat retention in **percentage points**. These thresholds are owner decisions. A small sample can easily leave the result inconclusive.

Use **Lock & save plan** before enrollment. Preserve that JSON independently with a dated study record covering recruitment, permitted payment evidence, randomization, consent, exclusions, refund handling and the analysis date. Keep personal details out of these files. A local file cannot prove when a plan was registered. Reopen the original plan with **Open existing plan**. The protocol fixes day 14, $9.99 and $12.99 per seat, two-seat retention, minimum gain in cents, and tolerated loss in basis points. No interim winner is selected.

Assign independent consenting pairs once before showing an offer. Keep content, markets and exposure comparable. Each rider belongs to at most one pair, and one buyer covering both seats still counts as one pair. Include declines, technical failures and abandoned checkouts. Honor withdrawals under the agreed protocol. If valid assignment totals cannot be retained, stop the comparison. Do not replace participants to improve a result.

### At the fixed endpoint

Enter aggregate figures from the authorized records. Explicit zeros count as observed. These inputs are independent of the three exports.

| Input | Denominator and meaning |
| --- | --- |
| Assigned pairs | Everyone assigned to this offer, including pairs who never bought. |
| Payment unresolved | Pairs with uncertain purchase or reversal outcomes. Exclude them from all other amounts and counts. A confirmed nonpurchase is settled. |
| Two / one seat kept | Settled pairs retaining two or exactly one paid seat. Remaining settled pairs kept zero. |
| Seats reversed | Individual paid seats fully reversed among settled pairs. Kept plus reversed cannot exceed two per settled pair. |
| Studio receipts | Actual USD attributable to these settled buyers after refunds, taxes and store share. The upper bound is retained seats times the fixed USD offer. Exclude unrelated receipts, mixed prices and unallocated payments. |
| Direct support | Attributable variable costs for these settled pairs, including costs on reversed orders. Count expenses once. Exclude fixed production and prior acquisition costs. |
| Second trip observed / both rode again | Optional separate consent. Among two-seat pairs with known follow-up, count both confirmed returns and nonreturns as observed. Count a return only if both rode together again by day 14. Leave both fields blank if unavailable. |

Select **Review totals**. Price outcomes stay hidden until both groups reach their planned sample. Unresolved payments withhold the contribution comparison. Editing totals invalidates the prior result. Removing the authorization check clears the buyer inputs. Use the original records for restoration.

### How to interpret the comparison

- **Two paid seats retained.** For each offer divide two-seat pairs by all assigned pairs. Form a two-sided 97.5% Wilson score interval. With unresolved payments the lower endpoint assumes no additional retained pairs and the upper assumes all unresolved pairs retained both seats. Subtract the baseline upper endpoint from the challenger lower endpoint for the conservative difference. Reverse the endpoints for the optimistic difference. This gives an approximate joint 95% range under independent sampling. It does not address selection bias, repeated looks or correlated groups.
- **Contribution.** Subtract direct support from studio receipts and divide by all assigned pairs. Compare the two unrounded means. Aggregate totals cannot estimate the sampling uncertainty of the dollar difference. The gain serves as an observed economic check only.
- **Shared return.** The final range divides confirmed joint returns by all assigned pairs, then allows all unobserved two-seat pairs and unresolved pairs to have returned. It is a sensitivity check independent of the price rule.
- **Decision.** Hold the challenger if its contribution is nonpositive, its observed gain misses the registered minimum, or even the optimistic retention difference exceeds the allowed loss. Otherwise, a range crossing the limit is inconclusive. Recommend independent replication only if the conservative difference also stays inside the allowed loss. Resolve every safety hold first. No outcome establishes that a wider audience will buy or that fixed costs can be covered.

Before any broader trial or release, complete the separate [Steam checks](SteamReadiness.md), verify actual transactions and late reversals, and review rights and support capacity.

## Local verification

Run `node Tools/test_study_review.cjs` and `node Tools/test_study_review_browser.cjs "/path/to/Chrome"`. Synthetic fixtures stay inside the tests. The browser harness uses a temporary profile, blocks external name resolution and mutes audio. Keep `StudyReview.html`, `StudyReview.js`, `StudyReviewModel.js`, `PlaytestModel.js` and `PairTrialModel.js` together.
