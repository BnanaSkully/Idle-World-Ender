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

        [MenuItem("World Ender/Dev/Delete save file")]
        public static void DeleteSave()
        {
            SaveSystem.DeleteSave();
            Debug.Log("World Ender: save deleted (" + Application.persistentDataPath + ")");
        }
    }
}
