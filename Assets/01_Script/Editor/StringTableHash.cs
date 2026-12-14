using System;
using System.Text;

// 스트링 테이블과 bin 파일이 이름 대신 쓰는 해시 키({...})를 만드는 클래스
public static class StringTableHash
{
    private const ulong Prime64First = 0x9E3779B185EBCA87UL;
    private const ulong Prime64Second = 0xC2B2AE3D27D4EB4FUL;
    private const ulong Prime64Third = 0x165667B19E3779F9UL;
    private const ulong PrimeMixFirst = 0x165667919E3779F9UL;
    private const ulong PrimeMixSecond = 0x9FB21C651E98DF25UL;
    private const int MaxInputLength = 240;
    private const int StringKeyBits = 38;
    private const uint FnvOffset = 0x811C9DC5U;
    private const uint FnvPrime = 0x01000193U;

    // XXH3 기본 secret (192바이트)
    private const string SecretHex =
        "b8fe6c3923a44bbe7c01812cf721ad1cded46de9839097db7240a4a4b7b3671f" +
        "cb79e64eccc0e578825ad07dccff7221b8084674f743248ee03590e6813a264c" +
        "3c2852bb91c300cb88d0658b1b532ea371644897a20df94e3819ef46a9deacd8" +
        "a8fa763fe39c343ff9dcbbc7c70b4f1d8a51e04bcdb45931c89f7ec9d9787364" +
        "eac5ac8334d3ebc3c581a0fffa1363eb170ddd51b7f0da49d316552629d4689e" +
        "2b16be587d47a1fc8ff8b8d17ad031ce45cb3a8f95160428afd7fbcabb4b407e";

    private static readonly byte[] Secret = HexToBytes(SecretHex);


    public static string GetStringKey(string key)
    {
        // 1. 소문자 키를 UTF-8 바이트로 바꾼다.
        string lower = key.ToLowerInvariant();
        byte[] bytes = Encoding.UTF8.GetBytes(lower);

        // 2. XXH3-64 해시의 하위 38비트만 남긴다.
        ulong hash = Hash64(bytes);
        ulong mask = (1UL << StringKeyBits) - 1;
        ulong truncated = hash & mask;

        // 3. 스트링 테이블 형식({10자리 16진수})으로 돌려준다.
        string hex = truncated.ToString("x10");
        return $"{{{hex}}}";
    }

    public static string GetBinKey(string name)
    {
        // 1. 소문자 이름의 바이트마다 FNV-1a 32를 계산한다.
        string lower = name.ToLowerInvariant();
        byte[] bytes = Encoding.UTF8.GetBytes(lower);
        uint hash = FnvOffset;
        foreach (byte value in bytes)
        {
            hash ^= value;
            hash *= FnvPrime;
        }

        // 2. bin 형식({8자리 16진수})으로 돌려준다.
        string hex = hash.ToString("x8");
        return $"{{{hex}}}";
    }

    private static ulong Hash64(byte[] input)
    {
        // 길이마다 XXH3의 짧은 입력 경로를 고른다. loc 키는 240바이트를 넘지 않는다.
        int length = input.Length;
        if (length == 0)
        {
            ulong empty = ReadUInt64(Secret, 56) ^ ReadUInt64(Secret, 64);
            return AvalancheXxh64(empty);
        }

        if (length <= 3)
        {
            return HashUpTo3(input);
        }

        if (length <= 8)
        {
            return HashUpTo8(input);
        }

        if (length <= 16)
        {
            return HashUpTo16(input);
        }

        if (length <= 128)
        {
            return HashUpTo128(input);
        }

        if (length <= MaxInputLength)
        {
            return HashUpTo240(input);
        }

        throw new ArgumentException($"{MaxInputLength}바이트를 넘는 키는 지원하지 않습니다.");
    }

    private static ulong HashUpTo3(byte[] input)
    {
        // 1. 첫 바이트, 가운데 바이트, 끝 바이트와 길이를 하나로 합친다.
        int length = input.Length;
        uint combined = ((uint)input[0] << 16) | ((uint)input[length >> 1] << 24) | input[length - 1] | ((uint)length << 8);

        // 2. secret과 섞어 마무리한다.
        uint flip = ReadUInt32(Secret, 0) ^ ReadUInt32(Secret, 4);
        ulong keyed = combined ^ flip;
        return AvalancheXxh64(keyed);
    }

    private static ulong HashUpTo8(byte[] input)
    {
        // 1. 앞 4바이트와 뒤 4바이트를 64비트 하나로 합친다.
        int length = input.Length;
        ulong low = ReadUInt32(input, 0);
        ulong high = ReadUInt32(input, length - 4);
        ulong combined = high + (low << 32);

        // 2. secret과 섞는다.
        ulong flip = ReadUInt64(Secret, 8) ^ ReadUInt64(Secret, 16);
        ulong hash = combined ^ flip;

        // 3. 회전과 곱셈으로 마무리한다.
        hash ^= RotateLeft(hash, 49) ^ RotateLeft(hash, 24);
        hash *= PrimeMixSecond;
        hash ^= (hash >> 35) + (ulong)length;
        hash *= PrimeMixSecond;
        return hash ^ (hash >> 28);
    }

