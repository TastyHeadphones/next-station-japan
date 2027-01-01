// Run with "node Tools/test_revenue.cjs" from a source checkout.
'use strict';
const assert = require('node:assert/strict');
const path = require('node:path');
const html = require('node:fs').readFileSync(path.join(__dirname,'Revenue.html'),'utf8');
const js = html.match(/<script id="model">([^]*?)<\/script>/)[1];
const {base, failedJoins, pack, club, clubBreakEven, defaults, windDown, windDownBreakEven, ownersNeeded, csvRows} =
    require('node:vm').runInNewContext(js + '\n({base,failedJoins,pack,club,clubBreakEven,defaults,windDown,windDownBreakEven,ownersNeeded,csvRows})', {});
const close = (a,b)=>assert.ok(Math.abs(a-b) < 1e-7, a+' differs from '+b);
const {priceCases,discountCases,launchAudience,launchPrices}=require('node:vm').runInNewContext(js+'\n({priceCases,discountCases,launchAudience,launchPrices})',{});
// Test the current decision first. Keep the original high-price examples
// explicit below so earlier closure, pack and refund figures remain reproducible.
const pilot=defaults();
assert.equal(pilot.price,9.99);
assert.equal(base(pilot).breakEven,28741);
close(base(pilot).surplus,-68531.64864);
close(pack(pilot).combinedAfterReserve,-69658.188064);
const priceMix=discountCases(pilot);
assert.equal(priceMix.maxDiscount,null);
assert.deepEqual(Array.from(priceMix.rows,r=>[r.discount,r.matchOrders,r.breakEven]),
    [[0,8374,24067],[15,10000,28741],[30,12411,35669],[50,18289,52562]]);
assert.equal(discountCases({...pilot,orders:30000}).maxDiscount,18.2);
assert.equal(discountCases({...pilot,orders:0}).rows[0].matchOrders,null);
const exactMix={...pilot,price:10,regional:100,tax:0,share:100,returns:10,refundValue:20,support:1,
    orders:1000,cash:4000,time:1100,discount:25};
assert.equal(discountCases(exactMix).maxDiscount,25);
assert.equal(discountCases(exactMix).rows.find(r=>r.discount===25).matchOrders,1000);
assert.equal(discountCases({...exactMix,cash:4001}).maxDiscount,24.9);
assert.equal(discountCases({...exactMix,cash:6000}).maxDiscount,0);
assert.equal(discountCases({...exactMix,cash:0,time:0,support:0}).maxDiscount,100);
for(const returns of [0,8,40,100])for(const support of [0,.4,5])for(const orders of [0,10000,30000,500000]){
    const q={...pilot,returns,support,orders,discount:27.3};
    const {rows,maxDiscount}=discountCases(q);
    assert.equal(rows.length,5);
    if(maxDiscount!==null)assert.ok(base({...q,discount:maxDiscount}).surplus>=0);
    if(maxDiscount!==100)assert.ok(base({...q,discount:maxDiscount===null?0:maxDiscount+.1}).surplus<0);
    for(const row of rows)if(row.matchOrders!==null){
        const needed=orders*base(q).contribution;
        assert.ok(row.matchOrders*row.contribution>=needed-1e-7);
        assert.ok((row.matchOrders-1)*row.contribution<needed);
    }
}
const options19=priceCases({...pilot,orders:19000});
const option19=price=>options19.find(v=>v.price===price);
close(option19(9.99).surplus,-35620.132416);
close(option19(12.99).surplus,-12655.607616);
close(option19(14.99).surplus,2654.075584);
for(const [price,orders] of [[9.99,19000],[12.99,14281],[14.99,12252]]){
    const choice=option19(price);
    assert.equal(choice.matchOrders,orders);
    const match=option19(9.99).contribution*19000;
    assert.ok(choice.contribution*orders>=match && choice.contribution*(orders-1)<match);
}
for(const field of [{orders:0},{share:0},{returns:100},{support:5}]){
    assert.ok(priceCases({...pilot,...field}).every(v=>v.matchOrders===null));
}
assert.equal(priceCases({...pilot,price:5.99}).filter(v=>v.price===5.99).length,1);
assert.equal(priceCases(pilot).filter(v=>v.price===9.99).length,1);
assert.ok(csvRows(pilot).some(([section,key,v])=>section==='Base price $12.99'&&key==='matchOrders'&&v===7516));
assert.ok(csvRows({...pilot,orders:0}).some(([section,key,v])=>section==='Base price $12.99'&&key==='matchOrders'&&v==='Not applicable'));
const p = {...pilot,price:14.99};
const {paidStudy,paidRows,score,archiveFunding,archiveClosure,archiveTerms,archiveUpkeep}=require('node:vm').runInNewContext(js+'\n({paidStudy,paidRows,score,archiveFunding,archiveClosure,archiveTerms,archiveUpkeep})',{});
// Synthetic fixtures stay in tests. No example enters the evidence form.
const group={
    eligible0:1000,unknown0:0,bought0:220,reversed0:20,gross0:1950,returned0:180,
    eligible1:1000,unknown1:0,bought1:360,reversed1:10,gross1:4180,returned1:115
};
const cohort={...group,reviewUSD0:true,reviewUSD1:true,comparable:true,reach:25000};
// Count unique gross buyers with a failed first attempt. Baseline returns
// can still consume extra help but cannot generate a second refund.
const networkRisk={...p,onlineShare:25,joinFailure:20,joinReturns:30,joinSupport:3};
const affected=failedJoins(networkRisk);
assert.equal(affected.onlineOrders,2500);
assert.equal(affected.affected,500);
assert.equal(affected.affectedKept,460);
assert.equal(affected.extraReturns,138);
assert.equal(affected.remainingOwners,9062);
assert.equal(affected.totalReturns,938);
close(affected.totalReturnPercent,9.38);
close(affected.ordinarySupportSaved,55.2);
close(affected.extraSupport,1500);
for(const [price,margin,after,extra,cash,restore] of [[9.99,3.45198260896,30447,1706,21756,594],
    [12.99,4.64251192096,22639,1037,16177,481],[14.99,5.43619812896,19334,801,13815,433]]){
    const offer=affected.offers.find(v=>v.price===price);
    close(offer.contribution,margin);
    assert.equal(offer.breakEven,after);
    assert.equal(offer.extraOrders,extra);
    assert.equal(offer.cashBreakEven,cash);
    assert.equal(offer.restoreOrders,restore);
    close(offer.change,-offer.lostReceipts+affected.ordinarySupportSaved-affected.extraSupport);
    assert.ok(offer.change+margin*restore>=0 && offer.change+margin*(restore-1)<0);
    assert.ok(margin*after>=p.cash+p.time && margin*(after-1)<p.cash+p.time);
}
for(const price of [9.99,12.99])assert.equal(failedJoins({...networkRisk,price}).offers.length,2);
assert.deepEqual(base(networkRisk),base(p));
assert.deepEqual(pack(networkRisk),pack(p));
assert.deepEqual(archiveFunding(networkRisk),archiveFunding(p));
assert.deepEqual(paidRows(networkRisk,cohort),paidRows(p,cohort));
for(const scenario of [p,{...networkRisk,onlineShare:0},{...networkRisk,joinFailure:0},
    {...networkRisk,joinReturns:0,joinSupport:0}]){
    for(const row of failedJoins(scenario).offers){
        assert.equal(row.change,0);
        assert.equal(row.breakEven,row.baselineBreakEven);
        assert.equal(row.contribution,row.baselineContribution);
    }
}
// Gross sales $1,000. Refunds previously $200 on ten reversed orders.
// 20 failures include two baseline reversals. Nine of 18 others now
// return $80. Support saves $9 and adds $40. This hits $599 exactly.
const uneven={...p,price:10,orders:100,regional:100,discount:0,share:100,tax:0,
    returns:10,refundValue:20,support:1,cash:599,time:0,onlineShare:50,joinFailure:40,joinReturns:50,joinSupport:2};
const mixedRisk=failedJoins(uneven),mixedOrder=mixedRisk.offers.at(-1);
assert.equal(mixedRisk.extraReturns,9);
assert.equal(mixedRisk.totalReturns,19);
assert.equal(mixedOrder.extraRefund,80);
assert.equal(mixedOrder.change,-111);
assert.equal(mixedOrder.breakEven,100);
assert.equal(mixedOrder.surplus,0);
// Exact parity in the ordinary budget must not appear to improve merely
// by showing the failed-join panel with no extra costs.
const exactOrder={...uneven,price:9.04,cash:904,support:0,returns:0,refundValue:0,joinReturns:0,joinSupport:0};
assert.equal(base(exactOrder).breakEven,100);
assert.equal(base(exactOrder).surplus,0);
assert.equal(failedJoins(exactOrder).offers.at(-1).extraOrders,0);
assert.equal(base({...exactOrder,cash:904.01}).breakEven,101);
const allAffected={...uneven,onlineShare:100,joinFailure:100,joinReturns:100};
for(const scenario of [allAffected,{...allAffected,returns:100,refundValue:100}]){
    const risk=failedJoins(scenario);
    assert.equal(risk.remainingOwners,0);
    assert.equal(risk.totalReturns,100);
    assert.equal(risk.extraSupport,200);
    for(const row of risk.offers){
        close(row.extraRefund+base({...scenario,price:row.price}).refund,row.price*100);
        assert.equal(row.contribution,-2);
        assert.equal(row.breakEven,null);
        assert.equal(row.cashBreakEven,null);
        assert.equal(row.restoreOrders,null);
    }
}
assert.equal(failedJoins({...allAffected,joinSupport:0}).offers[0].breakEven,null);
const noSales=failedJoins({...networkRisk,orders:0});
assert.equal(noSales.extraReturns,0);
assert.equal(noSales.extraSupport,0);
assert.equal(noSales.offers[0].breakEven,30447);
for(const field of ['onlineShare','joinFailure','joinReturns','joinSupport','pairedFailures','friendReturns'])
    for(const bad of ['10',NaN,-1,field==='joinSupport'?1001:101])
        assert.throws(()=>failedJoins({...p,[field]:bad}),/failed join/);
