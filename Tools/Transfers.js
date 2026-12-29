'use strict';

const copy = {
  period: ['TOKYO    /    OCTOBER 1980', '昭和55年10月　東京'],
  title: ['Five places to change trains', '乗り換えて歩く、東京の五駅'],
  lede: ['Choose a transfer to preview. You can ride through Tokyo Station in the demo. Changing there on foot takes the full game.',
    '乗り換えの例を選んでください。デモ版でも東京駅まで乗車できます。東京駅で徒歩で乗り換えられるのは完全版です。'],
  demo: ['Free demo', '無料デモ版'],
  freeScope: ['4 Tokyo services · 8 transfer tickets', '東京の4系統・乗り継ぎ切符8枚'],
  included: ['Use tickets 01–08 to change between four subway lines at Ōtemachi. Both editions also include the fictional Shiosai Line, counted separately.',
    '切符01～08で大手町の地下鉄4路線を乗り換えられます。東京の系統数とは別に、架空の「潮彩線」も両方の版に含まれます。'],
  game: ['Full game · One purchase', '完全版・買い切り'],
  fullScope: ['29 Tokyo services · 16 transfer tickets', '東京の29系統・乗り継ぎ切符16枚'],
  more: ['Adds four interchanges and tickets 09–16. Ride freely without a ticket objective, too. The 29 include 12 subway and 17 other rail services. Local and rapid trains count separately.',
    '乗換駅が4駅、切符が8枚（09～16）増えます。目的地を決めずに乗ることもできます。地下鉄12系統とその他の鉄道17系統で、各駅停車と快速は別々に数えます。'],
  copy: ['Use the same computer and login. In the full game, open Travel journal → Copy demo stamps. Check the current profile before copying your stamps. In this offline build they stay in that local profile. The demo keeps its originals. Journey counts and postcards stay separate.',
    'スタンプを引き継ぐには、同じパソコンに同じユーザーでログインして完全版を開きます。「旅の手帳」→「デモ版のスタンプをコピー」でコピー先を確認し、自分のスタンプだけを選びます。このオフライン版では現在のローカルプロフィールに保存されます。デモ版の記録は残ります。乗車回数や絵はがきは移りません。'],
  limits: ['Solo offline play. In-game views from development builds. Station layouts and scenery include period estimates.',
    'オフラインの一人プレイ。画面は開発中のものです。駅の構造や風景には当時を想定した表現を含みます。'],
  edition: ['Internal preview', '内部試用版']
};

const trips = [
  {ticket:'02', color:'#419769', image:'OtemachiChiyoda.png',
    en:['Tokyo','Ōtemachi','Hibiya','Follow the green rings through the Ōtemachi Building passage. Find track 5 and stay on the Chiyoda train past Nijūbashimae.', 'Stairs and transfer signs on the Chiyoda platform'],
    ja:['東京','大手町','日比谷','緑の丸印をたどって大手町ビルの通路へ。千代田線の5番線から乗り、二重橋前の次の日比谷で降ります。','千代田線ホームの階段と乗り換え案内']},
  {ticket:'09', color:'#b54331', image:'Shinjuku.png',
    en:['Nakano-sakaue','Shinjuku','Akebonobashi','Leave the Marunouchi Line through the west gates. Walk past the taxi rank and look for the 新線 (New Line) gates to reach the Shinjuku Line.', 'Shinjuku Line platform with tiled pillars'],
    ja:['中野坂上','新宿','曙橋','丸ノ内線の西口改札を出て、タクシー乗り場の脇を歩きます。「新線」の改札を目印に新宿線のホームへ。','タイル張りの柱が並ぶ新宿線ホーム']},
  {ticket:'11', color:'#d77b25', image:'Chuo1980.png',
    en:['Suidōbashi','Ochanomizu','Kanda','Step off the yellow local. Cross the island platform to the orange rapid and take a window seat for the ride to Kanda.', 'Orange Chūō Rapid train on the open-air platform at Ochanomizu'],
    ja:['水道橋','御茶ノ水','神田','黄色い各駅停車を降りると、ホームの向かいはオレンジ色の快速。窓際に座って神田までの景色を楽しみましょう。','御茶ノ水駅のホームに停車中の中央線快速']},
  {ticket:'13', color:'#3978a0', image:'TokyoArcade.jpg',
    en:['Ōtemachi','Tokyo','Shimbashi','Walk past the display-only shop windows and take the escalator down. Five floors underground, look for the blue train to Shimbashi.', 'Shops and passengers in the underground Tokyo Station passage'],
    ja:['大手町','東京','新橋','地下街の飾り窓を眺めながら、エスカレーターを下ります。地下5階で新橋へ向かう青い電車を見つけましょう。','東京駅の地下通路に並ぶ店舗と乗客']},
  {ticket:'15', color:'#e4b440', image:'AkasakaStairs.jpg',
    en:['Kokkai-gijidōmae','Akasaka-mitsuke','Aoyama-itchōme','Stay on the upper platform. Walk between the tiled pillars from the red Marunouchi train to the gold Ginza train bound for Shibuya.', 'Red and gold trains on opposite faces of the same island'],
    ja:['国会議事堂前','赤坂見附','青山一丁目','上の階のホームで乗り換えます。赤い丸ノ内線を降りてタイル張りの柱の間を抜けると、向かいは渋谷行きの銀座線です。','同じホームの両側に停車する丸ノ内線と銀座線の電車']}
];

