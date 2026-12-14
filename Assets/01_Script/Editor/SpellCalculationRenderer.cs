using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

// 스펠 데이터 값과 계산식(mSpellCalculations)을 읽어 변수 사전을 채우는 클래스
public static class SpellCalculationRenderer
{
    private const string TypeField = "__type";
    private const string NumberPart = "NumberCalculationPart";
    private const string NamedDataValuePart = "NamedDataValueCalculationPart";
    private const string LevelInterpolationPart = "ByCharLevelInterpolationCalculationPart";
    private const string LevelBreakpointsPart = "ByCharLevelBreakpointsCalculationPart";
    private const string StatByNamedDataValuePart = "StatByNamedDataValueCalculationPart";
    private const string StatByCoefficientPart = "StatByCoefficientCalculationPart";
    private const string CalculationReferencePart = "{f3cbe7b2}";
    private const string ModifiedCalculation = "GameCalculationModified";
    private const string LevelScaledSuffix = "(레벨 비례)";
    private const string BonusStatPrefix = "추가 ";
    private const int BonusStatFormula = 2;
    private const int CalculationPasses = 2;

    // 스탯 번호 → 이름. bin에는 번호만 있어 데이터에서 짐작한 표를 쓴다. 치명타(8)처럼 백분율 스탯은 뺐다.
    private static readonly Dictionary<int, string> StatNames = new Dictionary<int, string>
    {
        { 0, "주문력" },
        { 1, "방어력" },
        { 2, "공격력" },
        { 4, "공격 속도" },
        { 6, "마법 저항력" },
        { 11, "스킬 가속" },
        { 12, "체력" }
    };


    public static void Fill(SpellValueTable table, IReadOnlyList<JObject> spells)
    {
        // 1. 계산식이 데이터 값을 이름이나 해시로 가리키므로 데이터 값부터 모두 넣는다.
        foreach (JObject spell in spells)
        {
            AddDataValues(table, spell);
        }

        // 2. 계산식을 넣는다. 다른 계산식을 가리키는 것이 있어 두 번 돈다.
        for (int pass = 0; pass < CalculationPasses; pass++)
        {
            foreach (JObject spell in spells)
            {
                AddCalculations(table, spell);
            }
        }

        // 3. 다른 계산식에 배수를 곱하는 계산식을 넣는다.
        foreach (JObject spell in spells)
        {
            AddModifiedCalculations(table, spell);
        }
    }

    public static string FormatNumber(double value)
    {
        // 소수 둘째 자리까지 반올림하고 뒤의 0은 지운다.
        double rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);
        return rounded.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static void AddDataValues(SpellValueTable table, JObject spell)
    {
        // 1. DataValues가 없으면 넘어간다.
        JArray dataValues = spell["DataValues"] as JArray;
        if (dataValues == null)
        {
            return;
        }

        // 2. 값마다 첫 번째 값을 이름과 해시 둘 다로 넣는다.
        foreach (JToken token in dataValues)
        {
            string name = (string)token["name"];
            if (string.IsNullOrEmpty(name))
            {
                continue;
            }

            JArray values = token["values"] as JArray;
            double value = 0;
            if (values != null && values.Count > 0)
            {
                value = (double)values[0];
            }

            string hashKey = StringTableHash.GetBinKey(name);
            table.TryAddNumber(name, value);
            table.TryAddNumber(hashKey, value);
            table.AddDataValueName(name);
        }
    }

    private static void AddCalculations(SpellValueTable table, JObject spell)
    {
        // 1. 계산식이 없으면 넘어간다.
        JObject calculations = spell["mSpellCalculations"] as JObject;
        if (calculations == null)
        {
            return;
        }

        foreach (JProperty property in calculations.Properties())
        {
            // 2. 배수 계산식은 마지막에 따로 처리한다.
            JObject calculation = property.Value as JObject;
            if (calculation == null || (string)calculation[TypeField] == ModifiedCalculation)
            {
                continue;
            }

            // 3. 이미 넣었으면 넘어간다.
            if (table.TryGet(property.Name, out SpellValue _))
            {
                continue;
            }

            // 4. 배수를 구할 수 없으면 넘어간다.
            double? multiplier = GetMultiplier(calculation, table);
            if (!multiplier.HasValue)
            {
                continue;
            }

            AddCalculation(table, property.Name, calculation, multiplier.Value);
        }
    }