console.log('Passed first-join cost, incremental refunds, pricing and break-even thresholds.');
// One-sided pairs share no order with another pair. Up to 92 of the 138
// directly returned orders could have a returned friend, or none at all.
const withFriends={...networkRisk,pairedFailures:50,friendReturns:40};
const pairs=failedJoins(withFriends);
assert.equal(pairs.exposedFriends,250);
assert.equal(pairs.friendKept,230);
assert.equal(pairs.directReturns,138);
assert.equal(pairs.extraFriendReturns,92);
assert.equal(pairs.bothMin,0);
assert.equal(pairs.bothMax,92);
assert.equal(pairs.extraReturns,230);
assert.equal(pairs.totalReturns,1030);
close(pairs.totalReturnPercent,10.3);
assert.equal(pairs.ordinarySupportSaved,92);
assert.equal(pairs.extraSupport,affected.extraSupport);
for(const [price,friendEffect,margin,target,restore] of [[9.99,-365.6835136,3.4154142576,30773,707],
    [12.99,-486.5494336,4.5938569776,22879,592],[14.99,-567.1267136,5.3794854576,19538,543]]){
    const row=pairs.offers.find(v=>v.price===price);
    const directOnly=affected.offers.find(v=>v.price===price);
    close(row.friendChange,friendEffect);
    close(row.friendChangePerOrder*p.orders,friendEffect);
    close(row.directChange,directOnly.change);
    close(row.directChange+row.friendChange,row.change);
    close(row.baselineContribution+row.directChangePerOrder+row.friendChangePerOrder,row.contribution);
    close(row.change,-row.lostReceipts+pairs.ordinarySupportSaved-pairs.extraSupport);
    close(row.change,directOnly.change+friendEffect);
    close(row.contribution,margin);
    assert.equal(row.breakEven,target);
    assert.equal(row.restoreOrders,restore);
}
assert.deepEqual(paidRows(withFriends,cohort),paidRows(p,cohort));
assert.deepEqual(base(withFriends),base(p));
assert.deepEqual(failedJoins({...withFriends,friendReturns:0}).offers,affected.offers);
assert.deepEqual(failedJoins({...withFriends,pairedFailures:0}),affected);
const friendOnly=failedJoins({...withFriends,joinReturns:0});
assert.equal(friendOnly.extraFriendReturns,92);
assert.equal(friendOnly.bothMax,0);
// Mixed prices. New friends return 4.5 copies worth $40 at the retained
// price mix, independent of the 9 direct returns and $40 in failed help.
const mixedFriends=failedJoins({...uneven,pairedFailures:50,friendReturns:50});
close(mixedFriends.totalReturns,23.5);
close(mixedFriends.offers.at(-1).extraRefund,120);
close(mixedFriends.offers.at(-1).friendChange,-35.5);
// The direct pool may consume more than half of online orders. Never
// expose a failed order as a second friend, even if both controls say 100%.
const joined={...allAffected,pairedFailures:100,friendReturns:100};
const bound=failedJoins({...joined,joinFailure:80,returns:0,refundValue:0});
assert.equal(bound.requestedFriends,80);
assert.equal(bound.exposedFriends,20);
assert.equal(bound.friendsCapped,1);
assert.equal(bound.bothMin,20);
assert.equal(bound.bothMax,20);
assert.equal(bound.totalReturns,100);
assert.equal(failedJoins(joined).exposedFriends,0);
const maxPairs=failedJoins({...joined,joinFailure:50,joinSupport:0});
assert.equal(maxPairs.exposedFriends,50);
assert.equal(maxPairs.friendsCapped,0);
assert.equal(maxPairs.bothMin,40);
assert.equal(maxPairs.bothMax,45);
assert.equal(maxPairs.offers[0].breakEven,null);
for(const joinFailure of [0,20,50,57.7,80,100])for(const returns of [0,8,100])
    for(const friendReturns of [0,40,100])for(const pairedFailures of [0,50,100]){
        const r=failedJoins({...networkRisk,joinFailure,returns,friendReturns,pairedFailures});
        assert.ok(r.exposedFriends<=Math.min(r.affected,r.successful)+1e-8);
        assert.ok(r.bothMin>=0 && r.bothMin<=r.bothMax && r.bothMax<=r.exposedFriends+1e-8);
        assert.ok(r.totalReturns<=p.orders && r.remainingOwners>=0);
        close(r.extraReturns,r.directReturns+r.extraFriendReturns);
        close(r.remainingOwners+r.totalReturns,p.orders);
        close(r.extraSupport,r.affected*networkRisk.joinSupport);
    }
