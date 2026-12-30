'use strict';

const words = {
    period: ['TOKYO   /   OCTOBER 1980', '昭和55年10月　東京'],
    title: ['Where can I ride?', 'どこまで乗れる？'],
    intro: ['Step aboard at Ōtemachi. Compare the free demo with the full game, then look up a line or station below.',
        '大手町から電車に乗ってみよう。無料デモ版と完全版の違いを確認して、路線や駅を検索できます。'],
    photo: ['A Mita train waiting at Ōtemachi, with a passenger reading the paper', '大手町駅に停車する三田線の車内で新聞を読む乗客'],
    free: ['Free demo · Offline solo', '無料デモ版・オフラインの一人プレイ'],
    sample: ['4 services · 8 transfer tickets', '東京の4系統・乗り継ぎ切符8枚'],
    demo: ['Walk between the Marunouchi, Tōzai, Chiyoda and Mita lines at Ōtemachi. You can ride to Tokyo Station, but the walking transfer there needs the full game.',
        '大手町で丸ノ内線・東西線・千代田線・三田線の間を歩いて乗り換えられます。東京駅まで乗車できますが、東京駅での徒歩乗り換えは完全版のみです。'],
    full: ['Full game · One purchase', '完全版・買い切り'],
    complete: ['29 services · 16 transfer tickets', '東京の29系統・乗り継ぎ切符16枚'],
    game: ['Includes the demo routes and adds 25 services. Walk between trains at four more stations — Shinjuku, Ochanomizu, Tokyo and Akasaka-mitsuke. Play every ticket solo.',
        'デモ版の4系統に25系統を追加。新宿・御茶ノ水・東京・赤坂見附でも徒歩で乗り換えられます。すべての切符を一人で楽しめます。'],
    coast: ['Both editions also include the fictional three-station Shiosai Line, separate from Tokyo.',
        '東京の系統数とは別に、どちらの版にも架空の「潮彩線」（全3駅）が含まれます。'],
    guest: ['Sharing a computer?', 'パソコンを共有する場合'],
    local: ['Everyone on one computer login shares the demo journal and one separate full-game Offline guest journal. Neither syncs. Use separate computer logins to keep your journals apart.',
        '同じパソコンの同じユーザーで遊ぶと、デモ版の手帳も、完全版の「オフラインゲスト」の手帳も共用です。両者は別々に保存され、同期されません。個人別に残すにはパソコンのユーザーを分けてください。'],
    transfer: ['Choose which stamps to bring', '引き継ぎたいスタンプを選ぶ'],
    copy: ['Close the demo. With the same computer login, open Travel journal → Copy demo stamps in the full game. Check the recipient and select only your own missing stamps. The originals stay in the demo. Journey totals and postcards stay separate.',
        'デモ版を閉じ、同じパソコンに同じユーザーでログインして完全版の「旅の手帳」→「デモ版のスタンプをコピー」を開きます。コピー先を確認し、未取得の中から自分の分だけ選びます。元のスタンプはデモ版に残ります。乗車回数と絵はがきは引き継げません。'],
    choose: ['Find a service', '路線を探す'],
    walks: ['Preview all five transfers →', '5駅の乗り換えを見る →'],
    help: ['Open a service to see its stops and walking transfers. The full game has 12 subway and 17 other rail services. Branches, local and rapid trains count separately, even where stops overlap.',
        '系統を開くと停車駅と徒歩で乗り換えられる駅が分かります。完全版は地下鉄12系統とその他の鉄道17系統。停車駅が重なる区間も、支線・各駅停車・快速を別に数えます。'],
    search: ['Search lines and stops in English or Japanese', '路線名・駅名を日本語または英語で検索'],
    hint: ['Try Otemachi or 新宿', '例　大手町、Shinjuku'],
    filters: ['Show services by edition', '版で絞り込む'],
    all: ['All 29', '全29系統'], included: ['Demo 4', 'デモ版 4'], extra: ['Added 25', '追加 25'],
    empty: ['No matches. Try another spelling or select All 29.', '該当する系統がありません。表記を変えるか「全29系統」を選んでください。'],
    both: ['Both editions', '両方の版'], only: ['Full game', '完全版のみ'],
    loop: ['Loop', '環状運転'], walk: ['Walk', '徒歩乗換'],
    limits: ['Local preview · This guide covers solo travel in the October 1980 reconstruction. Steam sign-in, syncing for Steam profiles and online play still need live testing.',
        'ローカル試作版・昭和55年10月を再現したゲームの一人旅ガイドです。Steamへのログイン、Steamアカウントの同期、オンラインプレイは実環境での検証前です。']
};

