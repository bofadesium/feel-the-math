using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>A line to a server that carries text both ways: a WebSocket, or a scripted one in the tests.</summary>
    public interface ITextLine : IDisposable
    {
        /// <summary>Still looking for the server.</summary>
        bool Connecting { get; }
        bool Open { get; }
        void Send(string text);
        /// <summary>The next message that came in, if there is one.</summary>
        bool Next(out string text);
    }

    /// <summary>
    /// Talks to Hugging Face's speech-to-speech (https://github.com/huggingface/speech-to-speech), which runs on the
    /// learner's own PC and is started with <c>Tools~/ClassVoice</c>. It writes down what the learner says, and has a small
    /// language model answer out loud as a student. It speaks the OpenAI Realtime protocol over a WebSocket. Nothing depends
    /// on it: without the server, <see cref="Ready"/> stays false and the class works as it always did.
    /// Call <see cref="Tick"/> every frame; all the callbacks come from there.
    /// </summary>
    public sealed class SpeechServer : IDisposable
    {
        /// <summary>Samples per second, both ways. The server's own rate when none is asked for.</summary>
        public const int Rate = 16000;

        // Always this device itself, so what the microphone hears can't end up on somebody else's computer. The start script
        // has adb pass the port on to the PC, for the emulator and for a headset on a cable.
        private const string Address = "ws://127.0.0.1:8765/v1/realtime";

        // The app decides when a student speaks (create_response), and what the learner says never cuts one off: the microphone is closed meanwhile.
        private const string Setup = "{\"type\":\"session.update\",\"session\":{\"type\":\"realtime\",\"instructions\":\"You are a student in a class.\"," +
            "\"audio\":{\"input\":{\"turn_detection\":{\"type\":\"server_vad\",\"silence_duration_ms\":700,\"create_response\":false,\"interrupt_response\":false}}}}}";

        private readonly ITextLine _line;
        private string _replyId;     // of the reply being received
        private int _waiting;        // replies asked for that the server hasn't begun yet: only the last one is wanted
        private bool _wanted;        // the last reply asked for hasn't ended and wasn't dropped

        /// <summary>The learner began to speak, or stopped.</summary>
        public Action SpeechStarted, SpeechStopped;
        /// <summary>A few more words of what is being said now.</summary>
        public Action<string> Words;
        /// <summary>Everything said between two pauses. Empty when nothing could be made out.</summary>
        public Action<string> Phrase;
        /// <summary>A student speaks: a few more words, the sound of them, and whether the reply came through at the end.</summary>
        public Action<string> ReplyWords;
        public Action<float[]> ReplySound;
        public Action<bool> ReplyDone;

        /// <param name="line">For the tests; the app leaves it out.</param>
        public SpeechServer(ITextLine line = null) { _line = line ?? new WebSocketLine(Address); }

        /// <summary>Still looking for the server.</summary>
        public bool Connecting => _line.Connecting || _line.Open && !Ready;
        /// <summary>The server is there and has taken the settings.</summary>
        public bool Ready { get; private set; }

        public void Tick()
        {
            while (_line.Next(out string text)) Take(text);
            if (!Ready || _line.Open) return;
            Ready = false;
            Debug.Log("[FeelTheMath] The speech server is gone");
            if (_wanted) EndReply(false);
        }

        public void Hear(float[] sound, int count)
        {
            if (!Ready) return;
            _line.Send("{\"type\":\"input_audio_buffer.append\",\"audio\":\"" + Convert.ToBase64String(Pack(sound, count)) + "\"}");
        }

        /// <summary>Has the language model say something out loud, in place of what it is saying now.</summary>
        /// <param name="who">Who it is, and how it speaks.</param>
        /// <param name="turns">A conversation to go on with, in turns: somebody else's words, its own, somebody else's... It knows nothing else: every reply starts afresh.</param>
        public void Ask(string who, IReadOnlyList<string> turns)
        {
            Hush();
            _waiting++;
            _wanted = true;
            var b = new StringBuilder("{\"type\":\"response.create\",\"response\":{\"conversation\":\"none\",\"instructions\":").Append(Quote(who)).Append(",\"input\":[");
            for (int i = 0; i < turns.Count; i++)
                b.Append(i == 0 ? "" : ",").Append("{\"type\":\"message\",\"role\":\"").Append(i % 2 == 0 ? "user" : "assistant")
                 .Append("\",\"content\":[{\"type\":\"").Append(i % 2 == 0 ? "input_text" : "output_text").Append("\",\"text\":").Append(Quote(turns[i])).Append("}]}");
            _line.Send(b.Append("]}}").ToString());
        }

        /// <summary>Drops the reply that is on its way. <see cref="ReplyDone"/> isn't called for it.</summary>
        public void Hush()
        {
            if (!_wanted) return;
            _wanted = false;
            _replyId = null;
            if (_line.Open) _line.Send("{\"type\":\"response.cancel\"}");
        }

        private void EndReply(bool whole)
        {
            _wanted = false;
            _replyId = null;
            ReplyDone?.Invoke(whole);
        }

        // JsonUtility fills in what is there and skips the rest.
        [Serializable] private sealed class Message { public string type = "", response_id = "", delta = "", transcript = ""; public Reply response; public Problem error; }
        [Serializable] private sealed class Reply { public string id = "", status = ""; }
        [Serializable] private sealed class Problem { public string type = "", message = ""; }

        private void Take(string text)
        {
            Message m;
            try { m = JsonUtility.FromJson<Message>(text); }
            catch (ArgumentException) { return; }
            if (m == null) return;
            bool current = _replyId != null && m.response_id == _replyId;
            switch (m.type)
            {
                case "session.created": _line.Send(Setup); break;
                case "session.updated":
                    if (!Ready) Debug.Log("[FeelTheMath] Speech server connected: the class can talk");
                    Ready = true;
                    break;
                case "input_audio_buffer.speech_started": SpeechStarted?.Invoke(); break;
                case "input_audio_buffer.speech_stopped": SpeechStopped?.Invoke(); break;
                case "conversation.item.input_audio_transcription.delta": Words?.Invoke(m.delta ?? ""); break;
                case "conversation.item.input_audio_transcription.completed": Phrase?.Invoke((m.transcript ?? "").Trim()); break;
                case "conversation.item.input_audio_transcription.failed": Phrase?.Invoke(""); break;
                case "response.created":
                    _waiting = Math.Max(0, _waiting - 1);
                    if (_wanted && _waiting == 0) _replyId = m.response?.id;
                    break;
                case "response.output_audio_transcript.delta": if (current) ReplyWords?.Invoke(m.delta ?? ""); break;
                case "response.output_audio.delta": if (current) ReplySound?.Invoke(Unpack(m.delta)); break;
                case "response.done":
                    if (_replyId != null && m.response?.id == _replyId) EndReply(m.response.status == "completed");
                    break;
                case "error":
                    Debug.LogWarning($"[FeelTheMath] Speech server: {m.error?.type} {m.error?.message}");
                    if (m.error?.type == "session_limit_reached") _line.Dispose();   // somebody else is talking to it
                    else if (_wanted) { _waiting = 0; EndReply(false); }
                    break;
            }
        }

        private static byte[] Pack(float[] sound, int count)
        {
            var bytes = new byte[count * 2];
            for (int i = 0; i < count; i++)
            {
                int v = (int)(Math.Max(-1f, Math.Min(1f, sound[i])) * 32767);
                bytes[2 * i] = (byte)v; bytes[2 * i + 1] = (byte)(v >> 8);
            }
            return bytes;
        }

        private static float[] Unpack(string base64)
        {
            byte[] bytes;
            try { bytes = Convert.FromBase64String(base64 ?? ""); }
            catch (FormatException) { return Array.Empty<float>(); }
            var sound = new float[bytes.Length / 2];
            for (int i = 0; i < sound.Length; i++) sound[i] = (short)(bytes[2 * i] | bytes[2 * i + 1] << 8) / 32768f;
            return sound;
        }

        /// <summary>The text as a JSON string.</summary>
        internal static string Quote(string text)
        {
            var b = new StringBuilder("\"");
            foreach (char c in text ?? "")
            {
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c == '\n') b.Append("\\n");
                else if (c < ' ') b.Append(' ');
                else b.Append(c);
            }
            return b.Append('"').ToString();
        }

        public void Dispose()
        {
            Ready = false;
            _line.Dispose();
        }
    }

    /// <summary>A WebSocket on threads of its own. It tries to connect once.</summary>
    internal sealed class WebSocketLine : ITextLine
    {
        private const int Patience = 3000;   // milliseconds
        private readonly ConcurrentQueue<string> _in = new ConcurrentQueue<string>(), _out = new ConcurrentQueue<string>();
        private readonly SemaphoreSlim _toSend = new SemaphoreSlim(0);
        private readonly CancellationTokenSource _end = new CancellationTokenSource();
        private volatile bool _connecting = true, _open;

        public bool Connecting => _connecting;
        public bool Open => _open;

        public WebSocketLine(string address) { Task.Run(() => Run(address)); }

        public void Send(string text)
        {
            if (!_open) return;
            _out.Enqueue(text);
            _toSend.Release();
        }

        public bool Next(out string text) => _in.TryDequeue(out text);

        private async Task Run(string address)
        {
            try
            {
                using (var socket = new ClientWebSocket())
                {
                    using (var patience = CancellationTokenSource.CreateLinkedTokenSource(_end.Token))
                    {
                        patience.CancelAfter(Patience);
                        await socket.ConnectAsync(new Uri(address), patience.Token);
                    }
                    _open = true;
                    _connecting = false;
                    await await Task.WhenAny(Receive(socket), Transmit(socket));
                }
            }
            catch (Exception e)
            {
                // No server, or it went away: the class goes on without it.
                if (!_end.IsCancellationRequested) Debug.Log($"[FeelTheMath] No speech server ({(_open ? "lost" : "not reached")}): {e.GetBaseException().Message}");
            }
            finally { _connecting = _open = false; }
        }

        private async Task Receive(ClientWebSocket socket)
        {
            var piece = new ArraySegment<byte>(new byte[16384]);
            using (var whole = new MemoryStream())
                while (true)
                {
                    whole.SetLength(0);
                    WebSocketReceiveResult got;
                    do
                    {
                        got = await socket.ReceiveAsync(piece, _end.Token);
                        if (got.MessageType == WebSocketMessageType.Close) return;
                        whole.Write(piece.Array, 0, got.Count);
                    } while (!got.EndOfMessage);
                    _in.Enqueue(Encoding.UTF8.GetString(whole.GetBuffer(), 0, (int)whole.Length));
                }
        }

        private async Task Transmit(ClientWebSocket socket)
        {
            while (true)
            {
                await _toSend.WaitAsync(_end.Token);
                if (_out.TryDequeue(out string text))
                    await socket.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(text)), WebSocketMessageType.Text, true, _end.Token);
            }
        }

        public void Dispose()
        {
            _open = _connecting = false;
            _end.Cancel();
        }
    }
}
