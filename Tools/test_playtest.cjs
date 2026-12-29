'use strict';
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const vm=require('node:vm');
const p=require('./PlaytestModel.js');
const empty=p.blank();
const start=p.analyze(empty);
assert.equal(start.net,null);
assert.equal(start.orders,null);
assert.equal(start.a.solo.share,null);
assert.equal(start.b.median,null);
assert.equal(start.preference,'collect');
assert.equal(start.pilot,'collect');
assert.equal(start.demo,'collect');
assert.equal(start.offers[1].gap,null);
assert.equal(p.wilson(0,0),null);
assert.equal(p.wilson(0,20)[0],0);
assert.equal(p.wilson(20,20)[1],1);
assert.ok(Math.abs(p.wilson(50,100)[0]-.40383153)<1e-6);
assert.throws(()=>p.load(JSON.stringify(p.example())));
assert.throws(()=>p.csv(p.example().rows));
const row=(i,options={})=>({row:String(i+1),cohort:'pilot',language:i%2?'ja':'en',minutes:'25',
    transfer:'solo',expectation:'passenger',return7:'unanswered',issue:'none',price:'none',intent:'none',
    start:'free',aid:'signs',second:'unknown',assigned:'none',...options});
const create=(rows,reach={})=>p.validateStudy({...empty,rows,reach:{...empty.reach,...reach}});
const pilot=Array.from({length:30},(_,i)=>row(i,{transfer:i<24?'solo':'helped',expectation:i<27?'passenger':'unknown'}));
const check=(rows,reach)=>p.analyze(create(rows,reach));
assert.equal(check(pilot).pilot,'met');
assert.equal(check(pilot.slice(0,29)).pilot,'collect');
assert.equal(check(pilot.map(r=>({...r,language:'ja'}))).pilot,'collect');
assert.equal(check([...pilot,row(30,{transfer:'missed'})]).pilot,'review');
assert.equal(check(pilot).a.revisit.ci,null);
const guided=Array.from({length:36},(_,i)=>row(i+500,{start:'ticket',transfer:'missed',
    aid:i%3?'guide':'both',second:i%2?'yes':'no'}));
const split=check([...pilot,...guided]);
assert.equal(split.pilot,'met');
assert.equal(split.free.n,30);
assert.equal(split.free.second.share,null);
assert.equal(split.a.paths[0].second.share,.5);
assert.deepEqual(split.a.paths[0].aids.map(x=>x.n),[0,24,12,0,0]);
assert.equal(split.a.paths[0].aids[1].share,0);
assert.equal(split.free.aids[0].share,.8);
for(const aid of ['guide','both','unknown']){
    const mixed=check([{...pilot[0],aid},...pilot.slice(1)]);
    assert.equal(mixed.free.solo.yes,24);
    assert.deepEqual([mixed.free.withoutGuide.yes,mixed.free.withoutGuide.n],[23,30]);
    assert.equal(mixed.pilot,'review');
}
assert.equal(split.a.paths[0].completed.share,0);
assert.equal(check(guided).pilot,'collect');
assert.equal(check(pilot.map(r=>({...r,start:'unknown'}))).pilot,'collect');
const publicRows=Array.from({length:200},(_,i)=>row(i+30,{cohort:'demo',transfer:i<100?'solo':i<140?'helped':'missed',
    minutes:i<100?'0':'50',issue:i<10?'repeat':'none'}));
const both=[...pilot,...publicRows];
const demo=check(both);
assert.equal(demo.b.median,25);
assert.equal(demo.b.early,100);
assert.equal(demo.b.issues.repeat,10);
assert.equal(demo.b.completed.share,.7);
assert.equal(demo.demo,'met');
assert.equal(check(both.slice(0,-1)).demo,'collect');
assert.equal(check([...both,row(500,{cohort:'demo',minutes:'0'})]).demo,'redesign');
for(const [net,status] of [['-1','rethink'],['2999','rethink'],['3000','cap'],['7999','cap'],['8000','met']])
    assert.equal(check([],{net}).reach,status);
