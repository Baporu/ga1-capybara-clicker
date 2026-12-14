using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

// 증강 목록, 아수라장 모드 데이터, 스트링 테이블을 받아 변수를 채운 증강별 설명문 JSON을 만들거나, 스트링 테이블 원본만 받는 에디터 창
public class AugmentStringTableTool : EditorWindow
{
    private const string BaseUrl = "https://raw.communitydragon.org";
    private const string AugmentListPath = "plugins/rcp-be-lol-game-data/global/ko_kr/v1/cherry-augments.json";
    private const string ModeListPath = "plugins/rcp-be-lol-game-data/global/ko_kr/v1/augment-lists.json";
    private const string KiwiBinPath = "game/maps/modespecificdata/kiwi.bin.json";
    private const string AramModeName = "KIWI";
    private const string StringTablePath = "game/ko_kr/data/menu/en_us/lol.stringtable.json";
    private const string OutputPath = "Assets/07_Data/AugmentTooltips.json";
    private const string RawFolder = "Library/AugmentData";
    private const string RawFileName = "lol.stringtable.json";
    private const string SpellNameKey = "SpellName";
    private const string QuestRequirementKey = "QuestRequirement";
    private const int TimeoutSeconds = 300;

    // 툴팁이 이 글자 수(공백 제외)보다 짧으면 요약을 대신 쓴다.
    private const int MinTooltipLength = 10;

    private enum Step
    {
        Idle,
        AugmentList,
        ModeList,
        KiwiBin,
        StringTable
    }

    // 스트링 테이블을 받을 패치 버전
    [SerializeField] private string _stringTablePatch = "latest";

    // 증강 목록과 아수라장 모드 데이터를 받을 패치 버전
    [SerializeField] private string _augmentPatch = "16.24";

    private Step _step = Step.Idle;
    private bool _rawOnly;
    private UnityWebRequest _request;
    private string _currentUrl;
    private string _augmentJson;
    private string _modeListJson;
    private string _kiwiBinJson;


    [MenuItem("Tools/Augment/String Table")]
    private static void Open()
    {
        // 창을 연다.
        GetWindow<AugmentStringTableTool>("Augment String Table");
    }

    private void OnGUI()
    {
        // 1. 패치 버전 입력칸을 그린다.
        EditorGUILayout.LabelField("패치 버전", EditorStyles.boldLabel);
        _stringTablePatch = EditorGUILayout.TextField("스트링 테이블", _stringTablePatch);
        _augmentPatch = EditorGUILayout.TextField("증강 목록·모드 데이터", _augmentPatch);
        EditorGUILayout.Space();

        // 2. 받는 중에는 버튼을 막는다.
        using (new EditorGUI.DisabledScope(_step != Step.Idle))
        {
            if (GUILayout.Button("바로 추리기 (증강별 설명 JSON 저장)", GUILayout.Height(32)))
            {
                StartDownload(false);
            }

            if (GUILayout.Button("원본만 받기 (스트링 테이블 36MB)", GUILayout.Height(32)))
            {
                StartDownload(true);
            }
        }

        // 3. 저장 위치를 안내한다.
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox($"추리기 결과: {OutputPath}\n원본: {RawFolder}/{RawFileName} (Assets 밖)", MessageType.Info);
    }

    private void OnDisable()
    {
        // 창을 닫으면 진행 중인 요청을 정리한다.
        Finish();
    }

    private void StartDownload(bool rawOnly)
    {
        // 1. 원본만 받을지에 따라 시작 단계를 정한다.
        _rawOnly = rawOnly;
        if (rawOnly)
        {
            string tableUrl = GetStringTableUrl();
            BeginRequest(Step.StringTable, tableUrl);
            return;
        }

        string listUrl = GetAugmentListUrl();
        BeginRequest(Step.AugmentList, listUrl);
    }