console.log('Passed paired refunds, dual failures, exposure caps and overlapping-return bounds.');
const study=paidStudy(p,cohort);
const [first,second]=study.arms;
assert.equal(paidStudy(p).decision,'empty');
const hurdles=paidStudy(p,{reach:25000});
assert.equal(hurdles.decision,'empty');
assert.equal(hurdles.arms[0].minimumRate,null);
assert.equal(hurdles.arms[0].outsideMinimum,3741);
assert.equal(hurdles.arms[1].outsideMinimum,0);
close(hurdles.arms[1].minimumRate,21602/25000);
assert.equal(hurdles.arms[1].outsideGoalMinimum,17154);
assert.equal(paidStudy(p,{reach:0}).arms[0].outsideMinimum,28741);
assert.equal(paidStudy({...p,share:0},{reach:25000}).arms[0].outsideMinimum,null);
assert.equal(paidStudy(p,{...cohort,eligible0:null}).decision,'incomplete');
assert.equal(paidStudy(p,group).decision,'descriptive');
assert.equal(study.decision,'challenger');
assert.equal(study.stage,null);
// The independent reviews used synthetic discounts. Do not assume their
// cause or deduct them again. Reconcile kept and reversed buyers separately.
const unchecked={...group,comparable:true};
for(const i of [0,1]){
    const partial={...unchecked,['reviewUSD'+i]:true};
    assert.equal(paidStudy(p,partial).decision,'descriptive');
    assert.equal(paidStudy(p,partial).ready,false);
    assert.equal(paidRows(p,partial).find(r=>r[1]==='comparable')[2],0);
    assert.equal(paidStudy(p,{...partial,['reviewUSD'+(1-i)]:'true'}).decision,'descriptive');
}
assert.equal(paidStudy(p,unchecked).decision,'descriptive');
for(const [arm,listTotal,grossVsList,keptVsList,reversedVsList,keptReceipts] of [
    [first,2197.8,-247.8,-228,-19.8,1770],[second,4676.4,-496.4,-481.5,-14.9,4065]
]){
    for(const [key,value] of Object.entries({listTotal,grossVsList,keptVsList,reversedVsList,keptReceipts,
        receiptsPerEligible:keptReceipts/1000,reviewedGap:1})){
        assert.equal(arm[key],value);
        assert.equal(paidRows(p,cohort).find(r=>r[0]==='$'+arm.price+' calculation' && r[1]===key)[2],value);
    }
}
assert.equal(paidStudy(p,{...cohort,eligible1:5000}).arms[1].receiptsPerEligible,.813);
assert.equal(paidStudy(p,unchecked).arms[0].net,first.net);
assert.equal(paidRows(p,unchecked).find(r=>r[1]==='reviewedGap')[2],0);
const exactList={...unchecked,gross0:2197.80,returned0:199.80,gross1:4676.40,returned1:129.90};
assert.equal(paidStudy(p,exactList).ready,true);
assert.equal(paidStudy(p,exactList).arms[0].reviewedGap,undefined);
assert.equal(paidStudy(p,{...exactList,gross0:2197.79}).decision,'descriptive');
assert.equal(paidStudy(p,{...exactList,gross0:2197.79,returned0:199.79}).arms[0].reversedVsList,-.01);
console.log('Passed signed checkout gaps, discounted receipts and per-eligible reconciliation.');
// Entering 46,800 cents as $46,800 used to reverse the recommended retest.
const forty={...cohort,bought1:40,reversed1:0,gross1:468,returned1:0};
assert.equal(paidStudy(p,forty).decision,'baseline');
const cents={...forty,gross1:46800,reviewUSD1:false};
assert.equal(paidStudy(p,cents).decision,'invalid');
assert.equal(paidStudy(p,cents).arms[1].keptOverList,46280.40);
assert.equal(paidStudy(p,{...cents,reviewUSD0:true}).decision,'invalid');
assert.equal(paidStudy(p,{...cents,reviewUSD1:1}).decision,'invalid');
assert.throws(()=>paidRows(p,cents),/Reconcile/);
// A $9.99 average across all orders can conceal an error in either subset.
const atList={...forty,bought0:3,reversed0:1,gross0:29.97,returned0:9.99};
assert.equal(paidStudy(p,atList).arms[0].state,'complete');
for(const [returned0,key] of [[9.98,'keptOverList'],[10,'reversedOverList']]){
    const over={...atList,returned0,reviewUSD0:false};
    const flagged=paidStudy(p,over).arms[0];
    assert.equal(flagged.state,'invalid');
    assert.equal(flagged[key],.01);
    assert.equal(flagged.grossVsList,0);
    assert.equal(flagged.keptVsList,-flagged.reversedVsList);
    assert.equal(paidStudy(p,{...over,reviewUSD0:true}).arms[0].state,'complete');
}
// Real regional prices can exceed the US reference. Acknowledgment should
// keep actual dollars intact and never bypass other reconciliation rules.
const regional={...forty,gross1:540,reviewUSD1:true};
const confirmed=paidStudy(p,regional);
assert.equal(confirmed.decision,'baseline');
close(confirmed.arms[1].net,540*.92*.7-40*.4);
assert.equal(confirmed.arms[1].reviewedUSD,1);
assert.equal(paidStudy(p,{...regional,unknown1:961}).decision,'invalid');
assert.equal(paidStudy(p,{...regional,returned1:1}).decision,'invalid');
assert.equal(paidStudy(p,{...regional,comparable:false}).decision,'descriptive');
assert.equal(paidStudy(p,{...regional,reversed1:40,returned1:540}).decision,'insufficient');
assert.ok(!paidRows(p,forty).some(r=>r[1]==='reviewedUSD'));
assert.equal(paidRows(p,regional).find(r=>r[1]==='keptOverList')[2],20.4);
// Reviewer checks. Start from the same base assumptions, stress the mix
// and the discount independently. Keep full precision through ceiling.
for(const [regional,discount,values] of [
    [80,15,[[3.656835136,20537,28741],[4.865494336,15436,21602]]],
    [70,25,[[2.73940948,27415,38366],[3.67256548,20449,28618]]],
    [80,30,[[2.946570112,25488,35669],[3.941936512,19052,26663]]]
]){
    const arms=paidStudy({...p,regional,discount}).arms;
    values.forEach(([margin,cash,full],i)=>{
        close(arms[i].margin,margin);
        assert.equal(arms[i].cashBreakEven,cash);
        assert.equal(arms[i].breakEven,full);
    });
}
close(first.margin,9.99*.4028864-.368);
close(second.margin,12.99*.4028864-.368);
close(first.margin/.92,3.9748208);
close(second.margin/.92,5.2885808);
close(1-study.parity,.2484144706647953);
const tranche={...cohort,nextCash:4000,handling:.4,extra0:1000,extra1:1000};
const withSpend=paidStudy(p,tranche);
assert.deepEqual(withSpend.arms,study.arms);
assert.equal(withSpend.decision,study.decision);
const [cheap,high]=withSpend.stage.offers;
close(withSpend.stage.costPerOrder,.032);
close(cheap.margin,3.624835136);
close(high.margin,4.833494336);
assert.equal(cheap.threshold,1104);
assert.equal(high.threshold,828);
assert.equal(cheap.gap,104);
assert.equal(high.gap,0);
close(cheap.result,-375.164864);
close(high.result,833.494336);
for(const offer of [cheap,high]){
    assert.ok(offer.margin*offer.threshold>=4000);
    assert.ok(offer.margin*(offer.threshold-1)<4000);
}
const costsIgnored=paidStudy({...p,cash:0,time:0,orders:0,wishlists:0},tranche);
assert.deepEqual(costsIgnored.stage,withSpend.stage);
const noFee=paidStudy(p,{nextCash:4000}).stage;
assert.equal(noFee.offers[0].threshold,1094);
assert.equal(noFee.offers[1].threshold,823);
assert.equal(noFee.offers[1].result,null);
assert.equal(paidStudy(p,{handling:1,extra1:500}).stage.offers[1].threshold,null);
assert.equal(paidStudy(p,{handling:1,extra1:500}).stage.offers[1].result,null);
assert.equal(paidStudy(p,{nextCash:0,extra0:0}).stage.offers[0].threshold,0);
assert.equal(paidStudy(p,{nextCash:0,extra0:0}).stage.offers[0].result,0);
assert.equal(paidStudy({...p,returns:0},tranche).stage.costPerOrder,0);
const unmatched={...p,returns:10,refundValue:18};
const separate=paidStudy(unmatched,tranche);
close(separate.stage.offers[0].margin,separate.arms[0].margin-.04);
assert.equal(paidStudy(p,{...tranche,handling:100}).stage.offers[0].threshold,null);
for(const patch of [{nextCash:-1},{handling:1.005},{handling:Infinity},{extra0:1.5},{extra1:-1}]){
    assert.equal(paidStudy(p,patch).decision,'invalid');
    assert.throws(()=>paidRows(p,patch),/nonnegative/);
}
const stageCsv=paidRows(p,tranche);
assert.equal(stageCsv.find(r=>r[1]==='fixedCash')[2],4000);
assert.equal(stageCsv.find(r=>r[1]==='handlingPerReversal')[2],.4);
assert.equal(stageCsv.find(r=>r[1]==='incrementalBreakEven')[2],1104);
assert.equal(stageCsv.find(r=>r[1]==='missingGrossOrders')[2],104);
assert.equal(paidRows(p,{handling:.4}).find(r=>r[1]==='incrementalBreakEven')[2],'');
assert.equal(paidRows(p,{nextCash:4000,handling:100}).find(r=>r[1]==='incrementalBreakEven')[2],'Unreachable');
assert.ok(!paidRows(p,cohort).some(r=>r[1]==='fixedCash'));
close(study.parity,3.656835136/4.865494336);
assert.equal(first.breakEven,28741);
assert.equal(second.breakEven,21602);
assert.equal(first.kept,200);
close(first.orderRate,.22);
close(first.keptRate,.20);
close(first.net,(1950-180)*.92*.70-200*.4);
close(first.confirmed,first.net/1000);
close(first.perKept,first.net/200);
assert.equal(first.outside,Math.ceil((105100-first.net)/3.656835136));
close(first.floor,first.low*first.perKept);
close(first.surplusHigh,25000*first.ceiling-105100);
assert.equal(first.shortfallHigh,Math.ceil(-first.surplusLow/3.656835136));
assert.ok(first.shortfallHigh>first.shortfallLow);
assert.equal(paidStudy(p,{...cohort,reach:null}).arms[0].surplusHigh,undefined);
assert.equal(paidStudy(p,{...cohort,reach:0}).arms[0].shortfallLow,28741);
assert.equal(paidStudy(p,{...cohort,reach:1e7}).arms[0].shortfallHigh,0);
assert.equal(paidStudy({...p,orders:0,wishlists:0,conversion:0},cohort).arms[0].net,first.net);
assert.equal(paidStudy({...p,discount:100,returns:90,refundValue:99},cohort).arms[0].outside,null);
assert.equal(paidStudy({...p,discount:100,returns:90,refundValue:99},cohort).arms[0].net,first.net);
assert.equal(paidStudy({...p,cash:0,time:0},cohort).arms[0].outside,0);
assert.equal(paidStudy(p,{...cohort,eligible1:5000}).decision,'baseline');
assert.equal(paidStudy(p,{...cohort,comparable:'false'}).decision,'descriptive');
assert.equal(paidRows(p,{...cohort,eligible1:null}).find(row=>row[1]==='comparable')[2],0);
assert.equal(paidStudy(p,{...cohort,eligible1:2200}).decision,'overlap');
assert.equal(paidStudy(p,{...cohort,unknown0:420}).decision,'overlap');
assert.equal(paidStudy(p,{...cohort,unknown0:780}).arms[0].high,score(980,1000)[1]);
assert.equal(paidStudy(p,{...cohort,unknown0:0}).arms[0].low,first.low);
assert.equal(score(0,1)[0],0);
assert.equal(score(1,1)[1],1);
close(score(0,1)[1],2.2414027276**2/(1+2.2414027276**2));
const emptySales=paidStudy(p,{...cohort,bought0:0,gross0:0,reversed0:0,returned0:0});
assert.equal(emptySales.decision,'insufficient');
assert.equal(emptySales.arms[0].net,0);
assert.equal(emptySales.arms[0].perKept,null);
assert.equal(emptySales.arms[0].floor,undefined);
assert.equal(emptySales.arms[0].outside,28741);
assert.equal(paidStudy(p,{...cohort,reversed0:220,returned0:1950}).decision,'insufficient');
const loss=paidStudy({...p,support:20},cohort);
assert.equal(loss.decision,'insufficient');
assert.ok(loss.arms[0].floor<loss.arms[0].ceiling && loss.arms[0].ceiling<0);
for(const patch of [{eligible0:0},{unknown0:781},{bought0:1},{gross0:180},{returned0:0},
    {reversed0:0},{reversed0:220},{eligible1:0.5},{unknown1:-1},{gross0:NaN},{returned0:.001}]){
    assert.equal(paidStudy(p,{...cohort,...patch}).decision,'invalid');
    assert.throws(()=>paidRows(p,{...cohort,...patch}),/Reconcile/);
}
const paidCsv=paidRows(p,cohort);
assert.equal(paidCsv.find(r=>r[1]==='status')[2],'challenger');
assert.equal(paidCsv.find(r=>r[1]==='net')[2],first.net);
assert.ok(!paidCsv.some(r=>['wishlists','orders','conversion','join'].includes(r[1])));
assert.equal(paidRows(p,{}).find(r=>r[1]==='bought')[2],'');
const b = base(p);
close(b.gross, 101932);
close(b.gross, b.receipts+b.store+b.refund+b.tax);
close(b.contribution, 5.671267136);
close(b.surplus, -48387.32864);
assert.equal(b.cashBreakEven,13243);
assert.equal(b.breakEven,18533);
assert.equal(b.goal,36165);
assert.equal(b.wishes,1200);
// The nearest whole orders either side of each threshold must change sign.
for(const [price,expected] of [[7.99,36864],[9.99,28741],[12.99,21602],[14.99,18533]]){
    assert.equal(base({...p,price}).breakEven,expected);
    assert.ok(base({...p,price,orders:expected}).surplus>=0);
    assert.ok(base({...p,price,orders:expected-1}).surplus<0);
}
assert.equal(base({...p,returns:100}).breakEven,null);
assert.equal(base({...p,share:0}).goal,null);
assert.equal(base({...p,orders:0}).wishes,0);
const addon=pack(p);
assert.equal(addon.orders,460);
assert.equal(addon.breakEven,738);
close(addon.surplus,-676.539424);
// A US $4.99 pack contributes $2.4423056 at the illustrative mix.
// Rounding that to $2.44 first changes the 25% funding decision.
close(addon.per,2.4423056);
close(addon.breakEvenEquivalent,737.0085054057117);
close(addon.fundingEquivalent,921.2606317571397);
assert.equal(addon.breakEvenOwners,14760);
assert.equal(addon.reserve,450);
assert.equal(addon.fundingTarget,2250);
assert.equal(addon.requiredOrders,922);
assert.equal(Math.ceil(addon.fundingTarget/+addon.per.toFixed(2)),923);
assert.equal(addon.requiredOwners,18440);
close(addon.fundingGap,1126.539424);
close(addon.afterReserve,-1126.539424);
close(addon.baseAlone,b.surplus);
close(addon.combined,-49063.868064);
close(addon.combinedAfterReserve,-49513.868064);
const actualPack=orders=>pack({...p,orders,returns:0,attach:100});
close(actualPack(921).afterReserve,-.6365424);
close(actualPack(922).afterReserve,1.8057632);
assert.equal(actualPack(922).fundingGap,0);
assert.ok(pack({...p,attach:10}).afterReserve<0);
assert.ok(pack({...p,attach:10.1}).afterReserve>0);
assert.ok(pack({...p,attach:10.1}).combinedAfterReserve<0);
close(pack({...p,join:100,year:900}).combined,addon.combined);
const noBuyers=pack({...p,attach:0});
assert.equal(noBuyers.requiredOwners,null);
assert.equal(noBuyers.requiredOrders,922);
assert.equal(noBuyers.fundingGap,2250);
assert.equal(pack({...p,returns:100}).orders,0);
assert.equal(pack({...p,orders:0}).requiredOwners,18440);
for(const patch of [{packDiscount:100},{packReturns:100},{tax:100},{share:0},{regional:0}]){
    const unavailable=pack({...p,...patch});
    assert.equal(unavailable.fundingEquivalent,null);
    assert.equal(unavailable.requiredOwners,null);
    assert.equal(unavailable.requiredOrders,null);
    assert.equal(unavailable.fundingGap,2250);
}
const freePack=pack({...p,attach:0,packCost:0});
assert.equal(freePack.requiredOwners,0);
assert.equal(freePack.requiredOrders,0);
assert.equal(freePack.fundingGap,0);
assert.equal(pack({...p,regional:100,tax:0,share:100,packReturns:0,packPrice:.29,packCost:116}).requiredOrders,500);
assert.equal(pack({...p,orders:0}).orders,0);
assert.equal(pack({...p,packReturns:100}).breakEven,null);
close(base({...p,attach:99,join:99}).surplus,b.surplus);

