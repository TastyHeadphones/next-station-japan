'use strict';
const assert = require('node:assert/strict');
const {replay,sample} = require('./ArchiveClub.cjs');
const account = 'owner', start='2028-02-01T00:00:00Z', end='2028-03-01T00:00:00Z';
const secondEnd='2028-04-01T00:00:00Z';
const month = {plan:'monthly',cents:299,currency:'USD'};
const year = {plan:'annual',cents:2999,currency:'USD',agreement:'B'};
const event = (seq,kind,at=start,extra={}) =>
    ({account,app:'nsj-fixture',agreement:'A',seq,kind,at,...extra});
const offer=event(1,'offer',start,month);
const approve=event(2,'approve');
const paid=event(3,'settled',start,{...month,order:'first',until:end});
const series=[offer,approve,paid];
const renew=event(4,'settled',end,{...month,order:'second',until:secondEnd});
const cancel=event(4,'cancel');
function view(log,at=start,online=true){
    const v=replay(account,log,at,online);
    assert.ok(v.baseGame && v.journal && !v.multiplayerPaywall);
    return v;
}
assert.equal(view([]).archive,false);
assert.equal(view([offer]).status,'awaiting approval');
assert.equal(view([offer,approve]).archive,false);
assert.equal(view([offer,event(2,'deny')]).canEnroll,true);
assert.equal(view([offer,event(2,'cancel')]).canEnroll,true);
const stopped=[{...offer,order:'first'},{...approve,order:'first'},event(3,'cancel')];
assert.equal(view(stopped).status,'awaiting settlement');
assert.equal(view(stopped).renewal,false);
assert.equal(view(stopped).cancelled,true);
assert.equal(view(stopped).archive,false);
assert.equal(view(stopped).canEnroll,false);
assert.throws(()=>view([...stopped,event(4,'offer',start,year)]),/Conflicting/);
assert.throws(()=>view([...stopped,{...paid,seq:4,order:'unrelated'}]),/Order mismatch/);
assert.throws(()=>view([...stopped,event(4,'deny',start,{order:'unrelated'})]),/Order mismatch/);
assert.throws(()=>view([offer,{...approve,order:'first'},{...paid,order:'unrelated'}]),/Order mismatch/);
assert.throws(()=>view([...stopped,event(4,'deny'),event(5,'offer',start,{...year,order:'first'})]),/already used/);
assert.throws(()=>view([...stopped,event(4,'deny'),event(5,'offer',start,year),
    event(6,'approve',start,year),event(7,'settled',start,{...year,order:'first',until:'2029-02-01T00:00:00Z'})]),/already used/);
assert.throws(()=>view([...stopped,event(4,'approve')]),/already cancelled/);
assert.equal(view([...stopped,event(4,'deny',start,{order:'first'})]).canEnroll,true);
const paidAfterCancel=[...stopped,{...paid,seq:4}];
assert.equal(view(paidAfterCancel).archive,true);
assert.equal(view(paidAfterCancel).renewal,false);
assert.equal(view(paidAfterCancel).paidThrough,end);
assert.equal(view(paidAfterCancel).canEnroll,false);
assert.equal(view(paidAfterCancel,end).canEnroll,true);
assert.throws(()=>view([...paidAfterCancel,{...renew,seq:5}],end),/valid agreement/);
assert.throws(()=>view([offer,{...paid,seq:2}]),/valid agreement/);
assert.throws(()=>view([offer,{...approve,account:'other'}]),/mismatch/);
assert.throws(()=>view([{...offer,app:'other'}]),/mismatch/);
assert.throws(()=>view([offer,approve,{...paid,cents:1}]),/amount/);
assert.throws(()=>view([offer,approve,{...paid,currency:'JPY'}]),/amount/);
assert.throws(()=>view([offer,approve,{...paid,until:secondEnd}]),/paid term/);
assert.equal(view(series).archive,true);
assert.equal(view(series,'2028-02-29T23:59:59Z').archive,true);
assert.equal(view(series,end).archive,false);
assert.equal(view(series,end).canEnroll,false);
assert.equal(view(series,start,false).archive,false);
assert.throws(()=>replay(account,series,start),/explicit boolean/);
for(const bad of ['false','true',0,1,undefined,null,[],{}])
    assert.throws(()=>replay(account,series,start,bad),/explicit boolean/);
