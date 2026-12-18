using UnityEngine;
using UnityModManagerNet;

namespace WrathLingua
{
    internal static partial class Study
    {
        static Font uiFont;
        static GUIStyle button, selected, label, heading;
        static string T(string zh,string en) { return prefs.EnglishUI ? en : zh; }

        static void Normalize()
        {
            prefs.Scope=Mathf.Clamp(prefs.Scope,0,2);
            prefs.EnglishSize=Mathf.Clamp(prefs.EnglishSize,70,120);
            prefs.ChineseSize=Mathf.Clamp(prefs.ChineseSize,80,120);
        }

        static void Styles()
        {
            if(uiFont && button!=null) return;
            uiFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},16);
            button=new GUIStyle(GUI.skin.button){font=uiFont,fontSize=15,fixedHeight=32};
            selected=new GUIStyle(button){fontStyle=FontStyle.Bold};
            selected.normal.textColor=new Color(.56f,1f,.79f);
            label=new GUIStyle(GUI.skin.label){font=uiFont,fontSize=15,alignment=TextAnchor.MiddleLeft};
            heading=new GUIStyle(label){fontStyle=FontStyle.Bold,fontSize=16};
            heading.normal.textColor=new Color(1f,.83f,.49f);
        }

        static bool Choice(string name,bool active)
        {
            return GUILayout.Button((active?"✓  ":"")+name,active?selected:button);
        }
        static bool Switch(string name,bool value)
        {
            return Choice(name,value) ? !value : value;
        }
        static int Scale(string title,int current,int min)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(title,label,GUILayout.Width(125));
            GUILayout.Space(8);
            int n=Mathf.RoundToInt(GUILayout.HorizontalSlider(current,min,120));
            GUILayout.Label(n+"%",label,GUILayout.Width(55));
            GUILayout.EndHorizontal();
            return n;
        }

        static void Settings(UnityModManager.ModEntry mod)
        {
            Styles();
            GUILayout.BeginVertical(GUI.skin.box,GUILayout.MaxWidth(760));
            GUILayout.BeginHorizontal();
            GUILayout.Label(T("双语对白    /    显示范围","Bilingual dialogue    /    Coverage"),heading);
            if(GUILayout.Button(T("English","简体中文"),button,GUILayout.Width(105)))
                prefs.EnglishUI=!prefs.EnglishUI;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if(Choice(T("原文","Original"),prefs.Scope==0)) prefs.Scope=0;
            if(Choice(T("仅有配音","Voiced only"),prefs.Scope==1)) prefs.Scope=1;
            if(Choice(T("全部对白","All dialogue"),prefs.Scope==2)) prefs.Scope=2;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            prefs.Answers=Switch(T("玩家选项","Player answers"),prefs.Answers);
            prefs.Banter=Switch(T("队友闲聊","Banter"),prefs.Banter);
            prefs.Bubbles=Switch(T("头顶气泡","Bubbles"),prefs.Bubbles);
            prefs.Subtitles=Switch(T("过场字幕","Subtitles"),prefs.Subtitles);
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.Label(T("显示顺序与字号","Order and size"),heading);
            if(Choice(T("中文在上","Chinese first"),!prefs.Reverse)) prefs.Reverse=false;
            if(Choice(T("英文在上","English first"),prefs.Reverse)) prefs.Reverse=true;
            GUILayout.EndHorizontal();
            prefs.ChineseSize=Scale(T("中文字号","Chinese"),prefs.ChineseSize,80);
            prefs.EnglishSize=Scale(T("英文字号","English"),prefs.EnglishSize,70);
            GUILayout.Space(6);
            GUILayout.Label(T("英语学习    /    英文优先时按住 Alt 查看中文","Study    /    Hold Alt to reveal Chinese in study mode"),heading);
            GUILayout.BeginHorizontal();
            prefs.EnglishFirst=Switch(T("英文优先  Ctrl+F6","Study  Ctrl+F6"),prefs.EnglishFirst);
            prefs.Replay=Switch(T("重播  F7","Replay  F7"),prefs.Replay);
            prefs.Hover=Switch(T("悬停查词","Word lookup"),prefs.Hover);
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.Label(T("勾选即开启。关闭面板后生效。","Checked options apply when the panel closes."),label);
            if(GUILayout.Button(T("恢复默认","Reset"),button,GUILayout.Width(114)))
                prefs=new Preferences();
            if(GUILayout.Button(T("保存设置","Save"),button,GUILayout.Width(114)))
                prefs.Save(mod);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }
    }
}