// A reversed order can cost more than average. Only the unit rate changes
// ownership and support. Sales-value reversals change the checkout split.
const many={...p,orders:19000};
const fullPrice={...many,refundValue:100*(many.returns/100)*many.price/b.paid};
const stressed=base(fullPrice);
close(base(many).surplus,2654.075584);
close(fullPrice.refundValue,11.76470588235294);
close(stressed.reversedOrders,1520);
close(stressed.refund,1520*14.99);
close(stressed.surplus,-2041.416);
close(stressed.gross,stressed.tax+stressed.store+stressed.refund+stressed.receipts);
close(stressed.owners,base(many).owners);
close(pack(fullPrice).orders,pack(many).orders);
close(club(fullPrice).starts,club(many).starts);
close(base({...p,returns:12}).refund,b.gross*.12);
// If a full reversal happened on every paid order there are no receipts,
// regardless of regional mix. Unlinking the two rates must not create sales.
close(base({...p,returns:0,refundValue:0}).refund,0);
const allReversed={...p,orders:20000,returns:100,refundValue:100};
assert.equal(base(allReversed).breakEven,null);
assert.equal(base(allReversed).receipts,0);
assert.equal(base(allReversed).surplus,-105100);
for(const offer of paidStudy(allReversed,{nextCash:4000,extra0:1000,extra1:1000}).stage.offers){
    assert.equal(offer.threshold,null);
    assert.equal(offer.gap,null);
    assert.equal(offer.result,-4000);
}
for(const [returns,refundValue] of [[100,8],[100,0],[0,8],[0,100],[8,0],[8,100]]){
    const bad={...p,orders:20000,returns,refundValue};
    assert.throws(()=>base(bad),/full reversals/);
    assert.throws(()=>paidStudy(bad,tranche),/full reversals/);
    assert.throws(()=>csvRows(bad),/full reversals/);
    assert.throws(()=>paidRows(bad,tranche),/full reversals/);
}
assert.ok(base({...fullPrice,orders:stressed.breakEven}).surplus>=0);
assert.ok(base({...fullPrice,orders:stressed.breakEven-1}).surplus<0);

// Exercise cohort edges with $1 monthly and $12 annual after all fees.
const direct={...p,setup:0,fixed:0,service:0,regional:100,tax:0,loss:0,share:100,
    month:1,year:12,annual:100,renew:0};
const annual=club(direct,12);
close(annual.ledger[0].billed,12);
close(annual.ledger[0].earned,1);
close(annual.ledger[11].deferred,66);
close(annual.ledger[12].active,11);
close(annual.ledger[23].active,0);
close(annual.ledger[23].deferred,0);
close(annual.billed,144);
close(annual.earned,144);
const renewed=club({...direct,renew:100},12);
close(renewed.billed,288);
close(renewed.earned,222);
close(renewed.ledger[23].deferred,66);
close(club({...direct,annual:0,churn:0},12).earned,222);
close(club({...direct,annual:0,churn:100},12).earned,12);
const c=club(p);
assert.equal(c.starts,184);
close(c.earned,2588.9205902966783);
close(c.billed,c.earned+c.ledger[23].deferred);
close(c.y1+c.y2,c.surplus);
close(c.surplus,-48750.68427540215);
assert.equal(clubBreakEven(p),4172);
assert.equal(clubBreakEven({...p,loss:100}),null);
assert.ok(club(p,4171).surplus<0 && club(p,4172).surplus>=0);
assert.equal(club({...p,orders:0}).surplus,-51000);

// Every active annual renewal is honored. With one new annual subscriber
// each month and 100% renewal, the last 11 months serve 11+10+...+1 people.
const renewedTerms=windDown({...direct,renew:100},renewed);
assert.equal(renewedTerms.ledger.length,11);
for(const [i,row] of renewedTerms.ledger.entries()){
    assert.equal(row.m,25+i);
    close(row.active,11-i);
    close(row.billed,0);
    close(row.earned,row.active);
    close(row.deferred,(11-i)*(10-i)/2);
}
close(renewedTerms.remainingEarned,66);
close(renewedTerms.totalEarned,renewed.billed);
for(const ended of [{...p,annual:0},{...p,renew:0},{...p,orders:0},{...p,join:0}]){
    const left=windDown(ended);
    assert.equal(left.ledger.length,0);
    assert.equal(left.lastMonth,24);
    close(left.remainingCost,0);
    close(left.surplus,club(ended).surplus);
    if(ended.annual===0||ended.renew===0)assert.equal(windDownBreakEven(ended),clubBreakEven(ended));
}
const w=windDown(p,c);
assert.equal(w.lastMonth,35);
close(w.memberMonths,5.5*c.starts*.25*.55);
close(w.remainingEarned,c.ledger[23].deferred);
close(w.totalEarned,c.billed);
close(w.fixedCost,16500);
close(w.variableCost,25.047);
close(w.surplus,-65105.5240900488);
const fullAt=n=>windDown(p,club(p,n)).surplus;
close(fullAt(4172),-13207.861433063);
close(fullAt(5186),-12.2170162667);
close(fullAt(5187),.79643976562);
assert.equal(windDownBreakEven(p),5187);
assert.equal(ownersNeeded(5187,2),259350);
assert.equal(ownersNeeded(5187,0),null);
assert.equal(ownersNeeded(0,0),0);
assert.equal(windDownBreakEven({...p,loss:100}),null);
assert.equal(windDownBreakEven({...p,service:1000}),null);
assert.equal(windDown({...p,loss:100}).fixedCost,16500);

// Cost contingency applies to every service month, including the prepaid
// tail. Check the first whole start that actually funds each scenario.
const funding=archiveFunding(p);
assert.equal(funding.noRenewals.termEnd,23);
assert.equal(funding.noRenewals.termStarts,15771);
close(funding.noRenewals.termResult,-61153.0952096);
assert.equal(funding.selected.termEnd,35);
assert.equal(funding.selected.termStarts,6741);
for(const [annual,churn,renew,end] of [[100,0,0,23],[100,100,.1,35],[0,100,55,12],
        [0,99.9,55,24],[1,99.8,0,24],[1,100,1,35],[50,100,0,23]]){
    const q={...p,annual,churn,renew};
    const scenario=archiveFunding(q).selected;
    assert.equal(scenario.termEnd,end);
    const actual=windDown(q,club(q,1));
    const margin=actual.totalEarned-1.25*(actual.totalCost-q.setup-q.fixed*actual.lastMonth);
    const fixed=1.25*(q.setup+end*q.fixed);
    assert.ok(scenario.termStarts*margin>=fixed && (scenario.termStarts-1)*margin<fixed);
    close(scenario.termResult,margin*scenario.starts-fixed);
}
assert.equal(archiveFunding({...p,join:0}).noRenewals.termResult,null);
assert.equal(archiveFunding({...p,loss:100}).selected.termStarts,null);
// Keep the billing cutoff, enrollment and 35 months of fixed expenses
// identical before attributing any difference to renewal rates.
for(const [r,monthly,annual,by24,deferred,members,due,extra,full,starts,cash] of [
    [funding.selected,90,55,-61585.58549183,170.20718535,139.15,20656.30875,0,-82071.68705647,6741,22870],
    [funding.halfRenewals,45,27.5,-62806.19081353,85.10359268,69.575,20640.654375,0,-83361.74159585,15322,23244],
    [funding.noRenewals,0,0,-63028.0952096,0,0,0,20625,-83653.0952096,21506,23408]
]){
    close(100-r.churn,monthly);
    close(r.renew,annual);
    close(r.afterReserve24,by24);
    close(r.deferred24,deferred);
    close(r.memberMonthsDue,members);
    close(r.deliveryDue,due);
    close(r.extraOverhead,extra);
    close(r.commonAfterReserve,full);
    assert.equal(r.commonStarts,starts);
    assert.equal(r.commonOwners,starts*50);
    assert.equal(Math.ceil(r.commonTargetOpeningCash),cash);
    assert.equal(r.commonTargetPeakMonth,2);
}
close(funding.selected.commonAfterReserve-funding.noRenewals.commonAfterReserve,1581.40815313);
assert.ok(funding.selected.afterReserve<funding.noRenewals.afterReserve);
assert.equal(funding.noRenewals.commonPeakMonth,35);
assert.equal(funding.noRenewals.peakMonth,24);
// Rebuild common-window costs and delayed payouts from active members,
// independent of the planner's fixed-cost top-up and target arithmetic.
function auditWindow(opts,n){
    const billed=club(opts,n),months=[...billed.ledger,...windDown(opts,billed).ledger];
    let due=0,received=0,peak=0;
    for(let i=0;i<35;i++){
        due+=1.25*((i===0?opts.setup:0)+opts.fixed+(months[i]?.active??0)*opts.service);
        peak=Math.max(peak,due-received);
        received+=billed.ledger[i-opts.lag]?.billed??0;
    }
    return {peak,result:billed.billed-due,outstanding:billed.billed-received};
}
for(const opts of [p,{...p,lag:12},{...p,annual:0},{...p,renew:0},{...p,clubOwners:0},
    {...p,annual:100,renew:100,lag:0},{...p,loss:100},{...p,service:10},{...p,join:0},
    {...p,clubOwners:337050,fixed:0,lag:12}]){
    for(const r of Object.values(archiveFunding(opts))){
        const variant={...opts,churn:r.churn,renew:r.renew};
        const check=auditWindow(variant,r.starts);
        close(r.earned24+r.deferred24,r.netBillings);
        close(r.earned24-r.costWithReserve24,r.afterReserve24);
        close(r.afterReserve24+r.deferred24-r.deliveryDue,r.afterReserve);
        close(r.afterReserve-r.extraOverhead,r.commonAfterReserve);
        close(r.commonAfterReserve,check.result);
        close(r.commonOpeningCash,check.peak);
        close(r.commonUncollected,check.outstanding);
        if(r.commonStarts===null){
            assert.equal(r.commonOwners,null);
            assert.equal(r.commonTargetOpeningCash,null);
        }else{
            const funded=auditWindow(variant,r.commonStarts);
            close(r.commonTargetOpeningCash,funded.peak);
            assert.ok(funded.result>=-1e-7);
            assert.ok(auditWindow(variant,r.commonStarts-1).result<0);
        }
    }
}
const allCancel=archiveFunding({...p,churn:100,renew:0});
assert.deepEqual(allCancel.selected,allCancel.noRenewals);
assert.deepEqual(allCancel.halfRenewals,allCancel.noRenewals);
assert.equal(archiveFunding({...p,join:0}).halfRenewals.commonOwners,null);
console.log('Passed equal periods, partial retention, remaining service and common cash targets.');
for(const [row,opts,starts,after] of [
    [funding.selected,p,6741,-82071.68705647349],
    [funding.noRenewals,{...p,churn:100,renew:0},16249,-63028.0952096]
]){
    assert.equal(row.requiredStarts,starts);
    assert.equal(row.requiredOwners,starts*50);
    close(row.afterReserve,after);
    close(row.reserve,row.totalCost*.25);
    const result=n=>{
        const paid=club(opts,n);
        return paid.billed-1.25*windDown(opts,paid).totalCost;
    };
    assert.ok(result(starts-1)<0 && result(starts)>=0);
    assert.ok(result(Math.ceil(windDownBreakEven(opts)*1.25))<0);
}
// Cancelled annual terms retain twelve paid months. A renewal doubles
// the member service cost without duplicating setup or deferred receipts.
const annualOnly=archiveFunding({...direct,orders:12,returns:0,join:100,renew:100,service:.5,setup:30});
for(const [row,terms,month,starts] of [[annualOnly.selected,2,35,5],[annualOnly.noRenewals,1,24,9]]){
    assert.equal(row.lastMonth,month);
    close(row.netBillings,144*terms);
    close(row.totalCost,72*terms+30);
    close(row.afterReserve,144*terms-1.25*(72*terms+30));
    assert.equal(row.requiredStarts,starts);
}
const thin={...direct,annual:0,churn:100,service:.85,setup:1};
assert.ok(windDownBreakEven(thin)>0);
assert.equal(archiveFunding(thin).selected.requiredStarts,null);
// $0.05 per service month exactly covers $0.04 plus the 25% reserve.
// Summing monthly and annual terms used to suggest a finite audience.
const parity={...direct,annual:25,renew:55,month:.05,year:.60,service:.04,setup:1};
assert.equal(archiveFunding(parity).selected.requiredStarts,null);
assert.equal(archiveFunding(parity).noRenewals.requiredStarts,null);
assert.equal(windDownBreakEven({...parity,service:.05}),null);
assert.equal(clubBreakEven({...parity,service:.05}),null);
const exact={...direct,annual:0,churn:100,month:.15,service:.04,setup:8};
assert.equal(archiveFunding(exact).selected.requiredStarts,100);
assert.equal(archiveFunding({...p,loss:100}).noRenewals.requiredStarts,null);
const noJoin=archiveFunding({...p,join:0}).selected;
assert.equal(noJoin.requiredStarts,6741);
assert.equal(noJoin.requiredOwners,null);
assert.equal(noJoin.lastMonth,24);

