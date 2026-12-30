using Duskward.Hero3D;
using UnityEditor;

namespace CodeBase.Editor
{
    // Turns the 3D hero experiment on or off for this machine only (EditorPrefs, not the project).
    // It takes effect when the hero is next created, e.g. on the next combat node.
    public static class Hero3DPreviewMenu
    {
        private const string MenuPath = "Tools/Duskward/3D hero preview";

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            bool on = !EditorPrefs.GetBool(Hero3DPreview.EnabledKey, false);
            EditorPrefs.SetBool(Hero3DPreview.EnabledKey, on);
            UnityEngine.Debug.Log(on
                ? "3D hero preview is on. Start a run (or enter the next combat node); F8 swaps 2D and 3D."
                : "3D hero preview is off.");
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, EditorPrefs.GetBool(Hero3DPreview.EnabledKey, false));
            return true;
        }
    }
}
