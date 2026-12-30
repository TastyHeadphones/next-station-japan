'use strict';
// Read existing studies through their own validators. Keep derived group
// counts, never rows, pair slots, identities, filenames or account details.
(function(root){
const node=typeof module==='object'&&module.exports;
const solo=node?require('./PlaytestModel.js'):studyModel;
const pair=node?require('./PairTrialModel.js'):root.PairTrialModel;
const prices=['9.99','12.99'];
const check=(ok,message)=>{if(!ok)throw Error(message);};
const whole=(x,max=100000)=>Number.isSafeInteger(x)&&x>=0&&x<=max;

function walk(text){
    check(typeof text==='string'&&text.trimStart().startsWith('{'),'Use Save study in Playtest. The observations CSV omits follow-up.');
    const m=solo.analyze(solo.load(text));
    function follow(f){
        if(!f||!f.eligible)return null;
        return {eligible:f.eligible,observed:f.known.n,returned:f.known.yes,bounds:f.bounds};
    }
    return {pilot:m.pilot,free:m.free.n,ja:m.free.ja,en:m.free.en,unaided:m.free.withoutGuide.yes,role:m.free.role.yes,
        pilotFollow:follow(m.a.followup),demo:m.demo,players:m.b.n,complete:m.b.completed.yes,
        median:m.b.median,second:m.b.second.yes,secondKnown:m.b.second.n,demoFollow:follow(m.b.followup),
        net:m.net,reach:m.reach,preference:m.preference,qualified:m.offers.filter(v=>v.n>=100).length};
}
function companions(text){
    const file=pair.load(text),m=pair.summarize(file);
    const obstacles=pair.fields.filter(k=>k!=='again'&&m.checks[k].no>0)
        .map(k=>({check:pair.labels[k],failed:m.checks[k].no})).sort((a,b)=>b.failed-a.failed);
    return {assigned:m.assigned,evaluated:m.evaluated,successful:m.successes,failed:m.failures,
        unknown:m.unknown,withdrawn:m.withdrawn,again:m.checks.again,obstacles,
        // Holds survive deleted observations in the original worksheet.
        ticketHold:file.holds.tickets,privacyHold:file.holds.stop};
}

// Revenue exports three-column metric rows. Read only its Paid evidence
// format. Decline unrelated exports and contradictions in displayed metrics.
function revenue(text){
    const bad='Use an unchanged Paid evidence CSV from Revenue. Check cohort and scenario totals.';
    check(typeof text==='string'&&text.length<50000,bad);
    const lines=text.replace(/^\uFEFF/,'').trimEnd().split(/\r?\n/);
    check(lines.shift()==='Paid evidence USD,Metric,Value',bad);
    const rows=new Map();
    for(const line of lines){
        const cells=line.split(',');
        check(cells.length===3,bad);
        const [scope,key,value]=cells,name=scope+'/'+key;
        check(/^(Comparison|Scenario|Next spend only|\$(9\.99|12\.99) (input|calculation|next spend only))$/.test(scope)
            &&/^[A-Za-z]{1,40}$/.test(key)&&!rows.has(name),bad);
        const status=['empty','incomplete','complete','descriptive','insufficient','baseline','challenger','overlap'];
        if(key==='state'||key==='status')check(status.includes(value),bad);
        else check(['','Unavailable','Unreachable'].includes(value)||
            (/^-?\d+(\.\d+)?(e[+-]?\d+)?$/.test(value)&&Number.isFinite(Number(value))),bad);
        rows.set(name,value);
    }
    function get(key,optional=false){
        const raw=rows.get(key);
        if(optional&&['','Unavailable','Unreachable'].includes(raw))return null;
        check(raw!==''&&Number.isFinite(Number(raw)),bad);
        return Number(raw);
    }
    const cash=get('Scenario/cash'),labor=get('Scenario/time');
    check(whole(cash,1e8)&&whole(labor,1e8),bad);
    const tax=get('Scenario/tax'),share=get('Scenario/share'),support=get('Scenario/support');
    const regional=get('Scenario/regional'),discount=get('Scenario/discount');
    const returns=get('Scenario/returns'),refund=get('Scenario/refundValue');
    check([tax,share,support,discount,returns,refund].every(x=>x>=0&&x<=100)&&regional>=0&&regional<=200,bad);
    // Older exports could retain checkout dollars even after every order
    // was fully reversed. The zero and full reversal endpoints must match.
    check((returns===0)===(refund===0)&&(returns===100)===(refund===100),bad);
    const extra=rows.has('Next spend only/fixedCash')?get('Next spend only/fixedCash',true):null;
    const handling=extra===null?0:get('Next spend only/handlingPerReversal');
    const costPerOrder=handling*returns/100;
    check(extra===null||extra>=0&&extra<=1e11&&handling>=0&&handling<=1e11&&
        get('Next spend only/handlingPerGrossOrder')===costPerOrder,bad);
    const arms=prices.map(price=>{
        const prefix='$'+price+' ',calc=prefix+'calculation/';
        const margin=get(calc+'margin'),budget=get(calc+'breakEven',true);
        // Paid evidence exports round-trip numbers at full precision.
        const checkout=Number(price)*regional/100*(1-discount/100);
        check(margin===checkout*(1-refund/100)*(1-tax/100)*share/100-support*(1-returns/100),bad);
        check(get(calc+'price')===Number(price)&&budget===(cash+labor===0?0:margin>0?Math.ceil((cash+labor)/margin):null),bad);
        const stage=extra===null?null:get(prefix+'next spend only/incrementalBreakEven',true);
        if(extra!==null){
            const unit=get(prefix+'next spend only/marginAfterHandling');
            check(unit===margin-costPerOrder&&stage===(unit>0?Math.ceil(extra/unit):null),bad);
        }
        const raw=['eligible','unknown','bought','reversed','gross','returned'].map(k=>get(prefix+'input/'+k,true));
        const state=raw.every(v=>v===null)?'empty':raw.some(v=>v===null)?'incomplete':'complete';
        check(rows.get(calc+'state')===state,bad);
        const arm={state,margin,budget,stage};
        if(state!=='complete')return arm;
        const [n,unknown,bought,reversed,gross,returned]=raw;
        const kept=bought-reversed,net=get(calc+'net');
        check(raw.slice(0,4).every(v=>whole(v,1e8))&&n>0&&bought+unknown<=n&&kept>=0&&
            gross>=returned&&returned>=0&&(reversed>0)===(returned>0)&&(kept>0)===(gross>returned)&&
            get(calc+'kept')===kept&&net===(gross-returned)*(1-tax/100)*share/100-kept*support,bad);
        // Older exports could treat a total in cents as dollars and reverse
        // the price comparison. Verify the same independent checks as Revenue.
        const list=Math.round(Number(price)*100),back=Math.round(returned*100);
        const keptOver=Math.max(0,Math.round(gross*100)-back-kept*list)/100;
        const reversedOver=Math.max(0,back-reversed*list)/100;
        if(keptOver||reversedOver){
            check(rows.get(calc+'reviewedUSD')==='1',
                'Check the $'+price+' group in Revenue. Verify above-list USD totals and export Paid evidence again.');
            check(get(calc+'keptOverList')===keptOver&&get(calc+'reversedOverList')===reversedOver,bad);
        }else check(!['reviewedUSD','keptOverList','reversedOverList'].some(key=>rows.has(calc+key)),bad);
        return {...arm,n,unknown,kept,net};
    });
    const status=rows.get('Comparison/status');
    const matched=get('Comparison/comparable');
    check([0,1].includes(matched),bad);
    // Rebuild the Revenue comparison from assignments and receipts. Include
    // unresolved outcomes in the upper end of each 97.5% Wilson interval.
    const bound=(a,high)=>solo.wilson(a.kept+(high?a.unknown:0),a.n,2.2414027276)[high?1:0]*(a.net/a.kept);
    const [a,b]=arms;
    const expected=arms.every(v=>v.state==='empty')?'empty':
        arms.some(v=>v.state!=='complete')?'incomplete':!matched?'descriptive':
        arms.some(v=>v.net<=0||!v.kept)?'insufficient':
        bound(a,false)>bound(b,true)?'baseline':bound(b,false)>bound(a,true)?'challenger':'overlap';
    check(expected===status,bad);
    return {budget:cash+labor,extra,arms,status};
}

const version='nsj-paired-offer/1';
function plan({target,gain,loss}){
    check(whole(target)&&target>=2,'Set a fixed target of 2–100,000 independent pairs per offer.');
    check(whole(gain,1e7)&&gain>0,'Enter a positive minimum gain to the cent.');
    check(whole(loss,10000)&&loss<10000,'Enter a maximum drop of 0 to 99.99 percentage points.');
    return {version,target,gain,loss};
}
function dumpPlan(settings){
    const p=plan(settings);
    return JSON.stringify({version,windowDays:14,centsPerSeat:[999,1299],pairsPerOffer:p.target,
        minimumGainCentsPerAssignedPair:p.gain,allowedDropBasisPoints:p.loss,
        endpoint:'Two paid seats retained per assigned pair',
        rule:'Require complete settlement, positive challenger contribution, minimum observed gain and a conservative retention difference inside the allowed drop. Replicate only.'},null,2)+'\n';
}
function loadPlan(text){
    const bad='Use an unmodified paired-offer plan JSON.';
    check(typeof text==='string'&&text.length<1024,bad);
    let data;
    try{data=JSON.parse(text);}catch{throw Error(bad);}
    check(data&&data.version===version,bad);
    const p=plan({target:data.pairsPerOffer,gain:data.minimumGainCentsPerAssignedPair,loss:data.allowedDropBasisPoints});
    const canonical=JSON.parse(dumpPlan(p));
    check(Object.keys(canonical).length===Object.keys(data).length&&
        Object.keys(canonical).every(k=>JSON.stringify(canonical[k])===JSON.stringify(data[k])),bad);
    return p;
}
const fields=[
    ['n','Assigned pairs'],['unknown','Payment unresolved'],['two','Two seats kept'],['one','One seat kept'],
    ['reversed','Seats reversed'],['proceeds','Studio receipts ($)',true],['support','Direct support ($)',true],
    ['known','Second trip observed'],['returned','Both rode again']
];
function group(p,r,priceCents){
    const {n,unknown,two,one,reversed,proceeds,support}=r;
    for(const [key,label,dollars] of fields){
        if((key==='known'||key==='returned')&&r[key]==null)continue;
        check(whole(r[key],dollars?1e11:2*p.target),'Check '+label.toLowerCase()+'.');
    }
    check(n>0&&n<=p.target,'Keep all assignments within the fixed target.');
    check(two+one+unknown<=n,'Confirmed and unresolved pairs exceed assignments.');
    const kept=2*two+one;
    check(kept+reversed<=2*(n-unknown),'More seats than available in settled pairs.');
    check(proceeds<=kept*priceCents,'Studio receipts exceed the face value of retained seats.');
    const known=r.known??0,returned=r.returned??0;
    check((r.known==null)===(r.returned==null)&&returned<=known&&known<=two,
        'Use both return counts or leave both blank. Returns ≤ observed ≤ two-seat pairs.');
    // The extremes include all unresolved payments as failed / retained.
    // Two 97.5% Wilson intervals give an approximate joint 95% envelope.
    const z=2.2414027276;
    const interval=[solo.wilson(two,n,z)[0],solo.wilson(two+unknown,n,z)[1]];
    return {n,unknown,two,one,zero:n-unknown-two-one,kept,reversed,proceeds,support,known,returned,
        interval,joint:[returned/n,(returned+two-known+unknown)/n],net:proceeds-support,
        perPair:unknown?null:(proceeds-support)/n};
}
function compare(p,raw){
    p=plan(p);
    check(Array.isArray(raw)&&raw.length===2,'Use both offers.');
    const arms=raw.map((r,i)=>{
        if(!r)return null;
        try{return group(p,r,i?1299:999);}catch(e){throw Error('$'+prices[i]+'. '+e.message);}
    });
    if(arms.some(r=>!r||r.n<p.target))return {arms,state:'collect'};
    const [a,b]=arms;
    const band=[b.interval[0]-a.interval[1],b.interval[1]-a.interval[0]];
    if(a.unknown||b.unknown)return {arms,band,state:'unresolved'};
    // Equal precommitted denominators. Keep the dollar comparison in cents.
    const difference=b.net-a.net;
    const earnings=difference>=p.target*p.gain&&b.net>0;
    const state=!earnings||band[1]<-p.loss/10000?'hold':
        band[0]>=-p.loss/10000?'repeat':'uncertain';
    return {arms,band,state,delta:difference/p.target};
}
function next({study,pairs,paid},trial){
    if(pairs?.ticketHold||pairs?.privacyHold)return ['Stop paired sessions',
        'A ticket or marker safety hold remains. Fix the cause and repeat on a fresh build before recruiting.'];
    if(paid?.arms.some(a=>a.margin<=0||a.state==='complete'&&a.kept&&a.net<=0))
        return ['Revisit costs before spending','At least one offer lacks positive contribution in the model or a settled sample. Check discounts, tax, support and reversals.'];
    if(study?.pilot==='review')return ['Repair the first walk','Repeat the pilot with new players after fixing signs or role expectations.'];
    if(['review','redesign'].includes(study?.demo))return ['Review the demo','Look for misunderstood transfers, short sessions and repeated scenery before promoting the game.'];
    if(pairs?.failed)return ['Review the failed pairs','Check the most common observed barriers before a wider trial. A refusal is a valid outcome.'];
    if(!study||study.pilot!=='met'||study.demo!=='met')return ['Verify the first journey','Review the consented pilot and demo study. Include early exits and compare eligible and observed returns.'];
    if(!pairs||pairs.unknown)return ['Check the companion experience','Use eight independent unpaid pairs. Keep incomplete and withdrawn slots in the denominator.'];
    if(study.reach!=='met')return ['Verify store reach','Review ten weeks of net additions. Keep spending capped while reach is unknown or below the internal target.'];
    if(!paid||paid.arms.some(v=>v.state!=='complete'||v.unknown||!v.kept))return ['Paid demand remains unverified',
        'Review actual paid cohorts only if authorized and measurable. Free observations and modeled orders cannot establish demand.'];
    if(paid.status==='descriptive')return ['Keep individual offers separate','Market or timing differences could explain the results. Review the exposure and cohort definitions.'];
    if(trial?.state==='repeat')return ['Plan an independent replication','Repeat the buyer-pair comparison with fresh consent and a separate cohort. Also verify the full budget and Steam checks.'];
    return ['Review remaining commercial risks','Check the paid offer comparison, real Steam invitations, support costs and independent replication. Do not combine populations.'];
}
const api={walk,companions,revenue,plan,dumpPlan,loadPlan,fields,prices,compare,next};
if(node)module.exports=api;else root.StudyReviewModel=api;
})(globalThis);
