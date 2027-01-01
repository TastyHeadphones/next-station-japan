# Next Station Japan · Commercial plan

**0.10.30 decision — keep the offline demo intact and hold the paid launch. Test a single purchase at $9.99 against $12.99. Keep subscriptions disabled and omit day-one DLC.** The strongest promise is to step off a train into an Ōtemachi inspired by October 1980 and find another line by reading the signs. Test whether people want to ride again and what they would pay before committing to another year of content. The owner has supplied no sales history, signed distribution terms, customer research or cost quotes. No price below is an approved Steam price.

**What to test now.** Local 0.10.30 checks are in `Builds/ReliefDemo/` and `Builds/ReliefTest/` on the development Mac. Use the demo for the [unaided pilot](Wayfinding.md), [arrival guide task](Wayfinding.md#reading-the-arrival-guide) and a separate [240-person price study](Wayfinding.md#solo-price-study). Use the full build to check the extra journeys. Run the [Tokyo preview study](Wayfinding.md#tokyo-station-clip) with a separate group. Keep survey answers out of [Paid evidence](../Tools/Revenue.html#paid). With the [illustrative $105,100 budget](#what-demand-must-support), recovering costs requires 28,741 gross orders at $9.99 or 21,602 at $12.99. Neither audience has been demonstrated.

[Open the offline calculator](../Tools/Revenue.html) in a local browser. It has separate views for the base game, [paid evidence](PriceDecision.md), optional permanent DLC and a prospective subscription. Edit assumptions, inspect loss scenarios and export CSV before closing the tab. **Reset all** restores the examples. There is no billing or telemetry in this tool.

## What a player would buy

| Offer | Test price in USD | Deliverable and decision |
| --- | ---: | --- |
| Steam demo | Free | Offline. Four complete Ōtemachi lines, eight transfer tickets, an interchange stamp, Shiosai and all 36 passenger combinations. Separate local progress. Players can bring selected stamps into the full game under the same computer login. Keep this scope during evaluation. |
| Standard game | $9.99 baseline, $12.99 challenger, $14.99 conditional | One purchase. All 29 Tokyo services, five walkable interchanges, sixteen tickets, Shiosai, the journal and the same passenger options. Include hosting, joining and safety features once live Steam tests pass. Each group participant needs full-game access. No paid queue, seat, timetable or lobby advantage. |
| Supporter Pack | $4.99 once | Proposed after launch. Three additional journal covers and three original portrait-format printable station cards. A separate permanent Steam DLC, with no ads in the ride. No release until files, translations, installation, refunds and support are proven. |
| Future historical extension | $5.99–$7.99 once | Prefer a completed, costed district or era over a promise of future work. Only consider after validating demand and rights. Preserve common lobby compatibility and existing saves. |
| Archive Club | $2.99/month or $29.99/year | Disabled design experiment. No current signup, checkout, recurring charge, funding assumption or promised release. Both plans have the same archive access. |

These prices are hypotheses. Lead with the game alone. No premium edition, day-one DLC, additional account, rotating shop, collectible scarcity, battle pass, prepaid season pass, paid trial or pay-to-win mechanics. The train tickets inside the simulation use fictional trip money.

**Player choice in both editions.** In Settings → My passenger, choose one of six adult profiles and one of six jacket colours. Rotate the portrait, switch between close-up and full length, and preview standing, walking, waving or sitting. Apply saves the choice locally. Cancel keeps the previous look. The [passenger panel](../Assets/Scripts/PassengerPanel.cs) includes every combination without a purchase. These are six fixed looks with colour choices. Avoid promising individual face editing, a full save transfer or online rides in the demo.

### What changed after the independent reviews

In 0.8.8 the [demo guide](Ochanomizu.md#verification-on-mac) marks one ticket with a gold band and one green A. The prompt stays off the enlarged text. Before explaining the buttons to a new player, ask them to find the trip through Ochanomizu, read the interchange on the reverse and get back to the journey they chose. Record where they hesitate, whether they can tell which tickets are playable and whether they return voluntarily. Keep that observation separate from price or purchase evidence.

### Independent reviews for 0.10.30

agy and Claude independently reviewed nine images and the unchanged offers and costs. The local briefs, inputs and responses are in `Builds/ReliefTest/Reviews/`. The passenger images came from 0.10.30 and both Tokyo Station views came from 0.10.29. The reviewers saw sampled poses. Neither played the game or watched the animation.

Both recommend leading with a journey. agy favoured the lower platform with less obstruction from pillars. Claude preferred the arcade with the direction signs fully in frame. Recapture both on the release candidate. Describe the Tokyo walking change as full-game only. Claude also noticed that the viewer could imply twelve playable profiles. It now separates the six selectable profiles from the six local commuters.

The reviewers still saw rigid hands and hard hair edges. Both recommend holding the paid release and keeping recurring billing off. At the example margins, $12.99 needs about 75.2% of the $9.99 order volume to match its contribution. A preference for a travel screenshot or a stated price cannot establish that volume. Check unassisted trips and voluntary returns separately from [paid demand](PriceDecision.md).

### Independent reviews for 0.10.29

agy and Claude reviewed the proposal separately. Both recommended holding the paid launch and keeping Archive Club off. Both picked the freedom to step off a train and walk through another interchange as the strongest reason to pay. They questioned how many riders would come back after the extra eight tickets. Local group tests offer no evidence of demand for online play.

The reviewers had stills and a storyboard, with no play session or motion review. Claude initially missed the screenshots and reviewed them again with explicit filenames. The development Mac has both briefs, the inputs, `agy.md` and `ClaudeFull.md` under `Builds/BalanceTest/Reviews/`.

* **agy** flagged stiff passenger poses. Before committing the budget, observe whether uncoached demo riders finish one journey, start another and understand what they could buy. Keep self-reported interest separate from purchases.
* **Claude** recommended starting with the two-image Tokyo card. Only the film shows the intermediate signs, including the answer to part of the Shimbashi question. Compare these particular previews using the [40-viewer protocol](Wayfinding.md#tokyo-station-clip). If two people in either group expect a walking transfer in the demo or think they can stay on B2, revise the copy. Do not use the result to forecast sales.

Both reproduced the illustrative 28,741 orders at $9.99 and 21,602 at $12.99 to cover $105,100 including labour. We have no evidence that either volume is attainable. The [renewal sensitivity check](PriceDecision.md#check-the-cost-of-renewals) shows how an extra $0.10 of work per bill plus a 25% reserve turns a projected $8.87 gain into a $5,676.76 loss. Leave recurring billing out of launch plans.

### Independent reviews for 0.10.28

agy and Claude independently reviewed the 0.10.28 ticket screens, three character portraits, the Tokyo Station still, a sequence of frames, the route report and the proposed costs and study. Both would lead with solo play and an offline demo after Steam checks. Both would hold the paid launch, multiplayer claims, the Supporter Pack and Archive Club. The full reports and the material reviewed are in `Builds/GlanceTest/Reviews/` on the development Mac. These are model reviews using the same inputs. There were no new customers or sales in this exercise.

* **agy** found the arcade shot weak on its own. It shows neither the change of level nor the destination. For publication, try two images with labels, one of the shops and one of the lower platform. Have someone score the explanations without knowing which preview each person saw. Check controller use and stamp copying on separate accounts before promising either.
* **Claude** pointed out that a minute of brisk scripted walking could set misleading expectations about journey time. Keep the portraits off the store page while the hair looks stretched. Spell out which edition includes the walk beside both previews. The standalone ticket image does omit the edition. The actual [study](../Tools/TokyoStudy.html) already shows “Full game only” above the second option in English. The more detailed publication copy is separate.
* **Decision.** Use the [40-person check](Wayfinding.md#tokyo-station-clip) to find misunderstandings in these particular previews. Only the moving version shows the final platform, so it cannot isolate the effect of motion. Keep the existing decision rule. Test the proposed two-image card separately against a film with equivalent information. Do not infer demand from a preference or a difference of a few people.

Both reviewers reproduced the illustrative break-even counts of 28,741 orders at $9.99 and 21,602 at $12.99. A $12.99 release needs about 75.2% of the $9.99 order volume to match its contribution under the example assumptions. Collect actual costs, distribution terms, region and refund data before choosing a price.

For [optional renewals](PriceDecision.md#check-the-cost-of-renewals), suppose 2% of bills take ten minutes of help at $30 an hour. That averages $0.10 per bill. At 45,485.04 expected bills the extra cost is $4,548.50, or $5,685.63 with the 25% reserve. The $8.87 surplus becomes a $5,676.76 loss. The model then needs 7,228 starts, or 361,400 owners at 2% uptake. Keep billing disabled.

### Independent reviews for 0.10.27

agy and Claude each reviewed the final 0.10.27 screens, three passenger portraits, the seated sequence in stills, the [blank pilot sheet](../Tools/DemoStudy.html), draft listing, offers and cost assumptions. Find the inputs and their separate assessments in `Builds/DrapeTest/Reviews/` on the development Mac. Both saw the difference between the two ticket books and questioned the close-up faces and hair. Neither played the game, watched the movement or had real purchase data.

Both independently calculated $3.6568 per gross order at $9.99 and $4.8655 at $12.99 after the modelled discounts, reversals, tax, platform share and support allowance. At $12.99 the game could lose roughly 24.8% of the lower-price order volume and still generate the same contribution. Both prices could still lose money. Neither reviewer found evidence for launching, enabling recurring payments or reducing the demo now.

* **agy** suggested testing an uninterrupted transfer at a paid interchange with 40–60 railway and cosy game players. Randomly show one price per person on an otherwise identical mock store page. Ask which part of the trip they could buy and measure how many want to wishlist it. Keep this exploratory test separate from the larger [price study](Wayfinding.md#solo-price-study).
* **Claude** now favours testing $12.99 first. Its proposed test leads with five walkable interchanges and an uninterrupted journey on a forthcoming store page. Track organic traffic and wishlists over 30 days. The current Tōzai clip shows an area included in the demo. Use a verified full-game trip through Tokyo for a paid-feature test. Allow for legal review, contingency and support for refunded orders before committing funds.

An earlier review used shorter cost notes and an earlier animation build. agy preferred $12.99 and Claude preferred $9.99. Both correctly distinguished the boarding tracks from the number of stops. Their reports are in `Builds/DrapeTest/Verification/PreviousAnimation/DrapeTest/Reviews/`. Keep the two price options open until the player studies and cost review are complete.

#### Check whether the extra interchanges matter

Open [Beyond the demo](../Tools/DemoStudy.html) locally. The worksheet keeps answers in the current page only. Print the anonymous totals before closing it. It withholds the recommendation until all twelve rows have been recorded and reports when unanswered questions could change the outcome.

Before changing the free ride, ask twelve consenting new demo players, individually and without showing the answer, what they would expect from the paid game. Record a concrete paid-only example before asking whether they would be content to stop with the demo. Record unclear or missing answers separately. If fewer than seven can identify a paid-only feature or at least six consider the demo sufficient, test a clearer preview of a specific paid interchange with a **new** group. Ask which station they would actually visit next. Preserve the demo scope during that comparison. A small sample can uncover a misunderstanding. It cannot estimate a purchase rate, justify an advertising budget or establish a sustainable price.

### Independent reviews for 0.10.26

agy and Claude independently saw the two returning title cards, both ticket screens, an empty full-game title, three passenger portraits and a seated comparison. Both also received the store draft, offer and a cost scenario. The input files and their separate responses are in `Builds/ContourTest/Reviews/`. Neither played the game, observed purchases or reviewed a live Steam listing.

* **agy** read the two routes correctly. The numbers after the line names on the ticket could be mistaken for the track numbers printed on the title card. The bottom plaque describes free roam. agy recommended testing a free demo for a month before buying ads. Net wishlist growth divided by downloads mixes groups with different origins. Even the suggested 2,000 wishlists and 20% ratio would not establish conversion or cost recovery.
* **Claude** also identified the two transfers and questioned why 13 follows 01. These are independent trips. The repeated Ōtemachi instruction applies to both 01 and 02. It gives no specific direction to track 5. Claude suggested a choice between a key and a gift card. No keys, incentives or invitations have been issued. Such a study would measure a choice under an incentive and could not by itself determine a public price.

Both favored testing $12.99 once and leaving the subscription off. Their common concern was whether four additional interchanges justify buying after a generous free ride. Keep the demo intact pending [observations of returning players](Wayfinding.md#coming-back-after-ticket-01). Test $9.99 and $12.99 with comparable groups and actual costs. Both reviewers saw the same hypothetical acquisition assumptions. Their agreement cannot establish profitability. Both advised against calling the passengers photorealistic.

### Independent reviews for 0.10.25

agy and Claude separately reviewed six English gameplay stills, three passenger portraits, the draft listing, offers and wishlist economics. Their inputs and answers are in `Builds/TressTest/Reviews/`. Both identified the four extra walkable interchanges as the strongest reason to upgrade. Both saw hard hair edges and flat ears in the [portraits](Tress/index.html). Avoid promising photorealistic passengers. Show the actual walks and disclose repeated station designs and separate local and rapid services.

* **agy** flagged the lack of an **A** prompt on the [fresh guide](Tress/en-guide.webp). **Claude** questioned the competing ticket numbers on the [focused guide](Tress/en-preview.webp) and preferred the deeper Tokyo change as an example. Both correctly inferred **RB → ↓ ↓ ↓ → A** for [Tokyo ticket 13](Tress/en-transfer3.webp), then **B** twice to return. There are two qualifications. The first **A** without a selection focuses Shinjuku. **Y** opens the fixed ticket 11 example from the list, but returns to the list when a ticket is enlarged.
* The separate Mac check used virtual controls in ten languages. Its 112 captures include the guide, four examples and platform views. It verified unchanged trip, position and stamps (`Builds/TressDemo/Onward/report.json`). Neither reviewer played the build. Use the [arrival guide task](Wayfinding.md#reading-the-arrival-guide) before changing the example.
* **agy** favoured comparing $9.99 with $12.99. **Claude** preferred $12.99 with $9.99 as a discount floor. Keep the one-time comparison. Neither a price nor a discount is approved. Both rejected recurring fees and found no evidence that sales could recover the budget. [Purchase rates remain assumptions](PriceDecision.md#launch-wishlists).

Both proposed 30 days of organic measurement. Claude also suggested a $1,000 advertising cap, 3,000 net additions and a $0.25 ceiling per incremental wishlist. agy wanted costs below $0.25. Use the [offline holdout calculator](Tress/Demand.html) to separate organic growth from additional interest. At the full $1,000, a $0.25 ceiling requires **4,000 extra wishlists** beyond expected growth. Three thousand total additions alone cannot justify that spend. No campaign has been approved, no human results were supplied and no sales were observed.

### Independent reviews for 0.10.24

agy and Claude separately examined seven English stills, the listing draft, the offer and a budget excerpt ending at the failed joins heading. Their inputs and responses are in `Builds/PaceTest/Reviews/`. Neither played the game. Both understood that **A** opens the highlighted Shinjuku example, **Y** opens ticket 11 and **3** opens [Tokyo on ticket 13](Pace/en-transfer3.webp). A separate [controller](Pace/en-preview.webp) and [keyboard](Pace/en-keyboard.webp) check used virtual inputs in ten languages. It verified all four examples and a return to the platform without changing the trip or stamps. See `Builds/PaceDemo/Onward/report.json`. No new player has demonstrated unaided discovery.

* **agy** questioned the arrows beside “Enlarge row” and the depth implied by 29 services. It proposed a tracked store link, 500 or more demo players and a 20% attributed wishlist rate with a gain among preview viewers. People who choose to open a preview may already be more interested. Keep the offline demo free of tracking.
* **Claude** flagged the shared local save. Copying selected stamps requires the same computer and login. Postcards and journey totals stay behind. It proposed randomly showing at least 200 completers the illustrated or text-only guide, then checking seven-day reminder intent at $12.99 for a five-point gain and at least 11.3% interest. That percentage cannot substitute for purchase conversion. Neither proposed test has run.

Both preferred $12.99 and opposed recurring charges. Keep both one-time prices in the study. At 50,000 wishlists, matching 15% at $9.99 requires about **11.2738% of all wishlisters** at $12.99. At 10% the higher price contributes $3,098.79 less. [Check the sensitivity](PriceDecision.md#launch-wishlists). Neither review justifies the budget.

Both questioned whether a same-platform change feels like enough extra content. First observe whether riders independently open any extra walk and distinguish ticket 11 from the deeper Tokyo transfer. Count all finishers, including those who ignore the guide. Keep price questions separate. Verify rights and organic demand before funding promotion. No add-on revenue is assumed.

### Independent reviews for 0.10.23

agy and Claude separately reviewed six paired stills, the store copy, the offer and the budget scenario. See `Builds/RootsTest/Reviews/` on the development Mac for the inputs, answers and left/right key. These are model reviews. Neither reviewer played the game, judged animation from video or bought a copy.

* agy favoured the new profiles in B, C, D and F. It called A even because of a pale patch near the glasses. Claude favoured the new profiles in A, C, D and F and called B roughly even. Both tied E, the frontal view. Both noticed hard hair edges despite the improved ear join. [Inspect the profiles](Roots/index.html).
* Both recommended testing the additional walkable interchanges as the reason to buy. agy suggested measuring organic interest after the demo. Claude suggested testing the Tokyo walk at two prices. Use the existing [price study](Wayfinding.md#solo-price-study) and a clearly labelled hypothetical offer. A pretend checkout could mislead players. Clicks alone cannot establish demand.
* The [wishlist calculator](PriceDecision.md#launch-wishlists) still leaves a $77,673.74 gap at $9.99 or $68,608.79 at $12.99 if 7,500 of 50,000 wishlisters buy. In response to Claude’s concern about price sensitivity, the [price comparison](../Tools/Revenue.html#launchPrices) now accepts an independent purchase rate at $12.99. Matching 15% at $9.99 requires roughly 11.27% at $12.99 under these assumptions. Count each buyer once. At 7.5% conversion, an additional wishlist costing $0.30 would lose money under the $9.99 assumptions. Do not commit the illustrative $105,100 budget on this evidence.

Both questioned the value of monthly archive access. Keep the demo free, the proposed full purchase one-time and Archive Club disabled. No payments or public offers were made.

### Independent reviews for 0.10.22

agy and Claude independently inspected the same three paired stills and three portraits, then the listing and offer. Each received the cost scenario. Neither watched animation or made a purchase. Inputs and original responses are in `Builds/WoolTest/Reviews/`. [Inspect the captures](Wool/index.html) and compare their readings.

* agy preferred the revised shoulder on the stairs and bench. It saw little difference from behind at the door. Claude could not distinguish the two versions and raised possible contact problems with the bench and door frame. A still cannot establish a collision. Both singled out the hard edges of the hair.
* agy considered $9.99 a plausible ceiling. Claude preferred it as a starting point. Both doubted the case for recurring charges. The same people and clothes appear in both editions, so improving them cannot establish the value of the upgrade. The four additional walks need to earn that distinction.
* Both suggested a 30-day demand test. agy proposed 3,000 organic wishlists and a 20% demo-to-wishlist threshold. Claude illustrated a 50,000-wishlist target. Neither is a validated benchmark. At 50,000 wishlists, relying on that group alone would require about 57.5% to buy at $9.99 or 43.2% at $12.99 to meet the illustrative order counts. At 3,000 even one purchase per wishlist falls short. Track other sources separately and avoid counting a customer twice. Keep the budget provisional until there is paid evidence.

Continue with the free demo and a single proposed purchase. Keep recurring payments and paid add-ons disabled. No Steam offer, page, enrollment or transaction has been created.

### Independent reviews for 0.10.21

agy and Claude each read the revised demo guide, eight frames from the [crossing](Crossing/Transfer.mp4), the store draft and the proposed offer. Both identified the local, the rapid, the stairs to Track 1 and the need for the full game. See their separate responses and inputs in `Builds/CrossingTest/Reviews/`. Neither played through the transfer.

* agy flagged the jump from **Yotsuya** on the stairs to **Takao** on the train. It also questioned how many people would pay when the free version already has eight tickets and the four-line walk. Measure demo completion and repeat play separately from store interest.
* Claude wanted the starting and ending tracks made explicit. It missed the roman lettering on a distant board and took the solo label and withheld multiplayer paragraph to mean that shared rides were absent. The solo label describes the demo. The local 16-player test covers both worlds. We still need live Steam evidence before advertising multiplayer.
* Both preferred testing $9.99 first and advised against recurring charges. At equal traffic, the $12.99 case needs about 75.2% of the $9.99 order rate to match contribution under the assumptions above. A price preference is weak evidence. Neither review demonstrates sales, retention or viable margins.

Keep the single-purchase plan and test whether readers can separate the two changes in the [wording study](Wayfinding.md#ochanomizu-wording-study). Its two groups see identical earlier in-game bridge captures. This isolates the text change. Observe actual navigation separately with the new boards. No participants have been recruited and no preorders are open.

### Independent reviews for 0.10.20

agy and Claude each inspected the English demo preview and eight frames from the [free-roam crossing](Bridge/Transfer.mp4). They reviewed the proposed offer and the opening of the store draft separately. Neither played a build or observed a purchase. Their full notes, prompts and supplied images are under `Builds/BridgeTest/Reviews/` on the development Mac.

Both saw a risk that players would confuse **ticket 11** (stay on the platform) with the **track 3 to 1 walk** (use the footbridge). The draft already mentioned both paths later in the listing, outside their excerpt. It now identifies the ticket and free-roam directions explicitly. The viewer does the same. The current demo row still describes only the same-platform change. Check comprehension with new players before changing that row. The game’s clock advances ten times faster than real time in the clip. The take ends at the open door. The count of 29 services includes the four demo services and counts different stopping patterns separately.

| Reviewer | Price and recurring fees | Suggested decision test |
| --- | --- | --- |
| agy | Try $12.99. Drop the subscription. The demo may already satisfy some buyers. | Compare three upgrade prompts with 400 completers each. Look for at least 25% clicking at $12.99 and higher revenue per player than at $9.99. Clicks alone cannot establish revenue. |
| Claude | Prefer $9.99. Leave recurring fees off. | Randomly give 150 people the current wording and 150 the revision. At least 80% should identify both paths correctly with a gain of 15 percentage points or more. |

**Decision.** Hold launch and keep all eight demo tickets. Test route comprehension and [price intent](Wayfinding.md#solo-price-study) separately. Neither review establishes willingness to pay. Keep the free demo, one-time base game, possible future permanent pack and disabled Archive Club distinct. Use actual orders, reversals and costs for the [paid decision](PriceDecision.md).

The calculator now opens at $9.99. At 10,000 illustrative orders the base case loses $68,531.65. Matching its contribution would take 7,516 orders at $12.99 or 6,449 at $14.99. Matching a loss is not break-even. The corresponding cost recovery targets are 28,741, 21,602 and 18,533 orders. The export records both comparisons.

### Independent reviews for 0.10.19

agy and Claude separately read the offer, proposed listing and four demo screenshots. Both identified the obscured route in the [earlier corridor](Corridor/oldhud.webp) and the right turn on the [revised sign](Corridor/newhud.webp). Both saw the additional four walkable transfers as the paid game's best argument. Both favoured testing $9.99, with no recurring offer. They reviewed stills. Neither played a customer build or established demand.

| Reviewer | Concern | Suggested experiment |
| --- | --- | --- |
| agy | Eight free tickets already cover half the book. Sparse platform views make the extra services a difficult sell. | Follow at least 300 new players over two weeks. Look for 40% completing four tickets and a replay by signs, and 20% both wishlisting and choosing at least $9.99. |
| Claude | A player can understand the corrected sign and still have no idea how much play the other interchanges offer. | Give 15 first-time players Shinjuku and Tokyo tickets. Check whether at least 12 finish each in ten minutes without arrows. |

The thresholds are reviewer proposals. The second test measures navigation. The first mixes intent and behaviour. Neither establishes paying conversion, profitability or a launch date. Start with the [five-person observation](Wayfinding.md#second-boarding-in-the-solo-pilot). The updated sheet separates a restart, boarding and an observed finish at Hibiya. Record use of the map, arrows and human help. For the next store test, show a continuous paid transfer before asking about price. Keep the [purchase and refund review](PriceDecision.md) separate. The development Mac retains the two responses, prompt and inputs under `Builds/CorridorTest/Reviews`.

### Independent reviews for 0.10.18

agy and Claude independently inspected the [arrival choices](Sign/Offer.webp), [unguided walk](Sign/Signs.webp), full-game preview and [ticket 11 guide](Sign/en.webp), along with the opening store copy and offers. Their inputs and replies are in `Builds/SignTest/Reviews/`. Neither played a live Steam session. Both favoured $9.99 as a first price to test and advised against recurring billing. We have no evidence that a price will cover costs.

* agy saw the appeal of reading station signs but flagged the overlapping boards in the corridor, the distance between decisions and the number of journeys already free. It proposed scheduled connections and a 30-day demo test with 500 players. Its suggested completion and wishlist thresholds are unvalidated. We cannot infer individual wishlists from local game sessions.
* Claude thought replay was the strongest arrival choice and worried that four simultaneous choices compete for attention. It proposed more route combinations and observing twenty new players. A small mock checkout study could reveal confusion, but its results could not establish an optimal price or a launch date.

**Decision.** Keep the eight-ticket demo and the untimed walk. Test whether new riders notice the replay, board again and identify a trip worth buying. The [solo pilot](Wayfinding.md#second-boarding-in-the-solo-pilot) separates accepting the on-screen offer from unprompted new trips, outside help and uncompleted restarts. Test price separately. Hold multiplayer claims until live tests pass. No additional game mode or paid content has been promised.

### Independent reviews for 0.10.17

agy and Claude separately opened the same three English screenshots from the local Mac demo, the offer summary and the revised store opening. See `Builds/LapelTest/Reviews/` for the brief, inputs and their replies. The [new guide](Lapel/index.html) shows each extra interchange, a diagram of the walk and a short direction. Both reviewers identified the four additional walks and the change from four to 29 Tokyo services and eight to sixteen tickets. Neither established that players will return after a first stamp.

* agy found the save instructions prominent and the separate stop diagram easy to confuse with ticket 11. The example opened from the stamp screen actually leads to Kanda. The details panel shows a separate comparison toward Yotsuya. Watch which panel riders open before interpreting an answer. Check whether they can distinguish a train stop from a walking transfer.
* Claude suggested inviting another trip with the guide hidden. First observe [unprompted second boardings](Wayfinding.md#second-boarding-in-the-solo-pilot) without adding a hint. The worksheet now records the second display separately in that pilot. Keep the price and paired studies unchanged.
* Keep the $9.99 and $12.99 one-time tests, no subscription and no launch extras. Hold claims about Steam groups until live checks. Both reviewers suggested studying repeat sessions and wishlist behaviour when a demo is available. Measure those independently from purchases, refunds and support costs. No customers have participated in this review.

### Independent reviews for 0.10.16

agy and Claude independently inspected the [boarding artwork](StorePage.md#boarding-artwork-for-01016), its 120 × 45 thumbnail, the previous opening of the listing and the offer summary. The excerpt ended before the section describing the full network. Both could read the title. Neither could tell from the opening why a player would move beyond the demo. The submitted excerpts and full responses are in `Builds/PassageTest/Reviews/`.

* agy wanted the passenger role, camera options and reason to repeat a trip explained. The rear view in the artwork conflicted with the old first-person description.
* Claude found the commuter hard to distinguish at thumbnail size and flagged the risk of implying official affiliation or exact reconstruction. Keep the title punctuation consistent with the logo.
* The [new opening](StorePage.md#short-description) gives the four free lines, 29 full services and five walkable interchanges. The next paragraphs explain the eight and sixteen tickets, offline play and fictional details. Keep online claims out until live trials pass.

Both supported testing $9.99 and $12.99 once, with the subscription off. Neither review establishes demand. Show the thumbnail and opening to 30 prospective players without coaching. Ask what they do, what is free and what the purchase adds. If fewer than 24 answer all three correctly, revise and repeat before interpreting a price survey. Record whether they complete the first transfer separately. This is a proposed comprehension check. No players have taken it.

### Independent reviews for 0.10.14

**Keep multiplayer in the single purchase. Defer the paid date, archive pack and subscription.** Both agy and Claude asked to verify that pairs can join through Steam before interpreting a price comparison. They independently read the same brief. The full responses and example are in `Builds/PlatformFacesTest/Reviews/`. Nobody was recruited or charged.

In the fictional example the apparent favourite changes when you look at who actually shared a train. Each quote is per person.

| Price | Pairs that rode a stop | Both wanted a reminder, all assigned pairs | Both wanted a reminder, pairs who rode |
| --- | ---: | ---: | ---: |
| $9.99 | 16 / 20 | 8 / 20 (40%) | 7 / 16 (43.75%) |
| $12.99 | 10 / 20 | 6 / 20 (30%) | 5 / 10 (50%) |

These differences cannot decide a launch price. agy pointed out that private answers miss gifting and negotiation. Claude noted that every pair saw a two-copy offer, so this study alone cannot isolate how much that requirement reduces demand. A free hypothetical reminder also requires less commitment than a purchase.

**What changed.** The [paired reminder worksheet](../Tools/PairPrice.html) records the ride outcome first. Both reviewers proposed balancing draws by experience. The new worksheet assigns prices separately for pairs that rode together and all other attempts. It keeps the number of assigned pairs as the main denominator, shows both the individual and joint answer rates and flags differences in exposure. See [method, file handling and withdrawals](PriceDecision.md#paired-reminder-pilot). Keep the original assignment method when reopening earlier worksheets.

**Rehearsal.** We simulated 250 runs per method, with 26 pairs that shared a stop and 14 that only joined in each run. No withdrawals. The mean absolute difference in shared-stop counts across prices fell from 3.848 pairs to 0.4. The largest fell from 14 to 2. This checks the assignment code only. The result depends on the selected sample sizes. The script and output are in `Builds/PlatformFacesTest/Verification/CheckBalance.cjs` and `balance.log`.

**Before recruitment.** Use reliable separate-account Steam access, specify a fixed recruitment target, retry allowance and decision threshold in writing, and check whether both testers understand that two full copies are required. Use the results to decide which access or messaging problem to investigate. Real retained orders, refunds, support costs and audience reach are needed for a paid decision.

### Independent reviews for 0.10.13

**Test a single purchase with multiplayer included.** agy and Claude independently reviewed the same illustrative figures. Both recommended keeping recurring billing disabled and waiting for evidence before producing a $4.99 pack. The brief used an archive pack as the example. The proposed Supporter Pack above has different contents and would need its own cost estimate. See `Builds/HerringboneTest/Reviews/` on the development Mac for the case and both responses.

* **agy** highlighted the size of the required audience. At the assumed 2% take-up rate, 6,741 starts would need 337,050 retained owners, over 36 times the example audience. Fourteen operating months would still need cash from elsewhere or savings from earlier months.
* **Claude** flagged how easy it was to confuse that scenario with the base case. The [monthly worksheet](PriceDecision.md#monthly-upkeep) now shows the two separately. The displayed $3.66 and $4.87 contributions per gross order are rounded. The $105,100 break-even estimates use unrounded values and require 28,741 orders at $9.99 or 21,602 at $12.99.

| Illustrative paid owners | Starts | Operating months covered including reserve | Whole term after costs and reserve |
| ---: | ---: | ---: | ---: |
| 9,200 | 184 | 0 of 35 | −$82,071.69 |
| 337,050 | 6,741 | 21 of 35 | +$8.87 |

The first case peaks at **128.52 active members** in month 12. That month earns $177.03 and falls $1,726.89 short of costs with reserve. The second case still needs opening cash. The $4.99 example needs **738 gross orders** with 5% returns to cover $1,800. Both reviewers’ approximate 737 would fall short. These figures model risk. There are no actual customer orders, measured conversion rates or refunds. Test real pairs and [measure paid demand](PriceDecision.md) before relying on any of these estimates.

### Independent reviews for 0.10.12

agy and Claude reviewed the same brief independently. The case, prompts and responses are in `Builds/PortraitLightTest/Reviews/`. No players, sales or paid signups were observed.

* **agy** recommends testing $12.99 against $9.99. At the illustrative margins the higher price needs about one quarter fewer sales to break even. A comparable fall in conversion, especially when two friends each need access, could erase that advantage. agy proposed a small randomized comparison of the title invitation with an earlier title.
* **Claude** would keep both price tests open until genuine pairs have played. It recommends observing wrong turns and unprompted exploration, asking about pressure only after play and including controllers and a language other than English. Both reviewers recommend deferring the archive pack and leaving the subscription off.

We checked the arithmetic separately. With the hypothetical 0.5152 net factor, a $4.99 archive with 5% returns earns about $2.44 per gross order. Covering $1,800 takes **738 gross orders** or **701 retained sales**. The two reviews blur these units or round down. The old $269 monthly estimate assumed all 184 members were active at the same time and paid monthly. The 1,025-member estimate covered only fixed overhead. See [monthly upkeep](PriceDecision.md#monthly-upkeep) for churn, prepaid terms and service costs.

Run the [first-ticket observation](Wayfinding.md#the-title-invitation) separately from the Hibiya task and the price study. Keep paid launch and both extras on hold. Actual orders, discounts, support costs and refunds will determine whether the business can sustain development.

### Independent reviews for 0.10.11

agy and Claude separately reviewed the [seven-day return study](Wayfinding.md#seven-day-return). The brief, case and two responses are in `Builds/SillStepTest/Reviews/`. The [worksheet regression](../Tools/test_wayfinding.cjs) uses the same fictional group. Nobody played or paid in this example.

| What happened in the example | Pairs |
| --- | ---: |
| Assigned | 20 |
| Did not start | 2 |
| Failed to connect | 4 |
| Connected but did not finish together | 2 |
| Finished together | 12 |
| Both independently said they returned together | 4 |
| Both ruled out a return | 3 |
| Conflicting, incomplete or missing replies among finishers | 2 + 1 + 2 |

**What the range means.** Both reviewers counted 4 confirmed pairs. With all five unresolved outcomes left open, the results span 4–9 of 20 assigned pairs (20–45%) and 4–9 of 12 finishers (33–75%). agy also showed a narrower maximum of 7 if a disagreement always rules out a return. The [worksheet](../Tools/Wayfinding.html) keeps disagreements unresolved. The interval covers incomplete observation only. It does not establish a population return rate.

Both reviewers warned about recall and suggested verifying repeat rides with session records. The game still collects no linked research log. Keep each friend's reply private, lock answers separately and report missing observations. Any new collection of identifiers or ride histories would need a clear purpose, consent, retention limit and deletion process.

**Decision.** agy favored the existing solo demo. Claude would defer spending on both acquisition routes. Keep the demo available without additional advertising spend. First prove that friends on separate networks can get through the doors together. Both reviewers suggested 40% confirmed returns among assigned pairs as a reason for a larger experiment. That is an exploratory suggestion from two reviews of invented numbers, not a launch threshold. With twenty pairs each response shifts the rate by five percentage points. Compare the cost of acquiring a pair against net receipts for both buyers and a comparable solo cohort before funding a campaign.

Neither review validates $9.99, $12.99 or substantial profit. Defer the proposed $4.99 permanent archive and leave both $2.99 monthly and $29.99 annual options disabled. Neither subscription covers the illustrative fixed costs at the assumed audience. Use the [cost model](../Tools/Revenue.html) for decisions. The reviewers’ simple break-even examples omit some costs and depend on assumed platform terms.

### Independent reviews for 0.10.10

agy and Claude separately audited the [price comparison](PriceDecision.md#check-the-currency-before-comparing-prices). Their brief, the same synthetic case and both responses are in `Builds/SpectacleTest/Reviews/`. Neither reviewer found evidence that the title will turn a substantial profit. Keep a single purchase with multiplayer included. Defer the archive until rights and contribution are clear. Leave both proposed subscription terms disabled.

The two reviews independently calculated these differences between reported USD and US list prices. All amounts below are invented.

| Test price | Retained orders | Refunded orders | Difference in total receipts |
| --- | --- | --- | --- |
| $9.99 | $1,770.00 on 200 orders, $228.00 below list | $180.00 on 20 orders, $19.80 below list | −$247.80 |
| $12.99 | $4,065.00 on 350 orders, $481.50 below list | $115.00 on 10 orders, $14.90 below list | −$496.40 |

The [calculator](../Tools/Revenue.html#paid) reports differences by subset. It keeps the actual dollars intact. Below-list amounts stay descriptive until reconciled. An edited revenue field clears the confirmation. Check older exports manually. Even a perfect explanation for the discounts cannot settle whether the second group had 1,000 or 5,000 eligible visitors. The example changes from $4.065 to $0.813 per visitor, crossing the first group’s $1.77.

**Where to put the next marketing dollar.** Both reviewers want unrelated pairs to finish a ride over separate home networks before spending more on multiplayer. agy also stresses repeat rides and net contribution. Claude proposes random assignment and a fixed visitor definition. Start with the [free Playtest](SteamPlaytest.md). Report how many invited pairs reached the same train, completed a trip and returned together after a week. Count failures to connect separately from decisions to stop playing. Free access cannot demonstrate that a second player will buy.

Before shifting spending from the offline demo, compare equally eligible groups and contemporaneous campaigns. Use incremental settled contribution per marketing dollar after refunds, deductions and support. Include the partner’s copy only once and only when paid and attributable. Hold spending if the result depends on assumed second purchases.

### Independent reviews for 0.10.9

agy and Claude separately reviewed the same brief and case. See `Builds/FootingTest/Reviews/` on the development Mac. Both recommend one purchase with multiplayer included. Neither reviewer found evidence of substantial profit. At the illustrative 10,000 orders, the base game contributes about $36,600 at $9.99 or $48,700 at $12.99 against assumed costs of $105,100. The $4.99 pack would contribute about $1,124 against a $1,800 cost. Defer the pack and both subscription terms.

The [calculator](../Tools/Revenue.html#paid) now requires a fresh check of group comparability after a change to any of the twelve source fields. Both reviewers caught the reversal in this **invented example**. Each cell shows receipts after refunds per eligible visitor, before costs.

| Price | Initial count | Revised count |
| --- | --- | --- |
| $9.99 | $1,770 / 1,000 = $1.77 | $1,770 / 1,000 = $1.77 |
| $12.99 | $4,065 / 1,000 = $4.065 | $4,065 / 5,000 = $0.813 |

The checkbox records a human judgment. Claude flagged the unexplained gap between gross receipts and orders multiplied by list price. Reconcile it against actual discounts, currency and refund records. Check eligibility, random assignment, duplicate visitors and time windows against original records. If the groups cover different audiences, retain only a descriptive result. Neither set of figures supports a launch price.

| Reviewer | Proposed test | What it can tell us |
| --- | --- | --- |
| agy | Require a 95% confidence interval supporting higher net contribution per visitor with no increase in refunds. Compare paired access with asking the second participant to apply independently. | A separate application can reveal friction. It cannot measure a second purchase. |
| Claude | Require the 90% lower bound on the gain to exceed zero and limit any increase in refunds to two percentage points. Try the closed Playtest with pairs on different networks. | The Playtest can measure first joins and return rides. It cannot measure paid conversion. |

Start with the [closed Playtest](SteamPlaytest.md) and the [paired pilot](PriceDecision.md#paired-reminder-pilot). Keep access free for both participants. Ask separately whether each person would pay. Decide the paid study design, interval, refund tolerance and sample size before looking at any sales. Use settled contribution per eligible visitor, including actual deductions and support costs. Keep $9.99 and $12.99 as hypotheses until comparable paid evidence exists.

### Independent reviews for 0.10.7

agy and Claude independently reviewed the same pricing assumptions in separate sessions. The brief, case and two reports are in `Builds/WeightShiftTest/Reviews/`. Both favour a one-time purchase with multiplayer included, testing $12.99 against $9.99 and deferring paid extras. They agree that the illustrative order volume would fall short. Neither measured willingness to pay.

Both independently found that monthly customers can subsidize losses on annual subscriptions. At a hypothetical $1 of service per member-month, a 25% cost reserve and 48.944% of each payment reaching the studio, the $2.99 monthly term contributes $0.2134. The $29.99 annual term loses $0.3217. Even $30.65 a year would barely cover direct service. Setup, overhead and customer acquisition still need funding. [Check each plan](PriceDecision.md#check-each-plan) in the [calculator](../Tools/Revenue.html) before relying on a combined surplus. Keep billing disabled.

| Reviewer | Proposal | How to interpret it |
| --- | --- | --- |
| agy | At $12.99, stop expanding if fewer than 500 of the first 5,000 demo players retain a purchase after 30 days. Test a lower price later. | Only count purchases attributable to those demo players. A later promotion also changes timing and visibility. It cannot isolate the effect of price. |
| Claude | At $12.99, pause content spending below 10,801 gross orders after 90 days. Require at least 90% successful paired attempts before promoting online play. | Compare actual net receipts and refunds with the budget. Track failed attempts from the first invitation. A small sample or unsafe session still calls for investigation. |

These are proposed thresholds for later decisions. Neither is a forecast. Keep the prelaunch pilot, price study and private playtest separate. Do not promise a launch discount or make the budget depend on a membership.

### Independent reviews for 0.10.6

Both earlier reviews missed the transfer of demo stamps. The [arrival guide](Parting/index.html#preview) now shows the stamp just earned. The player can open **Travel journal → Copy demo stamps** from the full game’s main menu on the same computer and login. Choose only stamps you earned. The offline guest save is shared. The demo keeps its stamps, while totals and postcards stay in the original journal. The guide also explains that all sixteen tickets can be played offline.

| Guide in 0.10.5 | Guide in 0.10.6 |
| --- | --- |
| ![The earlier guide counts services and tickets](Parting/Before-en-preview.webp) | ![Earned stamp and instructions for finding it in the journal](Parting/DemoViews-en-preview.webp) |

agy and Claude separately read the same brief and seven local images. Both identified the platform shortcut, the three increases in scope, the planned private rides and the new stamp instructions. They knew to look for something that could carry forward. The brief supplied the game’s scope. This checks whether a reviewer could read the explanation. It gives no measure of how often players discover it unaided. Retain the reports and images under `Builds/PartingTest/Reviews/`.

| Reviewer | Proposed test before spending more |
| --- | --- |
| agy | See whether at least 30 of 40 players understand the paid value and the next trip unaided. Test price sensitivity with pairs too. Before expanding production, compare actual sales pace with cost recovery. |
| Claude | See whether at least 28 of 40 find the preview unaided and can explain what carries over. Test rides on Steam before relying on them to attract buyers. |

Keep the [uncoached observations](SecondRide.md) separate. Someone who understands stamp transfer may still struggle to board the next train. These thresholds are proposals. No one in the target audience has completed this pilot.

Both recommend one purchase with multiplayer included and no membership at launch. Compare $9.99 with $12.99 in separate groups of 120. A useful starting point is the [relative order volume](PriceDecision.md) needed for equal contribution, about 75.2% under the example costs. Stated intent cannot establish sales. At 10,000 orders, the lower and higher prices cover about 35% and 46% of $105,100 respectively. Even 184 annual memberships at $29.99 would contribute only about $2,700 before archive production and service costs. Leave billing off and hold the paid release until the evidence changes.

### Independent reviews for 0.10.5

The [demo guide](Newsprint/index.html#preview) is available from the arrival platform after a stamp. **RB** or **P** opens the comparison. A second action shows a full-game route without starting it. Players can still take the next train, open the ticket book or leave. There is no countdown to buy, price, subscription or live store link.

| Arrival after the stamp | After pressing RB |
| --- | --- |
| ![Platform with separate controls for free travel, the book and preview](Newsprint/DemoViews-en-platform.webp) | ![One and five walkable interchanges, planned rides and what each player needs](Newsprint/DemoViews-en-preview.webp) |

agy and Claude received the same seven local images and commercial assumptions in separate folders. Both could read the direct shortcut after the receipt disappeared and identify the additional services, tickets, walkable stations and planned private rides. Both missed a visible explanation that demo stamps can carry over. Neither ran a Steam session or observed a player. The local reports, brief and images live in `Builds/NewsprintTest/Reviews/`.

| Reviewer | Suggested evidence for spending more | How to use it |
| --- | --- | --- |
| agy | A working two-account Steam ride, 70% unaided second-trip completion in the pilot and 15,000 wishlists in 60 days | Count completions separately from starts. Treat the wishlist target as an untested marketing hypothesis. |
| Claude | 28 of 40 pilots open the preview unprompted and recall two benefits, plus nine successful Steam sessions out of ten | Check recall before explaining the product. Investigate every failed session. Ten trials alone cannot establish reliability. |

Keep the [pilot](SecondRide.md) voluntary. A player choosing a free ride over the preview is a valid outcome. Keep the existing stop rules and report the suggested measures separately. Decide whether to mention stamp transfer after learning what players remember without coaching. Keep friends on the same product and include multiplayer in the base price after live qualification. Hold subscriptions and paid archives.

Both reviews warn that the **10,000-order illustration covers only about 35% to 46% of the example $105,100 budget**. The [price model](PriceDecision.md) needs 28,741 gross orders at $9.99 or 21,602 at $12.99 under the stated assumptions. At equal exposure, the higher price must retain about 75.16% of lower-price volume to match contribution. Use the 240-person randomised study for stated intent only. Recalculate with actual returns, regional receipts, support cost and purchases before relying on that ratio. An annual membership paid in advance is not a year of proven renewals.

### Independent reviews for 0.10.4

**Keep the complete game a single purchase.** Test $12.99 against $9.99, with the same co-op access at either price. Leave the eight free journeys in the demo during the pilot. Keep the proposed archive pack and recurring billing on hold.

| First stamp in the demo | Full game |
| --- | --- |
| ![One stamp earned out of eight](Daylight/Demo-Stamp.webp) | ![One stamp earned out of sixteen](Daylight/Stamp.webp) |
| ![Start the free journey with A or preview the full game with Y](Daylight/Demo-Book.webp) | ![The ticket strip continues to other lines in the full game](Daylight/Book.webp) |

In [the viewer](Daylight/index.html#platform), select **Compare demo**, then **Ticket 02**. After completing 01 at Tokyo you can let the train leave. On the platform, **RT** or **Space** boards the train for free exploration. **D-pad ↑** or **K** opens the ticket book without starting another journey. In the book, **A** starts the selected ticket. The demo adds a separate **Y** preview.

agy and Claude independently inspected the previous and current controls, then separately compared the demo and full game. Both could distinguish continuing for free from seeing the preview. Both raised the risk that a solo player may exhaust their interest before discovering the other interchanges and shared rides. agy proposed a shorter demo and an earlier preview. Claude questioned whether people reopen the book at all. Keep the demo unchanged until the [unaided second-ride pilot](SecondRide.md) distinguishes discovery problems from choosing to stop. The local briefs, captures and reviews are in `Builds/DaylightTest/Reviews/` and its `Demo/` subfolder. The reviewers inspected stills. They did not buy the game, ride together or measure demand.

Both favor $12.99 with co-op included, subject to evidence. At the [calculator’s example margins](../Tools/Revenue.html), $12.99 needs about 75.16% of the $9.99 order volume to match its contribution. That comparison still leaves an absolute target of 21,602 gross orders to cover $105,100. The 10,000-order scenario falls short at either price. Use the [240-person study](Wayfinding.md#solo-price-study) to choose what to test next. Require [real order and refund evidence](PriceDecision.md) for a paid decision. Prove live invitations with two accounts first and verify full sessions before advertising 16 players.

**Check the denominator before funding extras.** Claude’s initial pack estimate applied 5% to all 10,000 orders. Only 9,200 owners remain after the assumed base refunds. That gives 460 pack orders and about $1,123 against $1,800 of costs. Each gross pack order contributes $2.4423056. The exact threshold exceeds 737, so round up to 738 or 14,760 retained owners at 5% take-up. With the [reserve](#optional-permanent-dlc), require 922 pack orders. The same example produces only 184 initial subscribers. No one has committed to paying either a monthly or an annual fee.

To regenerate each set in an isolated Mac player, use a new directory for each run. The demo uses a disposable journal key in a separate app identity. Each edition must complete 01, keep one stamp after the receipt expires and select 02 without starting it. The [checks](../Tools/check_platforms.py) reject a swapped edition marker.

```sh
python3 -B Tools/check_platforms.py --demo-onward --captures Builds/DemoTicketStudy
python3 -B Tools/check_platforms.py --onward --captures Builds/FullTicketStudy
```

### Independent reviews for 0.10.3

[Compare the controller screens](Onward/index.html#stamp) or [open ticket 02](Onward/index.html#book). After 01, **View tickets** stays on the platform when the stamp fades. Pressing **K** or **D-pad ↑** opens the book. **Start journey** takes the player to the first platform for their chosen route. In this example the next trip is Tokyo → Ōtemachi → Hibiya.

| First nine seconds | After the stamp fades |
| --- | --- |
| ![Stamp for ticket 01 with the next destination at lower right](Onward/en-stamp.jpg) | ![The central action boards the Ogikubo train while the lower right action opens the book](Onward/en-platform.jpg) |

agy and Claude reviewed the same four images and commercial assumptions independently. Both noticed a player might board the departing train instead of choosing another journey. The revised boarding prompt names Ogikubo. The shortcut says **View tickets** in all ten languages. Each reviewer then saw the revised English screens separately. Both correctly distinguished the two actions and both still flagged the returning countdown. agy also flagged the combination of keyboard and controller controls and the platform signage. Claude highlighted the habit of pressing A to confirm as the stamp clears. The evidence is in `Builds/TransferTest/Reviews/` and `Reviews/Final/` within the same build. These are reviews of images from the full build. Actual reactions to the demo remain unknown.

Both advised holding sales and subscriptions. Each identified a commercial risk in requiring two purchases to travel with a friend. agy noted the gap between the illustrative 10,000 orders and the 21,602 to 28,741 needed to break even. Claude also questioned whether the proposed archive pack could repay its own costs. Keep co-op in the base purchase. Leave recurring billing off and defer any extra pack. Observe the [unaided second ride](SecondRide.md), then test $9.99 against $12.99 in the [240-person solo study](Wayfinding.md#solo-price-study) before testing pairs or paid extras. Neither review establishes demand.

### Independent reviews for 0.10.2

**Test whether a player chooses a second ride.** agy and Claude separately examined the same four play captures and budget assumptions. The local files are in `Builds/MorningRideTest/Reviews/`. Both favoured an offline single purchase and deferring paid extras. The default example of 10,000 orders falls well short of recovering the illustrative budget at either price. The proposed subscription stays off. Neither review measures real demand.

| Ticket 01 at Tokyo | Opening the book |
| --- | --- |
| ![Stamp receipt with a controller connected](SaloonLife/Pad.jpg) | ![Ticket 02 toward Hibiya via Ōtemachi](SaloonLife/Book.jpg) |

After alighting, the receipt stays for nine seconds. Press **K**, or use **B** for Menu and choose **Transfer tickets**. The first opening suggests the next unstamped ticket in printed order. In a shared ride both players see the same successor regardless of their private collections. A manual selection or host invitation takes precedence. Starting a journey still takes a separate action.

agy flagged the short hint, the mixed keyboard and controller prompts and the possibility that people will exhaust their interest in the demo. Claude noticed the visible Ogikubo train goes the opposite way from ticket 02. The clock is for that train. The stamp has no deadline. The next trip starts from Tokyo toward Ikebukuro, then connects to Hibiya. The review brief called the carriage dense and described a preference for nearby departures. Busy is a relative setting with open seats, and only the ticket order determines the suggestion. In this example 02 happens to start where 01 ends.

Run the [40-player second-ride pilot](SecondRide.md) before a separate price study. Keep pay independent of play time and ask about intent only after measuring return visits. Separate difficulty finding the book from choosing to stop. Never count the highlighted ticket as a new ride, a survey response as revenue or one Mac’s network tests as Steam validation.

### Independent reviews for 0.10.1

**Stick with the one-time purchase. Keep the archive subscription disabled.** agy and Claude independently assessed the same hypothetical 184 signups and the cost of honouring the final paid term. See the brief, assumptions and replies in `Builds/PlatformLightTest/Reviews/`. The [calculator](../Tools/Revenue.html) and [guide](PriceDecision.md#equal-operating-periods) now separate results over a common period from the cost of fulfilling actual terms.

Both reviewers flagged a problem with reading the 35-month comparison as the price of closing. The final cohort joins in month 12. If no one renews, the last annual term ends in month 23. Continuing overhead through month 35 only makes sense if that spending is committed. Ending all fixed costs immediately at month 23 lowers the no-renewal target to 15,771 starts. A 24-month commitment needs 16,249 and a 35-month commitment needs 21,506. None of these scenarios has demonstrated demand.

* **agy** emphasized the risk of upfront annual receipts masking future spending. The chosen scenario needs 337,050 eligible owners at the assumed 2% signup rate. The cash needed at that threshold understates the shortfall if only 184 people sign up.
* **Claude** highlighted the lack of evidence for the base price, margins, costs and conversion rate. Test the solo journey and measure willingness to return before spending on archive content. Use separate, authorized playtest access for the online trial. Keep price surveys separate from sales.

With identical 35-month overhead and 6,741 starts, the selected rates leave just $8.87 after the contingency. Halving renewal rates leaves a $47,253.40 shortfall. At 184 starts the three equal-period cases all lose over $82,000. Treat these figures as sensitivities. There is no live billing, recurring benefit, upsell or automatic enrollment.

### Independent reviews for 0.10.0

**Keep group rides included in the one-time purchase. Test the solo journey first.** agy and Claude separately read the same [paired-refund scenario](PriceDecision.md#when-the-friend-who-got-in-also-returns-the-game). The development Mac holds their brief, assumptions and separate responses in `Builds/ShoulderTest/Reviews/`. Both checks use hypothetical inputs. Neither assessed actual customer demand.

At $12.99, 10,000 gross orders and the assumed failure rates, both reviewers reproduced **1,030 returned copies** and **$2,716.37 less contribution**. Recovering that difference takes 592 extra orders. Covering the whole budget at the lower margin takes **22,879 gross orders**, up from 21,602. There is no evidence yet that either volume is achievable.

* **agy** pointed out that the upper limit on pairs returning both copies falls from 92 to 69 if the paired buyers have exactly the same return rates as everyone who failed. The total number of copies returned stays the same. Test separate connections before spending money promoting multiplayer.
* **Claude** recommended testing friends on different networks and platforms using closed access. Count every first attempt, even if the players give up. If more than about 5% still fail after a round of fixes, Claude would stop promoting online play and lead with solo travel. Treat 5% as a proposal. A free test can measure access and completed rides. It cannot measure paid refunds.
* Both would defer the $4.99 archive pack and leave subscriptions off. The assumed pack earns about $1,123 against $1,800 in costs. The recurring plan needs thousands of starts and upfront cash. Compare equal operating periods before attributing different funding needs to retention.

### Independent reviews for 0.9.9

**Keep multiplayer included. Lead with the solo journey until external pairs can join reliably.** agy and Claude independently reviewed the same hypothetical [failed join costs](PriceDecision.md#failed-joins). The input, instructions and separate responses are in `Builds/IslandWatchTest/Reviews/` on the development Mac.

At $12.99 both calculated approximately $4.87 in contribution per gross order. If 2,500 of 10,000 buyers try multiplayer and 500 have a failed first join, the example assumes 138 extra refunds and $1,500 extra support. This reduces the result by $2,229.82. At the same mix of failures it takes **481 additional gross orders** to cover that loss. This restores the earlier result, which is still a loss at 10,000 orders. Full break-even rises from 21,602 to 22,639. A comparison of two promotions must charge each for the problems its buyers actually experience. The example is neither measured sales lift nor a general promotion threshold.

* **agy** suggested 40 pairs on separate networks and 100 attempts. Stop for a critical crash, more than three failures among the first 30 attempts or more than five overall. Both friends may refund together. One failed connection can therefore be more costly than the example implies. agy would drop recurring billing entirely.
* **Claude** suggested a larger check of 150 pairs across at least two regions. Halt on lost data or ten failures among the first hundred attempts. Claude would keep recurring billing disabled and review archive rights before sale.
* **Publisher decision.** Start with the smaller [private pilot](SteamPlaytest.md). Record one first join per invited pair separately from retries. If serious failures occur, fix those before expanding to new regions. Repeated attempts by the same players are correlated. Even 95 successful attempts in 100 would establish neither independent first-join reliability nor a causal sales lift. Track completion and unaided returns separately. Both reviewers advised deferring the archive pack. There is no checkout, paid club or requirement to subscribe.

### Independent reviews for 0.9.8

agy and Claude worked separately from the same example. The case, question and original responses are in `Builds/PlatformStepTest/Reviews/` on the development Mac. Their calculations support holding paid extras. They have no evidence yet that enough people will buy the game. Keep multiplayer in the one-time purchase and give both friends access to the private test.

* **agy** would measure the share of visitors who wishlist the game and the share of demo players who finish two journeys. The suggested 30-day pilot would look for at least 400 wishlist additions among 2,000 visitors and 150 two-journey finishes among 500 demo starters. Those are suggested targets. Exclude repeat visits when measuring unique visitors and keep early exits in the demo count. Only use measurements available with the publisher’s permission. Mark missing figures unknown. Clicks on an archive concept cannot establish paid attachment. The calculator already includes a 15% weighted discount, so test higher discounts and enter actual marketing costs before using its forecast.
* **Claude** would first recruit 30 pairs on different networks and look for 24 pairs completing a 15-minute ride with at most one disconnect. That threshold allows interrupted sessions. Also report **zero-disconnect** completions out of all 30 pairs, failed invitations, early exits and returns after a week. A small pilot helps identify failures. A decision to promote multiplayer needs the [full acceptance checks](Launch.md#required-acceptance-checks-before-advertising-multiplayer). Test whether support time and refunds rise specifically after failed joins.
* **Publisher decision.** Start with the smaller [observed demo pilot](Wayfinding.md) while IDs are pending, then run a [private test](SteamPlaytest.md) of pairs. Treat the suggested targets as exploratory. The 240-person survey measures stated preferences. At equal exposure, $12.99 needs about **75.16%** as many gross orders as $9.99 for the same contribution, using $3.656835136 and $4.865494336 per order. Check returns, acquisition cost and support before choosing a price. No price was set.

**Why keep billing off.** Both checked the [early closure stress case](PriceDecision.md#would-ending-access-actually-save-money). At month 24, six months of unavoidable fixed expenses, $2,000 of common wind-down and $4,000 of additional exit work shrink the apparent advantage of cancellation to $4,236.10 with credits. Losing 1,200 future $9.99 orders removes $4,388.20. Early termination then costs **$152.10 more with credit or $246.19 more without**. Opening cash still peaks earlier in the cancellation case, at $80,430 in month 30 versus $84,572 in month 35. This distinction matters when deciding whether to fund all promised service. The example assumes no actual customers or approved cancellation terms.

Using the exact margins also corrects the zero-cost example below. Losing **5,603** orders at $9.99 or **4,211** at $12.99 would consume the baseline saving with credit. The earlier reviewers used rounded contributions. The $4.99 archive pack would lose about $677 at 460 gross orders under the example assumptions, before any additional rights work. Defer it until rights and measured demand justify its cost.

### Independent closure reviews for 0.9.7

agy and Claude independently reviewed the same assumptions. Their brief, case and responses are in `Builds/CourtesyTest/Reviews/` on the development Mac. Both chose the one-time purchase with multiplayer included as the first product to test. Neither established demand. Give each member of a pair access to a closed test. Use separate computers on different networks, record who connects and finishes a trip together without disconnecting, then count how many pairs return. Keep unsuccessful attempts in the denominator. Track actual purchases by both players separately from stated willingness to pay $9.99 or $12.99.

Both checked the [early closure example](PriceDecision.md#early-closure). With 184 illustrative starts, stopping after month 24 leaves 139.15 prepaid member-months. The studio would need to advance the $264.30 refund. A possible $94.09 credit would bring the cost down to $170.21.

| Illustrative choice at month 24 | Loss including contingency | Opening cash required |
| --- | ---: | ---: |
| Finish paid terms through month 35 | $82,071.69 | $82,072 |
| Close immediately and receive credits later | $61,585.59 | $61,814 |
| Close immediately without credits | $61,679.68 | $61,814 |

agy flagged the assumption that eleven months of fixed costs and contingency disappear immediately. Those months alone cost $20,625. Claude flagged the conflict with the commitment to finish every paid term. The apparent $20,486.10 saving with credits disappears if closure costs that much or if lost trust costs 5,598 base orders at $3.66 contribution each, or 4,207 at $4.87. These use rounded margins. Retain the commitment to finish paid terms in any future plan. The refund calculation is a stress test and assumes no authorization to terminate prepaid access.

Keep recurring billing disabled. Even with renewals, the example requires 6,741 starts and $22,870 up front at that scale. A permanent $4.99 archive pack would need rights clearance and **738 gross orders** to cover $1,800 under the example deductions. The calculation already includes 5% returns, so counting only retained buyers would deduct returns twice. At 5% take-up among 9,200 owners only 460 would order.

### Independent funding reviews for 0.9.6

agy and Claude received the same example in separate sessions. The prompt, assumptions and unedited responses are in `Builds/ArrivalTest/Reviews/` on the development Mac. Both recommended a closed test of pairs on separate machines before investing in extras. Both flagged the cost of rights clearance. Neither reviewer had measured demand, a distribution agreement or a supplier quote.

| Illustrative offer | What the review found | Decision |
| --- | --- | --- |
| Single purchase, with offline and group play | 10,000 orders fall far short at both proposed prices. Requiring both riders to own a copy could make it harder to get friends aboard. | Test whether pairs join, finish and choose to return. Track failed joins separately from willingness to pay. |
| One permanent $4.99 archive | agy estimated 737 gross orders to cover $1,800 before contingency. Claude put that near 8% of 9,200 owners. The assumed 5% yields 460 orders. | Defer. Recalculate after actual quotes for rights, production, localization, support and contingency. |
| Optional $2.99 monthly or $29.99 annual archive access | agy highlighted that annual renewals can increase losses at low volume. Claude raised early closure, refunds, moderation and multiplayer QA. | Keep billing disabled. A prepaid term creates future work even if no one else joins. |

**Check the cash separately.** The [funding worksheet](PriceDecision.md#archive-club-funding) counts service costs through the final paid month. Claude questioned whether those costs were included. The renewal example pays for months 25–35, including $20,625 of fixed costs with contingency. It assumes the studio delivers every term. A forced early shutdown with refunds would be a different case. At 184 starts, projected shortfalls including contingency are $82,071.69 with renewals and $63,028.10 with only the initial payments. With renewals, even 6,741 starts clear the budget by just $8.87. The peak cash need reaches $22,870 in month two with a one-month payout delay. These figures are model outputs, not an authorized budget.

### Paired price reviews for 0.9.4

agy and Claude separately reviewed the same proposed paired study and example budget before the final worksheet changes. The brief and replies are in `Builds/RendezvousTest/Reviews/` on the development Mac. Both leaned toward testing $12.99 once because it needs fewer paid orders under the example assumptions. Both advised against committing to recurring revenue. Neither found evidence of paying demand.

* **agy** flagged social pressure when a friend or observer hears the answer. The [worksheet](../Tools/PairPrice.html) now gives each rider a separate prompt and asks about certainty and competing purchases. The team can still read individual responses later. The higher price loses its estimated margin advantage if volume falls too far or refunds increase enough.
* **Claude** flagged selection bias among friends who already played for free. Set eligibility, decision limits and stopping rules before recruiting. A large gap in stated interest warrants investigating the two-copy cost. Compare actual contribution after refunds before making a financial decision.

The model’s 75.2% break-even ratio compares gross orders. Applying that ratio to two unpaid answers would assume a known relationship between intent and checkout, and would omit single buyers. The [pilot protocol](PriceDecision.md#paired-reminder-pilot) keeps separate denominators. No eligible live Steam session or responses have been observed.

### Separate price reviews for 0.9.2

agy and Claude each saw the same written case, including the assumptions for the [permanent pack](#optional-permanent-dlc) and the two membership terms. They worked independently. The local copies in `Builds/SeatmateTest/Reviews/` include the question, the case and both unedited replies. Neither reviewer had customer data.

**Their common concern was the second copy.** A friend can join a closed test for free and still decline to pay at release. Show both prices per pair as well as per person. At the example US prices, two new customers would pay $19.98 or $25.98 before any applicable taxes. Using unrounded contribution per order and unchanged costs, $12.99 needs about **75.2%** of the $9.99 order volume to match its contribution. A 24.8% loss of volume would use up the higher price’s advantage. That comparison alone cannot establish the size of the audience.

| Reviewer | What to measure | What could change the decision |
| --- | --- | --- |
| agy | Randomly assign a price per pair. Ask each partner privately whether they would request a launch reminder at that price. Divide joint opt-ins by all randomized pairs, including unanswered invitations. | If both opt in at comparable rates and the higher price retains enough interest, carry it into the next study. Track individual interest separately. |
| Claude | Proposed a future choice between a participation payment and a copy plus the remaining amount. Divide copy choices by all enrolled individuals within each price arm. | Prefer the higher price only if the lower confidence bound on the take-up ratio clears the contribution threshold. A study limited to demo finishers still cannot predict total orders. |

**Decision.** Start with the unpaid opt-in question after a successful ride on two machines. Tell everyone upfront that each online rider needs access. Assign one price to both members of a pair and analyse responses together so that two partners do not count as two independent experiments. Keep research consent separate from contact permission. No keys, compensation, outreach or payments have been authorized. Keep these responses out of the sales ledger. Both reviewers deferred DLC and recurring charges. The proposed monthly and annual plans remain disabled.

**Two checks on the replies.** Claude’s 923-order estimate used the rounded $2.44. At $2.4423056 per pack, 921 orders yield $2,249.36 and 922 yield $2,251.81. The latter clears $2,250. The 9,200-owner example starts at 10,000 gross orders after 8% reversals. It is a loss scenario, separate from the gross orders needed to cover the base game. The [calculator](../Tools/Revenue.html) now shows both the base and combined result and keeps full precision until display.

### Independent reviews during 0.9.1

**No clear preference for the revised stills.** agy and Claude reviewed six more pairs independently. Each saw the same brief, three paired platform views and three paired frames from the film, with no version labels. Both opened all twelve files. The original views, the brief, the version key and both reports are in `Builds/CombTest/Reviews/` on the development Mac. The preview used more geometry in the upper hair than the packaged build. Neither reviewer played the game or judged movement. Use the [finished films](Passengers.md#replay-the-seat-action) for that comparison.

* agy rated all six pairs even. The jacket shoulders still look boxy, and the shadows under commuters are faint.
* Claude rated five even and slightly preferred the older Chiyoda seated frame. Review the face shading under the chin, the hand on the guide and the bend in the sleeve. A comment about the station spelling was checked against the sign and all four [line records](../Assets/Resources/Tokyo1980.txt). They use Ōtemachi with a macron.

Both recommended testing $9.99 and $12.99 as single purchases and deferring expansions and recurring plans. In the demo pilot, ask for a passenger realism rating before presenting price choices. Record whether participants want more trips after eight tickets and why. Test internet rides with actual Steam identities before including multiplayer in a store pitch. These reviews supply hypotheses. No players have been surveyed here and no sales have been demonstrated.

### Independent reviews of 0.9.0

**Neither reviewer preferred either version in any of the six pairs.** agy and Claude separately assessed the same twelve numbered stills and commercial brief. Both opened all twelve images. Neither had the version key, the other report, the game, a film or customer data. The two reviews are useful for spotting visible defects. They give no evidence of customer demand or preference for the [new walking and boarding motion](Passengers.md#boarding-at-ōtemachi-in-090).

The original brief, images and reports are on the development Mac in `Builds/FootfallTest/Reviews/`. The 0.9.0 images are 01 (Marunouchi), 04 (Chiyoda), 06 (Mita), 07 (Tōzai), 09 (Chiyoda carriage) and 12 (Mita carriage). Each adjacent partner is from 0.8.9.

* **agy** highlighted mask-like faces, skin shading, stiff fingers and weak contact shadows. A player may see enough in the free demo to skip the full game. Measure return visits and how many players want the additional routes.
* **Claude** singled out solid hair silhouettes, repeated commuters and stiff hands. Overstating visual fidelity could lead to disappointed buyers and refunds. Check the signs and the red drink advertisement before using those views on the store.

Use actual gameplay in the pitch and describe the reconstruction as an interpretation of 1980 Tokyo. Both reviewers recommended testing a one-time $9.99 purchase against $12.99, verifying rides with real Steam accounts and waiting for evidence of demand before offering expansions or an archive. Evaluate character realism and acceptable prices separately. A paid archive would also need repeat use, a sustainable content schedule and evidence that buyers prefer it to permanent additions. Keep the proposed $2.99 monthly and $29.99 annual plans disabled.

### Independent reviews of 0.8.7

**Both reviewers would test $9.99 once and defer paid additions.** Neither recommended the archive subscription. Both questioned how much a buyer would gain beyond the four-line demo. Neither has sales or retention evidence. Keep the planned $12.99 comparison and hold publication pending a [player study](Wayfinding.md#solo-price-study).

agy and Claude independently inspected the same 44 numbered stills. Each confirmed all were available. They received the same brief without the version key or each other’s review. The original files on this Mac are in `Builds/ThresholdTest/Reviews/`. Neither reviewer played the build or watched the film.

| Scene | 0.8.6 → 0.8.7 | agy | Claude |
| --- | --- | --- | --- |
| Marunouchi commuter | 12 → 11 | Tie | Tie |
| Chiyoda commuter | 13 → 14 | Tie | Tie |
| Mita commuter | 15 → 16 | 16, less bulk at the shoulder | Tie |
| Tōzai commuter | 18 → 17 | Tie | Tie |
| Tōzai and Marunouchi windows | 27 → 22 and 28 → 21 | Tie | Tie |

**Store footage.** agy chose image 23, the Mita platform. Claude preferred 33, inside the car. Both saw stiff joints and waxy faces. Most of the [measured clothing changes](Passengers.md#passing-commuters-in-087) did little to change their impression. Have players inspect a raised arm, a briefcase grip and adjacent commuters in motion.

**The boarding sequence needs context.** agy suspected the camera crossed the wall in 43. Claude thought the three stills showed a cut and read the accelerated clock as a departure timer. The [six-second excerpt](Boarding.mp4) and [camera trace](TozaiWalk.md#cross-the-sill) show that the viewpoint stays centred in the opening. The near jamb passes on the right as the rider turns. The ×10 label applies to time of day. The boarding countdown runs in real seconds. Test how often players misread those clocks and whether the door frame blocks their view.

**Controller and offer.** Both identified X, the third row, A, LB/RB and B for reaching ticket 12, browsing and returning. Both pointed out that the cursor can cover the small line about skipped stops. agy wanted a clearer selected row and preferred the overview in 40. Claude preferred the multilevel Shinjuku walk in 37. Both correctly counted zero and two marks selected and raised concerns about shared computer logins.

**Pilot suggestions.** Each proposed 40 participants, half using a gamepad. agy suggested a minimum 80% unassisted comprehension and navigation rate plus 25% firm purchase intent at $9.99. Claude proposed a 70% completion minimum and a 25% click threshold at $9.99. These are proposed thresholds. Track intent, clicks and purchases separately. Do not count any of the reviews as demand.

### Independent reviews of 0.8.6

**Keep the free demo and test a $9.99 single purchase.** agy and Claude both deferred permanent additions until sales and repeat play justify them. Both advised against the monthly and annual archive. The demo already includes the four-line walk. Show what a player can do at a second interchange before asking how much they would pay.

Each reviewer independently examined the same 38 numbered stills, including eight frames from the silent [Tōzai ride](TozaiWalk.md). Both confirmed all were readable. The comparison key was withheld. The brief, images and replies are in `Builds/MitaTest/Reviews/` on the development Mac. Neither reviewer played the game. These judgments cannot establish demand, performance, the feel of walking or the quality of online play.

| Scene | 0.8.5 → 0.8.6 | agy | Claude |
| --- | --- | --- | --- |
| Marunouchi commuter | 12 → 11 | Tie | Tie |
| Chiyoda commuter | 13 → 14 | Tie | Tie |
| Mita commuter | 15 → 16 | Tie | 16, more natural closed smile |
| Tōzai commuter | 18 → 17 | Tie | Tie |
| Tōzai windows | 27 → 22 | No visible difference in glass | No visible difference in glass |
| Marunouchi windows | 28 → 21 | Softer floor reflections in 21 | Less sign detail in the floor in 21 |

**What to film.** agy chose 36, the departure toward Takebashi. Claude chose 33, the first view of the straps and a standing commuter. They disagreed on the camera perspective during the walk. Show the whole boarding action at normal speed. Both saw stiff, similar-looking passengers and little reflection in the glass. The [measured changes](Passengers.md#passing-commuters-in-086) were hard to see in most portrait pairs. Inspect faces, shoulders and hands in motion before using close-ups.

**What to test with players.** Both identified the correct keys for tickets 09 and 12, read both connections correctly and preferred showing Shinjuku’s walk to B5. Both recognized zero and two selected stamps, raised concerns about shared logins and wanted clearer gamepad guidance. Ask new players to find the Shinjuku ticket unaided and select only their own stamps on a test account. Record controller and keyboard results separately. Claude suggested pausing price work if fewer than nine of the first twelve can explain the offer or copy the right marks. agy proposed a larger 50-person play study with a 20% task failure limit. Treat these as proposals. Keep the [planned price comparison](Wayfinding.md#solo-price-study) separate from usability tests and actual purchases.

### Independent reviews of 0.8.5

**Both reviewers chose $9.99 for a single purchase.** agy and Claude would keep the $2.99 monthly and $29.99 annual archive disabled. Both would consider permanent additions after measuring demand. In the previous round Claude favoured $12.99. Both now questioned whether another eight tickets and the current character quality would justify the higher price. Keep the two prices in the [planned study](Wayfinding.md#solo-price-study). An assessment of screenshots cannot predict revenue.

The reviewers independently inspected the same 38 images, including eight frames from one ride. Each reported seeing every image. They received the same prompt without the other review or the passenger comparison key. Neither played the game. Their responses and brief are in `Builds/TailorTest/Reviews/` on the development Mac.

| Scene | 0.8.4 → 0.8.5 | agy | Claude |
| --- | --- | --- | --- |
| Marunouchi commuter | 12 → 11 | Tie | 11, cleaner collar |
| Chiyoda commuter | 13 → 14 | Tie | 14, less halo at the neck |
| Mita commuter | 15 → 16 | Tie | Tie |
| Tōzai commuter | 18 → 17 | 17, collar tucked in | 17, less halo at the neck |
| Tōzai windows | 27 → 22 | Tie | Tie |
| Marunouchi windows | 28 → 21 | Tie | Tie |

**What to show.** agy chose 23, the Mita platform. Claude chose 36, the departure toward Takebashi. Both noticed stiff hair, faces with a waxy finish, awkward shoulders, sparse crowds and glossy floors. Review passengers in motion before using close views. The window pairs had the same glass finish. Neither reviewer saw a meaningful difference there.

**What to test next.** Both read the enlarged Shinjuku and Ochanomizu tickets correctly. They chose 37, the Shinjuku walk down to B5, as the better reason to buy. Both had doubts about finding the right row from the overview. They recognized that the first copy screen selected nothing and the second selected two marks. Both noted the risk of copying another person’s marks on a shared login. Observe the [first unaided opening](Wayfinding.md#can-a-rider-find-and-read-a-ticket-in-085), then compare a recording of the Shinjuku transfer with the static page. Leave all eight demo tickets available while testing.

**Suggested decision rules.** Each reviewer proposed a separate 40-person pilot. agy suggested revising the offer below 75% understanding which transfers are included, below 35% expressing $9.99 purchase intent or above 25% citing the characters or lack of activities as a reason to pass. Claude suggested revisiting onboarding below 60% completing a first ticket unaided in ten minutes or below 20% of $9.99 finishers adding it to a wishlist. These suggestions use different outcomes and denominators. No players have been recruited. Keep preview observations separate from the preplanned price comparison, and count only actual orders and refunds in the [paid worksheet](../Tools/Revenue.html#paid).

### Independent reviews of 0.8.4

**Keep the single purchase and test both prices.** agy chose $9.99 because the characters and activities need work. Claude chose $12.99 for the breadth of the network. Both opposed launching the proposed $2.99 monthly or $29.99 annual archive. agy would defer expansions. Claude would consider permanent purchases for new regions or interchanges. Neither review establishes willingness to pay. Keep the eight-ticket demo intact while testing whether people return for a second journey.

Each reviewer inspected all 36 stills independently with the same brief and no access to the other response. On the development Mac see `Builds/GazeTest/Reviews/` for the images, brief, `agy.md` and `Claude.md`. Neither played the game or watched the film. The comparison order varied. The window pairs tested whether a reviewer would report a difference in a finish we had left alone.

| Scene | 0.8.3 → 0.8.4 | agy | Claude |
| --- | --- | --- | --- |
| Marunouchi commuter | 11 → 12 | Tie | 12, less glare under the chin |
| Chiyoda commuter | 14 → 13 | Tie | Tie |
| Mita commuter | 16 → 15 | Tie | Tie |
| Tōzai commuter | 17 → 18 | Tie | 18, softer collar shadow |
| Tōzai and Marunouchi windows | 27 → 22, 28 → 21 | Tie | Tie |

**Choose the store image with players.** agy chose [23 on the Mita platform](MitaPlatform.png). Claude chose 33, the view down the Tōzai aisle at 35 seconds in the [continuous take](TozaiWalk.md). Both could describe boarding and the moving train. Both saw rigid hair, collars and faces. Claude spotted repeated commuters and questioned newspaper contact. agy also called out the shoulders and sparse platform. The [image measurements](Passengers.md#where-passengers-look-in-084) establish a rendering change, while these reviews put the visible gain mostly at the collar. Check movement, boarding comfort and character variety in a hands-on trial.

**What readers understood.** Both distinguished riding through Tokyo from changing there on foot, identified one versus five walking interchanges, and described the steps on the transfer cards. Both counted zero and then two selected stamps and identified the shared computer login. They found the cards dense, especially at small sizes. They noticed “gold” in English and “yellow” in Japanese for the same Ginza train. Have native readers check colour cues and the wording about progress that stays separate. Neither reviewer could tell how long the paid journeys would hold their interest. A service count alone did not answer that question.

**Test before launch.** Claude proposed 24 first-time riders and a pause if fewer than 17 complete ticket 02 unaided within ten minutes or fewer than 20 understand the shared save. agy proposed 100 potential customers and a delay below 50% completing a transfer, above 20% misstating scope or below 25% choosing $9.99. These are alternative proposals. Keep the existing [pilot and separate price study](Wayfinding.md) and report exits, time to transfer, stamp comprehension and return visits separately. Do not count a hypothetical purchase as a sale. With no true demand data, the projected 6,741 archive starts with renewals and 16,249 without renewals remain cost illustrations.


### Independent reviews of 0.8.3

**Test $9.99 for a single purchase. Keep recurring billing off and defer additional products.** agy and Claude reviewed the same 32 numbered stills separately. Each saw four interior pairs and two exterior pairs with build labels hidden and the order varied. Four other images came from the continuous walk. Neither reviewer played the game or watched the movie. The complete inputs, prompt and responses are under `Builds/VistaTest/Reviews/` on the development Mac.

| Scene | 0.8.2 → 0.8.3 | agy | Claude |
| --- | --- | --- | --- |
| Marunouchi | 11 → 12 | 12, readers visible | 12, less staring and greater depth |
| Chiyoda | 14 → 13 | 13, clear sightline and grip | 13, seated rider visible |
| Mita | 16 → 15 | 15, more natural posture | 15, paper visible and convincing grip |
| Tōzai | 17 → 18 | Tie, one distant obstruction trades places with another | Tie, little change in front |
| Tōzai glass | 27 → 22 | Sees a pale streak in 22 | Tie, blurred reflection |
| Marunouchi glass | 28 → 21 | More sheen in 21, still cloudy | Tie, both too faint |

Both flagged stiff figures and faces. agy preferred [31, the arriving train](TozaiWalk.png) for the store. Claude preferred [23, the Mita platform](MitaPlatform.png). Show players the [whole approach](TozaiWalk.md) and a ride before asking about the value of the extra services. agy wanted to see boarding and riding. Claude could not tell from the sequence how the two trains relate. The ×10 label beside the time of day also raised a question. The boarding countdown and walk use game seconds.

**What players might misunderstand.** Both distinguished riding through Tokyo from changing trains there, and described the demo and full game consistently in English and Japanese. Both recognized the shared journal risk and the two marks selected in image 10. Only agy explicitly recorded zero selected in image 09. The game cannot identify who earned a mark under a shared login. Repeat the [shared-computer exercise](Wayfinding.md#two-riders-sharing-one-login-in-082) using the new empty selection. Report any mistaken copies separately from earlier builds.

**What to measure.** Both thought the extra walking interchanges and services needed a clearer demonstration. They agreed on the first price to test and on holding expansions. Their 40-person studies use different rules. For a small exploratory test, use agy’s 45-minute version with first-time players before showing the price. Stop and revise if fewer than 24 of 40 finish two tickets unaided or fewer than 12 of 40 express willingness to buy at $9.99. Claude proposed 30 minutes, five comprehension questions and a separate cutoff of ten definite buyers for considering expansion work. Do not combine samples or choose a rule after seeing the answers. Keep exploratory participants out of the [price comparison](Wayfinding.md#solo-price-study). Neither screen preferences nor declared intent establish sales, recurring demand or a viable budget.


### Independent reviews of 0.8.2

**Hold the paid launch.** agy and Claude each reviewed the same 28 numbered pictures in separate sessions. The six comparisons hid the build labels and varied the display order. Both picked [23, a Mita platform view](MitaPlatform.png), for the store. Show an uncut ride as well. These stills leave the length, pace and replay value of a trip unclear. Neither reviewer played the game, tested a network connection or offered to pay.

| View | 0.8.1 → 0.8.2 | agy | Claude |
| --- | --- | --- | --- |
| Marunouchi aisle | 12 → 11 | 12, clearer sightline | 12, better depth |
| Chiyoda aisle | 13 → 14 | 13, space around the reader | 13, less staring and overlap |
| Mita aisle | 15 → 16 | 15, clearer separation | Tie, stiffness versus crowding |
| Tōzai aisle | 18 → 17 | Tie, gaze versus obstruction | 17, gaze directed away |
| Tōzai windows | 27 → 22 | The old reflection obscured the seats. Aim for the subtle effect in 28. | 22 removes a ghostly silhouette |
| Marunouchi windows | 28 → 21 | 21 has almost no reflection | 28 makes the glass easier to see |

The standing passengers can appear to intersect seated knees, particularly in [14](ChiyodaAisle.png) and [16](MitaAisle.png). Inspect them from both sides during motion. A still cannot separate depth occlusion from a mesh intersection. Keep clear space around seated readers and check where passengers look. Tune the [window response](Coachwork.md#carriage-light-and-glass-in-082) at oblique angles separately. Claude queried a possible brand in two earlier images. The [source art](../Assets/Resources/Showa/Posters.png) shows a red telephone ad reading もしもし。 and a yellow-green レモン水 ad. Keep the artwork in the publisher’s rights review.

**What came across.** Both could distinguish riding through Tokyo from changing trains there. Both identified four demo services, eight tickets, a single walkable interchange and a separate Shiosai route. They recognized the full game’s 29 Tokyo services, 16 tickets and five walking transfers. Both understood that the demo and offline guest journals are separate and shared within a computer login. The [guide](../Tools/Services.html) helped with line names, separate logins and branch counting. Test that last point inside the game without the guide.

**What to try next.** Claude proposed a [six-pair test](Wayfinding.md#two-riders-sharing-one-login-in-082) of stamp ownership and sync expectations. agy favoured $9.99 with possible permanent expansions. Claude left the $9.99 versus $12.99 decision open. Keep the existing price study separate from any hypothetical archive question. agy proposed a 40-person screen, dropping the archive below six expressions of interest and holding launch below 20 people who complete two transfers, express at least $9.99 intent and report no blocking crowd issues. Even a pass would leave costs, conversions, renewals and ongoing service quality unproven. Keep recurring billing disabled.

The original questions, numbered images and responses are in `Builds/LumenTest/Reviews/` on the development Mac.


### Independent reviews of 0.8.1

agy and Claude each inspected the same 24 screenshots independently. The brief withheld the version order in four carriage pairs. The original images, brief and replies are in `Builds/GripTest/Reviews/` on the development Mac. These are two AI assessments of stills. Neither reviewer played the game, observed customers or measured sales or retention.

| Question | agy | Claude |
| --- | --- | --- |
| Which cars look more occupied? | Chose 12, 13, 16 and 17 for the standing passengers. | Same four, with 17 nearly tied. |
| What still looks wrong? | Rigid hands, weak shadows under shoes and rails that appear to cross seats. | Hands seem to reach for distant straps, some riders look alike and the figure in 22 looks transparent. |
| What might prevent a purchase? | The counts reveal little about the variety of the 29 services. Save and online options remain unclear. | Families could mix up stamps on a shared login. The guest screen made all paid progress look local. |
| Would they launch? | Hold for visual fixes, clearer routes and a fixed demo test with real players. Favors $9.99. | Would consider a solo launch at $9.99 after resolving the apparent transparency and save confusion. |

**What the comparisons establish.** All four choices were 0.8.1 interiors, compared with 0.8.0. Both reviewers chose 23, the Mita platform sign, open door and visible passengers, as the clearest introduction to the game. Test that framing in motion. The [grip test](../Assets/Tests/PlayMode/PassengerTailorTests.cs) checked the hand anchor against the ring position within 1 mm across 216 poses. The [seat check](../Tools/SeatClearance.cs) found clearance from the posts in its seated samples. Check finger contact, rail silhouettes and the window reflection in 22 from moving viewpoints. A stopped train in a paused scene cannot demonstrate boarding behavior.

**What to clarify.** Both read the eight demo tickets, sixteen total and five walkable interchanges correctly. The [English and Japanese service guide](../Tools/Services.html) now names each service and lists every stop. Use it after the unaided check. Follow it with a complete additional trip such as ticket 11. Images 09 and 10 show the shared offline guest. The second shows a [manual selection](DemoStamps.md), with no way to identify who earned each stamp. Copying leaves the originals in the demo. Journey totals and postcards stay separate. A signed-in Steam profile has a separate save path. Hold Cloud and multiplayer claims until [real-account checks](SteamReadiness.md) pass.

**Next decision.** Try Claude’s [ten-person comprehension check](Wayfinding.md#reading-the-offer-in-081) separately from the unassisted ride. Follow agy’s proposal to keep the demo fixed for the [price study](Wayfinding.md#solo-price-study). Give each of 240 new riders one assigned price, $9.99 or $12.99, after the opportunity for a voluntary second trip. Leave subscription and expansion questions out of that comparison. Both reviewers opposed a monthly archive. Consider a permanent expansion only after the base game demonstrates repeat use and covers its own costs. Stated interest cannot replace [paid outcomes after refunds](PriceDecision.md).

### Independent reviews of 0.8.0

**Test the $9.99 one-time offer first. Keep subscriptions disabled.** agy and Claude separately reviewed the same 24 numbered game captures. Neither received the version labels for the four carriage pairs. Both saw images only. The local `Builds/AutumnTest/Reviews/` folder contains the brief, pictures and complete replies. Neither reviewer measured willingness to pay, player retention or likely revenue.

| Question | agy | Claude |
| --- | --- | --- |
| Which cars look more occupied? | Chose 12, 13 and 17. Tied 15 and 16. | Same choices. The Mita reader appeared to switch sides. |
| Which view best explains the game? | 23, the Mita doorway with a destination and riders in view. | 23, for the same reasons. |
| What looks wrong? | Repeated poses, no standing passengers, weak contact shadows and an apparent post through a reader’s sleeve in 17. | Repeated faces, apparent overlaps between neighbours in 12 and 13, and a figure that looks transparent in 22. |
| What might prevent a sale? | The service count does not show how long or varied a trip is. Hold until people try the demo and return for more rides. | A shared computer login can mix stamps from two people. Clarify where progress lives and show the price before purchase. |

**Reading the images.** The 0.8.0 interiors are 12 (Marunouchi), 13 (Chiyoda), 16 (Mita) and 17 (Tōzai). The other four are 0.7.9. The question asked about occupancy. A preference here does not prove realism. Image 22 includes the passenger reflected in the window. If that reads as a translucent rider inside the car, test reflection strength from moving viewpoints. The [geometry check](Coachwork.md#do-passengers-touch-the-rails) found space between the riders and the posts in all sampled poses. Check the silhouettes in motion as well.

**Next decision.** Keep the free solo ride intact. Start the [observer study](Wayfinding.md#guide-and-guest-journal-in-080) without assistance. Ask shared-computer users who owns each stamp, which items come across and what stays local. Have players choose a second trip before showing any prices. Compare $9.99 and $12.99 with separate groups using a clearly marked research offer. Use the actual regional Steam price when available. Keep survey answers, voluntary repeat rides and paid purchases separate in the [price decision](PriceDecision.md). Reconsider a permanent expansion only if the base game covers its own costs.

### Independent reviews of 0.7.9

**Test the one-time purchase with new riders. Hold the paid launch.** agy and Claude separately inspected 24 numbered game captures, including four pairs with version labels hidden. Both identified the four free subway services, eight included tickets, five full-game interchanges and the shared offline save. Neither saw a price in the game, played a ride or measured demand. The prompt, images and both responses are in `Builds/RailTest/Reviews/` on the development Mac.

| Question | agy | Claude |
| --- | --- | --- |
| Which train looks more convincing? | Preferred the new Tōzai, Chiyoda and Mita views. Called Marunouchi a tie. | Preferred the new Tōzai frame, where a coat accompanies the hands. Called the other exteriors ties. |
| What still breaks the illusion? | The blue-green reflection looks too strong. Passengers need better contact shadows and the four cars repeat posters and fittings. | Reflections look absent at some angles. The same passengers sit in the same places in every aisle shot. |
| What might stop a purchase? | The service count does little to demonstrate the variety of travel, especially above ground. | Someone sharing a login could assume their copied stamps are private or follow them to a different computer. The two sets of five tickets can sound additive. |
| Would they sell it? | Wait for unguided tests and stronger evidence of route variety. Start by testing $9.99. | Favors a single paid game after visual and save issues are resolved. Leans toward testing $12.99 given the additional services. |

**Decision.** Both questioned recurring billing. Keep the monthly and annual options disabled. Use the [five-rider pilot](Wayfinding.md) to watch for an unaided transfer, then ask riders to explain what buying adds, how many tickets are included and who can see their stamps. Ask where those stamps will be on a second machine. If riders expect private or synchronized guest progress, revise the warning and repeat with fresh participants. Show a continuous above-ground ride alongside the underground change in the next visual review. Keep price questions out of the pilot. Use separate participants for [the price study](PriceDecision.md) and distinguish stated preference from purchases net of refunds.

### Independent reviews of 0.7.8

**Keep testing a one-time purchase.** agy and Claude independently reviewed the same 18 images with the build order hidden. Find the brief, both unedited assessments and the numbered images in `Builds/SatinTest/Reviews/` on the development Mac. They saw the demo and guest journal, with no access to Steam, sales figures, moving footage or each other's answers.

| Issue | agy | Claude | Next test |
| --- | --- | --- | --- |
| Which carriage looks more convincing? | Chose 11, 14, 16 and 17. Repeated saloons and flat metal still stand out. | Chose the same four, narrowly on 11. The earlier red paint reflected more of the lights. | These four are the current build. The broken streak in 15 and 18 belongs to 0.7.7. Show the [new motion study](Coachwork.md#watch-in-motion) to riders. Ask whether the reflection in the blue seats looks like a person standing on the platform. Both reviewers noticed hands that looked detached in 14. |
| What is worth owning? | Understood the counts but questioned the extra variety beyond the first eight tickets. | Understood that only Ōtemachi offers a walking transfer in the demo. Asked who owns progress on a shared device. | Show a whole extra journey. Test whether players can identify what belongs to the offline guest and what will still be there on a second computer. No Steam Cloud claim follows from a guest save. |
| Is the product ready? | Hold the paid release. Test $9.99 first and compare $12.99. | Conditional support for a single purchase once visual and save issues are resolved. Did not choose a price. | Keep the [archive](#feasibility-and-operating-limits) disabled. Compare prices only once the demo is clear. Use paid expansion costs only after the base game shows repeat use. |

Claude suggested an unaided comprehension test and agy a fixed-window demo study with explicit purchase intent and a wishlist target. Use the existing [30-finisher check](Wayfinding.md#five-interchange-guide-in-078) before the separate [price study](Wayfinding.md). Count everyone who starts and record how many never finish. Keep wishlist movement, stated intent and completed orders separate. Reviewer choices give no estimate of demand or earnings.

### A solo purchase in 0.7.7

The 0.7.7 demo ended its preview with a five-transfer guide. The first row gives the free walk at Ōtemachi. The next four show transfers at Shinjuku, Ochanomizu, Tokyo and Akasaka-mitsuke. The price test should ask whether people want to make those trips.

agy and Claude each inspected the same 18 stills independently. Read their full responses, brief and numbered images in `Builds/EnamelTest/Reviews/`. The reviewers had no game session, sales data or results from the other review.

| Question | agy | Claude | Decision |
| --- | --- | --- | --- |
| What makes the train convincing? | Chose 12, 13, 16 and 17. Pointed to seams and shading but found the passengers stiff and the windows flat. | Chose the same four, with little confidence in the two distant pairs. Saw jagged highlights above the windows. | All four were the new version. Use the close views to inspect the [finish](Coachwork.md). Check the roof reflection in motion before choosing store images. |
| What does the buyer gain? | Identified the four extra transfers and eight new tickets. Wanted clearer line names. | Understood the demo boundary but questioned counting local and rapid services separately. Flagged the Japanese wording about 29 services. | Lead with playable journeys. Explain the count using a stopping pattern. Have a native reader check that the Japanese text clearly refers to the services in this game. |
| What happens to stamps? | Found the local recipient unclear and wanted the demo to name the items that carry over. | Warned that a buyer could expect stamps on a second computer. | [Explain the recipient](DemoStamps.md) before copying. Verify the distinction between the local guest and a Steam profile with real accounts. |
| What is worth charging for? | Favoured $9.99. Suggested observing completion, discovery and interest in the solo game. | Favoured $9.99 unless the extra trips make $12.99 credible. Suggested testing understanding of the paid offer and save location. | Keep $9.99 and $12.99 as competing one-time offers for the [solo study](Wayfinding.md#solo-price-study). Offer no subscription. Consider a new period or district only after measuring demand for the base game. |

Neither recommended a paid launch now. Both questioned reflections near the roof and save ownership independently. These observations help choose what to test with riders. They cannot predict sales. Before the price study, [observe 30 first-time finishers](Wayfinding.md#five-interchange-guide-in-078) without pointing out the preview. Keep the count of people who never finished. An understandable offer can still be one people decline to buy.

### The platform comparison in 0.7.6

**Keep the proposed launch a single purchase.** Test US$9.99 first, with US$12.99 as the comparison. Keep the $2.99 monthly and $29.99 annual [archive plans](#archive-club--design-under-evaluation) disabled. A permanent route expansion would fit the existing collection if players return and the base game covers its costs. We have no customer results to support either add-on.

agy and Claude separately reviewed 18 stills, including two pairs without version labels. They then each reviewed the same six images of a [solo travel guide](../Tools/Transfers.html). The two review sets, briefs and original replies are in `Builds/DetailTest/Reviews/` and its `Guide/` folder. The second pass used the same reviewers. Claude indicated that an earlier review was visible in its project context. These are AI critiques of the presentation, with no game sessions, sales or customer survey behind them.

| Question | What the reviewers saw and what we changed |
| --- | --- |
| Does the station feel more convincing? | Both chose frame 16 for the edge beside the train and 17 for the ceiling supports. Those are the new [0.7.6 views](PlatformEdge.md). Both flagged clean paint and empty platforms. The comparison deliberately suppresses the platform crowd. Use moving footage with normal traffic before judging the atmosphere. |
| Why pay after the demo? | Both counted eight additional tickets. Neither saw enough evidence to justify recurring charges. agy wanted the four other walking transfers and surface rail shown. Claude flagged the risk of buyers expecting group rides based on one image. The private guide now leads with the yellow local and orange rapid at Ochanomizu. Keep the two-player image out of sales material until the online acceptance checks pass. |
| Did the guide work? | Both could name the added interchanges. Claude caught the ambiguity between riding to Tokyo Station in the demo and changing there in the full game. agy identified the missing translation of 新線. Both asked where stamps go and what the game costs. The revised guide distinguishes walking from riding, separates Shiosai from the 29, names the local recipient and supports a labeled research price. Neither reviewed these last edits. |

**Try the new guide.** Choose a station or switch between English and Japanese. [Ticket 02](../Tools/Transfers.html#en-02) is available in both editions. [Ticket 13](../Tools/Transfers.html#ja-13) starts the Japanese preview at Tokyo Station. The images are development captures. This is a private sales mockup, separate from the game's ticket book, the Steam store and the [registered solo study](Wayfinding.md#solo-price-study).

For an internal price presentation check, open the [US$9.99](../Tools/Transfers.html#en-11-999) or [US$12.99](../Tools/Transfers.html#en-11-1299) example. The amount stays visible when changing stations or languages. There is no checkout, tracking, account connection or collection of responses. The default view quotes no price. Show a participant only one amount. Keep this test separate from the solo study so its two original cards remain comparable.

**Next decision.** With five new consenting demo riders, show the unpriced page after their free ride. Ask them to identify a transfer they can already take, one that would require buying, and whose profile would receive a copied stamp. Give no hints. Stop and revise the wording if two people misunderstand the same point. Record whether they voluntarily start a second journey with the time remaining. If the offer is understood, run the separate price study with new participants. Track completed paid purchases and refund reasons only when authorized sales data exists. A page view, another free trip or a hypothetical answer cannot establish profitability.

### Taking stamps into the full game in 0.7.5

**Keep the offline demo free.** The [copy option](DemoStamps.md) answers a specific concern from the last two reviews. A player who earns a souvenir in the demo can keep it after buying the game. The demo has no identity check, so opening the full game never imports a shared computer’s progress automatically. Settings, journeys and postcards stay separate.

agy and Claude independently reviewed two sets of still images. Their briefs, screenshots and responses are in `Builds/StampTest/Reviews/` and its `First/` folder. These are AI assessments. Neither reviewer played a session or observed a sale.

| Evidence | Finding and decision |
| --- | --- |
| First 15 pictures | Both reviewers saw a total of six with only five identifiable marks. The paper ticket was missing from the list. Both questioned a Cloud warning on an offline profile. We added a souvenir row, individual choices, a running count and separate notices for offline and Steam recipients. |
| Revised 18 pictures | Both identified the two marks copied first and the remaining four. The service counter moved only once. Both found the 4∶3 dialog readable. The offer and the copy use different sample journals. Their stamps cannot illustrate a single continuous trip. |
| What remains unclear | The journal calls services “lines”. Shared stops, stamp codes and Japanese seal designs can be hard to interpret. Ask riders what 29 means and which marks they would keep before explaining it. Label modern route codes as navigation aids and check the difference between historical railway names and the fictional operators with Japanese readers. |
| Price per passenger | agy favoured $9.99 as the first hypothesis. Claude saw a case for $12.99 if the solo experience lasts several hours and favoured $9.99 for friends. The two-copy totals are $19.98 and $25.98 before any taxes or discounts. Both questioned recurring charges for fixed content. |

**Next test.** Start with the [five-person pilot](Wayfinding.md) and the optional [journal debrief](Wayfinding.md#understanding-the-journal-in-075). Watch for an independent second ride and ask about a return a week later using the [observer guide](Playtest.md). Keep failed starts and unknown outcomes. agy suggested tracking riders who earn a stamp and Claude suggested people who play for ten minutes. Each approach omits some early exits. Keep the full group visible and report those subsets separately if measured. No tracking or checkout was added. Use separate recruits for [the price study](Wayfinding.md#solo-price-study) and [paired Steam trial](SharedSample.md). Only [retained paid orders](PriceDecision.md) can establish whether sales cover the actual budget.

### What the postcard adds in 0.7.4

**Keep the free demo and defer pricing.** The full game now lets two companions take a [picture together](Postcards.md#two-riders-in-one-frame). That gives friends a souvenir they can keep. It leaves the central business question open. Would two people each buy a copy to take this trip again?

agy and Claude separately reviewed the same stills and brief in `Builds/PortraitTest/Reviews/`. The first pass covered 15 images in `First/`. The second covered 17, including both final prints and the earlier wave. These are AI reviews of pictures. Neither reviewer rode a train, joined through Steam, observed customers or measured sales.

| Question | What the reviewers saw | What to check with players |
| --- | --- | --- |
| What does the demo include? | Both identified eight of the sixteen tickets, four subway services, a separate journal and planned private rides. Both questioned losing progress on moving to the full game. | Ask a new rider to explain the offer before giving hints. Explain that the original demo journal remains accessible. Test demand for an optional import before changing save behaviour. Check translations where the preview calls service patterns “lines”. |
| Why travel together? | Both preferred the revised wave in image 11 to image 17. Claude read the changing camera hint as an inconsistent control and the red postmark as an early ticket award. | Watch whether each friend can switch views and save a card independently. Ask what each seal earns. Only completing the transfer earns the journal stamp. |
| Does the carriage look convincing? | Both preferred images 14 and 16. They flagged stiff hands and sparse overhead fittings. | Review moving footage against dated references before adding details such as fans to any specific fleet. |
| What could it cost? | agy would test $9.99 per copy. Claude would wait until people return voluntarily, then start at $9.99 if a price is needed. Both rejected a launch subscription. | Start with solo play and a separate free paired trial. A US pair would spend $19.98 at the lower test price. Test $12.99 as a separate hypothetical offer only after the pilot. |

Use the [solo pilot](Wayfinding.md), [private paired trial](SharedSample.md) and [retained order worksheet](PriceDecision.md) in sequence. Count failed joins and early exits. Record whether both people start a second trip without prompting and whether both actually return in a week. Keep stated intent separate from purchases. The suggested reviewer thresholds have no observed baseline. No fake checkout, paid reservation, renewal or new subscription tier is enabled.

### What players can discover in 0.7.3

**Keep all 16 tickets playable solo. Test $9.99 once per player, with $12.99 as the comparison.** Both reviewers preferred the lower starting price and advised against recurring charges. The $19.98 cost for two copies at the lower US price is still a hypothesis. Keep the free offline demo and its separate journal. No subscription, shared stamp or friend pass is active.

**What was actually reviewed.** agy and Claude independently inspected all 13 numbered stills and the same brief in `Builds/BenchTest/Reviews/`. These are model assessments. Neither played, tested a Steam account or interviewed a buyer. No press coverage, player observations, wishlists, sales or refunds have been supplied. The earlier 0.7.2 review used a different set of 12 frames.

| Evidence | Finding and limit |
| --- | --- |
| 01–06 · Offline demo | Both read the [details](TicketDetails.png) correctly on the 12 subway and 17 national rail services, eight additional tickets and separate stamps. Both wondered whether private rides were limited to Suidōbashi. They were shown the answer page directly. The 51 local Mac captures in `Cards/report.json` establish rendering, without showing who finds it. |
| 07–11 · Two local clients | Both recognized the adjacent seat, **E** prompt and seated status. The view facing away from the friend was harder to read. `Verification/Bench.json` records two scripted riders 0.64 m apart. A seat suggestion gives no reservation. The ×10 label applies to the clock. Departure seconds are real time. |
| 12–13 · Same Ōtemachi camera | Both preferred the 0.7.3 cushions and fittings in 13 to the 0.7.2 interior in 12. Both questioned the floor shine and dark patches around the windows. Inspect these in motion before selecting store footage. |

**Where the recommendations diverged.** agy doubted that sitting together would sell a second copy and put solo demand and stamp carryover first. Claude saw an appealing first ride but little incentive to return and favoured letting friends try it before buying. Neither opinion establishes willingness to pay. The two assessments leave different questions to test.

1. **Can a new rider explain the upgrade?** Run the [unprompted details check](Wayfinding.md#finding-the-details-in-073). Keep its participants out of the [price study](Wayfinding.md#solo-price-study). If the offer is understood but the demo feels sufficient, investigate repeat play before expanding the network.
2. **Would both friends ask to ride again?** After authorized access checks, observe [two people finding adjacent seats](SteamPlaytest.md#try-sitting-together) on ticket 11. Separately, run the free [private paired Playtest comparison](SharedSample.md) on ticket 02. Count day-seven requests from both friends separately from actual returns. Keep demo-to-retail joining and guest access out of the offer.
3. **Can paid orders cover the work?** Only measure store actions once a real approved destination and authorized data exist. Report press referrals, visits, wishlists, Playtest invitations and [retained purchases](PriceDecision.md) separately. Missing attribution stays unknown. agy’s 15–20% wishlist suggestion is unvalidated. Neither a screenshot nor a signup funds production.

### A private ride in the 0.7.2 preview

**Test whether friends want to make the trip together before funding more multiplayer work.** Keep the one-time $9.99 per person hypothesis and the $12.99 comparison. At those illustrative US prices, two copies cost $19.98 or $25.98 before tax. All sixteen tickets can be completed solo. The demo remains offline with its own journal. There is no paid subscription, guest pass or purchase link.

**Evidence.** The [Mac probe](../Tools/check_journey11.py) checked 41 rendered views at 1920 × 1080, covering the English ticket selector and four pages in each of ten languages. It used a temporary stamp and verified that browsing left the ticket and journal unchanged. Separately, agy and Claude each reviewed the same twelve stills and brief. Neither played the game. No prospective customers have been observed yet. Under `Builds/HonedTest/`, see `Reviews/` for the brief, images and responses, `Cards/report.json` for the preview checks and `Verification/Split.json` for the scripted ride.

| Frames | What the reviewers saw | What remains open |
| --- | --- | --- |
| 01–05 | Both understood that 16 includes the eight free tickets and each friend needs a full copy, with separate progress. Both would continue playing the demo. | Neither could explain “29 services” or tell whether stamps carry over. The [service patterns](Tokyo1980.md#coverage) are selectable train routes, distinct from the guided transfers. Shiosai is in both editions. Saves stay separate. |
| 06–10 | Both placed the host aboard and the friend on the platform at 09 and expected the friend to board. The two local clients then shared the train. | The [test relay](../Tools/companion_relay.py) deliberately interrupted both directions for 5.4 seconds. This supplies no estimate of spontaneous connection loss or Steam reliability. |
| 11–12 | Both preferred 11, the updated dry platform at Suidōbashi, over the glossy earlier view at the same angle. | Inspect pillar shading, repeated stains and sign legibility in motion. The preference establishes neither historical accuracy nor performance. |

**Reviewer opinions.** Both preferred $9.99, opposed a subscription and would hold the paid launch. agy questioned how much the extra eight tickets add and suggested measuring how many demo players earn at least four stamps and how many add the game to their wishlist. Claude would release the demo sooner and test whether sign-ups bring a friend. Its proposed wishlist denominator was completers. The suggested 10% of players and 15% of completers cannot be compared directly. Neither is a target backed by observed demand.

Start with the [four-page observation](Wayfinding.md#four-page-preview-in-072). If people understand the upgrade but choose another free ticket, investigate what would sustain a second session. Once authorized, test invitations and recovery on [separate Steam accounts and devices](Reunion.md), then compare [solo and shared samples](SharedSample.md). Keep store visits, confirmed wishlist additions, free Playtest participation and [retained orders](PriceDecision.md) separate. Without authorized attribution, report the corresponding rate as unknown.

### The offer after one stamp in 0.7.1

**Test a single purchase at $9.99 first. Hold the paid launch.** Keep $12.99 as the second price to test. No recurring charge, paywall on earned stamps or guest-pass promise. Two people would each need access to play together in the paid edition. A free shared trip is a separate, unproven Playtest proposal.

Both agy and Claude independently inspected the same nine Mac frames twice, with a revision between rounds. They saw an earned stamp, the three pages of [ticket 11](Ochanomizu.md#preview-ticket-11-in-the-demo) and five moments around a [connection gap](Companions.md#when-the-signal-pauses). They used stills and the supplied product description. Neither played the build, observed customers or tested a payment. The second set, brief and raw reviews are under `Builds/RelayTest/Reviews/` locally.

| Question | First version | Revised version |
| --- | --- | --- |
| What does the full game add? | Both saw a new transfer and wanted to return to the free tickets. | Both read the ticket and service counts and the invitation to ride with friends. Both still preferred starting ticket 02. |
| Can I board while waiting for a friend? | The normal prompt disappeared. Neither reviewer could tell that the door still worked. | Both recognized the solo option and the return to shared guidance. They still wanted to know what happens to a friend who misses the train. |

**agy** proposed showing a social ride in the preview and testing store interest after there is a real store destination. Its suggested trial involved at least 300 demo players and 20 pairs. Treating a store visit as a wishlist would overstate demand. **Claude** wanted a clearer distinction between transfer tickets and services, and proposed tracking how many finishers open the preview and whether a stranded friend can recover. Both favoured $9.99, rejected a launch subscription and flagged glossy outdoor platforms and stiff passengers. The positive response to the tickets and stamps says little about hours of replay.

First run the [unprompted preview check](Wayfinding.md#does-the-preview-help-after-one-stamp) separately from price testing. Then test a real shared trip with two accounts and observe any split at the door. Compare an actual shared ride to the current stills before committing to new production. A price or wishlist button must refer to a valid regional store listing. No store link or charge is active in this build. Reviewer thresholds are suggestions. Funding still depends on observed interest, completed trips, retained purchases and the [cost model](PriceDecision.md).

### Reading the doorway in 0.7.0

agy and Claude reviewed the same eleven English host screenshots independently. Both described Ōtemachi as the change, track 5 as the next platform and Hibiya as the destination. Both correctly placed P02 ahead and to the right while P01 was aboard, recognized the optional step back and then placed both riders inside. In the preceding view agy read the arrow as behind and slightly right. Claude read it as behind. The other rider was out of view. Both reviewers had misread the old triangular marker in 0.6.9.

**What still needs observation?** Both saw a risk in the 370 m walk across floors and choosing the right train. Neither could verify a stamp from these images. Their sequence ends at the second boarding. Watch the [first five riders](Wayfinding.md#observe-one-assignment) without coaching and ask about the three stops only after play. The two scripted passengers can verify the rules, while the pilot can tell us whether people understand them.

**What earns a purchase?** Both reviewers questioned whether eight extra transfers and more services would justify paying after the free demo. Show a specific full-game journey such as the change at Ōchanomizu. Describe the condensed services and keep private group footage separate from solo marketing. If participants stop during the walk or the wait, fix that experience first. If they finish and say the demo was enough, investigate what they wanted to do next before funding another route.

- **agy** suggested testing $12.99 with paying customers if it retains about 77% of the lower price’s interest with similar attrition. agy warned about showing prices before play. The [study](Wayfinding.md#solo-price-study) assigns a hidden offer in advance and reveals it only after the observation is locked and the rider agrees. Verify the observer’s screen stays private.
- **Claude** wanted a behavioural measure and revenue per visitor, with an acceptable trade-off set in advance. The sample is **240 riders total, 120 per price**. Observe completions and voluntary second trips independently of the price response. A real buying decision needs a separately authorized test. The worksheet takes no deposits, orders or payments.

Use **$9.99 once** as the planning baseline and **$12.99 once** as the challenger. Use the worksheet’s conservative range including unknown replies to decide which price merits further testing. A simple 77% ratio is only the gross parity calculation. This sample can leave the comparison undecided. Validate with paid orders, refunds, exposure and costs before choosing a price. An English-language study in one US-dollar market cannot establish Japanese demand.

Both reviewers opposed charging regularly for the existing offline game. agy mentioned future hosted services or new districts and preferred permanent DLC. Claude wanted evidence of repeat play and dependable new releases. Keep group access in the base game and the Archive Club disabled. The [review records](Launch.md#whats-available-locally) contain the prompt, screenshots and separate replies. Neither reviewer played or supplied buyer data.

### Boarding together in 0.6.9

agy and Claude independently read the same eleven English host screenshots. Each followed the transfer to Chiyoda track 5, distinguished the accelerated clock from the real countdown and placed both riders correctly before, during and after boarding. Both saw the absence of a transfer deadline. Claude was less certain about that rule once the timer returned. Neither reviewer played the game, observed customers or saw the final stamp. The original eleven frames and separate responses are in `Builds/IslandTest/Reviews/` on this Mac.

**What still gets in the way?** Both read the triangular marker as pointing left while P02 was outside the right window. Compare the [original frame](https://github.com/TastyHeadphones/next-station-japan/blob/41406537ddff512836130358e7c0da9a1d15a04e/Docs/OneAboard.png) with the [current view](Companions.md#change-at-ōtemachi-on-ticket-02). agy questioned whether riders could undo boarding and recover from separation. Claude questioned which destination completes the ticket. During the [first ride study](Wayfinding.md#can-friends-tell-who-boarded), record uncertainty about a friend and an actual split separately. Let people finish the journey before asking how they recognized their stop.

**Which price to test?** Both chose the solo path from free demo to full game and suggested testing $12.99 first. Test that as the alternative to the existing $9.99 baseline. Show each participant only their assigned offer and keep any price already registered for a cohort. The private pair test answers different questions about meeting, boarding and playing again. Neither interest in the demo nor stated intent counts as a sale.

**What would change that decision?** Both reviewers put the cutoff near 77% of the lower price’s order volume for equal traffic. Dividing $9.99 by $12.99 gives 76.9% for gross revenue with the same sales mix. The earlier [cost example](#reconcile-the-045-order-counts) gives 75.2% for contribution under its own assumptions. Recalculate with [actual costs and mature refunds](PriceDecision.md) before using either. Keep the base game playable offline with one purchase. Hold recurring offers until there is evidence of repeat use over months, reliable new material and enough revenue to cover delivery and support.

### The walk to Chiyoda in 0.6.8

agy and Claude separately inspected nine English host screenshots from the local two-person trip. Both followed the correct route to Hibiya, walked straight at the B1 junction, distinguished the opposite train and chose the right moment to board. Both understood the two passenger labels. Neither played the game or reviewed a human trial. Keep the original brief, frames and responses with the local [review files](Launch.md#whats-available-locally).

**Does the walk have a deadline?** Both saw that the clock disappeared after alighting. agy inferred that later services were possible. Claude inferred a hidden deadline from the departing train. The ticket actually remains valid on later services. The time of day advances ten times as fast as the train countdown. The [first ride worksheet](Wayfinding.md) now distinguishes explicit remarks about walking deadlines from hesitation and requests for help. Keep this information out of the spoken task.

**Can the pair tell who boarded?** Both flagged the missing confirmation of the other person’s status at the open door. agy also questioned how to distinguish the two platform edges when the signs are out of view. Check whether a pair boards opposite trains, waits for the other person needlessly or boards separately. The companion’s name and distance alone cannot establish which train they have taken.

**What to sell.** Both suggested testing $9.99 for a single purchase of the 29-service game and keeping the four-line sample free. Claude assumed a second copy was required for every journey. All sixteen transfers can be completed alone. The [store draft](StorePage.md) now makes solo play explicit. agy would reconsider the offer if players stopped after one or two rides because the walks or waits felt repetitive. Claude would test whether $12.99 performs comparably, including willingness to buy from both friends. Keep a registered price fixed for its cohort. Neither assessment validates revenue. Hold recurring content until there is evidence of sustained return play and demand for more routes.

### Recognizing two trains in 0.6.7

agy and Claude each reviewed the same nine stills of the English host’s scheduled trip. Both correctly distinguished the departing train, the empty track with an open door across the island, the next arrival and the first chance to board. Both identified the straight route through the B1 junction, the P01 and P02 labels, and the stop at Hibiya. The brief, screenshots and separate responses are in `Builds/TrainTest/Reviews/` with links made relative. Neither reviewer played the game. The 24-second clip uses a separate solo trip with cuts.

**A countdown that looks like a deadline.** On leaving the Marunouchi train, the host saw 41 seconds next to a 370 m transfer. The timer was for the train behind them. Both reviewers flagged this, and Claude inferred that the riders were already too late for their connection. In the live trial watch for rushing, backtracking, a wrong boarding or an early exit. The second risk is that waiting 84 seconds is easy to understand but dull to play. Keep scheduled waits in the elapsed time. Record boredom only if the passenger expresses it. Use [the observer guide](Wayfinding.md) without coaching riders.

**Both reviewers would test $9.99 first** for the full network with shared rides, keeping the four-line demo free and recurring charges off. Treat this as a starting hypothesis for the [price study](PriceDecision.md). It leaves the separate, higher-price question in the locked pair protocol unchanged. Check for voluntary repeat trips before expanding the offer. People who finish the demo and leave have supplied no evidence of demand for recurring content. Neither the reviews nor the scripted runs predict revenue.

### Waiting on track 5 in 0.6.6

agy and Claude independently inspected the same seven stills from the English host’s journey. Both identified the straight route through the Ōtemachi Building passage, the wait at Chiyoda track 5, boarding with E when the door opens and the Hibiya exit. The brief and unedited responses, with image links made relative, are in `Builds/BoardTest/Reviews/`. Neither reviewer played the game or spoke to potential customers.

**What still needs a live check.** Both assumed the green car alongside the platform during the wait was the one that later opened. The previous train was leaving. The passengers waited for the next service. The [journey test](../Tools/SampleTripProbe.cs) requires a running timetable between those views, a matching track number, no action prompt during the wait and a working prompt at the open doorway. Two screenshots do not convey motion. Show a continuous departure and arrival before using this as promotional material. Check whether players understand the accelerated time of day, recognize their companion and distinguish the north-up map from the direction arrow.

**Price remains open.** agy would start at $9.99 given the free routes. Claude would first test $12.99 for the shared journey. Both saw a risk that a brief free visit could satisfy the audience. Neither found evidence for launching a recurring charge. Keep the demo intact and test the value of a second trip with a friend before committing to a price or to ongoing content.

Use the [first-ride worksheet](Wayfinding.md) to observe five new solo riders, followed by a separate private study of twenty new pairs once live access and privacy checks pass. Identify any recurring problem before recruiting more pairs. Measure unassisted completion and a voluntary second trip separately. In the paired study, ask each consenting rider privately about the higher price after recording behaviour. The answers alone cannot justify launch or compare prices. Use the [separate price study](PriceDecision.md) and actual net receipts for those decisions.

### The transfer at track 5 in 0.6.5

agy and Claude separately inspected the same seven screenshots. The brief, inputs and responses are in `Builds/RideTest/Reviews/`. Both read the Chiyoda Line, track 5, Yoyogi-uehara direction and Hibiya exit correctly. Both spotted the countdown change from 26 to 21 seconds while the train was stopped. The warning was an offline preview. Neither reviewer joined a room, played the route or observed buyers.

**Before the public demo**, address the boarding instruction at track 5. A stationary image can show “Board train” while that side is closed, the opposite train is open and the next arrival is still over a minute away. Check the B1 arrow at the turn as well. Ask first-time passengers to reach Hibiya from Tokyo with no coaching. Record wrong turns, which side they choose, early exits and whether they start a second journey themselves.

Claude favoured a $9.99 single purchase as the starting point and suggested watching five new players first. agy favoured testing whether the extra routes justify $12.99 after the demo, suggesting 20 pairs, 80% error-free transfers and 50% stated price acceptance. Those are suggestions for research. They do not demonstrate demand or replace the [price study](PriceDecision.md). Use one proposed price per respondent, count failures and distinguish stated interest from purchases. Both advised holding the paid launch and leaving subscriptions disabled.

The [shared sample](SharedSample.md) keeps access failures unresolved after a withdrawal. [Study review](StudyReview.md) checks price, refunds and cost consistency before using a paid export. The [calculator](../Tools/Revenue.html) cannot reach subscription break-even by adding subscribers when each subscription loses money. These checks used synthetic examples.

### Two tickets to Hibiya in 0.6.4

agy and Claude independently viewed seven local captures. See `Builds/SampleTest/Reviews/` for the questions, the exact inputs and both responses. The room view was a layout preview with Steam off. The Tokyo departure was solo. Both reviewers found the route and knew the host should invite one friend. They identified the period before the invitation arrives as the most fragile step. Both advised holding the paid release, public online demo and archive membership.

- **agy** preferred the solo title image, found no useful difference in the close-up and flagged stiff hair. It suggested testing a meaningful increase of 15 percentage points in joint return requests and at least 85% completion. It also suggested testing actual paid commitment.
- **Claude** slightly preferred the updated skin shading and chose the solo Tokyo boarding view. It suggested first checking whether nine out of ten real pairs can join and reach Hibiya without help, including across different networks.
- **Evidence limits.** Neither reviewer rode the game. Available screenshots did not establish the scope of the full build. Both mentioned the F shortcut shown at Tokyo. The paired HUD replaces time advance with the journal. The guest confirms the Steam invitation in the game. Neither person can enter a private group from a public room list. Scripted local tests cannot measure whether real friends can discover or complete that flow.
- **Next decision.** After Steam access, instrument the invitation, acceptance, ticket selection, boarding, transfer and arrival steps in a consented internal dry run. Use nine of ten pairs reaching Hibiya unaided as a provisional usability target and stop on any safety or privacy issue. Ten pairs are a diagnostic. They cannot support claims about completion rates at scale. Never count retries as new pairs. Keep the price study separate. No one has paid, preordered or signed up.

The [private sample](SteamPlaytest.md#ticket-02-for-two-friends) now exists for rehearsal. Its [observer sheet](../Tools/SharedSample.html) and [follow-up protocol](SharedSample.md) lock a plan and randomize pairs before data entry. The owner can test the worksheet using artificial data. No automatic invitations, payments, customer records or analytics are involved.

**Follow-up on the shared ride.** Both reviewers also read seven frames from a scripted local trip. Both followed the transfer to track 5, stayed aboard at Nijūbashimae and saw no time skip. See `Builds/SampleTest/Reviews/Trip/`. agy pointed out that the meeting card names the next stop, Nijūbashimae, using the same arrow as the direction sign for Yoyogi-uehara. Ask riders where they expect to get off before they board. Claude flagged repeated 29-second readings and numbered passengers. The script takes several pictures just after doors open. Check the running countdown during a live ride. The local transport uses passenger numbers. Verify Steam display names with two accounts. Both reviewers still recommend unassisted sessions on separate networks before charging.

### Two open doors in 0.6.3

agy and Claude reviewed the same seven screenshots independently. The brief and both responses are in `Builds/SignalTest/Reviews/`. Neither reviewer played the game. These are observations about the pictures. There are still no buyer results.

- **Both understood the decision.** They would wait at [the first open door](LetItPass.jpg) and board at [the second](BoardNow.jpg). agy preferred the first as a pitch for shared travel. Claude preferred the later view from inside the train, where the game confirms they are together. A sequence can show all three.
- **They still had questions.** agy could not tell whether the passenger six metres away was Ren or whether Ren was aboard. Claude queried the accelerated station clock and the two frames showing the same time to departure. Both doors were photographed about two seconds into separate 31-second stops. The rapid services were 125.562 real seconds apart. At the second door Ren was on the platform. The [local test](Companions.md#missed-departure-check) checked two subsequent boardings and two independent stamps.
- **Keep the close-up out of the store lead.** Claude preferred the earlier neck and skin shading. agy found the images so similar that a duplicate was a possibility. [Eight matched pairs](Otemachi.md#light-on-commuters) confirm the new material response. They do not show that people prefer it.
- **Two purchases remain a risk.** The current free solo demo may satisfy casual explorers without giving friends a reason to spend $19.98 or $25.98 as a pair at the illustrative US prices. Both reviewers suggested testing a shared sample. Neither saw a case for a subscription now.

#### A private test of a shared sample

Keep the four-line solo demo for now. Narrowing its routes and adding online travel at the same time would make it difficult to tell which change mattered. First clear the [real Steam acceptance checks](Launch.md#required-acceptance-checks-before-advertising-multiplayer) and run the [reunion pilot](Reunion.md) on separate machines. If people cannot reconnect unaided or a privacy issue remains, fix that first.

For a later, separately authorized free study, freeze the price description and the four lines in both groups. Randomize consenting pairs once. Give each person the same Ōtemachi journey. In one group each passenger travels alone. In the other group the two friends may take that journey together. The separate Playtest can run this experiment. The distributed demo remains offline. Keep solo testers outside this comparison.

Before recruitment define a worthwhile increase, sample size and cutoff. Count the share of assigned pairs in which both privately request another journey after a week. Retain nonstarts and failed joins in the denominator. Record whether one person declined and whether either player was unable to join. If the shared arm misses the agreed lift or has unresolved failures, retain the current demo. A voluntary response cannot establish either a wishlist or a paid purchase.

Claude proposed mutual wishlisting. Use that outcome only if measurable with permission. agy proposed a 25% relative lift in conversion over 14 days with no increase in refunds. Treat that as a hypothesis for a separate [buyer-pair study](StudyReview.md#separate-buyer-pair-study) with authorized sales records. Require enough extra retained contribution per assigned pair to cover support and development. Never count two seats as two independent observations.

### Track 4 in 0.6.2

The earlier review left two questions about the transfer. Could a passenger find the platform, and could they tell which train would arrive first? agy and Claude each reviewed six new full-size frames separately. Both identified the station, track 4, the next stop and the two countdowns. Both picked [the daylight platform](TrackFour.jpg) over the view across the river. These observations concern the screenshots alone. No real participants, transactions or network tests over Steam were involved. The local brief, review files and six images are under `Builds/TrackTest/Reviews/`.

- **What could still go wrong** — Aki’s rapid arrives before Ren’s local. Despite the wait instruction the earlier passenger might board and leave alone. Track whether both friends take the same rapid without coaching. Keep marker reliability and timing reliability separate on the [observer sheet](Reunion.md).
- **What to show** — agy preferred more varied surfaces, lighting and platform life. Claude wanted the moment the pair meets as a rapid arrives. Show the platform, the wait, the shared ride and the stamp. The waiting screen alone leaves the outcome open.
- **What to measure** — Both reviewers suggested at least 80% unaided success for a larger test. The eight-pair pilot still requires seven successes. agy suggested separately testing at least 100 solo users and 25 pairs. Claude proposed comparing upgrade clicks at two prices. Keep offers explicitly hypothetical, with no unavailable checkout or automatic charge. Clicks and stated intent cannot establish realized revenue.

Neither review supplied a case for recurring fees. Keep the network expansion a single purchase hypothesis. Test the value of travel with friends without requiring either pilot participant to pay.

### Missed connections in 0.6.1

agy and Claude each reviewed the same six full-size Mac frames independently. The brief, images and separate responses are in `Builds/MeetTest/Reviews/`. Both picked the [view from the platform](Reunion.jpg) with the companion in the open yellow doorway. Both saw value in a larger network, questioned whether shared travel would motivate two purchases and found no case for recurring billing. Keep the paper journey playable in the demo. Show a solo trip and a shared journey before testing what either is worth.

| Risk | What the two players actually did | What remains open |
| --- | --- | --- |
| Aki’s rapid arrives while Ren is still on the local | Aki let it go. The pair boarded the following rapid together. | agy flagged the missing track number in the meeting card. Check whether a new player finds track 4 by the signs. |
| Different distances after the doors close | At departure each camera can still see the other passenger. The images were captured separately as the train accelerated. | Claude questioned marker accuracy and passenger identity. Check both perspectives on separate machines, including delay and dropped packets. |
| The pictures end before Kanda | The blind review set stopped at the wait. The [longer rehearsal](Companions.md#missed-departure-check) verifies the later shared ride and saved stamps. | Include the reunion and stamp in any public demonstration. A scripted success cannot establish that real pairs enjoy waiting. |

Start with the [eight-pair pilot](Reunion.md). Stop on a safety issue. Below seven unaided passes, revise the instructions and observe new players. The reviewers also suggested a larger study. agy proposed at least 75% unaided completion and 40% listing shared travel as a leading reason to buy. Claude suggested checking trust in the marker in English and Japanese. Record elapsed real time separately from the accelerated clock. Decide the measures before recruiting. Keep a usability pass separate from private purchase intent, and both separate from actual sales.

### Window 3 in 0.6.0

agy and Claude separately reviewed the same five original Mac frames in `Builds/CounterTest/Reviews/`. Both wanted the complete one-stop experience in the demo. Both questioned the value of a recurring plan and the cost of two copies for a first shared trip.

| Question | agy | Claude | Working decision |
| --- | --- | --- | --- |
| Which image leads? | Platform, train and commuters | Clerk issuing the ticket | Test both images with the same copy |
| What belongs in the demo? | Four lines and two or three guided transfers | Complete paper journey, then show the wider network | Keep eight transfers while testing the offer |
| How to test demand? | Observe finishes and voluntary launch interest over four weeks | Compare stated interest at two proposed prices over four weeks | Keep actions, stated prices and eventual payments separate |

Both saw a competing boarding prompt and overlapping paper and text. The revised player explicitly labels the counter optional, distinguishes Tokyo from the train destination, staffs the gate and clears the arrival stamp. The reviews covered early screenshots. Neither reviewer played the game or provided buyer data.

**First test.** With permission, recruit new players and show one of the two images at random before the same demo. Give them the same ten minutes and ask them to bring back a marked ticket from Tokyo. Count every consenting start, how many find the window without directions from the observer, how many board in the wrong direction and how many finish. Keep early exits in the denominator and record withdrawals separately. If fewer than eight of the first ten eligible players finish unaided, fix the first trip before expanding it. This small usability threshold is a planning choice. It cannot establish a market.

**Separate demand test.** Compare the two unannounced price ideas with the existing [study](../Tools/Playtest.html), using its planned sample and decision rules. Ask only for voluntary interest, without a purchase button or payment. The reviewers’ suggested click and signup thresholds are unvalidated. Model refunds and contribution with [the price worksheet](PriceDecision.md) before funding more locations. Keep the one-time $9.99 baseline and $12.99 comparison. No subscription is enabled.

### First trip for two in 0.5.9

agy and Claude independently reviewed five original Mac screenshots from the first version of the [handoff between two ticket holders](Companions.md#start-on-the-same-platform). Both said the wave prompt could be mistaken for automatic boarding. Both preferred the guest’s platform view. Neither played the game. The exact images, common brief and responses are in `Builds/PairTest/Reviews/`. The local copy of agy’s response links to the adjacent files.

The updated player separates waving from boarding. It identifies the old and new tickets, shows a revised route after a change and offers a way to keep the current ticket. Try [the view at the train doors](BoardTogether.png) with the new instructions. Treat the screenshots as evidence of the interface only.

**Access for two is the outstanding decision.** Two separate $9.99 copies cost $19.98 at the illustrative US price. Two $12.99 copies cost $25.98. agy favoured testing the lower price, access for a friend or a sample shared trip. Claude highlighted the absence of evidence for either price. Both advised keeping subscriptions off. Keep the demo solo and use a separate free private Playtest to measure multiplayer usability first. No friend pass, retail discount or group access is promised.

Claude suggested testing first boarding with eight new pairs. agy wanted ten pairs to complete both boardings after a route change. Those are different outcomes. Keep the existing [eight-pair consent trial](Companions.md#observer-protocol) intact. For a separate challenge give ten new pairs the task of changing from 13 to 11, boarding the same two trains and earning both stamps without help. Count access failures, early exits, separation and prompts from staff as failures for the whole pair and record where they happened. Fewer than eight successful pairs would trigger another design pass. This is a proposed usability threshold. A pass cannot establish willingness to pay. Recheck repeat play and retained paid seats with the [study guide](StudyReview.md) before increasing spending.

### Postcard review for 0.5.8

agy and Claude separately viewed the same five images from a silent Mac player. Both selected the [Ōtemachi platform print](Postcard.jpg) for a feature pitch and advised including postcards in both editions without a fee. Both considered $9.99 and $12.99 unproven. Neither played the game or observed real buyers. The exact earlier frames and replies are in `Builds/PostcardTest/Reviews/`. The saved agy copy uses relative links to those images.

- **agy** wanted a shutter shortcut on the normal display and a gameplay view beside the print. The final player has a C reminder and adds L3 with a controller connected. The film cuts from the live scene to its card.
- **Claude** called out identical times and an album count lower than the number of review pictures. Those frames came from new journeys and an album opened after the second capture. The revised test stays on one visit, checks the displayed time changes from 11:00 to 11:02 and reloads four cards after a restart. Both reviewers flagged a closed-door shot that says little about where the train goes. Use the open platform as the first example.

Both proposed measuring interest after the demo. If recruiting consenting testers, clearly label the unreleased product and any follow-up as an interest or wishlist study. Never imply checkout is available or count a click as a purchase. Compare offers only with the required permissions and prespecified measures. Keep the first demo scope fixed during that test.

Open [Study review](../Tools/StudyReview.html) locally to check the separate studies for missing observations and safety holds. For a later comparison of friends who buy together, [register the plan](StudyReview.md) before participants see the offers. Report retained seats, joint returns and contribution per assigned pair at the fixed endpoint. The worksheet cannot establish demand from the prelaunch evidence.

### Price and spending review for 0.5.7

agy and Claude worked separately from the same text brief. Neither played the game, saw sales data or verified a distribution contract. The brief and responses are in `Builds/FocusTest/Reviews/`. Both favour one purchase. agy recommends dropping the subscription permanently. Claude recommends leaving it disabled. Keep both Archive Club designs out of sale and leave the current demo intact for the first comparison. Claude’s concern that eight guided trips may satisfy players is a reason to measure repeat play and the value of the additional routes.

Both checked the arithmetic for the illustrative $105,100 total, including $30,000 of owner time. The example retains 80% of the US price after regional mix and 85% after promotions. It assumes 8% full reversals at equal order values, 8% tax removal on kept sales, a 70% studio share and $0.40 support per retained order. These are inputs for sensitivity testing. The results give the gross orders required to cover each budget.

| Example | $9.99 | $12.99 |
| --- | ---: | ---: |
| $75,100 cash only | 20,537 | 15,436 |
| $105,100 with owner time | 28,741 | 21,602 |
| Claude’s downside, 70% left after promotions, with owner time | 35,669 | 26,663 |
| agy’s downside, 70% regional and 75% after promotions, with owner time | 38,366 | 28,618 |

The higher price has to keep about 75.16% of the lower price’s volume for equal contribution under the baseline. Neither reviewer measured that retention. Both highlighted the risk that one friend will decline to buy or fail to join. Observe [consenting pairs](Companions.md#observer-protocol) on a real private Playtest before spending on acquisition. Record individual access, completed invitations, journeys and return sessions. Keep wishlist activity separate from sales.

Use [Paid evidence](PriceDecision.md) to decide what incremental spending could recover. Include support on reversed orders, keep sunk costs separate and leave unavailable cohorts blank. Even a promising comparison warrants a repeat with new observations. None of the example figures establishes demand.

### Passenger and offer review for 0.5.6

agy and Claude independently reviewed a brief, the [two readers](EveningRide.jpg), the [stair climb](OtemachiSteps.jpg), an earlier Akasaka-mitsuke image and two end cards. Neither played. Both chose the extra routes card and a **one-time $9.99 test**. Both recommended delaying subscriptions and higher pricing. Both flagged the absence of live Steam tests. No purchase or wishlist data is available.

- **agy** saw stiff figures and sparse platforms. The four additional interchanges were easy to identify. The rain headline buried the paid route behind effects the demo already has. Check how many demo players visit the store and wishlist after seeing the specific differences.
- **Claude** raised the risk of players expecting 25 distinct station designs or thinking real operators were involved. A result among people who finish the demo may overstate broader interest. A future Steam study could set a wishlist target in advance for people who earn at least four stamps. Keep this separate from the eight-stamp pilot below. Review refund reasons after launch.

The revised [rain card](../Tools/NextTrip.html#weather) names the Yamanote Line first. It still discloses that the demo includes rain, night and reflections. Both this and the [routes card](../Tools/NextTrip.html#routes) now explain shared interiors before a click, in English and Japanese. The original five images, prompt and reviews are in `Builds/StrideTest/Reviews/`. Compare the original 4.jpg and 5.jpg with the revised routes.png and weather.png. Record the revision used in a trial. The cards change the picture and wording together and both show the same price. A difference in responses cannot tell us which element mattered or establish willingness to pay.

### Window review for 0.5.5

agy and Claude independently reviewed the same five game captures and a short product description. Neither played the build. Both preferred testing **$9.99 once per player**, deferring the membership and checking whether the paid routes offer enough after a generous demo. The brief, five numbered images and separate reports are under `Builds/WindowTest/Reviews/`.

| Reviewer | First image | Concern to check with players |
| --- | --- | --- |
| agy | [Light over the river](BridgeWindow.jpg) | Stiff shoulders and clothing stand out in the reflections. The outdoor platform looks sparse. |
| Claude | [Yellow local](LocalSun.jpg), then [night rain](AfterDark.jpg) | The arch reflected in the river could look like a graphics error. The player's reflected coat was mistaken for a repeated commuter. |

**A separate end-of-demo study.** Recruit consenting players for the same demo session. Include early stops. Count invitations, declines and technical failures separately. At session end, randomly assign each participant who opts in to one card, balancing within language and completed stamps (0, 1–7, 8). Keep the first-stamp study below separate. Showing both offers to a participant would make the second decision harder to interpret.

| End card | English | Japanese |
| --- | --- | --- |
| Additional routes and transfers | [Routes](../Tools/NextTrip.html#routes) | [追加路線](../Tools/NextTrip.html#routes-ja) |
| Weather and lighting on a full-game line | [Night rain](../Tools/NextTrip.html#weather) | [雨の夜](../Tools/NextTrip.html#weather-ja) |

Each card offers the same proposed price and opens the same description. The weather card explains that the demo already has these visual effects. The pages operate offline without saving responses or requesting payment. Test all eight links with `node Tools/test_next_trip_browser.cjs "/path/to/Chrome"`.

Record anonymous totals manually with permission. For the primary comparison use players who finished eight stamps. Divide first clicks on **Explore the full game** by all assigned players in each group, including closes and declines at the card. Report technical failures alongside those totals. Present partial runs separately. Decide the sample size and minimum meaningful difference in advance. The test compares two combinations of copy and imagery. It cannot isolate a single feature or estimate sales. If neither draws interest, ask what players expected to do next before adding content. Repeat a promising result with a real store destination and permission to measure the specific action before relying on it for spending decisions.

### Akasaka-mitsuke review for 0.5.4

**Test what makes a free rider want another journey.** agy and Claude independently reviewed the same brief and five full-game captures. Both identified the two lines and the central stair in [frame 3](AkasakaStairs.jpg) as the clearest way to show a paid journey. Both recommended selling the game once and postponing subscriptions. Neither played the build, observed players or reviewed sales. Their responses and the exact brief are in `Builds/AkasakaTest/Reviews/`.

| Reviewer | Offer to test | Concern |
| --- | --- | --- |
| agy | Lead with $9.99 per player. Show the extra journeys after a successful demo transfer. | The free walk could satisfy a curious visitor in one sitting. |
| Claude | Compare $12.99 to $9.99. Test the two-floor walk against the additional train services. | Repeated posters and decorative windows may leave visitors expecting more interaction. |

**A short offline pilot.** Recruit consenting newcomers. Give everyone the same 0.5.4 demo and ticket 01. Count how many start and finish. Immediately after the first stamp, randomly assign finishers in equal numbers within each language to one of the following links. Open one link per participant from the local checkout. Say only that either choice is fine. Keep time, device, image, US$9.99 proposal and buttons identical.

| Headline focus | English | Japanese |
| --- | --- | --- |
| Two-level transfer | [Walk](../Tools/NextTrip.html#walk) | [乗り換え](../Tools/NextTrip.html#walk-ja) |
| Twenty-five extra services | [Ride](../Tools/NextTrip.html#rail) | [運行系統](../Tools/NextTrip.html#rail-ja) |

The page opens a description of the same full game or ends the exercise. It saves and transmits nothing. Record anonymous totals per group with permission. Count first clicks on **Explore the full game** divided by all assigned finishers, including people who close the page. Track missing images separately as technical failures. Afterward ask what the participant thinks is included and whether the shops can be entered. Fix misunderstandings before comparing results. Keep this pilot separate from the demo scope experiment below.

Opening a description measures curiosity. A purchase and a wishlist addition are distinct outcomes. Use the pilot to fix the copy. Before a live comparison, choose a sample size and worthwhile effect, confirm a way to attribute actual wishlist actions to the two groups, then repeat on an approved store page. If attribution or demand remains unclear, hold further station spending. Test the two prices separately. Do not use this pilot as recurring revenue in the calculator.

### Passenger review for 0.5.3

**Test the $9.99 one-time offer and keep the current demo during research.** agy and Claude each received the same commercial brief and five game captures, including the earlier portrait, updated passenger, reading pose, first-person guide and paid concourse. Neither played the build or observed customers. The first agy response covered only the brief. A new session with explicit access to the five local images identified details in all five. The local gallery preserves both reviews and the five pictures. The agy image links point to the adjacent copies.

| Reviewer | Strongest opening | Proposed demo experiment | Main risk |
| --- | --- | --- | --- |
| agy | Passenger’s hands holding the four-line guide | Compare the current demo to two lines and three tickets with the coast reserved for buyers | The paid stations repeat shopfronts and interiors. A large demo could satisfy the need for an occasional ride. |
| Claude | The reader and the passenger on the red bench | Keep the demo intact and compare it to the same demo followed by a clearly labelled Tokyo Station preview | Close-up faces may raise expectations. Route count alone may leave people disappointed by repeated layouts. |

Both prioritized the free-to-paid decision. Neither found evidence for recurring charges or an increase to $12.99. Keep all four lines in the demo so visitors can complete the defining walk. Investigate a paid-area preview before cutting any content. Here are two separate tests.

1. **Opening image, available offline.** Use [map first](../Tools/FirstLook.html#C) or [reader first](../Tools/FirstLook.html#D) in English and [路線図](../Tools/FirstLook.html#C-ja) or [乗客](../Tools/FirstLook.html#D-ja) in Japanese. Open each in a fresh tab from the checkout with `Builds/PassengerMapTest/After` and `Passengers.mp4` in place. Assign equal numbers randomly within each language and show only one version per consenting newcomer. The first two frames swap. The remaining three, edition labels, video, time allowance and choices stay the same. Use the 0.5.3 demo in `Builds/PassengerMapDemo`. Count starts divided by everyone assigned, including early exits. Record confusion about driving or paid areas. Keep the reader as the default if the evidence is inconclusive. The local page does not log observations.
2. **End of demo, proposed.** Use new participants. Give everyone the same four-line build, opening images and $9.99 offer. In the test group only, offer a short silent, explicitly full-game Tokyo Station preview before the same base-game page. Reuse the [planned assignment, missing-data rules and decision threshold](#test-the-free-and-paid-split-separately), replacing the scope change with this one intervention. Count the share completing a ticket and reporting a wishlist addition within seven days. Track complaints about repetitive interiors and any mistaken belief that the paid scenes are playable in the demo. Advance only if the conservative lower bound clears three percentage points and at least 70% can transfer. Hold on any new serious misunderstanding. A wishlist measures interest. Verify paid orders and refund outcomes separately.

Keep results from the earlier river-versus-arcade experiment separate. Revisit subscriptions only after observing repeat visits, production cost, content demand and renewal intent. The [subscription simulator](../Tools/ArchiveClub.html) has no access to Steam or customer money.

### Visual review for 0.5.2

agy and Claude independently received the same brief and five game stills. The [local gallery](Launch.md) links the exact inputs and both complete replies in `Builds/CentralTest/Reviews/`. The images show the Ōtemachi platform, the river from a train, the Tokyo arcade, the descent and a deep platform. Neither reviewer played, saw the continuous film or had buyer data.

Both would test **$9.99 once per player** first. The additional walk alone did not persuade either to raise the target. Each questioned the value of requiring a friend to buy another copy. Both would leave recurring billing off and keep internet play out of the sales pitch until it works with actual Steam accounts.

| Reviewer | Lead images | Demo proposal | Suggested evidence |
| --- | --- | --- | --- |
| agy | River, deep platform, red train. The commuters and repeated book displays weaken the arcade. | Try three tickets, keep the river and reserve the coast for buyers. | Observe at least 500 organic demo players over 30 days. Revisit the offer if 25% wishlist and 40% finish all the tickets. This needs a measurable cohort and consent for completion data. |
| Claude | Arcade, river, deep platform. The stairs in one still do not clearly show both escalators. | Try five tickets, keeping Ōtemachi and the river. | With 15–20 unaffiliated players, count those who voluntarily start the paid-content preview **and** say they would pay $12.99. At half or more, test the higher price separately. Below a quarter, reconsider the split. |

**Decision for this candidate.** Keep the eight-ticket demo and coast while testing the opening images. Show each newcomer just one order, with the same description, and ask them to describe what they expect to do and what is included free. Record voluntary demo starts and requests to see the full walk. Show neither review until the session ends. The gallery uses current captures of the same scenes, with demo availability marked. Use motion to explain the escalators.

**Run the first-look test locally.** With consent, assign each unfamiliar participant to one of two pre-shuffled, equally sized groups. Open [A](../Tools/FirstLook.html#A) or [B](../Tools/FirstLook.html#B) from the checkout with `Builds/CentralTest/After` and `Tokyo.mp4` in place. Use a fresh tab, identical display, language and time limit. The English page reads the assigned order on load. The arrow keys or number buttons move through the images. Neither the proposed price nor the reviews appear. Accept stopping early. When a participant asks to try the demo, open `Builds/CentralDemo/Start-silent.command` on Mac. The page never opens a player or contacts a server.

Tally assigned viewers, first choices (demo, film, finish or no choice) and actual demo starts separately for each group. Divide actual starts by everyone assigned to that group. Ask about expectations afterwards. The page saves no feedback. Record only agreed anonymous observations and exclude internal page checks. A small pilot can reveal confusion about what is free. It cannot establish which order will sell more copies.

Changing the screenshots, ticket count and price in one trial would make the results hard to interpret. Use the [separate demo experiment](#test-the-free-and-paid-split-separately) for the free boundary. Treat the proposed cutoffs as ideas for pilots. Stated intent and wishlists cannot establish purchase rates, refunds or sustainable income.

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

### Discount decisions

In the [base game calculator](../Tools/Revenue.html), compare the annual weighted discount against two separate thresholds. At the illustrative $9.99 price, 10,000 orders and 15% discount, moving to 30% needs **12,411 total orders** to match the original contribution. That still leaves the production budget underfunded. Covering cash and labor at 30% takes **35,669 orders**.

At 30,000 orders the model covers the budget up to an **18.2%** annual weighted discount in 0.1-point increments. At 10,000 orders even full price falls short. The ceiling holds the projected order count fixed. It cannot predict how buyers respond to a sale.

Use the average discount across the year weighted by pre-discount sales value. For a proposed promotion, include buyers who would have paid more later and enter additional marketing costs in the cash budget. Recheck the mix of regions, refunded dollars, reversed orders and support costs after the campaign. The CSV includes each discount scenario and the ceiling at the selected volume.

### Refunded orders and refunded sales

The initial example assumes reversed orders have the same average checkout price as retained orders. In [the calculator](../Tools/Revenue.html), leave **Match the reversed order rate** enabled for this case. Use actual reversed units to estimate retained owners. Use refunded dollars divided by gross checkout dollars to estimate receipts. Use matching time windows, currencies and reversal definitions.

For a stress test select the $14.99 high case and set gross orders to 19,000. At the same volume the default $9.99 case falls $35,620 short. Reversing 1,520 orders at the average checkout gives a modeled **$2,654 surplus**. If the 1,520 refunds were all for full-price orders, $22,784.80 comes back out of $193,670.80 in gross sales. Uncheck the link and enter 11.76470588% refunded sales. The modeled result falls to a **$2,041 loss**. The retained population stays at 17,480 in both cases. These are illustrative inputs. Neither case is a sales forecast.

Run `node Tools/test_revenue.cjs` to check the arithmetic and `node Tools/test_revenue_browser.cjs "/path/to/Chromium"` to check the local controls and exported ledger. An export includes both rates and whether the inputs were linked.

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

The 0.5.4 demo retains eight Ōtemachi tickets and includes the red subway window view over the river. The full build adds eight tickets across Shinjuku, Ōchanomizu, Tokyo and Akasaka-mitsuke, the wider 29-service network and, once validated, group play. Show the [west passage](ShinjukuWalk.md), [river interchange](Ochanomizu.md), [Tokyo Station descent](TokyoCentral.md) and [two-level change](Akasaka.md) before asking about price. The 0.5.0 commercial reviews used a written brief covering the river interchange. Record unprompted returns to the short cross-platform trip separately from completions of the longer Shinjuku walk. Ask participants which part of the longer transfer they would like to explore on their own. Test whether that difference is enough before budgeting for a paid release. Do not market the illustrated stamps as a paid upgrade.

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

Keep the Supporter Pack on hold until the core stabilizes and a conservative estimate of owner purchases covers all incremental costs plus a 25% contingency. In the [offline calculator](../Tools/Revenue.html), select **Supporter Pack**. The $4.99 illustration assumes 80% regional pricing, no discount, 5% pack reversals, 8% included tax and a 70% studio share. Each gross pack order contributes **$2.4423056**. Keep that precision when dividing the target by receipts per order.

| Pack funding | Cost to cover | Gross orders required | Retained owners at 5% attachment |
| --- | ---: | ---: | ---: |
| Production, labor and support | $1,800 | 738 | 14,760 |
| Including $450 reserve | $2,250 | **922** | **18,440** |

The buffered target is 921.260632 order equivalents. At 921 orders receipts fall $0.64 short. At 922 they exceed the target by $1.81. Rounding the contribution to $2.44 first incorrectly gives 923. With 9,200 retained owners, 10% attachment supplies only 920 orders. The first 0.1% input step above the threshold is 10.1%. No size of audience can cover a positive pack budget at zero attachment.

**Check the base game separately.** With the $14.99 high case selected, the base game retains 9,200 owners from 10,000 orders and loses $48,387.33 including owner labor. At 5% attachment, 460 pack orders bring in $1,123.46. The pack loses $676.54 before reserve and falls $1,126.54 short with it. The combined loss is $49,063.87 before reserve and $49,513.87 after setting it aside. Each product uses its first 12 months, which may span different dates. Count only incremental costs in the pack. At the $9.99 default the base game loses $68,531.65. Combined losses are $69,208.19 before reserve and $69,658.19 after it. Archive Club remains disabled and excluded. These assumptions provide no evidence of actual purchases.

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
| Authorization | Use InitTxn with the agreed recurrence parameters. Have Valve confirm calendar terms and supported currency formats, including JPY. Require customer authorization before FinalizeTxn. Steam permits one active agreement per game. Finalizing a replacement disables earlier agreements. A declined offer gives no access. |
| Pending | If a response is lost, show **Checking payment**. Reconcile the original order before retrying. Never issue a duplicate charge. Verify finalized settlement, account, App ID, agreement, order, amount, currency and authoritative term end before granting. A timeout, lost connection or cancellation cannot establish that a previously approved charge failed. |
| Active and renewal | Persist a durable per-account ledger. Poll GetReport at the documented cadence, reconcile the latest agreement with GetUserAgreementInfo and verify individual orders as needed. Handle paging, restarts, repeats and events arriving out of order. Reconcile delayed reports before applying them. Use server UTC for the exclusive term endpoint. |
| Cancellation | Reconcile Steam account changes and display **Ends on [date]**. Confirm a resume through Steam before restoring renewal. Keep current paid time. If the initial payment or a due renewal is still being reconciled, hold enrollment until the final report. A confirmed payment retains its paid term with renewal off. A final no-payment report releases the hold. |
| Payment failure | Show **Update payment in Steam**. Access ends when paid time runs out. In Steam mode leave rebilling to Steam. In Game mode cap retries to [Valve's guidance](https://partner.steamgames.com/doc/store/pricing/subscriptions), at most once per day for a week, after checking cancellation and avoiding duplicate orders. Keep reconciling actual payment reports even after the retry period. Verify settlement before restoring access. |
| Refund or chargeback | Revoke only the affected term. Retain any confirmed cancellation. Otherwise mark renewal unknown and verify the agreement separately. If the next payment was already due, reconcile that order even after cancellation or closure. Block enrollment until the payment is resolved, paid time has ended and renewal is confirmed off. An active agreement alone cannot restore access. A late refund cannot erase a newer valid term. Keep the base game and unrelated extras intact. |
| Offline or unavailable | Keep offline travel and journal access. Disable archive access and purchase controls until a trusted sync succeeds. Explain the outage and provide the Steam management path. Never infer ownership from a peer, client clock, screenshot or editable save. |
| Closure | Disable new signups, end renewals with Valve, notify members before further billing, reconcile outstanding payments, honor all paid time and reserve funds for the remaining service. If delivery fails, coordinate refunds and remediation. Retain only records needed for financial and support duties under reviewed privacy terms. |

Steam reports transaction outcomes and the current renewal status separately. Check charges with [GetReport](https://partner.steamgames.com/doc/webapi/ISteamMicroTxn#GetReport) and reconcile the agreement with [GetUserAgreementInfo](https://partner.steamgames.com/doc/webapi/ISteamMicroTxn#GetUserAgreementInfo). A processing agreement cannot establish a paid term. Valve documents a date for the next payment. Verify the exact time boundary and timezone for the approved setup before displaying a timestamp to customers.

### Feasibility and operating limits

In the calculator the club opens after the base year, to its 9,200 retained owners. It attracts 184 paid starts evenly across 12 months at 2% conversion. A quarter choose annual terms. Monthly churn is 10% per month, annual renewal 55%, and collection losses 5% after churn. Setup is $15,000, monthly editorial and service overhead $1,500 plus $0.18 per active member-month. These are hypothetical stress inputs. Replace them with labor, rights, localization, operations, customer service, billing compliance and outage reserves. Never assume that 16-player sessions create 16 additional subscribers.

- New cohorts stop after month 12. Each month, retained monthly accounts plus new monthly accounts pay once. Annual cohorts prepay on entry, renew once if retained and earn one twelfth of a term per active month. Replacement subscribers would require separate acquisition spend.
- **Months 1–24.** Estimated net billings are $2,759. Earned value is $2,589 against costs of $51,340. The resulting **$48,751 loss** includes setup. Covering just those 24 months needs **4,172 paid starts**, 45.3% of the owner pool. At a 2% join rate that would require 208,600 retained owners.
- **Through the last paid term.** Assume all billing stops after month 24. Annual renewals from months 14–24 still require one to eleven more months of delivery. With 184 starts, those obligations amount to about 139 member-months through month 35. At unchanged rates, remaining costs are $16,500 fixed plus $25 variable. Only $170 of earlier receipts remains unearned. The additional $16,355 shortfall brings the estimated loss to **$65,106**. Do not count that $170 as fresh cash.
- **Funding decision.** Even the 4,172-start case loses about $13,208 after the outstanding terms are delivered. Under this shutdown scenario, full break-even needs **5,187 paid starts**, about 56.4% of 9,200 owners, or **259,350 retained owners** at a 2% join rate. These figures assume every owner is reachable and include no separate exit costs or refunds for interrupted service. If no renewed annual terms extend beyond month 24, the model adds no further delivery period. This operating illustration does not establish cash runway, tax treatment or formal revenue recognition.
- **[Funding with contingency](PriceDecision.md#archive-club-funding).** Reserving 25% on setup, overhead and every member-month through the last paid term raises the target to **6,741 starts** or **337,050 retained owners** at 2% joining. The 184-start example falls short by $82,072. If everyone cancels before their second charge, the first month or year still runs in full. That case requires **16,249 starts** or **812,450 retained owners**. Its $63,028 shortfall at 184 starts is smaller because there are no renewed terms to serve beyond month 24. The lower receipts per member make it harder to recover the committed budget.
- **Keep disabled** unless the team can demonstrate repeat use with a free pilot, three finished issues in reserve, rights and language review, written platform feasibility, a funded service and support plan through the last paid term and a conservative demand case covering all costs plus 25% contingency. Obtain owner approval before commissioning the service. A missed issue requires a support notice and a remediation decision before further billing.

### Offline QA

Open [ArchiveClub.html](../Tools/ArchiveClub.html) directly from a local checkout, with [ArchiveClub.js](../Tools/ArchiveClub.js) and [ArchiveModel.js](../Tools/ArchiveModel.js) beside it. The passenger view and support desk show two perspectives on the same fictional account. The page simulates reports in memory, makes no service calls, takes no personal or payment details and forgets the session on reload. **Start over** resets the entire scenario, including the owner’s history, in every view.

In the offline simulator, close the service with time left on an active plan. The paid term runs to its end unless a full refund or chargeback is confirmed for that order. Check the support view for the original order and first confirmation time. Repeat the same reversal. Renewal must remain disabled and the journal accessible. Inspect the borrower and offline screens for leaked order details. This tests access after a reversal, without deciding refund eligibility, proration or processing payments.

Use the following rehearsal to check comprehension with a passenger and a support tester. Ask the passenger to predict the next payment, access and cancellation outcome before the tester changes a report. Record misunderstandings separately from stated purchase interest. These fictional actions cannot establish demand or authorize real billing.

| Case | Exercise | Expected evidence |
| --- | --- | --- |
| First visit | Choose **Stay with base**. Compare plans, review monthly and decline. | Base access and journal remain available. There is no settlement or recurring charge. |
| Onboarding | Review monthly, simulate approval, go offline, reconnect and confirm payment in the desk. | Approval remains pending until confirmation. No second agreement is offered. The first term ends at noon UTC on 29 February 2028. |
| Cancel while checking payment | Approve monthly, choose **Cancel renewal** before settlement, then confirm the existing payment. Repeat with **Confirm no payment**. | Both outcomes keep further renewal off. Only the first grants a term. Neither path allows a second agreement while checking. |
| Cancel a due renewal | Settle monthly. Use **Reach term end**, cancel renewal while its report is outstanding, then confirm the existing payment. | A paid second term ends on 31 March. The next renewal remains off. |
| Payment after cancellation | Select monthly, approve, cancel and choose **Report payment after stop**. Repeat with **Close service**. | The simulator flags the 1 February payment after the 31 January stop. Even at expiry, new agreements remain blocked until a report resolves that order. **Review complete · payment stands** preserves the original end date. A confirmed refund or chargeback ends access immediately. Renewal stays off in either case. |
| Delayed report | Settle monthly. Select **Reach term end**, **Advance 2 days without a report**, **Cancel renewal**, then **Receive delayed report (day 5)**. Repeat with **Close service** in place of cancellation. | Access pauses while the report is missing. The 5 March report confirms payment on 29 February, before cancellation or closure on 2 March. Access returns only through 31 March. Renewal stays off. Check both dates in the passenger view and **Simulated reports**. |
| Earlier payment reversed | Repeat the delayed report exercise, choosing **Chargeback on previous term** before cancellation. Repeat with **Refund previous term** and leave renewal unchecked until the report arrives. | The earlier reversal never opens a second signup or discards the 29 February payment. The report restores access through 31 March. Cancellation stays effective. In the second run future billing stays **Unconfirmed** until checked separately. |
| Late payment | Repeat through **Advance 2 days without a report**, then choose **Confirm payment today**. | In this separate example the actual payment is on 2 March, so the next renewal is 2 April. |
| Cancellation or switch | Cancel renewal. Try resuming, cancel again, advance to term end, then select and approve annual. | No overlapping terms. The simulated annual term starting on leap day ends at noon UTC on 28 February 2029. |
| Failed payment | Fail renewal, inspect **Simulated reports**, then recover in two days. | Access pauses at the exclusive paid endpoint. Only the new settlement restores it. The two-day delay is an example, separate from any Steam retry schedule. |
| Reversal | Confirm a refund on a renewing term. Choose **Confirm still active**, then cancel renewal. Repeat with a chargeback and select **Confirm renewal off** directly. | Archive access ends immediately in both cases. Neither an unconfirmed nor a still-active renewal allows another agreement. Confirming cancellation permits a fresh choice. Only Steam determines refund eligibility. |
| Family or account change | While active, switch to **Family member** and back. | The example assumes a valid shared base copy. The second account sees no owner charges, controls or club access. Confirm the precise eligibility of each package against [Steam Families](https://help.steampowered.com/en/faqs/view/054C-3167-DD7F49D4) and with Valve before launch. |
| Wind-down | Close the service on a paid term, then reach term end. Repeat with an approved payment pending, then confirm that existing payment. | Current and subsequently confirmed paid time survive until expiry. Renewal, resumption and new signups stop. |

The prototype starts at **31 January 2028, 12:00 UTC**. It restores the original billing day after short months and uses a new anniversary for a late recovery. The dates, USD quotes, reversal outcomes and borrower rules are test inputs. Real support must reconcile actual terms with Steam and avoid estimating dates from a device clock. Check the [renewable subscription refund conditions](https://store.steampowered.com/steam_refunds/) and [recurring agreement guide](https://partner.steamgames.com/doc/features/microtransactions/recurring_billing) before adopting any customer-facing wording.

With a modern Node.js installation, run these checks from the repository root. They use no network, transactions, secrets or customer data.

```sh
node Tools/test_revenue.cjs
node Tools/ArchiveClub.cjs
node Tools/test_archive_club.cjs
```

For an optional browser check, pass a local Chrome or Chromium executable to `node Tools/test_archive_browser.cjs "/path/to/browser"`. The script uses a disposable muted headless profile. It checks the runtime flows, focus and layout at 320, 375, 860 and 1,280 pixels. Setting `ARCHIVE_CAPTURE_DIR` to an existing directory also writes screenshots there. Manually verify screen reader behavior, visual contrast and focus order on target systems.

[ArchiveClub.cjs](../Tools/ArchiveClub.cjs) replays a synthetic service ledger including the leap-year monthly term, an offline visit, renewal, cancellation, a later plan switch, refund and closure. An optional JSON filename supplies `account`, `serverAsOf`, `online` and `events`. Copy the fixture fields in [the tests](../Tools/test_archive_club.cjs). Supply `online` explicitly as JSON `true` or `false`. A missing value, a string or a number fails validation. Offline snapshots withhold archive access and enrollment without interpreting the event history. Only the synthetic app name and two USD test quotes are valid.

Use the same synthetic order on the offer, approval and initial settlement. In the normalized ledger, `cancel` confirms renewal off. After approval, `deny` means a final report that the payment did not complete. A reversal can leave `renewal` at `null` until a separate `billingActive` report confirms it is on or `cancel` confirms it is off. If the previous order was reversed before its renewal date and cancellation or closure is confirmed on or after that date, keep enrollment blocked until the separate payment is resolved. A delayed receipt grants only its verified term. Only `canEnroll: true` permits another offer. The service's local sequence detects duplicates and internal gaps. A contiguous prefix cannot detect missing later reports, so the example assumes a complete, freshly reconciled snapshot. Fixture dates use explicit UTC seconds. This simulator is isolated from Unity and has no authority to sell anything or grant actual entitlements.

**Delayed settlement reports.** Keep `at` in report arrival order. For a delayed `settled` event, supply the independently verified payment time in `paidAt` and the original exclusive endpoint in `until`. The payment must fall between initial approval or the prior term’s expiry and receipt of the report. Older fixtures without `paidAt` assume immediate reporting. An identical retry cannot move the payment or expiry date. A report received after expiry cannot restore access. These fields are local test conventions. The example does not resolve how to compensate a customer for lost access during a reporting outage.

Before real billing, separately test the full service and Steam checkout with permitted test facilities and accounts. Confirm with Valve which configurations are testable. Require evidence for authorization denial, timeout, duplicate settlement, refunds, chargebacks, renewal failure and recovery, overlapping plans, cancellation on another device, account switch, family access, unsupported currencies, clock changes, service restoration and closure. If a critical path cannot be validated, leave the program closed.
