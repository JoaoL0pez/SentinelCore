using System.Buffers.Binary;
using SentinelCore.Core;

namespace SentinelCore.ReadTests;

internal static class IpcLabTests
{
    // Force fragmented reads without involving a real pipe or the Windows security token.
    private sealed class FragmentedStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            base.ReadAsync(buffer[..Math.Min(1, buffer.Length)], cancellationToken);
    }

    private sealed class CancellingStream(CancellationTokenSource source) : MemoryStream
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            source.Cancel();
            return ValueTask.FromCanceled<int>(cancellationToken);
        }
    }

    private static async Task<bool> Throws<T>(Func<Task> action) where T : Exception
    {
        try { await action(); return false; }
        catch (T) { return true; }
    }

    public static async Task RunAsync()
    {
        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("FAIL: " + name);
            Console.WriteLine($"PASS: {++count:00}/10 {name}");
        }
        var client = new IpcLabPeerIdentity("S-1-5-21-100-200-300-1001", "S-1-5-5-1-2", 1, 100,
            Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var server = client with { ProcessId = 101, InstanceTag = Guid.Parse("22222222-2222-2222-2222-222222222222") };
        static IpcLabPeerEvidence Good(IpcLabPeerIdentity identity) => new(identity, true, true, true, true, true);
        var c = Good(client); var s = Good(server);
        bool Allows(IpcLabPeerEvidence? observedClient, IpcLabPeerEvidence? observedServer) =>
            IpcLabIdentityPolicy.AllowsSimulatedExchange(client, server, observedClient, observedServer);
        Check(Allows(c, s) && !Allows(null, s) && !Allows(c, null) && !Allows(s, c), "both fixture peers required and direction bound");
        Check(!Allows(c with { Identity = client with { UserSid = "S-1-5-21-100-200-300-1002" } }, s) &&
            !Allows(c, s with { Identity = server with { LogonSid = "S-1-5-5-1-3" } }) &&
            !Allows(c with { Identity = client with { SessionId = 2 } }, s), "wrong user logon or session denied");
        Check(!Allows(c, s with { Identity = server with { ProcessId = 999 } }) &&
            !Allows(c, s with { Identity = server with { InstanceTag = client.InstanceTag } }) &&
            !IpcLabIdentityPolicy.AllowsSimulatedExchange(client, client, c, c), "wrong process and reused fixture instance denied");
        Check(!Allows(c with { LocalConnection = false }, s) && !Allows(c, s with { LocalConnection = null }) &&
            !Allows(c with { TokenVerified = false }, s) && !Allows(c, s with { TokenVerified = null }) &&
            !Allows(c with { ProcessBindingVerified = null }, s) && !Allows(c, s with { ChannelAclVerified = false }) &&
            !Allows(c with { NonElevated = false }, s) && !Allows(c, s with { NonElevated = null }), "missing or failed evidence denies exchange");
        var bad = client with { LogonSid = "S-1-5-05-1-2" };
        var wrongSession = server with { SessionId = 2 };
        Check(!IpcLabIdentityPolicy.AllowsSimulatedExchange(bad, server, Good(bad), s) &&
            !IpcLabIdentityPolicy.AllowsSimulatedExchange(client, wrongSession, c, Good(wrongSession)) &&
            !IpcLabIdentityPolicy.AllowsSimulatedExchange(client with { SessionId = 0 }, server, c, s), "invalid expectation and session zero denied");

        var request = new IpcRequest(Guid.Parse("f2bcac47-90bd-4cf7-8418-3e1c23456789"), IpcOperation.GetStatus);
        var response = IpcContract.Simulate(request);
        var frame = IpcContract.EncodeRequest(request);
        using var fragmented = new FragmentedStream(frame.Concat(frame).ToArray());
        Check(await IpcFrameStream.ReadRequestAsync(fragmented) == request &&
            fragmented.Position == frame.Length && await IpcFrameStream.ReadRequestAsync(fragmented) == request &&
            fragmented.Position == frame.Length * 2, "fragmented and consecutive stream frames read exactly");
        byte[] big = new byte[8]; BinaryPrimitives.WriteUInt32LittleEndian(big, 4097);
        using var oversized = new MemoryStream(big);
        using var zero = new MemoryStream(new byte[8]);
        Check(await Throws<InvalidDataException>(() => IpcFrameStream.ReadRequestAsync(oversized)) && oversized.Position == 4 &&
            await Throws<InvalidDataException>(() => IpcFrameStream.ReadRequestAsync(zero)) && zero.Position == 4,
            "length rejected before payload read");
        using var shortHeader = new MemoryStream(frame[..3]);
        using var shortBody = new MemoryStream(frame[..^1]);
        using var wrongKind = new MemoryStream(IpcContract.EncodeResponse(response));
        Check(await Throws<EndOfStreamException>(() => IpcFrameStream.ReadRequestAsync(shortHeader)) &&
            await Throws<EndOfStreamException>(() => IpcFrameStream.ReadRequestAsync(shortBody)) &&
            await Throws<InvalidDataException>(() => IpcFrameStream.ReadRequestAsync(wrongKind)), "truncated and wrong-direction frames rejected");
        using var output = new MemoryStream();
        await IpcFrameStream.WriteRequestAsync(output, request);
        bool requestWritten = output.ToArray().SequenceEqual(frame);
        output.SetLength(0); output.Position = 0;
        await IpcFrameStream.WriteResponseAsync(output, response);
        output.Position = 0;
        bool matches = await IpcFrameStream.ReadResponseAsync(output, request) == response;
        output.Position = 0;
        Check(requestWritten && matches && await Throws<InvalidDataException>(() => IpcFrameStream.ReadResponseAsync(output,
            request with { Operation = IpcOperation.GetCapabilities })), "typed writes and response correlation");
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        using var unused = new MemoryStream(frame);
        using var midRead = new CancellationTokenSource(); using var cancels = new CancellingStream(midRead);
        Check(await Throws<OperationCanceledException>(() => IpcFrameStream.ReadRequestAsync(unused, cancelled.Token)) && unused.Position == 0 &&
            await Throws<OperationCanceledException>(() => IpcFrameStream.ReadRequestAsync(cancels, midRead.Token)), "cancellation before and during stream read");
        if (count != 10) throw new Exception("Unexpected lab test count.");
        Console.WriteLine("DESK-04C1 lab: 10 tests passed.");
    }
}