const byId = id => document.getElementById(id);
let language = 'en';
let selected = 2;
let priceId;
const proposals = {999:'US$9.99', 1299:'US$12.99'};

// The address contains the language, example ticket and optional research price.
function fromLink() {
  const match = /^#(en|ja)-(02|09|11|13|15)(?:-(999|1299))?$/.exec(location.hash);
  language = match ? match[1] : 'en';
  priceId = match?.[3];
  selected = match ? trips.findIndex(trip => trip.ticket === match[2]) : 2;
  translate();
}

function address() {
  history.replaceState(null, '', '#' + language + '-' + trips[selected].ticket + (priceId ? '-' + priceId : ''));
}

function choose(index) {
  selected = index;
  const japanese = language === 'ja';
  const trip = trips[index];
  const [origin, station, destination, journey, alt] = trip[language];
  for (const [i, button] of Array.from(byId('stations').children).entries()) {
    button.setAttribute('aria-pressed', String(i === index));
  }
  byId('number').textContent = (japanese ? '切符 ' : 'Ticket ') + trip.ticket;
  byId('access').textContent = index === 0
    ? (japanese ? 'デモ版・完全版' : 'Demo & full game')
    : (japanese ? '完全版のみ' : 'Full game only');
  byId('station').textContent = station;
  byId('journey').textContent = journey;
  byId('scene').alt = alt;
  byId('scene').src = byId('large').href = '../Docs/' + trip.image;
  byId('stops').replaceChildren();
  for (const stop of [origin, station, destination]) {
    if (byId('stops').childNodes.length) {
      const arrow = document.createElement('b');
      arrow.textContent = ' → ';
      byId('stops').append(arrow);
    }
    const label = document.createElement('span');
    label.textContent = stop;
    byId('stops').append(label);
  }
}

function translate() {
  const japanese = language === 'ja';
  document.documentElement.lang = language;
  for (const [id, labels] of Object.entries(copy)) byId(id).textContent = labels[Number(japanese)];
  const quote = proposals[priceId];
  byId('price').hidden = !quote;
  byId('price').textContent = !quote ? '' : japanese
    ? '仮の価格 ' + quote + '（買い切り・購入不可）'
    : 'Research only · ' + quote + ' once · No sale';
  document.title = 'Next Station Japan · ' + byId('title').textContent;
  byId('language').lang = japanese ? 'en' : 'ja';
  byId('language').textContent = japanese ? 'English' : '日本語';
  const nav = byId('stations');
  nav.setAttribute('aria-label', japanese ? '乗換駅' : 'Interchanges');
  nav.replaceChildren();
  for (const [i, trip] of trips.entries()) {
    const button = document.createElement('button');
    const caption = document.createElement('span');
    caption.textContent = japanese ? (i ? '完全版' : 'デモ版・完全版') : (i ? 'Full game' : 'Demo & full');
    button.style.setProperty('--stripe', trip.color);
    button.append(caption, trip[language][1]);
    button.onclick = () => { choose(i); address(); };
    nav.append(button);
  }
  choose(selected);
}
byId('language').onclick = () => {language = language === 'en' ? 'ja' : 'en'; translate(); address();};
window.addEventListener('hashchange', fromLink);
fromLink();
