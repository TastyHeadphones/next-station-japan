'use strict';
const test=require('node:test'),assert=require('node:assert/strict'),m=require('./SharedSample.js');
// Synthetic pairs only. The production worksheet never opens with a data set.
const plan=(lift=20)=>m.plan(8,999,lift,()=>.75);
const assign=d=>m.change(d,'assign',true);
const set=(d,i,k,v)=>m.change(d,'set',i,k,v);
const record=(d,i,access,a,b)=>m.change(set(set(set(d,i,'access',access),i,'a',a),i,'b',b),'close',i,true);
const yes=['both','yes','yes'],no=['both','yes','no'],absent=['none','missing','missing'];
function complete(solo,shared,lift=20){
  let d=plan(lift);
  for(let i=0;i<8;i++){
    d=assign(d);
    d=record(d,2*i,...(solo[i]||no));
    d=record(d,2*i+1,...(shared[i]||no));
  }
  return d;
}
test('consented matched enrollment and fixed endpoint prevent an early comparison',()=>{
  for(const size of m.sizes){
    let d=m.plan(size,1299,12);
    assert.equal(m.review(d).solo.n,0);
    assert.throws(()=>m.change(d,'assign',false));
    for(let i=0;i<size;i++){
      d=assign(d);
      assert.notEqual(m.arm(d,2*i),m.arm(d,2*i+1));
      assert.equal(m.review(d).shared.n,i+1);
    }
    assert.throws(()=>assign(d));
    assert.equal(m.review(d).delta,undefined);
    assert.deepEqual(m.load(m.dump(d)),d);
  }
  assert.throws(()=>plan(.5));assert.throws(()=>plan(0));assert.throws(()=>plan(101));
  assert.throws(()=>m.plan(1000,999,5));
  const d=assign(plan());
  assert.throws(()=>m.change(d,'close',0,true));
  assert.throws(()=>m.change(set(set(d,0,'a','yes'),0,'b','no'),'close',0,false));
  assert.throws(()=>set(d,0,'access','retry'));
});
test('two private yeses count once and mixed or missing answers remain distinct',()=>{
  const d=complete([yes,no,absent],[yes,yes,yes,['both','skip','no'],['both','yes','unsure'],['both','skip','missing']]);
  const s=m.review(d);
  assert.equal(s.shared.yes,3);assert.equal(s.shared.oneNo,3);assert.equal(s.shared.split,2);
  assert.equal(s.shared.skipped,2);assert.equal(s.shared.unsure,1);
  assert.equal(s.shared.unknown,2);assert.equal(s.solo.none,1);
  assert.equal(s.delta,2);assert.equal(s.low,1);assert.equal(s.high,4);
  assert.equal(s.decision,'uncertain');
});
test('access, skew and one-sided missingness cannot manufacture a favorable recommendation',()=>{
  assert.equal(m.review(complete([],[yes])).decision,'below');
  assert.equal(m.review(complete([],[yes,yes],25)).decision,'repeat');
  assert.equal(m.review(complete([],[yes,yes],26)).decision,'below');
  for(const failure of ['wrong','unknown','failed']){
    const s=m.review(complete([],[yes,yes,yes,[failure,'yes','yes']]));
    assert.equal(s.shared.n,8);assert.equal(s.shared.yes,4);assert.equal(s.shared.deliveredYes,3);
    assert.equal(s.decision,'access');
  }
  for(const access of ['one','none','declined']){
    const s=m.review(complete([],[yes,[access,'yes','yes']]));
    assert.equal(s.decision,'exposure');assert.equal(s.supported,1);
  }
  const skew=m.review(complete([['none','no','no']],[yes,yes]));
  assert.equal(skew.decision,'exposure');
  const retry=m.review(complete([],[yes,['retry','yes','yes']]));
  assert.equal(retry.shared.retry,1);assert.equal(retry.decision,'repeat');
});
test('deletions, anonymous holds and immutable closed results survive restore',()=>{
  const d=complete([],[yes,yes]),erased=m.change(d,'withdraw',1);
  assert.deepEqual(erased.rows[1],{state:'withdrawn'});
  const s=m.review(erased);assert.equal(s.shared.n,8);assert.equal(s.shared.unknown,1);
  assert.equal(s.shared.yes,1);assert.equal(s.shared.withdrawn,1);
  assert.throws(()=>m.load(m.dump(d),erased));assert.throws(()=>m.load(m.dump(plan()),d));
  assert.throws(()=>m.load(m.dump(complete([],[yes])),d));
  assert.deepEqual(m.load(m.dump(erased),d),erased);
  const stopped=m.change(assign(plan()),'stop');
  assert.equal(m.review(stopped).decision,'stop');
  assert.throws(()=>assign(stopped));assert.throws(()=>set(stopped,0,'a','yes'));
  assert.throws(()=>m.load(m.dump(assign(plan())),stopped));
  assert.equal(m.change(stopped,'withdraw',0).stop,true);
});
test('erasing an access failure cannot turn a held study into a recommendation',()=>{
  for(const i of [0,1])for(const access of i?['failed','wrong','unknown']:['wrong','unknown']){
    const d=complete([],[yes,yes,yes,yes]);
    d.rows[i].access=access;
    assert.equal(m.review(d).decision,'access');
    const erased=m.load(m.dump(m.change(d,'withdraw',i)));
    assert.deepEqual(erased.rows[i],{state:'withdrawn'});
    const r=m.review(erased);
    assert.ok(100*r.supported>=erased.lift*erased.n);
    assert.equal(r.decision,'access');
    assert.equal(r.solo.withdrawn+r.shared.withdrawn,1);
    assert.equal(r.shared.failed+r.shared.wrong+r.solo.wrong,0);
  }
});
test('backups reject undeclared data, arbitrary responses, invalid statuses and plan swaps',()=>{
  const ok=assign(plan());
  for(const bad of ['','{','x'.repeat(24577),'null','{}'])assert.throws(()=>m.load(bad));
  for(const mutate of [d=>d.rows.pop(),d=>d.rows[0].email='forbidden',d=>d.rows[0].a=['yes'],
    d=>d.order[0]=2,d=>d.rows[1].access='__proto__',d=>d.rows[1].state='closed',
    d=>d.rows[0].state='withdrawn',d=>d.hold=true,d=>d.price=20,d=>d.lift=0]){
    const bad=assign(plan());mutate(bad);assert.throws(()=>m.load(JSON.stringify(bad)));
  }
  assert.throws(()=>m.load(m.dump(assign(plan(15))),ok));
  assert.deepEqual(m.load(m.dump(ok)),ok);
});
