using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// 증강 하나에 맞는 스트링 테이블 키를 찾는 클래스. 예외 표 → 접미사 → 줄기 → 접두사 순으로 탐색한다.
public class AugmentKeyMatcher
{
    private static readonly AugmentKeyPrefix[] PrefixOrder =
    {
        AugmentKeyPrefix.KiwiAramAugment,
        AugmentKeyPrefix.KiwiAugment,
        AugmentKeyPrefix.KiwiAram,
        AugmentKeyPrefix.Kiwi,
        AugmentKeyPrefix.CherryAugment,
        AugmentKeyPrefix.Cherry,
        AugmentKeyPrefix.Augment,
        AugmentKeyPrefix.None
    };

    private static readonly AugmentKeySuffix[] SuffixOrder =
    {
        AugmentKeySuffix.Tooltip,
        AugmentKeySuffix.Summary
    };

    private const string NameKeySuffix = "_name";
    private const string AramIdPrefix = "aram_";
    private const string SmallIconSuffix = "_small";

    private readonly Dictionary<string, string> _table;
    private readonly Dictionary<string, List<string>> _nameStems = new Dictionary<string, List<string>>();


    public AugmentKeyMatcher(Dictionary<string, string> table)
    {
        // 1. 스트링 테이블을 보관한다.
        _table = table;

        // 2. 접두사를 긴 것부터 떼기 위해 정렬해 둔다.
        List<string> strippable = PrefixOrder
            .Where(prefix => prefix != AugmentKeyPrefix.None)
            .Select(prefix => prefix.ToKeyString())
            .OrderByDescending(text => text.Length)
            .ToList();

        // 3. _name 키마다 "한글 이름 → 줄기" 목록을 만든다.
        foreach (KeyValuePair<string, string> pair in table)
        {
            if (!pair.Key.EndsWith(NameKeySuffix, StringComparison.Ordinal))
            {
                continue;
            }

            string stem = pair.Key.Substring(0, pair.Key.Length - NameKeySuffix.Length);
            foreach (string prefixText in strippable)
            {
                if (stem.StartsWith(prefixText, StringComparison.Ordinal))
                {
                    stem = stem.Substring(prefixText.Length);
                    break;
                }
            }

            if (!_nameStems.TryGetValue(pair.Value, out List<string> stems))
            {
                stems = new List<string>();
                _nameStems[pair.Value] = stems;
            }

            if (!stems.Contains(stem))
            {
                stems.Add(stem);
            }
        }
    }

    public bool TryMatch(AugmentData augment, out string key, out string text)
    {
        // 1. 예외 표에 있으면 그 키를 가장 먼저 쓴다.
        bool hasOverride = AugmentKeyOverrides.Table.TryGetValue(augment.augmentNameId, out string overrideKey);
        if (hasOverride)
        {
            if (_table.TryGetValue(overrideKey, out text))
            {
                key = overrideKey;
                return true;
            }

            Debug.LogError($"예외 표의 키가 스트링 테이블에 없습니다: {augment.augmentNameId} → {overrideKey}");
        }

        // 2. 접미사 → 줄기 → 접두사 순서로 키를 조립해 찾는다.
        List<string> stems = GetStems(augment);
        foreach (AugmentKeySuffix suffix in SuffixOrder)
        {
            string suffixText = suffix.ToKeyString();
            foreach (string stem in stems)
            {
                foreach (AugmentKeyPrefix prefix in PrefixOrder)
                {
                    string candidate = prefix.ToKeyString() + stem + suffixText;
                    if (_table.TryGetValue(candidate, out text))
                    {
                        key = candidate;
                        return true;
                    }
                }
            }
        }

        // 3. 끝까지 못 찾았다.
        key = null;
        text = null;
        return false;
    }

    private List<string> GetStems(AugmentData augment)
    {
        // 1. ID에서 aram_을 뗀 이름과 ID 전체를 소문자로 만든다.
        List<string> stems = new List<string>();
        string fullId = augment.augmentNameId.ToLowerInvariant();
        string shortId = fullId;
        if (fullId.StartsWith(AramIdPrefix, StringComparison.Ordinal))
        {
            shortId = fullId.Substring(AramIdPrefix.Length);
        }

        AddStem(stems, shortId);
        AddStem(stems, fullId);

        // 2. 아이콘 파일 이름에서 확장자와 _small을 뗀다.
        string iconFile = Path.GetFileNameWithoutExtension(augment.augmentSmallIconPath);
        string iconStem = iconFile.ToLowerInvariant();
        int smallIndex = iconStem.LastIndexOf(SmallIconSuffix, StringComparison.Ordinal);
        if (smallIndex >= 0)
        {
            iconStem = iconStem.Substring(0, smallIndex);
        }

        AddStem(stems, iconStem);

        // 3. 한글 이름이 같은 _name 키의 줄기를 더한다.
        if (_nameStems.TryGetValue(augment.nameTRA, out List<string> nameStems))
        {
            foreach (string nameStem in nameStems)
            {
                AddStem(stems, nameStem);
            }
        }

        return stems;
    }

    private void AddStem(List<string> stems, string stem)
    {
        // 비었거나 이미 있는 줄기는 넣지 않는다.
        if (string.IsNullOrEmpty(stem) || stems.Contains(stem))
        {
            return;
        }

        stems.Add(stem);
    }
}
