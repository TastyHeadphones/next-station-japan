'use strict';
// Only synthetic records. Read the same isolated model the local worksheet executes.
const assert=require('node:assert/strict'),test=require('node:test'),fs=require('node:fs'),path=require('node:path');
const html=fs.readFileSync(path.join(__dirname,'Wayfinding.html'),'utf8').replace(/\r\n/g,'\n');
const body=html.match(/<script id="ochaStudy">([^]*?)<\/script>/)[1];
const ctx={module:{exports:{}}};
require('node:vm').runInNewContext(body,ctx);
const {blank,assign,record,validate,totals}=ctx.module.exports;
test('only the pinned script runs · never opens network access',()=>{
  const digest=require('node:crypto').createHash('sha256').update(body).digest('base64');
  assert.ok(html.includes("script-src 'self' 'sha256-"+digest+"'"));
  assert.ok(html.includes("connect-src 'none'"));
});
test('new reader permission, concealed draw without replacement, and one irreversible answer',()=>{
  const plan=blank();
  assert.equal(plan.rows.length,0);
  assert.equal(totals(plan),null);
  assert.throws(()=>assign(plan,false,()=>0));
  const open=assign(plan,true,()=>.5);
  assert.equal(open.rows[0].arm,'B');
  assert.throws(()=>assign(open,true,()=>0));
  assert.equal(plan.rows.length,0);
  const answered=record(open,0,'done','same','bridge');
  assert.throws(()=>record(answered,0,'done','same','same'));
  assert.throws(()=>record(answered,0,'missed'));
  const next=assign(answered,true,()=>.5);
  assert.equal(next.rows[1].arm,'A');
  const gone=record(next,0,'withdrawn');
  assert.equal(JSON.stringify(gone.rows[0]),'{"arm":"B","state":"withdrawn"}');
  assert.equal(JSON.stringify(validate(JSON.parse(JSON.stringify(gone)))),JSON.stringify(gone));
  assert.throws(()=>record(gone,0,'done','same','bridge'));
});
test('reject extra details, foreign files, bad choices, extra arms and duplicate pending slots',()=>{
  const open=assign(blank(),true,()=>0);
  const row=open.rows[0];
  for(const rows of [[row,row],[{...row,notes:'x'}],[{...row,arm:'C'}],[{...row,state:'done'}],
      [{...row,state:'withdrawn',roam:'same'}],Array(151).fill({...row,state:'missed'})])
    assert.throws(()=>validate({...open,rows}));
  for(const state of [null,{...open,mode:'solo'},{...open,version:'nsj-wayfinding/6'}])assert.throws(()=>validate(state));
  assert.throws(()=>record(open,0,'done','same','constructor'));
  assert.throws(()=>record(open,0,'done',null,'same'));
});
function trial(old,right){
  let d=blank();
  for(let i=0;i<300;i++){
    d=assign(d,true,()=>0);
    assert.equal(totals(d),null);
    d=record(d,i,'done','same',i%150<(i<150?old:right)?'bridge':'same');
  }
  return d;
}
test('the revision must clear both 120/150 and a gain of 23 readers · no interim result',()=>{
  assert.equal(totals(trial(98,120)).met,false);
  assert.equal(totals(trial(80,119)).met,false);
  const d=trial(97,120),r=totals(d);
  assert.equal(r.met,true);assert.equal(r.robust,true);assert.equal(r.gain,23);
  assert.equal(r.a.assigned,150);assert.equal(r.b.assigned,150);
  assert.throws(()=>assign(d,true,()=>0));
  const missing=totals(record(d,100,'withdrawn'));
  assert.ok(missing.met&&!missing.robust);
  assert.equal(missing.a.unresolved,1);
  assert.equal(missing.a.assigned,150);
  assert.equal(totals(record(d,150,'withdrawn')).met,false);
  assert.equal(totals(record(d,150,'withdrawn')).possible,true);
  assert.equal(totals(trial(98,120)).possible,false);
});
test('skips, missing and known errors contribute no credit and uncertainty is bounded',()=>{
  const d=trial(40,125);
  d.rows[2]={arm:'A',state:'missed'};
  d.rows[3]={arm:'A',state:'done',ticket:'skip',roam:'unsure'};
  d.rows[4]={arm:'A',state:'done',ticket:'bridge',roam:'skip'};
  const r=totals(d).a;
  assert.equal(r.assigned,150);assert.equal(r.done,149);assert.equal(r.both,37);
  assert.equal(r.unsure,1);assert.equal(r.skip,2);assert.equal(r.missed,1);assert.equal(r.unresolved,2);
});
