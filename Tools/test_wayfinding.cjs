'use strict';
// Synthetic sessions only. They never appear in an observer's file.
const test=require('node:test'),assert=require('node:assert/strict');
const {plan,change,load,dump,report}=require('./Wayfinding.js');
const assign=d=>change(d,'assign',true);
const lock=(d,out='finish',again='other')=>change(d,'lock',d.rows.length-1,
  {out,verified:true,again:out==='finish'?again:null,place:['one','timeout','lost','abandon'].includes(out)?'hall':null});
const answer=(d,i,v)=>change(d,'answer',d.rows.length-1,i,{consent:true,answer:v});
const close=d=>change(d,'close',d.rows.length-1);
const flag=(d,k)=>change(d,'mark',d.rows.length-1,k);
test('empty, consent, no early closure or bonus assignments in a five-person pilot',()=>{
  let d=plan('solo');
  assert.equal(report(d).n,0);
  assert.equal(report(d).median,null);
  assert.throws(()=>change(d,'assign',false));
  d=assign(d);
  assert.throws(()=>assign(d));
  assert.throws(()=>change(d,'lock',0,{out:'finish',again:'other'}));
  assert.throws(()=>change(d,'lock',0,{verified:true,out:'finish'}));
  assert.throws(()=>lock(d,'one'));assert.throws(()=>lock(d,'join'));assert.throws(()=>flag(d,'split'));
  assert.throws(()=>change(d,'time',0,1,120));
  assert.throws(()=>lock(flag(d,'turn'),'none'));
  d=lock(change(d,'time',0,0,0));
  assert.throws(()=>flag(d,'help'));assert.throws(()=>answer(d,0,'yes'));
  d=lock(flag(assign(d),'wrong'));
  d=lock(flag(assign(d),'early'),'abandon');
  d=lock(assign(d),'lost');
  assert.equal(report(d).complete,false);
  d=lock(assign(d),'none');
  const s=report(d);
  assert.equal(s.complete,true);assert.equal(s.started,3);assert.equal(s.unknown,1);
  assert.equal(s.out.finish,2);assert.equal(s.clean,1);assert.equal(s.events.early,1);
  assert.equal(s.replay.other,2);assert.equal(s.cleanReplay,1);assert.equal(s.places.hall,2);
  assert.equal(s.timed,1);assert.equal(s.median,0);
  assert.throws(()=>assign(d));assert.deepEqual(load(dump(d)),d);
});
test('direction, exits, external help and recovery remain visible after a successful trip',()=>{
  const solo=assign(plan('solo'));
  for(const k of ['first','wrong','turn','edge','miss','early','help','coach','restart']){
    const d=flag(solo,k);
    assert.equal(report(lock(d)).clean,0);
    assert.equal(report(lock(flag(d,k))).clean,1);
  }
  for(const k of ['walkPause','railPause','dwell']){
    const d=report(lock(flag(solo,k),'finish','prompt'));
    assert.equal(d.events[k],1);assert.equal(d.clean,1);assert.equal(d.replay.other,0);
  }
});
test('two riders count once for the journey, independently for time and optional stated acceptance',()=>{
  let d=plan('pair');
  for(let i=0;i<20;i++){
    d=assign(d);
    assert.throws(()=>answer(d,0,'yes'));
    if(i===0){
      d=change(change(d,'time',i,0,45),'time',i,1,62);
      assert.throws(()=>lock(d,'join'));
    }
    d=lock(i===16?flag(d,'split'):d,['one','timeout','join'][i-17]||'finish',i===16?'one':'other');
    if(i===19)continue;
    assert.throws(()=>change(d,'answer',i,1,{consent:false,answer:'yes'}));
    assert.throws(()=>flag(d,'help'));
    if(i<10)d=answer(answer(d,0,'yes'),1,'yes');
    if(i===10)d=answer(answer(d,0,'skip'),1,'no');
    if(i===11)d=change(answer(answer(d,0,'unsure'),1,'yes'),'answer',i,1,null);
    d=close(d);
  }
  const s=report(load(dump(d)));
  assert.equal(s.complete,true);assert.equal(s.n,20);assert.equal(s.closed,20);
  assert.equal(s.out.finish,17);assert.equal(s.clean,16);assert.equal(s.cleanReplay,16);
  assert.equal(s.out.join,1);assert.equal(s.out.one,1);assert.equal(s.out.timeout,1);
  assert.equal(s.replay.one,1);assert.equal(s.timed,2);assert.equal(s.median,53.5);
  assert.equal(s.yes,20);assert.equal(s.both,10);assert.equal(s.skip,1);assert.equal(s.no,1);
  assert.equal(s.unsure,1);assert.equal(s.missing,17);
  assert.throws(()=>assign(d));
  const lost=change(d,'withdraw',0),after=report(lost);
  assert.equal(after.n,20);assert.equal(after.timed,0);assert.equal(after.unknown,1);
  assert.equal(after.yes,18);assert.equal(after.clean,15);assert.equal(after.missing,19);
  assert.throws(()=>load(dump(d),lost));
});
test('recall, safety stop and invalid backups cannot restore an erased rider',()=>{
  const old=answer(lock(flag(assign(plan('pair')),'wrong')),0,'yes');
  const hold=change(old,'stop'),gone=change(hold,'withdraw',0);
  assert.deepEqual(gone.rows,[{phase:'withdrawn'}]);
  assert.deepEqual(load(dump(gone),hold),gone);
  assert.throws(()=>load(dump(old),hold));assert.throws(()=>load(dump(hold),gone));
  assert.throws(()=>close(hold));assert.throws(()=>assign(gone));assert.throws(()=>load(dump(plan('solo')),old));
  const live=assign(plan('pair'));
  for(const mutate of [d=>d.name='text',d=>d.rows[0].alias='text',d=>d.rows[0].events=['wrong','wrong'],
    d=>d.rows[0].events=['toString'],d=>d.rows[0].seconds[1]=1201,d=>d.rows[0].prices[0]='yes',
    d=>d.rows[0].out='finish',d=>d.rows.push(d.rows[0]),d=>d.version=0]){
    const raw=JSON.parse(dump(live));mutate(raw);assert.throws(()=>load(JSON.stringify(raw)));
  }
  for(const bad of ['{','null','{}',' '.repeat(24577)])assert.throws(()=>load(bad));
});
