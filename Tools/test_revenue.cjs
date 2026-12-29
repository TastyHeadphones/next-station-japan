// Run with "node Tools/test_revenue.cjs" from a source checkout.
'use strict';
const assert = require('node:assert/strict');
const path = require('node:path');
const html = require('node:fs').readFileSync(path.join(__dirname,'Revenue.html'),'utf8');
const js = html.match(/<script id="model">([^]*?)<\/script>/)[1];
const {base, pack, club, clubBreakEven, defaults, windDown, windDownBreakEven, ownersNeeded, csvRows} =
    require('node:vm').runInNewContext(js + '\n({base,pack,club,clubBreakEven,defaults,windDown,windDownBreakEven,ownersNeeded,csvRows})', {});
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

// A reversed order can cost more than average. Only the unit rate changes
// ownership and support. Sales-value reversals change the checkout split.
const many={...p,orders:19000};
const fullPrice={...many,refundValue:100*(many.returns/100)*many.price/b.paid};
const stressed=base(fullPrice);
close(base(many).surplus,2654.075584);
close(fullPrice.refundValue,11.76470588235294);
close(stressed.reversedOrders,1520);
close(stressed.refund,1520*14.99);
close(stressed.surplus,-2041.416);
close(stressed.gross,stressed.tax+stressed.store+stressed.refund+stressed.receipts);
close(stressed.owners,base(many).owners);
close(pack(fullPrice).orders,pack(many).orders);
close(club(fullPrice).starts,club(many).starts);
close(base({...p,returns:12}).refund,b.gross*.12);
close(base({...p,refundValue:0}).refund,0);
assert.equal(base({...p,refundValue:100}).breakEven,null);
assert.ok(base({...fullPrice,orders:stressed.breakEven}).surplus>=0);
assert.ok(base({...fullPrice,orders:stressed.breakEven-1}).surplus<0);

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

// Every active annual renewal is honored. With one new annual subscriber
// each month and 100% renewal, the last 11 months serve 11+10+...+1 people.
const renewedTerms=windDown({...direct,renew:100},renewed);
assert.equal(renewedTerms.ledger.length,11);
for(const [i,row] of renewedTerms.ledger.entries()){
    assert.equal(row.m,25+i);
    close(row.active,11-i);
    close(row.billed,0);
    close(row.earned,row.active);
    close(row.deferred,(11-i)*(10-i)/2);
}
close(renewedTerms.remainingEarned,66);
close(renewedTerms.totalEarned,renewed.billed);
for(const ended of [{...p,annual:0},{...p,renew:0},{...p,orders:0},{...p,join:0}]){
    const left=windDown(ended);
    assert.equal(left.ledger.length,0);
    assert.equal(left.lastMonth,24);
    close(left.remainingCost,0);
    close(left.surplus,club(ended).surplus);
    if(ended.annual===0||ended.renew===0)assert.equal(windDownBreakEven(ended),clubBreakEven(ended));
}
const w=windDown(p,c);
assert.equal(w.lastMonth,35);
close(w.memberMonths,5.5*c.starts*.25*.55);
close(w.remainingEarned,c.ledger[23].deferred);
close(w.totalEarned,c.billed);
close(w.fixedCost,16500);
close(w.variableCost,25.047);
close(w.surplus,-65105.5240900488);
const fullAt=n=>windDown(p,club(p,n)).surplus;
close(fullAt(4172),-13207.861433063);
close(fullAt(5186),-12.2170162667);
close(fullAt(5187),.79643976562);
assert.equal(windDownBreakEven(p),5187);
assert.equal(ownersNeeded(5187,2),259350);
assert.equal(ownersNeeded(5187,0),null);
assert.equal(ownersNeeded(0,0),0);
assert.equal(windDownBreakEven({...p,loss:100}),null);
assert.equal(windDownBreakEven({...p,service:1000}),null);
assert.equal(windDown({...p,loss:100}).fixedCost,16500);

const report=csvRows(p);
const metric=(rows,section,key)=>rows.find(r=>r[0]===section&&r[1]===key)[2];
const assumptions='Assumptions USD and percent';
assert.equal(metric(report,assumptions,'refundValueLinked'),1);
assert.equal(metric(report,assumptions,'refundValue'),8);
assert.equal(metric(csvRows(fullPrice),assumptions,'refundValueLinked'),0);
assert.equal(metric(csvRows(fullPrice),'Base year 1','surplus'),-2041.416);
assert.equal(metric(report,'Archive Club disabled','breakEven'),4172);
assert.equal(metric(report,'Service through final term','breakEven'),5187);
assert.equal(metric(report,'Service through final term','ownersNeeded'),259350);
assert.equal(metric(report,'Wind-down at 4172 starts','surplus'),-13207.861433);
assert.equal(report.filter(row=>typeof row[0]==='number').length,35);
assert.equal(report.at(-1)[6],0);
assert.equal(csvRows({...p,renew:0}).at(-1)[0],24);
assert.equal(metric(csvRows({...p,join:0}),'Service through final term','ownersNeeded'),'Unreachable');

// Exercise the actual draw handler without a browser or any external service.
const ui=html.match(/<\/script>\s*<script>([^]*?)<\/script>/)[1];
const fields={returns:{value:'8'},orders:{value:'19000'},refundValue:{value:''}};
for(const [id,input] of Object.entries(fields)){
    input.id=id;
    Object.defineProperty(input,'valueAsNumber',{get(){return Number(this.value)}});
}
const nodes={...fields,linkRefunds:{checked:true},problem:{},csv:{},result:{},
    controls:{querySelector:()=>null,querySelectorAll:()=>Object.values(fields)}};
const doc={getElementById:id=>nodes[id]};
const app=require('node:vm').runInNewContext(js+'\n'+ui.split("el('controls').addEventListener")[0]+
    '\n({draw,p,clubPage(){page="club"}})',{document:doc});
app.draw();
assert.equal(fields.refundValue.disabled,true);
assert.equal(fields.refundValue.value,'8');
assert.match(nodes.result.innerHTML,/\$2,654/);
nodes.linkRefunds.checked=false;
fields.refundValue.value='11.76470588';
app.draw();
assert.equal(fields.refundValue.disabled,false);
assert.match(nodes.result.innerHTML,/−\$2,041/);
assert.match(nodes.result.innerHTML,/average refund of \$14.99/);
nodes.linkRefunds.checked=true;
fields.returns.value='9';
app.draw();
assert.equal(fields.refundValue.value,'9');
assert.equal(app.p.refundValue,null);
app.clubPage();
app.draw();
assert.match(nodes.result.innerHTML,/5,187 paid starts/);
assert.match(nodes.result.innerHTML,/259,350 retained owners/);
assert.match(nodes.result.innerHTML,/−\$13,207.86/);
app.p.renew=0;
app.draw();
assert.match(nodes.result.innerHTML,/No renewed annual terms/);
assert.doesNotMatch(nodes.result.innerHTML,/NaN|Infinity|undefined|month 35/);
console.log('Passed base, add-on, refunds, 24-month and final-term scenarios, controls and CSV checks.');