assert.throws(()=>replay(account,null,start,true),/list of reports/);
assert.throws(()=>view([{...offer,plan:['monthly']}]),/plan or amount/);
assert.equal(view(series,start,false).renewal,null);
assert.equal(view(series,start,false).canEnroll,false);
assert.throws(()=>view(series,'2028-01-01T00:00:00Z'),/future/);
assert.deepEqual(view([...series,paid]),view(series));
assert.deepEqual(view([...series,{...paid,seq:4}]),view(series));
assert.throws(()=>view([...series,{...paid,until:secondEnd}]),/Conflicting sequence/);
assert.throws(()=>view([...series,{...paid,seq:4,until:secondEnd}]),/Conflicting order/);
assert.equal(view([...series,{...cancel,seq:5}]).status,'reconcile missing report');
assert.equal(view([...series,cancel]).archive,true);
assert.equal(view([...series,cancel],end).archive,false);
assert.equal(view([...series,cancel,event(5,'resume')]).renewal,true);
assert.throws(()=>view([...series,cancel,event(5,'resume',end)],end),/Cannot resume/);
assert.throws(()=>view([...series,cancel,{...renew,seq:5}],end),/valid agreement/);
assert.equal(view([...series,renew],end).paidThrough,secondEnd);
// A cancellation at the unpaid endpoint must not swallow a renewal
// settlement that the service has not reconciled yet.
const due=[...series,event(4,'cancel',end)];
assert.equal(view(due,end).dueRenewal,true);
assert.equal(view(due,end).canEnroll,false);
assert.equal(view([...due,event(5,'failed',end)],end).canEnroll,true);
assert.equal(view([...due,event(5,'deny',end)],end).canEnroll,true);
const paidDue=[...due,{...renew,seq:5}];
assert.equal(view(paidDue,end).renewal,false);
assert.equal(view(paidDue,end).archive,true);
assert.equal(view(paidDue,secondEnd).canEnroll,true);
assert.equal(view([...series,event(4,'failed',end)],end).status,'payment failed');
assert.equal(view([...series,event(4,'failed',end),{...renew,seq:5}],end).archive,true);
const late={...renew,seq:5,at:'2028-03-09T00:00:00Z',until:'2028-04-09T00:00:00Z'};
assert.equal(view([...series,event(4,'failed',end),late],late.at).archive,true);
assert.equal(view([...series,event(4,'failed',end),event(5,'cancel',end)],end).canEnroll,true);
assert.throws(()=>view([...series,event(4,'offer',start,year)]),/Conflicting/);
assert.throws(()=>view([...series,cancel,event(5,'offer',start,year)]),/Conflicting/);
const switched=[...series,cancel,event(5,'offer',end,year),event(6,'approve',end,year),
    event(7,'settled',end,{...year,order:'annual',until:'2029-03-01T00:00:00Z'})];