    private static void AddModifiedCalculations(SpellValueTable table, JObject spell)
    {
        // 1. 계산식이 없으면 넘어간다.
        JObject calculations = spell["mSpellCalculations"] as JObject;
        if (calculations == null)
        {
            return;
        }

        foreach (JProperty property in calculations.Properties())
        {
            // 2. 배수 계산식만 고른다.
            JObject calculation = property.Value as JObject;
            if (calculation == null || (string)calculation[TypeField] != ModifiedCalculation)
            {
                continue;
            }

            // 3. 가리키는 계산식과 두 배수를 찾는다.
            string baseName = (string)calculation["mModifiedGameCalculation"];
            JObject baseCalculation = baseName == null ? null : calculations[baseName] as JObject;
            if (baseCalculation == null)
            {
                continue;
            }

            double? multiplier = GetMultiplier(calculation, table);
            double? baseMultiplier = GetMultiplier(baseCalculation, table);
            if (!multiplier.HasValue || !baseMultiplier.HasValue)
            {
                continue;
            }

            // 4. 두 배수를 곱해 가리키는 계산식을 렌더링한다.
            double combined = multiplier.Value * baseMultiplier.Value;
            AddCalculation(table, property.Name, baseCalculation, combined);
        }
    }

    private static void AddCalculation(SpellValueTable table, string name, JObject calculation, double multiplier)
    {
        // 1. 상수 하나뿐인 계산식은 수치로 넣는다. (설명이 "@Calc*100@"처럼 직접 곱할 수 있다)
        bool percent = IsPercent(calculation);
        JArray parts = calculation["mFormulaParts"] as JArray;
        if (parts != null && parts.Count == 1 && (string)parts[0][TypeField] == NumberPart)
        {
            double number = GetDouble(parts[0], "mNumber");
            table.TryAddNumber(name, number * multiplier, percent);
            return;
        }

        // 2. 나머지는 다듬어진 글로 넣는다.
        string text = Render(calculation, table, multiplier);
        if (text != null)
        {
            table.TryAddText(name, text, percent);
        }
    }

    private static string Render(JObject calculation, SpellValueTable table, double multiplier)
    {
        // 1. 파트가 없으면 렌더링할 수 없다.
        JArray parts = calculation["mFormulaParts"] as JArray;
        if (parts == null || parts.Count == 0)
        {
            return null;
        }

        // 2. 파트를 하나씩 렌더링한다. 하나라도 못 읽으면 합 전체가 틀리므로 포기한다.
        bool percent = IsPercent(calculation);
        List<string> terms = new List<string>();
        foreach (JToken token in parts)
        {
            JObject part = token as JObject;
            if (part == null)
            {
                return null;
            }

            string term = RenderPart(part, table, multiplier, percent);
            if (term == null)
            {
                return null;
            }

            terms.Add(term);
        }

        // 3. 항이 여럿이면 게임처럼 괄호로 묶어 더한다.
        if (terms.Count == 1)
        {
            return terms[0];
        }

        string joined = string.Join(" + ", terms);
        return $"({joined})";
    }

    private static string RenderPart(JObject part, SpellValueTable table, double multiplier, bool percent)
    {
        // 파트 종류마다 한 항을 만든다. 모르는 종류는 null이다.
        string type = (string)part[TypeField];
        switch (type)
        {
            case NumberPart:
                {
                    double number = GetDouble(part, "mNumber");
                    return FormatScalar(number * multiplier, percent);
                }
            case NamedDataValuePart:
                {
                    string name = GetDataValueName(part);
                    if (name == null || !table.TryGetNumber(name, out double value))
                    {
                        return null;
                    }

                    return FormatScalar(value * multiplier, percent);
                }
            case LevelInterpolationPart:
                {
                    double start = GetDouble(part, "mStartValue");
                    double end = GetDouble(part, "mEndValue");
                    return FormatRange(start * multiplier, end * multiplier, percent);
                }
            case LevelBreakpointsPart:
                return RenderBreakpoints(part, multiplier, percent);
            case StatByNamedDataValuePart:
                {
                    string name = GetDataValueName(part);
                    if (name == null || !table.TryGetNumber(name, out double ratio))
                    {
                        return null;
                    }

                    return RenderStat(ratio * multiplier, percent, part);
                }
            case StatByCoefficientPart:
                {
                    double coefficient = GetDouble(part, "mCoefficient");
                    return RenderStat(coefficient * multiplier, percent, part);
                }
            case CalculationReferencePart:
                return RenderReference(part, table, multiplier, percent);
            default:
                return null;
        }
    }

