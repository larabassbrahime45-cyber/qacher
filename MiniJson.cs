// =====================================================================
//  ADALYA natif — MiniJson : lecture/écriture JSON sans dépendance.
//  Compatible C# 3.0 (csc .NET 3.5 et 4.0 de Windows 7).
//  Les fichiers produits sont compatibles avec les sauvegardes de
//  l'ancienne version web (mêmes noms de champs).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Adalya
{
    public static class MiniJson
    {
        // ---------- Écriture ----------
        public static string Write(object v)
        {
            StringBuilder sb = new StringBuilder();
            WriteValue(sb, v);
            return sb.ToString();
        }

        static void WriteValue(StringBuilder sb, object v)
        {
            if (v == null) { sb.Append("null"); return; }
            if (v is bool) { sb.Append(((bool)v) ? "true" : "false"); return; }
            if (v is string) { WriteString(sb, (string)v); return; }
            if (v is int) { sb.Append(((int)v).ToString(CultureInfo.InvariantCulture)); return; }
            if (v is long) { sb.Append(((long)v).ToString(CultureInfo.InvariantCulture)); return; }
            if (v is double)
            {
                double d = (double)v;
                if (d == Math.Floor(d) && Math.Abs(d) < 9e15)
                    sb.Append(((long)d).ToString(CultureInfo.InvariantCulture));
                else
                    sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
                return;
            }
            if (v is float) { WriteValue(sb, (double)(float)v); return; }
            if (v is Dictionary<string, object>)
            {
                Dictionary<string, object> o = (Dictionary<string, object>)v;
                sb.Append('{');
                bool first = true;
                foreach (KeyValuePair<string, object> kv in o)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    WriteString(sb, kv.Key);
                    sb.Append(':');
                    WriteValue(sb, kv.Value);
                }
                sb.Append('}');
                return;
            }
            if (v is List<object>)
            {
                List<object> a = (List<object>)v;
                sb.Append('[');
                for (int i = 0; i < a.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    WriteValue(sb, a[i]);
                }
                sb.Append(']');
                return;
            }
            // inconnu -> texte
            WriteString(sb, v.ToString());
        }

        static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '"') sb.Append("\\\"");
                else if (c == '\\') sb.Append("\\\\");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else if (c < ' ')
                    sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else sb.Append(c);
            }
            sb.Append('"');
        }

        // ---------- Lecture ----------
        // Renvoie : Dictionary<string,object> | List<object> | string | double | bool | null
        public static object Parse(string s)
        {
            if (s == null) return null;
            int pos = 0;
            object v = ParseValue(s, ref pos);
            return v;
        }

        static void SkipWs(string s, ref int p)
        {
            while (p < s.Length && (s[p] == ' ' || s[p] == '\t' || s[p] == '\n' || s[p] == '\r')) p++;
        }

        static object ParseValue(string s, ref int p)
        {
            SkipWs(s, ref p);
            if (p >= s.Length) throw new Exception("JSON: fin inattendue");
            char c = s[p];
            if (c == '{') return ParseObject(s, ref p);
            if (c == '[') return ParseArray(s, ref p);
            if (c == '"') return ParseString(s, ref p);
            if (c == 't') { Expect(s, ref p, "true"); return true; }
            if (c == 'f') { Expect(s, ref p, "false"); return false; }
            if (c == 'n') { Expect(s, ref p, "null"); return null; }
            return ParseNumber(s, ref p);
        }

        static void Expect(string s, ref int p, string word)
        {
            if (p + word.Length > s.Length || s.Substring(p, word.Length) != word)
                throw new Exception("JSON: mot attendu " + word);
            p += word.Length;
        }

        static Dictionary<string, object> ParseObject(string s, ref int p)
        {
            Dictionary<string, object> o = new Dictionary<string, object>();
            p++; // {
            SkipWs(s, ref p);
            if (p < s.Length && s[p] == '}') { p++; return o; }
            while (true)
            {
                SkipWs(s, ref p);
                if (p >= s.Length || s[p] != '"') throw new Exception("JSON: clé attendue");
                string key = ParseString(s, ref p);
                SkipWs(s, ref p);
                if (p >= s.Length || s[p] != ':') throw new Exception("JSON: ':' attendu");
                p++;
                object val = ParseValue(s, ref p);
                o[key] = val;
                SkipWs(s, ref p);
                if (p < s.Length && s[p] == ',') { p++; continue; }
                if (p < s.Length && s[p] == '}') { p++; return o; }
                throw new Exception("JSON: ',' ou '}' attendu");
            }
        }

        static List<object> ParseArray(string s, ref int p)
        {
            List<object> a = new List<object>();
            p++; // [
            SkipWs(s, ref p);
            if (p < s.Length && s[p] == ']') { p++; return a; }
            while (true)
            {
                object v = ParseValue(s, ref p);
                a.Add(v);
                SkipWs(s, ref p);
                if (p < s.Length && s[p] == ',') { p++; continue; }
                if (p < s.Length && s[p] == ']') { p++; return a; }
                throw new Exception("JSON: ',' ou ']' attendu");
            }
        }

        static string ParseString(string s, ref int p)
        {
            StringBuilder sb = new StringBuilder();
            p++; // "
            while (p < s.Length)
            {
                char c = s[p];
                if (c == '"') { p++; return sb.ToString(); }
                if (c == '\\')
                {
                    p++;
                    if (p >= s.Length) break;
                    char e = s[p];
                    if (e == '"') sb.Append('"');
                    else if (e == '\\') sb.Append('\\');
                    else if (e == '/') sb.Append('/');
                    else if (e == 'n') sb.Append('\n');
                    else if (e == 'r') sb.Append('\r');
                    else if (e == 't') sb.Append('\t');
                    else if (e == 'b') sb.Append('\b');
                    else if (e == 'f') sb.Append('\f');
                    else if (e == 'u')
                    {
                        if (p + 4 < s.Length)
                        {
                            string hex = s.Substring(p + 1, 4);
                            int code = int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                            sb.Append((char)code);
                            p += 4;
                        }
                    }
                    p++;
                    continue;
                }
                sb.Append(c);
                p++;
            }
            throw new Exception("JSON: chaîne non terminée");
        }

        static object ParseNumber(string s, ref int p)
        {
            int start = p;
            while (p < s.Length && (char.IsDigit(s[p]) || s[p] == '-' || s[p] == '+' || s[p] == '.' || s[p] == 'e' || s[p] == 'E')) p++;
            string num = s.Substring(start, p - start);
            double d;
            if (!double.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                throw new Exception("JSON: nombre invalide '" + num + "'");
            return d;
        }
    }
}
