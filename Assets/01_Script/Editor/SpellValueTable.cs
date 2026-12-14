using System.Collections.Generic;

// 증강 설명의 변수 하나가 가리키는 값. 수치이거나, 이미 다듬어진 글(계산식)이다.
public readonly struct SpellValue
{
    public double? Value { get; }
    public string Text { get; }

    // 게임이 0.3을 "30%"로 보여주는 계산식인지
    public bool Percent { get; }


    public SpellValue(double? value, string text, bool percent)
    {
        // 값을 보관한다.
        Value = value;
        Text = text;
        Percent = percent;
    }
}


// 증강 설명의 변수 이름 → 값 사전. 이름은 대소문자를 가리지 않고, 먼저 넣은 값을 지킨다.
public class SpellValueTable
{
    private readonly Dictionary<string, SpellValue> _values = new Dictionary<string, SpellValue>();
    private readonly List<string> _dataValueNames = new List<string>();

    // 스펠 데이터 값의 원래 이름 (스킬 슬롯을 짐작할 때 쓴다)
    public IReadOnlyList<string> DataValueNames => _dataValueNames;


    public void AddDataValueName(string name)
    {
        // 원래 대소문자 그대로 기록한다.
        _dataValueNames.Add(name);
    }

    public void TryAddNumber(string name, double value, bool percent = false)
    {
        // 수치를 넣는다.
        SpellValue entry = new SpellValue(value, null, percent);
        TryAdd(name, entry);
    }

    public void TryAddText(string name, string text, bool percent = false)
    {
        // 다듬어진 글을 넣는다.
        SpellValue entry = new SpellValue(null, text, percent);
        TryAdd(name, entry);
    }

    public void TryAdd(string name, SpellValue entry)
    {
        // 이미 있는 이름이면 먼저 넣은 값을 지킨다.
        string key = name.ToLowerInvariant();
        if (_values.ContainsKey(key))
        {
            return;
        }

        _values[key] = entry;
    }

    public bool TryGet(string name, out SpellValue entry)
    {
        // 1. 이름으로 찾는다.
        string key = name.ToLowerInvariant();
        if (_values.TryGetValue(key, out entry))
        {
            return true;
        }

        // 2. 이름이 bin에 해시로만 남았을 수 있어 해시로 한 번 더 찾는다.
        string hashKey = StringTableHash.GetBinKey(name);
        return _values.TryGetValue(hashKey, out entry);
    }

    public bool TryGetNumber(string name, out double value)
    {
        // 수치가 들어 있을 때만 돌려준다.
        value = 0;
        if (!TryGet(name, out SpellValue entry) || !entry.Value.HasValue)
        {
            return false;
        }

        value = entry.Value.Value;
        return true;
    }
}
