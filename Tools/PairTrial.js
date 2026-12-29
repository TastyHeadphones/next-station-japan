'use strict';
(()=>{
  const m=globalThis.PairTrialModel,el=id=>document.getElementById(id);
  let data=m.blank(),index=0;
  const number=i=>String(i+1).padStart(2,'0');
  const hints={
    invite:'Did a real invitation bring them into the same group?',
    consent:'Before accepting, could both explain what the marker shares, how to decline and how to stop?',
    paired:'Did both willingly choose Travel companion and see the active link?',
    meet:'Start when both markers appear. Stop when both identify the correct jackets within five metres on the same platform and exchange a wave. Record any coaching or location shortcut.',
    tickets:'Check both copies of ticket 02 before pairing, after walking and after stopping the markers. Stop if either ticket is unexpectedly lost.',
    ride:'After ending the markers, did both ride one stop from Tokyo to Ōtemachi and get off?',
    stop:'Have either person end the link. Check that both companion markers disappear. Ordinary group labels can remain.',
    again:'Optional. Before any prompt, did both want another trip? Leave unknown if there was no opportunity.'
  };
  function tell(text,error=false){
    el('feedback').textContent=text;el('feedback').className=error?'error':'';
  }
  function dashboard(){
    const s=m.summarize(data);
    el('hold').hidden=!s.blocked;
    el('hold').textContent=s.blocked?'Stop all sessions. Fix and verify '+m.critical.filter(k=>data.holds[k])
      .map(k=>k==='tickets'?'ticket retention':'marker revocation').join(' and ')+
      ' before a new trial. This hold remains after a withdrawal.':'';
    el('progress').innerHTML=['assigned','started','evaluated','unknown'].map(k=>
      '<div><dt>'+k[0].toUpperCase()+k.slice(1)+'</dt><dd>'+s[k]+' <span>/ 8</span></dd></div>').join('');
    el('slots').innerHTML=data.slots.map((r,i)=>{
      const done=r.phase==='closed',ok=done&&m.outcome(r)==='success';
      const label=done?(ok?'Success':'Failed'):m.phases[r.phase];
      return '<button type="button" data-index="'+i+'" aria-label="Pair '+number(i)+', '+label+
        '" aria-pressed="'+(i===index)+'" class="'+(ok?'done':done?'issue':'')+'"><b>'+number(i)+'</b>'+label+'</button>';
    }).join('');
    el('heading').textContent='Pair '+number(index);
    el('phase').textContent=m.phases[data.slots[index].phase];
    el('result').textContent=s.successes+' successful · '+s.failures+' failed · '+s.unknown+' unknown';
    el('summary').textContent=s.missed+' no start · '+s.lost+' lost · '+s.withdrawn+' withdrawn';
    el('counts').innerHTML=m.fields.map(k=>{
      const c=s.checks[k];
      return '<tr><td>'+m.labels[k]+'</td><td>'+c.yes+'</td><td class="'+(c.no?'negative':'')+'">'+c.no+'</td><td>'+c.unknown+'</td></tr>';
    }).join('');
    return s;
  }
  const button=(action,text,style='',disabled=false)=>
    '<button type="button" data-action="'+action+'" class="'+style+'" '+(disabled?'disabled':'')+'>'+text+'</button>';
  function render(focus){
    const s=dashboard(),r=data.slots[index],form=el('form');
    const active=s.active>=0?'Finish pair '+number(s.active)+' before another observation.':'';
    switch(r.phase){
      case 'empty':
        form.innerHTML='<p>Reserve this number for two new people. Never enter names, contact details, account identifiers or chat. No screenshots or recordings are needed.</p>'+
          '<div class="notice">Explain the purpose and the right to stop or withdraw at any time. Ask each person separately for permission before observation.</div>'+
          button('assign','Assign pair '+number(index),'primary',s.blocked);
        break;
      case 'assigned':
        form.innerHTML='<p>Use two devices and two accounts on the same 0.5.0 test build. Observe the invitation first, then ask both to start ticket 02 at Tokyo. Let them choose whether to pair.</p>'+
          '<label class="permission"><input type="checkbox" id="permission" '+(active||s.blocked?'disabled':'')+'>Both people independently agreed to anonymous observation and understand they can withdraw.</label>'+
          '<nav>'+button('start','Start observation','primary',true)+button('miss','No start')+'</nav>'+
          '<p class="hint">'+(active||'Use No start if permission was declined or the pair did not attend. The slot stays reserved.')+'</p>';
        break;
      case 'withdrawn':
        form.innerHTML='<p>Answers and permission have been deleted. This slot remains closed. Delete earlier exported copies and keep only a fresh export.</p>';break;
      case 'missed':
        form.innerHTML='<p>No observation began. This slot stays closed and the outcome is unknown.</p>';break;
      default:{
        const open=r.phase==='open',decided=m.outcome(r)!=='unknown';
        let html='<p>Both agreed to observation. In-game pairing requires a separate choice.</p>';
        if(open)html+='<p class="hint">Leave unobserved checks unknown. The two red checks can stop the entire trial.</p>';
        for(const k of m.fields){
          html+='<div class="check '+(m.critical.includes(k)?'critical':'')+'"><div><strong id="label-'+k+'">'+m.labels[k]+'</strong>';
          if(open)html+='<p id="help-'+k+'">'+hints[k]+'</p>';
          html+='</div>';
          if(!open){
            html+='<span class="badge">'+(k==='meet'?m.meetings[r[k]]:r[k])+'</span>';
          }else if(k==='meet'){
            html+='<select id="meet" aria-labelledby="label-meet" aria-describedby="help-meet">'+
              Object.entries(m.meetings).map(([v,name])=>'<option value="'+v+'" '+(v===r[k]?'selected':'')+'>'+name+'</option>').join('')+'</select>';
          }else{
            html+='<div class="options" role="group" aria-labelledby="label-'+k+'" aria-describedby="help-'+k+'">'+
              ['yes','no','unknown'].map(v=>'<button id="'+k+'-'+v+'" class="'+v+'" data-key="'+k+'" data-choice="'+v+
               '" aria-pressed="'+(r[k]===v)+'">'+v[0].toUpperCase()+v.slice(1)+'</button>').join('')+'</div>';
          }
          html+='</div>';
        }
        html+='<nav class="rule">';
        if(open)html+=button('close','Finish evaluation','primary',!decided)+button('lost','Observation lost');
        else for(const k of m.critical)if(r[k]!=='no')
          html+=button(k,k==='tickets'?'Report ticket loss':'Report marker still visible','danger');
        html+=button('withdraw','Withdraw & delete','danger')+'</nav>';
        if(open)html+='<p class="hint">Finish after seven passes or a confirmed failure. For an interruption, Observation lost retains partial checks. If either person withdraws, delete the pair’s observations.</p>';
        form.innerHTML=html;
      }
    }
    if(focus&&el(focus))el(focus).focus({preventScroll:true});
  }
  function apply(action,key,value,focus){
    try{
      data=m.change(data,index,action,key,value);tell('');render(focus);
      if(m.summarize(data).blocked)el('hold').scrollIntoView({block:'nearest'});
    }catch(e){tell(e.message,true);}
  }
  el('slots').onclick=e=>{
    const b=e.target.closest('button');if(!b)return;
    index=Number(b.dataset.index);tell('');render();
    el('slots').children[index].focus({preventScroll:true});
  };
  el('form').onchange=e=>{
    if(e.target.id==='permission')el('form').querySelector('[data-action=start]').disabled=!e.target.checked;
    if(e.target.id==='meet')apply('set','meet',e.target.value,'meet');
  };
  el('form').onclick=e=>{
    const b=e.target.closest('button');if(!b)return;
    const {action,key,choice}=b.dataset;
    const safety=action==='tickets'||action==='stop'?action:(m.critical.includes(key)&&choice==='no'?key:null);
    if(safety){
      const issue=safety==='tickets'?'A participant unexpectedly lost a ticket.':'Stopping did not end the marker for both people.';
      if(confirm(issue+' Record this failure and stop all sessions immediately? This locks the trial.'))
        apply('set',safety,'no');
      return;
    }
    if(key){apply('set',key,choice,b.id);return;}
    const confirmations={
      miss:'Close this slot without a start? It cannot be reused.',
      close:'Finish this evaluation? Answers will be locked.',
      lost:'Close as lost? Retained partial checks stay visible. Use withdrawal instead if permission was revoked.',
      withdraw:'Delete all observations and permission for this pair permanently? The slot stays closed. Any safety hold remains. Delete earlier exports separately.'
    };
    if(confirmations[action]&&!confirm(confirmations[action]))return;
    apply(action,action==='start'&&el('permission').checked);
  };
  el('save').onclick=()=>{
    const url=URL.createObjectURL(new Blob([m.dump(data)],{type:'application/json'}));
    const link=document.createElement('a');link.href=url;link.download='pair-trial-0.5.0.json';
    document.body.append(link);link.click();link.remove();setTimeout(()=>URL.revokeObjectURL(url),2000);
    tell('Export requested. Keep the latest copy private and delete superseded files.');
  };
  el('restore').onclick=()=>el('file').click();
  el('file').onchange=async e=>{
    const file=e.target.files[0];e.target.value='';if(!file)return;
    try{
      if(file.size>16384)throw new Error('File too large. Choose a pair trial JSON export.');
      // Read first so a withdrawal or stop recorded while the file opens
      // is also protected by the replacement check.
      const parsed=m.load(await file.text());
      const incoming=m.replacement(data,parsed),s=m.summarize(incoming);
      if(!confirm('Replace all eight current slots with this file? '+s.started+' started, '+s.evaluated+' evaluated. Only use the latest copy that respects all withdrawals.'))return;
      data=incoming;index=Math.max(0,s.active);render();tell('Trial restored from this device.');
    }catch(e){tell(e instanceof Error && e.name==='Error'?e.message:'Could not read the trial file. Current slots are unchanged.',true);}
  };
  el('clear').onclick=()=>{
    if(!confirm('Erase all eight slots and any safety hold from this tab? Exported files remain on disk. Start a fresh trial only after verifying all fixes.'))return;
    data=m.blank();index=0;render();tell('Trial cleared in this tab.');
  };
  render();
})();
