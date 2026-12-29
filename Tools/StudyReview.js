'use strict';
(()=>{
const m=StudyReviewModel, by=id=>document.getElementById(id);
let protocol=null, comparison=null, active=false, fileKind=null, reading=false;
const sources={}, readers={study:m.walk,pairs:m.companions,paid:m.revenue,plan:m.loadPlan};
const number=x=>x==null?'—':x.toLocaleString('en-US',{maximumFractionDigits:2});
const usd=(x,digits=2)=>x==null?'—':x.toLocaleString('en-US',{style:'currency',currency:'USD',minimumFractionDigits:digits,maximumFractionDigits:digits});
const pct=x=>(100*x).toFixed(1)+'%';
const points=x=>(x*100).toFixed(2)+' pp';
const ratio=(a,b)=>b?number(a)+' / '+number(b):'—';
const range=b=>pct(b[0])+' – '+pct(b[1]);
const badge=text=>'<span class="badge">'+text+'</span>';
const metrics=rows=>'<dl>'+rows.map(([label,v])=>'<div><dt>'+label+'</dt><dd>'+v+'</dd></div>').join('')+'</dl>';
const note=text=>'<p class="note">'+text+'</p>';
const table=rows=>'<table><thead><tr><th scope="col">Measure</th><th scope="col">$9.99</th><th scope="col">$12.99</th></tr></thead><tbody>'+
    rows.map(([label,...values])=>'<tr><th scope="row">'+label+'</th>'+values.map(v=>'<td>'+v+'</td>').join('')+'</tr>').join('')+'</tbody></table>';
const states={collect:'Awaiting observations',review:'Review',met:'Target met',redesign:'Redesign',cap:'Cap spending',rethink:'Review pitch',
    empty:'Blank',complete:'Entered',incomplete:'Partial'};
function follow(label,f){
    return '<p><strong>'+label+' · 7 days</strong></p><p>'+(f?
        number(f.returned)+' returned among '+number(f.observed)+' observed of '+number(f.eligible)+
        ' eligible. Allowing for missing outcomes gives '+range(f.bounds)+'.':'No eligible follow-up reported.')+'</p>';
}
function walk(v){
    if(!v)return '<p>Open the JSON backup from Save study to check navigation, demo depth, store reach and optional follow-up. Leave the example out.</p>';
    return badge('Pilot · '+states[v.pilot])+metrics([['Unaided',ratio(v.unaided,v.free)],['Expected passenger',ratio(v.role,v.free)]])+
        '<p>Free starts only. '+v.ja+' in Japanese and '+v.en+' in English. Target 30 or more with both represented, 80% unaided and 90% expecting passenger play.</p>'+
        follow('Pilot',v.pilotFollow)+'<hr>'+badge('Demo · '+states[v.demo])+
        metrics([['Transfers',ratio(v.complete,v.players)],['Median minutes',number(v.median)]])+
        '<p>Target 200 players, 70% completion and a 25-minute median. '+number(v.second)+' chose a second trip among '+
        number(v.secondKnown)+' observed. '+number(v.players-v.secondKnown)+' unknown.</p>'+follow('Demo',v.demoFollow)+
        note('Ten-week net wishlist change · '+number(v.net)+' ('+states[v.reach]+'). '+v.qualified+
            ' of four hypothetical offers have 100 replies. '+({collect:'Gather more survey replies.',lower:'Retest hypothetical $9.99.',higher:'Retest hypothetical $14.99.',unclear:'Survey comparison inconclusive.'})[v.preference]+
            ' This survey cannot establish sales.');
}
function free(v){
    if(!v)return '<p>Open the latest eight-pair observer export. Check lost tickets, marker revocation and the steps where pairs had difficulty.</p>';
    const stops=[v.ticketHold?'Ticket loss':'',v.privacyHold?'Marker persisted':''].filter(Boolean);
    return (stops.length?'<p class="alert"><strong>Safety hold</strong> · '+stops.join(' · ')+'</p>':
        badge(v.unknown?'Incomplete observations':'All eight evaluated'))+
        metrics([['Successful',v.successful+' / 8'],['Failed',v.failed+' / 8'],['Unknown',v.unknown+' / 8'],['Withdrawn',v.withdrawn+' / 8']])+
        '<p>Assigned '+v.assigned+' of eight. '+v.evaluated+' evaluated. Withdrawals stay unknown.</p>'+
        (v.obstacles.length?'<p><strong>Reported barriers</strong></p>'+v.obstacles.map(b=>'<p>'+b.check+' · '+b.failed+' no</p>').join('')+
            '<p>One pair can have multiple barriers.</p>':'<p>Missing checks are outside the barrier counts.</p>')+
        note('Both wanted another trip · '+v.again.yes+' yes, '+v.again.no+' no, '+v.again.unknown+' unknown. Preference alone cannot show a return.');
}
function paid(v){
    if(!v)return '<p>In Revenue, open Paid evidence and export CSV. Separate individual wishlister cohorts and illustrative cost scenarios from the paired retail study.</p>';
    const values=(label,f)=>[label,...v.arms.map(a=>f(a))];
    const conclusion={empty:'No purchase cohorts supplied.',incomplete:'Both groups need settled data.',
        descriptive:'Group comparability unconfirmed.',insufficient:'Check contribution and retained copies.',
        baseline:'The calculator suggests retesting $9.99.',challenger:'The calculator suggests retesting $12.99.',
        overlap:'The price ranges overlap.'};
    return '<p><strong>Individual 30-day groups</strong></p>'+table([
        values('Inputs',a=>states[a.state]),values('Eligible',a=>number(a.n)),values('Kept',a=>number(a.kept)),
        values('Unresolved',a=>number(a.unknown)),values('Confirmed net',a=>usd(a.net))])+
        '<p>'+conclusion[v.status]+' Confirmed contribution uses entered costs and settled dollars. Missing cohorts stay blank.</p><hr>'+
        '<p><strong>Modeled requirements</strong></p>'+table([
            values('Per order',a=>usd(a.margin,4)),values('Full budget',a=>a.budget==null?'Unreachable':number(a.budget)),
            ...(v.extra==null?[]:[values('Next expense',a=>a.stage==null?'Unreachable':number(a.stage))])])+
        note('Gross orders required from zero for '+usd(v.budget,0)+' including owner time.'+(v.extra==null?'':
            ' Separately, '+usd(v.extra)+' needs additional orders above the no-spend baseline.')+
            ' These scenarios do not count as paid outcomes.');
}
function priority(){
    const [title,detail]=m.next(sources,comparison);
    by('priority').innerHTML='<h2>'+title+'</h2><p>'+detail+'</p>';
    const hold=sources.pairs?.ticketHold||sources.pairs?.privacyHold;
    by('banner').classList.toggle('hold',!!hold);
    by('blocked').hidden=!hold;
}
function tabs(buyer){
    by('sources').hidden=buyer;by('buyers').hidden=!buyer;
    by('showSources').setAttribute('aria-pressed',String(!buyer));
    by('showBuyers').setAttribute('aria-pressed',String(buyer));
    clearError();
}
const clearError=()=>by('feedback').textContent='';
function complain(e){
    by('feedback').textContent=e.message;
    by('feedback').scrollIntoView({block:'nearest'});
}
function save(name,text,type){
    const a=document.createElement('a');
    a.href=URL.createObjectURL(new Blob([text],{type}));a.download=name;a.click();
    setTimeout(()=>URL.revokeObjectURL(a.href),1000);
}
function updateButtons(){
    document.querySelectorAll('[data-source]').forEach(button=>{
        const loaded=!!sources[button.dataset.source];
        button.disabled=reading||loaded||!by('consent').checked;
        if(loaded)button.textContent='Reviewed in this tab';
    });
    by('consent').disabled=!!Object.keys(sources).length||reading;
    by('restore').disabled=by('lock').disabled=by('export').disabled=reading;
}
function choose(kind){
    if(reading||sources[kind])return;
    fileKind=kind;by('open').value='';by('open').accept=kind==='paid'?'.csv':'.json';
    by('open').click();
}
by('open').onchange=async()=>{
    const file=by('open').files[0],key=fileKind;
    by('open').value='';
    if(!key||!file||reading)return;
    clearError();reading=true;updateButtons();
    try{
        if(file.size>{study:4000000,pairs:16384,paid:50000,plan:1024}[key])throw Error('File too large for this source.');
        const result=readers[key](await file.text());
        if(key==='plan'){
            if(protocol)throw Error('A plan is already locked.');
            lock(result);
        }else{
            if(!by('consent').checked||sources[key])throw Error('Review one current, consented export per source.');
            sources[key]=result;
            by(key).innerHTML=({study:walk,pairs:free,paid})[key](result);
            priority();
        }
    }catch(e){complain(e);}
    finally{reading=false;fileKind=null;updateButtons();}
};
document.querySelectorAll('[data-source]').forEach(button=>button.onclick=()=>choose(button.dataset.source));
by('consent').onchange=updateButtons;
by('showSources').onclick=()=>tabs(false);
by('showBuyers').onclick=()=>tabs(true);
document.querySelectorAll('a').forEach(a=>{a.target='_blank';a.rel='noopener noreferrer';});
function read(id,factor=1){
    const input=by(id);
    if(!input.checkValidity())throw Error('Check '+(input.getAttribute('aria-label')||input.parentNode.textContent)+'. '+input.validationMessage);
    return input.value===''?null:Math.round(factor*input.valueAsNumber);
}
function lock(data){
    protocol=data;
    by('planning').hidden=true;
    by('rules').hidden=by('capture').hidden=false;
    by('rules').innerHTML=badge('Plan locked in this tab')+
        '<p>Day 14 · '+number(data.target)+' pairs per offer · minimum net gain '+usd(data.gain/100)+
        ' per pair · maximum drop '+points(data.loss/10000)+' in two-seat retention.</p>'+
        '<p>Complete the planned sample once. Store the original plan outside this worksheet before enrollment.</p>';
    clearError();
}
by('lock').onclick=()=>{
    try{
        if(protocol)return;
        const data=m.plan({target:read('target'),gain:read('gain',100),loss:read('loss',100)});
        save('next-station-buyer-plan.json',m.dumpPlan(data),'application/json');
        lock(data);
    }catch(e){complain(e);}
};
by('restore').onclick=()=>choose('plan');
by('fields').innerHTML=table(m.fields.map(([key,label,usdInput])=>[label,...m.prices.map((price,i)=>
    '<input aria-label="'+label+' at $'+price+'" id="'+key+i+'" type="number" min="0" step="'+
    (usdInput?'.01':'1')+'" max="'+(usdInput?'1000000000':'200000')+'">')]));
function invalidate(){
    active=true;comparison=null;
    by('result').innerHTML='<h2>Review after editing</h2><p>Unsaved inputs stay out of the summary. Enter all required totals for each group.</p>';
    priority();clearError();
}
by('fields').addEventListener('input',invalidate);
by('approved').onchange=()=>{
    by('totals').hidden=!by('approved').checked;
    if(by('totals').hidden){
        by('fields').querySelectorAll('input').forEach(node=>node.value='');
        invalidate();active=false;
    }
};
const decisions={
    collect:['Collect the planned sample','The two offers must reach the fixed target. Do not declare a winner or change the endpoint early.'],
    unresolved:['Reconcile paid outcomes','The retention range includes unresolved purchases. Withhold the contribution comparison.'],
    uncertain:['Inconclusive retention','The range crosses the permitted loss. Keep the existing offer and plan a separate study if needed.'],
    hold:['Hold the challenger','Observed earnings or retained seats fall short of the registered rule. Review reversals, support and offers.'],
    repeat:['Replication threshold met','The observed gain clears the threshold and the retention range stays inside the limit. Resolve all holds before considering a fresh sample.']
};
function result(t){
    const [title,detail]=decisions[t.state];
    const row=(label,f)=>[label,...t.arms.map(a=>a?f(a):'—')];
    if(t.state==='collect')return '<h2>'+title+'</h2><p>'+detail+'</p>'+
        table([row('Assigned',a=>number(a.n)),row('Remaining',a=>number(protocol.target-a.n))])+
        note('Price outcomes stay hidden until both groups reach the fixed sample.');
    return '<h2>'+title+'</h2><p>'+detail+'</p>'+table([
        row('Assigned',a=>number(a.n)),row('Unresolved',a=>number(a.unknown)),
        row('Kept 2 / 1 / 0 seats',a=>[a.two,a.one,a.zero].join(' / ')),row('Reversed seats',a=>number(a.reversed)),
        row('Studio receipts',a=>usd(a.proceeds/100)),row('Direct support',a=>usd(a.support/100)),
        row('Net per assigned pair',a=>a.perPair===null?'Unknown':usd(a.perPair/100,4)),
        row('Two retained',a=>ratio(a.two,a.n)),row('Score range',a=>range(a.interval)),
        row('Shared return',a=>ratio(a.returned,a.known)),row('Both kept & returned',a=>range(a.joint))])+
        (t.band?note('Challenger minus baseline · '+points(t.band[0])+' to '+points(t.band[1])+' in retained pairs.'+
            (t.delta==null?'':' Observed gain '+usd(t.delta/100,4)+' per assigned pair.')):'')+
        '<p>Observed return counts use only known follow-up among two-seat pairs. The final range includes all assignments and allows every unknown either outcome.</p>'+
        '<p class="subtle">The retention score range includes sampling and unresolved outcomes. Aggregate money totals cannot establish the precision of the gain. Selection bias and late reversals remain possible.</p>';
}
by('apply').onclick=()=>{
    try{
        if(!protocol||!by('approved').checked)return;
        const groups=m.prices.map((_,i)=>{
            const values=Object.fromEntries(m.fields.map(([key,,money])=>[key,read(key+i,money?100:1)]));
            return Object.values(values).every(v=>v===null)?null:values;
        });
        if(!groups.some(Boolean))throw Error('Enter aggregate results for at least one offer.');
        comparison=m.compare(protocol,groups);
        by('result').innerHTML=result(comparison);
        clearError();priority();active=false;
        by('result').scrollIntoView({block:'nearest'});
    }catch(e){invalidate();complain(e);}
};
// Extract only this page's closed-vocabulary summaries, including folded tabs.
// No file name, source row, individual response or free-text field is exported.
function summary(id){
    const clone=by(id).cloneNode(true);
    for(const el of clone.querySelectorAll('p,dd,h2,tr,.badge'))el.append('\n');
    for(const el of clone.querySelectorAll('dt,th,td'))el.append('  ');
    return clone.textContent.trim();
}
by('export').onclick=()=>{
    if(active) {complain(Error('Review edited buyer totals before saving, or clear them by removing the authorization check.'));return;}
    const sections=['NEXT STATION JAPAN  /  PRIVATE EVIDENCE REVIEW','Paid release on hold. Keep populations separate. No sales or launch approval is established.',
        summary('priority')];
    for(const [key,title] of Object.entries({study:'INDEPENDENT PLAYERS',pairs:'FREE COMPANIONS',paid:'INDIVIDUAL PURCHASES'})){
        sections.push(title+'\n'+(sources[key]?summary(key):'No export reviewed.'));
    }
    sections.push('BUYER PAIRS  /  AUTHORIZED RETAIL ONLY\n'+(protocol?summary('rules'):'No plan reviewed.')+
        (comparison?'\n'+summary('result'):'\nNo results reviewed.'));
    sections.push('Do not sum groups. Check Steam readiness, rights, owner approval and funded costs separately. Reconcile any later withdrawal before reuse.');
    save('next-station-evidence-review.txt',sections.join('\n\n')+'\n','text/plain;charset=utf-8');
};
for(const [key,render] of Object.entries({study:walk,pairs:free,paid}))by(key).innerHTML=render(null);
priority();updateButtons();
})();
