# What would make $12.99 worth testing?

Open [Paid evidence](../Tools/Revenue.html#paid) offline. **Leave the cohorts blank until you can verify paid outcomes.** The game has no supplied sales history. Both prices are proposals for a one-time base purchase. This worksheet cannot establish a launch date, a profitable audience or an approved Steam price.

## Before a sale

1. In **Base game**, replace the example cash budget, owner time, regional mix, discount, tax, studio share, support and refund assumptions. Use the same USD basis throughout. The other tabs retain their separate example inputs.
2. Return to **Paid evidence**. The bottom panel compares contribution per additional gross order. Divide the $9.99 contribution by the $12.99 contribution to get the share of volume that the higher price must retain. Under the original examples the threshold is about 75.16%. The model uses unrounded margins throughout. If either price loses money per order, revise costs or scope first.
3. Enter an audience size under **Future wishlisters**. The stress test divides the required gross orders for break-even or your surplus goal by that audience size. If the required conversion exceeds 100%, it shows the minimum number of other orders needed even if every wishlister bought once. No purchase rate is assumed.
4. Use [Playtest](../Tools/Playtest.html) for hypothetical intent, demo results and launch wishlist scenarios. Keep its prespecified comparison intact. Neither that study, store visits, clicks, wishlists nor a reviewer recommendation supplies paid orders.

**Check refund rates before changing tabs.** The model assumes every order was paid and every reversed order was refunded in full. For example, reversing all 20,000 orders leaves zero receipts. If either the unit rate or the dollar rate is 0% or 100%, both must match that endpoint. Between those endpoints they can differ when prices vary. Use unrounded rates from the same reporting window or relink them for an equal-price scenario.

### Matching contribution and covering costs

[Base game](../Tools/Revenue.html) opens and resets at the **$9.99 one-time test price**. The $12.99 challenger and conditional $14.99 case remain in **Price sensitivity**. Enter $14.99 manually to reproduce earlier high-price exercises. Shared assumptions also affect the Supporter Pack’s combined result and the value of lost base orders in the disabled Archive Club closure scenario. They never populate paid cohorts.

| One-time list | Orders matching 10,000 at $9.99 | Orders to cover $105,100 | Result at 19,000 orders |
| --- | ---: | ---: | ---: |
| $9.99 | 10,000 | 28,741 | −$35,620.13 |
| $12.99 | 7,516 | 21,602 | −$12,655.61 |
| $14.99 | 6,449 | 18,533 | +$2,654.08 |

These are hypothetical orders under the example costs and mix. The scenario CSV reports `matchOrders` against the entered volume at $9.99, even if you select another price. Multiply that volume by the $9.99 contribution per order, divide by the alternative’s contribution, then round up once. Zero volume or a nonpositive margin leaves no useful comparison. Matching the 10,000-order example still leaves about $68,532 uncovered. Validate both demand and cost recovery before committing to a higher price.

## Organic growth and a holdout

Open the [offline worksheet](Tress/Demand.html). Keep it with Demand.css and Demand.js. It starts empty and has no network requests, tracking or storage. **Load example** fills in fictional values. **Clear** removes them. Copy only aggregate results into the publisher’s private records before closing.

* Before paying for reach, record the main game's opening and closing wishlist balances over 30 days. Record any festival or discount. Count net change after removals. This gives context for the [independent proposals](Commercial.md#independent-reviews-for-01025). It does not identify who came from the demo.
* Only if separately approved and measurable, assign eligible audiences to promotion or holdout in advance. Match dates, language, markets and offer. Exclude the holdout from promotion and count everyone assigned, including people who did not see an ad. Require a consistent source for each group's opening and closing balances. Do not mix ad clicks with assigned counts or assume that a public Steam total provides cohort balances. Without comparable groups, leave the campaign effect unknown.
* Scale the holdout net change by the ratio of group sizes. Subtract this from the promoted group’s net change. Charge all new costs against that difference. Cost per additional wishlist is undefined for zero or negative lift. A shrinking holdout can make avoided losses look like new demand. The worksheet caps new additions at positive observed growth and asks how many would remain at launch.
* Leave the proposed spend on hold until the estimate survives a lower purchase rate, loss of wishlists before launch and a fresh comparison. The worksheet has no estimate of sampling error, spillover or seasonality. A positive result cannot justify a paid launch by itself.

**Illustrative sensitivity.** A group of 40,000 gains 5,000 while a holdout of 20,000 gains 500. Subtracting the scaled 1,000 leaves 4,000 incremental net additions. A $1,000 campaign therefore meets the proposed $0.25 ceiling exactly. With 80% still on the list at launch and 7.5% of those purchasing, the model gives 240 gross orders. After campaign cost the $9.99 scenario loses $122.36 and the $12.99 scenario gains $167.72, before production costs. The scenario uses hypothetical rates. Measured buyer behaviour is still unknown. Check the same assumptions in the [launch model](#launch-wishlists).

## Launch wishlists

Use **Demand check** in [Base game](../Tools/Revenue.html#launchAudience) before funding more promotion. The 0.10.22 reviews proposed different tests. agy suggested 3,000 organic additions in 30 days and a 20% demo-to-wishlist rate. Claude suggested testing a 50,000-wishlist goal against purchase economics. These are proposals. Keep the [ten-week study](../Tools/Playtest.html) separate.

1. Record the main game's launch balance or a scenario before new spending. A month's net change can differ from this balance. Leave attribution unknown if you cannot establish which first-time demo players added the game. Dividing all store additions by demo plays mixes audiences.
2. Enter the share of that balance expected to **buy** within 30 days, before refunds. The 20% interest proposal cannot supply this rate. Half the selected rate tests downside without claiming a confidence interval.
3. Compare contributions against the full $105,100 example budget. At 15%, the following **hypothetical launch balances** illustrate how many orders would still have to come from other buyers or later purchases.

| Launch balance | Price | Gross orders | Contribution | Gap | Other orders |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 3,000 | $9.99 | 450 | $1,645.58 | $103,454.42 | 28,291 |
| 50,000 | $9.99 | 7,500 | $27,426.26 | $77,673.74 | 21,241 |
| 50,000 | $12.99 | 7,500 | $36,491.21 | $68,608.79 | 14,102 |

**How much could conversion fall at $12.99?** The table holds the rate fixed to isolate price. In the [separate price test](../Tools/Revenue.html#launchPrices), **Buy within 30 days** applies to $9.99. Enter an independent $12.99 purchase rate in **Price test only** or leave it blank to stress half the rate. Zero means nobody buys. This comparison stays separate from the selected base price and paid evidence.

Multiply the $9.99 rate by its contribution per order and divide by the $12.99 contribution per order, using unrounded margins. Matching 15% at $9.99 takes about **11.2738% at $12.99** or at least **5,637 gross orders** from the same 50,000 people. At 10%, the higher price contributes $3,098.79 less. At 12%, it contributes $1,766.70 more but still leaves $75,907.03 uncovered. The **Launch comparison** CSV rows hold acquisition spending constant and assume the same audience, regional mix, discounts and reversal rates. None of these conversion rates has been observed.

**An alternative to finding other orders.** Multiply unrounded contribution per gross order by the purchase rate, then subtract new spend per net additional wishlist. Include only costs outside the budget and additions beyond expected organic growth. Divide the gap by the remaining value and round up to whole extra wishlists. At $9.99 with 50,000 already reached, $0.30 per addition leaves $0.2485 each at 15%. Closing the gap this way would require 312,539 more at $93,761.70. At 7.5% each loses $0.0257. Hold spend if the downside consumes the margin or the required audience is implausible.

This assumes comparable price mix, steady cost at scale and additional sales that would otherwise never occur. If the campaign only shifts the timing of existing purchases, it loses its entire cost. The two **Wishlist scenario** CSV sections stand alone. Never add them to the year-one projection or paid evidence. Under **Base year 1**, `wishes` counts the subset of projected annual orders attributed to launch wishlists. This subset cannot exceed annual orders. The separate launch scenarios use the entire launch balance even when those estimates disagree.

## Failed joins

Use **Failed joins** on the [Base game](../Tools/Revenue.html) tab before deciding whether to promote multiplayer at launch. The four direct inputs and two optional friend inputs start at zero. This sensitivity leaves the main forecast, paid cohorts, surveys and optional products unchanged. The original forecast should exclude the **additional** failures being tested. If it already includes comparable support and returns, model only a further deterioration.

| Input | Denominator | Illustration |
| --- | --- | ---: |
| Orders trying online | All gross paid copies, including later returns | 25% |
| First joins failing | Buyers trying online, counted once even after retries | 20% |
| New returns | Failed buyers who would otherwise have kept the game | 30% |
| Extra help | Incremental cost per failed buyer, including those who never contact support and those refunded | $3 |

Count two separately purchased copies as two orders. A failed session can affect one buyer or both. Use a fixed observation window and define failure before testing, for example being unable to enter the intended friend's session on the first attempt. Include players who give up. Separate networks and ordinary devices matter. A pair's 15-minute ride completion, a second attempt, an invitation count or a price-survey answer cannot stand in for a buyer's first-join outcome.

**Illustration only.** At 10,000 gross orders, 2,500 try online and 500 fail. With an 8% baseline return rate, 40 of those 500 are already counted as reversals. The additional 30% applies to the other 460, adding 138 returns for a total of 938. The model applies the same 1.5% loss to baseline retained dollars and baseline kept copies separately. This assumes the same price mix and baseline return risk among affected buyers. Routine support falls by $55.20 for those 138 copies. Extra help costs $1,500 across all 500 failed buyers.

| List | Full break-even before | Full after | Year-one change at 10,000 orders | More gross orders to restore the original result |
| --- | ---: | ---: | ---: | ---: |
| $9.99 | 28,741 | 30,447 | −$2,048.53 | 594 |
| $12.99 | 21,602 | 22,639 | −$2,229.82 | 481 |
| $14.99 | 18,533 | 19,334 | −$2,350.69 | 433 |

At $9.99 the $937.46 customer refund reduces studio receipts by $603.73 after tax and store share. Deduct that reduction once. Recovering the original loss-making result takes 594 more orders at the stressed margin. Breaking even still takes 30,447 total. The wide bound allows the 138 direct returns to be distributed unevenly. If we instead assume that the paired subgroup has exactly the same baseline and additional return rates, then 250 × 92% × 30% gives 69 additional direct returns in that subgroup. Under that extra assumption the overlap is **0 to 69 pairs**. Both interpretations still give 1,030 returned copies overall.

The scenario CSV records affected counts under **Failed joins scenario** and each price under **Failed joins at**.

**Launch decision.** Verify first attempts with unrelated pairs on separate networks. Estimate support from additional handling time and loaded cost per hour. A free trial can inform failure rates, but only comparable paid outcomes can inform extra refunds. If 8% would have returned the game and 35.6% of comparable failed buyers return it, the incremental assumption is (35.6% − 8%) ÷ (100% − 8%) = 30%. Differences in buyer mix can confound this comparison. Keep assumptions hypothetical without credible comparison data. If verified incremental demand cannot cover the downside, lead with solo play and improve joining before promoting multiplayer. No price or launch is validated here.

### When the friend who got in also returns the game

Keep the direct example above. In **Friends who joined**, try **50%** for failed joins with a friend who got in and **40%** for additional returns among these otherwise retained friends. Both figures are hypothetical. The second rate covers returns caused by being unable to ride together, whether or not the buyer who failed also requests a refund.

Use one first attempt per paid copy. Choose disjoint pairs before counting outcomes. When both attempts fail, count two direct failures and zero successful friends. When only one fails, count one direct failure and at most one successful friend. Exclude unmatched failures from the friend numerator. Never reuse a host across guests. The worksheet caps exposed friends at the number of successful online buyers and flags a cap. Check the source counts before relying on a capped result.

Of 500 failed joins, 250 expose a distinct successful friend. After 8% baseline returns, 230 friends would otherwise keep their copies. A further 40% adds **92 refunds** to 138 direct refunds and 800 baseline reversals. The total is **1,030 of 10,000 orders**. Regular support falls by $92. The $1,500 extra support budget remains unchanged. Include any time spent helping partners in the average cost per direct failure only once.

| List | Friend effect per gross order | Margin after both effects | Full break-even | Year-one change at 10,000 | Orders to restore original result |
| --- | ---: | ---: | ---: | ---: | ---: |
| $9.99 | −$0.0366 | $3.4154 | 30,773 | −$2,414.21 | 707 |
| $12.99 | −$0.0487 | $4.5939 | 22,879 | −$2,716.37 | 592 |
| $14.99 | −$0.0567 | $5.3795 | 19,538 | −$2,917.82 | 543 |

At $12.99 the friend effect alone removes $486.55. The stressed case needs 592 extra orders to restore the previous result, up from 481 for direct failures alone. This assumes unchanged price mix, baseline refund risk and failure rates as volume changes. It excludes any wider effect of bad reviews on demand.

**What remains unknown.** A free test can observe first joins, including which friends got in. It cannot observe a purchase or refund. Even with aggregate paid return counts, the model cannot identify who returned both copies. Among pairs with one failed join, direct and friend returns could coincide in **0 to 92 pairs**. For the lower bound, add the two incremental return counts, subtract all direct failures and floor at zero. The upper bound is the smaller incremental count. These are overlap limits, never additional refunds. A measured joint rate would require matched outcomes with appropriate consent. No identifiers are entered here.

The wide bound allows the 138 direct returns to be distributed unevenly. If we instead assume that the paired subgroup has exactly the same baseline and additional return rates, then 250 × 92% × 30% gives 69 additional direct returns in that subgroup. Under that extra assumption the overlap is **0 to 69 pairs**. Both interpretations still give 1,030 returned copies overall.

The scenario CSV records `requestedFriends`, `exposedFriends`, `friendsCapped`, `bothMin` and `bothMax`. Under each price, add `directChangePerOrder` and `friendChangePerOrder` to `baselineContribution` to reproduce `contribution` before display rounding.

## Paired reminder pilot

Use the [offline worksheet](../Tools/PairPrice.html) to learn how often **both** people in a pair say they would definitely request a launch reminder. No reminder is sent. The pilot is separate from the solo price study and the [ride trial](../Tools/PairTrial.html). No pairs have been recruited. The local Mac rehearsal does not qualify.

1. Before recruiting, write down the eligible population, target of 1–120 pairs, response deadline, permitted reasons to stop early and who may access and delete records. Decide what you will change. For example, check whether riders understand who needs a copy before funding another study. Hold the build, script and recruitment channel constant. Include failed joins and early exits in the separate session record.
2. Get consent from both riders to record the session outcome and individual answers. Confirm no prior assignment. After both try the same closed Steam session on separate machines, record what happened **before drawing a price**. Keep failed attempts and early exits. Give each pair one assignment. Never reroll, replace missing pairs or stop because you favour a result.
3. Open the private prompt for A. Step away with B. Have A read the price, choose and confirm a response, then return the device. Repeat for B without sharing A’s answer. The prompt shows $9.99 per copy and $19.98 for two, or $12.99 and $25.98, before taxes. Keep the wording and alternatives identical. Record an unanswered prompt as missing at the deadline.
4. Choose **Download worksheet** after each pair and before closing the tab. Resume the latest file in an empty tab. There is no autosave or server. The study team can read individual responses. Treat exports as private, keep identifiers and contact details out, restrict access to the device and retire old copies on withdrawal. Give the pair its row number so it can withdraw. Withdrawal clears both answers and the session observation while retaining the assignment in the denominator.
5. Finish the open pair first. At the planned target or a documented early stop, choose **Close and view results**. Save the final file, the reason for any early stop and the assigned count at each price. Closing ends new enrolment. Withdrawals remain possible. Replace prior exports and update reported totals if anyone withdraws.

**Assignment method.** New worksheets (v3) draw separately for pairs who rode a verified shared stop and all other attempts. Within each group the worksheet randomly chooses blocks of four or six pairs with equal slots for both prices, then draws without replacement. A withdrawal discards both unfinished blocks so their counts cannot disclose the erased observation. The next pairs start fresh blocks. Withdrawals and partial blocks can leave unequal totals. Resuming a v1 or v2 file continues its original independent 50/50 draws. Report the method and keep different pilots separate.

The next quote only appears on the assigned rider’s private prompt. An observer could infer a forced final draw from previous offers or the remaining counts saved for recovery. Keep files private, enrol consecutively using fixed criteria, and keep recruitment separate from whoever handles saved assignments. The local worksheet cannot enforce blinding or detect rerolls from stale copies.

Report both-yes pairs divided by **all assigned pairs** at that price, with the descriptive 95% Wilson interval and missing count. Also report individual definite yeses divided by **twice the assigned pair count**. One yes with a missing partner counts once individually and zero times jointly. Withdrawal removes both yeses and retains two assigned riders. Friends’ responses can be related. Do not treat them as independent observations or use interval overlap as a decision rule. No assignments means no estimate. This measures unpaid, stated interest in a selected group. Keep it out of sales, conversion, refund and order-volume calculations.

**Check exposure before interpreting price.** Set the same observation window and retry allowance for every pair. Count a shared stop only when both rode the same train from one station to the next, including after a retry. Record joining without that ride separately from failing to enter the same session. Use **Unable to verify** when the outcome is unclear. Assignment locks this observation. Earlier files load with unknown outcomes. Never infer a ride from an answer.

On closing, compare the share of assigned pairs with a verified shared stop at each price. If one price group encountered more join failures, fix access and repeat before attributing a gap to price. The final row shows joint yeses among pairs who rode for context. Keep the original denominator for the main result. Keep small group counts private.

## Would the next expense pay for itself?

Use **Next spend** in [Paid evidence](../Tools/Revenue.html#paid) to test one optional expense at a time. Separate this decision from recovering the full game budget. Cash already spent cannot be recovered by cancelling the proposal. Owner time remains part of the full economic test. Exclude both from the proposed cash outlay. If an expense is already in the launch budget, isolate it first and count it once in any later project forecast.

1. Enter the proposed additional cash, such as the cost of one campaign. Leave the field blank to withhold a threshold. An explicit zero is a costless proposal.
2. Enter only additional support or processing cost per fully reversed order. Blank means zero. The calculation already deducts refunded dollars and support on kept copies. It multiplies handling by the percentage of **units** reversed, even when returned dollars follow a different rate. These extra handling costs apply only to new orders in the proposed stage.
3. Divide the proposed outlay by the resulting contribution per gross order and round up. A nonpositive contribution cannot fund new spending. The panel compares $9.99 and $12.99 separately. Neither price inherits any orders from the game budget, past buyers or the wishlist stress test.
4. Optionally enter incremental gross orders at each price. Estimate the difference from a comparable unexposed group over the same period. Exclude people likely to buy anyway. The result is incremental contribution less the proposed expense. “Covered” applies only to the entered scenario. Hold spending if incremental demand lacks support or a credible downside would erase the margin. Verify invitations and group access on real Steam accounts before funding a multiplayer campaign.

**Worked sensitivity checks.** These inputs illustrate the two independent reviews of 0.5.7. The table keeps the original 8% reversal rate, 8% included tax, 70% studio share and $0.40 support per kept copy. Each price column gives whole gross orders rounded up using full precision.

| Cash or cost decision | Regional price | Discount | $9.99 | $12.99 |
| --- | ---: | ---: | ---: | ---: |
| Existing cash budget of $75,100 | 80% | 15% | 20,537 | 15,436 |
| Full $105,100 including owner time | 80% | 15% | 28,741 | 21,602 |
| Full budget under agy’s regional and promotion stress | 70% | 25% | 38,366 | 28,618 |
| Full budget under Claude’s promotion stress | 80% | 30% | 35,669 | 26,663 |
| Proposed $4,000 alone, zero extra handling | 80% | 15% | 1,094 | 823 |
| Proposed $4,000 alone, $0.40 per reversal | 80% | 15% | 1,104 | 828 |

Both reviewers’ published whole-order thresholds reproduce. The $12.99 result for Claude’s discount stress and the two $4,000 examples are additional calculations. The original coefficient before support is 0.4028864 times list price. Using the rounded 0.40289 can shift a whole-order threshold. In the last example handling adds $0.032 per gross order, leaving $3.624835136 or $4.833494336. Use the separate **Next spend only** rows in the paid CSV to review the inputs and results. These scenarios never modify observed or whole-project results.

## When a cohort is knowable

Identify one group of eligible existing wishlisters at the start of a defined offer. Count each person once. Measure purchases in the following 30 days, then allow a consistent follow-up period to reconcile refunds and chargebacks. Record the reporting window, offer, audience definition and evidence source separately. Use aggregate counts here. Do not enter account IDs or customer details.

Use only reports with the **same cohort, product, currency basis and time window**. Never divide all base-game sales by wishlist additions. Never use net wishlist changes as the starting audience. If only one offer has attributable sales, enter that group alone. If the store cannot identify refunds and dollars for those buyers, keep the affected fields blank. A total store refund rate cannot fill that gap.

| Field | Include |
| --- | --- |
| Eligible wishlisters | Everyone eligible at the start, including people who bought nothing and anyone lost to follow-up. |
| Unresolved outcomes | Eligible people whose purchase or final refund outcome remains unknown. Keep their transactions out of all four fields below. |
| Confirmed orders | Unique, settled purchasers during the 30-day window, including fully reversed orders. |
| Fully reversed orders | Confirmed orders fully refunded or charged back by the common cutoff. |
| Checkout total | USD collected at checkout for confirmed orders before reversals, tax removal and store share. Use the actual amount paid after discounts. |
| Returned total | Corresponding gross USD reversed on those same orders using the same exchange-rate basis. |

Enter zero only when verified. The worksheet models one paid copy per eligible person and full reversals. Bundles, gifts, partial credits or repeat purchases require a different reconciliation. Define the eligible population before seeing results. Avoid dropping unfavorable outcomes retrospectively.

### Check the currency before comparing prices

Enter USD in dollars. For example, if a report lists 46,800 cents for 40 orders, enter **468.00**. Entering 46800 would imply $1,170 per copy. A mistake of this size can reverse the suggested price.

The worksheet compares actual checkout dollars with the US list price times confirmed orders. It checks kept copies and full reversals separately, since an excess on one side can hide a shortfall on the other. Each difference is **actual minus US list**, calculated in cents. The US list is a reference. Keep actual checkout amounts and never deduct the difference again.

| Synthetic case | Orders × list | Checkout | Kept gap | Reversed gap | Total gap |
| --- | ---: | ---: | ---: | ---: | ---: |
| $9.99 | 220 × $9.99 = $2,197.80 | $1,950 | −$228.00 | −$19.80 | −$247.80 |
| $12.99 | 360 × $12.99 = $4,676.40 | $4,180 | −$481.50 | −$14.90 | −$496.40 |

The example provides no reason for these gaps. Check the product, order counts, regional prices, discounts, currency conversion date and full refunds against the source report. Correct any errors. Confirm each remaining difference only if you can explain it. A below-list group stays descriptive until checked. An above-list amount in either subset pauses results and CSV export pending verification. A group exactly at list in both subsets needs no extra check.

The paid CSV includes `listTotal`, `grossVsList`, `keptVsList`, `reversedVsList` and, where a gap exists, `reviewedGap` (1 for checked, 0 for unchecked). [Study review](../Tools/StudyReview.html) rechecks above-list excesses and carries the exported comparison status. It cannot establish whether a discount or original report was genuine. For older exports, reopen the source reports in Revenue and verify any differences before relying on the result.

## Reading a result

**Measured group.** Subtract returned dollars from checkout dollars. Divide these receipts by everyone eligible, including unresolved cases. In the synthetic example, $4,180 less $115 in refunds gives $4,065, or $4.065 per person at 1,000 eligible and $0.813 at 5,000. For contribution, apply the assumed tax removal and studio share once to those receipts, then deduct support for kept copies. Subtract that contribution from the full budget and divide any remaining shortfall by modeled contribution per additional gross order at that price, rounding up. This is a remaining sales requirement. Do not add modeled first-year sales or converted wishlists on top of the same customers.

**Price comparison.** The main metric is contribution per eligible wishlister, which accounts for unequal audience sizes. Before checking the comparison box, verify independent, disjoint groups, comparable markets, offer exposure, timing, content, discounts, refund follow-up and a planned endpoint. Ordinary before/after price changes can confound timing with demand. Keep those comparisons descriptive. This workflow assumes no access to per-account pricing and does not ask you to change prices or run a store experiment.

**After a correction.** Complete both groups and resolve any currency warnings before confirming comparability. Editing any cohort figure clears that confirmation. Even changing only the eligible audience can reverse the apparent leader. Recheck the source reports and study plan before confirming again. Until then the form and its CSV keep complete groups descriptive. Changing the budget, future reach or proposed spending preserves the comparison. For older exports, verify the figures against the original reports before relying on a price signal.

For each group the lower bound is the lower Wilson score limit with every unresolved outcome counted as lost. The upper bound uses every unresolved outcome as a kept purchase. Each interval uses a two-sided 97.5% level, giving approximately 95% simultaneous coverage for two rates under independent sampling. Multiply each limit by the group's contribution per kept copy, holding that observed value fixed. This captures sampling error in kept conversion and missing outcomes. It excludes uncertainty in checkout amounts, exchange rates, acquisition cost, recruitment bias and repeat testing. Small samples and rare events deserve particular caution.

Only separated ranges with positive observed contribution per kept copy in both groups warrant a retest at one price. An empty, wholly reversed or unresolved cohort cannot identify unit value. A lead in this comparison can still imply a loss at either price.

**Future audience.** Enter a separate reach assumption to see conditional results at both ends of the range. Each case starts with zero prior orders. It estimates contribution from a future 30-day audience against the entire budget. Additional orders needed must come from outside that group or window without counting anyone twice. Verify how to reach them and what acquisition will cost before committing money. Keep the [commercial gates](Commercial.md) in force.

**Saving.** Export CSV from Paid evidence for its own inputs, status and results. Rates in calculated CSV rows are fractions. Scenario tax, share, regional pricing, discount and refund inputs are percentages. Other tabs export their separate planning model. The page sends no data and retains no entries after it closes. Export before leaving. Run `node Tools/test_revenue.cjs` for model checks and `node Tools/test_revenue_browser.cjs "/path/to/Chrome"` for muted, offline interaction checks.

## Archive Club funding

**Keep billing disabled.** Open [Archive Club](../Tools/Revenue.html#club) to compare three renewal assumptions over equal operating periods. The top figure is the selected 24-month earned result before contingency. The comparisons below it include contingency. Cancellation preserves the paid month or year. Every scenario stops enrollment after year one and all billing after month 24.

**Choose the denominator.** Leave **Eligible paid owners** blank for the Base game estimate of gross orders less reversed units. If you have a reconciled count of distinct eligible premium owners at the start of the offer, enter it directly. Exclude reversed purchases, free access and duplicate owners. Zero means nobody is eligible. This entry replaces the estimate for the club alone. It never adds study participants or refunds the same orders twice. Club billing losses reduce the modeled receipts after churn while service costs continue in full. Try 0% for lossless collection or enter a separate stress for refunds and uncollected charges. Avoid charging the same failure to churn and losses.

The [commercial plan](Commercial.md#feasibility-and-operating-limits) calls for a 25% contingency on **all costs**. Subtract 1.25 times setup, fixed overhead, active member costs and bill handling from net billings. Count annual payments once. To find the required starts, divide buffered setup and overhead by net receipts per start less 1.25 times service and handling costs per start. Round up. A nonpositive margin makes the target unreachable.

### Check the cost of renewals

**Extra cost per bill** defaults to zero. Enter incremental support or reconciliation costs divided by all bills issued, including those needing no work. For example, if 2% require ten minutes each at $30 an hour, the average is **$0.10 per bill**. This hypothetical workload assumes no new platform fee. Exclude store share, reversed receipts and any labor already in another budget. The model does not count failed attempts or retries separately.

Each new or renewed term incurs that cost when billed, even if later refunded. Twelve monthly payments create twelve bills. A prepaid year creates one, even if renewal is cancelled. Billing losses still reduce receipts. Both early closure options pay for the same bills through the cutoff.

Try **337050** eligible owners and leave the remaining defaults. A 2% join rate produces 6,741 starts and about 45,485 bills, including renewals. This deliberately tests a very small margin.

| Extra per bill | Handling with reserve | Final result with reserve | Starts needed | Owners needed at 2% |
| --- | ---: | ---: | ---: | ---: |
| $0 | $0 | +$8.87 | 6,741 | 337,050 |
| $0.01 | $568.56 | −$559.69 | 6,787 | 339,350 |
| $0.10 | $5,685.63 | −$5,676.76 | 7,228 | 361,400 |

At ten cents the opening cash requirement rises to $23,058 for the entered audience or $23,098 at the larger target. Check whether the studio can fund that work before the first payout. In the CSV, sum the ledger’s `handlingCost` and multiply by 1.25 to reconcile `Club funding selected` → `handlingWithReserve`. It is already included in costs. The following examples keep extra handling at zero.

### Monthly upkeep

**Year-one starts accumulate over time.** The 184 illustrative starts arrive across twelve months. Some monthly members leave before the last group joins. At the default mix the peak is 128.52 active members in month 12, earning $177.03. After overhead, service and reserve that month is $1,726.89 short. By month 24 only 48.61 remain active. Fractional members represent expectations.

| If everyone chose one plan | Earned per active month | Active needed at cost | With 25% reserve |
| --- | ---: | ---: | ---: |
| Monthly | $1.4634 | 1,169 | 1,515 |
| Annual | $1.2232 | 1,438 | 1,879 |

Divide $1,500 by the unrounded earnings per active member less $0.18 in service. With contingency, use $1,875 and $0.225 respectively. Round the resulting headcount up. Dividing overhead by monthly receipts alone gives 1,025 but leaves service costs unpaid. A cancelled annual membership earns one twelfth of the prepaid amount each month until expiry. For the steady headcount estimate, spread annual bill handling over twelve months. The monthly coverage count and cash ledger use the full expense in each actual billing month.

The actual mix covers operating costs with reserve in **0 of 35 months** under these assumptions. With 337,050 eligible owners, it covers 21 of 35 despite the small overall surplus. The CSV’s **Club operating coverage** uses earned revenue. Subtract setup plus its reserve from `operatingResult` to recover the selected full-term result. Check opening cash separately.

### Check each plan

Before relying on a combined surplus, check **Does each plan pay for its own service?** Apply the regional, billing loss, tax and studio share assumptions to a single payment. Deduct one bill’s handling and one month of variable service for monthly access or twelve months for annual access, including the 25% reserve. A zero or negative contribution means that plan puts nothing toward setup or fixed costs. This check applies even when the selected mix has no buyers for that plan.

**First positive list** is the lowest whole-cent USD price in the calculator that leaves anything for fixed costs. At exact parity it takes another cent. “Out of range” means no available input price works. This threshold does not establish a viable selling price or willingness to pay.

For a synthetic stress test, set **Per member-month** to $1 and **Eligible paid owners** to 3,500,000, leaving the remaining defaults. At 70,000 starts, the $2.99 monthly payment contributes $0.2134. Each $29.99 annual payment loses $0.3217, with $30.65 the first positive annual price. At 25% annual uptake, 27,125 annual terms including renewals consume $8,725.96 of monthly contribution. The club still shows a $1,916.42 surplus after contingency. Raising annual uptake to 27% produces a $1,315.46 loss.

To reconcile the CSV, add `totalContribution` from **Club monthly terms** and **Club annual terms**. Subtract 1.25 times setup and fixed expenses through the selected final operating month. This reproduces `afterReserve`. Those terms are already counted in the forecast. Keep them separate from one-time game sales and leave billing disabled.

### Equal operating periods

**Use the first comparison to isolate the effect of renewal rates.** Keep the same 184 starts, prices and fixed costs for 35 months, the longest possible delivery period. Half means halving monthly continuation and annual renewal. At 10% monthly churn, continuation falls from 90% to 45%, so churn rises to 55%. These are hypothetical stresses.

| Defaults with contingency | Chosen | Half | None |
| --- | ---: | ---: | ---: |
| Monthly continuation / annual renewal | 90% / 55% | 45% / 27.5% | 0% / 0% |
| Result earned through month 24 | −$61,585.59 | −$62,806.19 | −$63,028.10 |
| Member-months still owed | 139.15 | 69.575 | 0 |
| Deferred revenue to recognize | $170.21 | $85.10 | $0 |
| Remaining delivery cost | $20,656.31 | $20,640.65 | $0 |
| Extra fixed cost after service | $0 | $0 | $20,625 |
| **Result through month 35** | **−$82,071.69** | **−$83,361.74** | **−$83,653.10** |
| Starts needed | 6,741 | 15,322 | 21,506 |
| Eligible owners needed at 2% | 337,050 | 766,100 | 1,075,300 |
| Opening cash at each target | $22,870 | $23,244 | $23,408 |

At month 24, count only earnings for delivered service. Add the deferred revenue as the studio fulfills the remaining terms. Subtract the cost of delivery and any fixed expenses for otherwise idle months. This counts each fixed month once. The deferred balance creates no new payment. Scheduled payouts still follow the selected lag.

At equal cost duration the chosen rates improve the result by **$1,581.41** over zero renewals. All three examples lose money. Set **Eligible paid owners** to **337050** to see the risk of relying on a narrow surplus. At 6,741 starts the chosen rates leave $8.87, but half rates fall short by $47,253.40 and no renewals by $57,927.39.

The CSV includes three **Club funding** sections. Reconcile `afterReserve24 + deferred24 − deliveryDue − extraOverhead` to `commonAfterReserve`. Compare `commonOpeningCash` using the entered audience with `commonTargetOpeningCash` at each scenario’s required starts. The monthly ledger at the end still covers only the selected paid-term plan.

### Budget through final paid service

**If costs can stop with access**, use the last three rows of the equal-period table. The last cohort joins in month 12. With zero renewals, its last annual term ends in month 23. At the example costs, closing then saves another $1,875 relative to a minimum 24-month budget. The shortfall at 184 starts falls to $61,153.10, with 15,771 starts needed to cover costs. The CSV fields are `termEnd`, `termResult` and `termStarts`. This assumes positive demand and immediate cancellation of fixed costs with no notice, refunds or exit work. Test contractual obligations separately. With zero starts only the hypothetical service horizon and target apply.

**If fixed commitments last at least two years**, use the next comparison. Cover at least 24 months and every prepaid term. This can give the two paths different durations. With no renewals, ending overhead after month 24 saves eleven months at $1,500 plus reserve, or $20,625. Use that saving only if costs can actually stop. Check notice periods and wind-down work separately under [early closure](#early-closure).

| Illustrative case at 2% joining | Last operating month | Shortfall at 184 starts | Starts needed with contingency | Minimum joining from 9,200 | Owners needed at 2% |
|---|---:|---:|---:|---:|---:|
| 10% monthly churn, 55% annual renewal | 35 | $82,071.69 | 6,741 | 73.3% | 337,050 |
| No renewals | 24 | $63,028.10 | 16,249 | Over 100% | 812,450 |

The original 5,187-start break-even figure leaves the reserve unfunded. Simply increasing that count by 25% still misses the service costs of the extra members. Divide whole starts needed by eligible owners, then round up to the next selectable 0.1 percentage point. The example assumes 5% billing losses. All figures are illustrative.

### Can the studio pay before the first payout?

Set **Eligible paid owners** to **337050** and keep the other examples. The selected case delivers 6,741 starts and ends with just **$8.87** after the reserve. It still requires **$22,870 in opening cash** by month 2. A two-month payout delay increases the requirement to **$25,097** by month 3. At the no-renewal target of 16,249 starts the one-month delay requires **$23,186** by month 2, assuming enough owners to reach that target.

The one-month delay is an editable planning assumption. Pay setup in month 1. At the start of each month pay operating costs and set aside that month's contingency. Receive each month's net billings once, at the end of the month plus the selected delay. With zero delay the first receipt still follows the first expenses. Annual cash arrives once per term. The largest cumulative deficit before a receipt is the opening cash requirement, rounded up to whole dollars. It already covers any permanent shortfall. **Do not add the final loss again.**

Export the scenario CSV to audit the selected rates month by month. Starting at zero, subtract `cashDue` to get `beforeReceipt`, then add `received` to get `balance`. The closing balance plus `uncollected` payouts after service ends equals the result after contingency within rounding. No base-game cash is automatically available to finance the club. Check real payout timing, uncommitted funds, taxes, chargeback timing, delivery capacity, repeat use, rights and platform approval separately. Neither the target nor this cash stress establishes demand.

### Early closure

In [Archive Club](../Tools/Revenue.html#club), change **Final service month** and **Final month delivered**, then choose **Compare outcomes**. Only this comparison changes. The ordinary plan already covers costs through the last paid term. This separate test asks what happens if the studio cannot finish delivering it. These are hypothetical refunds. They establish no customer terms, right to close early or entitlement to reimbursement.

Both cases use the same selected renewal, collection and payout assumptions. Model all charges at the start of each month, ending with the earlier of the selected month or month 24. Exclude every later signup and renewal. **Finish terms** continues service through the last prepaid month. **Stop now** ends access at the chosen point and returns the unused portion of each term. Both pay setup once, full fixed and active member costs for every operating month including a partial final month, and a 25% reserve on those costs.

| Selected rates, default audience | Finish terms | Stop now |
| --- | ---: | ---: |
| After all of month 24 | Serve through month 35 | $264.30 customer refund |
| Loss after reserve, assuming credits | $82,071.69 | $61,585.59 |
| Loss without credits | $82,071.69 | $61,679.68 |
| Opening cash, one-month payout lag | $82,072 | $61,814 |
| Halfway through month 6 | Serve through month 17 | $454.39 customer refund |
| Loss after reserve, assuming credits | $50,095.57 | $29,719.21 |
| Loss without credits | $50,095.57 | $29,880.98 |
| Opening cash, one-month payout lag | $50,096 | $30,142 |

At month 24 the monthly terms are complete. The 139.15 remaining annual member-months at $29.99 ÷ 12, times 80% regional pricing and 95% collection, give $264.30. Halfway through month 6 the outstanding time instead costs $61.22 for monthly plans and $393.17 for annual plans. Each annual sale or renewal covers its billing month and the next eleven.

**Check cash and cost separately.** Assume the studio fronts the whole refund before that month’s payout, even for receipts still in transit. If tax and store charges are fully credited later, the month 24 studio loss on the refund is $170.21 and the credit is $94.09. With no credit the studio absorbs $264.30. Subtract the applicable amount once from net billings. Keep scheduled payouts in the cash calculation and never treat deferred income as new cash. Opening cash already covers the gross refund.

#### Would ending access actually save money?

Keep billing disabled and budget to finish every term. The examples above set four additional risks to zero so the original comparison can be repeated. At month 24, the apparent $20,486.10 saving with credit depends heavily on avoiding eleven months of fixed costs and reserve worth $20,625. Try the following **hypothetical** inputs for a sensitivity check. Replace them with contract quotes and your own downside estimates.

| Control | Try | What it changes |
| --- | ---: | --- |
| Fixed notice months | 6 | Give notice in month 24. Both paths owe full fixed costs through month 30. Finishing terms already covers these months. Stopping adds $9,000 before reserve. |
| Wind-down, either path | $2,000 | One-time support, rights and administrative work in each path's last service month. |
| Extra if cut short | $4,000 | Additional early termination work in month 24 only. Exclude refunds and costs already entered. |
| Future orders lost if cut short | 1,200 | Hypothetical lost **gross base orders** relative to finishing terms. Applies only to future sales, leaving owners, previous orders and cash due unchanged. |

In **First year**, set **Base list price** to **$9.99**. Keep the rest at defaults, including a one-month payout lag. Add 25% to the notice and wind-down expenses. Finishing now needs **$84,572** in opening cash with peak exposure in month 35. Stopping needs **$80,430**, peaking in month 30. Pay the whole refund and fund exit work before the final service month's payout. Later receipts can cover subsequent fixed bills but cannot cover earlier deficits. Lost sales and unconfirmed credits never fund this cash requirement.

Stopping saves $4,236.10 with credit or $4,142.01 without credit before lost sales. The $9.99 example contributes $3.656835136 per gross order after discounts, regional mix, reversals, tax, store share and support. Losing 1,200 orders therefore costs $4,388.20. **Stopping is $152.10 worse with credit or $246.19 worse without.** These differences compare two losses. No sales loss has been observed.

| Total future orders that erase the saving | With credit | No credit |
| --- | ---: | ---: |
| $9.99 with four risks at zero | 5,603 | 5,577 |
| $12.99 with four risks at zero | 4,211 | 4,192 |
| $9.99 with the example costs | 1,159 | 1,133 |
| $12.99 with the example costs | 871 | 852 |

Divide positive savings by the unrounded contribution and round the **order count** up. Thresholds count all lost orders, including those already entered. A nonpositive margin gets no assumed benefit from losing orders. Extra termination costs and lost orders apply only if service goes undelivered. Notice can outlast both paths. It represents vendor commitments, never permission to shorten a customer's term.

The CSV separates **Club closure exposure**, **Club finish paid terms** and **Club close and refund** from the original monthly ledger. To audit opening cash, subtract `paidBeforePeak` from `dueByPeak`. The latter includes the peak month's costs and any refund due by then. Review `difference` and `differenceNoCredit` for the change after lost sales. Confirm actual customer remedies, supplier notice and settlement terms with Valve and relevant counterparties before any decision.
