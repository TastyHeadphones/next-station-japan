'use strict';
async function exercise(){
    const by=id=>document.getElementById(id);
    const ok=(condition,message)=>{if(!condition)throw Error(message);};
    const fit=()=>ok(document.documentElement.scrollWidth<=innerWidth+1,'Horizontal overflow');
    const click=id=>{by(id).click();fit();};
    const submit=(v,quote)=>{
        click('ask');
        ok(!by('question').hidden&&by('options').hidden&&by('results').hidden&&by('method').hidden,'Only the private prompt');
        if(quote)ok(by('fare').textContent.includes(quote[0])&&by('both').textContent.includes(quote[1]),'Price shown privately');
        document.querySelector('#choices [data-value="'+v+'"]').click();
        ok(!by('saveAnswer').hidden,'Require confirmation');
        click('record');
        ok(!by('finished').hidden&&by('options').hidden&&!by('review').textContent,'Neutral receipt');
        click('return');
    };
    let exported;
    URL.createObjectURL=blob=>{exported=blob;return 'blob:null/';};
    HTMLAnchorElement.prototype.click=()=>{};
    const save=async()=>{click('export');return JSON.parse(await exported.text());};
    const upload=async data=>{
        const transfer=new DataTransfer();
        transfer.items.add(new File([JSON.stringify(data)],'study.json'));
        by('file').files=transfer.files;
        await by('file').onchange();
    };
    const reset=()=>{click('erase');click('proceed');};
    const assign=experience=>{
        ok(!by('experience').value,'Previous observation cleared');
        click('consent');
        click('draw');
        ok(!by('assign').hidden && !by('experience').validity.valid,'Session observation required before quote');
        by('experience').value=experience;
        click('draw');
    };
    by('target').value='2';
    click('draw');
    ok(!by('setup').hidden&&!by('notice').hidden&&by('export').disabled,'Cannot assign before eligibility');
    let random=Math.random;
    Math.random=()=>.1;
    assign('rode');
    ok(by('method').textContent.includes('Balanced')&&!by('fare').textContent,'No exposed allocation');
    ok(by('setup').hidden&&by('stop').disabled&&!by('handoff').hidden,'Locked price');
    click('ask');
    ok(by('fare').innerText.includes('$9.99')&&by('both').innerText.includes('$19.98'),'Low quote');
    document.querySelector('#choices [data-value=no]').click();
    click('correct');
    document.querySelector('#choices [data-value=yes]').click();
    click('record');
    click('return');
    const partial=await save();
    ok(partial.ledger.version===3&&partial.ledger.pairs[0].experience==='rode'&&
        partial.ledger.blocks.rode.low===1,'Persist observation and unfinished block');
    ok(partial.ledger.pairs[0].b==='pending'&&by('resume').disabled,'Resume with partially answered pair');
    reset();
    await upload({...partial,closed:true});
    ok(by('notice').textContent.includes('Cannot resume'),'Reject incomplete result');
    await upload({...partial,notes:'unexpected'});
    ok(by('decision').hidden,'Reject unrequested fields');
    const bad=JSON.parse(JSON.stringify(partial));
    bad.ledger.pairs[0].experience='unexpected';
    await upload(bad);
    ok(by('decision').hidden,'Reject invalid session');
    bad.ledger.pairs[0].experience='rode';
    bad.ledger.blocks.rode.low=3;
    await upload(bad);
    ok(by('decision').hidden,'Reject inconsistent block');
    await upload(partial);
    click('proceed');
    ok(by('ready').textContent.endsWith('B')&&!by('review').textContent,'B does not see A response');
    submit('yes');
    Math.random=()=>.9;
    assign('failed');
    Math.random=random;
    ok(!by('fare').textContent&&!by('both').textContent,'No next price at handoff');
    submit('yes',['$12.99','$25.98']);
    document.querySelector('#handoff button[data-value=missing]').click();
    click('record');
    ok(!by('close').hidden&&by('results').hidden,'Results stay closed at target');
    click('stop');
    click('cancel');
    ok(by('results').hidden,'Cancellation preserves study');
    click('stop');
    click('proceed');
    ok(!by('results').hidden&&by('outcomes').innerText.includes('100.0%'),'Joint response counted');
    ok(by('outcomes').rows[9].cells[2].textContent==='1 / 2'&&
        by('outcomes').rows[10].cells[2].textContent==='50.0%','Individual yes retained with missing partner');
    ok(by('delivery').rows[0].cells[1].textContent==='1'&&by('delivery').rows[2].cells[2].textContent==='1'&&
        by('delivery').rows[5].cells[1].textContent==='1 / 1'&&by('delivery').rows[5].cells[2].textContent==='—'&&
        by('balance').textContent.includes('no verified shared ride'),'Unmatched exposure remains visible');
    by('pick').value='0';
    click('withdraw');
    click('proceed');
    const final=await save();
    ok(final.closed&&final.ledger.pairs[0].a==='missing'&&final.ledger.pairs[0].b==='missing'&&
        final.ledger.pairs[0].experience==='withdrawn'&&final.ledger.blocks.from===2,'Withdrawal removes observation and answers');
    reset();
    await upload(final);
    click('proceed');
    ok(!by('results').hidden&&by('assign').hidden&&by('stop').disabled,'Closed study stays closed');
    ok(by('outcomes').rows[5].cells[1].textContent==='1'&&by('outcomes').rows[5].cells[2].textContent==='1',
        'All pairs counted in withdrawal and missed deadline');
    ok(by('outcomes').rows[9].cells[1].textContent==='0 / 2','Withdrawal retains assigned riders');
    reset();
    ok(by('outcomes').innerText===''&&!by('delivery').innerText&&!by('setup').hidden,'No data after clearing');
    final.ledger.version=2;
    delete final.ledger.blocks;
    final.ledger.pairs[0].experience='unknown';
    await upload(final);
    click('proceed');
    ok(by('method').textContent.includes('Independent')&&by('delivery').rows[2].cells[2].textContent==='1',
        'Existing v2 pilots retain independent assignments and observations');
    reset();
    final.ledger.version=1;
    for(const row of final.ledger.pairs)delete row.experience;
    await upload(final);
    click('proceed');
    ok(by('method').textContent.includes('Independent')&&by('delivery').rows[3].cells[1].textContent==='1'&&by('delivery').rows[3].cells[2].textContent==='1',
        'Old files report unknown experience');
    reset();
    ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Remote access');
    document.documentElement.dataset.result='passed';
}
require('./offline_browser.cjs')(exercise,'PairPrice',['PairPriceModel.js','PairPrice.js'],'pair-price',process.env.PAIR_PRICE_CAPTURE_DIR);
