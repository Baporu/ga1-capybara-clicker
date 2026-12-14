using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

// 저장된 증강 설명 JSON을 읽어 데이터로 들고 있고, 아이콘 이미지를 받아주는 클래스 (UI는 모른다)
public class AramDataManager : MonoBehaviour
{
    private const string BaseUrl = "https://raw.communitydragon.org";
    private const string IconRoot = "game/assets/ux";
    private const string IconSubPath = "augments/icons";

    // 아이콘을 찾는 폴더 순서 (kiwi: 아수라장 증강, cherry: 투기장 증강). 앞쪽이 우선이다.
    private static readonly string[] IconFolders = { "kiwi", "cherry" };

    // 에디터 툴이 만든 증강 설명 JSON
    [SerializeField] private TextAsset _tooltipJson;

    // 아이콘을 받을 패치 버전. 비워 두면 JSON에 적힌 패치를 쓴다.
    [SerializeField] private string _patchVersion;

    private readonly List<AugmentTooltipEntry> _augments = new List<AugmentTooltipEntry>();
    private readonly Dictionary<string, Sprite> _iconCache = new Dictionary<string, Sprite>();
    private readonly List<Texture2D> _textures = new List<Texture2D>();
    private string _jsonPatch;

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

        // 3. kiwi → cherry 순서로 받아본다.
        foreach (string folder in IconFolders)
        {
            string url = GetIconUrl(folder, fileName);
            UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);

            // 4. 요청을 보낸다.
            yield return request.SendWebRequest();

            // 5. 실패하면 다음 폴더로 넘어간다.
            if (request.result != UnityWebRequest.Result.Success)
            {
                request.Dispose();
                continue;
            }

            // 6. 성공하면 텍스처를 스프라이트로 만들어 캐시에 넣고 돌려준다.
            Texture2D texture = DownloadHandlerTexture.GetContent(request);
            request.Dispose();
            Rect rect = new Rect(0, 0, texture.width, texture.height);
            Sprite sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f));
            _textures.Add(texture);
            _iconCache[fileName] = sprite;
            onLoaded(sprite);
            yield break;
        }

        // 7. 모든 폴더에서 실패했다.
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

    private string GetPatch()
    {
        // 인스펙터에 패치가 적혀 있으면 그것을, 비어 있으면 JSON의 패치를 쓴다.
        if (!string.IsNullOrEmpty(_patchVersion))
        {
            return _patchVersion;
        }

        return _jsonPatch;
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
        string patch = GetPatch();
        return $"{BaseUrl}/{patch}/{IconRoot}/{folder}/{IconSubPath}/{fileName}";
    }
}
