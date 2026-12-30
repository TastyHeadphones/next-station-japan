'use strict';
const assert=require('node:assert/strict');
const model=require('./PairPriceModel.js');
const {blank,assign,answer,withdraw,validate,summarize}=model;
const low=()=>0.499999, high=()=>0.5;
const zero={total:0,joint:0,onlyA:0,onlyB:0,neither:0,missing:0,pending:0,
  rate:null,lower:null,upper:null};
const empty=blank();
assert.deepEqual(empty,{version:1,pairs:[]});
assert.deepEqual(summarize(empty),{low:zero,high:zero});
const first=assign(empty,low);
assert.equal(empty.pairs.length,0);
assert.deepEqual(first.pairs,[{arm:'low',a:'pending',b:'pending'}]);
assert.equal(assign(empty,high).pairs[0].arm,'high');
assert.equal(assign(empty,()=>0).pairs[0].arm,'low');
for(const invalid of [-1,1,Infinity,NaN,'0.5',false])assert.throws(()=>assign(empty,()=>invalid));
assert.throws(()=>{first.pairs[0].arm='high';},TypeError);
assert.throws(()=>first.pairs.pop(),TypeError);
const partial=answer(first,0,'b','missing');
assert.equal(first.pairs[0].b,'pending');
assert.deepEqual(summarize(partial).low,{...zero,total:1,pending:1,rate:0,lower:0,upper:summarize(partial).low.upper});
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
  assert.deepEqual(gone.pairs,[{arm:'low',a:'missing',b:'missing'}]);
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
  rate:1/6,lower:summary.low.lower,upper:summary.low.upper});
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
study.pairs[1].arm='high';
assert.equal(revised.pairs[1].arm,'low');
let full=blank();
for(let i=0;i<120;i++)full=withdraw(assign(full,i%2?high:low),i);
assert.throws(()=>assign(full,low),/120/);
assert.equal(summarize(full).high.missing,60);
assert.equal(summarize(full).low.missing,60);
assert.deepEqual(validate(JSON.parse(JSON.stringify(full))),full);
const browser={window:{}};
require('node:vm').runInNewContext(require('node:fs').readFileSync(require.resolve('./PairPriceModel.js'),'utf8'),browser);
assert.deepEqual(Object.keys(browser.window.PairPrice),Object.keys(model));
assert.equal(browser.window.PairPrice.summarize(full).high.total,60);
console.log('Passed paired price assignment, final responses, withdrawal, strict import, cap, Wilson intervals and both exports.');
