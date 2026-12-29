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
assert.equal(view([offer,approve,event(3,'cancel')]).canEnroll,true);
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
assert.equal(view([...series,event(4,'failed',end)],end).status,'payment failed');
assert.equal(view([...series,event(4,'failed',end),{...renew,seq:5}],end).archive,true);
assert.throws(()=>view([...series,event(4,'offer',start,year)]),/Conflicting/);
assert.throws(()=>view([...series,cancel,event(5,'offer',start,year)]),/Conflicting/);
const switched=[...series,cancel,event(5,'offer',end,year),event(6,'approve',end,year),
    event(7,'settled',end,{...year,order:'annual',until:'2029-03-01T00:00:00Z'})];
assert.equal(view(switched,end).plan,'annual');
for (const kind of ['refund','chargeback']) {
    const reversed=[...series,event(4,kind,start,{order:'first'})];
    assert.equal(view(reversed).archive,false);
    assert.equal(view([...reversed,{...paid,seq:5}]).archive,false);
    assert.throws(()=>view([...series,event(4,kind,start,{order:'unknown'})]),/Unknown reversal/);
    assert.equal(view([...switched,event(8,kind,end,{order:'first'})],end).archive,true);
    assert.equal(view([...switched,event(8,kind,end,{agreement:'B',order:'annual'})],end).archive,false);
}
const closed=[...series,event(4,'close')];
assert.equal(view(closed).archive,true);
assert.equal(view(closed).renewal,false);
assert.equal(view(closed,end).status,'closed');
assert.throws(()=>view([...closed,event(5,'offer',end,year)],end),/disabled/);
assert.equal(sample().at(-1).status,'closed');
console.log('Passed simulated offers, renewals, switches, expiry, offline, reversals, report replay and closure.');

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
step('base','reversed');
step('compare','reversed');
step('annual','awaiting approval');
step('approve','awaiting settlement');
assert.equal(step('settle','active',true).paidThrough,'2029-04-02T12:00:00Z');
step('chargeback','reversed');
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
        if(state.renewal)assert.equal(state.canEnroll,false);
        if(run.guest || !run.online){
            assert.equal(state.archive,false);
            assert.equal(state.paidThrough,null);
            assert.equal(run.events.length,prior);
        }
    }
}
console.log('Passed 9,000 reproducible UI model transitions.');