    private static ulong HashUpTo16(byte[] input)
    {
        // 1. 앞 8바이트와 뒤 8바이트를 secret과 섞는다.
        int length = input.Length;
        ulong low = ReadUInt64(input, 0) ^ (ReadUInt64(Secret, 24) ^ ReadUInt64(Secret, 32));
        ulong high = ReadUInt64(input, length - 8) ^ (ReadUInt64(Secret, 40) ^ ReadUInt64(Secret, 48));

        // 2. 길이, 바이트 순서를 뒤집은 앞부분, 뒷부분, 128비트 곱을 더해 마무리한다.
        ulong swapped = SwapBytes(low);
        ulong folded = MultiplyFold(low, high);
        ulong accumulator = (ulong)length + swapped + high + folded;
        return AvalancheXxh3(accumulator);
    }

    private static ulong HashUpTo128(byte[] input)
    {
        // 1. 길이가 길수록 앞뒤에서 16바이트씩 더 섞는다.
        int length = input.Length;
        ulong accumulator = (ulong)length * Prime64First;
        if (length > 32)
        {
            if (length > 64)
            {
                if (length > 96)
                {
                    accumulator += Mix16(input, 48, 96);
                    accumulator += Mix16(input, length - 64, 112);
                }

                accumulator += Mix16(input, 32, 64);
                accumulator += Mix16(input, length - 48, 80);
            }

            accumulator += Mix16(input, 16, 32);
            accumulator += Mix16(input, length - 32, 48);
        }

        // 2. 맨 앞과 맨 뒤 16바이트를 섞고 마무리한다.
        accumulator += Mix16(input, 0, 0);
        accumulator += Mix16(input, length - 16, 16);
        return AvalancheXxh3(accumulator);
    }

    private static ulong HashUpTo240(byte[] input)
    {
        // 1. 앞 128바이트를 16바이트씩 섞고 한 번 마무리한다.
        int length = input.Length;
        ulong accumulator = (ulong)length * Prime64First;
        for (int i = 0; i < 8; i++)
        {
            accumulator += Mix16(input, 16 * i, 16 * i);
        }

        accumulator = AvalancheXxh3(accumulator);

        // 2. 나머지 16바이트 묶음을 secret을 3바이트 밀어서 섞는다.
        int rounds = length / 16;
        for (int i = 8; i < rounds; i++)
        {
            accumulator += Mix16(input, 16 * i, (16 * (i - 8)) + 3);
        }

        // 3. 마지막 16바이트를 섞고 마무리한다.
        accumulator += Mix16(input, length - 16, 119);
        return AvalancheXxh3(accumulator);
    }

    private static ulong Mix16(byte[] input, int inputOffset, int secretOffset)
    {
        // 입력 16바이트를 secret과 섞어 128비트 곱으로 접는다.
        ulong low = ReadUInt64(input, inputOffset) ^ ReadUInt64(Secret, secretOffset);
        ulong high = ReadUInt64(input, inputOffset + 8) ^ ReadUInt64(Secret, secretOffset + 8);
        return MultiplyFold(low, high);
    }

    private static ulong MultiplyFold(ulong a, ulong b)
    {
        // 1. 64비트 두 수를 32비트씩 나눠 128비트 곱을 구한다.
        ulong aLow = a & 0xFFFFFFFFUL;
        ulong aHigh = a >> 32;
        ulong bLow = b & 0xFFFFFFFFUL;
        ulong bHigh = b >> 32;
        ulong lowLow = aLow * bLow;
        ulong highLow = aHigh * bLow;
        ulong lowHigh = aLow * bHigh;
        ulong highHigh = aHigh * bHigh;
        ulong cross = (lowLow >> 32) + (highLow & 0xFFFFFFFFUL) + lowHigh;
        ulong upper = (highLow >> 32) + (cross >> 32) + highHigh;
        ulong lower = (cross << 32) | (lowLow & 0xFFFFFFFFUL);

        // 2. 아래 64비트와 위 64비트를 XOR로 접는다.
        return lower ^ upper;
    }

    private static ulong AvalancheXxh64(ulong hash)
    {
        // XXH64 마무리 섞기
        hash = (hash ^ (hash >> 33)) * Prime64Second;
        hash = (hash ^ (hash >> 29)) * Prime64Third;
        return hash ^ (hash >> 32);
    }

    private static ulong AvalancheXxh3(ulong hash)
    {
        // XXH3 마무리 섞기
        hash = (hash ^ (hash >> 37)) * PrimeMixFirst;
        return hash ^ (hash >> 32);
    }

    private static ulong RotateLeft(ulong value, int bits)
    {
        // 왼쪽으로 회전한다.
        return (value << bits) | (value >> (64 - bits));
    }

    private static ulong SwapBytes(ulong value)
    {
        // 바이트 순서를 뒤집는다.
        ulong result = 0;
        for (int i = 0; i < 8; i++)
        {
            result = (result << 8) | ((value >> (8 * i)) & 0xFFUL);
        }

        return result;
    }

    private static ulong ReadUInt64(byte[] bytes, int offset)
    {
        // 리틀 엔디언 64비트를 읽는다.
        ulong result = 0;
        for (int i = 7; i >= 0; i--)
        {
            result = (result << 8) | bytes[offset + i];
        }

        return result;
    }

    private static uint ReadUInt32(byte[] bytes, int offset)
    {
        // 리틀 엔디언 32비트를 읽는다.
        uint result = 0;
        for (int i = 3; i >= 0; i--)
        {
            result = (result << 8) | bytes[offset + i];
        }

        return result;
    }

    private static byte[] HexToBytes(string hex)
    {
        // 16진수 문자열을 바이트 배열로 바꾼다.
        byte[] bytes = new byte[hex.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
        {
            string pair = hex.Substring(i * 2, 2);
            bytes[i] = Convert.ToByte(pair, 16);
        }

        return bytes;
    }
}
