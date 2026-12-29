'use strict';

// Run against local files only. No remote account or analytics are involved.
async function exercise() {
    const get = id => document.getElementById(id);
    const assert = (value, message) => { if (!value) throw Error(message); };
    const loaded = image => new Promise((resolve, reject) => {
        if (image.complete && image.naturalWidth) resolve();
        else { image.onload = resolve; image.onerror = () => reject(Error('Failed to load ' + image.src)); }
    });
    const tickets = ['02', '09', '11', '13', '15'];
    const renders = new Set();
    assert(get('price').hidden && !get('price').textContent, 'Default must omit prices');
    for (const [index, ticket] of tickets.entries()) {
        get('stations').children[index].click();
        for (const lang of ['en', 'ja']) {
            const image = get('scene');
            assert(document.documentElement.lang === lang, 'Wrong language');
            assert(location.hash === '#' + lang + '-' + ticket, 'Wrong link');
            assert(get('number').textContent.endsWith(ticket), 'Ticket changed');
            assert(get('stations').children[index].getAttribute('aria-pressed') === 'true', 'Lost selection');
            assert(document.querySelectorAll('[aria-pressed=true]').length === 1, 'Duplicate selection');
            assert(get('stops').children[2].textContent === get('station').textContent, 'Wrong transfer');
            assert(/Demo|デモ/.test(get('access').textContent) === (index === 0), 'Wrong edition');
            assert(get('fullScope').textContent.includes('29') && get('fullScope').textContent.includes('16'), 'Scope');
            assert(!document.querySelector('audio, video, iframe, form'), 'Unexpected media or form');
            await loaded(image);
            assert(image.naturalWidth > 900 && image.src === get('large').href && image.alt, 'Missing image');
            renders.add(image.src);
            assert(document.documentElement.scrollWidth <= innerWidth, 'Page overflow');
            get('language').click();
        }
    }
    assert(renders.size === 5, 'Station images reused');
    for (const [code, expected] of [['999','US$9.99'],['1299','US$12.99'],['100','']]) {
        const changed = new Promise(resolve => window.addEventListener('hashchange', resolve, {once:true}));
        location.hash = '#en-11-' + code;
        await changed;
        get('stations').children[0].click();
        for (const lang of ['en','ja']) {
            const label = get('price');
            assert(label.hidden === !expected, 'Unexpected price visibility');
            if (expected) {
                assert(label.textContent.includes(expected) && label.textContent.includes(lang === 'en' ? 'No sale' : '購入不可'), 'Quote');
                assert(label.textContent.split('US$').length === 2, 'Competing quotes');
                assert(location.hash === '#' + lang + '-02-' + code, 'Quote changed during navigation');
            } else assert(!label.textContent, 'Price leaked from earlier view');
            get('language').click();
        }
    }
    for (const [fragment, station] of [['#ja-09','新宿'],['#unknown','Ochanomizu'],['#en-11','Ochanomizu']]) {
        const changed = new Promise(resolve => window.addEventListener('hashchange', resolve, {once:true}));
        location.hash = fragment;
        await changed;
        assert(get('station').textContent === station, 'Guide link');
    }
    await loaded(get('scene'));
    assert(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')), 'External resource');
    document.documentElement.dataset.result = 'passed';
    if (window !== parent) parent.postMessage('passed','*');
}
require('./offline_browser.cjs')(exercise, 'Transfers', ['Transfers.js'], 'transfers', process.env.TRANSFERS_CAPTURE_DIR,
    ['OtemachiChiyoda.png', 'Shinjuku.png', 'Chuo1980.png', 'TokyoArcade.jpg', 'AkasakaStairs.jpg']);
