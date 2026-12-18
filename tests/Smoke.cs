// Compile alongside the actual mod sources, using a synthetic game API.
// The real Harmony and Json.NET libraries are resolved from the local installation.
using System;
using System.IO;
using System.Runtime.CompilerServices;
using Kingmaker.Localization;
using Kingmaker.UI.MVVM._VM.Dialog.Dialog;
using UnityModManagerNet;

namespace UnityEngine { public static class Application { public static string dataPath; } }
namespace Kingmaker.Localization.Shared { public enum Locale { zhCN, enGB } }
namespace Kingmaker.Localization
{
    public class Pack
    {
        public string Value;
        public string GetText(string key, bool required) { return Value; }
    }
    public static class LocalizationManager
    {
        public static Shared.Locale CurrentLocale;
        public static Pack SoundPack = new Pack();
        public static Pack CurrentPack = new Pack();
    }
}
namespace Kingmaker
{
    public class Line { public string Key; public object Shared; }
    public class Cue { public Line Text = new Line(); }
    public class Controller { public Cue CurrentCue = new Cue(); }
    public class Game
    {
        public static Game Instance = new Game();
        public Controller DialogController = new Controller();
    }
}
namespace Kingmaker.TextTools
{
    public static class TextTemplateEngine
    {
        public static string Process(string s) { return s.Replace("{name}", "Alex"); }
    }
}
namespace Kingmaker.UI.MVVM._VM.Dialog.Dialog
{
    public class CueVM
    {
        public string BaseText = "你好";
        public string CueText { get { return GetCueText(); } }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private string GetCueText() { return "NPC: " + BaseText; }
    }
}
namespace UnityModManagerNet
{
    public class UnityModManager
    {
        public class ModEntry
        {
            public string Path;
            public bool Active = true;
            public Func<ModEntry, bool, bool> OnToggle;
            public ModEntry Info { get { return this; } }
            public string Id = "WrathLingua";
            public ModEntry Logger { get { return this; } }
            public void Error(string text) { Console.WriteLine(text); }
            public void Log(string text) { Console.WriteLine(text); }
        }
    }
}
class Smoke
{
    private static void Require(bool value, string name)
    {
        if (!value) throw new Exception("Failed: " + name);
    }

    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (sender, e) => {
            var name = new System.Reflection.AssemblyName(e.Name).Name;
            if (name != "0Harmony" && name != "Newtonsoft.Json") return null;
            return System.Reflection.Assembly.LoadFrom(Path.Combine(args[0], name + ".dll"));
        };
        UnityEngine.Application.dataPath = Directory.GetParent(args[0]).FullName;
        Run(args[1]);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run(string folder)
    {
        var entry = new UnityModManager.ModEntry { Path = folder };
        Require(WrathLingua.Main.Load(entry), "load");
        var vm = new CueVM();
        var text = Kingmaker.Game.Instance.DialogController.CurrentCue.Text;
        var dict = (System.Collections.Generic.Dictionary<string, string[]>)
            typeof(WrathLingua.Main).GetField("lines",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
        Require(dict.Count > 0, "catalog");
        string cn = "你好", shown = "NPC: " + cn;
        LocalizationManager.CurrentPack.Value = cn;
        LocalizationManager.SoundPack.Value = "v";
        var row = new[] { "v", WrathLingua.Dialogue.Hash(System.Text.Encoding.UTF8.GetBytes(cn)), "Hi {name}" };
        dict.Clear();
        dict.Add("key", row);
        text.Key = "key";
        string expected = shown + "\n<size=88%>Hi Alex</size>";
        Require(vm.CueText == expected && vm.CueText == expected, "voiced");
        Require(WrathLingua.Dialogue.Append(expected, cn, row, "v", cn,
            Kingmaker.TextTools.TextTemplateEngine.Process) == expected, "idempotent");
        text.Key = "silent";
        Require(vm.CueText == shown, "silent");
        text.Key = "key";
        text.Shared = new object();
        Require(vm.CueText == shown, "shared");
        text.Shared = null;
        LocalizationManager.SoundPack.Value = "other";
        Require(vm.CueText == shown, "changed sound");
        LocalizationManager.SoundPack.Value = "v";
        LocalizationManager.CurrentPack.Value = "changed";
        Require(vm.CueText == shown, "changed translation");
        LocalizationManager.CurrentPack.Value = cn;
        LocalizationManager.CurrentLocale = Kingmaker.Localization.Shared.Locale.enGB;
        Require(vm.CueText == shown, "wrong locale");
        LocalizationManager.CurrentLocale = Kingmaker.Localization.Shared.Locale.zhCN;
        entry.Active = false;
        Require(vm.CueText == shown, "disabled");
        entry.Active = true;
        Require(vm.CueText == expected, "enabled");
        row[2] = "{unsupported}";
        Require(vm.CueText == shown, "invalid template");
        try {
            WrathLingua.Dialogue.CheckFile(Path.Combine(folder, "Voices.json"), "invalid");
            throw new Exception("Incorrect hash accepted");
        } catch (InvalidDataException) { }
        Console.WriteLine("Harmony smoke tests passed.");
    }
}
