# ProfilCAM ara formatı (olay akışı) — sürüm 1.1

CAM ile post-processor arasındaki tek sözleşme bu dosyadır. CAM projeden bir **olay akışı** üretir,
post bu akışı baştan sona okuyup kontrolcüye özgü NC kodunu yazar. Post, CAM'in iç modelini bilmez;
yalnızca bu belgeyi bilir. Post her dilde yazılabilir (C#, Python, JS...), çünkü format düz JSON'dur.

- Önerilen uzantı: `.pcev.json`, kodlama UTF-8.
- Birimler: mm, derece, mm/dak (ilerleme), dev/dak (devir).
- Alan adları camelCase, enum değerleri camelCase metin (`"endMill"`, `"singlePart"`, `"front"`).
- Referans okuyucu/yazıcı: `src/ProfilCam.Interchange` (`EventStreamSerializer`).
- Örnek: [`samples/ornek_garnet.pcev.json`](../samples/ornek_garnet.pcev.json)

## Sürümleme

Kökte `"format": "profilcam.events"` ve `"version": "ana.alt"` bulunur.

| Durum | Okuyucu ne yapar |
|---|---|
| `format` farklı | Reddeder |
| Ana sürüm farklı (`2.0`) | Reddeder: uyumsuz değişiklik |
| Alt sürüm daha yeni (`1.4`) | Okur. Tanımadığı olaylar `UnknownEvent` olur (ham JSON korunur), tanımadığı alanlar yok sayılır |

Kurallar: alan kaldırmak, anlamını değiştirmek ya da birimini değiştirmek **ana** sürümü artırır.
Yeni olay ya da isteğe bağlı yeni alan eklemek **alt** sürümü artırır.

## Kök

```json
{
  "format": "profilcam.events",
  "version": "1.1",
  "generator": { "name": "ProfilCAM", "version": "0.1.0", "createdUtc": "..." },
  "machine":   { "id": "garnet-5x", "name": "...", "controller": "fanuc" },
  "tools":     [ { "no": 4, "name": "...", "kind": "endMill", "diameter": 6.5, "length": 117, "lengthOffsetNo": 4 } ],
  "events":    [ { "type": "programStart", ... }, ... ]
}
```

`tools` yalnızca programda kullanılan takımları içerir. `kind`: `endMill`, `drill`, `saw`.

## Olaylar

Her olay bir JSON nesnesidir ve **ilk alanı her zaman `type`'tır** (akış halinde okuyan postlar için).

| type | Alanlar | Tipik Fanuc karşılığı |
|---|---|---|
| `programStart` | `jobNo`, `jobName`, `description`, `programType` (`bar`/`singlePart`/`twin`), `barLength`, `params` | `%`, `O...`, başlık, başlangıç blokları |
| `barStart` / `barEnd` | `barIndex`, `profileId`, `profileName`, `length`, `width`, `height` | yorum |
| `partStart` / `partEnd` | `partIndex`, `partNo`, `partName`, `length`, `startX` | yorum |
| `toolChange` | `toolNo` | `G28 Z0`, `Tn M6`, `G90` |
| `clampSetup` | `clamps: [{no, x}]` (yalnızca kullanılanlar) | aç M-kodları, `#101=...`, `G65 P9003` |
| `loadPart` | `stopperLeft`, `stopperRight` | park, `M00`, stoper M-kodları, kapa M-kodları |
| `spindle` | `on`, `rpm`, `direction` (`cw`/`ccw`) | `S... M3`, `M05` |
| `sideChange` | `face`, `a`, `c`, `origin {x,y,z}` (G54), `lengthOffsetNo` | `G69`, `G49`, Z-güvenli, ön konum, `G68.2 P1 X Y Z I(A) J0 K(C)`, `G53.1`, `G43 Hn` |
| `operationStart` / `operationEnd` | `operationId`, `kind`, `name` | yorum |
| `coolant` | `on` | `M8` / `M9` |
| `rapid` | `to {x,y,z}` | `G00` |
| `feed` | `to {x,y,z}`, `feed` | `G01 ... F` |
| `arc` | `to`, `center`, `radius`, `clockwise`, `feed` (en fazla 180°) | `G02`/`G03 ... R` |
| `sawCut` | `end` (`head`/`tail`), `cutX`, `approachY`, `plungeY`, `cutLength`, `plungeFeed`, `cutFeed`, `retractFeed` | testere çevrimi |
| `programEnd` | — | `M05`, park, `M30` |

`face`: `top`, `front`, `back`, `bottom`, `head`, `tail`.

### Koordinat uzayları

- `sideChange.origin`, `partStart.startX`, `sawCut.cutX`, `clampSetup.clamps[].x`: **G54** (iş sıfırı).
- `rapid`, `feed`, `arc`, `sawCut` Y/X değerleri: son `sideChange` düzleminin **yerel mutlak**
  koordinatları. Yerel Z = 0 yüzeydir, eksi değer malzemenin içidir.
- Post yerel koordinatları isterse artımlıya (G91) çevirebilir; CAM her zaman mutlak gönderir.

### Testere kesimi (`sawCut`)

Düzlem orijini profilin altında (Z = −taşma). Testere yerel Y = `approachY`'ye gelir, `plungeY`'ye
dalar (testere merkezi bu yükseklikteyken kesim tüm profili geçer), yerel X'te `cutLength` kadar keser,
`approachY`'ye geri çekilir. 200 mm testere, 60×60 profil, 3 mm taşma, 10 mm boşluk için:
`plungeY = 100`, `approachY = 100 + 60 + 3 + 10 = 173`, `cutLength = -60`.

## CAM'in hesaplamadığı değerler (`programStart.params`)

Makro numaraları, `#` değişkenleri, Z-güvenli yükseklikleri, park konumları ve pivot uzunluğu
müşteriye/makineye özgüdür. CAM bunları hesaplamaz; makine tanımındaki `postParams` sözlüğünü
olduğu gibi `programStart.params`'a koyar. Anahtar adları post ile makine tanımı arasındaki
anlaşmadır. Test postunun okuduğu anahtarlar:

| Anahtar | Örnek | Anlamı |
|---|---|---|
| `program.no` | `0001` | O numarası |
| `pivotLength` | `139.47` | Pivot uzunluğu (ön konum hesabı için; test postu yalnızca yorum yazar) |
| `safeZ.mill`, `safeZ.saw` | `320.5`, `380.25` | Yüzey değişiminde Z-güvenli |
| `park.x`, `park.y`, `park.a` | `2200`, `200`, `0` | Park konumu |
| `clamp.macro` | `9003` | Mengene taşıma makrosu (`G65 P...`) |
| `clamp.firstVar` | `101` | 1. mengenenin `#` değişkeni |
| `clamp.openMBase`, `clamp.closeMBase` | `110`, `100` | Aç/kapa M-kodu = taban + mengene no |
| `clamp.resetVars` | `11,12,13,14` | Makrodan sonra sıfırlanan değişkenler |
| `stopper.left`, `stopper.right` | `M21`, `M23` | Stoper M-kodları |
| `nc.lineStart`, `nc.lineStep` | `10`, `10` | N numaraları |

Ön konumun X/Y'si (pivot uzunluğu ve takım boyu ile) post tarafında hesaplanır; test postu bunu yapmaz.
