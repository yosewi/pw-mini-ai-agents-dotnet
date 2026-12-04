namespace RozmowySearch;

public static class PhoneNormalizer
{
    // Sprowadza numer do jednej postaci: 48 + 9 cyfr, np. "48000000101".
    public static string Normalize(string raw)
    {
        // 1. Zostaw same cyfry: "+48 (000) 000 102" -> "48000000102"
        var digits = new string(raw.Where(char.IsDigit).ToArray());

        // 2. Prefiks międzynarodowy "00": "0048000000102" -> "48000000102"
        if (digits.StartsWith("00") && digits.Length == 13)
            digits = digits[2..];

        // 3. Numer bez kierunkowego (9 cyfr): "000000101" -> "48000000101"
        if (digits.Length == 9)
            digits = "48" + digits;

        return digits;
    }
}
