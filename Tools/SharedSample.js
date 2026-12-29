'use strict';
// Each block contains two independent pairs recruited before either assignment
// is revealed. The order bit determines which pair receives shared access.
(function(){
  const version='nsj-shared-sample/1';
  const answers={pending:'Awaiting reply',yes:'Requests another trip',no:'Does not request one',
    unsure:'Unsure',skip:'Prefers not to answer',missing:'No reply by cutoff'};
  const common={unknown:'Unverified',none:'Neither started',one:'One started',wrong:'Wrong sample or exposure'};
  const access={
    solo:{...common,both:'Both started independently'},
    shared:{...common,both:'Both started together',retry:'Together after a failed join',
      failed:'Unable to join by session end',declined:'Invitation declined'}
  };
  const sizes=[8,12,16,20,24,32];
  const check=(ok,msg='Unsupported or inconsistent file. Use a Shared sample export.')=>{if(!ok)throw Error(msg);};
  const has=(dictionary,key)=>typeof key==='string'&&Object.prototype.hasOwnProperty.call(dictionary,key);
  const shape=(v,keys)=>check(v && typeof v==='object' && !Array.isArray(v) &&
    Object.keys(v).length===keys.length && keys.every(k=>has(v,k)));
  const arm=(d,i)=>d.order[Math.floor(i/2)]===i%2?'shared':'solo';
  const observed=r=>r.state==='open'||r.state==='closed';
  function validate(d){
    shape(d,['version','n','price','lift','order','rows','stop']);
    check(d.version===version && sizes.includes(d.n) && [999,1299].includes(d.price) &&
      Number.isInteger(d.lift)&&d.lift>=1&&d.lift<=100 && typeof d.stop==='boolean');
    check(Array.isArray(d.order)&&d.order.length===d.n&&d.order.every(bit=>bit===0||bit===1));
    check(Array.isArray(d.rows)&&d.rows.length%2===0&&d.rows.length<=2*d.n);
    d.rows.forEach((r,i)=>{
      if(r?.state==='withdrawn'){shape(r,['state']);return;}
      shape(r,['state','access','a','b']);
      check(observed(r)&&has(access[arm(d,i)],r.access)&&has(answers,r.a)&&has(answers,r.b));
      if(r.state==='closed')check(r.a!=='pending'&&r.b!=='pending','Record both answers or mark missing replies.');
    });
    return d;
  }
  function plan(n,price,lift,random=Math.random){
    check(sizes.includes(n)&&Number.isInteger(lift)&&lift>=1&&lift<=100,'Choose a sample size and a lift of 1 to 100 whole percentage points.');
    const order=Array.from({length:n},()=>random()<.5?0:1);
    return validate({version,n,price,lift,order,rows:[],stop:false});
  }
  function change(data,action,i,key,value){
    validate(data);
    const d={...data,rows:data.rows.slice()};
    if(action==='stop')return {...d,stop:true};
    if(action==='assign'){
      check(!d.stop && i===true && d.rows.length<2*d.n,'Confirm permission for both new pairs before assignment.');
      for(let j=0;j<2;j++)d.rows.push({state:'open',access:'unknown',a:'pending',b:'pending'});
    }else{
      check(Number.isInteger(i)&&i>=0&&i<d.rows.length);
      const r=d.rows[i];
      if(action==='withdraw')d.rows[i]={state:'withdrawn'};
      else{
        check(!d.stop && r.state==='open');
        if(action==='close'){
          check(key===true,'Confirm the seven-day follow-up window ended.');
          d.rows[i]={...r,state:'closed'};
        }else{
          check(action==='set' && ['access','a','b'].includes(key));
          d.rows[i]={...r,[key]:value};
        }
      }
    }
    return validate(d);
  }
  const delivered=r=>r.access==='both'||r.access==='retry';
  const joint=r=>r.a==='yes'&&r.b==='yes';
  function count(rows){
    const closed=rows.filter(r=>r.state==='closed');
    const total=f=>closed.filter(f).length;
    const yes=total(joint),no=total(r=>r.a==='no'||r.b==='no');
    const cases=key=>total(r=>r.access===key);
    return {n:rows.length,closed:closed.length,open:rows.filter(r=>r.state==='open').length,
      withdrawn:rows.filter(r=>r.state==='withdrawn').length,yes,no,unknown:rows.length-yes-no,
      oneNo:total(r=>(r.a==='no')!==(r.b==='no')),split:total(r=>r.a==='yes'&&r.b==='no'||r.b==='yes'&&r.a==='no'),
      delivered:total(delivered),deliveredYes:total(r=>delivered(r)&&joint(r)),
      deliveredNo:total(r=>delivered(r)&&(r.a==='no'||r.b==='no')),
      none:cases('none'),one:cases('one'),retry:cases('retry'),failed:cases('failed'),
      declined:cases('declined'),wrong:cases('wrong'),unverified:cases('unknown'),
      missing:total(r=>[r.a,r.b].includes('missing')),skipped:total(r=>[r.a,r.b].includes('skip')),
      unsure:total(r=>[r.a,r.b].includes('unsure'))};
  }
  function review(d){
    validate(d);
    const group=name=>count(d.rows.filter((_,i)=>arm(d,i)===name));
    const solo=group('solo'),shared=group('shared');
    const finished=d.rows.length===2*d.n && !solo.open && !shared.open;
    const out={solo,shared,finished};
    if(d.stop)return {...out,decision:'stop'};
    if(!finished)return {...out,decision:'pending'};
    const delta=shared.yes-solo.yes,low=delta-solo.unknown,high=delta+shared.unknown;
    // Stress non-delivery against shared access, allowing every affected
    // solo pair to be positive and every affected shared pair negative.
    const supported=shared.deliveredYes-(solo.n-solo.deliveredNo);
    // Withdrawal removes the session outcome as well as the answers.
    // Never infer verified access from an erased slot, including old backups.
    const decision=solo.wrong+shared.wrong+solo.unverified+shared.unverified+shared.failed+
      solo.withdrawn+shared.withdrawn?'access':
      100*delta<d.n*d.lift?'below':
      100*low<d.n*d.lift?'uncertain':
      100*supported<d.n*d.lift?'exposure':'repeat';
    return {...out,decision,delta,low,high,supported};
  }
  const dump=d=>JSON.stringify(validate(d),null,2)+'\n';
  function load(text,current){
    check(typeof text==='string'&&text.length<=24576);
    let d;try{d=JSON.parse(text);}catch{throw Error('Unreadable JSON. Current study unchanged.');}
    validate(d);
    if(current){
      validate(current);
      check(d.n===current.n&&d.lift===current.lift&&d.price===current.price&&
        d.order.join()===current.order.join(),'Different plan. Use a fresh tab for another study.');
      check(!current.stop||d.stop,'Cannot remove a safety stop.');
      current.rows.forEach((r,i)=>{
        const next=d.rows[i];
        check(next && (r.state==='open'||next.state==='withdrawn'||Object.keys(r).every(k=>r[k]===next[k])),
          'Cannot discard assignments, rewrite closed results or revive withdrawn answers.');
      });
    }
    return d;
  }
  const api={plan,review,change,dump,load,access,answers,arm,sizes};
  if(typeof module==='object'&&module.exports)module.exports=api;
  else showStudy(api);
})();

