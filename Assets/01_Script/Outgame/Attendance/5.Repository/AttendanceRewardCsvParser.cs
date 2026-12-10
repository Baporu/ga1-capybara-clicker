using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CsvHelper;

// "Day,Type,Amount" 헤더의 CSV 문자열을 CsvHelper로 읽어 일차 순서의 AttendanceReward 목록으로 바꾸는 클래스.
public class AttendanceRewardCsvParser
{
    // CSV 한 줄을 담는 그릇. 열 이름이 속성 이름과 같다
    private class Row
    {
        public int Day { get; set; }
        public CurrencyType Type { get; set; }
        public double Amount { get; set; }
    }


    // csvText를 읽어 1일차부터 7일차까지의 보상 목록을 돌려준다. 형식이 틀리면 예외를 던진다
    public IReadOnlyList<AttendanceReward> Parse(string csvText)
    {
        // 1단계: 비어 있는 문자열을 막고 맨 앞의 BOM을 지운다 (BOM이 남으면 첫 헤더 이름이 틀어진다)
        if (string.IsNullOrWhiteSpace(csvText))
        {
            throw new FormatException("출석 보상 CSV가 비어 있습니다.");
        }

        string text = csvText.TrimStart('﻿');

        // 2단계: CsvHelper로 모든 줄을 읽는다
        List<Row> rows;
        using (StringReader stringReader = new StringReader(text))
        using (CsvReader csvReader = new CsvReader(stringReader, CultureInfo.InvariantCulture))
        {
            rows = csvReader.GetRecords<Row>().ToList();
        }

        // 3단계: 줄 수가 한 바퀴의 칸 수와 같은지 확인한다
        if (rows.Count != Attendance.DayCount)
        {
            throw new FormatException($"출석 보상 CSV는 {Attendance.DayCount}줄이어야 합니다. 현재 줄 수: {rows.Count}");
        }

        // 4단계: 일차 순으로 정렬하고 1일차부터 빠짐없이 하나씩 있는지 확인한다
        rows.Sort((a, b) => a.Day.CompareTo(b.Day));
        List<AttendanceReward> rewards = new List<AttendanceReward>();
        for (int i = 0; i < rows.Count; i++)
        {
            int expectedDay = i + 1;
            Row row = rows[i];
            if (row.Day != expectedDay)
            {
                throw new FormatException($"출석 보상 CSV의 일차가 1부터 {Attendance.DayCount}까지 하나씩 있어야 합니다. {expectedDay}일차가 없거나 중복입니다.");
            }

            // 5단계: 보상 값이 맞는지는 Attendance 엔티티가 검증하므로 여기서는 옮겨 담기만 한다
            AttendanceReward reward = new AttendanceReward(row.Type, row.Amount);
            rewards.Add(reward);
        }

        return rewards;
    }
}