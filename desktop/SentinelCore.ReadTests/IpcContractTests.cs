using System.Buffers.Binary;
using System.Text;
using SentinelCore.Core;

namespace SentinelCore.ReadTests;

internal static class IpcContractTests
{
    public static void Run()
    {
        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("FAIL: " + name);
            Console.WriteLine($"PASS: {++count:00}/10 {name}");
        }
        static byte[] Raw(string json) => RawBytes(Encoding.UTF8.GetBytes(json));
        static byte[] RawBytes(byte[] payload)
        {
            byte[] frame = new byte[4 + payload.Length];
            BinaryPrimitives.WriteUInt32LittleEndian(frame, (uint)payload.Length);
            payload.CopyTo(frame, 4);
            return frame;
        }
        static bool BadRequest(byte[] frame) =>
            !IpcContract.TryDecodeRequest(frame, out var request) && request is null;
        static bool BadResponse(byte[] frame) =>
            !IpcContract.TryDecodeResponse(frame, out var response) && response is null;
        static bool Throws<T>(Action action) where T : Exception
        {
            try { action(); return false; }
            catch (T) { return true; }
        }

        var id = Guid.Parse("f2bcac47-90bd-4cf7-8418-3e1c23456789");
        var request = new IpcRequest(id, IpcOperation.GetStatus);
        var frame = IpcContract.EncodeRequest(request);
        var json = Encoding.UTF8.GetString(frame, 4, frame.Length - 4);
        var response = IpcContract.Simulate(request);
        var reply = IpcContract.EncodeResponse(response);
        var replyJson = Encoding.UTF8.GetString(reply, 4, reply.Length - 4);
        var capabilities = request with { Operation = IpcOperation.GetCapabilities };

        Check(BinaryPrimitives.ReadUInt32LittleEndian(frame) == frame.Length - 4 &&
            IpcContract.TryDecodeRequest(frame, out var parsed) && parsed == request &&
            IpcContract.TryDecodeRequest(IpcContract.EncodeRequest(capabilities), out var parsedCap) &&
            parsedCap == capabilities, "version one typed requests and framing");

        Check(IpcContract.TryDecodeResponse(reply, out var parsedReply) && parsedReply == response &&
            IpcContract.Matches(request, response) &&
            response.Status == IpcResponseStatus.Simulated &&
            Enum.GetValues<IpcResponseStatus>().All(status =>
                IpcContract.TryDecodeResponse(IpcContract.EncodeResponse(response with { Status = status }),
                    out var decoded) && decoded.Status == status),
            "typed correlated simulated response and fixed statuses");

        Check(BadRequest(Raw(json.Replace("\"version\":1", "\"version\":2"))) &&
            BadRequest(Raw(json.Replace("\"version\":1", "\"version\":\"1\""))) &&
            BadRequest(Raw(json.Replace("\"version\":1", "\"version\":1.0"))) &&
            BadRequest(Raw(json.Replace("\"version\":1", "\"Version\":1"))) &&
            BadRequest(Raw(json.Replace("\"version\":1,", ""))),
            "unsupported missing and wrong-type versions rejected");

        Check(BadRequest(Raw(json.Replace("getStatus", "runCommand"))) &&
            BadRequest(Raw(json.Replace("getStatus", "GetStatus"))) &&
            BadRequest(Raw(json.Replace("\"getStatus\"", "1"))) &&
            BadRequest(Raw(json[..^1] + ",\"script\":\"ignored\"}")) &&
            BadRequest(Raw(json[..^1] + ",\"payload\":{}}")) &&
            Throws<ArgumentException>(() => IpcContract.EncodeRequest(request with { Operation = (IpcOperation)99 })) &&
            Throws<ArgumentException>(() => IpcContract.Simulate(request with { Operation = (IpcOperation)99 })),
            "unknown operations parameters and invalid enum denied");

