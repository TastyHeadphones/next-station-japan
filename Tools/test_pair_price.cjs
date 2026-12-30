'use strict';
const assert=require('node:assert/strict');
const model=require('./PairPriceModel.js');
const {blank,assign,answer,withdraw,validate,summarize}=model;
const low=()=>0.499999, high=()=>0.5;
const zero={total:0,joint:0,onlyA:0,onlyB:0,neither:0,missing:0,pending:0,
  rate:null,lower:null,upper:null,riders:0,yes:0,individualRate:null,
  sessions:{rode:0,joined:0,failed:0,unknown:0,rodeJoint:0}};
const unobserved=n=>({...zero.sessions,unknown:n});
const empty=blank();
assert.equal(empty.version,3);
assert.deepEqual(empty.pairs,[]);
assert.deepEqual(summarize(empty),{low:zero,high:zero});
const first=assign(empty,low);
assert.equal(empty.pairs.length,0);
assert.deepEqual(first.pairs,[{arm:'low',a:'pending',b:'pending',experience:'unknown'}]);
assert.equal(assign(empty,high).pairs[0].arm,'high');
assert.equal(assign(empty,()=>0).pairs[0].arm,'low');
for(const invalid of [-1,1,Infinity,NaN,'0.5',false])assert.throws(()=>assign(empty,()=>invalid));
assert.throws(()=>{first.pairs[0].arm='high';},TypeError);
assert.throws(()=>first.pairs.pop(),TypeError);
const partial=answer(first,0,'b','missing');
assert.equal(first.pairs[0].b,'pending');
assert.deepEqual(summarize(partial).low,{...zero,total:1,pending:1,riders:2,individualRate:0,rate:0,lower:0,upper:summarize(partial).low.upper,sessions:unobserved(1)});
assert.ok(Math.abs(summarize(partial).low.upper-0.7934506856)<1e-9);
let draws=0;
assert.throws(()=>assign(partial,()=>++draws),/Finish/);
assert.equal(draws,0);
for(const [side,val] of [['a','pending'],['a','note'],['A','no'],['b','yes'],['arm','no'],['__proto__','missing']])
  assert.throws(()=>answer(partial,0,side,val));
for(const bad of [-1,1,.1,NaN,'0',null]){
  assert.throws(()=>answer(first,bad,'a','yes'));
  assert.throws(()=>withdraw(first,bad));
}
const complete=answer(partial,0,'a','yes');
assert.equal(summarize(complete).low.missing,1);
assert.throws(()=>answer(complete,0,'a','no'));
const joint=answer(answer(first,0,'a','yes'),0,'b','yes');
assert.equal(summarize(joint).low.upper,1);
assert.ok(Math.abs(summarize(joint).low.lower-0.2065493144)<1e-9);
for(const original of [first,partial,complete,joint]){
  const gone=withdraw(original,0);
  assert.deepEqual(gone.pairs,[{arm:'low',a:'missing',b:'missing',experience:'withdrawn'}]);
  assert.deepEqual(withdraw(gone,0),gone);
  assert.throws(()=>answer(gone,0,'b','yes'));
  assert.equal(assign(gone,high).pairs.length,2);
}
const record=(a,b,arm='low')=>({arm,a,b});
const rows=pairs=>({version:1,pairs});
const done=record('yes','yes');
for(const bad of [null,[],{},false,1,{version:'1',pairs:[]},{version:1,pairs:[],name:'test'},
  rows(null),rows(new Array(1)),rows(Array(121).fill(done)),rows([{...done,id:5}]),
  rows([null]),rows([{}]),rows([record('yes','yes','medium')]),rows([record(true,false)]),
  rows([record('yes','')]),rows([record('pending','no'),done]),rows([record('missing','pending'),done]),
  rows(Object.assign([],{notes:'extra'}))]){
  assert.throws(()=>validate(bad));
  assert.throws(()=>summarize(bad));
  assert.throws(()=>assign(bad));
}
const study=rows([done,record('no','yes'),record('yes','no'),record('no','no'),
  record('yes','missing'),record('no','no','high'),record('pending','yes')]);
const summary=summarize(study);
assert.deepEqual(Object.keys(summary),['low','high']);
assert.deepEqual(summary.low,{total:6,joint:1,onlyA:1,onlyB:1,neither:1,missing:1,pending:1,
  riders:12,yes:6,individualRate:.5,rate:1/6,lower:summary.low.lower,upper:summary.low.upper,sessions:unobserved(6)});