const reach={net:'8000',launch:'8000',conversion:'15',other:'0'};
const evidence=check(both,reach);
assert.equal(evidence.orders,1200);
assert.equal(evidence.offers[3].gap,17333);
assert.equal(check([],{...reach,other:''}).orders,null);
assert.equal(check([],{...reach,conversion:'0'}).orders,0);
const revenue=fs.readFileSync(path.join(__dirname,'Revenue.html'),'utf8').match(/<script id="model">([^]*?)<\/script>/)[1];
const {base,defaults}=vm.runInNewContext(revenue+'\n({base,defaults})',{});
for(const o of evidence.offers){
    const original=base({...defaults(),price:Number(o.price),orders:evidence.orders});
    assert.equal(o.breakEven,original.breakEven);
    assert.ok(Math.abs(o.surplus-original.surplus)<1e-6);
}
const prices=(low,high,skips=0)=>p.prices.flatMap((price,j)=>Array.from({length:100+skips},(_,i)=>
    row(1000*j+i,{cohort:'demo',assigned:price,price,intent:i>=100?'unanswered':i<(j===3?high:low)?'yes':'no'})));
assert.equal(check(prices(35,90)).preference,'higher');
assert.equal(check(prices(90,20)).preference,'lower');
assert.equal(check(prices(60,40)).preference,'unclear');
assert.equal(check(prices(35,90,300)).preference,'unclear');
assert.equal(check(prices(35,90).slice(1)).preference,'collect');
assert.deepEqual(check(prices(50,50,100)).offers[0].missing,[.25,.75]);
const exits=Array.from({length:300},(_,i)=>row(i+4500,{cohort:'demo',assigned:'14.99',minutes:'0',transfer:'missed'}));
const attrition=check([...prices(35,90),...exits]);
assert.equal(attrition.preference,'unclear');
const high=attrition.offers[3];
assert.deepEqual([high.assigned,high.shown,high.unseen,high.earlyUnseen,high.blank,high.n],[400,100,300,300,0,100]);
assert.deepEqual(high.missing,[90/400,390/400]);
assert.equal(high.share,.9);
assert.equal(check(exits).offers[3].share,null);
assert.deepEqual(check(exits).offers[3].missing,[0,1]);
assert.equal(check(prices(35,90).map(r=>({...r,assigned:'unknown'}))).preference,'collect');
assert.throws(()=>create([row(0,{cohort:'demo',assigned:'9.99',price:'14.99',intent:'no'})]));
assert.throws(()=>create([row(0,{cohort:'demo',assigned:'none',price:'14.99',intent:'no'})]));
assert.throws(()=>create([row(0,{assigned:'9.99'})]));
assert.throws(()=>create([row(0,{aid:'freeform'})]));
assert.throws(()=>create([row(0,{second:'private'})]));
assert.deepEqual(p.load('\uFEFF'+p.csv(both)),create(both));
assert.deepEqual(p.load(JSON.stringify(create(both,reach))),create(both,reach));
const legacyCols='row,cohort,language,minutes,transfer,expectation,return7,issue,price,intent';
const v1csv=legacyCols+'\n1,pilot,en,25,solo,passenger,no,none,none,none\n2,demo,ja,40,missed,driver,yes,lost,14.99,no';
const legacy=p.load(v1csv);
const old={version:1,reach,rows:legacy.rows.map(r=>Object.fromEntries(legacyCols.split(',').map(k=>[k,r[k]])))};
assert.deepEqual(p.load(JSON.stringify(old)),{...legacy,reach});
assert.equal(legacy.version,2);
assert.deepEqual(legacy.rows.map(r=>[r.start,r.aid,r.second,r.assigned,r.price,r.intent]),[
    ['unknown','unknown','unknown','none','none','none'],['unknown','unknown','unknown','unknown','14.99','no']]);
