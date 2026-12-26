![Deck Keyboard — Your Deck. Your Keys. Your Rules.](docs/banner.png)

**No Steam. No extra tools. Just your Deck.**

Standalone on-screen keyboard for Steam Deck running Windows, featuring customizable themes, controller navigation and haptic feedback.

[Русский README](README.ru.md) · [Changelog](CHANGELOG.md)

## Two ways to open it

- **Native HID:** hold **L5 + R5 + R4**. Release all three before the next toggle. Tested on **Steam Deck OLED with Windows 10**, with Steam fully closed.
- **Steam Input / Ctrl+Alt+K:** press **Ctrl+Alt+K** or open the keyboard from the tray. This is the default and remains available in Native HID mode. While Steam is running, the app leaves the existing Steam Input profile in charge.

![Deck Keyboard in Candy theme](docs/keyboard.png)

## Install and use

Choose the per-user **Setup EXE**, with optional sign-in startup, or extract **Portable ZIP** and run **DeckKeyboard.exe**. Exit an older instance from the tray before upgrading. In the tray, open **Physical buttons**, select **Native HID**, choose the rear buttons and save. The diagram highlights buttons as they are pressed. Use Windows Apps to uninstall a Setup installation. User settings are kept in the application data directory.

The bundled runtime targets Windows x64. Confirmed device: Steam Deck OLED, Windows 10 22H2. Windows 11 hardware compatibility has not been verified.

## Features

- Russian and English layouts, two symbol pages and language-preserving return to letters.
- Six themes: Deck Classic, Candy, OLED Black, Cyberpunk, Retro 90s and Neon Purple. Custom colors, opacity, corners, shadow and glow, with JSON import/export.
- Tray controls, optional Windows startup and controller navigation through XInput when available.
- Optional adjustable HID haptics, including an impulse test and stronger feedback for Enter, Backspace and Space.

![Theme gallery from the actual WPF UI](docs/themes.png)

[Numbers and punctuation](docs/numbers.png) · [Extended symbols](docs/extended.png) · [Haptics settings](docs/haptics-settings.png)

Images are captures rendered from the actual WPF controls. They do not show a user's desktop.

## Known Limitations

Physical vibration, physical XInput navigation, games and sleep/resume were not confirmed. Haptics may be unavailable when the HID device is busy. Controller input can also reach the active game. Exclusive fullscreen and input into elevated windows are not guaranteed. Builds are unsigned. The Native HID path was confirmed on OLED Windows 10 using the preceding build; no additional functional tests were run for this packaging.

## Build

On Windows with the .NET 10 SDK and NSIS 3.13, run `./build-release.ps1 -Makensis makensis`. Outputs are in dist/. Check downloads against SHA256SUMS.txt. See [third-party notices](THIRD-PARTY-NOTICES.md). Project code is licensed under [MIT](LICENSE). Deck Keyboard is independent and unaffiliated with Valve or Microsoft.

