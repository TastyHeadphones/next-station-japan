'use strict';
(()=>{
    const $=id=>document.getElementById(id);
    const model=window.PairPrice;
    let ledger=model.blank(),target=0,closed=false,selected='',decision=null,asking=false,receipt=false;
    function next(){
        const pair=ledger.pairs.at(-1);
        return pair?.a==='pending'?'a':pair?.b==='pending'?'b':'';
    }
    const price=arm=>arm==='low'?['$9.99','$19.98']:['$12.99','$25.98'];
    const pct=value=>value==null?'—':(100*value).toFixed(1)+'%';
    const section=(id,visible)=>$(id).hidden=!visible;
    const notice=text=>$('notice').textContent=text;

    function results(){
        const {low,high}=model.summarize(ledger);
        $('ending').textContent=(ledger.pairs.length<target?'Stopped early. ':'')+
            'Stated intent, unpaid. Each pair appears once. No price is selected.';
        $('outcomes').replaceChildren();
        for(const [label,read] of [
            ['All assigned',v=>v.total],['Both yes',v=>v.joint],['A only',v=>v.onlyA],['B only',v=>v.onlyB],
            ['Neither',v=>v.neither],['Missing or withdrawn',v=>v.missing],['Joint interest',v=>pct(v.rate)],
            ['95% interval',v=>v.total?pct(v.lower)+' – '+pct(v.upper):'—']
        ]){
            const row=$('outcomes').insertRow();
            if(label==='Joint interest')row.className='primary';
            const th=document.createElement('th');
            th.textContent=label;
            th.scope='row';
            row.append(th);
            for(const group of [low,high])row.insertCell().textContent=read(group);
        }
    }
    function paint(){
        const n=ledger.pairs.length,side=next(),atEnd=n>0&&n===target&&!side;
        const pending=!!decision||receipt;
        $('mode').textContent=asking||receipt?'Private response':'Offline research · Observer';
        document.querySelector('.intro').hidden=document.querySelector('footer').hidden=asking||receipt;
        $('count').textContent=target?n+' / '+target+' assigned':'No assignments';
        $('fill').style.width=(target?100*n/target:0)+'%';
        $('stage').textContent=closed?'Stated intent · unpaid':side?'Pair '+n:atEnd?'Collection complete':'Next pair · '+(n+1);
        section('setup',!pending&&!n);
        section('assign',!pending&&!closed&&!side&&!atEnd);
        section('handoff',!pending&&!!side&&!asking&&!selected);
        section('question',!pending&&!!side&&asking&&!selected);
        section('finished',receipt);
        section('saveAnswer',!pending&&!!selected);
        section('close',!pending&&!closed&&atEnd);
        section('options',!pending&&!selected&&!asking);
        section('results',!pending&&closed);
        section('decision',!!decision);
        $('consent').checked=false;
        $('resume').disabled=!!n;
        $('export').disabled=$('erase').disabled=$('withdraw').disabled=$('pick').disabled=!n;
        $('stop').disabled=!n||!!side||closed;
        $('pick').replaceChildren(...ledger.pairs.map((_,i)=>new Option(String(i+1),String(i))));
        $('pick').selectedIndex=n-1;
        $('outcomes').replaceChildren();
        if(side){
            const [single,both]=price(ledger.pairs.at(-1).arm);
            $('ready').textContent='Ready for rider '+side.toUpperCase();
            $('rider').textContent='Rider '+side.toUpperCase();
            $('fare').textContent=single+' per rider';
            $('both').textContent=both+' for two new copies · US dollars, before tax';
        }
        if(closed)results();
        if(!pending&&atEnd&&!closed)$('options').open=true;
    }
    function confirm(title,explanation,fn){
        decision=fn;
        notice('');
        $('confirmTitle').textContent=title;
        $('confirmInfo').textContent=explanation;
        paint();
        $('confirmTitle').focus();
    }
    $('draw').onclick=()=>{
        if(!$('consent').checked){notice('Check eligibility and get consent from both riders first.');return;}
        if(!target&&!$('target').reportValidity())return;
        target=target||$('target').valueAsNumber;
        ledger=model.assign(ledger);
        $('options').open=false;
        notice('');
        paint();
        $('ready').focus();
    };
    $('ask').onclick=()=>{
        asking=true;
        notice('');
        paint();
        $('rider').focus();
    };
    for(const b of document.querySelectorAll('[data-value]'))b.onclick=()=>{
        selected=b.dataset.value;
        $('review').textContent='Record “'+b.textContent+'” for rider '+next().toUpperCase()+'?';
        notice('');
        paint();
        $('review').focus();
    };
    function clearChoice(){
        selected='';
        $('review').textContent='';
        paint();
        if(receipt)$('thanks').focus();
        else if(next())$(asking?'rider':'ready').focus();
    }
    $('correct').onclick=clearChoice;
    $('record').onclick=()=>{
        if(!selected||!next())return;
        ledger=model.answer(ledger,ledger.pairs.length-1,next(),selected);
        receipt=asking;
        asking=false;
        clearChoice();
        if(!receipt)notice('Missing response recorded in this tab.');
    };
    $('return').onclick=()=>{
        receipt=false;
        paint();
        notice(next()?'Ask the next rider privately.':'Pair recorded in this tab. Save a copy before leaving.');
        if(next())$('ready').focus();
    };
    $('withdraw').onclick=()=>{
        const index=$('pick').selectedIndex;
        if(index<0)return;
        confirm('Withdraw pair '+(index+1)+'?','Both responses will be removed. The assignment will remain.',()=>{
            ledger=model.withdraw(ledger,index);
            notice('Pair withdrawn. Replace any earlier exports.');
        });
    };
    $('stop').onclick=()=>{
        if(next()||closed||!ledger.pairs.length)return;
        confirm('Close collection?',ledger.pairs.length<target?
            'You are below the planned sample. Record the reason for stopping separately. This worksheet cannot accept more pairs.':
            'The study will close to new pairs. The summary will include all assigned pairs.',()=>{
            closed=true;
            $('options').open=false;
        });
    };
    $('erase').onclick=()=>confirm('Clear this tab?','All unsaved responses will be lost. Previously downloaded files stay on this device.',()=>{
        ledger=model.blank();
        closed=false;
        target=0;
        $('target').value='';
        $('options').open=false;
        $('fare').textContent=$('both').textContent='';
    });
    $('cancel').onclick=()=>{decision=null;paint();};
    $('proceed').onclick=()=>{
        const action=decision;
        decision=null;
        if(action)action();
        paint();
    };
    $('export').onclick=()=>{
        const blob=new Blob([JSON.stringify({target,closed,ledger},null,2)],{type:'application/json'});
        const a=document.createElement('a');
        a.href=URL.createObjectURL(blob);
        a.download='NSJ-PairPrice-'+ledger.pairs.length+(closed?'-closed':'')+'.json';
        a.click();
        setTimeout(()=>URL.revokeObjectURL(a.href),2000);
        notice('Save only to an approved private folder. Replace any superseded copies.');
    };
    $('resume').onclick=()=>$('file').click();
    $('file').onchange=async()=>{
        const file=$('file').files[0];
        $('file').value='';
        if(!file)return;
        try{
            if(file.size>32768)throw Error();
            const data=JSON.parse(await file.text());
            if(Object.keys(data).sort().join(',')!=='closed,ledger,target'||
                !Number.isInteger(data.target)||data.target<1||data.target>120||typeof data.closed!=='boolean')throw Error();
            const state=model.validate(data.ledger);
            const last=state.pairs.at(-1);
            if(!last||state.pairs.length>data.target||data.closed&&(last.a==='pending'||last.b==='pending')||
                ledger.pairs.length||decision)throw Error();
            confirm('Resume '+state.pairs.length+' of '+data.target+' pairs?',
                'Use only the latest authorized file. This unsigned file cannot prove consent or the original assignments.',()=>{
                ledger=state;
                target=data.target;
                closed=data.closed;
                $('options').open=false;
                notice('File loaded. Confirm withdrawals against your authorized records.');
            });
        }catch{
            notice('Cannot resume this file. Use an unmodified Pair Price worksheet in an empty tab.');
        }
    };
    paint();
})();
