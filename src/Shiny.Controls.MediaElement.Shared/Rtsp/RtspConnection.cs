using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace Shiny.Controls.Media.Rtsp;

/// <summary>Called on the read loop for each RTP or RTCP packet interleaved on the RTSP connection (RFC 2326 10.12).</summary>
delegate void InterleavedPacketHandler(int channel, ReadOnlySpan<byte> packet);


/// <summary>
/// One RTSP connection over TCP (or TLS for <c>rtsps://</c>): sends requests, matches responses by <c>CSeq</c>, and
/// hands the <c>$</c>-framed RTP packets that share the socket after <c>PLAY</c> to <see cref="Interleaved"/>.
/// </summary>
/// <remarks>
/// One read loop owns the socket from the moment it connects, so a keep-alive response that arrives between two video
/// packets is matched to its request rather than read as video.
/// </remarks>
sealed class RtspConnection : IAsyncDisposable
{
    const int MaxHeaderBytes = 64 * 1024;

    readonly TcpClient tcp;
    readonly Stream stream;
    readonly ConcurrentDictionary<int, TaskCompletionSource<RtspMessage>> pending = new();
    readonly SemaphoreSlim writeLock = new(1, 1);
    readonly CancellationTokenSource readCts = new();
    readonly string userAgent;
    byte[] buffer = new byte[128 * 1024];
    int start;
    int end;
    int cseq;
    Task? readLoop;
    volatile bool closed;

    RtspConnection(TcpClient tcp, Stream stream, string userAgent)
    {
        this.tcp = tcp;
        this.stream = stream;
        this.userAgent = userAgent;
    }

    /// <summary>Raised on the read loop for every interleaved packet.</summary>
    public InterleavedPacketHandler? Interleaved { get; set; }

    /// <summary>Raised once when the connection drops or the read loop fails. Not raised by <see cref="DisposeAsync"/>.</summary>
    public event Action<Exception>? Closed;

    /// <summary>The <c>Session</c> id to send with every request after <c>SETUP</c>.</summary>
    public string? Session { get; set; }

    /// <summary>Supplies the <c>Authorization</c> header for a method and URI, once a challenge has been answered.</summary>
    public RtspAuthenticator? Authenticator { get; set; }

    public static async Task<RtspConnection> ConnectAsync(Uri uri, string userAgent, TimeSpan timeout, CancellationToken ct)
    {
        var secure = String.Equals(uri.Scheme, "rtsps", StringComparison.OrdinalIgnoreCase);
        var port = uri.IsDefaultPort || uri.Port <= 0 ? (secure ? 322 : 554) : uri.Port;
        var tcp = new TcpClient { NoDelay = true };

        try
        {
            using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            connectCts.CancelAfter(timeout);
            await tcp.ConnectAsync(uri.Host, port, connectCts.Token).ConfigureAwait(false);

            Stream stream = tcp.GetStream();
            if (secure)
            {
                var ssl = new SslStream(stream, false);
                await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = uri.Host }, connectCts.Token).ConfigureAwait(false);
                stream = ssl;
            }

