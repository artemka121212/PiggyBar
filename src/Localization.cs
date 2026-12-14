using System;
using System.Collections.Generic;
using System.Drawing;

namespace PiggyBar
{
    public sealed class LangPack
    {
        public string Code;
        public string ShortBadge;
        public string NativeName;
        public string[] DaysOfWeek; // Sun..Sat (7)

        // Header & Moods
        public string MoodChill;
        public string MoodTrot;
        public string MoodSprint;
        public string MoodTurbo;
        public string MoodHappy;
        public string BtnXmas;
        public string BtnPetFmt; // e.g. "Pet ({0})"

        // Section headers
        public string SecStyle;
        public string SecTheme;
        public string SecPets;
        public string SecModules;
        public string SecLang;

        // Telemetry & Footer
        public string TopRamLabel;
        public string TopRamSampling;
        public string PeriphEmpty;
        public string VpnDirect;
        public string BtnTaskMgr;
        public string BtnAutoOn;
        public string BtnAutoOff;
        public string BtnQuit;

        // Module chips
        public string ModPet;
        public string ModDevices;
        public string ModTray;

        // Context Menu
        public string MenuOpenStudio;
        public string MenuOpenWorkshop;
        public string MenuPetCompanion;
        public string MenuRefreshDevices;
        public string MenuNewYear;
        public string MenuLanguage;
        public string MenuStyle;
        public string MenuTheme;
        public string MenuPetCrew;
        public string MenuUnifiedTray;
        public string MenuQuickSettings;
        public string MenuHiddenTray;
        public string MenuTaskMgr;
        public string MenuQuit;

        // Style names (10) & Color theme names (8)
        public string[] StyleShort;
        public string[] StyleMenu;
        public string[] ThemeNames;

        // Pet names (12)
        public string[] PetShort;
        public string[] PetMenu;

        // Quips
        public string[] PetQuips;
        public string QuipHappyPig;
        public string QuipHappyCat;
        public string QuipHappyDog;
        public string QuipHappyFriend;
        public string QuipTurboFmt;
        public string QuipRamFmt;
        public string QuipSprint;
        public string QuipNewYear;
        public string QuipVpnFmt;
        public string QuipTrot;
        public string QuipChill;
    }

    public static class Localization
    {
        public static readonly LangPack[] All;
        private static readonly Dictionary<string, LangPack> ByCode;

