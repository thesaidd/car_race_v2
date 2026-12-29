# Lapa Lapa

Kar küreyerek rahatlama oyunu. Tarayıcıda çalışır, kurulum istemez.

**Oyna:** [yusufsaitsakoglu.com.tr/lapa-lapa](https://yusufsaitsakoglu.com.tr/lapa-lapa/) ya da `dist/index.html` dosyasını çift tıkla.

![Yerler](docs/kapak.jpg)

## Neler var

- **10 yer:** Evimizin Önü, Mahalle Sokağı, Dağ Evi Terası, AVM Otoparkı, Dağ Geçidi, Donmuş Göl, Kar Treni, Havalimanı, Kayak Pisti, Kar Sanatı
- **16 alet ve araç:** kürek, itmeli kürek, süpürge, kar makinesi, üfleyici, alev makinesi, ATV, mini traktör, pikap, kar küreme kamyonu, pist küreyici, yükleyici, rotatif, buz düzeltici, ratrak, kar treni
- **3 mod:** Görev (bölgeleri temizle), Fırtına (kar yağarken ana yolu 3 dakika açık tut), Huzur (hedef yok, süre yok)
- **Garaj:** araçları çevirip incele, boyasını seç
- **Karakter:** kadın ya da erkek, 7 mont rengi
- **Fotoğraf modu:** oyunu durdur, kamerayı serbest gezdir, resmi kaydet
- **3 dil:** Türkçe, İngilizce, Almanca
- 5 günün saati, 3 kar kalınlığı, zaman atlamalı tekrar, yükseltmeler

## Kontroller

Yürümek yeter. Alet yürüdükçe kendiliğinden çalışır, araçların bıçağı ileri giderken iner, geri giderken kalkar. Yan yana şeritler kendiliğinden hizalanır.

**Fare:** gitmek istediğin yere tıkla ya da sol tuşu basılı tut. Yolda araba varsa çevresinden dolaşır.

**Klavye**

| Tuş | Yürürken | Araçta |
| --- | --- | --- |
| W A S D, oklar | Yürü | Gaz, geri, direksiyon |
| Shift | Koş | |
| Space | Aleti kaldır, indir | Bıçağı kaldır, indir; dolu kepçeyi boşalt |
| R | Karı öbür yana at | Bıçağı ya da bacayı öbür yana çevir |

| Tuş | Ne yapar |
| --- | --- |
| Sağ tuşla sürükle, Q / E, tekerlek | Etrafa bak, kamerayı çevir, yakınlaş |
| C / V | Kendi gözünden / kuşbakışı |
| 1 – 9 | Alet ya da araç değiştir |
| Tab | Kalan karı göster |
| K | Korna (araçta) |
| H / Esc | Arayüzü gizle / mola |

Fotoğraf modu ve zaman atlamalı tekrar molada açılır.

**Telefon:** solda sürükle yürü, bir yere dokun oraya git, sağda sürükle etrafa bak, iki parmakla yakınlaş.

**Oyun kolu:** sol çubuk yürütür, sağ çubuk baktırır, omuz tuşları alet değiştirir.

Aleti kendin çalıştırmak istersen Ayarlar'da "Alet yürüdükçe çalışsın" seçeneğini kapat, sonra Space'i basılı tut.

## Kar nasıl çalışıyor

Kar bir kaplama değil, santimetre ölçeğinde bir yükseklik alanı (`src/snow/field.js`). Bıçak karı önüne yığar, yığın doğal açısını aşınca kayar, itilen kar sıkışır, savrulan topaklar düştükleri yerde birikir. Bıçağın sınırına denk gelen hücreler payları kadar kürenir, böylece kenarlar basamaklı görünmez. Bıçağa sığmayan kar yana devrilir. Görüntü `src/snow/terrain.js` içinde aynı alandan çizilir.

## Geliştirme

```bash
npm install
```

```bash
npm run dev
```

```bash
npm test
```

`npm run build` tek dosyalık `dist/index.html` üretir. `npm run smoke` oyunu gerçek tarayıcıda uçtan uca dener (Playwright ve Chromium ister): bütün yerler ve aletler, garaj, fotoğraf modu, bir de klavye, fare, parmak ve araç kontrolleri, başka bir sayfaya gömülü hali. Yalnız bir kısmı için adını ver:

```bash
npm run smoke -- klavye fare dokunma
```

### Siteye koymak

Site için ayrı bir derleme var: modeller ve dokular kendi dosyalarında durur, sayfa hemen açılır, yükleme çubuğu gerçek ilerlemeyi gösterir, oyun telefona kurulabilir ve bir kez açıldıktan sonra internetsiz çalışır. Klasörü ver, içine yazar; bir sonraki derlemede yalnız kendi yazdığı eski dosyaları siler.

```bash
node build.mjs --site ../thesaidd.github.io/lapa-lapa
```

Sayfanın adresi `package.json` içindeki `homepage` alanından gelir. Yazılan klasörü denemek için:

```bash
npm run site:dene -- ../thesaidd.github.io/lapa-lapa
```

| Klasör | İçinde ne var |
| --- | --- |
| `src/game/control.js` | Tuşlar, fare, parmak ve oyun kolu |
| `src/actors/assist.js` | Şerit hizalama, engelden dolaşma, karın atılacağı yan |
| `src/actors/human.js`, `insan.js` | Karakterin duruşu, yürüyüşü, iskeleti, malzemesi |
| `src/actors/vehicles.js` | Araçların sürüşü, bıçak, kepçe ve fırlatıcı |
| `src/actors/arac.js`, `gorunum.js` | Araç modelleri, boya, kar ve çamur, ışıklar, hareketli parçalar |
| `src/game/garaj.js`, `foto.js` | Garaj ve fotoğraf modu |
| `src/game/dil/` | İngilizce ve Almanca metinler (Türkçesi kodun içinde) |
| `src/site/` | Site derlemesinin sayfası, simgeleri, çevrimdışı çalışması |
| `src/snow/` | Kar alanı, arazi, topaklar ve toz |
| `src/world/` | Yerler, gökyüzü, binalar |

### Araçları yeniden üretmek

13 araç `tools/arac` altındaki betiklerle parça parça modellenir (Blender'ın Python modülüyle) ve `src/assets/arac/arac.bin` dosyasına yazılır. Oyunu geliştirmek için gerekmez. İlk çalıştırma yaklaşık 400 MB indirir.

```bash
tools/arac/uret.sh pikap
```

Ad vermezsen hepsini üretir. Modeller ya da yerler değişince oyunun içindeki resimler de yenilenmeli:

| Betik | Ne üretir |
| --- | --- |
| `tools/ikon.cjs` | Alet ve araç simgeleri |
| `tools/kapak.cjs` | Yer kartlarının resimleri |
| `tools/simge.cjs` | Telefon ve tarayıcı simgeleri |

### Karakteri yeniden üretmek

`src/assets/insan` içindeki model ve dokular `tools/karakter` altındaki betiklerle üretilir: gövde, mont ve pantolon kalıbı, kumaş simülasyonu, kıvrımların dokuya pişirilmesi. Oyunu geliştirmek için gerekmez. Yaklaşık 1 GB indirir.

```bash
tools/karakter/uret.sh
```

## Kaynaklar

- **İnsan gövdesi, ten, göz ve saç:** [MakeHuman](http://www.makehumancommunity.org), CC0 1.0 (Data Collection AB, Joel Palmius, Jonas Hauquier), `ara3d-data` paketi üzerinden. Mont, pantolon, bot, eldiven, bere ve kürk bu repoda üretildi.
- **3B:** three.js (MIT). **Yazı tipi:** Figtree (SIL OFL).
- Araçlar, binalar, diğer modeller ve bütün sesler bu repoda üretildi.
