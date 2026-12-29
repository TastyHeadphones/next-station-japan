'use strict';

// Offline QA model. No Steam client, Web API, credential, payment or durable grant.
// Only a trusted reconciler could produce this normalized timeline in production.
// "seq" is local per account on that service, not a field supplied by Steam.
const plans = Object.freeze({
    monthly: Object.freeze({cents: 299, minDays: 27, maxDays: 32}),
    annual: Object.freeze({cents: 2999, minDays: 364, maxDays: 367})
});
function requireValue(value, reason) {
    if (!value) throw Error(reason);
}
function timestamp(value) {
    requireValue(typeof value === 'string' && /^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\dZ$/.test(value),
        'Expected UTC date including seconds');
    const ms = Date.parse(value);
    requireValue(Number.isFinite(ms) && new Date(ms).toISOString() === value.replace('Z','.000Z'),
        'Invalid UTC date');
    return ms;
}
function id(value) {
    requireValue(typeof value === 'string' && /^[a-zA-Z0-9_-]{1,64}$/.test(value),
        'Invalid opaque identifier');
    return value;
}
function quoteMatches(record, plan) {
    requireValue(Object.hasOwn(plans,plan) && record.plan === plan && record.currency === 'USD' &&
        record.cents === plans[plan].cents, 'Unexpected plan or amount in USD fixture');
}

// Invite, approval and time passing alone must never yield access. A snapshot at
// a given server time is reconstructed deterministically from the trusted log.
function replay(account, events, serverAsOf, online=true) {
    id(account);
    const now = timestamp(serverAsOf);
    const base = {baseGame:true, multiplayerPaywall:false, journal:true};
    const inactive = reason => ({...base,archive:false,canEnroll:false,
        status:reason, renewal:false, plan:null, paidThrough:null});
    if (!online) return inactive('offline');
    const seen = new Map(), agreements = new Set(), orders = new Map();
    let lastTime=-Infinity, current=null, pending=null, closed=false;
    function live(at) {
        return !!current && !current.revoked && at < current.end;
    }
    for (const e of events) {
        requireValue(e && e.account===account && e.app==='nsj-fixture', 'Account or app mismatch');
        requireValue(Number.isSafeInteger(e.seq) && e.seq>0,'Invalid sequence');
        const fingerprint=JSON.stringify(e,Object.keys(e).sort());
        if (seen.has(e.seq)) {
            requireValue(seen.get(e.seq)===fingerprint,'Conflicting sequence replay');
            continue;
        }
        if (e.seq!==seen.size+1) return inactive('reconcile missing report');
        const at=timestamp(e.at);
        requireValue(at>=lastTime && at<=now,'Out-of-order or future report');
        seen.set(e.seq,fingerprint);
        lastTime=at;
        if (e.kind==='close') {
            closed=true;
            pending=null;
            if (current) current.renewal=false;
            continue;
        }
        const agreement=id(e.agreement);
        if (e.kind==='offer') {
            requireValue(!closed && !pending && !live(at) && !current?.renewal && !agreements.has(agreement),
                'Conflicting, reused or disabled agreement');
            quoteMatches(e,e.plan);
            agreements.add(agreement);
            pending={agreement,plan:e.plan,approved:false};
            continue;
        }
        if (e.kind==='approve' || e.kind==='deny') {
            requireValue(pending && pending.agreement===agreement,'Unknown offer');
            if (e.kind==='approve') pending.approved=true;
            else pending=null;
            continue;
        }
        if (e.kind==='settled') {
            const order=id(e.order);
            const prior=orders.get(order);
            if (prior) {
                // A processor may report the same settled order more than once.
                requireValue(prior.agreement===agreement && prior.until===e.until,'Conflicting order replay');
                quoteMatches(e,prior.plan);
                continue;
            }
            const initial=pending && pending.agreement===agreement;
            requireValue(!closed && (initial ? pending.approved :
                (!pending && current && current.renewal && current.agreement===agreement &&
                    at>=current.end && at-current.end<=7*86400000)), 'Settlement lacks a valid agreement');
            const plan=initial?pending.plan:current.plan;
            quoteMatches(e,plan);
            const end=timestamp(e.until);
            // The endpoint is given by the service. These loose ranges catch
            // malformed test data without assuming that every month has 30 days.
            const term=(end-at)/86400000;
            requireValue(term>=plans[plan].minDays && term<=plans[plan].maxDays,'Invalid paid term');
            orders.set(order,{agreement,plan,until:e.until});
            current={agreement,plan,order,end,until:e.until,renewal:true,revoked:false,failed:false};
            pending=null;
            continue;
        }
        if (e.kind==='refund' || e.kind==='chargeback') {
            const order=id(e.order);
            requireValue(orders.get(order)?.agreement===agreement,'Unknown reversal');
            if (current?.order===order) {
                current.revoked=true;
                current.renewal=false;
            }
            continue;
        }
        requireValue(agreements.has(agreement),'Unknown agreement');
        requireValue(['cancel','resume','failed'].includes(e.kind),'Unknown report');
        if (agreement===pending?.agreement && e.kind==='cancel') {
            pending=null;
            continue;
        }
        if (agreement!==current?.agreement) continue; // Superseded agreement.
        if (e.kind==='cancel') current.renewal=false;
        if (e.kind==='resume') {
            requireValue(!closed && live(at) && !pending, 'Cannot resume this term');
            current.renewal=true;
        }
        if (e.kind==='failed') {
            requireValue(current.renewal && at>=current.end,'Unexpected failed renewal');
            current.failed=true;
        }
    }
    if (pending) return inactive(pending.approved?'awaiting settlement':'awaiting approval');
    const active=live(now);
    const status=active?(current.renewal?'active':'ending'):
        closed?'closed':!current?'no agreement':current.revoked?'reversed':
        current.failed&&current.renewal?'payment failed':'expired';
    const renewal=!!current?.renewal && !closed;
    return {...base, archive:active, status, renewal,
        canEnroll:!closed && !active && !renewal,
        plan:current?.plan??null, paidThrough:current&&!current.revoked?current.until:null};
}

