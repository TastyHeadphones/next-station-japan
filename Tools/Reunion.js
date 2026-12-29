'use strict';
// The same rules run locally in the browser and under node --test.
// No player identity, free text, calendar times or persistent browser state.
(function () {
  const version='nsj-reunion/2',legacy='nsj-reunion/1',unknown='unknown',interval=126;
  const routes={
    '02':{start:'Tokyo',via:'Ōtemachi',end:'Hibiya',first:'M',second:'C',stops:2},
    '11':{start:'Suidōbashi',via:'Ochanomizu',end:'Kanda',first:'JB',second:'JC',stops:1}
  };
  const checks={
    paired:'Joined and paired',split:'Missed one train',met:'Reunited on platform',
    same:'Same onward train',both:'Both stamped',unaided:'No help or shortcut',
    kept:'Tickets retained',off:'Both cues ended'
  };
  const critical=['kept','off'];
  const assistance={unknown:'Unobserved',yes:'Unaided',help:'Observer helped',move:'Move or restart',both:'Help and move'};
  const intent={unknown:'Skipped or missing',two:'Both yes',one:'One yes',zero:'Neither'};
  const barriers={unknown:'Unclear or none',access:'Access or invitation',pair:'Pairing declined or failed',
    setup:'Split not achieved',direction:'Wrong line or direction',exit:'Missed the exit',passage:'Lost in the transfer',
    wait:'Leader left early',doors:'Onward doors closed',network:'Connection or device',time:'Time limit',quit:'Left early'};
  const labels={planned:'Reserved',open:'Live',done:'Closed',lost:'Interrupted',missed:'No start',withdrawn:'Withdrawn'};
  const binary={unknown:'Unseen',yes:'Yes',no:'No'};
  const roles=['host','guest'];
  const views={Reason:'Main reason to buy',Marker:'Companion location',Timing:'Boarding time'};
  const skipped={unsure:'Unsure',declined:'Prefer not to say'};
  const trust={unknown:'Not recorded',yes:'Reliable',no:'Unreliable',unseen:'Did not see',...skipped};
  const reason={unknown:'Not recorded',yes:'Shared trips',no:'Other reason',none:'No reason',...skipped};
  const personal={};
  for(const role of roles){
    personal[role+'Permission']={unknown:'Not asked',allowed:'Agreed',removed:'Deleted'};
    for(const v of Object.keys(views))personal[role+v]=v==='Reason'?reason:trust;
  }
  const original={...Object.fromEntries(Object.keys(checks).map(k=>[k,binary])),unaided:assistance,barrier:barriers,intent};
  const fields={...original,...personal};
  const observed=r=>['open','done','lost'].includes(r.status);
  const has=(obj,k)=>Object.prototype.hasOwnProperty.call(obj,k);
  const enforce=(ok,message='Unsupported or inconsistent reunion file. Use an original worksheet export.')=>{
    if(!ok)throw new Error(message);
  };
  function shape(obj,keys){
    enforce(obj && typeof obj==='object' && !Array.isArray(obj) && Object.keys(obj).length===keys.length &&
      keys.every(k=>has(obj,k)));
  }
  function slots(compare){
    const block=[];
    for(const arm of compare?['guide','standard']:['guide'])
      for(const route of Object.keys(routes))for(const late of ['host','guest'])
        block.push({arm,route,late,status:'planned'});
    return block;
  }
  function plan(compare,price,random=Math.random){
    const order=[];
    for(let block=0;block<2;block++){
      const set=slots(compare);
      for(let i=set.length-1;i>0;i--){
        const j=Math.floor(random()*(i+1));
        [set[i],set[j]]=[set[j],set[i]];
      }
      order.push(...set);
    }
    return validate({version,compare,price,holds:{kept:false,off:false},rows:order});
  }
  const blocked=d=>critical.some(k=>d.holds[k]);
  function result(r){
    if(!observed(r))return unknown;
    if(Object.keys(checks).some(k=>r[k]!==unknown && r[k]!=='yes'))return 'failed';
    return Object.keys(checks).every(k=>r[k]==='yes')?'passed':unknown;
  }
  function validate(d,old=false){
    shape(d,['version','compare','price','holds','rows']);
    shape(d.holds,critical);
    enforce(d.version===(old?legacy:version) && typeof d.compare==='boolean' && [0,999,1299].includes(d.price)
      && critical.every(k=>typeof d.holds[k]==='boolean'));
    const schema=old?original:fields;
    const expected=slots(d.compare);
    enforce(Array.isArray(d.rows) && d.rows.length===2*expected.length);
    let reserved=false,open=false,remaining;
    d.rows.forEach((r,i)=>{
      if(i%expected.length===0)remaining=expected.slice();
      const base=['arm','route','late','status'];
      shape(r,observed(r||{})?[...base,...Object.keys(schema),'after','elapsed']:base);
      const j=remaining.findIndex(s=>s.route===r.route && s.arm===r.arm && s.late===r.late);
      enforce(j>=0 && typeof r.status==='string' && has(labels,r.status));
      remaining.splice(j,1);
      if(r.status==='planned'){reserved=true;return;}
      enforce(!reserved && !open);
      if(r.status==='open'){enforce(!blocked(d));open=true;}
      if(!observed(r))return;
      for(const k of Object.keys(schema))enforce(typeof r[k]==='string' && has(schema[k],r[k]));
      if(!old)for(const role of roles)enforce(r[role+'Permission']==='allowed' ||
        Object.keys(views).every(v=>r[role+v]===unknown),'Ask this passenger for permission first.');
      for(const k of critical)if(r[k]==='no')enforce(d.holds[k] && r.status==='done');
      enforce(d.price || r.intent===unknown);
      if(r.status==='done')enforce(result(r)!==unknown);
      if(r.status==='lost')enforce(result(r)===unknown,'Finish the evaluation if the outcome is known.');
      for(const k of ['after','elapsed']){
        const t=r[k];
        enforce(t===null || (Number.isInteger(t) && t>=0 && t<=1200 && r.met==='yes'),
          'Enter whole seconds from 0 to 1,200 only after a confirmed reunion.');
      }
      enforce(r.elapsed===null || r.after===null || r.after<=r.elapsed,'Time after alighting cannot exceed total separation.');
      // A failed split can still lead to a shared ride. A failed pairing
      // cannot be followed by any paired trial observations.
      if(r.paired==='no')enforce(['split','met','same','both','off'].every(k=>r[k]===unknown),
        'There was no pair. Leave the ride and marker checks unseen.');
      if(r.split==='no')enforce(r.met!== 'yes','A reunion requires a split.');
    });
    return d;
  }
  const first=d=>d.rows.findIndex(r=>['planned','open'].includes(r.status));
  function change(data,i,action,key,value){
    validate(data);
    enforce(Number.isInteger(i) && i>=0 && i<data.rows.length);
    const d={...data,rows:data.rows.slice(),holds:{...data.holds}};
    const old=d.rows[i],r={...old};
    d.rows[i]=r;
    const closed=status=>({arm:r.arm,route:r.route,late:r.late,status});
    if(action==='withdraw'){
      enforce(observed(r));
      d.rows[i]=closed('withdrawn');
    }else if(action==='allow'||action==='remove'){
      enforce(observed(r)&&roles.includes(key));
      const permission=key+'Permission';
      if(action==='allow'){
        enforce(r.status==='open' && r[permission]===unknown && value===true);
        r[permission]='allowed';
      }else{
        enforce(r[permission]==='allowed');
        r[permission]='removed';
        for(const v of Object.keys(views))r[key+v]=unknown;
      }
    }else if(action==='start'||action==='miss'){
      enforce(!blocked(d) && i===first(d) && r.status==='planned');
      if(action==='miss')d.rows[i]=closed('missed');
      else{
        enforce(key===true,'Ask both people for independent permission before observing.');
        r.status='open';
        for(const k of Object.keys(fields))r[k]=unknown;
        r.after=r.elapsed=null;
      }
    }else if(action==='hold'){
      enforce(critical.includes(key) && observed(r));
      d.holds[key]=true;r[key]='no';r.status='done';
      if(key==='off' && r.paired==='no')r.paired=unknown;
      d.rows=d.rows.map(x=>x.status==='open'?{...x,status:result(x)===unknown?'lost':'done'}:x);
    }else{
      enforce(r.status==='open' && !blocked(d));
      if(action==='set'){
        enforce(typeof key==='string' && !key.endsWith('Permission') &&
          (['elapsed','after'].includes(key)||has(fields,key)));
        enforce(!critical.includes(key) || value!=='no','Record and confirm a safety stop.');
        r[key]=value;
        if(key==='met' && value!=='yes')r.after=r.elapsed=null;
      }else if(action==='finish'){
        enforce(result(r)!==unknown,'Complete the checks or record an interruption.');
        r.status='done';
      }else if(action==='lost')r.status='lost';
      else enforce(false);
    }
    return validate(d);
  }
  function opinions(rows){
    const out={people:2*rows.length,pairs:rows.length};
    for(const v of Object.keys(views)){
      const counts=Object.fromEntries(Object.keys(v==='Reason'?reason:trust).map(k=>[k,0]));
      let eitherNo=0,bothYes=0;
      for(const row of rows){
        const answers=roles.map(role=>['done','lost'].includes(row.status)?row[role+v]:unknown);
        for(const a of answers)counts[a]++;
        if(answers.includes('no')||answers.includes('none'))eitherNo++;
        if(answers.every(a=>a==='yes'))bothYes++;
      }
      out[v]={counts,eitherNo,bothYes,unresolved:rows.length-eitherNo-bothYes};
    }
    return out;
  }
  function tally(rows){
    const count=f=>rows.filter(f).length;
    const passed=count(r=>r.status==='done' && result(r)==='passed');
    const failed=count(r=>r.status==='done' && result(r)==='failed');
    const assigned=count(r=>r.status!=='planned');
    const measured=rows.filter(r=>r.status==='done' && r.met==='yes' && r.split==='yes');
    const times=k=>{
      const sorted=measured.map(r=>r[k]).filter(t=>t!==null).sort((a,b)=>a-b);
      const n=sorted.length;
      return {n,median:n?(sorted[Math.floor(n/2)]+sorted[Math.floor((n-1)/2)])/2:null};
    };
    const totalBy=(keys,f)=>Object.fromEntries(Object.keys(keys).map(k=>[k,count(r=>f(k,r))]));
    const yes=totalBy(checks,(k,r)=>r.status==='done'&&r[k]==='yes');
    const no=totalBy(checks,(k,r)=>r.status==='done'&&![unknown,'yes'].includes(r[k]));
    return {n:rows.length,assigned,passed,failed,unknown:rows.length-passed-failed,opinions:opinions(rows),
      finished:count(r=>!['planned','open'].includes(r.status)),states:totalBy(labels,(k,r)=>r.status===k),
      yes,no,elapsed:times('elapsed'),after:times('after'),
      timely:measured.filter(r=>r.unaided==='yes' && r.after!==null && r.after<=interval).length,
      assistance:totalBy(assistance,(k,r)=>r.status==='done'&&r.unaided===k),
      barriers:totalBy(barriers,(k,r)=>r.barrier===k&&['done','lost'].includes(r.status)),
      intent:totalBy(intent,(k,r)=>k===unknown?r.status!=='done'||r.intent===unknown:r.status==='done'&&r.intent===k)};
  }
  function summary(d){
    validate(d);
    const all=tally(d.rows),guide=tally(d.rows.filter(r=>r.arm==='guide'));
    const standard=d.compare?tally(d.rows.filter(r=>r.arm==='standard')):null;
    const ready=all.finished===all.n;
    // Descriptive pilot signal only. No choice of screen is a release decision.
    const verdict=blocked(d)?'Stop all sessions':!ready?'Continue observation':
      guide.passed<7?'Investigate missed journeys':
      standard && guide.passed<=standard.passed?'No observed improvement':
      standard && guide.passed<=standard.passed+standard.unknown?'Comparison unresolved':'Check in a larger trial';
    return {all,guide,standard,verdict,ready,blocked:blocked(d)};
  }
  function dump(d){return JSON.stringify(validate(d),null,2)+'\n';}
  function load(s){
    enforce(typeof s==='string' && s.length<=32768);
    let parsed;
    try{parsed=JSON.parse(s);}catch{throw new Error('Unreadable JSON. Current observations are unchanged.');}
    if(parsed?.version===legacy){
      validate(parsed,true);
      parsed.version=version;
      for(const r of parsed.rows)if(observed(r))
        for(const k of Object.keys(personal))r[k]=unknown;
    }
    return validate(parsed);
  }
  function replace(current,input){
    validate(input);
    if(current){
      validate(current);
      for(const k of critical)enforce(!current.holds[k]||input.holds[k],'Restoring would remove a safety hold.');
      current.rows.forEach((r,i)=>{
        const next=input.rows[i];
        enforce(current.price===input.price && current.compare===input.compare && next.arm===r.arm &&
          next.late===r.late && next.route===r.route,'Different study plan. Open a fresh tab for another study.');
        if(r.status==='withdrawn')enforce(next.status==='withdrawn','Restoring would revive withdrawn answers.');
        for(const role of roles)if(r[role+'Permission']==='removed')
          enforce(next.status==='withdrawn'||next[role+'Permission']==='removed','Restoring would revive deleted passenger answers.');
        if(r.status!=='planned')enforce(next.status!=='planned','Restoring would reopen a reserved assignment.');
        if(!['open','planned'].includes(r.status)){
          // Closed observations can gain a safety hold or lose private answers.
          const late=observed(r) && next.status==='done' && critical.some(k=>next[k]==='no'&&r[k]!=='no');
          enforce(next.status==='withdrawn'||Object.keys(r).every(k=>r[k]===next[k] ||
            roles.some(role=>k.startsWith(role) && r[role+'Permission']==='allowed' && next[role+'Permission']==='removed') ||
            late && (k==='status'||critical.includes(k)&&next[k]==='no' ||
            k==='paired'&&r.paired==='no'&&next.off==='no'&&next.paired===unknown)),
          'Restoring would change closed observations.');
        }
      });
    }
    return input;
  }
  const api={routes,checks,critical,barriers,labels,fields,roles,views,observed,blocked,first,plan,validate,change,interval,
    result,tally,summary,dump,load,replace};
  if(typeof module==='object'&&module.exports)module.exports=api;
  else mount(api);
})();

