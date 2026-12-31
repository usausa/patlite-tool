namespace Patlite.Client;

#pragma warning disable IDE0230
public sealed class TcpPatliteClient : IPatliteClient
{
    private Socket? socket;

    private bool lost;

    private bool disposed;

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(3);

    public async ValueTask ConnectAsync(IPAddress address, int port, CancellationToken cancel = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        Close();
        lost = false;

        var current = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        socket = current;
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            cts.CancelAfter(Timeout);
            await current.ConnectAsync(address, port, cts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException e) when (!cancel.IsCancellationRequested)
        {
            Close();
            throw new TimeoutException($"Connection timed out. address=[{address}], port=[{port}]", e);
        }
        catch
        {
            Close();
            throw;
        }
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

    private void Invalidate()
    {
        lost = true;
        Close();
    }

    private Socket? GetSocket()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        if ((socket is null) && !lost)
        {
            throw new InvalidOperationException("Client is not connected.");
        }

        return socket;
    }

    public async ValueTask<bool> WriteAsync(PatliteStatus status, CancellationToken cancel = default)
    {
        if (GetSocket() is not { } current)
        {
            return false;
        }

        var buffer = ArrayPool<byte>.Shared.Rent(256);
        try
        {
            if (current.Available > 0)
            {
                Invalidate();
                return false;
            }

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            cts.CancelAfter(Timeout);
            await current.SendAsync(new[] { (byte)'W', PatliteStatusHelper.ToByte(status) }, SocketFlags.None, cts.Token).ConfigureAwait(false);

            var received = 0;
            while (received < 3)
            {
                var receive = await current.ReceiveAsync(buffer.AsMemory(received, buffer.Length - received), SocketFlags.None, cts.Token).ConfigureAwait(false);
                if (receive == 0)
                {
                    Invalidate();
                    return false;
                }

                received += receive;
            }

            var response = buffer.AsSpan(0, received);
            if (!response.SequenceEqual("ACK"u8) && !response.SequenceEqual("NAK"u8))
            {
                Invalidate();
            }

            return response.StartsWith("ACK"u8);
        }
        catch (OperationCanceledException)
        {
            Invalidate();
            cancel.ThrowIfCancellationRequested();
            return false;
        }
        catch (SocketException)
        {
            Invalidate();
            return false;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    public async ValueTask<bool> ReadAsync(PatliteStatus status, CancellationToken cancel = default)
    {
        if (GetSocket() is not { } current)
        {
            return false;
        }

        var buffer = ArrayPool<byte>.Shared.Rent(256);
        try
        {
            if (current.Available > 0)
            {
                Invalidate();
                return false;
            }

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            cts.CancelAfter(Timeout);
            await current.SendAsync(new[] { (byte)'R' }, SocketFlags.None, cts.Token).ConfigureAwait(false);

            var received = 0;
            while (received < 2)
            {
                var receive = await current.ReceiveAsync(buffer.AsMemory(received, buffer.Length - received), SocketFlags.None, cts.Token).ConfigureAwait(false);
                if (receive == 0)
                {
                    Invalidate();
                    return false;
                }

                received += receive;
            }

            var success = buffer[0] == (byte)'R';
            if (success)
            {
                PatliteStatusHelper.FromByte(status, buffer[1]);
            }

            if (!success || (received > 2))
            {
                Invalidate();
            }

            return success;
        }
        catch (OperationCanceledException)
        {
            Invalidate();
            cancel.ThrowIfCancellationRequested();
            return false;
        }
        catch (SocketException)
        {
            Invalidate();
            return false;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
#pragma warning restore IDE0230
