"""Build Tokyo1980.txt from the Japanese MLIT 2024 N02 zip (CC BY 4.0).
Run from the checkout root. Input zip and attribution are documented in Docs/Tokyo1980.md.
Curated stopping patterns are for the city in October 1980. Positions use a modern
reference, so these are approximate route kilometres, never a historical survey.
"""
import heapq
import json
import math
from pathlib import Path
import sys
import zipfile
from collections import defaultdict

# (route id, Japanese, English, line colour, geography, ordered calls)
# Network IDs are internal only. The first character of a station flag indicates
# daylight running (+). A caret marks a station on a separate side platform.
routes = [
('M','丸ノ内線','Marunouchi','cf3431','4号線丸ノ内線',
 '池袋 新大塚^ 茗荷谷+^ 後楽園+^ 本郷三丁目^ 御茶ノ水^ 淡路町^ 大手町^ 東京 銀座 霞ケ関 国会議事堂前^ 赤坂見附 四ツ谷+^ 四谷三丁目^ 新宿御苑前^ 新宿三丁目 新宿 中野坂上 新中野^ 東高円寺^ 新高円寺^ 南阿佐ケ谷^ 荻窪'),
('G','銀座線','Ginza','e89521','3号線銀座線',
 '浅草 田原町^ 稲荷町^ 上野^ 上野広小路^ 末広町^ 神田 三越前 日本橋 京橋 銀座 新橋 虎ノ門^ 赤坂見附 青山一丁目^ 外苑前^ 表参道 渋谷+^'),
('H','日比谷線','Hibiya','899697','2号線日比谷線',
 '北千住+ 南千住+^ 三ノ輪 入谷^ 上野^ 仲御徒町 秋葉原^ 小伝馬町^ 人形町^ 茅場町^ 八丁堀 築地^ 東銀座 銀座 日比谷 霞ケ関 神谷町 六本木^ 広尾^ 恵比寿^ 中目黒+'),
('T','東西線','Tōzai','1e9eba','5号線東西線',
 '中野+ 落合 高田馬場 早稲田^ 神楽坂^ 飯田橋 九段下^ 竹橋^ 大手町 日本橋 茅場町 門前仲町^ 木場 東陽町 南砂町 西葛西+^ 葛西+^ 浦安+^ 行徳+^ 原木中山+^ 西船橋+'),
('C','千代田線','Chiyoda','169569','9号線千代田線',
 '綾瀬+ 北千住 町屋^ 西日暮里^ 千駄木^ 根津^ 湯島 新御茶ノ水 大手町 二重橋前 日比谷 霞ケ関 国会議事堂前 赤坂 乃木坂 表参道 明治神宮前 代々木公園 代々木上原+'),
('Y','有楽町線','Yūrakuchō','b59b52','8号線有楽町線',
 '池袋 東池袋 護国寺 江戸川橋 飯田橋 市ケ谷 麹町^ 永田町 桜田門 有楽町 銀座一丁目^ 新富町^'),
('Z','半蔵門線','Hanzōmon','8965a1','11号線半蔵門線',
 '渋谷 表参道 青山一丁目 永田町'),
('A','浅草線','Asakusa','d75c60','1号線浅草線',
 '西馬込^ 馬込 中延 戸越 五反田 高輪台 泉岳寺 三田^ 大門^ 新橋^ 東銀座^ 宝町^ 江戸橋^ 人形町 東日本橋^ 浅草橋 蔵前^ 浅草^ 本所吾妻橋^ 押上'),
('I','三田線','Mita','226aae','6号線三田線',
 '三田 芝公園 御成門 内幸町 日比谷 大手町 神保町 水道橋^ 春日^ 白山 千石 巣鴨 西巣鴨 新板橋 板橋区役所前 板橋本町^ 本蓮沼^ 志村坂上 志村三丁目+ 蓮根+ 西台+ 高島平+ 新高島平+ 西高島平+^'),
('S','新宿線','Shinjuku','8da644','10号線新宿線',
 '新宿 新宿三丁目 曙橋^ 市ヶ谷 九段下 神保町 小川町 岩本町 馬喰横山 浜町 森下 菊川 住吉^ 西大島 大島 東大島+^'),
('Mb','丸ノ内線分岐線','Hōnanchō branch','cf3431','4号線丸ノ内線分岐線',
 '中野坂上 中野新橋^ 中野富士見町^ 方南町'),
('Cb','千代田線支線','Kita-ayase branch','169569','9号線千代田線',
 '綾瀬+ 北綾瀬+'),
('JY','山手線','Yamanote','7caa3e','山手線 東北線 東海道線',
 '東京 神田 秋葉原 御徒町 上野 鶯谷 日暮里 西日暮里 田端 駒込 巣鴨 大塚 池袋 目白 高田馬場 新大久保 新宿 代々木 原宿 渋谷 恵比寿 目黒 五反田 大崎 品川 田町 浜松町 新橋 有楽町 東京'),
('JC','中央線 快速','Chūō Rapid','ed652c','中央線 東北線',
 '東京 神田 御茶ノ水 四ツ谷 新宿 中野 高円寺 阿佐ケ谷 荻窪 西荻窪 吉祥寺 三鷹 武蔵境 東小金井 武蔵小金井 国分寺 西国分寺 国立 立川 日野 豊田 八王子 西八王子 高尾'),
('JB','中央・総武線','Chūō–Sōbu Local','dfb324','中央線 総武線',
 '三鷹 吉祥寺 西荻窪 荻窪 阿佐ケ谷 高円寺 中野 東中野 大久保 新宿 代々木 千駄ケ谷 信濃町 四ツ谷 市ケ谷 飯田橋 水道橋 御茶ノ水 秋葉原 浅草橋 両国 錦糸町 亀戸 平井 新小岩 小岩 市川 本八幡 下総中山 西船橋 船橋 津田沼 幕張 新検見川 稲毛 西千葉 千葉'),
('JK','京浜東北・根岸線','Keihin–Tōhoku / Negishi','38a4c7','東北線 東海道線 根岸線',
 '大宮 与野 北浦和 浦和 南浦和 蕨 西川口 川口 赤羽 東十条 王子 上中里 田端 西日暮里 日暮里 鶯谷 上野 御徒町 秋葉原 神田 東京 有楽町 新橋 浜松町 田町 品川 大井町 大森 蒲田 川崎 鶴見 新子安 東神奈川 横浜 桜木町 関内 石川町 山手 根岸 磯子 新杉田 洋光台 港南台 本郷台 大船'),
('JA','赤羽線','Akabane','dfb324','赤羽線','池袋 板橋 十条 赤羽'),
('JO','横須賀・総武快速線','Yokosuka / Sōbu Rapid','395888','総武線 東海道線 横須賀線',
 '千葉 津田沼 船橋 市川 新小岩 錦糸町 馬喰町- 新日本橋- 東京- 新橋- 品川 新川崎 横浜 保土ケ谷 東戸塚 戸塚 大船 北鎌倉 鎌倉 逗子 東逗子 田浦 横須賀 衣笠 久里浜'),
('JT','東海道線','Tōkaidō','e78530','東海道線',
 '東京 新橋 品川 川崎 横浜 戸塚 大船 藤沢 辻堂 茅ケ崎 平塚 大磯 二宮 国府津 鴨宮 小田原 早川 根府川 真鶴 湯河原 熱海'),
('JJ','常磐線 快速','Jōban Rapid','178779','東北線 常磐線','上野 日暮里 三河島 南千住 北千住 松戸 柏 我孫子 天王台 取手'),
('JL','常磐線 各駅停車','Jōban Local','15916c','常磐線','綾瀬 亀有 金町 松戸 北松戸 馬橋 新松戸 北小金 南柏 柏 北柏 我孫子'),
('JN','南武線','Nambu','e3b238','南武線','川崎 尻手 矢向 鹿島田 平間 向河原 武蔵小杉 武蔵中原 武蔵新城 武蔵溝ノ口 津田山 久地 宿河原 登戸 中野島 稲田堤 矢野口 稲城長沼 南多摩 府中本町 分倍河原 谷保 矢川 西国立 立川'),
('JM','武蔵野線','Musashino','dc652e','武蔵野線','府中本町 北府中 西国分寺 新小平- 新秋津 東所沢 新座 北朝霞 西浦和 南浦和 東浦和 東川口 南越谷 吉川 三郷 南流山 新松戸 新八柱- 市川大野 船橋法典 西船橋'),
('JH','横浜線','Yokohama','93ae4f','横浜線','東神奈川 大口 菊名 新横浜 小机 鴨居 中山 十日市場 長津田 成瀬 町田 淵野辺 矢部 相模原 橋本 相原 片倉 八王子'),
('JE','青梅線','Ōme','df672c','青梅線','立川 西立川 東中神 中神 昭島 拝島 牛浜 福生 羽村 小作 河辺 東青梅 青梅 宮ノ平 日向和田 石神前 二俣尾 軍畑 沢井 御嶽 川井 古里 鳩ノ巣 白丸 奥多摩'),
('JI','五日市線','Itsukaichi','dd6b32','五日市線','拝島 熊川 東秋留 西秋留 武蔵引田 武蔵増戸 武蔵五日市'),
('JU','東北本線','Tōhoku Main','488f5d','東北線','上野 尾久 赤羽 浦和 大宮 蓮田 白岡 久喜 栗橋 古河 野木 間々田 小山'),
('JX','八高線','Hachikō','c76035','八高線','八王子 北八王子 小宮 拝島 東福生 箱根ケ崎 金子 東飯能 高麗川'),
('JTk','高崎線','Takasaki','488f5d','東北線 高崎線','上野 尾久 赤羽 浦和 大宮 宮原 上尾 桶川 北本 鴻巣 吹上 行田 熊谷 籠原 深谷 岡部 本庄 神保原 新町 倉賀野 高崎'),
]

