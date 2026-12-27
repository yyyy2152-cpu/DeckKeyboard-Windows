# Deck Keyboard — Steam Deck для Windows 10

![Windows 10 x64](docs/badge-windows10.svg) ![Steam Deck OLED](docs/badge-oled.svg)

![Deck Keyboard для Windows 10 x64 на Steam Deck OLED](docs/banner-platform.svg)

[English README](README.md) · [История изменений](CHANGELOG.md) · [Последняя бета-версия](https://github.com/yyyy2152-cpu/DeckKeyboard/releases/tag/v3.1.0-beta)

## Быстрый старт

1. Запустите [установщик](https://github.com/yyyy2152-cpu/DeckKeyboard/releases/download/v3.1.0-beta/DeckKeyboard-3.1.0-beta-Setup.exe) или распакуйте [Portable ZIP](https://github.com/yyyy2152-cpu/DeckKeyboard/releases/download/v3.1.0-beta/DeckKeyboard-3.1.0-beta-Portable.zip) и запустите `DeckKeyboard.exe`.
2. В разделе **Управление и горячие клавиши** выберите **Native HID** и нажмите **Сохранить**.
3. Полностью закройте Steam. Удерживайте **L5** и **R5**, затем нажмите **R4**. Отпустите все три кнопки и повторите комбинацию, чтобы закрыть клавиатуру.
4. Для резервного вызова используйте **Ctrl + Alt + K** или команду **Открыть клавиатуру** в трее. При запущенном Steam используйте существующее назначение Steam Input.

![Задние кнопки L5, R5 и R4](docs/rear-buttons.svg)

## Обновление с версии 3.0

Выйдите из Deck Keyboard через трей. Запустите новый установщик с тем же каталогом установки или распакуйте новый Portable ZIP и запустите EXE. Обе версии используют общие настройки и пользовательские темы в `%APPDATA%\DeckKeyboard`. Сохраните этот каталог при обновлении или смене издания. Если переместили Portable-версию, снова включите автозапуск из нового расположения через системные настройки приложения.

## Настройки и ввод

- Измените или восстановите комбинацию задних кнопок в разделе **Управление и горячие клавиши**. В режиме Native HID схема показывает нажатия при закрытом Steam.
- В разделе **Тактильная отдача** включите вибрацию при нажатии, выберите профиль или настройте интенсивность и длительность импульса, укажите привод и сохраните настройки. Проверьте левый и правый трекпады отдельными кнопками.
- Включите **Предпросмотр текста** в разделе **Ввод текста** или кнопкой с глазом на клавиатуре. Настройте расположение, размер шрифта, прозрачность и очистку при закрытии. Приватный режим скрывает и очищает панель. В предпросмотр попадает текст, введённый через Deck Keyboard, и хранится только в памяти.
- В галерее можно просмотреть стандартные, игровые и пользовательские темы. Для английской QWERTY и русской раскладок доступны две страницы символов.

![Главное окно](docs/screenshots-3.1/home.png)

![Галерея игровых тем](docs/screenshots-3.1/game-themes.png)

[Тактильная отдача](docs/screenshots-3.1/haptics.png) · [Физические кнопки](docs/screenshots-3.1/physical-buttons.png) · [Предпросмотр текста](docs/screenshots-3.1/text-preview.png)

## Игровые темы

[Mushroom Kingdom](docs/screenshots-3.1/mushroom-kingdom.png) · [Blue Speed](docs/screenshots-3.1/blue-speed.png) · [Block World](docs/screenshots-3.1/block-world.png) · [Miami Neon](docs/screenshots-3.1/miami-neon.png) · [Wasteland Terminal](docs/screenshots-3.1/wasteland-terminal.png) · [Hellfire](docs/screenshots-3.1/hellfire.png) · [Retro Console](docs/screenshots-3.1/retro-console.png) · [Night City Neon](docs/screenshots-3.1/night-city-neon.png)

Снимки сделаны на экране Steam Deck с разрешением 1280 × 800. Интерфейс на английском, раскладка QWERTY.

## Совместимость и известные ограничения

- Проверенная платформа — Steam Deck OLED с Windows 10 x64. Совместимость с Windows 11 и Steam Deck LCD не подтверждена. SteamOS и Linux не поддерживаются.
- Работа задних кнопок через Native HID подтверждена при закрытом Steam. При запущенном Steam вызов обрабатывает Steam Input, чтобы избежать двойного переключения.
- Физическая отдача на трекпадах подтверждена при закрытом Steam. Когда Steam запущен, Deck Keyboard запрашивает короткий импульс прошивки с фиксированными параметрами. Физическая отдача в этом режиме не подтверждена. Настройки интенсивности и длительности применяются к автономному режиму.
- Определение полей пароля зависит от поддержки специальных возможностей Windows принимающим приложением. Для чувствительных данных включайте приватный режим.

## Сборка и лицензия

Для сборки на Windows x64 нужен .NET 10 SDK. Запустите `dotnet publish src/DeckKeyboard/DeckKeyboard.csproj -c Release` или `.\build-release.ps1 -Makensis <путь-к-makensis.exe>`, чтобы собрать portable-архив и установщик через NSIS 3.13.

Код проекта распространяется по [MIT](LICENSE). Сведения о компонентах и иллюстрациях приведены в [уведомлениях](THIRD-PARTY-NOTICES.md). Deck Keyboard — независимый проект без официальной связи с Valve или Microsoft.