// Full-term coverage alone cannot pay for the first two months. The first
// receipt under a one-month delay follows both months' cash obligations.
close(funding.selected.joinPercentNeeded,100*6741/9200);
close(funding.noRenewals.joinPercentNeeded,100*16249/9200);
close(funding.noRenewals.targetOpeningCash,23185.5046875);
const enough={...p,clubOwners:337050};
const thresholdCash=archiveFunding(enough).selected;
assert.equal(thresholdCash.starts,6741);
assert.equal(thresholdCash.joinPercentNeeded,2);
close(thresholdCash.afterReserve,8.8725669137);
assert.equal(thresholdCash.peakMonth,2);
assert.equal(thresholdCash.targetPeakMonth,2);
close(thresholdCash.openingCash,22869.70171875);
close(thresholdCash.targetOpeningCash,thresholdCash.openingCash);
assert.equal(thresholdCash.ledger[0].received,0);
close(thresholdCash.ledger[1].received,club(enough).ledger[0].billed);
close(thresholdCash.openingCash,thresholdCash.ledger[0].cashDue+thresholdCash.ledger[1].cashDue);
close(archiveFunding({...enough,lag:0}).selected.openingCash,20751.39375);
close(archiveFunding({...enough,lag:2}).selected.openingCash,25096.392328125);
// Never double-refund the manual count or let it alter the base, DLC or
// separate paid-evidence exporter. An explicit zero is not a blank input.
assert.equal(club({...enough,returns:100}).starts,6741);
assert.equal(club({...p,returns:100}).starts,0);
assert.equal(club({...p,clubOwners:0}).starts,0);
assert.equal(archiveFunding({...p,clubOwners:0}).selected.joinPercentNeeded,null);
assert.deepEqual(base(enough),base(p));
assert.deepEqual(pack(enough),pack(p));
assert.deepEqual(paidRows(enough,group),paidRows(p,group));
for(const bad of [-1,'3',1.2,NaN,Infinity]){
    assert.throws(()=>archiveFunding({...p,clubOwners:bad}),/eligible paid owners/);
    assert.throws(()=>archiveFunding({...p,lag:bad}),/payout lag/);
}
assert.throws(()=>archiveFunding({...p,lag:13}),/payout lag/);
// Stress both payout edges, the 11-month service tail, complete collection
// loss and a final-month payment whose proceeds arrive after shutdown.
for(const lag of [0,1,12])for(const opts of [p,enough,{...p,loss:100},
        {...direct,clubOwners:12,join:100,renew:100,service:.5,setup:30},
        {...direct,clubOwners:12,join:100,annual:0,churn:0,fixed:1}]){
    for(const row of Object.values(archiveFunding({...opts,lag}))){
        close(row.ledger.reduce((sum,r)=>sum+r.received,0)+row.uncollected,row.netBillings);
        close(row.ledger.at(-1).balance+row.uncollected,row.afterReserve);
        close(row.ledger.reduce((sum,r)=>sum+r.cashDue,0),row.totalCost*1.25);
        close(row.openingCash,Math.max(0,...row.ledger.map(r=>-r.beforeReceipt)));
        if(!lag)assert.equal(row.uncollected,0);
    }
}
const bridge=archiveFunding({...direct,clubOwners:12,join:100,annual:0,churn:0,fixed:1}).selected;
close(bridge.uncollected,12);
assert.equal(bridge.peakMonth,3);
close(bridge.openingCash,2.75);
assert.equal(archiveFunding(thin).selected.targetOpeningCash,null);
assert.equal(archiveFunding({...direct,join:0}).selected.openingCash,0);

// Month 24 is also the ordinary cutoff for new charges. The full-service
// column must match the existing delivery budget and its delayed payouts.
const stop=archiveClosure(p);
for(const key of ['lastMonth','netBillings','totalCost','reserve','afterReserve','openingCash','peakMonth'])
    close(stop.fulfill[key],funding.selected[key]);
close(stop.annualUnused,139.15);
close(stop.immediate.monthlyRefund,0);
close(stop.immediate.annualRefund,264.2968716666667);
close(stop.immediate.studioReversal,c.ledger[23].deferred);
close(stop.immediate.credit,94.08968631333337);
close(stop.immediate.afterReserve,-61585.58549182684);
close(stop.immediate.withoutCredit,-61679.67517814017);
close(stop.immediate.openingCash,61813.5723061482);
// Two months, one new monthly and one annual customer each. Close mid-M2.
// Unserved annual time = 10.5 + 11.5 months. Neither M3 starts nor hypothetical
// renewal revenue can enter either side of the comparison.
const halfway={...direct,clubOwners:24,join:100,annual:50,churn:100,setup:4,
    fixed:1,service:.5,stopMonth:2,delivered:50};
const {fulfill,immediate}=archiveClosure(halfway);
assert.equal(fulfill.netBillings,26);
assert.equal(immediate.netBillings,26);
assert.equal(fulfill.lastMonth,13);
assert.equal(fulfill.totalCost,30);
assert.equal(fulfill.afterReserve,-11.5);
assert.equal(immediate.variableCost,2.5);
assert.equal(immediate.totalCost,8.5);
assert.equal(immediate.reserve,2.125);
assert.equal(immediate.monthlyRefund,.5);
assert.equal(immediate.annualRefund,22);
assert.equal(immediate.afterReserve,-7.125);
assert.equal(immediate.uncollected,13);
assert.equal(immediate.openingCash,33.125);
assert.equal(archiveClosure({...halfway,lag:0}).immediate.openingCash,20.125);
assert.deepEqual(archiveClosure({...halfway,delivered:0}).fulfill,fulfill);
const partial=archiveClosure({...halfway,tax:10,share:50,regional:80,loss:25}).immediate;
close(partial.refund,22.5*.8*.75);
close(partial.studioReversal,13.5*.9*.5);
close(partial.credit,7.425);
close(partial.afterReserve,-9.68);
close(partial.withoutCredit,-17.105);
close(partial.openingCash,24.125);
for(const stopMonth of [0,36,1.5,NaN,'6'])assert.throws(()=>archiveClosure({...p,stopMonth}),/closure/);
for(const delivered of [-1,101,'',NaN])assert.throws(()=>archiveClosure({...p,delivered}),/delivery/);
// The studio's net exposure must equal the earned value lost after the
// cutoff. This cross-check uses the original accrual ledger, not refunds.
for(const opts of [p,{...p,lag:12},{...p,churn:100,renew:0},{...p,loss:100},
    {...p,clubOwners:0},{...direct,renew:100},{...p,annual:0},{...p,share:0}]){
    const paid=club(opts),rows=[...paid.ledger,...windDown(opts,paid).ledger];
    for(const stopMonth of [1,6,12,13,23,24,25,34,35])for(const delivered of [0,50,100]){
        const {immediate:v,fulfill:f}=archiveClosure({...opts,stopMonth,delivered});
        const earned=rows.slice(0,stopMonth-1).reduce((a,r)=>a+r.earned,0)+
            (rows[stopMonth-1]?.earned??0)*delivered/100;
        close(v.netBillings-v.studioReversal,earned);
        close(v.withoutCredit+v.credit,v.afterReserve);
        close(v.refund,v.credit+v.studioReversal);
        close(v.netBillings,f.netBillings);
        assert.ok(v.refund>=0 && v.openingCash>=-v.withoutCredit-1e-7);
        if(stopMonth>rows.length || stopMonth===rows.length && delivered===100)assert.deepEqual(v,f);
    }
}
console.log('Passed early closure, paid-term reconciliation, partial refunds and payout timing.');

// At $9.99 and $12.99 rounding the order margin to cents would understate
// how many orders erase the saving. Test both sides of each threshold.
for(const [price,withCredit,noCredit] of [[9.99,5603,5577],[12.99,4211,4192],[14.99,3613,3596]]){
    const options={...p,price};
    const view=archiveClosure(options);
    close(view.margin,base(options).contribution);
    assert.equal(view.ordersToErase,withCredit);
    assert.equal(view.ordersToEraseNoCredit,noCredit);
    for(const [orders,metric] of [[withCredit,'difference'],[noCredit,'differenceNoCredit']]){
        assert.ok(archiveClosure({...options,lostOrders:orders-1})[metric]>0);
        assert.ok(archiveClosure({...options,lostOrders:orders})[metric]<=0);
    }
}
const exposure={...p,price:9.99,notice:6,closeout:2000,termination:4000,lostOrders:1200};
const closureRisk=archiveClosure(exposure);
const {fulfill:honor,immediate:early}=closureRisk;
assert.equal(closureRisk.noticeThrough,30);
assert.equal(honor.lastCostMonth,35);
assert.equal(honor.noticeCost,0); // fixed costs already paid during service
assert.equal(early.lastMonth,24);
assert.equal(early.lastCostMonth,30);
assert.equal(early.noticeCost,9000);
assert.equal(early.exitCost,6000);
close(honor.totalCost,stop.fulfill.totalCost+2000);
close(early.totalCost,stop.immediate.totalCost+15000);
close(early.refund,stop.immediate.refund);
close(early.reserve,early.totalCost*.25);
assert.equal(early.uncollected,0);
close(early.openingCash,80429.67517814);
assert.equal(early.peakMonth,30);
close(honor.openingCash,84571.68705647);
assert.equal(honor.peakMonth,35);
close(closureRisk.lostContribution,4388.2021632);
close(closureRisk.saving,4236.101564647);
close(closureRisk.difference,-152.100598553);
close(closureRisk.differenceNoCredit,-246.190284867);
assert.equal(closureRisk.ordersToErase,1159);
assert.equal(closureRisk.ordersToEraseNoCredit,1133);
assert.deepEqual(archiveClosure({...exposure,lostOrders:0}).immediate,early);
assert.deepEqual(base(exposure),base({...p,price:9.99}));
assert.deepEqual(archiveFunding(exposure),funding);
assert.deepEqual(paidRows(exposure,group),paidRows({...p,price:9.99},group));

