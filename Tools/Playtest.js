'use strict';
const el=id=>document.getElementById(id);
const model=studyModel;
let live=model.blank(),demo=null,view='overview',pending=null,importVersion=0,removed=null;
const data=()=>demo||live;
const n=v=>v===null?'—':v.toLocaleString('en-US',{maximumFractionDigits:2});
const usd=v=>v===null?'—':v.toLocaleString('en-US',{style:'currency',currency:'USD',maximumFractionDigits:0});
const pct=v=>v===null?'—':(v*100).toFixed(1)+'%';
const range=band=>band?band.map(pct).join(' – '):'—';
const yes=r=>r.n?r.yes+' / '+r.n+' · '+pct(r.share):'—';
const fieldNames={cohort:'Study group',language:'Test language',minutes:'Minutes played',transfer:'Ōtemachi transfer',expectation:'Expected role',return7:'Would return within 7 days?',issue:'Main obstacle',price:'Price shown · USD',intent:'Would buy at that price?'};
const captions={pilot:'Pilot',demo:'Demo',ja:'Japanese',en:'English',other:'Other',solo:'Unaided',helped:'With help',missed:'Incomplete',passenger:'Passenger',driver:'Driver',unknown:'Unknown',none:'None',yes:'Yes',no:'No',unanswered:'No answer',signs:'Signs',lost:'Navigation',repeat:'Repetition',quality:'Visuals',technical:'Technical',price:'Price'};
const buttonNames={collect:['Collect evidence',''],met:['Target met','met'],review:['Review experience','alert'],redesign:['Redesign','alert'],cap:['Cap spending','alert'],rethink:['Rethink pitch','alert'],higher:['Test higher price','met'],lower:['Test lower price','met'],unclear:['Inconclusive','alert']};
const badge=code=>`<span class="badge ${buttonNames[code][1]}">${buttonNames[code][0]}</span>`;
const track=fraction=>`<div class="track" aria-hidden="true"><i style="width:${Math.min(1,Math.max(0,fraction))*100}%"></i></div>`;
const metric=(title,main,detail)=>`<div><dt>${title}</dt><dd>${main}<small>${detail}</small></dd></div>`;
const rateMetric=(title,r)=>metric(title,pct(r.share),r.n?`${r.yes} of ${r.n}<br>95% interval ${range(r.ci)}`:'Awaiting observations');
function table(label,headers,rows){
    return `<div class="scroll" tabindex="0" role="region" aria-label="${label}"><table aria-label="${label}"><thead><tr>${headers.map(x=>'<th scope="col">'+x+'</th>').join('')}</tr></thead><tbody>${rows.map(row=>'<tr>'+row.map(x=>'<td>'+x+'</td>').join('')+'</tr>').join('')}</tbody></table></div>`;
}
const route=`<svg viewBox="0 0 286 206" fill="none" aria-hidden="true">
<path d="M38 220V147Q38 121 64 121H146Q166 121 166 98V10" stroke="#e26a42" stroke-width="9"/>
<path d="M-10 172H191Q213 172 213 150V71Q213 45 241 45H300" stroke="#76b8b4" stroke-width="9"/>
<path d="M289 196L142 49Q131 38 115 38H57" stroke="#ffe2a5" stroke-width="9"/>
<g stroke="#143136" stroke-width="4" fill="#fffdf7">
<circle cx="38" cy="172" r="11"/><circle cx="166" cy="74" r="11"/><circle cx="213" cy="120" r="11"/>
<circle cx="85" cy="121" r="8"/><circle cx="145" cy="172" r="8"/><circle cx="82" cy="38" r="8"/><circle cx="254" cy="45" r="8"/></g></svg>`;
function overview(m){
    const {a,b}=m;
    const issueRows=model.fields.issue.map(code=>[captions[code],a.issues[code],b.issues[code],pct(b.n?b.issues[code]/b.n:null)]);
    const next=!a.n&&!b.n?['Start with the walk','Ask a first-time player to change lines at Ōtemachi by following the signs. Watch without helping. Record the result even if they stop early.']:
        m.pilot==='collect'?['Complete the pilot','Reach 30 independent first sessions with both Japanese and English represented. Keep these separate from the larger demo study.']:
        m.pilot!=='met'?['Fix the first journey','Check whether the passenger role was clear and which signs or passages caused trouble. Repeat the pilot with new players.']:
        m.demo==='collect'?['Measure demo depth','Observe at least 200 new demo players. Include people who stop in the first few minutes.']:
        m.demo!=='met'?['Improve the demo','Review short sessions, missed transfers and complaints about repetition before spending on more traffic.']:
        m.reach!=='met'?['Check audience reach','Use ten complete weeks of main-game wishlist reports. Test whether your store presentation reaches enough potential buyers.']:
        ['Review the price evidence','Inspect willingness to pay, uncertainty, the order gap and the cost plan. Passing these tests does not validate real sales or multiplayer.'];
    return `<section class="hero">${route}<div class="copy"><div class="eyebrow">${demo?'Synthetic example':'Research decision'} &nbsp; / &nbsp; Paid launch on hold</div>
    <h2>${next[0]}</h2><p>${next[1]}</p>
    <div class="flex">${!demo?'<button data-action="template">Download CSV template ↓</button>':''}<button data-view="reach">Check the order gap →</button></div></div></section>
    <div class="grid">
    <section class="box"><div class="line"><h2>01 &nbsp; Navigation pilot</h2>${badge(m.pilot)}</div>
    <div class="count">${n(a.n)} <small>/ 30 independent testers</small></div>${track(a.n/30)}
    <p>${a.ja} in Japanese · ${a.en} in English · ${a.n-a.ja-a.en} other</p>
    <dl>${rateMetric('Unaided transfer',a.solo)}${rateMetric('Expected passenger',a.role)}</dl>
    <p class="hint rule">Use both Japanese and English. Aim for 80% unaided transfers and 90% expecting passenger play. Unknown roles stay in the denominator.</p></section>
    <section class="box"><div class="line"><h2>02 &nbsp; Demo depth</h2>${badge(m.demo)}</div>
    <div class="count">${n(b.n)} <small>/ 200 demo players</small></div>${track(b.n/200)}
    <p>${b.early} under 10 minutes · ${b.helped} transfers with help</p>
    <dl>${metric('Median duration',b.n?n(b.median)+' min':'—','Target 25 minutes')}${rateMetric('Completed transfer',b.completed)}</dl>
    <p class="hint rule">Aim for 70% completion with or without help. A median below 10 minutes calls for a redesign. Keep early exits in the sample.</p></section>
    <section class="box"><div class="line"><h2>03 &nbsp; Price response</h2>${badge(m.preference)}</div>
    <div class="count">${m.offers.filter(o=>o.n>=100).length} <small>/ 4 offers with 100 replies each</small></div>
    <p>Compare $7.99, $9.99, $12.99 and $14.99. Measure nonresponse and the uncertainty around each price.</p><button class="buttons" data-view="price">See price comparison →</button></section>
    <section class="box"><div class="line"><h2>04 &nbsp; Store reach</h2>${badge(m.reach)}</div>
    <div class="count">${n(m.net)} <small>/ 8,000 net additions</small></div>
    <p>Use the main game’s first ten weeks. A wishlist is a signal of interest. Conversion still needs evidence.</p><button class="buttons" data-view="reach">View demand &amp; costs →</button></section>
    </div>
    <div class="grid">
    <section class="box"><h2>Where did people struggle?</h2><p>One main issue per participant. Check repetition before funding additional stations.</p>
    ${table('Most important issue',['Issue','Pilot','Demo','Demo share'],issueRows)}</section>
    <section class="box"><h2>Would they come back?</h2><p>Seven-day return intent among demo respondents. Follow up separately to measure actual return.</p>
    <dl>${rateMetric('Would return',b.revisit)}${metric('Unanswered',n(b.n-b.revisit.n),'Excluded from intent')}</dl>
    <h3 class="rule">What this study can establish</h3>
    <p>Intervals use the Wilson score for independent responses. Small studies give wide ranges. Recruitment bias, incomplete answers and a changing build can distort the results.</p>
    <p class="note">The targets are planning choices. A positive study still requires an independent cost review, an approved store page, evidence of paid demand and real Steam group tests.</p>
    </section></div>`;
}
function price(m){
    const message={collect:'Recruit at least 100 yes or no responses at each price. Keep each offer separate and count people who skip the question.',
        unclear:'Neither price shows a clear advantage after accounting for contribution per order and uncertainty. Repeat the study or obtain stronger purchase evidence.',
        higher:'The higher option merits another test. Require four distinct hand-crafted station experiences and proven group play before considering $14.99.',
        lower:'The lower option merits another test. Verify the larger number of orders required to cover costs.'};
    return `<section class="box"><div class="line"><h2>Would you buy this game?</h2>${badge(m.preference)}</div>
    <p>Randomly show one USD offer after the same demo. Let people decline or skip. Never collect payment details.</p>
    <div class="chart" aria-hidden="true"><span></span><div class="scale"><span>0%</span><span>25</span><span>50</span><span>75</span><span>100%</span></div><span></span>
    ${m.offers.map(o=>`<strong>$${o.price}</strong><div class="axis"><em></em>${o.n?`<i style="left:${100*o.ci[0]}%;width:${100*(o.ci[1]-o.ci[0])}%"></i><b style="left:${100*o.share}%"></b>`:''}</div><strong class="value">${pct(o.share)}</strong>`).join('')}</div>
    <p class="hint">Dots show yes among respondents. The bars show approximate 95% Wilson intervals.</p>
    ${table('Price response',['Offer','Assigned','Skipped','Yes / replies','95% interval','All skips no – yes'],m.offers.map(o=>['$'+o.price,n(o.assigned),n(o.blank),yes(o),range(o.ci),range(o.missing)]))}
    <p class="note">${message[m.preference]}</p></section>
    <div class="grid"><section class="box"><h2>What would justify $14.99?</h2>
    <p>At the example margins, the higher offer needs ${pct(m.ratio)} of the $9.99 acceptance rate to match contribution per opportunity. That assumes stated intent tracks real orders similarly at both prices.</p>
    ${table('Contribution adjusted intent',['Offer','Per order','Weighted interval'],[m.offers[1],m.offers[3]].map(o=>['$'+o.price,'$'+o.contribution.toFixed(2),o.weighted?o.weighted.map(x=>'$'+x.toFixed(2)).join(' – '):'—']))}
    <p class="hint rule">The comparison multiplies each 97.5% Wilson interval by the example contribution per order. It favors a test only if these bands separate and the direction holds under both extremes of missing responses. This rule only selects the next experiment.</p></section>
    <section class="box"><h2>Check the sample</h2>
    <p>Compare language mix across offers. Balance country and genre interest during recruitment. Review invitation and completion bias before acting.</p>
    ${table('Language mix by offer',['Offer','Japanese','English','Other'],m.offers.map(o=>{
        const group=data().rows.filter(r=>r.price===o.price);
        return ['$'+o.price,...model.fields.language.map(l=>group.filter(r=>r.language===l).length)];
    }))}
    <p class="hint rule">${m.b.n-m.offers.reduce((s,o)=>s+o.assigned,0)} demo players received no offer. Never count an absent offer as a decline.</p>
    </section></div>`;
}
function demand(m){
    const inputs=[['net','Net wishlist additions','First ten full weeks. Negative values allowed.'],['launch','Wishlists at launch','Use the actual balance or an explicit scenario.'],['conversion','30-day conversion (%)','An assumption unless independently measured.'],['other','Other first-year orders','Exclude buyers already counted above.']];
    const direction={collect:'Enter the net change only after ten full weeks.',rethink:'Fewer than 3,000 additions. Rework the pitch and retest.',cap:'3,000 to 7,999 additions. Keep spending capped.',met:'At least 8,000 additions. Test paid demand next.'};
    return `<div class="grid wide"><div class="stack"><section class="box"><div class="line"><h2>Ten-week reach</h2>${badge(m.reach)}</div>
    <div class="count">${n(m.net)} <small>/ 8,000 net wishlist additions</small></div>
    ${track((m.net||0)/8000)}<p>${direction[m.reach]}</p></section>
    <section class="box"><h2>Can the base game cover its costs?</h2>
    <p>Keep sales assumptions separate from observations. Compare every price at the same illustrative volume to see how many gross paid orders would be needed.</p>
    <dl>${metric('First-year orders',n(m.orders),'Modeled before refunds')}${metric('Illustrative budget','$105,100','Includes $30,000 in labor')}</dl>
    ${table('First-year funding',['Price','Per order','Break-even','Still needed','Surplus'],m.offers.map(o=>['$'+o.price,'$'+o.contribution.toFixed(2),n(o.breakEven),o.gap===null?'—':n(Math.max(0,o.gap)),
        o.surplus===null?'—':'<strong class="'+(o.surplus<0?'loss':'gain')+'">'+usd(o.surplus)+'</strong>']))}
    <p class="note">${m.orders===null?'Fill in all three order assumptions to model the gap. Enter zero only for a known or intended zero.':'The same volume at every price is a sensitivity check. Real demand may fall with price. Verify the sources behind any additional orders.'}</p>
    <p class="hint rule">The calculation uses 80% regional pricing, 15% discount, 8% reversals, 8% included tax, 70% studio share and $0.40 per kept copy in support. No subscription or DLC income. <a href="Revenue.html">Change assumptions in the calculator</a>.</p>
    </section></div>
    <section class="box"><h2>Store evidence</h2><p>Use the main game’s Steam report.</p><form id="reachForm">
    ${inputs.map(([key,name,desc],i)=>(i===1?'<h3 class="rule">Order assumptions</h3>':'')+`<label class="buttons">${name}<input name="${key}" type="number" min="${i===0?-99999999:0}" max="${i===2?100:99999999}" step="${i===2?'.01':'1'}" value="${data().reach[key]}" ${demo?'disabled':''}><span class="hint">${desc}</span></label>`).join('')}
    <div role="alert" id="reachError"></div>${demo?'':'<button type="submit" class="primary buttons">Apply inputs</button>'}
    </form></section></div>`;
}
function log(){
    const rows=data().rows;
    const tableRows=rows.slice(-100).reverse().map(r=>[...model.header.map(key=>captions[r[key]]??r[key]),
        ...(demo?[]:[`<button data-remove="${r.row}" aria-label="Remove row ${r.row}">Remove</button>`])]);
    return `<section class="box"><div class="line"><h2>Session log · ${n(rows.length)}</h2>${demo?'':'<button id="csv">Export observations CSV</button>'}</div>
    <p>${rows.length?'Showing up to 100 recent rows. Calculations use every row.':'Use Add session for one observation or Import file for a complete study.'}</p>
    ${table('Recent sessions',['Row','Group','Language','Minutes','Transfer','Expected','Return','Issue','Price','Buy?',...(demo?[]:['Action'])],tableRows)}
    ${demo?'':'<p class="note">CSV contains observations only. Save study includes the applied demand inputs. To correct older rows, edit the CSV and reimport a reviewed copy.</p>'}</section>`;
}