            var connection = new RtspConnection(tcp, stream, userAgent);
            connection.readLoop = Task.Run(connection.ReadLoopAsync, CancellationToken.None);
            return connection;
        }
        catch
        {
            tcp.Dispose();
            throw;
        }
    }

    /// <summary>Send a request and wait for its response.</summary>
    public async Task<RtspMessage> SendAsync(string method, string url, IEnumerable<KeyValuePair<string, string>>? headers, TimeSpan timeout, CancellationToken ct)
    {
        ObjectDisposedException.ThrowIf(this.closed, this);

        var sequence = Interlocked.Increment(ref this.cseq);
        var completion = new TaskCompletionSource<RtspMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        this.pending[sequence] = completion;

        var request = new StringBuilder();
        request.Append(CultureInfo.InvariantCulture, $"{method} {url} RTSP/1.0\r\n");
        request.Append(CultureInfo.InvariantCulture, $"CSeq: {sequence}\r\n");
        request.Append(CultureInfo.InvariantCulture, $"User-Agent: {this.userAgent}\r\n");

        if (this.Session is not null)
            request.Append(CultureInfo.InvariantCulture, $"Session: {this.Session}\r\n");

        if (this.Authenticator is not null)
            request.Append(CultureInfo.InvariantCulture, $"Authorization: {this.Authenticator.GetAuthorization(method, url)}\r\n");

        foreach (var header in headers ?? [])
            request.Append(CultureInfo.InvariantCulture, $"{header.Key}: {header.Value}\r\n");

        request.Append("\r\n");

        try
        {
            await this.WriteAsync(Encoding.ASCII.GetBytes(request.ToString()), ct).ConfigureAwait(false);

            using var waitCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            waitCts.CancelAfter(timeout);
            using var registration = waitCts.Token.Register(() => completion.TrySetCanceled());

            try
            {
                return await completion.Task.ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new TimeoutException($"The RTSP server did not answer {method} within {timeout.TotalSeconds:0} seconds.");
            }
        }
        finally
        {
            this.pending.TryRemove(sequence, out _);
        }
    }

    async Task WriteAsync(byte[] data, CancellationToken ct)
    {
        await this.writeLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await this.stream.WriteAsync(data, ct).ConfigureAwait(false);
            await this.stream.FlushAsync(ct).ConfigureAwait(false);
        }
        finally
        {
            this.writeLock.Release();
        }
    }


    // ── reading ──────────────────────────────────────────────────────────────────────────────────

    async Task ReadLoopAsync()
    {
        var ct = this.readCts.Token;

        try
        {
            while (!ct.IsCancellationRequested)
            {
                await this.EnsureAsync(1, ct).ConfigureAwait(false);

                if (this.buffer[this.start] == (byte)'$')
                    await this.ReadInterleavedAsync(ct).ConfigureAwait(false);
                else
                    await this.ReadMessageAsync(ct).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (!this.closed)
        {
            this.Fail(ex);
        }
        catch (Exception)
        {
            // disposing: the socket was closed under the read
        }
    }

    async Task ReadInterleavedAsync(CancellationToken ct)
    {
        await this.EnsureAsync(4, ct).ConfigureAwait(false);
        var channel = this.buffer[this.start + 1];
        var length = (this.buffer[this.start + 2] << 8) | this.buffer[this.start + 3];
        await this.EnsureAsync(4 + length, ct).ConfigureAwait(false);

        var packet = new ReadOnlySpan<byte>(this.buffer, this.start + 4, length);
        this.start += 4 + length;
        this.Interleaved?.Invoke(channel, packet);
    }

    async Task ReadMessageAsync(CancellationToken ct)
    {
        int headerEnd;
        while ((headerEnd = this.FindHeaderEnd()) < 0)
        {
            if (this.end - this.start > MaxHeaderBytes)
                throw new InvalidDataException("The RTSP server sent a header block over 64 KB.");

            await this.EnsureAsync(this.end - this.start + 1, ct).ConfigureAwait(false);
        }

        var head = Encoding.ASCII.GetString(this.buffer, this.start, headerEnd - this.start);
        this.start = headerEnd + 4;

        var message = RtspMessage.ParseHead(head);
        if (Int32.TryParse(message["Content-Length"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var length) && length > 0)
        {
            await this.EnsureAsync(length, ct).ConfigureAwait(false);
            message.Body = this.buffer.AsSpan(this.start, length).ToArray();
            this.start += length;
        }

        if (message.IsResponse)
        {
            if (this.pending.TryGetValue(message.CSeq, out var completion))
                completion.TrySetResult(message);

            return;
        }

        // A request from the server (some send OPTIONS or GET_PARAMETER as their own keep-alive): just say yes.
        var reply = $"RTSP/1.0 200 OK\r\nCSeq: {message.CSeq}\r\n\r\n";
        await this.WriteAsync(Encoding.ASCII.GetBytes(reply), ct).ConfigureAwait(false);
    }

    int FindHeaderEnd()
    {
        var span = this.buffer.AsSpan(this.start, this.end - this.start);
        var index = span.IndexOf("\r\n\r\n"u8);
        return index < 0 ? -1 : this.start + index;
    }

    /// <summary>Make sure at least <paramref name="count"/> unread bytes are buffered.</summary>
    async ValueTask EnsureAsync(int count, CancellationToken ct)
    {
        if (this.end - this.start >= count)
            return;

        if (this.start > 0)
        {
            Buffer.BlockCopy(this.buffer, this.start, this.buffer, 0, this.end - this.start);
            this.end -= this.start;
            this.start = 0;
        }

        if (count > this.buffer.Length)
            Array.Resize(ref this.buffer, Math.Max(count, this.buffer.Length * 2));

        while (this.end < count)
        {
            var read = await this.stream.ReadAsync(this.buffer.AsMemory(this.end), ct).ConfigureAwait(false);
            if (read == 0)
                throw new EndOfStreamException("The RTSP server closed the connection.");

            this.end += read;
        }
    }

    void Fail(Exception ex)
    {
        if (this.closed)
            return;

        this.closed = true;

        foreach (var completion in this.pending.Values)
            completion.TrySetException(ex);

        this.Closed?.Invoke(ex);
    }

    public async ValueTask DisposeAsync()
    {
        this.closed = true;
        this.readCts.Cancel();

        foreach (var completion in this.pending.Values)
            completion.TrySetCanceled();

        this.tcp.Dispose();
        await this.stream.DisposeAsync().ConfigureAwait(false);

        if (this.readLoop is not null)
        {
            try
            {
                await this.readLoop.ConfigureAwait(false);
            }
            catch (Exception)
            {
                // the loop ends by faulting on the closed socket
            }
        }

        this.readCts.Dispose();
        this.writeLock.Dispose();
    }
}
