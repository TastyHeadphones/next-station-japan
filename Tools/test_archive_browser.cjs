'use strict';

async function exercise(){
    const ok=(condition,label)=>{if(!condition)throw Error(label);};
    const find=key=>document.querySelector('[data-act="'+key+'"]');
    const text=()=>document.getElementById('player').innerText;
    const check=label=>{
        ok(document.documentElement.scrollWidth<=window.innerWidth+1,'Page overflow on '+label);
        for(const box of document.querySelectorAll('article,aside,button,.choice,dd')){
            ok(box.clientWidth+1>=box.scrollWidth,'Overflow on '+label+' '+box.tagName);
        }
        ok(document.getElementById('state').textContent.length>0,'Missing state');
        ok(!document.querySelector('form,a,input,iframe,audio,video'),'Unexpected collection, navigation or playback');
    };
    const click=(key,match)=>{
        ok(find(key),'Missing button '+key);
        find(key).click();
        check(key);
        ok(document.activeElement.id==='state','Focus lost on '+key);
        if(match)ok(text().includes(match),'Missing '+match+' on '+key);
    };
    check('initial');
    click('base','Base game only');click('compare');
    click('annual','31 Jan 2029');click('deny','Choose how to travel');
    click('annual');click('approve');click('deny','Choose how to travel');click('reset');
    for(const stop of ['cancel','close']){
        click(stop==='close'?'annual':'monthly');click('approve');click(stop);click('afterStop','Payment under review');
        for(const date of ['31 Jan 2028','1 Feb 2028','3 Feb 2028',stop==='close'?'1 Feb 2029':'1 Mar 2028'])
            ok(text().includes(date),'Missing review date '+date);
        ok(!find('resume')&&!find('renew')&&!find('monthly'),'Review allowed renewal');
        for(const [leave,back] of [['guest','owner'],['offline','online']]){
            click(leave);
            ok(!find('reviewCleared')&&!text().includes('Payment under review')&&!document.getElementById('events').innerText,'Private review visible');
            click(back,'Payment under review');
        }
        if(stop==='cancel')click('reviewCleared','Renewal cancelled');
        else {
            click('end','Payment under review');
            ok(!find('end')&&!find('annual')&&text().includes('Unavailable'),'Review extended access');
            click('refund','Refund confirmed');
        }
        click('reset');
    }
    click('monthly');click('approve');click('settle');click('end');click('wait');click('cancel');
    click('afterStop','Payment under review');click('end','Payment under review');
    ok(!find('compare')&&!find('monthly')&&!find('resume'),'Expiry reopened enrollment during review');
    click('reviewCleared','Paid term ended');click('compare');click('reset');
    click('monthly');click('approve');click('cancel','Renewal stopped');
    ok(!find('annual')&&!find('monthly')&&!find('cancel'),'Cancelled pending order reopened enrollment');
    click('offline','unavailable');click('online','Renewal stopped');
    click('settle','Renewal cancelled');
    ok(text().includes('29 Feb 2028')&&!find('annual')&&!find('renew'),'Late settlement lost or renewed automatically');
    click('end','Paid term ended');click('compare');click('annual');click('approve');
    click('cancel','Renewal stopped');click('deny','Paid term ended');click('compare');click('reset');
    click('monthly');click('approve');click('close','Renewal stopped');
    click('settle','Renewal cancelled');
    ok(!find('resume')&&!find('close'),'Closure was cleared by a late payment');
    click('end','Archive service closed');click('reset');
    click('monthly');click('approve');click('settle');click('end','Renewal unconfirmed');
    click('cancel','Renewal stopped');click('settle','Renewal cancelled');
    ok(text().includes('31 Mar 2028'),'Lost anniversary on delayed renewal report');
    click('reset');
    for(const stop of ['cancel','close']){
        click('monthly');click('approve');click('settle');click('end','Renewal unconfirmed');
        click('wait','Renewal unconfirmed');
        ok(document.getElementById('desk').innerText.includes('2 Mar 2028'),'Wait did not advance the clock');
        ok(!find('wait')&&!find('annual')&&!find('monthly'),'Unresolved renewal opened another option');
        click(stop,'Renewal stopped');click('late','Renewal cancelled');
        for(const date of ['29 Feb 2028','5 Mar 2028','31 Mar 2028'])
            ok(text().includes(date),'Missing payment, reporting or end date '+date);
        const reports=document.getElementById('events').textContent;
        ok(reports.includes('Received 5 Mar 2028')&&reports.includes('Paid 29 Feb 2028'),'Ledger dates conflated');
        ok(!find('renew')&&!find('monthly')&&!find('late'),'Delayed receipt allowed a new charge');
        click('guest','Family member');
        ok(!document.body.textContent.includes('29 Feb 2028'),'Private payment date leaked to borrower');
        click('owner','31 Mar 2028');
        click('end',stop==='close'?'Archive service closed':'Paid term ended');
        click('reset');
    }
    for(const stop of ['cancel','close']){
        click('monthly');click('approve');click('settle');click('refund');
        click('end','Refund confirmed');
        ok(!find('end')&&!find('monthly'),'Clock reopened enrollment');
        click(stop,'Renewal stopped');
        ok(!find('monthly')&&!find('compare'),'Unresolved renewal after refund');
        if(stop==='cancel')click('late','31 Mar 2028');
        else click('deny','Archive service closed');
        click('reset');
    }
    for(const stop of ['cancel','close','billingActive',null]){
        click('monthly');click('approve');click('settle');click('end');click('wait');
        click(stop==='cancel'||!stop?'chargeback':'refund','Previous term reversed');
        ok(text().includes('Unconfirmed')&&!find('compare')&&!find('renew'),'Old reversal resolved the wrong order');
        if(stop)click(stop,stop==='billingActive'?'Still active':'Renewal stopped');
        ok(!find('compare')&&!find('monthly')&&!find('resume'),'Plan switch before the final report');
        click('late','31 Mar 2028');
        ok(text().includes('Available online')&&text().includes('29 Feb 2028'),'New paid term lost');
        if(!stop){
            ok(text().includes('Unconfirmed')&&!find('resume')&&!find('renew'),'Receipt decided future billing');
            click('guest','Family member');
            ok(!find('billingActive')&&!document.body.textContent.includes('31 Mar 2028'),'Borrower can check renewal');
            click('owner','Payment confirmed · check renewal');click('billingActive','Archive access active');
        }else if(stop==='billingActive')ok(find('renew'),'Agreement confirmation was lost');
        else{
            ok(!find('renew')&&!find('billingActive')&&!find('compare'),'New charge after cancellation');
            click('end',stop==='close'?'Archive service closed':'Paid term ended');
        }
        click('reset');
    }
    click('annual');click('approve');click('late','31 Jan 2029');
    ok(text().includes('5 Feb 2028'),'Missing initial report date');
    click('refund','Refund confirmed');
    ok(text().includes('31 Jan 2028')&&text().includes('5 Feb 2028'),'Reversal lost original dates');
    click('reset');
    click('monthly','29 Feb 2028');click('approve','Checking payment');
    ok(!find('monthly')&&!find('annual'),'Offered duplicate');
    click('offline','unavailable');click('online','Checking payment');
    click('settle','Archive access active');
    ok(document.getElementById('events').textContent.includes('O1'),'Order missing');
    click('guest','Family member');
    ok(!find('cancel')&&!document.body.textContent.includes('O1'),'Owner details leaked');
    click('owner','Archive access active');
    click('renew','31 Mar 2028');
    click('fail','Payment needs attention');click('recover','2 May 2028');
    click('refund','Refund confirmed');
    ok(text().includes('Unconfirmed')&&!find('compare')&&!find('monthly'),'Reversal assumed renewal off');
    click('guest','Family member');
    ok(!find('billingActive')&&!find('cancel'),'Borrower can manage owner renewal');
    click('owner','Refund confirmed');click('billingActive','Still active');
    ok(!find('compare')&&!find('renew'),'Reversed term can restart before cancellation');
    click('cancel','Renewal is confirmed off');click('compare','Choose how to travel');
    click('annual');click('approve');click('settle');click('chargeback','Chargeback recorded');
    ok(!find('compare')&&!find('annual'),'Chargeback reopened enrollment');
    click('cancel','Renewal is confirmed off');click('base','Base game only');
    click('reset');click('monthly');click('approve');click('settle');
    click('cancel','Renewal cancelled');
    ok(!find('annual')&&!find('renew'),'Overlapping terms');
    click('resume','Archive access active');click('cancel');
    click('end','Paid term ended');click('compare');
    click('annual');click('approve');click('settle','28 Feb 2029');
    click('close','Renewal cancelled');click('end','Archive service closed');
    click('reset','Choose how to travel');
    for(const reversal of ['refund','chargeback']){
        const label=reversal==='refund'?'Refund confirmed':'Chargeback recorded';
        click('annual');click('approve');click('settle');click('close','31 Jan 2029');
        ok(!find('resume')&&!find('renew')&&find('end'),'Closure removed paid time or enabled renewal');
        click(reversal,label);
        ok(text().includes('Archive service closed')&&text().includes('O1 · $29.99')&&/reversal confirmed/i.test(text()),
            'Missing closure, order or reversal information');
        for(const key of ['monthly','annual','base','compare','resume','refund','chargeback','end'])
            ok(!find(key),'Unexpected option after final reversal '+key);
        click('guest','Family member');
        ok(!document.body.textContent.includes('O1')&&!document.body.textContent.includes(label),'Reversal leaked to borrower');
        click('owner',label);click('offline','unavailable');click('online',label);click('reset');
    }
    if(innerWidth>600){
        click('monthly');click('approve');click('settle');click('end');click('wait');click('cancel');click('late');
        document.getElementById('ledger').open=true;
    }
    ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Remote request');
    window.scrollTo(0,0);
    document.documentElement.dataset.result='passed';
    if(window!==parent)parent.postMessage('passed','*');
}

require('./offline_browser.cjs')(exercise,'ArchiveClub',['ArchiveModel.js', 'ArchiveClub.js'],'archive',process.env.ARCHIVE_CAPTURE_DIR);
