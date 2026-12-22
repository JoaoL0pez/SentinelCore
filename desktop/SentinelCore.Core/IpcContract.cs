using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;

namespace SentinelCore.Core;

public enum IpcOperation { GetStatus, GetCapabilities }
public enum IpcResponseStatus { Simulated, Unavailable, Cancelled, Rejected }

public sealed record IpcRequest(Guid RequestId, IpcOperation Operation);
public sealed record IpcResponse(Guid RequestId, IpcOperation Operation, IpcResponseStatus Status);

// DESK-04B: one complete frame in memory. No pipe, identity, execution or privilege.
public static class IpcContract
{
    public const int Version = 1;
    public const int HeaderBytes = 4;
    public const int MaxPayloadBytes = 4096;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    private static string? OperationName(IpcOperation value) => value switch
    {
        IpcOperation.GetStatus => "getStatus",
        IpcOperation.GetCapabilities => "getCapabilities",
        _ => null
    };
    private static IpcOperation? OperationValue(string? value) => value switch
    {
        "getStatus" => IpcOperation.GetStatus,
        "getCapabilities" => IpcOperation.GetCapabilities,
        _ => null
    };
    private static string? StatusName(IpcResponseStatus value) => value switch
    {
        IpcResponseStatus.Simulated => "simulated",
        IpcResponseStatus.Unavailable => "unavailable",
        IpcResponseStatus.Cancelled => "cancelled",
        IpcResponseStatus.Rejected => "rejected",
        _ => null
    };
    private static IpcResponseStatus? StatusValue(string? value) => value switch
    {
        "simulated" => IpcResponseStatus.Simulated,
        "unavailable" => IpcResponseStatus.Unavailable,
        "cancelled" => IpcResponseStatus.Cancelled,
        "rejected" => IpcResponseStatus.Rejected,
        _ => null
    };

    private static byte[] Frame(byte[] payload, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        if (payload.Length == 0 || payload.Length > MaxPayloadBytes)
            throw new ArgumentException("Invalid IPC payload length.");
        var frame = new byte[HeaderBytes + payload.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(frame.AsSpan(0, HeaderBytes), (uint)payload.Length);
        payload.CopyTo(frame, HeaderBytes);
        cancellation.ThrowIfCancellationRequested();
        return frame;
    }

    public static byte[] EncodeRequest(IpcRequest request, CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(request);
        var operation = OperationName(request.Operation);
        if (request.RequestId == Guid.Empty || operation is null)
            throw new ArgumentException("Invalid IPC request.");
        return Frame(JsonSerializer.SerializeToUtf8Bytes(new
        {
            version = Version, kind = "request", requestId = request.RequestId.ToString("D"), operation
        }), cancellation);
    }

    public static byte[] EncodeResponse(IpcResponse response, CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(response);
        var operation = OperationName(response.Operation);
        var status = StatusName(response.Status);
        if (response.RequestId == Guid.Empty || operation is null || status is null)
            throw new ArgumentException("Invalid IPC response.");
        return Frame(JsonSerializer.SerializeToUtf8Bytes(new
        {
            version = Version, kind = "response", requestId = response.RequestId.ToString("D"), operation, status
        }), cancellation);
    }

    private static bool ReadEnvelope(ReadOnlyMemory<byte> frame, bool response,
        out Guid id, out IpcOperation operation, out IpcResponseStatus status,
        CancellationToken cancellation)
    {
        id = default; operation = default; status = default;
        cancellation.ThrowIfCancellationRequested();
        if (frame.Length <= HeaderBytes || frame.Length > HeaderBytes + MaxPayloadBytes)
            return false;
        uint size = BinaryPrimitives.ReadUInt32LittleEndian(frame.Span[..HeaderBytes]);
        if (size == 0 || size > MaxPayloadBytes || size != (uint)(frame.Length - HeaderBytes))
            return false;
        var payload = frame[HeaderBytes..];
        try
        {
            // Reject malformed UTF-8 even if a JSON implementation decodes it lazily.
            StrictUtf8.GetCharCount(payload.Span);
            using var document = JsonDocument.Parse(payload, new JsonDocumentOptions
            {
                AllowTrailingCommas = false, CommentHandling = JsonCommentHandling.Disallow, MaxDepth = 4
            });
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return false;
            var fields = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                cancellation.ThrowIfCancellationRequested();
                if (!fields.TryAdd(property.Name, property.Value) || fields.Count > (response ? 5 : 4))
                    return false;
            }

            string? ReadString(string name) =>
                fields.TryGetValue(name, out var value) && value.ValueKind == JsonValueKind.String
                    ? value.GetString() : null;

            if (fields.Count != (response ? 5 : 4) ||
                !fields.TryGetValue("version", out var version) ||
                version.ValueKind != JsonValueKind.Number || version.GetRawText() != "1" ||
                ReadString("kind") != (response ? "response" : "request"))
                return false;
            var idText = ReadString("requestId");
            if (!Guid.TryParseExact(idText, "D", out var parsedId) || parsedId == Guid.Empty ||
                idText != parsedId.ToString("D"))
                return false;
            var parsedOperation = OperationValue(ReadString("operation"));
            if (parsedOperation is null)
                return false;
            var parsedStatus = response ? StatusValue(ReadString("status")) : IpcResponseStatus.Simulated;
            if (parsedStatus is null)
                return false;
            cancellation.ThrowIfCancellationRequested();
            id = parsedId; operation = parsedOperation.Value; status = parsedStatus.Value;
            return true;
        }
        catch (JsonException) { return false; }
        catch (DecoderFallbackException) { return false; }
        catch (InvalidOperationException) { return false; } // Invalid JSON string/Unicode access.
    }

    public static bool TryDecodeRequest(ReadOnlyMemory<byte> frame,
        [NotNullWhen(true)] out IpcRequest? request, CancellationToken cancellation = default)
    {
        request = null;
        if (!ReadEnvelope(frame, false, out var id, out var operation, out _, cancellation))
            return false;
        request = new IpcRequest(id, operation);
        return true;
    }

    public static bool TryDecodeResponse(ReadOnlyMemory<byte> frame,
        [NotNullWhen(true)] out IpcResponse? response, CancellationToken cancellation = default)
    {
        response = null;
        if (!ReadEnvelope(frame, true, out var id, out var operation, out var status, cancellation))
            return false;
        response = new IpcResponse(id, operation, status);
        return true;
    }

    // Correlation is not authentication and does not implement replay prevention.
    public static bool Matches(IpcRequest request, IpcResponse response) =>
        request.RequestId != Guid.Empty && OperationName(request.Operation) is not null &&
        StatusName(response.Status) is not null && request.RequestId == response.RequestId &&
        request.Operation == response.Operation;

    // Only a fixture response: no real collector, authorization or dispatch.
    public static IpcResponse Simulate(IpcRequest request, CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(request);
        if (request.RequestId == Guid.Empty || OperationName(request.Operation) is null)
            throw new ArgumentException("Invalid IPC request.");
        return new IpcResponse(request.RequestId, request.Operation, IpcResponseStatus.Simulated);
    }
}
