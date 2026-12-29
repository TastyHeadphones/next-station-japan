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
    transfer:'solo',expectation:'passenger',return7:'unanswered',issue:'none',price:'none',intent:'none',...options});
const create=(rows,reach={})=>p.validateStudy({...empty,rows,reach:{...empty.reach,...reach}});
const pilot=Array.from({length:30},(_,i)=>row(i,{transfer:i<24?'solo':'helped',expectation:i<27?'passenger':'unknown'}));
const check=(rows,reach)=>p.analyze(create(rows,reach));
assert.equal(check(pilot).pilot,'met');
assert.equal(check(pilot.slice(0,29)).pilot,'collect');
assert.equal(check(pilot.map(r=>({...r,language:'ja'}))).pilot,'collect');
assert.equal(check([...pilot,row(30,{transfer:'missed'})]).pilot,'review');
assert.equal(check(pilot).a.revisit.ci,null);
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
    row(1000*j+i,{cohort:'demo',price,intent:i>=100?'unanswered':i<(j===3?high:low)?'yes':'no'})));
assert.equal(check(prices(35,90)).preference,'higher');
assert.equal(check(prices(90,20)).preference,'lower');
assert.equal(check(prices(60,40)).preference,'unclear');
assert.equal(check(prices(35,90,300)).preference,'unclear');
assert.equal(check(prices(35,90).slice(1)).preference,'collect');
assert.deepEqual(check(prices(50,50,100)).offers[0].missing,[.25,.75]);
assert.deepEqual(p.load('\uFEFF'+p.csv(both)),create(both));
assert.deepEqual(p.load(JSON.stringify(create(both,reach))),create(both,reach));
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
console.log('Passed consent-safe schema, CSV and JSON, isolation, cohort boundaries, uncertainty, nonresponse, demand and Revenue.html parity.');
