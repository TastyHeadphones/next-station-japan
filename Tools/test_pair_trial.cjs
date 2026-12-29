'use strict';
const test=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const vm=require('node:vm');
const m=require('./PairTrialModel.js');
const {blank,change,summarize,dump,load,replacement}=m;
const start=(d=blank(),i=0)=>change(change(d,i,'assign'),i,'start',true);
const set=(d,k,v,i=0)=>change(d,i,'set',k,v);
const all=(d,i=0,meet='second')=>m.fields.filter(k=>k!=='again').reduce((t,k)=>set(t,k,k==='meet'?meet:'yes',i),d);
const round=d=>assert.deepEqual(load(dump(d)),d);
function totals(d){
  const s=summarize(d);
  assert.equal(s.successes+s.failures+s.unknown,8);
  for(const c of Object.values(s.checks))assert.equal(c.yes+c.no+c.unknown,8);
  round(d);
}

test('Starts empty without data, example sessions or inferred outcomes',()=>{
  const b=blank(),s=summarize(b);
  assert.equal(s.started,0);assert.equal(s.evaluated,0);assert.equal(s.unknown,8);
  assert.equal(s.assigned,0);assert.equal(s.blocked,false);assert.equal(s.active,-1);
  for(const check of Object.values(s.checks))assert.deepEqual(check,{yes:0,no:0,unknown:8});
  totals(b);
});

test('One independent observation at a time and manual permission from both people',()=>{
  const b=blank(),a=change(b,0,'assign');
  assert.equal(summarize(b).assigned,0);
  assert.throws(()=>change(b,0,'start',true));
  assert.throws(()=>change(a,0,'assign'));
  for(const permission of [false,1,'true',undefined])assert.throws(()=>change(a,0,'start',permission));
  const live=change(a,0,'start',true);
  assert.throws(()=>start(live,1));
  assert.throws(()=>change(live,0,'close'));
  for(const i of [-1,'0',1.2,8,NaN])assert.throws(()=>change(b,i,'assign'));
  const absent=change(a,0,'miss');
  assert.equal(summarize(absent).started,0);assert.equal(summarize(absent).missed,1);
  assert.throws(()=>change(absent,0,'start',true));
  totals(a);totals(live);totals(absent);
});

test('Unassisted meeting through 120 seconds passes, all other observed results fail',()=>{
  for(const key of Object.keys(m.meetings)){
    const d=all(start(),0,key);
    assert.equal(summarize(d).evaluated,0);
    if(key==='unknown'){assert.throws(()=>change(d,0,'close'));continue;}
    const done=change(d,0,'close'),s=summarize(done);
    assert.equal(s.successes,['first','second'].includes(key)?1:0);
    assert.equal(s.evaluated,1);assert.equal(s.checks.again.unknown,8);
    assert.throws(()=>set(done,'ride','no'));
    totals(done);
  }
});

test('Eight closed slots, no repeat-trip pressure, no replacement pair',()=>{
  let d=blank();
  for(let i=0;i<8;i++){
    d=change(set(all(start(d,i),i),'again',i%2?'yes':'no',i),i,'close');
    totals(d);
  }
  const s=summarize(d);
  assert.equal(s.successes,8);assert.equal(s.started,8);assert.equal(s.unknown,0);
  assert.deepEqual(s.checks.again,{yes:4,no:4,unknown:0});
  assert.throws(()=>start(d));
});

test('Known failure closes early, lost results remain partial, withdrawal deletes answers',()=>{
  let d=change(set(start(),'invite','no'),0,'close');
  d=change(set(start(d,1),'invite','yes',1),1,'lost');
  const before=summarize(d);
  assert.equal(before.failures,1);assert.equal(before.unknown,7);assert.equal(before.lost,1);
  assert.deepEqual(before.checks.invite,{yes:1,no:1,unknown:6});
  const removed=change(d,1,'withdraw'),s=summarize(removed);
  assert.deepEqual(removed.slots[1],{phase:'withdrawn'});
  assert.equal(s.started,2);assert.equal(s.withdrawn,1);assert.equal(s.lost,0);
  assert.deepEqual(s.checks.invite,{yes:0,no:1,unknown:7});
  assert.throws(()=>replacement(removed,d));
  assert.throws(()=>change(removed,1,'assign'));
  totals(removed);
});