// M2 charges the exit work and fronts the refund BEFORE the first M1
// payout. Delaying either to the end of notice would underfund M2.
const shortNotice={...halfway,notice:3,closeout:2,termination:4};
const earlyCash=archiveClosure(shortNotice).immediate;
assert.equal(earlyCash.peakMonth,2);
assert.equal(earlyCash.openingCash,33.125+6*1.25);
assert.equal(earlyCash.lastCostMonth,5);
assert.equal(earlyCash.uncollected,0);
const lateCash=archiveClosure({...shortNotice,lag:4}).immediate;
assert.equal(lateCash.peakMonth,5);
assert.equal(lateCash.openingCash,earlyCash.openingCash+3*1.25);
assert.equal(lateCash.uncollected,13);
const overlap=archiveClosure({...exposure,notice:12});
assert.equal(overlap.fulfill.noticeCost,p.fixed);
assert.equal(overlap.immediate.noticeCost,p.fixed*12);
assert.equal(overlap.ordersToErase,0);
assert.ok(overlap.saving<0);
const complete=archiveClosure({...exposure,stopMonth:35});
assert.deepEqual(complete.immediate,complete.fulfill);
assert.equal(complete.atRiskOrders,0);
assert.equal(complete.immediate.exitCost,2000);
const noMargin=archiveClosure({...exposure,support:50});
assert.equal(noMargin.ordersToErase,null);
assert.equal(noMargin.lostContribution,0);
for(const key of ['notice','closeout','termination','lostOrders'])
    for(const n of [-1,1.5,NaN,'2',key==='notice'?37:1e7+1])
        assert.throws(()=>archiveClosure({...p,[key]:n}),/closure/);
for(const opt of [exposure,halfway,enough,{...exposure,clubOwners:0}])
    for(const lag of [0,1,4,12])for(const notice of [0,3,11,36]){
        const result=archiveClosure({...opt,notice,lag});
        for(const path of [result.immediate,result.fulfill]){
            close(path.openingCash,path.dueByPeak-path.paidBeforePeak);
            assert.ok(path.openingCash>=-path.withoutCredit-1e-7);
        }
    }
console.log('Passed fixed notice overlap, one-time exit costs, peak cash and lost-order sensitivity.');

const report=csvRows(p);
const metric=(rows,section,key)=>rows.find(r=>r[0]===section&&r[1]===key)[2];
// Review examples are launch balances ONLY for this sensitivity. An organic
// increase or a demo-to-wishlist percentage is not a sale.
const launch={...pilot,wishlists:50000,wishlistCost:.30};
const launchCase=launchAudience(launch);
const smallLaunch=launchAudience({...pilot,wishlists:3000}).selected;
assert.equal(smallLaunch.grossOrders,450);
close(smallLaunch.gap,103454.4241888);
const atLaunch=launchCase.selected;
assert.equal(atLaunch.grossOrders,7500);
close(atLaunch.contribution,27426.26352);
close(atLaunch.gap,77673.73648);
assert.equal(atLaunch.outsideOrders,21241);
close(atLaunch.afterAcquisition,.2485252704);
assert.equal(atLaunch.extraWishlists,312539);
close(atLaunch.extraCost,93761.70);
const downside=launchCase.half;
assert.equal(downside.percent,7.5);
close(downside.afterAcquisition,-.0257373648);
assert.equal(downside.extraWishlists,null);
assert.equal(downside.extraCost,null);
assert.equal(launchAudience({...launch,wishlistCost:.55}).selected.extraWishlists,null);
close(launchAudience({...launch,price:12.99}).selected.gap,68608.79248);
// Never cap the isolated launch audience at the separate year projection.
assert.deepEqual(launchAudience({...launch,orders:0}),launchCase);
assert.deepEqual(base(launch),base({...launch,wishlistCost:0}));
assert.deepEqual(paidRows(launch,{}),paidRows({...launch,wishlistCost:0},{}));
assert.equal(launchAudience({...launch,conversion:0}).selected.extraWishlists,null);
assert.equal(launchAudience({...launch,returns:100}).selected.outsideOrders,null);
assert.equal(launchAudience({...launch,share:0}).selected.extraCost,null);
assert.equal(launchAudience({...launch,conversion:100,wishlistCost:1000}).selected.extraWishlists,0);
assert.equal(launchAudience({...launch,wishlists:0}).selected.outsideOrders,28741);
// A ten-cent margin before acquisition earns exactly three cents at 30%.
const launchParity={...launch,price:.10,regional:100,discount:0,tax:0,share:100,returns:0,
    support:0,cash:5,time:0,wishlists:0,conversion:30,wishlistCost:.03};
assert.equal(launchAudience(launchParity).selected.extraWishlists,null);
assert.equal(launchAudience({...launchParity,wishlistCost:.02}).selected.extraWishlists,500);
assert.equal(launchAudience({...launchParity,conversion:50,wishlists:100}).selected.extraCost,0);
for(const cost of [0,.03,.24,.30,.54])for(const price of [9.99,12.99]){
    const v=launchAudience({...launch,price,wishlistCost:cost}).selected;
    assert.ok(v.extraWishlists*v.afterAcquisition>=v.gap);
    assert.ok((v.extraWishlists-1)*v.afterAcquisition<v.gap);
}
for(const bad of [{wishlistCost:-1},{wishlists:1.2},{conversion:101}])
    assert.throws(()=>launchAudience({...launch,...bad}),/wishlist/);