assert.equal(view(switched,end).plan,'annual');
for (const kind of ['refund','chargeback']) {
    const reversed=[...series,event(4,kind,start,{order:'first'})];
    assert.equal(view(reversed).archive,false);
    assert.equal(view(reversed).renewal,null);
    assert.equal(view(reversed).canEnroll,false);
    assert.throws(()=>view([...reversed,event(5,'offer',start,year)]),/Conflicting/);
    assert.throws(()=>view([...reversed,{...renew,seq:5}],end),/valid agreement/);
    assert.throws(()=>view([...reversed,event(5,'resume')]),/Cannot resume/);
    const stillOn=[...reversed,event(5,'billingActive')];
    assert.equal(view(stillOn).renewal,true);
    assert.equal(view(stillOn).canEnroll,false);
    assert.equal(view(stillOn).archive,false);
    assert.equal(view([...stillOn,event(6,kind,start,{order:'first'})]).renewal,true);
    assert.equal(view([...stillOn,{...renew,seq:6}],end).archive,true);
    assert.equal(view([...stillOn,event(6,'cancel')]).canEnroll,true);
    const off=[...reversed,event(5,'cancel')];
    assert.equal(view(off).canEnroll,true);
    assert.equal(view(off).renewal,false);
    assert.throws(()=>view([...off,event(6,'billingActive')]),/Unexpected renewal/);
    assert.equal(view([...series,cancel,event(5,kind,start,{order:'first'})]).canEnroll,true);
    assert.equal(view([...reversed,{...paid,seq:5}]).archive,false);
    assert.throws(()=>view([...series,event(4,kind,start,{order:'unknown'})]),/Unknown reversal/);
    assert.equal(view([...switched,event(8,kind,end,{order:'first'})],end).archive,true);
    assert.equal(view([...switched,event(8,kind,end,{agreement:'B',order:'annual'})],end).archive,false);
}
const closed=[...series,event(4,'close')];
assert.equal(view(closed).archive,true);
assert.equal(view(closed).renewal,false);
assert.equal(view(closed,end).status,'closed');
const windingDown=[offer,approve,event(3,'close')];
assert.equal(view(windingDown).status,'awaiting settlement');
assert.equal(view(windingDown).cancelled,true);
assert.equal(view([...windingDown,event(4,'deny')]).status,'closed');
const confirmedBeforeClosure=[...windingDown,{...paid,seq:4}];
assert.equal(view(confirmedBeforeClosure).status,'ending');
assert.equal(view(confirmedBeforeClosure).closed,true);
assert.equal(view(confirmedBeforeClosure).renewal,false);
assert.equal(view(confirmedBeforeClosure,end).status,'closed');
assert.throws(()=>view([...confirmedBeforeClosure,event(5,'resume')]),/Cannot resume/);
assert.throws(()=>view([...closed,event(5,'offer',end,year)],end),/disabled/);
assert.equal(sample().at(-1).status,'closed');
console.log('Passed simulated offers, renewals, switches, expiry, offline, reversals, report replay and closure.');

