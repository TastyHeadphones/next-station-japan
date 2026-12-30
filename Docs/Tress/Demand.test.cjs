'use strict'
const test=require('node:test')
const assert=require('node:assert/strict')
const {organic,assess,unitMargin,fields,demonstration}=require('./Demand.js')
const numbers=Object.fromEntries(fields.map((k,i)=>[k,demonstration[i]]))
const run=overrides=>assess({...numbers,valid:true,...overrides})

test('Unaided growth is separate from the campaign estimate',()=>{
  assert.equal(organic(0,3000),3000)
  assert.equal(organic(4,3),-1)
  for(const unknown of [undefined,null,NaN,'',Infinity,-1,1.5,1e9])
    assert.equal(organic(1,unknown),null)
  assert.deepEqual(run({start:0,end:0}),run())
})
test('Partial, inconsistent and unconfirmed inputs cannot produce a lift',()=>{
  for(const k of fields.slice(2))assert.ok(run({[k]:NaN}).error)
  for(const values of [{control:0},{treated:0},{cash:-1},{keep:101},{cash:2.001},
        {c1:20001},{t0:40001},{c0:20001},{t1:40001},{valid:false},{valid:'false'}])
    assert.ok(run(values).error)
})
test('Unequal groups scale by all assigned people, with removal and retention separated',()=>{
  const r=run()
  assert.deepEqual([r.net,r.scaled,r.lift,r.cost,r.kept],[5000,1000,4000,.25,3200])
  assert.equal(r.within,true)
  assert.equal(run({t1:6999}).within,false)
  assert.equal(run({keep:0}).kept,0)
  assert.equal(run({cash:0}).cost,0)
  assert.match(run({cash:1001,t1:9000}).decision,/limit/)
})
test('No effect and falling balances cannot create fictional sales',()=>{
  for(const t1 of [3000,2500]){
    const r=run({t1})
    assert.equal(r.cost,null)
    assert.equal(r.kept,0)
    assert.ok(r.cases.every(row=>row.value===-1000))
  }
  const avoided=run({c1:0,t1:1000})
  assert.equal(avoided.lift,1000)
  assert.equal(avoided.credited,0)
  assert.equal(run({c1:0,t1:2400}).credited,400)
})
test('Fixed per-order margins match the base worksheet before rounding',()=>{
  assert.equal((7500*unitMargin(9.99)).toFixed(2),'27426.26')
  assert.equal((7500*unitMargin(12.99)).toFixed(2),'36491.21')
  assert.deepEqual(run().cases.map(c=>c.value.toFixed(2)),['-122.36','755.28','167.72','1335.44'])
})