assert.equal(p.analyze(legacy).offers[3].n,0);
assert.equal(p.analyze(legacy).a.n,1);
assert.equal(p.analyze(legacy).free.n,0);
assert.deepEqual(p.load(p.csv(legacy.rows)),legacy);
assert.throws(()=>p.load(JSON.stringify({...old,email:'x'})));
assert.throws(()=>p.load(JSON.stringify({...old,rows:[{...old.rows[0],id:'x'}]})));
assert.throws(()=>p.load(v1csv.replace('1,pilot','1,staff')));
assert.throws(()=>p.load(v1csv.replace('row,cohort','"row,cohort"')));
const withFollow=(eligible,observed,returned)=>p.validateStudy({...create(both,reach),
    followup:{pilot:{eligible:'30',observed:'30',returned:'0'},demo:{eligible,observed,returned}}});
const tracked=withFollow('150','120','30');
const visits=p.analyze(tracked);
assert.equal(visits.a.followup.known.share,0);
assert.equal(visits.b.followup.known.share,.25);
assert.equal(visits.b.followup.coverage.share,.8);
assert.equal(visits.b.followup.missing,30);
assert.deepEqual(visits.b.followup.bounds,[.2,.4]);
assert.equal(visits.b.revisit.share,null);
assert.equal(p.analyze(withFollow('0','0','0')).b.followup.bounds,null);
assert.deepEqual(p.analyze(withFollow('10','0','0')).b.followup.bounds,[0,1]);
assert.deepEqual(p.load(JSON.stringify(tracked)),tracked);
assert.deepEqual(p.load(p.csv(tracked.rows)).followup,empty.followup);
const removed=p.remove(tracked,'31');
assert.deepEqual(removed.followup.demo,empty.followup.demo);
assert.deepEqual(removed.followup.pilot,tracked.followup.pilot);
assert.equal(tracked.rows.length,230);
assert.equal(removed.rows.length,229);
assert.throws(()=>p.remove(tracked,'99999'));
for(const values of [['3','4','1'],['2','1','2'],['201','200','200'],['1','','0'],['1.2','1','0'],['-1','0','0'],[1,1,1]])
    assert.throws(()=>withFollow(...values));
assert.throws(()=>p.validateStudy({...tracked,followup:{...tracked.followup,id:1}}));
assert.throws(()=>p.validateStudy({...tracked,followup:{...tracked.followup,pilot:{...tracked.followup.pilot,email:'private'}}}));
const maximum=create(Array.from({length:10000},(_,i)=>row(i,{cohort:'demo',minutes:'1440.00',assigned:'14.99',price:'14.99',intent:'unanswered'})));
assert.equal(p.load(JSON.stringify(maximum)).rows.length,10000);
for(const options of [{row:'001'},{row:'0'},{minutes:'-1'},{minutes:'1e4'},{minutes:'x'},{price:'9.99',intent:'yes'},
    {cohort:'demo',price:'7.99'},{intent:'yes'},{name:'private'},{issue:'=1+1'},{language:'fr'},{return7:'maybe'}])
    assert.throws(()=>create([row(1,options)]));
assert.throws(()=>create([row(0),row(0)]));
assert.throws(()=>p.load('name,minutes\nprivate,26'));
assert.throws(()=>p.load(p.csv(both).replace('passenger','unapproved')));
assert.throws(()=>p.load(p.csv([])));
assert.throws(()=>p.load('{bad json'));
assert.throws(()=>p.load(JSON.stringify({...empty,id:'private'})));
assert.throws(()=>create([],{conversion:'101'}));
assert.throws(()=>create([],{launch:'-1'}));
console.log('Passed schema v2, v1 migration, 10k-row backup, cohort splits, repeat visits, attrition, uncertainty, demand and Revenue.html parity.');
