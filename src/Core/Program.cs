using System;
using System.Windows.Forms;

namespace GlassOverlay
{
    internal static class Program
    {
        // Usage:
        //   Overlay.exe                          overlay on the primary screen
        //   Overlay.exe "Window Title"           overlay attached to that window's client area
        //   Overlay.exe --preview out.png        render a static preview frame and exit
        //   Overlay.exe --preview out.png --light same, light theme
        [STAThread]
        static int Main(string[] args)
        {
            Native.SetProcessDPIAware();

            string preview = null, title = null;
            bool light = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--preview" && i + 1 < args.Length) preview = args[++i];
                else if (args[i] == "--light") light = true;
                else if (!args[i].StartsWith("--")) title = args[i];
            }

            if (preview != null)
            {
                Preview.Render(preview, light);
                return 0;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new OverlayWindow(title));
            return 0;
        }
    }
}
