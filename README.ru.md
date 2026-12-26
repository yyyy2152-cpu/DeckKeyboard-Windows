# Deck Keyboard — Steam Deck for Windows 10

![Windows 10 x64](docs/badge-windows10.svg) ![Steam Deck OLED](docs/badge-oled.svg)

![Deck Keyboard: Windows 10 x64, проверено на Steam Deck OLED](docs/banner-platform.svg)

[English README](README.md) · [Список изменений](CHANGELOG.md)

## Быстрый старт

1. Установите и запустите Deck Keyboard. Используйте [установщик](https://github.com/yyyy2152-cpu/DeckKeyboard/releases/download/v3.0.0-beta/DeckKeyboard-3.0.0-beta-Setup.exe) или распакуйте [Portable ZIP](https://github.com/yyyy2152-cpu/DeckKeyboard/releases/download/v3.0.0-beta/DeckKeyboard-3.0.0-beta-Portable.zip) и запустите `DeckKeyboard.exe`.
2. В трее откройте **«Физические кнопки…»**, выберите **Native HID** и сохраните.
3. Удерживайте **L5** и **R5** и нажмите **R4**, чтобы открыть клавиатуру.
4. Отпустите все три кнопки и повторите сочетание, чтобы закрыть её.

![Вид сзади: удерживайте L5 и R5, затем нажмите R4. L4 не используется.](docs/rear-buttons.svg)

**Native HID работает при полностью закрытом Steam.** Резервный вызов — **Ctrl+Alt+K** или пункт открытия в трее. При запущенном Steam вызов остаётся за существующим профилем Steam Input.

## Своя комбинация

В меню **«Физические кнопки…» → Native HID** отметьте задние кнопки, которые должны входить в сочетание, и нажмите **«Сохранить»**. Подсветка показывает физические нажатия, флажки задают комбинацию. Кнопка **«Стандартная»** возвращает **L5 + R5 + R4**. Перед следующим вызовом отпустите все выбранные кнопки.

## Совместимость

**Windows 10 x64** · **Проверено на Steam Deck OLED**. SteamOS и Linux не поддерживаются. Совместимость с Windows 11 и Steam Deck LCD пока не подтверждена.

![Раскладка Candy](docs/keyboard.png)

## Возможности

RU/EN и две страницы символов, шесть встроенных тем (Deck Classic, Candy, OLED Black, Cyberpunk, Retro 90s, Neon Purple), редактор с JSON-импортом и экспортом, навигация через XInput, настраиваемая тактильная отдача.

![Шесть тем](docs/themes.png)

[Цифры и знаки](docs/numbers.png) · [Расширенные символы](docs/extended.png) · [Настройки отдачи](docs/haptics-settings.png). Изображения получены отрисовкой реальных элементов интерфейса приложения.

## Known Limitations / Известные ограничения

Физическая вибрация и навигация XInput, игры, сон и пробуждение, не подтверждены. Совместимость с Windows 11 и Steam Deck LCD не подтверждена. SteamOS и Linux не поддерживаются. Занятое HID-устройство может быть недоступно для отдачи. Игра может получить те же кнопки контроллера. Эксклюзивный полноэкранный режим и ввод в повышенные окна не гарантируются. Сборки без цифровой подписи. Совместимость с OLED и Windows 10 подтверждена на предыдущей сборке с тем же механизмом. Для этой упаковки дополнительных функциональных тестов не проводилось.

## Сборка

На Windows с .NET 10 SDK и NSIS 3.13 запустите `./build-release.ps1 -Makensis makensis`. Результат появится в dist/. См. [уведомления о сторонних компонентах](THIRD-PARTY-NOTICES.md). Код проекта распространяется по [лицензии MIT](LICENSE). Deck Keyboard — независимый проект, не связанный с Valve или Microsoft.
