'use strict';
(function(){
const version='nsj-wayfinding/3';
const oldFields=['phase','events','seconds','out','again','place','prices'];
const fields=[...oldFields,'deadline','hud'];
const pairFields=[...fields,'contact','departure'];
const checks={
  first:'Wrong train from Tokyo',turn:'Backtracked on B1',edge:'Chose track 6 side',
  wrong:'Boarded wrong train at C',early:'Off at Nijūbashimae',miss:'Missed a required stop',
  help:'Asked for help',coach:'Received outside help',restart:'Restart or shortcut',
  walkPause:'Paused on walk ≥10 s',railPause:'Hesitated at C ≥10 s',dwell:'Voiced boredom at stop',
  split:'Friends departed apart'
};
const errors=['first','turn','edge','wrong','early','miss','help','coach','restart','split'];
const outcomes={finish:'Reached Hibiya',one:'Only one finished',abandon:'Stopped by choice',timeout:'Time limit',
  join:'Could not start together',none:'No start',lost:'Observation interrupted'};
const replay={other:'Different ticket, unprompted',same:'Same ticket, unprompted',one:'Only one rider volunteered',
  none:'No second ride',prompt:'Prompted or suggested',unknown:'Opportunity or outcome unknown'};
const places={tokyo:'Tokyo',m:'First ride / exit',hall:'Transfer passage',island:'Chiyoda platform',
  c:'Onward ride / exit',unknown:'Unclear'};
const answers={yes:'Yes',no:'No',unsure:'Unsure',skip:'Prefer not to answer'};
const deadlines={clock:'Linked to a timer',limit:'Deadline only',none:'No sign observed'};
const layouts={compact:'Compact',full:'Full',hidden:'Hidden'};
const contacts={lost:'Unsure where friend is',waiting:'Waiting, friend aboard',none:'No concern voiced'};
const departures={together:'Aboard the same train',alone:'Only one aboard',opposite:'On opposite trains'};
// A witnessed departure can confirm a journey-wide event. Keep manual
// marks independent so correcting the departure never erases earlier issues.
const observed=(r,event)=>r.events.includes(event)||
  event==='split'&&['alone','opposite'].includes(r.departure)||event==='wrong'&&r.departure==='opposite';
const owns=(obj,key)=>typeof key==='string'&&Object.hasOwn(obj,key);
function requireThat(ok,why='Invalid worksheet. Use an unchanged Wayfinding JSON file.'){
  if(!ok)throw Error(why);
}
const shape=(x,keys)=>x&&typeof x==='object'&&!Array.isArray(x)&&Object.keys(x).length===keys.length&&keys.every(k=>owns(x,k));
const pair=d=>d.mode==='pair';
const target=d=>pair(d)?20:5;
const people=d=>pair(d)?2:1;
const blanks=d=>Array(people(d)).fill(null);
const pending=r=>r.phase==='live'||r.phase==='private';
const didNotStart=out=>['none','join'].includes(out);
const priceEligible=(d,r)=>pair(d)&&!didNotStart(r.out)&&r.out!=='lost';
const needPlace=out=>['one','abandon','timeout','lost'].includes(out);
function validate(d){
  requireThat(shape(d,['version','mode','stop','rows'])&&d.version===version&&['solo','pair'].includes(d.mode)&&
    typeof d.stop==='boolean'&&Array.isArray(d.rows)&&d.rows.length<=target(d));
  d.rows.forEach((r,i)=>{
    if(r?.phase==='withdrawn'){requireThat(shape(r,['phase']));return;}
    requireThat(shape(r,pair(d)?pairFields:fields)&&
      (r.phase==='closed'||pending(r)&&i===d.rows.length-1));
    requireThat(Array.isArray(r.events)&&r.events.length===new Set(r.events).size&&
      r.events.every(e=>owns(checks,e)&&(pair(d)||e!=='split')));
    for(const k of ['seconds','prices','deadline','hud'])requireThat(Array.isArray(r[k])&&r[k].length===people(d));
    requireThat(r.seconds.every(n=>n===null||Number.isInteger(n)&&n>=0&&n<=1200),'Use whole platform seconds from 0 to 1200 or leave blank.');
    requireThat(r.prices.every(v=>v===null||owns(answers,v)));
    requireThat(r.deadline.every(v=>v===null||owns(deadlines,v))&&r.hud.every(v=>v===null||owns(layouts,v)));
    if(pair(d))requireThat((r.contact===null||owns(contacts,r.contact))&&(r.departure===null||owns(departures,r.departure)));
    if(r.phase==='live'){
      requireThat(r.out===null&&r.again===null&&r.place===null&&r.prices.every(v=>v===null));
      return;
    }
    requireThat(owns(outcomes,r.out)&&(pair(d)||!['one','join'].includes(r.out)),'Choose an observed session outcome.');
    requireThat(needPlace(r.out)?owns(places,r.place):r.place===null,'Choose where the attempt ended.');
    requireThat(r.out==='finish'?owns(replay,r.again)&&(pair(d)||r.again!=='one'):r.again===null,'Choose the second ride outcome or mark it unknown.');
    if(didNotStart(r.out))requireThat(!r.events.length&&!r.contact&&!r.departure&&[...r.seconds,...r.deadline,...r.hud].every(n=>n===null),
      'No-start records cannot include journey observations.');
    if(!priceEligible(d,r))requireThat(r.phase==='closed'&&r.prices.every(v=>v===null));
  });
  return d;
}
const plan=mode=>validate({version,mode,stop:false,rows:[]});
function change(current,action,i,key,value){
  validate(current);
  const d={...current,rows:current.rows.slice()};
  if(action==='stop')return {...d,stop:true};
  requireThat(!d.stop||action==='withdraw','Study stopped.');
  if(action==='assign'){
    requireThat(i===true&&!d.rows.some(pending)&&d.rows.length<target(d),'Confirm consent and finish the current session first.');
    d.rows.push({phase:'live',events:[],seconds:blanks(d),out:null,again:null,place:null,prices:blanks(d),
      deadline:blanks(d),hud:blanks(d),...(pair(d)?{contact:null,departure:null}:{})});
  }else{
    requireThat(Number.isInteger(i)&&i>=0&&i<d.rows.length);
    const r={...d.rows[i]};
    if(action==='withdraw')d.rows[i]={phase:'withdrawn'};
    else{
      requireThat(pending(r));
      d.rows[i]=r;
      if(r.phase==='live'){
        if(action==='mark')r.events=r.events.includes(key)?r.events.filter(e=>e!==key):[...r.events,key];
        else if(action==='contact'||action==='departure')r[action]=key;
        else if(action==='time'||action==='deadline'||action==='hud'){
          requireThat(Number.isInteger(key)&&key>=0&&key<people(d));
          const field=action==='time'?'seconds':action;
          r[field]=r[field].with(key,value);
        }else{
          requireThat(action==='lock'&&key?.verified===true,'Confirm the observation before locking it.');
          r.out=key.out;r.place=key.place??null;r.again=key.again??null;
          r.phase=priceEligible(d,r)?'private':'closed';
        }
      }else if(action==='answer'){
        requireThat([0,1].includes(key)&&(value===null||value?.consent===true&&owns(answers,value.answer)));
        r.prices=r.prices.with(key,value?.answer??null);
      }else{
        requireThat(action==='close');r.phase='closed';
      }
    }
  }
  return validate(d);
}
const dump=d=>JSON.stringify(validate(d),null,2)+'\n';
function load(text,current){
  requireThat(typeof text==='string'&&text.length<=24576);
  let d;try{d=JSON.parse(text);}catch{throw Error('Unreadable JSON. The current worksheet is unchanged.');}
  // Earlier files only marked splits across the whole trip. Do not
  // infer a platform or a rider's words from those marks or the timers.
  if(d?.version==='nsj-wayfinding/1'||d?.version==='nsj-wayfinding/2'){
    const first=d.version==='nsj-wayfinding/1';
    requireThat(Array.isArray(d.rows)&&d.rows.length<=target(d));
    for(const r of d.rows){
      if(r?.phase==='withdrawn')continue;
      requireThat(shape(r,first?oldFields:fields));
      if(first){r.deadline=blanks(d);r.hud=blanks(d);}
      if(pair(d)){r.contact=null;r.departure=null;}
    }
    d.version=version;
  }
  validate(d);
  if(current){
    validate(current);
    requireThat(d.mode===current.mode&&(!current.stop||d.stop),'Cannot change studies or undo a safety stop.');
    current.rows.forEach((r,i)=>{
      const incoming=d.rows[i];
      requireThat(incoming&&(incoming.phase==='withdrawn'||JSON.stringify(incoming)===JSON.stringify(r)),
        'This file would replace existing observations or revive erased data. Use only the latest backup.');
    });
  }
  return d;
}
function report(d){
  validate(d);
  const all=d.rows,n=all.length,closed=all.filter(r=>r.phase==='closed');
  const count=f=>closed.filter(f).length;
  const tally=(dict,fn)=>Object.fromEntries(Object.keys(dict).map(k=>[k,count(r=>fn(r,k))]));
  const withdrawal=all.filter(r=>r.phase==='withdrawn').length;
  const out=tally(outcomes,(r,k)=>r.out===k);
  const clean=r=>r.out==='finish'&&!errors.some(e=>observed(r,e));
  const pairs=(dict,field)=>({...tally(dict,(r,k)=>r[field]===k),unknown:n-count(r=>r[field]!==null)});
  // The walk and platform wait are per rider. They do not change the
  // original assignment-level definition of an error-free finish.
  function riders(dict,field){
    const observed=closed.flatMap(r=>r[field]).filter(v=>v!==null);
    const totals=Object.fromEntries(Object.keys(dict).map(k=>[k,observed.filter(v=>v===k).length]));
    return {...totals,unknown:people(d)*n-observed.length};
  }
  const times=closed.flatMap(r=>r.seconds).filter(n=>n!==null).sort((a,b)=>a-b),mid=Math.floor(times.length/2);
  const prices=closed.flatMap(r=>r.prices);
  const answered=k=>prices.filter(v=>v===k).length;
  const complete=n===target(d)&&!all.some(pending)&&!d.stop;
  return {n,complete,pending:all.filter(pending).length,withdrawal,closed:closed.length,
    unknown:n-closed.length+out.lost,started:closed.length-out.none-out.join-out.lost,
    out,clean:count(clean),events:tally(checks,observed),places:tally(places,(r,k)=>r.place===k),
    ...(pair(d)?{contact:pairs(contacts,'contact'),departure:pairs(departures,'departure')}:{}),
    replay:tally(replay,(r,k)=>r.again===k),cleanReplay:count(r=>clean(r)&&r.again==='other'),
    deadline:riders(deadlines,'deadline'),hud:riders(layouts,'hud'),
    timed:times.length,median:times.length?(times[mid]+times[Math.floor((times.length-1)/2)])/2:null,
    yes:answered('yes'),no:answered('no'),unsure:answered('unsure'),skip:answered('skip'),
    missing:people(d)*n-prices.filter(Boolean).length,both:count(r=>pair(d)&&r.prices.every(v=>v==='yes'))};
}
const api={plan,change,dump,load,report};
if(typeof module==='object'&&module.exports){module.exports=api;return;}

const by=id=>document.getElementById(id);
const options=(dict,omit=[],empty='Choose…')=>'<option value="">'+empty+'</option>'+Object.entries(dict)
  .filter(([k])=>!omit.includes(k)).map(([k,v])=>'<option value="'+k+'">'+v+'</option>').join('');
const unit=()=>pair(data)?'pair':'rider';
let data=null,index=0,timer;
const starts=new Map();
const current=()=>data.rows[index];
function message(text='',error=false){
  by('message').textContent=text;by('message').className=error?'error':'';
  if(error)by('message').scrollIntoView({block:'nearest'});
}
function dashboard(){
  const s=report(data),assigned=s.n*people(data),pairs=pair(data);
  const covered=assigned-s.deadline.unknown;
  by('progress').textContent=s.n+' / '+target(data)+' '+unit()+'s assigned';
  const item=(k,n,key=false)=>'<div'+(key?' class="key"':'')+'><dt>'+k+'</dt><dd>'+n+'</dd></div>';
  const share=(k,n,total=s.n)=>item(k,total?n+' / '+total:'—',true);
  const list=(dict,c)=>Object.entries(dict).filter(([k])=>c[k]).map(([k,v])=>item(v,c[k])).join('');
  let html='<p>Closed '+s.closed+' · Open '+s.pending+' · Withdrawn '+s.withdrawal+'</p><dl>'+
    item('Observed starts',s.started)+item('Outcome unknown',s.unknown)+
    share(pairs?'Both finished':'Finished',s.out.finish)+share('Error-free',s.clean)+
    list({...outcomes,finish:''},{...s.out,finish:0})+'</dl>';
  if(s.closed)html+='<h3>First journey</h3><p>One mark per '+unit()+' per issue. Rows can overlap.</p><dl>'+
    (list(checks,s.events)||item('Issues marked','0'))+'</dl>'+
    (list(places,s.places)?'<h3>Unfinished journeys ended at</h3><dl>'+list(places,s.places)+'</dl>':'')+
    '<h3>Walk from M · per rider</h3><dl>'+share('Walk observations',covered,assigned)+
    item('Raised a walking deadline',covered?s.deadline.clock+s.deadline.limit:'—')+
    list(deadlines,s.deadline)+item('Unknown or unobserved',s.deadline.unknown)+'</dl>'+
    '<p>HUD at exit · Compact '+s.hud.compact+' · Full '+s.hud.full+' · Hidden '+s.hud.hidden+' · Unknown '+s.hud.unknown+
    '</p><p>Includes all assigned riders. A deadline remark alone does not change the error-free count.</p>'+
    '<h3>Platform wait per rider</h3><dl>'+share('Timed riders',s.timed,assigned)+item('Median to first boarding',s.timed?s.median+' s':'—')+
    '</dl><p>Includes normal dwell and wrong trains. Missing times are excluded from the median.</p>'+
    (pairs?'<h3>Chiyoda · per pair</h3><dl>'+
      share('Voiced concern at C',s.contact.lost+s.contact.waiting,s.n>s.contact.unknown?s.n:0)+
      list(contacts,s.contact)+item('Contact unknown',s.contact.unknown)+
      share('Split at C',s.departure.alone+s.departure.opposite,s.n>s.departure.unknown?s.n:0)+
      list(departures,s.departure)+item('Departure unknown',s.departure.unknown)+
      '</dl><p>First departure carrying either rider. Fractions give confirmed cases among all assigned pairs. A dash means no observation. Remarks alone do not count as errors. Journey-wide splits can happen elsewhere.</p>':'')+
    '<h3>After arrival</h3><dl>'+share('New route unprompted',s.replay.other)+share('Error-free + new route',s.cleanReplay)+
    list(replay,{...s.replay,other:0})+'</dl><p>Replay counts require a finish. Fractions use all assigned '+unit()+'s.</p>';
  if(s.complete&&pairs){
    html+='<h3>Optional $12.99 response</h3><dl>'+share('Individual yes',s.yes,assigned)+
      item('No',s.no)+item('Unsure',s.unsure)+item('Skipped',s.skip)+item('Not recorded',s.missing)+share('Both said yes',s.both)+'</dl>'+
      '<p>Use 40 assigned people for individual answers. Friends’ answers can be correlated. The 20-pair total counts two yeses together.</p>';
  }
  by('stats').innerHTML=html;
  by('review').textContent=data.stop?'Safety stop overrides these counts.':!s.complete?'Partial observations only. Keep all assignments and finish the planned sample.':
    s.unknown||s.out.join||s.out.none?'Review missing observations and access failures before interpreting these counts. No replacements.':
    pairs?'Compare observed counts with the exploratory references of 16 error-free pairs and 20 individual yeses. Neither establishes paid demand.':
    'Five riders can reveal a repeated mistake. Review the first obstacle before a fresh test. This cannot establish a success rate or sales.';
}
function live(r){
  const duo=pair(data);
  return '<p class="callout">“Use ticket 02 to travel from Tokyo to Hibiya. You may stop at any time.”</p>'+
    '<p><b>Observer only</b> · M toward Ikebukuro → exit Ōtemachi → C track 5 toward Yoyogi-uehara → stay aboard at Nijūbashimae.</p>'+
    '<div class="rule row"><h3>Mark what happens</h3><small>Tap again to undo</small></div>'+
    '<p>Count each issue once'+(duo?' if either rider encounters it':'')+'. Exclude required waits from hesitation.</p>'+
    '<div class="tiles">'+Object.entries(checks).filter(([k])=>duo||k!=='split').map(([k,label])=>
      '<button id="'+k+'" data-event="'+k+'" aria-pressed="'+r.events.includes(k)+'">'+label+'</button>').join('')+'</div>'+
    '<h3 class="rule">Ōtemachi · M exit to the B1 stairs</h3>'+
    '<p>Only count a spontaneous question or comment about a deadline for the walk itself. Use “Linked to a timer” if they cited a countdown or “Deadline only” if they mentioned no timer. Never prompt.</p>'+
    '<p>A pause, a rush for a train or a request for help alone is insufficient. Choose “No sign observed” only if you watched the whole stretch and heard no concern. Leave uncertain cases unknown.</p>'+
    r.deadline.map((_,i)=>'<div class="walk"><label>Rider '+(i?'B':'A')+' · Walking deadline<select id="deadline'+i+'">'+
      options(deadlines,[],'Unknown')+'</select></label><label>Rider '+(i?'B':'A')+' · HUD at M exit<select id="hud'+i+'">'+options(layouts,[],'Unknown')+'</select></label></div>').join('')+
    '<h3 class="rule">Chiyoda island · real seconds</h3><p>Start on reaching the platform. Stop at first boarding on either side. Cancel if unobserved or unfinished. Manual entry is optional.</p>'+
    r.seconds.map((t,i)=>'<div class="clock"><label for="time'+i+'">Rider '+(i?'B':'A')+' · s</label><input type="number" min="0" max="1200" step="1" id="time'+i+'" value="'+(t??'')+'" placeholder="—">'+
      '<output aria-live="off" id="watch'+i+'">–:–</output><button id="start'+i+'">At C</button><button id="board'+i+'" disabled>Boarded</button><button id="cancel'+i+'" disabled>Cancel</button></div>').join('')+
    (duo?'<h3 class="rule">Chiyoda · staying together</h3>'+
      '<p>Watch both screens from the first arrival on the island until a train leaves with either rider aboard. Leave unclear observations unknown.</p>'+
      '<div class="walk pair"><label>What either rider voiced<select id="contact">'+options(contacts,[],'Unknown')+'</select></label>'+
      '<label>At that first departure<select id="departure">'+options(departures,[],'Unknown')+'</select></label></div>'+
      '<p>Count only spontaneous remarks about a friend’s location or boarding. Prefer “Waiting” if they said they were waiting for a friend you saw aboard. Choose “No concern” only after hearing the full interval.</p>'+
      '<p>One aboard or opposite trains counts as a split. Opposite trains also counts as wrong boarding. Repeat marks count once.</p>':'')+
    '<h3 class="rule">Close the observation</h3><p>20 minutes from the task. A finish requires a Hibiya stamp'+(duo?' for both friends':'')+'. Use interrupted if you missed part of the attempt.</p>'+
    '<label>First trip<select id="out">'+options({...outcomes,finish:duo?'Both reached Hibiya':outcomes.finish},duo?[]:['one','join'])+'</select></label>'+
    '<label id="location" hidden>Where did progress end?<select id="place">'+options(places)+'</select></label>'+
    '<label id="second" hidden>Next five minutes · no suggestions'+(duo?' · both must board':'')+'<select id="again">'+options(replay,duo?[]:['one'])+'</select></label>'+
    '<label class="check"><input id="verified" type="checkbox">I checked all events through the endpoint. Unticked issues mean no observed issue. I kept unclear rider observations unknown and recorded any interruptions or missing replay opportunities.</label>'+
    '<button id="lock" class="primary" disabled>Lock observation</button>';
}
function followup(r){
  return '<h2>Observation locked</h2><p>Optional private follow-up. Ask separately after play. Give the same full-game description to both. Skip this step without permission.</p>'+
    [0,1].map(i=>'<details name="price"><summary>Rider '+(i?'B':'A')+' · <span id="status'+i+'">'+(r.prices[i]?'Recorded':'Optional')+'</span></summary>'+
      '<label class="check"><input type="checkbox" id="allow'+i+'" '+(r.prices[i]?'checked':'')+'>This rider agrees to a separate private price question.</label>'+
      '<label id="question'+i+'" '+(r.prices[i]?'':'hidden')+'>“Would a one-time price of US$12.99 per person be acceptable for the full game?”'+
      '<select id="answer'+i+'">'+options(answers)+'</select></label></details>').join('')+
    '<p>Unchecking permission deletes that answer. Leave unasked questions blank. These opinions cannot establish purchases.</p>'+
    '<nav class="rule"><button class="primary" id="close">Close pair</button></nav>';
}
function update(action,key,value){
  data=change(data,action,index,key,value);
  message();dashboard();
}
function stopClocks(){
  clearInterval(timer);starts.clear();by('restore').disabled=by('pick').disabled=false;
}
function tick(){
  starts.forEach((time,i)=>{
    const sec=Math.floor((performance.now()-time)/1000);
    by('watch'+i).textContent=Math.floor(sec/60)+':'+String(sec%60).padStart(2,'0');
  });
}
function refresh(){
  const r=current();
  by('place').parentNode.hidden=!needPlace(by('out').value);
  by('second').hidden=by('out').value!=='finish';
  const invalid=r.seconds.some((_,i)=>!by('time'+i).validity.valid);
  by('save').disabled=!!starts.size||invalid;
  by('restore').disabled=by('pick').disabled=by('save').disabled;
  by('lock').disabled=by('save').disabled||!by('verified').checked||!by('out').value||
    (!by('location').hidden&&!by('place').value)||(!by('second').hidden&&!by('again').value);
}
function bindLive(){
  document.querySelectorAll('[data-event]').forEach(b=>b.onclick=()=>{
    update('mark',b.id);b.setAttribute('aria-pressed',current().events.includes(b.id));
  });
  if(pair(data))for(const field of ['contact','departure']){
    const select=by(field);
    select.value=current()[field]??'';
    select.onchange=()=>update(field,select.value||null);
  }
  current().seconds.forEach((_,i)=>{
    for(const field of ['deadline','hud']){
      const select=by(field+i);
      select.value=current()[field][i]??'';
      select.onchange=()=>update(field,i,select.value||null);
    }
    const input=by('time'+i);
    input.oninput=()=>{
      if(input.validity.valid)update('time',i,input.value===''?null:input.valueAsNumber);
      refresh();
    };
    function clock(on){
      input.disabled=by('start'+i).disabled=on;
      by('board'+i).disabled=by('cancel'+i).disabled=!on;
      if(on){
        if(!starts.size)timer=setInterval(tick,500);
        starts.set(i,performance.now());tick();
      }else{
        starts.delete(i);by('watch'+i).textContent='–:–';
        if(!starts.size)clearInterval(timer);
      }
      refresh();
    }
    by('start'+i).onclick=()=>{
      if(input.value!==''&&!confirm('Replace this recorded time?'))return;
      input.value='';input.oninput();clock(true);
    };
    by('cancel'+i).onclick=()=>clock(false);
    by('board'+i).onclick=()=>{
      input.value=Math.floor((performance.now()-starts.get(i))/1000);clock(false);input.oninput();
      if(!input.validity.valid)message('Outside the 20-minute observation. Leave this time blank.',true);
    };
  });
  for(const id of ['verified','place','out','again'])by(id).onchange=refresh;
  by('lock').onclick=()=>{
    if(!confirm('Lock all observed behavior for this assignment? This cannot be edited later.'))return;
    try{
      update('lock',{verified:by('verified').checked,out:by('out').value,place:by('location').hidden?null:by('place').value,
        again:by('second').hidden?null:by('again').value});
      draw();
    }catch(e){message(e.message,true);}
  };
}
function bindPrivate(r){
  for(const i of [0,1]){
    const allow=by('allow'+i),answer=by('answer'+i);
    answer.value=r.prices[i]??'';
    allow.onchange=answer.onchange=()=>{
      by('question'+i).hidden=!allow.checked;
      if(!allow.checked)answer.value='';
      update('answer',i,answer.value?{consent:allow.checked,answer:answer.value}:null);
      by('status'+i).textContent=answer.value?'Recorded':'Optional';
    };
  }
  by('close').onclick=()=>{
    if(confirm('Close this pair including any skipped questions?')){update('close');draw();}
  };
}
function draw(){
  stopClocks();
  by('study').hidden=!data;by('setup').hidden=!!data;
  by('save').disabled=by('clear').disabled=!data;
  if(!data){
    for(const key of ['entry','stats','pick','review','progress','tag'])by(key).textContent='';
    by('ready').checked=false;setup();return;
  }
  dashboard();
  const r=current();
  by('halt').hidden=!data.stop;
  by('stop').disabled=data.stop;
  by('tag').textContent=pair(data)?'Private pairs':'Solo pilot';
  by('permissions').textContent=(pair(data)?'Both new riders independently consent':'This new rider consents')+
    ' to private observation and the deletion policy. This is a first attempt.';
  by('pick').hidden=!r;
  by('pick').innerHTML=data.rows.map((row,i)=>'<option value="'+i+'">'+(pair(data)?'Pair ':'Rider ')+(i+1)+' · '+row.phase+'</option>').join('');
  by('pick').value=String(index);
  by('enroll').hidden=data.stop||data.rows.some(pending)||data.rows.length===target(data);
  by('assign').disabled=true;by('consent').checked=false;
  by('withdraw').hidden=!r||r.phase==='withdrawn';
  by('entry').innerHTML=!r?'<p>No one has been assigned.</p>':r.phase==='withdrawn'?'<p>Observations erased. This assignment remains unknown.</p>':
    data.stop?'<p>Withdrawals remain available.</p>':r.phase==='closed'?'<p>Locked · '+outcomes[r.out]+'. Export a new backup.</p>':
    r.phase==='live'?live(r):followup(r);
  if(!data.stop&&r?.phase==='live')bindLive();
  if(!data.stop&&r?.phase==='private')bindPrivate(r);
}
function setup(){
  by('scope').textContent=by('mode').value==='solo'?'Five first-time passengers. Each takes the solo demo journey once.':
    'Forty first-time passengers. Use twenty independent pairs in the authorized private sample. Both must finish for one pair success.';
  by('plan').disabled=!by('ready').checked;
}
by('mode').onchange=()=>{by('ready').checked=false;setup();};
by('ready').onchange=setup;
by('plan').onclick=()=>{data=plan(by('mode').value);index=0;draw();by('save').click();};
by('consent').onchange=()=>by('assign').disabled=!by('consent').checked;
by('assign').onclick=()=>{
  data=change(data,'assign',by('consent').checked);index=data.rows.length-1;
  draw();message();by('tag').scrollIntoView({block:'start'});
};
by('pick').onchange=()=>{index=+by('pick').value;draw();message();};
by('withdraw').onclick=()=>{
  if(!confirm('Erase all observations and replies for this assignment? Keep its anonymous slot and delete superseded files.'))return;
  update('withdraw');draw();message('Erased. Export the latest file and remove prior copies.');
};
by('stop').onclick=()=>{
  if(confirm('End this study for a safety or privacy issue? Only withdrawals will remain available.')){
    update('stop');draw();by('halt').scrollIntoView({block:'nearest'});
  }
};
by('save').onclick=()=>{
  const link=document.createElement('a'),url=URL.createObjectURL(new Blob([dump(data)],{type:'application/json'}));
  link.href=url;link.download='wayfinding-'+data.mode+'.json';document.body.append(link);link.click();link.remove();
  setTimeout(()=>URL.revokeObjectURL(url),2000);
  message('Export requested. Check the download. Only locked endpoints are saved. Live marks, observations and entered seconds are included.');
};
by('restore').onclick=()=>by('file').click();
by('file').onchange=async e=>{
  const f=e.target.files[0];e.target.value='';if(!f)return;
  try{
    requireThat(f.size<=24576);
    const incoming=load(await f.text(),data);
    if(!confirm('Replace this tab with the latest '+incoming.mode+' file containing '+incoming.rows.length+' assignments?'))return;
    data=incoming;index=Math.max(0,data.rows.length-1);draw();message('Restored. Unlocked endpoint selections must be confirmed again.');
  }catch(err){message(err.name==='Error'?err.message:'Cannot read this file.',true);}
};
by('clear').onclick=()=>{
  if(confirm('Clear all observations from this tab? Downloads remain on disk. Never resume a stopped study.')){
    data=null;draw();message('Tab cleared.');
  }
};
draw();
})();