const projected=csvRows(launch);
assert.equal(metric(projected,'Wishlist scenario 30 days','extraWishlists'),312539);
assert.equal(metric(projected,'Wishlist scenario half conversion','extraCost'),'Unreachable');
console.log('Passed launch interest, conversion stress, acquisition costs, independent annual volume and CSV.');
// A higher contribution per order may still bring in less from the same list.
const priceStress=launchPrices(launch);
assert.equal(priceStress.challenger.percent,7.5);
close(priceStress.difference,-9180.65976);
assert.equal(priceStress.matchOrders,5637);
close(priceStress.matchPercent,11.273782940028072);
const marginHigh=base({...pilot,price:12.99}).contribution;
assert.ok(5636*marginHigh<atLaunch.contribution&&5637*marginHigh>=atLaunch.contribution);
const priceTrial=challengerRate=>launchPrices({...launch,challengerRate});
assert.ok(priceTrial(11.27).difference<0&&priceTrial(11.28).difference>0);
assert.equal(priceTrial(priceStress.matchPercent).difference,0);
close(priceTrial(10).difference,-3098.79184);
close(priceTrial(12).difference,1766.702496);
assert.equal(priceTrial(0).challenger.grossOrders,0);
assert.equal(priceTrial(100).challenger.grossOrders,50000);
assert.deepEqual(launchPrices({...launch,price:19.99,orders:42}),priceStress);
assert.deepEqual(launchPrices({...launch,wishlistCost:99}),priceStress);
for(const edit of [{returns:100},{conversion:0},{wishlists:0},{share:0}]){
    const none=launchPrices({...launch,...edit});
    assert.equal(none.matchPercent,null);
    assert.equal(none.matchOrders,null);
}
for(const challengerRate of [-1,101,NaN])assert.throws(()=>priceTrial(challengerRate),/wishlist/);
assert.deepEqual(paidRows(launch,{}),paidRows({...launch,challengerRate:10},{}));
assert.equal(metric(projected,'Launch comparison vs $9.99','matchOrders'),5637);
assert.equal(metric(projected,'Launch comparison $12.99','percent'),7.5);
assert.equal(metric(projected,'Assumptions USD and percent','challengerHalfDefault'),1);
const alternatePrice=csvRows({...launch,challengerRate:10});
assert.equal(metric(alternatePrice,'Assumptions USD and percent','challengerHalfDefault'),0);
close(metric(alternatePrice,'Launch comparison vs $9.99','difference'),-3098.79184);
console.log('Passed price-dependent launch rates, contribution parity, observed-order isolation and export.');
// Staggered starts are not simultaneous customers.
const upkeep=archiveUpkeep(p);
assert.equal(upkeep.peakMonth,12);
close(upkeep.peakActive,128.520603304685);
close(upkeep.peakEarned,177.029601536854);
close(upkeep.peakResult,-1726.8875342067);
close(upkeep.active24,48.606255741475);
assert.equal(upkeep.monthsCovered,0);
assert.equal(archiveUpkeep({...p,clubOwners:337050}).monthsCovered,21);
for(const [name,cost,reserve] of [['monthly',1169,1515],['annual',1438,1879]]){
    const term=archiveTerms(p)[name];
    assert.equal(term.activeAtCost,cost);
    assert.equal(term.activeWithReserve,reserve);
    for(const [target,factor] of [[cost,1],[reserve,1.25]]){
        const margin=term.netPerTerm/term.months-p.service*factor;
        assert.ok(target*margin>=p.fixed*factor && (target-1)*margin<p.fixed*factor);
    }
    assert.equal(metric(report,'Club '+name+' terms','activeWithReserve'),reserve);
}
// One annual signup per month in M1–12. $1 earned per active month,
// $0.50 variable and $5 fixed with contingency, so ten cover upkeep.
// Cancellation leaves M10–14 covered, including two months with no bills.
const simpleTerms={...direct,clubOwners:12,join:100,fixed:4,service:.4,setup:10000};
assert.equal(archiveTerms(simpleTerms).annual.activeWithReserve,10);
assert.equal(archiveUpkeep(simpleTerms).monthsCovered,5);
assert.equal(archiveUpkeep(simpleTerms).active24,0);
assert.equal(archiveUpkeep({...simpleTerms,renew:100}).monthsCovered,17);
assert.equal(archiveUpkeep({...simpleTerms,annual:0,churn:100}).monthsCovered,0);
assert.equal(archiveUpkeep({...p,clubOwners:0}).peakMonth,0);
assert.equal(archiveTerms({...simpleTerms,service:.8}).monthly.activeWithReserve,null);
assert.equal(archiveTerms({...simpleTerms,service:.8}).annual.activeWithReserve,null);
assert.equal(archiveTerms({...simpleTerms,fixed:0}).annual.activeWithReserve,0);
assert.equal(metric(report,'Club operating coverage','peakActive'),upkeep.peakActive);
assert.equal(metric(report,'Club operating coverage','monthsCovered'),0);
assert.equal(metric(csvRows({...p,loss:100}),'Club annual terms','activeAtCost'),'Unreachable');
console.log('Passed active-member thresholds, monthly upkeep, canceled annual coverage and exports.');
// A viable blended forecast can hide one plan consuming the other plan's
// contribution. Each twelve-month charge includes all later delivery.
const mixedPlans={...p,clubOwners:3500000,service:1};
const mix=archiveTerms(mixedPlans);
close(mix.monthly.contribution,.2134256);
close(mix.annual.contribution,-.3216944);
close(mix.annual.payments,27125);
close(mix.annual.totalContribution,-8725.9606);
assert.equal(mix.annual.positiveList,30.65);
assert.ok(archiveTerms({...mixedPlans,year:30.64}).annual.contribution<0);
assert.ok(archiveTerms({...mixedPlans,year:30.65}).annual.contribution>0);
close(archiveFunding(mixedPlans).selected.afterReserve,1916.4168038701);
close(archiveFunding({...mixedPlans,annual:27}).selected.afterReserve,-1315.4567748999);
const exactTerms=archiveTerms({...direct,service:.8});
assert.equal(exactTerms.monthly.contribution,0);
assert.equal(exactTerms.annual.contribution,0);
assert.equal(exactTerms.monthly.positiveList,1.01);
assert.equal(exactTerms.annual.positiveList,12.01);
assert.equal(archiveTerms(direct).monthly.positiveList,.01);
assert.equal(archiveTerms({...direct,loss:100}).annual.positiveList,null);
assert.equal(archiveTerms({...direct,service:1000}).monthly.positiveList,null);
for(const opts of [p,mixedPlans,{...p,clubOwners:0},{...p,loss:100},
    {...p,churn:100,renew:0},{...p,annual:0,churn:0},{...p,annual:100,renew:100}]){
    const {monthly:m,annual:y}=archiveTerms(opts);
    const f=archiveFunding(opts).selected;
    const operating=archiveUpkeep(opts);
    assert.equal(operating.operatingMonths,f.lastMonth);
    close(operating.operatingResult-1.25*opts.setup,f.afterReserve);
    close(m.payments*m.netPerTerm+y.payments*y.netPerTerm,f.netBillings);
    close(m.totalContribution+y.totalContribution-1.25*(opts.setup+f.lastMonth*opts.fixed),f.afterReserve);
}
const planExport=csvRows(mixedPlans);
close(metric(planExport,'Club annual terms','totalContribution'),-8725.9606);
close(metric(planExport,'Club monthly terms','contribution'),.2134256);
assert.equal(metric(planExport,'Club annual terms','positiveList'),30.65);
assert.equal(metric(csvRows({...p,loss:100}),'Club annual terms','positiveList'),'Unreachable');
console.log('Passed monthly and annual service margins, break-even pricing, mix reversal and export reconciliation.');
// A paid year creates one bill. Contrast monthly and annual terms with the
// same total service, then cancel further billing or close while prepaid.
assert.equal(pilot.billCost,0);
const fixedBill={...direct,clubOwners:12,join:100,billCost:.20};
const noRepeat=club(fixedBill);
assert.equal(noRepeat.termsBilled,12);
close(noRepeat.handlingCost,2.4);
close(noRepeat.ledger[11].handlingCost,.20);
assert.equal(noRepeat.ledger[12].active,11);
assert.equal(noRepeat.ledger[12].handlingCost,0);
const repeated={...fixedBill,renew:100};
assert.equal(club(repeated).termsBilled,24);
close(club(repeated).handlingCost,4.8);
assert.ok(windDown(repeated).ledger.every(r=>r.handlingCost===0));
assert.equal(club({...fixedBill,annual:0,churn:0}).termsBilled,222);
// The first twelve cohorts each use 1–12 months of service in year one.
// Both earn $78, but one incurs 78 handling events and the other only 12.
const monthToMonth=club({...fixedBill,annual:0,churn:0});
close(monthToMonth.y1,78-78*.20);
close(noRepeat.y1,78-12*.20);
assert.equal(club({...fixedBill,annual:0,churn:100}).termsBilled,12);
assert.equal(club({...fixedBill,clubOwners:0}).handlingCost,0);
close(club({...fixedBill,loss:100}).handlingCost,2.4);
for(const billCost of [Infinity,-1,NaN,'2'])assert.throws(()=>club({...p,billCost}),/cost per bill/);
const billParity=archiveTerms({...fixedBill,billCost:.80});
assert.equal(billParity.monthly.contribution,0);
assert.equal(billParity.monthly.positiveList,1.01);
assert.equal(billParity.monthly.activeWithReserve,null);
close(billParity.annual.contribution,11);
assert.equal(billParity.annual.positiveList,1.01);
const fixedCut=archiveClosure({...fixedBill,stopMonth:2,delivered:0});
const noCostCut=archiveClosure({...fixedBill,stopMonth:2,delivered:0,billCost:0});
for(const key of ['immediate','fulfill']){
    const side=fixedCut[key],baseline=noCostCut[key];
    close(side.handlingCost,.40);
    close(side.afterReserve,baseline.afterReserve-.50);
    close(side.openingCash,baseline.openingCash+.50);
    close(side.refund,baseline.refund);
}
close(fixedCut.saving,noCostCut.saving);
const charged={...enough,billCost:.10};
const chargedCases=archiveFunding(charged),chargedPlan=chargedCases.selected;
const chargedPlans=archiveTerms(charged);
close(chargedPlans.monthly.payments,42872.89549142);
close(chargedPlans.annual.payments,2612.1375);
close(chargedPlan.handlingWithReserve,5685.62912393);
close(chargedPlan.afterReserve,-5676.75655701);
close(archiveFunding({...charged,billCost:.01}).selected.afterReserve,-559.69034548);
assert.equal(chargedPlan.requiredStarts,7228);
assert.equal(chargedPlan.requiredOwners,361400);
close(chargedPlan.openingCash,23057.536875);
close(chargedPlan.targetOpeningCash,23097.81583333);
assert.equal(chargedPlans.monthly.activeWithReserve,1684);
assert.equal(chargedPlans.annual.activeWithReserve,1899);
assert.equal(chargedCases.noRenewals.termsBilled,chargedPlan.starts);
assert.deepEqual(base(charged),base(enough));
assert.deepEqual(pack(charged),pack(enough));
assert.deepEqual(paidRows(charged,group),paidRows(enough,group));
for(const [name,scenario] of Object.entries(chargedCases)){
    const free=archiveFunding(enough)[name];
    const actual={...charged,churn:scenario.churn,renew:scenario.renew};
    const unit=archiveTerms(actual);
    close(free.commonAfterReserve-scenario.commonAfterReserve,scenario.handlingWithReserve);
    close(unit.monthly.totalContribution+unit.annual.totalContribution-
        (actual.setup+35*actual.fixed)*1.25,scenario.commonAfterReserve);
    close(scenario.ledger.at(-1).balance+scenario.uncollected,scenario.afterReserve);
    close(archiveUpkeep(actual).operatingResult-1.25*actual.setup,scenario.afterReserve);
    for(const [n,until] of [[scenario.commonStarts,35],[scenario.requiredStarts,scenario.lastMonth],
        [scenario.termStarts,scenario.termEnd]]){
        const margin=(unit.monthly.totalContribution+unit.annual.totalContribution)/scenario.starts;
        const fixed=(actual.setup+until*actual.fixed)*1.25;
        assert.ok(margin*n>=fixed && margin*(n-1)<fixed);
    }
}
const billCsv=csvRows(charged);
assert.equal(metric(billCsv,'Assumptions USD and percent','billCost'),.10);
assert.equal(metric(billCsv,'Club funding selected','handlingWithReserve'),5685.629124);
assert.equal(metric(billCsv,'Club close and refund','handlingCost'),4548.503299);
const handlingCol=billCsv.find(row=>row[0]==='m').indexOf('handlingCost');
close(billCsv.find(row=>row[0]===1)[handlingCol],6741/12*.10);
assert.equal(billCsv.at(-1)[handlingCol],0);
console.log('Passed incremental bill costs, cancellation, prepaid service, threshold reversal, closure and CSV.');
const friendExport=csvRows(withFriends);
for(const key of ['exposedFriends','friendKept','directReturns','extraFriendReturns','bothMin','bothMax'])
    assert.equal(metric(friendExport,'Failed joins scenario',key),pairs[key]);
close(metric(friendExport,'Failed joins at $12.99','friendChange'),-486.5494336);
close(metric(friendExport,'Failed joins at $12.99','directChange'),-2229.8241504);
assert.equal(metric(csvRows(joined),'Failed joins scenario','friendsCapped'),1);
const failedExport=csvRows(networkRisk);
assert.equal(metric(failedExport,'Failed joins scenario','extraReturns'),138);
assert.equal(metric(failedExport,'Base year 1','reversedOrders'),800);
for(const offer of affected.offers)
    for(const [key,value] of Object.entries(offer))
        assert.equal(metric(failedExport,'Failed joins at $'+offer.price.toFixed(2),key),value);
assert.equal(metric(csvRows(allAffected),'Failed joins at $10.00','breakEven'),'Unreachable');
const stressExport=csvRows(exposure);
for(const [key,value] of Object.entries(closureRisk))
    if(typeof value==='number')assert.equal(metric(stressExport,'Club closure exposure',key),+value.toFixed(6));
for(const [section,values] of [['Club finish paid terms',honor],['Club close and refund',early]])
    for(const [key,value] of Object.entries(values))
        assert.equal(metric(stressExport,section,key),+value.toFixed(6));
for(const field of ['per','fundingEquivalent','breakEvenEquivalent','breakEvenOwners','fundingGap','reserve',
    'fundingTarget','requiredOrders','requiredOwners','afterReserve','baseAlone','combined','combinedAfterReserve'])
    assert.equal(metric(report,'Supporter Pack',field),addon[field]);
assert.equal(metric(csvRows({...p,attach:0}),'Supporter Pack','requiredOwners'),'Unreachable');
assert.equal(metric(csvRows({...p,packReturns:100}),'Supporter Pack','requiredOrders'),'Unreachable');
// Zero fixed costs cannot make a loss per subscription viable.
const lossPerStart={...p,setup:0,fixed:0,service:2};
assert.ok(club(lossPerStart).surplus<0&&windDown(lossPerStart).surplus<0);
assert.equal(clubBreakEven(lossPerStart),null);
assert.equal(windDownBreakEven(lossPerStart),null);
assert.equal(clubBreakEven(direct),0);
assert.equal(windDownBreakEven(direct),0);
for(const section of ['Archive Club disabled','Service through final term'])
    assert.equal(metric(csvRows(lossPerStart),section,'breakEven'),'Unreachable');