// Only these station and service pairs have a continuous walk in the game.
// The linked ticket illustrates the station, even if it uses a different line.
const walks = new Map([
    ['大手町', ['02','M','T','C','I']], ['新宿', ['09','M','S']],
    ['御茶ノ水', ['11','JC','JB']], ['東京', ['13','M','JO']], ['赤坂見附', ['15','G','M']]
]);
const get = id => document.getElementById(id);
const element = (type, text) => {
    const node = document.createElement(type);
    node.textContent = text;
    return node;
};
let lang = location.hash === '#ja' ? 'ja' : 'en';
let filter = 'all';
const label = key => words[key][lang === 'ja' ? 1 : 0];
const fold = name => name.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '')
    .normalize('NFC').replace(/[\s/‐‑–-]/g,'').replaceAll('ヶ','ケ');

function row(service, hits, expanded) {
    const {code, stops, demo, circular} = service;
    const line = document.createElement('details');
    line.dataset.code = code;
    line.style.setProperty('--line', service.color);
    line.open = expanded;
    const header = document.createElement('summary');
    const terminals = circular ? label('loop') : stops[0][lang]+' — '+stops[stops.length-1][lang];
    const stations = element('span', terminals+' · '+stops.length+(lang === 'ja' ? '駅' : ' stops'));
    stations.className = 'endpoint';
    const badge = element('span', label(demo ? 'both' : 'only'));
    badge.className = demo ? 'tag both' : 'tag';
    header.append(element('strong', service[lang]), stations, badge);
    const list = document.createElement('ol');
    for (const stop of stops) {
        const item = element('li', stop[lang]);
        const other = lang === 'ja' ? 'en' : 'ja';
        const secondary = element('small',stop[other]);
        secondary.lang = other;
        item.append(secondary);
        if (hits.has(stop)) item.className = 'hit';
        const walk = walks.get(stop.ja);
        if (walk && walk.includes(code)) {
            const link = element('a', label('walk')+' · '+label(walk[0] === '02' ? 'both' : 'only')+' →');
            link.href = 'Transfers.html#'+lang+'-'+walk[0];
            item.append(link);
        }
        list.append(item);
    }
    line.append(header, list);
    return line;
}

function render(retain = false) {
    const query = fold(get('search').value);
    const open = new Set([...get('lines').querySelectorAll('details[open]')].map(node => node.dataset.code));
    const matches = item => fold(item.ja).includes(query) || fold(item.en).includes(query);
    const lines = [];
    for (const service of window.NSJ_SERVICES) {
        if (filter !== 'all' && service.demo !== (filter === 'included')) continue;
        const hits = new Set(query ? service.stops.filter(matches) : []);
        if (!hits.size && !matches(service)) continue;
        lines.push(row(service, hits, retain ? open.has(service.code) : false));
    }
    if (!retain && query && lines.length === 1) lines[0].open = true;
    get('lines').replaceChildren(...lines);
    get('empty').hidden = lines.length !== 0;
    get('count').textContent = lang === 'ja' ? lines.length+'系統' : lines.length+(lines.length === 1 ? ' service' : ' services');
}

function localize() {
    document.documentElement.lang = lang;
    document.title = 'Next Station Japan · '+label('title');
    for (const id of Object.keys(words)) {
        if (get(id) && !['search','filters','photo'].includes(id)) get(id).textContent = label(id);
    }
    const other = lang === 'ja' ? 'en' : 'ja';
    get('language').lang = other;
    get('language').textContent = other === 'ja' ? '日本語' : 'English';
    get('search').placeholder = label('hint');
    for (const id of ['search','filters']) get(id).setAttribute('aria-label',label(id));
    get('photo').alt = label('photo');
    get('walks').href = 'Transfers.html#'+lang+'-02';
    render(true);
}

get('language').onclick = () => {
    lang = lang === 'ja' ? 'en' : 'ja';
    localize();
};
for (const button of get('filters').children) {
    button.onclick = () => {
        filter = button.id;
        for (const option of get('filters').children) option.setAttribute('aria-pressed',String(option === button));
        render();
    };
}
get('search').addEventListener('input', () => render());
localize();
