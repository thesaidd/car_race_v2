# Lapa Lapa

Kar küreyerek rahatlama oyunu. Tarayıcıda çalışır, kurulum istemez: `dist/index.html` dosyasını çift tıkla.

![Yerler](docs/kapak.jpg)

## Neler var

- **10 yer:** Evimizin Önü, Mahalle Sokağı, Dağ Evi Terası, AVM Otoparkı, Dağ Geçidi, Donmuş Göl, Kar Treni, Havalimanı, Kayak Pisti, Kar Sanatı
- **16 alet ve araç:** kürek, itmeli kürek, süpürge, kar makinesi, üfleyici, alev makinesi, ATV, mini traktör, pikap, kar küreme kamyonu, pist küreyici, yükleyici, rotatif, buz düzeltici, ratrak, kar treni
- **3 mod:** Görev (bölgeleri temizle), Fırtına (kar yağarken ana yolu 3 dakika açık tut), Huzur (hedef yok, süre yok)
- **Karakter:** kadın ya da erkek, 7 mont rengi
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
| H / Esc | Arayüzü gizle / mola |

**Telefon:** solda sürükle yürü, bir yere dokun oraya git, sağda sürükle etrafa bak, iki parmakla yakınlaş.

**Oyun kolu:** sol çubuk yürütür, sağ çubuk baktırır, omuz tuşları alet değiştirir.

Aleti kendin çalıştırmak istersen Ayarlar'da "Alet yürüdükçe çalışsın" seçeneğini kapat, sonra Space'i basılı tut.

## Kar nasıl çalışıyor

Kar bir kaplama değil, santimetre ölçeğinde bir yükseklik alanı (`src/snow/field.js`). Bıçak karı önüne yığar, yığın doğal açısını aşınca kayar, itilen kar sıkışır, savrulan topaklar düştükleri yerde birikir. Görüntü `src/snow/terrain.js` içinde aynı alandan çizilir.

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

`npm run build` tek dosyalık `dist/index.html` üretir. `npm run smoke` oyunu gerçek tarayıcıda uçtan uca dener (Playwright ve Chromium ister): bütün yerler ve aletler, bir de klavye, fare, parmak ve araç kontrolleri, başka bir sayfaya gömülü hali. Yalnız bir kısmı için adını ver:

```bash
npm run smoke -- klavye fare dokunma
```

| Klasör | İçinde ne var |
| --- | --- |
| `src/game/control.js` | Tuşlar, fare, parmak ve oyun kolu |
| `src/actors/assist.js` | Şerit hizalama, engelden dolaşma, karın atılacağı yan |
| `src/actors/human.js`, `insan.js` | Karakterin duruşu, yürüyüşü, iskeleti, malzemesi |
| `src/snow/` | Kar alanı, arazi, topaklar ve toz |
| `src/world/` | Yerler, gökyüzü, binalar |

### Karakteri yeniden üretmek

`src/assets/insan` içindeki model ve dokular `tools/karakter` altındaki betiklerle üretilir: gövde, mont ve pantolon kalıbı, kumaş simülasyonu, kıvrımların dokuya pişirilmesi. Oyunu geliştirmek için gerekmez. Yaklaşık 1 GB indirir.

```bash
tools/karakter/uret.sh
```

## Kaynaklar

- **İnsan gövdesi, ten, göz ve saç:** [MakeHuman](http://www.makehumancommunity.org), CC0 1.0 (Data Collection AB, Joel Palmius, Jonas Hauquier), `ara3d-data` paketi üzerinden. Mont, pantolon, bot, eldiven, bere ve kürk bu repoda üretildi.
- **3B:** three.js (MIT). **Yazı tipi:** Figtree (SIL OFL).
- Park etmiş arabaların gövdeleri bu reponun önceki oyunundan. Diğer modeller ve sesler kodla üretilir.
