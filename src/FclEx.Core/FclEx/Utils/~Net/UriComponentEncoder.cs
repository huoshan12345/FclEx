namespace FclEx.Utils;

/// <summary>
/// Percent-encodes text for a specific URI component according to RFC 3986.
/// </summary>
/// <remarks>
/// Characters that the component allows literally are copied unchanged. Every other character is converted to UTF-8 and each byte is written as <c>%HH</c> with uppercase hexadecimal digits; a space therefore always becomes <c>%20</c>. An unpaired surrogate is encoded as the UTF-8 form of U+FFFD. See <see cref="UriComponentKind"/> for the characters that each component keeps literal.
/// </remarks>
public static class UriComponentEncoder
{
    private const string UpperHexDigits = "0123456789ABCDEF";
    private const string SubDelimiters = "!$&'()*+,;=";

    // Indexed by UriComponentKind.
    private static readonly bool[][] LiteralTables =
    [
        CreateLiteralTable(SubDelimiters),
        CreateLiteralTable(SubDelimiters + ":"),
        CreateLiteralTable(SubDelimiters + ":@"),
        CreateLiteralTable(SubDelimiters + ":@/"),
        CreateLiteralTable(SubDelimiters + ":@/?"),
        CreateLiteralTable("!$'()*,:@/?"),
        CreateLiteralTable(SubDelimiters + ":@/?"),
    ];

    /// <summary>
    /// Encodes unencoded text for use as the specified URI component.
    /// </summary>
    /// <param name="value">The unencoded text. A <c>%</c> character is treated as data and encoded as <c>%25</c>.</param>
    /// <param name="component">The component whose allowed characters are kept literal.</param>
    /// <returns>The percent-encoded text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="component"/> is not a defined <see cref="UriComponentKind"/> value.</exception>
    public static string Encode(string value, UriComponentKind component)
    {
        return Process(value, component, preserveEscapes: false);
    }

    /// <summary>
    /// Encodes unencoded text for use as the specified URI component and appends the result to a <see cref="StringBuilder"/>.
    /// </summary>
    /// <param name="builder">The builder that receives the percent-encoded text.</param>
    /// <param name="value">The unencoded text. A <c>%</c> character is treated as data and encoded as <c>%25</c>.</param>
    /// <param name="component">The component whose allowed characters are kept literal.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="component"/> is not a defined <see cref="UriComponentKind"/> value.</exception>
    public static void Encode(StringBuilder builder, string value, UriComponentKind component)
    {
        Process(builder, value, component, preserveEscapes: false);
    }

    /// <summary>
    /// Percent-encodes the characters that the specified URI component does not allow, keeping existing percent-encoded octets.
    /// </summary>
    /// <param name="value">Text in URI form that may already contain percent-encoded octets.</param>
    /// <param name="component">The component whose allowed characters are kept literal.</param>
    /// <returns>The text with every disallowed character percent-encoded.</returns>
    /// <remarks>
    /// A <c>%</c> followed by two hexadecimal digits is kept unchanged, including the case of its digits, so applying this method again does not change the result. A <c>%</c> that does not start such a sequence is encoded as <c>%25</c>.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="component"/> is not a defined <see cref="UriComponentKind"/> value.</exception>
    public static string EscapeDisallowed(string value, UriComponentKind component)
    {
        return Process(value, component, preserveEscapes: true);
    }

    /// <summary>
    /// Percent-encodes the characters that the specified URI component does not allow, keeping existing percent-encoded octets, and appends the result to a <see cref="StringBuilder"/>.
    /// </summary>
    /// <param name="builder">The builder that receives the escaped text.</param>
    /// <param name="value">Text in URI form that may already contain percent-encoded octets.</param>
    /// <param name="component">The component whose allowed characters are kept literal.</param>
    /// <remarks>
    /// A <c>%</c> followed by two hexadecimal digits is kept unchanged. A <c>%</c> that does not start such a sequence is encoded as <c>%25</c>.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="component"/> is not a defined <see cref="UriComponentKind"/> value.</exception>
    public static void EscapeDisallowed(StringBuilder builder, string value, UriComponentKind component)
    {
        Process(builder, value, component, preserveEscapes: true);
    }

    private static string Process(string value, UriComponentKind component, bool preserveEscapes)
    {
        Check.NotNull(value);
        var literals = GetLiteralTable(component);

        var start = IndexOfFirstChange(value, literals, preserveEscapes);
        if (start < 0)
            return value;

        var builder = new StringBuilder(value.Length + 16);
        builder.Append(value, 0, start);
        AppendFrom(builder, value, start, literals, preserveEscapes);
        return builder.ToString();
    }

    private static void Process(StringBuilder builder, string value, UriComponentKind component, bool preserveEscapes)
    {
        Check.NotNull(builder);
        Check.NotNull(value);
        AppendFrom(builder, value, 0, GetLiteralTable(component), preserveEscapes);
    }

    private static bool[] GetLiteralTable(UriComponentKind component)
    {
        var index = (int)component;
        if ((uint)index >= (uint)LiteralTables.Length)
            throw new ArgumentOutOfRangeException(nameof(component), component, null);

        return LiteralTables[index];
    }

    private static int IndexOfFirstChange(string value, bool[] literals, bool preserveEscapes)
    {
        for (var i = 0; i < value.Length; i++)
        {
            if (IsLiteral(value[i], literals))
                continue;

            if (preserveEscapes && IsPercentEncodedOctet(value, i))
            {
                i += 2;
                continue;
            }

            return i;
        }

        return -1;
    }

    private static void AppendFrom(StringBuilder builder, string value, int start, bool[] literals, bool preserveEscapes)
    {
        byte[]? utf8 = null;
        for (var i = start; i < value.Length; i++)
        {
            var c = value[i];
            if (IsLiteral(c, literals))
            {
                builder.Append(c);
            }
            else if (preserveEscapes && IsPercentEncodedOctet(value, i))
            {
                builder.Append(value, i, 3);
                i += 2;
            }
            else if (c < 0x80)
            {
                AppendOctet(builder, (byte)c);
            }
            else
            {
                var charCount = char.IsHighSurrogate(c) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]) ? 2 : 1;
                utf8 ??= new byte[4];
                var byteCount = Encoding.UTF8.GetBytes(value, i, charCount, utf8, 0);
                for (var j = 0; j < byteCount; j++)
                {
                    AppendOctet(builder, utf8[j]);
                }
                i += charCount - 1;
            }
        }
    }

    private static bool IsLiteral(char c, bool[] literals) => c < 0x80 && literals[c];

    private static bool IsPercentEncodedOctet(string value, int index)
    {
        return value[index] == '%'
               && index + 2 < value.Length
               && IsHexDigit(value[index + 1])
               && IsHexDigit(value[index + 2]);
    }

    private static bool IsHexDigit(char c) => c is >= '0' and <= '9' or >= 'A' and <= 'F' or >= 'a' and <= 'f';

    private static void AppendOctet(StringBuilder builder, byte octet)
    {
        builder.Append('%');
        builder.Append(UpperHexDigits[octet >> 4]);
        builder.Append(UpperHexDigits[octet & 0xF]);
    }

    private static bool[] CreateLiteralTable(string additionalLiterals)
    {
        var table = new bool[0x80];
        for (var c = 'A'; c <= 'Z'; c++)
            table[c] = true;
        for (var c = 'a'; c <= 'z'; c++)
            table[c] = true;
        for (var c = '0'; c <= '9'; c++)
            table[c] = true;
        foreach (var c in "-._~" + additionalLiterals)
            table[c] = true;
        return table;
    }
}
