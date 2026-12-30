# Talking with the class

In **Teach the class**, students can answer out loud to what you just said. That takes a speech recognizer, a language model
and a voice, more than a headset can run, so they run on your PC with Hugging Face's
[speech-to-speech](https://github.com/huggingface/speech-to-speech) (Apache 2.0). Without it the lesson works as always:
the app's own recognizer listens, and the students ask their written questions.

You need Windows, [uv](https://docs.astral.sh/uv/), [Ollama](https://ollama.com) with a small chat model, and adb.

    ollama pull nemotron-3-nano:4b
    .\Tools~\ClassVoice\start.ps1 -Setup     # once
    .\Tools~\ClassVoice\start.ps1            # whenever you play; leave the window open

The setup takes about 1.7 GB on disk, and the first start fetches the recognizer, a voice (about 250 MB) and a small
model that hears when you talk. Ollama has to be running.

Then open a concept in Teach the class. When the server is there, the class says hello out loud. `-Model`, `-Listener` and
`-Voice` choose other models and another voice.

- **What goes where.** The app only ever connects to its own device, port 8765, and adb passes that on to this PC: to the
  PICO Emulator, or to a headset on a USB cable. The server accepts nothing from the network. While you speak, the sound
  goes to it and stays on this PC.
- **Who decides.** The language model only words what a student says. Which ideas came across, what is asked next and your
  result come from the app's own models, the same with and without the server.
- **Protocol.** `SpeechServer.cs` speaks the OpenAI Realtime protocol: `create_response` is off, and each reply is a
  `response.create` of its own, outside the conversation, that contains everything the student needs to know.
