using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Localization;
using Kingmaker.Localization.Shared;
using Kingmaker.TextTools;
using Kingmaker.UI.MVVM._VM.Dialog.Dialog;
using Newtonsoft.Json;
using UnityModManagerNet;

namespace WrathLingua
{
    public static class Main
    {
        private static Dictionary<string, string[]> lines;
        private static UnityModManager.ModEntry mod;
        private static bool failed;

        public static bool Load(UnityModManager.ModEntry entry)
        {
            mod = entry;
            try
            {
                string data = UnityEngine.Application.dataPath;
                string assets = Path.Combine(data, "StreamingAssets");
                string languages = Path.Combine(assets, "Localization");
                Dialogue.CheckFile(Path.Combine(assets, "Version.info"), Build.Version);
                Dialogue.CheckFile(Path.Combine(data, "Managed", "Assembly-CSharp.dll"), Build.Game);
                Dialogue.CheckFile(Path.Combine(languages, "zhCN.json"), Build.Chinese);
                Dialogue.CheckFile(Path.Combine(languages, "enGB.json"), Build.English);
                Dialogue.CheckFile(Path.Combine(languages, "Sound.json"), Build.Sound);
                var bytes = File.ReadAllBytes(Path.Combine(entry.Path, "Voices.json"));
                if (Dialogue.Hash(bytes) != Build.Voices)
                    throw new InvalidDataException("Changed Voices.json");
                lines = JsonConvert.DeserializeObject<Dictionary<string, string[]>>(
                    System.Text.Encoding.UTF8.GetString(bytes));
                if (lines == null || lines.Count == 0) throw new InvalidDataException("Empty index");

                var target = AccessTools.DeclaredMethod(typeof(CueVM), "GetCueText", Type.EmptyTypes);
                if (target == null || target.ReturnType != typeof(string))
                    throw new MissingMethodException("CueVM.GetCueText");
                var harmony = new Harmony(entry.Info.Id);
                harmony.Patch(target,
                    postfix: new HarmonyMethod(typeof(Main), "AfterCueText"));
#if SMOKE
                entry.OnToggle = (m, enabled) => true;
#else
                Study.Install(entry, harmony);
#endif
                entry.Logger.Log("Ready: " + lines.Count + " voice entries (zhCN only).");
                return true;
            }
            catch (Exception ex)
            {
                failed = true;
                entry.Logger.Error("Disabled. Check build and local files. " +
                    ex.GetType().Name + (ex is InvalidDataException ? " " + ex.Message : ""));
                return false;
            }
        }

        private static void AfterCueText(CueVM __instance, ref string __result)
        {
            if (failed || !mod.Active) return;
            try
            {
                if (LocalizationManager.CurrentLocale != Locale.zhCN ||
                    LocalizationManager.SoundPack == null || LocalizationManager.CurrentPack == null)
                    return;
                var cue = Game.Instance.DialogController.CurrentCue;
                if (cue == null || cue.Text == null || cue.Text.Shared != null) return;
                var key = cue.Text.Key;
                string[] row;
                if (String.IsNullOrEmpty(key) || !lines.TryGetValue(key, out row)) return;

                string previous = __result;
                __result = Dialogue.Append(previous, __instance.BaseText, row,
                    LocalizationManager.SoundPack.GetText(key, false),
                    LocalizationManager.CurrentPack.GetText(key, false), TextTemplateEngine.Process);
#if !SMOKE
                if (__result != previous)
                    Study.Remember(key, previous, __instance.BaseText, __result);
#endif
            }
            catch (Exception ex)
            {
                failed = true;
                mod.Logger.Error("Keeping original lines for this session: " + ex.GetType().Name);
            }
        }
        internal static string[] Find(string key)
        {
            string[] row;
            return !failed && mod.Active && !String.IsNullOrEmpty(key) &&
                lines.TryGetValue(key, out row) ? row : null;
        }
    }
}
