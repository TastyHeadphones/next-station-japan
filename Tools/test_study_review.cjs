'use strict';
// Synthetic fixtures only. Use the actual source exporters for compatibility.
const assert=require('node:assert/strict');
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const model=require('./StudyReviewModel.js'),walk=require('./PlaytestModel.js'),pair=require('./PairTrialModel.js');
const revenueSource=fs.readFileSync(path.join(__dirname,'Revenue.html'),'utf8').match(/<script id="model">([^]*?)<\/script>/)[1];
const revenue=vm.runInNewContext(revenueSource+'\n({paidRows,defaults})');
const paid=(x={},p={})=>revenue.paidRows({...revenue.defaults(),...p},x).map(r=>r.join(',')).join('\r\n');
const close=(a,b)=>assert.ok(Math.abs(a-b)<1e-9);
const blankStudy=model.walk(JSON.stringify(walk.blank()));
assert.equal(blankStudy.demo,'collect');
assert.equal(blankStudy.net,null);
assert.equal(blankStudy.demoFollow,null);
assert.throws(()=>model.walk(JSON.stringify(walk.example())));
assert.throws(()=>model.walk('row,language'));
const synthetic={...walk.blank(),reach:{...walk.blank().reach,net:'8000'}};
for(let i=0;i<230;i++){
    synthetic.rows.push({row:String(987654-i),cohort:i<30?'pilot':'demo',language:i%2?'ja':'en',
        minutes:'25',transfer:i<24||i>=30&&i<170?'solo':'missed',expectation:i<27?'passenger':'unknown',
        return7:'yes',issue:'none',price:'none',intent:'none',start:'free',aid:'signs',second:'unknown',assigned:'none'});
}
synthetic.followup.demo={eligible:'40',observed:'30',returned:'12'};
const s=model.walk(JSON.stringify(synthetic));
assert.equal(s.demo,'met');assert.equal(s.pilot,'met');assert.equal(s.reach,'met');
assert.equal(s.complete,140);assert.equal(s.unaided,24);
assert.deepEqual(s.demoFollow,{eligible:40,observed:30,returned:12,bounds:[.3,.55]});
assert.equal(s.secondKnown,0);
assert.doesNotMatch(JSON.stringify(s),/987654|rows|language|unknown|cohort/);
synthetic.followup.demo.observed='41';
assert.throws(()=>model.walk(JSON.stringify(synthetic)));
const uncertain=model.companions(pair.dump(pair.blank()));
assert.equal(uncertain.unknown,8);
assert.equal(uncertain.successful,0);
let trial=pair.change(pair.blank(),0,'assign');
trial=pair.change(trial,0,'start',true);
trial=pair.change(trial,0,'set','stop','no');
trial=pair.change(trial,0,'withdraw');
const held=model.companions(pair.dump(trial));
assert.equal(held.privacyHold,true);assert.equal(held.withdrawn,1);
assert.equal(held.obstacles.length,0);
assert.doesNotMatch(JSON.stringify(held),/slots|phase|permission/);
assert.equal(model.next({study:s,pairs:held},{state:'repeat'})[0],'Stop paired sessions');
assert.throws(()=>model.companions('{"version":2,"rows":[]}'));
trial=pair.blank();
for(let i=0;i<8;i++){
    trial=pair.change(trial,i,'assign');trial=pair.change(trial,i,'start',true);
    for(const field of pair.fields)trial=pair.change(trial,i,'set',field,field==='meet'?'first':'yes');
    trial=pair.change(trial,i,'close');
}
const free=model.companions(pair.dump(trial));
assert.equal(free.successful,8);
assert.equal(model.next({study:s,pairs:free})[0],'Paid demand remains unverified');
assert.match(model.next({study:s,pairs:uncertain})[0],/companion/);
assert.match(model.next({study:{...s,demo:'review'},pairs:free})[0],/demo/);
trial=pair.change(trial,4,'set','tickets','no');
assert.equal(model.companions(pair.dump(trial)).ticketHold,true);
const inputs={eligible0:1000,unknown0:0,bought0:260,reversed0:20,gross0:2000,returned0:150,
    eligible1:1000,unknown1:0,bought1:270,reversed1:10,gross1:3100,returned1:115,
    nextCash:4000,handling:.4,extra0:1000,extra1:1000,reach:25000,reviewUSD0:true,reviewUSD1:true,comparable:true};
