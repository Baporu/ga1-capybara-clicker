using System;
using System.Collections.Generic;
using System.Text;

// lol.stringtable.json의 entries 객체를 키-값 사전으로 읽는 경량 파서 (36MB라 JsonUtility로는 못 읽는다)
public static class StringTableParser
{
    public static Dictionary<string, string> ParseEntries(string json)
    {
        // 1. entries 객체의 여는 중괄호를 찾는다.
        Dictionary<string, string> result = new Dictionary<string, string>();
        int index = json.IndexOf("\"entries\"", StringComparison.Ordinal);
        if (index < 0)
        {
            throw new FormatException("entries 항목을 찾지 못 했습니다.");
        }

        index = json.IndexOf('{', index);
        if (index < 0)
        {
            throw new FormatException("entries 객체의 시작을 찾지 못 했습니다.");
        }

        index++;

        // 2. 닫는 중괄호가 나올 때까지 "키": "값" 쌍을 읽는다.
        while (true)
        {
            SkipSeparators(json, ref index);
            if (index >= json.Length || json[index] == '}')
            {
                break;
            }

            string key = ReadString(json, ref index);
            SkipSeparators(json, ref index);
            string value = ReadString(json, ref index);

            // 3. 이름을 알 수 없는 해시 키({...})는 버린다.
            if (key.StartsWith("{", StringComparison.Ordinal))
            {
                continue;
            }

            result[key] = value;
        }

        return result;
    }

    private static void SkipSeparators(string json, ref int index)
    {
        // 공백, 쉼표, 콜론을 건너뛴다.
        while (index < json.Length)
        {
            char c = json[index];
            if (char.IsWhiteSpace(c) || c == ',' || c == ':')
            {
                index++;
                continue;
            }

            break;
        }
    }

    private static string ReadString(string json, ref int index)
    {
        // 1. 여는 따옴표를 확인한다.
        if (index >= json.Length || json[index] != '"')
        {
            throw new FormatException($"문자열이 아닌 값을 만났습니다. 위치: {index}");
        }

        index++;
        int start = index;

        // 2. 이스케이프가 없는 문자열은 잘라서 바로 돌려준다.
        while (index < json.Length)
        {
            char c = json[index];
            if (c == '"')
            {
                string plain = json.Substring(start, index - start);
                index++;
                return plain;
            }

            if (c == '\\')
            {
                break;
            }

            index++;
        }

        // 3. 이스케이프가 있으면 한 글자씩 풀어서 모은다.
        StringBuilder builder = new StringBuilder();
        builder.Append(json, start, index - start);
        while (index < json.Length)
        {
            char c = json[index];
            index++;
            if (c == '"')
            {
                return builder.ToString();
            }

            if (c != '\\')
            {
                builder.Append(c);
                continue;
            }

            char escaped = json[index];
            index++;
            switch (escaped)
            {
                case 'n':
                    builder.Append('\n');
                    break;
                case 'r':
                    builder.Append('\r');
                    break;
                case 't':
                    builder.Append('\t');
                    break;
                case 'b':
                    builder.Append('\b');
                    break;
                case 'f':
                    builder.Append('\f');
                    break;
                case 'u':
                    string hex = json.Substring(index, 4);
                    int code = Convert.ToInt32(hex, 16);
                    builder.Append((char)code);
                    index += 4;
                    break;
                default:
                    builder.Append(escaped);
                    break;
            }
        }

        throw new FormatException("문자열이 닫히지 않았습니다.");
    }
}
