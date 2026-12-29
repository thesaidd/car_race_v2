# Lapa Lapa

Kar küreyerek rahatlama oyunu. Tarayıcıda çalışır, kurulum istemez: `dist/index.html` dosyasını çift tıkla.

![Yerler](docs/kapak.jpg)

## Neler var

- **10 yer:** Evimizin Önü, Mahalle Sokağı, Dağ Evi Terası, AVM Otoparkı, Dağ Geçidi, Donmuş Göl, Kar Treni, Havalimanı, Kayak Pisti, Kar Sanatı
- **16 alet ve araç:** kürek, itmeli kürek, süpürge, kar makinesi, üfleyici, alev makinesi, ATV, mini traktör, pikap, kar küreme kamyonu, pist küreyici, yükleyici, rotatif, buz düzeltici, ratrak, kar treni
- **3 mod:** Görev (bölgeleri temizle), Fırtına (kar yağarken ana yolu 3 dakika açık tut), Huzur (hedef yok, süre yok)
- 5 günün saati, 3 kar kalınlığı, zaman atlamalı tekrar, yükseltmeler, mont renkleri

## Tuşlar

| Tuş | Ne yapar |
| --- | --- |
| W A S D | Yürü ya da sür |
| Space / sol tık | Yayayken aleti kullan (basılı tut), araçta bıçağı indir ya da kaldır |
| Q / E | Karın atılacağı yön, bıçak açısı, baca |
| F | Kepçeyi boşalt |
| 1 – 8 | Alet ya da araç değiştir |
| Fare sürükle, tekerlek | Etrafa bak, yakınlaş |
| C / V | Kendi gözünden / kuşbakışı |
| Tab | Kalan karı göster |
| H / Esc | Arayüzü gizle / mola |

Telefonda ekrandaki çubuk ve düğmeler çıkar.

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

`npm run build` tek dosyalık `dist/index.html` üretir. `npm run smoke` oyunu gerçek tarayıcıda uçtan uca dener (Playwright ve Chromium ister).

Yazı tipi: Figtree (SIL OFL). 3B: three.js (MIT). Park etmiş arabaların gövdeleri bu reponun önceki oyunundan. Diğer modeller ve sesler kodla üretilir.
