'use strict';
// One assignment per pair. These are hypothetical reminder responses,
// never orders, payment records, contact details or permission to send mail.
(function (root) {
  const limit=120, answers=['yes','no','missing'], experiences=['rode','joined','failed','unknown'];
  const pending=row=>row.a==='pending'||row.b==='pending';
  function check(ok,message='Invalid pair price worksheet.'){
    if(!ok)throw new Error(message);
  }
  function fields(obj,names){
    check(obj!==null && typeof obj==='object' && !Array.isArray(obj) &&
      Reflect.ownKeys(obj).length===names.length &&
      names.every(key=>Object.prototype.propertyIsEnumerable.call(obj,key)));
  }
  function validate(state){
    const blocked=state?.version===3;
    fields(state,blocked?['version','pairs','blocks']:['version','pairs']);
    const rows=state.pairs;
    const legacy=state.version===1;
    check((legacy||state.version===2||blocked) && Array.isArray(rows) && rows.length<=limit &&
      Reflect.ownKeys(rows).length===rows.length+1);
    for(let i=0;i<rows.length;i++){
      check(Object.prototype.hasOwnProperty.call(rows,i));
      const row=rows[i];
      fields(row,legacy?['arm','a','b']:['arm','a','b','experience']);
      if(!legacy)check(experiences.includes(row.experience)||
        (blocked && row.experience==='withdrawn' && row.a==='missing' && row.b==='missing'));
      check(['low','high'].includes(row.arm));
      for(const v of [row.a,row.b])check(v==='pending'||answers.includes(v));
      check(i===rows.length-1 || !pending(row),'Only the last pair may be incomplete.');
    }
    // No retrospective coding after a price was shown. Unrecorded
    // experience stays unknown, including assignments in older backups.
    if(blocked){
      const {blocks}=state;
      fields(blocks,['from','rode','other']);
      const last=rows.findLastIndex(row=>row.experience==='withdrawn');
      check(Number.isInteger(blocks.from) && blocks.from<=rows.length &&
        (last<0?blocks.from===0:blocks.from>last));
      for(const key of ['rode','other']){
        const bag=blocks[key];
        fields(bag,['low','high']);
        check([bag.low,bag.high].every(n=>Number.isInteger(n)&&n>=0&&n<=3)&&bag.low+bag.high<6);
        const assigned=rows.slice(blocks.from).filter(row=>stratum(row.experience)===key);
        const low=assigned.filter(row=>row.arm==='low').length;
        const half=low+bag.low;
        check(half===assigned.length-low+bag.high && (assigned.length?half>=2:half===0));
      }
    }
    return snapshot(rows,state.blocks);
  }
  const stratum=experience=>experience==='rode'?'rode':'other';
  const fresh=from=>({from,rode:{low:0,high:0},other:{low:0,high:0}});
  // Never share mutable rows with an imported worksheet or a previous state.
  function snapshot(rows,blocks){
    const pairs=rows.map(({arm,a,b,experience='unknown'})=>Object.freeze({arm,a,b,experience}));
    const ledger={version:blocks?3:2,pairs:Object.freeze(pairs)};
    if(blocks)ledger.blocks=Object.freeze({from:blocks.from,rode:Object.freeze({...blocks.rode}),
      other:Object.freeze({...blocks.other})});
    return Object.freeze(ledger);
  }
  function blank(){return snapshot([],fresh(0));}
  function assign(state,rand=Math.random,experience='unknown'){
    const {pairs:rows,blocks}=validate(state);
    check(experiences.includes(experience),'Record the session outcome before drawing a price.');
    check(rows.length<limit,'All 120 pairs have been assigned.');
    check(!rows.length || !pending(rows[rows.length-1]),'Finish the current pair first.');
    function draw(){
      const r=rand();
      check(Number.isFinite(r) && r>=0 && r<1,'Invalid random draw.');
      return r;
    }
    // Sample without replacement only after consent and observation.
    // Never generate a future price list. Older pilots keep 50/50 draws.
    const key=stratum(experience);
    let {low,high}=blocks?blocks[key]:{low:1,high:1};
    if(!low&&!high)low=high=draw()<.5?2:3;
    const arm=draw()<low/(low+high)?'low':'high';
    const remaining={low,high};
    remaining[arm]--;
    return snapshot([...rows,{arm,a:'pending',b:'pending',experience}],
      blocks&&{...blocks,[key]:remaining});
  }
  function update(state,index,replace,erase=false){
    const {pairs,blocks}=validate(state);
    const rows=pairs.slice();
    check(Number.isInteger(index) && index>=0 && index<rows.length,'Unknown pair.');
    const reset=erase&&blocks&&rows[index].experience!=='withdrawn';
    rows[index]=replace(rows[index],blocks);
    // Keeping either unfinished block can reveal a withdrawn observation.
    return snapshot(rows,reset?fresh(rows.length):blocks);
  }
  function answer(state,index,side,value){
    check(['a','b'].includes(side) && answers.includes(value),'Invalid answer.');
    return update(state,index,row=>{
      check(row[side]==='pending','This answer is final.');
      return {...row,[side]:value};
    });
  }
  function withdraw(state,index){
    return update(state,index,(row,blocks)=>({arm:row.arm,a:'missing',b:'missing',
      experience:blocks?'withdrawn':'unknown'}),true);
  }
  function summary(){
    return {total:0,joint:0,onlyA:0,onlyB:0,neither:0,missing:0,pending:0,
      rate:null,lower:null,upper:null,riders:0,yes:0,individualRate:null,
      sessions:{rode:0,joined:0,failed:0,unknown:0,rodeJoint:0}};
  }
  function summarize(state){
    const result={low:summary(),high:summary()};
    for(const row of validate(state).pairs){
      const group=result[row.arm];
      group.total++;
      group.riders+=2;
      group.yes+=Number(row.a==='yes')+Number(row.b==='yes');
      group.sessions[row.experience==='withdrawn'?'unknown':row.experience]++;
      if(row.experience==='rode' && row.a==='yes' && row.b==='yes')group.sessions.rodeJoint++;
      if(pending(row))group.pending++;
      else if(row.a==='missing'||row.b==='missing')group.missing++;
      else if(row.a==='yes' && row.b==='yes')group.joint++;
      else if(row.a==='yes')group.onlyA++;
      else if(row.b==='yes')group.onlyB++;
      else group.neither++;
    }
    // Wilson 95% for joint opt-in per assigned pair, including nonresponses.
    for(const group of Object.values(result)){
      const n=group.total;
      if(!n)continue;
      group.individualRate=group.yes/group.riders;
      const p=group.rate=group.joint/n, z=1.959963984540054;
      const center=group.joint+z*z/2, radius=z*Math.sqrt(n*p*(1-p)+z*z/4);
      group.lower=p===0?0:(center-radius)/(n+z*z);
      group.upper=p===1?1:(center+radius)/(n+z*z);
    }
    return result;
  }
  const model=Object.freeze({blank,assign,answer,withdraw,validate,summarize});
  if(typeof module==='object' && module.exports)module.exports=model;
  if(root)root.PairPrice=model;
})(typeof window==='object'?window:null);
