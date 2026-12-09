using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace WorldEnder.EditorTools
{
    /// <summary>Small Editor helpers for testing.</summary>
    public static class DevTools
    {
        [MenuItem("World Ender/Dev/Keep Editor ticking in background")]
        public static void KeepTicking()
        {
            PlayerSettings.runInBackground = true;
            var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Unity.Pipeline.Editor.Commands.AutoTickCommand")).FirstOrDefault(x => x != null);
            var m = t?.GetMethod("Set", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (m == null) { Debug.Log("World Ender: pipeline auto-tick not available; runInBackground is on."); return; }
            var args = new object[] { true, 33, true, null };
            m.Invoke(null, args);
            Debug.Log("World Ender: auto-tick " + args[3]);
        }

        static bool driving;

        /// <summary>For automated testing with the Editor in the background: steps Play mode one frame per Editor update.</summary>
        [MenuItem("World Ender/Dev/Drive Play mode frames (background testing)")]
        public static void DriveFrames()
        {
            driving = !driving;
            EditorApplication.update -= Pump;
            if (driving) EditorApplication.update += Pump;
            Debug.Log("World Ender: frame driving " + (driving ? "on" : "off"));
        }

        static void Pump()
        {
            if (!EditorApplication.isPlaying) return;
            EditorApplication.Step();
        }

        /// <summary>Adds a 1080x1920 portrait size to the Game view and selects it, so Play looks like a phone.</summary>
        [MenuItem("World Ender/Dev/Game view: phone portrait 1080x1920")]
        public static void PhoneGameView()
        {
            try
            {
                var asm = typeof(Editor).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
                var group = sizesType.GetMethod("GetGroup").Invoke(single, new object[] { (int)sizesType.GetProperty("currentGroupType").GetValue(single) });
                var groupType = group.GetType();
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var sizeKind = asm.GetType("UnityEditor.GameViewSizeType");
                int count = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
                int index = -1;
                for (int i = 0; i < count; i++)
                {
                    var gs = groupType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                    if ((int)sizeType.GetProperty("width").GetValue(gs) == 1080 && (int)sizeType.GetProperty("height").GetValue(gs) == 1920) { index = i; break; }
                }
                if (index < 0)
                {
                    var ctor = sizeType.GetConstructor(new[] { sizeKind, typeof(int), typeof(int), typeof(string) });
                    var newSize = ctor.Invoke(new object[] { Enum.Parse(sizeKind, "FixedResolution"), 1080, 1920, "Phone portrait" });
                    groupType.GetMethod("AddCustomSize").Invoke(group, new[] { newSize });
                    index = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null) - 1;
                }
                var gvType = asm.GetType("UnityEditor.GameView");
                foreach (var gv in Resources.FindObjectsOfTypeAll(gvType))
                {
                    var prop = gvType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (prop != null) prop.SetValue(gv, index);
                    else gvType.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(gv, new object[] { index, null });
                    ((EditorWindow)gv).Repaint();
                }
                Debug.Log("World Ender: Game view set to 1080x1920 portrait");
            }
            catch (Exception e) { Debug.LogWarning("World Ender: couldn't set the Game view size (" + e.Message + "). Pick 1080x1920 in the Game view's size menu."); }
        }

        [MenuItem("World Ender/Dev/Delete save file")]
        public static void DeleteSave()
        {
            SaveSystem.DeleteSave();
            Debug.Log("World Ender: save deleted (" + Application.persistentDataPath + ")");
        }
    }
}
