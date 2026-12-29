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
test('pauses, backtracking, help and real platform time never imply a walking deadline',()=>{
  let d=assign(plan('solo'));
  for(const event of ['turn','help','walkPause','railPause'])d=flag(d,event);
  d=lock(change(d,'time',0,0,112));
  assert.deepEqual(report(d).deadline,{clock:0,limit:0,none:0,unknown:1});
  assert.deepEqual(report(d).hud,{compact:0,full:0,hidden:0,unknown:1});
  d=assign(d);
  d=change(d,'hud',1,0,'hidden');
  d=change(change(d,'deadline',1,0,'clock'),'deadline',1,0,null);
  assert.throws(()=>change(d,'deadline',1,1,'clock'));
  assert.throws(()=>lock(d,'none'));
  d=lock(change(d,'deadline',1,0,'limit'));
  const s=report(d);
  assert.equal(s.clean,1);assert.equal(s.events.help,1);assert.equal(s.events.turn,1);
  assert.deepEqual(s.deadline,{clock:0,limit:1,none:0,unknown:1});
  assert.equal(s.hud.hidden,1);
});
test('each rider has one independent reason and layout, erased together on withdrawal',()=>{
  let d=assign(plan('pair'));
  d=change(change(d,'deadline',0,0,'limit'),'deadline',0,0,'clock');
  d=change(d,'deadline',0,1,'none');
  d=change(change(d,'hud',0,0,'compact'),'hud',0,1,'full');
  assert.deepEqual(load(dump(d)),d);
  assert.throws(()=>lock(d,'join'));
  d=lock(d);
  assert.throws(()=>change(d,'deadline',0,1,'clock'));
  assert.throws(()=>change(d,'hud',0,0,null));
  assert.equal(report(d).deadline.unknown,2);
  d=close(d);
  d=lock(assign(d),'join');
  const s=report(load(dump(d)));
  assert.deepEqual(s.deadline,{clock:1,limit:0,none:1,unknown:2});
  assert.deepEqual(s.hud,{compact:1,full:1,hidden:0,unknown:2});
  assert.equal(s.clean,1);assert.equal(s.cleanReplay,1);
  assert.ok(Object.values(s.events).every(n=>n===0));
  const gone=change(d,'withdraw',0);
  assert.deepEqual(gone.rows[0],{phase:'withdrawn'});
  assert.equal(report(gone).deadline.unknown,4);assert.equal(report(gone).hud.unknown,4);
  assert.throws(()=>load(dump(d),gone));
});
test('v1 files preserve locked, live and erased observations with genuinely unknown walk fields',()=>{
  const v1={version:'nsj-wayfinding/1',mode:'pair',stop:false,rows:[
    {phase:'closed',events:['help','walkPause'],seconds:[23,48],out:'finish',again:'other',place:null,prices:['no',null]},
    {phase:'withdrawn'},
    {phase:'live',events:['turn'],seconds:[null,null],out:null,again:null,place:null,prices:[null,null]}
  ]};
  const text=JSON.stringify(v1),d=load(text);
  assert.equal(d.version,'nsj-wayfinding/3');
  assert.deepEqual(d.rows[0],{...v1.rows[0],deadline:[null,null],hud:[null,null],contact:null,departure:null});
  assert.deepEqual(d.rows[1],{phase:'withdrawn'});
  assert.equal(report(d).deadline.unknown,6);assert.equal(report(d).median,35.5);
  assert.deepEqual(load(dump(d)),d);assert.deepEqual(load(text,d),d);
  assert.throws(()=>load(text,change(d,'deadline',2,0,'clock')));
  v1.rows[0].deadline=['none','none'];
  assert.throws(()=>load(JSON.stringify(v1)));
});
test('v2 journey-wide split and elapsed waits never imply what happened at Chiyoda',()=>{
  const v2={version:'nsj-wayfinding/2',mode:'pair',stop:false,rows:[
    {phase:'closed',events:['split','wrong'],seconds:[11,92],out:'finish',again:'same',place:null,prices:[null,'no'],
      deadline:['clock',null],hud:[null,'full']},
    {phase:'withdrawn'}
  ]};
  const old=JSON.stringify(v2),d=load(old),s=report(d);
  assert.deepEqual(d.rows[0],{...v2.rows[0],contact:null,departure:null});
  assert.deepEqual(d.rows[1],{phase:'withdrawn'});
  assert.deepEqual(load(dump(d)),d);assert.deepEqual(load(old,d),d);
  assert.equal(s.events.split,1);assert.equal(s.clean,0);
  assert.deepEqual(s.contact,{lost:0,waiting:0,none:0,unknown:2});
  assert.deepEqual(s.departure,{together:0,alone:0,opposite:0,unknown:2});
  v2.rows[0].departure='together';assert.throws(()=>load(JSON.stringify(v2)));
});
test('voiced concern and first occupied departure are independent, optional observations per assigned pair',()=>{
  const solo=assign(plan('solo'));
  assert.throws(()=>change(solo,'contact',0,'lost'));
  assert.throws(()=>change(solo,'departure',0,'alone'));
  let d=assign(plan('pair'));
  d=change(change(d,'contact',0,'lost'),'contact',0,'waiting');
  d=change(d,'departure',0,'together');
  assert.deepEqual(load(dump(d)),d);
  assert.throws(()=>lock(d,'none'));assert.throws(()=>lock(d,'join'));
  d=lock(d);
  assert.equal(report(d).contact.unknown,1);
  assert.throws(()=>change(d,'contact',0,null));
  assert.throws(()=>change(d,'departure',0,'alone'));
  d=close(d);
  assert.equal(report(d).clean,1);
  d=close(lock(change(change(assign(d),'contact',1,'none'),'departure',1,'alone')));
  d=close(lock(change(assign(d),'departure',2,'opposite')));
  d=lock(change(assign(d),'contact',3,'lost'),'lost');
  d=lock(assign(d),'join');
  d=assign(d);
  const s=report(load(dump(d)));
  assert.equal(s.n,6);assert.equal(s.events.split,2);assert.equal(s.events.wrong,1);
  assert.equal(s.clean,1);assert.equal(s.cleanReplay,1);
  assert.deepEqual(s.contact,{lost:1,waiting:1,none:1,unknown:3});
  assert.deepEqual(s.departure,{together:1,alone:1,opposite:1,unknown:3});
  const gone=change(d,'withdraw',2),after=report(gone);
  assert.deepEqual(gone.rows[2],{phase:'withdrawn'});
  assert.equal(after.n,6);assert.equal(after.departure.unknown,4);
  assert.equal(after.events.wrong,0);assert.equal(after.events.split,1);
  assert.throws(()=>load(dump(d),gone));
});
test('a split counts once, correcting the first departure leaves independent marks intact',()=>{
  const fresh=assign(plan('pair'));
  for(const trip of [fresh,flag(flag(fresh,'split'),'wrong')]){
    const marked=change(trip,'departure',0,'opposite');
    const s=report(close(lock(marked)));
    assert.equal(s.events.wrong,1);assert.equal(s.events.split,1);assert.equal(s.clean,0);
    const corrected=change(marked,'departure',0,'together'),after=report(close(lock(corrected)));
    assert.equal(after.events.split,trip===fresh?0:1);assert.equal(after.events.wrong,trip===fresh?0:1);
    assert.equal(after.clean,trip===fresh?1:0);
    assert.deepEqual(change(corrected,'departure',0,null),trip);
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
    d=>d.rows[0].out='finish',d=>d.rows.push(d.rows[0]),d=>d.version=0,
    d=>d.rows[0].deadline=['none'],d=>d.rows[0].hud=['compact','full','hidden'],
    d=>d.rows[0].deadline[0]='toString',d=>d.rows[0].hud[1]='free text',d=>delete d.rows[0].hud,
    d=>d.rows[0].contact='constructor',d=>d.rows[0].departure='free text',d=>delete d.rows[0].departure,
    d=>d.rows[0].contact=['lost'],d=>d.rows[0].departure={opposite:true}]){
    const raw=JSON.parse(dump(live));mutate(raw);assert.throws(()=>load(JSON.stringify(raw)));
  }
  for(const bad of ['{','null','{}',' '.repeat(24577)])assert.throws(()=>load(bad));
});
