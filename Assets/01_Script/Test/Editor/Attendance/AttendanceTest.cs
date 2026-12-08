using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;

// 출석(Attendance) 엔티티가 보상 표를 검증하고 칸별 보상을 돌려주는지 확인하는 테스트.
public class AttendanceTest
{
    // 잘못된 값을 넣어 볼 칸(3일차)의 목록 위치
    private const int BrokenIndex = 2;

    // 기본 보상 표의 재화 종류 (1일차부터 7일차까지)
    private static readonly CurrencyType[] DefaultTypes =
    {
        CurrencyType.Gem,
        CurrencyType.Gold,
        CurrencyType.Gold,
        CurrencyType.Gem,
        CurrencyType.Gold,
        CurrencyType.Gem,
        CurrencyType.Gem,
    };

    // 기본 보상 표의 수량 (1일차부터 7일차까지)
    private static readonly double[] DefaultAmounts = { 10, 500, 1000, 40, 2000, 60, 100 };


    // 기획 값 필드가 비공개라서 JSON으로 채운 AttendanceReward를 만든다.
    private static AttendanceReward CreateReward(CurrencyType type, double amount)
    {
        // 1단계: 재화 종류는 숫자로, 수량은 문화권에 흔들리지 않는 글자로 바꾼다.
        int typeValue = (int)type;
        string amountText = amount.ToString("R", CultureInfo.InvariantCulture);

        // 2단계: JSON 글자를 만든다.
        string json = string.Format(
            CultureInfo.InvariantCulture,
            "{{\"_type\":{0},\"_amount\":{1}}}",
            typeValue,
            amountText);

        // 3단계: JSON에서 기획 값을 만들어 돌려준다.
        return JsonUtility.FromJson<AttendanceReward>(json);
    }

    // 기본 보상 표의 줄을 count개 만든다. 7을 넘으면 1일차부터 다시 채운다.
    private static List<AttendanceReward> CreateRewards(int count)
    {
        List<AttendanceReward> rewards = new List<AttendanceReward>();
        for (int i = 0; i < count; i++)
        {
            // 일차 순서대로 기본 값의 줄을 더한다.
            int index = i % DefaultTypes.Length;
            AttendanceReward reward = CreateReward(DefaultTypes[index], DefaultAmounts[index]);
            rewards.Add(reward);
        }

        return rewards;
    }

    // 기본 보상 표 7줄을 만든다.
    private static List<AttendanceReward> CreateDefaultRewards()
    {
        return CreateRewards(Attendance.DayCount);
    }

    // 기본 보상 표에서 3일차 줄만 바꾼 표를 만든다.
    private static List<AttendanceReward> CreateRewardsWithDay3(CurrencyType type, double amount)
    {
        // 1단계: 기본 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();

        // 2단계: 3일차 줄을 바꾼다.
        AttendanceReward broken = CreateReward(type, amount);
        rewards[BrokenIndex] = broken;
        return rewards;
    }

    // 기본 보상 표로 받은 칸 수 0, 마지막 수령일 없음의 출석을 새로 만든다.
    private static Attendance CreateNewAttendance()
    {
        // 1단계: 기본 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();

        // 2단계: 보상 표로 출석을 만들어 돌려준다.
        return new Attendance(rewards);
    }

    // 새로 만든 출석에 claimDates를 앞 날짜부터 차례로 TryClaim해 출발 상태를 만든다.
    private static Attendance CreateClaimedAttendance(params DateTime[] claimDates)
    {
        // 1단계: 새로 만든 출석에서 시작한다.
        Attendance attendance = CreateNewAttendance();

        // 2단계: 날짜마다 한 번씩 수령한다.
        foreach (DateTime claimDate in claimDates)
        {
            attendance.TryClaim(claimDate, out Currency _);
        }

        return attendance;
    }

    // 기본 보상 표와 저장된 상태(받은 칸 수, 마지막 수령일, 날짜 손상 여부)로 출석을 만든다.
    private static Attendance CreateStoredAttendance(int claimedCount, DateTime? lastClaimDate, bool isLastClaimDateCorrupted)
    {
        // 1단계: 기본 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();

        // 2단계: 새 생성자 오버로드로 저장된 상태의 출석을 만들어 돌려준다.
        return new Attendance(rewards, claimedCount, lastClaimDate, isLastClaimDateCorrupted);
    }

    // ---------- 정상 ----------

    [Test]
    public void 기본_보상_표_7줄이면_예외_없이_만들어진다()
    {
        // 준비: 기본 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();

        // 실행과 확인: 만들 때 예외가 나지 않아야 한다.
        Assert.DoesNotThrow(() => new Attendance(rewards));
    }

    [Test]
    public void ClaimedCount_기본_보상_표로_새로_만들면_0이다()
    {
        // 준비: 기본 보상 표로 출석을 새로 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();
        Attendance attendance = new Attendance(rewards);

        // 실행: 받은 칸 수를 읽는다.
        int claimedCount = attendance.ClaimedCount;

        // 확인: 0이어야 한다.
        Assert.That(claimedCount, Is.EqualTo(0));
    }

    [Test]
    public void 기본_보상_표에서_2일차를_조회하면_골드_500이다()
    {
        // 준비: 기본 보상 표로 출석을 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();
        Attendance attendance = new Attendance(rewards);

        // 실행: 2일차 보상을 조회한다.
        Currency reward = attendance.GetReward(2);

        // 확인: 골드 500이어야 한다.
        Currency expected = new Currency(CurrencyType.Gold, 500);
        Assert.That(reward, Is.EqualTo(expected));
    }

    [Test]
    public void 기본_보상_표에서_1일차부터_7일차까지_차례로_조회하면_표의_같은_순서_줄과_종류와_수량이_같다()
    {
        // 준비: 기본 보상 표로 출석을 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();
        Attendance attendance = new Attendance(rewards);

        for (int day = 1; day <= Attendance.DayCount; day++)
        {
            // 실행: day일차 보상을 조회한다.
            Currency reward = attendance.GetReward(day);

            // 확인: 표의 같은 순서 줄과 종류와 수량이 같아야 한다.
            int index = day - 1;
            Assert.That(reward.Type, Is.EqualTo(DefaultTypes[index]), $"{day}일차 종류");
            Assert.That(reward.Amount, Is.EqualTo(DefaultAmounts[index]), $"{day}일차 수량");
        }
    }

    // ---------- 경계 ----------

    [Test]
    public void 기본_보상_표에서_1일차를_조회하면_젬_10이다()
    {
        // 준비: 기본 보상 표로 출석을 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();
        Attendance attendance = new Attendance(rewards);

        // 실행: 1일차 보상을 조회한다.
        Currency reward = attendance.GetReward(1);

        // 확인: 젬 10이어야 한다.
        Currency expected = new Currency(CurrencyType.Gem, 10);
        Assert.That(reward, Is.EqualTo(expected));
    }