function mount(m){
  const by=id=>document.getElementById(id);
  const num=i=>String(i+1).padStart(2,'0');
  const title=arm=>arm==='guide'?'Guide':'Standard';
  const quote=()=>'$'+(data.price/100).toFixed(2);
  const advice={
    paired:'Both joined, started the assigned ticket and voluntarily paired. Check both markers.',
    split:'The assigned late rider stayed on the platform while the other departed. No need to wait for a particular future train.',
    met:'Before boarding, both identified each other within 5 m on the correct onward platform and exchanged a wave.',
    same:'Both boarded the same correct onward service. Verify both aboard together, beyond a matching route number.',
    both:'Both got off at the destination and saw their own receipt within 20 minutes of the invitation.',
    unaided:'Count observer hints, a roster move, a map jump or a restart as assistance. Friends may help each other.',
    kept:'Both kept their attempts until completion or stopping. Record deliberate resets under assistance. Choose No to stop for unexpected loss.',
    off:'After either ended the link, both companion markers and guidance vanished. Ordinary group labels may stay. Choose No to stop for lingering cues.'
  };
  let data=null,index=0,timer=null;
  const action=(type,label,css='',disabled=false)=>'<button data-action="'+type+'" class="'+css+'" '+(disabled?'disabled':'')+'>'+label+'</button>';
  function message(text='',error=false){
    by('feedback').textContent=text;by('feedback').className=error?'error':'';
    if(by('error'))by('error').textContent=error?text:'';
  }
  function table(headers,rows){
    return '<table><thead><tr>'+headers.map(h=>'<th scope="col">'+h+'</th>').join('')+'</tr></thead><tbody>'+
      rows.map(row=>'<tr>'+row.map(c=>'<td>'+c+'</td>').join('')+'</tr>').join('')+'</tbody></table>';
  }
  function opinionReport(o){
    const marker=o.Marker.counts,time=o.Timing.counts,reason=o.Reason.counts;
    return '<section class="opinions"><h3>Private responses · '+o.people+' people</h3>'+
      '<p class="tiny">Each column includes both places per planned pair. Closed and interrupted sessions contribute answers. Other places stay unrecorded.</p>'+
      table(['Reliability','Marker','Time'],[
        ['Reliable',marker.yes,time.yes],['Unreliable',marker.no,time.no],
        ['Unsure',marker.unsure,time.unsure],['Did not see',marker.unseen,time.unseen],
        ['Prefer not to say',marker.declined,time.declined],['Unrecorded',marker.unknown,time.unknown]])+
      '<p><b>Main reason to buy</b> · '+reason.yes+' / '+o.people+' shared trips · '+reason.no+
      ' another reason · '+reason.none+' no reason · '+reason.unsure+' unsure · '+
      reason.declined+' prefer not to say · '+reason.unknown+' unrecorded.</p>'+
      table(['Of '+o.pairs+' pairs','Yes','Unknown'],[
        ['Either distrusts marker',o.Marker.eitherNo,o.Marker.unresolved],
        ['Either distrusts timing',o.Timing.eitherNo,o.Timing.unresolved],
        ['Both chose shared trips',o.Reason.bothYes,o.Reason.unresolved]])+
      '<p class="tiny">Unknown means the available answers cannot decide the pair result. The rest are definite no. These opinions do not affect the ride score or establish sales.</p></section>';
  }
  function report(){
    const s=m.summary(data),a=s.all,done=s.ready;
    by('hold').hidden=!s.blocked;
    by('hold').textContent=s.blocked?'Stop all observations. Verify fixes for '+
      m.critical.filter(k=>data.holds[k]).map(k=>k==='kept'?'ticket loss':'marker revocation').join(' and ')+
      ' before a new pilot. Withdrawal preserves this anonymous hold.':'';
    by('progress').innerHTML=[['Assigned',a.assigned],['Closed',a.finished],['Passed',a.passed],['Unknown',a.unknown]].map(
      ([k,n])=>'<div><dt>'+k+'</dt><dd>'+n+' <span>/ '+a.n+'</span></dd></div>').join('');
    by('slots').innerHTML=data.rows.map((r,i)=>{
      const label=r.status==='done'?(m.result(r)==='passed'?'Passed':'Failed'):m.labels[r.status];
      return '<button data-slot="'+i+'" aria-pressed="'+(index===i)+'" class="'+(label==='Passed'?'pass':label==='Failed'?'fail':'')+
        '" aria-label="Pair '+num(i)+', '+label+'"><b>'+num(i)+'</b>'+label+'</button>';
    }).join('');
    by('plan').textContent=(data.compare?'Matched HUDs':'Guide pilot')+' · '+(data.price?quote()+' per seat':'No price question');
    by('verdict').textContent=s.verdict;
    const late=a.states;
    let html='<p>'+a.passed+' passed · '+a.failed+' failed · '+a.unknown+' unknown</p>'+
      '<p class="tiny">'+late.missed+' no start · '+late.lost+' interrupted · '+late.withdrawn+' withdrawn · '+late.planned+' reserved</p>'+
      '<p class="tiny">Closed includes no starts and withdrawals. Unknown includes these, interruptions and unfinished pairs. Each slot stays in the denominator.</p>';
    if(data.compare&&!done)html+='<div class="notice">Finish all slots to see results by HUD. Do not change builds or recruitment based on early results.</div>';
    if(done){
      html+='<div class="notice">'+(s.blocked?'Safety hold overrides all outcomes.':
        'Check at least 7 of 8 unaided guide completions'+(data.compare?' and more than standard even if all unknown standard slots passed':'')+
        ' before a larger study. One pair changes a group by 12.5 points. This small pilot cannot establish an effect.')+'</div>';
    }
    html+='<h3 class="rule">Where pairs struggled</h3>'+
      table(['Check','Yes','No','Unseen'],Object.keys(m.checks).map(k=>[m.checks[k],a.yes[k],a.no[k],a.n-a.yes[k]-a.no[k]]))+
      '<p class="tiny">Closed evaluations only. Other slots stay unseen here. Help in '+(a.assistance.help+a.assistance.both)+
      ' · moves or restarts in '+(a.assistance.move+a.assistance.both)+'.</p>';
    const problems=Object.entries(a.barriers).filter(([k,v])=>k!=='unknown'&&v).sort((u,v)=>v[1]-u[1]);
    html+='<p><b>First barriers</b> · '+(problems.map(([k,v])=>m.barriers[k]+' × '+v).join(' · ')||'None recorded')+
      '</p><p class="tiny">Includes interrupted observations if recorded.</p>';
    function median(x){return x.n?x.median+'s ('+x.n+')':'—';}
    for(const arm of data.compare?(done?['guide','standard']:['pooled']):['guide']){
      const rows=data.rows.filter(r=>arm==='pooled'||r.arm===arm),g=m.tally(rows);
      const groups=['02','11','host','guest'].map(key=>{
        const t=m.tally(rows.filter(r=>r.route===key||r.late===key));
        return [m.routes[key]?'Ticket '+key:key==='host'?'Host late':'Guest late',t.passed+' / '+t.n,median(t.elapsed),median(t.after),t.timely];
      });
      html+='<h3 class="rule">'+(arm==='pooled'?'Both HUDs':title(arm))+' · '+g.passed+' / '+g.n+' passed</h3>'+
        table(['Group','Pass','Apart','Walk','Fast'],groups)+
        '<p class="tiny">Median seconds apart and from delayed alighting to reunion. Counts in brackets. Fast counts unaided reunions within '+m.interval+' s of alighting. Only timed reunions after a confirmed split in closed evaluations. Compare routes separately.</p>';
      html+=opinionReport(g.opinions);
      if(data.price){
        const b=g.intent;
        html+='<p class="rule"><b>Intent at '+quote()+' each</b> · '+b.two+' both · '+b.one+' one · '+b.zero+' neither · '+b.unknown+' unknown.</p>'+
          '<p class="tiny">Joint yes could range from '+b.two+' to '+(b.two+b.unknown)+' of '+g.n+
          ' if missing answers were known. Hypothetical only.</p>';
      }
    }
    by('summary').innerHTML=html;
  }
  function station(r){
    const t=m.routes[r.route];
    return '<div class="stations"><div><span></span>'+t.start+'<b>'+r.route+' · '+t.first+
      '</b></div><div><span></span>'+t.via+'<b>Transfer</b></div><div><span></span>'+t.end+
      '<b>'+t.second+' · '+t.stops+(t.stops===1?' stop':' stops')+'</b></div></div>';
  }
  function field(r,k,label,hint,role=''){
    const id='value-'+k,open=r.status==='open';
    const options=m.fields[k];
    let control;
    if(!open)control='<b>'+(options?options[r[k]]:r[k]===null?'Unseen':r[k]+' seconds')+'</b>';
    else{
      const attrs=' id="'+id+'" data-field="'+k+'" aria-describedby="hint-'+k+'"'+
        (role?' aria-label="'+role+' · '+label+'"':'');
      control=options?'<select'+attrs+'>'+Object.entries(options).map(([v,name])=>'<option value="'+v+'" '+
        (r[k]===v?'selected':'')+'>'+name+'</option>').join('')+'</select>':
        '<input type="number" min="0" max="1200" step="1" inputmode="numeric" placeholder="Seconds" value="'+
        (r[k]??'')+'"'+attrs+'>';
    }
    return '<div class="check"><div><label '+(open?'for="'+id+'"':'')+' class="'+(m.critical.includes(k)?'danger':'')+'">'+label+
      '</label>'+(open?'<p id="hint-'+k+'">'+hint+'</p>':'')+'</div>'+control+'</div>';
  }
  function privateQuestions(r){
    const live=r.status==='open';
    const ask={
      Reason:'“What, if anything, would be your main reason to buy this game?” Do not suggest answers.',
      Marker:'“How reliable was the marker showing your friend’s location?”',
      Timing:'“How reliable was the countdown for boarding your friend’s train?”'
    };
    let html='<section class="interview"><h3>Private follow-up · optional</h3>'+
      '<p class="tiny">Ask each person alone before discussing the ride or price. Keep the screen private. Record only their answer, even if it differs from yours.</p>';
    for(const role of m.roles){
      const who=role==='host'?'Host':'Guest',permission=r[role+'Permission'];
      const allowed=permission==='allowed';
      html+='<details name="interviews" id="survey-'+role+'"><summary>'+who+'<span>'+
        (allowed?'Private answers':permission==='removed'?'Deleted':'No responses')+'</span></summary>';
      if(allowed){
        for(const v of Object.keys(m.views))html+=field(r,role+v,m.views[v],ask[v],who);
        html+='<button class="danger" data-action="remove" data-role="'+role+'">Delete '+role+' answers</button>';
      }else if(live && permission==='unknown'){
        html+='<p>Ask permission to record three optional answers. They can skip any question or ask for deletion.</p>'+
          '<button data-action="allow" data-role="'+role+'">'+who+' agreed · record privately</button>';
      }else html+='<p>'+(permission==='removed'?'Answers deleted. Replace saved copies.':'No answers recorded.')+'</p>';
      html+='</details>';
    }
    return html+'</section>';
  }
  function timing(r){
    const open=r.status==='open';
    let html='';
    if(open && r.paired==='yes' && r.split!=='no' && r.met==='unknown'){
      html='<div class="prompt"><b>Optional stopwatch</b> <span id="watch"></span><p>Start when the first friend departs. Mark when the second gets off at the interchange. Stop at the mutual wave. Switching tabs or sleep can distort timings.</p><nav class="rule">';
      if(!timer)html+=action('clock','First train left · record split');
      else html+=(timer.arrived==null?action('arrive','Late rider alighted'):action('meet','Reunited','primary'))+action('cancel','Reset clock');
      html+='</nav><p class="tiny">The clock runs only in this tab. Export saves completed durations, never a running clock.</p></div>';
    }
    if(r.met==='yes')html+=field(r,'elapsed','Seconds apart','From first departure to the mutual wave. Leave blank if unobserved.')+
      field(r,'after','Seconds after alighting','From delayed alighting to the wave. Must fit within total separation.');
    return html;
  }
  function draw(focus){
    by('live').hidden=!data;by('setup').hidden=!!data;
    by('save').disabled=by('clear').disabled=!data;
    if(!data)return;
    report();
    const r=data.rows[index],next=m.first(data),open=r.status==='open';
    by('heading').textContent='Pair '+num(index);
    by('status').textContent=m.labels[r.status];
    let html='';
    if(r.status==='planned'){
      if(m.blocked(data))html='<p>Study stopped. No new assignments.</p>';
      else if(next!==index)html='<p>Use the next assignment in order. Finish pair '+num(next)+' first.</p>'+action('next','Go to pair '+num(next));
      else html='<p>Reserve the next pair before seeing their route or role. Keep this screen private. Explain the observation, optional questions, deletion date and right to withdraw.</p>'+
        '<label class="give"><input type="checkbox" id="permission">Both people independently agreed to anonymous observation. In-game pairing is voluntary.</label>'+
        '<nav>'+action('start','Reveal assignment','primary',true)+action('miss','No start')+'</nav>'+
        '<p class="tiny">Record a decline or absence as No start. Never substitute another pair.</p>';
    }else if(!m.observed(r)){
      html='<p>'+(r.status==='withdrawn'?'Permission and answers deleted. Dispose of older exports.':'No observation started.')+' This slot stays closed.</p>';
    }else{
      html='<div class="rule row"><b>'+title(r.arm)+' HUD · Ticket '+r.route+'</b><span class="pill">'+
        (r.late==='host'?'Host':'Guest')+' misses first train</span></div>'+station(r);
      if(open)html+='<p>Start a 20-minute limit at invitation. After pairing, privately ask the '+r.late+
        ' to let the first train depart with their friend.</p><div class="prompt">“Find each other again on the platform for your connecting train. Wave to each other, take that train together and finish your tickets.”</div>'+
        '<p class="tiny">Allow normal play. Do not coach. Record only what you observed. Stop immediately on a red safety failure.</p>';
      for(const k of Object.keys(m.checks)){
        if(k==='off'&&open)html+='<p class="rule">Ask either passenger to end the companion link. Check both screens.</p>';
        html+=field(r,k,m.checks[k],advice[k]);
        if(k==='met')html+=timing(r);
      }
      html+=field(r,'barrier','First barrier','Record the first difficulty even if the pair recovered.');
      html+=privateQuestions(r);
      if(data.price)html+=field(r,'intent','Optional · '+quote()+' each','Ask privately after play, including failures. “If both of you needed a copy, would you buy your own at '+quote()+'?” Record only if both consent and answer.');
      html+='<nav class="rule">';
      if(open)html+=action('finish','Finish pair','primary',m.result(r)==='unknown')+action('lost','Interrupted','',m.result(r)!=='unknown');
      else for(const k of m.critical)if(r[k]!=='no')html+=action(k,k==='kept'?'Report ticket loss':'Report lingering marker','danger');
      html+=action('withdraw','Withdraw & delete','danger')+'</nav>';
      if(open)html+='<p class="tiny">Finish on eight passes or a confirmed failure. Use Interrupted when the outcome is unknown. Withdrawal removes all responses for the pair.</p>';
    }
    if(next>=0&&next!==index&&!m.blocked(data)&&r.status!=='planned')html+='<nav class="rule">'+action('next','Continue to pair '+num(next),'primary')+'</nav>';
    by('form').innerHTML=html+'<p role="alert" class="danger" id="error"></p>';
    if(focus&&by(focus))by(focus).focus({preventScroll:true});
    clock();
  }
  function clock(){
    if(timer&&by('watch'))by('watch').textContent=Math.round((performance.now()-timer.start)/1000)+' s apart';
  }
  setInterval(clock,500);
  const chosen=i=>{index=i;message();draw();by('heading').scrollIntoView({block:'nearest'});};
  function save(){
    const blob=new Blob([m.dump(data)],{type:'application/json'});
    const link=document.createElement('a'),url=URL.createObjectURL(blob);
    link.download='reunion-study.json';link.href=url;
    document.body.append(link);link.click();link.remove();setTimeout(()=>URL.revokeObjectURL(url),2000);
    message('Export requested. Check the download and keep only authorized copies.'+(timer?' Running timer excluded.':''));
  }
  by('agree').onchange=()=>by('lock').disabled=!by('agree').checked;
  by('lock').onclick=()=>{
    if(data || !by('agree').checked)return;
    data=m.plan(by('design').value==='compare',Number(by('price').value));index=0;
    draw();save();
  };
  by('save').onclick=save;
  by('clear').onclick=()=>{
    if(!confirm('Clear this tab including any running clock, plan and safety holds? Exports remain on disk. Do not resume a stopped study.'))return;
    data=null;index=0;timer=null;
    by('agree').checked=false;by('lock').disabled=true;
    for(const id of ['form','slots','summary','hold','progress','plan','verdict','status','heading'])by(id).textContent='';
    draw();message('Tab cleared. Dispose of superseded exports separately.');
  };
  by('restore').onclick=()=>by('file').click();
  by('file').onchange=async e=>{
    const file=e.target.files[0];e.target.value='';if(!file)return;
    try{
      if(file.size>32768)throw new Error('File too large. Choose a reunion JSON export.');
      const parsed=m.load(await file.text());
      const incoming=m.replace(data,parsed),s=m.summary(incoming);
      if(!confirm('Replace the whole tab and clock with this study of '+s.all.n+' pairs ('+s.all.assigned+' assigned)? Check that it is the latest private file and respects withdrawals.'))return;
      data=incoming;timer=null;
      const live=m.first(data);
      index=live<0||s.blocked?Math.max(0,data.rows.findIndex(r=>m.critical.some(k=>r[k]==='no'))):live;
      draw();message('Private study restored. Check assignments before continuing.');
    }catch(e){message(e.name==='Error'?e.message:'Could not restore the study. Check the file.',true);}
  };
  by('slots').onclick=e=>{
    const b=e.target.closest('[data-slot]');if(!b)return;
    chosen(+b.dataset.slot);by('slots').children[index].focus({preventScroll:true});
  };
  function safety(k){
    if(!confirm((k==='kept'?'An active ticket was lost unexpectedly.':'A companion marker persisted after revocation.')+
        ' Record this failure and stop all sessions? This is permanent.'))return false;
    data=m.change(data,index,'hold',k);timer=null;
    draw();message('Safety failure recorded. Stop all sessions.');by('hold').scrollIntoView({block:'nearest'});
    return true;
  }
  by('form').onchange=e=>{
    const input=e.target,k=input.dataset.field;
    if(input.id==='permission'){by('form').querySelector('[data-action=start]').disabled=!input.checked;return;}
    if(!k)return;
    const r=data.rows[index];
    try{
      if(m.critical.includes(k)&&input.value==='no'){
        if(!safety(k))input.value=r[k];return;
      }
      const v=input.type==='number'?(input.validity.badInput?NaN:input.value===''?null:Number(input.value)):input.value;
      data=m.change(data,index,'set',k,v);
      message();
      if(['paired','split','met'].includes(k)){
        if(k==='met'||v!=='yes')timer=null;
        draw(input.id);
      }else{
        report();
        by('form').querySelector('[data-action=finish]').disabled=m.result(data.rows[index])==='unknown';
        by('form').querySelector('[data-action=lost]').disabled=m.result(data.rows[index])!=='unknown';
      }
    }catch(err){input.value=r[k]??'';message(err.message,true);input.focus();}
  };
  by('form').onclick=e=>{
    const b=e.target.closest('[data-action]');if(!b || b.disabled)return;
    const act=b.dataset.action;
    const confirmations={finish:'Lock this evaluation, including all skipped checks?',miss:'Close this assignment without observing? It cannot be reused.',
      lost:'Record this interruption as unknown and keep partial observations? Use withdrawal if consent ended.',
      withdraw:'Delete all responses for this pair? Any safety hold remains. Delete earlier exports separately.'};
    if(confirmations[act]&&!confirm(confirmations[act]))return;
    try{
      if(act==='allow'||act==='remove'){
        const role=b.dataset.role;
        if(act==='remove'&&!confirm('Permanently remove the three private answers for the '+role+
          '? The price response and study checks remain. Use Withdraw & delete for a full withdrawal.'))return;
        data=m.change(data,index,act,role,true);
        draw();
        const panel=by('survey-'+role);
        panel.open=true;
        (by('value-'+role+'Reason')||panel.querySelector('summary')).focus({preventScroll:true});
        message(act==='remove'?'Private answers deleted. Dispose of previous exports.':'');
        return;
      }
      if(m.critical.includes(act)){safety(act);return;}
      if(act==='next'){chosen(m.first(data));return;}
      if(act==='clock'){
        data=m.change(data,index,'set','split','yes');
        timer={start:performance.now(),arrived:null};
      }
      else if(act==='arrive')timer.arrived=performance.now();
      else if(act==='cancel')timer=null;
      else if(act==='meet'){
        const now=performance.now();
        const met=m.change(data,index,'set','met','yes');
        const elapsed=m.change(met,index,'set','elapsed',Math.round((now-timer.start)/1000));
        data=m.change(elapsed,index,'set','after',Math.round((now-timer.arrived)/1000));
        timer=null;
      }else{
        data=m.change(data,index,act,act==='start' && by('permission').checked);
        if(!data.rows.some(r=>r.status==='open'))timer=null;
      }
      message();draw();
      if(['start','miss','withdraw','finish','lost'].includes(act))by('heading').scrollIntoView({block:'nearest'});
      if(act==='withdraw')message('Answers deleted. Replace saved copies and dispose of earlier exports.');
    }catch(err){message(err.message,true);}
  };
  draw();
}