assert.ok(Math.abs(summary.low.lower-0.03005337)<1e-7);
assert.ok(Math.abs(summary.low.upper-0.56350282)<1e-7);
assert.equal(summary.high.neither,1);
assert.equal(summary.high.total,1);
assert.equal(summary.high.rate,0);
const revised=withdraw(study,0);
assert.equal(summarize(revised).low.rate,0);
assert.equal(summarize(revised).low.total,6);
assert.equal(summarize(revised).low.missing,2);
assert.equal(study.pairs[0].a,'yes');
// Version 1 has no observations. Never infer shared access from yeses,
// even when the last pair is still answering on a resumed worksheet.
const legacy=validate(study);
assert.equal(legacy.version,2);
assert.equal(legacy.pairs[0].experience,'unknown');
assert.equal(answer(legacy,6,'a','yes').pairs[6].experience,'unknown');
assert.deepEqual(summarize(legacy),summary);
assert.throws(()=>validate({version:2,pairs:[done]}));
assert.throws(()=>validate({version:1,pairs:[{...done,experience:'rode'}]}));
assert.throws(()=>validate({version:2,pairs:[{...done,experience:'rode',name:'extra'}]}));
for(const experience of [true,1,null,'','maybe',{},'__proto__']){
  assert.throws(()=>assign(empty,()=>++draws,experience),/session outcome/);
  assert.throws(()=>validate({version:2,pairs:[{...done,experience}]}));
}
assert.equal(draws,0);
const append=(study,rand,experience,a,b)=>{
  const n=study.pairs.length;
  const assigned=assign(study,rand,experience);
  assert.throws(()=>{assigned.pairs[n].experience='unknown';},TypeError);
  return answer(answer(assigned,n,'a',a),n,'b',b);
};
// Identical interest among riders, unequal join success and unequal
// overall interest. A failed pair can still answer yes and stays counted.
let actual=append({version:2,pairs:[]},low,'rode','yes','yes');
actual=append(actual,low,'rode','yes','yes');
actual=append(actual,high,'rode','yes','yes');
actual=append(actual,high,'failed','yes','yes');
actual=append(actual,high,'joined','yes','no');
actual=append(actual,high,'unknown','missing','no');
const split=summarize(actual);
assert.equal(split.low.rate,1);
assert.equal(split.high.rate,.5);
assert.deepEqual(split.high.sessions,{rode:1,joined:1,failed:1,unknown:1,rodeJoint:1});
assert.equal(split.low.sessions.rodeJoint,2);
assert.deepEqual(summarize(validate(JSON.parse(JSON.stringify(actual)))),split);
const removed=withdraw(actual,2);
assert.deepEqual(removed.pairs[2],{arm:'high',a:'missing',b:'missing',experience:'unknown'});
assert.deepEqual(summarize(removed).high.sessions,{rode:0,joined:1,failed:1,unknown:2,rodeJoint:0});
assert.equal(summarize(removed).high.rate,.25);
assert.equal(summarize(removed).high.total,4);
assert.equal(actual.pairs[2].experience,'rode');
assert.equal(actual.version,2);
assert.equal(split.high.yes,5);
assert.equal(split.high.individualRate,5/8);
// Interleaved attempts draw four seats in one stratum and six in the
// other. Zero draws exhaust low slots first, then force high prices.
let blocked=blank();
for(let i=0;i<6;i++){
  if(i<4)blocked=append(blocked,()=>0,'rode','yes','missing');
  const seq=i?[0]:[.9,0];
  blocked=append(blocked,()=>seq.shift(),['failed','unknown','joined'][i%3],'yes','yes');
  blocked=validate(JSON.parse(JSON.stringify(blocked)));
}
const arms=rode=>blocked.pairs.filter(row=>(row.experience==='rode')===rode).map(row=>row.arm);
assert.deepEqual(arms(true),['low','low','high','high']);
assert.deepEqual(arms(false),['low','low','low','high','high','high']);
assert.equal(summarize(blocked).high.individualRate,.8);
assert.equal(summarize(blocked).high.rate,.6);
assert.throws(()=>{blocked.blocks.rode.low=8;});
const ongoing=append(append(blocked,()=>0,'rode','yes','yes'),()=>.9,'failed','no','no');
for(const bag of [null,{low:3,high:3},{low:-1,high:2},{low:2,high:2},{low:1,high:2,name:'bad'}])
  assert.throws(()=>validate({...ongoing,blocks:{...ongoing.blocks,rode:bag}}));
assert.throws(()=>validate({...ongoing,blocks:{...ongoing.blocks,from:1}}));
const reset=withdraw(ongoing,10);
assert.equal(reset.blocks.from,12);
assert.deepEqual(reset.blocks.rode,{low:0,high:0});
assert.deepEqual(reset.blocks.other,{low:0,high:0});
assert.equal(reset.pairs[10].experience,'withdrawn');
assert.equal(summarize(reset).low.total,6);
assert.equal(summarize(reset).low.yes,8);
assert.equal(summarize(reset).low.riders,12);
const resumed=append(validate(JSON.parse(JSON.stringify(reset))),()=>.1,'rode','no','yes');
assert.deepEqual(withdraw(resumed,10),resumed);
assert.equal(resumed.blocks.rode.low,1);
assert.equal(append(append(validate(rows([])),low,'rode','yes','yes'),
  low,'rode','yes','yes').pairs[1].arm,'low');
study.pairs[1].arm='high';
assert.equal(revised.pairs[1].arm,'low');
let full=blank();
for(let i=0;i<120;i++)full=withdraw(assign(full,i%2?high:low),i);
assert.throws(()=>assign(full,low),/120/);
assert.equal(summarize(full).high.missing,60);
assert.equal(summarize(full).low.missing,60);
assert.deepEqual(validate(JSON.parse(JSON.stringify(full))),full);
assert.ok(JSON.stringify({target:120,closed:true,ledger:full},null,2).length<32768);
const browser={window:{}};
require('node:vm').runInNewContext(require('node:fs').readFileSync(require.resolve('./PairPriceModel.js'),'utf8'),browser);
assert.deepEqual(Object.keys(browser.window.PairPrice),Object.keys(model));
assert.equal(browser.window.PairPrice.summarize(full).high.total,60);
console.log('Passed paired price assignment, final responses, withdrawal, strict import, cap, Wilson intervals and both exports.');
