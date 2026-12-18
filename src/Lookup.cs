using System;
using System.IO;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json;

namespace WrathLingua
{
    internal static class Lookup
    {
        static Dictionary<string,string[]> dictionary;
        static GameObject overlay;
        static RectTransform panel;
        static Text definition;
        static Font face;
        static string displayed;
        static string last;
        static float since;

        internal static void Load(string file)
        {
            dictionary = JsonConvert.DeserializeObject<Dictionary<string,string[]>>(File.ReadAllText(file));
        }

        internal static void Hide()
        {
            last = null;
            if (overlay && overlay.activeSelf) overlay.SetActive(false);
        }

        static void Create()
        {
            overlay = new GameObject("WrathLingua.Definition", typeof(Canvas));
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000;
            var box = new GameObject("Card", typeof(Image)).GetComponent<Image>();
            box.raycastTarget = false;
            box.color = new Color(.022f,.025f,.038f,1f);
            panel = box.rectTransform;
            panel.SetParent(overlay.transform,false);
            panel.anchorMax = panel.anchorMin = panel.pivot = Vector2.zero;
            definition = new GameObject("Meaning",typeof(Text)).GetComponent<Text>();
            definition.rectTransform.SetParent(panel,false);
            definition.rectTransform.anchorMin=Vector2.zero;
            definition.rectTransform.anchorMax=Vector2.one;
            definition.rectTransform.offsetMin=new Vector2(17,13);
            definition.rectTransform.offsetMax=new Vector2(-17,-13);
            definition.raycastTarget=false;
            definition.supportRichText=false;
            if (!face) face=Font.CreateDynamicFontFromOSFont(
                new[] {"Segoe UI","Microsoft YaHei","SimSun","Arial"},26);
            definition.font=face;
            definition.color=new Color(1f,.94f,.79f);
            definition.verticalOverflow=VerticalWrapMode.Overflow;
            definition.alignment=TextAnchor.UpperLeft;
            displayed=null;
        }

        static bool Letter(char c) { return c>='a' && c<='z' || c>='A' && c<='Z'; }

        internal static bool Check(Study.Line line)
        {
            var label=line.Label;
            if (dictionary==null || line.Start<0 || label.canvas==null || label.canvasRenderer.cull)
                return false;
            var mouse=(Vector2)Input.mousePosition;
            Camera cam=label.canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : label.canvas.worldCamera;
            if (!RectTransformUtility.RectangleContainsScreenPoint(label.rectTransform,mouse,cam)) return false;
            var scroll=label.GetComponentInParent<ScrollRect>();
            if(scroll && scroll.viewport && !RectTransformUtility.RectangleContainsScreenPoint(scroll.viewport,mouse,cam))
                return false;
            int n=TMP_TextUtilities.FindIntersectingCharacter(label,mouse,cam,true);
            if(n<0 || n>=label.textInfo.characterCount) return false;
            int p=label.textInfo.characterInfo[n].index-line.Start;
            string raw=line.English;
            if(p<0 || p>=raw.Length || !Letter(raw[p]))return false;
            int lo=p,hi=p+1;
            while(lo>0 && Letter(raw[lo-1]))lo--;
            while(hi<raw.Length && Letter(raw[hi]))hi++;
            string word=raw.Substring(lo,hi-lo).ToLowerInvariant();
            string[] item;
            if(!dictionary.TryGetValue(word,out item))return false;
            if(last!=word) { Hide();last=word;since=Time.unscaledTime;return true; }
            if(Time.unscaledTime-since<.25f)return true;
            if (!overlay) Create();
            if(!overlay.activeSelf)overlay.SetActive(true);
            int size=Mathf.Clamp(Screen.height/54,18,36);
            float w=Mathf.Min(Screen.width-32,size*20f);
            if(definition.fontSize!=size || displayed!=word){
                definition.fontSize=size;
                displayed=word;
                definition.text=word+(word==item[0]?"":"   → "+item[0])+
                    (String.IsNullOrEmpty(item[1])?"":"    /"+item[1]+"/")+"\n"+item[2];
                panel.sizeDelta=new Vector2(w, 1);
                panel.sizeDelta=new Vector2(w, Mathf.Min(Screen.height-24,definition.preferredHeight+32));
            }
            float height=panel.sizeDelta.y;
            float y=mouse.y+34+height<Screen.height ? mouse.y+30 : mouse.y-24-height;
            var r=label.rectTransform;
            float top=RectTransformUtility.WorldToScreenPoint(cam,
                r.TransformPoint(new Vector3(0,r.rect.yMax,0))).y;
            if (top>=mouse.y && top+height+32<Screen.height) y=top+18;
            panel.anchoredPosition=new Vector2(Mathf.Clamp(mouse.x-35,12,Screen.width-w-12),
                Mathf.Clamp(y,12,Screen.height-height-12));
            return true;
        }
    }
}
