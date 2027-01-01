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
    requireValue(typeof plan==='string' && Object.hasOwn(plans,plan) && record.plan === plan && record.currency === 'USD' &&
        record.cents === plans[plan].cents, 'Unexpected plan or amount in USD fixture');
}

// Invite, approval and time passing alone must never yield access. A snapshot at
// a given server time is reconstructed deterministically from the trusted log.
function replay(account, events, serverAsOf, online) {
    id(account);
    requireValue(typeof online==='boolean','Expected explicit boolean online status');
    requireValue(Array.isArray(events),'Expected a list of reports');
    const now = timestamp(serverAsOf);
    const base = {baseGame:true, multiplayerPaywall:false, journal:true};
    const inactive = reason => ({...base,archive:false,canEnroll:false,
        status:reason, renewal:null, plan:null, paidThrough:null});
    if (!online) return inactive('offline');
    const seen = new Map(), agreements = new Set(), orders = new Map(), reserved = new Set();
    let lastTime=-Infinity, current=null, pending=null, closed=false;
    function live(at) {
        return !!current && !current.revoked && at < current.end;
    }
    function reserve(order){
        requireValue(!orders.has(order) && !reserved.has(order),'Order already used');
        reserved.add(order);
    }
    // Neither cancellation nor reversing the previous order resolves a
    // separate renewal that was already due. Keep its original boundary.
    function holdDue(at){
        if(!pending && current && !current.failed && at>=current.end &&
            current.renewal!==false){
            pending={agreement:current.agreement,plan:current.plan,approved:true,
                cancelled:false,dueRenewal:true,eligibleFrom:current.until};
        }
    }
    function stopPending(stamp){
        if(pending?.dueRenewal)current.renewal=false;
        if(pending?.approved){
            pending.cancelled=true;
            pending.stoppedAt??=stamp;
        }
        else pending=null;
    }
    function stopRenewing(at,stamp){
        if(!current)return;
        holdDue(at);
        if(pending?.dueRenewal)stopPending(stamp);
        current.renewal=false;
    }
    function noPayment(){
        if(pending.dueRenewal)current.failed=true;
        pending=null;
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
            stopPending(e.at);
            stopRenewing(at,e.at);
            continue;
        }
        const agreement=id(e.agreement);
        if (e.kind==='offer') {
            requireValue(!closed && !pending && !current?.review && !live(at) && (!current || current.renewal===false) && !agreements.has(agreement),
                'Conflicting, reused or disabled agreement');
            quoteMatches(e,e.plan);
            const order=e.order===undefined?null:id(e.order);
            if(order)reserve(order);
            agreements.add(agreement);
            pending={agreement,plan:e.plan,approved:false,cancelled:false,order};
            continue;
        }
        if (e.kind==='approve' || e.kind==='deny') {
            requireValue(pending && pending.agreement===agreement,'Unknown offer');
            if(e.order!==undefined){
                const order=id(e.order);
                if(pending.order)requireValue(pending.order===order,'Order mismatch');
                else{
                    reserve(order);
                    pending.order=order;
                }
            }
            if (e.kind==='approve'){
                requireValue(!pending.cancelled && !closed,'Agreement already cancelled');
                if(!pending.approved)pending.eligibleFrom=e.at;
                pending.approved=true;
            }else noPayment(); // Final no-payment report, never just a timeout.
            continue;
        }
        if (e.kind==='settled') {
            const order=id(e.order);
            const prior=orders.get(order);
            if (prior) {
                // A retry can have a later arrival time. It cannot change
                // the payment date, term or quote of a recognized purchase.
                requireValue(prior.agreement===agreement && prior.until===e.until,'Conflicting order replay');
                requireValue(e.paidAt===undefined || prior.paidAt===e.paidAt,'Conflicting payment date');
                quoteMatches(e,prior.plan);
                continue;
            }
            // A trusted report may arrive after a cancellation or closure.
            // Limits on initiating retries do not invalidate paid receipts.
            requireValue(!reserved.has(order) || pending?.order===order,'Order already used');
            if(pending){
                requireValue(pending.approved && pending.agreement===agreement,
                    'Settlement lacks a valid agreement');
                requireValue(!pending.order || pending.order===order,'Order mismatch');
            }else{
                requireValue(!closed && current && current.renewal===true &&
                    current.agreement===agreement && at>=current.end,'Settlement lacks a valid agreement');
            }
            const plan=pending?pending.plan:current.plan;
            quoteMatches(e,plan);
            // "at" orders reports as consumed. A delayed report must use
            // the independently confirmed payment date to check the term.
            // Legacy fixtures with a single clock are immediate payments.
            const paidAt=e.paidAt===undefined?e.at:e.paidAt;
            const paid=timestamp(paidAt);
            const earliest=pending?timestamp(pending.eligibleFrom):current.end;
            requireValue(paid>=earliest && paid<=at,'Payment outside verified interval');
            const end=timestamp(e.until);
            // The endpoint is given by the service. These loose ranges catch
            // malformed test data without assuming that every month has 30 days.
            const term=(end-paid)/86400000;
            requireValue(term>=plans[plan].minDays && term<=plans[plan].maxDays,'Invalid paid term');
            orders.set(order,{agreement,plan,until:e.until,paidAt});
            // A late receipt proves paid time, not future billing status.
            const renewal=closed||pending?.cancelled?false:pending?.dueRenewal?current.renewal:true;
            current={agreement,plan,order,end,until:e.until,
                paidAt,reportedAt:e.at,renewal,revoked:false,failed:false};
            // A delayed report alone is routine. A charge dated strictly
            // after the first stop needs its own order-specific resolution.
            if(pending?.stoppedAt && paid>timestamp(pending.stoppedAt))
                current.review={stoppedAt:pending.stoppedAt,order};
            pending=null;
            continue;
        }
        if (e.kind==='refund' || e.kind==='chargeback') {
            const order=id(e.order);
            requireValue(orders.get(order)?.agreement===agreement,'Unknown reversal');
            if (current?.order===order && !current.revoked) {
                holdDue(at);
                current.revoked=true;
                current.review=null;
                // Keep the first confirmation even when service closure
                // takes precedence over "reversed" in the overall status.
                current.reversal={kind:e.kind,at:e.at};
                // Reversing this purchase says nothing about the agreement.
                // Preserve an earlier confirmed cancellation, otherwise wait.
                if(current.renewal)current.renewal=null;
            }
            continue;
        }
        if(e.kind==='reviewCleared'){
            requireValue(current?.review && current.agreement===agreement && current.order===id(e.order),
                'No matching payment review');
            current.review=null;
            continue;
        }
        requireValue(agreements.has(agreement),'Unknown agreement');
        requireValue(['cancel','resume','failed','billingActive'].includes(e.kind),'Unknown report');
        if (agreement===pending?.agreement && e.kind==='cancel') {
            stopPending(e.at);
            continue;
        }
        if(agreement===pending?.agreement && pending.dueRenewal && e.kind==='failed'){
            noPayment();
            continue;
        }
        if (agreement!==current?.agreement) continue; // Superseded agreement.
        if (e.kind==='cancel') stopRenewing(at,e.at);
        if (e.kind==='billingActive') {
            requireValue(!closed && (!pending||pending.dueRenewal) &&
                (current.renewal===null || (current.revoked && current.renewal===true)),
                'Unexpected renewal confirmation');
            current.renewal=true;
        }
        if (e.kind==='resume') {
            requireValue(!closed && live(at) && !pending && !current.review, 'Cannot resume this term');
            current.renewal=true;
        }
        if (e.kind==='failed') {
            requireValue(current.renewal && at>=current.end,'Unexpected failed renewal');
            current.failed=true;
        }
    }
    if (pending) return {...inactive(pending.approved?'awaiting settlement':'awaiting approval'),
        plan:pending.plan,closed,cancelled:pending.cancelled,
        renewal:pending.cancelled?false:pending.dueRenewal?current.renewal:null,
        priorReversal:!!pending.dueRenewal && current.revoked,
        eligibleFrom:pending.eligibleFrom??null,settledOrder:current?.order??null,
        dueRenewal:!!pending.dueRenewal,pendingOrder:pending.order??null};
    const active=live(now);
    const status=current?.review?'payment review':current && !current.revoked && current.renewal===null?'verify renewal':
        active?(current.renewal?'active':'ending'):
        closed?'closed':!current?'no agreement':current.revoked?'reversed':
        current.failed&&current.renewal?'payment failed':'expired';
    const renewal=closed||!current?false:current.renewal;
    return {...base, archive:active, status, renewal,closed,
        ...(current?.revoked?{reversal:current.reversal}:{}),
        ...(current?.review?{review:current.review}:{}),
        canEnroll:!closed && !active && !current?.review && renewal===false,
        settledOrder:current?.order??null,paidAt:current?.paidAt??null,reportedAt:current?.reportedAt??null,
        plan:current?.plan??null, paidThrough:current&&!current.revoked?current.until:null};
}