        Check(BadRequest(Raw(json[..^1] + ",\"operation\":\"getStatus\"}")) &&
            BadRequest(Raw(json[..^1] + ",\"oper\\u0061tion\":\"getStatus\"}")) &&
            BadRequest(Raw(json.Replace("operation", "Operation"))) &&
            BadRequest(Raw(json.Replace(id.ToString("D"), Guid.Empty.ToString("D")))) &&
            BadRequest(Raw(json.Replace(id.ToString("D"), id.ToString("N")))) &&
            BadRequest(Raw(json.Replace(id.ToString("D"), id.ToString("D").ToUpperInvariant()))) &&
            Throws<ArgumentException>(() => IpcContract.EncodeRequest(request with { RequestId = Guid.Empty })),
            "duplicate fields and noncanonical request IDs rejected");

        var forgedLength = (byte[])frame.Clone();
        BinaryPrimitives.WriteUInt32LittleEndian(forgedLength, uint.MaxValue);
        var exact = Raw(json.PadRight(IpcContract.MaxPayloadBytes));
        Check(BadRequest([]) && BadRequest(frame[..3]) && BadRequest(frame[..^1]) &&
            BadRequest([..frame, ..frame]) && BadRequest(forgedLength) &&
            BadRequest(new byte[4]) &&
            IpcContract.TryDecodeRequest(exact, out var boundary) && boundary == request &&
            BadRequest(Raw(json.PadRight(IpcContract.MaxPayloadBytes + 1))),
            "frame truncation concatenation and size boundaries");

        var invalidUtf8 = Encoding.UTF8.GetBytes(json);
        invalidUtf8[Array.IndexOf(invalidUtf8, (byte)'g')] = 0xff;
        Check(BadRequest(RawBytes(invalidUtf8)) && BadRequest(Raw("{")) &&
            BadRequest(Raw("[]")) && BadRequest(Raw(json[..^1] + ",}")) &&
            BadRequest(Raw(json + "{}")) && BadRequest(Raw("/*comment*/" + json)),
            "malformed UTF8 JSON trailing tokens and comments rejected");

        Check(BadRequest(reply) && BadResponse(frame) &&
            BadResponse(Raw(replyJson.Replace("simulated", "success"))) &&
            BadResponse(Raw(replyJson.Replace("\"status\":\"simulated\"", "\"status\":null"))) &&
            BadResponse(Raw(replyJson.Replace(",\"status\":\"simulated\"", ""))) &&
            BadResponse(Raw(replyJson[..^1] + ",\"status\":\"simulated\"}")) &&
            Throws<ArgumentException>(() => IpcContract.EncodeResponse(response with { Status = (IpcResponseStatus)99 })),
            "request response separation and closed response status");

        Check(!IpcContract.Matches(request, response with { RequestId = Guid.NewGuid() }) &&
            !IpcContract.Matches(request, response with { Operation = IpcOperation.GetCapabilities }) &&
            !IpcContract.Matches(request, response with { Status = (IpcResponseStatus)99 }) &&
            IpcContract.Simulate(capabilities).Status == IpcResponseStatus.Simulated,
            "correlation mismatch denied and simulation only");

        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        Check(Throws<OperationCanceledException>(() => IpcContract.EncodeRequest(request, cancelled.Token)) &&
            Throws<OperationCanceledException>(() => IpcContract.EncodeResponse(response, cancelled.Token)) &&
            Throws<OperationCanceledException>(() => IpcContract.TryDecodeRequest(frame, out _, cancelled.Token)) &&
            Throws<OperationCanceledException>(() => IpcContract.TryDecodeResponse(reply, out _, cancelled.Token)) &&
            Throws<OperationCanceledException>(() => IpcContract.Simulate(request, cancelled.Token)),
            "cancellation before processing");
        if (count != 10) throw new Exception("Incomplete IPC ledger.");
        Console.WriteLine("DESK-04B IPC: 10 tests passed.");
    }
}
