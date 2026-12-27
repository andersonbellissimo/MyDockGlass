using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Markup;

namespace MyDockGlass
{
    // Idiomas. O texto em portugues e a chave: L.T("Abrir") devolve o texto no idioma escolhido.
    // Para corrigir uma traducao, edite a coluna dela. Para criar um texto novo, acrescente uma linha com todas as colunas.
    // Para criar um idioma, acrescente o codigo, o nome e uma coluna no fim de cada linha. O build.ps1 confere se falta algo.
    public static class L
    {
        public static readonly string[] Codes = { "pt-BR", "en-US", "es-ES", "fr-FR", "de-DE", "it-IT", "ru-RU", "zh-CN", "ja-JP" };
        public static readonly string[] Names = { "Português (Brasil)", "English", "Español", "Français", "Deutsch", "Italiano", "Русский", "简体中文", "日本語" };
        static readonly Dictionary<string, string[]> table = Rows.Split('\n').Select(r => r.Trim('\r', ' ').Split('|')).Where(c => c.Length > 1).ToDictionary(c => c[0]);
        static int col; public static CultureInfo Culture = new CultureInfo("pt-BR");
        public static string Name { get { return Names[col]; } }

        // Sem escolha, usa o idioma do Windows; se ele nao existir aqui, usa ingles.
        public static void Load()
        {
            string want = Cfg.Get("lang", "auto"); col = Array.IndexOf(Codes, want);
            if (col < 0) { string two = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; col = Array.FindIndex(Codes, c => c.StartsWith(two + "-")); }
            if (col < 0) col = 1;
            Culture = new CultureInfo(Codes[col], false);
        }
        public static bool Has(string s) { return table.ContainsKey(s); }
        public static string T(string s) { string[] r; return col == 0 || !table.TryGetValue(s, out r) ? s : r[col]; }
        public static string T(string s, params object[] args) { return string.Format(Culture, T(s), args); }
        // Diz ao WPF o idioma da janela, para chines e japones usarem o desenho certo das letras.
        public static void Tag(FrameworkElement e) { e.Language = XmlLanguage.GetLanguage(Codes[col]); }

        // A hora e o primeiro dia da semana seguem a regiao configurada no Windows, nao o idioma.
        public static string Time(DateTime d) { return d.ToString("t", CultureInfo.CurrentCulture); }
        public static DayOfWeek FirstDay { get { return CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek; } }
        public static string Date(DateTime d, string format) { string s = d.ToString(T(format), Culture); return char.ToUpper(s[0], Culture) + s.Substring(1); }
        public static string ShortDate(DateTime d) { string s = d.ToString(T("ddd d 'de' MMM"), Culture); return Codes[col] == "de-DE" ? s : s.Replace(".", ""); }