function showStudy(m){
  const by=id=>document.getElementById(id);
  const options=(dict,key)=>Object.entries(dict).map(([v,t])=>'<option value="'+v+'" '+(key===v?'selected':'')+'>'+t+'</option>').join('');
  const names={solo:'Solo',shared:'Shared'};
  const labels={pending:'Awaiting complete follow-up',stop:'Safety stop',access:'Hold · check access and delivery',
    below:'Hold · lift below target',uncertain:'Hold · incomplete responses',exposure:'Hold · uneven exposure',
    repeat:'Repeat with a larger sample'};
  let data=null,i=0;
  const message=(text='',error=false)=>{
    by('feedback').textContent=text;by('feedback').className=error?'error':'';
    if(error)by('feedback').scrollIntoView({block:'nearest'});
  };
  function report(){
    const s=m.review(data),n=s.solo.n;
    const points=k=>(100*k/data.n).toFixed(1)+' pp';
    by('hold').hidden=!data.stop;
    by('plan').textContent='Ticket 02 · $'+(data.price/100).toFixed(2)+' each · Target +'+data.lift+' pp';
    by('decision').textContent=labels[s.decision];
    by('progress').textContent=n+' / '+data.n+' pairs per sample assigned · '+(s.shared.open+s.solo.open)+' awaiting closure';
    const metrics={n:'Assigned',open:'Open',withdrawn:'Withdrawn',none:'Neither started',one:'One started',
      delivered:'Both received sample',retry:'Joined after failure',failed:'Unable to join',
      declined:'Invitation declined',wrong:'Wrong exposure',unverified:'Access unverified'};
    if(s.finished&&!data.stop)Object.assign(metrics,{yes:'Both requested',no:'At least one no',
      unknown:'Joint result unknown',oneNo:'Exactly one explicit no',split:'One yes and one no',
      missing:'Any missing reply',skipped:'Any prefer not to say',unsure:'Any unsure'});
    const pairOnly=['retry','failed','declined'];
    let html='<p>Each friend pair counts once. Access checks use closed observations. Rows can overlap.</p>'+
      '<table><thead><tr><th>Pairs</th><th>Solo</th><th>Shared</th></tr></thead><tbody>'+
      Object.entries(metrics).map(([k,label])=>'<tr '+(k==='yes'?'class="key"':'')+'><td>'+label+'</td><td>'+
        (pairOnly.includes(k)?'—':s.solo[k])+'</td><td>'+s.shared[k]+'</td></tr>').join('')+'</tbody></table>';
    if(!data.stop&&!s.finished)html+='<p>Results stay hidden until all pairs have been assigned and every seven-day follow-up is closed or withdrawn.</p>';
    if(!data.stop&&(s.solo.withdrawn||s.shared.withdrawn))html+='<p class="notice">Withdrawal erased the session outcome. Access cannot be verified, so this comparison stays on hold. Keep all assignments and never replace a withdrawn pair.</p>';
    if(s.delta!=null){
      const rate=g=>g.yes+' / '+n+' ('+(100*g.yes/n).toFixed(1)+'%)';
      html+='<div class="callout"><h3>Joint requests · '+points(s.delta)+'</h3><p>Solo '+rate(s.solo)+
        '<br>Shared '+rate(s.shared)+'</p><p>Missing response range<br><b>'+points(s.low)+' to '+points(s.high)+
        '</b></p><p>With uneven delivery counted against sharing<br><b>'+points(s.supported)+'</b></p></div>'+
        '<p>Count two private yeses even if the assigned session failed. At least one no rules out a joint request. All other outcomes remain unknown, including withdrawals.</p>'+
        '<p>The range tests all unknowns against or for sharing. The delivery check also gives every pair without its assigned experience the least favorable outcome for sharing.</p>'+
        '<p class="notice">Keep the current demo. These checks omit sampling uncertainty. One pair changes the result by '+points(1)+'. A request cannot prove a return or sale.</p>';
    }
    by('results').innerHTML=html;
  }
  function draw(){
    by('setup').hidden=!!data;by('study').hidden=!data;
    by('save').disabled=by('clear').disabled=!data;
    if(!data)return;
    report();
    by('consent').checked=false;by('assign').disabled=true;
    by('assignment').hidden=data.stop||data.rows.length===data.n*2;
    by('stop').disabled=data.stop;
    const r=data.rows[i],form=by('form');
    by('pick').hidden=by('pickLabel').hidden=!r;
    by('pick').innerHTML=data.rows.map((v,j)=>'<option value="'+j+'">Pair '+(j+1)+' · '+names[m.arm(data,j)]+' · '+v.state+'</option>').join('');
    by('pick').value=String(i);
    if(!r){form.innerHTML='';return;}
    if(r.state==='withdrawn'){form.innerHTML='<p>Answers erased. This assignment stays closed. Delete prior backups.</p>';return;}
    const group=m.arm(data,i),open=r.state==='open'&&!data.stop;
    let html='<div class="callout"><b>'+names[group]+' · Ticket 02</b><p>Tokyo → Ōtemachi → Hibiya</p><code>-nsj-otemachi-'+(group==='solo'?'solo':'pair')+'</code></div>';
    html+='<label class="line">Session outcome'+(open?'<select id="access">'+options(m.access[group],r.access)+'</select>':' · '+m.access[group][r.access])+'</label>';
    if(open)html+='<p>Prioritize a wrong sample, failed join or declined invitation over a no-start. Keep the original assignment even if players switch modes.</p>'+
      '<h3 class="rule">Private follow-up</h3><p>Ask each friend separately, even after a failed start. Use the same question 168 to 192 hours after the assigned session.</p>'+
      '<div class="callout">“Would you like to request another free journey in this game?”</div>'+
      '<label class="give"><input type="checkbox" id="day">Seven days have passed. Responses are independent and within the window. Late replies count as missing.</label>';
    for(const k of ['a','b']){
      const who='Passenger '+k.toUpperCase();
      html+='<details name="reply"><summary>'+who+'<span id="tag-'+k+'">'+(r[k]==='pending'?'Pending':'Recorded')+'</span></summary>'+
        (open?'<label>Private response<select disabled aria-label="'+who+' response" id="'+k+'">'+options(m.answers,r[k])+'</select></label>':
          '<p>'+m.answers[r[k]]+'</p>')+'</details>';
    }
    if(open)html+='<p>When the 24-hour reply window closes, record each missing reply and lock both answers. Closing cannot be undone.</p>';
    form.innerHTML=html+'<nav class="rule">'+(open?'<button class="primary" disabled id="close">Close follow-up</button>':'')+
      '<button class="danger" id="withdraw">Withdraw &amp; delete</button></nav>';
  }
  function apply(...args){
    try{
      data=m.change(data,...args);message();
      if(args[0]==='assign')i=data.rows.length-2;
      if(args[0]!=='set')draw();
    }catch(e){message(e.message,true);}
  }
  function save(){
    const link=document.createElement('a'),url=URL.createObjectURL(new Blob([m.dump(data)],{type:'application/json'}));
    link.download='shared-sample.json';link.href=url;document.body.append(link);link.click();link.remove();
    setTimeout(()=>URL.revokeObjectURL(url),2000);message('Export requested. Keep the latest private copy and check the download.');
  }
  by('size').innerHTML=m.sizes.map(n=>'<option>'+n+'</option>').join('');
  function prepare(){
    const n=Number(by('size').value);
    by('total').textContent=2*n+' pairs in total · '+4*n+' people. One pair changes a rate by '+(100/n).toFixed(1)+' percentage points.';
    by('lock').disabled=!by('agree').checked||!by('lift').validity.valid;
  }
  by('setup').oninput=prepare;
  by('lock').onclick=()=>{
    if(data||by('lock').disabled)return;
    data=m.plan(+by('size').value,+by('price').value,by('lift').valueAsNumber);
    draw();save();
  };
  by('consent').onchange=e=>by('assign').disabled=!e.target.checked;
  by('assign').onclick=()=>apply('assign',by('consent').checked);
  by('pick').onchange=e=>{i=+e.target.value;message();draw();};
  by('form').onchange=e=>{
    const {id,value}=e.target;
    if(id!=='day'){
      if(id!=='access'&&!by('day').checked)return;
      apply('set',i,id,value);
    }
    const active=by('day').checked,r=data.rows[i];
    for(const k of ['a','b']){
      by(k).disabled=!active;by('tag-'+k).textContent=r[k]==='pending'?'Pending':'Recorded';
    }
    by('close').disabled=!active||r.a==='pending'||r.b==='pending';
  };
  by('form').onclick=e=>{
    if(e.target.id==='close'&&confirm('The full response window has ended. Lock these observations?'))apply('close',i,by('day').checked);
    if(e.target.id==='withdraw'&&confirm('Permanently remove both responses and the session outcome? Delete older exports as well.')){
      apply('withdraw',i);message('Pair answers erased. Replace backups and delete superseded copies.');
    }
  };
  by('stop').onclick=()=>{
    if(confirm('Record an anonymous safety hold and stop the study? Only withdrawals remain available.')){
      apply('stop');by('hold').scrollIntoView({block:'nearest'});
    }
  };
  by('save').onclick=save;
  by('restore').onclick=()=>by('file').click();
  by('file').onchange=async e=>{
    const f=e.target.files[0];e.target.value='';if(!f)return;
    try{
      if(f.size>24576)throw Error('File too large.');
      const incoming=m.load(await f.text(),data);
      if(!confirm('Replace the whole tab with '+incoming.rows.length+' assigned pairs? Use the latest file that respects withdrawals.'))return;
      data=incoming;i=Math.max(0,data.rows.findIndex(r=>r.state==='open'));draw();message('Study restored.');
    }catch(err){message(err.name==='Error'?err.message:'Cannot read file. Current study unchanged.',true);}
  };
  by('clear').onclick=()=>{
    if(!confirm('Remove this entire study from the tab? Files stay on disk. Never resume a stopped trial.'))return;
    data=null;i=0;
    for(const id of ['form','results','pick','decision','plan','progress'])by(id).textContent='';
    by('agree').checked=false;prepare();draw();message('Tab cleared.');
  };
  prepare();draw();
}
