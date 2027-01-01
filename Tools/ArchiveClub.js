'use strict';

const scenario=new ArchiveScenario();
const el=id=>document.getElementById(id);
const period=plan=>plan==='monthly'?'month':'year';
const nameOf=plan=>plan==='monthly'?'Monthly':'Annual';
const money=cents=>'$'+(cents/100).toFixed(2);
const price=plan=>money(plans[plan].cents);
const difference=money(plans.monthly.cents*12-plans.annual.cents);
const formatted=new Intl.DateTimeFormat('en-GB',{day:'numeric',month:'short',year:'numeric',timeZone:'UTC'});
const when=at=>formatted.format(new Date(at))+' · '+at.slice(11,16)+' UTC';
const button=(action,label,primary=false)=>`<button data-act="${action}" class="${primary?'primary':''}">${label}</button>`;
const actions=(...buttons)=>`<div class="actions">${buttons.join('')}</div>`;
const ticket=rows=>'<dl class="ticket">'+rows.map(([key,value])=>`<div><dt>${key}</dt><dd>${value}</dd></div>`).join('')+'</dl>';
const note=message=>'<p class="note">'+message+'</p>';
const heading=title=>'<h2 id="state" tabindex="-1">'+title+'</h2>';
const terms='In this example, cancel in Steam account details before the next renewal. You keep archive access until the paid term ends. For an unused term, Steam permits refund requests within 48 hours of purchase or renewal. Steam decides eligibility.';
const content='Both paid options would give the same online access to illustrated station plans, bilingual essays and guided itineraries. No issues are on sale.';

