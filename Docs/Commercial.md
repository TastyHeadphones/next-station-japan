# Next Station Japan · Commercial plan

**0.5.0 decision — keep the offline demo intact, test demand and hold the paid launch. No launch subscription or day-one DLC.** The strongest promise is to step off a train into a reconstructed October 1980 Ōtemachi, find another line by reading the signs, and eventually share that trip with a friend. Test whether people will pay for that experience before committing to another year of content. The owner has supplied no sales history, signed distribution terms, customer research or cost quotes. No price below is an approved Steam price.

[Open the offline calculator](../Tools/Revenue.html) in a local browser. It has separate views for the base game, optional permanent DLC and a prospective subscription. Edit assumptions, inspect loss scenarios and export CSV before closing the tab. **Reset all** restores the examples. There is no billing or telemetry in this tool.

## What a player would buy

| Offer | Test price in USD | Deliverable and decision |
| --- | ---: | --- |
| Steam demo | Free | Offline. Four complete Ōtemachi lines, eight transfer tickets, an interchange stamp, Shiosai and all 36 passenger combinations. Separate local progress. Keep this scope during evaluation. |
| Standard game | $9.99 baseline, $12.99 challenger, $14.99 conditional | One purchase. All 29 Tokyo services, three walking interchanges, twelve tickets, Shiosai, the journal and the same passenger options. Include hosting, joining and safety features once live Steam tests pass. Each group participant needs full-game access. No paid queue, seat, timetable or lobby advantage. |
| Supporter Pack | $4.99 once | Proposed after launch. Three additional journal covers and three original portrait-format printable station cards. A separate permanent Steam DLC, with no ads in the ride. No release until files, translations, installation, refunds and support are proven. |
| Future historical extension | $5.99–$7.99 once | Prefer a completed, costed district or era over a promise of future work. Only consider after validating demand and rights. Preserve common lobby compatibility and existing saves. |
| Archive Club | $2.99/month or $29.99/year | Disabled design experiment. No current signup, checkout, recurring charge, funding assumption or promised release. Both plans have the same archive access. |

These prices are hypotheses. Lead with the game alone. No premium edition, day-one DLC, additional account, rotating shop, collectible scarcity, battle pass, prepaid season pass, paid trial or pay-to-win mechanics. The train tickets inside the simulation use fictional trip money.

**Player choice in both editions.** In Settings → My passenger, choose one of six adult profiles and one of six jacket colours. Rotate the portrait, switch between close-up and full length, and preview standing, walking, waving or sitting. Apply saves the choice locally. Cancel keeps the previous look. The [passenger panel](../Assets/Scripts/PassengerPanel.cs) includes every combination without a purchase. These are six fixed looks with colour choices. Avoid promising individual face editing, cross-edition save transfer or online rides in the demo.

### Companion review for 0.5.0

Two independent reviewers evaluated the same written brief. The unedited responses are in `Builds/CompanionTest/Reviews/`. They did not inspect the executable. The local multiplayer results show that two clients can exchange invitations and keep their tickets. They cannot tell us what friends will pay.

| Reviewer | Offer to explore | Proposed measurement |
| --- | --- | --- |
| agy | $9.99 single copy with a limited invitation from a paying host | Of at least 50 eligible demo-completing pairs, how many pay and take a second shared trip within 14 days? Below 10%, stop treating online travel as the main reason to upgrade. |
| Claude | Try $12.99 each and a discounted two-copy offer. Consider an Ōtemachi guest preview. | Start with 6–8 unpaid pairs for usability. In a separate authorized paid trial, measure pairs with two paid seats retained for 14 days. Claude suggests a 40-pair pilot and a futility check after 15 pairs. |