        static Localization()
        {
            All = new LangPack[]
            {
                // 1. English (Default)
                new LangPack
                {
                    Code = "en", ShortBadge = "EN", NativeName = "English",
                    DaysOfWeek = new string[] { "SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT" },
                    MoodChill = "CHILLING", MoodTrot = "TROTTING", MoodSprint = "SPRINTING", MoodTurbo = "TURBO!", MoodHappy = "SO HAPPY!",
                    BtnXmas = "Xmas", BtnPetFmt = "Pet ({0})",
                    SecStyle = "STYLE", SecTheme = "COLOR SCHEME", SecPets = "PET CREW (PIGS / CATS / DOGS / FRIENDS)", SecModules = "TASKBAR MODULES", SecLang = "LANGUAGE",
                    TopRamLabel = "Top RAM: ", TopRamSampling = "Top RAM: sampling...",
                    PeriphEmpty = "PERIPHERALS: no devices detected (click to refresh)", VpnDirect = "Direct",
                    BtnTaskMgr = "Task Mgr", BtnAutoOn = "Auto: ON", BtnAutoOff = "Auto: OFF", BtnQuit = "Quit",
                    ModPet = "Pet", ModDevices = "Devices", ModTray = "Tray",
                    MenuOpenStudio = "Open PiggyBar Studio", MenuOpenWorkshop = "Taskbar Constructor (Workshop)", MenuPetCompanion = "Pet Companion!", MenuRefreshDevices = "Refresh Peripherals",
                    MenuNewYear = "New Year Mode (Tree & Snow)", MenuLanguage = "Language", MenuStyle = "Style", MenuTheme = "Color Scheme", MenuPetCrew = "Pet Crew",
                    MenuUnifiedTray = "Unified Right Tray", MenuQuickSettings = "Quick Settings (Win+A)", MenuHiddenTray = "Hidden Tray Icons",
                    MenuTaskMgr = "Task Manager", MenuQuit = "Quit PiggyBar",
                    StyleShort = new string[] { "Wave", "LED", "Bars", "Digits", "Pixel", "Gauge", "Matrix", "Rings", "Dual", "Pulse", "Speedo" },
                    StyleMenu = new string[] { "Wave (Sparkline)", "LED (Equalizer)", "Bars (Capsules)", "Digits (Numbers)", "Pixel (Arcade)", "Gauge (Arc)", "Matrix (Spectrum)", "Rings (Donut)", "Dual (Wave + %)", "Pulse (Heartbeat)", "Speedometer (Needle!)" },
                    ThemeNames = new string[] { "Classic", "Cyber", "Matrix", "Nord", "Sunset", "Sakura", "Winter", "Mono" },
                    PetShort = new string[] { "Pinky", "Boar", "Cyber", "Goldie", "Family", "Ginger", "Tuxedo", "Corgi", "Husky", "Fox", "Bunny", "Duck" },
                    PetMenu = new string[] { "Pinky (Classic Pig)", "Boar (Wild Pig)", "Cyber (Neon Pig)", "Goldie (Piggy Bank)", "Family (Mama + Piglet)", "Ginger (Tabby Cat)", "Tuxedo (B&W Cat)", "Corgi (Fluffy Dog)", "Husky (Snow Dog)", "Fox (Red Fox)", "Bunny (Snow Rabbit)", "Duck (Duckling)" },
                    PetQuips = new string[]
                    {
                        "Peak cozy vibes! Absolute cinema, 10/10 pats!",
                        "No thoughts, just vibes and infinite headpats!",
                        "Much pet, very cozy, wow! +100 FPS unlocked!",
                        "Certified Good Boi moment! Chef's kiss!",
                        "Bro really nailed the headpat meta! Again!",
                        "Main character energy! Touch grass? Nah, pat pet!",
                        "This is fine... actually, this is AWESOME!"
                    },
                    QuipHappyPig = "Oink-oink! Thanks for the pats!", QuipHappyCat = "Purrrr... *kneads the taskbar* meow!", QuipHappyDog = "Woof! *happy tail wags*", QuipHappyFriend = "Yip-hop-quack! Best pats ever!",
                    QuipTurboFmt = "FULL SPRINT! CPU {0:0}% / GPU {1:0}%!", QuipRamFmt = "RAM is super chunky ({0:0.0} GB)!", QuipSprint = "Working hard, paws flying!",
                    QuipNewYear = "Happy New Year! Cozy snow & tree!", QuipVpnFmt = "VPN shield up ({0}) — safe!", QuipTrot = "Cruising nicely on the taskbar!", QuipChill = "Everything chill & cozy... zZ"
                },
                // 2. Russian
                new LangPack
                {
                    Code = "ru", ShortBadge = "RU", NativeName = "Русский",
                    DaysOfWeek = new string[] { "ВС", "ПН", "ВТ", "СР", "ЧТ", "ПТ", "СБ" },
                    MoodChill = "ОТДЫХАЕТ", MoodTrot = "БЕЖИТ", MoodSprint = "СПРИНТ", MoodTurbo = "ТУРБО!", MoodHappy = "СЧАСТЛИВ!",
                    BtnXmas = "Ёлка", BtnPetFmt = "Гладить ({0})",
                    SecStyle = "СТИЛЬ ГРАФИКОВ", SecTheme = "ЦВЕТОВАЯ ГАММА", SecPets = "ПИТОМЦЫ (СВИНКИ / КОТИКИ / СОБАЧКИ / ДРУЗЬЯ)", SecModules = "МОДУЛИ ПАНЕЛИ", SecLang = "ЯЗЫК / LANGUAGE",
                    TopRamLabel = "Топ RAM: ", TopRamSampling = "Топ RAM: замер...",
                    PeriphEmpty = "ПЕРИФЕРИЯ: нет устройств (клик — обновить)", VpnDirect = "Прямой",
                    BtnTaskMgr = "Диспетчер", BtnAutoOn = "Авто: ВКЛ", BtnAutoOff = "Авто: ВЫКЛ", BtnQuit = "Выход",
                    ModPet = "Питомец", ModDevices = "Девайсы", ModTray = "Трей",
                    MenuOpenStudio = "Открыть PiggyBar Studio", MenuOpenWorkshop = "Конструктор панели (Workshop)", MenuPetCompanion = "Погладить питомца!", MenuRefreshDevices = "Обновить периферию",
                    MenuNewYear = "Новогодний режим (Ёлка и снег)", MenuLanguage = "Язык (Language)", MenuStyle = "Стиль", MenuTheme = "Цветовая гамма", MenuPetCrew = "Питомцы",
                    MenuUnifiedTray = "Единый правый трей", MenuQuickSettings = "Быстрые настройки (Win+A)", MenuHiddenTray = "Скрытые значки трея",
                    MenuTaskMgr = "Диспетчер задач", MenuQuit = "Выйти из PiggyBar",
                    StyleShort = new string[] { "Волна", "LED", "Полосы", "Цифры", "Пиксель", "Дуга", "Спектр", "Кольцо", "Дуэт", "Пульс", "Спидом." },
                    StyleMenu = new string[] { "Волна (График)", "LED (Эквалайзер)", "Полосы (Капсулы)", "Цифры (Проценты)", "Пиксель (Аркада)", "Дуга (Полукруг)", "Спектр (Матрица)", "Кольцо (Радар)", "Дуэт (График + %)", "Пульс (ЭКГ)", "Спидометр (Стрелка!)" },
                    ThemeNames = new string[] { "Классик", "Кибер", "Матрица", "Норд", "Закат", "Сакура", "Зима", "Моно" },
                    PetShort = new string[] { "Пинки", "Кабан", "Кибер", "Голди", "Семья", "Рыжик", "Смоки", "Корги", "Хаски", "Лиса", "Зайка", "Утёнок" },
                    PetMenu = new string[] { "Пинки (Классик)", "Кабан (Дикий)", "Кибер (Неон)", "Голди (Копилка)", "Семья (Мама + малыш)", "Рыжик (Кот)", "Смоки (Ч/Б кот)", "Корги (Собачка)", "Хаски (Снежный пёс)", "Лиса (Рыжая)", "Зайка (Снежный)", "Утёнок (Жёлтый)" },
                    PetQuips = new string[]
                    {
                        "Кайф! Чайку бы с печеньками и чисто на чилле!",
                        "Ну ты тигр, ну ты даёшь! Погладь ещё!",
                        "Наташ, вставай, мы там всё уронили... шучу, всё ок!",
                        "Одобряю, по-царски! Плюс сто к карме и FPS!",
                        "Чисто на расслабоне, без суеты! Мур-мур!",
                        "Ля какая красота! Это мы уважаем!",
                        "Тяжело в учении — легко в катке! Спасибо!",
                        "Пять минут — полёт нормальный! Чеши за ушком!"
                    },
                    QuipHappyPig = "Хрю-хрю! Спасибо за поглаживание!", QuipHappyCat = "Муррр... *топчет лапками панель*", QuipHappyDog = "Гав! *радостно виляет хвостом*", QuipHappyFriend = "Уиии! Как приятно, ещё!",
                    QuipTurboFmt = "ТУРБО! CPU {0:0}% / GPU {1:0}%!", QuipRamFmt = "ОЗУ плотненько забита ({0:0.0} ГБ)!", QuipSprint = "Работаем вовсю, лапки мелькают!",
                    QuipNewYear = "С Новым годом! Уютный снежок и ёлочка!", QuipVpnFmt = "VPN активен ({0}) — под защитой!", QuipTrot = "Отлично бежим по панели задач!", QuipChill = "Всё спокойно и уютно... zZ"
                },
                // 3. Chinese (Simplified)
                new LangPack
                {
                    Code = "zh", ShortBadge = "ZH", NativeName = "中文 (简体)",
                    DaysOfWeek = new string[] { "周日", "周一", "周二", "周三", "周四", "周五", "周六" },
                    MoodChill = "悠闲中", MoodTrot = "小跑中", MoodSprint = "冲刺中", MoodTurbo = "全速!", MoodHappy = "超开心!",
                    BtnXmas = "新年", BtnPetFmt = "摸摸 ({0})",
                    SecStyle = "图表样式", SecTheme = "配色方案", SecPets = "宠物伙伴 (小猪 / 猫咪 / 狗狗 / 朋友)", SecModules = "任务栏模块", SecLang = "语言 / LANGUAGE",
                    TopRamLabel = "内存占用: ", TopRamSampling = "内存占用: 采样中...",
                    PeriphEmpty = "外设电量: 未检测到设备 (点击刷新)", VpnDirect = "直连",
                    BtnTaskMgr = "任务管理器", BtnAutoOn = "自启: 开", BtnAutoOff = "自启: 关", BtnQuit = "退出",
                    ModPet = "宠物", ModDevices = "外设", ModTray = "托盘",
                    MenuOpenStudio = "打开 PiggyBar 工作室", MenuOpenWorkshop = "任务栏可视化设计器", MenuPetCompanion = "摸摸宠物!", MenuRefreshDevices = "刷新外设电量",
                    MenuNewYear = "新年模式 (圣诞树与飘雪)", MenuLanguage = "语言 (Language)", MenuStyle = "样式", MenuTheme = "配色方案", MenuPetCrew = "宠物选择",
                    MenuUnifiedTray = "统一右侧托盘", MenuQuickSettings = "快速设置 (Win+A)", MenuHiddenTray = "隐藏托盘图标",
                    MenuTaskMgr = "任务管理器", MenuQuit = "退出 PiggyBar",
                    StyleShort = new string[] { "波形", "LED", "进度", "数字", "像素", "弧表", "矩阵", "圆环", "双显", "脉冲", "速度表" },
                    StyleMenu = new string[] { "波形 (曲线)", "LED (均衡器)", "进度条 (胶囊)", "数字 (百分比)", "像素 (街机)", "弧表 (半圆)", "矩阵 (频谱)", "圆环 (环形)", "双显 (曲线+%)", "脉冲 (心电)", "速度表 (指针!)" },
                    ThemeNames = new string[] { "经典", "赛博", "黑客", "北欧", "日落", "樱花", "冬雪", "极简" },
                    PetShort = new string[] { "粉猪", "野猪", "赛博", "金猪", "猪家", "橘猫", "奶牛", "柯基", "哈士奇", "狐狸", "白兔", "小鸭" },
                    PetMenu = new string[] { "粉猪 (经典)", "野猪 (野性)", "赛博 (霓虹)", "金猪 (存钱罐)", "猪家 (猪妈妈+小猪)", "橘猫 (猫咪)", "奶牛猫 (黑白猫)", "柯基 (短腿狗)", "哈士奇 (雪橇犬)", "狐狸 (红狐)", "白兔 (雪兔)", "小鸭 (黄鸭)" },
                    PetQuips = new string[]
                    {
                        "摸鱼真香！贴贴，今天不加班啦！",
                        "绝绝子！这波撸毛直接拉满，666！",
                        "躺平真舒服~ 再来一杯奶茶就完美了！",
                        "太治愈啦！好耶，FPS 直接起飞！",
                        "尊嘟假嘟？手感这么好，再摸一下嘛！",
                        "打工人快乐源泉！摸摸头，烦恼全退散！"
                    },
                    QuipHappyPig = "哼哼! 谢谢主人摸头!", QuipHappyCat = "呼噜呼噜... 喵~ 好舒服!", QuipHappyDog = "汪汪! 开心地摇尾巴!", QuipHappyFriend = "好开心! 再摸摸我呀!",
                    QuipTurboFmt = "火力全开! CPU {0:0}% / GPU {1:0}%!", QuipRamFmt = "内存快满啦 ({0:0.0} GB)!", QuipSprint = "努力奔跑中，冲呀!",
                    QuipNewYear = "新年快乐! 雪花和圣诞树真美!", QuipVpnFmt = "VPN 已保护 ({0})!", QuipTrot = "在任务栏愉快散步中!", QuipChill = "一切平静又舒适... zZ"
                },
                // 4. Belarusian
                new LangPack
                {
                    Code = "be", ShortBadge = "BE", NativeName = "Беларуская",
                    DaysOfWeek = new string[] { "НД", "ПН", "АТ", "СР", "ЧЦ", "ПТ", "СБ" },
                    MoodChill = "АДПАЧЫВАЕ", MoodTrot = "БЯЖЫЦЬ", MoodSprint = "СПРЫНТ", MoodTurbo = "ТУРБА!", MoodHappy = "ШЧАСЛІВЫ!",
                    BtnXmas = "Ялінка", BtnPetFmt = "Пагладзіць ({0})",
                    SecStyle = "СТЫЛЬ ГРАФІКАЎ", SecTheme = "КОЛЕРАВАЯ ГАМА", SecPets = "ГАДАВАНЦЫ (СВІНКІ / КАЦІКІ / САБАЧКІ / СЯБРЫ)", SecModules = "МОДУЛІ ПАНЭЛІ", SecLang = "МОВА / LANGUAGE",
                    TopRamLabel = "Топ RAM: ", TopRamSampling = "Топ RAM: замер...",
                    PeriphEmpty = "ПЕРЫФЕРЫЯ: няма прылад (клік — абнавіць)", VpnDirect = "Прамы",
                    BtnTaskMgr = "Дыспетчар", BtnAutoOn = "Аўта: УКЛ", BtnAutoOff = "Аўта: ВЫКЛ", BtnQuit = "Выхад",
                    ModPet = "Звярок", ModDevices = "Прылады", ModTray = "Трэй",
                    MenuOpenStudio = "Адкрыць PiggyBar Studio", MenuOpenWorkshop = "Канструктар панэлі (Workshop)", MenuPetCompanion = "Пагладзіць гадаванца!", MenuRefreshDevices = "Абнавіць перыферыю",
                    MenuNewYear = "Навагодні рэжым (Ялінка і снег)", MenuLanguage = "Мова (Language)", MenuStyle = "Стыль", MenuTheme = "Колеравая гама", MenuPetCrew = "Гадаванцы",
                    MenuUnifiedTray = "Адзіны правы трэй", MenuQuickSettings = "Хуткія налады (Win+A)", MenuHiddenTray = "Схаваныя значкі трэя",
                    MenuTaskMgr = "Дыспетчар задач", MenuQuit = "Выйсці з PiggyBar",
                    StyleShort = new string[] { "Хваля", "LED", "Палосы", "Лічбы", "Піксель", "Дуга", "Спектр", "Кольца", "Дуэт", "Пульс", "Спідом." },
                    StyleMenu = new string[] { "Хваля (Графік)", "LED (Эквалайзер)", "Палосы (Капсулы)", "Лічбы (Працэнты)", "Піксель (Аркада)", "Дуга (Паўкруг)", "Спектр (Матрыца)", "Кольца (Радар)", "Дуэт (Графік + %)", "Пульс (ЭКГ)", "Спідометр (Стрэлка!)" },
                    ThemeNames = new string[] { "Класіка", "Кібер", "Матрыца", "Норд", "Захад", "Сакура", "Зіма", "Мона" },
                    PetShort = new string[] { "Пінкі", "Дзік", "Кібер", "Голдзі", "Сям'я", "Рудзік", "Смокі", "Коргі", "Хаскі", "Ліса", "Зайка", "Качаня" },
                    PetMenu = new string[] { "Пінкі (Класіка)", "Дзік (Лясны)", "Кібер (Неон)", "Голдзі (Скарбонка)", "Сям'я (Мама + парася)", "Рудзік (Кот)", "Смокі (Ч/Б кот)", "Коргі (Сабачка)", "Хаскі (Снежны пёс)", "Ліса (Рудая)", "Зайка (Снежны)", "Качаня (Жоўтае)" },
                    PetQuips = new string[]
                    {
                        "Ой, файна як! А дранікі са смятанай будуць?",
                        "Вось гэта па-нашаму! Бульбачка і ўтульнасць!",
                        "Дзякуй, сябра! Аж вушкі заварушыліся, шыкоўна!",
                        "Памяркоўна і з душой! Пагладзь яшчэ разок!",
                        "Цудоўна! Сёння ніякіх багаў, толькі свята!",
                        "Ну проста космас! Лепш толькі цёплыя бліны!",
                        "Абы ціха і без лагаў — вось гэта шчасце!"
                    },
                    QuipHappyPig = "Хру-хру! Дзякуй за ласку!", QuipHappyCat = "Муррр... *лапкамі па панэлі*", QuipHappyDog = "Гаў! *радасна махае хвосцікам*", QuipHappyFriend = "Як прыемна, пагладзь яшчэ!",
                    QuipTurboFmt = "ТУРБА! CPU {0:0}% / GPU {1:0}%!", QuipRamFmt = "АЗП шчыльна занята ({0:0.0} ГБ)!", QuipSprint = "Працуем напоўніцу!",
                    QuipNewYear = "З Новым годам! Снег і ялінка!", QuipVpnFmt = "VPN уключаны ({0}) — надзейна!", QuipTrot = "Выдатна крочым па панэлі!", QuipChill = "Усё спакойна і ўтульна... zZ"
                },
                // 5. Ukrainian
                new LangPack
                {
                    Code = "uk", ShortBadge = "UK", NativeName = "Українська",
                    DaysOfWeek = new string[] { "НД", "ПН", "ВТ", "СР", "ЧТ", "ПТ", "СБ" },
                    MoodChill = "ВІДПОЧИВАЄ", MoodTrot = "БІЖИТЬ", MoodSprint = "СПРИНТ", MoodTurbo = "ТУРБО!", MoodHappy = "ЩАСЛИВИЙ!",
                    BtnXmas = "Ялинка", BtnPetFmt = "Погладити ({0})",
                    SecStyle = "СТИЛЬ ГРАФІКІВ", SecTheme = "КОЛЬОРОВА ГАМА", SecPets = "УЛЮБЛЕНЦІ (СВИНКИ / КОТИКИ / ПЕСИКИ / ДРУЗІ)", SecModules = "МОДУЛІ ПАНЕЛІ", SecLang = "МОВА / LANGUAGE",
                    TopRamLabel = "Топ RAM: ", TopRamSampling = "Топ RAM: замір...",
                    PeriphEmpty = "ПЕРИФЕРІЯ: пристроїв не знайдено (клік — оновити)", VpnDirect = "Прямий",
                    BtnTaskMgr = "Диспетчер", BtnAutoOn = "Авто: УВІМК", BtnAutoOff = "Авто: ВИМК", BtnQuit = "Вихід",
                    ModPet = "Тваринка", ModDevices = "Девайси", ModTray = "Трей",
                    MenuOpenStudio = "Відкрити PiggyBar Studio", MenuOpenWorkshop = "Конструктор панелі (Workshop)", MenuPetCompanion = "Погладити улюбленця!", MenuRefreshDevices = "Оновити периферію",
                    MenuNewYear = "Новорічний режим (Ялинка і сніг)", MenuLanguage = "Мова (Language)", MenuStyle = "Стиль", MenuTheme = "Кольорова гама", MenuPetCrew = "Улюбленці",
                    MenuUnifiedTray = "Єдиний правий трей", MenuQuickSettings = "Швидкі налаштування (Win+A)", MenuHiddenTray = "Приховані значки трею",
                    MenuTaskMgr = "Диспетчер завдань", MenuQuit = "Вийти з PiggyBar",
                    StyleShort = new string[] { "Хвиля", "LED", "Смуги", "Цифри", "Піксель", "Дуга", "Спектр", "Кільце", "Дует", "Пульс", "Спідом." },
                    StyleMenu = new string[] { "Хвиля (Графік)", "LED (Еквалайзер)", "Смуги (Капсули)", "Цифри (Відсотки)", "Піксель (Аркада)", "Дуга (Півколо)", "Спектр (Матриця)", "Кільце (Радар)", "Дует (Графік + %)", "Пульс (ЕКГ)", "Спідометр (Стрілка!)" },
                    ThemeNames = new string[] { "Класика", "Кібер", "Матриця", "Норд", "Захід", "Сакура", "Зима", "Моно" },
                    PetShort = new string[] { "Пінкі", "Кабан", "Кібер", "Голді", "Сім'я", "Рудик", "Смокі", "Коргі", "Хаскі", "Лисиця", "Зайчик", "Каченя" },
                    PetMenu = new string[] { "Пінкі (Класика)", "Кабан (Дикий)", "Кібер (Неон)", "Голді (Скарбничка)", "Сім'я (Мама + порося)", "Рудик (Котик)", "Смокі (Ч/Б котик)", "Коргі (Песик)", "Хаскі (Сніжний пес)", "Лисиця (Руда)", "Зайчик (Сніжний)", "Каченя (Жовте)" },
                    PetQuips = new string[]
                    {
                        "Оце кайф! Аж борщику з пампушками захотілось!",
                        "Файно-префайно! Тримай п'ять лапкою!",
                        "Шо ти, друже? Отак гладити — то справжній топчик!",
                        "Йой, як приємно! Краще тільки вареники з вишнею!",
                        "Оце рівень! Плюс сто до карми і мінус лаги!",
                        "Та ну тебе, я ж зараз розпливуся від щастя!",
                        "Все буде файно! Ще трошки за вушком почухай!"
                    },
                    QuipHappyPig = "Хрю-хрю! Дякую за погладжування!", QuipHappyCat = "Муррр... *лапками по панелі*", QuipHappyDog = "Гав! *радісно махає хвостиком*", QuipHappyFriend = "Як приємно, ще разок!",
                    QuipTurboFmt = "ТУРБО! CPU {0:0}% / GPU {1:0}%!", QuipRamFmt = "ОЗП майже заповнена ({0:0.0} ГБ)!", QuipSprint = "Працюємо на повну, лапки летять!",
                    QuipNewYear = "З Новим роком! Затишний сніжок і ялинка!", QuipVpnFmt = "VPN активний ({0}) — захист!", QuipTrot = "Чудово біжимо по панелі!", QuipChill = "Усе спокійно й затишно... zZ"
                },
                // 6. Polish
                new LangPack
                {
                    Code = "pl", ShortBadge = "PL", NativeName = "Polski",
                    DaysOfWeek = new string[] { "ND", "PN", "WT", "ŚR", "CZ", "PT", "SB" },
                    MoodChill = "RELAKS", MoodTrot = "TRUCHT", MoodSprint = "SPRINT", MoodTurbo = "TURBO!", MoodHappy = "SZCZĘŚLIWY!",
                    BtnXmas = "Choinka", BtnPetFmt = "Głaszcz ({0})",
                    SecStyle = "STYL WYKRESÓW", SecTheme = "MOTYW KOLORÓW", SecPets = "ZWIERZAKI (ŚWINKI / KOTY / PSY / PRZYJACIELE)", SecModules = "MODUŁY PASKA", SecLang = "JĘZYK / LANGUAGE",
                    TopRamLabel = "Top RAM: ", TopRamSampling = "Top RAM: pomiar...",
                    PeriphEmpty = "URZĄDZENIA: brak połączenia (kliknij aby odświeżyć)", VpnDirect = "Bezpośredni",
                    BtnTaskMgr = "Menedżer", BtnAutoOn = "Auto: WŁ", BtnAutoOff = "Auto: WYŁ", BtnQuit = "Wyjdź",
                    ModPet = "Pupil", ModDevices = "Sprzęt", ModTray = "Zasobnik",
                    MenuOpenStudio = "Otwórz PiggyBar Studio", MenuOpenWorkshop = "Kreator paska (Workshop)", MenuPetCompanion = "Pogłaszcz zwierzaka!", MenuRefreshDevices = "Odśwież urządzenia",
                    MenuNewYear = "Tryb świąteczny (Choinka i śnieg)", MenuLanguage = "Język (Language)", MenuStyle = "Styl", MenuTheme = "Motyw kolorów", MenuPetCrew = "Zwierzaki",
                    MenuUnifiedTray = "Zintegrowany zasobnik", MenuQuickSettings = "Szybkie ustawienia (Win+A)", MenuHiddenTray = "Ukryte ikony",
                    MenuTaskMgr = "Menedżer zadań", MenuQuit = "Zamknij PiggyBar",
                    StyleShort = new string[] { "Fala", "LED", "Paski", "Liczby", "Piksel", "Łuk", "Widmo", "Pierścień", "Duet", "Puls", "Licznik" },
                    StyleMenu = new string[] { "Fala (Wykres)", "LED (Korektor)", "Paski (Kapsuły)", "Liczby (Procenty)", "Piksel (Arcade)", "Łuk (Półkole)", "Widmo (Matryca)", "Pierścień (Krąg)", "Duet (Fala + %)", "Puls (EKG)", "Prędkościomierz (Wskazówka!)" },
                    ThemeNames = new string[] { "Klasyk", "Cyber", "Matrix", "Nord", "Zachód", "Sakura", "Zima", "Mono" },
                    PetShort = new string[] { "Pinky", "Dzik", "Cyber", "Goldie", "Rodzina", "Rudy", "Smoki", "Corgi", "Husky", "Lis", "Królik", "Kaczka" },
                    PetMenu = new string[] { "Pinky (Świnka)", "Dzik (Dziki)", "Cyber (Neon)", "Goldie (Skarbonka)", "Rodzina (Mama + prosiak)", "Rudy (Kot)", "Smoki (Czarno-biały kot)", "Corgi (Piesek)", "Husky (Śnieżny pies)", "Lis (Rudy lis)", "Królik (Śnieżny)", "Kaczka (Żółta)" },
                    PetQuips = new string[]
                    {
                        "Ale fajnie! Bóbr kur... znaczy, super głaskanie!",
                        "No i elegancko! Jeszcze pierogi i pełen relaks!",
                        "Sztos totalny! Panie, kto tak pięknie głaszcze?!",
                        "Czillout jak w piątek po robocie! Dawaj jeszcze!",
                        "Ło panie, ale miodzio! Aż ogonek chodzi!",
                        "Polska gurom i zero lagów! Dzięki, mordeczko!"
                    },
                    QuipHappyPig = "Chrum-chrum! Dzięki za głaskanie!", QuipHappyCat = "Mrrrau... *mruczy zadowolony*", QuipHappyDog = "Hau! *radośnie merda ogonem*", QuipHappyFriend = "Ale fajnie! Jeszcze raz!",
                    QuipTurboFmt = "PEŁEN SPRINT! CPU {0:0}% / GPU {1:0}%!", QuipRamFmt = "RAM mocno zajęty ({0:0.0} GB)!", QuipSprint = "Ciężka praca, łapki pędzą!",
                    QuipNewYear = "Szczęśliwego Nowego Roku! Śnieg i choinka!", QuipVpnFmt = "VPN aktywny ({0}) — bezpiecznie!", QuipTrot = "Biegniemy gładko po pasku!", QuipChill = "Wszystko spokojnie i przytulnie... zZ"
                },
                // 7. Spanish
                new LangPack
                {
                    Code = "es", ShortBadge = "ES", NativeName = "Español",
                    DaysOfWeek = new string[] { "DOM", "LUN", "MAR", "MIÉ", "JUE", "VIE", "SÁB" },
                    MoodChill = "TRANQUILO", MoodTrot = "TROTANDO", MoodSprint = "CORRIENDO", MoodTurbo = "¡TURBO!", MoodHappy = "¡FELIZ!",
                    BtnXmas = "Navidad", BtnPetFmt = "Mimar ({0})",
                    SecStyle = "ESTILO", SecTheme = "PALETA DE COLOR", SecPets = "MASCOTAS (CERDITOS / GATOS / PERROS / AMIGOS)", SecModules = "MÓDULOS DE BARRA", SecLang = "IDIOMA / LANGUAGE",
                    TopRamLabel = "Top RAM: ", TopRamSampling = "Top RAM: midiendo...",
                    PeriphEmpty = "PERIFÉRICOS: sin dispositivos (clic para actualizar)", VpnDirect = "Directo",
                    BtnTaskMgr = "Tareas", BtnAutoOn = "Auto: SÍ", BtnAutoOff = "Auto: NO", BtnQuit = "Salir",
                    ModPet = "Mascota", ModDevices = "Equipos", ModTray = "Bandeja",
                    MenuOpenStudio = "Abrir PiggyBar Studio", MenuOpenWorkshop = "Constructor de barra (Workshop)", MenuPetCompanion = "¡Acariciar mascota!", MenuRefreshDevices = "Actualizar periféricos",
                    MenuNewYear = "Modo Año Nuevo (Árbol y nieve)", MenuLanguage = "Idioma (Language)", MenuStyle = "Estilo", MenuTheme = "Paleta de color", MenuPetCrew = "Mascotas",
                    MenuUnifiedTray = "Bandeja derecha unificada", MenuQuickSettings = "Ajustes rápidos (Win+A)", MenuHiddenTray = "Iconos ocultos",
                    MenuTaskMgr = "Administrador de tareas", MenuQuit = "Salir de PiggyBar",
                    StyleShort = new string[] { "Onda", "LED", "Barras", "Cifras", "Píxel", "Arco", "Matriz", "Anillo", "Dual", "Pulso", "Velocím." },
                    StyleMenu = new string[] { "Onda (Gráfico)", "LED (Ecualizador)", "Barras (Cápsulas)", "Cifras (Números)", "Píxel (Arcade)", "Arco (Semicírculo)", "Matriz (Espectro)", "Anillo (Circular)", "Dual (Onda + %)", "Pulso (Latido)", "Velocímetro (Aguja!)" },
                    ThemeNames = new string[] { "Clásico", "Cyber", "Matrix", "Nord", "Ocaso", "Sakura", "Invierno", "Mono" },
                    PetShort = new string[] { "Pinky", "Jabalí", "Cyber", "Goldie", "Familia", "Naranja", "Esmoquin", "Corgi", "Husky", "Zorro", "Conejo", "Pato" },
                    PetMenu = new string[] { "Pinky (Cerdito)", "Jabalí (Salvaje)", "Cyber (Neón)", "Goldie (Hucha)", "Familia (Mamá + cría)", "Naranja (Gato)", "Esmoquin (Gato B/N)", "Corgi (Perrito)", "Husky (Perro nieve)", "Zorro (Rojo)", "Conejo (Blanco)", "Pato (Patito)" },
                    PetQuips = new string[]
                    {
                        "¡Qué guay, qué chimba! ¡Esto es cine puro!",
                        "¡De lujo, compa! ¡Unos taquitos y siesta luego!",
                        "¡A darle átomos! ¡Caricias con +100 de suerte!",
                        "¡Tremendo crack! ¡Ni la siesta sienta tan bien!",
                        "¡Brutal! Puro relax, cero estrés y cero lag!",
                        "¡Oyeee, qué rico! ¡Dale otra vez, campeón!"
                    },
                    QuipHappyPig = "¡Oink-oink! ¡Gracias por los mimos!", QuipHappyCat = "Prrr... *ronronea feliz* ¡miau!", QuipHappyDog = "¡Guau! *mueve la colita*", QuipHappyFriend = "¡Qué gusto! ¡Más caricias!",
                    QuipTurboFmt = "¡A TOPE! CPU {0:0}% / GPU {1:0}%!", QuipRamFmt = "¡RAM muy llena ({0:0.0} GB)!", QuipSprint = "¡Trabajando duro a toda velocidad!",
                    QuipNewYear = "¡Feliz Año Nuevo! ¡Nieve y arbolito!", QuipVpnFmt = "VPN activo ({0}) — ¡protegido!", QuipTrot = "¡Paseando genial por la barra!", QuipChill = "Todo tranquilo y acogedor... zZ"
                },
                // 8. German
                new LangPack
                {
                    Code = "de", ShortBadge = "DE", NativeName = "Deutsch",
                    DaysOfWeek = new string[] { "SO", "MO", "DI", "MI", "DO", "FR", "SA" },
                    MoodChill = "ENTSPANNT", MoodTrot = "TRABT", MoodSprint = "SPRINTET", MoodTurbo = "TURBO!", MoodHappy = "GLÜCKLICH!",
                    BtnXmas = "Winter", BtnPetFmt = "Kraulen ({0})",
                    SecStyle = "STIL", SecTheme = "FARBSCHEMA", SecPets = "TIER-CREW (SCHWEINE / KATZEN / HUNDE / FREUNDE)", SecModules = "TASKLEISTEN-MODULE", SecLang = "SPRACHE / LANGUAGE",
                    TopRamLabel = "Top RAM: ", TopRamSampling = "Top RAM: misst...",
                    PeriphEmpty = "GERÄTE: nichts erkannt (Klick zum Aktualisieren)", VpnDirect = "Direkt",
                    BtnTaskMgr = "Task-Mgr", BtnAutoOn = "Auto: AN", BtnAutoOff = "Auto: AUS", BtnQuit = "Beenden",
                    ModPet = "Tier", ModDevices = "Geräte", ModTray = "Tray",
                    MenuOpenStudio = "PiggyBar Studio öffnen", MenuOpenWorkshop = "Taskleisten-Baukasten (Workshop)", MenuPetCompanion = "Haustier streicheln!", MenuRefreshDevices = "Geräte aktualisieren",
                    MenuNewYear = "Neujahrsmodus (Baum & Schnee)", MenuLanguage = "Sprache (Language)", MenuStyle = "Stil", MenuTheme = "Farbschema", MenuPetCrew = "Tier-Crew",
                    MenuUnifiedTray = "Einheitlicher rechter Tray", MenuQuickSettings = "Schnelleinstellungen (Win+A)", MenuHiddenTray = "Versteckte Symbole",
                    MenuTaskMgr = "Task-Manager", MenuQuit = "PiggyBar beenden",
                    StyleShort = new string[] { "Welle", "LED", "Balken", "Zahlen", "Pixel", "Bogen", "Matrix", "Ring", "Dual", "Puls", "Tacho" },
                    StyleMenu = new string[] { "Welle (Linie)", "LED (Equalizer)", "Balken (Kapseln)", "Zahlen (Prozent)", "Pixel (Arcade)", "Bogen (Halbkreis)", "Matrix (Spektrum)", "Ring (Kreis)", "Dual (Welle + %)", "Puls (EKG)", "Tacho (Zeiger!)" },
                    ThemeNames = new string[] { "Klassik", "Cyber", "Matrix", "Nord", "Sunset", "Sakura", "Winter", "Mono" },
                    PetShort = new string[] { "Pinky", "Eber", "Cyber", "Goldie", "Familie", "Tiger", "Tuxedo", "Corgi", "Husky", "Fuchs", "Hase", "Ente" },
                    PetMenu = new string[] { "Pinky (Schwein)", "Eber (Wildschwein)", "Cyber (Neon)", "Goldie (Sparschwein)", "Familie (Mama + Ferkel)", "Tiger (Katze)", "Tuxedo (S/W Katze)", "Corgi (Hund)", "Husky (Schneehund)", "Fuchs (Rotfuchs)", "Hase (Schneehase)", "Ente (Entchen)" },
                    PetQuips = new string[]
                    {
                        "Richtig stabil! Erstmal Feierabend und Käffchen!",
                        "Läuft bei dir! Ehrenmann-Kraulen, 10 von 10!",
                        "Voll gemütlich! Besser als pünktliche Bahn!",
                        "Tja, so muss das! Ordnung, Ruhe & Kraulen!",
                        "Mega entspannt! Kein Stress, nur gute Laune!",
                        "Jawoll! Einmal hinter den Ohren, bitte, Chef!"
                    },
                    QuipHappyPig = "Grunz-grunz! Danke fürs Streicheln!", QuipHappyCat = "Schnurr... *tretelt fröhlich* Miau!", QuipHappyDog = "Wuff! *wedelt begeistert*", QuipHappyFriend = "Wie schön! Noch einmal!",
                    QuipTurboFmt = "VOLLGAS! CPU {0:0}% / GPU {1:0}%!", QuipRamFmt = "RAM ordentlich voll ({0:0.0} GB)!", QuipSprint = "Fleißig am Arbeiten!",
                    QuipNewYear = "Frohes neues Jahr! Baum & Schnee!", QuipVpnFmt = "VPN aktiv ({0}) — sicher!", QuipTrot = "Läuft rund auf der Taskleiste!", QuipChill = "Alles ruhig & gemütlich... zZ"
                },
                // 9. French
                new LangPack
                {
                    Code = "fr", ShortBadge = "FR", NativeName = "Français",
                    DaysOfWeek = new string[] { "DIM", "LUN", "MAR", "MER", "JEU", "VEN", "SAM" },
                    MoodChill = "DÉTENDU", MoodTrot = "TROTTE", MoodSprint = "SPRINT", MoodTurbo = "TURBO !", MoodHappy = "HEUREUX !",
                    BtnXmas = "Noël", BtnPetFmt = "Câlin ({0})",
                    SecStyle = "STYLE", SecTheme = "PALETTE COULEUR", SecPets = "COMPAGNONS (COCHONS / CHATS / CHIENS / AMIS)", SecModules = "MODULES DE BARRE", SecLang = "LANGUE / LANGUAGE",
                    TopRamLabel = "Top RAM : ", TopRamSampling = "Top RAM : mesure...",
                    PeriphEmpty = "PÉRIPHÉRIQUES : aucun appareil (cliquer)", VpnDirect = "Direct",
                    BtnTaskMgr = "Tâches", BtnAutoOn = "Auto : OUI", BtnAutoOff = "Auto : NON", BtnQuit = "Quitter",
                    ModPet = "Animal", ModDevices = "Appareils", ModTray = "Zone",
                    MenuOpenStudio = "Ouvrir PiggyBar Studio", MenuOpenWorkshop = "Constructeur de barre (Workshop)", MenuPetCompanion = "Caresser l'animal !", MenuRefreshDevices = "Actualiser les appareils",
                    MenuNewYear = "Mode Nouvel An (Sapin et neige)", MenuLanguage = "Langue (Language)", MenuStyle = "Style", MenuTheme = "Palette couleur", MenuPetCrew = "Compagnons",
                    MenuUnifiedTray = "Barre droite unifiée", MenuQuickSettings = "Paramètres rapides (Win+A)", MenuHiddenTray = "Icônes cachées",
                    MenuTaskMgr = "Gestionnaire des tâches", MenuQuit = "Quitter PiggyBar",
                    StyleShort = new string[] { "Onde", "LED", "Barres", "Chiffres", "Pixel", "Arc", "Matrice", "Anneau", "Duo", "Pouls", "Compteur" },
                    StyleMenu = new string[] { "Onde (Courbe)", "LED (Égaliseur)", "Barres (Capsules)", "Chiffres (Pourcent)", "Pixel (Arcade)", "Arc (Demi-cercle)", "Matrice (Spectre)", "Anneau (Cercle)", "Duo (Onde + %)", "Pouls (ECG)", "Compteur (Aiguille !)" },
                    ThemeNames = new string[] { "Classique", "Cyber", "Matrix", "Nord", "Crépuscule", "Sakura", "Hiver", "Mono" },
                    PetShort = new string[] { "Pinky", "Sanglier", "Cyber", "Goldie", "Famille", "Roux", "Tuxedo", "Corgi", "Husky", "Renard", "Lapin", "Canard" },
                    PetMenu = new string[] { "Pinky (Cochon)", "Sanglier (Sauvage)", "Cyber (Néon)", "Goldie (Tirelire)", "Famille (Maman + petit)", "Roux (Chat)", "Tuxedo (Chat N&B)", "Corgi (Chien)", "Husky (Chien neige)", "Renard (Roux)", "Lapin (Blanc)", "Canard (Caneton)" },
                    PetQuips = new string[]
                    {
                        "C'est carré ! Un petit croissant et c'est parfait !",
                        "Incroyable, masterclass de caresses ! Encore !",
                        "Oh là là, c'est trop bien ! Zéro stress, full chill !",
                        "Nickel chrome ! La vie est belle sur la barre !",
                        "Pépite ! Mieux qu'un vendredi à 17h !",
                        "Validé à 100% ! T'es un chef, continue !"
                    },
                    QuipHappyPig = "Groin-groin ! Merci pour les câlins !", QuipHappyCat = "Ronron... *pétrit la barre* miaou !", QuipHappyDog = "Ouaf ! *remue la queue*", QuipHappyFriend = "Trop mignon ! Encore !",
                    QuipTurboFmt = "À FOND ! CPU {0:0}% / GPU {1:0}% !", QuipRamFmt = "RAM bien remplie ({0:0.0} Go) !", QuipSprint = "Plein régime, pattes en feu !",
                    QuipNewYear = "Bonne année ! Neige et sapin !", QuipVpnFmt = "VPN actif ({0}) — protégé !", QuipTrot = "Balade tranquille sur la barre !", QuipChill = "Tout est calme et douillet... zZ"
                },
                // 10. Portuguese
                new LangPack
                {
                    Code = "pt", ShortBadge = "PT", NativeName = "Português",
                    DaysOfWeek = new string[] { "DOM", "SEG", "TER", "QUA", "QUI", "SEX", "SÁB" },
                    MoodChill = "RELAX", MoodTrot = "TROTANDO", MoodSprint = "CORRENDO", MoodTurbo = "TURBO!", MoodHappy = "FELIZ!",
                    BtnXmas = "Natal", BtnPetFmt = "Carinho ({0})",
                    SecStyle = "ESTILO", SecTheme = "PALETA DE CORES", SecPets = "MASCOTES (PORCOS / GATOS / CÃES / AMIGOS)", SecModules = "MÓDULOS DA BARRA", SecLang = "IDIOMA / LANGUAGE",
                    TopRamLabel = "Top RAM: ", TopRamSampling = "Top RAM: medindo...",
                    PeriphEmpty = "PERIFÉRICOS: nenhum dispositivo (clique)", VpnDirect = "Direto",
                    BtnTaskMgr = "Tarefas", BtnAutoOn = "Auto: SIM", BtnAutoOff = "Auto: NÃO", BtnQuit = "Sair",
                    ModPet = "Pet", ModDevices = "Devices", ModTray = "Tray",
                    MenuOpenStudio = "Abrir PiggyBar Studio", MenuOpenWorkshop = "Construtor da barra (Workshop)", MenuPetCompanion = "Fazer carinho!", MenuRefreshDevices = "Atualizar periféricos",
                    MenuNewYear = "Modo Ano Novo (Árvore e neve)", MenuLanguage = "Idioma (Language)", MenuStyle = "Estilo", MenuTheme = "Paleta de cores", MenuPetCrew = "Mascotes",
                    MenuUnifiedTray = "Bandeja direita unificada", MenuQuickSettings = "Configurações rápidas (Win+A)", MenuHiddenTray = "Ícones ocultos",
                    MenuTaskMgr = "Gerenciador de Tarefas", MenuQuit = "Sair do PiggyBar",
                    StyleShort = new string[] { "Onda", "LED", "Barras", "Números", "Pixel", "Arco", "Matriz", "Anel", "Dual", "Pulso", "Velocím." },
                    StyleMenu = new string[] { "Onda (Gráfico)", "LED (Equalizador)", "Barras (Cápsulas)", "Números (Percent)", "Pixel (Arcade)", "Arco (Semicírculo)", "Matriz (Espectro)", "Anel (Circular)", "Dual (Onda + %)", "Pulso (Batida)", "Velocímetro (Ponteiro!)" },
                    ThemeNames = new string[] { "Clássico", "Cyber", "Matrix", "Nord", "Poente", "Sakura", "Inverno", "Mono" },
                    PetShort = new string[] { "Pinky", "Javali", "Cyber", "Goldie", "Família", "Laranja", "Frajola", "Corgi", "Husky", "Raposa", "Coelho", "Pato" },
                    PetMenu = new string[] { "Pinky (Porquinho)", "Javali (Selvagem)", "Cyber (Neon)", "Goldie (Cofrinho)", "Família (Mamãe + filhote)", "Laranja (Gato)", "Frajola (Gato P&B)", "Corgi (Cachorro)", "Husky (Cão neve)", "Raposa (Vermelha)", "Coelho (Branco)", "Pato (Patinho)" },
                    PetQuips = new string[]
                    {
                        "Aí sim, meu consagrado! Isso é ouro puro!",
                        "Show de bola! Só falta um cafezinho agora!",
                        "Brabo demais! Carinho nível lendário, kkkk!",
                        "De boa na lagoa! Zero lag e só alegria!",
                        "Topzera! Faz carinho atrás da orelha de novo!",
                        "Que maravilha, patrão! Humor no talo!"
                    },
                    QuipHappyPig = "Oinc-oinc! Obrigado pelo carinho!", QuipHappyCat = "Ronron... *amassa a barra* miau!", QuipHappyDog = "Au-au! *abanando o rabinho*", QuipHappyFriend = "Adorei! Faz mais carinho!",
                    QuipTurboFmt = "TURBO TOTAL! CPU {0:0}% / GPU {1:0}%!", QuipRamFmt = "RAM bem cheia ({0:0.0} GB)!", QuipSprint = "Trabalhando forte a mil!",
                    QuipNewYear = "Feliz Ano Novo! Neve e árvore!", QuipVpnFmt = "VPN ativo ({0}) — seguro!", QuipTrot = "Passeando bem na barra!", QuipChill = "Tudo calmo e aconchegante... zZ"
                },
                // 11. Japanese
                new LangPack
                {
                    Code = "ja", ShortBadge = "JA", NativeName = "日本語",
                    DaysOfWeek = new string[] { "日", "月", "火", "水", "木", "金", "土" },
                    MoodChill = "のんびり", MoodTrot = "とことこ", MoodSprint = "ダッシュ", MoodTurbo = "ターボ!", MoodHappy = "ごきげん!",
                    BtnXmas = "冬モード", BtnPetFmt = "なでる ({0})",
                    SecStyle = "スタイル", SecTheme = "カラーテーマ", SecPets = "ペット (ぶた / ねこ / いぬ / なかま)", SecModules = "タスクバー項目", SecLang = "言語 / LANGUAGE",
                    TopRamLabel = "RAM上位: ", TopRamSampling = "RAM上位: 計測中...",
                    PeriphEmpty = "周辺機器: 未検出 (クリックで更新)", VpnDirect = "直接",
                    BtnTaskMgr = "タスク", BtnAutoOn = "自動: ON", BtnAutoOff = "自動: OFF", BtnQuit = "終了",
                    ModPet = "ペット", ModDevices = "機器", ModTray = "トレイ",
                    MenuOpenStudio = "PiggyBar Studio を開く", MenuOpenWorkshop = "タスクバー設計スタジオ", MenuPetCompanion = "ペットをなでる!", MenuRefreshDevices = "周辺機器を更新",
                    MenuNewYear = "新年モード (ツリーと雪)", MenuLanguage = "言語 (Language)", MenuStyle = "スタイル", MenuTheme = "カラーテーマ", MenuPetCrew = "ペット選択",
                    MenuUnifiedTray = "統合ライトトレイ", MenuQuickSettings = "クイック設定 (Win+A)", MenuHiddenTray = "隠れたアイコン",
                    MenuTaskMgr = "タスクマネージャー", MenuQuit = "PiggyBar を終了",
                    StyleShort = new string[] { "波形", "LED", "バー", "数字", "ドット", "アーク", "行列", "リング", "デュアル", "パルス", "速度計" },
                    StyleMenu = new string[] { "波形 (グラフ)", "LED (メーター)", "バー (カプセル)", "数字 (パーセント)", "ドット (アーケード)", "アーク (半円)", "行列 (スペクトル)", "リング (円環)", "デュアル (波形+%)", "パルス (心拍)", "スピードメーター (針!)" },
                    ThemeNames = new string[] { "クラシック", "サイバー", "マトリクス", "北欧", "夕焼け", "桜", "冬雪", "モノクロ" },
                    PetShort = new string[] { "ピンキー", "いのしし", "サイバー", "ゴールディ", "かぞく", "茶トラ", "ハチワレ", "コーギー", "ハスキー", "きつね", "うさぎ", "あひる" },
                    PetMenu = new string[] { "ピンキー (ぶた)", "いのしし (ワイルド)", "サイバー (ネオン)", "ゴールディ (貯金箱)", "かぞく (親子ぶた)", "茶トラ (ねこ)", "ハチワレ (白黒ねこ)", "コーギー (いぬ)", "ハスキー (雪いぬ)", "きつね (赤ぎつね)", "うさぎ (雪うさぎ)", "あひる (ひよこ)" },
                    PetQuips = new string[]
                    {
                        "最高すぎ！推しが尊いレベルのなでなで！",
                        "草！気持ちよすぎて完全にとろけた〜！",
                        "神対応ありがとう！今日は定時ダッシュ確定！",
                        "まったり〜！こたつとみかんが恋しいにゃ！",
                        "それな！この優しさ、FPS爆上がり確定！",
                        "尊い…！もう一回なでてくれたら本気出す！"
                    },
                    QuipHappyPig = "ぶひっ! なでてくれてありがとう!", QuipHappyCat = "ごろごろ... にゃ〜ん♪", QuipHappyDog = "わん! しっぽフリフリ!", QuipHappyFriend = "うれしい! もっとなでて!",
                    QuipTurboFmt = "全力疾走! CPU {0:0}% / GPU {1:0}%!", QuipRamFmt = "RAMがいっぱい ({0:0.0} GB)!", QuipSprint = "がんばって走ってるよ!",
                    QuipNewYear = "あけましておめでとう! 雪とツリー!", QuipVpnFmt = "VPN 保護中 ({0})!", QuipTrot = "タスクバーを楽しくお散歩中!", QuipChill = "のんびり快適... zZ"
                },
                // 12. Korean
                new LangPack
                {
                    Code = "ko", ShortBadge = "KO", NativeName = "한국어",
                    DaysOfWeek = new string[] { "일", "월", "화", "수", "목", "금", "토" },
                    MoodChill = "여유로움", MoodTrot = "산책 중", MoodSprint = "질주 중", MoodTurbo = "터보!", MoodHappy = "행복해!",
                    BtnXmas = "겨울", BtnPetFmt = "쓰다듬 ({0})",
                    SecStyle = "그래프 스타일", SecTheme = "컬러 테마", SecPets = "펫 친구들 (돼지 / 고양이 / 강아지 / 친구)", SecModules = "작업표시줄 모듈", SecLang = "언어 / LANGUAGE",
                    TopRamLabel = "RAM 상위: ", TopRamSampling = "RAM 상위: 측정 중...",
                    PeriphEmpty = "주변기기: 감지된 기기 없음 (클릭하여 새로고침)", VpnDirect = "직접",
                    BtnTaskMgr = "작업관리", BtnAutoOn = "자동: ON", BtnAutoOff = "자동: OFF", BtnQuit = "종료",
                    ModPet = "펫", ModDevices = "기기", ModTray = "트레이",
                    MenuOpenStudio = "PiggyBar Studio 열기", MenuOpenWorkshop = "작업표시줄 빌더 (Workshop)", MenuPetCompanion = "펫 쓰다듬기!", MenuRefreshDevices = "주변기기 새로고침",
                    MenuNewYear = "새해 모드 (트리 & 눈)", MenuLanguage = "언어 (Language)", MenuStyle = "스타일", MenuTheme = "컬러 테마", MenuPetCrew = "펫 선택",
                    MenuUnifiedTray = "통합 우측 트레이", MenuQuickSettings = "빠른 설정 (Win+A)", MenuHiddenTray = "숨겨진 아이콘",
                    MenuTaskMgr = "작업 관리자", MenuQuit = "PiggyBar 종료",
                    StyleShort = new string[] { "웨이브", "LED", "바", "숫자", "픽셀", "아크", "매트릭스", "링", "듀얼", "펄스", "속도계" },
                    StyleMenu = new string[] { "웨이브 (스파크라인)", "LED (이퀄라이저)", "바 (캡슐)", "숫자 (퍼센트)", "픽셀 (아케이드)", "아크 (반원)", "매트릭스 (스펙트럼)", "링 (원형)", "듀얼 (파형+%)", "펄스 (심박)", "속도계 (바늘!)" },
                    ThemeNames = new string[] { "클래식", "사이버", "매트릭스", "노르드", "노을", "벚꽃", "겨울", "모노" },
                    PetShort = new string[] { "핑키", "멧돼지", "사이버", "골디", "가족", "치즈냥", "턱시도", "코기", "허스키", "여우", "토끼", "오리" },
                    PetMenu = new string[] { "핑키 (클래식 돼지)", "멧돼지 (야생)", "사이버 (네온)", "골디 (저금통)", "가족 (엄마+아기)", "치즈냥 (고양이)", "턱시도 (흑백 고양이)", "코기 (강아지)", "허스키 (눈 강아지)", "여우 (붉은 여우)", "토끼 (눈 토끼)", "오리 (노란 오리)" },
                    PetQuips = new string[]
                    {
                        "완전 럭키비키잖아! 쓰담쓰담 최고야!",
                        "갓생 잠시 멈춤! 힐링 그 잡채~ 짱좋아!",
                        "킹정! 치맥보다 기분 좋은 쓰담쓰담!",
                        "오~ 센스 대박! 오늘 렉 없이 순항각!",
                        "꿀잼각! 귀 뒤로 한 번만 더 긁어줘!",
                        "소확행 제대로네~ 완전 취향저격!"
                    },
                    QuipHappyPig = "꿀꿀! 쓰다듬어 줘서 고마워!", QuipHappyCat = "골골... *꾹꾹이 중* 야옹!", QuipHappyDog = "멍멍! *꼬리 흔들흔들*", QuipHappyFriend = "너무 좋아! 한 번 더!",
                    QuipTurboFmt = "풀스피드! CPU {0:0}% / GPU {1:0}%!", QuipRamFmt = "RAM이 꽉 찼어요 ({0:0.0} GB)!", QuipSprint = "열심히 달리는 중!",
                    QuipNewYear = "새해 복 많이 받으세요! 눈과 트리!", QuipVpnFmt = "VPN 보호 중 ({0})!", QuipTrot = "작업표시줄을 신나게 걷는 중!", QuipChill = "평온하고 포근해요... zZ"
                }
            };

            ByCode = new Dictionary<string, LangPack>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < All.Length; i++)
            {
                ByCode[All[i].Code] = All[i];
            }
        }

        public static string NormalizeCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return "en";
            string c = code.Trim().ToLowerInvariant();
            if (ByCode.ContainsKey(c)) return ByCode[c].Code;
            return "en";
        }

        public static LangPack Get(string code)
        {
            LangPack lp;
            if (!string.IsNullOrEmpty(code) && ByCode.TryGetValue(code.Trim(), out lp))
            {
                return lp;
            }
            return All[0];
        }

        public static string GetUiFontFamily(string code)
        {
            string c = NormalizeCode(code);
            if (c == "zh") return PickInstalledFont("Microsoft YaHei UI", "Segoe UI");
            if (c == "ja") return PickInstalledFont("Yu Gothic UI", "Segoe UI");
            if (c == "ko") return PickInstalledFont("Malgun Gothic", "Segoe UI");
            return "Segoe UI";
        }

        private static string PickInstalledFont(string preferred, string fallback)
        {
            try
            {
                using (Font f = new Font(preferred, 9f, FontStyle.Regular, GraphicsUnit.Point))
                {
                    if (string.Equals(f.Name, preferred, StringComparison.OrdinalIgnoreCase)) return preferred;
                }
            }
            catch { }
            return fallback;
        }
    }
}