// Report arrival is monotonic but a paid date may precede a later
// cancellation. The service still owes exactly the original paid term.
const stoppedAt='2028-03-03T00:00:00Z';
const received='2028-03-07T00:00:00Z';
const delayed={...renew,seq:5,at:received,paidAt:end};
// An old-order reversal between the payment date and its receipt cannot
// settle the newer order, turn off its access, or authorize future billing.
for(const kind of ['refund','chargeback']){
    const reversal=event(4,kind,'2028-03-02T00:00:00Z',{order:'first'});
    const held=[...series,reversal];
    const pending=view(held,received);
    assert.equal(pending.priorReversal,true);
    assert.equal(pending.archive,false);
    assert.equal(pending.renewal,null);
    assert.equal(pending.canEnroll,false);
    assert.throws(()=>view([...held,{...delayed,paidAt:start}],received),/verified interval/);
    const confirmed=[...held,delayed];
    const paidTerm=view(confirmed,received);
    assert.equal(paidTerm.status,'verify renewal');
    assert.equal(paidTerm.archive,true);
    assert.equal(paidTerm.renewal,null);
    assert.equal(paidTerm.paidThrough,secondEnd);
    assert.equal(view(confirmed,secondEnd).canEnroll,false);
    assert.equal(view([...confirmed,event(6,'billingActive',received)],received).status,'active');
    assert.equal(view([...confirmed,event(6,'cancel',received)],received).status,'ending');
    const verified=[...held,event(5,'billingActive',stoppedAt)];
    assert.equal(view(verified,received).archive,false);
    assert.equal(view([...verified,{...delayed,seq:6}],received).status,'active');
    for(const stop of ['cancel','close']){
        const heldThenStopped=[...held,event(5,stop,stoppedAt)];
        const stoppedThenHeld=[...series,event(4,stop,end),{...reversal,seq:5}];
        const early=[...series,{...reversal,at:start}];
        const stoppedOnDue=[...early,event(5,stop,end)];
        const stoppedLater=[...early,event(5,stop,stoppedAt)];
        for(const rows of [heldThenStopped,stoppedThenHeld,stoppedOnDue,stoppedLater]){
            const waiting=view(rows,received);
            assert.equal(waiting.eligibleFrom,end);
            assert.equal(waiting.priorReversal,true);
            assert.equal(waiting.archive,false);
            assert.equal(waiting.cancelled,true);
            assert.equal(view(rows,received).canEnroll,false);
            assert.throws(()=>view([...rows,event(6,'offer',received,year)],received),/Conflicting/);
            for(const kind of ['deny','failed'])
                assert.equal(view([...rows,event(6,kind,received)],received).canEnroll,stop==='cancel');
            const settled=[...rows,{...delayed,seq:6}];
            const term=view(settled,received);
            assert.equal(term.archive,true);
            assert.equal(term.renewal,false);
            assert.equal(term.paidAt,end);
            assert.equal(term.paidThrough,secondEnd);
            assert.equal(view(settled,secondEnd).canEnroll,stop==='cancel');
            for(const retry of [reversal,delayed])
                assert.deepEqual(view([...settled,{...retry,seq:7,at:received}],received),term);
        }
    }
    const failed=[...verified,event(6,'failed',received),event(7,'cancel',received)];
    assert.equal(view(failed,received).canEnroll,true);
}
console.log('Passed old-order refunds and chargebacks before and after cancellation or closure while a newer receipt is missing.');
for(const kind of ['cancel','close']){
    const pending=[...series,event(4,kind,stoppedAt)];
    const boundary={...delayed,paidAt:stoppedAt,until:'2028-04-03T00:00:00Z'};
    assert.equal(view([...pending,boundary],received).status,'ending');
    const charge={...delayed,paidAt:'2028-03-04T00:00:00Z',until:'2028-04-04T00:00:00Z'};
    const flagged=[...pending,charge];
    const review={order:'second',stoppedAt};
    assert.deepEqual(view(flagged,received).review,review);
    assert.equal(view(flagged,received).archive,true);
    assert.equal(view(flagged,received).renewal,false);
    assert.deepEqual(view([...pending,event(5,'close','2028-03-05T00:00:00Z'),{...charge,seq:6}],received).review,review);
    const elapsed=view(flagged,charge.until);
    assert.equal(elapsed.archive,false);
    assert.equal(elapsed.canEnroll,false);
    assert.throws(()=>view([...flagged,event(6,'offer',charge.until,year)],charge.until),/disabled agreement/);
    assert.throws(()=>view([...flagged,event(6,'resume',received)],received),/Cannot resume/);
    const clear=event(6,'reviewCleared',received,{order:'second'});
    for(const mismatch of [{order:'first'},{agreement:'B'}])
        assert.throws(()=>view([...flagged,{...clear,...mismatch}],received),/matching payment review/);
    const kept=view([...flagged,clear,clear],received);
    assert.equal(kept.status,'ending');
    assert.equal(kept.renewal,false);
    assert.equal(view([...flagged,{...clear,at:charge.until}],charge.until).canEnroll,kind==='cancel');
    for(const reversal of ['refund','chargeback']){
        const old=event(6,reversal,received,{order:'first'});
        assert.deepEqual(view([...flagged,old],received).review,review);
        const undone=view([...flagged,old,{...old,seq:7,order:'second'}],received);
        assert.equal(undone.archive,false);
        assert.ok(!undone.review && !undone.renewal);
    }
    const confirmed=[...pending,delayed];
    const waiting=view(pending,received);
    assert.equal(waiting.archive,false);
    assert.equal(waiting.canEnroll,false);
    const term=view(confirmed,received);
    assert.equal(term.status,'ending');
    assert.equal(term.renewal,false);
    assert.equal(term.paidAt,end);
    assert.equal(term.reportedAt,received);
    assert.equal(term.paidThrough,secondEnd);
    assert.equal(term.canEnroll,false);
    assert.equal(view(confirmed,secondEnd).archive,false);
    assert.equal(view(confirmed,secondEnd).canEnroll,kind==='cancel');
    // A resend with a new receipt time, even for an older order, cannot
    // move the original dates or displace a more recent paid term.
    for(const e of [delayed,paid]){
        const again={...e,seq:6,at:'2028-03-09T00:00:00Z'};
        assert.deepEqual(view([...confirmed,again],again.at),term);
    }
    assert.throws(()=>view([...confirmed,{...delayed,seq:6,paidAt:stoppedAt}],received),/Conflicting payment date/);
    assert.throws(()=>view([...pending,{...delayed,paidAt:start}],received),/verified interval/);
    assert.throws(()=>view([...pending,{...delayed,at:end}],received),/Out-of-order/);
    assert.throws(()=>view([...pending,{...delayed,until:'2028-04-07T00:00:00Z'}],received),/paid term/);
    // No retroactive unlock if a missed report is finally reconciled
    // after the exclusive endpoint has passed.
    const expired=view([...pending,{...delayed,at:secondEnd}],secondEnd);
    assert.equal(expired.archive,false);
    assert.equal(expired.paidThrough,secondEnd);
    assert.equal(expired.renewal,false);
    assert.equal(expired.canEnroll,kind==='cancel');
}
const paidLate={...paid,at:'2028-02-08T00:00:00Z',paidAt:start};
const reportedLate=view([offer,approve,paidLate],paidLate.at);
assert.equal(reportedLate.paidThrough,end);
assert.equal(reportedLate.renewal,true);
assert.equal(reportedLate.archive,true);
assert.throws(()=>view([offer,{...approve,at:'2028-02-02T00:00:00Z'},paidLate],paidLate.at),/verified interval/);
assert.throws(()=>view([offer,approve,{...paid,paidAt:'2028-02-02T00:00:00Z'}]),/verified interval/);
for(const bad of [null,'2028-02-01','2028-02-30T00:00:00Z',123])
    assert.throws(()=>view([offer,approve,{...paid,paidAt:bad}]),/UTC/);
