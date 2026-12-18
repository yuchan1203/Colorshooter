using System;

// enum 값을 이름으로만 읽는다. Enum.TryParse는 "3"이나 정의되지 않은 숫자도 받아서 데이터(표 파일·JSON·안내 카드 공식)의 잘못된 값이 조용히 통과한다.
public static class EnumNames
{
    public static bool TryParse<T>(string text, out T value) where T : struct, Enum
    {
        value = default;
        if (string.IsNullOrEmpty(text) || !(char.IsLetter(text[0]) || text[0] == '_')) return false;
        // "A, B"는 두 값을 합친 숫자가 되어 다른 이름과 같아질 수 있다.
        foreach (char c in text)
        {
            if (!char.IsLetterOrDigit(c) && c != '_') return false;
        }
        return Enum.TryParse(text, false, out value) && Enum.IsDefined(typeof(T), value);
    }
}
