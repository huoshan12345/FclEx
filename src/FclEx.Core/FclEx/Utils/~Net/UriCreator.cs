namespace FclEx.Utils;

/// <summary>
/// Builds absolute or relative URIs from individually editable components.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Scheme"/>, <see cref="UserName"/>, <see cref="Password"/>, <see cref="Host"/>, <see cref="Path"/>, and <see cref="Fragment"/> hold text in URI form. Their setters percent-encode the characters that the component does not allow and keep existing percent-encoded octets, as described by <see cref="UriComponentEncoder.EscapeDisallowed(string, UriComponentKind)"/>. <see cref="Query"/> holds decoded names and values and encodes them when the URI is built.
/// </para>
/// <para>
/// <see cref="Build"/> composes the components as described by RFC 3986 section 5.3. The authority (<c>//userinfo@host:port</c>) is written only when <see cref="Host"/> is not empty, so URIs without an authority, such as <c>magnet:?xt=urn:btih:...</c>, <c>mailto:user@example.com</c>, or <c>urn:isbn:0451450523</c>, keep an empty or opaque path.
/// </para>
/// </remarks>
public class UriCreator
{
    private static Regex Ipv4HostPort { get; } = new(@"^([0-9]{3}\.[0-9]{3}\.[0-9]{3}\.[0-9]{3})(?::(\d+))?$", RegexOptions.Compiled);
    private static Regex Ipv6HostPort { get; } = new(@"^(\[[^\[^\]]+\])(?::(\d+))?$", RegexOptions.Compiled);
    private static Regex HostPort { get; } = new(@"^([-\w\.]+):(\d+)$", RegexOptions.Compiled);
    private static readonly char[] AuthorityTerminators = ['/', '?', '#'];

    private string _scheme = "";
    private string _host = "";
    private int _port = -1;
    private string _userName = "";
    private string _password = "";
    private string _path = "";
    private string _fragment = "";

    /// <summary>
    /// Initializes a URI creator from a scheme, a host, and an optional path, without a port.
    /// </summary>
    /// <param name="scheme">The scheme, such as <c>https</c> or <c>magnet</c>. <see langword="null"/> or empty creates a relative reference.</param>
    /// <param name="host">The host. <see langword="null"/> or empty creates a URI without an authority. The value is interpreted like the <see cref="Host"/> setter, so it may include a port.</param>
    /// <param name="path">The path. <see langword="null"/> is treated as empty.</param>
    /// <exception cref="ArgumentException"><paramref name="scheme"/> is not a valid scheme name.</exception>
    public UriCreator(string? scheme, string? host, string? path = null)
        : this(scheme, host, -1, path)
    {
    }

    /// <summary>
    /// Initializes a URI creator from a scheme, a host, a port, and an optional path.
    /// </summary>
    /// <param name="scheme">The scheme, such as <c>https</c> or <c>magnet</c>. <see langword="null"/> or empty creates a relative reference.</param>
    /// <param name="host">The host. <see langword="null"/> or empty creates a URI without an authority. The value is interpreted like the <see cref="Host"/> setter, so it may include a port.</param>
    /// <param name="port">The port, or -1 to leave it unspecified. A port other than -1 replaces any port included in <paramref name="host"/>.</param>
    /// <param name="path">The path. <see langword="null"/> is treated as empty.</param>
    /// <exception cref="ArgumentException"><paramref name="scheme"/> is not a valid scheme name.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="port"/> is less than -1 or greater than 65535.</exception>
    public UriCreator(string? scheme, string? host, int port, string? path = null) // do not make port optional, because it would conflict with the constructor that takes a URI string and a relative URI.
    {
        Scheme = scheme ?? "";
        Host = host;
        if (port != -1)
            Port = port;
        Path = path ?? "";
    }

