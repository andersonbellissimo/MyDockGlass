# MyDockGlass

[Português](README.md) | **English**

A dock for Windows 11 inspired by macOS, with a top bar and an app grid, in a single `.exe` with no installer and no dependencies.

![Dock magnifying an icon](docs/dock.png)

![App grid with a folder](docs/grade.png)

![Settings window](docs/ajustes.png)

The screenshots show the Portuguese interface. The app is also available in English and seven other languages.

## Download

1. Download `MyDockGlass.exe` from the [Releases page](https://github.com/andersonbellissimo/MyDockGlass/releases/latest).
2. Put it in a folder of your own, because the settings are stored in a file next to it.
3. Double-click it. The Windows taskbar stays in place until you choose to hide it in the settings.

**Windows may show a warning.** The app is not digitally signed, so SmartScreen may say "unknown publisher". If you trust the file, click **More info > Run anyway**. If Smart App Control is turned on in Windows 11, it may block the app without offering that option.

To check that your file is the one that was published, compare its SHA-256 with the one in the release:

```powershell
Get-FileHash .\MyDockGlass.exe
```

Prefer not to run a prebuilt `.exe`? [Build it from source](#build-from-source).

## Requirements

- **64-bit Windows 11.** Built and tested on version 24H2, with one monitor.
- **Windows 10:** not tested. It may open, but some effects and buttons depend on Windows 11.
- **Multiple monitors:** the Dock and the top bar appear only on the main one.

## Quitting and getting the Windows taskbar back

Quit from **Settings > General > Quit**. The Windows taskbar comes back as it was.

> **Is the Windows taskbar gone?** This can happen if MyDockGlass is force-closed while the taskbar is hidden. Open MyDockGlass again and quit it from the settings, or restart the computer.

## Features

- **Dock:** zoom on hover, rounded icons, a glass background with the colors of your wallpaper, open apps and the Recycle Bin.
- **Previews:** rest the mouse on an open app to see its window live.
- **Top bar:** active app, CPU and memory, network, battery, search and clock.
- **Panels:** a calendar under the clock, plus network, Bluetooth, volume and brightness controls. Brightness appears only on screens that support it, such as laptop displays.
- **App grid:** your programs in full screen, with search and folders. Built-in Windows tools and shortcuts to removed programs are left out.
- **Settings:** one window to change everything, with instant effect.
- **Languages:** Portuguese, English, Spanish, French, German, Italian, Russian, Simplified Chinese and Japanese. It follows the Windows language or the one you pick in Settings > General. Translations have not been reviewed by native speakers yet, so corrections are welcome.

MyDockGlass does not access the internet or send any data.

## How to use it

| To | Do this |
| --- | --- |
| Open the settings | Open `MyDockGlass.exe` again or right-click the Dock background |
| Bring back a hidden Dock | Move the mouse to the bottom edge of the screen |
| Open or close the app grid | Click the first icon in the Dock |
| Pin an app | In the app grid, right-click the app and choose **Add to Dock** |
| Create a folder | In the app grid, drag one app onto another and type a name |
| Take an app out of a folder | Drag it outside the folder |
| Start with Windows instead of the taskbar | **Settings > General**, the option below the language |
| See the calendar | Click the clock in the top bar |
| Change sound, network or Bluetooth | Click the network or controls icon in the top bar |
| Reorder icons | Drag the pinned icons or use **Settings > Apps in Dock** |
| Open another window of an app | Middle-click its icon |

### Where files are stored

Settings are stored in `mydockglass.ini`, next to the `.exe`. When you turn on starting with Windows, the app copies itself to `%LOCALAPPDATA%\Programs\MyDockGlass` and runs from there.

- **Update that copy:** in the folder of the new `.exe`, run `.\MyDockGlass.exe --instalar`. Your settings are kept, but the command also turns on starting with Windows and hides the taskbar.
- **Remove:** turn off starting with Windows in the settings, quit MyDockGlass, then delete the `.exe` and that folder.

## Build from source

You don't need to install anything: the script uses the compiler that ships with Windows. In PowerShell, inside the project folder:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This creates `MyDockGlass.exe`. The [contribution guide](CONTRIBUTING.md) and the [changelog](CHANGELOG.md) are in Portuguese, but issues and pull requests in English are welcome.

| File | Contents |
| --- | --- |
| `src/Core.cs` | Windows functions, settings file, icons, window list and startup |
| `src/Dock.cs` | Dock: zoom, clicks, dragging and menus |
| `src/Glass.cs` | Glass background based on the wallpaper |
| `src/AppGrid.cs` | App grid: search, folders, dragging and animation |
| `src/Lang.cs` | Interface text and translations |
| `src/Flyouts.cs` | Calendar and control panels |
| `src/Panels.cs` | Previews, top bar and tests |
| `src/Settings.cs` | Settings window |

## License

[MIT](LICENSE). This is an independent project, not affiliated with Apple or Microsoft. macOS and Windows are trademarks of their respective owners.
