using SlackNet.Blocks;

namespace FclEx.Slack;

public class MessageExtensionsTests
{
    [Fact]
    public void FluentBuilders_SetChannelAndBlocks_Test()
    {
        var divider = new DividerBlock();
        var message = new Message
        {
            Blocks = null,
        }
            .Channel("C123")
            .AddBlock(divider)
            .AddMarkdown("*hello*");

        Assert.Equal("C123", message.Channel);
        Assert.Equal(2, message.Blocks.Count);
        Assert.Same(divider, message.Blocks[0]);

        var section = Assert.IsType<SectionBlock>(message.Blocks[1]);
        var md = Assert.IsType<Markdown>(section.Text);
        Assert.Equal("*hello*", md.Text);
    }

    [Fact]
    public void InvalidArguments_Throw_Test()
    {
        Message nullMessage = null!;
        Assert.Throws<ArgumentNullException>(() => nullMessage.AddBlock(new DividerBlock()));
        Assert.Throws<ArgumentNullException>(() => nullMessage.AddMarkdown("x"));
        Assert.Throws<ArgumentNullException>(() => nullMessage.Channel("C1"));

        var message = new Message();
        Assert.Throws<ArgumentNullException>(() => message.AddBlock(null!));
        Assert.Throws<ArgumentNullException>(() => message.AddMarkdown(null!));
        Assert.Throws<ArgumentException>(() => message.AddMarkdown(string.Empty));
        Assert.Throws<ArgumentNullException>(() => message.Channel(null!));
        Assert.Throws<ArgumentException>(() => message.Channel(string.Empty));
    }
}
