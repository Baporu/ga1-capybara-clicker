using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

// 스트링 테이블 원문의 참조와 변수를 채운 뒤 태그·아이콘·줄바꿈을 없앤 일반 텍스트로 만드는 클래스
public class AugmentTooltipBuilder
{
    private const string SpellNameKey = "SpellName";
    private const string DefaultSpellName = "해당";
    private const string SpellReferencePrefix = "spell.";
    private const string FirstStageSuffix = "0";
    private const int MaxReferencePasses = 4;

    // {{Key}}: 다른 문장 참조
    private static readonly Regex Reference = new Regex(@"\{\{\s*([^}]+?)\s*\}\}");

    // {{Key@f4@}}: 실시간 값으로 고르는 단계별 문장 참조
    private static readonly Regex StageReference = new Regex(@"^(.*?)@f[\d.]+@$");

    // @f1@, @f1.1*100@: 게임 스크립트가 실시간으로 채우는 값
    private static readonly Regex RuntimeVariable = new Regex(@"@f[\d.]+(?:\s*[*/]\s*-?[\d.]+)?@");
    private static readonly Regex RuntimeParenthesis = new Regex(@"\s*\([^()]*@f[\d.]+(?:\s*[*/]\s*-?[\d.]+)?@[^()]*\)");
    private static readonly Regex LineBreakSplit = new Regex(@"(<br\s*/?>)", RegexOptions.IgnoreCase);

    // @Name@, @Name*100@%, @spell.Script:Name@
    private static readonly Regex Placeholder = new Regex(@"@((?:spell\.\w+:)?[A-Za-z_][\w.]*)\s*(?:([*/])\s*(-?[\d.]+))?@(%(?!i:))?");

    // 일반 텍스트로 바꿀 때 쓰는 규칙
    private static readonly Regex LineBreaks = new Regex(@"(?:\s*(?:<br\s*/?>|<li\s*>)\s*)+", RegexOptions.IgnoreCase);
    private static readonly Regex Tag = new Regex(@"<[^>]+>");
    private static readonly Regex Icon = new Regex(@"%i:\w+%");
    private static readonly Regex Spaces = new Regex(@"\s+");
    private static readonly Regex SpaceBeforePunctuation = new Regex(@" ([.,!?])");

    // 스킬 하나에 붙는 증강의 슬롯: 이름 끝(_Q)이나 데이터 값 이름 앞(QAbilityHaste)에 드러난다
    private static readonly Regex SlotSuffix = new Regex(@"_([QWER])$");
    private static readonly Regex SlotPrefix = new Regex(@"^([QWER])[A-Z]");

    private readonly Func<string, string> _lookupString;
    private readonly Func<string, SpellValueTable> _lookupSpell;


    public AugmentTooltipBuilder(Func<string, string> lookupString, Func<string, SpellValueTable> lookupSpell)
    {
        // 스트링 테이블과 다른 스펠의 값을 찾는 방법을 보관한다.
        _lookupString = lookupString;
        _lookupSpell = lookupSpell;
    }

    public string Build(string raw, SpellValueTable values, List<string> unresolved)
    {
        // 1. 원문이 없으면 빈 문장이다.
        if (string.IsNullOrEmpty(raw))
        {
            return string.Empty;
        }

        // 2. 참조를 펼치고, 실시간 값을 지우고, 변수를 채운다.
        string spellName = GetSpellName(values);
        string expanded = ExpandReferences(raw, spellName);
        string withoutRuntime = RemoveRuntimeValues(expanded);
        string substituted = Substitute(withoutRuntime, values, unresolved);

        // 3. 일반 텍스트로 바꾼다.
        return ToPlainText(substituted);
    }

    public static string ToPlainText(string text)
    {
        // 1. 줄바꿈과 목록 기호는 몇 개든 공백 하나로 바꾼다.
        string spaced = LineBreaks.Replace(text, " ");

        // 2. 나머지 태그와 아이콘 표시를 지운다.
        string withoutTags = Tag.Replace(spaced, string.Empty);
        string withoutIcons = Icon.Replace(withoutTags, string.Empty);

        // 3. 공백을 하나로 줄이고 문장 부호 앞 공백을 지운다.
        string collapsed = Spaces.Replace(withoutIcons, " ");
        string tidied = SpaceBeforePunctuation.Replace(collapsed, "$1");
        return tidied.Trim();
    }

    public static string GuessSpellSlot(string augmentNameId, SpellValueTable values)
    {
        // 1. 이름 끝에 슬롯이 붙어 있으면 그것을 쓴다. (GoH_PentakillAug_W)
        Match suffix = SlotSuffix.Match(augmentNameId ?? string.Empty);
        if (suffix.Success)
        {
            return suffix.Groups[1].Value;
        }

        // 2. 데이터 값 이름이 슬롯으로 시작하면 그것을 쓴다. (QAbilityHaste)
        foreach (string name in values.DataValueNames)
        {
            Match prefix = SlotPrefix.Match(name);
            if (prefix.Success)
            {
                return prefix.Groups[1].Value;
            }
        }

        return null;
    }

