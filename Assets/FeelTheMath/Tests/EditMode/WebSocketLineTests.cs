using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FeelTheMath.Core;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    /// <summary>The real connection, to a tiny server on this PC.</summary>
    public class WebSocketLineTests
    {
        private static void Until(Func<bool> done, string what)
        {
            bool ok = false;
            for (int i = 0; i < 500 && !(ok = done()); i++) Thread.Sleep(10);
            Assert.IsTrue(ok, what);
        }

        [Test]
        public void TextGoesBothWaysAndTheEndIsNoticed()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            string big = new string('x', 40000), got = null;
            using (var end = new ManualResetEventSlim())
            {
                var server = Task.Run(() =>
                {
                    using (var client = listener.AcceptTcpClient())
                    using (var s = client.GetStream())
                    {
                        string request = "";
                        while (!request.EndsWith("\r\n\r\n", StringComparison.Ordinal)) request += (char)s.ReadByte();
                        int at = request.IndexOf("Sec-WebSocket-Key:", StringComparison.OrdinalIgnoreCase) + 18;
                        string key = request.Substring(at, request.IndexOf('\r', at) - at).Trim();
                        using (var sha = SHA1.Create())
                            key = Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
                        var hello = Encoding.ASCII.GetBytes($"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {key}\r\n\r\n");
                        s.Write(hello, 0, hello.Length);
                        var text = Encoding.UTF8.GetBytes(big);
                        s.Write(new byte[] { 0x81, 126, (byte)(text.Length >> 8), (byte)text.Length }, 0, 4);
                        s.Write(text, 0, text.Length);
                        got = ReadText(s);
                        end.Wait(5000);
                    }
                });
                using (var line = new WebSocketLine($"ws://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/v1/realtime"))
                {
                    Until(() => !line.Connecting, "an answer");
                    Assert.IsTrue(line.Open);
                    string came = null;
                    Until(() => line.Next(out came), "a long message arrives");
                    Assert.AreEqual(big, came, "in one piece");
                    line.Send("h\u00e9llo");
                    Until(() => got != null, "the server gets the text");
                    Assert.AreEqual("h\u00e9llo", got);
                    end.Set();
                    Until(() => !line.Open, "the server has gone");
                }
                server.Wait(5000);
            }
            listener.Stop();
        }

        [Test]
        public void NobodyThereIsNoProblem()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            using (var line = new WebSocketLine($"ws://127.0.0.1:{port}/"))
            {
                Until(() => !line.Connecting, "it gives up");
                Assert.IsFalse(line.Open);
                line.Send("lost");
            }
        }

        private static string ReadText(Stream s)
        {
            s.ReadByte();
            var b = new byte[(s.ReadByte() & 127) + 4];
            for (int i = 0; i < b.Length; i++) b[i] = (byte)s.ReadByte();
            for (int i = 4; i < b.Length; i++) b[i] ^= b[i % 4];
            return Encoding.UTF8.GetString(b, 4, b.Length - 4);
        }
    }
}
