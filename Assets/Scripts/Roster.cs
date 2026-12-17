using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace Dustfall
{
    // All performance, timing and damage values are invented arcade rules.
    public static class Fleet
    {
        public static readonly string[] Names = {
            "Rift 07","Scoria","Horizon","Daybreak","Quartz","Pioneer",
            "Argon","Vector","Solstice","Meridian","Osprey","Dune",
            "Mistral","Nightfall","Ember","Nimbus","Cirrus","Eclipse",
            "Tundra","Halcyon","Monarch","Equinox"
        };
        public static readonly int[] Trim = {0xff7626,0xbefa42,0x6bf3ff,0xffcb32,0xff5940,0xfff3cd,0x42cbff,0xfe4d24,0xe3f12c,0x83efc1,0xffad26,0x64f4ff,0xfbd06a,0xc496ff,0xff5c24,0x53e7e4,0xf05232,0xffb968,0x33bbff,0x70ff91,0xff7733,0xffffff};
        public static readonly int[] Hull = {0x34373e,0x30363b,0x535c65,0x5e605c,0xbabbbb,0x41493d,0x272939,0x73716d,0x393735,0x345558,0x454d59,0x897960,0x29333d,0x262532,0x454139,0x4b6067,0xabb5b4,0x24262d,0xd6d7cc,0x304546,0x3e4044,0x934733};
        public static readonly string[] Power = {"Shockwave","Time warp","Restoration","Overdrive"};
        public static readonly string[] Description = {
            "A wave of energy hits every enemy on the field.",
            "Slow the convoy and its attacks for six seconds.",
            "Recover 25 hull and 16 outpost health.",
            "Triple the pulse rate for five seconds."
        };
        public static int Health(int i) => 100 + (i*3%7-3)*6 + 18;
        public static float Speed(int i) => 32 - (i*3%7)*1.45f;
        public static int Damage(int i) => 20 + (i*7%5)*2;
        public static float Delay(int i) => .11f + (i*7%5)*.009f;
        public static float Cooldown(int i) => 14 + (i*3%5);
    }

    [Serializable]
    public class Run
    {
        public string name;
        public int frame, score, damage, kills, wave, overtime;
        public bool win;
        public long utc;
        public Run Copy() => (Run)MemberwiseClone();
        public int Value(int mode) => mode == 1 ? damage : mode == 2 ? kills : score;
    }

    [Serializable]
    public class Records
    {
        public string pilot = "";
        public int frame,completed;
        public bool silent, overhead, reducedMotion;
        public List<Run> results = new List<Run>();
        const string TvSaveKey = "dustfall_records_v1";
        static bool UsePrefsStorage => Application.platform == RuntimePlatform.tvOS;
        public static string PathName => Path.Combine(Application.persistentDataPath, "dustfall-scores.json");
        public Run[] Ranked(int mode) => results.OrderByDescending(x => x.Value(mode)).ThenByDescending(x => x.score)
            .ThenByDescending(x => x.utc).GroupBy(x => x.name, StringComparer.OrdinalIgnoreCase).Select(x=>x.First()).ToArray();
        public static string Clean(string s) => new string((s??"").Where(c=>char.IsLetterOrDigit(c)||c=='-'||c=='_'||c==' ').Take(14).ToArray());
        static Records Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            var r = JsonUtility.FromJson<Records>(json);
            if (r == null || r.results == null) return null;
            r.frame = Mathf.Clamp(r.frame, 0, Fleet.Names.Length - 1);
            r.pilot = Clean(r.pilot).Trim();
            r.results.RemoveAll(x => x == null || string.IsNullOrEmpty(x.name) || x.frame < 0 || x.frame >= Fleet.Names.Length);
            return r;
        }
        public static Records Load(string path)
        {
            if (UsePrefsStorage)
            {
                try {
                    var r = Parse(PlayerPrefs.GetString(TvSaveKey, ""));
                    if (r != null) return r;
                } catch (Exception e) { Debug.LogWarning(e.Message); }
                return new Records();
            }
            foreach(var file in new[]{path,path+".bak"})
            {
                try {
                    if(!File.Exists(file)) continue;
                    var r = Parse(File.ReadAllText(file));
                    if(r!=null) return r;
                } catch(Exception e) { Debug.LogWarning(e.Message); }
            }
            return new Records();
        }
        public bool Save(string path)
        {
            if (UsePrefsStorage)
            {
                try {
                    PlayerPrefs.SetString(TvSaveKey, JsonUtility.ToJson(this, false));
                    PlayerPrefs.Save();
                    return true;
                } catch (Exception e) { Debug.LogWarning("Could not save tvOS scores. " + e.Message); return false; }
            }
            try {
                string tmp=path+".new";
                File.WriteAllText(tmp,JsonUtility.ToJson(this,true));
                if(File.Exists(path)) File.Replace(tmp,path,path+".bak");
                else File.Move(tmp,path);
                return true;
            } catch(Exception e) { Debug.LogWarning("Could not save scores. "+e.Message);return false; }
        }
    }
}