    /// <summary>
    /// Initializes a URI creator from the components of an existing URI.
    /// </summary>
    /// <param name="uri">The absolute or relative URI to copy.</param>
    /// <param name="relativeUri">An optional relative reference that is resolved against <paramref name="uri"/> before the components are copied.</param>
    /// <remarks>
    /// For an absolute URI, the components are read from <see cref="Uri.AbsoluteUri"/>. When the URI has an authority without an explicit port, <see cref="Port"/> is set to the default port that <see cref="Uri.Port"/> reports for the scheme, or -1 when the scheme has none. For a relative URI, the components are read from <see cref="Uri.OriginalString"/> and <see cref="Port"/> is -1 unless the reference contains an explicit port.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="uri"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="relativeUri"/> is specified but <paramref name="uri"/> is relative.</exception>
    /// <exception cref="UriFormatException"><paramref name="relativeUri"/> cannot be resolved against <paramref name="uri"/>.</exception>
    public UriCreator(Uri uri, string? relativeUri = null)
    {
        Check.NotNull(uri);

        if (relativeUri is not null)
        {
            if (uri.IsAbsoluteUri == false)
                throw new ArgumentException("A relative URI can only be resolved against an absolute base URI.", nameof(uri));

            uri = new Uri(uri, relativeUri);
        }

        if (uri.IsAbsoluteUri)
        {
            _scheme = uri.Scheme;
            ParseReference(uri.AbsoluteUri.Substring(_scheme.Length + 1), uri.Port);
        }
        else
        {
            ParseReference(uri.OriginalString, -1);
        }
    }

    /// <summary>
    /// Initializes a URI creator from the components of a URI string.
    /// </summary>
    /// <param name="uri">An absolute URI or a relative reference.</param>
    /// <remarks>
    /// The string is parsed with <see cref="UriKind.RelativeOrAbsolute"/> and then copied as described by <see cref="UriCreator(Uri, string)"/>.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="uri"/> is <see langword="null"/>.</exception>
    /// <exception cref="UriFormatException"><paramref name="uri"/> is not a valid URI.</exception>
    public UriCreator(string uri)
        : this(new Uri(uri, UriKind.RelativeOrAbsolute))
    {
    }

    /// <summary>
    /// Gets or sets the scheme without the trailing <c>:</c>, such as <c>https</c> or <c>magnet</c>.
    /// </summary>
    /// <value>The lowercase scheme, or an empty string for a relative reference.</value>
    /// <exception cref="ArgumentNullException">The value is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The value is not empty and is not a valid scheme name according to <see cref="Uri.CheckSchemeName(string)"/>.</exception>
    public string Scheme
    {
        get => _scheme;
        set
        {
            Check.NotNull(value);
            if (value.Length > 0 && Uri.CheckSchemeName(value) == false)
                throw new ArgumentException($"'{value}' is not a valid URI scheme name.", nameof(value));

            _scheme = value.ToLowerInvariant();
        }
    }

    /// <summary>
    /// Gets or sets the host. An empty host means that the URI has no authority.
    /// </summary>
    /// <value>The host name, IPv4 address, or bracketed IPv6 address; or an empty string.</value>
    /// <remarks>
    /// The setter also accepts <c>host:port</c>, <c>ipv4:port</c>, <c>[ipv6]</c>, and <c>[ipv6]:port</c>; when a port is present, it is assigned to <see cref="Port"/>. A bare IPv6 address is stored in brackets. <see langword="null"/> is treated as empty.
    /// </remarks>
    [AllowNull]
    public string Host
    {
        get => _host;
        set
        {
            if (value.IsNullOrEmpty())
            {
                _host = "";
                return;
            }

            if (Ipv6HostPort.TryMatch(value, out var match) // [ipv6]:port or [ipv6]
                || Ipv4HostPort.TryMatch(value, out match)) // ipv4:port or ipv4
            {
                _host = match.Groups[1].Value;
                Port = match.GetInt(2, -1);
                return;
            }

            // IPAddress.TryParse("[::1]:5"); is valid, but the :5 is silently dropped!
            // So put it between checking for IpHostPort and HostPort
            if (IPAddress.TryParse(value, out var ip))
            {
                _host = ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? $"[{ip}]" : ip.ToString();
                return;
            }

            if (HostPort.TryMatch(value, out match)) // host:port
            {
                _host = match.Groups[1].Value;
                Port = match.GetInt(2, -1);
                return;
            }

            _host = value;
        }
    }

