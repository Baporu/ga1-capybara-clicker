using System.Collections.Generic;
using Newtonsoft.Json.Linq;

// 아수라장 모드 데이터(kiwi.bin.json)에서 증강, 스펠, 퀘스트를 찾아 주는 클래스
public class KiwiBinData
{
    private const string TypeField = "__type";
    private const string AugmentType = "AugmentData";
    private const string SpellObjectType = "SpellObject";

    // 퀘스트 단계의 목표 수치 필드. 이름이 알려지지 않아 해시로만 남아 있다.
    private const string MilestoneTargetField = "{7fec0982}";

    private readonly JObject _root;
    private readonly Dictionary<int, JObject> _augments = new Dictionary<int, JObject>();
    private readonly Dictionary<string, JObject> _spellsByScript = new Dictionary<string, JObject>();

    public int AugmentCount => _augments.Count;


    public KiwiBinData(string json)
    {
        // 1. 전체를 읽는다.
        _root = JObject.Parse(json);

        // 2. 증강은 id로, 스펠은 스크립트 이름으로 찾을 수 있게 모은다.
        foreach (JProperty property in _root.Properties())
        {
            JObject entry = property.Value as JObject;
            if (entry == null)
            {
                continue;
            }

            string type = (string)entry[TypeField];
            if (type == AugmentType)
            {
                AddAugment(entry);
                continue;
            }

            if (type == SpellObjectType)
            {
                AddSpell(entry);
            }
        }
    }

    public bool TryGetAugment(int id, out JObject augment)
    {
        // id로 증강을 찾는다.
        return _augments.TryGetValue(id, out augment);
    }

    public JObject FindSpellByScript(string scriptName)
    {
        // 스크립트 이름으로 스펠 데이터를 찾는다. (@spell.이름:변수@ 참조용)
        _spellsByScript.TryGetValue(scriptName, out JObject spell);
        return spell;
    }

    public List<JObject> GetSpells(JObject augment)
    {
        // 1. 주 스펠과 추가 스펠의 경로를 모은다.
        List<string> paths = new List<string>();
        string rootPath = (string)augment["RootSpell"];
        if (!string.IsNullOrEmpty(rootPath))
        {
            paths.Add(rootPath);
        }

        JArray additional = augment["AdditionalSpells"] as JArray;
        if (additional != null)
        {
            foreach (JToken token in additional)
            {
                string path = (string)token;
                if (!string.IsNullOrEmpty(path))
                {
                    paths.Add(path);
                }
            }
        }

        // 2. 경로마다 스펠 데이터(mSpell)를 찾는다. 없는 것은 건너뛴다.
        List<JObject> spells = new List<JObject>();
        foreach (string path in paths)
        {
            JObject entry = _root[path] as JObject;
            JObject spell = entry?["mSpell"] as JObject;
            if (spell != null)
            {
                spells.Add(spell);
            }
        }

        return spells;
    }

    public bool TryGetQuestRequirement(JObject augment, out string requirement)
    {
        // 1. 퀘스트 증강이 가리키는 퀘스트 데이터를 찾는다.
        requirement = null;
        string questPath = (string)augment["QuestData"]?["Quest"];
        if (string.IsNullOrEmpty(questPath))
        {
            return false;
        }

        JObject quest = _root[questPath] as JObject;
        JArray milestones = quest?["Milestones"] as JArray;
        if (milestones == null)
        {
            return false;
        }

        // 2. 단계마다 목표 수치를 모은다.
        List<string> targets = new List<string>();
        foreach (JToken milestone in milestones)
        {
            JToken target = milestone[MilestoneTargetField];
            if (target == null)
            {
                continue;
            }

            double value = (double)target;
            string text = SpellCalculationRenderer.FormatNumber(value);
            targets.Add(text);
        }

        // 3. 단계가 여러 개면 "50/250/700"처럼 모두 보여준다.
        if (targets.Count == 0)
        {
            return false;
        }

        requirement = string.Join("/", targets);
        return true;
    }

    private void AddAugment(JObject entry)
    {
        // id가 있는 증강만 모은다.
        int? id = (int?)entry["AugmentPlatformId"];
        if (id.HasValue)
        {
            _augments[id.Value] = entry;
        }
    }

    private void AddSpell(JObject entry)
    {
        // 스크립트 이름과 스펠 데이터가 모두 있는 것만, 처음 나온 것을 모은다.
        string scriptName = (string)entry["mScriptName"];
        JObject spell = entry["mSpell"] as JObject;
        if (string.IsNullOrEmpty(scriptName) || spell == null || _spellsByScript.ContainsKey(scriptName))
        {
            return;
        }

        _spellsByScript[scriptName] = spell;
    }
}
