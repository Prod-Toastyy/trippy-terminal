using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Web.Script.Serialization;

namespace TrippyTerminal
{
    public static class JsonHelper
    {
        public static Dictionary<string, object> ParseObject(string rawJson)
        {
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                return new Dictionary<string, object>();
            }
            string clean = StripCommentsAndTrailingCommas(rawJson);
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            object parsed = ser.DeserializeObject(clean);
            Dictionary<string, object> dict = parsed as Dictionary<string, object>;
            return dict != null ? dict : new Dictionary<string, object>();
        }

        public static string StripCommentsAndTrailingCommas(string input)
        {
            // First pass: strip // and /* */ comments outside string literals
            StringBuilder noComments = new StringBuilder(input.Length);
            bool inString = false;
            bool escaped = false;
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (inString)
                {
                    noComments.Append(c);
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (c == '\\')
                    {
                        escaped = true;
                    }
                    else if (c == '"')
                    {
                        inString = false;
                    }
                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                    noComments.Append(c);
                    continue;
                }

                if (c == '/' && i + 1 < input.Length && input[i + 1] == '/')
                {
                    i += 2;
                    while (i < input.Length && input[i] != '\n' && input[i] != '\r')
                    {
                        i++;
                    }
                    if (i < input.Length) noComments.Append(input[i]);
                    continue;
                }

                if (c == '/' && i + 1 < input.Length && input[i + 1] == '*')
                {
                    i += 2;
                    while (i + 1 < input.Length && !(input[i] == '*' && input[i + 1] == '/'))
                    {
                        i++;
                    }
                    i++;
                    continue;
                }

                noComments.Append(c);
            }

            // Second pass: strip trailing commas before } or ] outside strings
            string s = noComments.ToString();
            StringBuilder result = new StringBuilder(s.Length);
            inString = false;
            escaped = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (inString)
                {
                    result.Append(c);
                    if (escaped) escaped = false;
                    else if (c == '\\') escaped = true;
                    else if (c == '"') inString = false;
                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                    result.Append(c);
                    continue;
                }

                if (c == ',')
                {
                    int j = i + 1;
                    while (j < s.Length && char.IsWhiteSpace(s[j])) j++;
                    if (j < s.Length && (s[j] == '}' || s[j] == ']'))
                    {
                        continue; // skip trailing comma
                    }
                }

                result.Append(c);
            }

            return result.ToString();
        }

        public static string PrettySerialize(object obj)
        {
            StringBuilder sb = new StringBuilder();
            WriteValue(sb, obj, 0);
            sb.AppendLine();
            return sb.ToString();
        }

        private static void WriteIndent(StringBuilder sb, int level)
        {
            for (int i = 0; i < level; i++) sb.Append("  ");
        }

        private static void WriteString(StringBuilder sb, string str)
        {
            sb.Append('"');
            for (int i = 0; i < str.Length; i++)
            {
                char c = str[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32)
                        {
                            sb.AppendFormat("\\u{0:X4}", (int)c);
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
        }

        private static void WriteValue(StringBuilder sb, object val, int indent)
        {
            if (val == null)
            {
                sb.Append("null");
                return;
            }

            string str = val as string;
            if (str != null)
            {
                WriteString(sb, str);
                return;
            }

            if (val is bool)
            {
                sb.Append(((bool)val) ? "true" : "false");
                return;
            }

            if (val is int || val is long || val is short || val is byte)
            {
                sb.Append(Convert.ToString(val, CultureInfo.InvariantCulture));
                return;
            }

            if (val is double || val is float || val is decimal)
            {
                sb.Append(Convert.ToString(val, CultureInfo.InvariantCulture));
                return;
            }

            IDictionary<string, object> dict = val as IDictionary<string, object>;
            if (dict != null)
            {
                if (dict.Count == 0)
                {
                    sb.Append("{}");
                    return;
                }
                sb.Append("{\n");
                int idx = 0;
                foreach (KeyValuePair<string, object> kv in dict)
                {
                    WriteIndent(sb, indent + 1);
                    WriteString(sb, kv.Key);
                    sb.Append(": ");
                    WriteValue(sb, kv.Value, indent + 1);
                    idx++;
                    if (idx < dict.Count) sb.Append(',');
                    sb.Append('\n');
                }
                WriteIndent(sb, indent);
                sb.Append('}');
                return;
            }

            IEnumerable list = val as IEnumerable;
            if (list != null)
            {
                List<object> items = new List<object>();
                foreach (object item in list) items.Add(item);
                if (items.Count == 0)
                {
                    sb.Append("[]");
                    return;
                }
                sb.Append("[\n");
                for (int i = 0; i < items.Count; i++)
                {
                    WriteIndent(sb, indent + 1);
                    WriteValue(sb, items[i], indent + 1);
                    if (i < items.Count - 1) sb.Append(',');
                    sb.Append('\n');
                }
                WriteIndent(sb, indent);
                sb.Append(']');
                return;
            }

            WriteString(sb, val.ToString());
        }
    }
}
