# Club Velvet — Japanese Voice Cast Mapping (VOICEVOX Engine 0.26.2)

This document locks the exact **VOICEVOX Engine (`127.0.0.1:50021`)** speaker and style ID assigned to every character in **Club Velvet** so all Main Story Cutscenes, Mid-Games, and future Date/Training scenes use 100% consistent, unique native Japanese voices.

**Synthesis Settings:** `speedScale = 1.04`, `volumeScale = 1.15`, `prePhonemeLength = 0.05`, `postPhonemeLength = 0.08`, normalized via FFmpeg (`aresample=48000,highpass=f=80,loudnorm=I=-16:TP=-1.5:LRA=11`, `128 kbps` MP3).

---

## Protagonist & Male Cast

| Character | VOICEVOX Speaker | Style | Speaker ID | Notes |
| :--- | :--- | :--- | :---: | :--- |
| **RENJI** / **RENJI (V.O.)** | 青山龍星 (Aoyama Ryusei) | ノーマル (Normal) | `13` | Deep, masculine protagonist baritone (`pitchScale -0.02`) |
| **TARO** | †聖騎士 紅桜† (Seikishi Benizakura) | ノーマル (Normal) | `51` | Gruff, aggressive street brawler (Act I Boss 1) |
| **TARO (PHONE)** | †聖騎士 紅桜† (Seikishi Benizakura) | ノーマル (Normal) | `51` | Telephone bandpass EQ (`350–3200 Hz`) |
| **KENJI** | 白上虎太郎 (Shirakami Kotaro) | ふつう (Normal) | `12` | Flashy, energetic younger rival (Act I Boss 2) |
| **KANZAKI** | 剣崎雌雄 (Kenzaki Mesuo) | ノーマル (Normal) | `21` | Smooth, calculating businessman (Act I Boss 3) |
| **KUROKI** | 離途 (Rito) | シリアス (Serious) | `101` | Intense, serious red-vest rival (Boss 3) |
| **HARUTO** | 雀松朱司 (Wakamatsu Akashi) | ノーマル (Normal) | `52` | Mature, traditional elder rival (Boss 4) |
| **REN** | 離途 (Rito) | ノーマル (Normal) | `99` | Sleek, cool young rival (Boss 6) |
| **SAEKI** | 青山龍星 (Aoyama Ryusei) | 不機嫌 (Stern) | `82` | Stern corporate enforcer (Boss 7) |
| **RYOTA** | 栗田まろん (Kurita Maron) | ノーマル (Normal) | `67` | Light, charming host (Boss 8) |
| **DAIGO** | 黒沢冴白 (Kurosawa Saehaku) | ノーマル (Normal) | `100` | Cool, analytical strategist (Boss 9) |
| **MIZUNO** / **MIZUNO (V.O.)** | 麒ヶ島宗麟 (Kigashima Sourin) | ノーマル (Normal) | `53` | Dignified, commanding Ginza chairman (Final Boss) |

---

## Female Hostesses (8 Headliners)

| Character | VOICEVOX Speaker | Style | Speaker ID | Notes |
| :--- | :--- | :--- | :---: | :--- |
| **YUZUKI** | 春日部つむぎ (Kasukabe Tsumugi) | ノーマル (Normal) | `8` | Warm, gentle sweetheart |
| **SAKURA** | 四国めたん (Shikoku Metan) | ノーマル (Normal) | `2` | Regal, poised high-class beauty |
| **HINATA** | 満別花丸 (Manbetsu Hanamaru) | 元気 (Energetic) | `70` | Bright, bubbly golden energy |
| **REIKO** | 波音リツ (Namine Ritsu) | クイーン (Queen) | `65` | Mature, alluring crimson diva |
| **KOHARU** | 雨晴はう (Amehare Hau) | ノーマル (Normal) | `10` | Sweet, pastel idol |
| **CHIKA** / **CHIKA (V.O.)** | 九州そら (Kyushu Sora) | ノーマル (Normal) | `16` | Cool, clear, composed |
| **KANAE** | 夜語トバリ (Yogatari Tobari) | ノーマル (Normal) | `118` | Graceful, rich mature lady |
| **MIRAI** / **MIRAI (V.O.)** | 冥鳴ひまり (Meimei Himari) | ノーマル (Normal) | `14` | Confident, stylish fierce star |

---

## Announcers & Supporting Roles

| Character | VOICEVOX Speaker | Style | Speaker ID | Notes |
| :--- | :--- | :--- | :---: | :--- |
| **ANNOUNCER** / **SPEAKER** | No.7 | アナウンス (Announce) | `30` | Official Grand Prix / event MC |
| **ASAKUSA ELDER** | ちび式じい (Chibishiki Jii) | ノーマル (Normal) | `42` | Traditional district elder |
| **AIDE** | 玄野武宏 (Kurono Takehiro) | ノーマル (Normal) | `11` | Corporate aide |
| **ENFORCER** | ブイブイ・コバコ (Buibui Kobako) | ノーマル (Normal) | `127` | Street enforcer |
| **RIVAL** | 玄野武宏 (Kurono Takehiro) | ツンギレ (Sharp) | `40` | Generic rival |
| **ALL** / **ALL HEADLINERS** | もち子さん (Mochiko-san) | ノーマル (Normal) | `20` | Group / ensemble line |