    private void BeginRequest(Step step, string url)
    {
        // 1. 요청을 만들어 보낸다.
        _step = step;
        _currentUrl = url;
        _request = UnityWebRequest.Get(url);
        _request.timeout = TimeoutSeconds;
        _request.SendWebRequest();

        // 2. 에디터 업데이트에서 진행 상황을 확인한다.
        EditorApplication.update -= OnUpdate;
        EditorApplication.update += OnUpdate;
    }

    private void OnUpdate()
    {
        // 1. 진행 표시를 갱신하고 취소를 확인한다.
        if (_request == null)
        {
            Finish();
            return;
        }

        string title = GetProgressTitle();
        float progress = _request.downloadProgress;
        bool canceled = EditorUtility.DisplayCancelableProgressBar(title, _currentUrl, progress);
        if (canceled)
        {
            Debug.LogWarning("다운로드를 취소했습니다.");
            Finish();
            return;
        }

        // 2. 아직 받는 중이면 다음 프레임을 기다린다.
        if (!_request.isDone)
        {
            return;
        }

        // 3. 실패하면 이유를 남기고 끝낸다.
        if (_request.result != UnityWebRequest.Result.Success)
        {
            string error = _request.error;
            Debug.LogError($"다운로드 실패: {_currentUrl}, {error}");
            Finish();
            return;
        }

        // 4. 단계에 맞게 결과를 처리한다.
        Step finishedStep = _step;
        if (finishedStep == Step.AugmentList)
        {
            _augmentJson = _request.downloadHandler.text;
            string modeUrl = GetModeListUrl();
            DisposeRequest();
            BeginRequest(Step.ModeList, modeUrl);
            return;
        }

        if (finishedStep == Step.ModeList)
        {
            _modeListJson = _request.downloadHandler.text;
            string kiwiBinUrl = GetKiwiBinUrl();
            DisposeRequest();
            BeginRequest(Step.KiwiBin, kiwiBinUrl);
            return;
        }

        if (finishedStep == Step.KiwiBin)
        {
            _kiwiBinJson = _request.downloadHandler.text;
            string tableUrl = GetStringTableUrl();
            DisposeRequest();
            BeginRequest(Step.StringTable, tableUrl);
            return;
        }

        byte[] bytes = _request.downloadHandler.data;
        string tableJson = _rawOnly ? null : _request.downloadHandler.text;
        Finish();
        if (_rawOnly)
        {
            SaveRaw(bytes);
            return;
        }

        BuildAndSave(_augmentJson, _modeListJson, _kiwiBinJson, tableJson);
    }

    private void SaveRaw(byte[] bytes)
    {
        // 원본을 Library 아래에 저장한다. (Assets 밖이라 임포트되지 않는다)
        Directory.CreateDirectory(RawFolder);
        string path = Path.Combine(RawFolder, RawFileName);
        File.WriteAllBytes(path, bytes);
        double megabytes = bytes.Length / 1048576.0;
        Debug.Log($"스트링 테이블 원본 저장: {path} ({megabytes:F1}MB)");
    }

