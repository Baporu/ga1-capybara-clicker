using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

// 저장된 증강 설명 JSON을 읽어 데이터로 들고 있고, 아이콘 이미지를 받아주는 클래스 (UI는 모른다)
public class AramDataManager : MonoBehaviour
{
    private const string BaseUrl = "https://raw.communitydragon.org";
    private const string VersionUrl = "latest/content-metadata.json";
    private const string IconRoot = "game/assets/ux";
    private const string IconSubPath = "augments/icons";

    // 아이콘을 찾는 폴더 순서 (kiwi: 아수라장 증강, cherry: 투기장 증강). 앞쪽이 우선이다.
    private static readonly string[] IconFolders = { "kiwi", "cherry" };

    // 에디터 툴이 만든 증강 설명 JSON
    [SerializeField] private TextAsset _tooltipJson;

    // 구글 시트 CSV 공개 링크. 비어 있으면 JSON 설명만 쓴다. 시트에 값이 있는 id는 그 설명으로 바꾼다.
    [SerializeField] private string _sheetCsvUrl;

    private readonly List<AugmentTooltipEntry> _augments = new List<AugmentTooltipEntry>();
    private readonly Dictionary<string, Sprite> _iconCache = new Dictionary<string, Sprite>();
    private readonly List<Texture2D> _textures = new List<Texture2D>();
    private string _jsonPatch;
    private string _patch;
    private bool _isPatchLoading;

    // content-metadata.json 한 줄 구조 (예: 16.24.8469498+branch.releases-16-24.content.release)
    [Serializable]
    private class ContentMetadata
    {
        public string version;
    }

    public IReadOnlyList<AugmentTooltipEntry> Augments
    {
        get { return _augments; }
    }

    // 증강 데이터를 읽었을 때 발생한다.
    public event Action OnAugmentsLoaded;


    private void Awake()
    {
        // 데이터는 다른 스크립트의 Start보다 먼저 준비되도록 Awake에서 읽는다.
        LoadAugments();
    }

    private void Start()
    {
        // JSON 목록이 먼저 뜬 뒤, 시트의 설명을 받아 덮어쓴다.
        StartCoroutine(LoadSheet());
    }

    private void OnDestroy()
    {
        // 만든 스프라이트와 텍스처를 정리한다.
        foreach (Sprite sprite in _iconCache.Values)
        {
            Destroy(sprite);
        }

        foreach (Texture2D texture in _textures)
        {
            Destroy(texture);
        }

        _iconCache.Clear();
        _textures.Clear();
    }

