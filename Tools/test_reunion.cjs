'use strict';
const test=require('node:test'),assert=require('node:assert/strict'),m=require('./Reunion.js');
const fixture=(compare=false,price=999)=>m.plan(compare,price,()=>.34);
const start=d=>m.change(d,m.first(d),'start',true);
const set=(d,k,v)=>m.change(d,m.first(d),'set',k,v);
const all=d=>Object.keys(m.checks).reduce((d,k)=>set(d,k,'yes'),start(d));
const finish=d=>m.change(d,m.first(d),'finish');
const restore=d=>m.load(m.dump(d));
const clone=d=>JSON.parse(JSON.stringify(d));
test('balanced shuffled blocks, empty study with fixed denominators, implicit disclosure refused',()=>{
  for(const compare of [true,false]){
    const d=fixture(compare),n=compare?16:8,s=m.summary(d);
    assert.equal(s.all.n,n);assert.equal(s.all.assigned,0);assert.equal(s.all.unknown,n);
    assert.deepEqual(restore(d),d);
    for(const i of [0,n/2]){
      assert.equal(new Set(d.rows.slice(i,i+n/2).map(r=>r.arm+r.route+r.late)).size,n/2);
    }
    assert.throws(()=>m.change(d,0,'start'));
    assert.throws(()=>m.change(d,0,'start','true'));
    assert.throws(()=>m.change(d,1,'start',true));
    assert.throws(()=>m.change(start(d),1,'miss'));
    assert.throws(()=>finish(start(d)));
    assert.throws(()=>set(start(d),'kept','no'));
    assert.deepEqual(restore(start(d)),start(d));
  }
});
test('correct platform, same train and individual stamps are separate requirements',()=>{
  for(const [k,v] of [['same','no'],['both','no'],['met','no'],['unaided','help'],['unaided','move'],['unaided','both']]){
    const closed=finish(set(all(fixture()),k,v));
    const s=m.summary(closed).all;
    assert.equal(s.failed,1);assert.equal(s.no[k],1);
    assert.equal(s.passed,0);assert.equal(s.unknown,7);
  }
  const declined=finish(set(start(fixture()),'paired','no'));
  assert.equal(m.summary(declined).all.failed,1);
  assert.throws(()=>set(set(start(fixture()),'paired','no'),'split','yes'));
  assert.throws(()=>set(set(start(fixture()),'split','no'),'met','yes'));
});
test('durations include confirmed meetings only and never infer missing values',()=>{
  let d=fixture();
  assert.throws(()=>set(start(d),'elapsed',100));
  for(const invalid of [Infinity,NaN,-1,.5,'1','',1201,true])assert.throws(()=>set(all(d),'after',invalid));
  assert.throws(()=>set(set(all(d),'elapsed',105),'after',106));
  for(const [elapsed,after] of [[200,0],[360,100],[312,120],[241,null]]){
    d=finish(set(set(all(d),'elapsed',elapsed),'after',after));
  }
  const lost=m.change(set(set(set(start(d),'split','yes'),'met','yes'),'elapsed',505),4,'lost');
  const s=m.summary(lost).all;
  assert.deepEqual(s.elapsed,{median:276.5,n:4});
  assert.deepEqual(s.after,{median:100,n:3});
  assert.equal(s.passed,4);
  const reset=set(set(all(lost),'after',42),'met','unknown');
  assert.equal(reset.rows[5].after,null);
});
test('locked plan, joint optional intent and closures retain the denominator',()=>{
  let d=fixture(false,0);
  assert.throws(()=>set(all(d),'intent','two'));
  d=fixture();
  for(const intent of ['two','zero','one','two'])d=finish(set(all(d),'intent',intent));
  d=m.change(d,4,'miss');
  d=m.change(set(start(d),'barrier','passage'),5,'lost');
  d=m.change(d,0,'withdraw');
  assert.deepEqual(Object.keys(d.rows[0]).sort(),['arm','late','route','status']);
  assert.throws(()=>m.change(d,0,'start',true));
  const s=m.summary(restore(d)).all;
  assert.equal(s.finished,6);assert.equal(s.unknown,5);assert.equal(s.assigned,6);
  assert.deepEqual(s.intent,{two:1,one:1,zero:1,unknown:5});
  assert.equal(s.barriers.passage,1);
});
test('early or late safety hold ends active study, survives deletion and rejects stale imports',()=>{
  for(const k of m.critical){
    const d=start(finish(all(fixture())));
    const held=m.change(d,0,'hold',k);
    assert.equal(held.rows[1].status,'lost');
    const erased=m.change(held,0,'withdraw');
    assert.equal(m.summary(restore(erased)).verdict,'Stop all sessions');
    assert.throws(()=>m.replace(erased,d));
    assert.throws(()=>m.replace(erased,held));
    assert.throws(()=>start(erased));
    assert.throws(()=>m.change(erased,2,'miss'));
    assert.equal(m.summary(m.change(start(fixture()),0,'hold',k)).all.failed,1);
    const edited=clone(held);edited.holds[k]=false;
    assert.throws(()=>m.validate(edited));
  }
});
test('pilot decision waits until fixed endpoint and never implies a purchase',()=>{
  for(const [guide,standard,expected] of [[6,4,'Investigate'],[7,8,'No observed'],[7,7,'No observed'],[8,7,'Check']]){
    let d=fixture(true);const passed={guide,standard};
    for(let i=0;i<16;i++){
      assert.equal(m.summary(d).verdict,'Continue observation');
      if(passed[d.rows[i].arm]-->0)d=finish(all(d));
      else d=finish(set(start(d),'paired','no'));
    }
    assert.ok(m.summary(d).verdict.startsWith(expected));
    assert.equal(m.summary(d).guide.passed,guide);
    assert.equal(m.summary(d).standard.passed,standard);
    assert.deepEqual(m.replace(null,restore(d)),d);
  }
});
test('never accept unsupported fields, corrupted backups, skipped slots or swapped plans',()=>{
  const d=finish(all(fixture(true)));
  for(const bad of ['',null,'[]','{}','{','x'.repeat(32769)])assert.throws(()=>m.load(bad));
  for(const mutate of [v=>v.rows.shift(),v=>v.rows[0].id='no',v=>v.email='no',
    v=>v.rows[0].intent='anything',v=>v.rows[0].elapsed=true,v=>v.rows[1].status='open',
    v=>v.price=1999,v=>v.rows[0].paired='__proto__',v=>v.rows[3].status='missed',
    v=>v.rows[1].arm=v.rows[1].arm==='guide'?'standard':'guide',v=>v.rows[0].barrier={},
    v=>v.rows[0].late='other',v=>v.rows[0].same=['yes'],v=>v.rows[0].kept='unknown']){
    const broken=clone(d);mutate(broken);assert.throws(()=>m.load(JSON.stringify(broken)));
  }
  assert.throws(()=>m.replace(d,fixture(true)));
  assert.throws(()=>m.replace(d,fixture(true,1299)));
  assert.throws(()=>m.replace(d,fixture(false)));
  assert.throws(()=>m.replace(d,m.plan(true,999,()=>.72)));
  assert.deepEqual(m.replace(d,restore(d)),d);
});
test('one nominal service interval is descriptive and requires a confirmed unaided reunion',()=>{
  let d=fixture();
  for(const [seconds,help] of [[126,'yes'],[126,'help'],[127,'yes'],[null,'yes'],[70,'move']]){
    d=finish(set(set(all(d),'after',seconds),'unaided',help));
  }
  assert.equal(m.summary(d).all.timely,1);
  assert.equal(m.summary(d).all.after.n,4);
  assert.equal(m.summary(d).all.passed,3);
});
test('missing comparators can explain an apparent guide advantage',()=>{
  let d=fixture(true),miss=true;
  for(let i=0;i<16;i++){
    if(d.rows[i].arm==='standard'&&miss){d=m.change(d,i,'miss');miss=false;}
    else d=finish(all(d));
  }
  assert.equal(m.summary(d).verdict,'Comparison unresolved');
});
test('known failures cannot be hidden as interrupted and late safety reports cannot rewrite other outcomes',()=>{
  const open=set(start(fixture()),'paired','no');
  assert.throws(()=>m.change(open,0,'lost'));
  assert.throws(()=>m.change(all(fixture()),0,'lost'));
  const closed=finish(all(fixture()));
  const held=m.change(closed,0,'hold','off');
  assert.deepEqual(m.replace(closed,restore(held)),held);
  const tampered=clone(held);tampered.rows[0].intent='two';
  assert.throws(()=>m.replace(closed,tampered));
});
const permit=(d,role)=>m.change(d,m.first(d),'allow',role,true);
test('answers require individual permission and never affect a ride or price decision',()=>{
  let d=all(fixture(false,0));
  assert.throws(()=>set(d,'hostReason','yes'));
  assert.throws(()=>set(d,'hostPermission','allowed'));
  assert.throws(()=>m.change(d,0,'allow','host','true'));
  d=permit(d,'host');
  assert.throws(()=>set(d,'guestReason','yes'));
  assert.throws(()=>set(d,'hostReason','unseen'));
  assert.throws(()=>set(d,'hostTiming','none'));
  for(const value of [['yes'],null,'free text','constructor'])assert.throws(()=>set(d,'hostMarker',value));
  d=set(set(set(d,'hostMarker','no'),'hostTiming','declined'),'hostReason','yes');
  assert.equal(m.summary(d).all.opinions.Marker.counts.unknown,16);
  const saved=finish(restore(d)),s=m.summary(saved).all;
  assert.equal(s.passed,1);
  assert.deepEqual(s.intent,{two:0,one:0,zero:0,unknown:8});
  assert.equal(s.opinions.Marker.eitherNo,1);
  assert.equal(s.opinions.Marker.unresolved,7);
  assert.equal(s.opinions.Reason.unresolved,8);
  assert.equal(s.opinions.Timing.counts.declined,1);
  const changed=clone(saved);changed.rows[0].hostPermission='unknown';
  assert.throws(()=>m.load(JSON.stringify(changed)));
});
test('private answers use person and pair denominators, including interruptions, disagreements and missing responses',()=>{
  let d=fixture(false,1299);
  for(const values of [
    ['yes','yes','yes','yes','yes','yes'],
    ['no','unknown','unsure','declined','unseen','no'],
    ['none','yes','no','no','declined','unsure']
  ]){
    d=permit(permit(all(d),'host'),'guest');
    let i=0;
    for(const field of ['Reason','Marker','Timing'])for(const role of m.roles)d=set(d,role+field,values[i++]);
    d=finish(d);
  }
  d=m.change(set(permit(start(d),'guest'),'guestMarker','no'),3,'lost');
  d=m.change(d,4,'miss');
  const o=m.summary(restore(d)).all.opinions;
  assert.equal(o.people,16);assert.equal(o.pairs,8);
  assert.deepEqual(o.Marker,{counts:{unknown:9,yes:2,no:3,unseen:0,unsure:1,declined:1},eitherNo:2,bothYes:1,unresolved:5});
  assert.deepEqual(o.Timing,{counts:{unknown:10,yes:2,no:1,unseen:1,unsure:1,declined:1},eitherNo:1,bothYes:1,unresolved:6});
  assert.deepEqual(o.Reason,{counts:{unknown:11,yes:3,no:1,none:1,unsure:0,declined:0},eitherNo:2,bothYes:1,unresolved:5});
});
test('private deletions remove one role only and cannot revive on restore or mutate closed records',()=>{
  let d=permit(permit(all(fixture()),'host'),'guest');
  d=finish(set(set(set(d,'hostReason','yes'),'guestMarker','no'),'intent','one'));
  const removed=m.change(d,0,'remove','host');
  assert.equal(removed.rows[0].guestMarker,'no');
  assert.equal(removed.rows[0].hostReason,'unknown');
  assert.equal(removed.rows[0].intent,'one');
  assert.deepEqual(m.replace(d,restore(removed)),removed);
  assert.throws(()=>m.replace(removed,d));
  const forged=clone(removed);forged.rows[0].guestMarker='yes';
  assert.throws(()=>m.replace(d,forged));
  const erased=m.change(removed,0,'withdraw');
  assert.equal(m.summary(erased).all.opinions.Marker.counts.unknown,16);
  assert.deepEqual(m.replace(removed,restore(erased)),erased);
  assert.throws(()=>m.replace(erased,removed));
});
test('strictly restore old plans and active, interrupted, withdrawn or held rows with no inferred answers',()=>{
  const v1=d=>{
    const old=clone(d);old.version='nsj-reunion/1';
    for(const r of old.rows)for(const k of Object.keys(r))if(/^(host|guest)/.test(k))delete r[k];
    return old;
  };
  let d=finish(set(all(fixture(true)),'intent','two'));
  d=m.change(start(d),1,'lost');
  d=m.change(start(d),2,'withdraw');
  d=start(d);
  for(const v of [fixture(),d,m.change(d,3,'hold','off')]){
    const old=v1(v),parsed=m.load(JSON.stringify(old));
    assert.deepEqual(parsed,v);
    assert.equal(m.summary(parsed).all.opinions.Reason.counts.unknown,v.rows.length*2);
  }
  const old=v1(d);
  old.rows[0].hostMarker='yes';assert.throws(()=>m.load(JSON.stringify(old)));
  delete old.rows[0].hostMarker;old.rows[0].email='forbidden';assert.throws(()=>m.load(JSON.stringify(old)));
  const incomplete=clone(d);delete incomplete.rows[1].hostReason;assert.throws(()=>m.load(JSON.stringify(incomplete)));
});
