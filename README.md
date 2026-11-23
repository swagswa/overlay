# Overlay

Minimal in-game overlay menu for Windows: toggles, sliders, choices and buttons you wire to your own code.
Flat dark/light themes, collapsible sections, hotkeys, settings saved between runs.
Click-through, follows the game window, hides when you alt-tab, idles at ~0% CPU.

![Dark theme](docs/preview.png)

Inspired by [xCENTx/Simple-GDI-Overlay](https://github.com/xCENTx/Simple-GDI-Overlay), rewritten from scratch.

## Quick start

Needs only .NET Framework 4.x (preinstalled on Windows 10/11). No Visual Studio required.

1. Open `src/Config.cs`, set your game: `TargetProcess = "MyGame.exe";`
2. Run `build.cmd`
3. Start `bin\Overlay.exe`, then the game (any order works)

| Key | Action |
|-----|--------|
| Insert | show / hide menu |
| Up / Down | select |
| Left / Right | change value, collapse/expand section |
| Enter | toggle / press |
| End | quit |
| per-entry hotkeys | work even when the menu is hidden |

Mouse works while the menu is open: click entries, drag sliders, scroll to change values, right-click a choice to go back, close button in the header. With the menu hidden, every click goes to the game. The overlay never takes focus from the game.

## Editing: you only need 3 files

| File | What you change there |
|------|-----------------------|
| `src/Features.cs` | menu entries and what they do |
| `src/Config.cs` | game window, menu/quit keys, settings file, show only when focused |
| `src/Ui/Theme.cs` | colors, sizes, fonts |

After any change run `build.cmd` again.

### Add a menu entry

In `src/Features.cs`: declare a field, create the entry in the constructor, use its value.

```csharp
readonly Toggle myFeature;                                   // 1. field

myFeature = menu.Toggle("My feature", false, Keys.F8);       // 2. constructor (hotkey optional)

public bool Update(float dt)                                 // 3a. logic that runs all the time
{
    if (myFeature.On) { /* your code, ~60 times per second */ }
    return false;
}

myFeature.Changed = () => { /* runs once on every change */ };   // 3b. or react to changes
```

| Entry | Create | Read |
|-------|--------|------|
| Section | `menu.Section("Title")` | collapsible; `collapsed: true` to start closed |
| Toggle | `menu.Toggle("Name", true, Keys.F5)` | `.On` |
| Slider | `menu.Slider("Name", min, max, value, step)` | `.Value` (set `.Format = "0.0"` for decimals) |
| Choice | `menu.Choice("Name", "A", "B", "C")` | `.Index`, `.Text` |
| Button | `menu.Button("Name", () => DoSomething())` | pill; `filled: true` for a primary button |

Entries appear in the menu in the order you create them.

### Widgets (ready-made windows)

Also in the `Features.cs` constructor. Remove a line to drop a widget, set `.Visible = false` to hide it,
or tie it to a menu toggle with `.ShowIf = () => toggle.On`.

```csharp
widgets.Watermark("My Overlay");                         // title + clock, top-right

var stats = widgets.Window("Stats", -20, 64);            // draggable window
stats.Line("Kills", () => kills.ToString());             // label + live value
stats.Line("Mode", () => mode.Text, () => enabled.On);   // dimmed while enabled.On is false
stats.Line("Any plain text");

widgets.Keybinds(menu, -20, 166);                        // lists every entry with a hotkey

var toasts = widgets.Notifications(menu);                // toast on every menu change
toasts.Show("Saved", "Profile 1");                       // or from your own code
```

Positions are in pixels from the top-left; negative values count from the right/bottom edge.
Windows can be dragged with the mouse while the menu is open; their positions are saved.
Own widget: subclass `Widget`, implement `Draw(Canvas c)`, add it with `widgets.Add(new MyWidget())`.

### Draw something on screen

`Draw(Canvas c)` in `Features.cs` runs on every redraw. `(0,0)` is the top-left corner of the game window.
Helpers: `c.Text`, `c.TextRight`, `c.TextCenter`, `c.Fill`, `c.Stroke`, `c.Circle`, `c.Ring`, `c.Line`, `c.Surface`.
Wrap sizes in `c.S()` so they scale on high-DPI screens. Colors of the current theme: `c.T.Text`, `c.T.TextDim`, ...

The overlay redraws after key presses and once per second. For smoother updates return `true` from `Update()`.

### Saved settings

Every value and window position is saved to `bin\overlay.ini` and restored on start. Keys look like `Crosshair/Size=8`,
so renaming a section or an entry resets that entry to its default. Delete the file to reset everything.

## Commands

```
build.cmd                              build bin\Overlay.exe
test.cmd                               run the settings tests
bin\Overlay.exe "Window Title"         attach to a window by title (overrides Config.cs)
bin\Overlay.exe --preview out.png      render a preview image (add --light for the light theme)
```

## Project layout

| Path | What |
|------|------|
| `src/Features.cs` | your menu entries, logic and drawing |
| `src/Config.cs` | general settings |
| `src/Ui/Theme.cs` | colors, sizes, fonts |
| `src/Ui/Menu.cs` | entry types, navigation, saving, menu drawing |
| `src/Ui/Canvas.cs` | drawing helpers |
| `src/Widgets/` | watermark, info window, keybind list, notifications |
| `src/Core/OverlayWindow.cs` | layered window, game window tracking, input, render loop |
| `src/Core/SettingsFile.cs` | overlay.ini reading/writing |
| `src/Core/Native.cs` | Win32 imports |
| `tests/` | settings round-trip test |
