using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Kingmaker;
using Kingmaker.UI;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Localization;
using Kingmaker.Localization.Shared;
using Kingmaker.TextTools;
using Kingmaker.UI.MVVM._VM.Bark;
using Kingmaker.UI.MVVM._VM.Dialog.Dialog;
using Kingmaker.UI.MVVM._PCView.Dialog.Dialog;
using Kingmaker.UI.MVVM._PCView.Subtitle;
using Kingmaker.UI._ConsoleUI.Overtips;
using TMPro;
using UnityEngine;
using UnityModManagerNet;

namespace WrathLingua
{
    public class Preferences : UnityModManager.ModSettings
    {
        public bool EnglishFirst = false;
        public bool Hover = true;
        public bool Replay = true;
        public int Scope = 1;
        public bool Answers = false;
        public bool Banter = true;
        public bool Bubbles = true;
        public bool Subtitles = true;
        public bool Reverse = false;
        public bool EnglishUI = false;
        public int ChineseSize = 100;
        public int EnglishSize = 88;
        public override void Save(UnityModManager.ModEntry entry) { Save(this, entry); }
    }

    internal static partial class Study
    {
        static Preferences prefs;
        static UnityModManager.ModEntry entry;
        static readonly FieldInfo voiceField = AccessTools.Field(typeof(DialogVM), "m_CurrentVoiceOver");
        static readonly FieldInfo subtitleVoice = AccessTools.Field(typeof(BarkVM), "m_VoiceOverStatus");
        static readonly ConditionalWeakTable<VoiceOverStatus, LocalizedString> spoken =
            new ConditionalWeakTable<VoiceOverStatus, LocalizedString>();
        static readonly List<Line> visible = new List<Line>();
        static DialogVM dialog;
        static Line recent;
        static bool warned;
        static float nextHover;
        [ThreadStatic] static Playback pending;
        sealed class Playback { public LocalizedString Text; public VoiceOverStatus Status; }

        // Keep the game's original markup intact, including speaker and skill checks.
        internal sealed class Line
        {
            public TMP_Text Label;
            public string Key, Original, Body, Current;
            public int Start;
            public bool IsDialog, Voiced, IsAnswer, IsBanter, IsSubtitle;
            public string English;
            public int Stamp = -1;
            public string Format(bool enabled)
            {
                bool show = IsDialog ? prefs.Scope == 2 || (prefs.Scope == 1 && Voiced) :
                    IsAnswer ? prefs.Answers : IsBanter ? prefs.Banter : IsSubtitle ? prefs.Subtitles : prefs.Bubbles;
                bool reveal = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
                bool solo = prefs.EnglishFirst && !reveal;
                int mode = !enabled || !show ? 0 : solo ? 1 : prefs.Reverse ? 2 : 3;
                int stamp = mode*1000000 + prefs.EnglishSize*1000 + prefs.ChineseSize;
                if (stamp == Stamp) return Current;
                Stamp = stamp;
                string output = Original;
                if (mode != 0) {
                    string cn = Sized(Body, prefs.ChineseSize);
                    string en = Sized(English, prefs.EnglishSize);
                    string body = mode==1 ? en : mode==2 ? en+"\n"+cn : cn+"\n"+en;
                    int index = Original.LastIndexOf(Body, StringComparison.Ordinal);
                    if (index >= 0) output = Original.Remove(index, Body.Length).Insert(index, body);
                }
                Start = mode == 0 ? -1 : output.LastIndexOf(English,StringComparison.Ordinal);
                return Current = output;
            }
            static string Sized(string text, int size)
            {
                return size==100 ? text : "<size="+size+"%>"+text+"</size>";
            }
            public void Render(bool enabled)
            {
                if (!Label || Label.text != Current) return;
                string output = Format(enabled);
                if (output != Label.text) Label.text = output;
            }
        }

        static Line Create(string key, string shown, string body, string full)
        {
            const string marker = "\n<size=88%>";
            string english = full.Substring(shown.Length + marker.Length,
                full.Length - shown.Length - marker.Length - "</size>".Length);
            return new Line { Key=key, Original=shown, Body=body, English=english };
        }

        internal static string Remember(string key, string shown, string body, string full, bool voiced)
        {
            recent = Create(key, shown, body, full);
            recent.IsDialog = true;
            recent.Voiced = voiced;
            return recent.Format(true);
        }

