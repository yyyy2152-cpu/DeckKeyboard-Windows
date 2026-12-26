# Deck Keyboard — Steam Deck for Windows 10

![Windows 10 x64](docs/badge-windows10.svg) ![Steam Deck OLED](docs/badge-oled.svg)

![Deck Keyboard: Windows 10 x64, tested on Steam Deck OLED](docs/banner-platform.svg)

[Русский README](README.ru.md) · [Changelog](CHANGELOG.md)

## Quick Start

1. Install and launch Deck Keyboard. Use the [installer](https://github.com/yyyy2152-cpu/DeckKeyboard/releases/download/v3.0.0-beta/DeckKeyboard-3.0.0-beta-Setup.exe) or extract the [Portable ZIP](https://github.com/yyyy2152-cpu/DeckKeyboard/releases/download/v3.0.0-beta/DeckKeyboard-3.0.0-beta-Portable.zip) and run `DeckKeyboard.exe`.
2. From the tray, open **Physical buttons**, select **Native HID**, and save.
3. Hold **L5** and **R5**, then press **R4** to open the keyboard.
4. Release all three buttons, then repeat the shortcut to close it.

![Rear view: hold L5 and R5, then press R4. L4 is not used.](docs/rear-buttons.svg)

**Native HID works with Steam fully closed.** Use **Ctrl+Alt+K** or the tray menu as a fallback. While Steam is running, the app leaves the existing Steam Input profile in charge.

## Custom shortcut

In **Physical buttons → Native HID**, select the rear buttons that should make up your shortcut and click **Save**. The highlights show which buttons are physically pressed. The checkboxes choose which buttons belong to the shortcut. Use **Default** to restore **L5 + R5 + R4**. Release all selected buttons before triggering another toggle.

## Compatibility

**Windows 10 x64** · **Tested on Steam Deck OLED**. SteamOS and Linux are unsupported. Windows 11 and Steam Deck LCD compatibility is unconfirmed.

![Deck Keyboard in Candy theme](docs/keyboard.png)

## Features

- Russian and English layouts, two symbol pages and language-preserving return to letters.
- Six themes: Deck Classic, Candy, OLED Black, Cyberpunk, Retro 90s and Neon Purple. Custom colors, opacity, corners, shadow and glow, with JSON import/export.
- Tray controls, optional Windows startup and controller navigation through XInput when available.
- Optional adjustable HID haptics, including an impulse test and stronger feedback for Enter, Backspace and Space.

![Theme gallery from the actual WPF UI](docs/themes.png)

[Numbers and punctuation](docs/numbers.png) · [Extended symbols](docs/extended.png) · [Haptics settings](docs/haptics-settings.png)

Images are captures rendered from the actual WPF controls. They do not show a user's desktop.

## Known Limitations

Windows 11 and Steam Deck LCD compatibility has not been confirmed. SteamOS and Linux are not supported. Physical vibration, physical XInput navigation, games and sleep/resume were not confirmed. Haptics may be unavailable when the HID device is busy. Controller input can also reach the active game. Exclusive fullscreen and input into elevated windows are not guaranteed. Builds are unsigned. The Native HID path was confirmed on OLED Windows 10 using the preceding build; no additional functional tests were run for this packaging.

## Build

On Windows with the .NET 10 SDK and NSIS 3.13, run `./build-release.ps1 -Makensis makensis`. Outputs are in dist/. Check downloads against SHA256SUMS.txt. See [third-party notices](THIRD-PARTY-NOTICES.md). Project code is licensed under [MIT](LICENSE). Deck Keyboard is independent and unaffiliated with Valve or Microsoft.
