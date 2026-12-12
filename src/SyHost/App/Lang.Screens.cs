// =====================================================================
//  SyHost - yeni ekranların metinleri (ilk açılış, arkadaş bağlantısı,
//  ayarlar, kaldır) ve ana menü/sihirbaz eklemeleri
//  Her satır: Tx("Türkçe", "English", "日本語")
// =====================================================================
namespace SyHost;

static partial class Lang
{
    static partial void AddFirstRun()
    {
        // ---------- Başlık ve adımlar ----------
        Tx("HOŞ GELDİN", "WELCOME", "ようこそ");
        Tx("Adım {0}/{1}", "Step {0}/{1}", "ステップ {0}/{1}");
        Tx("Birkaç adımda her şey hazır.", "A few steps and you're all set.", "数ステップですべて準備できます。");
        Tx("Dil", "Language", "言語");
        Tx("Konum", "Location", "場所");
        Tx("Eski veriler", "Old data", "以前のデータ");
        Tx("Sistem", "System", "システム");
        Tx("Arkadaşlar", "Friends", "フレンド");
        Tx("Yazı tipi", "Font", "フォント");
        Tx("Kısayollar", "Shortcuts", "ショートカット");
        Tx("Hazır", "Done", "完了");
        Tx("DİL", "LANGUAGE", "言語");
        Tx("KURULUM YERİ", "INSTALL LOCATION", "インストール先");
        Tx("ESKİ VERİLER", "OLD DATA", "以前のデータ");
        Tx("SİSTEM", "SYSTEM", "システム");
        Tx("ARKADAŞ BAĞLANTISI", "FRIEND CONNECTION", "フレンド接続");
        Tx("YAZI TİPİ", "FONT", "フォント");
        Tx("KISAYOLLAR", "SHORTCUTS", "ショートカット");
        Tx("HAZIR", "ALL SET", "準備完了");

        // ---------- Dil ve konum ----------
        Tx("Dil daha sonra Ayarlar'dan değiştirilebilir.", "You can change the language later in Settings.", "言語はあとから設定で変更できます。");
        Tx("SyHost nereye kurulsun? Ayarların ve sunucuların bu klasörde durur.", "Where should SyHost live? Your settings and servers are kept in this folder.", "SyHost をどこに置きますか？設定とサーバーはこのフォルダーに保存されます。");
        Tx("önerilen", "recommended", "おすすめ");
        Tx("Başka bir klasör seç...", "Choose another folder...", "別のフォルダーを選ぶ...");
        Tx("Bilgisayardaki SyHost'u güncelle: {0}", "Update the SyHost on this PC: {0}", "この PC の SyHost を更新: {0}");
        Tx("Bu klasör OneDrive ile eşitleniyor. Sunucu dosyaları büyük ve sürekli değişir; OneDrive dışında bir yer önerilir.",
           "This folder syncs with OneDrive. Server files are big and change all the time, so a folder outside OneDrive is recommended.",
           "このフォルダーは OneDrive と同期されています。サーバーのファイルは大きく常に変化するため、OneDrive の外をおすすめします。");
        Tx("Yine de buraya kurmak için tekrar Enter'a bas.", "Press Enter again to install here anyway.", "それでもここにインストールする場合は、もう一度 Enter を押してください。");
        Tx("Bu klasöre yazılamıyor. Başka bir yer seç.", "This folder can't be written to. Choose another one.", "このフォルダーには書き込めません。別の場所を選んでください。");
        Tx("Burada zaten SyHost var; güncellenip açılacak.", "SyHost is already here; it will be updated and opened.", "ここにはすでに SyHost があります。更新して開きます。");
        Tx("Oradaki SyHost daha yeni ({0}); yalnızca açılacak.", "The SyHost there is newer ({0}); it will just be opened.", "そちらの SyHost のほうが新しいため（{0}）、開くだけにします。");
        Tx("SyHost orada açık. Önce onu kapat, sonra tekrar dene.", "SyHost is running there. Close it first, then try again.", "そちらの SyHost が起動中です。閉じてからもう一度お試しください。");
        Tx("SyHost'un kurulacağı klasörü seç", "Choose a folder for SyHost", "SyHost を置くフォルダーを選択");
        Tx("kur", "install", "インストール");

        // ---------- Eski veriler ----------
        Tx("Eski ayarların taşındı", "Your old settings came along", "以前の設定を引き継ぎました");
        Tx("{0} sunucu ve ayarların bu klasöre kopyalandı.", "{0} servers and your settings were copied into this folder.", "{0} 台のサーバーと設定をこのフォルダーにコピーしました。");
        Tx("playit bağlantın da taşındı.", "Your playit connection came along too.", "playit の接続も引き継ぎました。");
        Tx("Eski klasör silinmedi: {0}", "The old folder was not deleted: {0}", "以前のフォルダーは削除していません: {0}");
        Tx("Eski verilerin daha önce şuraya taşınmış: {0}", "Your old data was already moved to: {0}", "以前のデータはすでに次の場所へ移されています: {0}");
        Tx("İki SyHost aynı playit bağlantısını kullanırsa birbirini bozar.", "Two SyHosts using the same playit connection get in each other's way.", "2 つの SyHost が同じ playit 接続を使うと競合します。");
        Tx("Buraya da kopyala", "Copy it here too", "ここにもコピーする");
        Tx("Kopyalama, temiz başla", "Don't copy, start fresh", "コピーせずに新しく始める");

        // ---------- Sistem, Java, yazı tipi ----------
        Tx("SyHost Windows 10 veya 11 ister.", "SyHost needs Windows 10 or 11.", "SyHost には Windows 10 または 11 が必要です。");
        Tx("{0} GB RAM, {1} çekirdek", "{0} GB RAM, {1} cores", "RAM {0} GB、{1} コア");
        Tx("Modlu sunucular için en az 8 GB RAM önerilir.", "At least 8 GB of RAM is recommended for modded servers.", "MOD入りサーバーには 8 GB 以上の RAM をおすすめします。");
        Tx("SyHost klasörü: {0}", "SyHost folder: {0}", "SyHost フォルダー: {0}");
        Tx("Java 21 hazır", "Java 21 is ready", "Java 21 の準備完了");
        Tx(" (bilgisayarında kurulu)", " (installed on this PC)", "（この PC にインストール済み）");
        Tx(" (SyHost klasöründe)", " (inside the SyHost folder)", "（SyHost フォルダー内）");
        Tx("Çoğu modpack Java 21 ister. Şimdi indirilsin mi? Yaklaşık 50 MB, yalnızca SyHost klasörüne iner.",
           "Most modpacks need Java 21. Download it now? About 50 MB, saved only inside the SyHost folder.",
           "ほとんどの Modpack には Java 21 が必要です。今ダウンロードしますか？約 50 MB で、SyHost フォルダー内にだけ保存されます。");
        Tx("İndir", "Download", "ダウンロード");
        Tx("Sonra (sunucu kurarken iner)", "Later (it downloads when you add a server)", "あとで（サーバーの追加時にダウンロード）");
        Tx("Eski paketlerin istediği Java 8 ve 17 gerekince kendiliğinden iner.", "Java 8 and 17 for older packs download by themselves when needed.", "古いパック用の Java 8 と 17 は、必要なときに自動でダウンロードされます。");
        Tx("Java 21 indirilemedi: {0}", "Couldn't download Java 21: {0}", "Java 21 をダウンロードできませんでした: {0}");
        Tx("Cascadia Mono yazı tipi hazır", "The Cascadia Mono font is ready", "Cascadia Mono フォントの準備完了");
        Tx("Logonun ve animasyonların doğru görünmesi için Cascadia Mono yazı tipi yalnızca senin kullanıcına kurulacak (yönetici izni gerekmez).",
           "So the logo and animations look right, the Cascadia Mono font will be installed for your user only (no admin rights needed).",
           "ロゴとアニメーションを正しく表示するため、Cascadia Mono フォントをこのユーザーにだけインストールします（管理者権限は不要）。");
        Tx("Yazı tipi kurulamadı. SyHost yine çalışır, bazı semboller farklı görünebilir.", "Couldn't install the font. SyHost still works; some symbols may look different.", "フォントをインストールできませんでした。SyHost は動作しますが、一部の記号の見た目が変わる場合があります。");

        // ---------- Kısayollar ve bitiş ----------
        Tx("Masaüstüne kısayol", "Desktop shortcut", "デスクトップのショートカット");
        Tx("Başlat menüsüne kısayol", "Start menu shortcut", "スタートメニューのショートカット");
        Tx("Masaüstündeki SyHost kısayolu başka bir SyHost'u açıyor; yenisiyle değiştirilecek.", "The SyHost shortcut on your desktop opens another SyHost; it will be replaced with this one.", "デスクトップの SyHost ショートカットは別の SyHost を開きます。このコピー用に置き換えます。");
        Tx("Boşluk", "Space", "Space");
        Tx("aç/kapat", "on/off", "オン/オフ");
        Tx("Her şey hazır!", "All set!", "準備完了！");
        Tx("Sunucu eklemek için ana menüde \"Yeni sunucu ekle\"yi seç ve bir Modrinth paketi (.mrpack) aç.",
           "To add a server, choose \"Add a new server\" in the main menu and open a Modrinth pack (.mrpack).",
           "サーバーを追加するには、メインメニューで「新しいサーバーを追加」を選び、Modrinth パック（.mrpack）を開きます。");
        Tx("Ayarlara her zaman F9 ile ulaşabilirsin.", "Settings are always one key away: F9.", "設定はいつでも F9 で開けます。");
        Tx(" Başla", " Start", " はじめる");

        // ---------- Arkadaş bağlantısı (playit) ----------
        Tx("Çoğu ev internetinde (CGNAT) arkadaşların doğrudan bağlanamaz.", "On most home connections (CGNAT) your friends cannot connect to you directly.", "多くの家庭用回線（CGNAT）では、友達が直接接続できません。");
        Tx("playit.gg bunu bedava çözer ve sana sabit bir adres verir (ör. bir-sey.joinmc.link).", "playit.gg fixes this for free and gives you a fixed address (e.g. some-name.joinmc.link).", "playit.gg が無料で解決し、固定アドレス（例: some-name.joinmc.link）をくれます。");
        Tx("SyHost playit'i sadece kendisi açıkken çalıştırır, bilgisayarın açılışında başlamaz.", "SyHost only runs playit while SyHost itself is open, never at Windows startup.", "SyHost は自身が開いている間だけ playit を動かします。Windows の起動時には動きません。");
        Tx("Arkadaşların internetten bağlanabilsin mi?", "Should your friends be able to join over the internet?", "友達がインターネット経由で参加できるようにしますか？");
        Tx("Evet, bağlantıyı kur", "Yes, set it up", "はい、設定する");
        Tx("Şimdilik hayır", "Not now", "今はしない");
        Tx("Arkadaş bağlantısı hazır: {0}", "Friend connection is ready: {0}", "フレンド接続の準備完了: {0}");
        Tx("Devam", "Continue", "続ける");
        Tx("Yeniden bağla", "Link again", "再接続する");
        Tx("playit indiriliyor...", "Downloading playit...", "playit をダウンロード中...");
        Tx("playit kurulamadı, bu adım atlanıyor.", "Couldn't set up playit, skipping this step.", "playit をセットアップできなかったため、この手順をスキップします。");
        Tx("playit hesabına bağlanma", "Linking your playit account", "playit アカウントとの連携");
        Tx("1. Birazdan tarayıcıda playit.gg açılacak.", "1. playit.gg will open in your browser in a moment.", "1. まもなくブラウザで playit.gg が開きます。");
        Tx("2. Hesabın yoksa bedava oluştur (Create Account), varsa giriş yap.", "2. If you don't have an account, create one for free (Create Account); otherwise log in.", "2. アカウントがなければ無料で作成（Create Account）、あればログイン。");
        Tx("3. Çıkan sayfada bu bilgisayarı onayla (Continue / Add Agent).", "3. Approve this computer on the page that opens (Continue / Add Agent).", "3. 表示されたページでこの PC を承認（Continue / Add Agent）。");
        Tx("Tarayıcıda onaylamanı bekliyorum (en fazla 10 dakika)...", "Waiting for you to approve it in the browser (up to 10 minutes)...", "ブラウザでの承認を待っています（最大 10 分）...");
        Tx("playit bağlantısı tamamlanmadı. Tekrar deneyebilirsin.", "The playit link was not completed. You can try again.", "playit との連携が完了しませんでした。もう一度お試しください。");
        Tx("Arkadaşlarının bağlanacağı adres", "The address your friends will use", "友達が使うアドレス");
        Tx("1. Birazdan playit.gg tünel sayfası açılacak.", "1. The playit.gg tunnels page will open in a moment.", "1. まもなく playit.gg のトンネルページが開きます。");
        Tx("2. \"Add Tunnel\" > \"Minecraft Java\" seç > Continue > bölge \"Automatic (Free)\" > Create Tunnel.", "2. \"Add Tunnel\" > \"Minecraft Java\" > Continue > region \"Automatic (Free)\" > Create Tunnel.", "2. 「Add Tunnel」>「Minecraft Java」> Continue > リージョン「Automatic (Free)」> Create Tunnel。");
        Tx("3. Sesli sohbet modu kullanıyorsan bir tane de \"MC: Simple Voice Chat\" tüneli oluştur.", "3. If you use the voice chat mod, also create a \"MC: Simple Voice Chat\" tunnel.", "3. ボイスチャット MOD を使う場合は「MC: Simple Voice Chat」トンネルも作成。");
        Tx("4. Tünellerin adreslerini aşağıya yapıştır (sağ tık = yapıştır).", "4. Paste the tunnel addresses below (right-click = paste).", "4. 下にトンネルのアドレスを貼り付けてください（右クリック = 貼り付け）。");
        Tx("Minecraft adresi", "Minecraft address", "Minecraft アドレス");
        Tx("(ör. bir-sey.joinmc.link veya xxx.tun.ply.gg)", "(e.g. some-name.joinmc.link or xxx.tun.ply.gg)", "（例: some-name.joinmc.link または xxx.tun.ply.gg）");
        Tx("Sesli sohbet adresi", "Voice chat address", "ボイスチャット アドレス");
        Tx("(yoksa boş bırakıp Enter)", "(leave empty and press Enter if none)", "（なければ空のまま Enter）");
        Tx("Adres anlaşılamadı. Örnek: bir-sey.joinmc.link", "That address doesn't look right. Example: some-name.joinmc.link", "アドレスを認識できませんでした。例: some-name.joinmc.link");
        Tx("Sesli sohbet adresi anlaşılamadı, boş bırakıldı.", "Couldn't understand the voice chat address, left it empty.", "ボイスチャットのアドレスを認識できなかったため、空にしました。");
        Tx("Arkadaş adresi kaydedildi: {0}", "Friend address saved: {0}", "友達用アドレスを保存しました: {0}");
    }

