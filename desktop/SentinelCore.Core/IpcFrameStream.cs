using System.Buffers.Binary;

namespace SentinelCore.Core;

// DESK-04C1: stream codec only. No pipe creation, connection, authentication or dispatch.
// Caller must serialize access and discard the channel on any error/cancellation.
public static class IpcFrameStream
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);

    private static async Task<byte[]> ReadFrameAsync(Stream stream, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(stream);
        var header = new byte[IpcContract.HeaderBytes];
        await stream.ReadExactlyAsync(header.AsMemory(), cancellation).ConfigureAwait(false);
        uint length = BinaryPrimitives.ReadUInt32LittleEndian(header);
        if (length == 0 || length > IpcContract.MaxPayloadBytes)
            throw new InvalidDataException("Invalid IPC frame length.");
        cancellation.ThrowIfCancellationRequested();
        var frame = new byte[IpcContract.HeaderBytes + (int)length];
        header.CopyTo(frame, 0);
        await stream.ReadExactlyAsync(frame.AsMemory(IpcContract.HeaderBytes), cancellation).ConfigureAwait(false);
        cancellation.ThrowIfCancellationRequested();
        return frame;
    }

    private static CancellationTokenSource OperationDeadline(CancellationToken cancellation)
    {
        var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        linked.CancelAfter(Deadline);
        return linked;
    }

    public static async Task<IpcRequest> ReadRequestAsync(Stream stream, CancellationToken cancellation = default)
    {
        using var deadline = OperationDeadline(cancellation);
        var frame = await ReadFrameAsync(stream, deadline.Token).ConfigureAwait(false);
        if (!IpcContract.TryDecodeRequest(frame, out var request, deadline.Token))
            throw new InvalidDataException("Invalid IPC request.");
        deadline.Token.ThrowIfCancellationRequested();
        return request;
    }

    public static async Task<IpcResponse> ReadResponseAsync(Stream stream, IpcRequest expected,
        CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(expected);
        using var deadline = OperationDeadline(cancellation);
        // Validate expected request before reading any peer bytes.
        _ = IpcContract.EncodeRequest(expected, deadline.Token);
        var frame = await ReadFrameAsync(stream, deadline.Token).ConfigureAwait(false);
        if (!IpcContract.TryDecodeResponse(frame, out var response, deadline.Token) ||
            !IpcContract.Matches(expected, response))
            throw new InvalidDataException("Invalid IPC response or correlation.");
        deadline.Token.ThrowIfCancellationRequested();
        return response;
    }

    public static async Task WriteRequestAsync(Stream stream, IpcRequest request,
        CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var deadline = OperationDeadline(cancellation);
        var frame = IpcContract.EncodeRequest(request, deadline.Token);
        await stream.WriteAsync(frame.AsMemory(), deadline.Token).ConfigureAwait(false);
        deadline.Token.ThrowIfCancellationRequested();
    }

    public static async Task WriteResponseAsync(Stream stream, IpcResponse response,
        CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var deadline = OperationDeadline(cancellation);
        var frame = IpcContract.EncodeResponse(response, deadline.Token);
        await stream.WriteAsync(frame.AsMemory(), deadline.Token).ConfigureAwait(false);
        deadline.Token.ThrowIfCancellationRequested();
    }
}
