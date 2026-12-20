namespace FclEx.Serilog;

/// <summary>
/// Options for configuring the Slack sink in Serilog. <br/>
/// This class allows customization of member names for various log event properties, such as timestamp, message, log level, exception, application, and source context. <br/>
/// It also provides an option to specify a deduplication window to suppress identical rendered log messages across batches.
/// </summary>
public class SlackSinkOptions
{
    /// <summary>
    /// The UTC timestamp member name, defaulting to @t. An empty name omits the timestamp.
    /// </summary>
    public string UtcTimeName { get; set; } = "@t";
    /// <summary>
    /// The rendered message member name, defaulting to @m. An empty name omits the message.
    /// </summary>
    public string MessageName { get; set; } = "@m";
    /// <summary>
    /// The event level member name, defaulting to @l. An empty name omits the level.
    /// </summary>
    public string LogLevelName { get; set; } = "@l";
    /// <summary>
    /// The exception member name, defaulting to @x. An empty name omits exception formatting and output.
    /// </summary>
    public string ExceptionName { get; set; } = "@x";
    /// <summary>
    /// The application member name, defaulting to @a. An empty name omits the application.
    /// </summary>
    public string ApplicationName { get; set; } = "@a";
    /// <summary>
    /// The source context member name, defaulting to @s. An empty name omits the source context.
    /// </summary>
    public string SourceContextName { get; set; } = "@s";
    /// <summary>
    /// Sliding window during which identical rendered log messages (ignoring timestamp) are suppressed across batches.
    /// </summary>
    public TimeSpan? DeduplicationWindow { get; set; } = null;

    public static readonly SlackSinkOptions Default = new();
}