function compare(){
    function choice(plan,title,total,interval,detail,label){
        return `<div class="choice"><h3>${title}</h3><div class="price">${total}<small>${interval}</small></div><p>${detail}</p>${button(plan,label,plan==='base')}</div>`;
    }
    return heading('Choose how to travel')+'<p>'+content+'</p><div class="choices">'+
        choice('base','Base game','$0','extra','Keep your game without a subscription. This is the default.','Stay with base')+
        choice('monthly','Monthly',price('monthly'),'per month','Renews monthly until cancelled.','Review monthly')+
        choice('annual','Annual',price('annual'),'per year','Renews yearly. Save '+difference+' over 12 monthly payments.','Review annual')+
        '</div><p>Prices in USD. Review a sample agreement before deciding. Nothing here starts a real subscription.</p>';
}
function review(v){
    const plan=v.plan;
    return heading('Review the '+plan+' option')+'<p>'+content+'</p>'+
        ticket([['Due today · USD',price(plan)],['Automatic renewal',price(plan)+' every '+period(plan)],
            ['First renewal',when(termEnd(scenario.at,plan))],['Term',plan==='annual'?'One year, paid up front':'One calendar month']])+
        '<p>'+terms+'</p>'+
        actions(button('deny','Decline'),button('approve','Simulate approval',true))+
        note('This is a mock authorization. Only a separate confirmation of settlement can unlock this sample archive.');
}
function passenger(v){
    if(v.dismissed)return heading('Base game only')+'<p>No subscription or upcoming club charge. Your travel and journal stay available.</p>'+actions(button('compare','Compare options'));
    if(v.status==='borrower')return heading('Family member view')+'<p>This scenario assumes access to a shared copy of the base game. The owner’s archive agreement stays with the owner. Billing records and controls are private.</p>'+actions(button('owner','Return to owner'))+note('Family access is a prototype assumption. Actual package eligibility needs confirmation.');
    if(v.status==='offline')return heading('Archive unavailable offline')+'<p>We cannot check the agreement while disconnected. Going offline does not cancel a renewal. Reconnect to check status before taking any action.</p>'+actions(button('online','Simulate reconnect',true));
    if(v.status==='closed'&&!v.reversal)return heading('Archive service closed')+'<p>All example terms have ended. Signups and renewals are closed. Your journeys and permanent extras stay separate.</p>';
    if(v.status==='awaiting approval')return review(v);
    if(v.status==='awaiting settlement'){
        const title=v.cancelled?'Renewal stopped · checking payment':
            v.priorReversal?'Previous term reversed · checking payment':'Checking payment';
        const reason=v.cancelled?'Renewal is off. The '+(v.dueRenewal?'renewal already due':'approved payment')+
            ' still needs a final report. A confirmed payment gives you the full paid term without further renewal.':
            v.priorReversal?'The reversal applies to your previous term. We still need to check whether the next term was paid.':
            'You approved the '+v.plan+' option. A confirmed payment is required for access.';
        return heading(title)+'<p>'+reason+'</p>'+ticket([
            ['Payment being checked',nameOf(v.plan)+' · '+price(v.plan)],
            [v.dueRenewal?'Renewal due':'Approved',when(v.eligibleFrom)],
            ['Renewal',v.cancelled?'Off':v.priorReversal?(v.renewal?'Still active':'Unconfirmed'):'Awaiting settlement']])+
            note('Do not start another agreement. Use the support desk to simulate the final report.')+
            actions(v.cancelled?'':button('cancel','Cancel renewal',true),button('desk','Show reporting controls ↓'));
    }
    const delayed=v.paidAt && v.paidAt!==v.reportedAt;
    const payment=delayed?[['Payment date',when(v.paidAt)],['Report received',when(v.reportedAt)]]:
        v.paidAt?[['Last confirmed payment',when(v.paidAt)]]:[];
    if(v.review)return heading('Payment under review')+
        '<p>This payment is dated after renewal stopped. Check the order with Steam Support. Renewal stays off.</p>'+
        ticket([['Plan · USD',nameOf(v.plan)+' · '+price(v.plan)],['Order',v.review.order],
            ['Renewal stopped',when(v.review.stoppedAt)],
            ...payment,[v.archive?'Access ends at':'Access ended at',when(v.paidThrough)],
            ['Archive',v.archive?'Available online':'Unavailable'],['Automatic renewal','Off']])+
        actions(button('desk','Review payment details ↓',true));
    if(v.reversal){
        const title=v.reversal.kind==='chargeback'?'Chargeback recorded':'Refund confirmed';
        const status=v.renewal===null?'Unconfirmed':v.renewal?'Still active':'Off';
        const info=v.closed?'Archive service closed. Signups and renewals remain off. Your base game and journal are unchanged.':
            v.renewal===null?'A reversal alone does not confirm cancellation. Check the agreement in Steam before choosing another plan.':
            v.renewal?'The agreement still renews. Cancel in Steam to prevent another charge.':
            'Renewal is confirmed off. Resolve any dispute with Steam Support before considering another agreement.';
        const options=v.renewal===null?button('desk','Check renewal status ↓'):
            v.renewal?button('cancel','Cancel renewal',true):
            button('base','Stay with base',true)+button('compare','Review other options');
        return heading(title)+'<p>The reversed term no longer gives archive access. '+info+'</p>'+
            ticket([['Reversed term',nameOf(v.plan)],['Order',v.charge.order+' · '+money(v.charge.cents)],
                ...payment,['Reversal confirmed',when(v.reversal.at)],['Renewal',status]])+(v.closed?'':actions(options));
    }
    if(v.status==='no agreement')return compare();
    const verify=v.status==='verify renewal';
    const checking=v.status==='expired' && v.renewal;
    const failed=v.status==='payment failed';
    const title=verify?'Payment confirmed · check renewal':checking?'Renewal unconfirmed':failed?'Payment needs attention':v.archive?
        v.renewal?'Archive access active':'Renewal cancelled':'Paid term ended';
    const end=v.paidThrough;
    const info=verify?'Your latest payment is separate from the reversed order. Check automatic renewal in Steam before changing plans.':
        checking?'The previous term ended. Archive access pauses until we confirm a new payment.':
        failed?'The renewal failed. Check your payment method in Steam. Only a confirmed settlement can restore access.':
        v.closed?'The club is closing. Your remaining paid time is protected and no more renewals are scheduled.':
        v.renewal?'The example gallery is available while connected. You can cancel in Steam account details.':
        v.archive?'You keep access until the end shown below. There is no further automatic charge.':
        'No renewal is scheduled. A different term requires a fresh choice and approval.';
    const next=v.archive && v.renewal?when(end):v.renewal||verify?'Check Steam for status':'None';
    let html=heading(title)+'<p>'+info+'</p>'+ticket([
        ['Plan · USD',nameOf(v.plan)+' · '+price(v.plan)],['Archive',v.archive?'Available online':'Unavailable'],
        ...payment,[v.archive?'Access ends at':'Access ended at',when(end)],
        ['Automatic renewal',verify?'Unconfirmed':v.renewal?price(v.plan)+' per '+period(v.plan):'Off'],['Next renewal',next]
    ]);
    if(delayed)html+=note('The report arrived after payment. Your original term dates stay the same. Receiving the report did not trigger an extra charge.');
    if(verify)html+=actions(button('cancel','Cancel renewal'),button('desk','Check renewal status ↓',true));
    else if(v.renewal)html+=actions(button('cancel','Cancel renewal',true),button('desk',failed?'Show recovery controls':'Show support controls'));
    else if(v.archive&&!v.closed)html+=actions(button('resume','Simulate resuming '+price(v.plan)+' per '+period(v.plan)),button('end','Advance to term end'));
    if(v.archive && !v.closed)html+=note('To change plans, cancel renewal and wait for paid time to end. Then choose and approve a new term. There is no automatic switch or prorated charge.');
    if(v.canEnroll) html+=actions(button('base','Stay with base',true),button('compare','Compare options'));
    return html;
}

