using System;
using System.Globalization;

// 큰 숫자를 1.50K, 2.30M처럼 줄여 적는 확장 메서드를 모아 둔 클래스.
public static class NumberExtension
{
    private static readonly string[] Units = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };


    public static string ToFormattedString(this double value)
    {
        // 숫자가 아니거나 무한대면 기본 문자열로 돌려준다.
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        // 부호를 떼어 두고 절댓값으로 계산한다.
        string sign = value < 0 ? "-" : "";
        double abs = Math.Abs(value);

        // 반올림해도 1000 미만이면 소수 없이 그대로 적는다.
        if (Math.Round(abs, MidpointRounding.AwayFromZero) < 1000)
        {
            return sign + Math.Round(abs, MidpointRounding.AwayFromZero).ToString("F0", CultureInfo.InvariantCulture);
        }

        // 1000으로 나누며 단위를 정한다. 마지막 단위를 넘으면 거기서 멈춘다.
        int unit = 0;
        double scaled = abs;
        while (scaled >= 1000 && unit < Units.Length - 1)
        {
            scaled /= 1000;
            unit++;
        }

        while (true)
        {
            // 줄인 값 크기에 따라 소수 자릿수를 정한다.
            int decimals = scaled >= 100 ? 0 : scaled >= 10 ? 1 : 2;
            double rounded = Math.Round(scaled, decimals, MidpointRounding.AwayFromZero);

            // 반올림 결과가 자릿수 경계를 넘었으면 자릿수를 다시 정한다.
            int roundedDecimals = rounded >= 100 ? 0 : rounded >= 10 ? 1 : 2;
            if (roundedDecimals < decimals)
            {
                scaled = rounded;
                continue;
            }

            // 반올림해서 1000이 되면 다음 단위로 올린다.
            if (rounded >= 1000 && unit < Units.Length - 1)
            {
                scaled = rounded / 1000;
                unit++;
                continue;
            }

            // 마침표 소수점으로 값과 단위를 이어 붙인다.
            return sign + rounded.ToString("F" + decimals, CultureInfo.InvariantCulture) + Units[unit];
        }
    }
}
