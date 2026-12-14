using System.Collections.Generic;
using System.Text;

// 구글 시트에서 받은 CSV(id,이름,등급,설명)를 id → 설명 사전으로 바꾸는 파서
public static class AugmentSheetParser
{
    private const int IdColumn = 0;
    private const int TextColumn = 3;


    public static Dictionary<int, string> Parse(string csv)
    {
        // 1. 비어 있으면 빈 사전을 돌려준다.
        Dictionary<int, string> result = new Dictionary<int, string>();
        if (string.IsNullOrEmpty(csv))
        {
            return result;
        }

        // 2. CSV를 줄과 칸으로 나눈다.
        List<List<string>> rows = ParseRows(csv);

        // 3. 헤더(첫 줄)를 건너뛰고 id와 설명을 사전에 담는다.
        for (int i = 1; i < rows.Count; i++)
        {
            List<string> row = rows[i];
            if (row.Count <= TextColumn)
            {
                continue;
            }

            // 4. id가 숫자가 아니거나 설명이 비어 있으면 건너뛴다.
            string idText = row[IdColumn].Trim();
            if (!int.TryParse(idText, out int id))
            {
                continue;
            }

            string text = row[TextColumn];
            if (string.IsNullOrEmpty(text))
            {
                continue;
            }

            result[id] = text;
        }

        return result;
    }

    private static List<List<string>> ParseRows(string csv)
    {
        // 1. 앞의 BOM을 떼어낸다.
        if (csv[0] == '﻿')
        {
            csv = csv.Substring(1);
        }

        List<List<string>> rows = new List<List<string>>();
        List<string> row = new List<string>();
        StringBuilder cell = new StringBuilder();
        bool inQuotes = false;

        // 2. 글자를 하나씩 읽으며 칸과 줄을 나눈다.
        for (int i = 0; i < csv.Length; i++)
        {
            char c = csv[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    // 따옴표 두 개는 따옴표 글자 하나, 하나는 칸의 끝이다.
                    bool isEscaped = i + 1 < csv.Length && csv[i + 1] == '"';
                    if (isEscaped)
                    {
                        cell.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    cell.Append(c);
                }

                continue;
            }

            if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == ',')
            {
                row.Add(cell.ToString());
                cell.Clear();
            }
            else if (c == '\r' || c == '\n')
            {
                // \r\n은 한 번의 줄바꿈으로 본다.
                if (c == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n')
                {
                    i++;
                }

                row.Add(cell.ToString());
                cell.Clear();
                rows.Add(row);
                row = new List<string>();
            }
            else
            {
                cell.Append(c);
            }
        }

        // 3. 마지막 줄에 줄바꿈이 없으면 남은 칸을 마무리한다.
        if (cell.Length > 0 || row.Count > 0)
        {
            row.Add(cell.ToString());
            rows.Add(row);
        }

        return rows;
    }
}