const annualLate=[...switched.slice(0,-1),{...switched.at(-1),paidAt:end,at:received}];
assert.equal(view(annualLate,received).paidThrough,'2029-03-01T00:00:00Z');
assert.equal(view(annualLate,received,false).paidAt,undefined);
console.log('Passed delayed receipts, cancelled and closed terms, expiry, retries and conflicting payment dates.');

// The UI and CLI share replay(). Exercise the available action list as well as
// ledger consistency. No browser or platform libraries are required here.
const {ArchiveScenario,termEnd}=require('./ArchiveModel.js');
const test=new ArchiveScenario();
const step=(action,status,archive=false)=>{
    const v=test.act(action);
    assert.equal(v.status,status,action);
    assert.equal(v.archive,archive,action);
    assert.ok(v.baseGame && v.journal && !v.multiplayerPaywall);
    return v;
};
assert.equal(termEnd('2028-01-31T12:00:00Z','monthly'),'2028-02-29T12:00:00Z');
assert.equal(termEnd('2028-02-29T12:00:00Z','annual'),'2029-02-28T12:00:00Z');
assert.ok(step('base','no agreement').dismissed);
assert.equal(test.events.length,0);
step('compare','no agreement');
step('monthly','awaiting approval');
assert.throws(()=>test.act('settle'),/Unavailable/);
step('deny','no agreement');
step('monthly','awaiting approval');
step('approve','awaiting settlement');
step('offline','offline');
assert.throws(()=>test.act('settle'),/Unavailable/);
step('online','awaiting settlement');
step('settle','active',true);
const borrower=step('guest','borrower');
assert.equal(borrower.plan,null);
assert.equal(borrower.paidThrough,null);
assert.ok(!borrower.charge && !borrower.renewal);
assert.throws(()=>test.act('cancel'),/Unavailable/);
step('owner','active',true);
assert.equal(step('renew','active',true).paidThrough,'2028-03-31T12:00:00Z');
assert.throws(()=>test.act('annual'),/Unavailable/);
step('cancel','ending',true);
assert.throws(()=>test.act('annual'),/Unavailable/);
step('resume','active',true);
step('end','expired');
step('fail','payment failed');
assert.throws(()=>test.act('monthly'),/Unavailable/);
assert.equal(step('recover','active',true).paidThrough,'2028-05-02T12:00:00Z');
step('refund','reversed');
assert.throws(()=>test.act('annual'),/Unavailable/);
assert.equal(step('billingActive','reversed').renewal,true);
assert.throws(()=>test.act('base'),/Unavailable/);
assert.equal(step('cancel','reversed').renewal,false);
step('base','reversed');
step('compare','reversed');
step('annual','awaiting approval');
step('approve','awaiting settlement');
assert.equal(step('settle','active',true).paidThrough,'2029-04-02T12:00:00Z');
step('chargeback','reversed');
assert.equal(step('cancel','reversed').canEnroll,true);
step('reset','no agreement');
step('monthly','awaiting approval');
step('approve','awaiting settlement');
assert.equal(step('cancel','awaiting settlement').cancelled,true);
step('offline','offline');
step('online','awaiting settlement');
assert.equal(step('settle','ending',true).renewal,false);
step('end','expired');
step('annual','awaiting approval');
step('approve','awaiting settlement');
step('cancel','awaiting settlement');
step('deny','expired');
step('annual','awaiting approval');
step('approve','awaiting settlement');
step('close','awaiting settlement');
step('settle','ending',true);
assert.throws(()=>test.act('resume'),/Unavailable/);
step('end','closed');
step('reset','no agreement');
step('monthly','awaiting approval');
step('approve','awaiting settlement');
step('settle','active',true);
step('end','expired');
assert.equal(step('cancel','awaiting settlement').dueRenewal,true);
assert.equal(step('settle','ending',true).paidThrough,'2028-03-31T12:00:00Z');
step('reset','no agreement');
assert.equal(test.events.length,0);
step('monthly','awaiting approval');
step('approve','awaiting settlement');
step('settle','active',true);
step('cancel','ending',true);
step('end','expired');
step('annual','awaiting approval');
step('approve','awaiting settlement');
assert.equal(step('settle','active',true).paidThrough,'2029-02-28T12:00:00Z');
step('close','ending',true);
assert.throws(()=>test.act('resume'),/Unavailable/);
step('end','closed');
assert.throws(()=>test.act('annual'),/Unavailable/);
console.log('Passed calendar boundaries, plan changes, opt-out, family isolation, service recovery and closure.');

