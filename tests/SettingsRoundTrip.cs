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
                new Features(menu);
                var show = Find<Toggle>(menu, "Show");
                var size = Find<Slider>(menu, "Size");
                var style = Find<Choice>(menu, "Style");
                var theme = Find<Choice>(menu, "Theme");
                var section = Find<Section>(menu, "Session");

                show.On = false; size.Value = 14; style.Index = 2; theme.Change(1); section.Collapsed = true;
                menu.SaveTo(path);

                var fresh = new Menu();
                new Features(fresh);
                Theme.Current = Theme.Dark;
                fresh.LoadFrom(path);

                Check(!Find<Toggle>(fresh, "Show").On, "toggle restored");
                Check(Find<Slider>(fresh, "Size").Value == 14, "slider restored");
                Check(Find<Choice>(fresh, "Style").Text == "Circle", "choice restored");
                Check(Find<Section>(fresh, "Session").Collapsed, "section restored");
                Check(Theme.Current == Theme.Light, "Changed callback runs on load");

                File.WriteAllText(path, "garbage\nCrosshair/Size=abc\nCrosshair/Style=Nope\n");
                var broken = new Menu();
                new Features(broken);
                broken.LoadFrom(path);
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