for(const k of m.critical)test(k+' failure stops sessions even after withdrawal and restore',()=>{
  const d=set(start(),'paired','yes'),stopped=set(d,k,'no');
  assert.equal(summarize(stopped).blocked,true);
  assert.equal(summarize(stopped).failures,1);
  assert.throws(()=>start(stopped,1));
  const withdrawn=change(stopped,0,'withdraw');
  assert.deepEqual(withdrawn.slots[0],{phase:'withdrawn'});
  const restored=load(dump(withdrawn));
  assert.equal(summarize(restored).evaluated,0);assert.equal(summarize(restored).unknown,8);
  assert.equal(summarize(restored).checks[k].no,0);
  assert.equal(summarize(restored).blocked,true);
  assert.throws(()=>start(restored,2));
  assert.throws(()=>replacement(restored,change(d,0,'withdraw')));
  totals(stopped);totals(restored);
});

test('A late critical report also stops an active observation',()=>{
  const done=change(all(start()),0,'close');
  const interrupted=set(start(done,1),'stop','no');
  assert.equal(interrupted.slots[1].phase,'lost');
  assert.equal(summarize(interrupted).active,-1);
  assert.equal(summarize(interrupted).successes,0);
  assert.equal(summarize(interrupted).blocked,true);totals(interrupted);
});

test('Strict files reject additions, incomplete schemas, invalid states and tampered evidence',()=>{
  const open=start();
  for(const mutate of [
    d=>d.extra='forbidden',d=>d.slots[0].name='x',d=>d.slots[1].notes='x',d=>d.slots.pop(),
    d=>d.slots.push({phase:'empty'}),d=>d.slots[0].permission=false,d=>d.holds.stop='no',
    d=>d.slots[0].ride=1,d=>d.slots[0].meet='__proto__',d=>d.slots[1].phase='constructor',
    d=>d.slots[1]={...d.slots[0]},d=>d.slots[0].phase='closed',d=>d.slots[0].tickets='no',
    d=>delete d.slots[0].again,d=>d.version='another version',d=>d.slots[0].phase='withdrawn'
  ]){
    const bad=load(dump(open));mutate(bad);assert.throws(()=>load(JSON.stringify(bad)));
  }
  for(const x of ['','null','not a trial','{}','[]',' '.repeat(16385)])assert.throws(()=>load(x));
  assert.throws(()=>set(open,'notes','no'));assert.throws(()=>set(open,'meet','yes'));
  assert.throws(()=>change(open,0,'overwrite'));totals(open);
});

test('Offline entry uses local scripts, no network, identifiers, notes or persistent storage',()=>{
  const read=file=>fs.readFileSync(path.join(__dirname,file),'utf8');
  const html=read('PairTrial.html'),js=read('PairTrial.js'),model=read('PairTrialModel.js');
  assert.match(html,/connect-src 'none'/);
  assert.doesNotMatch(html+js+model,/https?:|fetch\(|localStorage|sessionStorage|indexedDB|XMLHttpRequest|sendBeacon|<textarea/);
  assert.deepEqual([...html.matchAll(/<script src="([^"]+)"/g)].map(m=>m[1]),['PairTrialModel.js','PairTrial.js']);
  const browser=vm.createContext({});vm.runInContext(model,browser);
  assert.equal(browser.PairTrialModel.dump(browser.PairTrialModel.blank()),dump(blank()));
  new vm.Script(js);
});

test('Clear and file replacement require confirmation, invalid imports leave the active sheet intact',async()=>{
  const nodes={},dialogs=[];
  const node=id=>nodes[id]??={textContent:'',innerHTML:'',focus(){},scrollIntoView(){}};
  const document={getElementById:node};
  let agree=false;
  const context=vm.createContext({document,PairTrialModel:m,confirm:message=>{dialogs.push(message);return agree;}});
  vm.runInContext(fs.readFileSync(path.join(__dirname,'PairTrial.js'),'utf8'),context);
  const action=name=>node('form').onclick({target:{closest:()=>({dataset:{action:name}})}});
  const upload=text=>node('file').onchange({target:{files:[{size:text.length,text:async()=>text}]}});
  action('assign');node('permission').checked=true;action('start');
  assert.equal(node('phase').textContent,'Observing');
  node('clear').onclick();assert.equal(node('phase').textContent,'Observing');
  await upload(dump(blank()));assert.equal(node('phase').textContent,'Observing');
  await upload('invalid');assert.equal(node('phase').textContent,'Observing');
  assert.equal(dialogs.length,2);
  agree=true;
  await upload(dump(change(blank(),0,'assign')));assert.equal(node('phase').textContent,'Assigned');
  node('clear').onclick();assert.equal(node('phase').textContent,'Unused');
  assert.equal(dialogs.length,4);
});