    static partial void AddSettings()
    {
        Tx("AYARLAR", "SETTINGS", "設定");
        Tx("GENEL", "GENERAL", "一般");
        Tx("SUNUCU", "SERVER", "サーバー");
        Tx("SYHOST", "SYHOST", "SYHOST");
        Tx("Sunucu klasörü", "Server folder", "サーバーフォルダー");
        Tx("Masaüstü kısayolu", "Desktop shortcut", "デスクトップのショートカット");
        Tx("Başlat menüsü kısayolu", "Start menu shortcut", "スタートのショートカット");   // ja: 30 sütuna sığsın
        Tx("Yazı boyutu", "Text size", "文字サイズ");
        Tx("Arkadaş bağlantısı (playit)", "Friend connection (playit)", "フレンド接続（playit）");
        Tx("Maksimum oyuncu", "Max players", "最大プレイヤー数");
        Tx("Otomatik yedek", "Automatic backup", "自動バックアップ");
        Tx("Saklanacak yedek", "Backups to keep", "保存するバックアップ数");
        Tx("Çökerse yeniden başlat", "Restart after a crash", "クラッシュ時に再起動");
        Tx("Klasörü aç", "Open the folder", "フォルダーを開く");
        Tx("SyHost'u kaldır", "Uninstall SyHost", "SyHost をアンインストール");
        Tx("Arayüzün dili. Klasör adları da bu dilde görünür.", "The language of SyHost. Folder names in Explorer follow it too.", "SyHost の表示言語です。エクスプローラーのフォルダー名もこの言語になります。");
        Tx("Yeni sunucuların kurulacağı yer. Enter ile değiştir.", "Where new servers are installed. Press Enter to change it.", "新しいサーバーのインストール先です。Enter で変更します。");
        Tx("Enter ile aç ya da kapat.", "Press Enter to turn it on or off.", "Enter でオン/オフを切り替えます。");
        Tx("← → ile ayarla. Pencere yeni boyuta göre büyür ya da küçülür.", "Adjust with ← →. The window grows or shrinks to fit.", "← → で調整します。ウィンドウの大きさも合わせて変わります。");
        Tx("Arkadaşlarının internetten bağlanması için. Enter ile kur ya da yeniden bağla.", "Lets your friends join over the internet. Press Enter to set it up or link again.", "友達がインターネット経由で参加するためのものです。Enter で設定または再接続します。");
        Tx("Bulunan Java sürümleri. Enter ile Java 21'i SyHost klasörüne indir.", "Java versions found. Press Enter to download Java 21 into the SyHost folder.", "見つかった Java のバージョンです。Enter で Java 21 を SyHost フォルダーにダウンロードします。");
        Tx("Yeni kurulan sunucular için. ← → ile ayarla.", "For newly installed servers. Adjust with ← →.", "新しくインストールするサーバー用です。← → で調整します。");
        Tx("Sunucu açıkken dünya kaç saatte bir yedeklensin. 0 = kapalı.", "How often the world is backed up while the server runs, in hours. 0 = off.", "サーバー稼働中にワールドをバックアップする間隔（時間）。0 = オフ。");
        Tx("Her sunucuda tutulacak en yeni yedek sayısı.", "How many of the newest backups each server keeps.", "各サーバーで保存する最新バックアップの数です。");
        Tx("Sunucu beklenmedik şekilde kapanırsa 10 saniye sonra yeniden açılır.", "If the server stops unexpectedly, it starts again after 10 seconds.", "サーバーが予期せず停止した場合、10 秒後に再起動します。");
        Tx("SyHost klasörünü Explorer'da açar.", "Opens the SyHost folder in Explorer.", "SyHost フォルダーをエクスプローラーで開きます。");
        Tx("Kısayolları ve klasör dışındaki izleri kaldırır; istersen klasörü de siler.", "Removes the shortcuts and everything SyHost left outside its folder; it can delete the folder too.", "ショートカットとフォルダー外の痕跡を削除します。フォルダーごと削除することもできます。");
        Tx("Yeni sunucuların kurulacağı klasörü seç", "Choose the folder for new servers", "新しいサーバーのフォルダーを選択");
        Tx("açık", "on", "オン");
        Tx("kapalı", "off", "オフ");
        Tx("başka bir SyHost'u açıyor", "opens another SyHost", "別の SyHost を開きます");
        Tx("kurulu değil", "not set up", "未設定");
        Tx("{0} saatte bir", "every {0} h", "{0} 時間ごと");
        Tx("değiştir", "change", "変更");
        Tx("ayarla", "adjust", "調整");
    }

    static partial void AddUninstall()
    {
        Tx("SYHOST'U KALDIR", "UNINSTALL SYHOST", "SYHOST をアンインストール");
        Tx("NELER KALDIRILSIN?", "WHAT SHOULD GO?", "削除するもの");
        Tx("BİTTİ", "DONE", "完了");
        Tx("Masaüstü ve Başlat menüsü kısayolları", "Desktop and Start menu shortcuts", "デスクトップとスタートメニューのショートカット");
        Tx("SyHost'un kurduğu Cascadia Mono yazı tipi", "The Cascadia Mono font SyHost installed", "SyHost が追加した Cascadia Mono フォント");   // ja: 46 sütuna sığsın
        Tx("Eski sürümün veri klasörü", "Data folder of the old version", "旧バージョンのデータフォルダー");
        Tx("Eski sürümün program klasörü", "Program folder of the old version", "旧バージョンのプログラムフォルダー");
        Tx("Eski playit kurulumu (Program Files)", "Old playit install (Program Files)", "旧 playit（Program Files）");
        Tx("Eski kurulumun sisteme koyduğu yazı tipi", "Font the old setup put into Windows", "旧セットアップが Windows に入れたフォント");
        Tx("Java (başka programlar da kullanıyor olabilir)", "Java (other programs may use it too)", "Java（ほかのプログラムも使っている可能性あり）");
        Tx("SyHost klasörünün kendisi", "The SyHost folder itself", "SyHost フォルダー自体");
        Tx("içinde {0} sunucu ve dünyaları var", "contains {0} servers and their worlds", "{0} 台のサーバーとワールドを含みます");
        Tx("Windows izin isteyecek", "Windows will ask for permission", "Windows が許可を求めます");
        Tx("Java varsayılan olarak silinmez; başka programlar da kullanıyor olabilir.", "Java is not removed by default; other programs may use it too.", "Java は既定では削除しません。ほかのプログラムも使っている可能性があります。");
        Tx("Klasörün dışındaki sunuculara dokunulmaz: {0}", "Servers outside the folder are never touched: {0}", "フォルダー外のサーバーには一切触れません: {0}");
        Tx("Emin misin? SyHost klasörü, içindeki sunucular ve dünyalarla birlikte silinecek. Onaylamak için tekrar Enter'a bas.",
           "Are you sure? The SyHost folder will be deleted together with the servers and worlds inside it. Press Enter again to confirm.",
           "本当によろしいですか？SyHost フォルダーは、中のサーバーとワールドごと削除されます。確認のためもう一度 Enter を押してください。");
        Tx(" Seçilenleri kaldır   ", " Remove selected   ", " 選んだものを削除   ");
        Tx(" seç / bırak   ", " select / unselect   ", " 選択 / 解除   ");
        Tx("seç / bırak", "select / unselect", "選択 / 解除");
        Tx("kaldır", "remove", "削除");
        Tx("Kaldırılıyor…", "Removing…", "削除中…");
        Tx("Kaldırma tamamlandı.", "Uninstall finished.", "アンインストールが完了しました。");
        Tx("SyHost kapanınca klasörün içi silinecek; sonra klasörü Explorer'da göstereceğim, oradan silebilirsin.", "When SyHost closes, the folder's contents are deleted; then Explorer shows the folder so you can delete it.", "SyHost を閉じるとフォルダーの中身が削除されます。そのあとエクスプローラーでフォルダーを表示するので、そこで削除できます。");
        Tx("Artık SyHost klasörünü silebilirsin; Explorer'da gösterdim.", "You can delete the SyHost folder now; it's shown in Explorer.", "SyHost フォルダーを削除できます。エクスプローラーで表示しました。");
        Tx("Deneme modu: hiçbir şey silinmedi.", "Test mode: nothing was deleted.", "テストモード: 何も削除していません。");
        Tx(" SyHost'u kapat", " Close SyHost", " SyHost を閉じる");
        Tx("kapat", "close", "閉じる");
    }