function sample() {
    const account='passenger';
    const events=[];
    const rows=[];
    function observe(at,online=true) {
        const state=replay(account,events,at,online);
        rows.push({at,action:online?events.at(-1)?.kind:'offline',status:state.status,
            archive:state.archive,baseGame:state.baseGame,paidThrough:state.paidThrough});
    }
    function add(day,kind,fields={}) {
        const at=day+'T12:00:00Z';
        events.push({app:'nsj-fixture',account,seq:events.length+1,agreement:'A',at,kind,...fields});
        observe(at);
    }
    const month={plan:'monthly',cents:299,currency:'USD'};
    const year={agreement:'B',plan:'annual',cents:2999,currency:'USD'};
    add('2028-01-01','offer',month);
    add('2028-01-01','approve');
    add('2028-01-01','settled',{...month,order:'1',until:'2028-02-01T12:00:00Z'});
    observe('2028-01-12T12:00:00Z',false);
    add('2028-02-01','settled',{...month,order:'2',until:'2028-03-01T12:00:00Z'});
    add('2028-02-12','cancel');
    add('2028-03-01','offer',year);
    add('2028-03-01','approve',{agreement:'B'});
    add('2028-03-01','settled',{...year,order:'3',until:'2029-03-01T12:00:00Z'});
    add('2028-03-02','refund',{agreement:'B',order:'3'});
    add('2028-03-03','close');
    return rows;
}
module.exports={replay,sample};
if (require.main===module) {
    if (process.argv[2]) {
        const data=JSON.parse(require('node:fs').readFileSync(process.argv[2],'utf8'));
        console.log(JSON.stringify(replay(data.account,data.events,data.serverAsOf,data.online),null,2));
    } else {
        console.log('Archive Club QA only · simulated service reports · no external calls');
        console.table(sample());
    }
}
