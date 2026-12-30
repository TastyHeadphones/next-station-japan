'use strict'
const fields=['start','end','treated','t0','t1','control','c0','c1','cash','keep']
const demonstration=[1200,4200,40000,2000,7000,20000,1000,1500,1000,80]
const unitMargin=price=>price*.8*.85*.92*.92*.7-.4*.92

function organic(start,end){
  return [start,end].every(n=>Number.isSafeInteger(n)&&n>=0&&n<=1e8)?end-start:null
}
function assess({treated,t0,t1,control,c0,c1,cash,keep,valid}){
  const groups=[[treated,t0,t1],[control,c0,c1]]
  if(groups.flat().some(n=>!Number.isSafeInteger(n)||n<0||n>1e8)||
     ![cash,keep].every(n=>Number.isFinite(n)&&n>=0&&Math.abs(Math.round(n*100)-n*100)<1e-6)||
     cash>1e7||keep>100)
    return {error:'Enter both group sizes and balances, cost and launch retention. Unknown values stay blank.'}
  if(groups.some(([size,open,close])=>size<1||open>size||close>size))
    return {error:'Each assigned group needs at least one person. Balances cannot exceed group size.'}
  if(valid!==true)return {error:'The effect is unknown without comparable groups. Total wishlist growth alone cannot establish lift.'}
  const net=t1-t0
  // Cross multiplication avoids rounding a marginal miss up to the cost limit.
  const denominator=BigInt(control)
  const natural=BigInt(c1-c0)*BigInt(treated)
  const delta=BigInt(net)*denominator-natural
  const scaled=Number(natural)/control
  const lift=Number(delta)/control
  const credited=Math.max(0,Math.min(net,lift))
  const kept=credited*keep/100
  const cost=delta>0n?cash/lift:null
  const within=delta>0n&&BigInt(Math.round(cash*100))*denominator<=25n*delta
  const cases=[]
  for(const price of [9.99,12.99]){
    for(const rate of [7.5,15]){
      const value=kept*rate/100*unitMargin(price)-cash
      cases.push({price,rate,value})
    }
  }
  let decision
  if(delta<=0n)decision='No positive lift. The model credits no new demand.'
  else if(!credited)decision='The comparison suggests avoided losses only. The campaign group added no net wishlists.'
  else if(cash>1000)decision='The trial exceeded the proposed $1,000 limit.'
  else if(!within)decision='The estimated cost per extra wishlist exceeds the proposed $0.25 ceiling.'
  else if(!kept)decision='The scenario retains no additional wishlists at launch.'
  else if(cases.some(c=>c.value<=0))decision='The estimated cost is within the proposed ceiling, but at least one scenario fails to recover campaign costs.'
  else decision='Both downside scenarios cover campaign cost in this model. Check uncertainty and repeat the comparison before considering expansion.'
  return {net,scaled,lift,credited,kept,cost,within,cases,decision}
}

if(typeof module!=='undefined')module.exports={organic,assess,unitMargin,fields,demonstration}
if(typeof document!=='undefined'){
  const by=id=>document.getElementById(id)
  const money=(n,digits=2)=>n.toLocaleString('en-US',{style:'currency',currency:'USD',minimumFractionDigits:digits,maximumFractionDigits:digits})
  const count=n=>n.toLocaleString('en-US',{maximumFractionDigits:3})
  function row(tag,first,second,label,value){
    const group=document.createElement(tag)
    const k=document.createElement(first),v=document.createElement(second)
    k.textContent=label
    v.textContent=value
    group.append(k,v)
    return group
  }
  let example=false
  function display(){
    const values={}
    for(const key of fields){
      const input=by(key)
      values[key]=input.validity.valid?input.valueAsNumber:NaN
    }
    const change=organic(values.start,values.end)
    by('net').textContent=change==null?'—':count(change)
    by('checkpoint').textContent=change==null?'Enter both balances to check the proposed 3,000 additions.':
      change>=3000?'Reached the proposed count. Purchase intent remains unknown.':'Below the proposed 3,000 additions. Revisit the demo before paying for reach.'
    const estimate=assess({...values,valid:by('valid').checked})
    by('mode').textContent=example?'Illustration only · includes any edits':fields.some(k=>by(k).value!=='')?'Your scenario · unverified':'No values entered'
    by('results').hidden=!!estimate.error
    by('metrics').replaceChildren()
    by('prices').replaceChildren()
    by('verdict').textContent=''
    by('message').textContent=estimate.error||(example?'Illustration only. ':'')+estimate.decision
    if(estimate.error)return
    const {net,lift,scaled,credited,kept,cost,cases}=estimate
    const items=[
      ['Campaign group net change',count(net)],['Expected without campaign',count(scaled)],
      ['Estimated additional net wishlists',count(lift)],['Cost per additional wishlist',cost==null?'Undefined':money(cost,4)],
      ['New net additions credited',count(credited)],['Additional launch balance',count(kept)]
    ]
    for(const [label,value] of items)by('metrics').append(row('div','dt','dd',label,value))
    for(const {price,rate,value} of cases){
      const line=row('div','span','b',money(price)+' · '+rate+'% buy',money(value))
      line.className='price'
      if(value<0)line.lastChild.className='loss'
      by('prices').append(line)
    }
    by('verdict').textContent='If promotion only changes the timing of demand, the loss is '+money(values.cash)+'. This estimate cannot establish production cost recovery.'
  }
  function fill(useExample){
    example=useExample
    fields.forEach((k,i)=>by(k).value=example?demonstration[i]:'')
    by('valid').checked=example
    display()
  }
  by('example').onclick=()=>fill(true)
  by('clear').onclick=()=>fill(false)
  document.addEventListener('input',display)
  fill(false)
}
