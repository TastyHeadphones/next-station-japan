'use strict';
// Only closed vocabulary observations. A row number identifies a sheet row,
// never a person. A study holds mutually exclusive pilot and demo cohorts.
const studyModel=(()=>{
    const prices=['7.99','9.99','12.99','14.99'];
    const fields={
        cohort:['pilot','demo'],language:['ja','en','other'],minutes:null,
        transfer:['solo','helped','missed'],expectation:['passenger','driver','unknown'],
        return7:['yes','no','unanswered'],
        issue:['none','signs','lost','repeat','quality','technical','price','other','unknown'],
        price:['none',...prices],intent:['none','yes','no','unanswered'],
        start:['ticket','free','unknown'],aid:['signs','guide','both','neither','unknown'],
        second:['yes','no','unknown'],assigned:['none','unknown',...prices]
    };
    const header=['row',...Object.keys(fields)];
    const legacy=header.slice(0,10);
    const limit=10000;
    const requireValid=(ok,msg)=>{if(!ok)throw Error(msg);};
    const sameKeys=(o,keys)=>o && typeof o==='object' && !Array.isArray(o) &&
        Object.keys(o).length===keys.length && keys.every(k=>Object.hasOwn(o,k));
    const numeric=(v,max,negative=false,decimal=false)=>{
        if(typeof v!=='string'||!(/^-?(0|[1-9]\d{0,8})(\.\d{1,2})?$/.test(v)))return false;
        return (negative||!v.startsWith('-')) && (decimal||!v.includes('.')) && Math.abs(Number(v))<=max;
    };
    function validate(rows){
        requireValid(Array.isArray(rows)&&rows.length<=limit,'Use up to 10,000 observations per study.');
        const seen=new Set();
        rows.forEach((r,i)=>{
            const where='Observation '+(i+1)+' — ';
            requireValid(sameKeys(r,header),where+'check the column count and field names.');
            requireValid(numeric(r.row,999999)&&Number(r.row)>0&&!seen.has(r.row),where+'use a unique positive sheet row number.');
            seen.add(r.row);
            for(const [key,values] of Object.entries(fields)){
                requireValid(values?values.includes(r[key]):numeric(r[key],1440,false,true),where+'check '+key+'.');
            }
            requireValid((r.price==='none')===(r.intent==='none'),where+'price and intent must both be none or both provided.');
            requireValid(r.cohort==='demo'||(r.price==='none'&&r.assigned==='none'),where+'reserve offers for the demo cohort.');
            requireValid(r.price==='none'||r.assigned==='unknown'||r.price===r.assigned,where+'check the assigned and shown prices.');
        });
        return rows;
    }
    const emptyFollowup=()=>({eligible:'',observed:'',returned:''});
    const blank=()=>({version:2,rows:[],reach:{net:'',launch:'',conversion:'',other:''},
        followup:{pilot:emptyFollowup(),demo:emptyFollowup()}});
    function migrate(rows){
        requireValid(Array.isArray(rows)&&rows.every(r=>sameKeys(r,legacy)),'Check the version 1 observation fields.');
        // A shown offer does not establish the pre-session randomized assignment.
        return rows.map(r=>({...r,start:'unknown',aid:'unknown',second:'unknown',
            assigned:r.cohort==='demo'?'unknown':'none'}));
    }
    function validateStudy(s){
        if(s?.version===1){
            requireValid(sameKeys(s,['version','rows','reach']),'Unexpected version 1 study fields.');
            s={...blank(),rows:migrate(s.rows),reach:s.reach};
        }
        requireValid(sameKeys(s,Object.keys(blank()))&&s.version===2,'Expected a saved study, version 1 or 2.');
        validate(s.rows);
        requireValid(sameKeys(s.reach,Object.keys(blank().reach)),'Unexpected reach fields.');
        for(const [key,value] of Object.entries(s.reach)){
            requireValid(value==='' || numeric(value,key==='conversion'?100:99999999,key==='net',key==='conversion'),
                'Check '+key+'. Use whole counts and a conversion of 0–100%.');
        }
        requireValid(sameKeys(s.followup,fields.cohort),'Expected separate pilot and demo follow-up totals.');
        for(const key of fields.cohort){
            const totals=s.followup[key];
            requireValid(sameKeys(totals,Object.keys(emptyFollowup())),'Unexpected follow-up fields.');
            if(Object.values(totals).every(v=>v===''))continue;
            const size=count(s.rows,'cohort',key);
            requireValid(Object.values(totals).every(v=>numeric(v,size)) &&
                +totals.returned<=+totals.observed && +totals.observed<=+totals.eligible,
                'Check '+key+' totals. Use whole counts with returned ≤ observed ≤ eligible ≤ '+size+', or clear all three.');
        }
        return s;
    }
    function remove(study,row){
        const target=study.rows.find(r=>r.row===row);
        requireValid(target,'Choose an existing row.');
        // There are no links between rows and return totals. A changed
        // denominator invalidates the affected cohort until it is reconciled.
        return validateStudy({...study,rows:study.rows.filter(r=>r!==target),
            followup:{...study.followup,[target.cohort]:emptyFollowup()}});
    }
    // Deliberately narrow CSV dialect. Quotes around individual cells are OK.
    // No free text, embedded separators, spreadsheet formulas or arbitrary fields.
    function csv(rows){
        validate(rows);
        return [header.join(','),...rows.map(r=>header.map(k=>r[k]).join(','))].join('\r\n')+'\r\n';
    }
    function load(text){
        requireValid(typeof text==='string'&&text.length<=4000000,'Limit the file to 4 MB.');
        const data=text.replace(/^\uFEFF/,'').trim();
        if(data.startsWith('{')){
            let parsed;
            try{parsed=JSON.parse(data);}catch{throw Error('Check the JSON file syntax.');}
            return validateStudy(parsed);
        }
        const lines=data.split(/\r\n?|\n/);
        const split=line=>line.split(',').map(s=>s.trim().replace(/^"([^"]*)"$/,'$1'));
        const columns=split(lines.shift());
        const keys=columns.length===legacy.length?legacy:header;
        requireValid(columns.length===keys.length && keys.every((k,i)=>columns[i]===k),'Use the exact CSV template header, or a saved study JSON file.');
        requireValid(lines.length>0&&lines.length<=limit,'Import between 1 and 10,000 observations.');
        const rows=lines.map((line,i)=>{
            const cells=split(line);
            requireValid(cells.length===keys.length,'Check column count on CSV line '+(i+2)+'.');
            return Object.fromEntries(keys.map((k,j)=>[k,cells[j]]));
        });
        return {...blank(),rows:validate(keys===legacy?migrate(rows):rows)};
    }

    function wilson(yes,n,z=1.95996398454){
        if(!n)return null;
        const p=yes/n, zz=z*z, divisor=1+zz/n;
        const mid=(p+zz/(2*n))/divisor;
        const radius=z*Math.sqrt((p*(1-p)+zz/(4*n))/n)/divisor;
        return [yes===0?0:mid-radius,yes===n?1:mid+radius];
    }
    const count=(rows,key,value)=>rows.filter(r=>r[key]===value).length;
    function rate(yes,n){return {yes,n,share:n?yes/n:null,ci:wilson(yes,n)};}
    function followup({eligible,observed,returned}){
        if(eligible==='')return null;
        const total=+eligible,known=+observed,yes=+returned,missing=total-known;
        return {eligible:total,missing,known:rate(yes,known),coverage:rate(known,total),
            bounds:total?[yes/total,(yes+missing)/total]:null};
    }
    function paths(rows){
        return fields.start.map(start=>{
            const group=rows.filter(r=>r.start===start);
            const unassisted=group.filter(r=>r.transfer==='solo' && (r.aid==='signs'||r.aid==='neither'));
            return {start,...cohort(group),withoutGuide:rate(unassisted.length,group.length),
                aids:fields.aid.map(aid=>{
                    const subset=group.filter(r=>r.aid===aid);
                    return rate(count(subset,'transfer','solo'),subset.length);
                })};
        });
    }
    function cohort(rows){
        const n=rows.length, times=rows.map(r=>Number(r.minutes)).sort((a,b)=>a-b);
        const median=n?(times[Math.floor((n-1)/2)]+times[Math.floor(n/2)])/2:null;
        const solo=count(rows,'transfer','solo'),helped=count(rows,'transfer','helped');
        const ja=count(rows,'language','ja'),en=count(rows,'language','en');
        return {n,median,ja,en,solo:rate(solo,n),helped,completed:rate(solo+helped,n),
            role:rate(count(rows,'expectation','passenger'),n),
            revisit:rate(count(rows,'return7','yes'),n-count(rows,'return7','unanswered')),
            second:rate(count(rows,'second','yes'),n-count(rows,'second','unknown')),
            early:times.filter(m=>m<10).length,
            issues:Object.fromEntries(fields.issue.map(k=>[k,count(rows,'issue',k)]))};
    }
    // Fixed comparison only. Keep aligned with Revenue.html base assumptions.
    function margin(price){return Number(price)*.8*.85*.92*.92*.70-.40*.92;}
    function analyze(study){
        const groups=fields.cohort.map(key=>{
            const rows=study.rows.filter(r=>r.cohort===key);
            return {...cohort(rows),key,paths:paths(rows),followup:followup(study.followup[key])};
        });
        const [a,b]=groups;
        const r=study.reach;
        const net=r.net===''?null:Number(r.net);
        const orders=[r.launch,r.conversion,r.other].includes('')?null:
            Math.floor(Number(r.launch)*Number(r.conversion)/100+1e-8)+Number(r.other);
        const offers=prices.map(price=>{
            const group=study.rows.filter(x=>x.cohort==='demo' && x.assigned===price);
            const blank=count(group,'intent','unanswered'),assigned=group.length;
            const unseen=count(group,'price','none'),shown=assigned-unseen;
            const respondents=shown-blank, yes=count(group,'intent','yes');
            const contribution=margin(price),breakEven=Math.ceil(105100/contribution);
            // Bonferroni-adjust the two intervals for the prespecified comparison.
            const range=wilson(yes,respondents,2.2414027276);
            return {...rate(yes,respondents),price,assigned,shown,unseen,blank,contribution,breakEven,
                earlyUnseen:group.filter(x=>x.price==='none' && Number(x.minutes)<10).length,
                gap:orders===null?null:breakEven-orders,surplus:orders===null?null:orders*contribution-105100,
                weighted:range?.map(p=>p*contribution),
                missing:assigned?[yes/assigned,(yes+blank+unseen)/assigned]:null};
        });
        const low=offers[1],high=offers[3];
        const ready=offers.every(o=>o.n>=100);
        const preference=!ready?'collect':
            high.weighted[0]>low.weighted[1] && high.missing[0]*high.contribution>low.missing[1]*low.contribution?'higher':
            low.weighted[0]>high.weighted[1] && low.missing[0]*low.contribution>high.missing[1]*high.contribution?'lower':'unclear';
        const free=a.paths.find(p=>p.start==='free');
        const pilot=free.n<30||!free.ja||!free.en?'collect':free.withoutGuide.share>=.8&&free.role.share>=.9?'met':'review';
        const demo=b.n<200?'collect':b.median<10?'redesign':b.median>=25&&b.completed.share>=.7?'met':'review';
        const reach=net===null?'collect':net<3000?'rethink':net<8000?'cap':'met';
        return {a,b,free,offers,pilot,demo,reach,net,orders,preference,ratio:low.contribution/high.contribution};
    }
    function example(){
        // Negative row numbers prevent re-import as observations.
        const rows=Array.from({length:450},(_,i)=>{
            const demo=i>=30;
            const j=i-30,ticket=demo&&i%5<3,shown=demo&&j%67!==0;
            return {row:'-'+(i+1),cohort:demo?'demo':'pilot',language:i%3?'en':'ja',
                minutes:String((i*7)%49+3),transfer:i%7===0?'missed':i%11===0?'helped':'solo',
                expectation:i%12?'passenger':'driver',return7:i%9?i%4?'yes':'no':'unanswered',
                issue:i%7===0?'lost':i%4===0?'repeat':i%6===0?'quality':'none',
                start:ticket?'ticket':'free',aid:i%7===0?'neither':ticket?i%3?'guide':'both':'signs',
                second:i%19===0?'unknown':i%3===0?'yes':'no',assigned:demo?prices[j%4]:'none',
                price:shown?prices[j%4]:'none',intent:!shown?'none':j%37===0?'unanswered':
                    (Math.floor(j/4)*17)%105<[68,59,49,43][j%4]?'yes':'no'};
        });
        return {version:2,rows,reach:{net:'5600',launch:'8000',conversion:'15',other:'7000'},
            followup:{pilot:{eligible:'24',observed:'19',returned:'5'},demo:{eligible:'318',observed:'270',returned:'87'}}};
    }
    return {fields,header,prices,blank,validateStudy,csv,load,remove,wilson,margin,analyze,example};
})();
if(typeof module!=='undefined')module.exports=studyModel;
