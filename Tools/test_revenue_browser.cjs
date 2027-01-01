'use strict';

async function exercise(){
    const ok=(value,label)=>{if(!value)throw Error(label);};
    const by=id=>document.getElementById(id);
    const shows=text=>by('result').innerText.includes(text);
    function input(name,value){
        by(name).value=String(value);
        by(name).dispatchEvent(new Event('input',{bubbles:true}));
    }
    function tab(name){
        document.querySelector('[data-page="'+name+'"]').click();
        ok(document.documentElement.scrollWidth<=innerWidth+1,'Overflow in '+name);
    }
    let blob;
    URL.createObjectURL=file=>{blob=file;return 'blob:null/';};
    HTMLAnchorElement.prototype.click=()=>{};
    tab('base');
    ok(by('refundValue').disabled && by('linkRefunds').checked,'Default linked rates');
    ok(by('price').value==='9.99'&&by('result').querySelector('.eyebrow').textContent.includes('Base game · $9.99')&&shows('28,741')&&
        shows('7,516 at $12.99 or 6,449 at $14.99'),'Start with the baseline and show equivalent order volumes');
    by('csv').click();
    const anchors=await blob.text();
    ok(anchors.includes('Base price $9.99,breakEven,28741')&&anchors.includes('Base price $12.99,matchOrders,7516'),
        'Export scenario thresholds separately from evidence');
    ok(anchors.includes('Weighted discount 30%,matchOrders,12411')&&
        anchors.includes('Discount limit at selected orders,maxDiscount,Unreachable'),'Discount thresholds exported');
    const mix=by('discountMix');
    ok(mix.innerText.includes('12,411')&&mix.innerText.includes('35,669')&&
        mix.innerText.includes('Even full price'),'Discount match and full budget');
    input('orders',30000);input('discount',27.3);
    ok(by('discountMix').innerText.includes('18.2%')&&by('discountMix').querySelector('tr.selected').innerText.includes('27.3%'),
        'Weighted discount ceiling and custom mix');
    for(const box of by('discountMix').querySelectorAll('.rows,th,td'))
        ok(box.scrollWidth<=box.clientWidth+1,'Discount check overflows at '+innerWidth);
    input('orders',10000);input('discount',15);
    const launchShows=text=>by('launchAudience').innerText.includes(text);
    input('wishlists',3000);
    ok(launchShows('450.0')&&launchShows('$103,454.42'),'Interest only with 3,000 launch wishlists');
    input('wishlists',50000);input('wishlistCost',.30);
    ok(launchShows('21,241')&&launchShows('$77,673.74')&&launchShows('312,539')&&launchShows('$93,761.70')&&
        launchShows('−$0.0257')&&launchShows('Unreachable'),'Campaign with conversion downside');
    ok(launchShows('11.2738%')&&launchShows('5,637 gross orders')&&launchShows('−$9,180.66')&&
        by('challengerRate').value==='','Half conversion stress and price match');
    for(const box of by('launchAudience').querySelectorAll('.rows,th,td'))
        ok(box.scrollWidth<=box.clientWidth+1,'Wishlist check overflows at '+innerWidth);
    input('challengerRate',101);
    ok(by('csv').disabled&&!by('launchAudience'),'Prevent impossible price scenario');
    input('challengerRate',0);
    ok(launchShows('−$27,426.26'),'Zero conversion at $12.99 is a valid scenario');
    input('challengerRate',12);
    ok(launchShows('$1,766.70')&&launchShows('$75,907.03'),'Higher price contributes more but remains short');
    input('challengerRate',10);
    ok(launchShows('−$3,098.79')&&launchShows('$80,772.53'),'Lower conversion can outweigh price');
    input('orders',0);
    ok(launchShows('7,500.0')&&launchShows('exceeds first-year orders')&&launchShows('$77,673.74'),
        'First-year projection does not silently cap launch reach');
    by('csv').click();
    const audienceCsv=await blob.text();
    ok(audienceCsv.includes('Wishlist scenario 30 days,extraWishlists,312539')&&
        audienceCsv.includes('Wishlist scenario half conversion,extraCost,Unreachable'),'Acquisition scenario export');
    ok(audienceCsv.includes('Launch comparison $12.99,percent,10')&&
        audienceCsv.includes('Launch comparison vs $9.99,matchOrders,5637'),'Price response scenario export');
    tab('paid');by('csv').click();
    ok(shows('No paid evidence')&&!/wishlistCost|challengerRate|Launch comparison/.test(await blob.text()),'No paid observations inferred');
    tab('base');input('price',12.99);
    ok(by('challengerRate').value==='10'&&launchShows('−$3,098.79'),'Price test independent of selected list');
    input('challengerRate','');
    ok(launchShows('−$9,180.66'),'Clear to restore half conversion');
    ok(launchShows('$68,608.79')&&launchShows('$47,886.30'),'Separate price sensitivity');
    input('wishlistCost',-1);
    ok(by('csv').disabled&&!by('launchAudience'),'Reject negative acquisition cost');
    input('wishlistCost',.55);input('price',9.99);
    ok(launchShows('leaves nothing')&&launchShows('−$0.0015'),'Spend consumes all margin');
    input('conversion',0);
    ok(launchShows('28,741')&&launchShows('No break-even')&&!launchShows('Infinity'),'No purchases');
    ok(launchShows('positive audience')&&!launchShows('gross orders.'),'No matching target without baseline orders');
    by('reset').click();
    ok(by('wishlistCost').value==='0'&&by('wishlists').value==='8000','Clear extra spend');
    input('price',14.99);
    const joinShows=text=>by('joinStress').innerText.includes(text);
    const joinInputs={onlineShare:25,joinFailure:20,joinReturns:30,joinSupport:3};
    const applyJoins=()=>Object.entries(joinInputs).forEach(([field,value])=>input(field,value));
    function applyFriends(){
        input('pairedFailures',50);
        input('friendReturns',40);
    }
    ok(joinShows('Optional downside case'),'Inactive by default');
    for(const [key,value] of [['onlineShare',101],['joinFailure',-1],['joinReturns',101],['joinSupport',''],
        ['pairedFailures',101],['friendReturns',-1]]){
        input(key,value);
        ok(by('csv').disabled && !by('problem').hidden && !by('joinStress'),'Reject invalid '+key);
        input(key,0);
    }
    applyJoins();
    ok(joinShows('2,500 buyers') && joinShows('500 fail') && joinShows('460 who') && joinShows('138 more') &&
        joinShows('800 to 938') && joinShows('9.38%') && joinShows('$55.20') && joinShows('$1,500.00'),
        'Incremental failures, refunds and unrepeated support');
    ok(joinShows('30,447') && joinShows('22,639') && joinShows('19,334') && joinShows('−$2,350.69') &&
        joinShows('433 additional') && shows('9,200 copies kept'),'Downside does not overwrite baseline');
    input('price',9.99);
    ok(joinShows('−$2,048.53') && joinShows('$603.73') && joinShows('594 additional') &&
        by('joinStress').querySelectorAll('th').length===3,'Same price appears once');
    input('orders',29000);
    ok(joinShows('turn the baseline into a loss'),'A nominal break-even launch can still lose money');
    input('orders',0);
    ok(joinShows('No orders entered') && joinShows('future orders') && joinShows('30,447'),'Rates at zero orders are hypothetical');
    input('orders',10000);
    by('csv').click();
    const failureCase=await blob.text();
    ok(['Failed joins scenario,extraReturns,138','Failed joins at $9.99,breakEven,30447',
        'Failed joins at $12.99,extraOrders,1037','Base year 1,reversedOrders,800',
        'joinFailure,20','joinSupport,3'].every(v=>failureCase.includes(v)),'Separate launch scenario records');
    ok(!joinShows('Friend effect'),'Friend exposure stays off by default');
    input('price',12.99);applyFriends();
    ok(joinShows('250 friends') && joinShows('230 would') && joinShows('92 returns') &&
        joinShows('0 to 92') && joinShows('800 to 1,030') && joinShows('10.30%') &&
        joinShows('−$486.55') && joinShows('−$2,716.37') && joinShows('592 additional') &&
        joinShows('−$0.2230') && joinShows('−$0.0487') && joinShows('$4.5939') &&
        joinShows('22,879') && joinShows('$1,500.00'),'Distinct successful friends and conditional refunds');
    by('csv').click();
    const pairedCase=await blob.text();
    ok(['pairedFailures,50','friendReturns,40','Failed joins scenario,extraFriendReturns,92',
        'Failed joins scenario,bothMax,92','Failed joins at $12.99,friendChange,-486.549',
        'Failed joins at $12.99,restoreOrders,592'].every(v=>pairedCase.includes(v)),'Friend risk export');
    tab('paid');
    by('csv').click();
    const isolated=await blob.text();
    ok(!isolated.includes('Failed joins') && !isolated.includes('joinFailure') &&
        !isolated.includes('pairedFailures') && !isolated.includes('friendReturns') && shows('No paid evidence'),
        'No hypothetical failures in paid evidence');
    tab('base');
    ok(joinShows('30,773') && joinShows('−$486.55'),'Join assumptions survive tab changes');
    input('pairedFailures',100);input('friendReturns',100);input('joinFailure',80);
    ok(joinShows('Exposure capped') && joinShows('only 500') && joinShows('500 friends') &&
        joinShows('460 returns') && joinShows('800 to 1,812'),'Never reuse a successful friend');
    input('onlineShare',100);input('joinFailure',100);input('joinReturns',100);
    ok(joinShows('800 to 10,000') && joinShows('no positive margin') &&
        joinShows('0 friends') && joinShows('$30,000.00') && !joinShows('Infinity'),'No excess refunds or false targets');
    input('pairedFailures',0);input('friendReturns',0);
    ok(!joinShows('Exposure capped') && !joinShows('Friend effect'),'Both partner controls can be switched off');
    applyFriends();
    by('reset').click();
    ok([...Object.keys(joinInputs),'pairedFailures','friendReturns'].every(key=>by(key).value==='0'),'Clear the optional scenario');
    input('orders',19000);
    ok(by('price').value==='9.99'&&shows('−$35,620')&&shows('$35,620.13 budget gap'),'Reset keeps the proposed test baseline');
    input('price',14.99);
    ok(shows('$2,654')&&shows('same volume falls short by $35,620.13'),'High-price surplus needs an explicit warning');
    by('linkRefunds').click();
    input('refundValue',11.76470588);
    ok(shows('−$2,041') && shows('$14.99'),'Cost of above-average refunds');
    input('refundValue',101);
    ok(!by('problem').hidden && by('csv').disabled,'Invalid refund percentage');
    input('refundValue',11.76470588);
    tab('pack');tab('base');
    ok(shows('−$2,041') && !by('refundValue').disabled,'Refund setting persisted');
    by('csv').click();
    const first=await blob.text();
    ok(first.includes('refundValueLinked,0') && first.includes('refundValue,11.764706'),'Export actual rate');
    input('returns',100);
    ok(!by('problem').hidden && by('csv').disabled && !by('result').innerText &&
        by('refundValue').validity.customError,'A full reversal cannot leave receipts');
    tab('paid');
    ok(by('refundValue') && by('csv').disabled,'Contradictory rates block paid evidence');
    input('refundValue',100);
    ok(!by('csv').disabled && shows('No positive contribution'),'Every order reversed');
    input('returns',8);
    ok(by('csv').disabled,'Retained paid orders cannot return all dollars');
    by('linkRefunds').click();
    input('returns',10);
    ok(by('refundValue').disabled && by('refundValue').value==='10','Relink refund rate');
    by('reset').click();
    tab('pack');
    ok(shows('−$68,531.65')&&shows('−$69,658.19'),'Pack uses the test baseline');
    input('price',14.99);
    ok(shows('$2.4423056') && shows('921.260632') && shows('922') && shows('18,440') &&
        shows('10.1%') && shows('$1,126.54'),'Full precision pack funding at 25% contingency');
    ok(shows('−$48,387.33') && shows('−$49,063.87') && shows('−$49,513.87') &&
        shows('Archive Club stays disabled'),'Separate base and pack exposure');
    by('csv').click();
    const packs=await blob.text();
    ok(packs.includes('Supporter Pack,per,2.4423056') && packs.includes('Supporter Pack,requiredOrders,922') &&
        packs.includes('Supporter Pack,requiredOwners,18440') &&
        packs.includes('Supporter Pack,fundingGap,1126.539424'),'Precise pack CSV');
    input('attach',0);
    ok(shows('Unreachable') && shows('zero attachment') && shows('$2,250.00'),'No buyer denominator at zero attach');
    input('attach',5);input('orders',0);
    ok(shows('No owners') && shows('18,440'),'Missing audience still needs retained owners');
    input('orders',10000);input('packReturns',100);
    ok(shows('No positive pack receipts') && shows('Unreachable') && !shows('NaN') && !shows('Infinity'),
        'Unavailable pack margin');
    by('csv').click();
    ok((await blob.text()).includes('Supporter Pack,requiredOrders,Unreachable'),'No false zero order target');
    by('reset').click();
    tab('club');
    ok(shows('5,187 paid starts') && shows('259,350 retained owners') && shows('−$13,207.86'),'Service to month 35');
    ok(shows('Can the club cover costs plus 25%?') && shows('6,741') && shows('337,050') &&
        shows('16,249') && shows('812,450') && shows('−$82,071.69'),'Reserve for service and cancellation');
    by('csv').click();
    const full=await blob.text();
    ok(full.includes('Service through final term,breakEven,5187') && full.split('\r\n').at(-1).startsWith('35,'),'Export through final term');
    ok(full.includes('Club funding selected,requiredStarts,6741') &&
        full.includes('Club funding no renewals,requiredOwners,812450'),'Funding export');
    const common=text=>by('commonTerm').innerText.includes(text);
    ok(common('45.0%') && common('27.5%') && common('$1,581.41 more') && common('−$82,072') &&
        common('−$83,362') && common('−$83,653') && common('15,322') && common('21,506') &&
        common('1,075,300') && common('$23,408'),'Match fixed periods across three renewal rates');
    ok(common('139.150') && common('69.575') && common('$20,625') && common('$20,656') &&
        common('$170'),'Separate deferred revenue, mandatory service and hypothetical overhead');
    ok(full.includes('Club funding half renewal rates,memberMonthsDue,69.575') &&
        full.includes('Club funding no renewals,extraOverhead,20625') &&
        full.includes('Club funding no renewals,commonStarts,21506'),'Equal-window export');
    ok(common('M23') && common('15,771') && common('−$61,153') && full.includes('Club funding no renewals,termEnd,23') &&
        full.includes('Club funding no renewals,termStarts,15771'),'End overhead with final access if contracts permit');
    input('churn',99.9);input('renew',.1);
    ok(common('0.05%') && common('$20,625'),'Keep very small renewal probabilities visible');
    input('churn',100);input('renew',0);
    ok(common('same result') && !common('139.150'),'Identical assumptions give identical results');
    input('fixed',0);
    ok(!common('$20,625'),'No imputed costs without overhead');
    input('churn',10);input('service',10);
    ok(common(' less than no renewals') && common('—'),'Loss-making service can make renewal harmful');
    by('reset').click();
    const closure=text=>by('closureStress').innerText.includes(text);
    ok(closure('$264.30') && closure('$170.21') && closure('−$61,585.59') &&
        closure('$61,814 · M24') && closure('$82,072 · M35'),'Paid tail and unused annual refunds');
    ok(closure('5,603')&&closure('5,577'),'Default closure uses baseline contribution');
    input('price',14.99);
    ok(closure('3,613') && closure('3,596') && closure('$20,486.10') && closure('$20,392.01') &&
        closure('zero exit work'),'Explicit zero-cost exit at the high list price');
    input('price',12.99);
    ok(closure('4,211') && closure('4,192'),'Use exact $12.99 contribution');
    input('price',9.99);
    ok(closure('5,603') && closure('5,577'),'Use exact $9.99 contribution');
    for(const [field,value] of [['notice',37],['lostOrders',.5],['closeout',-1],['termination','']]){
        input(field,value);
        ok(by('csv').disabled && !by('problem').hidden && !by('closureStress'),'Invalid '+field);
        input(field,0);
    }
    function applyRisk(){
        input('price',9.99);input('notice',6);input('closeout',2000);
        input('termination',4000);input('lostOrders',1200);
    }
    applyRisk();
    ok(closure('$4,388.20') && closure('−$152.10') && closure('−$246.19') &&
        closure('1,159') && closure('1,133') && closure('$84,572 · M35') && closure('$80,430 · M30') &&
        closure('$9,000.00') && closure('$6,000.00'),'Fixed commitments, lost sales and exit work');
    by('csv').click();
    const atRisk=await blob.text();
    ok(['notice,6','termination,4000','lostOrders,1200','closeout,2000','Club close and refund,lastCostMonth,30',
        'Club close and refund,noticeCost,9000','Club finish paid terms,exitCost,2000',
        'Club closure exposure,differenceNoCredit,-246.190285','Club closure exposure,ordersToErase,1159',
        'Club close and refund,dueByPeak','Club close and refund,paidBeforePeak'].every(s=>atRisk.includes(s)),
        'Closure export retains assumptions, peak cash and change in economic result');
    input('support',50);
    ok(closure('No margin') && closure('No benefit'),'No windfall on unprofitable lost orders');
    input('support',.40);input('notice',12);
    ok(closure('No saving') && closure('$91,680 · M36'),'Notice can exceed all prepaid terms');
    input('stopMonth',35);
    ok(closure('No unused service') && !closure('$6,000.00'),'Both branches agree when all service delivered');
    by('reset').click();
    ok(['notice','closeout','termination','lostOrders'].every(k=>by(k).value==='0'),'Reset all risks');
    input('stopMonth',2.5);
    ok(by('csv').disabled && !by('problem').hidden,'Reject fractional billing months');
    input('stopMonth',6);input('delivered',101);
    ok(by('csv').disabled && !by('problem').hidden,'No more than a full closing month');
    input('delivered',50);
    ok(closure('$454.39') && closure('$61.22') && closure('$393.17') && closure('$30,142 · M6') &&
        closure('−$50,095.57') && closure('−$29,719.21') && closure('−$29,880.98'),
        'Mid-month refunds, fees and comparable paid terms');
    ok(shows('$82,071.69') && shows('6,741'),'Stress preserves original plan');
    by('csv').click();
    const early=await blob.text();
    ok(early.includes('Club closure exposure,lastBilling,6') && early.includes('Club close and refund,refund,454.392225') &&
        early.includes('Club finish paid terms,lastMonth,17') && early.includes('delivered,50'),'Closure CSV');
    input('loss',100);
    ok(closure('Allow $0.00') && closure('$30,065 · M6'),'No refund on an uncollected payment');
    input('loss',5);input('stopMonth',35);input('delivered',100);
    ok(closure('Allow $0.00') && closure('−$82,071.69'),'All 35 months delivered');
    by('reset').click();
    ok(by('clubOwners').value==='' && shows('73.3%') && shows('Over 100%') &&
        shows('$22,870 · M2') && shows('$23,186 · M2'),'Retained base and peak cash at each target');
    input('clubOwners',0);
    ok(shows('No owners') && shows('0.0 expected paid starts'),'Zero is distinct from a blank owner count');
    input('clubOwners',6740.5);
    ok(!by('problem').hidden && by('csv').disabled,'Whole paid owners only');
    input('clubOwners',337050);
    ok(shows('$8.87 left') && shows('$22,870 in opening cash') && shows('337,050 entered owners'),
        'Small full-term surplus does not fund early bills');
    ok(common('Half the renewal rates leave a $47,253.40 shortfall') && common('−$57,927'),
        'Display the downside even when the selected case just clears the reserve');
    input('billCost',-.01);
    ok(by('csv').disabled && !by('commonTerm'),'Reject negative incremental handling');
    input('billCost',.01);
    ok(shows('Short $559.69') && shows('Before handling, the same plan had $8.87 left'),
        'One cent of incremental work per bill can reverse the result');
    input('billCost',.10);
    ok(shows('Short $5,676.76') && shows('$5,685.63 including reserve') && shows('7,228') &&
        shows('361,400') && shows('$23,058 in opening cash') && common('45,485.0') && common('$23,098'),
        'Billed terms, reserve and working capital use the same handling assumption');
    ok(closure('Bill handling') && closure('$4,548.50') && by('termExposure').innerText.includes('$0.1250'),
        'One fixed expense per term survives both exit options');
    by('csv').click();
    const chargedBills=await blob.text();
    ok(chargedBills.includes('billCost,0.1') && chargedBills.includes('Club funding selected,handlingWithReserve,5685.629124') &&
        chargedBills.includes('Club close and refund,handlingCost,4548.503299') &&
        chargedBills.includes('annualBilled,handlingCost,cashDue'),'Handling CSV reconciles to cash');
    input('billCost',0);
    input('returns',100);
    ok(shows('$8.87 left'),'Manual owner count already excludes reversals');
    input('returns',8);
    input('lag',0);
    ok(shows('$20,752 · M1'),'Immediate month-end receipts');
    input('lag',2);
    ok(shows('$25,097 · M3'),'Two months payout delay');
    input('lag',1.5);
    ok(by('csv').disabled,'Whole payout months only');
    input('lag',1);
    by('csv').click();
    const bridge=await blob.text();
    ok(bridge.includes('clubOwnersManual,1') && bridge.includes('Club funding selected,openingCash,22869.701719') &&
        bridge.includes('cashDue,beforeReceipt,received,balance'),'Auditable cash timeline');
    tab('base');
    ok(shows('9,200 copies kept'),'Club owner override does not change base-game projections');
    tab('club');
    ok(by('clubOwners').value==='337050','Owner entry persists across tabs');
    input('clubOwners','');
    ok(shows('9,200 modeled owners') && shows('73.3%'),'Return to the base estimate');
    input('join',0);
    ok(shows('Unreachable') && !shows('812,450'),'No qualifying owner pool without paid starts');
    input('join',2);
    input('setup',0);input('fixed',0);input('service',2);
    ok(shows('No positive contribution per start')&&!shows('0 paid starts'),'Negative contribution even without fixed costs');
    by('csv').click();
    ok((await blob.text()).includes('Service through final term,breakEven,Unreachable'),'No false zero threshold in CSV');
    input('renew',0);
    ok(shows('No renewed annual terms') && !shows('month 35'),'No annual extension');
    by('csv').click();
    ok((await blob.text()).split('\r\n').at(-1).startsWith('24,'),'Short ledger');
    by('reset').click();
    tab('paid');
    ok(shows('No paid evidence') && by('eligible0').value==='' && by('reach').value==='','Empty paid cohorts');
    ok(!shows('Would the next expense') && shows('20,537') && shows('15,436'),'No stage by default and cash thresholds');
    input('handling',.40);
    ok(shows('Enter the proposed outlay') && shows('$0.0320'),'Unit handling without invented spending');
    input('nextCash',4000);
    ok(shows('1,104') && shows('828') && !shows('Result after spend'),'Prospective outlay only');
    input('extra0',1000);
    input('extra1',1000);
    ok(shows('No paid evidence') && shows('−$375.16') && shows('$833.49') &&
        shows('104 orders') && shows('Covered'),'Separate gross lift by price');
    tab('paid');
    by('csv').click();
    const stage=await blob.text();
    ok(stage.includes('Next spend only,fixedCash,4000') &&
        stage.includes('$9.99 next spend only,incrementalBreakEven,1104') &&
        stage.includes('$12.99 next spend only,incrementalBreakEven,828'),'Separate next-spend export');
    input('extra1',1000.1);
    ok(!by('problem').hidden && by('csv').disabled,'Whole incremental orders only');
    input('extra1',0);
    input('handling',-1);
    ok(!by('problem').hidden && by('csv').disabled,'No negative handling');
    input('handling',100);
    ok(shows('No break-even') && shows('−$4,000.00'),'No positive stage contribution');
    for(const key of ['handling','extra0','extra1','nextCash'])input(key,'');
    ok(!shows('Would the next expense'),'Removing the stage restores original results');
    input('reach',25000);
    ok(shows('No paid evidence') && shows('Short 3,741') && shows('86.41%'),'Budget hurdle without sales data');
    input('reach','');
    const values={
        eligible0:1000,unknown0:0,bought0:220,reversed0:20,gross0:1950,returned0:180,
        eligible1:1000,unknown1:0,bought1:360,reversed1:10,gross1:4180,returned1:115
    };
    input('eligible0',1000);
    ok(shows('Awaiting both cohorts') && !shows('NaN') && by('comparable').disabled,
        'Cannot confirm comparability before entering both cohorts');
    for(const [key,value] of Object.entries(values))input(key,value);
    ok(shows('Descriptive only') && shows('20.00%') && !shows('What if the same rates held?'),'Comparison held');
    ok(by('comparable').disabled && !by('csv').disabled && shows('$1.7700') && shows('$4.0650') &&
        by('receiptDetail0').textContent.includes('$247.80 below') &&
        by('receiptDetail1').textContent.includes('$496.40 below'),'Discounted cohorts stay descriptive');
    ok(document.documentElement.scrollWidth<=innerWidth+1,'Receipt checks fit');
    by('reviewUSD0').click();
    ok(by('comparable').disabled,'One receipt review cannot approve the other');
    by('reviewUSD1').click();
    by('comparable').click();
    input('reach',25000);
    ok(shows('$12.99 merits a retest') && shows('25,000 eligible wishlisters'),'Conditional price signal');
    tab('paid');
    by('csv').click();
    const report=await blob.text();
    ok(report.includes('Comparison,status,challenger') && report.includes('$9.99 input,unknown,0') &&
        report.includes('$9.99 calculation,grossVsList,-247.8') && report.includes('$12.99 calculation,reviewedGap,1') &&
        !report.includes('Archive Club') && !report.includes('conversion,'),'Separate paid evidence export');
    input('eligible1',5000);
    ok(!by('comparable').checked && shows('Descriptive only'),'Changed denominator requires a fresh check');
    by('csv').click();
    const amended=await blob.text();
    ok(amended.includes('Comparison,status,descriptive') && amended.includes('Comparison,comparable,0') &&
        amended.includes('$12.99 calculation,reviewedGap,0') && shows('$0.8130'),
        'Changing the sample clears the prior claim in CSV');
    by('reviewUSD1').click();
    by('comparable').click();
    ok(shows('$9.99 merits a retest'),'Only a new comparison can reverse the price signal');
    input('eligible1',1000);
    input('bought1',40);input('reversed1',0);input('returned1',0);input('gross1',468);
    by('reviewUSD1').click();
    by('comparable').click();
    ok(shows('$9.99 merits a retest') && !by('receiptCheck1').hidden,'Reconciled discount');
    input('gross1',46800);
    ok(by('csv').disabled && !by('result').innerText && !by('receiptCheck1').hidden &&
        by('receiptDetail1').textContent.includes('Kept orders $46,280.40 above'),'No retest for a cents error');
    input('gross1',468);
    ok(!by('comparable').checked && shows('Descriptive only'),'Corrected dollars clear the previous comparison');
    by('reviewUSD1').click();
    by('comparable').click();
    ok(shows('$9.99 merits a retest') && !by('csv').disabled,'Corrected discount can be checked again');
    input('gross1',540);input('returned0',208);
    ok(!by('receiptCheck0').hidden && by('receiptDetail0').textContent.includes('Reversed orders $8.20 above') &&
        by('receiptDetail1').textContent.includes('Kept orders $20.40 above'),'Check both cohorts separately');
    tab('paid');
    by('reviewUSD0').click();
    ok(by('csv').disabled && !by('reviewUSD1').checked,'One group cannot approve another');
    by('reviewUSD1').click();
    ok(shows('Descriptive only') && !by('comparable').checked,'Currency checks are separate from comparability');
    by('comparable').click();
    ok(shows('$9.99 merits a retest') && !by('csv').disabled,'Verified regional prices accepted');
    by('csv').click();
    const checked=await blob.text();
    ok(checked.includes('$9.99 calculation,reversedOverList,8.2') &&
        checked.includes('$12.99 calculation,keptOverList,20.4') &&
        checked.split(',reviewedUSD,1').length===3,'Both unit reviews recorded');
    input('reach',6000);tab('base');tab('paid');
    ok(by('reviewUSD1').checked && by('reviewUSD0').checked,'Scenario edits preserve source checks');
    input('unknown1',1);
    ok(!by('reviewUSD1').checked && by('reviewUSD0').checked && by('csv').disabled,
        'Source edit invalidates just that review');
    const atList={...values,gross0:2197.80,returned0:199.80,gross1:4676.40,returned1:129.90};
    for(const [key,value] of Object.entries(atList))input(key,value);
    ok(by('receiptCheck0').hidden && by('receiptCheck1').hidden && !by('csv').disabled &&
        !by('comparable').disabled,'No extra review at exact list');
    for(const [key,value] of Object.entries(values))input(key,value);
    input('unknown0',420);
    by('reviewUSD0').click();
    by('reviewUSD1').click();
    by('comparable').click();
    ok(shows('No clear difference'),'Unresolved outcomes widen range');
    input('unknown0',781);
    ok(!by('problem').hidden && by('csv').disabled && !by('result').innerText,'Outcomes must fit cohort');
    input('unknown0',0);
    input('returned0',0);
    ok(!by('problem').hidden && by('csv').disabled,'Refund mismatch');
    input('returned0',180);
    by('reviewUSD0').click();
    by('comparable').click();
    input('reach',-1);
    ok(!by('problem').hidden && by('csv').disabled,'Invalid reach');
    input('reach',0);
    tab('base');
    input('cash',0);input('time',0);
    tab('paid');
    ok(shows('$12.99 merits a retest') && by('reach').value==='0' && shows('Full budget') &&
        by('result').querySelector('.kpis div:last-child dd').innerText==='$0','Shared costs and persistent evidence');
    window.confirm=()=>false;
    by('reset').click();
    ok(by('eligible0').value==='1000','Cancelled reset preserves evidence');
    window.confirm=()=>true;
    by('reset').click();
    ok(shows('No paid evidence') && !by('comparable').checked,'Reset clears evidence');
    tab('club');
    ok(by('stopMonth').value==='24' && by('delivered').value==='100','Reset restores historical funding case');
    applyRisk();
    const stress=by('closureStress');
    stress.scrollIntoView({block:'start'});
    ok(stress.scrollWidth<=stress.clientWidth+1 && [...stress.querySelectorAll('.rows')].every(t=>
        t.scrollWidth<=t.clientWidth+1) && document.documentElement.scrollWidth<=innerWidth+1,
        'Closure comparison must fit the viewport');
    for(const amount of stress.querySelectorAll('td span'))
        ok(amount.getClientRects().length===1,'Keep the negative sign with the closure amount');
    by('reset').click();
    tab('base');
    input('price',14.99);
    applyJoins();applyFriends();
    const joins=by('joinStress');
    joins.scrollIntoView({block:'start'});
    ok(joins.querySelector('.obligations span').getClientRects().length===1,'Keep the sign with the change');
    ok(joins.scrollWidth<=joins.clientWidth+1 && joins.querySelector('.rows').scrollWidth<=
        joins.querySelector('.rows').clientWidth+1 && document.documentElement.scrollWidth<=innerWidth+1,
        'Three launch prices fit the viewport');
    for(const cell of joins.querySelectorAll('td:not(:first-child),th:not(:first-child)')){
        const range=document.createRange();
        range.selectNodeContents(cell);
        ok(range.getBoundingClientRect().height<=parseFloat(getComputedStyle(cell).lineHeight)+1,
            'Do not split launch result '+cell.innerText);
    }
    by('reset').click();
    tab('club');
    input('billCost',.10);
    const aligned=by('commonTerm');
    aligned.scrollIntoView({block:'start'});
    ok(aligned.scrollWidth<=aligned.clientWidth+1 && aligned.querySelector('.rows').scrollWidth<=
        aligned.querySelector('.rows').clientWidth+1 && document.documentElement.scrollWidth<=innerWidth+1,
        'Common operating windows fit without horizontal scrolling');
    for(const cell of aligned.querySelectorAll('td:not(:first-child),th:not(:first-child)')){
        const range=document.createRange();
        range.selectNodeContents(cell);
        ok(range.getBoundingClientRect().height<=parseFloat(getComputedStyle(cell).lineHeight)+1,
            'Do not split common window result '+cell.innerText);
    }
    ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Remote request');
    document.documentElement.dataset.result='passed';
    if(window!==parent)parent.postMessage('passed','*');
}

require('./offline_browser.cjs')(exercise,'Revenue',[],'revenue',process.env.REVENUE_CAPTURE_DIR);