    private void BuildAndSave(string augmentJson, string modeListJson, string kiwiBinJson, string tableJson)
    {
        // 1. 증강 목록을 읽는다. 루트가 배열이라 감싸서 파싱한다.
        string wrapped = $"{{\"items\":{augmentJson}}}";
        AugmentListWrapper list = JsonUtility.FromJson<AugmentListWrapper>(wrapped);
        if (list == null || list.items == null || list.items.Count == 0)
        {
            Debug.LogError("증강 목록이 비어 있어 중단합니다.");
            return;
        }

        // 2. 아수라장 증강 목록으로 한 번 더 거른다.
        List<AugmentData> filtered = FilterByAramList(list.items, modeListJson);
        if (filtered == null)
        {
            return;
        }

        // 3. 아수라장 모드 데이터와 스트링 테이블을 읽는다.
        KiwiBinData bin = new KiwiBinData(kiwiBinJson);
        Dictionary<string, string> table = StringTableParser.ParseEntries(tableJson);
        Debug.Log($"모드 데이터 증강 {bin.AugmentCount}개, 스트링 테이블 {table.Count}개 읽음");

        // 4. 다른 스펠의 값을 찾을 때 같은 스펠을 다시 계산하지 않도록 담아 둔다.
        Dictionary<string, SpellValueTable> spellCache = new Dictionary<string, SpellValueTable>();
        AugmentTooltipBuilder builder = new AugmentTooltipBuilder(
            key => LookupString(table, key),
            scriptName => LookupSpellValues(bin, spellCache, scriptName));

        // 5. 증강마다 모드 데이터에 적힌 키로 설명을 만든다.
        AugmentTooltipFile file = new AugmentTooltipFile();
        file.patch = _augmentPatch;
        file.entries = new List<AugmentTooltipEntry>();
        List<string> missing = new List<string>();
        List<string> fallbacks = new List<string>();
        List<string> partials = new List<string>();
        foreach (AugmentData augment in filtered)
        {
            if (!bin.TryGetAugment(augment.id, out JObject binAugment))
            {
                missing.Add($"{augment.augmentNameId}({augment.nameTRA})");
                continue;
            }

            List<string> unresolved = new List<string>();
            AugmentTooltipEntry entry = CreateEntry(augment, binAugment, bin, builder, table, unresolved, out bool usedSummary);
            file.entries.Add(entry);
            if (usedSummary)
            {
                fallbacks.Add(augment.nameTRA);
            }

            if (unresolved.Count > 0)
            {
                string names = string.Join(", ", unresolved);
                partials.Add($"{augment.nameTRA}({augment.id}): {names}");
            }
        }

        file.entries.Sort((a, b) => a.id.CompareTo(b.id));

        // 6. JSON으로 저장하고 에셋을 갱신한다.
        string output = JsonUtility.ToJson(file, true);
        File.WriteAllText(OutputPath, output, new UTF8Encoding(false));
        AssetDatabase.ImportAsset(OutputPath);

        // 7. 결과를 요약해 로그로 남긴다.
        LogResult(filtered.Count, file.entries.Count, missing, fallbacks, partials);
    }

    private static AugmentTooltipEntry CreateEntry(AugmentData augment, JObject binAugment, KiwiBinData bin, AugmentTooltipBuilder builder,
        Dictionary<string, string> table, List<string> unresolved, out bool usedSummary)
    {
        // 1. 증강의 스펠 값과 계산식으로 변수 사전을 만든다.
        List<JObject> spells = bin.GetSpells(binAugment);
        SpellValueTable values = new SpellValueTable();
        SpellCalculationRenderer.Fill(values, spells);

        // 2. 퀘스트 목표와 스킬 슬롯을 더한다.
        if (bin.TryGetQuestRequirement(binAugment, out string requirement))
        {
            values.TryAddText(QuestRequirementKey, requirement);
        }

        string slot = AugmentTooltipBuilder.GuessSpellSlot(augment.augmentNameId, values);
        if (slot != null)
        {
            values.TryAddText(SpellNameKey, slot);
        }

        // 3. 모드 데이터에 적힌 툴팁 키와 요약 키로 원문을 찾는다.
        string tooltipKey = GetLowerKey(binAugment, "AugmentTooltipTra");
        string summaryKey = GetLowerKey(binAugment, "DescriptionTra");
        string tooltipRaw = LookupString(table, tooltipKey);
        string summaryRaw = LookupString(table, summaryKey);

        // 4. 변수를 채운 일반 텍스트를 만든다.
        List<string> tooltipUnresolved = new List<string>();
        List<string> summaryUnresolved = new List<string>();
        string tooltip = builder.Build(tooltipRaw, values, tooltipUnresolved);
        string summary = builder.Build(summaryRaw, values, summaryUnresolved);

        // 5. 툴팁이 거의 비었으면 요약을 대신 쓴다.
        string compact = tooltip.Replace(" ", string.Empty);
        usedSummary = compact.Length < MinTooltipLength;
        List<string> textUnresolved = usedSummary ? summaryUnresolved : tooltipUnresolved;
        AddDistinct(unresolved, textUnresolved);
        AddDistinct(unresolved, summaryUnresolved);

        // 6. 결과 항목을 채운다. 이름, 등급, 아이콘은 증강 목록의 값을 쓴다.
        AugmentTooltipEntry entry = new AugmentTooltipEntry();
        entry.id = augment.id;
        entry.augmentNameId = augment.augmentNameId;
        entry.nameKo = augment.nameTRA;
        entry.rarity = augment.rarity;
        entry.augmentSmallIconPath = augment.augmentSmallIconPath;
        entry.augmentLargeIconPath = augment.augmentLargeIconPath;
        entry.key = tooltipKey;
        entry.text = usedSummary ? summary : tooltip;
        entry.summaryKey = summaryKey;
        entry.summary = summary;
        return entry;
    }

