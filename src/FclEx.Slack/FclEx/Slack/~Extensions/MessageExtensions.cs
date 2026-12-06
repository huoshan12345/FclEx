using SlackNet.Blocks;
using SlackNet.WebApi;

namespace FclEx.Slack;

/// <summary>
/// Fluent builder extensions for <see cref="Message"/>.
/// </summary>
public static class MessageExtensions
{
    /// <summary>
    /// Appends <paramref name="block"/> to <see cref="Message.Blocks"/>, initializing the collection if it is <see langword="null"/>.
    /// </summary>
    /// <param name="message">The target message.</param>
    /// <param name="block">The Block Kit block to append.</param>
    /// <returns>The same <see cref="Message"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="message"/> or <paramref name="block"/> is <see langword="null"/>.</exception>
    public static Message AddBlock(this Message message, Block block)
    {
        Check.NotNull(message);
        Check.NotNull(block);

        message.Blocks ??= [];
        message.Blocks.Add(block);
        return message;
    }

    /// <summary>
    /// Appends a <see cref="SectionBlock"/> containing mrkdwn <paramref name="text"/> to <paramref name="message"/>.
    /// </summary>
    /// <param name="message">The target message.</param>
    /// <param name="text">The non-empty mrkdwn text for the section block.</param>
    /// <returns>The same <see cref="Message"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="message"/> or <paramref name="text"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="text"/> is empty.</exception>
    public static Message AddMarkdown(this Message message, string text)
    {
        Check.NotNull(message);
        Check.NotEmpty(text);

        return message.AddBlock(new SectionBlock
        {
            Text = new Markdown { Text = text },
        });
    }

    /// <summary>
    /// Sets the target channel, private group, or IM channel on <paramref name="message"/>.
    /// </summary>
    /// <param name="message">The target message.</param>
    /// <param name="channel">The encoded channel ID or channel name.</param>
    /// <returns>The same <see cref="Message"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="message"/> or <paramref name="channel"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="channel"/> is empty.</exception>
    public static Message Channel(this Message message, string channel)
    {
        Check.NotNull(message);
        Check.NotEmpty(channel);

        message.Channel = channel;
        return message;
    }
}