**Decision.** Keep the full demo and one-time purchase plan for the next local build. Leave subscriptions and extra passes disabled. First test the [companion workflow](Companions.md#observer-protocol) in the free Playtest with eight independent pairs. Count unsuccessful joins. Review the largest source of lost pairs before changing the offer. Valve bars charging for Playtest participation. [Steam Playtest documentation](https://partner.steamgames.com/doc/features/playtest)

A single-copy offer for each player, guest access and a two-copy purchase have different costs and potential revenue. Valve’s [bundle documentation](https://partner.steamgames.com/doc/store/application/bundles) describes grouping products. It does not establish a way to issue two copies of the same app to two accounts. Obtain written confirmation of any proposed guest licensing or two-seat offer before committing engineering time, posting a price or inviting purchases. The offline demo cannot currently join retail lobbies.

**Demand study.** Only after distribution approval, assign independent, consenting pairs before they see an offer. Include pairs who abandon checkout. Specify the observation window, permitted sales and refund data, minimum worthwhile difference, fixed sample and analysis before collecting data. Compare net contribution per assigned pair after returns and incremental support. Track a second shared session by day 14 separately with consent. Count the pair once even when a single buyer pays for two people. Neither reviewer’s small-sample rule proves a profitable conversion rate. A payment followed by a refund or a free Playtest completion cannot establish retained revenue. Do not collect payment or account identifiers in the observer form.

**0.4.9 study change.** Both builds include [station crowds](StationCrowds.md). Start solo observations on Normal and record any changes. Check whether a new rider understands when to board by watching people leave. In a separate paired trial, ask the two riders to spot one another across the Marunouchi tracks and meet on the same side. Record mistaken identities and obstruction by trains separately. These observations test legibility. Ask about willingness to pay separately and keep the same price groups.

**0.4.8 study change.** The [updated saloon](Carriages.md) and window controls are included in both editions. Show the same carriage footage to every group. Record whether first-time riders can find the right stop using the printed card and if they choose to ride another line. Avoid counting a graphics improvement available in both products as a paid differentiator. Keep these observations separate from the earlier reviews.

### Independent reviews of the 0.4.5 brief

agy and Claude each received the same text in a separate session. The local evidence is in `Builds/PassengerTest/Reviews/` as `brief.txt`, `agy.md` and `Claude.md`. Each assessed the brief alone. Neither played the builds, inspected code, looked up market data, visited Steamworks or tested buyers. The brief described “most customization” in the demo. The implementation includes all 36 combinations. Local 16-process sessions cannot establish real Steam reliability.

| Reviewer | What to try | Evidence sought and first priority |
| --- | --- | --- |
| agy | Try two Ōtemachi tickets with a short coastal preview. Allow a limited guest ride with a paid host if feasible. $12.99 has better unit economics than $7.99. Concentrate language spending where players show interest. | Compare actual paid upgrades within 14 days among demo installers. Keep the generous version if it sells at least as well under comparable exposure. First give paid routes distinct landmarks, views and period detail. |
| Claude | Test about three tickets, retain Shiosai and customization, and show the Shinjuku transfer. Explore guest access to Ōtemachi and Shiosai with full-game hosting. Lean towards $12.99. | Compare first-journey completion followed by a wishlist addition within seven days. Proposed a three-percentage-point decision threshold. First verify Steam invites, Relay and voice with real accounts. |

Both see a risk that the demo satisfies the most interested customers, and that buying together deters groups. Four separate $12.99 copies would total $51.96 before discounts or additional taxes. Neither review establishes lost sales. **Hold the demo change.** Test one scope change at a time, show the strongest paid journey honestly and verify group reliability before advertising it. Prioritize native review by demonstrated interest and sign off each advertised language. Keep recurring billing closed under the current no-backend constraint. Reassess the one-time Supporter Pack only after the base game proves viable.

### Test the free and paid split separately

Keep the [existing navigation and price study](#run-the-ōtemachi-demo-study) intact. The following is a **proposed separate experiment**. Its variants and seven-day wishlist outcome are outside the current study tool.

1. **Fix the comparison before recruiting.** After approval for a public main-game page, randomly assign unfamiliar, consenting players who have yet to wishlist the game to A or B in equal proportions. Balance by language, market and railway interest. Use concurrent recruitment, one participant per household or friend group, and identical descriptions, Shinjuku footage and prompts. A has eight Ōtemachi tickets. A separate private B build would have three. Keep the same four routes, free exploration, Shiosai, customization and offline mode. Test a shorter coastal sample later only if warranted. Preserve existing public access and saves.
2. **Count everyone assigned.** The primary rate is the share who complete at least one ticket and then report adding the base game to their wishlist within seven days. Ask once after the full window whether both happened in that order. Keep anonymous totals per arm for yes, no and unknown, including early exits, technical failures and missed follow-ups. Report confirmed yes divided by all assigned, plus the range if every unknown were a yes. Track transfer success, voluntary second trips, crashes and complaints separately. Obtain separate consent for follow-up and delete contact details on schedule. Keep Steam IDs and contact data out of the analysis. Invite keys and aggregate wishlist reports cannot verify an individual's sequence of actions.
3. **Size the study for the decision.** At an illustrative 25% rate in each arm, 200 people per arm give an approximate 95% margin of ±8.5 percentage points on the difference. Use that size for feasibility only. With independent observations, negligible missingness and true rates of 25% and 31%, roughly 3,500 per arm would give about 80% power for a two-sided 95% interval to clear a three-point advantage. The planning calculation is `(1.96 + 0.84)² × (0.25 × 0.75 + 0.31 × 0.69) / 0.03²`. Recalculate from the pilot before authorizing recruitment. Large samples cannot correct biased recruitment.
4. **Decide once at the planned endpoint.** Report B minus A with a 95% score interval for two independent proportions. Repeat with all unknowns counted against B and then against A. Advance B to a purchase test only if its lower bound still exceeds +3 points under the adverse assumption, transfer completion remains at least 70%, and no new serious technical or access issue appears. If the optimistic upper bound is at most +3 points, retain A. An interval spanning the threshold is inconclusive. Keep A and cap spending. A wishlist result alone never justifies restricting the demo.
5. **Check sales only once purchases exist.** Before running a paid comparison, verify permitted, reliable attribution from each randomized demo cohort to first purchases within 14 days. Compare equal-priced concurrent cohorts, include nonbuyers and report reversals after the same follow-up window. Evaluate contribution per assigned player after support and variant costs. Only consider replacing A if B shows a credible positive incremental contribution with no material loss of play quality. If cohort attribution or comparable exposure is unavailable, report overall sales separately and leave the effect of the demo split unknown.

### Can a demo passenger join a full-game host?

**Unverified and disabled.** The [demo has its own App ID](DemoDeployment.md) and [skips Steam initialization](../Assets/Scripts/SteamRides.cs). A practical compatibility issue already exists. [Network messages](../Assets/Scripts/Tokyo/GroupRide.cs) use one-based route positions, and the [demo filters the line table](../Assets/Scripts/Tokyo/TokyoNetwork.cs). [Route 2](../Assets/Resources/Tokyo1980.txt) is Tōzai in the demo and Ginza in the full game. Enabling the join button alone could put passengers on different lines.

The [private Playtest build](SteamPlaytest.md) lets both friends evaluate the full journey without a purchase. Both need access to the same test app. The offline demo stays separate. This removes the second purchase from the trial, so count a successful invitation as evidence of usability only. Compare seven-day return with solo testers, then ask both friends independently about willingness to buy. Report attempted pairs, completed journeys, exceptions and dropouts separately. No people have taken this study yet.

First test friend pairs in one authorized [Steam Playtest](https://partner.steamgames.com/doc/features/playtest) using the same build. Observe invitations, failed joins, shared ticket completion and seven-day return. That measures social usefulness without proving cross-app access or sales. Before a separate guest trial, obtain Valve confirmation for the two actual App IDs, invites, lobby visibility, authentication, Relay and permitted ownership checks. Require a versioned common route table and tested host and guest permissions. Limit guests to the shared routes and demo stamps, keep progress separate and enforce the boundary during transfers, reconnects, departures and host changes. Test an ineligible replacement host, a host choosing Shinjuku, moderation, blocks and safe solo fallback. If these checks fail, keep the demo offline and groups full-game only.

**Decisions for the owner.** Approve a maximum loss and research budget before recruiting. Choose which paid improvement to finance first, a distinctive route or live group QA. Clear the actual Steam accounts and App IDs for testing. Decide whether to fund a private three-ticket variant or guest feasibility work only after the baseline evidence is available. Approve the final regional prices and support commitments separately. Neither reviewer authorized spending or established a revenue forecast.

### Evidence and price testing

Both requested reviews of the 0.3.0 brief recommend delaying a full launch and dropping subscriptions for now. They disagree about price. **agy** proposed $7.99–$9.99 and **Claude** suggested $12.99 for Early Access and $14.99 for a polished 1.0. Both relied on the supplied brief. Neither performed a buyer survey or an independent audit of the current build. Test four price points, with no Early Access commitment. A lower price alone cannot address repetition or unreliable group trips.

| Adjacent product on Steam | US list | Japan list | Why it matters |
| --- | ---: | ---: | --- |
| [On Track](https://store.steampowered.com/app/2836290/) | Free | Free | A relaxed train-seat experience can be free and offer optional support DLC. Window scenery alone is a weak reason to pay. |
| [Platform 8](https://store.steampowered.com/app/2903560/Platform_8/) | [$3.99](https://store.steampowered.com/api/appdetails?appids=2903560&cc=us&l=english&filters=price_overview) | [¥470](https://store.steampowered.com/api/appdetails?appids=2903560&cc=jp&l=japanese&filters=price_overview) | Short, high-concept Japanese railway horror competes on a clear hook. Its genre limits comparison. |
| [TRAIN CREW](https://store.steampowered.com/app/1618290/) | [$16.99](https://store.steampowered.com/api/appdetails?appids=1618290&cc=us&l=english&filters=price_overview) | [¥1,980](https://store.steampowered.com/api/appdetails?appids=1618290&cc=jp&l=japanese&filters=price_overview) | A railway operations game puts different expectations on a similar price. Show passenger play immediately. |
| [JR EAST Train Simulator](https://store.steampowered.com/app/2111630/) | [$22.99](https://store.steampowered.com/api/appdetails?appids=2111630&cc=us&l=english&filters=price_overview) | [¥2,980](https://store.steampowered.com/api/appdetails?appids=2111630&cc=jp&l=japanese&filters=price_overview) | Official driving footage and route DLC set an authenticity benchmark. Operator affiliation and exact historical coverage would overstate this game's evidence. |

Prices reflect the Steam store lookup during this review, before sale discounts. Links return live prices and will change. None of these comparisons establishes unit demand, audience size or subscriber retention.

Use Valve’s [regional pricing tools](https://partner.steamgames.com/doc/store/pricing) as a starting point and compare the actual Japan, US and other major wishlist regions with local alternatives. Check currency formats, taxes and minimum transaction prices for each package. Do not set all territories from a single exchange rate. A 10% launch discount for seven days is an optional test. Stage it before release, check the 30-day rules, and avoid a price increase immediately before the sale. [Steam discount calendar and limits](https://partner.steamgames.com/doc/marketing/discounts).

## What demand must support

All values below are editable planning examples. **An order is a gross paid base-game purchase before reversals.** USD applies throughout. The base game must fund itself. Revenue estimates exclude future DLC, subscription income, keys, sponsorships and unproven long-tail effects.

1. Start with $14.99 as the high-price case. Multiply by 80% for the weighted regional list in USD, then 85% for the average price paid after promotions. Average checkout is $10.1932. An annual average discount of 15% is independent of the proposed launch offer.
2. Reverse 8% of orders including returns and chargebacks. Deduct 8% of the remaining money as included sales taxes. Enter tax as a fraction of the price paid. For a tax-inclusive price and a 10% statutory rate, the fraction is 10/110. Use actual reports when available.
3. Illustrate a 70% studio share on the balance. Verify the applicable rate and any other deductions in the signed distribution agreement. Estimated receipts are $6.0393 per gross order. Deduct $0.40 in variable support per kept copy, or $0.368 per order. Contribution is $5.6713. Averages should be weighted by orders, with discount weighted by regional list value. For a mixed territory launch, reconcile each region separately with the [monthly Steam sales reports](https://partner.steamgames.com/doc/finance/payments_salesreporting/faq).
4. Claude's sample cash budget sums to $75,100. It allows $15,000 language review, $40,000 art, $12,000 multiplayer QA, $8,000 launch assets and outreach, and $100 Steam Direct. Add agy's 1,000 owner hours at $30 for $105,100 total. Replace these estimates with quotes and include legal review, contingency and post-launch support. Do not count the same hours twice. This model conservatively omits [possible Steam Direct fee recoupment](https://partner.steamgames.com/doc/gettingstarted/appfee).
5. Divide costs plus desired surplus by positive contribution and round up. These figures exclude income tax, withholding, publisher splits and financing. They do not model payout timing. Hold sufficient cash to cover work and support before the first payment, even if break-even looks achievable.

| Test price | Contribution per order | Cash break-even | Including labor | Plus $100,000 surplus |
| --- | ---: | ---: | ---: | ---: |
| $7.99 | $2.85 | 26,342 | 36,864 | 71,939 |
| $9.99 | $3.66 | 20,537 | 28,741 | 56,087 |
| $12.99 | $4.87 | 15,436 | 21,602 | 42,154 |
| $14.99 | $5.67 | 13,243 | 18,533 | 36,165 |

At the same costs and mix, $14.99 must retain about 64.5% of the $9.99 order volume to match its total contribution. Measure the price response and uncertainty before choosing. The $100,000 input illustrates one definition of substantial surplus. Set it to the owner's actual goal.

| Year 1 orders at $14.99 | Checkout total | Studio receipts | After variable costs, cash budget and labor |
| --- | ---: | ---: | ---: |
| 3,000 | $30,580 | $18,118 | −$88,086 |
| 10,000 | $101,932 | $60,393 | −$48,387 |
| 30,000 | $305,796 | $181,178 | +$65,038 |

In a weaker region and discount mix of 70% of list, a 25% average sale, and 14% reversals, the high-price case needs **26,180 orders** to cover the same budget. This sensitivity is why a large checkout total can still fund a loss.

### Reconcile the 0.4.5 order counts

Both reviewers divided the $205,100 target by the rounded cents supplied in the brief. The calculator retains precision through the final division and rounds the order count up. That explains the apparent disagreement with the earlier table. Use the last column for planning under these assumptions.

| List price | Brief margin | Both reviewers’ orders | Unrounded contribution per order | Calculator orders |
| --- | ---: | ---: | ---: | ---: |
| $7.99 | $2.85 | 71,965 | $2.851062336 | 71,939 |
| $9.99 | $3.66 | 56,039 | $3.656835136 | 56,087 |
| $12.99 | $4.87 | 42,115 | $4.865494336 | 42,154 |
| $14.99 | $5.67 | 36,173 | $5.671267136 | 36,165 |

At $12.99 the game must keep about **75.2% of the $9.99 volume** to match contribution. This is a useful threshold for a later paid comparison. The current study retains its prespecified $14.99 versus $9.99 primary comparison. Treat any new comparison in the same data as exploratory.

### Check the two 0.3.0 review examples

- **agy** assumed $9.99 × 85% × 70% = $5.94405. That yields $17,832 of receipts for 3,000 orders, a $19,268 loss against $37,100 including time. Cash-only break-even is 1,195 orders at $7,100 cash cost. A $100,000 receipt goal needs 16,824 orders. A $100,000 surplus needs 23,066. The combined 15% deduction is optimistic relative to this model and the budget covers a smaller scope.
- **Claude** approximated $6 per copy with $75,000 cost. The listed $75,100 actually requires 12,517 orders at $6 before labor or variable support. A first-week wishlist ratio cannot predict a full year. With 8,000 launch wishlists and a hypothetical 15% first-30-day conversion, only 1,200 purchases are accounted for. The $14.99 case still needs 17,333 other orders to break even. Never count those same buyers twice.

### Measure before committing

The following are internal test thresholds and decision rules. They are proposals, separate from Valve requirements. A passing threshold permits another test. It never guarantees revenue.

| Stage | Test and evidence | Decision |
| --- | --- | --- |
| Prove the loop | Observe at least 30 unfamiliar players across Japanese and English. Time a transfer without a menu and ask who they expected to be in the game. | Require at least 24 successful transfers without help and 27 correct passenger-role expectations. Log every instance of unreadable signage, disorientation and repeated scenery. Correct before scaling. |
| Establish reach | Run ten weeks of an approved Coming Soon page. Compare short passenger and social clips with distinct campaign tags. Use Steam's [wishlist reports](https://partner.steamgames.com/doc/marketing/wishlist) for net additions and regions. | Under 3,000 net additions calls for a new hook and another test. At 3,000–7,999, keep spend capped. At 8,000 or more, test paid demand. Campaigns must have a credible route to the remaining break-even volume. |
| Validate depth | Release a [free demo](https://partner.steamgames.com/doc/store/application/demos). Observe at least 200 unique players including early exits. Track median session length and the share completing a transfer. Ask who would return within seven days. | Aim for 25 minutes median and 70% transfer completion. Under 10 minutes median or widespread complaints about repetition trigger a redesign. Use the game's [single Next Fest opportunity](https://partner.steamgames.com/doc/marketing/upcoming_events/nextfest) only when ready. |
| Compare price | Randomize one hypothetical offer per participant after the same demo. Recruit at least 100 respondents per price, balanced by country and genre interest. Include a decline option. Count nonresponses separately, record reasons, and follow up with repeat players. | Test $14.99 only with at least four distinct, hand-authored station experiences, proven group play, and purchase intent above the relative contribution threshold. Treat survey data as directional. If the difference is within sampling uncertainty, collect more evidence. Never take preorders through the survey. |
| Verify group value | Use real Steam accounts and external [Steam Playtest](https://partner.steamgames.com/doc/features/playtest) sessions across networks, platform combinations, full rooms and host loss. Count all join attempts, crashes, desyncs, blocked messages, moderation failures and repeat participants. | Require healthy real-account results at every advertised capacity. A preliminary minimum is 98% successful joins in 100 eligible attempts, no unresolved high-impact defects, reliable moderation and 30% seven-day group return among 100 eligible testers. The reviewers’ 80–85% technical gates would leave too many customers stranded. |
| Commit a budget | Replace sample costs and distribution terms. Reconcile a conservative source-by-source order plan, refund sensitivity and runway. Check native review for all advertised languages, then repeat after patches. | Hold paid release if orders cannot plausibly fund the plan or if completing the product depends on subscriptions. Release timing and marketing claims remain owner decisions. |

Use [Steam UTM analytics](https://partner.steamgames.com/doc/marketing/utm_analytics) for attributable visits to the same app. Demo activation and main-game wishlisting are separate events. Avoid inferring a tracked individual conversion by dividing unrelated aggregates. Use a voluntary, clearly disclosed research panel for transfer completion and return measures where Steam lacks event data. Keep contact details, chat and voice out of analysis. Do not incentivize positive reviews. Budget acquisition against **incremental** orders. At the modeled $5.6713 contribution, a $4,000 extra campaign needs at least 706 incremental base orders even before a safety margin. Avoid double-counting acquisition already inside the launch budget.

### Guided journeys and return play

The 0.5.0 demo retains eight Ōtemachi tickets and includes the red subway window view over the river. The full build adds four tickets across Shinjuku and Ōchanomizu, the wider 29-service network and, once validated, group play. Show both the [west passage](ShinjukuWalk.md) and [river interchange](Ochanomizu.md) before asking about price. The latest independent reviews predate the river interchange. Record unprompted returns to the short cross-platform trip separately from completions of the longer Shinjuku walk. Ask participants which part of the longer transfer they would like to explore on their own. Test whether that difference is enough before budgeting for a paid release. Do not market the illustrated stamps as a paid upgrade.

For the initial pilot, ask people to start from the title screen with no coaching. Record which they choose first, a guided ticket or free exploration. Count the second trip only if they choose it themselves. Record whether the person follows the arrow, reads station signs or needs the facilitator. For a signs-only comparison, use Start journey without a ticket. Keep these cohorts separate when reporting transfer success. A self-selected comparison cannot establish a causal effect. Invite participants back after a week without offering in-game rewards. Check whether they ask for a different interchange or simply replay the same route.

### Run the Ōtemachi demo study

Read the [observer guide](Playtest.md). Open [Playtest.html](../Tools/Playtest.html) from a local checkout. Keep [Playtest.js](../Tools/Playtest.js) and [PlaytestModel.js](../Tools/PlaytestModel.js) beside it. The study starts empty. **View example** opens an isolated, read-only synthetic demonstration with no export controls. Returning to the live study restores only your own applied observations. The tool collects nothing from the game or Steam and has no persistent storage.

1. **Prepare one build and protocol per study.** Use the packaged offline demo, the same store description and a comparable test setup. Confirm unfamiliarity before inviting people. Keep staff, returning testers, bots and repeat runs out of the sample. Give each player one first session. Arrange a Japanese and an English pilot before scaling. Keep tester recruitment and any permitted follow-up separate from the anonymous study. Never connect a sheet row to a Steam account, recording or contact list.
2. **Request opt-in before starting.** Explain who will see the results, what is retained and when it will be deleted. Suggested wording is “We’re testing how easy it is to change lines. May we keep anonymous counts of the task outcome, minutes played, main difficulty and optional survey answers? You can skip questions or stop at any time. No recordings or account details are needed.” Exclude anyone who declines or withdraws before submission. Ask what role they expect before playing. Avoid suggesting the correct answer.
3. **Observe the same task.** Ask the player to change from the Marunouchi Line to the Tōzai Line at Ōtemachi on foot and board the next train. Start timing when they gain control. Record whether they boarded without help, succeeded after a hint, or stopped without completing the walk. A menu jump does not complete the task. Let them keep playing voluntarily. Record total active minutes until they stop, including very short sessions. Keep crashes and other early exits in the results. Use one primary obstacle and ask whether they would return in seven days. This answer measures intent only.
4. **Run a separate demo cohort.** Randomly assign one price per participant before the session, balanced across markets and genre interest during recruitment. Reveal only that offer after play. Ask “Would you buy the complete game as described for this one-time price?” Use consistent currency and content descriptions. Record declined offers as no and skipped offers as unanswered. Never convert someone who did not see an offer into a respondent. Check how many received no offer, especially early exits. No incentives for favorable answers or real orders.
5. **Record and review.** Use **Add session** or **Import file → Get blank CSV**. The import panel lists accepted values. Use one UTF-8, comma-separated row per independent tester. Use unique sheet numbers and no free text or personal data. Select a file and review the validated count before replacing the current study. Duplicate sheet numbers are rejected. The operator must still verify independence. CSV imports reset demand inputs and aggregate follow-up counts. **Save study** exports a local JSON backup including applied demand inputs and follow-up counts. **Session log** exports observations only. Save before reloading, importing or closing. Keep downloads out of Git and remove them under the agreed retention plan.

| CSV columns | Meaning |
| --- | --- |
| `row`, `cohort`, `language` | Unique sheet number from 1 to 999999, `pilot` or `demo`, and test language `ja`, `en` or `other`. |
| `minutes`, `transfer`, `expectation` | Zero to 1,440 minutes with up to two decimals. Transfer is `solo`, `helped` or `missed`. Role is `passenger`, `driver` or `unknown`. |
| `return7`, `issue` | `yes`, `no` or `unanswered`. Main obstacle is `none`, `signs`, `lost`, `repeat`, `quality`, `technical`, `price`, `other` or `unknown`. |
| `price`, `intent` | Use `none` in both columns for pilots and players shown no offer. Otherwise use `7.99`, `9.99`, `12.99` or `14.99` and `yes`, `no` or `unanswered`. |
| `start`, `aid` | First choice of `ticket`, `free` or `unknown`. Navigation used `signs`, `guide`, `both`, `neither` or `unknown`. |
| `second`, `assigned` | Voluntary second journey of `yes`, `no` or `unknown`. Keep the randomized pre-play price even on early exit. Use `none` when no offer was assigned or `unknown` for legacy demo records. |

**Interpretation.** Start with 30 free-start pilot sessions, including both Japanese and English. For purposes of the unaided target, count successes without hints or arrow use. Keep early exits and unknown navigation in the free-start denominator. Track guided starts separately. Above 30 free-start pilot sessions the 24/30 and 27/30 gates scale to 80% and 90%. The demo completion rate includes assisted transfers. Review the solo rate in the pilot and assistance count separately. The study reports approximate 95% Wilson intervals for observed proportions. It does not correct for selection bias, shared groups or unrepresentative recruitment. The prespecified $14.99 versus $9.99 comparison uses two 97.5% Wilson intervals, each multiplied by the respective margin. The tool only favors further testing of one price if those intervals separate and even treating all its assigned nonresponses, including unseen offers, as no and its rival’s as yes preserves that direction. All four offers need 100 actual replies first. Intent alone cannot set a sale price.

**Demand and costs.** Enter ten complete weeks of net main-game wishlist changes separately from launch wishlist balance. Apply a stated 30-day conversion assumption and add only first-year orders from other sources or periods, without double counting. The tool rounds converted orders down. A missing input leaves the funding gap unknown. The comparison uses the same illustrative volume at all four prices with the original $105,100 budget. Replace those assumptions in [Revenue.html](../Tools/Revenue.html) before spending. Neither tool can establish that additional orders exist.

Run `node Tools/test_playtest.cjs` for schema, cohort, price uncertainty and calculator parity checks. The optional `node Tools/test_playtest_browser.cjs "/path/to/browser"` verifies the entry and import flows, isolation and responsive layouts using an installed Chrome-compatible executable, a temporary profile and muted headless mode.

## Optional permanent DLC

Only spend on the Supporter Pack when the core stabilizes and a conservative owner study covers production plus a buffer. At $4.99 with the same region, tax and share assumptions, a separate 5% pack reversal allowance and no discount, each gross pack order contributes $2.44. Of 9,200 retained owners, a 5% attach rate gives 460 pack orders or $1,123 of receipts. At $1,800 of all-in production and support that loses **$677**. Break-even needs 738 orders, about 8.0% attachment. A 25% contingency raises the target to 922 orders. A survey response is weaker evidence than a completed sale.

Create a distinct [Steam DLC App ID](https://partner.steamgames.com/doc/store/application/dlc) only once content exists. Use three original cover styles and three downloadable portrait cards with print instructions, credits and clear personal-use terms. Test all six assets, including typography, native review, color proofing, fresh installation and offline relaunch. Keep cards in a DLC depot and test entitlement with Steam's DLC installation APIs. Use a default cover if access is absent. The journal's trips and stamps remain intact. Never require a peer to own the pack. Exercise purchase while running, unchecked installation, reinstall, family access where applicable, refund, account switch and save restoration. Publish accurate screenshots of every extra. Avoid gating patches, fixes or high-traffic transfer routes.

## Archive Club · Design under evaluation

**No subscription is available for purchase.** Valve [warns about limited support and testing](https://partner.steamgames.com/doc/store/pricing/subscriptions). Both independent reviewers recommend against launching one. A premium base game with permanent optional packs fits the existing player-hosted model. Running a recurring program would create a separate service obligation and require a budget and owner approval.

### What each plan would include

| Option | Charge and term | Access and cancellation |
| --- | --- | --- |
| Remain a base owner | $0 additional | All routes in the purchased game, its shared trips, the personal journal, safety settings and permanent extras already owned. No card details, contract or online membership required. |
| Monthly | $2.99 at signup, then $2.99 per month at the agreed local price until cancelled | Online access to all available archive issues during the paid term. Cancel in Steam before renewal. Access ends at the paid-through time. |
| Annual | $29.99 at signup, then $29.99 per year until cancelled | Identical access. A full year saves $5.89, about 16.4% versus twelve US monthly payments. Only consider after proving delivery for a complete year. No overlapping charges. |

One archive issue per month would include an original illustrated station plan, a researched bilingual essay with source notes and one optional guided itinerary over existing free-to-all base content. The gallery requires connectivity. Previously purchased cards, personal notes and completed journeys always remain separate. No paid access to chat, scheduling, invites, queue priority or moderation. No pay-to-earn loop, introductory price, forced trial conversion, stacked terms, transfer of access or external payment link. If the program never opens, issue one complete permanent art and history pack instead, subject to the same financial review as DLC.

**Purchase presentation.** Keep the offer inside an intentionally opened archive page. Put all three choices on equal terms and default to the base plan. List actual available issues, last issue date, content languages, online requirement and next expected issue. Display the verified wallet-currency total due today, identical renewal amount and period, next charge date and timezone, cancellation path, refund rules and continued access after cancellation. Price changes require fresh review. Steam does not support raising recurring prices. Do not show the US example in territories with different terms. The button should say e.g. **Review $2.99 monthly in Steam**. Require explicit Steam confirmation. Provide a visible **Back to game** action. No prompts on startup or at a station gate.

**Manage access.** The account panel shows plan, state, paid-through time, last confirmed charge, next renewal if any, any action needed and a link to [Steam account details](https://store.steampowered.com/account/). A member can cancel at any time in Steam. Keep access through the paid period, offer no extra retention screens, and confirm the effective end. Switching means cancel, wait for paid time to end, then separately authorize a new plan. Never automatically switch, prorate or upgrade. The [Steam refund policy](https://store.steampowered.com/steam_refunds/) allows requests for unused renewable terms within 48 hours of an initial charge or renewal, subject to Steam's definition of usage. Direct disputes and eligibility to Steam Support. Confirm how base-game usage is treated for this exact configuration with Valve before promising refundable access.

### Billing approaches and lifecycle

- **Premium purchase and DLC.** Let Steam sell and deliver the base package and any completed extras. No billing server in the current game. An installed DLC or base-game license is separate from a monthly archive agreement.
- **Recurring Steam store package.** Check availability and testability for the actual App ID directly with Valve. Do not assume a self-service subscription SKU or make the base package a recurring license. Reject a configuration that could interrupt offline play when an agreement expires.
- **In-game recurring billing.** The [Steam Wallet rules](https://partner.steamgames.com/doc/features/microtransactions), [billing guide](https://partner.steamgames.com/doc/features/microtransactions/recurring_billing) and [ISteamMicroTxn API](https://partner.steamgames.com/doc/webapi/ISteamMicroTxn) govern the integration. Steam-managed renewal is the preferred mode. Only the Game mode would have the operator call ProcessAgreement on due dates. Never schedule both. Both need a trusted operator service for orders, reconciliation, access and support. A successful payment initiation alone cannot grant access.

| Stage | Proposed service behavior and player outcome |
| --- | --- |
| Offer | Authenticate the signed-in Steam account against the correct App ID. Read eligibility and wallet currency from Steam, obtain the approved local quote and check current agreement and paid time. Keep keys exclusively on the server. Bind unique order IDs to one account, plan, currency and amount. |
| Authorization | Use InitTxn with the agreed recurrence parameters. Have Valve confirm calendar terms and supported currency formats, including JPY. Require customer authorization before FinalizeTxn. Steam permits one active agreement per game. Finalizing a replacement disables earlier agreements. Decline or cancellation gives no chargeable new access. |
| Pending | If a response is lost, show **Checking payment**. Reconcile the original order before retrying. Never issue a duplicate charge. Verify finalized settlement, account, App ID, agreement, order, amount, currency and authoritative term end before granting. |
| Active and renewal | Persist a durable per-account ledger. Poll GetReport at the documented cadence, reconcile the latest agreement with GetUserAgreementInfo and verify individual orders as needed. Handle paging, restarts, repeats and events arriving out of order. Reconcile delayed reports before applying them. Use server UTC for the exclusive term endpoint. |
| Cancellation | Reconcile Steam account changes and display **Ends on [date]**. Confirm a resume through Steam before restoring renewal. Do not erase current paid time. |
| Payment failure | Show **Update payment in Steam**. Access ends when paid time runs out. In Steam mode leave rebilling to Steam. In Game mode cap retries to Valve's guidance, at most once per day for a week, after checking cancellation and avoiding duplicate orders. Reconcile before restoring access. |
| Refund or chargeback | Revoke the affected current term, reconcile renewal state and handle any remaining liability with Valve. A late refund for a superseded order cannot erase a newer valid term. Keep the base game and unrelated extras intact. |
| Offline or unavailable | Keep offline travel and journal access. Disable archive access and purchase controls until a trusted sync succeeds. Explain the outage and provide the Steam management path. Never infer ownership from a peer, client clock, screenshot or editable save. |
| Closure | Disable new signups, end renewals with Valve, notify members before further billing, honor all paid time and reserve funds for the remaining service. If delivery fails, coordinate refunds and remediation. Retain only records needed for financial and support duties under reviewed privacy terms. |

### Feasibility and operating limits

In the calculator the club opens after the base year, to its 9,200 retained owners. It attracts 184 paid starts evenly across 12 months at 2% conversion. A quarter choose annual terms. Monthly churn is 10% per month, annual renewal 55%, and collection losses 5% after churn. Setup is $15,000, monthly editorial and service overhead $1,500 plus $0.18 per active member-month. These are hypothetical stress inputs. Replace them with labor, rights, localization, operations, customer service, billing compliance and outage reserves. Never assume that 16-player sessions create 16 additional subscribers.

- New cohorts stop after month 12. Each month, retained monthly accounts plus new monthly accounts pay once. Annual cohorts prepay on entry, renew once if retained and earn one twelfth of a term per active month. Replacement subscribers would require separate acquisition spend.
- Estimated net billings over 24 months are $2,759. Earned value is $2,589 against costs of $51,340. The resulting **$48,751 loss** includes setup. About $170 of net annual receipts at month 24 still obligate future service. Reserve enough to deliver the remaining months even if it costs far more than those receipts. This is an operating illustration, separate from formal revenue recognition, tax and cash management.
- The fixed-cost threshold is **4,172 paid starts**, 45.3% of these owners. At a 2% join rate that calls for roughly **208,600** retained owners. This comparison already assumes every owner is reachable. Even a positive 24-month result would need funding for annual terms extending beyond the horizon.
- **Keep disabled** unless the team can demonstrate repeat use with a free pilot, three finished issues in reserve, rights and language review, written platform feasibility, a funded service and support plan through the last paid term and a conservative demand case covering all costs plus 25% contingency. Obtain owner approval before commissioning the service. A missed issue requires a support notice and a remediation decision before further billing.

### Offline QA

Open [ArchiveClub.html](../Tools/ArchiveClub.html) directly from a local checkout, with [ArchiveClub.js](../Tools/ArchiveClub.js) and [ArchiveModel.js](../Tools/ArchiveModel.js) beside it. The passenger view and support desk show two perspectives on the same fictional account. The page simulates reports in memory, makes no service calls, takes no personal or payment details and forgets the session on reload. **Start over** resets the entire scenario, including the owner’s history, in every view.

Use the following rehearsal to check comprehension with a passenger and a support tester. Ask the passenger to predict the next payment, access and cancellation outcome before the tester changes a report. Record misunderstandings separately from stated purchase interest. These fictional actions cannot establish demand or authorize real billing.

| Case | Exercise | Expected evidence |
| --- | --- | --- |
| First visit | Choose **Stay with base**. Compare plans, review monthly and decline. | Base access and journal remain available. There is no settlement or recurring charge. |
| Onboarding | Review monthly, simulate approval, go offline, reconnect and confirm payment in the desk. | Approval remains pending until confirmation. No second agreement is offered. The first term ends at noon UTC on 29 February 2028. |
| Cancellation or switch | Cancel renewal. Try resuming, cancel again, advance to term end, then select and approve annual. | No overlapping terms. The simulated annual term starting on leap day ends at noon UTC on 28 February 2029. |
| Failed payment | Fail renewal, inspect **Simulated reports**, then recover in two days. | Access pauses at the exclusive paid endpoint. Only the new settlement restores it. The two-day delay is an example, separate from any Steam retry schedule. |
| Reversal | Confirm a refund or chargeback on the active term. Return to the base game or review a fresh agreement. | The affected archive term ends immediately. No automatic resubscription. The report represents an already confirmed outcome. Only Steam can determine refund eligibility. |
| Family or account change | While active, switch to **Family member** and back. | The example assumes a valid shared base copy. The second account sees no owner charges, controls or club access. Confirm the precise eligibility of each package against [Steam Families](https://help.steampowered.com/en/faqs/view/054C-3167-DD7F49D4) and with Valve before launch. |
| Wind-down | Close the service on a paid term, then reach term end. | Current access survives until expiry. Renewal, resumption and new signups stop. |

The prototype starts at **31 January 2028, 12:00 UTC**. It restores the original billing day after short months and uses a new anniversary for a late recovery. The dates, USD quotes, reversal outcomes and borrower rules are test inputs. Real support must reconcile actual terms with Steam and avoid estimating dates from a device clock. Check the [renewable subscription refund conditions](https://store.steampowered.com/steam_refunds/) and [recurring agreement guide](https://partner.steamgames.com/doc/features/microtransactions/recurring_billing) before adopting any customer-facing wording.

With a modern Node.js installation, run these checks from the repository root. They use no network, transactions, secrets or customer data.

```sh
node Tools/test_revenue.cjs
node Tools/ArchiveClub.cjs
node Tools/test_archive_club.cjs
```

For an optional browser check, pass a local Chrome or Chromium executable to `node Tools/test_archive_browser.cjs "/path/to/browser"`. The script uses a disposable muted headless profile. It checks the runtime flows, focus and layout at 320, 375, 860 and 1,280 pixels. Setting `ARCHIVE_CAPTURE_DIR` to an existing directory also writes screenshots there. Manually verify screen reader behavior, visual contrast and focus order on target systems.

[ArchiveClub.cjs](../Tools/ArchiveClub.cjs) replays a synthetic service ledger including the leap-year monthly term, an offline visit, renewal, cancellation, a later plan switch, refund and closure. An optional JSON filename supplies `account`, `serverAsOf`, `online` and `events`. Copy the fixture fields in [the tests](../Tools/test_archive_club.cjs). Only the synthetic app name and two USD test quotes are valid. The service's local sequence provides duplicate detection, and missing events withhold access. Fixture dates use explicit UTC seconds. Invalid or inconsistent events raise an error. This simulator is isolated from Unity and has no authority to sell anything or grant actual entitlements.

Before real billing, separately test the full service and Steam checkout with permitted test facilities and accounts. Confirm with Valve which configurations are testable. Require evidence for authorization denial, timeout, duplicate settlement, refunds, chargebacks, renewal failure and recovery, overlapping plans, cancellation on another device, account switch, family access, unsupported currencies, clock changes, service restoration and closure. If a critical path cannot be validated, leave the program closed.
