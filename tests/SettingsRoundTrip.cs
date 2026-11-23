using System;
using System.IO;

namespace GlassOverlay.Tests
{
    // Saves menu values, changes them, loads them back and checks they match. Run via test.cmd.
    internal static class SettingsRoundTrip
    {
        static int failures;

        static int Main()
        {
            string path = Path.Combine(Path.GetTempPath(), "overlay-test-" + Guid.NewGuid().ToString("N") + ".ini");
            try
            {
                var menu = new Menu();
                new Features(menu, new Widgets());
                var show = Find<Toggle>(menu, "Show");
                var size = Find<Slider>(menu, "Size");
                var style = Find<Choice>(menu, "Style");
                var theme = Find<Choice>(menu, "Theme");
                var section = Find<Section>(menu, "Session");

                show.On = false; size.Value = 14; style.Index = 2; theme.Change(1); section.Collapsed = true;
                var saved = new System.Collections.Generic.Dictionary<string, string>();
                menu.Export(saved);
                SettingsFile.Write(path, saved);

                var fresh = new Menu();
                new Features(fresh, new Widgets());
                Theme.Current = Theme.Dark;
                fresh.Import(SettingsFile.Read(path));

                Check(!Find<Toggle>(fresh, "Show").On, "toggle restored");
                Check(Find<Slider>(fresh, "Size").Value == 14, "slider restored");
                Check(Find<Choice>(fresh, "Style").Text == "Circle", "choice restored");
                Check(Find<Section>(fresh, "Session").Collapsed, "section restored");
                Check(Theme.Current == Theme.Light, "Changed callback runs on load");

                var widgets = new Widgets();
                var win = widgets.Window("Stats", -20, 64);
                win.Position = new System.Drawing.PointF(300, 200);
                var wv = new System.Collections.Generic.Dictionary<string, string>();
                widgets.Export(wv);
                var widgets2 = new Widgets();
                var win2 = widgets2.Window("Stats", -20, 64);
                widgets2.Import(wv);
                Check(win2.Position.X == 300 && win2.Position.Y == 200, "window position restored");

                var quiet = new Menu();
                new Features(quiet, new Widgets());
                int events = 0;
                quiet.ItemChanged += it => events++;
                quiet.Import(SettingsFile.Read(path));
                Check(events == 0, "loading settings fires no change events");
                Find<Toggle>(quiet, "Show").Change(1);
                Check(events == 1, "user change fires one event");

                File.WriteAllText(path, "garbage\nCrosshair/Size=abc\nCrosshair/Style=Nope\n");
                var broken = new Menu();
                new Features(broken, new Widgets());
                broken.Import(SettingsFile.Read(path));
                Check(Find<Slider>(broken, "Size").Value == 8, "bad number ignored");
                Check(Find<Choice>(broken, "Style").Text == "Dot", "unknown option ignored");
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }

            Console.WriteLine(failures == 0 ? "PASS" : failures + " FAILED");
            return failures == 0 ? 0 : 1;
        }

        static T Find<T>(Menu menu, string label) where T : MenuItem
        {
            foreach (var it in menu.Items)
                if (it.Label == label && it is T) return (T)it;
            throw new InvalidOperationException("No entry " + label);
        }

        static void Check(bool ok, string name)
        {
            Console.WriteLine((ok ? "ok    " : "FAIL  ") + name);
            if (!ok) failures++;
        }
    }
}
