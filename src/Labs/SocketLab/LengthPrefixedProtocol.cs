using System.Buffers.Binary;

namespace SocketLab;

/// <summary>
/// A length-prefixed frame: 4 bytes of big-endian length, then that many bytes of UTF-8.
/// TCP is a stream, not a message queue: one read can hold half a message, or three
/// messages. The length prefix is what turns bytes back into messages.
/// </summary>
public static class LengthPrefixedProtocol
{
    public const int HeaderBytes = 4;
    public const int MaxPayloadBytes = 1024 * 1024;

    public static byte[] Encode(string message)
    {
        ArgumentNullException.ThrowIfNull(message);

        var payload = System.Text.Encoding.UTF8.GetBytes(message);

        if (payload.Length > MaxPayloadBytes)
        {
            throw new ArgumentException($"A frame may not exceed {MaxPayloadBytes} bytes.", nameof(message));
        }

        var frame = new byte[HeaderBytes + payload.Length];
        BinaryPrimitives.WriteInt32BigEndian(frame, payload.Length);
        payload.CopyTo(frame, HeaderBytes);

        return frame;
    }

    /// <summary>
    /// Reads as many complete frames as the buffer holds and leaves the remainder for the
    /// next read. A frame that is not complete yet is not an error.
    /// </summary>
    public static IReadOnlyList<string> Decode(ReadOnlySpan<byte> buffer, out ReadOnlySpan<byte> remainder)
    {
        var messages = new List<string>();
        var offset = 0;

        while (buffer.Length - offset >= HeaderBytes)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(buffer[offset..]);

            if (length < 0 || length > MaxPayloadBytes)
            {
                throw new InvalidDataException($"Frame length {length} is outside the allowed range.");
            }

            if (buffer.Length - offset - HeaderBytes < length)
            {
                break;
            }

            var payload = buffer.Slice(offset + HeaderBytes, length);
            messages.Add(System.Text.Encoding.UTF8.GetString(payload));
            offset += HeaderBytes + length;
        }

        remainder = buffer[offset..];

        return messages;
    }
}
