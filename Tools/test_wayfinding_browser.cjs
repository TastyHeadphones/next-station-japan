'use strict';
async function exercise(){
  const by=id=>document.getElementById(id),ok=(v,label)=>{if(!v)throw Error(label);};
  const metric=label=>Array.from(by('stats').querySelectorAll('dt')).find(el=>el.textContent===label)?.nextElementSibling.textContent;
  const click=id=>{ok(by(id)&&!by(id).disabled,'Unavailable '+id);by(id).click();};
  const set=(id,v)=>{by(id).value=v;by(id).dispatchEvent(new Event(id.startsWith('time')?'input':'change',{bubbles:true}));};
  const fit=()=>{
    ok(document.documentElement.scrollWidth<=innerWidth+1,'Page overflow');
    for(const el of document.querySelectorAll('article,aside,select,.tiles,.walk,.clock,button'))
      if(el.clientWidth)ok(el.scrollWidth<=el.clientWidth+1,'Overflow in '+(el.id||el.tagName));
  };
  let saved;
  URL.createObjectURL=blob=>{saved=blob;return 'blob:null/';};
  HTMLAnchorElement.prototype.click=()=>{};
  const save=async()=>{click('save');return saved.text();};
  async function load(text){
    const dt=new DataTransfer();dt.items.add(new File([text],'unused.json'));
    by('file').files=dt.files;await by('file').onchange({target:by('file')});
  }
  const assign=()=>{ok(by('assign').disabled,'Consent required');click('consent');click('assign');};
  const finish=()=>{set('out','finish');ok(by('lock').disabled,'No automatic replay');set('again','other');click('verified');click('lock');};
  window.confirm=()=>true;
  fit();ok(by('plan').disabled&&by('save').disabled,'No study');
  click('ready');click('plan');
  ok(JSON.parse(await saved.text()).rows.length===0,'No sample observations');
  assign();fit();
  ok(!by('split')&&!by('answer0')&&!by('deadline1')&&!by('hud1')&&!by('contact')&&!by('departure'),'Solo observation');
  click('walkPause');ok(!by('deadline0').value&&!by('hud0').value,'Pause leaves both unknown');
  set('deadline0','limit');set('deadline0','');
  const v1=JSON.parse(await save());
  ok(by('again').querySelector('option[value="signs"]'),'New pilot offers signs observation');
  v1.version='nsj-wayfinding/1';delete v1.rows[0].deadline;delete v1.rows[0].hud;delete v1.rows[0].secondHud;
  click('clear');await load(JSON.stringify(v1));
  ok(!by('again').querySelector('option[value="signs"]')&&by('stats').innerText.includes('Earlier pilot'),
    'Older pilots cannot silently change the replay definition');
  ok(by('walkPause').getAttribute('aria-pressed')==='true'&&!by('deadline0').value&&!by('hud0').value,
    'Legacy mark retained with unknown walk observations');
  click('first');click('first');click('start0');
  ok(by('save').disabled&&by('restore').disabled,'Live clock blocks stale exports');
  click('board0');ok(by('time0').value!=='','Timer retained');
  set('time0',1201);ok(by('save').disabled,'No late boards');set('time0',44);
  click('wrong');set('out','finish');set('again','same');
  ok(!by('secondLayout').hidden&&!by('secondHud').value,'Start with unknown second display');
  set('secondHud','compact');set('again','prompt');
  ok(by('secondLayout').hidden&&!by('secondHud').value,'Changing the observation clears the display');
  set('again','other');set('secondHud','hidden');fit();click('verified');click('lock');
  ok(metric('New ticket with HUD hidden')==='1 / 1','Observed a new boarding with display hidden');
  ok(by('stats').innerText.includes('44 s'),'Observed wait');
  ok(metric('Walk observations')==='0 / 1'&&metric('Raised a walking deadline')==='—'&&
    metric('Unknown or unobserved')==='1','Missing observations cannot imply zero concerns');
  for(let j=1;j<5;j++){assign();finish();}
  ok(metric('Second HUD unknown')==='4'&&metric('New ticket with HUD hidden')==='1 / 5','Unknown is separate');
  ok(by('enroll').hidden&&by('stats').innerText.includes('4 / 5'),'Five solo assignments');
  const solo=await save();fit();
  click('clear');window.confirm=()=>false;await load(solo);ok(by('study').hidden,'Declined import');
  window.confirm=()=>true;await load(solo);ok(await save()===solo,'Round-trip');
  click('clear');click('ready');click('plan');
  for(const choice of ['signs','tried','prompt']){
    assign();set('out','finish');set('again','same');set('secondHud','hidden');
    set('again',choice);fit();
    ok(by('secondLayout').hidden&&!by('secondHud').value,'No spontaneous HUD count for '+choice);
    if(choice==='signs'){
      ok(!by('repeat').hidden&&!by('repeatEnd').value&&!by('repeatAid').value,'Both observations begin unknown');
      set('repeatEnd','finish');set('repeatAid','none');set('repeatEnd','');
      ok(!by('repeatAid').value,'Losing the end clears a claim of no help throughout');
      set('repeatEnd','finish');set('repeatAid','arrows');set('again','prompt');
      ok(by('repeat').hidden&&!by('repeatEnd').value&&!by('repeatAid').value,'Changing the choice clears both');
      set('again','signs');set('repeatEnd','finish');set('repeatAid','none');fit();
    }else ok(by('repeat').hidden,'No completion question without boarding');
    click('verified');click('lock');
  }
  ok(metric('L / R3 · boarded 02')==='1 / 3'&&metric('L / R3 · restart only')==='1'&&
    metric('Person prompted or helped')==='1'&&metric('Second HUD unknown')==='0'&&
    metric('New route unprompted')==='0 / 3','Prompted choices excluded from voluntary replay');
  const challenge=await save();click('clear');await load(challenge);
  ok(await save()===challenge,'New pilot round-trip');
  ok(metric('L / R3 · restarted 02')==='2 / 3'&&metric('Sign-led finish')==='1 / 3'&&
    metric('Sign-led among boarders')==='1 / 1','Different denominators for sign-led finishes');
  assign();set('out','finish');set('again','signs');set('repeatEnd','finish');set('repeatAid','arrows');
  click('verified');click('lock');
  assign();set('out','finish');set('again','boardUnknown');click('verified');click('lock');fit();
  ok(metric('Sign-led finish')==='1 / 5'&&metric('Sign-led among boarders')==='1 / 2'&&
    metric('Finished with help')==='1'&&metric('L / R3 · boarding unknown')==='1','No upgrade for help or a missed boarding');
  by('stats').querySelector('details summary').click();fit();
  ok(metric('Arrows restored')==='1'&&metric('None throughout')==='1','First aid breakdown includes only confirmed boarders');
  set('pick','0');click('withdraw');fit();
  ok(metric('L / R3 · boarded 02')==='1 / 5'&&metric('Sign-led finish')==='0 / 5','Erase the replay and retain the denominator');
  const old=JSON.parse(challenge);old.version='nsj-wayfinding/5';
  delete old.rows[0].repeatEnd;delete old.rows[0].repeatAid;
  click('clear');await load(JSON.stringify(old));assign();set('out','finish');set('again','signs');
  ok(!by('repeat')&&!metric('Sign-led finish')&&by('stats').innerText.includes('Earlier pilot'),'No backfilled results for old pilots');
  click('clear');set('mode','pair');click('ready');click('plan');
  assign();click('start0');click('start1');click('cancel0');click('board1');
  ok(!by('secondLayout'),'No second display question for pairs');
  ok(!by('time0').value&&by('time1').value!==''&&!by('save').disabled,'Independent platform timers');
  set('time0',35);set('time1',51);click('early');click('help');fit();
  ok(!by('deadline0').value&&!by('deadline1').value,'Help and elapsed time do not imply a deadline');
  set('deadline0','clock');set('hud0','compact');set('deadline1','none');set('hud1','full');
  click('split');
  const v2=JSON.parse(await save());
  v2.version='nsj-wayfinding/2';delete v2.rows[0].contact;delete v2.rows[0].departure;
  click('clear');await load(JSON.stringify(v2));
  ok(!by('contact').value&&!by('departure').value&&by('split').getAttribute('aria-pressed')==='true',
    'Earlier split cannot identify the platform or what was voiced');
  set('contact','waiting');set('departure','opposite');
  const live=await save();click('clear');await load(live);
  ok(by('deadline0').value==='clock'&&by('deadline1').value==='none'&&by('hud0').value==='compact'&&
    by('hud1').value==='full'&&by('contact').value==='waiting'&&by('departure').value==='opposite',
    'Each observer selection restored');fit();
  ok(!by('question0')&&!document.body.innerText.includes('12.99'),'No price during observation');
  finish();ok(by('question0').hidden&&!by('answer0').value,'No price without permission');
  by('question0').closest('details').open=true;click('allow0');set('answer0','yes');fit();
  click('allow0');ok(by('question0').hidden&&!by('answer0').value,'Removed price consent');
  click('allow0');set('answer0','yes');
  by('question1').closest('details').open=true;click('allow1');set('answer1','yes');click('close');
  ok(metric('Walk observations')==='2 / 2'&&metric('Raised a walking deadline')==='1'&&
    metric('Linked to a timer')==='1'&&metric('No sign observed')==='1'&&by('stats').innerText.includes('Compact 1 · Full 1'),
    'Distinct rider observations in totals');
  ok(metric('Voiced concern at C')==='1 / 1'&&metric('Split at C')==='1 / 1'&&
    metric('Friends departed apart')==='1'&&metric('Boarded wrong train at C')==='1'&&
    metric('On opposite trains')==='1'&&metric('Departure unknown')==='0','One split and wrong boarding per pair');
  const earlier=await save();click('withdraw');await load(earlier);
  ok(by('message').className==='error','Reject stale export');
  const gone=await save();
  ok(!gone.includes('prices')&&!gone.includes('early')&&!gone.includes('seconds')&&
    !gone.includes('deadline')&&!gone.includes('hud')&&!gone.includes('contact')&&!gone.includes('departure'),'Erase both');
  for(let j=1;j<20;j++){
    assign();
    if(j===3){
      ok(metric('Voiced concern at C')==='—'&&metric('Split at C')==='—','No observations are not zero concerns');
      set('contact','lost');set('departure','together');
    }
    if(j===4){set('contact','none');set('departure','alone');}
    if(j===2){set('out','join');click('verified');click('lock');}
    else{finish();click('close');}
  }
  ok(by('stats').innerText.includes('18 / 20')&&by('stats').innerText.includes('0 / 40'),'Keep withdrawals and missed starts');
  ok(metric('Voiced concern at C')==='1 / 20'&&metric('Split at C')==='1 / 20'&&metric('Contact unknown')==='18'&&
    metric('Departure unknown')==='18'&&metric('Error-free')==='17 / 20','Keep all pairs in both denominators');
  fit();click('stop');ok(!by('halt').hidden,'Hold overrides counts');
  const stop=await save();click('clear');await load(stop);ok(!by('halt').hidden,'Persistent hold');
  click('clear');ok(!by('entry').textContent&&!by('stats').textContent,'No retained observation');
  set('mode','week');click('ready');click('plan');assign();
  ok(!by('question0')&&!by('later0'),'No follow-up while riding');
  set('departure','together');set('access','retry');finish();fit();
  ok(metric('Joined after retry')==='1 / 1'&&metric('Also rode again together')==='0 / 1'&&
    !by('question0')&&!document.body.innerText.includes('12.99'),'No price or immediate repeat inferred');
  by('later0').closest('details').open=true;
  set('later0','together');ok(by('record0').disabled,'Independent permission');click('window0');fit();click('record0');
  ok(!by('later0')&&metric('Return outcome uncertain')==='1','No second response from first rider');
  const halfWeek=await save();click('clear');await load(halfWeek);
  ok(!by('later0')&&!by('later1').value,'Only unanswered follow-up available');
  assign();set('out','join');ok(by('invitation').hidden,'Failed invitation not successful');
  click('verified');click('lock');
  set('later0','missing');ok(by('record0').disabled,'Must verify deadline');click('window0');click('record0');
  set('later1','decline');click('record1');
  set('pick','0');set('later1','together');click('window1');click('record1');fit();
  ok(metric('Also rode again together')==='1 / 2'&&metric('Could not start together')==='1',
    'Older pair can return, connection failure stays in total');
  const repeat=await save();click('withdraw');await load(repeat);
  ok(metric('Also rode again together')==='0 / 2'&&by('message').className==='error','Withdrawn week cannot be restored');
  for(let j=2;j<20;j++){
    assign();set('departure','together');set('access','first');finish();
    for(const i of [0,1]){
      set('later'+i,'no');click('window'+i);click('record'+i);
    }
  }
  fit();
  ok(metric('Both reported no ride')==='18'&&metric('Both ruled out a return')==='18 / 18'&&
    by('stats').innerText.includes('0 to 1 of 20')&&!by('stats').innerText.includes('$12.99'),
    'Complete return range retains withdrawn pair and excludes failed join');
  click('clear');
  const wilson=studyModel.wilson;
  delete studyModel.wilson;
  set('mode','offer');click('ready');
  ok(by('plan').disabled&&!by('scoring').hidden&&by('scoring').innerText.includes('PlaytestModel'),'Missing scoring helper blocks enrolment');
  studyModel.wilson=wilson;set('mode','offer');click('ready');click('plan');assign();
  ok(!by('again').querySelector('option[value="signs"]')&&by('second').textContent.includes('Prompted or suggested'),
    'Price study keeps its own prompted category');
  const initial=JSON.parse(await save()),price=initial.rows[0].offer;
  ok(!document.body.innerText.includes(price)&&!by('reveal'),'Price concealed until lock');
  finish();ok(by('reveal').disabled&&!by('card').open,'Separate permission for card');
  click('priceConsent');click('reveal');
  ok(by('card').open&&by('card').innerText.includes(price)&&
    !by('card').innerText.includes(price==='9.99'?'12.99':'9.99'),'One offer only');
  ok(by('card').scrollWidth<=by('card').clientWidth+1,'Card width');fit();
  by('choices').children[0].click();
  ok(!by('card').innerText.includes(price)&&!by('choices').children.length,'Hide private response');
  click('handBack');ok(!by('reveal'),'No repeated exposure');click('close');fit();
  ok(!by('stats').innerText.includes(price),'No mid-study price analysis');
  const sample=JSON.parse(await save());
  ok(sample.rows[0].prices[0]==='yes'&&sample.rows[0].shown,'Answer retained');
  click('clear');await load(JSON.stringify(initial));fit();
  ok(!by('lock')&&!by('reveal')&&by('uncertain'),'Pre-play backup cannot silently repeat the question');
  await load(JSON.stringify(sample));
  ok(by('message').innerText.includes('empty tab')&&by('uncertain'),'Reject conflicting progress');
  click('uncertain');
  const held=JSON.parse(await save()).rows[0];
  ok(held.shown===null&&held.phase==='closed'&&held.out==='lost'&&held.prices[0]===null,'Interrupted outcome stays unknown');
  click('clear');await load(JSON.stringify(sample));
  assign();finish();const pending=await save();click('clear');await load(pending);
  ok(!by('reveal')&&by('resume'),'Restored private slot also checks for prior exposure');
  click('resume');ok(by('reveal').disabled&&!by('priceConsent').checked,'Resume asks for fresh permission');
  click('clear');await load(JSON.stringify(sample));
  assign();finish();click('priceConsent');click('reveal');
  by('card').dispatchEvent(new Event('cancel',{cancelable:true}));click('handBack');click('close');
  assign();finish();click('close');
  const rows=JSON.parse(await save()).rows;
  ok(rows[1].shown&&!rows[1].prices[0]&&!rows[2].shown,'Dismissed and unseen distinct');
  click('clear');
  sample.rows=Array.from({length:240},(_,i)=>({...sample.rows[0],offer:i%2?'9.99':'12.99',prices:[i%2?'yes':'no']}));
  await load(JSON.stringify(sample));fit();
  ok(metric('Yes among assigned')==='120 / 120'&&by('review').textContent.includes('$9.99'),'Endpoint only after 240');
  click('withdraw');
  ok(metric('Unseen / withdrawn')==='0 / 1','Anonymous price slot preserved');
  click('clear');
  delete studyModel.wilson;
  await load(JSON.stringify(sample));
  ok(!by('scoring').hidden&&!metric('Yes among assigned')&&by('review').innerText.includes('hold'),'No comparison with missing script');
  ok(JSON.parse(await save()).rows.length===240,'Scoring failure allows backup');
  click('withdraw');ok(JSON.parse(await save()).rows[239].phase==='withdrawn','Withdrawal remains available');
  click('clear');studyModel.wilson=wilson;
  ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Unexpected remote request');
  document.documentElement.dataset.result='passed';
  if(window!==parent)parent.postMessage('passed','*');
}
require('./offline_browser.cjs')(exercise,'Wayfinding',['PlaytestModel.js','Wayfinding.js'],'wayfinding',process.env.WAYFINDING_CAPTURE_DIR);
