'use strict';
async function exercise(){
    const ok=(value,label)=>{if(!value)throw Error(label);};
    const by=id=>document.getElementById(id);
    const action=name=>document.querySelector('[data-action="'+name+'"]');
    const slot=i=>document.querySelector('[data-index="'+i+'"]').click();
    const fit=()=>{
        ok(document.documentElement.scrollWidth<=innerWidth+1,'Horizontal overflow');
        for(const panel of document.querySelectorAll('article,aside,.options,#slots'))
            ok(panel.scrollWidth<=panel.clientWidth+1,'Overflow in '+panel.tagName);
    };
    const start=()=>{
        action('assign').click();
        ok(action('start').disabled,'Requires permission');
        by('permission').click();
        action('start').click();
        ok(action('close').disabled,'Cannot treat unknown as a pass');
        fit();
    };
    const upload=async contents=>{
        const transfer=new DataTransfer();
        transfer.items.add(new File([contents],'trial.json'));
        by('file').files=transfer.files;
        await by('file').onchange({target:by('file')});
    };
    let exported;
    URL.createObjectURL=blob=>{exported=blob;return 'blob:null/'};
    HTMLAnchorElement.prototype.click=()=>{};
    window.confirm=()=>true;
    const save=async()=>{by('save').click();return await exported.text();};
    fit();
    ok(document.querySelectorAll('#slots button').length===8 && by('result').innerText.includes('8 unknown'),'Fresh trial');
    start();
    for(const name of ['invite','consent','paired','tickets','ride','stop'])by(name+'-yes').click();
    ok(action('close').disabled,'Meeting check required');
    by('meet').value='second';
    by('meet').dispatchEvent(new Event('change',{bubbles:true}));
    action('close').click();
    ok(by('result').innerText.includes('1 successful'),'Optional second trip not required');
    const saved=await save();
    by('clear').click();
    await upload(saved);
    ok(by('result').innerText.includes('1 successful'),'Restores good file');
    await upload('{"name":"invalid"}');
    ok(by('feedback').classList.contains('error')&&by('result').innerText.includes('1 successful'),'Rejects unsupported data');
    for(const issue of ['stop','tickets']){
        by('clear').click();
        await upload(saved);
        slot(1);
        start();
        window.confirm=()=>false;
        by(issue+'-no').click();
        ok(by('hold').hidden,'Cancelled failure');
        window.confirm=()=>true;
        by(issue+'-no').click();
        ok(!by('hold').hidden && by('result').innerText.includes('1 failed'),'Stop the trial');
        action('withdraw').click();
        const state=JSON.parse(await save());
        ok(state.holds[issue] && state.slots[1].phase==='withdrawn' && !('invite' in state.slots[1]),'Deletes answers and retains hold');
        await upload(saved);
        ok(by('feedback').classList.contains('error'),'Old export cannot remove the hold');
        slot(2);
        ok(action('assign').disabled && !by('hold').hidden,'No more sessions allowed');
        fit();
    }
    by('clear').click();
    fit();
    ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Remote request');
    document.documentElement.dataset.result='passed';
    if(window!==parent)parent.postMessage('passed','*');
}

require('./offline_browser.cjs')(exercise,'PairTrial',['PairTrialModel.js','PairTrial.js'],'pair-trial',process.env.PAIR_TRIAL_CAPTURE_DIR);
