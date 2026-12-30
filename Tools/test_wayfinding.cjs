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
const weekReply=(d,slot,side,answer)=>change(d,'later',slot,side,{answer,privateConsent:true,inWindow:true,expired:true});
function shareRide(d,access='first'){
  const i=d.rows.length;
  return change(change(assign(d),'departure',i,'together'),'lock',i,{out:'finish',again:'other',verified:true,access});
}
test('week · no price prompt or invented returns, two independent private answers, withdrawals erase both',()=>{
  let d=shareRide(plan('week'),'retry');
  assert.equal(d.rows[0].phase,'closed');
  assert.throws(()=>change(d,'answer',0,0,{consent:true,answer:'yes'}));
  assert.throws(()=>weekReply(assign(d),1,0,'together'));
  assert.throws(()=>weekReply(lock(assign(plan('pair'))),0,1,'together'));
  for(const reply of [{answer:'together',privateConsent:true},{answer:'no',inWindow:true},
    {answer:'missing',expired:false},{answer:'free text',privateConsent:true,inWindow:true}])
    assert.throws(()=>change(d,'later',0,0,reply));
  let s=report(d);
  assert.equal(s.follow.shared,1);assert.equal(s.follow.retry,1);assert.equal(s.follow.repeat,0);
  assert.equal(s.follow.pending,2);assert.equal(s.replay.other,1);
  d=weekReply(d,0,1,'together');
  assert.throws(()=>weekReply(d,0,1,'no'));
  assert.equal(report(d).follow.uncertain,1);
  d=assign(d);
  d=weekReply(d,0,0,'together');
  assert.equal(report(d).follow.repeat,1);assert.deepEqual(load(dump(d)),d);
  const gone=change(d,'withdraw',0);
  assert.deepEqual(gone.rows[0],{phase:'withdrawn'});assert.equal(report(gone).follow.repeat,0);
  assert.equal(report(gone).follow.uncertain,2);assert.throws(()=>load(dump(d),gone));
  assert.throws(()=>weekReply(gone,0,0,'no'));
  assert.throws(()=>weekReply(change(shareRide(plan('week')),'stop'),0,0,'together'));
});
test('week · access failures, missing reports and disputed returns stay in twenty assignments',()=>{
  let d=plan('week');
  for(let i=0;i<20;i++){
    if(i<2)d=lock(assign(d),i?'join':'none');
    else if(i===2)d=lock(change(assign(d),'departure',i,'alone'));
    else if(i===3)d=lock(assign(d)); // neither a same train nor a split was witnessed
    else d=shareRide(d);
    if(i===4){d=change(d,'withdraw',i);continue;}
    d=weekReply(d,i,0,i===5?'apart':'together');
    if(i<19)d=weekReply(d,i,1,i===5?'no':i===6?'failed':i===7?'decline':i===8?'missing':i===9?'skip':'together');
  }
  assert.equal(report(d).complete,false);assert.throws(()=>assign(d));
  d=weekReply(d,19,1,'together');
  const s=report(d),w=s.follow;
  assert.equal(s.n,20);assert.equal(s.complete,true);
  assert.equal(w.first,15);assert.equal(s.out.join,1);assert.equal(s.out.none,1);
  assert.equal(w.shared,15);assert.equal(w.conflict,1);assert.equal(w.failed,1);
  assert.equal(w.noRepeat,1);assert.equal(w.apart,1);assert.equal(w.neither,0);assert.equal(w.unsure,1);
  assert.equal(w.uncertain,6);assert.equal(w.declined,1);assert.equal(w.missing,1);assert.equal(w.pending,0);
  assert.equal(w.repeat,10);assert.equal(report(change(d,'stop')).complete,false);
  assert.deepEqual(load(dump(d)),d);
});
test('week · independently reviewed example has four confirmed and five unresolved joint returns',()=>{
  let d=plan('week');
  for(let i=0;i<20;i++){
    if(i<8)d=lock(assign(d),i<2?'none':i<6?'join':'timeout');
    else d=shareRide(d);
    const replies=i<8?['missing','missing']:i<12?['together','together']:i<15?['no','no']:
      i<17?['together','no']:i===17?['together','missing']:['missing','missing'];
    replies.forEach((answer,side)=>{d=weekReply(d,i,side,answer);});
  }
  const s=report(load(dump(d))), w=s.follow;
  assert.equal(s.complete,true);
  assert.deepEqual([s.n,s.out.none,s.out.join,s.out.timeout,w.shared],[20,2,4,2,12]);
  assert.deepEqual([w.repeat,w.noRepeat,w.conflict,w.uncertain],[4,3,2,5]);
  assert.deepEqual([w.repeat/s.n,(w.repeat+w.uncertain)/s.n],[.2,.45]);
  assert.deepEqual([w.repeat/w.shared,1-w.noRepeat/w.shared],[1/3,.75]);
});
test('week · strict imports cannot backfill price trials, erase uncertainty or add identifiers',()=>{
  const w=lock(assign(plan('week')),'join');
  for(const patch of [{later:['no','yes']},{access:'first'},{later:['no']},{prices:['yes',null]},
    {name:'no names'},{phase:'private'}]){
    const data=structuredClone(w);Object.assign(data.rows[0],patch);
    assert.throws(()=>load(JSON.stringify(data)));
  }
  assert.throws(()=>load(dump(w),plan('pair')));
  assert.throws(()=>load(JSON.stringify({...w,mode:'pair'})));
});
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
const reveal=d=>change(d,'reveal',d.rows.length-1,true);
test('solo assignment precedes play and survives withdrawal. Exposure is optional, once and only after consent',()=>{
  const fresh=assign(plan('offer')),price=fresh.rows[0].offer;
  assert.ok(['9.99','12.99'].includes(price));
  assert.deepEqual(change(load(dump(fresh)),'recover',0,true),fresh);
  assert.throws(()=>reveal(fresh));assert.throws(()=>reveal(lock(fresh,'none')));
  assert.throws(()=>reveal(lock(fresh,'lost')));
  const done=lock(fresh,'abandon');
  assert.throws(()=>change(done,'reveal',0,false));
  assert.throws(()=>answer(done,0,'yes'));
  const shown=reveal(done);
  assert.throws(()=>reveal(load(dump(shown))));
  assert.throws(()=>change(shown,'answer',0,0,{consent:false,answer:'yes'}));
  const yes=answer(shown,0,'yes');
  assert.throws(()=>answer(yes,0,'no'));
  assert.throws(()=>answer(shown,1,'no'));
  const gone=change(yes,'withdraw',0);
  assert.deepEqual(gone.rows,[{phase:'withdrawn',offer:price}]);
  assert.throws(()=>load(dump(yes),gone));
  const altered=structuredClone(gone);
  altered.rows[0].offer=price==='9.99'?'12.99':'9.99';
  assert.throws(()=>load(dump(altered),gone));
  for(const edit of [r=>r.offer='7.99',r=>r.shown=true,r=>delete r.shown,r=>r.user='id']){
    const bad=structuredClone(fresh);edit(bad.rows[0]);assert.throws(()=>load(JSON.stringify(bad)));
  }
});
test('a backup taken before the card cannot silently replay it or overwrite a progressed assignment',()=>{
  const original=flag(assign(plan('offer')),'help');
  const newer=close(answer(reveal(lock(original)),0,'no'));
  for(const state of [original,lock(original)]){
    const restored=load(dump(state));
    assert.equal(restored.rows[0].shown,null);
    assert.deepEqual(load(dump(restored)),restored);
    assert.throws(()=>lock(restored));assert.throws(()=>reveal(restored));assert.throws(()=>close(restored));
    assert.throws(()=>change(restored,'recover',0,'yes'));
    assert.throws(()=>load(dump(newer),restored),/empty tab/);
    assert.deepEqual(load(dump(newer)),newer);
    const uncertain=change(restored,'recover',0,false),row=uncertain.rows[0];
    assert.equal(row.phase,'closed');assert.equal(row.out,state.rows[0].out||'lost');
    assert.deepEqual(row.events,['help']);assert.equal(row.shown,null);
    assert.equal(report(uncertain).missing,1);assert.throws(()=>reveal(uncertain));
    assert.deepEqual(load(dump(uncertain)),uncertain);
    assert.throws(()=>load(dump(state),uncertain));
    assert.deepEqual(change(restored,'recover',0,true),state);
    assert.deepEqual(change(restored,'withdraw',0).rows,[{phase:'withdrawn',offer:row.offer}]);
  }
  const corrupt=structuredClone(newer);corrupt.rows[0].shown=null;
  assert.throws(()=>load(JSON.stringify(corrupt)));
});
test('an absent or failing score helper prevents recruitment but still permits export and withdrawal',()=>{
  const stats=require('./PlaytestModel.js'),original=stats.wilson;
  const offer=plan('offer'),row=close(lock(assign(offer))).rows[0];
  const full={...offer,rows:Array.from({length:240},(_,i)=>({...row,offer:i%2?'12.99':'9.99'}))};
  try{
    delete stats.wilson;
    assert.throws(()=>assign(offer),/PlaytestModel/);
    assert.equal(assign(plan('solo')).rows.length,1);
    assert.equal(report(full).unavailable,true);
    stats.wilson=(yes,n,z)=>{if(n===120)throw Error('Failure at endpoint');return original(yes,n,z);};
    assert.equal(report(full).unavailable,true);
    assert.equal(report(full).comparison,undefined);
    assert.deepEqual(load(dump(full)),full);
    assert.equal(change(full,'withdraw',0).rows[0].phase,'withdrawn');
  }finally{stats.wilson=original;}
  assert.equal(report(load(dump(full))).comparison.result,'short');
});
test('fixed price groups retain all slots, hold interim results and test sensitivity to uncertainty',()=>{
  let d=plan('offer');
  const seen={'9.99':0,'12.99':0};
  for(let i=0;i<240;i++){
    d=assign(d);
    const p=d.rows[i].offer,n=seen[p]++;
    if(n===0)d=change(d,'withdraw',i);
    else if(n===1)d=lock(d,'none');
    else if(n===2)d=change(load(dump(lock(d))),'recover',i,false);
    else if(n===3)d=close(reveal(lock(d)));
    else d=close(answer(reveal(lock(d)),0,n===4?'skip':n===5?'unsure':p==='9.99'?'no':'yes'));
    if(i===238)assert.equal(report(d).comparison,undefined);
  }
  assert.deepEqual(seen,{'9.99':120,'12.99':120});
  const result=report(load(dump(d))).comparison;
  assert.equal(result.result,'higher');
  for(const a of result.arms){
    assert.equal(a.unknown,6);assert.equal(a.n,120);assert.equal(a.withdrawn,1);
    assert.equal(a.skip,1);assert.equal(a.unsure,1);assert.equal(a.blank,1);assert.equal(a.unseen,1);assert.equal(a.uncertain,1);
    assert.equal(a.yes+a.no,114);
    assert.ok(a.bounds[0]<=a.yes/a.n&&a.bounds[1]>=(a.yes+a.unknown)/a.n);
  }
  assert.throws(()=>assign(d));assert.equal(report(change(d,'stop')).comparison,undefined);
  const corrupt=structuredClone(d);corrupt.rows[0].offer=corrupt.rows[0].offer==='9.99'?'12.99':'9.99';
  assert.throws(()=>load(JSON.stringify(corrupt)));
  const mix={'9.99':0,'12.99':0};
  for(const r of d.rows)if(r.shown)r.prices[0]=mix[r.offer]++%2?'yes':'no';
  assert.equal(report(d).comparison.result,'unclear');
  for(const r of d.rows)if(r.shown&&r.offer==='12.99')r.prices[0]='unsure';
  assert.equal(report(d).comparison.result,'short');
});

