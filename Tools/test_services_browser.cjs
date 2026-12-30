'use strict';

// Exercise the lookup on a private copy of the static guide, with network access disabled.
async function exercise() {
    const get = id => document.getElementById(id);
    const check = (condition, msg) => { if (!condition) throw Error(msg); };
    const search = query => {
        get('search').value = query;
        get('search').dispatchEvent(new Event('input'));
    };
    const rows = () => Array.from(get('lines').children);
    const codes = () => rows().map(item => item.dataset.code).sort().join(' ');
    const overflow = () => check(document.documentElement.scrollWidth <= innerWidth,'Horizontal scroll');
    const expected = ['C-02','G-15','I-02','JB-11','JC-11','JO-13','M-02','M-09','M-13','M-15','S-09','T-02'];
    await get('photo').decode();
    check(get('photo').naturalWidth === 1920,'Platform image');
    for (const language of ['en','ja']) {
        check(document.documentElement.lang === language,'Language switch');
        check(get('local').textContent.includes(language === 'en' ? 'Neither syncs' : '同期されません'),'Local journal');
        check(get('copy').textContent.includes(language === 'en' ? 'postcards' : '絵はがき'),'Excluded progress');
        check(get('walks').hash === '#'+language+'-02','Guide entry');
        check(rows().length === 29,'Service count');
        const links = [];
        let stops = 0;
        for (const line of rows()) {
            line.querySelector('summary').click();
            const code = line.dataset.code;
            const list = line.querySelectorAll('li');
            if (code === 'JY') check(list.length === 29 && !line.querySelector('a'),'Yamanote loop');
            stops += list.length;
            for (const a of line.querySelectorAll('a')) {
                check(a.hash.startsWith('#'+language+'-'),'Walk language');
                links.push(code+'-'+a.hash.slice(-2));
            }
        }
        check(stops === 531 && links.sort().join() === expected.join(),'Stops or through-service marked for walking');
        overflow();
        get('included').click();
        check(codes() === 'C I M T' && get('lines').querySelectorAll('li').length === 88,'Demo');
        for (const term of ['Otemachi','ŌTEMACHI','大手町']) {
            search(term);
            check(codes() === 'C I M T' && get('lines').querySelectorAll('li.hit').length === 4,'Station search');
        }
        get('extra').click();
        check(!rows().length && !get('empty').hidden,'No matches');
        search('');
        check(rows().length === 25 && !get('lines').querySelector('.both'),'Extra services');
        get('all').click();
        search('新宿');
        check(codes().includes('JY') && !get('lines').querySelector('details[data-code=JY] a'),'Shinjuku walk');
        search('chuo rapid');
        check(codes() === 'JC' && rows()[0].open,'Macron search');
        get('language').click();
        check(codes() === 'JC' && rows()[0].open && get('search').value === 'chuo rapid','Selection retention');
        overflow();
        search('');
    }
    check(!document.querySelector('iframe,form,audio,video'),'Unexpected content');
    check(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'External request');
    document.documentElement.dataset.result = 'passed';
}
require('./offline_browser.cjs')(exercise,'Services',['ServiceData.js','Services.js'],
    'services',process.env.SERVICES_CAPTURE_DIR,['MitaPlatform.png']);
