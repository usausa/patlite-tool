namespace Patlite.Client;

#pragma warning disable IDE0230
public sealed class UdpPatliteClient : IPatliteClient
{
    private Socket? socket;

    private bool disposed;

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(3);

    public ValueTask ConnectAsync(IPAddress address, int port, CancellationToken cancel = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        cancel.ThrowIfCancellationRequested();

        Close();

        var current = new Socket(address.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
        try
        {
            current.Connect(new IPEndPoint(address, port));
        }
        catch
        {
            current.Dispose();
            throw;
        }

        socket = current;
        return ValueTask.CompletedTask;
    }

    public void Dispose()
    {
        disposed = true;
        Close();
    }

    private void Close()
    {
        socket?.Dispose();
        socket = null;
    }

    private Socket GetSocket()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        return socket ?? throw new InvalidOperationException("Client is not connected.");
    }

    private static void DiscardReceived(Socket socket, byte[] buffer)
    {
        while (socket.Available > 0)
        {
            socket.Receive(buffer);
        }
    }

    public async ValueTask<bool> WriteAsync(PatliteStatus status, CancellationToken cancel = default)
    {
        var current = GetSocket();

        var buffer = ArrayPool<byte>.Shared.Rent(256);
        try
        {
            DiscardReceived(current, buffer);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            cts.CancelAfter(Timeout);
            await current.SendAsync(new[] { (byte)'W', PatliteStatusHelper.ToByte(status) }, SocketFlags.None, cts.Token).ConfigureAwait(false);

            while (true)
            {
                var receive = await current.ReceiveAsync(buffer, SocketFlags.None, cts.Token).ConfigureAwait(false);
                if (buffer.AsSpan(0, receive).StartsWith("ACK"u8))
                {
                    return true;
                }
                if (buffer.AsSpan(0, receive).StartsWith("NAK"u8))
                {
                    return false;
                }
            }
        }
        catch (OperationCanceledException)
        {
            cancel.ThrowIfCancellationRequested();
            return false;
        }
        catch (SocketException)
        {
            return false;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    public async ValueTask<bool> ReadAsync(PatliteStatus status, CancellationToken cancel = default)
    {
        var current = GetSocket();

        var buffer = ArrayPool<byte>.Shared.Rent(256);
        try
        {
            DiscardReceived(current, buffer);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            cts.CancelAfter(Timeout);
            await current.SendAsync(new[] { (byte)'R' }, SocketFlags.None, cts.Token).ConfigureAwait(false);

            while (true)
            {
                var receive = await current.ReceiveAsync(buffer, SocketFlags.None, cts.Token).ConfigureAwait(false);
                if ((receive >= 2) && (buffer[0] == (byte)'R'))
                {
                    PatliteStatusHelper.FromByte(status, buffer[1]);
                    return true;
                }
                if (buffer.AsSpan(0, receive).StartsWith("NAK"u8))
                {
                    return false;
                }
            }
        }
        catch (OperationCanceledException)
        {
            cancel.ThrowIfCancellationRequested();
            return false;
        }
        catch (SocketException)
        {
            return false;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
#pragma warning restore IDE0230
