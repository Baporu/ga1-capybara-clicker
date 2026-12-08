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
}