    [Test]
    public void 기본_보상_표에서_7일차를_조회하면_젬_100이다()
    {
        // 준비: 기본 보상 표로 출석을 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();
        Attendance attendance = new Attendance(rewards);

        // 실행: 7일차 보상을 조회한다.
        Currency reward = attendance.GetReward(7);

        // 확인: 젬 100이어야 한다.
        Currency expected = new Currency(CurrencyType.Gem, 100);
        Assert.That(reward, Is.EqualTo(expected));
    }

    [Test]
    public void day가_0이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 기본 보상 표로 출석을 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();
        Attendance attendance = new Attendance(rewards);

        // 실행과 확인: 0일차를 조회하면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => attendance.GetReward(0));
    }

    [Test]
    public void day가_8이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 기본 보상 표로 출석을 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();
        Attendance attendance = new Attendance(rewards);

        // 실행과 확인: 8일차를 조회하면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => attendance.GetReward(8));
    }

    [Test]
    public void 줄_수가_6이면_ArgumentException을_던진다()
    {
        // 준비: 6줄짜리 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateRewards(6);

        // 실행과 확인: 만들 때 예외가 나야 한다.
        Assert.Throws<ArgumentException>(() => new Attendance(rewards));
    }

    [Test]
    public void 줄_수가_8이면_ArgumentException을_던진다()
    {
        // 준비: 8줄짜리 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateRewards(8);

        // 실행과 확인: 만들 때 예외가 나야 한다.
        Assert.Throws<ArgumentException>(() => new Attendance(rewards));
    }

    [Test]
    public void 생성자_3일차_수량이_0이면_메시지에_3일차가_적힌_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 3일차 수량이 0인 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateRewardsWithDay3(CurrencyType.Gold, 0);

        // 실행: 만들 때 난 예외를 받는다.
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(rewards));

        // 확인: 메시지에 3일차가 적혀 있어야 한다.
        Assert.That(exception.Message, Does.Contain("3일차"));
    }

    [Test]
    public void 생성자_3일차_수량이_1이면_예외_없이_만들어진다()
    {
        // 준비: 3일차 수량이 1인 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateRewardsWithDay3(CurrencyType.Gold, 1);

        // 실행과 확인: 만들 때 예외가 나지 않아야 한다.
        Assert.DoesNotThrow(() => new Attendance(rewards));
    }

    [Test]
    public void 배열로_만든_보상_표에서_day가_0이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: List가 아닌 배열로 기본 보상 표를 만들어 출석을 만든다.
        List<AttendanceReward> list = CreateDefaultRewards();
        AttendanceReward[] rewards = list.ToArray();
        Attendance attendance = new Attendance(rewards);

        // 실행과 확인: 0일차를 조회하면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => attendance.GetReward(0));
    }

    [Test]
    public void 배열로_만든_보상_표에서_day가_8이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: List가 아닌 배열로 기본 보상 표를 만들어 출석을 만든다.
        List<AttendanceReward> list = CreateDefaultRewards();
        AttendanceReward[] rewards = list.ToArray();
        Attendance attendance = new Attendance(rewards);

        // 실행과 확인: 8일차를 조회하면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => attendance.GetReward(8));
    }

    // ---------- 예외 ----------

    [Test]
    public void rewards가_null이면_ArgumentNullException을_던진다()
    {
        // 실행과 확인: null로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentNullException>(() => new Attendance(null));
    }

    [Test]
    public void 생성자_3일차_수량이_마이너스_1이면_메시지에_3일차가_적힌_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 3일차 수량이 -1인 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateRewardsWithDay3(CurrencyType.Gold, -1);

        // 실행: 만들 때 난 예외를 받는다.
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(rewards));

        // 확인: 메시지에 3일차가 적혀 있어야 한다.
        Assert.That(exception.Message, Does.Contain("3일차"));
    }

    [Test]
    public void 생성자_3일차_수량이_NaN이면_메시지에_3일차가_적힌_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 3일차 수량이 NaN인 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateRewardsWithDay3(CurrencyType.Gold, double.NaN);

        // 실행: 만들 때 난 예외를 받는다.
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(rewards));

        // 확인: 메시지에 3일차가 적혀 있어야 한다.
        Assert.That(exception.Message, Does.Contain("3일차"));
    }

    [Test]
    public void 생성자_3일차_수량이_양의_무한대면_메시지에_3일차가_적힌_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 3일차 수량이 양의 무한대인 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateRewardsWithDay3(CurrencyType.Gold, double.PositiveInfinity);

        // 실행: 만들 때 난 예외를 받는다.
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(rewards));

        // 확인: 메시지에 3일차가 적혀 있어야 한다.
        Assert.That(exception.Message, Does.Contain("3일차"));
    }

    [Test]
    public void 생성자_3일차_수량이_음의_무한대면_메시지에_3일차가_적힌_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 3일차 수량이 음의 무한대인 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateRewardsWithDay3(CurrencyType.Gold, double.NegativeInfinity);

        // 실행: 만들 때 난 예외를 받는다.
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(rewards));

        // 확인: 메시지에 3일차가 적혀 있어야 한다.
        Assert.That(exception.Message, Does.Contain("3일차"));
    }

    [Test]
    public void 생성자_3일차_줄이_null이면_메시지에_3일차가_적힌_ArgumentException을_던진다()
    {
        // 준비: 3일차 줄이 null인 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();
        rewards[BrokenIndex] = null;

        // 실행: 만들 때 난 예외를 받는다.
        ArgumentException exception = Assert.Throws<ArgumentException>(() => new Attendance(rewards));

        // 확인: 메시지에 3일차가 적혀 있어야 한다.
        Assert.That(exception.Message, Does.Contain("3일차"));
    }

    [Test]
    public void 생성자_3일차_재화_종류가_CurrencyType_Count면_메시지에_3일차가_적힌_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 3일차 재화 종류가 Count인 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateRewardsWithDay3(CurrencyType.Count, 500);

        // 실행: 만들 때 난 예외를 받는다.
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(rewards));

        // 확인: 메시지에 3일차가 적혀 있어야 한다.
        Assert.That(exception.Message, Does.Contain("3일차"));
    }

    [Test]
    public void 생성자_3일차_재화_종류가_정의되지_않은_값_99이면_메시지에_3일차가_적힌_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 3일차 재화 종류가 정의되지 않은 값(99)인 보상 표를 만든다.
        CurrencyType undefinedType = (CurrencyType)99;
        List<AttendanceReward> rewards = CreateRewardsWithDay3(undefinedType, 500);

        // 실행: 만들 때 난 예외를 받는다.
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(rewards));

        // 확인: 메시지에 3일차가 적혀 있어야 한다.
        Assert.That(exception.Message, Does.Contain("3일차"));
    }

    // ---------- 이슈 2 정상 ----------

    [Test]
    public void 새로_만든_출석이면_null이다()
    {
        // 준비: 새로 만든 출석을 준비한다.
        Attendance attendance = CreateNewAttendance();

        // 실행: 마지막 수령일을 읽는다.
        DateTime? lastClaimDate = attendance.LastClaimDate;

        // 확인: null이어야 한다.
        Assert.That(lastClaimDate, Is.Null);
    }

    [Test]
    public void 새로_만든_출석에_2026_12_08로_물으면_true다()
    {
        // 준비: 새로 만든 출석과 12월 8일을 준비한다.
        Attendance attendance = CreateNewAttendance();
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: true여야 한다.
        Assert.That(canClaim, Is.True);
    }

    [Test]
    public void 새로_만든_출석에_2026_12_08로_하면_true를_돌려준다()
    {
        // 준비: 새로 만든 출석과 12월 8일을 준비한다.
        Attendance attendance = CreateNewAttendance();
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 수령한다.
        bool claimed = attendance.TryClaim(today, out Currency _);

        // 확인: true여야 한다.
        Assert.That(claimed, Is.True);
    }

    [Test]
    public void 새로_만든_출석에_2026_12_08로_하면_보상은_젬_10이다()
    {
        // 준비: 새로 만든 출석과 12월 8일을 준비한다.
        Attendance attendance = CreateNewAttendance();
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency reward);

        // 확인: 보상은 젬 10이어야 한다.
        Currency expected = new Currency(CurrencyType.Gem, 10);
        Assert.That(reward, Is.EqualTo(expected));
    }

    [Test]
    public void 새로_만든_출석에_2026_12_08로_하면_ClaimedCount는_1이다()
    {
        // 준비: 새로 만든 출석과 12월 8일을 준비한다.
        Attendance attendance = CreateNewAttendance();
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 받은 칸 수는 1이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void 새로_만든_출석에_2026_12_08로_하면_LastClaimDate는_2026_12_08이다()
    {
        // 준비: 새로 만든 출석과 12월 8일을 준비한다.
        Attendance attendance = CreateNewAttendance();
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 마지막 수령일은 12월 8일이어야 한다.
        DateTime expected = new DateTime(2026, 12, 8);
        Assert.That(attendance.LastClaimDate, Is.EqualTo(expected));
    }

    [Test]
    public void TryClaim_2026_12_08에_받은_뒤_2026_12_09로_하면_보상은_골드_500이다()
    {
        // 준비: 12월 8일에 받은 출석과 12월 9일을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency reward);

        // 확인: 보상은 골드 500이어야 한다.
        Currency expected = new Currency(CurrencyType.Gold, 500);
        Assert.That(reward, Is.EqualTo(expected));
    }

    [Test]
    public void TryClaim_2026_12_08에_받은_뒤_2026_12_09로_하면_ClaimedCount는_2다()
    {
        // 준비: 12월 8일에 받은 출석과 12월 9일을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 받은 칸 수는 2여야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(2));
    }

    [Test]
    public void TryClaim_2026_12_07과_2026_12_08에_받은_뒤_사흘을_건너_2026_12_12로_하면_보상은_골드_1000이다()
    {
        // 준비: 12월 7일과 8일에 받은 출석과 12월 12일을 준비한다.
        DateTime firstDate = new DateTime(2026, 12, 7);
        DateTime secondDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(firstDate, secondDate);
        DateTime today = new DateTime(2026, 12, 12);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency reward);

        // 확인: 보상은 골드 1,000이어야 한다.
        Currency expected = new Currency(CurrencyType.Gold, 1000);
        Assert.That(reward, Is.EqualTo(expected));
    }

    [Test]
    public void TryClaim_2026_12_07과_2026_12_08에_받은_뒤_사흘을_건너_2026_12_12로_하면_ClaimedCount는_3이다()
    {
        // 준비: 12월 7일과 8일에 받은 출석과 12월 12일을 준비한다.
        DateTime firstDate = new DateTime(2026, 12, 7);
        DateTime secondDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(firstDate, secondDate);
        DateTime today = new DateTime(2026, 12, 12);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 받은 칸 수는 3이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(3));
    }

    [Test]
    public void IsDayClaimed_2026_12_06부터_08까지_받아_받은_칸_수가_3일_때_2026_12_08로_1일차부터_3일차까지_물으면_모두_true다()
    {
        // 준비: 12월 6일부터 8일까지 받은 출석과 12월 8일을 준비한다.
        DateTime firstDate = new DateTime(2026, 12, 6);
        DateTime secondDate = new DateTime(2026, 12, 7);
        DateTime thirdDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(firstDate, secondDate, thirdDate);
        DateTime today = new DateTime(2026, 12, 8);

        for (int day = 1; day <= 3; day++)
        {
            // 실행: day일차가 받은 칸인지 묻는다.
            bool isClaimed = attendance.IsDayClaimed(day, today);

            // 확인: true여야 한다.
            Assert.That(isClaimed, Is.True, $"{day}일차");
        }
    }

    [Test]
    public void IsDayClaimed_2026_12_06부터_08까지_받아_받은_칸_수가_3일_때_2026_12_08로_4일차부터_7일차까지_물으면_모두_false다()
    {
        // 준비: 12월 6일부터 8일까지 받은 출석과 12월 8일을 준비한다.
        DateTime firstDate = new DateTime(2026, 12, 6);
        DateTime secondDate = new DateTime(2026, 12, 7);
        DateTime thirdDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(firstDate, secondDate, thirdDate);
        DateTime today = new DateTime(2026, 12, 8);

        for (int day = 4; day <= Attendance.DayCount; day++)
        {
            // 실행: day일차가 받은 칸인지 묻는다.
            bool isClaimed = attendance.IsDayClaimed(day, today);

            // 확인: false여야 한다.
            Assert.That(isClaimed, Is.False, $"{day}일차");
        }
    }

    [Test]
    public void GetHighlightedDay_2026_12_06부터_08까지_받아_받은_칸_수가_3일_때_수령할_수_있는_2026_12_09로_물으면_4다()
    {
        // 준비: 12월 6일부터 8일까지 받은 출석과 12월 9일을 준비한다.
        DateTime firstDate = new DateTime(2026, 12, 6);
        DateTime secondDate = new DateTime(2026, 12, 7);
        DateTime thirdDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(firstDate, secondDate, thirdDate);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 강조할 칸을 묻는다.
        int? highlightedDay = attendance.GetHighlightedDay(today);

        // 확인: 4일차여야 한다.
        Assert.That(highlightedDay, Is.EqualTo(4));
    }

    [Test]
    public void GetHighlightedDay_2026_12_06부터_08까지_받아_받은_칸_수가_3일_때_오늘_이미_받은_2026_12_08로_물으면_4다()
    {
        // 준비: 12월 6일부터 8일까지 받은 출석과 12월 8일을 준비한다.
        DateTime firstDate = new DateTime(2026, 12, 6);
        DateTime secondDate = new DateTime(2026, 12, 7);
        DateTime thirdDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(firstDate, secondDate, thirdDate);
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 강조할 칸을 묻는다.
        int? highlightedDay = attendance.GetHighlightedDay(today);

        // 확인: 4일차여야 한다.
        Assert.That(highlightedDay, Is.EqualTo(4));
    }

    [Test]
    public void SystemTimeProvider_Today는_시각_부분_TimeOfDay이_0이다()
    {
        // 준비: 기기 시계를 쓰는 날짜 제공자를 만든다.
        SystemTimeProvider timeProvider = new SystemTimeProvider();

        // 실행: 오늘 날짜를 읽는다.
        DateTime today = timeProvider.Today;

        // 확인: 시각 부분이 0이어야 한다.
        Assert.That(today.TimeOfDay, Is.EqualTo(TimeSpan.Zero));
    }

    // ---------- 이슈 2 경계 ----------

    [Test]
    public void CanClaim_2026_12_08에_받은_뒤_바로_다음_날_2026_12_09로_물으면_true다()
    {
        // 준비: 12월 8일에 받은 출석과 12월 9일을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: true여야 한다.
        Assert.That(canClaim, Is.True);
    }

    [Test]
    public void CanClaim_2026_12_08에_받은_뒤_같은_날_2026_12_08로_물으면_false다()
    {
        // 준비: 12월 8일에 받은 출석과 같은 날을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: false여야 한다.
        Assert.That(canClaim, Is.False);
    }

    [Test]
    public void TryClaim_2026_12_08에_받은_뒤_같은_날_2026_12_08로_하면_false를_돌려준다()
    {
        // 준비: 12월 8일에 받은 출석과 같은 날을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 다시 수령한다.
        bool claimed = attendance.TryClaim(today, out Currency _);

        // 확인: false여야 한다.
        Assert.That(claimed, Is.False);
    }

    [Test]
    public void TryClaim_2026_12_08에_받은_뒤_같은_날_2026_12_08로_실패하면_ClaimedCount는_1_그대로다()
    {
        // 준비: 12월 8일에 받은 출석과 같은 날을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 다시 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 받은 칸 수는 1 그대로여야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void TryClaim_2026_12_08에_받은_뒤_같은_날_2026_12_08로_실패하면_LastClaimDate는_2026_12_08_그대로다()
    {
        // 준비: 12월 8일에 받은 출석과 같은 날을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 다시 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 마지막 수령일은 12월 8일 그대로여야 한다.
        DateTime expected = new DateTime(2026, 12, 8);
        Assert.That(attendance.LastClaimDate, Is.EqualTo(expected));
    }

    [Test]
    public void TryClaim_2026_12_08에_받은_뒤_같은_날_2026_12_08로_실패하면_보상은_default_Currency다()
    {
        // 준비: 12월 8일에 받은 출석과 같은 날을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 다시 수령한다.
        attendance.TryClaim(today, out Currency reward);

        // 확인: 보상은 default(Currency)여야 한다.
        Currency expected = default;
        Assert.That(reward, Is.EqualTo(expected));
    }

    [Test]
    public void CanClaim_2026_12_08_09시에_받은_뒤_같은_날_23시_59분으로_물으면_false다()
    {
        // 준비: 12월 8일 09:00에 받은 출석과 같은 날 23:59를 준비한다. 시각을 버리고 날짜만 비교해야 한다.
        DateTime claimDate = new DateTime(2026, 12, 8, 9, 0, 0);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 8, 23, 59, 0);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: false여야 한다.
        Assert.That(canClaim, Is.False);
    }

    [Test]
    public void 새로_만든_출석에_2026_12_08_15시_30분으로_하면_LastClaimDate는_2026_12_08_00시_00분이다()
    {
        // 준비: 새로 만든 출석과 12월 8일 15:30을 준비한다.
        Attendance attendance = CreateNewAttendance();
        DateTime today = new DateTime(2026, 12, 8, 15, 30, 0);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 마지막 수령일은 12월 8일 00:00이어야 한다.
        DateTime expected = new DateTime(2026, 12, 8, 0, 0, 0);
        Assert.That(attendance.LastClaimDate, Is.EqualTo(expected));
    }

    [Test]
    public void 새로_만든_출석에_2026_12_08로_1일차를_물으면_false다()
    {
        // 준비: 새로 만든 출석과 12월 8일을 준비한다.
        Attendance attendance = CreateNewAttendance();
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 1일차가 받은 칸인지 묻는다.
        bool isClaimed = attendance.IsDayClaimed(1, today);

        // 확인: false여야 한다.
        Assert.That(isClaimed, Is.False);
    }

    [Test]
    public void 새로_만든_출석에_2026_12_08로_물으면_1이다()
    {
        // 준비: 새로 만든 출석과 12월 8일을 준비한다.
        Attendance attendance = CreateNewAttendance();
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 강조할 칸을 묻는다.
        int? highlightedDay = attendance.GetHighlightedDay(today);

        // 확인: 1일차여야 한다.
        Assert.That(highlightedDay, Is.EqualTo(1));
    }

    [Test]
    public void IsDayClaimed_day가_0이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 새로 만든 출석과 12월 8일을 준비한다.
        Attendance attendance = CreateNewAttendance();
        DateTime today = new DateTime(2026, 12, 8);

        // 실행과 확인: 0일차를 물으면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => attendance.IsDayClaimed(0, today));
    }

    [Test]
    public void IsDayClaimed_day가_8이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 새로 만든 출석과 12월 8일을 준비한다.
        Attendance attendance = CreateNewAttendance();
        DateTime today = new DateTime(2026, 12, 8);

        // 실행과 확인: 8일차를 물으면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => attendance.IsDayClaimed(8, today));
    }

    [Test]
    public void TryClaim_2026_12_08_23시_59분에_받은_뒤_2026_12_09_00시_00분으로_하면_true를_돌려준다()
    {
        // 준비: 12월 8일 23:59에 받은 출석과 다음 날 00:00을 준비한다. 시각을 버리고 날짜만 비교해야 한다.
        DateTime claimDate = new DateTime(2026, 12, 8, 23, 59, 0);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 9, 0, 0, 0);

        // 실행: 수령한다.
        bool claimed = attendance.TryClaim(today, out Currency _);

        // 확인: true여야 한다.
        Assert.That(claimed, Is.True);
    }

    [Test]
    public void TryClaim_2026_12_08에_받은_뒤_같은_날_2026_12_08로_두_번_실패하면_ClaimedCount는_1_그대로다()
    {
        // 준비: 12월 8일에 받은 출석과 같은 날을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 같은 날 두 번 다시 수령한다.
        attendance.TryClaim(today, out Currency _);
        attendance.TryClaim(today, out Currency _);

        // 확인: 받은 칸 수는 1 그대로여야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void TryClaim_2026_12_08에_받은_뒤_같은_날_2026_12_08로_두_번_실패하고_2026_12_09로_하면_보상은_골드_500이다()
    {
        // 준비: 12월 8일에 받고 같은 날 두 번 실패한 출석과 12월 9일을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        attendance.TryClaim(claimDate, out Currency _);
        attendance.TryClaim(claimDate, out Currency _);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 다음 날 수령한다.
        attendance.TryClaim(today, out Currency reward);

        // 확인: 보상은 2일차 골드 500이어야 한다.
        Currency expected = new Currency(CurrencyType.Gold, 500);
        Assert.That(reward, Is.EqualTo(expected));
    }

    // ---------- 이슈 2 예외 ----------

    [Test]
    public void CanClaim_2026_12_08에_받은_뒤_시계를_과거로_돌려_2026_12_05로_물으면_false다()
    {
        // 준비: 12월 8일에 받은 출석과 과거 날짜 12월 5일을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 5);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: false여야 한다.
        Assert.That(canClaim, Is.False);
    }

    [Test]
    public void TryClaim_2026_12_08에_받은_뒤_2026_12_05로_하면_false를_돌려준다()
    {
        // 준비: 12월 8일에 받은 출석과 과거 날짜 12월 5일을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 5);

        // 실행: 수령한다.
        bool claimed = attendance.TryClaim(today, out Currency _);

        // 확인: false여야 한다.
        Assert.That(claimed, Is.False);
    }

    [Test]
    public void TryClaim_2026_12_08에_받은_뒤_2026_12_05로_실패하면_ClaimedCount는_1_그대로다()
    {
        // 준비: 12월 8일에 받은 출석과 과거 날짜 12월 5일을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 5);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 받은 칸 수는 1 그대로여야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void TryClaim_2026_12_08에_받은_뒤_2026_12_05로_실패하면_LastClaimDate는_2026_12_08_그대로다()
    {
        // 준비: 12월 8일에 받은 출석과 과거 날짜 12월 5일을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 5);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 마지막 수령일은 12월 8일 그대로여야 한다.
        DateTime expected = new DateTime(2026, 12, 8);
        Assert.That(attendance.LastClaimDate, Is.EqualTo(expected));
    }

    [Test]
    public void TryClaim_2026_12_08에_받은_뒤_2026_12_05로_실패하면_보상은_default_Currency다()
    {
        // 준비: 12월 8일에 받은 출석과 과거 날짜 12월 5일을 준비한다.
        DateTime claimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateClaimedAttendance(claimDate);
        DateTime today = new DateTime(2026, 12, 5);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency reward);

        // 확인: 보상은 default(Currency)여야 한다.
        Currency expected = default;
        Assert.That(reward, Is.EqualTo(expected));
    }

    // ---------- 이슈 3 정상 ----------

    [Test]
    public void 받은_칸_수_2_마지막_수령일_2026_12_08_손상_아님으로_만들면_ClaimedCount는_2다()
    {
        // 준비: 받은 칸 수 2, 마지막 수령일 12월 8일, 손상 아님으로 출석을 만든다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(2, lastClaimDate, false);

        // 실행: 받은 칸 수를 읽는다.
        int claimedCount = attendance.ClaimedCount;

        // 확인: 2여야 한다.
        Assert.That(claimedCount, Is.EqualTo(2));
    }

    [Test]
    public void 받은_칸_수_2_마지막_수령일_2026_12_08_손상_아님으로_만들면_LastClaimDate는_2026_12_08이다()
    {
        // 준비: 받은 칸 수 2, 마지막 수령일 12월 8일, 손상 아님으로 출석을 만든다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(2, lastClaimDate, false);

        // 실행: 마지막 수령일을 읽는다.
        DateTime? actual = attendance.LastClaimDate;

        // 확인: 12월 8일이어야 한다.
        DateTime expected = new DateTime(2026, 12, 8);
        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public void CanClaim_받은_칸_수_2_마지막_수령일_2026_12_08로_만들었을_때_2026_12_09로_물으면_true다()
    {
        // 준비: 받은 칸 수 2, 마지막 수령일 12월 8일로 만든 출석과 12월 9일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(2, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: true여야 한다.
        Assert.That(canClaim, Is.True);
    }

    [Test]
    public void IsDayClaimed_받은_칸_수_2_마지막_수령일_2026_12_08로_만들었을_때_2026_12_09로_1일차부터_2일차까지_물으면_모두_true다()
    {
        // 준비: 받은 칸 수 2, 마지막 수령일 12월 8일로 만든 출석과 12월 9일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(2, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        for (int day = 1; day <= 2; day++)
        {
            // 실행: day일차가 받은 칸인지 묻는다.
            bool isClaimed = attendance.IsDayClaimed(day, today);

            // 확인: true여야 한다.
            Assert.That(isClaimed, Is.True, $"{day}일차");
        }
    }

    [Test]
    public void IsDayClaimed_받은_칸_수_2_마지막_수령일_2026_12_08로_만들었을_때_2026_12_09로_3일차부터_7일차까지_물으면_모두_false다()
    {
        // 준비: 받은 칸 수 2, 마지막 수령일 12월 8일로 만든 출석과 12월 9일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(2, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        for (int day = 3; day <= 7; day++)
        {
            // 실행: day일차가 받은 칸인지 묻는다.
            bool isClaimed = attendance.IsDayClaimed(day, today);

            // 확인: false여야 한다.
            Assert.That(isClaimed, Is.False, $"{day}일차");
        }
    }

    [Test]
    public void TryClaim_받은_칸_수_2_마지막_수령일_2026_12_08로_만들었을_때_2026_12_09로_하면_보상은_3일차_골드_1000이다()
    {
        // 준비: 받은 칸 수 2, 마지막 수령일 12월 8일로 만든 출석과 12월 9일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(2, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency reward);

        // 확인: 보상은 3일차의 골드 1,000이어야 한다.
        Currency expected = new Currency(CurrencyType.Gold, 1000);
        Assert.That(reward, Is.EqualTo(expected));
    }

    [Test]
    public void TryClaim_받은_칸_수_2_마지막_수령일_2026_12_08로_만들었을_때_2026_12_09로_하면_ClaimedCount는_3이다()
    {
        // 준비: 받은 칸 수 2, 마지막 수령일 12월 8일로 만든 출석과 12월 9일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(2, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 받은 칸 수는 3이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(3));
    }

    [Test]
    public void CanClaim_받은_칸_수_2_날짜_손상으로_만들었을_때_2026_12_09로_물으면_false다()
    {
        // 준비: 받은 칸 수 2, 날짜 손상으로 만든 출석과 12월 9일을 준비한다.
        Attendance attendance = CreateStoredAttendance(2, null, true);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: false여야 한다.
        Assert.That(canClaim, Is.False);
    }

    [Test]
    public void TryClaim_받은_칸_수_2_날짜_손상으로_만들었을_때_2026_12_09로_하면_false를_돌려준다()
    {
        // 준비: 받은 칸 수 2, 날짜 손상으로 만든 출석과 12월 9일을 준비한다.
        Attendance attendance = CreateStoredAttendance(2, null, true);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령한다.
        bool claimed = attendance.TryClaim(today, out Currency _);

        // 확인: false여야 한다.
        Assert.That(claimed, Is.False);
    }

    [Test]
    public void TryClaim_받은_칸_수_2_날짜_손상으로_만들었을_때_2026_12_09로_실패하면_ClaimedCount는_2_그대로다()
    {
        // 준비: 받은 칸 수 2, 날짜 손상으로 만든 출석과 12월 9일을 준비한다.
        Attendance attendance = CreateStoredAttendance(2, null, true);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 받은 칸 수는 2 그대로여야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(2));
    }

    [Test]
    public void TryClaim_받은_칸_수_2_날짜_손상으로_만들었을_때_2026_12_09로_실패하면_보상은_default_Currency다()
    {
        // 준비: 받은 칸 수 2, 날짜 손상으로 만든 출석과 12월 9일을 준비한다.
        Attendance attendance = CreateStoredAttendance(2, null, true);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency reward);

        // 확인: 보상은 default(Currency)여야 한다.
        Currency expected = default;
        Assert.That(reward, Is.EqualTo(expected));
    }

    [Test]
    public void IsDayClaimed_받은_칸_수_3_날짜_손상으로_만들었을_때_2026_12_09로_1일차부터_3일차까지_물으면_모두_true다()
    {
        // 준비: 받은 칸 수 3, 날짜 손상으로 만든 출석과 12월 9일을 준비한다.
        Attendance attendance = CreateStoredAttendance(3, null, true);
        DateTime today = new DateTime(2026, 12, 9);

        for (int day = 1; day <= 3; day++)
        {
            // 실행: day일차가 받은 칸인지 묻는다.
            bool isClaimed = attendance.IsDayClaimed(day, today);

            // 확인: true여야 한다.
            Assert.That(isClaimed, Is.True, $"{day}일차");
        }
    }

    [Test]
    public void IsDayClaimed_받은_칸_수_3_날짜_손상으로_만들었을_때_2026_12_09로_4일차부터_7일차까지_물으면_모두_false다()
    {
        // 준비: 받은 칸 수 3, 날짜 손상으로 만든 출석과 12월 9일을 준비한다.
        Attendance attendance = CreateStoredAttendance(3, null, true);
        DateTime today = new DateTime(2026, 12, 9);

        for (int day = 4; day <= 7; day++)
        {
            // 실행: day일차가 받은 칸인지 묻는다.
            bool isClaimed = attendance.IsDayClaimed(day, today);

            // 확인: false여야 한다.
            Assert.That(isClaimed, Is.False, $"{day}일차");
        }
    }

    [Test]
    public void GetHighlightedDay_받은_칸_수_3_날짜_손상으로_만들었을_때_2026_12_09로_물으면_4다()
    {
        // 준비: 받은 칸 수 3, 날짜 손상으로 만든 출석과 12월 9일을 준비한다.
        Attendance attendance = CreateStoredAttendance(3, null, true);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 강조할 칸을 묻는다.
        int? highlightedDay = attendance.GetHighlightedDay(today);

        // 확인: 4일차여야 한다 (오늘 이미 받은 상태와 같다).
        Assert.That(highlightedDay, Is.EqualTo(4));
    }

    // ---------- 이슈 3 경계 ----------

    [Test]
    public void 받은_칸_수_0_마지막_수령일_null_손상_아님으로_만들면_ClaimedCount는_0이다()
    {
        // 준비: 받은 칸 수 0, 마지막 수령일 null, 손상 아님으로 출석을 만든다.
        Attendance attendance = CreateStoredAttendance(0, null, false);

        // 실행: 받은 칸 수를 읽는다.
        int claimedCount = attendance.ClaimedCount;

        // 확인: 0이어야 한다.
        Assert.That(claimedCount, Is.EqualTo(0));
    }

    [Test]
    public void CanClaim_받은_칸_수_0_마지막_수령일_null_손상_아님으로_만들었을_때_2026_12_08로_물으면_true다()
    {
        // 준비: 받은 칸 수 0, 마지막 수령일 null, 손상 아님으로 만든 출석과 12월 8일을 준비한다.
        Attendance attendance = CreateStoredAttendance(0, null, false);
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: true여야 한다.
        Assert.That(canClaim, Is.True);
    }

    [Test]
    public void 받은_칸_수_7_마지막_수령일_2026_12_08_손상_아님으로_만들면_ClaimedCount는_7이다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 8일, 손상 아님으로 출석을 만든다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);

        // 실행: 받은 칸 수를 읽는다.
        int claimedCount = attendance.ClaimedCount;

        // 확인: 7이어야 한다.
        Assert.That(claimedCount, Is.EqualTo(7));
    }

    [Test]
    public void CanClaim_받은_칸_수_2_마지막_수령일_2026_12_08로_만들었을_때_같은_날_2026_12_08로_물으면_false다()
    {
        // 준비: 받은 칸 수 2, 마지막 수령일 12월 8일로 만든 출석과 같은 날을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(2, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: false여야 한다.
        Assert.That(canClaim, Is.False);
    }

    [Test]
    public void CanClaim_받은_칸_수_0_날짜_손상으로_만들었을_때_2026_12_08로_물으면_false다()
    {
        // 준비: 받은 칸 수 0, 날짜 손상으로 만든 출석과 12월 8일을 준비한다.
        Attendance attendance = CreateStoredAttendance(0, null, true);
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: 기록 없음과 달리 false여야 한다.
        Assert.That(canClaim, Is.False);
    }

    [Test]
    public void CanClaim_받은_칸_수_2_날짜_손상으로_만들었을_때_2026_01_01_2026_12_08_2030_12_31_어느_날짜로_물어도_false다()
    {
        // 준비: 받은 칸 수 2, 날짜 손상으로 만든 출석과 물어볼 날짜들을 준비한다.
        Attendance attendance = CreateStoredAttendance(2, null, true);
        DateTime[] todays =
        {
            new DateTime(2026, 1, 1),
            new DateTime(2026, 12, 8),
            new DateTime(2030, 12, 31),
        };

        foreach (DateTime today in todays)
        {
            // 실행: 수령할 수 있는지 묻는다.
            bool canClaim = attendance.CanClaim(today);

            // 확인: false여야 한다.
            Assert.That(canClaim, Is.False, $"{today:yyyy-MM-dd}");
        }
    }

    [Test]
    public void CanClaim_받은_칸_수_2_마지막_수령일_2026_12_07을_함께_넘기고_날짜_손상으로_만들었을_때_2026_12_09로_물으면_false다()
    {
        // 준비: 받은 칸 수 2, 마지막 수령일 12월 7일을 함께 넘기고 날짜 손상으로 만든 출석과 12월 9일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 7);
        Attendance attendance = CreateStoredAttendance(2, lastClaimDate, true);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: 손상이면 lastClaimDate를 보지 않으므로 false여야 한다.
        Assert.That(canClaim, Is.False);
    }

    [Test]
    public void CanClaim_받은_칸_수_2_마지막_수령일_2026_12_08_15시_00분_손상_아님으로_만들었을_때_2026_12_08_00시_00분으로_물으면_false다()
    {
        // 준비: 받은 칸 수 2, 시각이 섞인 마지막 수령일 12월 8일 15:00으로 만든 출석과 같은 날 00:00을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8, 15, 0, 0);
        Attendance attendance = CreateStoredAttendance(2, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 8, 0, 0, 0);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: 저장된 날짜의 시각을 버리므로 같은 날이라 false여야 한다.
        Assert.That(canClaim, Is.False);
    }

    [Test]
    public void CanClaim_받은_칸_수_2_마지막_수령일_2026_12_08_15시_00분_손상_아님으로_만들었을_때_2026_12_09로_물으면_true다()
    {
        // 준비: 받은 칸 수 2, 시각이 섞인 마지막 수령일 12월 8일 15:00으로 만든 출석과 12월 9일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8, 15, 0, 0);
        Attendance attendance = CreateStoredAttendance(2, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: 저장된 날짜의 시각을 버리므로 다음 날이라 true여야 한다.
        Assert.That(canClaim, Is.True);
    }

    // ---------- 이슈 3 예외 ----------

    [Test]
    public void 받은_칸_수가_마이너스_1이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 기본 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();

        // 실행과 확인: 받은 칸 수 -1로 만들면 ArgumentOutOfRangeException이 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(rewards, -1, null, false));
    }

    [Test]
    public void 받은_칸_수가_8이면_ArgumentOutOfRangeException을_던진다()
    {
        // 준비: 기본 보상 표를 만든다.
        List<AttendanceReward> rewards = CreateDefaultRewards();

        // 실행과 확인: 받은 칸 수 8로 만들면 ArgumentOutOfRangeException이 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(rewards, 8, null, false));
    }

    [Test]
    public void 새_오버로드에_보상_표가_null이면_ArgumentNullException을_던진다()
    {
        // 실행과 확인: 새 오버로드에 보상 표 null을 넘기면 ArgumentNullException이 나야 한다.
        Assert.Throws<ArgumentNullException>(() => new Attendance(null, 0, null, false));
    }

    // ---------- 이슈 4 정상 ----------

    [Test]
    public void IsDayClaimed_받은_칸_수_6_마지막_수령일_2026_12_08일_때_2026_12_09로_1일차부터_6일차까지_물으면_모두_true다()
    {
        // 준비: 받은 칸 수 6, 마지막 수령일 12월 8일로 만든 출석과 12월 9일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(6, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        for (int day = 1; day <= 6; day++)
        {
            // 실행: day일차가 받은 칸인지 묻는다.
            bool isClaimed = attendance.IsDayClaimed(day, today);

            // 확인: true여야 한다.
            Assert.That(isClaimed, Is.True, $"{day}일차");
        }
    }

    [Test]
    public void IsDayClaimed_받은_칸_수_6_마지막_수령일_2026_12_08일_때_2026_12_09로_7일차를_물으면_false다()
    {
        // 준비: 받은 칸 수 6, 마지막 수령일 12월 8일로 만든 출석과 12월 9일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(6, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 7일차가 받은 칸인지 묻는다.
        bool isClaimed = attendance.IsDayClaimed(7, today);

        // 확인: false여야 한다.
        Assert.That(isClaimed, Is.False);
    }

    [Test]
    public void GetHighlightedDay_받은_칸_수_6_마지막_수령일_2026_12_08일_때_2026_12_09로_물으면_7이다()
    {
        // 준비: 받은 칸 수 6, 마지막 수령일 12월 8일로 만든 출석과 12월 9일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(6, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 강조할 칸을 묻는다.
        int? highlightedDay = attendance.GetHighlightedDay(today);

        // 확인: 7이어야 한다.
        Assert.That(highlightedDay, Is.EqualTo(7));
    }

    [Test]
    public void TryClaim_받은_칸_수_6_마지막_수령일_2026_12_08일_때_2026_12_09로_하면_보상은_젬_100_7일차이다()
    {
        // 준비: 받은 칸 수 6, 마지막 수령일 12월 8일로 만든 출석과 12월 9일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(6, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency reward);

        // 확인: 보상은 7일차 젬 100이어야 한다.
        Currency expected = new Currency(CurrencyType.Gem, 100);
        Assert.That(reward, Is.EqualTo(expected));
    }

    [Test]
    public void TryClaim_받은_칸_수_6_마지막_수령일_2026_12_08일_때_2026_12_09로_하면_ClaimedCount는_7이다()
    {
        // 준비: 받은 칸 수 6, 마지막 수령일 12월 8일로 만든 출석과 12월 9일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 8);
        Attendance attendance = CreateStoredAttendance(6, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 받은 칸 수는 7이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(7));
    }

    [Test]
    public void IsDayClaimed_받은_칸_수_7_마지막_수령일_2026_12_09일_때_2026_12_09로_1일차부터_7일차까지_물으면_모두_true다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 같은 날을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        for (int day = 1; day <= Attendance.DayCount; day++)
        {
            // 실행: day일차가 받은 칸인지 묻는다.
            bool isClaimed = attendance.IsDayClaimed(day, today);

            // 확인: true여야 한다.
            Assert.That(isClaimed, Is.True, $"{day}일차");
        }
    }

    [Test]
    public void GetHighlightedDay_받은_칸_수_7_마지막_수령일_2026_12_09일_때_2026_12_09로_물으면_null이다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 같은 날을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 강조할 칸을 묻는다.
        int? highlightedDay = attendance.GetHighlightedDay(today);

        // 확인: 강조할 칸이 없어 null이어야 한다.
        Assert.That(highlightedDay, Is.Null);
    }

    [Test]
    public void IsDayClaimed_받은_칸_수_7_마지막_수령일_2026_12_09일_때_2026_12_10으로_1일차부터_7일차까지_물으면_모두_false다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 12월 10일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 10);

        for (int day = 1; day <= Attendance.DayCount; day++)
        {
            // 실행: day일차가 받은 칸인지 묻는다.
            bool isClaimed = attendance.IsDayClaimed(day, today);

            // 확인: 새 바퀴라 false여야 한다.
            Assert.That(isClaimed, Is.False, $"{day}일차");
        }
    }

    [Test]
    public void GetHighlightedDay_받은_칸_수_7_마지막_수령일_2026_12_09일_때_2026_12_10으로_물으면_1이다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 12월 10일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 10);

        // 실행: 강조할 칸을 묻는다.
        int? highlightedDay = attendance.GetHighlightedDay(today);

        // 확인: 새 바퀴의 1일차여야 한다.
        Assert.That(highlightedDay, Is.EqualTo(1));
    }

    [Test]
    public void TryClaim_받은_칸_수_7_마지막_수령일_2026_12_09일_때_2026_12_10으로_하면_true를_돌려주고_보상은_젬_10_1일차이다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 12월 10일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 10);

        // 실행: 수령한다.
        bool claimed = attendance.TryClaim(today, out Currency reward);

        // 확인: true를 돌려주고 보상은 1일차 젬 10이어야 한다.
        Currency expected = new Currency(CurrencyType.Gem, 10);
        Assert.That(claimed, Is.True);
        Assert.That(reward, Is.EqualTo(expected));
    }

    [Test]
    public void TryClaim_받은_칸_수_7_마지막_수령일_2026_12_09일_때_2026_12_10으로_하면_ClaimedCount는_1이다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 12월 10일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 10);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 받은 칸 수는 1이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void TryClaim_받은_칸_수_7_마지막_수령일_2026_12_09일_때_2026_12_10으로_하면_LastClaimDate는_2026_12_10이다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 12월 10일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 10);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 마지막 수령일은 12월 10일이어야 한다.
        DateTime expected = new DateTime(2026, 12, 10);
        Assert.That(attendance.LastClaimDate, Is.EqualTo(expected));
    }

    // ---------- 이슈 4 경계 ----------

    [Test]
    public void TryClaim_받은_칸_수_7_마지막_수령일_2026_12_09일_때_같은_날_2026_12_09로_하면_false를_돌려준다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 같은 날을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령한다.
        bool claimed = attendance.TryClaim(today, out Currency _);

        // 확인: false여야 한다.
        Assert.That(claimed, Is.False);
    }

    [Test]
    public void TryClaim_받은_칸_수_7_마지막_수령일_2026_12_09일_때_같은_날_2026_12_09로_실패하면_ClaimedCount는_7_그대로다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 같은 날을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 9);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 받은 칸 수는 7 그대로여야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(7));
    }

    [Test]
    public void CanClaim_받은_칸_수_7_마지막_수령일_2026_12_09일_때_2026_12_10으로_물으면_true다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 12월 10일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 10);

        // 실행: 수령할 수 있는지 묻는다.
        bool canClaim = attendance.CanClaim(today);

        // 확인: true여야 한다.
        Assert.That(canClaim, Is.True);
    }

    [Test]
    public void TryClaim_받은_칸_수_7_마지막_수령일_2026_12_09일_때_며칠을_건너_2026_12_20으로_하면_보상은_젬_10_1일차이다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 며칠 건넌 12월 20일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 20);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency reward);

        // 확인: 보상은 1일차 젬 10이어야 한다.
        Currency expected = new Currency(CurrencyType.Gem, 10);
        Assert.That(reward, Is.EqualTo(expected));
    }

    [Test]
    public void TryClaim_받은_칸_수_7_마지막_수령일_2026_12_09일_때_며칠을_건너_2026_12_20으로_하면_ClaimedCount는_1이다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 며칠 건넌 12월 20일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 20);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 받은 칸 수는 1이어야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void TryClaim_처음_상태에서_2026_12_01부터_2026_12_07까지_하루씩_일곱_번_받은_뒤_2026_12_08로_하면_보상은_젬_10_1일차이고_ClaimedCount는_1이다()
    {
        // 준비: 처음 상태에서 12월 1일부터 7일까지 하루씩 일곱 번 받은 출석과 12월 8일을 준비한다.
        DateTime[] claimDates = new DateTime[Attendance.DayCount];
        for (int i = 0; i < claimDates.Length; i++)
        {
            // 12월 1일부터 하루씩 날짜를 채운다.
            claimDates[i] = new DateTime(2026, 12, 1 + i);
        }

        Attendance attendance = CreateClaimedAttendance(claimDates);
        DateTime today = new DateTime(2026, 12, 8);

        // 실행: 여덟 번째로 수령한다.
        attendance.TryClaim(today, out Currency reward);

        // 확인: 보상은 1일차 젬 10이고 받은 칸 수는 1이어야 한다.
        Currency expected = new Currency(CurrencyType.Gem, 10);
        Assert.That(reward, Is.EqualTo(expected));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void GetHighlightedDay_받은_칸_수_7_마지막_수령일_2026_12_09일_때_과거_날짜_2026_12_05로_물으면_null이다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 과거 날짜 12월 5일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 5);

        // 실행: 강조할 칸을 묻는다.
        int? highlightedDay = attendance.GetHighlightedDay(today);

        // 확인: null이어야 한다.
        Assert.That(highlightedDay, Is.Null);
    }

    [Test]
    public void IsDayClaimed_받은_칸_수_7_마지막_수령일_2026_12_09일_때_과거_날짜_2026_12_05로_1일차부터_7일차까지_물으면_모두_true다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석과 과거 날짜 12월 5일을 준비한다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 5);

        for (int day = 1; day <= Attendance.DayCount; day++)
        {
            // 실행: day일차가 받은 칸인지 묻는다.
            bool isClaimed = attendance.IsDayClaimed(day, today);

            // 확인: true여야 한다.
            Assert.That(isClaimed, Is.True, $"{day}일차");
        }
    }

    [Test]
    public void GetHighlightedDay_받은_칸_수_7_마지막_수령일_2026_12_09에서_2026_12_10으로_새_바퀴_1일차를_받은_뒤_2026_12_10으로_물으면_2다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 12월 9일로 만든 출석에서 12월 10일에 새 바퀴 1일차를 받는다.
        DateTime lastClaimDate = new DateTime(2026, 12, 9);
        Attendance attendance = CreateStoredAttendance(7, lastClaimDate, false);
        DateTime today = new DateTime(2026, 12, 10);
        attendance.TryClaim(today, out Currency _);

        // 실행: 같은 날로 강조할 칸을 묻는다.
        int? highlightedDay = attendance.GetHighlightedDay(today);

        // 확인: 2여야 한다.
        Assert.That(highlightedDay, Is.EqualTo(2));
    }

    // ---------- 이슈 4 예외 ----------

    [Test]
    public void GetHighlightedDay_받은_칸_수_7_날짜_손상으로_만들었을_때_2026_12_10으로_물으면_null이다()
    {
        // 준비: 받은 칸 수 7, 날짜 손상으로 만든 출석과 12월 10일을 준비한다.
        Attendance attendance = CreateStoredAttendance(7, null, true);
        DateTime today = new DateTime(2026, 12, 10);

        // 실행: 강조할 칸을 묻는다.
        int? highlightedDay = attendance.GetHighlightedDay(today);

        // 확인: null이어야 한다.
        Assert.That(highlightedDay, Is.Null);
    }

    [Test]
    public void IsDayClaimed_받은_칸_수_7_날짜_손상으로_만들었을_때_2026_12_10으로_1일차부터_7일차까지_물으면_모두_true다()
    {
        // 준비: 받은 칸 수 7, 날짜 손상으로 만든 출석과 12월 10일을 준비한다.
        Attendance attendance = CreateStoredAttendance(7, null, true);
        DateTime today = new DateTime(2026, 12, 10);

        for (int day = 1; day <= Attendance.DayCount; day++)
        {
            // 실행: day일차가 받은 칸인지 묻는다.
            bool isClaimed = attendance.IsDayClaimed(day, today);

            // 확인: true여야 한다.
            Assert.That(isClaimed, Is.True, $"{day}일차");
        }
    }

    [Test]
    public void TryClaim_받은_칸_수_7_날짜_손상으로_만들었을_때_2026_12_10으로_하면_false를_돌려준다()
    {
        // 준비: 받은 칸 수 7, 날짜 손상으로 만든 출석과 12월 10일을 준비한다.
        Attendance attendance = CreateStoredAttendance(7, null, true);
        DateTime today = new DateTime(2026, 12, 10);

        // 실행: 수령한다.
        bool claimed = attendance.TryClaim(today, out Currency _);

        // 확인: false여야 한다.
        Assert.That(claimed, Is.False);
    }

    [Test]
    public void TryClaim_받은_칸_수_7_날짜_손상으로_만들었을_때_2026_12_10으로_실패하면_ClaimedCount는_7_그대로다()
    {
        // 준비: 받은 칸 수 7, 날짜 손상으로 만든 출석과 12월 10일을 준비한다.
        Attendance attendance = CreateStoredAttendance(7, null, true);
        DateTime today = new DateTime(2026, 12, 10);

        // 실행: 수령한다.
        attendance.TryClaim(today, out Currency _);

        // 확인: 받은 칸 수는 7 그대로여야 한다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(7));
    }
}
