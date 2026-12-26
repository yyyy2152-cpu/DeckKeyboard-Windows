# Third-party notices and artwork

- The portable Windows executable bundles Microsoft .NET and Windows Desktop Runtime packages. Their accompanying license and third-party notice texts are under [licenses/](licenses/). Build-time package metadata identifies their versions.
- The installer is generated with NSIS 3.13 and uses zlib compression. See [NSIS COPYING](licenses/NSIS-COPYING.txt). NSIS is a build tool, and its compiler is excluded from distribution.
- Steam Deck report field definitions were checked against [SDL's Steam Controller header](https://github.com/libsdl-org/SDL/blob/main/src/joystick/hidapi/steam/controller_structs.h). Deck Keyboard uses its own Windows HID implementation, and includes no SDL binary or source file.
- The logo, ICO and banner derive from project artwork generated with ChatGPT ImageGen. The project maintainer approved public redistribution with the application, installer and source repository. The Windows logo was excluded from the published artwork. The project code is licensed separately under MIT.
- Steam Deck and Steam are Valve names. Windows is a Microsoft name. Deck Keyboard is an independent project with no affiliation with Valve or Microsoft.
