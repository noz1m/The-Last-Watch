using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TheLastWatch.Networking.Bootstrap
{
    internal sealed class CoopLink : IDisposable
    {
        internal const int MaxFrameBytes = 256 * 1024;
        private const int QueueLimit = 64;
        private static readonly UTF8Encoding Encoding = new UTF8Encoding(false, true);
        private readonly TcpClient socket;
        private readonly CancellationTokenSource cancellation = new CancellationTokenSource();
        private readonly ConcurrentQueue<string> incoming = new ConcurrentQueue<string>();
        private readonly ConcurrentQueue<byte[]> outgoing = new ConcurrentQueue<byte[]>();
        private readonly SemaphoreSlim readyToSend = new SemaphoreSlim(0);
        private int closed;
        private string error;

        public bool Open => Volatile.Read(ref closed) == 0;
        public string Error => Volatile.Read(ref error);

        public CoopLink(TcpClient socket)
        {
            this.socket = socket;
            socket.NoDelay = true;
            _ = RunAsync();
        }

        public bool TryReceive(out string message) => incoming.TryDequeue(out message);

        public bool Send(string message)
        {
            if (!Open) return false;
            var payload = Encoding.GetBytes(message);
            if (payload.Length == 0 || payload.Length > MaxFrameBytes || outgoing.Count >= QueueLimit)
            {
                Close("⟦common.connection_queue_limit_reached⟧");
                return false;
            }
            outgoing.Enqueue(payload);
            readyToSend.Release();
            return true;
        }

        private async Task RunAsync()
        {
            try
            {
                var stream = socket.GetStream();
                var read = ReadAsync(stream, cancellation.Token);
                var write = WriteAsync(stream, cancellation.Token);
                await Task.WhenAny(read, write).ConfigureAwait(false);
                Close(null);
                await Task.WhenAll(read, write).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is IOException || exception is SocketException ||
                exception is ObjectDisposedException || exception is InvalidOperationException ||
                exception is OperationCanceledException || exception is DecoderFallbackException)
            {
                Close(exception is InvalidDataException ? "⟦common.invalid_co_op_message⟧" : null);
            }
        }

        private async Task ReadAsync(NetworkStream stream, CancellationToken stop)
        {
            var header = new byte[4];
            while (!stop.IsCancellationRequested)
            {
                await ReadExactly(stream, header, stop).ConfigureAwait(false);
                var size = header[0] | header[1] << 8 | header[2] << 16 | header[3] << 24;
                if (size <= 0 || size > MaxFrameBytes || incoming.Count >= QueueLimit)
                    throw new InvalidDataException("Invalid frame length or queue size.");
                var payload = new byte[size];
                await ReadExactly(stream, payload, stop).ConfigureAwait(false);
                incoming.Enqueue(Encoding.GetString(payload));
            }
        }

        private async Task WriteAsync(NetworkStream stream, CancellationToken stop)
        {
            var header = new byte[4];
            while (!stop.IsCancellationRequested)
            {
                await readyToSend.WaitAsync(stop).ConfigureAwait(false);
                if (!outgoing.TryDequeue(out var payload)) continue;
                for (var index = 0; index < header.Length; index++)
                    header[index] = (byte)(payload.Length >> (index * 8));
                await stream.WriteAsync(header, 0, header.Length, stop).ConfigureAwait(false);
                await stream.WriteAsync(payload, 0, payload.Length, stop).ConfigureAwait(false);
            }
        }

        private static async Task ReadExactly(NetworkStream stream, byte[] buffer, CancellationToken stop)
        {
            var offset = 0;
            while (offset < buffer.Length)
            {
                var count = await stream.ReadAsync(buffer, offset, buffer.Length - offset, stop).ConfigureAwait(false);
                if (count == 0) throw new EndOfStreamException();
                offset += count;
            }
        }

        public void Dispose() => Close(null);

        private void Close(string reason)
        {
            if (reason != null) Volatile.Write(ref error, reason);
            if (Interlocked.Exchange(ref closed, 1) != 0) return;
            cancellation.Cancel();
            socket.Close();
        }
    }
}