        static void Hook(Harmony h, Type type, string method, string callback)
        {
            var original = AccessTools.DeclaredMethod(type, method);
            if (original == null) throw new MissingMethodException(type.Name, method);
            h.Patch(original, postfix:new HarmonyMethod(typeof(Study), callback));
        }

        public static void Install(UnityModManager.ModEntry mod, Harmony h)
        {
            entry = mod;
            prefs = UnityModManager.ModSettings.Load<Preferences>(mod);
            Normalize();
            try { Lookup.Load(Path.Combine(mod.Path, "Words.json")); }
            catch (Exception e) { mod.Logger.Error("Lookup unavailable: " + e.GetType().Name); }
            Hook(h, typeof(LocalizedString), "PlayVoiceOver", "Spoken");
            // Fixed-duration barks omit the handle from the view model. Only use
            // a successful playback within this exact synchronous UI call.
            foreach (string method in new[] { "Bark", "BarkSubtitle" }) {
                Type target = method == "Bark" ? typeof(EntityDataBase) : typeof(UnitEntityData);
                h.Patch(AccessTools.DeclaredMethod(typeof(UIAccess), method,
                    new[] {target,typeof(LocalizedString),typeof(float),typeof(bool)}),
                    prefix:new HarmonyMethod(typeof(Study),"BeginBark"),
                    finalizer:new HarmonyMethod(typeof(Study),"EndBark"));
            }
            Hook(h, typeof(DialogCueView), "BindViewImplementation", "Bound");
            Hook(h, typeof(DialogCueView), "DestroyViewImplementation", "Unbound");
            Hook(h, typeof(DialogAnswerView), "SetAnswer", "Answer");
            Hook(h, typeof(DialogAnswerView), "DestroyViewImplementation", "AnswerEnd");
            Hook(h, typeof(DialogVM), "HandleOnCueShow", "Shown");
            Hook(h, typeof(DialogVM), "DisposeCue", "Disposed");
            Hook(h, typeof(OvertipViewPartBark), "SetBarkData", "Bubble");
            Hook(h, typeof(OvertipViewPartBark), "Hide", "BubbleEnd");
            Hook(h, typeof(SubtitleView), "<BindViewImplementation>b__4_0", "Subtitle");
            mod.OnUpdate = Tick;
            mod.OnGUI = Settings;
            mod.OnSaveGUI = m => prefs.Save(m);
            mod.OnToggle = (m,on) => {
                foreach (var line in visible) line.Render(on);
                Lookup.Hide();
                return true;
            };
        }

        static void AnswerEnd(TextMeshProUGUI ___AnswerText) { Forget(___AnswerText); }

        static void Answer(BlueprintAnswer __0, TextMeshProUGUI ___AnswerText)
        {
            try {
                Forget(___AnswerText);
                if (__0 == null || __0.Text == null || __0.Text.Shared != null ||
                    LocalizationManager.CurrentLocale != Locale.zhCN) return;
                var key=__0.Text.Key;
                var row=Main.Find(key);
                if(row==null || !___AnswerText) return;
                string body=__0.DisplayText, shown=___AnswerText.text;
                string both=Dialogue.Append(shown,body,row,row[0],
                    LocalizationManager.CurrentPack.GetText(key,false),TextTemplateEngine.Process);
                if (both==shown) return;
                var line=Create(key,shown,body,both);
                line.IsAnswer=true;
                Track(___AnswerText,line);
            } catch (Exception e) { Warn(e); }
        }

        static void Warn(Exception e)
        {
            if (warned) return;
            warned = true;
            entry.Logger.Error("Study UI: " + e.GetType().Name + " " + e.StackTrace);
        }

        static void BeginBark(LocalizedString __1, out Playback __state)
        {
            __state = pending;
            pending = new Playback { Text=__1 };
        }

        static void EndBark(Playback __state) { pending = __state; }

        static void Spoken(LocalizedString __instance, VoiceOverStatus __result)
        {
            if (__result == null || !entry.Active) return;
            try {
                if (pending != null && ReferenceEquals(pending.Text,__instance)) pending.Status=__result;
                spoken.GetValue(__result, s => __instance);
            }
            catch (Exception e) { Warn(e); }
        }

        static void Shown(DialogVM __instance) { dialog = __instance; }
        static void Disposed(DialogVM __instance) { if (dialog == __instance) dialog = null; }