// A confirmed reversal during wind-down must be distinct from expiry.
// Cover an existing annual term and a monthly renewal reported after closure.
for(const plan of ['annual','monthly'])for(const kind of ['refund','chargeback']){
    const run=new ArchiveScenario();
    for(const action of [plan,'approve','settle'])run.act(action);
    if(plan==='monthly')for(const action of ['end','wait','close','late'])run.act(action);
    else for(const action of ['cancel','close'])run.act(action);
    const before=run.snapshot();
    assert.ok(before.closed && before.archive && before.paidThrough>run.at && !before.reversal);
    assert.equal(before.renewal,false);
    const after=run.act(kind);
    assert.deepEqual(after.reversal,{kind,at:run.at});
    assert.equal(after.status,'closed');
    assert.equal(after.paidThrough,null);
    assert.equal(after.settledOrder,before.charge.order);
    assert.ok(after.baseGame && after.journal && !after.multiplayerPaywall);
    assert.ok(!after.archive && !after.canEnroll && !after.renewal);
    for(const action of ['renew','resume','annual','monthly','refund','chargeback','end'])
        assert.throws(()=>run.act(action),/Unavailable/);
    for(const action of ['guest','offline']){
        const hidden=run.act(action);
        assert.ok(!hidden.reversal && !hidden.charge && !hidden.archive);
        assert.deepEqual(run.act(action==='guest'?'owner':'online'),after);
    }
    // A late duplicate cannot change the original report time or restore service.
    const retry={...run.events.at(-1),seq:run.events.length+1,at:before.paidThrough};
    const receipt={...before.charge,seq:retry.seq+1,at:before.paidThrough};
    const replayed=replay('fixture',[...run.events,retry,receipt],before.paidThrough,true);
    assert.deepEqual(replayed.reversal,after.reversal);
    assert.ok(!replayed.archive && !replayed.canEnroll && !replayed.renewal);
}
console.log('Passed full reversals during wind-down, delayed renewals, duplicate reports and owner privacy.');