    private static string RenderBreakpoints(JObject part, double multiplier, bool percent)
    {
        // 1. 1레벨 값에 구간마다 더해지는 값을 모두 더해 최댓값을 구한다.
        double first = GetDouble(part, "mLevel1Value");
        double last = first;
        JArray breakpoints = part["mBreakpoints"] as JArray;
        if (breakpoints != null)
        {
            foreach (JToken breakpoint in breakpoints)
            {
                last += GetDouble(breakpoint, "mAdditionalBonusAtThisLevel");
            }
        }

        // 2. 값이 하나뿐이면 범위로 쓰지 않는다.
        if (first == last)
        {
            return FormatScalar(first * multiplier, percent);
        }

        return FormatRange(first * multiplier, last * multiplier, percent);
    }

    private static string RenderStat(double ratio, bool percent, JObject part)
    {
        // 1. 이름을 아는 스탯만 쓴다. 틀린 스탯을 적느니 비워 둔다.
        int stat = (int?)part["mStat"] ?? 0;
        if (!StatNames.TryGetValue(stat, out string statName))
        {
            return null;
        }

        // 2. 비율은 스탯 1당 값이라 100을 곱해 "스탯 100당 %"로 쓴다. 퍼센트 계산식이면 한 번 더 곱한다.
        int formula = (int?)part["mStatFormula"] ?? 0;
        string bonus = formula == BonusStatFormula ? BonusStatPrefix : string.Empty;
        double scale = percent ? 10000 : 100;
        string number = FormatNumber(ratio * scale);
        return $"{number}% {bonus}{statName}";
    }

    private static string RenderReference(JObject part, SpellValueTable table, double multiplier, bool percent)
    {
        // 1. 가리키는 계산식이 아직 없으면 렌더링할 수 없다.
        string key = (string)part["mSpellCalculationKey"];
        if (key == null || !table.TryGet(key, out SpellValue entry))
        {
            return null;
        }

        // 2. 글이면 그대로, 수치면 배수를 곱해 쓴다.
        if (entry.Text != null)
        {
            return entry.Text;
        }

        double value = entry.Value ?? 0;
        return FormatScalar(value * multiplier, percent);
    }

    private static double? GetMultiplier(JObject calculation, SpellValueTable table)
    {
        // 1. 배수가 없으면 1이다.
        JObject part = calculation["mMultiplier"] as JObject;
        if (part == null)
        {
            return 1;
        }

        // 2. 숫자 하나이거나 데이터 값 하나인 배수만 쓸 수 있다.
        string type = (string)part[TypeField];
        if (type == NumberPart)
        {
            return GetDouble(part, "mNumber");
        }

        if (type == NamedDataValuePart)
        {
            string name = GetDataValueName(part);
            if (name != null && table.TryGetNumber(name, out double value))
            {
                return value;
            }
        }

        return null;
    }

    private static string GetDataValueName(JObject part)
    {
        // 1. mDataValue 이름으로 찾는다.
        string name = (string)part["mDataValue"];
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        // 2. 필드 이름이 해시로 남았으면 __type 말고 유일한 문자열을 쓴다.
        foreach (JProperty property in part.Properties())
        {
            if (property.Name != TypeField && property.Value.Type == JTokenType.String)
            {
                return (string)property.Value;
            }
        }

        return null;
    }

    private static bool IsPercent(JObject calculation)
    {
        // 게임이 %로 보여주는 계산식인지 확인한다.
        JToken flag = calculation["mDisplayAsPercent"];
        return flag != null && flag.Type == JTokenType.Boolean && (bool)flag;
    }

    private static double GetDouble(JToken token, string field)
    {
        // 없는 숫자 필드는 0이다.
        JToken value = token[field];
        if (value == null)
        {
            return 0;
        }

        return (double)value;
    }

    private static string FormatScalar(double value, bool percent)
    {
        // 퍼센트 계산식이면 100을 곱하고 %를 붙인다.
        if (!percent)
        {
            return FormatNumber(value);
        }

        string number = FormatNumber(value * 100);
        return $"{number}%";
    }

    private static string FormatRange(double start, double end, bool percent)
    {
        // 레벨에 따라 변하는 값은 범위로 쓴다.
        string first = FormatScalar(start, percent);
        string last = FormatScalar(end, percent);
        return $"{first}~{last}{LevelScaledSuffix}";
    }
}