# The 1980 names below remain in the exported data. Aliases only locate modern coordinates.
aliases = {'江戸橋':'日本橋','西秋留':'秋川'}
def xy(point):
    return (round((point[0]-139.765)*90500),round((point[1]-35.682)*110960))

def path_length(edges,start,goal):
    best={start:0}
    queue=[(0,start)]
    while queue:
        cost,u=heapq.heappop(queue)
        if cost>best[u]:continue
        if u==goal:return round(cost)
        for v,w in edges[u].items():
            if cost+w<best.get(v,1e9):
                best[v]=cost+w
                heapq.heappush(queue,(cost+w,v))
    return None

def network(source):
    with zipfile.ZipFile(source) as data:
        def load(name):
            return json.loads(data.read('UTF-8/N02-24_'+name+'.geojson'))['features']
        rail,stations=load('RailroadSection'),load('Station')
    for code,jp,en,colour,lines,calls in routes:
        surface=code.startswith('J')
        lines=lines.split()
        def matching(features):
            for f in features:
                p=f['properties']
                if p['N02_003'] in lines and (not surface or p['N02_004']=='東日本旅客鉄道'):
                    yield p,list(map(xy,f['geometry']['coordinates']))
        edges=defaultdict(dict)
        def link(u,v):
            edges[u][v]=edges[v][u]=math.dist(u,v)
        for p,points in matching(rail):
            for a,b in zip(points,points[1:]):link(a,b)
        loc={}
        for p,points in matching(stations):
            name=p['N02_005']
            if name in loc:continue
            a,b=points[0],points[-1]
            center=tuple(round((s+t)/2) for s,t in zip(a,b))
            link(a,center)
            link(center,b)
            loc[name]=center
        prev=None
        yield f'@{code}|{jp}|{en}|{colour}'
        for item in calls.split():
            name=item.rstrip('-+^')
            point=loc[aliases.get(name,name).replace('ケ','ヶ')]
            flags=('D' if '+' in item or surface and '-' not in item else 'U')+('S' if '^' in item else 'I')
            length=0
            if prev:
                length=path_length(edges,prev,point)
                direct=math.dist(prev,point)
                if not length or length>direct*2.1:
                    print('Estimated',code,origin,name,length,round(direct))
                    length=round(direct*1.075)
            yield f'{name}|{readings[name]}|{point[0]}|{point[1]}|{flags}|{length}'
            prev,origin=point,name

