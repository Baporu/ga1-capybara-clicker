using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 종류별 Upgrade를 들고 조회와 레벨 올리기를 맡는 싱글톤 클래스. 재화 차감은 하지 않는다
public class UpgradeManager : SingletonBehaviour<UpgradeManager>
{
    private const string LoginSceneName = "LoginScene";

    [SerializeField] private UpgradeSpecTableSO _specTable;

    // 종류별 업그레이드
    private readonly Dictionary<UpgradeType, Upgrade> _upgrades = new Dictionary<UpgradeType, Upgrade>();

    // 레벨이 오른 뒤의 Upgrade를 담아 호출되는 이벤트
    public event Action<IReadOnlyUpgrade> OnUpgradeChanged;

    // 레벨을 저장하고 불러오는 저장소
    private IUpgradeRepository _repository;


    // 클릭 한 번당 대미지. 읽을 때마다 계산한다
    public double ClickPower
    {
        get
        {
            // 귤 간식, 온천 힐링, 황금 카피바라의 효과를 읽는다.
            double flat = _upgrades[UpgradeType.ClickFlat].Effect;
            double percent = _upgrades[UpgradeType.ClickPercent].Effect;
            double all = _upgrades[UpgradeType.AllPercent].Effect;

            // 공식대로 곱해서 돌려준다.
            return (1 + flat) * (1 + percent / 100) * (1 + all / 100);
        }
    }

    // 오리 자동 공격 한 번당 대미지. 읽을 때마다 계산한다
    public double AutoPower
    {
        get
        {
            // 오리 친구, 카피바라 모자, 황금 카피바라의 효과를 읽는다.
            double flat = _upgrades[UpgradeType.AutoFlat].Effect;
            double percent = _upgrades[UpgradeType.AutoPercent].Effect;
            double all = _upgrades[UpgradeType.AllPercent].Effect;

            // 공식대로 곱해서 돌려준다.
            return (1 + flat) * (1 + percent / 100) * (1 + all / 100);
        }
    }


    protected override void Awake()
    {
        // 싱글톤 중복 제거를 먼저 처리한다.
        base.Awake();

        // 로그인한 이메일이 없으면 경고를 남기고 LoginScene을 연다.
        AccountManager account = AccountManager.Instance;
        string email = account != null ? account.Email : null;
        if (string.IsNullOrEmpty(email))
        {
            Debug.LogWarning("로그인한 이메일이 없어 LoginScene을 엽니다.");
            SceneManager.LoadScene(LoginSceneName);
            return;
        }

        // 이메일을 넘겨 저장소를 만든다.
        _repository = new PlayerPrefsUpgradeRepository(email);

        // 테이블의 줄마다 저장된 레벨의 Upgrade를 만든다.
        CreateUpgrades();
    }

    public IReadOnlyUpgrade Get(UpgradeType type)
    {
        // 해당 종류의 Upgrade를 돌려준다.
        return _upgrades[type];
    }

    public bool TryLevelUp(UpgradeType type)
    {
        // 해당 종류의 레벨을 올린다. 최대 레벨이면 실패한다.
        Upgrade upgrade = _upgrades[type];
        if (!upgrade.TryLevelUp())
        {
            return false;
        }

        // 레벨이 오른 종류의 레벨만 저장한다.
        _repository.SaveLevel(type, upgrade.Level);

        // 레벨이 오른 Upgrade를 구독자에게 알린다.
        OnUpgradeChanged?.Invoke(upgrade);
        return true;
    }

    // 테이블의 줄마다 저장된 레벨로 Upgrade를 만들고, 다섯 종류가 한 번씩 있는지 확인한다.
    private void CreateUpgrades()
    {
        // 1단계: 테이블이 연결됐는지 확인한다.
        if (_specTable == null)
        {
            throw new InvalidOperationException("UpgradeManager에 UpgradeSpecTableSO가 연결되지 않았습니다.");
        }

        // 2단계: 줄마다 저장된 레벨의 Upgrade를 만들고 겹친 종류를 모은다.
        List<UpgradeType> duplicated = new List<UpgradeType>();
        IReadOnlyList<UpgradeSpec> specs = _specTable.Specs;
        for (int i = 0; i < specs.Count; i++)
        {
            // 저장된 레벨을 불러오되, 최대 레벨을 넘지 않게 맞춘다.
            UpgradeSpec spec = specs[i];
            int savedLevel = _repository.LoadLevel(spec.Type);
            int level = Mathf.Min(savedLevel, spec.MaxLevel);
            Upgrade upgrade = new Upgrade(spec, level);
            if (!_upgrades.TryAdd(upgrade.Type, upgrade))
            {
                duplicated.Add(upgrade.Type);
            }
        }

        // 3단계: 빠진 종류를 모은다.
        List<UpgradeType> missing = new List<UpgradeType>();
        Array types = Enum.GetValues(typeof(UpgradeType));
        foreach (UpgradeType type in types)
        {
            if (!_upgrades.ContainsKey(type))
            {
                missing.Add(type);
            }
        }

        // 4단계: 빠졌거나 겹친 종류가 있으면 무엇인지 적어 예외를 던진다.
        if (missing.Count > 0 || duplicated.Count > 0)
        {
            string missingText = string.Join(", ", missing);
            string duplicatedText = string.Join(", ", duplicated);
            throw new InvalidOperationException($"UpgradeSpecTable에는 종류가 한 번씩만 있어야 합니다. 빠진 종류: [{missingText}], 겹친 종류: [{duplicatedText}]");
        }
    }
}
