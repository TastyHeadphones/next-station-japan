'use strict';
// Independent pair assignments. These are hypothetical reminder responses,
// never orders, payment records, contact details or permission to send mail.
(function (root) {
  const limit=120, answers=['yes','no','missing'];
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
    fields(state,['version','pairs']);
    const rows=state.pairs;
    check(state.version===1 && Array.isArray(rows) && rows.length<=limit &&
      Reflect.ownKeys(rows).length===rows.length+1);
    for(let i=0;i<rows.length;i++){
      check(Object.prototype.hasOwnProperty.call(rows,i));
      const row=rows[i];
      fields(row,['arm','a','b']);
      check(['low','high'].includes(row.arm));
      for(const v of [row.a,row.b])check(v==='pending'||answers.includes(v));
      check(i===rows.length-1 || !pending(row),'Only the last pair may be incomplete.');
    }
    return state;
  }
  // Never share mutable rows with an imported worksheet or a previous state.
  function snapshot(rows){
    const pairs=rows.map(({arm,a,b})=>Object.freeze({arm,a,b}));
    return Object.freeze({version:1,pairs:Object.freeze(pairs)});
  }
  function blank(){return snapshot([]);}
  function assign(state,rand=Math.random){
    const rows=validate(state).pairs;
    check(rows.length<limit,'All 120 pairs have been assigned.');
    check(!rows.length || !pending(rows[rows.length-1]),'Finish the current pair first.');
    const draw=rand();
    check(Number.isFinite(draw) && draw>=0 && draw<1,'Invalid random draw.');
    return snapshot([...rows,{arm:draw<.5?'low':'high',a:'pending',b:'pending'}]);
  }
  function update(state,index,replace){
    const rows=validate(state).pairs.slice();
    check(Number.isInteger(index) && index>=0 && index<rows.length,'Unknown pair.');
    rows[index]=replace(rows[index]);
    return snapshot(rows);
  }
  function answer(state,index,side,value){
    check(['a','b'].includes(side) && answers.includes(value),'Invalid answer.');
    return update(state,index,row=>{
      check(row[side]==='pending','This answer is final.');
      return {...row,[side]:value};
    });
  }
  function withdraw(state,index){
    return update(state,index,row=>({arm:row.arm,a:'missing',b:'missing'}));
  }
  function summary(){
    return {total:0,joint:0,onlyA:0,onlyB:0,neither:0,missing:0,pending:0,
      rate:null,lower:null,upper:null};
  }
  function summarize(state){
    const result={low:summary(),high:summary()};
    for(const row of validate(state).pairs){
      const group=result[row.arm];
      group.total++;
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