// Sample *service* schedule, independent of the browser clock. Normal renewals
// return to the preferred day after a short month. A late settlement starts
// fresh on its settlement date. Real dates would come from reconciled records.
function termEnd(at,plan,preferredDay) {
    const date=new Date(timestamp(at));
    const day=preferredDay || date.getUTCDate();
    date.setUTCDate(1);
    date.setUTCMonth(date.getUTCMonth()+(plan==='annual'?12:1));
    const last=new Date(Date.UTC(date.getUTCFullYear(),date.getUTCMonth()+1,0));
    date.setUTCDate(Math.min(day,last.getUTCDate()));
    return date.toISOString().replace('.000Z','Z');
}

const start='2028-01-31T12:00:00Z';
class ArchiveScenario {
    constructor() {
        this.at=start;
        this.events=[];
        this.online=true;
        this.guest=false;
        this.dismissed=false;
    }
    snapshot() {
        const state=replay('fixture',this.events,this.at,this.online);
        if(this.guest) {
            // No owner records are exposed on the simulated borrower screen.
            return {...replay('borrower',[],this.at,this.online),status:'borrower',canEnroll:false};
        }
        // Follow the first verified report for this payment, not a
        // duplicate receipt or a replay of an older order.
        const charge=state.settledOrder?
            this.events.find(e=>e.kind==='settled' && e.order===state.settledOrder):null;
        return {...state,charge,dismissed:this.dismissed && state.canEnroll};
    }
    actions() {
        if(this.guest)return ['owner','reset'];
        if(!this.online)return ['online','reset'];
        const v=this.snapshot();
        const out=['offline','guest','reset'];
        if(!v.closed)out.push('close');
        if(v.dismissed)out.push('compare');
        else if(v.canEnroll)out.push('monthly','annual','base');
        if(v.status==='awaiting approval')out.push('approve','deny');
        if(v.status==='awaiting settlement'){
            out.push('settle','late','deny');
            if(v.priorReversal && v.renewal===null)out.push('billingActive');
            out.push(v.cancelled?'afterStop':'cancel');
            return out;
        }
        if(v.review){
            if(v.archive)out.push('end');
            out.push('reviewCleared','refund','chargeback');
            return out;
        }
        if(v.status==='verify renewal'){
            out.push('billingActive','cancel');
            if(v.archive)out.push('end','refund','chargeback');
            return out;
        }
        if(v.status==='reversed'){
            if(v.renewal===null)out.push('billingActive');
            if(v.renewal!==false)out.push('cancel');
            if(v.renewal!==false && this.at<v.charge.until)out.push('end');
            return out;
        }
        if(v.archive){
            // Closure prevents new charges. It does not prevent a final
            // reversal report against a term we are still honoring.
            out.push('end','refund','chargeback');
            if(!v.closed)out.push(v.renewal?'cancel':'resume');
        }
        if(v.renewal){
            if(v.status==='payment failed')out.push('recover','cancel');
            else {out.push('renew','fail');if(!v.archive)out.push('cancel');}
            if(v.status==='expired'){
                out.push('late','refund','chargeback');
                if(this.at===v.paidThrough)out.push('wait');
            }
        }
        return out;
    }
    act(action) {
        requireValue(this.actions().includes(action),'Unavailable scenario action');
        const v=this.snapshot();
        const events=this.events;
        const previous=events.at(-1);
        const seq=events.length+1;
        let at=this.at;
        let agreement=previous?.agreement;
        let report;
        const quote=plan=>({plan,cents:plans[plan].cents,currency:'USD'});
        const daysAfter=(date,days)=>new Date(timestamp(date)+days*86400000).toISOString().replace('.000Z','Z');
        switch(action){
            case 'reset': Object.assign(this,new ArchiveScenario());break;
            case 'offline': case 'online': this.online=action==='online';break;
            case 'guest': case 'owner': this.guest=action==='guest';break;
            case 'base': case 'compare': this.dismissed=action==='base';break;
            case 'monthly': case 'annual':
                agreement='A'+seq;
                report={kind:'offer',order:'O'+seq,...quote(action)};
                break;
            case 'end':
                // The clock reaches the exclusive endpoint before another
                // payment is reported. In particular, it never extends a term.
                this.at=v.paidThrough??v.charge.until;
                break;
            case 'wait': this.at=daysAfter(at,2);break;
            case 'settle': case 'recover': case 'renew': case 'late': case 'afterStop': {
                if(action==='renew' && v.archive)at=v.paidThrough;
                if(action==='recover')at=daysAfter(at,2);
                // Only this explicit example assumes payment on the due
                // date and a report five days later. No term is inferred
                // from silence, cancellation or a clock-only advance.
                const due=v.eligibleFrom??v.paidThrough;
                const paidAt=action==='late'?due:action==='afterStop'?daysAfter(at,1):at;
                if(action==='afterStop')at=daysAfter(paidAt,2);
                if(action==='late')at=daysAfter(paidAt,5);
                const onTime=(action==='renew'||v.dueRenewal||v.status==='expired') && paidAt===due;
                const anchor=onTime?v.charge.anchor:new Date(paidAt).getUTCDate();
                report={kind:'settled',order:v.pendingOrder||'O'+seq,...quote(v.plan),anchor,
                    ...(paidAt!==at?{paidAt}:{}),until:termEnd(paidAt,v.plan,anchor)};
                break;
            }
            case 'approve': case 'deny':
                report={kind:action,...(v.pendingOrder?{order:v.pendingOrder}:{})};
                break;
            case 'fail': if(v.archive)at=v.paidThrough;report={kind:'failed'};break;
            case 'reviewCleared': case 'refund': case 'chargeback':
                report={kind:action,agreement:v.charge.agreement,order:v.charge.order};break;
            default: report={kind:action};
        }
        if(report){
            const row={account:'fixture',app:'nsj-fixture',seq,at,agreement,...report};
            replay('fixture',[...events,row],at,this.online); // Validate before changing the displayed history.
            events.push(row);
            this.at=at;
        }
        return this.snapshot();
    }
}
const archiveModel={replay,plans,termEnd,ArchiveScenario};
if(typeof module!=='undefined')module.exports=archiveModel;