    private static string GetSpellName(SpellValueTable values)
    {
        // 짐작한 스킬 슬롯이 있으면 쓰고, 없으면 "해당"으로 쓴다.
        if (values.TryGet(SpellNameKey, out SpellValue entry) && !string.IsNullOrEmpty(entry.Text))
        {
            return entry.Text;
        }

        return DefaultSpellName;
    }

    private string ExpandReferences(string text, string spellName)
    {
        // 참조한 문장에도 참조가 있을 수 있어 여러 번 펼친다. (순환을 막으려고 횟수를 제한한다)
        string result = text;
        for (int pass = 0; pass < MaxReferencePasses; pass++)
        {
            if (!Reference.IsMatch(result))
            {
                break;
            }

            result = Reference.Replace(result, match => ResolveReference(match, spellName));
        }

        return result;
    }

    private string ResolveReference(Match match, string spellName)
    {
        // 1. {{SpellName}}은 스킬 슬롯으로 바꾼다.
        string key = match.Groups[1].Value;
        if (string.Equals(key, SpellNameKey, StringComparison.OrdinalIgnoreCase))
        {
            return spellName;
        }

        // 2. {{Key@fN@}}는 처음 단계 문장(Key0)을 쓴다.
        Match stage = StageReference.Match(key);
        if (stage.Success)
        {
            key = stage.Groups[1].Value + FirstStageSuffix;
        }

        // 3. 찾지 못하면 지운다.
        string found = _lookupString(key);
        return found ?? string.Empty;
    }

    private static string RemoveRuntimeValues(string text)
    {
        // 1. "(@f1@)"처럼 괄호로 덧붙은 실시간 값은 괄호째 지운다.
        string withoutParenthesis = RuntimeParenthesis.Replace(text, string.Empty);

        // 2. 남은 실시간 값이 든 줄(<br> 단위)은 통째로 지운다.
        string[] segments = LineBreakSplit.Split(withoutParenthesis);
        for (int i = 0; i < segments.Length; i++)
        {
            if (RuntimeVariable.IsMatch(segments[i]))
            {
                segments[i] = string.Empty;
            }
        }

        return string.Concat(segments);
    }

    private string Substitute(string text, SpellValueTable values, List<string> unresolved)
    {
        // 변수마다 값을 찾아 바꾼다.
        return Placeholder.Replace(text, match => ResolvePlaceholder(match, values, unresolved));
    }

    private string ResolvePlaceholder(Match match, SpellValueTable values, List<string> unresolved)
    {
        // 1. 변수 이름, 연산자, 피연산자, 뒤에 붙은 %를 꺼낸다.
        string name = match.Groups[1].Value;
        string operatorText = match.Groups[2].Value;
        string operandText = match.Groups[3].Value;
        string percentSign = match.Groups[4].Value;

        // 2. 값을 찾지 못하면 지우고 이름을 기록한다.
        if (!TryFindValue(name, values, out SpellValue entry))
        {
            unresolved.Add(name);
            return string.Empty;
        }

        // 3. 다듬어진 글은 그대로 쓴다. 퍼센트 계산식은 %를 이미 갖고 있어 뒤의 %를 버린다.
        bool hasOperator = operatorText.Length > 0;
        if (entry.Text != null)
        {
            if (hasOperator)
            {
                unresolved.Add(name);
                return string.Empty;
            }

            return entry.Percent ? entry.Text : entry.Text + percentSign;
        }

        // 4. 수치는 연산자가 있으면 원문이 직접 곱하거나 나눈다.
        double value = entry.Value ?? 0;
        if (hasOperator)
        {
            double operand = double.Parse(operandText, CultureInfo.InvariantCulture);
            double result = operatorText == "*" ? value * operand : value / operand;
            string scaled = SpellCalculationRenderer.FormatNumber(result);
            return scaled + percentSign;
        }

        // 5. 연산자가 없으면 퍼센트 계산식만 100을 곱해 %를 붙인다.
        if (entry.Percent)
        {
            string percentNumber = SpellCalculationRenderer.FormatNumber(value * 100);
            return $"{percentNumber}%";
        }

        string number = SpellCalculationRenderer.FormatNumber(value);
        return number + percentSign;
    }

    private bool TryFindValue(string name, SpellValueTable values, out SpellValue entry)
    {
        // 1. @spell.Script:Name@은 다른 스펠의 값에서 찾는다.
        if (!name.StartsWith(SpellReferencePrefix, StringComparison.Ordinal))
        {
            return values.TryGet(name, out entry);
        }

        entry = default;
        string reference = name.Substring(SpellReferencePrefix.Length);
        int colon = reference.IndexOf(':');
        if (colon < 0)
        {
            return false;
        }

        // 2. 스펠을 찾지 못하면 실패다.
        string scriptName = reference.Substring(0, colon);
        string variable = reference.Substring(colon + 1);
        SpellValueTable spellValues = _lookupSpell(scriptName);
        if (spellValues == null)
        {
            return false;
        }

        return spellValues.TryGet(variable, out entry);
    }
}