const labels={reviewCleared:'Review closed · payment stands',offer:'Option selected',approve:'Authorization approved',deny:'No payment confirmed',settled:'Payment confirmed',
    cancel:'Renewal cancelled',resume:'Renewal restored',failed:'Renewal failed',refund:'Refund confirmed',
    chargeback:'Chargeback confirmed',billingActive:'Renewal still active',close:'Service closure confirmed'};
function guidance(v){
    if(v.status==='awaiting settlement'&&v.cancelled)
        return ['Reconcile the outstanding charge','Resolve the existing payment even after cancellation or closure. A delayed report confirms the earlier payment date. Never initiate another charge.'];
    if(v.review)return ['Check the payment date','Keep the verified term available until expiry. Confirm the outcome for this order before recording a reversal or closing the review. Neither outcome restarts renewal.'];
    if(v.priorReversal)return ['Check the newer order','The old reversal does not settle this renewal. Confirm payment separately from the agreement status.'];
    if(v.status==='verify renewal')return ['Check future billing','The receipt confirms only the paid dates shown. Verify the agreement separately before offering another plan.'];
    if(v.closed && v.reversal)return ['Closure · order reversed','The full reversal affects this order only. No further charge or new agreement.'];
    if(v.closed && v.archive)return ['Closing with paid time','Honor the paid term unless a full refund or chargeback is confirmed. Closure alone does not refund it.'];
    if(v.closed)return ['Closure','No new agreements or renewals. Honor all remaining paid time.'];
    if(v.dismissed)return ['No club enrollment','No charge is due. Never suggest a subscription to fix a base-game problem.'];
    if(v.archive)return v.renewal?
        ['Paid term confirmed','A reversal ends this term immediately. A cancellation leaves the paid time intact.'] :
        ['Ending at the paid boundary','Advance time to try a different plan. Resuming would restore the current rate.'];
    if(v.status==='expired' && v.renewal)return ['Report outstanding',
        'No access until payment is confirmed. Try cancelling before a delayed report arrives. Keep the original paid dates if the report confirms payment on the due date.'];
    if(v.status==='reversed'&&v.renewal===null)
        return ['Verify renewal separately','Simulate the agreement status returned by Steam. Keep another enrollment blocked until renewal is confirmed off.'];
    if(v.status==='reversed'&&v.renewal)
        return ['Renewal remains active','An active agreement gives no access to a reversed term. Simulate cancellation in the passenger view.'];
    return ({
        'no agreement':['Try a passenger journey','Choose a plan, simulate approval, then confirm or decline the payment report here.'],
        'awaiting approval':['Review in progress','Check the amount, schedule, cancellation path and online requirement before simulating approval.'],
        'awaiting settlement':['Verify the original order','Simulate a confirmed payment or a final report of no payment. Never retry a pending order.'],
        'expired':['Ready to switch','A new plan now requires separate authorization.'],
        'payment failed':['Reconcile after failure','Simulate a successful payment two days later. This example starts a new term from that settlement.'],
        'reversed':['Check the affected order','No entitlement carries over. Do not promise a refund or request card information.'],
        'borrower':['Separate account','Check the active account first. Never disclose another passenger’s billing history.'],
        'offline':['Connection unavailable','No agreement changes are possible. Refresh the status after reconnection.']
    })[v.status];
}

