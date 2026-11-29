// Bounded JSON value, parser, and serializer for the Status Hub client.
//
// This file deliberately uses only the base class library. It is safe to copy
// as loose source into Unity and netstandard2.0 projects that cannot restore a
// JSON package. The parser rejects duplicate members, invalid number grammar,
// unescaped controls, and values deeper than the protocol limit.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace StatusHub
{
    public enum JsonKind
    {
        Null,
        Bool,
        Number,
        String,
        Array,
        Object
    }

    public sealed class JsonValue
    {
        public JsonKind Kind { get; private set; }
        public bool BoolValue { get; private set; }
        public double NumberValue { get; private set; }
        public string StringValue { get; private set; }
        public List<JsonValue> Items { get; private set; }
        public List<KeyValuePair<string, JsonValue>> Members { get; private set; }

        private JsonValue() { }

        public static JsonValue Null() { return new JsonValue { Kind = JsonKind.Null }; }
        public static JsonValue Bool(bool value) { return new JsonValue { Kind = JsonKind.Bool, BoolValue = value }; }
        public static JsonValue Number(double value) { return new JsonValue { Kind = JsonKind.Number, NumberValue = value }; }
        public static JsonValue Number(long value) { return Number((double)value); }
        public static JsonValue String(string value) { return new JsonValue { Kind = JsonKind.String, StringValue = value ?? string.Empty }; }
        public static JsonValue Array() { return new JsonValue { Kind = JsonKind.Array, Items = new List<JsonValue>() }; }
        public static JsonValue Object() { return new JsonValue { Kind = JsonKind.Object, Members = new List<KeyValuePair<string, JsonValue>>() }; }

        public JsonValue Set(string name, JsonValue value)
        {
            if (Kind != JsonKind.Object || name == null) return this;
            JsonValue safeValue = value ?? Null();
            for (int index = 0; index < Members.Count; index++)
            {
                if (Members[index].Key == name)
                {
                    Members[index] = new KeyValuePair<string, JsonValue>(name, safeValue);
                    return this;
                }
            }
            Members.Add(new KeyValuePair<string, JsonValue>(name, safeValue));
            return this;
        }

        public JsonValue Set(string name, string value) { return Set(name, String(value)); }
        public JsonValue Set(string name, double value) { return Set(name, Number(value)); }
        public JsonValue Set(string name, long value) { return Set(name, Number(value)); }
        public JsonValue Set(string name, bool value) { return Set(name, Bool(value)); }

        public bool Has(string name) { return Get(name) != null; }

        public JsonValue Get(string name)
        {
            if (Kind != JsonKind.Object || name == null) return null;
            for (int index = 0; index < Members.Count; index++)
            {
                if (Members[index].Key == name) return Members[index].Value;
            }
            return null;
        }

        public void Add(JsonValue value)
        {
            if (Kind == JsonKind.Array && Items.Count < StatusHubJson.MaxArrayItems) Items.Add(value ?? Null());
        }

        public string AsString(string fallback) { return Kind == JsonKind.String ? StringValue : fallback; }
        public double AsNumber(double fallback) { return Kind == JsonKind.Number ? NumberValue : fallback; }
        public bool AsBool(bool fallback) { return Kind == JsonKind.Bool ? BoolValue : fallback; }

        public bool IsSafeInteger
        {
            get
            {
                if (Kind != JsonKind.Number) return false;
                double value = NumberValue;
                return !double.IsNaN(value) && !double.IsInfinity(value)
                    && Math.Floor(value) == value && Math.Abs(value) <= 9007199254740991d;
            }
        }

        public JsonValue Clone()
        {
            if (Kind == JsonKind.Array)
            {
                JsonValue copy = Array();
                for (int index = 0; index < Items.Count; index++) copy.Items.Add(Items[index].Clone());
                return copy;
            }
            if (Kind == JsonKind.Object)
            {
                JsonValue copy = Object();
                for (int index = 0; index < Members.Count; index++) copy.Set(Members[index].Key, Members[index].Value.Clone());
                return copy;
            }
            return this;
        }

        public override string ToString() { return StatusHubJson.Serialize(this); }
    }

    public static class StatusHubJson
    {
        public const int MaxDepth = 32;
        public const int MaxStringLength = 128 * 1024;
        public const int MaxObjectMembers = 4096;
        public const int MaxArrayItems = 4096;

        public static string Serialize(JsonValue value)
        {
            StringBuilder builder = new StringBuilder(256);
            Write(builder, value ?? JsonValue.Null(), 0);
            return builder.ToString();
        }

        private static void Write(StringBuilder builder, JsonValue value, int depth)
        {
            if (value == null || depth > MaxDepth) { builder.Append("null"); return; }
            switch (value.Kind)
            {
                case JsonKind.Null: builder.Append("null"); break;
                case JsonKind.Bool: builder.Append(value.BoolValue ? "true" : "false"); break;
                case JsonKind.Number: WriteNumber(builder, value.NumberValue); break;
                case JsonKind.String: WriteString(builder, value.StringValue); break;
                case JsonKind.Array:
                    builder.Append('[');
                    for (int index = 0; index < value.Items.Count; index++)
                    {
                        if (index > 0) builder.Append(',');
                        Write(builder, value.Items[index], depth + 1);
                    }
                    builder.Append(']');
                    break;
                case JsonKind.Object:
                    builder.Append('{');
                    for (int index = 0; index < value.Members.Count; index++)
                    {
                        if (index > 0) builder.Append(',');
                        WriteString(builder, value.Members[index].Key);
                        builder.Append(':');
                        Write(builder, value.Members[index].Value, depth + 1);
                    }
                    builder.Append('}');
                    break;
            }
        }

        private static void WriteNumber(StringBuilder builder, double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) { builder.Append("null"); return; }
            if (Math.Floor(value) == value && Math.Abs(value) <= 9007199254740991d)
            {
                builder.Append(((long)value).ToString(CultureInfo.InvariantCulture));
                return;
            }
            builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        public static void WriteString(StringBuilder builder, string value)
        {
            builder.Append('"');
            if (value != null)
            {
                for (int index = 0; index < value.Length; index++)
                {
                    char current = value[index];
                    switch (current)
                    {
                        case '"': builder.Append("\\\""); break;
                        case '\\': builder.Append("\\\\"); break;
                        case '\b': builder.Append("\\b"); break;
                        case '\f': builder.Append("\\f"); break;
                        case '\n': builder.Append("\\n"); break;
                        case '\r': builder.Append("\\r"); break;
                        case '\t': builder.Append("\\t"); break;
                        default:
                            if (current < ' ')
                            {
                                builder.Append("\\u");
                                builder.Append(((int)current).ToString("x4", CultureInfo.InvariantCulture));
                            }
                            else builder.Append(current);
                            break;
                    }
                }
            }
            builder.Append('"');
        }

        public static bool TryParse(string text, out JsonValue value, out string error)
        {
            value = null;
            error = string.Empty;
            if (text == null) { error = "no text"; return false; }
            if (Encoding.UTF8.GetByteCount(text) > 512 * 1024) { error = "the JSON value is too large"; return false; }
            int position = 0;
            try
            {
                SkipWhitespace(text, ref position);
                value = ParseValue(text, ref position, 0);
                SkipWhitespace(text, ref position);
                if (position != text.Length)
                {
                    error = "trailing content after the JSON value";
                    value = null;
                    return false;
                }
                return true;
            }
            catch (FormatException failure)
            {
                error = failure.Message;
                value = null;
                return false;
            }
            catch (Exception)
            {
                error = "the JSON value could not be read";
                value = null;
                return false;
            }
        }

        private static void SkipWhitespace(string text, ref int position)
        {
            while (position < text.Length)
            {
                char current = text[position];
                if (current == ' ' || current == '\t' || current == '\n' || current == '\r') position++;
                else break;
            }
        }

        private static JsonValue ParseValue(string text, ref int position, int depth)
        {
            if (depth > MaxDepth) throw new FormatException("the JSON value is nested too deeply");
            if (position >= text.Length) throw new FormatException("the JSON value ended early");
            char current = text[position];
            switch (current)
            {
                case '{': return ParseObject(text, ref position, depth);
                case '[': return ParseArray(text, ref position, depth);
                case '"': return JsonValue.String(ParseString(text, ref position));
                case 't': Expect(text, ref position, "true"); return JsonValue.Bool(true);
                case 'f': Expect(text, ref position, "false"); return JsonValue.Bool(false);
                case 'n': Expect(text, ref position, "null"); return JsonValue.Null();
                default: return JsonValue.Number(ParseNumber(text, ref position));
            }
        }

        private static void Expect(string text, ref int position, string literal)
        {
            if (position + literal.Length > text.Length || string.CompareOrdinal(text, position, literal, 0, literal.Length) != 0)
                throw new FormatException("an unexpected literal appeared in the JSON value");
            position += literal.Length;
        }

        private static JsonValue ParseObject(string text, ref int position, int depth)
        {
            JsonValue result = JsonValue.Object();
            position++;
            SkipWhitespace(text, ref position);
            if (position < text.Length && text[position] == '}') { position++; return result; }
            while (true)
            {
                if (result.Members.Count >= MaxObjectMembers) throw new FormatException("the JSON object has too many members");
                SkipWhitespace(text, ref position);
                if (position >= text.Length || text[position] != '"') throw new FormatException("an object member name is missing");
                string name = ParseString(text, ref position);
                if (result.Has(name)) throw new FormatException("the JSON object contains a duplicate member");
                SkipWhitespace(text, ref position);
                if (position >= text.Length || text[position] != ':') throw new FormatException("an object member separator is missing");
                position++;
                SkipWhitespace(text, ref position);
                result.Set(name, ParseValue(text, ref position, depth + 1));
                SkipWhitespace(text, ref position);
                if (position >= text.Length) throw new FormatException("the object never closed");
                if (text[position] == ',') { position++; continue; }
                if (text[position] == '}') { position++; return result; }
                throw new FormatException("an unexpected character followed an object member");
            }
        }

        private static JsonValue ParseArray(string text, ref int position, int depth)
        {
            JsonValue result = JsonValue.Array();
            position++;
            SkipWhitespace(text, ref position);
            if (position < text.Length && text[position] == ']') { position++; return result; }
            while (true)
            {
                if (result.Items.Count >= MaxArrayItems) throw new FormatException("the JSON array has too many items");
                SkipWhitespace(text, ref position);
                result.Add(ParseValue(text, ref position, depth + 1));
                SkipWhitespace(text, ref position);
                if (position >= text.Length) throw new FormatException("the array never closed");
                if (text[position] == ',') { position++; continue; }
                if (text[position] == ']') { position++; return result; }
                throw new FormatException("an unexpected character followed an array element");
            }
        }

        private static string ParseString(string text, ref int position)
        {
            position++;
            StringBuilder builder = new StringBuilder(32);
            while (true)
            {
                if (position >= text.Length) throw new FormatException("the string never closed");
                char current = text[position++];
                if (current == '"') return builder.ToString();
                if (current < ' ') throw new FormatException("a string contains an unescaped control character");
                if (current != '\\')
                {
                    if (builder.Length >= MaxStringLength) throw new FormatException("a JSON string is too long");
                    builder.Append(current);
                    continue;
                }
                if (position >= text.Length) throw new FormatException("the escape sequence never completed");
                char escape = text[position++];
                switch (escape)
                {
                    case '"': builder.Append('"'); break;
                    case '\\': builder.Append('\\'); break;
                    case '/': builder.Append('/'); break;
                    case 'b': builder.Append('\b'); break;
                    case 'f': builder.Append('\f'); break;
                    case 'n': builder.Append('\n'); break;
                    case 'r': builder.Append('\r'); break;
                    case 't': builder.Append('\t'); break;
                    case 'u':
                        {
                            if (position + 4 > text.Length) throw new FormatException("a unicode escape was truncated");
                            int code = 0;
                            for (int digit = 0; digit < 4; digit++)
                            {
                                int nibble = HexValue(text[position + digit]);
                                if (nibble < 0) throw new FormatException("a unicode escape contained a non-hex digit");
                                code = (code << 4) | nibble;
                            }
                            position += 4;
                            if (builder.Length >= MaxStringLength) throw new FormatException("a JSON string is too long");
                            builder.Append((char)code);
                            break;
                        }
                    default: throw new FormatException("an unsupported escape sequence appeared");
                }
                if (builder.Length > MaxStringLength) throw new FormatException("a JSON string is too long");
            }
        }

        private static int HexValue(char current)
        {
            if (current >= '0' && current <= '9') return current - '0';
            if (current >= 'a' && current <= 'f') return current - 'a' + 10;
            if (current >= 'A' && current <= 'F') return current - 'A' + 10;
            return -1;
        }

        private static double ParseNumber(string text, ref int position)
        {
            int start = position;
            if (text[position] == '-') position++;
            if (position >= text.Length) throw new FormatException("a number ended after its sign");
            if (text[position] == '0')
            {
                position++;
                if (position < text.Length && text[position] >= '0' && text[position] <= '9') throw new FormatException("a number has a leading zero");
            }
            else if (text[position] >= '1' && text[position] <= '9')
            {
                while (position < text.Length && text[position] >= '0' && text[position] <= '9') position++;
            }
            else throw new FormatException("a number could not be read");
            if (position < text.Length && text[position] == '.')
            {
                position++;
                int fractionStart = position;
                while (position < text.Length && text[position] >= '0' && text[position] <= '9') position++;
                if (fractionStart == position) throw new FormatException("a number has no fraction digits");
            }
            if (position < text.Length && (text[position] == 'e' || text[position] == 'E'))
            {
                position++;
                if (position < text.Length && (text[position] == '+' || text[position] == '-')) position++;
                int exponentStart = position;
                while (position < text.Length && text[position] >= '0' && text[position] <= '9') position++;
                if (exponentStart == position) throw new FormatException("a number has no exponent digits");
            }
            double parsed;
            string token = text.Substring(start, position - start);
            if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed)
                || double.IsNaN(parsed) || double.IsInfinity(parsed)) throw new FormatException("a number could not be represented safely");
            return parsed;
        }
    }
}
