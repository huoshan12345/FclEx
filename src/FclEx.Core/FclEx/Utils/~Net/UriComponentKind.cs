namespace FclEx.Utils;

/// <summary>
/// Identifies the URI component whose RFC 3986 character rules <see cref="UriComponentEncoder"/> applies.
/// </summary>
/// <remarks>
/// Every component keeps the unreserved characters <c>A-Z</c>, <c>a-z</c>, <c>0-9</c>, <c>-</c>, <c>.</c>, <c>_</c>, and <c>~</c> literal. Each member lists the additional characters that the component keeps literal; all other characters are percent-encoded. The sub-delimiters are <c>!$&amp;'()*+,;=</c>.
/// </remarks>
public enum UriComponentKind
{
    /// <summary>
    /// The user name in the userinfo subcomponent. Keeps the sub-delimiters literal and encodes <c>:</c>, which separates the user name from the password.
    /// </summary>
    UserName,

    /// <summary>
    /// The password in the userinfo subcomponent. Keeps the sub-delimiters and <c>:</c> literal.
    /// </summary>
    Password,

    /// <summary>
    /// A single path segment. Keeps the sub-delimiters, <c>:</c>, and <c>@</c> literal and encodes <c>/</c>.
    /// </summary>
    PathSegment,

    /// <summary>
    /// A complete path. Keeps the sub-delimiters, <c>:</c>, <c>@</c>, and <c>/</c> literal.
    /// </summary>
    Path,

    /// <summary>
    /// A complete query component without the leading <c>?</c>. Keeps the sub-delimiters, <c>:</c>, <c>@</c>, <c>/</c>, and <c>?</c> literal.
    /// </summary>
    Query,

    /// <summary>
    /// A name or a value in a <c>name=value&amp;name=value</c> query. Keeps <c>!$'()*,:@/?</c> literal and encodes <c>&amp;</c>, <c>=</c>, <c>+</c>, and <c>;</c>, so that query parsers, including those that decode <c>+</c> as a space, recover the original text.
    /// </summary>
    QueryParameter,

    /// <summary>
    /// The fragment without the leading <c>#</c>. Keeps the sub-delimiters, <c>:</c>, <c>@</c>, <c>/</c>, and <c>?</c> literal.
    /// </summary>
    Fragment,
}