for(const action of ['cancel','close']){
    const run=new ArchiveScenario();
    for(const act of ['monthly','approve','settle','end','wait'])run.act(act);
    assert.equal(run.at,'2028-03-02T12:00:00Z');
    assert.equal(run.snapshot().archive,false);
    assert.throws(()=>run.act('wait'),/Unavailable/);
    assert.equal(run.act(action).canEnroll,false);
    const v=run.act('late');
    assert.equal(v.charge.paidAt,'2028-02-29T12:00:00Z');
    assert.equal(v.reportedAt,'2028-03-05T12:00:00Z');
    assert.equal(v.paidThrough,'2028-03-31T12:00:00Z');
    assert.equal(v.renewal,false);
    assert.equal(run.act('guest').settledOrder,null);
    assert.equal(run.act('owner').paidThrough,v.paidThrough);
    assert.equal(run.act('end').canEnroll,action==='cancel');
}
const recovery=new ArchiveScenario();
for(const act of ['monthly','approve','settle','end','wait'])recovery.act(act);
assert.equal(recovery.act('renew').paidThrough,'2028-04-02T12:00:00Z');
assert.equal(recovery.act('renew').paidThrough,'2028-05-02T12:00:00Z');
const annualReview=new ArchiveScenario();
for(const act of ['annual','approve','settle','end','wait','chargeback','late'])annualReview.act(act);
assert.equal(annualReview.snapshot().paidThrough,'2030-01-31T12:00:00Z');
assert.equal(annualReview.snapshot().renewal,null);
for(const act of ['renew','resume','monthly','annual'])assert.throws(()=>annualReview.act(act),/Unavailable/);
assert.equal(annualReview.act('cancel').archive,true);
assert.equal(annualReview.act('end').canEnroll,true);
console.log('Passed leap-day payment through the March cancellation and the separate late-payment calendar.');

// A deterministic walk through the offered controls catches stale actions
// after interrupted renewals, plan switches, account changes and closure.
for(let seed=1;seed<=100;seed++){
    const run=new ArchiveScenario();
    let random=seed;
    for(let step=0;step<90;step++){
        let choices=run.actions();
        if(choices.length>4)choices=choices.filter(action=>!['reset','close'].includes(action));
        random=(Math.imul(random,1664525)+1013904223)>>>0;
        const action=choices[random%choices.length];
        const prior=run.events.length;
        const state=run.act(action);
        assert.ok(state.baseGame && state.journal && !state.multiplayerPaywall);
        if(state.archive)assert.ok(state.paidThrough>run.at && !state.canEnroll);
        if(state.renewal!==false)assert.equal(state.canEnroll,false);
        if(state.cancelled || state.closed)assert.equal(state.renewal,false);
        if(state.status==='reversed'){
            assert.equal(state.archive,false);
            assert.equal(state.canEnroll,state.renewal===false);
        }
        if(run.guest || !run.online){
            assert.equal(state.archive,false);
            assert.equal(state.paidThrough,null);
            assert.equal(run.events.length,prior);
        }
    }
}
console.log('Passed 9,000 reproducible UI model transitions.');