        const string Rows = @"
Abrir|Open|Abrir|Ouvrir|Öffnen|Apri|Открыть|打开|開く
Fechar|Close|Cerrar|Fermer|Schließen|Chiudi|Закрыть|关闭|閉じる
Minimizar|Minimize|Minimizar|Réduire|Minimieren|Riduci a icona|Свернуть|最小化|最小化
Maximizar|Maximize|Maximizar|Agrandir|Maximieren|Ingrandisci|Развернуть|最大化|最大化
Restaurar tamanho|Restore size|Restaurar tamaño|Restaurer la taille|Größe wiederherstellen|Ripristina dimensioni|Восстановить размер|还原大小|元のサイズに戻す
Fechar janela|Close window|Cerrar ventana|Fermer la fenêtre|Fenster schließen|Chiudi finestra|Закрыть окно|关闭窗口|ウィンドウを閉じる
Fechar todas as janelas|Close all windows|Cerrar todas las ventanas|Fermer toutes les fenêtres|Alle Fenster schließen|Chiudi tutte le finestre|Закрыть все окна|关闭所有窗口|すべてのウィンドウを閉じる
Nova janela|New window|Nueva ventana|Nouvelle fenêtre|Neues Fenster|Nuova finestra|Новое окно|新建窗口|新しいウィンドウ
Manter no Dock|Keep in Dock|Mantener en el Dock|Garder dans le Dock|Im Dock behalten|Mantieni nel Dock|Оставить в Dock|在 Dock 中保留|Dock に残す
Lixeira|Recycle Bin|Papelera de reciclaje|Corbeille|Papierkorb|Cestino|Корзина|回收站|ごみ箱
Esvaziar Lixeira…|Empty Recycle Bin…|Vaciar papelera…|Vider la corbeille…|Papierkorb leeren…|Svuota cestino…|Очистить корзину…|清空回收站…|ごみ箱を空にする…
Todos os ajustes…|All settings…|Todos los ajustes…|Tous les réglages…|Alle Einstellungen…|Tutte le impostazioni…|Все настройки…|所有设置…|すべての設定…
Tamanho|Size|Tamaño|Taille|Größe|Dimensione|Размер|大小|サイズ
Pequeno|Small|Pequeño|Petite|Klein|Piccola|Маленький|小|小
Médio|Medium|Mediano|Moyenne|Mittel|Media|Средний|中|中
Grande|Large|Grande|Grande|Groß|Grande|Большой|大|大
Zoom ao passar o mouse|Zoom on hover|Zoom al pasar el ratón|Zoom au survol|Zoom beim Darüberfahren|Zoom al passaggio del mouse|Увеличение при наведении|鼠标悬停时放大|マウスを重ねたときに拡大
Desligado|Off|Desactivado|Désactivé|Aus|Disattivato|Выключено|关闭|オフ
Suave|Subtle|Suave|Léger|Leicht|Leggero|Слабое|轻微|弱
Normal|Normal|Normal|Normal|Normal|Normale|Обычное|正常|標準
Forte|Strong|Fuerte|Fort|Stark|Forte|Сильное|强|強
Ocultar o Dock|Hide the Dock|Ocultar el Dock|Masquer le Dock|Dock ausblenden|Nascondi il Dock|Скрывать Dock|隐藏 Dock|Dock を隠す
Quando uma janela encostar|When a window touches it|Cuando una ventana lo toque|Quand une fenêtre le touche|Wenn ein Fenster es berührt|Quando una finestra lo tocca|Когда его касается окно|窗口触碰时|ウィンドウが重なったとき
Automático|Automatic|Automático|Automatique|Automatisch|Automatico|Автоматически|自动|自動
Sempre|Always|Siempre|Toujours|Immer|Sempre|Всегда|始终|常に
Nunca|Never|Nunca|Jamais|Nie|Mai|Никогда|从不|なし
Ícones em blocos arredondados|Icons on rounded tiles|Iconos en bloques redondeados|Icônes sur carrés arrondis|Symbole auf runden Kacheln|Icone in riquadri arrotondati|Значки на скруглённых плитках|圆角方块图标|角丸タイルのアイコン
Fundo de vidro desfocado|Blurred glass background|Fondo de cristal difuminado|Fond en verre flouté|Milchglas-Hintergrund|Sfondo in vetro sfocato|Фон из матового стекла|毛玻璃背景|すりガラスの背景
Prévias das janelas|Window previews|Vistas previas de ventanas|Aperçus des fenêtres|Fenstervorschau|Anteprime delle finestre|Просмотр окон|窗口预览|ウィンドウのプレビュー
Barra superior|Top bar|Barra superior|Barre supérieure|Obere Leiste|Barra superiore|Верхняя панель|顶部栏|トップバー
CPU e memória na barra superior|CPU and memory in the top bar|CPU y memoria en la barra superior|Processeur et mémoire dans la barre supérieure|CPU und Speicher in der oberen Leiste|CPU e memoria nella barra superiore|ЦП и память на верхней панели|在顶部栏显示 CPU 和内存|トップバーに CPU とメモリを表示
Esconder a barra do Windows|Hide the Windows taskbar|Ocultar la barra de Windows|Masquer la barre de Windows|Windows-Taskleiste ausblenden|Nascondi la barra di Windows|Скрыть панель задач Windows|隐藏 Windows 任务栏|Windows のタスクバーを隠す
Iniciar com o Windows|Start with Windows|Iniciar con Windows|Démarrer avec Windows|Mit Windows starten|Avvia con Windows|Запускать вместе с Windows|随 Windows 启动|Windows と同時に起動
Encerrar o MyDockGlass|Quit MyDockGlass|Salir de MyDockGlass|Quitter MyDockGlass|MyDockGlass beenden|Esci da MyDockGlass|Завершить MyDockGlass|退出 MyDockGlass|MyDockGlass を終了
Grade de apps|App grid|Cuadrícula de apps|Grille d’apps|App-Übersicht|Griglia delle app|Сетка приложений|应用网格|アプリ一覧
Buscar|Search|Buscar|Rechercher|Suchen|Cerca|Поиск|搜索|検索
Buscar apps|Search apps|Buscar apps|Rechercher des apps|Apps suchen|Cerca app|Поиск приложений|搜索应用|アプリを検索
Carregando apps…|Loading apps…|Cargando apps…|Chargement des apps…|Apps werden geladen…|Caricamento delle app…|Загрузка приложений…|正在加载应用…|アプリを読み込み中…
Nenhum app encontrado|No apps found|No se encontraron apps|Aucune app trouvée|Keine Apps gefunden|Nessuna app trovata|Приложения не найдены|未找到应用|アプリが見つかりません
Página {0}|Page {0}|Página {0}|Page {0}|Seite {0}|Pagina {0}|Страница {0}|第 {0} 页|{0} ページ
Pasta|Folder|Carpeta|Dossier|Ordner|Cartella|Папка|文件夹|フォルダー
Pasta {0}|Folder {0}|Carpeta {0}|Dossier {0}|Ordner {0}|Cartella {0}|Папка {0}|文件夹 {0}|フォルダー {0}
Nova pasta|New folder|Nueva carpeta|Nouveau dossier|Neuer Ordner|Nuova cartella|Новая папка|新建文件夹|新しいフォルダー
Nova pasta…|New folder…|Nueva carpeta…|Nouveau dossier…|Neuer Ordner…|Nuova cartella…|Новая папка…|新建文件夹…|新しいフォルダー…
Nome da pasta|Folder name|Nombre de la carpeta|Nom du dossier|Ordnername|Nome della cartella|Имя папки|文件夹名称|フォルダー名
Clique para renomear|Click to rename|Haz clic para cambiar el nombre|Cliquer pour renommer|Zum Umbenennen klicken|Fai clic per rinominare|Нажмите, чтобы переименовать|点击重命名|クリックして名前を変更
Adicionar ao Dock|Add to Dock|Añadir al Dock|Ajouter au Dock|Zum Dock hinzufügen|Aggiungi al Dock|Добавить в Dock|添加到 Dock|Dock に追加
Mover para a pasta|Move to folder|Mover a la carpeta|Déplacer vers le dossier|In Ordner verschieben|Sposta nella cartella|Переместить в папку|移动到文件夹|フォルダーに移動
Tirar da pasta|Remove from folder|Sacar de la carpeta|Retirer du dossier|Aus Ordner entfernen|Togli dalla cartella|Убрать из папки|移出文件夹|フォルダーから出す
Voltar a mostrar na grade de apps|Show in app grid again|Volver a mostrar en la cuadrícula|Réafficher dans la grille d’apps|Wieder in der App-Übersicht zeigen|Mostra di nuovo nella griglia|Снова показывать в сетке|重新显示在应用网格中|アプリ一覧に再表示
Ocultar da grade de apps|Hide from app grid|Ocultar de la cuadrícula|Masquer de la grille d’apps|Aus der App-Übersicht ausblenden|Nascondi dalla griglia|Скрыть из сетки|从应用网格中隐藏|アプリ一覧から隠す
Renomear|Rename|Cambiar nombre|Renommer|Umbenennen|Rinomina|Переименовать|重命名|名前を変更
Desfazer pasta|Ungroup folder|Deshacer carpeta|Dissocier le dossier|Ordner auflösen|Separa cartella|Расформировать папку|解散文件夹|フォルダーを解除
Área de trabalho|Desktop|Escritorio|Bureau|Desktop|Desktop|Рабочий стол|桌面|デスクトップ
Menu do sistema|System menu|Menú del sistema|Menu système|Systemmenü|Menu di sistema|Системное меню|系统菜单|システムメニュー
Menu do app ativo|Active app menu|Menú de la app activa|Menu de l’app active|Menü der aktiven App|Menu dell’app attiva|Меню активного приложения|当前应用菜单|使用中のアプリのメニュー
Calendário|Calendar|Calendario|Calendrier|Kalender|Calendario|Календарь|日历|カレンダー
Controles|Controls|Controles|Commandes|Steuerung|Controlli|Управление|控制中心|コントロール
Rede e Bluetooth|Network and Bluetooth|Red y Bluetooth|Réseau et Bluetooth|Netzwerk und Bluetooth|Rete e Bluetooth|Сеть и Bluetooth|网络和蓝牙|ネットワークと Bluetooth
Bateria|Battery|Batería|Batterie|Akku|Batteria|Батарея|电池|バッテリー
Mostrar ou esconder a barra do Windows|Show or hide the Windows taskbar|Mostrar u ocultar la barra de Windows|Afficher ou masquer la barre de Windows|Windows-Taskleiste ein- oder ausblenden|Mostra o nascondi la barra di Windows|Показать или скрыть панель задач Windows|显示或隐藏 Windows 任务栏|Windows のタスクバーを表示または非表示
Abrir o Gerenciador de Tarefas|Open Task Manager|Abrir el Administrador de tareas|Ouvrir le Gestionnaire des tâches|Task-Manager öffnen|Apri Gestione attività|Открыть диспетчер задач|打开任务管理器|タスク マネージャーを開く
Sobre este computador|About this PC|Acerca de este equipo|À propos de ce PC|Über diesen PC|Informazioni su questo PC|Об этом компьютере|关于此电脑|この PC について
Configurações do Windows…|Windows Settings…|Configuración de Windows…|Paramètres Windows…|Windows-Einstellungen…|Impostazioni di Windows…|Параметры Windows…|Windows 设置…|Windows の設定…
Ajustes do MyDockGlass…|MyDockGlass settings…|Ajustes de MyDockGlass…|Réglages de MyDockGlass…|MyDockGlass-Einstellungen…|Impostazioni di MyDockGlass…|Настройки MyDockGlass…|MyDockGlass 设置…|MyDockGlass の設定…
Gerenciador de Tarefas…|Task Manager…|Administrador de tareas…|Gestionnaire des tâches…|Task-Manager…|Gestione attività…|Диспетчер задач…|任务管理器…|タスク マネージャー…
Menu Iniciar do Windows|Windows Start menu|Menú Inicio de Windows|Menu Démarrer de Windows|Windows-Startmenü|Menu Start di Windows|Меню «Пуск» Windows|Windows 开始菜单|Windows のスタート メニュー
Repouso|Sleep|Suspender|Veille|Standby|Sospendi|Сон|睡眠|スリープ
Reiniciar|Restart|Reiniciar|Redémarrer|Neu starten|Riavvia|Рестарт|重启|再起動
Desligar|Shut down|Apagar|Arrêter|Ausschalten|Spegni|Выключить|关机|電源オフ
Reiniciar o computador?|Restart the computer?|¿Reiniciar el equipo?|Redémarrer l’ordinateur ?|Computer neu starten?|Riavviare il computer?|Перезагрузить компьютер?|要重启电脑吗？|コンピューターを再起動しますか？
Desligar o computador?|Shut down the computer?|¿Apagar el equipo?|Arrêter l’ordinateur ?|Computer ausschalten?|Spegnere il computer?|Выключить компьютер?|要关闭电脑吗？|コンピューターの電源を切りますか？
Os apps abertos serão fechados. Salve o que estiver fazendo.|Open apps will be closed. Save your work first.|Se cerrarán las apps abiertas. Guarda lo que estés haciendo.|Les apps ouvertes seront fermées. Enregistrez votre travail.|Offene Apps werden geschlossen. Speichern Sie Ihre Arbeit.|Le app aperte verranno chiuse. Salva il tuo lavoro.|Открытые приложения будут закрыты. Сохраните свою работу.|打开的应用将被关闭。请先保存您的工作。|開いているアプリは閉じられます。作業内容を保存してください。
Cancelar|Cancel|Cancelar|Annuler|Abbrechen|Annulla|Отмена|取消|キャンセル
Restaurar|Restore|Restaurar|Rétablir|Zurücksetzen|Ripristina|Сбросить|恢复|戻す
Próximo mês|Next month|Mes siguiente|Mois suivant|Nächster Monat|Mese successivo|Следующий месяц|下个月|翌月
Mês anterior|Previous month|Mes anterior|Mois précédent|Vorheriger Monat|Mese precedente|Предыдущий месяц|上个月|前月
Voltar para hoje|Back to today|Volver a hoy|Revenir à aujourd’hui|Zurück zu heute|Torna a oggi|Вернуться к сегодня|回到今天|今日に戻る
Notificações do Windows|Windows notifications|Notificaciones de Windows|Notifications Windows|Windows-Benachrichtigungen|Notifiche di Windows|Уведомления Windows|Windows 通知|Windows の通知
ddd d 'de' MMM|ddd, MMM d|ddd d MMM|ddd d MMM|ddd, d. MMM|ddd d MMM|ddd, d MMM|M月d日 ddd|M月d日(ddd)
dddd, d 'de' MMMM 'de' yyyy|dddd, MMMM d, yyyy|dddd, d 'de' MMMM 'de' yyyy|dddd d MMMM yyyy|dddd, d. MMMM yyyy|dddd d MMMM yyyy|dddd, d MMMM yyyy 'г.'|yyyy年M月d日 dddd|yyyy年M月d日 dddd
MMMM 'de' yyyy|MMMM yyyy|MMMM 'de' yyyy|MMMM yyyy|MMMM yyyy|MMMM yyyy|MMMM yyyy|yyyy年M月|yyyy年M月
Rede|Network|Red|Réseau|Netzwerk|Rete|Сеть|网络|ネットワーク
Som|Sound|Sonido|Son|Ton|Audio|Звук|声音|サウンド
Ligar ou desligar o som|Mute or unmute|Activar o silenciar el sonido|Activer ou couper le son|Ton ein- oder ausschalten|Attiva o disattiva l’audio|Включить или выключить звук|静音或取消静音|ミュートの切り替え
Sem som|Muted|Silenciado|Muet|Stumm|Muto|Без звука|静音|ミュート中
Brilho|Brightness|Brillo|Luminosité|Helligkeit|Luminosità|Яркость|亮度|明るさ
Ajustes da tela|Display settings|Ajustes de pantalla|Réglages de l’écran|Anzeigeeinstellungen|Impostazioni schermo|Параметры экрана|显示设置|ディスプレイの設定
Captura|Capture|Captura|Capture|Aufnahme|Cattura|Снимок|截图|撮影
Projetar|Project|Proyectar|Projeter|Projizieren|Proietta|Проекция|投影|映す
Bloquear|Lock|Bloquear|Verrouiller|Sperren|Blocca|Блок|锁定|ロック
Ajustes|Settings|Ajustes|Réglages|Optionen|Opzioni|Настройки|设置|設定
Mais opções do Windows|More Windows options|Más opciones de Windows|Plus d’options Windows|Weitere Windows-Optionen|Altre opzioni di Windows|Другие параметры Windows|更多 Windows 选项|Windows のその他のオプション
Mais opções de {0}|More options for {0}|Más opciones de {0}|Plus d’options pour {0}|Weitere Optionen für {0}|Altre opzioni per {0}|Другие параметры: {0}|{0} 的更多选项|{0} のその他のオプション
Sem conexão|Offline|Sin conexión|Hors ligne|Offline|Offline|Нет сети|未连接|未接続
Ligado|On|Activado|Activé|Ein|Attivato|Включено|已开启|オン
Ligando…|Turning on…|Activando…|Activation…|Einschalten…|Attivazione…|Включение…|正在开启…|オンにしています…
Desligando…|Turning off…|Desactivando…|Désactivation…|Ausschalten…|Disattivazione…|Выключение…|正在关闭…|オフにしています…
{0} conectados|{0} connected|{0} conectados|{0} connectés|{0} verbunden|{0} connessi|Подключено: {0}|已连接 {0} 个|{0} 台接続中
Ajustes do MyDockGlass|MyDockGlass Settings|Ajustes de MyDockGlass|Réglages de MyDockGlass|MyDockGlass-Einstellungen|Impostazioni di MyDockGlass|Настройки MyDockGlass|MyDockGlass 设置|MyDockGlass の設定
Dock|Dock|Dock|Dock|Dock|Dock|Dock|Dock|Dock
Apps no Dock|Apps in Dock|Apps en el Dock|Apps du Dock|Apps im Dock|App nel Dock|Приложения в Dock|Dock 中的应用|Dock のアプリ
Aparência|Appearance|Apariencia|Apparence|Darstellung|Aspetto|Внешний вид|外观|外観
Barras|Bars|Barras|Barres|Leisten|Barre|Панели|任务栏|バー
Geral|General|General|Général|Allgemein|Generali|Общие|通用|一般
Tamanho dos ícones|Icon size|Tamaño de los iconos|Taille des icônes|Symbolgröße|Dimensione delle icone|Размер значков|图标大小|アイコンのサイズ
Comportamento|Behavior|Comportamiento|Comportement|Verhalten|Comportamento|Поведение|行为|動作
Mostra a janela ao vivo quando o mouse para em um app aberto.|Shows the live window when the mouse rests on an open app.|Muestra la ventana en vivo al detener el ratón sobre una app abierta.|Affiche la fenêtre en direct quand la souris s’arrête sur une app ouverte.|Zeigt das Fenster live, wenn die Maus auf einer offenen App ruht.|Mostra la finestra dal vivo quando il mouse si ferma su un’app aperta.|Показывает содержимое окна, когда мышь задерживается на открытом приложении.|鼠标停在已打开的应用上时显示实时窗口。|開いているアプリにマウスを合わせると、ウィンドウをライブ表示します。
No automático, o Dock se esconde quando uma janela encosta nele. Leve o mouse até a borda de baixo da tela para chamá-lo.|In automatic mode, the Dock hides when a window touches it. Move the mouse to the bottom edge of the screen to bring it back.|En automático, el Dock se oculta cuando una ventana lo toca. Lleva el ratón al borde inferior de la pantalla para mostrarlo.|En mode automatique, le Dock se masque quand une fenêtre le touche. Amenez la souris en bas de l’écran pour le faire réapparaître.|Im Automatikmodus wird das Dock ausgeblendet, wenn ein Fenster es berührt. Bewegen Sie die Maus an den unteren Bildschirmrand, um es einzublenden.|In automatico, il Dock si nasconde quando una finestra lo tocca. Porta il mouse sul bordo inferiore dello schermo per richiamarlo.|В автоматическом режиме Dock скрывается, когда его касается окно. Чтобы вернуть его, подведите мышь к нижнему краю экрана.|在自动模式下，窗口触碰 Dock 时它会隐藏。将鼠标移到屏幕底部边缘即可重新显示。|自動では、ウィンドウが重なると Dock が隠れます。画面の下端にマウスを移動すると表示されます。
Mover {0} para a esquerda|Move {0} left|Mover {0} a la izquierda|Déplacer {0} vers la gauche|{0} nach links verschieben|Sposta {0} a sinistra|Переместить {0} влево|将 {0} 左移|{0} を左に移動
Mover {0} para a direita|Move {0} right|Mover {0} a la derecha|Déplacer {0} vers la droite|{0} nach rechts verschieben|Sposta {0} a destra|Переместить {0} вправо|将 {0} 右移|{0} を右に移動
Remover {0} do Dock|Remove {0} from Dock|Quitar {0} del Dock|Retirer {0} du Dock|{0} aus dem Dock entfernen|Rimuovi {0} dal Dock|Убрать {0} из Dock|从 Dock 中移除 {0}|{0} を Dock から削除
Nenhum app fixado|No pinned apps|No hay apps fijadas|Aucune app épinglée|Keine angehefteten Apps|Nessuna app fissata|Нет закреплённых приложений|没有固定的应用|固定されたアプリはありません
Para adicionar, abra a grade de apps, clique com o botão direito em um app e escolha “Adicionar ao Dock”. Também dá para arrastar um programa ou uma pasta até o Dock.|To add one, open the app grid, right-click an app and choose “Add to Dock”. You can also drag a program or folder onto the Dock.|Para añadir una, abre la cuadrícula de apps, haz clic derecho en una app y elige «Añadir al Dock». También puedes arrastrar un programa o una carpeta al Dock.|Pour en ajouter une, ouvrez la grille d’apps, faites un clic droit sur une app et choisissez « Ajouter au Dock ». Vous pouvez aussi glisser un programme ou un dossier sur le Dock.|Zum Hinzufügen öffnen Sie die App-Übersicht, klicken mit der rechten Maustaste auf eine App und wählen „Zum Dock hinzufügen“. Sie können auch ein Programm oder einen Ordner auf das Dock ziehen.|Per aggiungerne una, apri la griglia delle app, fai clic destro su un’app e scegli “Aggiungi al Dock”. Puoi anche trascinare un programma o una cartella sul Dock.|Чтобы добавить приложение, откройте сетку приложений, щёлкните его правой кнопкой мыши и выберите «Добавить в Dock». Можно также перетащить программу или папку на Dock.|要添加应用，请打开应用网格，右键点击应用并选择“添加到 Dock”。也可以将程序或文件夹拖到 Dock 上。|追加するには、アプリ一覧を開き、アプリを右クリックして「Dock に追加」を選びます。プログラムやフォルダーを Dock にドラッグすることもできます。
Deixa todos os ícones com o mesmo formato.|Gives every icon the same shape.|Da la misma forma a todos los iconos.|Donne la même forme à toutes les icônes.|Gibt allen Symbolen dieselbe Form.|Dà a tutte le icone la stessa forma.|Придаёт всем значкам одинаковую форму.|让所有图标形状一致。|すべてのアイコンを同じ形にします。
Ferramentas do sistema na grade de apps|System tools in the app grid|Herramientas del sistema en la cuadrícula|Outils système dans la grille d’apps|Systemtools in der App-Übersicht|Strumenti di sistema nella griglia|Системные инструменты в сетке|在应用网格中显示系统工具|アプリ一覧にシステムツールを表示
Mostra também utilitários internos do Windows e apps que você ocultou. A busca sempre encontra todos.|Also shows built-in Windows utilities and apps you have hidden. Search always finds everything.|Muestra también utilidades internas de Windows y apps que has ocultado. La búsqueda siempre las encuentra todas.|Affiche aussi les utilitaires internes de Windows et les apps que vous avez masquées. La recherche les trouve toujours toutes.|Zeigt auch interne Windows-Programme und Apps, die Sie ausgeblendet haben. Die Suche findet immer alle.|Mostra anche le utilità interne di Windows e le app che hai nascosto. La ricerca le trova sempre tutte.|Показывает также служебные программы Windows и скрытые вами приложения. Поиск всегда находит всё.|同时显示 Windows 内置工具和您隐藏的应用。搜索始终能找到全部应用。|Windows の内部ツールと、隠したアプリも表示します。検索では常にすべて見つかります。
Fundo de vidro|Glass background|Fondo de cristal|Fond en verre|Glashintergrund|Sfondo in vetro|Стеклянный фон|玻璃背景|ガラスの背景
Usa as cores do papel de parede, desfocadas. Desligado, o fundo fica cinza.|Uses blurred colors from your wallpaper. When off, the background is gray.|Usa los colores del fondo de pantalla, difuminados. Desactivado, el fondo es gris.|Utilise les couleurs floutées du fond d’écran. Désactivé, le fond est gris.|Verwendet die weichgezeichneten Farben des Hintergrundbilds. Ausgeschaltet ist der Hintergrund grau.|Usa i colori sfocati dello sfondo del desktop. Se disattivato, lo sfondo è grigio.|Использует размытые цвета обоев. Если выключено, фон серый.|使用壁纸的模糊颜色。关闭后背景为灰色。|壁紙の色をぼかして使います。オフにすると背景はグレーになります。
Mostrar a barra superior|Show the top bar|Mostrar la barra superior|Afficher la barre supérieure|Obere Leiste anzeigen|Mostra la barra superiore|Показывать верхнюю панель|显示顶部栏|トップバーを表示
Uso de CPU e memória|CPU and memory usage|Uso de CPU y memoria|Utilisation du processeur et de la mémoire|CPU- und Speicherauslastung|Uso di CPU e memoria|Загрузка ЦП и памяти|CPU 和内存使用情况|CPU とメモリの使用量
Barra de tarefas do Windows|Windows taskbar|Barra de tareas de Windows|Barre des tâches de Windows|Windows-Taskleiste|Barra delle applicazioni di Windows|Панель задач Windows|Windows 任务栏|Windows のタスクバー
Ela volta quando você desliga esta opção ou encerra o MyDockGlass.|It comes back when you turn this off or quit MyDockGlass.|Vuelve cuando desactivas esta opción o sales de MyDockGlass.|Elle revient quand vous désactivez cette option ou quittez MyDockGlass.|Sie erscheint wieder, wenn Sie diese Option ausschalten oder MyDockGlass beenden.|Torna quando disattivi questa opzione o esci da MyDockGlass.|Она вернётся, когда вы отключите этот параметр или завершите MyDockGlass.|关闭此选项或退出 MyDockGlass 后，任务栏会恢复。|この設定をオフにするか MyDockGlass を終了すると元に戻ります。
Idioma|Language|Idioma|Langue|Sprache|Lingua|Язык|语言|言語
Automático (idioma do Windows)|Automatic (Windows language)|Automático (idioma de Windows)|Automatique (langue de Windows)|Automatisch (Windows-Sprache)|Automatico (lingua di Windows)|Автоматически (язык Windows)|自动（Windows 语言）|自動（Windows の言語）
Abrir com o Windows no lugar da barra|Start with Windows and replace the taskbar|Iniciar con Windows en lugar de la barra|Démarrer avec Windows à la place de la barre|Mit Windows starten und Taskleiste ersetzen|Avvia con Windows al posto della barra|Запускать с Windows вместо панели задач|随 Windows 启动并替代任务栏|Windows と同時に起動してタスクバーを置き換える
Ao ligar o computador, o MyDockGlass já aparece e a barra convencional fica escondida.|When you turn on the computer, MyDockGlass appears and the regular taskbar stays hidden.|Al encender el equipo, aparece MyDockGlass y la barra convencional queda oculta.|À l’allumage de l’ordinateur, MyDockGlass apparaît et la barre habituelle reste masquée.|Beim Einschalten des Computers erscheint MyDockGlass und die normale Taskleiste bleibt ausgeblendet.|All’accensione del computer appare MyDockGlass e la barra tradizionale resta nascosta.|При включении компьютера появляется MyDockGlass, а обычная панель задач остаётся скрытой.|开机后直接显示 MyDockGlass，原任务栏保持隐藏。|コンピューターの電源を入れると MyDockGlass が表示され、通常のタスクバーは隠れたままになります。
Só abre o MyDockGlass, sem mexer na barra convencional.|Only opens MyDockGlass and leaves the regular taskbar alone.|Solo abre MyDockGlass, sin tocar la barra convencional.|Ouvre seulement MyDockGlass, sans toucher à la barre habituelle.|Öffnet nur MyDockGlass und lässt die normale Taskleiste unverändert.|Apre solo MyDockGlass, senza toccare la barra tradizionale.|Только открывает MyDockGlass, не меняя обычную панель задач.|仅打开 MyDockGlass，不更改原任务栏。|MyDockGlass を開くだけで、通常のタスクバーは変更しません。
Restaurar ajustes de fábrica|Restore default settings|Restaurar ajustes predeterminados|Rétablir les réglages par défaut|Standardeinstellungen wiederherstellen|Ripristina impostazioni predefinite|Сбросить настройки|恢复默认设置|既定の設定に戻す
Mantém o idioma, os apps fixados e as pastas da grade de apps.|Keeps the language, pinned apps and app grid folders.|Conserva el idioma, las apps fijadas y las carpetas de la cuadrícula.|Conserve la langue, les apps épinglées et les dossiers de la grille.|Sprache, angeheftete Apps und Ordner der App-Übersicht bleiben erhalten.|Mantiene la lingua, le app fissate e le cartelle della griglia.|Язык, закреплённые приложения и папки сетки сохраняются.|保留语言、固定的应用和应用网格文件夹。|言語、固定したアプリ、アプリ一覧のフォルダーはそのまま残ります。
Restaurar…|Restore…|Restaurar…|Rétablir…|Zurücksetzen…|Ripristina…|Сбросить…|恢复…|戻す…
Voltar todos os ajustes ao padrão? Os apps fixados continuam no Dock.|Reset all settings to their defaults? Pinned apps stay in the Dock.|¿Restablecer todos los ajustes? Las apps fijadas seguirán en el Dock.|Rétablir tous les réglages par défaut ? Les apps épinglées restent dans le Dock.|Alle Einstellungen zurücksetzen? Angeheftete Apps bleiben im Dock.|Ripristinare tutte le impostazioni? Le app fissate restano nel Dock.|Сбросить все настройки? Закреплённые приложения останутся в Dock.|将所有设置恢复为默认值？固定的应用会保留在 Dock 中。|すべての設定を既定に戻しますか？固定したアプリは Dock に残ります。
Encerrar|Quit|Salir|Quitter|Beenden|Esci|Завершить|退出|終了
Fecha o Dock e devolve a barra do Windows.|Closes the Dock and brings back the Windows taskbar.|Cierra el Dock y devuelve la barra de Windows.|Ferme le Dock et rétablit la barre de Windows.|Schließt das Dock und stellt die Windows-Taskleiste wieder her.|Chiude il Dock e ripristina la barra di Windows.|Закрывает Dock и возвращает панель задач Windows.|关闭 Dock 并恢复 Windows 任务栏。|Dock を閉じて Windows のタスクバーを元に戻します。
Versão {0}|Version {0}|Versión {0}|Version {0}|Version {0}|Versione {0}|Версия {0}|版本 {0}|バージョン {0}
";
    }
}