function render(message=''){
    const metrics=model.analyze(data());
    el('title').textContent=demo?'Example study':'Demo study';
    el('subtitle').textContent=demo?'Synthetic observations for practice only.':
        (data().rows.length?n(data().rows.length)+(data().rows.length===1?' observation · ':' observations · '):'No sessions yet · ')+'Saved only when you download a file';
    el('actions').hidden=!!demo;
    el('banner').hidden=!demo;
    el('status').textContent=message;
    document.querySelectorAll('nav button').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.view===view)));
    el('result').innerHTML=({overview,price,reach:demand,log})[view](metrics);
    if(view==='reach')el('reachForm').onsubmit=e=>{
        e.preventDefault();
        if(demo)return;
        try{
            live=model.validateStudy({...live,reach:Object.fromEntries(new FormData(e.currentTarget))});
            render('Inputs applied. Save the study to keep these values.');
            focusTitle();
        }catch(err){el('reachError').textContent=err.message;}
    };
}
function focusTitle(){el('title').focus({preventScroll:true});window.scrollTo(0,0);}
function download(file,text){
    if(demo)return;
    const url=URL.createObjectURL(new Blob([text],{type:file.endsWith('.csv')?'text/csv':'application/json'}));
    const a=document.createElement('a');a.download=file;a.href=url;a.click();
    setTimeout(()=>URL.revokeObjectURL(url),1000);
}
el('fields').innerHTML=Object.entries(model.fields).map(([key,values])=>
    '<label>'+fieldNames[key]+(values?
    `<select required name="${key}"><option value="">Choose…</option>${values.map(v=>'<option value="'+v+'">'+(captions[v]||'$'+v)+'</option>').join('')}</select>`:
    '<input type="number" name="minutes" min="0" max="1440" step=".01" required>')+'</label>').join('');