test('voluntary second boarding distinguishes the display, the route and a missed observation',()=>{
  const boarded=(d,again,secondHud)=>change(assign(d),'lock',d.rows.length,
    {verified:true,out:'finish',again,secondHud});
  let d=boarded(plan('solo'),'other','hidden');
  d=boarded(d,'same','hidden');
  d=boarded(d,'other','full');
  d=boarded(d,'same',null);
  d=lock(assign(d),'finish','prompt');
  const s=report(load(dump(d)));
  assert.deepEqual(s.secondHud,{compact:0,full:1,hidden:2,unknown:1,newHidden:1});
  assert.equal(s.hud.unknown,5);
  assert.equal(s.cleanReplay,2);
  const removed=change(d,'withdraw',0);
  assert.deepEqual(removed.rows[0],{phase:'withdrawn'});
  assert.equal(report(removed).secondHud.newHidden,0);
  assert.equal(report(removed).n,5);
  for(const kind of ['prompt','none','unknown'])assert.throws(()=>boarded(plan('solo'),kind,'hidden'));
  assert.throws(()=>boarded(plan('pair'),'other','hidden'));
  assert.throws(()=>boarded(plan('offer'),'same','hidden'));
  assert.throws(()=>boarded(plan('solo'),'other','not observed'));
  const live=assign(plan('solo'));live.rows[0].secondHud='hidden';
  assert.throws(()=>dump(live));
});

