'use strict';
(function(){
const version='nsj-wayfinding/3',hudPilot='nsj-wayfinding/4',boardingPilot='nsj-wayfinding/5',pilotVersion='nsj-wayfinding/6';
const offerVersion='nsj-solo-price/1',fileLimit=256*1024;
const prices=['9.99','12.99'],perPrice=120;
const offerFields=['offer','shown'];
const oldFields=['phase','events','seconds','out','again','place','prices'];
const fields=[...oldFields,'deadline','hud'];
const pilotFields=[...fields,'secondHud'];
const repeatFields=[...pilotFields,'repeatEnd','repeatAid'];
const pairFields=[...fields,'contact','departure'];
const weekFields=[...pairFields,'access','later'];
const accessTypes={first:'First invite worked',retry:'Joined after a retry'};
const weekAnswers={together:'Rode together',apart:'Rode without this friend only',failed:'Tried but could not join',
  no:'No later ride',unsure:'Unsure',skip:'Prefer not to answer',missing:'Missing or late',decline:'No follow-up permission'};
const soloOfferFields=[...fields,...offerFields];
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
// One outcome per finisher. Accepting a visible challenge is distinct from
// an independent replay, and a restart alone does not establish boarding.
const pilotReplay={other:'Different ticket, unprompted',same:'02 from book, unprompted',
  signs:'L / R3 · boarded 02',tried:'L / R3 · restart only',prompt:'Person prompted or helped',
  none:'No second ride',unknown:'Opportunity or outcome unknown'};
const repeatReplay={...pilotReplay,boardUnknown:'L / R3 · boarding unknown'};
const replayChoices=d=>d.version===pilotVersion?repeatReplay:d.version===boardingPilot?pilotReplay:replay;
const repeatEnds={finish:'02 complete at Hibiya',stop:'Stopped or switched',limit:'20 minutes reached'};
const repeatAids={none:'None throughout',arrows:'Arrows restored',plan:'Map or plan',person:'Outside help'};
const repeatRow=(d,r)=>d.version===pilotVersion&&r?.again==='signs';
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
const week=d=>d.mode==='week';
const pair=d=>d.mode==='pair'||week(d);
const soloOffer=d=>d.mode==='offer';
const spontaneous=value=>value==='same'||value==='other';
const target=d=>soloOffer(d)?2*perPrice:pair(d)?20:5;
const people=d=>pair(d)?2:1;
const blanks=d=>Array(people(d)).fill(null);
const pending=r=>r.phase==='live'||r.phase==='private';
const didNotStart=out=>['none','join'].includes(out);
const priceEligible=(d,r)=>(d.mode==='pair'||soloOffer(d))&&!didNotStart(r.out)&&r.out!=='lost';
const needPlace=out=>['one','abandon','timeout','lost'].includes(out);
const needsRecovery=r=>r?.shown===null&&pending(r);
const scoringWarning='Solo price comparison unavailable. Keep your JSON backup. Restore PlaytestModel.js beside this page and reopen the latest file before recruiting.';
function scorer(){
  try{
    const model=typeof module==='object'&&module.exports?require('./PlaytestModel.js'):studyModel;
    const [lo,hi]=model.wilson(1,2,2.2414027276);
    return lo>0&&lo<.5&&hi>.5&&hi<1?model.wilson:null;
  }catch{return null;}
}
// Draw without replacement, before observing play. Withdrawing removes the
// observation but cannot put a price back into the pool.
function drawOffer(d){
  const remaining=target(d)-d.rows.length;
  const low=perPrice-d.rows.filter(r=>r.offer===prices[0]).length;
  return prices[crypto.getRandomValues(new Uint32Array(1))[0]/4294967296<low/remaining?0:1];
}
function validate(d){
  requireThat(shape(d,['version','mode','stop','rows'])&&
    (soloOffer(d)?d.version===offerVersion:week(d)?d.version==='nsj-pair-week/1':
      d.mode==='solo'?[hudPilot,boardingPilot,pilotVersion].includes(d.version):d.mode==='pair'&&d.version===version)&&
    typeof d.stop==='boolean'&&Array.isArray(d.rows)&&d.rows.length<=target(d));
  if(soloOffer(d))for(const price of prices)requireThat(d.rows.filter(r=>r?.offer===price).length<=perPrice);
  d.rows.forEach((r,i)=>{
    if(soloOffer(d))requireThat(prices.includes(r?.offer));
    if(r?.phase==='withdrawn'){requireThat(shape(r,soloOffer(d)?['phase','offer']:['phase']));return;}
    requireThat(shape(r,soloOffer(d)?soloOfferFields:week(d)?weekFields:pair(d)?pairFields:repeatRow(d,r)?repeatFields:pilotFields)&&
      (r.phase==='closed'||pending(r)&&i===d.rows.length-1));
    if(repeatRow(d,r)){
      requireThat(r.repeatEnd===null||owns(repeatEnds,r.repeatEnd));
      requireThat(r.repeatAid===null||owns(repeatAids,r.repeatAid));
      requireThat(r.repeatEnd!==null||r.repeatAid!=='none','An unobserved ending cannot rule out help throughout.');
    }
    if(d.mode==='solo')requireThat(r.secondHud===null||
      r.phase==='closed'&&r.out==='finish'&&spontaneous(r.again)&&owns(layouts,r.secondHud));
    if(week(d)){
      requireThat(r.access===null||r.phase==='closed'&&!didNotStart(r.out)&&owns(accessTypes,r.access));
      requireThat(Array.isArray(r.later)&&r.later.length===2&&r.later.every(v=>v===null||r.phase==='closed'&&owns(weekAnswers,v)));
    }
    requireThat(Array.isArray(r.events)&&r.events.length===new Set(r.events).size&&
      r.events.every(e=>owns(checks,e)&&(pair(d)||e!=='split')));
    for(const k of ['seconds','prices','deadline','hud'])requireThat(Array.isArray(r[k])&&r[k].length===people(d));
    requireThat(r.seconds.every(n=>n===null||Number.isInteger(n)&&n>=0&&n<=1200),'Use whole platform seconds from 0 to 1200 or leave blank.');
    requireThat(r.prices.every(v=>v===null||owns(answers,v)));
    if(soloOffer(d))requireThat((typeof r.shown==='boolean'||r.shown===null&&!didNotStart(r.out))&&
      (r.shown?r.phase!=='live'&&priceEligible(d,r):r.prices[0]===null));
    requireThat(r.deadline.every(v=>v===null||owns(deadlines,v))&&r.hud.every(v=>v===null||owns(layouts,v)));
    if(pair(d))requireThat((r.contact===null||owns(contacts,r.contact))&&(r.departure===null||owns(departures,r.departure)));
    if(r.phase==='live'){
      requireThat(r.out===null&&r.again===null&&r.place===null&&r.prices.every(v=>v===null));
      return;
    }
    requireThat(owns(outcomes,r.out)&&(pair(d)||!['one','join'].includes(r.out)),'Choose an observed session outcome.');
    requireThat(needPlace(r.out)?owns(places,r.place):r.place===null,'Choose where the attempt ended.');
    requireThat(r.out==='finish'?owns(replayChoices(d),r.again)&&(pair(d)||r.again!=='one'):r.again===null,'Choose the second ride outcome or mark it unknown.');
    if(didNotStart(r.out))requireThat(!r.events.length&&!r.contact&&!r.departure&&[...r.seconds,...r.deadline,...r.hud].every(n=>n===null),
      'No-start records cannot include journey observations.');
    if(!priceEligible(d,r))requireThat(r.phase==='closed'&&r.prices.every(v=>v===null));
  });
  return d;
}
const plan=mode=>validate({version:mode==='offer'?offerVersion:mode==='week'?'nsj-pair-week/1':
  mode==='solo'?pilotVersion:version,mode,stop:false,rows:[]});
function change(current,action,i,key,value){
  validate(current);
  const d={...current,rows:current.rows.slice()};
  if(action==='stop')return {...d,stop:true};
  requireThat(!d.stop||action==='withdraw','Study stopped.');
  if(action==='assign'){
    if(soloOffer(d))requireThat(scorer(),scoringWarning);
    requireThat(i===true&&!d.rows.some(pending)&&d.rows.length<target(d),'Confirm consent and finish the current session first.');
    d.rows.push({phase:'live',events:[],seconds:blanks(d),out:null,again:null,place:null,prices:blanks(d),
      deadline:blanks(d),hud:blanks(d),...(soloOffer(d)?{offer:drawOffer(d),shown:false}:pair(d)?{contact:null,departure:null}:{}),
      ...(week(d)?{access:null,later:blanks(d)}:d.mode==='solo'?{secondHud:null}:{})});
  }else{
    requireThat(Number.isInteger(i)&&i>=0&&i<d.rows.length);
    const r={...d.rows[i]};
    if(action==='withdraw')d.rows[i]=soloOffer(d)?{phase:'withdrawn',offer:r.offer}:{phase:'withdrawn'};
    else if(action==='later'){
      requireThat(week(d)&&r.phase==='closed'&&[0,1].includes(key)&&r.later[key]===null);
      const answer=value?.answer;
      requireThat(owns(weekAnswers,answer)&&(answer==='decline'||answer==='missing'&&value.expired===true||
        answer!=='missing'&&value.privateConsent===true&&value.inWindow===true),'Check timing and separate permission.');
      r.later=r.later.with(key,answer);
      d.rows[i]=r;
    }
    else{
      requireThat(pending(r));
      d.rows[i]=r;
      if(needsRecovery(r)){
        requireThat(action==='recover'&&typeof key==='boolean','Resolve the interrupted session before continuing.');
        if(key)r.shown=false;
        else{
          if(r.phase==='live'){r.out='lost';r.place='unknown';}
          r.phase='closed';
        }
      }else if(r.phase==='live'){
        if(action==='mark')r.events=r.events.includes(key)?r.events.filter(e=>e!==key):[...r.events,key];
        else if(action==='contact'||action==='departure')r[action]=key;
        else if(action==='time'||action==='deadline'||action==='hud'){
          requireThat(Number.isInteger(key)&&key>=0&&key<people(d));
          const field=action==='time'?'seconds':action;
          r[field]=r[field].with(key,value);
        }else{
          requireThat(action==='lock'&&key?.verified===true,'Confirm the observation before locking it.');
          r.out=key.out;r.place=key.place??null;r.again=key.again??null;
          if(repeatRow(d,r)){
            r.repeatEnd=key.repeatEnd??null;
            r.repeatAid=key.repeatAid??null;
          }else requireThat(key.repeatEnd==null&&key.repeatAid==null);
          if(d.mode==='solo')r.secondHud=key.secondHud??null;
          else requireThat(key.secondHud==null);
          if(week(d))r.access=key.access??null;
          r.phase=priceEligible(d,r)?'private':'closed';
        }
      }else if(action==='reveal'){
        requireThat(soloOffer(d)&&key===true&&!r.shown,'Ask permission before showing one offer.');
        r.shown=true;
      }else if(action==='answer'){
        if(soloOffer(d))requireThat(r.shown&&key===0&&r.prices[0]===null&&value!==null);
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
  requireThat(typeof text==='string'&&text.length<=fileLimit);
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
  // The layout on leaving Marunouchi says nothing about a later boarding.
  if(d?.mode==='solo'&&d.version===version){
    requireThat(Array.isArray(d.rows)&&d.rows.length<=target(d));
    for(const r of d.rows){
      if(r?.phase==='withdrawn')continue;
      requireThat(shape(r,fields));
      r.secondHud=null;
    }
    // A recorded "same" cannot identify the route into a replay. Keep the
    // original pilot's questions even if more riders have yet to be assigned.
    d.version=hudPilot;
  }
  validate(d);
  if(current){
    validate(current);
    requireThat(d.mode===current.mode&&d.version===current.version&&(!current.stop||d.stop),'Cannot change studies or undo a safety stop.');
    current.rows.forEach((r,i)=>{
      const incoming=d.rows[i];
      requireThat(incoming&&incoming.offer===r.offer&&(incoming.phase==='withdrawn'||JSON.stringify(incoming)===JSON.stringify(r)),
        'Existing observations differ. Check for withdrawals and safety stops. Restore only a verified newer file in an empty tab.');
    });
  }
  // A backup can predate the actual display. An open slot needs confirmation
  // before resuming, even when the last export says the offer was unseen.
  const last=d.rows.at(-1);
  if(soloOffer(d)&&!d.stop&&last?.shown===false&&pending(last))last.shown=null;
  return d;
}
function compareOffers(d,wilson){
  const arms=prices.map(price=>{
    const rows=d.rows.filter(r=>r.offer===price),n=rows.length;
    const count=fn=>rows.filter(fn).length;
    const response=k=>count(r=>r.prices?.[0]===k);
    const yes=response('yes'),no=response('no'),unknown=n-yes-no;
    // Two 97.5% Wilson intervals. Count every unresolved answer against
    // the leading offer, combining uncertainty and missingness.
    const bounds=[wilson(yes,n,2.2414027276)[0],wilson(n-no,n,2.2414027276)[1]];
    return {price,n,yes,no,unknown,bounds,unsure:response('unsure'),skip:response('skip'),
      unseen:count(r=>r.shown===false),uncertain:count(r=>r.shown===null),blank:count(r=>r.shown&&r.prices[0]===null),
      withdrawn:count(r=>r.phase==='withdrawn'),finished:count(r=>r.out==='finish'),
      replay:count(r=>r.again==='other')};
  });
  const [a,b]=arms,ratio=Number(a.price)/Number(b.price);
  const result=arms.some(v=>v.yes+v.no<100)?'short':
    b.bounds[0]>ratio*a.bounds[1]?'higher':b.bounds[1]<ratio*a.bounds[0]?'lower':'unclear';
  return {arms,result};
}
// The endpoint combines an observed shared departure and finish with
// two independent reports. A first visit after a failed join is no repeat.
function weekReport(rows){
  const w={pending:0,first:0,retry:0,shared:0,repeat:0,noRepeat:0,uncertain:0,
    conflict:0,failed:0,apart:0,neither:0,missing:0,declined:0,unsure:0};
  for(const r of rows){
    if(r.phase!=='closed'){w.uncertain++;continue;}
    if(r.access)w[r.access]++;
    w.pending+=r.later.filter(v=>v===null).length;
    w.missing+=r.later.filter(v=>v==='missing').length;
    w.declined+=r.later.filter(v=>v==='decline').length;
    w.unsure+=r.later.filter(v=>v==='unsure'||v==='skip').length;
    const yes=r.later.filter(v=>v==='together').length;
    const no=r.later.filter(v=>['apart','failed','no'].includes(v)).length;
    if(yes&&no)w.conflict++;
    if(r.later.includes('failed'))w.failed++;
    if(r.later.includes('apart'))w.apart++;
    if(r.later.every(v=>v==='no'))w.neither++;
    if(r.out==='finish'&&r.departure==='together'){
      w.shared++;
      if(yes===2)w.repeat++;
      else if(no===2)w.noRepeat++;
      else w.uncertain++;
    }else if(no<2&&(r.out==='lost'||r.out==='finish')&&
      (r.departure===null||r.departure==='together'))w.uncertain++;
  }
  return w;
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
  const follow=week(d)?weekReport(all):null;
  const complete=n===target(d)&&!all.some(pending)&&!d.stop&&!follow?.pending;
  const score={};
  if(d.version===pilotVersion){
    // Only an observed second Hibiya arrival, with the entire attempt
    // accounted for, can confirm a sign-led finish. Keep missing data visible.
    const end=k=>count(r=>r.again==='signs'&&r.repeatEnd===k);
    score.repeat={
      starts:count(r=>['signs','tried','boardUnknown'].includes(r.again)),
      finished:end('finish'),signLed:count(r=>r.repeatEnd==='finish'&&r.repeatAid==='none'),
      assisted:count(r=>r.repeatEnd==='finish'&&r.repeatAid!==null&&r.repeatAid!=='none'),
      aidUnknown:count(r=>r.repeatEnd==='finish'&&r.repeatAid===null),
      stopped:end('stop'),limit:end('limit'),unknown:end(null)
    };
    score.firstAid=tally({...repeatAids,unknown:'Unknown'},(r,k)=>
      r.again==='signs'&&(r.repeatAid??'unknown')===k);
  }
  if(soloOffer(d)){
    const wilson=scorer();
    if(!wilson)score.unavailable=true;
    else if(complete){
      try{score.comparison=compareOffers(d,wilson);}
      catch{score.unavailable=true;} // Never block export or withdrawal.
    }
  }
  return {n,complete,pending:all.filter(pending).length,withdrawal,closed:closed.length,
    ...score,...(follow?{follow}:{}),
    unknown:n-closed.length+out.lost,started:closed.length-out.none-out.join-out.lost,
    out,clean:count(clean),events:tally(checks,observed),places:tally(places,(r,k)=>r.place===k),
    ...(pair(d)?{contact:pairs(contacts,'contact'),departure:pairs(departures,'departure')}:{}),
    replay:tally(replayChoices(d),(r,k)=>r.again===k),cleanReplay:count(r=>clean(r)&&r.again==='other'),
    ...(d.mode==='solo'?{secondHud:{...tally(layouts,(r,k)=>r.secondHud===k),
      unknown:count(r=>spontaneous(r.again)&&r.secondHud===null),
      newHidden:count(r=>r.again==='other'&&r.secondHud==='hidden')}}:{}),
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
  by('scoring').hidden=!s.unavailable;
  const covered=assigned-s.deadline.unknown;
  by('progress').textContent=s.n+' / '+target(data)+' '+unit()+'s assigned';
  const item=(k,n,key=false)=>'<div'+(key?' class="key"':'')+'><dt>'+k+'</dt><dd>'+n+'</dd></div>';
  const share=(k,n,total=s.n)=>item(k,total?n+' / '+total:'—',true);
  const list=(dict,c)=>Object.entries(dict).filter(([k])=>c[k]).map(([k,v])=>item(v,c[k])).join('');
  let html='<p>Closed '+s.closed+' · Open '+s.pending+' · Withdrawn '+s.withdrawal+'</p><dl>'+
    item('Observed starts',s.started)+item('Outcome unknown',s.unknown)+
    share(pairs?'Both finished':'Finished',s.out.finish)+share('Error-free',s.clean)+
    list({...outcomes,finish:''},{...s.out,finish:0})+'</dl>';
  if(s.follow){
    const w=s.follow;
    html+='<h3>From invitation to return</h3><dl>'+
      share('Joined first try',w.first)+share('Joined after retry',w.retry)+
      share('Same C train + both finished',w.shared)+share('Also rode again together',w.repeat)+'</dl>'+
      '<p>Count a repeat only after the same first departure at Chiyoda, two finishes and two private reports of another ride together 24–168 hours later.</p>'+
      '<h3>After a shared finish</h3><dl>'+share('Both reported a return',w.repeat,w.shared)+
      share('Both ruled out a return',w.noRepeat,w.shared)+share('Unresolved',w.shared-w.repeat-w.noRepeat,w.shared)+'</dl>'+
      '<h3>Across all assignments</h3><dl>'+item('Return outcome uncertain',w.uncertain)+item('Reports disagree',w.conflict)+
      item('Later connection issue',w.failed)+item('Rode without this friend',w.apart)+item('Both reported no ride',w.neither)+'</dl>'+
      '<p>One report can flag a connection issue or ride apart. Counts may overlap.</p>'+
      '<p>Per rider after observation · '+w.pending+' pending · '+w.missing+' missed · '+w.unsure+' unsure or skipped · '+w.declined+' declined follow-up.</p>'+
      (s.complete?'<p class="callout">Counting uncertain pairs first as failures and then as successes gives '+w.repeat+
        ' to '+(w.repeat+w.uncertain)+' of 20. This range excludes sampling error. Free rides cannot show paid demand.</p>':'');
  }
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
    (s.repeat?share('L / R3 · restarted 02',s.repeat.starts):'')+
    (s.replay.signs!==undefined?share('L / R3 · boarded 02',s.replay.signs)+
      item('L / R3 · restart only',s.replay.tried):'')+
    list(replayChoices(data),{...s.replay,other:0,signs:0,tried:0})+'</dl><p>Replay counts require a finish. Fractions use all assigned '+unit()+'s.</p>';
  if(s.repeat){
    const r=s.repeat;
    html+='<h3>After L / R3 boarding</h3><dl>'+share('Reached Hibiya again',r.finished)+
      share('Sign-led finish',r.signLed)+share('Sign-led among boarders',r.signLed,s.replay.signs)+
      item('Finished with help',r.assisted)+item('Finished · help unknown',r.aidUnknown)+
      item('Stopped or switched',r.stopped)+item('Repeat time limit',r.limit)+item('Repeat outcome unknown',r.unknown)+
      '</dl><p>Starts, boardings and finishes overlap. Sign-led requires a fully observed repeat without arrows, map or outside help. Same-session use cannot establish later retention or sales.</p>';
    if(s.replay.signs)html+='<details><summary>Help observed among boarders</summary><p>First type of help seen, including unfinished attempts.</p><dl>'+
      list({...repeatAids,unknown:'Help unknown'},s.firstAid)+'</dl></details>';
  }
  if(data.version===boardingPilot)html+='<p>Earlier pilot · tracked L / R3 boarding only. No repeat completion question.</p>';
  if(data.version===hudPilot)html+='<p>Earlier pilot · no separate L / R3 observation. Use a new plan for the replay offer.</p>';
  if(s.secondHud)html+='<h3>Unprompted second boarding</h3><dl>'+
    share('New ticket with HUD hidden',s.secondHud.newHidden)+
    item('Same ticket with HUD hidden',s.secondHud.hidden-s.secondHud.newHidden)+
    item('Compact or full HUD',s.secondHud.compact+s.secondHud.full)+
    item('Second HUD unknown',s.secondHud.unknown)+'</dl>'+
    '<p>The fraction includes all assignments. Counts below it cover other voluntary boardings. A hidden display alone cannot establish that someone remembered the route.</p>';
  if(s.complete&&pairs&&!s.follow){
    html+='<h3>Optional $12.99 response</h3><dl>'+share('Individual yes',s.yes,assigned)+
      item('No',s.no)+item('Unsure',s.unsure)+item('Skipped',s.skip)+item('Not recorded',s.missing)+share('Both said yes',s.both)+'</dl>'+
      '<p>Use 40 assigned people for individual answers. Friends’ answers can be correlated. The 20-pair total counts two yeses together.</p>';
  }
  if(s.comparison){
    const percent=x=>(100*x).toFixed(1)+'%';
    html+='<h3>Solo offers · stated intent</h3><p>Every rider stays in the assigned group. Only yes or no counts as a definite reply.</p>';
    for(const a of s.comparison.arms)html+='<h3>US$'+a.price+'</h3><dl>'+
      share('Yes among assigned',a.yes,a.n)+item('No',a.no)+item('Unresolved',a.unknown)+
      item('Unsure / skipped',a.unsure+' / '+a.skip)+item('Shown without answer',a.blank)+
      item('Unseen / withdrawn',a.unseen+' / '+a.withdrawn)+item('Exposure uncertain',a.uncertain)+
      item('Finished / new ride',a.finished+' / '+a.replay)+
      item('Yes range',a.bounds.map(percent).join(' – '))+'</dl>';
    html+='<p>These ranges combine missing answers and sampling uncertainty. The comparison uses a 76.9% relative yes rate, the gross revenue threshold if stated interest translated equally into orders. Neither price has verified sales here.</p>';
  }
  by('stats').innerHTML=html;
  by('review').textContent=data.stop?'Safety stop overrides these counts.':s.unavailable?'Comparison on hold. Export is still available.':
    !s.complete?'Partial observations only. Keep all assignments and finish the planned sample.':
    s.comparison?{short:'Fewer than 100 definite replies in one or both groups. Hold. Do not replace participants.',
      unclear:'No clear signal across the price ranges. Hold both price decisions.',
      higher:'Prioritize a separate paid test of $12.99 if recruitment was comparable. Intent alone cannot justify a price.',
      lower:'Prioritize a separate paid test of $9.99 if recruitment was comparable. Intent alone cannot justify a price.'}[s.comparison.result]:
    s.unknown||s.out.join||s.out.none?'Review missing observations and access failures before interpreting these counts. No replacements.':
    s.follow?'Check first joins and later connection problems separately. Two self-reports cannot verify a ride or predict a second sale.':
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
    (week(data)?'<label id="invitation">How did they first get into the group?<select id="access">'+options(accessTypes,[],'Unknown')+'</select></label>':'')+
    '<label id="location" hidden>Where did progress end?<select id="place">'+options(places)+'</select></label>'+
    '<label id="second" hidden>Next five minutes · no suggestions'+(duo?' · both must board':'')+
    '<select id="again">'+options(replayChoices(data),duo?[]:['one'])+'</select>'+
    (data.version===pilotVersion?'<small>Outside hint before choosing? Mark “Person prompted or helped”. For L / R3, verify the return to Tokyo, then boarding on that attempt. If you lose sight of it, choose “L / R3 · boarding unknown”.</small>':
      data.version===boardingPilot?'<small>Count the first ticket boarded. Any outside hint first? Choose “Person prompted or helped”. For L / R3, verify the return to Tokyo. “Restart only” requires no boarding in five minutes. Leave unclear cases unknown.</small>':
      soloOffer(data)?'<small>For an accepted L / R3 replay offer, choose “Prompted or suggested”.</small>':'')+'</label>'+
    (data.version===pilotVersion?'<div id="repeat" hidden><h3>Repeat 02 · optional observation</h3>'+
      '<p>Only with prior permission, watch for up to 20 minutes from restart. Otherwise leave both unknown. Keep first-trip marks unchanged. Look for the fresh 02 receipt at Hibiya.</p>'+
      '<div class="walk"><label>Repeat outcome<select id="repeatEnd">'+options(repeatEnds,[],'Unknown')+'</select></label>'+
      '<label>Help since restart<select id="repeatAid">'+options(repeatAids,[],'Unknown')+'</select></label></div>'+
      '<p>Select “None throughout” only after watching the entire attempt. If several aids appeared, record the first. A gap means unknown unless you saw help.</p></div>':'')+
    (data.mode==='solo'?'<label id="secondLayout" hidden>HUD just after boarding again · observe without asking<select id="secondHud">'+options(layouts,[],'Unknown')+'</select></label>':'')+
    '<label class="check"><input id="verified" type="checkbox">I checked all events through the endpoint. Unticked issues mean no observed issue. I kept unclear rider observations unknown and recorded any interruptions or missing replay opportunities.</label>'+
    '<button id="lock" class="primary" disabled>Lock observation</button>';
}
function followup(r){
  if(soloOffer(data))return '<h2>Observation locked</h2>'+
    (r.shown?'<p>The offer has already opened. '+(r.prices[0]?'Response recorded.':'No response recorded.')+'</p>':
      '<p>Ask permission without mentioning any amount. Show the rider only the private card. Close without showing if they decline or have left.</p>'+
      '<label class="check"><input id="priceConsent" type="checkbox">The rider agrees to see one hypothetical price and share an optional answer.</label>'+
      '<button id="reveal" class="primary" disabled>Open private card once</button>')+
    '<nav class="rule"><button id="close">Close session</button></nav>';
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
  if(week(data))by('invitation').hidden=didNotStart(by('out').value);
  by('place').parentNode.hidden=!needPlace(by('out').value);
  by('second').hidden=by('out').value!=='finish';
  if(data.mode==='solo')by('secondLayout').hidden=by('second').hidden||!spontaneous(by('again').value);
  if(data.version===pilotVersion){
    by('repeat').hidden=by('second').hidden||by('again').value!=='signs';
    const aid=by('repeatAid'),unknown=!by('repeatEnd').value;
    aid.querySelector('[value="none"]').disabled=unknown;
    if(unknown&&aid.value==='none')aid.value='';
  }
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
  if(data.version===pilotVersion)by('repeatEnd').onchange=refresh;
  if(data.mode==='solo')for(const id of ['out','again'])by(id).onchange=()=>{
    by('secondHud').value='';
    if(data.version===pilotVersion)by('repeatEnd').value=by('repeatAid').value='';
    refresh();
  };
  by('lock').onclick=()=>{
    if(!confirm('Lock all observed behavior for this assignment? This cannot be edited later.'))return;
    try{
      update('lock',{verified:by('verified').checked,out:by('out').value,place:by('location').hidden?null:by('place').value,
        access:week(data)&&!by('invitation').hidden?by('access').value||null:null,
        ...(data.version===pilotVersion&&!by('repeat').hidden?
          {repeatEnd:by('repeatEnd').value||null,repeatAid:by('repeatAid').value||null}:{}),
        secondHud:data.mode==='solo'&&!by('secondLayout').hidden?by('secondHud').value||null:null,
        again:by('second').hidden?null:by('again').value});
      draw();
    }catch(e){message(e.message,true);}
  };
}
function laterCard(r){
  return '<small>Day seven · '+outcomes[r.out]+'</small><h2>Did they ride again?</h2>'+
    (r.later.every(Boolean)?'<p>Both entries locked. Export the latest file.</p>':
    '<p>Export now. Reopen this pair after seven days. Ask each rider separately 168–192 hours after the assigned start, with permission. No earlier reminders.</p>'+
    '<p class="callout">“From 24 hours after our appointment until the end of the first week, did you choose to board a train in this game again? Was your original friend on the same train?”</p>'+
    '<p>Exclude the first session and scheduled tests. Count a shared ride even after retries. If none, record a failed join before a solo ride. Keep this screen private.</p>')+
    r.later.map((reply,i)=>'<details name="return"><summary>Rider '+(i?'B':'A')+' · '+(reply?'Locked':'Awaiting follow-up')+'</summary>'+
      (reply?'<p>Recorded. Do not ask twice.</p>':
      '<label>Private outcome<select id="later'+i+'">'+options(weekAnswers)+'</select></label>'+
      '<label class="check" hidden><input type="checkbox" id="window'+i+'"><span></span></label>'+
      '<button id="record'+i+'" class="primary" disabled>Lock outcome</button>')+'</details>').join('');
}
function bindLater(r){
  r.later.forEach((v,i)=>{
    if(v)return;
    const field=by('later'+i),verify=by('window'+i),record=by('record'+i);
    field.onchange=()=>{
      verify.checked=false;
      verify.parentNode.hidden=!field.value||field.value==='decline';
      verify.nextElementSibling.textContent=field.value==='missing'?'The 192-hour window has ended.':
        'I have permission. The rider answered privately within the 168–192 hour window.';
      record.disabled=field.value!=='decline';
    };
    verify.onchange=()=>record.disabled=!verify.checked;
    record.onclick=()=>{
      if(!confirm('Lock the outcome for rider '+(i?'B':'A')+'? This cannot be edited.'))return;
      update('later',i,{answer:field.value,...(field.value==='missing'?{expired:verify.checked}:
        {privateConsent:verify.checked,inWindow:verify.checked})});
      draw();message('Recorded. Export the updated worksheet before leaving.');
    };
  });
}
function bindPrivate(r){
  if(soloOffer(data)){
    by('close').onclick=()=>{
      if(confirm('Close this assignment? The rider cannot answer later.')){update('close');draw();}
    };
    if(r.shown)return;
    by('priceConsent').onchange=()=>by('reveal').disabled=!by('priceConsent').checked;
    by('reveal').onclick=()=>{
      update('reveal',by('priceConsent').checked);
      const card=by('card'),title=by('cardTitle');
      const conceal=()=>{
        title.textContent='Thank you. Please return the screen to the observer.';
        by('question').textContent='';by('choices').replaceChildren();
        by('description').hidden=true;by('handBack').hidden=false;
        title.focus();
      };
      title.textContent='The full game · One purchase';
      by('question').textContent='Would you buy the complete game as described for a one-time price of US$'+r.offer+'?';
      by('description').hidden=false;by('handBack').hidden=true;
      for(const [value,label] of Object.entries(answers)){
        const button=document.createElement('button');
        button.textContent=label;
        button.onclick=()=>{update('answer',0,{consent:true,answer:value});conceal();};
        by('choices').append(button);
      }
      card.oncancel=e=>{e.preventDefault();conceal();};
      by('handBack').onclick=()=>{card.close();draw();};
      card.showModal();
    };
    return;
  }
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
  by('tag').textContent=soloOffer(data)?'Solo price study':week(data)?'Seven-day return':pair(data)?'Private pairs':'Solo pilot';
  by('permissions').textContent=(pair(data)?'Both new riders independently consent':'This new rider consents')+
    ' to private observation and the deletion policy. This is a first attempt.'+
    (soloOffer(data)?' They consent to random assignment before play and retention of the anonymous price slot after withdrawal.':
      week(data)?' Separate devices and home networks. I asked each person separately about voluntary follow-up.':'');
  by('pick').hidden=!r;
  by('pick').innerHTML=data.rows.map((row,i)=>'<option value="'+i+'">'+(pair(data)?'Pair ':'Rider ')+(i+1)+' · '+
    (row.phase==='closed'&&week(data)?row.later.filter(Boolean).length+'/2 follow-ups':row.phase)+'</option>').join('');
  by('pick').value=String(index);
  by('enroll').hidden=data.stop||!by('scoring').hidden||data.rows.some(pending)||data.rows.length===target(data);
  by('assign').disabled=true;by('consent').checked=false;
  by('withdraw').hidden=!r||r.phase==='withdrawn';
  if(!data.stop&&needsRecovery(r)){
    by('entry').innerHTML='<h2>Interrupted session</h2><p>The backup may predate the price card. If the rider might have seen it, close without asking again. The slot stays in the study with exposure unknown.</p>'+
      '<nav class="rule"><button class="primary" id="uncertain">Close · exposure uncertain</button>'+
      '<button id="resume">Verified never shown · resume</button></nav>';
    by('resume').onclick=()=>{update('recover',true);draw();};
    by('uncertain').onclick=()=>{update('recover',false);draw();message('Closed without a second offer. Export a new backup.');};
    return;
  }
  by('entry').innerHTML=!r?'<p>No one has been assigned.</p>':r.phase==='withdrawn'?'<p>Observations erased. This assignment remains unknown.</p>':
    data.stop?'<p>Withdrawals remain available.</p>':r.phase==='closed'?week(data)?laterCard(r):'<p>Locked · '+outcomes[r.out]+'. Export a new backup.</p>':
    r.phase==='live'?live(r):followup(r);
  if(!data.stop&&r?.phase==='live')bindLive();
  if(!data.stop&&week(data)&&r?.phase==='closed')bindLater(r);
  if(!data.stop&&r?.phase==='private')bindPrivate(r);
}
function setup(){
  by('scoring').hidden=by('mode').value!=='offer'||!!scorer();
  by('scope').textContent=by('mode').value==='solo'?'Five new riders. One assigned journey, then five minutes of free choice. Ask permission in advance for up to 20 more minutes of optional observation without naming the replay.':
    by('mode').value==='week'?'Twenty new pairs on different home networks. Keep the same private Playtest available for seven days. Each friend may report a later ride privately. No price question.':
    by('mode').value==='offer'?'New English-language offline demo study. Randomly assign 120 riders per price before play. Offer one optional question after play. No sales. Results appear after 240 assignments close. Keep backups private.':
    'Forty first-time passengers. Use twenty independent pairs in the authorized private sample. Both must finish for one pair success.';
  by('plan').disabled=!by('ready').checked||!by('scoring').hidden;
}
by('scoring').textContent=scoringWarning;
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
  if(!confirm('Erase all observations and replies for this assignment? Keep its anonymous '+(soloOffer(data)?'price ':'')+'slot and delete superseded files.'))return;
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
    requireThat(f.size<=fileLimit);
    const incoming=load(await f.text(),data);
    if(!confirm('Replace this tab with the latest '+incoming.mode+' file containing '+incoming.rows.length+' assignments?'))return;
    data=incoming;index=Math.max(0,data.rows.length-1);draw();
    message(needsRecovery(current())&&!data.stop?'Restored. Check prior exposure before continuing.':
      'Restored. Unlocked endpoint selections must be confirmed again.');
  }catch(err){message(err.name==='Error'?err.message:'Cannot read this file.',true);}
};
by('clear').onclick=()=>{
  if(confirm('Clear all observations from this tab? Downloads remain on disk. Never resume a stopped study.')){
    data=null;draw();message('Tab cleared.');
  }
};
draw();
})();