    private static string LookupString(Dictionary<string, string> table, string key)
    {
        // 1. 키가 없으면 찾지 않는다.
        if (string.IsNullOrEmpty(key))
        {
            return null;
        }

        // 2. 평문 키로 먼저 찾는다.
        string lower = key.ToLowerInvariant();
        if (table.TryGetValue(lower, out string text))
        {
            return text;
        }

        // 3. 없으면 해시 키로 찾는다.
        string hashKey = StringTableHash.GetStringKey(lower);
        table.TryGetValue(hashKey, out text);
        return text;
    }

    private static SpellValueTable LookupSpellValues(KiwiBinData bin, Dictionary<string, SpellValueTable> cache, string scriptName)
    {
        // 1. 이미 계산했으면 그것을 쓴다.
        if (cache.TryGetValue(scriptName, out SpellValueTable cached))
        {
            return cached;
        }

        // 2. 스펠을 찾아 변수 사전을 만든다. 없으면 null을 기억한다.
        JObject spell = bin.FindSpellByScript(scriptName);
        SpellValueTable values = null;
        if (spell != null)
        {
            values = new SpellValueTable();
            List<JObject> spells = new List<JObject> { spell };
            SpellCalculationRenderer.Fill(values, spells);
        }

        cache[scriptName] = values;
        return values;
    }

    private static string GetLowerKey(JObject binAugment, string field)
    {
        // 모드 데이터의 키를 스트링 테이블 형식(소문자)으로 꺼낸다.
        string key = (string)binAugment[field];
        return key?.ToLowerInvariant();
    }

    private static void AddDistinct(List<string> target, List<string> source)
    {
        // 겹치지 않게 더한다.
        foreach (string item in source)
        {
            if (!target.Contains(item))
            {
                target.Add(item);
            }
        }
    }

    private static void LogResult(int total, int saved, List<string> missing, List<string> fallbacks, List<string> partials)
    {
        // 1. 저장 결과를 알린다.
        Debug.Log($"증강 설명 저장: {OutputPath}, {saved}/{total}개");

        // 2. 모드 데이터에 없는 증강, 요약으로 대신한 증강, 변수가 빠진 증강을 알린다.
        if (missing.Count > 0)
        {
            string names = string.Join(", ", missing);
            Debug.LogWarning($"모드 데이터에 없어 뺀 증강 {missing.Count}개: {names}");
        }

        if (fallbacks.Count > 0)
        {
            string names = string.Join(", ", fallbacks);
            Debug.LogWarning($"툴팁이 비어 요약을 쓴 증강 {fallbacks.Count}개: {names}");
        }

        if (partials.Count > 0)
        {
            string lines = string.Join("\n", partials);
            Debug.LogWarning($"채우지 못한 변수가 있는 증강 {partials.Count}개 (그 자리는 비웠습니다):\n{lines}");
        }
    }

