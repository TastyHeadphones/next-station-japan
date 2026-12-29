// Run with "node Tools/test_revenue.cjs" from a source checkout.
'use strict';
const assert = require('node:assert/strict');
const path = require('node:path');
const html = require('node:fs').readFileSync(path.join(__dirname,'Revenue.html'),'utf8');
const js = html.match(/<script id="model">([^]*?)<\/script>/)[1];
const {base, pack, club, clubBreakEven, defaults} =
    require('node:vm').runInNewContext(js + '\n({base,pack,club,clubBreakEven,defaults})', {});
const close = (a,b)=>assert.ok(Math.abs(a-b) < 1e-7, a+' differs from '+b);
const p = defaults();
const b = base(p);
close(b.gross, 101932);
close(b.gross, b.receipts+b.store+b.refund+b.tax);
close(b.contribution, 5.671267136);
close(b.surplus, -48387.32864);
assert.equal(b.cashBreakEven,13243);
assert.equal(b.breakEven,18533);
assert.equal(b.goal,36165);
assert.equal(b.wishes,1200);
// The nearest whole orders either side of each threshold must change sign.
for(const [price,expected] of [[7.99,36864],[9.99,28741],[12.99,21602],[14.99,18533]]){
    assert.equal(base({...p,price}).breakEven,expected);
    assert.ok(base({...p,price,orders:expected}).surplus>=0);
    assert.ok(base({...p,price,orders:expected-1}).surplus<0);
}
assert.equal(base({...p,returns:100}).breakEven,null);
assert.equal(base({...p,share:0}).goal,null);
assert.equal(base({...p,orders:0}).wishes,0);
const addon=pack(p);
assert.equal(addon.orders,460);
assert.equal(addon.breakEven,738);
close(addon.surplus,-676.539424);
assert.equal(pack({...p,orders:0}).orders,0);
assert.equal(pack({...p,packReturns:100}).breakEven,null);
close(base({...p,attach:99,join:99}).surplus,b.surplus);

// Exercise cohort edges with $1 monthly and $12 annual after all fees.
const direct={...p,setup:0,fixed:0,service:0,regional:100,tax:0,loss:0,share:100,
    month:1,year:12,annual:100,renew:0};
const annual=club(direct,12);
close(annual.ledger[0].billed,12);
close(annual.ledger[0].earned,1);
close(annual.ledger[11].deferred,66);
close(annual.ledger[12].active,11);
close(annual.ledger[23].active,0);
close(annual.ledger[23].deferred,0);
close(annual.billed,144);
close(annual.earned,144);
const renewed=club({...direct,renew:100},12);
close(renewed.billed,288);
close(renewed.earned,222);
close(renewed.ledger[23].deferred,66);
close(club({...direct,annual:0,churn:0},12).earned,222);
close(club({...direct,annual:0,churn:100},12).earned,12);
const c=club(p);
assert.equal(c.starts,184);
close(c.earned,2588.9205902966783);
close(c.billed,c.earned+c.ledger[23].deferred);
close(c.y1+c.y2,c.surplus);
close(c.surplus,-48750.68427540215);
assert.equal(clubBreakEven(p),4172);
assert.equal(clubBreakEven({...p,loss:100}),null);
assert.ok(club(p,4171).surplus<0 && club(p,4172).surplus>=0);
assert.equal(club({...p,orders:0}).surplus,-51000);
console.log('Passed base, add-on and subscription scenarios, boundary cases and cohort roll-forward.');