test('old solo records preserve first-trip HUD without inferring a second display',()=>{
  const current=lock(change(assign(plan('solo')),'hud',0,0,'hidden'));
  const copy=JSON.parse(dump(current));
  copy.version='nsj-wayfinding/3';
  assert.throws(()=>load(JSON.stringify(copy)));
  delete copy.rows[0].secondHud;
  const migrated=load(JSON.stringify(copy));
  assert.deepEqual(migrated,{...current,version:'nsj-wayfinding/4'});
  assert.equal(report(migrated).secondHud.unknown,1);
  assert.equal(report(migrated).secondHud.hidden,0);
  assert.equal(report(migrated).hud.hidden,1);
});

test('solo · the signs offer, outside prompting and a book replay stay separate',()=>{
  let d=plan('solo');
  assert.equal(d.version,'nsj-wayfinding/6');
  for(const choice of ['signs','tried','prompt','same','other'])d=lock(assign(d),'finish',choice);
  const s=report(load(dump(d)));
  assert.deepEqual(s.replay,{other:1,same:1,signs:1,tried:1,prompt:1,none:0,unknown:0,boardUnknown:0});
  assert.equal(s.repeat.starts,2);
  assert.equal(s.repeat.unknown,1);
  assert.equal(s.repeat.signLed,0);
  assert.equal(s.secondHud.unknown,2);
  assert.equal(s.cleanReplay,1);
  assert.equal(s.clean,5);
  assert.equal(s.n,5);
  const gone=change(d,'withdraw',0);
  assert.deepEqual(gone.rows[0],{phase:'withdrawn'});
  assert.equal(report(gone).replay.signs,0);
  assert.equal(report(gone).n,5);
  assert.throws(()=>load(dump(d),gone));
  for(const v of ['signs','tried']){
    for(const mode of ['pair','week','offer'])assert.throws(()=>lock(assign(plan(mode)),'finish',v));
    const bad={...d,version:'nsj-wayfinding/4'};
    assert.throws(()=>load(JSON.stringify(bad)));
    const live=assign(plan('solo'));
    assert.throws(()=>change(live,'lock',0,{verified:true,out:'abandon',place:'hall',again:v}));
    assert.throws(()=>change(live,'lock',0,{verified:true,out:'finish',again:v,secondHud:'hidden'}));
  }
});
test('v4 · keep a prior same-ticket observation and unfinished pilot on their original definitions',()=>{
  const d=lock(assign(plan('solo')),'finish','same');
  const prior={...d,version:'nsj-wayfinding/4'};
  const restored=load(dump(prior));
  assert.deepEqual(restored,prior);
  assert.equal(report(restored).replay.same,1);
  assert.equal(report(restored).replay.signs,undefined);
  assert.throws(()=>load(dump(prior),d));
  assert.throws(()=>load(dump(d),prior));
  assert.throws(()=>lock(assign(restored),'finish','signs'));
});

