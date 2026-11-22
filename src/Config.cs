using System.Windows.Forms;

namespace GlassOverlay
{
    // ======================================================================
    //  General settings. Change, rebuild (build.cmd), done.
    // ======================================================================
    internal static class Config
    {
        // Which window to sit on top of. Process name is the most reliable option.
        // Leave both null to cover the whole primary screen.
        public static string TargetProcess = null;   // e.g. "MyGame.exe"
        public static string TargetTitle = null;     // e.g. "My Game" (exact window title)

        // Hide the overlay and ignore its keys while another window is in front.
        public static bool OnlyWhenTargetFocused = true;

        // Keys
        public static Keys MenuKey = Keys.Insert;    // show / hide menu
        public static Keys QuitKey = Keys.End;       // close the overlay

        // Menu values are saved here, next to the exe. Set to null to disable saving.
        public static string SettingsFile = "overlay.ini";
    }
}