const report=paid(inputs),e=model.revenue(report);
assert.equal(e.status,'challenger');
assert.equal(model.revenue(paid({...inputs,reviewUSD0:false})).status,'descriptive');
// An above-list USD total must have an explicit review on its own cohort.
// Legacy reports with ordinary dollar totals still work without new rows.
const above=paid({...inputs,returned0:210,reviewUSD0:true});
assert.equal(model.revenue(above).arms[0].kept,240);
const legacy=above.split('\r\n').filter(r=>!/,(reviewedUSD|keptOverList|reversedOverList),/.test(r)).join('\r\n');
assert.throws(()=>model.revenue(legacy),/above-list USD/);
assert.throws(()=>model.revenue(above.replace('reviewedUSD,1','reviewedUSD,0')),/above-list USD/);
assert.throws(()=>model.revenue(above.replace('reversedOverList,10.2','reversedOverList,10')));
assert.throws(()=>model.revenue(report+'\r\n$9.99 calculation,reviewedUSD,1'));
assert.equal(model.revenue(paid({...inputs,gross1:1100})).status,'baseline');
assert.equal(model.revenue(paid({...inputs,gross1:1800})).status,'overlap');
const unresolved=paid({...inputs,unknown0:100},{refundValue:11.76470588});
assert.equal(model.revenue(unresolved).status,'overlap');
assert.throws(()=>model.revenue(unresolved.replace('status,overlap','status,challenger')));
assert.equal(model.revenue(paid(inputs,{returns:100})).arms[0].budget,null);
assert.equal(model.revenue(paid(inputs,{returns:0})).arms[0].stage,Math.ceil(4000/(9.99*.8*.85*.92*.7-.4)));
assert.equal(model.revenue(paid(inputs,{share:0})).status,'insufficient');
assert.equal(e.arms[0].kept,240);assert.equal(e.arms[1].n,1000);
assert.equal(e.extra,4000);assert.equal(e.arms[0].stage,1104);assert.equal(e.arms[1].stage,828);
assert.equal(e.budget,105100);
assert.equal(e.arms[0].budget,28741);
assert.equal(model.revenue(paid()).arms[0].state,'empty');
assert.equal(model.revenue(paid({eligible0:200})).arms[0].state,'incomplete');
assert.equal(model.revenue(paid({handling:.4})).extra,null);
assert.equal(model.revenue(paid({nextCash:500},{share:0})).arms[0].stage,null);
assert.equal(model.revenue(paid({},{cash:0,time:0})).budget,0);
assert.equal(model.revenue(paid({...inputs,unknown0:100})).arms[0].unknown,100);
assert.equal(model.next({study:s,pairs:free,paid:e},{state:'repeat'})[0],'Plan an independent replication');
assert.equal(model.next({study:s,pairs:free,paid:model.revenue(paid({...inputs,comparable:false}))})[0],'Keep individual offers separate');
assert.equal(model.next({paid:model.revenue(paid({},{share:0}))})[0],'Revisit costs before spending');
for(const corrupt of ['Scenario,Metric,Value',report+'\nComparison,status,empty',report.replace('kept,240','kept,239'),
    report.replace('breakEven,28741','breakEven,28000'),report.replace('eligible,1000','eligible,-1'),
    report.replace('status,challenger','status,baseline'),report.replace('handlingPerReversal,0.4','handlingPerReversal,80'),
    report.replace('Scenario,returns,8','Scenario,returns,100'),report.replace('Scenario,refundValue,8','Scenario,refundValue,11'),
    report.replace('Scenario,discount,15','Scenario,discount,35'),
    report.replace('target,100000','target,=test'),report.replace('incrementalBreakEven,1104','incrementalBreakEven,1')]){
    assert.throws(()=>model.revenue(corrupt));
}
const p=model.plan({target:500,gain:10,loss:500});
const protocol=JSON.parse(model.dumpPlan(p));
assert.deepEqual(model.loadPlan(model.dumpPlan(p)),p);
assert.throws(()=>model.loadPlan(JSON.stringify({...protocol,user:'unwanted'})));
assert.throws(()=>model.loadPlan(JSON.stringify({...protocol,windowDays:7})));
assert.throws(()=>model.loadPlan(JSON.stringify({...protocol,centsPerSeat:[1299,999]})));
assert.throws(()=>model.loadPlan('no'));
for(const patch of [{target:1},{target:1.5},{target:100001},{loss:10000},{loss:-1},{gain:0},{gain:NaN}]){
    assert.throws(()=>model.plan({...p,...patch}));
}
const a={n:500,unknown:0,two:100,one:30,reversed:10,proceeds:110000,support:10000,known:80,returned:50};
const b={...a,two:180,one:10,proceeds:135000,known:110};
const high=model.compare(p,[a,b]);
assert.equal(high.state,'repeat');
assert.equal(high.arms[0].kept,230);
assert.equal(high.arms[0].zero,370);
close(high.arms[0].perPair,200);close(high.delta,50);
assert.deepEqual(high.arms[0].joint,[.1,.14]);
assert.ok(high.band[0]>-.05);
assert.equal(model.compare(p,[a,{...b,proceeds:115000}]).state,'repeat');
assert.equal(model.compare(p,[a,{...b,proceeds:114999}]).state,'hold');
assert.equal(model.compare(p,[a,{...a,proceeds:135000}]).state,'uncertain');
assert.equal(model.compare(p,[a,{...b,n:499}]).state,'collect');
assert.equal(model.compare(p,[null,b]).state,'collect');
assert.equal(model.compare(p,[a,{...b,two:1,one:130,known:0,returned:0}]).state,'hold');
const missing=model.compare(p,[a,{...b,unknown:12,known:null,returned:null}]);
assert.equal(missing.state,'unresolved');
assert.equal(missing.arms[1].perPair,null);
assert.equal(missing.delta,undefined);
assert.deepEqual(missing.arms[1].joint,[0,192/500]);
for(const patch of [{n:501},{two:471},{one:401},{unknown:371},{reversed:771},{known:101},{returned:81},
    {returned:null},{known:null},{one:0,two:0,known:0,returned:0},{support:-1},{proceeds:NaN},{proceeds:230*999+1},{unknown:.1}]){
    assert.throws(()=>model.compare(p,[{...a,...patch},b]));
}
console.log('Evidence review passed. Source validation, privacy holds, fixed denominators, missing outcomes, signed differences and next steps checked.');