    /// <summary>
    /// Gets or sets the port.
    /// </summary>
    /// <value>The port, or -1 when no port is written. The port is written only when <see cref="Host"/> is not empty; a port equal to the scheme's default port is removed from absolute URIs by <see cref="Build"/>.</value>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than -1 or greater than 65535.</exception>
    public int Port
    {
        get => _port;
        set
        {
            if (value is < -1 or > 65535)
                throw new ArgumentOutOfRangeException(nameof(value), value, "The port must be -1 or between 0 and 65535.");

            _port = value;
        }
    }

    /// <summary>
    /// Gets or sets the user name in the userinfo subcomponent, in URI form.
    /// </summary>
    /// <value>The user name; or an empty string. It is written only when <see cref="Host"/> is not empty.</value>
    /// <remarks>
    /// The setter percent-encodes characters that a user name does not allow, including <c>:</c> and <c>@</c>, and keeps existing percent-encoded octets.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The value is <see langword="null"/>.</exception>
    public string UserName
    {
        get => _userName;
        set => _userName = UriComponentEncoder.EscapeDisallowed(value, UriComponentKind.UserName);
    }

    /// <summary>
    /// Gets or sets the password in the userinfo subcomponent, in URI form.
    /// </summary>
    /// <value>The password; or an empty string. It is written only when <see cref="Host"/> is not empty.</value>
    /// <remarks>
    /// The setter percent-encodes characters that a password does not allow, including <c>@</c>, and keeps existing percent-encoded octets.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The value is <see langword="null"/>.</exception>
    public string Password
    {
        get => _password;
        set => _password = UriComponentEncoder.EscapeDisallowed(value, UriComponentKind.Password);
    }

    /// <summary>
    /// Gets or sets the path, in URI form.
    /// </summary>
    /// <value>The path; or an empty string. An empty path is kept empty, so a URI such as <c>magnet:?xt=...</c> is built without a <c>/</c>.</value>
    /// <remarks>
    /// The setter percent-encodes characters that a path does not allow, such as spaces, <c>?</c>, and <c>#</c>, and keeps <c>/</c> and existing percent-encoded octets. When <see cref="Host"/> is not empty and the path does not start with <c>/</c>, <see cref="Build"/> inserts one.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The value is <see langword="null"/>.</exception>
    public string Path
    {
        get => _path;
        set => _path = UriComponentEncoder.EscapeDisallowed(value, UriComponentKind.Path);
    }

    /// <summary>
    /// Gets the query parameters as decoded names and values.
    /// </summary>
    /// <remarks>
    /// The parameters are rendered by <see cref="UriParams.Render(StringBuilder)"/> when the URI is built. An empty collection produces no <c>?</c>.
    /// </remarks>
    public UriParams Query { get; } = [];

    /// <summary>
    /// Gets or sets the fragment without the leading <c>#</c>, in URI form.
    /// </summary>
    /// <value>The fragment; or an empty string when the URI has no fragment.</value>
    /// <remarks>
    /// The setter removes one leading <c>#</c>, percent-encodes characters that a fragment does not allow, and keeps existing percent-encoded octets.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The value is <see langword="null"/>.</exception>
    public string Fragment
    {
        get => _fragment;
        set
        {
            Check.NotNull(value);
            var fragment = value.Length > 0 && value[0] == '#' ? value.Substring(1) : value;
            _fragment = UriComponentEncoder.EscapeDisallowed(fragment, UriComponentKind.Fragment);
        }
    }

    /// <summary>
    /// Builds a <see cref="Uri"/> from the current components.
    /// </summary>
    /// <returns>
    /// An absolute URI when <see cref="Scheme"/> is not empty; otherwise, a relative reference. A relative reference with a host is a network-path reference such as <c>//example.com/path</c>.
    /// </returns>
    /// <exception cref="UriFormatException">The components do not form a valid URI, for example an <c>http</c> URI without a host.</exception>
    public Uri Build()
    {
        return new Uri(Compose(), _scheme.Length > 0 ? UriKind.Absolute : UriKind.Relative);
    }

