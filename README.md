# Deck Keyboard — Steam Deck for Windows 10

![Windows 10 x64](docs/badge-windows10.svg) ![Steam Deck OLED](docs/badge-oled.svg)

![Deck Keyboard for Windows 10 x64 on Steam Deck OLED](docs/banner-platform.svg)

[Русский README](README.ru.md) · [Changelog](CHANGELOG.md) · [Latest beta builds](https://github.com/yyyy2152-cpu/DeckKeyboard/releases/tag/v3.1.0-beta)

## Quick Start

1. Run the [installer](https://github.com/yyyy2152-cpu/DeckKeyboard/releases/download/v3.1.0-beta/DeckKeyboard-3.1.0-beta-Setup.exe) or extract the [Portable ZIP](https://github.com/yyyy2152-cpu/DeckKeyboard/releases/download/v3.1.0-beta/DeckKeyboard-3.1.0-beta-Portable.zip) and launch `DeckKeyboard.exe`.
2. In **Controls & shortcuts**, choose **Native HID** and select **Save**.
3. With Steam fully closed, hold **L5** and **R5**, then press **R4**. Release all three and repeat to close the keyboard.
4. Use **Ctrl + Alt + K** or **Open keyboard** in the tray as a fallback. With Steam running, use the existing Steam Input mapping.

![Rear buttons L5, R5 and R4](docs/rear-buttons.svg)

## Update from 3.0

Exit Deck Keyboard through the tray. Run the new installer in the same folder, or extract the new Portable ZIP and launch its EXE. Both editions use the same per-user settings and custom themes in `%APPDATA%\DeckKeyboard`. Keep that folder when upgrading or switching editions. If you move a portable copy, re-enable startup from the new location in **System**.

## Settings and typing

- Change or restore the rear-button chord in **Controls & shortcuts**. In Native HID mode, the diagram shows pressed buttons while Steam is closed.
- Open **Haptics**, enable **Haptics on keypress**, choose a preset or adjust intensity and duration, select the actuators, and save. Use the individual test buttons to check the left and right trackpads.
- Open **Text input** and enable **Text preview**, or use the eye button on the keyboard. Set position, font size, opacity and clearing on close. Use private mode to hide and clear the preview. The preview mirrors input from Deck Keyboard and holds it in memory only.
- Explore the standard, game-inspired and custom themes. The gallery previews the actual keyboard styling. The English QWERTY and Russian layouts include two symbol pages.

![Home window](docs/screenshots-3.1/home.png)

![Game themes gallery](docs/screenshots-3.1/game-themes.png)

[Haptics](docs/screenshots-3.1/haptics.png) · [Physical buttons](docs/screenshots-3.1/physical-buttons.png) · [Text preview](docs/screenshots-3.1/text-preview.png)

## Game-inspired themes

[Mushroom Kingdom](docs/screenshots-3.1/mushroom-kingdom.png) · [Blue Speed](docs/screenshots-3.1/blue-speed.png) · [Block World](docs/screenshots-3.1/block-world.png) · [Miami Neon](docs/screenshots-3.1/miami-neon.png) · [Wasteland Terminal](docs/screenshots-3.1/wasteland-terminal.png) · [Hellfire](docs/screenshots-3.1/hellfire.png) · [Retro Console](docs/screenshots-3.1/retro-console.png) · [Night City Neon](docs/screenshots-3.1/night-city-neon.png)

These are screen captures of the running application on Steam Deck at 1280 × 800, with the interface in English and the keyboard in QWERTY.

## Compatibility and known limitations

- Verified platform: Steam Deck OLED, Windows 10 x64. Windows 11 and Steam Deck LCD compatibility is unconfirmed. SteamOS and Linux are unsupported.
- Native HID rear buttons are verified with Steam closed. When Steam is running, the app leaves shortcut handling to Steam Input to avoid duplicate toggles.
- Physical trackpad feedback is verified with Steam closed. While Steam is running, Deck Keyboard requests a fixed firmware click. Physical feedback in that mode remains unconfirmed and the intensity and duration controls apply to the standalone HID path.
- Password-field detection depends on the receiving app exposing the field through Windows accessibility. Use private mode when typing sensitive text.

## Build and license

Build on Windows x64 with the .NET 10 SDK. Run `dotnet publish src/DeckKeyboard/DeckKeyboard.csproj -c Release` or `.\build-release.ps1 -Makensis <path-to-makensis.exe>` to package the portable build and the installer (NSIS 3.13).

Project code is [MIT](LICENSE). See [Third-party notices](THIRD-PARTY-NOTICES.md) for bundled components and artwork. Deck Keyboard is an independent project with no affiliation with Valve or Microsoft.

## Related project

[Deck Quick Access](https://github.com/yyyy2152-cpu/DeckQuickAccess) — a Quick Access overlay for Steam Deck OLED on Windows 10 with optional Deck Keyboard integration.