el('codes').innerHTML=Object.entries(model.fields).map(([k,v])=>'<p class="hint"><strong>'+k+'</strong> '+(v?v.join(' · '):'0 to 1440, up to two decimals')+'</p>').join('');
function syncForm(){
    const f=el('sessionForm').elements;
    const pilot=f.cohort.value!=='demo';
    if(pilot)f.price.value='none';
    f.price.disabled=pilot;
    const withoutPrice=!f.price.value||f.price.value==='none';
    f.intent.disabled=withoutPrice;
    if(withoutPrice)f.intent.value='none';
    else if(f.intent.value==='none')f.intent.value='';
}
el('sessionForm').addEventListener('change',syncForm);
el('sessionForm').onsubmit=e=>{
    e.preventDefault();
    if(demo)return;
    const f=e.currentTarget;
    const taken=new Set(live.rows.map(r=>r.row));
    let row=1;
    while(taken.has(String(row)))row++;
    const item={row:String(row),...Object.fromEntries(Object.keys(model.fields).map(k=>[k,f.elements[k].value]))};
    try{
        live=model.validateStudy({...live,rows:[...live.rows,item]});
        el('entry').close();
        render('Added observation '+row+'. Save the study before closing.');
    }catch(err){el('entryError').textContent=err.message;}
};
el('upload').onchange=async e=>{
    const version=++importVersion;
    pending=null;el('replace').disabled=true;el('preview').textContent='';el('importError').textContent='';
    const file=e.target.files[0];
    if(!file||demo)return;
    try{
        if(file.size>4000000)throw Error('Choose a file under 4 MB.');
        const parsed=model.load(await file.text());
        if(version!==importVersion||demo)return;
        pending=parsed;
        el('preview').textContent='Validated '+n(parsed.rows.length)+' observations. This will replace '+n(live.rows.length)+' current rows and all applied demand inputs.';
        el('replace').disabled=false;
    }catch(err){if(version===importVersion)el('importError').textContent=err.message;}
};
el('importForm').onsubmit=e=>{
    e.preventDefault();
    if(!pending||demo)return;
    live=pending;pending=null;
    el('importer').close();view='overview';render('Study imported. Review the cohort counts.');focusTitle();
};
el('importer').onclose=()=>{if(el('importer').open)return;++importVersion;pending=null;el('importForm').reset();};
document.addEventListener('click',e=>{
    const b=e.target.closest('button');if(!b)return;
    if(b.hasAttribute('data-close')){b.closest('dialog').close();return;}
    if(b.dataset.view){view=b.dataset.view;render();if(!b.closest('nav'))focusTitle();return;}
    if(b.id==='back'){demo=null;view='overview';render('Returned to your own observations.');focusTitle();return;}
    if(demo)return;
    if(b.id==='example'){demo=model.example();view='overview';render();focusTitle();}
    if(b.id==='add'){
        el('sessionForm').reset();syncForm();
        el('entryError').textContent='';el('entry').showModal();
    }
    if(b.id==='import'){
        ++importVersion;pending=null;el('importForm').reset();
        el('replace').disabled=true;el('preview').textContent='';el('importError').textContent='';
        el('importer').showModal();
    }
    if(b.id==='save')download('demo-study.json',JSON.stringify(live,null,2));
    if(b.id==='template'||b.dataset.action==='template')download('demo-template.csv',model.csv([]));
    if(b.id==='csv')download('demo-sessions.csv',model.csv(live.rows));
    if(b.dataset.remove){
        removed=b.dataset.remove;
        el('removeText').textContent='Row '+removed+' will be removed from your study. Files already saved are unchanged.';
        el('remove').showModal();
    }
    if(b.id==='confirmRemove'){
        live.rows=live.rows.filter(r=>r.row!==removed);
        el('remove').close();render('Removed row '+removed+'.');focusTitle();
    }
});
render();