    static partial void AddExtra()
    {
        // Ana menü: ayarlar tuşu ve playit ipucu (eski "(Setup.bat)" yerine)
        Tx("ayarlar", "settings", "設定");
        Tx("  (F9 ayarlar)", "  (F9 settings)", "  （F9 設定）");
        // Sihirbaz özeti: Java artık izin istemeden SyHost klasörüne iner
        Tx("Java {0} otomatik olarak SyHost klasörüne indirilecek.", "Java {0} will be downloaded into the SyHost folder automatically.", "Java {0} は SyHost フォルダーに自動でダウンロードされます。");
        // playit'i Windows ya da bir virüs tarayıcısı açtırmadı: kendiliğinden yeniden denenmez (konsol kaydı)
        Tx("playit açılamadı: Windows ya da bir virüs tarayıcısı engelledi ({0}). Yeniden denemek için: F9 > Arkadaş bağlantısı (playit) > Devam.",
           "playit could not start: Windows or an antivirus program blocked it ({0}). To try again: F9 > Friend connection (playit) > Continue.",
           "playit を起動できませんでした: Windows またはウイルス対策ソフトがブロックしました（{0}）。再試行するには: F9 > フレンド接続（playit） > 続ける。");
        // Başka bir programın açtığı Minecraft sunucusu: SyHost onu başlatmadı, 'zorla' ona dokunmaz
        Tx("Başka bir Minecraft sunucusu çalışıyor (PID {0}); onu SyHost başlatmadı. Önce onu kapat.",
           "Another Minecraft server is running (PID {0}); SyHost did not start it. Close it first.",
           "別の Minecraft サーバーが実行中です (PID {0})。SyHost が起動したものではありません。先に閉じてください。");
        Tx("PID {0}: bu sunucuyu SyHost başlatmadı, ona dokunulmadı. Kendi penceresinden ya da Görev Yöneticisi'nden kapatabilirsin.",
           "PID {0}: SyHost did not start this server, so it was left alone. Close it from its own window or from Task Manager.",
           "PID {0}: このサーバーは SyHost が起動したものではないため、そのままにしました。そのサーバーのウィンドウかタスクマネージャーから閉じてください。");
        // Özel paket (F3, dördüncü kart) ve "paket ozel <RAM> [çekirdek]"
        Tx("ÖZEL", "CUSTOM", "カスタム");
        Tx("Kendi ayarın: ↑ ↓ ile satırı seç, + - ile değiştir.", "Your own settings: pick a line with ↑ ↓, change it with + -.", "自分で設定: ↑ ↓ で行を選び、+ - で変更します。");
        Tx("ayar", "setting", "項目");
        Tx("RAM {0}-{1} GB arasında olmalı.", "RAM must be between {0} and {1} GB.", "RAM は {0}～{1} GB の範囲で指定してください。");
        Tx("Çekirdek {0}-{1} arasında olmalı.", "Cores must be between {0} and {1}.", "コア数は {0}～{1} の範囲で指定してください。");
        Tx("ÖZEL: RAM, çekirdek ve önceliği kendin ayarla (F3 → 4 → ↑ ↓ ve + -, ya da {0}).", "CUSTOM: set RAM, cores and priority yourself (F3 → 4 → ↑ ↓ and + -, or {0}).", "カスタム: RAM・コア数・優先度を自分で設定（F3 → 4 → ↑ ↓ と + -、または {0}）。");
        // op / unop: oyuncuyu yönetici yapma ve geri alma
        Tx("{0} isim yönetici yapar, {1} isim yöneticiliği geri alır.", "{0} name makes a player an admin, {1} name takes it back.", "{0} 名前 で管理者にし、{1} 名前 で管理者を外します。");
        Tx("Kullanım: {0} <oyuncu adı>", "Usage: {0} <player name>", "使い方: {0} <プレイヤー名>");
        // Kaldır > "SyHost klasörünün kendisi": SyHost kapanırken klasörün içi boşaltılırken pencerede kalan satır
        Tx("SyHost klasörünün içi boşaltılıyor...", "Emptying the SyHost folder...", "SyHost フォルダーの中身を削除しています...");
        // ---------- 1.1.0: komut önerileri, komutlar ekranı, kısa komutlar ----------
        Tx("   (Esc ile kapat · ← → sayfa · Tab ile tamamla)", "   (Esc to close · ← → page · Tab to complete)", "   （Esc で閉じる · ← → ページ · Tab で補完）");
        Tx("  … {0} öneri daha (↑ ↓)", "  … {0} more (↑ ↓)", "  … ほか {0} 件 (↑ ↓)");
        Tx("TÜM KOMUTLAR", "ALL COMMANDS", "すべてのコマンド");
        Tx("KOMUTLAR", "COMMANDS", "コマンド");
        Tx("Sayfa {0}/{1}", "Page {0}/{1}", "ページ {0}/{1}");
        Tx("SyHost komutları", "SyHost commands", "SyHost のコマンド");
        Tx("Kısa komutlar (oyuncu yazmazsan herkese)", "Shortcuts (everyone if you leave out the player)", "ショートカット（プレイヤーを省くと全員）");
        Tx("Minecraft komutları (sunucuya olduğu gibi gider)", "Minecraft commands (sent to the server as they are)", "Minecraft のコマンド（そのままサーバーへ送信）");
        Tx("Böyle bir komut yok: '{0}'  (tüm komutlar: {1})", "No such command: '{0}'  (all commands: {1})", "そのコマンドはありません: '{0}'  （すべてのコマンド: {1}）");
        Tx("Kısa komutlar: {0} (oyuncu yazmazsan herkese)", "Shortcuts: {0} (everyone if you leave out the player)", "ショートカット: {0}（プレイヤーを省くと全員）");
        Tx("Mod paketinin yeni sürümü için: {0}", "For a new version of the modpack: {0}", "モッドパックの新しいバージョン: {0}");
        Tx("Tab komutu tamamlar, ↑ ↓ öneriyi seçer. Tüm komutlar ve açıklamaları: {0}", "Tab completes a command, ↑ ↓ picks a suggestion. All commands with descriptions: {0}", "Tab でコマンドを補完、↑ ↓ で候補を選択。すべてのコマンドと説明: {0}");
        Tx("Kullanım: {0} ac | kapat", "Usage: {0} on | off", "使い方: {0} on | off");
        Tx("TPS komutu yalnızca NeoForge ve Forge sunucularında var.", "The TPS command exists only on NeoForge and Forge servers.", "TPS コマンドは NeoForge と Forge のサーバーにのみあります。");
        Tx("Gizli yazı tipi açıldı! Geri dönmek için kodu tekrar gir.", "Secret font unlocked! Enter the code again to go back.", "隠しフォントを解放！ 戻すにはもう一度コードを入力。");
        Tx("Normal yazı tipine dönüldü.", "Back to the normal font.", "通常のフォントに戻しました。");
        Tx("Gizli yazı tipi açılamadı.", "The secret font could not be turned on.", "隠しフォントを有効にできませんでした。");
        // Kullanım parçaları
        Tx("[komut]", "[command]", "[コマンド]");
        Tx("[paket]", "[pack]", "[パック]");
        Tx("<oyuncu>", "<player>", "<プレイヤー>");
        Tx("[oyuncu]", "[player]", "[プレイヤー]");
        Tx("[ac|kapat]", "[on|off]", "[on|off]");
        Tx("<mod>", "<mode>", "<モード>");
        Tx("<set|add|query>", "<set|add|query>", "<set|add|query>");
        Tx("<değer>", "<value>", "<値>");
        Tx("[değer]", "[value]", "[値]");
        Tx("<clear|rain|thunder>", "<clear|rain|thunder>", "<clear|rain|thunder>");
        Tx("<zorluk>", "<difficulty>", "<難易度>");
        Tx("<kural>", "<rule>", "<ルール>");
        Tx("<hedef>", "<target>", "<対象>");
        Tx("<eşya>", "<item>", "<アイテム>");
        Tx("[adet]", "[count]", "[個数]");
        Tx("<give|clear>", "<give|clear>", "<give|clear>");
        Tx("[etki]", "[effect]", "[効果]");
        Tx("<add|set|query>", "<add|set|query>", "<add|set|query>");
        Tx("<miktar>", "<amount>", "<量>");
        Tx("[sebep]", "[reason]", "[理由]");
        Tx("<adres>", "<address>", "<アドレス>");
        Tx("<on|off|add|remove|list>", "<on|off|add|remove|list>", "<on|off|add|remove|list>");
        Tx("<mesaj>", "<message>", "<メッセージ>");
        // Açıklamalar: SyHost
        Tx("Yardımı açar. yardim <komut>: o komutu anlatır.", "Opens help. help <command>: explains that command.", "ヘルプを開きます。help <コマンド>: そのコマンドを説明します。");
        Tx("Tüm komutları açıklamalarıyla listeler.", "Lists every command with its description.", "すべてのコマンドを説明付きで一覧表示します。");
        Tx("Sunucuyu açar.", "Starts the server.", "サーバーを起動します。");
        Tx("Sunucuyu güvenle kapatır (dünya kaydedilir).", "Stops the server safely (the world is saved).", "サーバーを安全に停止します（ワールドは保存されます）。");
        Tx("Sunucuyu kapatıp yeniden açar.", "Stops the server and starts it again.", "サーバーを停止して再起動します。");
        Tx("Performans paketini seçer (F3).", "Picks the performance pack (F3).", "パフォーマンスパックを選びます (F3)。");
        Tx("Dünyayı hemen yedekler.", "Backs up the world right now.", "今すぐワールドをバックアップします。");
        Tx("Mod paketinin yeni sürümünü arar ve kurar.", "Looks for a new version of the modpack and installs it.", "モッドパックの新しいバージョンを探してインストールします。");
        Tx("Oyundaki oyuncuları gösterir.", "Shows who is playing.", "プレイ中のプレイヤーを表示します。");
        Tx("Arkadaşlarının gireceği adresi gösterir.", "Shows the address your friends join with.", "フレンドが接続するアドレスを表示します。");
        Tx("Adresi panoya kopyalar.", "Copies the address to the clipboard.", "アドレスをクリップボードにコピーします。");
        Tx("Oyuncuyu yönetici (OP) yapar.", "Makes a player an admin (op).", "プレイヤーを管理者 (OP) にします。");
        Tx("Oyuncunun yöneticiliğini geri alır.", "Takes admin (op) away from a player.", "プレイヤーの管理者権限を外します。");
        Tx("Paneli gizler; sunucu çalışmaya devam eder.", "Hides the panel; the server keeps running.", "パネルを隠します。サーバーは動き続けます。");
        Tx("Köşedeki küçük moda geçer.", "Switches to the small corner window.", "隅の小さいウィンドウに切り替えます。");
        Tx("Büyük moda döner.", "Goes back to the full window.", "大きいウィンドウに戻ります。");
        Tx("Küçük modu her zaman üstte tutar ya da bırakır.", "Keeps the small window on top, or stops doing so.", "小さいウィンドウを常に手前に表示する／しないを切り替えます。");
        Tx("Tüm teknik kayıtları gösterir.", "Shows every technical log line.", "すべての技術ログを表示します。");
        Tx("Sadece önemli olayları gösterir.", "Shows only the important events.", "重要なイベントだけを表示します。");
        Tx("Konsolu temizler.", "Clears the console.", "コンソールを消去します。");
        Tx("Sunucunun klasörünü açar.", "Opens the server's folder.", "サーバーのフォルダーを開きます。");
        Tx("Takılan sunucuyu zorla kapatır.", "Force-closes a server that is stuck.", "固まったサーバーを強制終了します。");
        Tx("Sunucuyu kapatıp ana menüye döner.", "Stops the server and goes back to the main menu.", "サーバーを停止してメインメニューに戻ります。");
        Tx("Sunucuyu ve SyHost'u kapatır.", "Stops the server and closes SyHost.", "サーバーを停止して SyHost を閉じます。");
        // Açıklamalar: kısa komutlar
        Tx("Saati gündüze alır.", "Sets the time to day.", "時刻を昼にします。");
        Tx("Saati öğlene alır.", "Sets the time to noon.", "時刻を正午にします。");
        Tx("Saati geceye alır.", "Sets the time to night.", "時刻を夜にします。");
        Tx("Yağmuru durdurur, havayı açar.", "Stops the rain and clears the sky.", "雨を止めて晴れにします。");
        Tx("Yağmur yağdırır.", "Makes it rain.", "雨を降らせます。");
        Tx("Fırtına başlatır.", "Starts a thunderstorm.", "雷雨にします。");
        Tx("Canı ve açlığı doldurur.", "Fills health and hunger.", "体力と満腹度を回復します。");
        Tx("Açlığı doldurur.", "Fills hunger.", "満腹度を回復します。");
        Tx("Yaratıcı moda alır.", "Switches to creative mode.", "クリエイティブモードにします。");
        Tx("Hayatta kalma moduna alır.", "Switches to survival mode.", "サバイバルモードにします。");
        Tx("Macera moduna alır.", "Switches to adventure mode.", "アドベンチャーモードにします。");
        Tx("İzleyici moduna alır.", "Switches to spectator mode.", "スペクテイターモードにします。");
        Tx("Dünyayı hemen diske kaydeder.", "Saves the world to disk right now.", "今すぐワールドをディスクに保存します。");
        Tx("Ölünce eşyalar kaybolmasın (keepInventory).", "Keep your items when you die (keepInventory).", "死んでもアイテムを失わない (keepInventory)。");
        Tx("Sunucunun hızını (TPS) gösterir.", "Shows the server's speed (TPS).", "サーバーの速度 (TPS) を表示します。");
        // Açıklamalar: Minecraft komutları
        Tx("Oyun modunu değiştirir.", "Changes the game mode.", "ゲームモードを変更します。");
        Tx("Oyun saatini ayarlar.", "Sets the in-game time.", "ゲーム内の時刻を設定します。");
        Tx("Havayı değiştirir.", "Changes the weather.", "天気を変更します。");
        Tx("Zorluğu değiştirir.", "Changes the difficulty.", "難易度を変更します。");
        Tx("Oyun kuralını gösterir ya da değiştirir.", "Shows or changes a game rule.", "ゲームルールを表示・変更します。");
        Tx("Oyuncuyu başka bir oyuncunun yanına ışınlar.", "Teleports a player to another player.", "プレイヤーを別のプレイヤーのところへテレポートします。");
        Tx("Oyuncuya eşya verir.", "Gives a player an item.", "プレイヤーにアイテムを与えます。");
        Tx("Oyuncuya etki verir ya da etkileri kaldırır.", "Gives a player an effect, or clears effects.", "プレイヤーに効果を与える／効果を消します。");
        Tx("Deneyim puanı ya da seviyesi verir.", "Gives experience points or levels.", "経験値やレベルを与えます。");
        Tx("Hedefi öldürür.", "Kills the target.", "対象を倒します。");
        Tx("Oyuncuyu sunucudan atar.", "Kicks a player from the server.", "プレイヤーをサーバーからキックします。");
        Tx("Oyuncuyu sunucudan yasaklar.", "Bans a player from the server.", "プレイヤーをサーバーから BAN します。");
        Tx("Oyuncunun yasağını kaldırır.", "Lifts a player's ban.", "プレイヤーの BAN を解除します。");
        Tx("Bir IP adresini yasaklar.", "Bans an IP address.", "IP アドレスを BAN します。");
        Tx("Yasaklıları listeler.", "Lists banned players.", "BAN されたプレイヤーを一覧表示します。");
        Tx("Beyaz listeyi yönetir: açıksa sadece listedekiler girer.", "Manages the whitelist: when it is on, only listed players can join.", "ホワイトリストを管理します。オンのときはリストのプレイヤーだけが参加できます。");
        Tx("Oyundaki herkese mesaj yazar.", "Sends a message to everyone in the game.", "ゲーム内の全員にメッセージを送ります。");
        Tx("Bir oyuncuya özel mesaj atar.", "Sends a private message to a player.", "プレイヤーに個別メッセージを送ります。");
        Tx("Oyuncunun doğma noktasını bulunduğu yer yapar.", "Sets a player's spawn point to where they stand.", "プレイヤーのスポーン地点を今いる場所にします。");
        Tx("Dünyanın tohumunu (seed) gösterir.", "Shows the world's seed.", "ワールドのシード値を表示します。");
        Tx("Dünyayı diske kaydeder.", "Saves the world to disk.", "ワールドをディスクに保存します。");
        Tx("Veri paketlerini yeniden yükler.", "Reloads the data packs.", "データパックを再読み込みします。");
        // ---------- 1.1.0: yeni sunucu sihirbazı (kendi dünyan, shader / resource pack, bildirim) ----------
        Tx("Ekstralar", "Extras", "追加");
        Tx("Ekstralar  ", "Extras     ", "追加       ");
        Tx("BİLMEN GEREKEN", "GOOD TO KNOW", "知っておくこと");
        Tx("Bir sunucu için sadece şunlar gerekir: mod paketi (.mrpack), dünya, shader ve resource pack'ler.", "A server needs only these: the modpack (.mrpack), a world, shader packs and resource packs.", "サーバーに必要なのはこれだけです: モッドパック (.mrpack)、ワールド、シェーダーパックとリソースパック。");
        Tx("Başka dosya göndermene ya da kopyalamana gerek yok; Java, mod yükleyici ve modları SyHost kendisi kurar.", "You don't need to send or copy any other files; SyHost installs Java, the mod loader and the mods itself.", "ほかのファイルを送ったりコピーしたりする必要はありません。Java、モッドローダー、モッドは SyHost が自分でインストールします。");
        Tx("Gereken tek şey: mod paketi, dünya, shader ve resource pack'ler.", "All you need: the modpack, a world, shader packs and resource packs.", "必要なのは: モッドパック、ワールド、シェーダーパックとリソースパックだけ。");
        Tx("Hangi dünyayla başlayalım?", "Which world should we start with?", "どのワールドで始めますか？");
        Tx("Kendi dünyamı seç (level.dat ya da .zip)", "Choose my own world (level.dat or .zip)", "自分のワールドを選ぶ (level.dat または .zip)");
        Tx("Kendi dünyan: {0}", "Your own world: {0}", "自分のワールド: {0}");
        Tx("Dünyanı seç: klasöründeki level.dat ya da .zip", "Choose your world: the level.dat in its folder, or a .zip", "ワールドを選択: フォルダー内の level.dat または .zip");
        Tx("Minecraft dünyası (level.dat, *.zip)|level.dat;*.zip", "Minecraft world (level.dat, *.zip)|level.dat;*.zip", "Minecraft ワールド (level.dat, *.zip)|level.dat;*.zip");
        Tx("Seçilen dosya bir Minecraft dünyası değil (level.dat ya da içinde level.dat olan .zip).", "That file is not a Minecraft world (a level.dat, or a .zip with a level.dat inside).", "選んだファイルは Minecraft のワールドではありません（level.dat、または level.dat を含む .zip）。");
        Tx("SHADER VE RESOURCE PACK'LER", "SHADER AND RESOURCE PACKS", "シェーダーとリソースパック");
        Tx(" isteğe bağlı ", " optional ", " 任意 ");
        Tx("Bunlar oyuncuların bilgisayarında çalışır. SyHost onları sunucu klasörüne (shaderpacks, resourcepacks) koyar; arkadaşlarına oradan gönderebilirsin.", "These run on the players' computers. SyHost puts them in the server folder (shaderpacks, resourcepacks) so you can send them to your friends from there.", "これらはプレイヤーのパソコンで動きます。SyHost はサーバーフォルダー（shaderpacks、resourcepacks）に置くので、そこからフレンドに送れます。");
        Tx("Henüz bir şey eklenmedi.", "Nothing added yet.", "まだ何も追加していません。");
        Tx("shader ekle", "add shader", "シェーダーを追加");
        Tx("resource pack ekle", "add resource pack", "リソースパックを追加");
        Tx("listeyi temizle", "clear the list", "リストを消去");
        Tx("Shader pack seç (.zip)", "Choose a shader pack (.zip)", "シェーダーパックを選択 (.zip)");
        Tx("Resource pack seç (.zip)", "Choose a resource pack (.zip)", "リソースパックを選択 (.zip)");
        Tx("Paket (*.zip)|*.zip", "Pack (*.zip)|*.zip", "パック (*.zip)|*.zip");
        Tx("{0} shader, {1} resource pack", "{0} shader, {1} resource pack", "シェーダー {0}、リソースパック {1}");
        Tx("yok", "none", "なし");
        Tx("Kendi dünyan kopyalanıyor", "Copying your world", "ワールドをコピー中");
        Tx("Shader ve resource pack'ler kopyalanıyor", "Copying shader and resource packs", "シェーダーとリソースパックをコピー中");
        Tx("Paket bilgisi kaydediliyor", "Saving the pack info", "パック情報を保存中");
        // ---------- 1.1.0: mod paketini güncelleme ----------
        Tx(" mod paketini güncelle", " update the modpack", " モッドパックを更新");
        Tx("Güncellemek için önce sunucuyu durdur: {0}", "Stop the server first to update: {0}", "更新するには先にサーバーを停止してください: {0}");
        Tx("MOD PAKETİ GÜNCELLEME", "MODPACK UPDATE", "モッドパックの更新");
        Tx("Kontrol", "Check", "確認");
        Tx("Paket sürümü ", "Pack version ", "パックのバージョン ");
        Tx("bilinmiyor", "unknown", "不明");
        Tx("KONTROL", "CHECK", "確認");
        Tx("Modrinth'te yeni sürüm aranıyor…", "Looking for a new version on Modrinth…", "Modrinth で新しいバージョンを探しています…");
        Tx("SONUÇ", "RESULT", "結果");
        Tx("Yeni sürüm var: {0} → {1}", "A new version is out: {0} → {1}", "新しいバージョンがあります: {0} → {1}");
        Tx("Zaten en yeni sürüm ({0}).", "Already the newest version ({0}).", "すでに最新バージョンです ({0})。");
        Tx("Bu paket Modrinth'te bulunamadı.", "This pack was not found on Modrinth.", "このパックは Modrinth に見つかりませんでした。");
        Tx("Yeni sürümün .mrpack dosyası sende varsa D ile seçebilirsin.", "If you have the new version's .mrpack file, you can choose it with D.", "新しいバージョンの .mrpack ファイルがあれば D で選べます。");
        Tx("Bu sunucunun paket bilgisi yok (eski bir SyHost ile kuruldu).", "This server has no pack info (it was installed with an older SyHost).", "このサーバーにはパック情報がありません（古い SyHost でインストールされました）。");
        Tx("Yeni .mrpack dosyasını D ile seç; sonraki güncellemeler kendiliğinden bulunur.", "Choose the new .mrpack file with D; later updates will be found automatically.", "新しい .mrpack ファイルを D で選んでください。次からの更新は自動で見つかります。");
        Tx("Kontrol edilemedi: {0}", "Could not check: {0}", "確認できませんでした: {0}");
        Tx("NE OLACAK?", "WHAT WILL HAPPEN?", "どうなる？");
        Tx("Önce dünya, modlar ve ayarlar yedeklenir (yedekler klasörüne).", "First the world, mods and settings are backed up (to the yedekler folder).", "まずワールド、モッド、設定をバックアップします（yedekler フォルダーへ）。");
        Tx("Modlar ve mod yükleyici yeni sürümle değişir; senin eklediğin modlar kalır.", "The mods and the mod loader are replaced with the new version; mods you added yourself stay.", "モッドとモッドローダーは新しいバージョンに置き換わります。自分で追加したモッドは残ります。");
        Tx("Değiştirmediğin ayar dosyaları güncellenir. Değiştirdiklerin korunur, yenisi yanına .yeni olarak konur.", "Config files you never changed are updated. The ones you changed are kept, and the new one is put next to it as .yeni.", "変更していない設定ファイルは更新されます。変更したものはそのまま残り、新しいものは .yeni として隣に置かれます。");
        Tx("Dünyan, server.properties, OP ve beyaz liste olduğu gibi kalır.", "Your world, server.properties, ops and the whitelist stay as they are.", "ワールド、server.properties、OP、ホワイトリストはそのまま残ります。");
        Tx(" Güncelle   ", " Update   ", " 更新   ");
        Tx(" Dosyadan seç (.mrpack)   ", " Choose a file (.mrpack)   ", " ファイルから選ぶ (.mrpack)   ");
        Tx("Yeni sürümün .mrpack dosyasını seç", "Choose the new version's .mrpack file", "新しいバージョンの .mrpack ファイルを選択");
        Tx("İNDİRME", "DOWNLOAD", "ダウンロード");
        Tx("Eski dosyalar yedekleniyor", "Backing up the old files", "古いファイルをバックアップ中");
        Tx("Yeni sürüm yerleştiriliyor", "Putting the new version in place", "新しいバージョンを配置中");
        Tx("{0} güncellendi: {1} → {2}", "{0} updated: {1} → {2}", "{0} を更新しました: {1} → {2}");
        Tx("{0} ayar dosyasını sen değiştirdiğin için korudum; paketin yeni hâli yanında .yeni olarak duruyor.", "Kept {0} config files because you changed them; the pack's new version is next to each one as .yeni.", "変更されていた設定ファイル {0} 個はそのまま残しました。パックの新しいものは .yeni として隣にあります。");
        Tx("Yedek: {0}", "Backup: {0}", "バックアップ: {0}");
        Tx("Yedekler: {0}", "Backups: {0}", "バックアップ: {0}");
        Tx("Güncelleme tamamlanamadı:", "The update could not finish:", "更新を完了できませんでした:");
        Tx("Modrinth'e ulaşılamadı: {0}", "Could not reach Modrinth: {0}", "Modrinth に接続できませんでした: {0}");
        Tx("İndirilen paket bozuk geldi, tekrar dene.", "The downloaded pack was damaged, try again.", "ダウンロードしたパックが壊れていました。もう一度試してください。");
        // ---------- 1.1.1: sunucu profili (açıklama, simge, ayarlar, beyaz liste) ----------
        Tx("SUNUCU PROFİLİ", "SERVER PROFILE", "サーバープロフィール");
        Tx("MINECRAFT'TA BÖYLE GÖRÜNÜR", "THIS IS HOW IT LOOKS IN MINECRAFT", "MINECRAFT での見え方");
        Tx("   ← bu adı her oyuncu kendi listesinde yazar", "   ← each player types this name in their own list", "   ← この名前は各プレイヤーが自分のリストで付けます");
        Tx("Online mod kapalı: orijinal Minecraft'ı olmayanlar da girebilir.", "Online mode is off: players without an original Minecraft can join too.", "オンラインモードはオフ: 正規版 Minecraft を持っていないプレイヤーも参加できます。");
        Tx("AYARLAR", "SETTINGS", "設定");
        Tx("Açıklama 1. satır", "Description line 1", "説明 1 行目");
        Tx("Açıklama 2. satır", "Description line 2", "説明 2 行目");
        Tx("Hazır açıklama", "Ready-made description", "テンプレート");
        Tx("Simge", "Icon", "アイコン");
        Tx("Online mod", "Online mode", "オンラインモード");
        Tx("Maks. oyuncu", "Max players", "最大プレイヤー数");
        Tx("Beyaz liste", "Whitelist", "ホワイトリスト");
        Tx("Zorluk", "Difficulty", "難易度");
        Tx("Oyun modu", "Game mode", "ゲームモード");
        Tx("PvP", "PvP", "PvP");
        Tx("Görüş mesafesi", "View distance", "描画距離");
        Tx("(boş)", "(empty)", "（空）");
        Tx("← → ile seç", "pick with ← →", "← → で選択");
        Tx("var", "set", "あり");
        Tx("   Enter: resim seç · Del: SyHost simgesi", "   Enter: pick an image · Del: SyHost icon", "   Enter: 画像を選ぶ · Del: SyHost のアイコン");
        Tx("   sadece orijinal Minecraft", "   original Minecraft only", "   正規版 Minecraft のみ");
        Tx("   orijinal Minecraft'ı olmayanlar da girebilir", "   players without an original Minecraft can join too", "   正規版を持っていなくても参加できます");
        Tx("   {0} kişi", "   {0} players", "   {0} 人");
        Tx("{0} kişi", "{0} players", "{0} 人");
        Tx("   Enter: isimler", "   Enter: names", "   Enter: 名前");
        Tx("{0} chunk", "{0} chunks", "{0} チャンク");
        Tx("Barışçıl", "Peaceful", "ピースフル");
        Tx("Kolay", "Easy", "イージー");
        Tx("Zor", "Hard", "ハード");
        Tx("Hayatta kalma", "Survival", "サバイバル");
        Tx("Yaratıcı", "Creative", "クリエイティブ");
        Tx("Macera", "Adventure", "アドベンチャー");
        Tx("Yaz: harf ekler · ← → renk · F5 kalın · F6 italik · F8 satırı boya · Del satırı sil", "Type to add letters · ← → color · F5 bold · F6 italic · F8 paint the line · Del clear the line", "入力で文字を追加 · ← → 色 · F5 太字 · F6 斜体 · F8 行を塗る · Del 行を消す");
        Tx("Şu anki biçim: ", "Current style: ", "現在のスタイル: ");
        Tx("  kalın", "  bold", "  太字");
        Tx("  italik", "  italic", "  斜体");
        Tx("← → ile hazır açıklamalardan birini seç; sonra satırları istediğin gibi değiştirebilirsin.", "Pick a ready-made description with ← →; then change the lines however you like.", "← → でテンプレートを選び、そのあと各行を好きに変更できます。");
        Tx("Bilgisayarından bir resim seç (png, jpg); SyHost onu ortadan kırpıp 64x64 yapar.", "Pick an image from your PC (png, jpg); SyHost crops it from the middle to 64x64.", "PC から画像を選びます (png, jpg)。SyHost が中央を切り抜いて 64x64 にします。");
        Tx("KAPALI: orijinal Minecraft'ı olmayan arkadaşların da girebilir (TLauncher gibi).", "OFF: friends without an original Minecraft can join too (like TLauncher).", "オフ: 正規版 Minecraft を持っていないフレンドも参加できます（TLauncher など）。");
        Tx("Dikkat: o zaman herkes istediği isimle girebilir; beyaz listeyi açman önerilir.", "Careful: then anyone can join with any name; turning on the whitelist is recommended.", "注意: その場合だれでも好きな名前で参加できます。ホワイトリストをオンにするのがおすすめです。");
        Tx("Aynı anda en fazla kaç kişi girebilir.", "How many players can be online at the same time.", "同時に参加できる最大人数です。");
        Tx("Açıksa sadece listedeki oyuncular girebilir. Enter ile isim ekle ya da çıkar.", "When it is on, only listed players can join. Enter to add or remove names.", "オンのときはリストのプレイヤーだけが参加できます。Enter で名前を追加・削除。");
        Tx("Canavarların ne kadar zorlu olduğu.", "How tough the monsters are.", "モンスターの強さです。");
        Tx("Yeni giren oyuncuların oyun modu.", "The game mode of players who join.", "参加したプレイヤーのゲームモードです。");
        Tx("Kapalıysa oyuncular birbirine zarar veremez.", "When it is off, players can't hurt each other.", "オフのときはプレイヤー同士でダメージを与えられません。");
        Tx("Oyuncuların ne kadar uzağı görebileceği. Yüksek değer bilgisayarı yorar.", "How far players can see. A high value works your PC harder.", "プレイヤーが見える距離です。大きいほど PC に負荷がかかります。");
        Tx("Arkadaşlar sunucusu", "Friends' server", "フレンドのサーバー");
        Tx("Varsayılan (gri)", "Default (gray)", "標準（グレー）");
        Tx("Siyah", "Black", "黒");
        Tx("Koyu mavi", "Dark blue", "濃い青");
        Tx("Koyu yeşil", "Dark green", "濃い緑");
        Tx("Koyu turkuaz", "Dark aqua", "濃い水色");
        Tx("Koyu kırmızı", "Dark red", "濃い赤");
        Tx("Mor", "Purple", "紫");
        Tx("Altın", "Gold", "金");
        Tx("Gri", "Gray", "グレー");
        Tx("Koyu gri", "Dark gray", "濃いグレー");
        Tx("Mavi", "Blue", "青");
        Tx("Yeşil", "Green", "緑");
        Tx("Turkuaz", "Aqua", "水色");
        Tx("Kırmızı", "Red", "赤");
        Tx("Pembe", "Pink", "ピンク");
        Tx("Sarı", "Yellow", "黄");
        Tx("Beyaz", "White", "白");
        Tx("BEYAZ LİSTE", "WHITELIST", "ホワイトリスト");
        Tx("Açıksa sadece bu oyuncular girebilir. Şu an: ", "When it is on, only these players can join. Now: ", "オンのときはこのプレイヤーだけが参加できます。現在: ");
        Tx("Listede kimse yok.", "Nobody on the list.", "リストにはだれもいません。");
        Tx("Eklenecek isim: ", "Name to add: ", "追加する名前: ");
        Tx("Sunucu açık: değişiklik hemen geçerli olur.", "The server is running: changes apply right away.", "サーバー稼働中: 変更はすぐに反映されます。");
        Tx("KAYDEDİLDİ", "SAVED", "保存しました");
        Tx("Profil kaydedildi.", "Profile saved.", "プロフィールを保存しました。");
        Tx("Sunucu açık; yeni açıklama, simge ve ayarlar yeniden başlatınca görünür.", "The server is running; the new description, icon and settings show after a restart.", "サーバー稼働中です。新しい説明・アイコン・設定は再起動後に反映されます。");
        Tx(" Şimdi yeniden başlat   ", " Restart now   ", " 今すぐ再起動   ");
        Tx(" Sonra", " Later", " あとで");
        Tx("yaz", "type", "入力");
        Tx("isim", "name", "名前");
        Tx("ekle", "add", "追加");
        Tx("çıkar", "remove", "削除");
        Tx("yeniden başlat", "restart", "再起動");
        Tx("sonra", "later", "あとで");
        Tx("kaydet ve çık", "save and leave", "保存して戻る");
        Tx("profil", "profile", "プロフィール");
        Tx(" profil", " profile", " プロフィール");
        Tx("Kaydedilemedi: {0}", "Could not save: {0}", "保存できませんでした: {0}");
        Tx("Profil kaydedildi. Sunucu bir sonraki açılışta yeni hâliyle görünür.", "Profile saved. The server shows its new look the next time it starts.", "プロフィールを保存しました。次回の起動から新しい見た目になります。");
        Tx("{0} profili kaydedildi.", "{0}'s profile saved.", "{0} のプロフィールを保存しました。");
        Tx("Simge için bir resim seç", "Choose an image for the icon", "アイコンにする画像を選択");
        Tx("Resim (*.png;*.jpg;*.jpeg;*.gif;*.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.bmp", "Image (*.png;*.jpg;*.jpeg;*.gif;*.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.bmp", "画像 (*.png;*.jpg;*.jpeg;*.gif;*.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.bmp");
        Tx("Simge hazır (64x64).", "Icon ready (64x64).", "アイコンの準備ができました (64x64)。");
        Tx("SyHost simgesine dönüldü.", "Back to the SyHost icon.", "SyHost のアイコンに戻しました。");
        Tx("Listeden çıkarıldı: {0}", "Removed from the list: {0}", "リストから削除しました: {0}");
        Tx("Listeye eklendi: {0}", "Added to the list: {0}", "リストに追加しました: {0}");
        Tx("{0} zaten listede.", "{0} is already on the list.", "{0} はすでにリストにいます。");
        Tx("Geçersiz oyuncu adı: '{0}'", "Not a valid player name: '{0}'", "無効なプレイヤー名です: '{0}'");
        Tx("Böyle bir Minecraft hesabı yok: '{0}'", "There is no Minecraft account named '{0}'", "'{0}' という Minecraft アカウントはありません");
        Tx("Mojang'a ulaşılamadı: {0}", "Could not reach Mojang: {0}", "Mojang に接続できませんでした: {0}");
        Tx("Resim açılamadı.", "The image could not be opened.", "画像を開けませんでした。");
        Tx("Bu dosya bir resim değil (png, jpg, gif, bmp).", "This file is not an image (png, jpg, gif, bmp).", "このファイルは画像ではありません (png, jpg, gif, bmp)。");
        Tx("Simge kaydedilemedi.", "The icon could not be saved.", "アイコンを保存できませんでした。");
        Tx("Sunucunun açıklamasını, simgesini ve ayarlarını değiştirir (F7).", "Changes the server's description, icon and settings (F7).", "サーバーの説明・アイコン・設定を変更します (F7)。");
        Tx("F7 profil: açıklama, simge, online mod, beyaz liste ve oyun ayarları.", "F7 profile: description, icon, online mode, whitelist and game settings.", "F7 プロフィール: 説明、アイコン、オンラインモード、ホワイトリスト、ゲーム設定。");
        // ---------- 1.1.2: gizli kod Ayarlar'da ----------
        Tx("Gizli kodla açılan yazı tipi. ← → ile Cascadia Mono ile SyHost Craft arasında geç.", "The font unlocked by the secret code. Switch between Cascadia Mono and SyHost Craft with ← →.", "隠しコードで解放したフォントです。← → で Cascadia Mono と SyHost Craft を切り替えます。");
        Tx("Gizli yazı tipi açık. GENEL → Yazı tipi satırından değiştirebilirsin.", "The secret font is unlocked. You can change it in GENERAL → Font.", "隠しフォントを解放しました。「一般 → フォント」で変更できます。");
        Tx("Başarım kazanıldı!", "Advancement made!", "進捗を達成しました！");
        Tx("Gizli kod · SyHost Craft", "Secret code · SyHost Craft", "隠しコード · SyHost Craft");
        Tx(" aç", " open", " 開く");
        // ---------- 1.2: konsol süzgeçleri, uyarı/hata ayrıntısı, sade anlatımlar ----------
        Tx("Genel", "General", "全般");
        Tx("Uyarı", "Warnings", "警告");
        Tx("Hata", "Errors", "エラー");
        Tx("hata", "errors", "エラー");
        Tx("süzgeç", "filters", "フィルター");
        Tx("sayfa", "page", "ページ");
        Tx("önceki / sonraki", "previous / next", "前へ / 次へ");
        Tx("Ne yapmalı: ", "What to do: ", "対処: ");
        Tx("SORUN AYRINTISI", "PROBLEM DETAILS", "問題の詳細");
        Tx("Kayıtlı uyarı ya da hata yok.", "No warnings or errors recorded.", "記録された警告やエラーはありません。");
        Tx("sunucunun yazdığı satır", "line printed by the server", "サーバーが出力した行");
        Tx("… {0} satır daha", "… {0} more lines", "… 他 {0} 行");
        Tx("Süzgeç: Ctrl+1 Genel · Ctrl+2 Uyarılar · Ctrl+3 Hatalar · F8 kombinasyon · Ctrl+E ayrıntı", "Filters: Ctrl+1 General · Ctrl+2 Warnings · Ctrl+3 Errors · F8 presets · Ctrl+E details", "フィルター: Ctrl+1 全般 · Ctrl+2 警告 · Ctrl+3 エラー · F8 組み合わせ · Ctrl+E 詳細");
        Tx("RAM yetmedi", "Out of memory", "メモリが足りません");
        Tx("F3 ile daha yüksek paket seç, sonra 'yeniden' yaz", "Pick a higher pack with F3, then type 'restart'", "F3 でより高いパックを選び、'restart' と入力します");
        Tx("Sunucu portu başka bir programda açık", "The server port is already in use", "サーバーのポートが別のプログラムで使用中です");
        Tx("Eski sunucuyu kapat ('zorla' yaz) ya da portu kullanan programı kapat", "Close the old server (type 'force') or the program using the port", "古いサーバーを閉じる ('force' と入力) か、ポートを使っているプログラムを閉じます");
        Tx("Sunucu yetişemiyor, oyun takılabilir", "The server can't keep up, the game may lag", "サーバーが追いつかず、ゲームが重くなる可能性があります");
        Tx("Daha yüksek paket seç ya da mod ve oyuncu sayısını azalt", "Pick a higher pack or reduce mods and players", "より高いパックを選ぶか、MOD とプレイヤーを減らします");
        Tx("Java sürümü bu sunucuya uygun değil", "This Java version doesn't fit the server", "この Java バージョンはサーバーに合いません");
        Tx("Sunucuyu yeniden kur, SyHost doğru Java'yı kendisi indirir", "Reinstall the server, SyHost downloads the right Java itself", "サーバーを入れ直してください。SyHost が適切な Java を自動でダウンロードします");
        Tx("EULA kabul edilmemiş", "The EULA has not been accepted", "EULA に同意していません");
        Tx("eula.txt içine eula=true yaz ya da sunucuyu SyHost'tan yeniden aç", "Put eula=true in eula.txt or open the server from SyHost again", "eula.txt に eula=true と書くか、SyHost からサーバーを開き直します");
        Tx("Bir mod, eksik bir şeye ihtiyaç duyuyor", "A mod is missing something it needs", "MOD に必要なものが足りません");
        Tx("Eksik modu ekle ya da mod paketini 'guncelle' ile güncelle", "Add the missing mod or update the modpack with 'update'", "足りない MOD を追加するか、'update' でモッドパックを更新します");
        Tx("İki mod birbiriyle çakışıyor", "Two mods conflict with each other", "2つの MOD が競合しています");
        Tx("Son eklediğin modu çıkar ya da mod paketini güncelle", "Remove the mod you added last or update the modpack", "最後に追加した MOD を外すか、モッドパックを更新します");
        Tx("Bir mod yüklenemedi", "A mod failed to load", "MOD を読み込めませんでした");
        Tx("Mod sürümü uyumsuz olabilir; paketi 'guncelle' ile güncelle ya da modu çıkar", "The mod version may not fit; update the pack with 'update' or remove the mod", "MOD のバージョンが合わない可能性があります。'update' で更新するか MOD を外します");
        Tx("Dünya ile modlar uyuşmuyor", "The world and the mods don't match", "ワールドと MOD が合いません");
        Tx("Mod paketi değişmiş olabilir; eski paketi kur ya da yedekten dön", "The modpack may have changed; install the old pack or go back to a backup", "モッドパックが変わった可能性があります。古いパックを入れるか、バックアップに戻します");
        Tx("Dünya dosyası okunamadı", "The world file could not be read", "ワールドファイルを読み込めませんでした");
        Tx("Bozulmuş olabilir; 'yedekler' klasöründeki son yedeği geri yükle", "It may be corrupted; restore the latest backup from the 'yedekler' folder", "破損している可能性があります。'yedekler' フォルダーの最新バックアップを復元します");
        Tx("Dünya başka bir sunucu tarafından kullanılıyor", "Another server is using the world", "別のサーバーがワールドを使用中です");
        Tx("Başka sunucu açıksa kapat ('zorla'), sonra tekrar aç", "If another server is open, close it ('force'), then open again", "別のサーバーが開いていれば閉じて ('force')、もう一度開きます");
        Tx("Disk dolu", "The disk is full", "ディスクがいっぱいです");
        Tx("Yer aç, eski yedekleri silebilirsin; sonra tekrar dene", "Free up space, you can delete old backups; then try again", "空き容量を作ってください。古いバックアップを削除できます。その後もう一度試します");
        Tx("Dünya kaydedilemedi", "The world could not be saved", "ワールドを保存できませんでした");
        Tx("Disk dolu ya da dosya başka programda açık olabilir; sunucuyu kapatıp yedeğe bak", "The disk may be full or the file open in another program; stop the server and check the backup", "ディスクがいっぱいか、ファイルが他のプログラムで開かれている可能性があります。サーバーを止めてバックアップを確認します");
        Tx("Oyuncu doğrulanamadı", "A player could not be verified", "プレイヤーを認証できませんでした");
        Tx("Oyuncunun hesabı ya da internet bağlantısı sorunlu olabilir; F7 profilde online modu kontrol et", "The player's account or internet may be the problem; check online mode in the F7 profile", "プレイヤーのアカウントやインターネット接続に問題がある可能性があります。F7 プロフィールでオンラインモードを確認します");
        Tx("Bir ayar dosyası bozuk", "A config file is broken", "設定ファイルが壊れています");
        Tx("Config klasöründeki o dosyanın yedeğini al, sonra sil; sunucu yenisini kendisi yapar", "Back up that file in the config folder, then delete it; the server makes a new one", "config フォルダー内のそのファイルをバックアップしてから削除すると、サーバーが新しく作り直します");
        Tx("Bir mod, sunucuda olmayan oyuncu kodunu yüklemeye çalışıyor", "A mod tries to load player-only code that a server doesn't have", "MOD がサーバーに存在しないプレイヤー用コードを読み込もうとしています");
        Tx("Sunucu açılıyorsa çoğu zaman zararsızdır; çöküyorsa o mod sunucu için değildir, çıkar ('optimize' bu tür modları bulur)", "If the server starts it is usually harmless; if it crashes, that mod is not for servers, take it out ('optimize' finds such mods)", "サーバーが起動するなら多くは問題ありません。クラッシュする場合、その MOD はサーバー用ではないので外してください ('optimize' が該当 MOD を見つけます)");
        Tx("İnternet bağlantısı sorunu", "Internet connection problem", "インターネット接続の問題");
        Tx("Bağlantını kontrol et, sonra tekrar dene", "Check your connection, then try again", "接続を確認して、もう一度試します");
        Tx("Sunucu açılırken hata oldu", "The server hit an error while starting", "サーバーの起動中にエラーが発生しました");
        Tx("Üstteki hatalara bak; paketi 'guncelle' ile güncellemeyi dene", "Look at the errors above; try updating the pack with 'update'", "上のエラーを確認し、'update' でパックの更新を試します");
        Tx("Sunucuda beklenmeyen bir hata oldu", "An unexpected error happened on the server", "サーバーで予期しないエラーが発生しました");
        Tx("F5 ile teknik ayrıntıya bak; sürerse mod paketini güncelle", "Check the technical details with F5; if it continues, update the modpack", "F5 で技術的な詳細を確認し、続くようならモッドパックを更新します");
        // ---------- 1.2: sunucu profili: dünya kuralları, boşken kapat, boşta RAM'i geri ver ----------
        Tx("Hayvan üremesi", "Animal spawning", "動物のスポーン");
        Tx("Canavar üremesi", "Monster spawning", "モンスターのスポーン");
        Tx("Köylü üremesi", "Villager spawning", "村人のスポーン");
        Tx("Komut blokları", "Command blocks", "コマンドブロック");
        Tx("Uçma izni", "Allow flying", "飛行の許可");
        Tx("Nether", "Nether", "ネザー");
        Tx("Yapılar", "Structures", "構造物");
        Tx("Spawn koruması", "Spawn protection", "スポーン保護");
        Tx("Boşken kapat", "Close when empty", "無人時に停止");
        Tx("Boşta RAM'i geri ver", "Give back idle RAM", "待機中のRAMを返す");
        Tx("Tohum: ", "Seed: ", "シード: ");
        Tx("rastgele", "random", "ランダム");
        Tx("Tür: ", "Type: ", "タイプ: ");
        Tx("   (değişmez)", "   (fixed)", "   (変更不可)");
        Tx("{0} blok", "{0} blocks", "{0} ブロック");
        Tx("{0} dk sonra kapat", "close after {0} min", "{0} 分後に停止");
        Tx("Tohum ve dünya türü sadece dünya ilk oluşturulurken geçerlidir; sonradan değişmez. Yeni dünyada farklı bir tohum için sunucuyu yeniden kur.", "The seed and world type only apply when the world is first created; they can't change later. For a different seed in a new world, install the server again.", "シードとワールドタイプはワールドの作成時にのみ有効で、後から変更できません。新しいシードで始めるにはサーバーを入れ直してください。");
        Tx("Kapalıysa inek, koyun gibi hayvanlar doğmaz.", "When off, animals like cows and sheep don't spawn.", "オフにすると、牛や羊などの動物がスポーンしません。");
        Tx("Kapalıysa zombi, creeper gibi canavarlar doğmaz.", "When off, monsters like zombies and creepers don't spawn.", "オフにすると、ゾンビやクリーパーなどのモンスターがスポーンしません。");
        Tx("Kapalıysa yeni köylüler ve gezgin tüccar doğmaz.", "When off, no new villagers or wandering traders spawn.", "オフにすると、新しい村人や行商人がスポーンしません。");
        Tx("Açıksa komut blokları çalışır. Bazı mod paketleri bunu ister.", "When on, command blocks work. Some modpacks need this.", "オンにするとコマンドブロックが動作します。一部のモッドパックで必要です。");
        Tx("Kapalıysa uçma modları olmadan havada kalan oyuncular atılır. Modlu uçma (jetpack, elytra) için açık bırak.", "When off, players who stay in the air are kicked. Leave it on for modded flying (jetpack, elytra).", "オフにすると、空中に留まるプレイヤーはキックされます。MOD の飛行 (ジェットパック、エリトラ) を使うならオンのままにします。");
        Tx("Kapalıysa Nether portalları çalışmaz.", "When off, Nether portals don't work.", "オフにすると、ネザーポータルが動作しません。");
        Tx("Kapalıysa yeni açılan bölgelerde köy, kale gibi yapılar oluşmaz. Mevcut bölgeler değişmez.", "When off, new areas get no villages or fortresses. Existing areas stay the same.", "オフにすると、新しく生成される地域に村や要塞ができません。既存の地域は変わりません。");
        Tx("Başlangıç noktasının çevresinde (blok) sadece yöneticiler inşa edebilir. 0 = kapalı.", "Only admins can build within this many blocks of the spawn point. 0 = off.", "スポーン地点からこのブロック数以内では管理者だけが建築できます。0 = オフ。");
        Tx("Kimse yokken bu süre dolunca sunucu kendiliğinden kapanır, RAM boşalır. Kapanınca arkadaşların giremez; SyHost'ta 'baslat' yaz.", "When nobody is on for this long the server closes by itself and frees RAM. Friends can't join while it is closed; type 'start' in SyHost.", "この時間誰もいないとサーバーは自動で停止し、RAM が空きます。停止中はフレンドが入れません。SyHost で 'start' と入力してください。");
        Tx("Açıksa sunucu sakinken kullanılmayan RAM Windows'a geri verilir. Yeniden başlatınca geçerli olur.", "When on, RAM the quiet server doesn't use goes back to Windows. Applies after a restart.", "オンにすると、サーバーが落ち着いている間、使っていない RAM を Windows に返します。再起動後に有効になります。");
        Tx("RAM yetersiz olabilir: {0} mod ve {1} oyuncu için en az {2} GB önerilir, paket {3} GB. F3 ile paketi yükselt.", "RAM may be too low: at least {2} GB is recommended for {0} mods and {1} players, the pack has {3} GB. Raise the pack with F3.", "RAM が足りない可能性があります。{0} 個の MOD と {1} 人には {2} GB 以上を推奨しますが、パックは {3} GB です。F3 でパックを上げてください。");
        Tx("{0} dk boyunca kimse girmedi, sunucu kapatılıyor. (Yeniden açmak için: {1})", "Nobody joined for {0} min, closing the server. (To open it again: {1})", "{0} 分間誰も入らなかったため、サーバーを停止します。(再開するには: {1})");
        Tx("Kimse yok: 1 dk içinde sunucu kapanacak. Biri girerse iptal olur.", "Nobody is on: the server closes in 1 min. If someone joins it is cancelled.", "誰もいません: 1 分以内にサーバーが停止します。誰かが入れば取り消されます。");
        // ---------- 1.2: sihirbaz: yeni dünya ayarları ----------
        Tx("YENİ DÜNYA AYARLARI", "NEW WORLD SETTINGS", "新しいワールドの設定");
        Tx("Dünya ilk açılışta bu ayarlarla oluşturulur. Hepsi sonradan da (tohum ve dünya türü hariç) sunucu profilinden (F7) değişir.", "The world is created with these settings on first start. All of them (except the seed and world type) can also be changed later in the server profile (F7).", "ワールドは初回起動時にこの設定で作成されます。シードとワールドタイプ以外は、後からサーバープロフィール (F7) でも変更できます。");
        Tx("Tohum", "Seed", "シード");
        Tx("Dünya türü", "World type", "ワールドタイプ");
        Tx("Düz", "Flat", "スーパーフラット");
        Tx("Büyük biyomlar", "Large biomes", "大きなバイオーム");
        Tx("Genişletilmiş", "Amplified", "アンプリファイド");
        Tx("Hardcore", "Hardcore", "ハードコア");
        Tx("(boş = rastgele)", "(empty = random)", "(空 = ランダム)");
        Tx("   ölen oyuncu bir daha giremez", "   a player who dies can't join again", "   死亡したプレイヤーは再参加できません");
        Tx("tohum", "seed", "シード");
        Tx("Ayarlar    ", "Settings   ", "設定       ");
        Tx("tohum: {0}", "seed: {0}", "シード: {0}");
        // ---------- 1.2: kaynak seçimi ve içe aktarma ----------
        Tx("PAKET HAZIRLANIYOR", "PREPARING THE PACK", "パックを準備中");
        Tx("Dosyalar okunuyor ve modlar ayıklanıyor", "Reading files and sorting out the mods", "ファイルを読み込み、MOD を選別しています");
        Tx("Büyük paketlerde bu bir dakikayı bulabilir. Sadece sunucuda çalışan modlar alınır.", "For big packs this can take a minute. Only mods that work on a server are taken.", "大きなパックでは1分ほどかかることがあります。サーバーで動く MOD だけが取り込まれます。");
        Tx("SUNUCUYU NEYLE KURALIM?", "WHAT SHOULD WE SET THE SERVER UP FROM?", "何からサーバーを作りますか?");
        Tx("Modrinth paketi (.mrpack)", "Modrinth pack (.mrpack)", "Modrinth パック (.mrpack)");
        Tx("CurseForge, Prism ya da başka bir paket (.zip)", "CurseForge, Prism or another pack (.zip)", "CurseForge、Prism、その他のパック (.zip)");
        Tx("Hazır sunucu klasörü", "Ready server folder", "既存のサーバーフォルダー");
        Tx("Modrinth'ten indirdiğin paket dosyası", "The pack file you downloaded from Modrinth", "Modrinth からダウンロードしたパックファイル");
        Tx("Modlarıyla birlikte dışa aktarılmış paket", "A pack exported together with its mods", "MOD ごとエクスポートしたパック");
        Tx("İçinde mods klasörü olan klasör: kendi sunucun ya da sunucu paketi", "A folder with a mods folder inside: your own server or a server pack", "mods フォルダーを含むフォルダー: 自分のサーバーやサーバーパック");
        Tx("Paketin modları kendi içinde olmalı, SyHost CurseForge'dan mod indirmez. CurseForge'da profili modlarla birlikte dışa aktar.", "The pack must contain its mods; SyHost does not download mods from CurseForge. In CurseForge, export the profile together with its mods.", "パックには MOD が含まれている必要があります。SyHost は CurseForge から MOD をダウンロードしません。CurseForge ではプロファイルを MOD ごとエクスポートしてください。");
        Tx("Kurulacak paketi seç (.zip)", "Pick the pack to install (.zip)", "インストールするパックを選択 (.zip)");
        Tx("İçinde mods klasörü olan sunucu klasörünü seç", "Pick the server folder that has a mods folder", "mods フォルダーを含むサーバーフォルダーを選択");
        Tx("Dosya ya da klasör bulunamadı.", "The file or folder was not found.", "ファイルまたはフォルダーが見つかりません。");
        Tx("Bu dosya açılamadı (geçerli bir .zip değil).", "This file could not be opened (not a valid .zip).", "このファイルを開けませんでした (有効な .zip ではありません)。");
        Tx("Burada bir 'mods' klasörü ya da mod dosyası bulamadım.", "I could not find a 'mods' folder or a mod file here.", "ここに 'mods' フォルダーも MOD ファイルも見つかりませんでした。");
        Tx("Paketin Minecraft ve mod yükleyici sürümü anlaşılamadı. CurseForge ya da Prism paketi ver, ya da klasörde sunucunun 'libraries' klasörü olsun.", "The pack's Minecraft and mod loader versions could not be worked out. Give a CurseForge or Prism pack, or have the server's 'libraries' folder in the folder.", "パックの Minecraft と MOD ローダーのバージョンを判別できませんでした。CurseForge か Prism のパックを使うか、フォルダーにサーバーの 'libraries' フォルダーを含めてください。");
        Tx("Bu pakette modların kendisi yok (sadece liste). CurseForge'da profili modlarla birlikte dışa aktar ya da çalışan klasörünü ver.", "This pack does not contain the mods themselves (only a list). In CurseForge export the profile together with its mods, or give the working folder.", "このパックには MOD 本体がありません (一覧のみ)。CurseForge ではプロファイルを MOD ごとエクスポートするか、動作中のフォルダーを指定してください。");
        // ---------- 1.2: Modrinth'te ara ----------
        Tx("Modrinth'te ara", "Search Modrinth", "Modrinth で検索");
        Tx("Paketi uygulamadan arayıp seç, SyHost indirir", "Search for the pack here and pick it; SyHost downloads it", "ここでパックを検索して選ぶと SyHost がダウンロードします");
        Tx("MODRINTH'TE ARA", "SEARCH MODRINTH", "MODRINTH で検索");
        Tx("Paket adını yaz:", "Type the pack name:", "パック名を入力:");
        Tx("Aranacak bir şey yaz.", "Type something to search for.", "検索する語句を入力してください。");
        Tx("ara", "search", "検索");
        Tx("ARANIYOR", "SEARCHING", "検索中");
        Tx("Modrinth'te aranıyor", "Searching Modrinth", "Modrinth を検索しています");
        Tx("PAKET İNDİRİLİYOR", "DOWNLOADING THE PACK", "パックをダウンロード中");
        Tx("{0} indiriliyor", "Downloading {0}", "{0} をダウンロードしています");
        Tx("SONUÇLAR", "RESULTS", "検索結果");
        Tx("{0} indirme", "{0} downloads", "{0} ダウンロード");
        Tx("Bu aramada paket çıkmadı.", "This search found no packs.", "この検索ではパックが見つかりませんでした。");
        Tx("indir ve kur", "download and set up", "ダウンロードして設定");
        Tx("yeni arama", "new search", "新しい検索");
        Tx("Bu paketin indirilebilir bir sürümü yok.", "This pack has no downloadable version.", "このパックにはダウンロード可能なバージョンがありません。");
        // ---------- 1.2: optimize komutu (RAM ve hız modları) ----------
        Tx("Sunucuyu RAM ve hız modlarıyla hafifletir. optimize: önerileri gösterir, optimize kur: kurar (sunucu kapalıyken), optimize geri: kaldırır.", "Lightens the server with RAM and speed mods. optimize: shows suggestions, optimize kur: installs (while the server is off), optimize geri: removes them.", "RAM と速度向上の MOD でサーバーを軽くします。optimize: 提案を表示、optimize kur: インストール (サーバー停止中)、optimize geri: 削除。");
        Tx("Kullanım: {0}", "Usage: {0}", "使い方: {0}");
        Tx("Optimizasyon zaten sürüyor.", "An optimization is already running.", "最適化はすでに実行中です。");
        Tx("Önce sunucuyu durdur: {0}", "Stop the server first: {0}", "先にサーバーを停止してください: {0}");
        Tx("Kurulan modlar kaldırılıyor...", "Removing the installed mods...", "インストールした MOD を削除しています...");
        Tx("Modrinth'e bakılıyor...", "Checking Modrinth...", "Modrinth を確認しています...");
        Tx("Sunucuda mods klasörü yok.", "The server has no mods folder.", "サーバーに mods フォルダーがありません。");
        Tx("{0} zaten kurulu.", "{0} is already installed.", "{0} はすでにインストール済みです。");
        Tx("{0}: {1} için uygun sürüm yok.", "{0}: no suitable version for {1}.", "{0}: {1} 向けの適切なバージョンがありません。");
        Tx("{0} {1}: {2}", "{0} {1}: {2}", "{0} {1}: {2}");
        Tx("RAM'i azaltır", "reduces RAM use", "RAM 使用量を減らす");
        Tx("RAM'i azaltır, açılışı hızlandırır", "reduces RAM use, speeds up startup", "RAM 使用量を減らし、起動を速くする");
        Tx("sunucu hızını artırır", "makes the server faster", "サーバーを高速化する");
        Tx("{0} {1} indiriliyor...", "Downloading {0} {1}...", "{0} {1} をダウンロードしています...");
        Tx("{0} kuruldu.", "{0} installed.", "{0} をインストールしました。");
        Tx("Eklenecek bir şey yok: önerilen modların hepsi zaten kurulu ya da bu sürüm için yok.", "Nothing to add: all suggested mods are already installed or do not exist for this version.", "追加するものはありません。推奨 MOD はすべてインストール済みか、このバージョンには存在しません。");
        Tx("Bitti ({0} mod eklendi). Sunucuyu yeniden başlat. Sorun olursa: 'optimize geri'", "Done ({0} mods added). Restart the server. If something breaks: 'optimize geri'", "完了 ({0} 個の MOD を追加)。サーバーを再起動してください。問題があれば: 'optimize geri'");
        Tx("Sunucuda gerekmeyen oyuncu modları var ({0}): {1}", "Player-only mods the server doesn't need ({0}): {1}", "サーバーに不要なプレイヤー専用 MOD があります ({0}): {1}");
        Tx("{0} oyuncu modu devre dışı bırakıldı (silinmedi: .syhost\\devre-disi).", "{0} player-only mods switched off (not deleted: .syhost\\devre-disi).", "{0} 個のプレイヤー専用 MOD を無効にしました (削除はしていません: .syhost\\devre-disi)。");
        Tx("Kurmak için sunucu kapalıyken: optimize kur  ·  geri almak için: optimize geri", "To install while the server is off: optimize kur  ·  to undo: optimize geri", "インストールはサーバー停止中に: optimize kur  ·  元に戻すには: optimize geri");
        Tx("Geri alınacak bir optimizasyon yok.", "There is no optimization to undo.", "元に戻す最適化はありません。");
        Tx("{0} mod kaldırıldı, {1} oyuncu modu geri konuldu. Sunucuyu yeniden başlat.", "{0} mods removed, {1} player-only mods put back. Restart the server.", "{0} 個の MOD を削除し、{1} 個のプレイヤー専用 MOD を戻しました。サーバーを再起動してください。");
        Tx("Beklenmeyen hata: {0}", "Unexpected error: {0}", "予期しないエラー: {0}");
        Tx("İndirilen dosya bozuk (karma tutmadı): {0}", "The downloaded file is corrupt (hash mismatch): {0}", "ダウンロードしたファイルが壊れています (ハッシュ不一致): {0}");
        // ---------- 1.3: otomatik güncelleme ----------
        Tx("Güncelleme", "Updates", "アップデート");
        Tx("SyHost'un yeni sürümlerine GitHub'dan bakılır. Otomatik: indirilir ve bir sonraki açılışta kurulur. Sor: yalnızca haber verir, Enter ile kurarsın. Dosyanın SHA-256 karması doğrulanmazsa hiçbir şey değişmez.", "SyHost checks GitHub for new versions. Automatic: downloads it and installs it the next time you open SyHost. Ask: only tells you, you install with Enter. If the file's SHA-256 does not match, nothing changes.", "SyHost は GitHub で新しいバージョンを確認します。自動: ダウンロードして次回起動時にインストール。確認: 通知のみで、Enter でインストール。ファイルの SHA-256 が一致しない場合は何も変更されません。");
        Tx("otomatik", "automatic", "自動");
        Tx("sor", "ask", "確認");
        Tx("SyHost {0} indirildi · bir sonraki açılışta kurulur", "SyHost {0} downloaded · installs the next time you open it", "SyHost {0} をダウンロードしました · 次回起動時にインストールされます");
        Tx("  (Ayarlar → Güncelleme)", "  (Settings → Updates)", "  (設定 → アップデート)");
        Tx("SyHost {0} indiriliyor... %{1}", "Downloading SyHost {0}... {1}%", "SyHost {0} をダウンロード中... {1}%");
        Tx("SyHost {0} çıktı", "SyHost {0} is out", "SyHost {0} が公開されました");
        Tx(" · Ayarlar → Güncelleme'den kur", " · install it in Settings → Updates", " · 設定 → アップデートでインストール");
        Tx("▲ {0} hazır", "▲ {0} ready", "▲ {0} 準備完了");
        Tx("▲ {0} iniyor", "▲ {0} downloading", "▲ {0} ダウンロード中");
        Tx("▲ {0} çıktı", "▲ {0} is out", "▲ {0} 公開");
        Tx("bakılıyor...", "checking...", "確認中...");
        Tx("güncel", "up to date", "最新");
        Tx("kontrol edilemedi", "could not check", "確認できませんでした");
        Tx("Sunucu açıkken ya da kurulum sürerken güncellenmez. Önce sunucuyu kapat.", "SyHost does not update while a server is running or an install is in progress. Stop the server first.", "サーバー実行中やインストール中は更新しません。先にサーバーを停止してください。");
        Tx("Kontrol edilemedi: {0}", "Could not check: {0}", "確認できませんでした: {0}");
        Tx("GitHub'daki son sürüme bakılıyor...", "Looking for the latest version on GitHub...", "GitHub で最新バージョンを確認中...");
        // ---------- 1.3: Java belleği temizliği ----------
        Tx("Java belleğini temizle", "Clean Java memory", "Java メモリを整理");
        Tx("%{0} dolunca", "at {0}%", "{0}% で実行");
        Tx("Sunucunun Java belleği bu oranda dolunca SyHost Java'ya çöp topla komutu gönderir; dolu görünen ama kullanılmayan bellek geri alınır. Sunucu bir an takılabilir. jcmd gerekir (JDK); SyHost'un indirdiği Java'da (JRE) yoktur.", "When the server's Java memory is this full, SyHost tells Java to run a garbage collection, which takes back memory that looks used but is not. The server may stall for a moment. Needs jcmd (a JDK); the Java SyHost downloads (a JRE) does not have it.", "サーバーの Java メモリがこの割合まで埋まると、SyHost が Java にガベージコレクションを指示し、使われていないのに埋まって見えるメモリを回収します。サーバーが一瞬止まることがあります。jcmd (JDK) が必要で、SyHost がダウンロードする Java (JRE) には含まれません。");
        Tx("Java belleği temizlenemiyor: bu Java'da jcmd yok (JRE). Bir JDK kurman gerekir.", "Cannot clean Java memory: this Java has no jcmd (it is a JRE). Install a JDK.", "Java メモリを整理できません: この Java には jcmd がありません (JRE)。JDK をインストールしてください。");
        Tx("Java belleği temizlenemedi (jcmd yanıt vermedi).", "Could not clean Java memory (jcmd did not answer).", "Java メモリを整理できませんでした (jcmd が応答しません)。");
        Tx("Java belleği %{0} → %{1}: hâlâ yüksek, bellek gerçekten kullanılıyor. RAM paketini artırmayı düşün (F3).", "Java memory {0}% → {1}%: still high, the memory is really in use. Consider a bigger RAM pack (F3).", "Java メモリ {0}% → {1}%: まだ高く、実際に使われています。RAM パックを増やすことを検討してください (F3)。");
        Tx("Java belleği temizlendi: %{0} → %{1}", "Java memory cleaned: {0}% → {1}%", "Java メモリを整理しました: {0}% → {1}%");
        // ---------- 1.3: eklentiler ----------
        Tx("eklentiler", "plugins", "プラグイン");
        Tx("EKLENTİLER", "PLUGINS", "プラグイン");
        Tx("Resmî", "Official", "公式");
        Tx("Topluluk", "Community", "コミュニティ");
        Tx("Tümü", "All", "すべて");
        Tx("Etiket", "Tag", "タグ");
        Tx("Mod", "Mods", "MOD");
        Tx("Yedek", "Backup", "バックアップ");
        Tx("Ağ", "Network", "ネットワーク");
        Tx("Araç", "Tool", "ツール");
        Tx("kurulu", "installed", "インストール済み");
        Tx("iniyor", "downloading", "ダウンロード中");
        Tx("Bu süzgeçte eklenti yok. Ctrl+1 / Ctrl+2 ile süzgeçleri aç, ya da A ile topluluk eklentisi ekle.", "No plugins in this filter. Turn filters on with Ctrl+1 / Ctrl+2, or add a community plugin with A.", "このフィルターにプラグインはありません。Ctrl+1 / Ctrl+2 でフィルターを有効にするか、A でコミュニティプラグインを追加してください。");
        Tx("TOPLULUK EKLENTİSİ: SyHost ekibi bunu incelemedi.", "COMMUNITY PLUGIN: the SyHost team has not reviewed this.", "コミュニティプラグイン: SyHost チームは確認していません。");
        Tx("Kurarsan bu program bilgisayarında senin yetkinle çalışır; SyHost onun ne yaptığını denetleyemez. Yalnızca güvendiğin bir yayıncının eklentisini kur.", "If you install it, this program runs on your computer with your rights, and SyHost cannot check what it does. Only install plugins from a publisher you trust.", "インストールすると、このプログラムはあなたの権限でこのパソコン上で動作し、SyHost はその動作を確認できません。信頼できる公開元のプラグインだけをインストールしてください。");
        Tx("Yayıncı", "Publisher", "公開元");
        Tx("Sürüm", "Version", "バージョン");
        Tx("Dosya", "File", "ファイル");
        Tx("Depo", "Repository", "リポジトリ");
        Tx("Lisans", "License", "ライセンス");
        Tx("Boyut", "Size", "サイズ");
        Tx("Kurulsun mu?", "Install it?", "インストールしますか?");
        Tx("{0} kaldırılsın mı? Dosyaları Data\\plugins klasöründen silinir.", "Remove {0}? Its files are deleted from the Data\\plugins folder.", "{0} を削除しますか? ファイルは Data\\plugins フォルダーから削除されます。");
        Tx("Kaldır", "Remove", "削除");
        Tx("Eklentinin GitHub deposunu yaz (sahip/depo). Son sürümündeki .exe indirilir; SHA-256'sı GitHub'da yazılı olmalı.", "Type the plugin's GitHub repository (owner/repo). The .exe of its latest release is downloaded; its SHA-256 must be listed on GitHub.", "プラグインの GitHub リポジトリ (所有者/リポジトリ) を入力してください。最新リリースの .exe をダウンロードします。SHA-256 が GitHub に記載されている必要があります。");
        Tx("Topluluk eklentisi ekle", "Add a community plugin", "コミュニティプラグインを追加");
        Tx("Açılırken Windows yönetici izni ister.", "Asks for Windows administrator permission when it opens.", "起動時に Windows の管理者権限を求めます。");
        Tx("Topluluk eklentisi: SyHost ekibi incelemedi.", "Community plugin: the SyHost team has not reviewed it.", "コミュニティプラグイン: SyHost チームは確認していません。");
        Tx("vazgeç", "cancel", "キャンセル");
        Tx("kur / aç", "install / open", "インストール / 起動");
        Tx("güncelle", "update", "更新");
        Tx("topluluk ekle", "add community", "コミュニティ追加");
        Tx("etiket", "tag", "タグ");
        Tx("{0} kaldırıldı.", "{0} removed.", "{0} を削除しました。");
        Tx("Kaldırılamadı: {0}", "Could not remove: {0}", "削除できませんでした: {0}");
        Tx("{0} açıldı.", "{0} opened.", "{0} を起動しました。");
        Tx("Açılamadı: {0}", "Could not open: {0}", "起動できませんでした: {0}");
        Tx("dosya yok, yeniden kur", "file missing, install it again", "ファイルがありません。再インストールしてください");
        Tx("yönetici izni verilmedi", "administrator permission was not given", "管理者権限が許可されませんでした");
        Tx("Kurulamadı: {0}", "Could not install: {0}", "インストールできませんでした: {0}");
        Tx("Depo adı 'sahip/depo' biçiminde olmalı.", "The repository must be written as owner/repo.", "リポジトリは 所有者/リポジトリ の形式で入力してください。");
        Tx("Eklenemedi: {0}", "Could not add: {0}", "追加できませんでした: {0}");
        Tx("Windows'un RAM'ini temizler ve belleğin nereye gittiğini gösterir; kendi MCP sunucusu da var. Sunucunun Java belleğini küçültmez (bunu SyHost'un 'Java belleğini temizle' ayarı yapar).", "Cleans Windows' RAM and shows where memory went; it has its own MCP server too. It does not shrink a server's Java memory (SyHost's 'Clean Java memory' setting does that).", "Windows の RAM を解放し、メモリの行き先を表示します。独自の MCP サーバーも備えています。サーバーの Java メモリは縮小しません (それは SyHost の「Java メモリを整理」設定が行います)。");
        // ---------- 1.3: MCP ----------
        Tx("MCP SUNUCUSU", "MCP SERVER", "MCP サーバー");
        Tx("Durum", "Status", "状態");
        Tx("henüz yok (sunucu ilk açılınca oluşur)", "none yet (created the first time the server starts)", "まだありません (サーバー初回起動時に作成)");
        Tx("(T: göster)", "(T: show)", "(T: 表示)");
        Tx("Okuma", "Read", "読み取り");
        Tx("Yazma", "Write", "書き込み");
        Tx("Tehlikeli", "Dangerous", "危険");
        Tx("Bu katmanlar kapalı. Ctrl+1 / Ctrl+2 / Ctrl+3 ile aç.", "These tiers are hidden. Turn them on with Ctrl+1 / Ctrl+2 / Ctrl+3.", "これらの階層は非表示です。Ctrl+1 / Ctrl+2 / Ctrl+3 で表示します。");
        Tx("{0} araç", "{0} tools", "{0} 個のツール");
        Tx("SON ÇAĞRILAR", "RECENT CALLS", "最近の呼び出し");
        Tx("Henüz çağrı yok.", "No calls yet.", "まだ呼び出しはありません。");
        Tx("sunucuyu kapat", "stop server", "サーバー停止");
        Tx("sunucuyu aç", "start server", "サーバー開始");
        Tx("token", "token", "トークン");
        Tx("komutu kopyala", "copy command", "コマンドをコピー");
        Tx("token yenile", "new token", "トークン再生成");
        Tx("katman", "tier", "階層");
        Tx("Tehlikeli araç açıldı: {0}. Yapay zekâ bunu onaysız çalıştırabilir.", "Dangerous tool turned on: {0}. An AI can run it without asking.", "危険なツールを有効にしました: {0}。AI が確認なしで実行できます。");
        Tx("Önce MCP sunucusunu aç (S).", "Start the MCP server first (S).", "先に MCP サーバーを開始してください (S)。");
        Tx("Bağlantı komutu panoya kopyalandı (token içerir; kimseyle paylaşma).", "Connection command copied (it contains the token; share it with nobody).", "接続コマンドをコピーしました (トークンを含みます。誰にも共有しないでください)。");
        Tx("Yeni token oluşturuldu. Eski token artık çalışmaz.", "New token created. The old token no longer works.", "新しいトークンを作成しました。古いトークンは使えなくなります。");
        Tx("MCP: {0}", "MCP: {0}", "MCP: {0}");
    }
}
