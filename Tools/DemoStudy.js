// A closed pilot of twelve. Keep an unasked question distinct from a
// recorded refusal. Never count a blank or unclear answer as a "no".
'use strict';
function demoSummary(rows){
    const size=12;
    if(!Array.isArray(rows)||rows.length!==size)throw Error('Expected twelve observations');
    let recorded=0,missing=0,recognised=0,enough=0,both=0;
    const grid=Array.from({length:4},()=>Array(4).fill(0));
    const codes=['yes','no','unclear','missing'];
    for(const row of rows){
        if(!Array.isArray(row)||row.length!==2||!row.every(x=>x===''||codes.includes(x)))
            throw Error('Unexpected answer');
        if(row.includes(''))continue;
        recorded++;
        const [a,b]=row;
        grid[codes.indexOf(a)][codes.indexOf(b)]++;
        if(a==='yes')recognised++;
        if(b==='yes')enough++;
        if(a==='yes'&&b==='yes')both++;
        if(row.includes('missing')||row.includes('unclear'))missing++;
    }
    if(recorded<size)return {recorded,size,status:'open'};
    const unknownA=grid.slice(2).flat().reduce((n,x)=>n+x,0);
    const unknownB=grid.reduce((n,r)=>n+r[2]+r[3],0);
    // Check both extremes for unknowns. Only recommend a comparison
    // if no completion of the answers would change that recommendation.
    const clarity=recognised+unknownA<7;
    const satisfied=enough>=6;
    const status=clarity||satisfied?'compare':
        recognised>=7&&enough+unknownB<6?'retain':'uncertain';
    return {recorded,size,status,grid,recognised,enough,both,missing,unknownA,unknownB,clarity,satisfied};
}
if(typeof module!=='undefined')module.exports=demoSummary;
if(typeof document!=='undefined'){
    const by=id=>document.getElementById(id);
    const labels=['Yes','No','Unclear','No answer'];
    const rows=Array.from({length:12},(_,i)=>{
        const tr=document.createElement('tr');
        const number=document.createElement('th');
        number.scope='row';number.textContent=String(i+1).padStart(2,'0');
        tr.append(number);
        by('observations').append(tr);
        return ['Named a paid feature','Satisfied with demo'].map(q=>{
            const cell=document.createElement('td');
            const select=document.createElement('select');
            select.setAttribute('aria-label','Rider '+(i+1)+' · '+q);
            select.append(new Option('Choose…',''));
            ['yes','no','unclear','missing'].forEach((key,j)=>select.append(new Option(labels[j],key)));
            select.addEventListener('change',render);
            cell.append(select);tr.append(cell);
            return select;
        });
    });
    function render(){
        const d=demoSummary(rows.map(row=>row.map(s=>s.value)));
        by('total').textContent=d.recorded+' of 12';
        by('meter').value=d.recorded;
        const open=d.status==='open';
        by('findings').hidden=open;
        by('pending').hidden=!open;
        by('print').disabled=open;
        if(open)return;
        by('decision').textContent={
            compare:'Test a clearer preview',retain:'Keep the current demo for the next test',
            uncertain:'The missing answers could change the result'
        }[d.status];
        by('reason').textContent=d.status==='uncertain'?
            'Review how the questions were asked. Leave unknown answers open in the analysis and repeat with a fresh group.':
            d.status==='retain'?'Try the separate price study. Players can recall an extra feature without wanting to buy it.':
            'Show one specific full-game interchange to a fresh group. Keep the free journeys the same. Ask both questions again.';
        for(const name of ['recognised','enough','both','missing'])by(name).textContent=d[name];
        const body=by('breakdown');
        body.replaceChildren();
        d.grid.forEach((counts,i)=>{
            const tr=document.createElement('tr'),th=document.createElement('th');
            th.scope='row';th.textContent=labels[i];tr.append(th);
            counts.forEach(n=>{
                const td=document.createElement('td');td.textContent=n;tr.append(td);
            });
            body.append(tr);
        });
    }
    by('print').onclick=()=>window.print();
    by('reset').onclick=()=>{by('confirm').hidden=false;by('cancel').focus();};
    by('cancel').onclick=()=>{by('confirm').hidden=true;by('reset').focus();};
    by('clear').onclick=()=>{
        rows.flat().forEach(s=>s.value='');
        by('confirm').hidden=true;
        render();rows[0][0].focus();
    };
    render();
}
