using System;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace WrathLingua
{
    // Masks are indexed by ordinal key order, valid only for the checked file hashes.
    internal static class LocalIndex
    {
        static Dictionary<string,string> Read(string folder, string name)
        {
            var strings = new Dictionary<string,string>(StringComparer.Ordinal);
            using (var reader = new JsonTextReader(File.OpenText(Path.Combine(folder,name))))
            {
                reader.DateParseHandling = DateParseHandling.None;
                while (reader.Read()) {
                    if (reader.TokenType != JsonToken.PropertyName || (string)reader.Value != "strings") continue;
                    if (!reader.Read() || reader.TokenType != JsonToken.StartObject) break;
                    while (reader.Read() && reader.TokenType == JsonToken.PropertyName) {
                        var key = (string)reader.Value;
                        if (!reader.Read()) throw new InvalidDataException(name);
                        if (reader.TokenType == JsonToken.String) strings.Add(key,(string)reader.Value);
                        else if (reader.TokenType == JsonToken.Null) strings.Add(key,null);
                        else throw new InvalidDataException(name);
                    }
                    if (reader.TokenType == JsonToken.EndObject) return strings;
                }
            }
            throw new InvalidDataException(name);
        }

        public static Dictionary<string,string[]> Load(string folder)
        {
            var chinese = Read(folder,"zhCN.json");
            var english = Read(folder,"enGB.json");
            var sounds = Read(folder,"Sound.json");
            var eligible = Convert.FromBase64String(Build.Eligible);
            var voiced = Convert.FromBase64String(Build.Voiced);
            var keys = new List<string>(chinese.Keys);
            keys.Sort(StringComparer.Ordinal);
            if (eligible.Length != (keys.Count+7)/8 || voiced.Length != eligible.Length)
                throw new InvalidDataException("Language index mismatch");
            var result = new Dictionary<string,string[]>(StringComparer.Ordinal);
            for (int i=0; i<keys.Count; i++) {
                int bit = 1 << (i%8);
                if ((eligible[i/8] & bit) == 0) continue;
                string key=keys[i];
                string sound = (voiced[i/8] & bit) == 0 ? null : sounds[key];
                result.Add(key, new[] {sound,chinese[key],english[key]});
            }
            return result;
        }
    }
}