const repeat02=(d,repeatEnd,repeatAid,again='signs')=>change(assign(d),'lock',d.rows.length,
  {out:'finish',verified:true,again,repeatEnd,repeatAid});
test('v6 · sign-led finishes require both a confirmed repeat finish and complete observation without help',()=>{
  let d=plan('solo');
  for(const aid of ['none','arrows','plan','person',null])d=repeat02(d,'finish',aid);
  const s=report(load(dump(d)));
  assert.deepEqual(s.repeat,{starts:5,finished:5,signLed:1,assisted:3,aidUnknown:1,stopped:0,limit:0,unknown:0});
  assert.deepEqual(s.firstAid,{none:1,arrows:1,plan:1,person:1,unknown:1});
  assert.equal(s.clean,5);assert.equal(s.cleanReplay,0);
  assert.equal(s.events.help,0);assert.equal(s.secondHud.unknown,0);
  const erased=change(d,'withdraw',0);
  assert.deepEqual(erased.rows[0],{phase:'withdrawn'});
  assert.equal(report(erased).n,5);assert.equal(report(erased).repeat.signLed,0);
  assert.equal(report(erased).repeat.starts,4);
  assert.throws(()=>load(dump(d),erased));
});
test('v6 · interrupted boarding and missing endings stay separate from observed stops and timeouts',()=>{
  let d=repeat02(plan('solo'),'stop','person');
  d=repeat02(d,'limit','none');
  d=repeat02(d,null,'plan');
  d=lock(assign(d),'finish','boardUnknown');
  d=lock(assign(d),'finish','tried');
  const s=report(d);
  assert.equal(s.n,5);assert.equal(s.replay.signs,3);assert.equal(s.replay.tried,1);
  assert.equal(s.replay.boardUnknown,1);
  assert.deepEqual(s.repeat,{starts:5,finished:0,signLed:0,assisted:0,aidUnknown:0,stopped:1,limit:1,unknown:1});
  assert.deepEqual(s.firstAid,{none:1,arrows:0,plan:1,person:1,unknown:0});
  assert.throws(()=>repeat02(plan('solo'),null,'none'));
  for(const k of ['same','other','prompt','tried','unknown','boardUnknown','none'])
    assert.throws(()=>repeat02(plan('solo'),'finish','none',k));
  for(const mutate of [r=>delete r.repeatEnd,r=>r.repeatAid='name',r=>r.again='tried',
    r=>r.repeatEnd='unknown',r=>r.secondHud='full',r=>r.notes='invalid']){
    const file=structuredClone(d);mutate(file.rows[0]);assert.throws(()=>load(JSON.stringify(file)));
  }
});
test('v5 · retain the original boarding question, never infer a repeat result or change versions on import',()=>{
  const prior={...plan('solo'),version:'nsj-wayfinding/5'};
  const file=dump(lock(assign(prior),'finish','signs'));
  const restored=load(file);
  assert.equal(dump(restored),file);
  assert.equal(report(restored).replay.signs,1);
  assert.equal(report(restored).repeat,undefined);
  assert.throws(()=>load(file,plan('solo')));
  assert.throws(()=>load(JSON.stringify({...restored,version:plan('solo').version})));
  assert.throws(()=>repeat02(restored,'finish','none'));
  assert.throws(()=>lock(assign(restored),'finish','boardUnknown'));
  assert.equal(report(lock(assign(restored),'finish','signs')).replay.signs,2);
});