readings={
    '市ヶ谷':'Ichigaya','北八王子':'Kita-hachiōji','小宮':'Komiya','東福生':'Higashi-fussa',
    '箱根ケ崎':'Hakonegasaki','金子':'Kaneko','東飯能':'Higashi-hannō','高麗川':'Komagawa',
    '宮原':'Miyahara','上尾':'Ageo','桶川':'Okegawa','北本':'Kitamoto','鴻巣':'Kōnosu',
    '吹上':'Fukiage','行田':'Gyōda','熊谷':'Kumagaya','籠原':'Kagohara','深谷':'Fukaya',
    '岡部':'Okabe','本庄':'Honjō','神保原':'Jimbohara','新町':'Shimmachi','倉賀野':'Kuragano','高崎':'Takasaki',
    '池袋':'Ikebukuro', '新大塚':'Shin-ōtsuka', '茗荷谷':'Myōgadani', '後楽園':'Kōrakuen',
    '本郷三丁目':'Hongō-sanchōme', '御茶ノ水':'Ochanomizu', '淡路町':'Awajichō', '大手町':'Ōtemachi',
    '東京':'Tokyo', '銀座':'Ginza', '霞ケ関':'Kasumigaseki', '国会議事堂前':'Kokkai-gijidōmae',
    '赤坂見附':'Akasaka-mitsuke', '四ツ谷':'Yotsuya', '四谷三丁目':'Yotsuya-sanchōme', '新宿御苑前':'Shinjuku-gyoemmae',
    '新宿三丁目':'Shinjuku-sanchōme', '新宿':'Shinjuku', '中野坂上':'Nakano-sakaue', '新中野':'Shin-nakano',
    '東高円寺':'Higashi-kōenji', '新高円寺':'Shin-kōenji', '南阿佐ケ谷':'Minami-asagaya', '荻窪':'Ogikubo',
    '浅草':'Asakusa', '田原町':'Tawaramachi', '稲荷町':'Inarichō', '上野':'Ueno',
    '上野広小路':'Ueno-hirokoji', '末広町':'Suehirochō', '神田':'Kanda', '三越前':'Mitsukoshimae',
    '日本橋':'Nihombashi', '京橋':'Kyōbashi', '新橋':'Shimbashi', '虎ノ門':'Toranomon',
    '青山一丁目':'Aoyama-itchōme', '外苑前':'Gaiemmae', '表参道':'Omote-sandō', '渋谷':'Shibuya',
    '北千住':'Kita-senju', '南千住':'Minami-senju', '三ノ輪':'Minowa', '入谷':'Iriya',
    '仲御徒町':'Naka-okachimachi', '秋葉原':'Akihabara', '小伝馬町':'Kodemmachō', '人形町':'Ningyōchō',
    '茅場町':'Kayabachō', '八丁堀':'Hatchōbori', '築地':'Tsukiji', '東銀座':'Higashi-ginza',
    '日比谷':'Hibiya', '神谷町':'Kamiyachō', '六本木':'Roppongi', '広尾':'Hiro-o',
    '恵比寿':'Ebisu', '中目黒':'Naka-meguro', '中野':'Nakano', '落合':'Ochiai',
    '高田馬場':'Takadanobaba', '早稲田':'Waseda', '神楽坂':'Kagurazaka', '飯田橋':'Iidabashi',
    '九段下':'Kudanshita', '竹橋':'Takebashi', '門前仲町':'Monzen-nakachō', '木場':'Kiba',
    '東陽町':'Tōyōchō', '南砂町':'Minami-sunamachi', '西葛西':'Nishi-kasai', '葛西':'Kasai',
    '浦安':'Urayasu', '行徳':'Gyōtoku', '原木中山':'Baraki-nakayama', '西船橋':'Nishi-funabashi',
    '綾瀬':'Ayase', '町屋':'Machiya', '西日暮里':'Nishi-nippori', '千駄木':'Sendagi',
    '根津':'Nezu', '湯島':'Yushima', '新御茶ノ水':'Shin-ochanomizu', '二重橋前':'Nijūbashimae',
    '赤坂':'Akasaka', '乃木坂':'Nogizaka', '明治神宮前':'Meiji-jingūmae', '代々木公園':'Yoyogi-kōen',
    '代々木上原':'Yoyogi-uehara', '東池袋':'Higashi-ikebukuro', '護国寺':'Gokokuji', '江戸川橋':'Edogawabashi',
    '市ケ谷':'Ichigaya', '麹町':'Kōjimachi', '永田町':'Nagatachō', '桜田門':'Sakuradamon',
    '有楽町':'Yūrakuchō', '銀座一丁目':'Ginza-itchōme', '新富町':'Shintomichō', '西馬込':'Nishi-magome',
    '馬込':'Magome', '中延':'Nakanobu', '戸越':'Togoshi', '五反田':'Gotanda',
    '高輪台':'Takanawadai', '泉岳寺':'Sengakuji', '三田':'Mita', '大門':'Daimon',
    '宝町':'Takarachō', '江戸橋':'Edobashi', '東日本橋':'Higashi-nihombashi', '浅草橋':'Asakusabashi',
    '蔵前':'Kuramae', '本所吾妻橋':'Honjo-azumabashi', '押上':'Oshiage', '芝公園':'Shiba-kōen',
    '御成門':'Onarimon', '内幸町':'Uchisaiwaichō', '神保町':'Jimbōchō', '水道橋':'Suidōbashi',
    '春日':'Kasuga', '白山':'Hakusan', '千石':'Sengoku', '巣鴨':'Sugamo',
    '西巣鴨':'Nishi-sugamo', '新板橋':'Shin-itabashi', '板橋区役所前':'Itabashi-kuyakushomae', '板橋本町':'Itabashi-honchō',
    '本蓮沼':'Motohasunuma', '志村坂上':'Shimura-sakaue', '志村三丁目':'Shimura-sanchōme', '蓮根':'Hasune',
    '西台':'Nishidai', '高島平':'Takashimadaira', '新高島平':'Shin-takashimadaira', '西高島平':'Nishi-takashimadaira',
    '曙橋':'Akebonobashi', '小川町':'Ogawamachi', '岩本町':'Iwamotochō', '馬喰横山':'Bakuro-yokoyama',
    '浜町':'Hamachō', '森下':'Morishita', '菊川':'Kikukawa', '住吉':'Sumiyoshi',
    '西大島':'Nishi-ōjima', '大島':'Ōjima', '東大島':'Higashi-ōjima', '中野新橋':'Nakano-shimbashi',
    '中野富士見町':'Nakano-fujimichō', '方南町':'Hōnanchō', '北綾瀬':'Kita-ayase', '御徒町':'Okachimachi',
    '鶯谷':'Uguisudani', '日暮里':'Nippori', '田端':'Tabata', '駒込':'Komagome',
    '大塚':'Ōtsuka', '目白':'Mejiro', '新大久保':'Shin-ōkubo', '代々木':'Yoyogi',
    '原宿':'Harajuku', '目黒':'Meguro', '大崎':'Ōsaki', '品川':'Shinagawa',
    '田町':'Tamachi', '浜松町':'Hamamatsuchō', '高円寺':'Kōenji', '阿佐ケ谷':'Asagaya',
    '西荻窪':'Nishi-ogikubo', '吉祥寺':'Kichijōji', '三鷹':'Mitaka', '武蔵境':'Musashi-sakai',
    '東小金井':'Higashi-koganei', '武蔵小金井':'Musashi-koganei', '国分寺':'Kokubunji', '西国分寺':'Nishi-kokubunji',
    '国立':'Kunitachi', '立川':'Tachikawa', '日野':'Hino', '豊田':'Toyoda',
    '八王子':'Hachiōji', '西八王子':'Nishi-hachiōji', '高尾':'Takao', '東中野':'Higashi-nakano',
    '大久保':'Ōkubo', '千駄ケ谷':'Sendagaya', '信濃町':'Shinanomachi', '両国':'Ryōgoku',
    '錦糸町':'Kinshichō', '亀戸':'Kameido', '平井':'Hirai', '新小岩':'Shin-koiwa',
    '小岩':'Koiwa', '市川':'Ichikawa', '本八幡':'Moto-yawata', '下総中山':'Shimōsa-nakayama',
    '船橋':'Funabashi', '津田沼':'Tsudanuma', '幕張':'Makuhari', '新検見川':'Shin-kemigawa',
    '稲毛':'Inage', '西千葉':'Nishi-chiba', '千葉':'Chiba', '大宮':'Ōmiya',
    '与野':'Yono', '北浦和':'Kita-urawa', '浦和':'Urawa', '南浦和':'Minami-urawa',
    '蕨':'Warabi', '西川口':'Nishi-kawaguchi', '川口':'Kawaguchi', '赤羽':'Akabane',
    '東十条':'Higashi-jūjō', '王子':'Ōji', '上中里':'Kami-nakazato', '大井町':'Ōimachi',
    '大森':'Ōmori', '蒲田':'Kamata', '川崎':'Kawasaki', '鶴見':'Tsurumi',
    '新子安':'Shin-koyasu', '東神奈川':'Higashi-kanagawa', '横浜':'Yokohama', '桜木町':'Sakuragichō',
    '関内':'Kannai', '石川町':'Ishikawachō', '山手':'Yamate', '根岸':'Negishi',
    '磯子':'Isogo', '新杉田':'Shin-sugita', '洋光台':'Yōkōdai', '港南台':'Kōnandai',
    '本郷台':'Hongōdai', '大船':'Ōfuna', '板橋':'Itabashi', '十条':'Jūjō',
    '馬喰町':'Bakurochō', '新日本橋':'Shin-nihombashi', '新川崎':'Shin-kawasaki', '保土ケ谷':'Hodogaya',
    '東戸塚':'Higashi-totsuka', '戸塚':'Totsuka', '北鎌倉':'Kita-kamakura', '鎌倉':'Kamakura',
    '逗子':'Zushi', '東逗子':'Higashi-zushi', '田浦':'Taura', '横須賀':'Yokosuka',
    '衣笠':'Kinugasa', '久里浜':'Kurihama', '藤沢':'Fujisawa', '辻堂':'Tsujidō',
    '茅ケ崎':'Chigasaki', '平塚':'Hiratsuka', '大磯':'Ōiso', '二宮':'Ninomiya',
    '国府津':'Kōzu', '鴨宮':'Kamonomiya', '小田原':'Odawara', '早川':'Hayakawa',
    '根府川':'Nebukawa', '真鶴':'Manazuru', '湯河原':'Yugawara', '熱海':'Atami',
    '三河島':'Mikawashima', '松戸':'Matsudo', '柏':'Kashiwa', '我孫子':'Abiko',
    '天王台':'Tennōdai', '取手':'Toride', '亀有':'Kameari', '金町':'Kanamachi',
    '北松戸':'Kita-matsudo', '馬橋':'Mabashi', '新松戸':'Shin-matsudo', '北小金':'Kita-kogane',
    '南柏':'Minami-kashiwa', '北柏':'Kita-kashiwa', '尻手':'Shitte', '矢向':'Yakō',
    '鹿島田':'Kashimada', '平間':'Hirama', '向河原':'Mukaigawara', '武蔵小杉':'Musashi-kosugi',
    '武蔵中原':'Musashi-nakahara', '武蔵新城':'Musashi-shinjō', '武蔵溝ノ口':'Musashi-mizonokuchi', '津田山':'Tsudayama',
    '久地':'Kuji', '宿河原':'Shukugawara', '登戸':'Noborito', '中野島':'Nakanoshima',
    '稲田堤':'Inadazutsumi', '矢野口':'Yanokuchi', '稲城長沼':'Inagi-naganuma', '南多摩':'Minami-tama',
    '府中本町':'Fuchūhommachi', '分倍河原':'Bubaigawara', '谷保':'Yaho', '矢川':'Yagawa',
    '西国立':'Nishi-kunitachi', '北府中':'Kita-fuchū', '新小平':'Shin-kodaira', '新秋津':'Shin-akitsu',
    '東所沢':'Higashi-tokorozawa', '新座':'Niiza', '北朝霞':'Kita-asaka', '西浦和':'Nishi-urawa',
    '東浦和':'Higashi-urawa', '東川口':'Higashi-kawaguchi', '南越谷':'Minami-koshigaya', '吉川':'Yoshikawa',
    '三郷':'Misato', '南流山':'Minami-nagareyama', '新八柱':'Shin-yahashira', '市川大野':'Ichikawa-ōno',
    '船橋法典':'Funabashihōten', '大口':'Ōguchi', '菊名':'Kikuna', '新横浜':'Shin-yokohama',
    '小机':'Kozukue', '鴨居':'Kamoi', '中山':'Nakayama', '十日市場':'Tōkaichiba',
    '長津田':'Nagatsuta', '成瀬':'Naruse', '町田':'Machida', '淵野辺':'Fuchinobe',
    '矢部':'Yabe', '相模原':'Sagamihara', '橋本':'Hashimoto', '相原':'Aihara',
    '片倉':'Katakura', '西立川':'Nishi-tachikawa', '東中神':'Higashi-nakagami', '中神':'Nakagami',
    '昭島':'Akishima', '拝島':'Haijima', '牛浜':'Ushihama', '福生':'Fussa',
    '羽村':'Hamura', '小作':'Ozaku', '河辺':'Kabe', '東青梅':'Higashi-ōme',
    '青梅':'Ōme', '宮ノ平':'Miyanohira', '日向和田':'Hinatawada', '石神前':'Ishigamimae',
    '二俣尾':'Futamatao', '軍畑':'Ikusabata', '沢井':'Sawai', '御嶽':'Mitake',
    '川井':'Kawai', '古里':'Kori', '鳩ノ巣':'Hatonosu', '白丸':'Shiromaru',
    '奥多摩':'Oku-tama', '熊川':'Kumagawa', '東秋留':'Higashi-akiru', '西秋留':'Nishi-akiru',
    '武蔵引田':'Musashi-hikida', '武蔵増戸':'Musashi-masuko', '武蔵五日市':'Musashi-itsukaichi', '尾久':'Oku',
    '蓮田':'Hasuda', '白岡':'Shiraoka', '久喜':'Kuki', '栗橋':'Kurihashi',
    '古河':'Koga', '野木':'Nogi', '間々田':'Mamada', '小山':'Oyama',
}
if __name__=='__main__':
    rows=list(network(sys.argv[1]))
    path=Path('Assets/Resources/Tokyo1980.txt')
    path.write_text('\n'.join(rows)+'\n',encoding='utf8')
    print(len(routes),'routes,',len(readings),'station names')
