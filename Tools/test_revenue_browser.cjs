'use strict';

async function exercise(){
    const ok=(value,label)=>{if(!value)throw Error(label);};
    const by=id=>document.getElementById(id);
    const shows=text=>by('result').innerText.includes(text);
    function input(name,value){
        by(name).value=String(value);
        by(name).dispatchEvent(new Event('input',{bubbles:true}));
    }
    function tab(name){
        document.querySelector('[data-page="'+name+'"]').click();
        ok(document.documentElement.scrollWidth<=innerWidth+1,'Overflow in '+name);
    }
    let blob;
    URL.createObjectURL=file=>{blob=file;return 'blob:null/';};
    HTMLAnchorElement.prototype.click=()=>{};
    tab('base');
    ok(by('refundValue').disabled && by('linkRefunds').checked,'Default linked rates');
    input('orders',19000);
    ok(shows('$2,654'),'Default order and refund mix');
    by('linkRefunds').click();
    input('refundValue',11.76470588);
    ok(shows('−$2,041') && shows('$14.99'),'Cost of above-average refunds');
    input('refundValue',101);
    ok(!by('problem').hidden && by('csv').disabled,'Invalid refund percentage');
    input('refundValue',11.76470588);
    tab('pack');tab('base');
    ok(shows('−$2,041') && !by('refundValue').disabled,'Refund setting persisted');
    by('csv').click();
    const first=await blob.text();
    ok(first.includes('refundValueLinked,0') && first.includes('refundValue,11.764706'),'Export actual rate');
    by('linkRefunds').click();
    input('returns',10);
    ok(by('refundValue').disabled && by('refundValue').value==='10','Relink refund rate');
    by('reset').click();
    tab('club');
    ok(shows('5,187 paid starts') && shows('259,350 retained owners') && shows('−$13,207.86'),'Service to month 35');
    by('csv').click();
    const full=await blob.text();
    ok(full.includes('Service through final term,breakEven,5187') && full.split('\r\n').at(-1).startsWith('35,'),'Export through final term');
    input('renew',0);
    ok(shows('No renewed annual terms') && !shows('month 35'),'No annual extension');
    by('csv').click();
    ok((await blob.text()).split('\r\n').at(-1).startsWith('24,'),'Short ledger');
    by('reset').click();
    ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Remote request');
    document.documentElement.dataset.result='passed';
    if(window!==parent)parent.postMessage('passed','*');
}

require('./offline_browser.cjs')(exercise,'Revenue',[],'revenue',process.env.REVENUE_CAPTURE_DIR);
