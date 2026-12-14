using System.Collections.Generic;
using NUnit.Framework;

// 시트 CSV 파서가 id → 설명 사전을 올바르게 만드는지 확인하는 테스트.
public class AugmentSheetParserTests
{
    private const string Header = "id,이름,등급,설명\r\n";


    [Test]
    public void 헤더를_건너뛰고_id와_설명을_읽는다()
    {
        // 준비: 헤더와 두 줄짜리 CSV
        string csv = Header + "1001,거인,kPrismatic,설명A\r\n1002,발명가,kGold,설명B\r\n";

        // 실행
        Dictionary<int, string> result = AugmentSheetParser.Parse(csv);

        // 확인
        Assert.That(result.Count, Is.EqualTo(2));
        Assert.That(result[1001], Is.EqualTo("설명A"));
        Assert.That(result[1002], Is.EqualTo("설명B"));
    }

    [Test]
    public void 쉼표와_따옴표와_줄바꿈이_든_칸을_읽는다()
    {
        // 준비: 따옴표로 감싼 설명 (쉼표, 두 겹 따옴표, 줄바꿈 포함)
        string csv = Header + "1001,이름,kGold,\"가, \"\"나\"\"\r\n다\"\r\n";

        // 실행
        Dictionary<int, string> result = AugmentSheetParser.Parse(csv);

        // 확인
        Assert.That(result[1001], Is.EqualTo("가, \"나\"\r\n다"));
    }

    [Test]
    public void 앞의_BOM을_무시한다()
    {
        // 준비: BOM이 붙은 CSV
        string csv = "﻿" + Header + "1001,이름,kGold,설명\r\n";

        // 실행
        Dictionary<int, string> result = AugmentSheetParser.Parse(csv);

        // 확인
        Assert.That(result[1001], Is.EqualTo("설명"));
    }

    [Test]
    public void 설명이_비면_사전에_넣지_않는다()
    {
        // 준비: 설명이 빈 줄
        string csv = Header + "1001,이름,kGold,\r\n";

        // 실행
        Dictionary<int, string> result = AugmentSheetParser.Parse(csv);

        // 확인
        Assert.That(result.ContainsKey(1001), Is.False);
    }

    [Test]
    public void id가_숫자가_아니면_줄을_무시한다()
    {
        // 준비: id가 문자인 줄
        string csv = Header + "abc,이름,kGold,설명\r\n1002,이름,kGold,설명B\r\n";

        // 실행
        Dictionary<int, string> result = AugmentSheetParser.Parse(csv);

        // 확인
        Assert.That(result.Count, Is.EqualTo(1));
        Assert.That(result.ContainsKey(1002), Is.True);
    }

    [Test]
    public void 마지막_줄에_줄바꿈이_없어도_읽는다()
    {
        // 준비: 끝에 줄바꿈이 없는 CSV
        string csv = Header + "1001,이름,kGold,설명";

        // 실행
        Dictionary<int, string> result = AugmentSheetParser.Parse(csv);

        // 확인
        Assert.That(result[1001], Is.EqualTo("설명"));
    }

    [Test]
    public void 빈_문자열이면_빈_사전을_돌려준다()
    {
        // 실행
        Dictionary<int, string> result = AugmentSheetParser.Parse(string.Empty);

        // 확인
        Assert.That(result.Count, Is.EqualTo(0));
    }

    [Test]
    public void HTML이_오면_빈_사전을_돌려준다()
    {
        // 준비: 로그인 페이지 같은 HTML 응답
        string html = "<!DOCTYPE html><html><body>로그인</body></html>";

        // 실행
        Dictionary<int, string> result = AugmentSheetParser.Parse(html);

        // 확인
        Assert.That(result.Count, Is.EqualTo(0));
    }
}
