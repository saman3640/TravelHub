using System.Net;
using System.Net.Sockets;
using SocketLab;

// A small TCP demonstration on loopback:
//   1. The server reads length-prefixed frames, even when they arrive in pieces.
//   2. The client sends three frames in one Write and then half a frame, to prove
//      that a message boundary is not a read boundary.
// Run it with: dotnet run --project src/Labs/SocketLab

var listener = new TcpListener(IPAddress.Loopback, 0);
listener.Start();
var port = ((IPEndPoint)listener.LocalEndpoint).Port;

Console.WriteLine($"SocketLab listening on 127.0.0.1:{port}");

var serverTask = Task.Run(async () =>
{
    using var client = await listener.AcceptTcpClientAsync();
    await using var stream = client.GetStream();

    var buffer = new byte[4096];
    var pending = new List<byte>();
    var received = 0;

    while (received < 3)
    {
        var read = await stream.ReadAsync(buffer);
        if (read == 0)
        {
            break;
        }

        pending.AddRange(buffer.AsSpan(0, read));
        var messages = LengthPrefixedProtocol.Decode(pending.ToArray(), out var remainder);
        pending = remainder.ToArray().ToList();

        foreach (var message in messages)
        {
            received++;
            Console.WriteLine($"[server] frame {received}: {message}");
        }
    }

    var reply = LengthPrefixedProtocol.Encode($"received {received} frames");
    await stream.WriteAsync(reply);
});

using var client = new TcpClient();
await client.ConnectAsync(IPAddress.Loopback, port);
await using var clientStream = client.GetStream();

var batch = LengthPrefixedProtocol.Encode("hello")
    .Concat(LengthPrefixedProtocol.Encode("second frame"))
    .Concat(LengthPrefixedProtocol.Encode("third frame"))
    .ToArray();

// Three frames in one write: the server must split them by length, not by read.
await clientStream.WriteAsync(batch);

await serverTask;

var responseBuffer = new byte[256];
var responseBytes = await clientStream.ReadAsync(responseBuffer);
var decoded = LengthPrefixedProtocol.Decode(responseBuffer.AsSpan(0, responseBytes), out _);

Console.WriteLine($"[client] {string.Join(' ', decoded)}");

listener.Stop();