    public IEnumerator LoadIcon(AugmentTooltipEntry entry, Action<Sprite> onLoaded)
    {
        // 1. 경로에서 파일 이름만 뽑아 소문자로 바꾼다.
        string fileName = GetIconFileName(entry.augmentLargeIconPath);

        // 2. 이미 받은 아이콘이면 바로 돌려준다.
        if (_iconCache.TryGetValue(fileName, out Sprite cached))
        {
            onLoaded(cached);
            yield break;
        }

        // 3. 패치 버전을 아직 모르면 먼저 받아온다.
        IEnumerator patchRoutine = EnsurePatch();
        yield return patchRoutine;

        // 4. kiwi → cherry 순서로 받아본다.
        foreach (string folder in IconFolders)
        {
            string url = GetIconUrl(folder, fileName);
            UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);

            // 5. 요청을 보낸다.
            yield return request.SendWebRequest();

            // 6. 실패하면 다음 폴더로 넘어간다.
            if (request.result != UnityWebRequest.Result.Success)
            {
                request.Dispose();
                continue;
            }

            // 7. 성공하면 텍스처를 스프라이트로 만들어 캐시에 넣고 돌려준다.
            Texture2D texture = DownloadHandlerTexture.GetContent(request);
            request.Dispose();
            Rect rect = new Rect(0, 0, texture.width, texture.height);
            Sprite sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f));
            _textures.Add(texture);
            _iconCache[fileName] = sprite;
            onLoaded(sprite);
            yield break;
        }

        // 8. 모든 폴더에서 실패했다.
        Debug.LogError($"아이콘을 어느 폴더에서도 받지 못 했습니다: {entry.augmentNameId}({fileName})");
    }

    private void LoadAugments()
    {
        // 1. JSON 에셋이 연결되어 있는지 확인한다.
        if (_tooltipJson == null)
        {
            Debug.LogError("증강 설명 JSON이 연결되지 않았습니다.");
            return;
        }

        // 2. JSON을 읽는다.
        AugmentTooltipFile file = JsonUtility.FromJson<AugmentTooltipFile>(_tooltipJson.text);
        if (file == null || file.entries == null || file.entries.Count == 0)
        {
            Debug.LogError("증강 설명 JSON이 비어 있습니다.");
            return;
        }

        // 3. 데이터를 보관하고 읽었다고 알린다.
        _jsonPatch = file.patch;
        _augments.Clear();
        _augments.AddRange(file.entries);
        Debug.Log($"증강 {_augments.Count}개 로드 (패치 {_jsonPatch})");
        OnAugmentsLoaded?.Invoke();
    }

    private IEnumerator LoadSheet()
    {
        // 1. 시트 주소가 없거나 읽은 증강이 없으면 JSON 설명을 그대로 쓴다.
        if (string.IsNullOrEmpty(_sheetCsvUrl) || _augments.Count == 0)
        {
            yield break;
        }

        // 2. 시트 CSV를 요청한다.
        UnityWebRequest request = UnityWebRequest.Get(_sheetCsvUrl);
        yield return request.SendWebRequest();

        // 3. 실패하면 JSON 설명을 유지한다.
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning($"증강 시트를 받지 못해 JSON 설명을 씁니다: {request.error}");
            request.Dispose();
            yield break;
        }

        string body = request.downloadHandler.text;
        request.Dispose();

        // 4. id → 설명 사전으로 바꾼다.
        Dictionary<int, string> sheetTexts = AugmentSheetParser.Parse(body);

        // 5. 시트에 값이 있는 증강만 설명을 덮어쓴다. (목록을 다시 만들지 않으려고 이벤트는 쏘지 않는다)
        int applied = 0;
        foreach (AugmentTooltipEntry entry in _augments)
        {
            if (sheetTexts.TryGetValue(entry.id, out string text))
            {
                entry.text = text;
                applied++;
            }
        }

        // 6. 적용 결과를 알린다. 0건이면 공개 설정이나 주소를 의심한다.
        if (applied == 0)
        {
            Debug.LogWarning("시트에서 적용된 설명이 0건입니다. 시트 공개 설정과 CSV 주소를 확인하세요.");
            yield break;
        }

        Debug.Log($"증강 시트 설명 {applied}/{_augments.Count}개 적용");
    }

    private IEnumerator EnsurePatch()
    {
        // 1. 이미 알고 있으면 끝낸다.
        if (!string.IsNullOrEmpty(_patch))
        {
            yield break;
        }

        // 2. 다른 곳에서 받는 중이면 끝날 때까지 기다린다.
        if (_isPatchLoading)
        {
            while (_isPatchLoading)
            {
                yield return null;
            }

            yield break;
        }

        // 3. 최신 콘텐츠 정보를 요청한다.
        _isPatchLoading = true;
        string url = $"{BaseUrl}/{VersionUrl}";
        UnityWebRequest request = UnityWebRequest.Get(url);
        yield return request.SendWebRequest();

        // 4. 받은 버전 문자열에서 패치 버전(예: 16.24)만 뽑는다. 실패하면 JSON에 적힌 패치를 쓴다.
        string patch = null;
        if (request.result == UnityWebRequest.Result.Success)
        {
            string body = request.downloadHandler.text;
            ContentMetadata metadata = JsonUtility.FromJson<ContentMetadata>(body);
            string version = metadata != null ? metadata.version : null;
            ParsePatch(version, out patch);
        }

        request.Dispose();

        if (string.IsNullOrEmpty(patch))
        {
            Debug.LogWarning($"패치 버전을 받지 못해 JSON의 패치({_jsonPatch})를 씁니다.");
            patch = _jsonPatch;
        }

        // 5. 보관하고 받는 중 표시를 푼다.
        _patch = patch;
        _isPatchLoading = false;
    }

    // "16.24.8469498+branch.releases-16-24.content.release" → "16.24" (releases 뒤 숫자 두 개)
    private static bool ParsePatch(string version, out string patch)
    {
        // 1. 버전 문자열이 비었으면 실패다.
        patch = null;
        if (string.IsNullOrEmpty(version))
        {
            return false;
        }

        // 2. releases-숫자-숫자 부분을 찾는다.
        Match match = Regex.Match(version, @"releases-(\d+)-(\d+)");
        if (!match.Success)
        {
            return false;
        }

        // 3. 두 숫자를 점으로 이어 붙인다.
        patch = $"{match.Groups[1].Value}.{match.Groups[2].Value}";
        return true;
    }

    private string GetIconFileName(string iconPath)
    {
        // JSON 경로의 마지막 파일 이름을 소문자로 바꾼다. (예: ADAPt_large.png → adapt_large.png)
        string fileName = Path.GetFileName(iconPath);
        return fileName.ToLowerInvariant();
    }

    private string GetIconUrl(string folder, string fileName)
    {
        // 패치 버전과 폴더(kiwi/cherry)를 끼워 이미지 주소를 만든다.
        return $"{BaseUrl}/{_patch}/{IconRoot}/{folder}/{IconSubPath}/{fileName}";
    }
}