        static void Forget(TMP_Text label)
        {
            for (int i=visible.Count-1; i>=0; i--)
                if (!visible[i].Label || visible[i].Label == label) visible.RemoveAt(i);
            Lookup.Hide();
        }

        static void Track(TMP_Text label, Line line)
        {
            line.Label = label;
            line.Current = label.text;
            line.Stamp = -1;
            line.Render(entry.Active);
            visible.Add(line);
        }

        static void Bound(DialogCueView __instance)
        {
            try {
                var label = __instance.Text;
                Forget(label);
                if (recent != null && label && label.text == recent.Current)
                    Track(label, recent);
                recent = null;
            } catch (Exception e) { Warn(e); }
        }

        static void Unbound(DialogCueView __instance) { Forget(__instance.Text); }

        static void Bubble(EntityOvertipVM.BarkData __0, TextMeshProUGUI ___Text)
        {
            try { BindVoice(___Text, __0 == null ? null : __0.VoiceOverStatus, false); }
            catch (Exception e) { Warn(e); }
        }
        static void BubbleEnd(TextMeshProUGUI ___Text) { Forget(___Text); }
        static void Subtitle(BarkVM __0, TextMeshProUGUI ___m_SubtitleText)
        {
            try { BindVoice(___m_SubtitleText, __0 == null ? null :
                            (VoiceOverStatus)subtitleVoice.GetValue(__0),true); }
            catch (Exception e) { Warn(e); }
        }

        static void BindVoice(TMP_Text label, VoiceOverStatus status, bool subtitle)
        {
            Forget(label);
            LocalizedString text;
            if (status == null && pending != null) status = pending.Status;
            if (!label || status == null || LocalizationManager.CurrentLocale != Locale.zhCN ||
                 !spoken.TryGetValue(status, out text)) return;
            if (text.Shared != null) text = text.Shared.String;
            var key = text.Key;
            var row = Main.Find(key);
            if (row == null || row[0] == null) return;
            string original = label.text;
            string body = text;
            string full = Dialogue.Append(original, body, row, LocalizationManager.SoundPack.GetText(key,false),
                LocalizationManager.CurrentPack.GetText(key,false), TextTemplateEngine.Process);
            if (original == full) return;
            var line=Create(key,original,body,full);
            line.IsBanter=row[0].StartsWith("Banter_",StringComparison.Ordinal);
            line.IsSubtitle=subtitle;
            Track(label,line);
        }

        static void Replay(Line line)
        {
            if (dialog == null || !line.IsDialog || !line.Voiced || !line.Label.isActiveAndEnabled) return;
            var cue = Game.Instance.DialogController.CurrentCue;
            if (cue == null || cue.Text.Key != line.Key || Main.Find(line.Key) == null) return;
            // Use the same handle the game stops on the next line. No extra audio source.
            var current = (VoiceOverStatus)voiceField.GetValue(dialog);
            if (current == null) return;
            if (!current.IsEnded) current.Stop();
            var replay = cue.PlayVoiceOver();
            if (replay != null) {
                voiceField.SetValue(dialog, replay);
                entry.Logger.Log("Replayed current voice.");
            }
        }

        static void Tick(UnityModManager.ModEntry mod, float dt)
        {
            try {
                if (!mod.Active || !Application.isFocused || UnityModManager.UI.Instance.Opened) {
                    Lookup.Hide(); return;
                }
                if (Input.GetKeyDown(KeyCode.F6) &&
                    (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))) {
                    prefs.EnglishFirst = !prefs.EnglishFirst;
                    prefs.Save(mod);
                    mod.Logger.Log("English first: " + prefs.EnglishFirst);
                }
                bool replay = prefs.Replay && Input.GetKeyDown(KeyCode.F7);
                bool check = Time.unscaledTime >= nextHover;
                if (check) nextHover = Time.unscaledTime + 0.055f;
                bool hit = false;
                for (int i=visible.Count-1; i>=0; i--) {
                    Line line = visible[i];
                    if (!line.Label || line.Label.text != line.Current) { visible.RemoveAt(i); continue; }
                    if (!line.Label.isActiveAndEnabled) continue;
                    line.Render(true);
                    if (replay && line.IsDialog) { Replay(line); replay=false; }
                    if (check && prefs.Hover && !hit) hit = Lookup.Check(line);
                }
                if (check && !hit) Lookup.Hide();
            } catch (Exception e) { Warn(e); }
        }
    }
}
