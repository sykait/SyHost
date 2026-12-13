<p align="center">
  <img src="images/banner.png" alt="SyHost — modlu Minecraft sunucu merkezi">
</p>

<p align="center">
  <a href="../README.md">English</a> · <b>Türkçe</b> · <a href="README.ja.md">日本語</a>
</p>

# SyHost

**Modlu Minecraft sunucunu tek bir pencereden kur, aç, yönet.**
Modrinth'ten bir modpack (`.mrpack`) seç, gerisini SyHost halletsin: doğru Java, mod yükleyici, sunucuda çalışan
modlar, paketin ayarları, hatta paketle gelen hazır dünya. Sonra Enter'la sunucuyu aç, kimlerin oyunda olduğunu gör,
arkadaşların internetten bağlansın, yedeklerin kendiliğinden alınsın. Hepsi tek bir animasyonlu terminal ekranında.

> Windows 10 / 11 · NeoForge · Forge · Fabric · English, Türkçe, 日本語 · Yapımcı: [**sykait**](https://github.com/sykait)

![SyHost ana menüsü: üç sunucu, arkadaş adresi ve boş bellek](images/screens/home-tr.png)

## İçindekiler

[Neler yapar?](#neler-yapar) · [Ekran görüntüleri](#ekran-goruntuleri) · [İndir](#indir) · [İlk açılış](#ilk-acilis) ·
[SyHost klasörü](#syhost-klasoru) · [İlk sunucun](#ilk-sunucun) · [Sunucu ekranı](#sunucu-ekrani) ·
[Arkadaşların internetten](#arkadaslar) · [Java](#java) · [Yedekler](#yedekler) · [Ayarlar](#ayarlar) ·
[Güncelleme](#guncelleme) · [Kaldırma](#kaldirma) · [0.5.0'dan geçiş](#gecis) ·
[Güvenlik ve virüs tarayıcıları](#guvenlik) · [Sık sorulanlar](#sss) · [Kaynaktan derleme](#derleme) ·
[Proje düzeni](#proje-duzeni)

---

<a id="neler-yapar"></a>
## Neler yapar?

- **Tek dosya, kurulum derdi yok.** `SyHost.exe` seçtiğin bir klasöre kendini yerleştirir ve her şeyi orada tutar.
- **Birkaç tuşla modpack'ten sunucu.** [Modrinth](https://modrinth.com/modpacks)'teki NeoForge, Forge ve Fabric paketleri.
  Bilgisayarında doğru Java sürümü yoksa SyHost indirir.
- **Arkadaşların internetten bağlanır:** [playit.gg](https://playit.gg) ile bedava, sabit bir adres. playit yalnızca
  SyHost açıkken çalışır.
- **Canlı durum:** oyuncular, açık kalma süresi, RAM ve CPU; girişleri, sohbeti ve hataları gösteren sade bir konsol
  (F5 ile tüm kayıtlar).
- **Performans paketleri** (Düşük / Normal / Yüksek): SyHost ilk açılışta bunları bilgisayarının belleğine ve
  çekirdek sayısına göre ayarlar.
- **Otomatik yedek:** sunucu açıkken 3 saatte bir; en yeni 10 yedek saklanır.
- **Güvenli kapatma:** F10 → Enter oyunculara haber verir, dünyayı kaydeder, sunucuyu kapatır. Sunucu açıkken pencere
  kapansa bile sunucu kaydı bitirip öyle kapanır. Ondan sonra arkada hiçbir şey çalışmaz.
- **Küçük mod** ekranın köşesinde (F4 ya da Ctrl+Alt+K), **gizle / göster** her yerden (Ctrl+Alt+G), saatin yanında simge.
  Orada da komut yazabilirsin (üç öneri çıkar); uyarı ve hatalar kesilmeden görünür, üst şeritte sayaç (`▲2 ◆1`) vardır.
- **Konsol süzgeçleri:** Genel · Uyarılar · Hatalar (Ctrl+1/2/3, F8). Bilinen sorunlar sade cümle ve "ne yapmalı"
  ipucuyla görünür; **Ctrl+E** son uyarı ya da hatanın tüm ayrıntısını açar.
- **Sana göre ayarlanır** (SyHost Modern, 1.3.5+): kısayol tuşlarını değiştir, 6 vurgu renginden seç, sunucu olaylarına mesaj ve ses ver.
- **Canlı arka plan** (SyHost Modern, 1.3.9+): kayan yıldızlar (varsayılan), dalgalanan yağmur, su dalgaları, ateş, kar ya da ateş böcekleri; yoğunluk 1-5.
- **Kendini günceller** (SyHost Modern, 1.3.0+): Ayarlar'da Otomatik, Sor ya da Kapalı; her indirme SHA-256 ile denetlenir.
- **Eklentiler** (E): filtreli Resmî ve Topluluk listesi. İlk resmî eklenti, RAM temizleyici [FRS](https://github.com/veyselpavyoncuoglu/FRS).
- **MCP sunucusu** (M): Claude Code gibi bir yapay zekâ aracının SyHost'u senin gibi görmesini ve yönetmesini sağlar. Varsayılan kapalı, yalnızca bu bilgisayar.
- **Java belleğini temizle (SyHost Modern):** sunucu profilinde, varsayılan kapalı. Sunucunun Java belleği seçtiğin yüzdeye (%70-95) gelince SyHost Java'ya
  çöp topla komutu gönderir; dolu görünen ama kullanılmayan bellek geri alınır. `jcmd` gerekir: JDK'da vardır, SyHost'un indirdiği Java'da (JRE) yoktur;
  yoksa SyHost bunu konsolda söyler. Yalnızca SyHost'un başlattığı sunucuların Java'sına dokunur.
- **Daha hafif sunucu:** sunucu ayarlarında (F7) **Boşken kapat** ve **Boşta RAM'i geri ver**; RAM yetersizse açılışta
  uyarı; **`optimize`** komutu FerriteCore, ModernFix ve Lithium'u önerir (`optimize kur` kurar, `optimize geri` kaldırır).
- **Daha çok kaynak:** Modrinth `.mrpack` dosyasının yanında Modrinth'te uygulamadan arama, **modlarıyla dışa aktarılmış
  CurseForge/Prism `.zip`** ve **hazır sunucu klasörü** (SyHost CurseForge'dan mod indirmez). Yeni dünyada tohum, tür,
  zorluk, oyun modu ve hardcore ayarlanır; profilde dünya kuralları (üreme, komut blokları, uçma, Nether, yapılar) vardır.
- **Ayarlar ekranı** (F9) ve uygulamanın içinden **kaldırma**.
- **Üç dil:** English, Türkçe, 日本語.

<a id="ekran-goruntuleri"></a>
## Ekran görüntüleri

![Sunucu ekranı: sunucu açık, üç oyuncu, arkadaş adresi ve konsol](images/screens/server-tr.png)

<table>
  <tr>
    <td width="50%"><img src="images/screens/wizard-tr.png" alt="Yeni sunucu: kurmadan önceki özet"><br><sub>Sunucu ekleme: kurmadan önceki özet</sub></td>
    <td width="50%"><img src="images/screens/settings-tr.png" alt="Ayarlar ekranı"><br><sub>Ayarlar (F9)</sub></td>
  </tr>
  <tr>
    <td><img src="images/screens/welcome-tr.png" alt="İlk açılış: dil seçimi"><br><sub>İlk açılış: dil</sub></td>
    <td><img src="images/screens/location-tr.png" alt="İlk açılış: SyHost'un duracağı yer"><br><sub>İlk açılış: SyHost'un duracağı yer</sub></td>
  </tr>
  <tr>
    <td><img src="images/screens/friends-tr.png" alt="Kurulum: arkadaş bağlantısı"><br><sub>Kurulum: arkadaş bağlantısı</sub></td>
    <td><img src="images/screens/uninstall-tr.png" alt="Kaldır: neyin silineceğini sen seçersin"><br><sub>Kaldır: neyin silineceğini sen seçersin</sub></td>
  </tr>
</table>

---

<a id="indir"></a>
## İndir

**[Releases sayfasından](https://github.com/sykait/SyHost/releases/latest)** indir:

| Sürüm | Dosya | Kimin için |
| --- | --- | --- |
| **SyHost Modern (C#)** | **`SyHost-1.3.9.exe`** | **Herkes için (önerilen).** C# ile yazılmış yeni sürüm. |
| SyHost Legacy (Terminal) | `SyHost-Legacy-1.3.9.exe` | Aynı uygulamanın eski PowerShell sürümü (Windows'la birlikte gelen PowerShell'de çalışır). Betikleri okuyabilmek isteyenler için. |

SyHost Modern ve SyHost Legacy aynı görünür ve aynı çalışır; ekrandaki sürüm satırında yalnızca `C#` ya da `Terminal` yazar. İkisi de
aynı klasörde aynı dosyaları kullanır, istersen sonra öbürüne geçebilirsin. Her biri tek bir dosyadır, başka hiçbir
şey indirmen gerekmez. İki dosyanın SHA-256 sağlama toplamları sürüm notlarının sonundadır.

**Gerekenler:** 64 bit (x64) Windows 10 ya da 11 ve indirmeler için internet. Modlu sunucular belleği sever:
en az 8 GB RAM önerilir.

### "Windows bilgisayarınızı korudu"

SyHost dijital olarak imzalı değil; bu yüzden ilk açılışta Windows SmartScreen onu durdurabilir.
**Ek bilgi → Yine de çalıştır**'a tıkla. Tarayıcın da dosyayı saklamak isteyip istemediğini sorabilir. SyHost'un
bilgisayarında ne yaptığını ve bir güvenlik programı onu işaretlerse ne yapman gerektiğini
[Güvenlik ve virüs tarayıcıları](#guvenlik) bölümünde bulabilirsin.

---

<a id="ilk-acilis"></a>
## İlk açılış

İndirdiğin dosyaya çift tıkla.

<img src="images/screens/welcome-tr.png" width="49%" alt="Dil seçimi"> <img src="images/screens/location-tr.png" width="49%" alt="Klasör seçimi">

1. **Dil.** Windows'un dili seçili gelir (Türkçe ve Japonca Windows'ta kendi dili, diğerlerinde İngilizce).
   Sonra istediğin zaman değiştirebilirsin.
2. **SyHost'un duracağı yer.** SyHost `C:\Users\<ad>\SyHost` klasörünü önerir. **Başka bir klasör seç...** ile
   yazabildiğin herhangi bir klasörü seçebilirsin; içinde başka dosyalar varsa SyHost oraya bir `SyHost` klasörü açar.
   Klasörün adı zaten `SyHost` ise ya da içinde kurulu bir SyHost varsa doğrudan o klasör kullanılır (oradaki SyHost
   güncellenir; daha yeniyse yalnızca açılır).
   - **OneDrive** ile eşitlenen bir klasör seçersen uyarı çıkar: sunucu dosyaları büyüktür ve sürekli değişir, bu yüzden
     OneDrive dışında bir yer önerilir. Yine de orada istiyorsan bir kez daha Enter'a bas.
   - Yazılamayan klasörler (ör. `Program Files`) kabul edilmez.
   - **Kendi klasöründe:** indirdiğin dosya boş bir klasörde tek başınaysa (İndirilenler, Masaüstü, Belgeler ya da geçici
     bir klasör değilse) SyHost yer sormaz, doğrudan oraya kurulur. Bu bilgisayardaki bir kısayol başka bir SyHost'u
     açıyorsa yine sorar; istersen onu güncellersin.
   - Bir zip ya da rar dosyasının içinden doğrudan açarsan SyHost nereye kurulacağını sorar.
3. SyHost kendini o klasöre kopyalar ve oradan yeniden açılır; indirdiğin dosyaya artık gerek kalmaz. (Kendi
   klasöründe kendini kopyalamaz, indirdiğin dosyanın adını `SyHost.exe` yapar.)
4. Ardından kısa bir kurulum gelir: **Sistem → Java → Arkadaşlar → Yazı tipi → Kısayollar → Hazır.**
   - **Sistem**: Windows sürümünü, RAM'i ve çekirdek sayısını gösterir (8 GB'tan az RAM'de uyarır).
   - **Java**: bilgisayarında Java 21 yoksa şimdi indir (yaklaşık 50 MB, yalnızca SyHost klasörüne) ya da sonra,
     sunucu eklerken insin.
   - **Arkadaşlar**: arkadaşların için bağlantıyı kur ([aşağıda](#arkadaslar)) ya da şimdilik geç.
   - **Yazı tipi**: Cascadia Mono yoksa SyHost onu yalnızca senin Windows kullanıcına kurar (yönetici izni gerekmez);
     logo ve animasyonlar böylece düzgün görünür.
   - **Kısayollar**: Masaüstüne ve Başlat menüsüne, ikisi de isteğe bağlı.

Daha önce SyHost 0.5.0 kullandıysan en başta bir **Eski veriler** adımı gelir: [0.5.0'dan geçiş](#gecis).
Kurulumu yarıda bırakıp SyHost'u kapatırsan bir sonraki açılışta kurulum yeniden karşına çıkar.

<a id="syhost-klasoru"></a>
## SyHost klasörü

```
C:\Users\<ad>\SyHost\
├── SyHost.exe      uygulama: açman gereken tek dosya
├── Servers\        sunucuların, her biri kendi klasöründe
├── Data\           ayarlar, sunucu listesi, playit anahtarı, kayıtlar, indirilen Java ve playit
└── App\            (yalnızca SyHost Legacy) PowerShell uygulaması
```

- **Her şey bu klasörde durur.** Klasörün dışına SyHost yalnızca kısayolları ve (kurmak zorunda kaldıysa) yazı tipini
  ekler; 0.5.0'dan taşındıysa eski veri klasörüne kısa bir not da bırakır. Başka bir yerde tuttuğun sunucular olduğu
  yerde kalır.
- **Taşınabilir.** Klasörü istediğin zaman taşıyabilir ya da adını değiştirebilirsin (önce SyHost'u kapat). Yeni
  yerindeki `SyHost.exe`'yi bir kez açman yeter: Masaüstü ve Başlat menüsü kısayollarını kendisi düzeltir. Klasörün
  içindeki sunucular onunla birlikte taşınır. Klasörü yazabildiğin bir yerde tut: `Program Files` gibi bir yerden
  açılırsa SyHost yalnızca bir uyarı gösterir ve SyHost klasörünü bütünüyle (`Servers` ve `Data` ile birlikte)
  taşımanı söyler.
- **SyHost Legacy yerel bir sürücü ister.** Windows PowerShell ağ paylaşımındaki betikleri çalıştırmayı
  reddedebilir; SyHost klasörünü bu bilgisayardaki bir sürücüde tut (SyHost Modern için fark etmez).
- Explorer'da klasörler SyHost simgeleriyle görünür; `Servers` ve yedek klasörleri seçtiğin dilde adlandırılır
  (Türkçede `Sunucular` ve `Yedekler`).
- `Data\playit.toml` playit bağlantının gizli anahtarıdır. Kimseyle paylaşma.

<a id="ilk-sunucun"></a>
## İlk sunucun

1. [Modrinth](https://modrinth.com/modpacks)'ten bir modpack'i **`.mrpack`** dosyası olarak indir.
2. Ana menüde **Yeni sunucu ekle**'yi seç (ya da `+` tuşuna bas) ve dosyayı seç.
3. Sunucuya bir isim ver, sonra dünyayı seç: paketteki hazır dünya (varsa), yepyeni bir dünya ya da **kendi dünyan**
   (klasöründeki `level.dat` ya da bir `.zip`).
4. İstersen **shader ve resource pack'ler** ekle (`.zip`). Bunlar oyuncuların bilgisayarında çalışır; SyHost onları
   sunucu klasörüne (`shaderpacks`, `resourcepacks`) koyar, arkadaşlarına oradan gönderebilirsin.
5. Özete bakıp **Enter**'a bas. Kurarak [Minecraft kullanım sözleşmesini](https://aka.ms/MinecraftEULA) kabul etmiş
   olursun; SyHost bunu özette yazar.
6. SyHost şimdi:
   - sunucu klasörünü açar (Ayarlar'da başka bir sunucu klasörü seçmediysen `Servers` içinde),
   - bu paketin istediği Java bilgisayarında yoksa indirir ([ayrıntı](#java)),
   - NeoForge'u ya da Forge'u kendi resmî kurulum programıyla kurar, Fabric'te Fabric'in sunucu başlatıcısını indirir,
   - sunucuda çalışan modları indirir (yalnızca oyuncuda çalışanları atlar) ve her dosyayı paketteki sağlama
     toplamlarıyla doğrular,
   - paketin ayar dosyalarını ve seçtiysen dünyasını kopyalar,
   - `server.properties` dosyasını yazar (port 25565, Ayarlar'daki maksimum oyuncu sayısı) ve paket kendi simgesini
     getirmediyse Minecraft'ın sunucu listesinde görünecek SyHost simgesini ekler.
7. **Enter**'a basınca sunucu açılır. Üstteki şeritte **SUNUCU AÇIK** yazınca hazırdır.

Bir sunucu için sadece şunlar gerekir: **mod paketi** (`.mrpack`), **dünya**, **shader ve resource pack'ler**. Başka
dosya göndermene ya da kopyalamana gerek yok; Java'yı, mod yükleyiciyi ve modları SyHost kendisi kurar.

NeoForge, Forge ve Fabric paketleri desteklenir. Quilt paketleri henüz desteklenmiyor.

### Sunucu profili

Sunucu ekranında **F7**'ye (ya da ana menüde sunucu seçiliyken **P**'ye) bas: sunucunun Minecraft'ın sunucu
listesinde nasıl görüneceğini ve nasıl oynanacağını değiştir. Canlı önizleme, listedeki satırı arkadaşlarının göreceği
gibi gösterir.

- **Açıklama (MOTD):** Minecraft renkleriyle, kalın ve italik, iki satır. Yazıyı yaz; ← → renk seçer, F5 kalın,
  F6 italik, F8 bütün satırı boyar. Ya da bir **hazır açıklamayla** başla.
- **Simge:** herhangi bir resim seç (png, jpg); SyHost onu ortadan kırpıp 64x64 yapar.
- **Online mod:** kapatırsan orijinal Minecraft'ı olmayan arkadaşların da girebilir. O zaman herkes istediği isimle
  girebilir; bu yüzden **beyaz listeyi** açman önerilir, isimleri aynı yerden ekleyip çıkarabilirsin.
- **Maks. oyuncu, zorluk, oyun modu, PvP, görüş mesafesi.**

Listedeki ad (örneğin "create") her oyuncunun kendi Minecraft'ında yazdığı addır; sunucudan değiştirilemez.
Değişiklikler ekrandan çıkınca kaydedilir. Sunucu açıksa SyHost şimdi yeniden başlatmak isteyip istemediğini sorar.

### Mod paketini güncelleme

Ana menüde sunucuyu seçip **G**'ye bas ya da sunucu kapalıyken sunucu ekranında `guncelle` yaz. SyHost,
[Modrinth](https://modrinth.com/modpacks)'te aynı Minecraft sürümü ve mod yükleyicisi için paketin daha yeni bir
sürümü olup olmadığına bakar. **D** ile yeni `.mrpack` dosyasını kendin de seçebilirsin.

- Önce dünya, modlar ve ayarlar `yedekler\guncelleme-<tarih>.zip` dosyasına yedeklenir.
- Modlar ve mod yükleyici yeni sürümle değişir; senin eklediğin modlar kalır.
- Hiç değiştirmediğin ayar dosyaları güncellenir. Değiştirdiklerin korunur, paketin yeni hâli her birinin yanına
  `.yeni` olarak konur; ikisini karşılaştırabilirsin.
- Dünyan, `server.properties`, OP'ler ve beyaz liste olduğu gibi kalır.

SyHost 1.0 ile kurulan sunucularda henüz paket bilgisi yok: bir kez **D** ile yeni `.mrpack` dosyasını seç, sonraki
güncellemeler kendiliğinden bulunur.

<a id="sunucu-ekrani"></a>
## Sunucu ekranı

Üstte sunucunun durumu, oyuncular, açık performans paketi, sunucunun kullandığı RAM ve CPU, arkadaşlarının sana
ulaşıp ulaşamadığı ve bilgisayarındaki boş bellek görünür. Altındaki şeritte **SUNUCU AÇIK** yazar ve arkadaş adresin
durur. Konsol yalnızca önemli olayları gösterir (girişler, çıkışlar, sohbet, hatalar ve SyHost'un kendi mesajları);
**F5** tüm teknik kayıtlara geçer. Komutları en alttaki satıra yazarsın.

### Tuşlar

| Tuş | Ne yapar |
| --- | --- |
| **↑ ↓**, **Enter** | Ana menü: sunucu seç ve aç (sunucu kendiliğinden başlar) |
| **+** | Ana menü: yeni sunucu ekle |
| **Del** | Ana menü: sunucuyu listeden kaldır (dosyaları diskte kalır) |
| **L** | Ana menü: dili değiştir |
| **F9** | Ana menü: ayarlar |
| **F1** | Sunucu: nasıl kullanılır (yardım) |
| **F2** | Pencereyi gizle; sunucu çalışmaya devam eder |
| **F3** | Sunucu: performans paketi seç |
| **F4** | Sunucu: köşedeki küçük mod / büyük mod |
| **F5** | Sunucu: sade / detaylı konsol |
| **F6** | Sunucu: küçük pencereyi diğer pencerelerin üstüne sabitle / sabitlemeyi kaldır (başta sabittir) |
| **F10** | Ana menü: çık. Sunucu: kapat (aşağıya bak) |
| **Ctrl+Alt+K** | Küçük / büyük mod, her yerden, oyundayken bile (bir sunucu açıkken) |
| **Ctrl+Alt+G** | SyHost'u gizle / göster, her yerden |
| **PgUp PgDn Home End** | Sunucu: konsolda yukarı aşağı git |
| **↑ ↓**, **Tab** | Sunucu: önceki komutlar; komut ve oyuncu adlarını tamamla |

**Kapatmak.** Sunucu ekranında F10 ne yapmak istediğini sorar: **Enter** oyunculara haber verir, dünyayı kaydeder,
sunucuyu kapatır ve ana menüye döner; **K** aynısını yapıp SyHost'u da kapatır; **Esc** vazgeçer. Sunucu 60 saniye
içinde kapanmazsa SyHost onu zorla kapatır. Sunucu açıkken pencere başka bir yoldan kapanırsa (görev çubuğundan ya da
oturumu kapattığın için) SyHost sunucuya yine de kapanmasını söyler; sunucu dünyayı kaydetmeyi kendi kendine bitirir.

**Küçük mod** (F4) ekranın köşesinde duran küçük bir penceredir: durum, oyuncular, RAM ve CPU, son olaylar. Diğer
pencerelerin üstüne sabitlenmiş gelir, oyun oynarken de görünür; F6 sabitlemeyi kaldırır ve yeniden sabitler.

<img src="images/screens/mini-tr.png" width="434" alt="Ekranın köşesindeki küçük mod">

**Gizle** (F2) SyHost'u ekrandan kaldırır, sunucu çalışmaya devam eder. Ctrl+Alt+G ya da saatin yanındaki simge onu
geri getirir. Simgenin menüsünden sunucuyu yeniden başlatabilir ya da SyHost'u kapatabilirsin.

**Sunucu çökerse** SyHost onu 10 saniye sonra yeniden açar (Ayarlar → Çökerse yeniden başlat). 10 dakika içinde üç kez
çökerse denemeyi bırakır; F5 ile ayrıntılara bakabilirsin.

### Komutlar

Sunucu ekranında yaz ve Enter'a bas. **`/` olmadan** yazdığın satır SyHost komutudur (`durdur`, `yedek`, `gunduz`…); **başında `/` varsa** Minecraft komutudur ve sunucuya olduğu gibi gider
(`/give @s diamond`, `/say merhaba`). Satırın üstündeki öneriler de aynı kurala uyar: `/` yazarsan Minecraft'ın komutlarını, harf yazarsan SyHost'unkileri görürsün.
Minecraft'taki gibi yazarken satırın üstünde öneriler çıkar: **Tab** tamamlar
(tekrar basınca sıradaki öneri), **↑ ↓** öneri seçer. `komutlar` tüm komutları açıklamalarıyla gösterir, `yardim <komut>`
bir komutu anlatır.

| Komut | Ne yapar |
| --- | --- |
| `baslat` · `durdur` · `yeniden` | Sunucuyu aç, kapat ya da yeniden başlat |
| `paket dusuk` · `paket normal` · `paket yuksek` | Performans paketini değiştir (yalnızca `paket` seçim ekranını açar) |
| `paket ozel 8 4` | Kendi paketin: 8 GB RAM, 4 çekirdek (ya da F3 → 4, ↑ ↓ ile satırı seç, + - ile değiştir) |
| `yedek` | Dünyanın yedeğini şimdi al |
| `oyuncular` | Kimler oyunda |
| `adres` · `kopyala` | Adresleri göster / arkadaş adresini panoya kopyala |
| `klasor` | Sunucu klasörünü aç |
| `detay` · `sade` | Detaylı ya da sade konsol |
| `kucuk` · `buyuk` · `ustte` · `gizle` | Pencere modları (F4, F6, F2 gibi) |
| `temizle` | Konsolu temizle |
| `zorla` | Yanıt vermeyen sunucuyu kapat |
| `op <isim>` · `unop <isim>` | Oyuncuyu yönetici (OP) yap ya da yöneticiliğini geri al |
| `guncelle` | Mod paketinin yeni sürümünü ara ve kur (sunucu kapalıyken) |
| `komutlar` · `yardim <komut>` | Tüm komutlar açıklamalarıyla / bir komutun açıklaması |
| `profil` | Açıklama, simge, online mod, beyaz liste ve oyun ayarları (F7 gibi) |
| `menu` · `cikis` | Ana menüye dön / SyHost'u kapat (sunucu güvenle kapanır) |

**Kısa komutlar** Minecraft'ın kendi komutlarını gönderir, sunucuya bir şey kurulmaz. Oyuncu yazmazsan oyundaki tek
kişiye, birden fazla kişi varsa herkese uygulanır:

| Kısa komut | Ne yapar |
| --- | --- |
| `gunduz` · `ogle` · `gece` | Saati ayarla |
| `gunes` · `yagmur` · `firtina` | Havayı ayarla |
| `iyilestir [oyuncu]` · `besle [oyuncu]` | Canı ve açlığı doldur / sadece açlığı |
| `yaratici` · `hayatta` · `macera` · `izleyici` `[oyuncu]` | Oyun modunu değiştir |
| `kaydet` | Dünyayı hemen kaydet |
| `envanter ac` · `envanter kapat` | Ölünce eşyalar kaybolmasın (keepInventory) |
| `tps` | Sunucunun hızı (NeoForge ve Forge) |

Minecraft komutu için başına `/` koymak gerekir: `/kick isim`, `/say merhaba`, `/time set day`… `/` yoksa SyHost komutu bilmediğini söyler ve sunucuya hiçbir şey göndermez.
İngilizce komutlar da çalışır: `start`, `stop`, `backup`…

**Performans paketleri** (F3) sunucunun ne kadar RAM, kaç çekirdek ve hangi öncelikle çalışacağını belirler: kendin ağır
bir oyun oynarken **Düşük**, günlük kullanımda **Normal**, dev fabrikalar ve hızlı keşif için **Yüksek**. Çekirdek ve
öncelik hemen değişir; yeni RAM ayarı için `yeniden` yaz.

---

<a id="arkadaslar"></a>
## Arkadaşların internetten bağlansın (playit.gg)

![Kurulum adımı: Arkadaşların internetten bağlanabilsin mi?](images/screens/friends-tr.png)

Çoğu ev internetinde (CGNAT) arkadaşların bilgisayarına doğrudan bağlanamaz. [playit.gg](https://playit.gg) bunu bedava
çözer ve sana `bir-sey.joinmc.link` gibi sabit bir adres verir.

**Kurmak için** ilk açılıştaki **Arkadaşlar** adımını ya da sonra **Ayarlar → Arkadaş bağlantısı (playit)**'i kullan:

1. SyHost playit'i kendi klasörüne indirir (`Data\tools\playit`). SyHost 0.5.0'ın playit'i hâlâ `Program Files`'ta
   duruyorsa onun yerine o kullanılır.
2. Tarayıcında playit.gg açılır: hesabın yoksa bedava oluştur, varsa giriş yap, sonra bu bilgisayarı onayla.
3. playit'in tünel sayfası açılır: **Add Tunnel → Minecraft Java → Continue →** bölge **Automatic (Free) → Create Tunnel**.
   Simple Voice Chat modunu kullanıyorsan bir de **MC: Simple Voice Chat** tüneli oluştur.
4. Adresleri SyHost'a yapıştır. Sesli sohbet adresini SyHost modun ayarlarına kendisi yazar.

**playit yalnızca SyHost açıkken çalışır.** SyHost onu kendisiyle birlikte açar ve kapatır. Bir Windows hizmeti
değildir, bilgisayar açılırken başlamaz.

**Arkadaşını çağırmak için** sunucu ekranında `kopyala` yaz ve adresi Discord'a yapıştır. Arkadaşın **aynı modpack'in
aynı sürümünü** açar (Modrinth App, Prism Launcher…), **Çok Oyunculu → Sunucu Ekle**'ye gider ve adresi yapıştırır.

playit olmadan da kendi bilgisayarından `localhost` ile girebilirsin; aynı evdeki ağda olanlar da bilgisayarının yerel IP
adresiyle bağlanabilir. İnternetin gerçek (public) bir IP alıyorsa ve TCP 25565 portunu bilgisayarına
yönlendirirsen playit'e yine gerek kalmaz.

<a id="java"></a>
## Java

- SyHost önce bilgisayarında zaten kurulu bir Java arar (`Program Files` içindeki Microsoft Build of OpenJDK ya da
  Eclipse Temurin).
- Sunucu eklerken doğru sürüm yoksa **Eclipse Temurin**'i (Adoptium'dan) SyHost klasöründeki `Data\tools\java-<sürüm>`
  içine indirir. Adoptium'un SHA-256 sağlama toplamı alınabildiyse indirileni onunla doğrular; her durumda o Java'yı
  kullanmadan önce `java -version` çalışıyor mu diye bakar. Kurulum programı yok, yönetici izni yok, klasörün dışına
  hiçbir şey.
- Her sunucu kendi Minecraft sürümünün istediği Java'yı kullanır: 1.20.5 ve sonrası → Java 21, 1.17 ile 1.20.4 arası → 17,
  daha eskiler → 8, Minecraft 26.x → 25.
- **Ayarlar → Java** SyHost'un kullanabildiği sürümleri gösterir, Enter'la Java 21'i indirir.

<a id="yedekler"></a>
## Yedekler

- **Otomatik:** sunucu açıkken 3 saatte bir (Ayarlar → Otomatik yedek: 1 ile 24 saat arası, 0 = kapalı).
- **İstediğin an:** `yedek` yaz.
- Dünya önce diske kaydedilir, sonra sen oynamaya devam ederken sıkıştırılır:
  `<sunucu klasörü>\yedekler\world-2026-11-27_14-02-41.zip`.
- Yalnızca en yeni **10** yedek saklanır (Ayarlar → Saklanacak yedek).
- Bir yedeği geri yüklemek için: sunucuyu kapat, `world` klasörünün adını değiştir, boş bir `world` klasörü aç ve
  yedeği onun içine çıkar.

<a id="ayarlar"></a>
## Eklentiler

Ana menüde **E** (yalnızca SyHost Modern). Eklenti, SyHost'un yanında çalışan ayrı bir programdır; SyHost onu indirir, SHA-256'sını
doğrular ve sen isteyince açar. SyHost'un içine hiçbir şey yüklenmez, kendiliğinden hiçbir şey başlamaz.

- Üstteki çubuk konsol süzgecine benzer: **[● Resmî] [● Topluluk]** (**Ctrl+1**, **Ctrl+2**) ve bir etiket (**Tab**: RAM, Mod, Yedek, Ağ, Araç).
- **Resmî** eklentileri SyHost ekibi seçer; adresleri ve SHA-256'ları SyHost'ta sabittir. İlki veyselpavyoncuoglu'nun
  [FRS](https://github.com/veyselpavyoncuoglu/FRS)'si (MIT): Windows'un RAM'ini temizler, belleğin nereye gittiğini gösterir. Açılırken Windows
  yönetici izni ister. Sunucunun Java belleğini **küçültmez**; bunun için sunucu profilindeki *Java belleğini temizle*'yi kullan.
- **Topluluk** eklentileri (**A**): bir GitHub deposu yaz (`sahip/depo`). SyHost son sürümündeki `.exe`'yi alır ve yalnızca GitHub SHA-256'sını
  gösteriyorsa kurar. SyHost ekibi bunları incelemedi: SyHost bunu söyler ve önce sorar.
- **Enter** kurar ya da açar, **U** günceller, **Del** kaldırır. Dosyalar `Data\plugins` içinde durur.

## MCP sunucusu

Ana menüde **M** (yalnızca SyHost Modern). MCP sunucusu bir yapay zekâ aracının (ör. Claude Code) SyHost'u senin gibi görmesini ve yönetmesini
sağlar: sunucular, konsol, ayarlar, yedekler, eklentiler, hatta sunucu kurmak.

- **Varsayılan kapalıdır.** Açıkken `http://127.0.0.1:13380/mcp` adresini (yalnızca bu bilgisayar) dinler ve MCP ekranındaki token'ı ister
  (**T** gösterir, **C** bağlantı komutunu kopyalar, **R** yeni token yapar).
- Araçlar üç katmandadır: **Okuma** (gözlem), **Yazma** (aç/kapat, komut, ayar, yedek, kurulum) ve **Tehlikeli** (zorla kapat, listeden çıkar,
  eklenti çalıştır, güncelleme kur, online-mode). Okuma ve Yazma açık gelir, Tehlikeli **kapalıdır**; her aracı tek tek açarsın (**Space**).
  Son çağrılar ekranın altında listelenir.
- Claude Code'a bağlamak için: `claude mcp add --transport http --scope user syhost http://127.0.0.1:13380/mcp --header "Authorization: Bearer <token>"`.
- SyHost `Host` ve `Origin` başlıklarını denetler, bu yüzden bir web sayfası ona ulaşamaz. Uygulamada yapabildiğin her şeyi açtığın bir araç
  yapabilir; token'ı parola gibi koru.

## Ayarlar

Ana menüde **F9**'a bas. Her değişiklik hemen kaydedilir.

| Ayar | Ne yapar |
| --- | --- |
| Dil | English, Türkçe ya da 日本語. Explorer'daki klasör adları da ona uyar |
| Sunucu klasörü | Yeni sunucuların kurulacağı yer (varsayılan: SyHost klasöründeki `Servers`) |
| Masaüstü kısayolu · Başlat menüsü kısayolu | Açık ya da kapalı |
| Yazı boyutu | Yazının boyu; pencere ona göre büyür ya da küçülür |
| Arkadaş bağlantısı (playit) | Arkadaş bağlantısını kur ya da yeniden bağla |
| Java | SyHost'un bulduğu Java sürümleri; Enter Java 21'i SyHost klasörüne indirir |
| Maksimum oyuncu | Bundan sonra kurulan sunucular için |
| Otomatik yedek · Saklanacak yedek | Kaç saatte bir (0 = kapalı) ve kaç tane |
| Çökerse yeniden başlat | Açık ya da kapalı |
| Güncelleme | Otomatik (varsayılan), Sor ya da Kapalı. Otomatik, yeni SyHost'u arka planda indirir ve SyHost'u bir sonraki açışında kurar |
| Vurgu rengi | Ekranların ana rengi: Kırmızı (varsayılan), Turuncu, Yeşil, Turkuaz, Mavi ya da Mor. Gri ve beyaz tonlar değişmez |
| Tuşlar | İşlev tuşlarını (F1, F2, F7…) değiştir: satırda Enter'a bas, sonra yeni tuşa bas (F1-F12, Ctrl+harf ya da Alt+harf). Del varsayılanı geri getirir |
| Arka plan | Menülerin hareketli arka planı: Yıldızlar (varsayılan), Yağmur, Su dalgaları, Ateş, Kar, Ateş böcekleri ya da Kapalı. Listenin arkasında hemen görürsün |
| Efekt yoğunluğu | Kaç yıldız, damla, alev... 1 (az) - 5 (çok); 3 varsayılandır |
| Sunucu olayları | Sunucu kapanırken, açılınca, oyuncu girip çıkınca ya da çökünce mesaj ve ses. Hepsi varsayılan olarak kapalı |
| Klasörü aç | SyHost klasörünü Explorer'da açar |
| SyHost'u kaldır | Bkz. [Kaldırma](#kaldirma) |

<a id="guncelleme"></a>
### Sunucu olayları

Ayarlar → **Sunucu olayları**. Her olay sen açana kadar **kapalıdır**. Denemek için **T**'ye bas.

| Olay | Ne olur |
| --- | --- |
| Sunucu kapanırken | Oyunculara mesajın ve bir Minecraft sesi gider, ayarladığın bekleme (varsayılan 5 sn) bitince sunucu kapanır. F10'da ve `durdur` / `yeniden` komutlarında çalışır. Yer tutucular: `{sn}` saniye, `{sunucu}` sunucu, `{oyuncular}` oyuncu sayısı |
| Sunucu açılınca | Bu bilgisayarda Windows sesi çalar ve bildirim çıkar |
| Oyuncu girince | Oyuncuya karşılama mesajı ve sesi gider (`{oyuncu}` adıdır) |
| Oyuncu çıkınca | Kalan oyunculara mesaj gider |
| Sunucu çökünce | Bu bilgisayarda Windows sesi çalar ve bildirim çıkar |

Minecraft sesi herhangi bir ses kimliği olabilir (`minecraft:block.note_block.bell`, `minecraft:entity.player.levelup`…); her oyuncunun kendi yerinde çalar.
Oyuncu adları ve ses kimlikleri sunucuya gitmeden denetlenir; tuhaf bir ad komut ekleyemez.

## Güncelleme

**1.3.0'dan itibaren SyHost kendini günceller; 1.3.9'dan itibaren hemen yapar.** SyHost açılışta ve **5 dakikada bir** GitHub'dan son sürüme bakar
(GitHub'ın "değişmedi" cevabını kullanır, bu yüzden çok hafiftir). Bir sürüm yayınlandığı an 1.3.9 ve üstü olanlara dakikalar içinde ulaşır;
1.3.0-1.3.5 sürümleri 6 saatte bir bakar ve yalnızca bir sonraki açılışta kurar. **Ayarlar → Güncelleme**'den ne olacağını seçersin:
- *Otomatik* (varsayılan): indirir ve denetler, başarım tarzı küçük bir bildirim gösterir (**★ Yeni yama notları! v1.3.9**), sunucu çalışmıyorsa ve kurulum
  sürmüyorsa 15 saniye sonra kendini kapatıp yeni sürümle yeniden açar (**Esc** bu oturum için erteler). Sunucu açıksa ona dokunmaz: bildirim sunucuyu
  kapatmanı söyler, sunucu kapanır kapanmaz güncelleme kurulur.
- *Sor*: yalnızca haber verir; Ayarlar'da Enter ile kurarsın.
- *Kapalı*: hiç bakmaz.

Yeni sürümün yama notlarını okumak için ana menüde **W**'ye (sunucu ekranında **Ctrl+W**) bas; güncellemeden sonra aynı bildirim **Güncellendi!** der ve
**W** az önce aldığın sürümün notlarını açar. İndirilen dosya, sürüm sayfasındaki SHA-256'ya, boyuta ve kendi sürüm numarasına karşı denetlenir; bir şey
tutmazsa hiçbir şey değişmez ve SyHost asla eski bir sürüme dönmez. Her adım `Data\guncelleme.log` dosyasına yazılır; güncelleme gelmezse nedenini görebilirsin.
1.3.0'dan önceki sürümlerde güncelleyici yoktur: onları bir kez elle güncelle.

Elle güncellemek için:

1. Yeni SyHost'u [Releases sayfasından](https://github.com/sykait/SyHost/releases/latest) indir.
2. SyHost açıksa kapat.
3. Yeni dosyayı aç. Klasör adımında SyHost klasörünü seç: SyHost kısayollarının açtığı klasörü kendisi önerir
   (**Bilgisayardaki SyHost'u güncelle**) ve "Burada zaten SyHost var; güncellenip açılacak." der.
4. SyHost o klasördeki `SyHost.exe`'yi yenisiyle değiştirir ve açar. Sunucuların, dünyaların, ayarların, Java ve playit
   bağlantın olduğu gibi kalır.

**Bilgisayardaki SyHost'u güncelle**'yi seçtiğinde oradaki SyHost zaten daha yeniyse yalnızca açılır, değiştirilmez.

<a id="kaldirma"></a>
## Kaldırma

![Kaldır: neyin silineceğini sen seçersin](images/screens/uninstall-tr.png)

**Ayarlar → SyHost'u kaldır**'ı aç. SyHost (ya da SyHost 0.5.0) klasörün **dışında** ne bıraktıysa her biri ayrı bir
satırda listelenir; **Boşluk** tuşuyla sen seçersin:

- Masaüstü ve Başlat menüsü kısayolları ve (SyHost kurduysa) senin kullanıcına kurduğu yazı tipi. Bunlar seçili gelir.
- SyHost 0.5.0'ın bilgisayarda bıraktıkları: eski veri klasörü, eski program klasörü, `Program Files`'taki playit,
  Windows'a kurulan yazı tipi ve bilgisayarda kurulu Java (Microsoft OpenJDK ve Eclipse Temurin 8; 0.5.0 bunları böyle
  kurmuştu). Bunların hiçbiri seçili gelmez.
  **Java hiçbir zaman kendiliğinden seçilmez**, çünkü başka programlar da kullanıyor olabilir. "Windows izin isteyecek"
  yazan satırlar yönetici izni ister. Yeni SyHost bu playit'i, yazı tipini ve Java'yı durdukları sürece kullanmaya
  devam eder: silmeden önce [0.5.0'dan geçiş](#gecis) bölümünü oku.
- **SyHost klasörünün kendisi**, içindeki sunucular ve dünyalarla birlikte. Satırında onunla birlikte kaç sunucunun
  gideceği yazar: `Servers` içindeki her klasör sayılır, listeden kaldırdığın sunucular da. Seçili gelmez; seçersen
  SyHost bir kez daha Enter'a basmanı ister. SyHost kapanırken klasörün içindeki her şeyi siler, sonra klasörü
  Explorer'da gösterir: kalanı oradan silersin (`SyHost.exe`, SyHost Legacy'de `App` klasörü de, bir de başka bir
  programın hâlâ açık tuttuğu dosyalar). SyHost klasörü başka bir yeri gösteren bir bağlantıysa (junction ya da bir
  klasöre bağlanmış bir sürücü) bu satır hiç çıkmaz.

**Enter** seçilenleri kaldırır. Son ekranda yalnızca **SyHost'u kapat** vardır, yani SyHost en sonunda kapanır.
Klasörü tutarsan SyHost işi bitince onu Explorer'da gösterir; istediğin zaman kendin silebilirsin (hiçbir şey seçmeden
Enter'a basarsan doğrudan o ekrana geçilir). SyHost klasörünün dışındaki sunuculara asla dokunulmaz.

<a id="gecis"></a>
## 0.5.0'dan geçiş

- Yeni SyHost'u indirip [İlk açılış](#ilk-acilis)'taki gibi aç. Eski tek satırlık PowerShell kurulumu artık kullanılmıyor.
- SyHost 0.5.0 verilerini `%LOCALAPPDATA%\SyHost` içinde tutuyordu. Yeni SyHost kendi klasöründe ilk kez açıldığında
  ayarlarını, sunucu listeni ve playit bağlantını kendi `Data` klasörüne **bir kez kopyalar**.
- **Eski klasör silinmez.** SyHost içine kısa bir not bırakır. Sonra istersen Ayarlar → SyHost'u kaldır →
  *Eski sürümün veri klasörü* ile silebilirsin. O ekranda Masaüstü ve Başlat menüsü kısayolları (SyHost kendi yazı
  tipini kurduysa o da) seçili gelir: yalnızca 0.5.0'dan kalanları temizlemek istiyorsan önce bu satırların seçimini
  Boşluk ile kaldır. Enter seçilenleri kaldırır, en sonunda da SyHost kapanır (**SyHost'u kapat**).
- **Sunucuların olduğu yerde kalır** (ör. `%USERPROFILE%\SyHost Sunuculari`) ve oradan çalışmaya devam eder. Yeni
  sunucular SyHost klasöründeki `Servers` içine kurulur; 0.5.0'da kendin başka bir sunucu klasörü seçtiysen o korunur
  (Ayarlar → Sunucu klasörü).
- **0.5.0'ın bilgisayara kurduklarını, durdukları sürece yeni SyHost da kullanır**; yani bunlar yalnızca eskiden kalan
  şeyler değildir:
  - `C:\Program Files\playit_gg` içindeki **playit**: SyHost'un `Data\tools\playit` içinde kendi playit'i olmadığı
    sürece o kullanılır. Silersen **Ayarlar → Arkadaş bağlantısı (playit)** ile playit'i yeniden bağla; SyHost da
    playit'i kendi klasörüne indirir.
  - `Program Files` içindeki **Java**: silersen, onu kullanan sunucular SyHost o Java'yı kendi klasörüne indirene kadar
    açılmaz (SyHost ör. "Java 21 bulunamadı" der). **Ayarlar → Java** Java 21'i indirir; sunucu eklemek de paketin
    istediği Java'yı SyHost klasörüne indirir.
  - `C:\Windows\Fonts` içindeki **Cascadia Mono yazı tipi**: SyHost kendi kopyasını senin kullanıcına yalnızca kurulum
    sırasında kurar; bunu sonradan silersen logo ve animasyonlar düzgün görünmeyebilir.
- Kısayollar adımı eski kısayolları yeni SyHost'u açanlarla değiştirir.
- Sonra başka, ayrı bir SyHost kopyası açarsan eski verileri yeniden kopyalamadan önce sorar (aynı playit bağlantısını
  kullanan iki kopya birbirini bozar).

---

<a id="guvenlik"></a>
## Güvenlik ve virüs tarayıcıları

SyHost sıradan bir programdır ve öyle davranmaya çalışır:

- İhtiyaç duyduğu her şey kendi klasöründe durur (yukarıdaki "SyHost klasörü" bölümüne bak). Bir SyHost klasörünün
  dışından açılınca (ilk açılış ya da İndirilenler'den güncelleme) SyHost Legacy `%TEMP%\SyHost-Terminal-…` içindeki
  geçici bir kopyadan çalışır; bu kopya SyHost kapanınca silinir. Yönetici iznini yalnızca eski 0.5.0 kurulumunun
  bütün bilgisayara kurduğu bir şeyi kaldırmayı seçtiğinde ister (Ayarlar → SyHost'u kaldır): yazı tipi için Windows
  izin penceresinde SyHost'un kendisi görünür, playit ve Java için onların kendi Windows Installer'ı.
- Hiçbir zaman gizli bir PowerShell ya da cmd penceresi açmaz ve kodlanmış komut vermez. Çalışırken metinden kod
  üretmez, dosyalardaki "internetten indirildi" işaretini silmez ve kendini yardımcı bir programla silmez. Senin için
  çalıştırdığı programlar (sunucunun Java'sı, mod yükleyicisinin kurucusu, playit, SyHost Legacy'de de takılan bir
  kurucuyu durdurmak için Windows'un `taskkill`'i) kendi pencereleri olmadan çalışır; sunucunun konsolu SyHost'un
  ekranında görünür. Kaldırırken klasörün içini SyHost açıkken boşaltır; kalanı Explorer'dan sen silersin.
- Java'yı Adoptium'dan, playit'i playit'in GitHub sürümlerinden, mod yükleyicisini NeoForge, Forge ya da Fabric'ten
  indirir; mod yükleyicisi de Minecraft'ı ve kitaplıklarını Mojang'dan alır. Modlar açtığın `.mrpack` dosyasındaki
  adreslerden gelir (Modrinth paketlerinde: Modrinth'in CDN'i, GitHub ya da GitLab) ve yalnızca paketin verdiği SHA-1
  ya da SHA-512 ile tutarsa saklanır. Java, Adoptium bir SHA-256 verdiğinde onunla denetlenir. İndirilen playit
  yalnızca GitHub'ın verdiği SHA-256 ile tutuyorsa (GitHub verdiyse) ve Windows imzasını geçerli buluyorsa saklanır.
  SyHost 0.5.0'ın `Program Files`'a kurduğu playit olduğu gibi kullanılır.
- Windows açılınca hiçbir şey başlamaz. playit yalnızca SyHost açıkken çalışır. Windows ya da bir güvenlik programı
  playit'i engellerse SyHost durmadan yeniden denemez: konsolda yazar; **Ayarlar → Arkadaş bağlantısı (playit) →
  Devam** yeniden dener.

### SyHost'un temiz olduğunu kendin denetle

Bize inanmak zorunda değilsin. Aşağıdakilerin hepsi kontrol edilebilir:

- **Kaynak kodu açık.** SyHost'un her satırı (iki sürüm, derleme betikleri ve testler) bu depoda.
- **Exe açıkta derlenir.** Releases sayfasındaki dosyaları özel bir bilgisayar değil, GitHub Actions
  ([`release.yml`](../.github/workflows/release.yml)) etiketli commit'ten derler. Testler geçmezse sürüm yayınlanmaz.
- **Karmayı karşılaştır.** Sürüm notlarının sonunda her exe'nin SHA-256'sı yazar. PowerShell'de
  `Get-FileHash .\SyHost-1.3.9.exe` aynı değeri vermeli.
- **Kendin tara.** Exe'yi [VirusTotal](https://www.virustotal.com/)'a yükle ya da SHA-256'sını
  [VirusTotal aramasına](https://www.virustotal.com/gui/home/search) yapıştır; onlarca tarayıcının ne dediğini görürsün. İmzasız ve tanınmayan her
  programı bir iki tarayıcı işaretleyebilir; öyle olursa aşağıya bak.
- **1.3.5 için VirusTotal sayfaları (önceki sürüm; 1.3.9'unkiler derlendikten sonra eklenir)** (SHA-256 ile): [SyHost-1.3.5.exe](https://www.virustotal.com/gui/file/825254e60a3662d7085b985b349482b33c434c84e854ee702b33e7e48ca8e5bf) ·
  [SyHost-Legacy-1.3.5.exe](https://www.virustotal.com/gui/file/b2a0eb787be25367e9c455fde89e020ddb0ae18b529c9ca5b308c3c74c4a093f). VirusTotal bir sonuç göstermek için dosyanın bir kez yüklenmiş olmasını ister;
  bu yüzden sayfa taranana kadar "Item not found" diyebilir. Exe'yi kendin yükleyip gösterdiği SHA-256'yı yukarıdakiyle karşılaştırabilirsin.
- **Her sürümde Microsoft Defender çalıştırılır:** `tests\av\Test-Defender.ps1` betikleri ve iki exe'yi tarar,
  `tests\av\Test-Lint.ps1` ise kötü amaçlı yazılımın sık kullandığı kalıplar (gizli kabuk, kodlanmış komut, metinden kod üretme,
  "internetten indirildi" işaretini silme) kodda ya da exe'lerde görünürse derlemeyi durdurur.
- **Telemetri yok, hesap yok, reklam yok.** SyHost senin hakkında hiçbir yere bir şey göndermez. Bağlantıları yalnızca aşağıda sayılan indirmeler ve
  güncelleme için GitHub'ın sürüm bilgisidir (istek yalnızca SyHost'un sürüm numarasını taşır). İsteğe bağlı MCP sunucusu yalnızca bu bilgisayarı dinler,
  varsayılan kapalıdır ve token ister.
- **Güncellemeler ve eklentiler doğrulanır.** Yeni SyHost da, her eklenti de yalnızca SHA-256'sı sürüm sayfasındakiyle tutuyorsa kurulur;
  tutmuyorsa hiçbir şey değişmez.

SyHost henüz dijital olarak imzalı değil; bu yüzden SmartScreen ilk açılışta uyarabilir ve bir güvenlik programı hiç
görmediği bir dosyaya karşı fazladan temkinli olabilir. Seninki SyHost'u işaretlerse:

1. Dosyanın gerçek olduğunu denetle: SHA-256 değeri sürüm notlarının sonundakiyle aynı olmalı
   (PowerShell'de: `Get-FileHash .\SyHost-1.3.9.exe`).
2. Üreticisine yanlış tespit olarak bildir. Microsoft Defender için:
   [microsoft.com/wdsi/filesubmission](https://www.microsoft.com/wdsi/filesubmission) ("yanlış algılandı").
3. Başkaları da bilsin diye GitHub'da bir issue aç.

Virüs tarayıcını kapatma ve SyHost için dışlama ekleme.

Geliştiriciler için: `tests\av\Test-Lint.ps1` (CI'da çalışır), güvenlik programlarının kötü amaçlı yazılımla
ilişkilendirdiği bir kalıp geri gelirse hata verir; `tests\av\Test-Defender.ps1` sürüm çıkmadan önce betikleri ve iki
exe'yi bilgisayardaki Microsoft Defender ile denetler.

<a id="sss"></a>
## Sık sorulanlar

**playit şart mı?**
Hayır. playit olmadan kendi bilgisayarından (`localhost`) oynayabilirsin, aynı evdeki ağda olanlar da bağlanabilir.
Arkadaşların internetten bağlanacaksa ve internetin CGNAT arkasındaysa (Türkiye'de çok yaygın) playit gerekir.

**Bilgisayarımı yavaşlatır mı?**
SyHost'un kendisi çok hafiftir. Sunucu, performans paketinin izin verdiği kadarını kullanır (F3): ağır bir oyun
oynarken **Düşük**, diğer zamanlarda **Normal** seç.

**Aynı anda iki sunucu açabilir miyim?**
Hayır, bir seferde bir sunucu. Bir sunucu çalışırken SyHost ikincisini başlatmaz.

**Yönetici izni gerekir mi?**
Hayır. Java, playit ve yazı tipi senin kullanıcı alanına gider. Yalnızca eski 0.5.0 kurulumunun bütün bilgisayara
kurduklarını kaldırırken Windows izin ister.

**Dosyalarım nerede?**
SyHost klasöründe: sunucular `Servers` içinde (ya da Ayarlar'da seçtiğin sunucu klasöründe), geri kalan her şey
`Data` klasöründe, yedekler her sunucunun `yedekler` klasöründe. Ayarlar → Klasörü aç seni oraya götürür.

**Hangi modpack'ler çalışır?**
NeoForge, Forge ve Fabric için Modrinth `.mrpack` paketleri. Paketin istediği Java (8, 17, 21 ya da 25) bilgisayarında
yoksa indirilir.

**Hangi sürümü indirmeliyim?**
SyHost Modern'i, yani `SyHost-1.3.9.exe`'yi. SyHost Legacy (Terminal), PowerShell betiklerini okumayı sevenler için aynı uygulamadır.

**Mac ya da Linux?**
Yalnızca Windows 10 ve 11.

---

<a id="derleme"></a>
## Kaynaktan derleme

Windows, [.NET 10 SDK](https://dotnet.microsoft.com/download) ve Visual Studio C++ derleme araçları (tek dosyalık
NativeAOT derlemesi için) gerekir; bir de Windows'la gelen Windows PowerShell 5.1.

```powershell
build\Build.ps1                       # hızlı derleme denetimi (Debug)
build\Build.ps1 -Publish              # dist\SyHost.exe: SyHost Modern (C#), tek dosya
build\Build.ps1 -Publish -Terminal    # ayrıca dist\SyHost-Terminal.exe: SyHost Legacy (Terminal)
tests\parity\Run-Parity.ps1           # derler, sonra iki sürümü ekran ekran karşılaştırır
build\Render-Screens.ps1              # docs\images\screens içindeki ekran görüntülerini yeniden çizer
```

**İki sürüm, tek ekran.** SyHost bir PowerShell betiği olarak başladı. **SyHost Modern** (`src/SyHost`) onun C#'a
aktarılmış hâlidir; .NET 10 NativeAOT ile tek bir `SyHost.exe` olarak derlenir ve ölçü odur. **SyHost Legacy**
(`legacy/src`) aynı özelliklere kavuşturulmuş PowerShell uygulamasıdır; başlatıcı exe'si betikleri içinde taşır.

**Eşlik (parity) testi** ikisini aynı tutar. `tests/parity/scenarios` içindeki her senaryo uygulamanın bir anını
anlatır: ekran, dil, sunucular, (dondurulmuş) saat, hatta basılacak tuşlar. İki sürüm de o anı renkleriyle birlikte
tek bir metin karesi olarak çizer (`SyHost.exe --frame` ve `SyHost.ps1 -TestFrame`) ve iki kare bayt bayt aynı olmak
zorundadır. CI bunu `main`'e yapılan her push'ta ve her pull request'te çalıştırır. Bu sayfadaki ekran görüntüleri de
böyle senaryolardan (`docs-*.json`) `build\Render-Screens.ps1` ile çizilir.

**Metinler** üç dillidir. Temel tablo `legacy/src/Lang.ps1` ve `src/SyHost/App/Lang.Table.cs` içindedir; ikisi elle aynı
tutulur. Yeni ekranların metinleri C# tarafında yazılır (`src/SyHost/App/Lang.Screens.cs`,
`src/SyHost/Setup/Lang.Portable.cs`, `src/SyHost/Core/Installer.cs`, `src/SyHost/Core/Tray.cs`) ve
`build\Sync-Lang.ps1` bunları `legacy/src/Lang.Screens.ps1` dosyasına kopyalar (`build\Sync-Lang.ps1 -Check` yalnızca
kopyanın güncel olup olmadığına bakar).

<a id="proje-duzeni"></a>
## Proje düzeni

```
SyHost/
├── src/
│   ├── SyHost/             SyHost Modern (C#, .NET 10, NativeAOT)
│   │   ├── App/            ekranlar: ana menü, sunucu, yeni sunucu, ilk açılış, ayarlar, kaldır; metinler
│   │   ├── Core/           Windows katmanı, sunucu kurulumu, Java, tepsi simgesi, ayar dosyaları
│   │   ├── Setup/          SyHost klasörü, kısayollar, yazı tipi, eski verinin taşınması, kaldırma, klasör simgeleri
│   │   └── Assets/         uygulama ve klasör simgeleri
│   └── SyHost.Terminal/    SyHost Legacy'nin başlatıcısı (PowerShell uygulamasını içinde taşıyan tek exe)
├── legacy/                 SyHost Legacy (Windows PowerShell 5.1)
│   ├── src/                SyHost.ps1 ve parçaları, C# yardımcıları, metinler
│   ├── config/             varsayılan ayarlar (iki sürüm de kullanır)
│   └── fonts/              Cascadia Mono, SyHost Craft (SIL Open Font License 1.1)
├── build/                  Build.ps1, Sync-Lang.ps1, Render-Screens.ps1, Build-Banner.ps1, Build-Icons.ps1
├── tests/parity/           Run-Parity.ps1 ve senaryolar
├── docs/                   bu sayfa (Türkçe ve 日本語), resimler, sürüm notları
└── .github/workflows/      CI ve sürüm yayınlama
```

---

## Nasıl yapıldı

SyHost'un özelliklerini, akışını ve görünüşünü **sykait** tasarladı ve yönetti.
Kod, yapay zekâ kodlama araçlarıyla birlikte yazıldı.

## Lisans ve kredi

SyHost **kaynak görünür** bir projedir: kodu görebilir, indirebilir ve kişisel olarak kullanabilirsin.
**Bu projeyi kullanarak bir şey yapıp paylaşırsan kredi vermek zorunludur:**

> Bu proje **SyHost** (yapımcı: **sykait**) projesine dayanmaktadır — https://github.com/sykait/SyHost

Satış ve ticari kullanım yazılı izin olmadan yasaktır. Ayrıntılar: [LICENSE.md](../LICENSE.md).
Cascadia Mono yazı tipi SIL Open Font License 1.1 ile lisanslıdır ([legacy/fonts/OFL.txt](../legacy/fonts/OFL.txt)).
SyHost küçük bir sürpriz yazı tipi de taşır, "SyHost Craft": Idrees Hassan'ın [Monocraft](https://github.com/IdreesInc/Monocraft)'ı ve
Cascadia Mono'nun çizgi işaretleri; o da SIL Open Font License 1.1 ile ([ayrıntı](../legacy/fonts/OFL-SyHostCraft.txt)).

Minecraft, Mojang Studios'un ticari markasıdır. SyHost, Mojang veya Microsoft ile bağlantılı değildir.
