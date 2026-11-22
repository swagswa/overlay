# Overlay

Minimal, click-through overlay for Windows, drawn with GDI+ on a per-pixel-alpha layered window.
Flat dark and light themes, compact rows, collapsible sections, keyboard menu. Idles at ~0% CPU: it only redraws when something changes.

![Dark theme](docs/preview.png)

Inspired by [xCENTx/Simple-GDI-Overlay](https://github.com/xCENTx/Simple-GDI-Overlay), rewritten from scratch.

## Build and run

Needs only .NET Framework 4.x (preinstalled on Windows 10/11).

```
build.cmd
bin\Overlay.exe                     overlay on the primary screen
bin\Overlay.exe "Window Title"      overlay attached to that window
bin\Overlay.exe --preview out.png   render a preview frame (add --light for the light theme)
```

| Key | Action |
|-----|--------|
| Insert | show / hide menu |
| Up / Down | select |
| Left / Right | change value |
| Enter | toggle / press |
| End | quit |

## Add your own menu entry

Edit **`src/Features.cs`** only. Declare an entry in the constructor, then use its value in `Draw()`:

```csharp
readonly Toggle fps;                                  // 1. field

fps = menu.Toggle("FPS counter", false, Keys.F7);     // 2. constructor (hotkey optional)

if (fps.On) c.Text("60 FPS", c.S(24), c.S(70), 13f, c.T.Text);   // 3. Draw()
```

| Entry | Create | Read |
|-------|--------|------|
| Toggle | `menu.Toggle("Name", true, Keys.F5)` | `.On` |
| Slider | `menu.Slider("Name", min, max, value, step)` | `.Value` |
| Choice | `menu.Choice("Name", "A", "B", "C")` | `.Index`, `.Text` |
| Button | `menu.Button("Name", () => DoSomething())` | pill; `filled: true` for primary |
| Section | `menu.Section("Title")` | collapsible, `.Collapsed` |

Every entry has `Changed = () => { ... }` to react to a change.
Drawing helpers on `Canvas`: `Text`, `TextRight`, `TextCenter`, `Fill`, `Stroke`, `Circle`, `Ring`, `Line`, `Surface`; wrap sizes in `c.S()` so they scale on high-DPI screens.

## Project layout

| File | What |
|------|------|
| `src/Features.cs` | menu entries and what they draw (edit this) |
| `src/Ui/Theme.cs` | colors, sizes, fonts |
| `src/Ui/Menu.cs` | menu entry types, navigation, menu drawing |
| `src/Ui/Canvas.cs` | drawing helpers |
| `src/Core/OverlayWindow.cs` | layered window, window tracking, input, render loop |
| `src/Core/Native.cs` | Win32 imports |
