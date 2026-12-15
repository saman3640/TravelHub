using SocketLab;

namespace SocketLab.UnitTests;

/// <summary>
/// TCP gives bytes, not messages. These tests pin the three cases that break a naive
/// reader: several frames in one read, one frame split across reads, and a bad length.
/// </summary>
public sealed class LengthPrefixedProtocolTests
{
    [Fact]
    public void Given_a_message_When_it_is_encoded_and_decoded_Then_it_is_the_same()
    {
        var frame = LengthPrefixedProtocol.Encode("سلام TravelHub");

        var messages = LengthPrefixedProtocol.Decode(frame, out var remainder);

        Assert.Equal("سلام TravelHub", Assert.Single(messages));
        Assert.True(remainder.IsEmpty);
    }

    [Fact]
    public void Given_three_frames_in_one_read_When_they_are_decoded_Then_all_three_come_out()
    {
        var buffer = LengthPrefixedProtocol.Encode("one")
            .Concat(LengthPrefixedProtocol.Encode("two"))
            .Concat(LengthPrefixedProtocol.Encode("three"))
            .ToArray();

        var messages = LengthPrefixedProtocol.Decode(buffer, out var remainder);

        Assert.Equal(["one", "two", "three"], messages);
        Assert.True(remainder.IsEmpty);
    }

    [Fact]
    public void Given_a_partial_frame_When_it_is_decoded_Then_it_waits_in_the_remainder()
    {
        var frame = LengthPrefixedProtocol.Encode("complete message");
        var half = frame.AsSpan(0, frame.Length / 2);
        var split = frame.Length / 2;

        var first = LengthPrefixedProtocol.Decode(half, out var remainder);

        Assert.Empty(first);
        Assert.Equal(frame.Length / 2, remainder.Length);

        // The next read appends the rest and the frame becomes complete.
        var combined = remainder.ToArray().Concat(frame.AsSpan(split).ToArray()).ToArray();
        var second = LengthPrefixedProtocol.Decode(combined, out var rest);

        Assert.Equal("complete message", Assert.Single(second));
        Assert.True(rest.IsEmpty);
    }

    [Fact]
    public void Given_a_negative_length_When_it_is_decoded_Then_it_is_rejected()
    {
        var frame = new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0x00 };

        Assert.Throws<InvalidDataException>(() => LengthPrefixedProtocol.Decode(frame, out _));
    }

    [Fact]
    public void Given_a_message_over_the_limit_When_it_is_encoded_Then_it_is_rejected()
    {
        var huge = new string('x', LengthPrefixedProtocol.MaxPayloadBytes + 1);

        Assert.Throws<ArgumentException>(() => LengthPrefixedProtocol.Encode(huge));
    }
}
