using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// 증강 설명 JSON을 시트에서 고칠 수 있도록 CSV 파일(id, 이름, 등급, 설명)로 내보내는 에디터 메뉴
public static class AugmentCsvExportTool
{
    private const string InputPath = "Assets/07_Data/AugmentTooltips.json";
    private const string OutputFolder = "ExportedData";
    private const string OutputFileName = "AugmentTooltips.csv";
    private const string Header = "id,이름,등급,설명";


    [MenuItem("Tools/Augment/Export CSV")]
    private static void Export()
    {
        // 1. 증강 설명 JSON을 읽는다.
        TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(InputPath);
        if (asset == null)
        {
            Debug.LogError($"증강 설명 JSON을 찾지 못했습니다: {InputPath}");
            return;
        }

        // 2. 파싱한다.
        AugmentTooltipFile file = JsonUtility.FromJson<AugmentTooltipFile>(asset.text);
        if (file == null || file.entries == null || file.entries.Count == 0)
        {
            Debug.LogError("증강 설명 JSON이 비어 있습니다.");
            return;
        }

        // 3. 헤더와 증강별 한 줄을 만든다.
        StringBuilder builder = new StringBuilder();
        builder.Append(Header).Append("\r\n");
        foreach (AugmentTooltipEntry entry in file.entries)
        {
            string name = Escape(entry.nameKo);
            string rarity = Escape(entry.rarity);
            string text = Escape(entry.text);
            builder.Append(entry.id).Append(',').Append(name).Append(',').Append(rarity).Append(',').Append(text).Append("\r\n");
        }

        // 4. 폴더를 만들고 BOM 있는 UTF-8로 저장한다. (엑셀에서도 한글이 깨지지 않는다)
        Directory.CreateDirectory(OutputFolder);
        string path = Path.Combine(OutputFolder, OutputFileName);
        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));

        // 5. 결과를 알리고 폴더를 연다.
        string fullPath = Path.GetFullPath(path);
        Debug.Log($"증강 CSV 저장: {fullPath} ({file.entries.Count}개)");
        EditorUtility.RevealInFinder(fullPath);
    }

    private static string Escape(string value)
    {
        // 1. 비어 있으면 빈 칸으로 둔다.
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        // 2. 쉼표, 큰따옴표, 줄바꿈이 없으면 그대로 쓴다.
        bool needsQuote = value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0;
        if (!needsQuote)
        {
            return value;
        }

        // 3. 큰따옴표는 두 개로 바꾸고 전체를 큰따옴표로 감싼다.
        string escaped = value.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }
}