    private List<AugmentData> FilterByAramList(List<AugmentData> augments, string modeListJson)
    {
        // 1. 모드별 증강 목록을 읽는다. 루트가 배열이라 감싸서 파싱한다.
        string wrapped = $"{{\"items\":{modeListJson}}}";
        AugmentModeListWrapper modes = JsonUtility.FromJson<AugmentModeListWrapper>(wrapped);
        if (modes == null || modes.items == null || modes.items.Count == 0)
        {
            Debug.LogError("모드별 증강 목록이 비어 있어 중단합니다.");
            return null;
        }

        // 2. 아수라장(KIWI) 모드의 증강 경로에서 맨 끝 이름만 뽑아 소문자로 모은다.
        HashSet<string> allowedIds = new HashSet<string>();
        foreach (AugmentModeList mode in modes.items)
        {
            if (mode.modeName != AramModeName)
            {
                continue;
            }

            foreach (string path in mode.augmentList)
            {
                string id = Path.GetFileName(path);
                string lowerId = id.ToLowerInvariant();
                allowedIds.Add(lowerId);
            }
        }

        if (allowedIds.Count == 0)
        {
            Debug.LogError($"{AramModeName} 모드의 증강 목록이 비어 있어 중단합니다.");
            return null;
        }

        // 3. 증강 목록에서 허용된 ID만 남긴다.
        List<AugmentData> result = new List<AugmentData>();
        HashSet<string> foundIds = new HashSet<string>();
        foreach (AugmentData augment in augments)
        {
            string lowerId = augment.augmentNameId.ToLowerInvariant();
            if (!allowedIds.Contains(lowerId))
            {
                continue;
            }

            result.Add(augment);
            foundIds.Add(lowerId);
        }

        // 4. 모드 목록에는 있는데 증강 목록에 없는 ID는 경고로 남긴다. (패치 불일치 확인용)
        allowedIds.ExceptWith(foundIds);
        if (allowedIds.Count > 0)
        {
            string missing = string.Join(", ", allowedIds);
            Debug.LogWarning($"모드 목록에만 있는 증강 {allowedIds.Count}개: {missing}");
        }

        Debug.Log($"아수라장 필터: 증강 {augments.Count}개 → {result.Count}개");
        return result;
    }

    private string GetProgressTitle()
    {
        // 현재 단계에 맞는 진행 표시 제목을 돌려준다.
        switch (_step)
        {
            case Step.AugmentList:
                return "증강 목록 받는 중";
            case Step.ModeList:
                return "모드별 증강 목록 받는 중";
            case Step.KiwiBin:
                return "아수라장 모드 데이터 받는 중";
            default:
                return "스트링 테이블 받는 중";
        }
    }

    private string GetModeListUrl()
    {
        // 패치 버전을 끼워 모드별 증강 목록 주소를 만든다.
        return $"{BaseUrl}/{_augmentPatch}/{ModeListPath}";
    }

    private string GetKiwiBinUrl()
    {
        // 패치 버전을 끼워 아수라장 모드 데이터 주소를 만든다.
        return $"{BaseUrl}/{_augmentPatch}/{KiwiBinPath}";
    }

    private string GetStringTableUrl()
    {
        // 패치 버전을 끼워 스트링 테이블 주소를 만든다.
        return $"{BaseUrl}/{_stringTablePatch}/{StringTablePath}";
    }

    private string GetAugmentListUrl()
    {
        // 패치 버전을 끼워 증강 목록 주소를 만든다.
        return $"{BaseUrl}/{_augmentPatch}/{AugmentListPath}";
    }

    private void DisposeRequest()
    {
        // 요청 객체를 정리한다.
        if (_request == null)
        {
            return;
        }

        _request.Dispose();
        _request = null;
    }

    private void Finish()
    {
        // 진행 표시, 업데이트 구독, 요청을 모두 정리하고 대기 상태로 돌아간다.
        EditorUtility.ClearProgressBar();
        EditorApplication.update -= OnUpdate;
        DisposeRequest();
        _step = Step.Idle;
    }
}