    /// <summary>
    /// Returns the URI built from the current components in its escaped form.
    /// </summary>
    /// <returns><see cref="Uri.AbsoluteUri"/> for an absolute URI, or <see cref="Uri.OriginalString"/> for a relative reference.</returns>
    /// <exception cref="UriFormatException">The components do not form a valid URI.</exception>
    public override string ToString()
    {
        var uri = Build();
        return uri.IsAbsoluteUri ? uri.AbsoluteUri : uri.OriginalString;
    }

    /// <summary>
    /// Splits a URI reference into the part before the query, the query, and the fragment.
    /// </summary>
    /// <param name="uri">The URI reference to split.</param>
    /// <returns>
    /// The text before the first <c>?</c> or <c>#</c>; the text between the first <c>?</c> and the first <c>#</c>, without delimiters; and the text after the first <c>#</c>. A <c>?</c> inside the fragment does not start a query. Missing parts are empty strings.
    /// </returns>
    public static (string Path, string Query, string Fragment) SplitUri(string uri)
    {
        var fragmentIndex = uri.IndexOf('#');
        var pathAndQuery = fragmentIndex < 0 ? uri : uri[..fragmentIndex];
        var fragment = fragmentIndex < 0 ? "" : uri[(fragmentIndex + 1)..];

        var queryIndex = pathAndQuery.IndexOf('?');
        return queryIndex < 0
            ? (pathAndQuery, "", fragment)
            : (pathAndQuery[..queryIndex], pathAndQuery[(queryIndex + 1)..], fragment);
    }

    // Parses the part of a URI reference that follows the scheme: ["//" authority] path ["?" query] ["#" fragment].
    private void ParseReference(string reference, int defaultPort)
    {
        if (reference.StartsWith("//", StringComparison.Ordinal))
        {
            var authorityEnd = reference.IndexOfAny(AuthorityTerminators, 2);
            if (authorityEnd < 0)
                authorityEnd = reference.Length;

            ParseAuthority(reference.Substring(2, authorityEnd - 2), defaultPort);
            reference = reference.Substring(authorityEnd);
        }

        var (path, query, fragment) = SplitUri(reference);
        Path = path;
        Query.Add(UriParams.Parse(query));
        Fragment = fragment;
    }

    // Parses [userinfo "@"] host [":" port].
    private void ParseAuthority(string authority, int defaultPort)
    {
        var userInfoEnd = authority.LastIndexOf('@');
        if (userInfoEnd >= 0)
        {
            var userInfo = authority.Substring(0, userInfoEnd);
            var passwordStart = userInfo.IndexOf(':');
            UserName = passwordStart < 0 ? userInfo : userInfo.Substring(0, passwordStart);
            Password = passwordStart < 0 ? "" : userInfo.Substring(passwordStart + 1);
            authority = authority.Substring(userInfoEnd + 1);
        }

        var hostEnd = authority.Length > 0 && authority[0] == '[' ? authority.IndexOf(']') + 1 : 0;
        var portStart = authority.IndexOf(':', hostEnd);
        _host = portStart < 0 ? authority : authority.Substring(0, portStart);
        _port = portStart >= 0 && int.TryParse(authority.Substring(portStart + 1), out var port) ? port : defaultPort;
    }

    private string Compose()
    {
        return StringBuilder.Build(m =>
        {
            if (_scheme.Length > 0)
            {
                m.Append(_scheme);
                m.Append(':');
            }

            if (_host.Length > 0)
            {
                m.Append("//");
                if (_userName.Length > 0 || _password.Length > 0)
                {
                    m.Append(_userName);
                    if (_password.Length > 0)
                    {
                        m.Append(':');
                        m.Append(_password);
                    }
                    m.Append('@');
                }

                m.Append(_host);
                if (_port >= 0)
                {
                    m.Append(':');
                    m.Append(_port);
                }

                if (_path.Length > 0 && _path[0] != '/')
                    m.Append('/');
            }

            m.Append(_path);

            if (Query.IsNotEmpty())
            {
                m.Append('?');
                Query.Render(m);
            }

            if (_fragment.Length > 0)
            {
                m.Append('#');
                m.Append(_fragment);
            }
        });
    }
}
