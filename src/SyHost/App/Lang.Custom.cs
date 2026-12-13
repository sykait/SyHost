// =====================================================================
//  SyHost - 1.3.5 metinleri: tuş atamaları, sunucu olayları, vurgu rengi, komut kuralı
// =====================================================================
namespace SyHost;

static partial class Lang
{
    static partial void AddCustom()
    {
        // ---------- Ayarlar satırları ----------
        Tx("Vurgu rengi", "Accent color", "アクセントカラー");
        Tx("Arayüzün ana rengi. ← → ile 6 renk arasında geç. Gri ve beyaz tonlar değişmez.", "The interface's main color. Use ← → to pick one of 6. Greys and whites stay as they are.", "画面のメインカラー。← → で 6 色から選びます。グレーと白は変わりません。");
        Tx("Kırmızı", "Red", "レッド"); Tx("Turuncu", "Orange", "オレンジ"); Tx("Yeşil", "Green", "グリーン");
        Tx("Turkuaz", "Teal", "ティール"); Tx("Mavi", "Blue", "ブルー"); Tx("Mor", "Purple", "パープル");
        Tx("Tuşlar", "Keys", "キー");
        Tx("İşlev tuşlarını (F1, F2, F7 vb.) kendine göre değiştir. Enter ile aç.", "Change the function keys (F1, F2, F7...) to what suits you. Enter opens it.", "ファンクションキー (F1、F2、F7 など) を好みに合わせて変更します。Enter で開きます。");
        Tx("Sunucu olayları", "Server events", "サーバーイベント");
        Tx("Sunucu kapanırken, açılınca, oyuncu girip çıkınca, çökünce mesaj ve ses. Enter ile aç. Hepsi varsayılan olarak kapalı.", "Messages and sounds when the server closes, opens, a player joins or leaves, or it crashes. Enter opens it. All off by default.", "サーバーの停止・起動・プレイヤーの参加と退出・クラッシュ時のメッセージと音。Enter で開きます。初期設定はすべてオフです。");
        Tx("varsayılan", "default", "初期設定");
        Tx("{0} değişti", "{0} changed", "{0} 件変更");
        Tx("hepsi kapalı", "all off", "すべてオフ");
        Tx("{0} açık", "{0} on", "{0} 件オン");
        // ---------- Tuşlar ekranı ----------
        Tx("TUŞLAR", "KEYS", "キー");
        Tx("Yardım", "Help", "ヘルプ"); Tx("Paneli gizle", "Hide the panel", "パネルを隠す"); Tx("Performans paketi", "Performance pack", "パフォーマンスパック");
        Tx("Küçük mod", "Mini mode", "ミニモード"); Tx("Detaylı konsol", "Detailed console", "詳細コンソール"); Tx("Küçük modu üstte tut", "Keep mini mode on top", "ミニモードを最前面に");
        Tx("Sunucu profili", "Server profile", "サーバープロフィール"); Tx("Konsol süzgeçleri", "Console filters", "コンソールフィルター");
        Tx("Ayarlar (ana menü)", "Settings (main menu)", "設定 (メインメニュー)"); Tx("Kapat", "Close", "閉じる");
        Tx("bir tuşa bas...", "press a key...", "キーを押してください...");
        Tx("varsayılan: {0}", "default: {0}", "初期設定: {0}");
        Tx("Enter'a bas, sonra yeni tuşa bas: işlev tuşu (F1-F12), Ctrl+harf ya da Alt+harf.", "Press Enter, then the new key: a function key (F1-F12), Ctrl+letter or Alt+letter.", "Enter を押してから新しいキーを押します: ファンクションキー (F1-F12)、Ctrl+文字、Alt+文字。");
        Tx("Bir tuş yalnızca tek işleve atanabilir. Del seçiliyi, R hepsini varsayılana döndürür.", "A key can only do one thing. Del resets the selected one, R resets all.", "1 つのキーに割り当てられる機能は 1 つだけです。Del で選択中を、R ですべてを初期設定に戻します。");
        Tx("{0}: {1}", "{0}: {1}", "{0}: {1}");
        Tx("Bu tuş atanamaz. İşlev tuşu (F1-F12), Ctrl+harf ya da Alt+harf kullan.", "This key can't be used. Use a function key (F1-F12), Ctrl+letter or Alt+letter.", "このキーは割り当てできません。ファンクションキー (F1-F12)、Ctrl+文字、Alt+文字を使ってください。");
        Tx("F11 Windows'a ayrılmış.", "F11 is reserved by Windows.", "F11 は Windows が使用しています。");
        Tx("Bu Ctrl tuşu SyHost'un ya da konsolun kendi kısayolu.", "This Ctrl key is a shortcut of SyHost or the console itself.", "この Ctrl キーは SyHost またはコンソール自身のショートカットです。");
        Tx("Bu tuşu zaten başka bir eylem kullanıyor: {0}", "Another action already uses this key: {0}", "このキーは別の機能がすでに使用しています: {0}");
        Tx("Bilinmeyen eylem.", "Unknown action.", "不明な機能です。");
        Tx("Varsayılana döndü.", "Back to default.", "初期設定に戻しました。");
        Tx("Tüm tuşlar varsayılana döndü.", "All keys are back to default.", "すべてのキーを初期設定に戻しました。");
        Tx("vazgeç", "cancel", "キャンセル"); Tx("hepsini sıfırla", "reset all", "すべてリセット");
        // ---------- Sunucu olayları ekranı ----------
        Tx("SUNUCU OLAYLARI", "SERVER EVENTS", "サーバーイベント");
        Tx("Sunucu kapanırken", "When the server closes", "サーバー停止時");
        Tx("Sunucu açılınca", "When the server opens", "サーバー起動時");
        Tx("Oyuncu girince", "When a player joins", "プレイヤー参加時");
        Tx("Oyuncu çıkınca", "When a player leaves", "プレイヤー退出時");
        Tx("Sunucu çökünce", "When the server crashes", "サーバークラッシュ時");
        Tx("Mesaj", "Message", "メッセージ"); Tx("Minecraft sesi", "Minecraft sound", "Minecraft の音"); Tx("Windows sesi", "Windows sound", "Windows の音"); Tx("Bekleme", "Wait", "待機");
        Tx("yok", "none", "なし");
        Tx("{0} sn", "{0} s", "{0} 秒");
        Tx("Sunucu kapatılmadan önce oyunculara mesaj ve ses. Sunucu bu süre kadar sonra kapanır.", "A message and a sound for the players before the server shuts down. It closes after the wait.", "停止の前にプレイヤーへメッセージと音を送ります。待機時間のあとにサーバーが停止します。");
        Tx("Sunucu girilebilir olunca bilgisayarda ses çalar ve bildirim çıkar.", "When the server can be joined, this PC plays a sound and shows a notice.", "サーバーに入れるようになったら、このPCで音を鳴らし通知を表示します。");
        Tx("Oyuncu katılınca ona karşılama mesajı ve sesi. {oyuncu} adı yazar.", "A welcome message and sound for the player who joins. {oyuncu} is replaced by the name.", "参加したプレイヤーに歓迎メッセージと音を送ります。{oyuncu} は名前になります。");
        Tx("Oyuncu ayrılınca kalanlara mesaj. {oyuncu} adı yazar.", "A message to those who stay when a player leaves. {oyuncu} is replaced by the name.", "プレイヤーが退出したとき、残っている人にメッセージを送ります。{oyuncu} は名前になります。");
        Tx("Sunucu beklenmedik kapanınca bilgisayarda ses çalar ve bildirim çıkar.", "When the server stops unexpectedly, this PC plays a sound and shows a notice.", "サーバーが予期せず停止したとき、このPCで音を鳴らし通知を表示します。");
        Tx("Yer tutucular: {oyuncu} {sunucu} {sn} {oyuncular}", "Placeholders: {oyuncu} (player) {sunucu} (server) {sn} (seconds) {oyuncular} (player count)", "プレースホルダー: {oyuncu} (プレイヤー) {sunucu} (サーバー) {sn} (秒) {oyuncular} (人数)");
        Tx("← → hazır sesler, Enter ile kendi sesini yaz (ör. minecraft:entity.cat.ambient).", "← → picks a ready sound, Enter lets you type your own (e.g. minecraft:entity.cat.ambient).", "← → で用意された音を選び、Enter で自分の音を入力します (例: minecraft:entity.cat.ambient)。");
        Tx("← → ile Windows sesini seç.", "Use ← → to pick the Windows sound.", "← → で Windows の音を選びます。");
        Tx("Hepsi varsayılan olarak kapalıdır.", "Everything is off by default.", "初期設定ではすべてオフです。");
        Tx("Geçersiz ses kimliği. Örnek: minecraft:block.note_block.bell", "Invalid sound id. Example: minecraft:block.note_block.bell", "無効な音の ID です。例: minecraft:block.note_block.bell");
        Tx("Denendi.", "Tried it.", "試しました。");
        Tx("Oyunculara gönderildi.", "Sent to the players.", "プレイヤーに送信しました。");
        Tx("Oyun içi olayı denemek için sunucu açık olmalı.", "The server must be open to try an in-game event.", "ゲーム内イベントを試すにはサーバーが起動している必要があります。");
        Tx("Sunucu {sn} saniye içinde kapanıyor, dünya kaydedilecek. Görüşürüz!", "The server closes in {sn} seconds, the world will be saved. See you!", "サーバーは {sn} 秒後に停止し、ワールドを保存します。またね！");
        Tx("{sunucu} açık, girilebilir.", "{sunucu} is open, you can join.", "{sunucu} が起動しました。参加できます。");
        Tx("Hoş geldin {oyuncu}!", "Welcome {oyuncu}!", "ようこそ {oyuncu}！");
        Tx("{oyuncu} oyundan ayrıldı.", "{oyuncu} left the game.", "{oyuncu} が退出しました。");
        Tx("{sunucu} beklenmedik şekilde kapandı.", "{sunucu} closed unexpectedly.", "{sunucu} が予期せず停止しました。");
        Tx("dene", "try", "試す"); Tx("varsayılan", "default", "初期設定"); Tx("kaydet", "save", "保存");
        // ---------- 1.3.9: güncelleme bildirimi, yama notları ----------
        Tx("Yeni yama notları! v{0}", "New patch notes! v{0}", "新しいパッチノート！ v{0}");
        Tx("SyHost güncellemesi hazır.", "The SyHost update is ready.", "SyHost のアップデートの準備ができました。");
        Tx("Güncellemek için sunucuyu kapat.", "Close the server to update.", "更新するにはサーバーを停止してください。");
        Tx("Yeni yama notları!", "New patch notes!", "新しいパッチノート！");
        Tx("Güncellendi!", "Updated!", "アップデート完了！");
        Tx("W: oku", "W: read", "W: 読む");
        Tx("sunucuyu kapat, kurulsun", "close the server to install", "サーバーを止めるとインストール");
        Tx("{0} sn sonra kurulur · Esc", "installs in {0} s · Esc", "{0} 秒後にインストール · Esc");
        Tx("indirildi", "downloaded", "ダウンロード済み");
        Tx("indiriliyor...", "downloading...", "ダウンロード中...");
        Tx("SyHost {0} hazır", "SyHost {0} is ready", "SyHost {0} の準備完了");
        Tx(" · kurmak için sunucuyu kapat", " · stop the server to install", " · インストールするにはサーバーを停止");
        Tx("SyHost {0} kuruluyor · {1} sn", "SyHost {0} installs in {1} s", "SyHost {0} を {1} 秒後にインストール");
        Tx(" · Esc: sonra", " · Esc: later", " · Esc: あとで");
        Tx("SyHost {0} indirildi", "SyHost {0} downloaded", "SyHost {0} をダウンロードしました");
        Tx(" · bir sonraki açılışta kurulur", " · installs the next time you open SyHost", " · 次回起動時にインストール");
        Tx("SyHost {0} kuruldu", "SyHost {0} installed", "SyHost {0} をインストールしました");
        Tx("yama notları", "patch notes", "パッチノート");
        Tx("YAMA NOTLARI", "PATCH NOTES", "パッチノート");
        Tx("Bu sürümde not yok.", "There are no notes for this version.", "このバージョンのノートはありません。");
        Tx("kaydır", "scroll", "スクロール"); Tx("sayfa", "page", "ページ");
        // ---------- 1.3.9: arka plan efektleri ----------
        Tx("Arka plan", "Background", "背景");
        Tx("Menülerdeki arka plan: yıldızlar, yağmur, su dalgaları, ateş, kar, ateş böcekleri ya da kapalı. ← → ile seç; arkada hemen görürsün.", "The background of the menus: stars, rain, water ripples, fire, snow, fireflies or off. Pick with ← →; you see it behind at once.", "メニューの背景: 星、雨、水の波紋、炎、雪、蛍、またはオフ。← → で選ぶと、すぐ後ろに表示されます。");
        Tx("Efekt yoğunluğu", "Effect density", "エフェクトの密度");
        Tx("Arka plan efektinin yoğunluğu: 1 (az) - 5 (çok). 3 varsayılandır. ← → ile ayarla.", "How dense the background effect is: 1 (few) to 5 (many). 3 is the default. Adjust with ← →.", "背景エフェクトの密度: 1 (少ない) ～ 5 (多い)。初期値は 3。← → で調整します。");
        Tx("Yıldızlar", "Stars", "星"); Tx("Yağmur", "Rain", "雨"); Tx("Su dalgaları", "Water ripples", "水の波紋"); Tx("Ateş", "Fire", "炎");
        Tx("Kapalı", "Off", "オフ");
        Tx("Kar", "Snow", "雪"); Tx("Ateş böcekleri", "Fireflies", "蛍");
        // ---------- Komut kuralı: / ----------
        Tx("Bilinmeyen komut: '{0}'. Minecraft komutu için başına / koy: /{0}", "Unknown command: '{0}'. For a Minecraft command start with /: /{0}", "不明なコマンド: '{0}'。Minecraft のコマンドは先頭に / を付けます: /{0}");
    }
}