function desk(v){
    const [title,detail]=guidance(showOptions && v.canEnroll?{status:'no agreement'}:v);
    const options=scenario.actions();
    const group=(name,entries)=>{
        const widgets=entries.filter(([action])=>options.includes(action)).map(([action,label])=>button(action,label));
        return widgets.length?'<div class="small">'+name+'</div>'+actions(...widgets):'';
    };
    const hidden=v.status==='borrower'||v.status==='offline';
    const previous=v.status==='expired' && v.renewal;
    el('desk').innerHTML='<div class="clock"><div class="small">Simulated time</div><p>'+when(scenario.at)+'</p></div>'+
        '<h3>'+title+'</h3><p>'+detail+'</p>'+
        group('Test a report',[
            ['settle',v.cancelled?'Confirm existing payment':'Confirm payment'],['deny',v.status==='awaiting settlement'?'Confirm no payment':'Decline offer'],
            ['afterStop','Report payment after stop'],['reviewCleared','Review complete · payment stands'],
            ['billingActive','Confirm still active'],
            ...(v.status==='reversed'&&v.renewal===null?[['cancel','Confirm renewal off']]:[]),
            ['renew',v.archive?'Renew successfully':'Confirm payment today'],['fail','Fail renewal'],['recover','Recover in 2 days'],
            ['wait','Advance 2 days without a report'],['late','Receive delayed report (day 5)'],
            ['end',v.status==='reversed'?'Reach original renewal date':'Reach term end'],['refund',previous?'Refund previous term':'Confirm refund'],
            ['chargeback',previous?'Chargeback on previous term':'Chargeback']
        ])+group('Test a condition',[
            ['offline','Go offline'],['online','Reconnect'],['guest','Family member'],['owner','Return to owner'],['close','Close service']
        ]);
    el('ledger').hidden=hidden;
    el('caption').textContent='Simulated reports · '+(hidden?'hidden':scenario.events.length);
    el('events').innerHTML=hidden?'':scenario.events.slice().reverse().map(e=>
        `<li><strong>${e.seq} · ${labels[e.kind]}</strong> ${e.cents?money(e.cents):''}
        <small>${e.paidAt?'Received ':''}${when(e.at)} ${e.agreement||''} ${e.order||''}</small>
        ${e.paidAt?'<small>Paid '+when(e.paidAt)+'</small>':''}
        ${e.until?'<small>Ends '+when(e.until)+'</small>':''}</li>`).join('') || '<li>No reports yet.</li>';
}
let showOptions=false;
function draw(){
    const v=scenario.snapshot();
    el('player').innerHTML=showOptions && v.canEnroll?compare():passenger(v);
    desk(v);
    el('notice').textContent=el('state').textContent+'. '+el('desk').querySelector('h3').textContent;
}
function jump(id){
    el(id).focus({preventScroll:true});
    const target=id==='support'?el('support').closest('aside'):el('player');
    target.scrollIntoView({block:target.offsetHeight>innerHeight?'start':'nearest'});
}
document.addEventListener('click',event=>{
    const target=event.target.closest('button');
    if(!target)return;
    const action=target.dataset.act;
    if(action==='desk'||target.id==='toDesk')return jump('support');
    if(target.id==='toPlayer')return jump('state');
    if(action==='compare'){
        if(scenario.dismissed)scenario.act(action);
        showOptions=true;
    }else{
        scenario.act(action);
        if(!['guest','owner','offline','online'].includes(action))showOptions=false;
    }
    if(action==='reset')el('ledger').open=false;
    draw();
    jump('state');
});
draw();