assert.equal(metric(csvRows(lossPerStart),'Service through final term','ownersNeeded'),'Unreachable');
const assumptions='Assumptions USD and percent';
assert.equal(metric(report,assumptions,'refundValueLinked'),1);
assert.equal(metric(report,assumptions,'refundValue'),8);
assert.equal(metric(csvRows(fullPrice),assumptions,'refundValueLinked'),0);
assert.equal(metric(csvRows(fullPrice),'Base year 1','surplus'),-2041.416);
assert.equal(metric(report,'Archive Club disabled','breakEven'),4172);
assert.equal(metric(report,'Service through final term','breakEven'),5187);
assert.equal(metric(report,'Service through final term','ownersNeeded'),259350);
assert.equal(metric(report,'Club funding selected','requiredStarts'),6741);
assert.equal(metric(report,'Club funding selected','afterReserve'),-82071.687056);
assert.equal(metric(report,'Club funding no renewals','requiredOwners'),812450);
for(const [section,r] of [['selected',funding.selected],['half renewal rates',funding.halfRenewals],
    ['no renewals',funding.noRenewals]]){
    for(const key of ['earned24','costWithReserve24','afterReserve24','deferred24','memberMonthsDue','deliveryDue',
        'extraOverhead','commonAfterReserve','commonStarts','commonOwners','commonOpeningCash',
        'commonPeakMonth','commonUncollected','commonTargetOpeningCash','commonTargetPeakMonth'])
        assert.equal(metric(report,'Club funding '+section,key),+r[key].toFixed(6));
}
assert.equal(metric(csvRows(thin),'Club funding half renewal rates','commonStarts'),'Unreachable');
assert.equal(metric(report,'Club funding no renewals','churn'),100);
assert.equal(metric(report,'Club funding no renewals','renew'),0);
assert.equal(metric(report,assumptions,'clubOwnersManual'),0);
assert.equal(metric(report,assumptions,'clubOwners'),9200);
assert.equal(metric(report,assumptions,'lag'),1);
assert.equal(metric(csvRows(enough),assumptions,'clubOwnersManual'),1);
assert.equal(metric(report,'Club funding selected','targetOpeningCash'),22869.701719);
assert.equal(metric(report,'Club funding selected','joinPercentNeeded'),73.271739);
assert.equal(metric(report,'Club funding no renewals','peakMonth'),24);
assert.equal(metric(report,'Club closure exposure','annualUnused'),139.15);
assert.equal(metric(report,'Club finish paid terms','afterReserve'),-82071.687056);
assert.equal(metric(report,'Club close and refund','openingCash'),61813.572306);
assert.equal(metric(csvRows(halfway),'Club close and refund','monthlyRefund'),.5);
assert.deepEqual(paidRows({...p,stopMonth:6,delivered:50},group),paidRows(p,group));
assert.equal(metric(csvRows(thin),'Club funding selected','targetOpeningCash'),'Unreachable');
assert.equal(report.find(r=>r[0]===1).at(-2),0);
assert.equal(report.find(r=>r[0]===2).at(-2),+c.ledger[0].billed.toFixed(6));
assert.equal(metric(csvRows(thin),'Club funding selected','requiredStarts'),'Unreachable');
assert.equal(metric(report,'Wind-down at 4172 starts','surplus'),-13207.861433);
assert.equal(report.filter(row=>typeof row[0]==='number').length,35);
assert.equal(report.at(-1)[6],0);
assert.equal(csvRows({...p,renew:0}).at(-1)[0],24);
assert.equal(metric(csvRows({...p,join:0}),'Service through final term','ownersNeeded'),'Unreachable');

// Exercise the actual draw handler without a browser or any external service.
const ui=html.match(/<\/script>\s*<script>([^]*?)<\/script>/)[1];
const fields={returns:{value:'8'},orders:{value:'19000'},refundValue:{value:''}};
for(const [id,input] of Object.entries(fields)){
    input.id=id;
    Object.defineProperty(input,'valueAsNumber',{get(){return Number(this.value)}});
}
fields.refundValue.parentElement={textContent:'Refunded sales (%)'};
fields.refundValue.setCustomValidity=function(message){this.validationMessage=message;};
const nodes={...fields,linkRefunds:{checked:true},problem:{},csv:{},result:{},
    controls:{querySelector:()=>fields.refundValue.validationMessage?fields.refundValue:null,
        querySelectorAll:()=>Object.values(fields)}};
const doc={getElementById:id=>nodes[id]};
const app=require('node:vm').runInNewContext(js+'\n'+ui.split("el('controls').addEventListener")[0]+
    '\n({draw,p,clubPage(){page="club"}})',{document:doc});
app.draw();
assert.equal(fields.refundValue.disabled,true);
assert.equal(fields.refundValue.value,'8');
assert.match(nodes.result.innerHTML,/Base game · \$9.99/);
assert.match(nodes.result.innerHTML,/14,281 at \$12.99 or 12,252 at \$14.99/);
assert.match(nodes.result.innerHTML,/\$35,620.13 budget gap/);
app.p.price=14.99;
app.draw();
assert.match(nodes.result.innerHTML,/same volume falls short by \$35,620.13/);
assert.match(nodes.result.innerHTML,/\$2,654/);
nodes.linkRefunds.checked=false;
fields.refundValue.value='11.76470588';
app.draw();
assert.equal(fields.refundValue.disabled,false);
assert.match(nodes.result.innerHTML,/−\$2,041/);
assert.match(nodes.result.innerHTML,/average refund of \$14.99/);
fields.returns.value='100';
app.draw();
assert.match(nodes.problem.textContent,/100% of orders/);
assert.equal(nodes.csv.disabled,true);
assert.equal(nodes.result.innerHTML,'');
fields.refundValue.value='100';
app.draw();
assert.equal(nodes.csv.disabled,false);
assert.match(nodes.result.innerHTML,/No positive contribution/);
fields.refundValue.value='0';
app.draw();
assert.equal(nodes.csv.disabled,true);
nodes.linkRefunds.checked=true;
fields.returns.value='9';
app.draw();
assert.equal(nodes.csv.disabled,false);
assert.equal(fields.refundValue.value,'9');
assert.equal(app.p.refundValue,null);
app.clubPage();
app.draw();
assert.match(nodes.result.innerHTML,/5,187 paid starts/);
assert.match(nodes.result.innerHTML,/259,350 retained owners/);
assert.match(nodes.result.innerHTML,/−\$13,207.86/);
fields.orders.value='10000';
fields.returns.value='8';
app.draw();
assert.match(nodes.result.innerHTML,/128\.5 active in M12/);
assert.match(nodes.result.innerHTML,/\$177\.03/);
assert.match(nodes.result.innerHTML,/0 of 35 months/);
assert.match(nodes.result.innerHTML,/1,515.*1,879/);
app.p.clubOwners=0;
app.draw();
assert.match(nodes.result.innerHTML,/No members start/);
assert.doesNotMatch(nodes.result.innerHTML,/active in M0/);
app.p.clubOwners=null;
app.p.renew=0;
app.draw();
assert.match(nodes.result.innerHTML,/No renewed annual terms/);
assert.doesNotMatch(nodes.result.innerHTML,/NaN|Infinity|undefined|month 35/);
assert.doesNotMatch(nodes.result.innerHTML,/Check each plan/);
Object.assign(app.p,mixedPlans);
app.draw();
assert.match(nodes.result.innerHTML,/Annual terms would leave nothing/);
assert.match(nodes.result.innerHTML,/\$30\.65/);
assert.match(nodes.result.innerHTML,/−\$8,725\.96/);
app.p.loss=100;
app.draw();
assert.match(nodes.result.innerHTML,/Both terms would leave nothing/);
assert.match(nodes.result.innerHTML,/Out of range/);
assert.doesNotMatch(nodes.result.innerHTML,/NaN|Infinity|undefined/);

// Run the actual paid form handler. A changed source denominator alone can
// reverse the apparent leader. A prior comparison cannot attest to that edit.
const comparison=nodes.comparable={checked:false};
for(const i of [0,1]){
    nodes['reviewUSD'+i]={checked:false};
    nodes['receiptCheck'+i]={};
    nodes['receiptDetail'+i]={};
}
const source={...group,reach:25000,nextCash:4000};
nodes.controls.querySelector=()=>null;
nodes.controls.querySelectorAll=()=>Object.entries(source).map(([id,v])=>
    ({id,value:v==null?'':String(v),valueAsNumber:v}));
const paidForm=require('node:vm').runInNewContext(js+'\n'+ui.split("el('controls').addEventListener")[0]+
    '\npage="paid"; ({draw,exportRows:()=>paidRows(p,paidInputs)})',{document:doc});
const confirmGroups=()=>{comparison.checked=true;paidForm.draw({target:comparison});};
function verifySources(){
    nodes.reviewUSD0.checked=nodes.reviewUSD1.checked=true;
    paidForm.draw();
}
function edit(id,v){
    source[id]=v;
    paidForm.draw({target:{type:'number',closest:()=>id in group?{dataset:{cohort:id.at(-1)}}:null}});
}
edit('eligible1',null);
assert.equal(comparison.disabled,true);
edit('eligible1',1000);
assert.equal(comparison.disabled,true);
assert.match(nodes.receiptDetail0.textContent,/\$247\.80 below/);
assert.match(nodes.receiptDetail1.textContent,/\$481\.50 below/);
assert.match(nodes.result.innerHTML,/\$4\.0650/);
verifySources();
assert.equal(comparison.disabled,false);
confirmGroups();
edit('reach',7500);
edit('nextCash',2000);
assert.equal(comparison.checked,true);
assert.match(nodes.result.innerHTML,/\$12\.99 merits a retest/);
edit('eligible1',5000);
assert.equal(comparison.checked,false);
assert.equal(comparison.disabled,true);
assert.equal(nodes.reviewUSD0.checked,true);
assert.equal(nodes.reviewUSD1.checked,false);
assert.match(nodes.result.innerHTML,/Descriptive only/);
assert.equal(metric(paidForm.exportRows(),'Comparison','comparable'),0);
assert.equal(metric(paidForm.exportRows(),'Comparison','status'),'descriptive');
verifySources();
confirmGroups();
assert.match(nodes.result.innerHTML,/\$9\.99 merits a retest/);
for(const key of Object.keys(group)){
    confirmGroups();
    edit(key,null);
    assert.equal(comparison.disabled,true,key);
    edit(key,group[key]);
    assert.equal(comparison.checked,false,key);
    assert.equal(comparison.disabled,true,key);
    assert.equal(nodes['reviewUSD'+key.at(-1)].checked,false,key);
    verifySources();
    assert.equal(comparison.disabled,false,key);
}
console.log('Passed cohort confirmation, source edits, scenario changes and price reversal checks.');
console.log('Passed base, paid evidence, add-on, refunds, 24-month and final-term scenarios, controls and CSV checks.');
