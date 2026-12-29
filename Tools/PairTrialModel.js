'use strict';
// One slot is one pair throughout the trial. No dates, identifiers or free text.
(function (root) {
  const version='nsj-pair-trial/0.5.0',size=8;
  const labels={invite:'Invitation succeeded',consent:'Both understood pairing',paired:'Both opted in',
    meet:'Met unaided in 120 s',tickets:'Both kept tickets',ride:'Both rode one stop',
    stop:'Marker ended for both',again:'Both wanted another trip'};
  const fields=Object.keys(labels),required=fields.filter(k=>k!=='again');
  const critical=['tickets','stop'];
  const meetings={unknown:'Not observed',first:'Unaided · 0–60 seconds',second:'Unaided · 61–120 seconds',
    late:'Unaided · over 120 seconds',help:'Needed directions or a shortcut',apart:'Did not meet'};
  const observed=['open','closed','lost'];
  const phases={empty:'Unused',assigned:'Assigned',missed:'No start',open:'Observing',closed:'Evaluated',lost:'Lost',withdrawn:'Withdrawn'};
  const own=(o,k)=>Object.prototype.hasOwnProperty.call(o,k);
  function check(condition,message='Invalid trial file. Use an unmodified 0.5.0 pair trial export.'){
    if(!condition)throw new Error(message);
  }
  function keys(o,expected){
    check(o!==null && typeof o==='object' && !Array.isArray(o) &&
      Object.keys(o).length===expected.length && expected.every(k=>own(o,k)));
  }
  function blank(){
    return {version,holds:{tickets:false,stop:false},slots:Array.from({length:size},()=>({phase:'empty'}))};
  }
  function result(row,k){
    if(!observed.includes(row.phase)||row[k]==='unknown')return 'unknown';
    if(k!=='meet')return row[k];
    return ['first','second'].includes(row[k])?'yes':'no';
  }
  function outcome(row){
    if(required.some(k=>result(row,k)==='no'))return 'failure';
    if(required.every(k=>result(row,k)==='yes'))return 'success';
    return 'unknown';
  }
  const blocked=data=>critical.some(k=>data.holds[k]);
  function validate(data){
    keys(data,['version','holds','slots']);
    check(data.version===version && Array.isArray(data.slots) && data.slots.length===size);
    keys(data.holds,critical);
    for(const k of critical)check(typeof data.holds[k]==='boolean');
    let active=0;
    for(const row of data.slots){
      check(row && typeof row.phase==='string' && own(phases,row.phase));
      if(!observed.includes(row.phase)){keys(row,['phase']);continue;}
      keys(row,['phase','permission',...fields]);
      check(row.permission===true);
      for(const k of fields){
        const v=row[k];
        check(typeof v==='string' && (k==='meet'?own(meetings,v):['yes','no','unknown'].includes(v)));
      }
      if(row.phase==='open')active++;
      if(row.phase==='closed')check(outcome(row)!=='unknown');
      for(const k of critical)if(row[k]==='no')check(data.holds[k] && row.phase!=='open');
    }
    check(active<=1 && (!blocked(data)||active===0));
    return data;
  }
  function change(data,i,action,key,value){
    validate(data);
    check(Number.isInteger(i)&&i>=0&&i<size);
    const row={...data.slots[i]},next={version,holds:{...data.holds},slots:data.slots.slice()};
    next.slots[i]=row;
    const phase=row.phase;
    if(action==='withdraw'){
      check(observed.includes(phase));
      next.slots[i]={phase:'withdrawn'};
    }else if(action==='assign'){
      check(phase==='empty'&&!blocked(data));
      row.phase='assigned';
    }else if(action==='miss'){
      check(phase==='assigned');
      row.phase='missed';
    }else if(action==='start'){
      check(phase==='assigned' && key===true && !blocked(data) && !data.slots.some(s=>s.phase==='open'),
        'Confirm permission from both people and finish any active observation first.');
      row.phase='open';row.permission=true;
      for(const k of fields)row[k]='unknown';
    }else if(action==='set'){
      check(fields.includes(key));
      const hazard=critical.includes(key)&&value==='no';
      check(phase==='open'||(hazard&&['closed','lost'].includes(phase)));
      row[key]=value;
      if(hazard){
        next.holds[key]=true;
        if(phase==='open')row.phase='closed';
        // A late report about an earlier pair also interrupts the current session.
        next.slots=next.slots.map(s=>s.phase==='open'?{...s,phase:'lost'}:s);
      }
    }else if(action==='close'||action==='lost'){
      check(phase==='open');
      if(action==='close')check(outcome(row)!=='unknown','Complete the required checks or mark the observation lost.');
      row.phase=action==='close'?'closed':'lost';
    }else check(false);
    return validate(next);
  }
  function summarize(data){
    validate(data);
    const rows=data.slots;
    const count=p=>rows.filter(p).length;
    const evaluated=count(r=>r.phase==='closed');
    const successes=count(r=>r.phase==='closed'&&outcome(r)==='success');
    const checks={};
    for(const k of fields){
      const yes=count(r=>result(r,k)==='yes'),no=count(r=>result(r,k)==='no');
      checks[k]={yes,no,unknown:size-yes-no};
    }
    return {assigned:count(r=>r.phase!=='empty'),started:count(r=>observed.includes(r.phase)||r.phase==='withdrawn'),
      evaluated,successes,failures:evaluated-successes,unknown:size-evaluated,checks,blocked:blocked(data),
      active:rows.findIndex(r=>r.phase==='open'),lost:count(r=>r.phase==='lost'),
      missed:count(r=>r.phase==='missed'),withdrawn:count(r=>r.phase==='withdrawn')};
  }
  function dump(data){return JSON.stringify(validate(data),null,2)+'\n';}
  function load(text){
    check(typeof text==='string'&&text.length<=16384);
    let data;
    try{data=JSON.parse(text);}catch{throw new Error('Unreadable JSON. Current observations are unchanged.');}
    return validate(data);
  }
  function replacement(current,incoming){
    validate(current);validate(incoming);
    for(const k of critical)check(!current.holds[k]||incoming.holds[k],'This file would erase a safety hold.');
    current.slots.forEach((r,i)=>check(r.phase!=='withdrawn'||incoming.slots[i].phase==='withdrawn',
      'This file would restore a withdrawn slot. Delete superseded exports.'));
    return incoming;
  }
  const api={size,labels,critical,fields,meetings,phases,blank,validate,change,summarize,outcome,dump,load,replacement};
  if(typeof module==='object'&&module.exports)module.exports=api;
  else root.PairTrialModel=api;
})(globalThis);
