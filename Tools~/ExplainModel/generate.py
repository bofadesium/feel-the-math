"""
Asks a language model running on this computer (Ollama) for many ways to say each idea in concepts.py, so the
explanation model hears far more wordings than the few written there. Nothing is sent anywhere else.

  python generate.py                 # data/phrases.json: about an hour; run it again to go on where it stopped
  python generate.py --explain       # data/explanations.json: whole explanations that make some of the points and leave out others
  python generate.py --replies       # data/replies.json: short answers to what the students ask
  python generate.py --check         # data/checked.json: a second look at which points each sentence, explanation and reply really makes
  python generate.py --speak         # data/spoken.json: every text as a speech recognizer hears it (Windows only, about 20 minutes)

What it asks for, per concept:
  <concept>.<idea>       the idea, said in different voices
  <concept>.<mistake>    the misunderstanding, said as if it were true
  <concept>.<mistake>!   the misunderstanding, denied ("it isn't your average speed"): must not count as the mistake
  <concept>.vague        sentences with the right words that make no point at all
  filler                 stalling, greetings, where it is used
"""

from __future__ import annotations

import argparse
import json
import os
import random
import re
import subprocess
import tempfile
import time
import urllib.request

from concepts import CONCEPTS, FILLER

HERE = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.join(HERE, "data")

VOICES = [
    "a 15-year-old explaining it to a friend", "a tired university student", "a grandparent using everyday examples", "a sports fan who compares everything to sports",
    "someone thinking out loud, with false starts and 'um' and 'like'", "a careful teacher using simple words", "someone who speaks English as a second language",
    "a cook who compares things to the kitchen", "a gamer", "someone very brief, using as few words as possible", "a driver talking about cars and trips", "a nervous student giving a talk",
    "a hiker talking about hills, paths and maps", "a plumber talking about water, taps and tanks", "a shop owner talking about money", "a parent explaining it to a small child",
    "a music student", "someone who likes giving a small example with numbers", "a carpenter who measures and cuts things", "someone who talks in long, winding sentences",
    "a runner talking about pace and distance", "a plain speaker who uses no comparison at all", "a pilot talking about height and speed", "a photographer talking about zooming in",
]


def ask(model: str, prompt: str, temperature: float, tokens: int = 600) -> str:
    # The short context and the small batch keep the model within an 8 GB graphics card that other programs use too.
    body = json.dumps({"model": model, "prompt": prompt, "stream": False, "think": False,
                       "options": {"temperature": temperature, "num_predict": tokens, "num_ctx": 1536, "num_batch": 64, "seed": random.randrange(1 << 30)}}).encode()
    req = urllib.request.Request("http://localhost:11434/api/generate", body, {"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=240) as r:
        text = json.loads(r.read())["response"]
    return re.sub(r"<think>.*?</think>", "", text, flags=re.S)


def lines(text: str, least: int = 3) -> list[str]:
    out = []
    for line in text.splitlines():
        line = re.sub(r"^\s*(?:\d+[.):]|[-*•])\s*", "", line).strip().strip('"“”').strip()
        if least <= len(line.split()) <= 45 and not line.endswith(":"):
            out.append(line)
    return out


def load(name: str) -> dict:
    path = os.path.join(DATA, name)
    if not os.path.exists(path):
        return {}
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def save(name: str, data) -> None:
    os.makedirs(DATA, exist_ok=True)
    path = os.path.join(DATA, name)
    with open(path + ".tmp", "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, ensure_ascii=False, indent=0)
    os.replace(path + ".tmp", path)


# ---------------------------------------------------------------------------------------------- phrases


def prompt_for(c: dict, key: str, item: dict | None) -> str:
    """The request for 12 sentences of one kind."""
    voice = f"Voice: {random.choice(VOICES)}."
    form = "Spoken language, one sentence of 5 to 30 words each, no symbols. Vary the words, the examples and the shape of the sentences a lot.\n"
    only = "Only the 12 sentences, one per line, nothing else."
    start = f"People are explaining out loud, without formulas, the question: \"{c['question']}\"\n"
    if item is None:
        points = "\n".join("- " + i["name"] for i in c["ideas"])
        return (start + "Write 12 sentences that sound like an answer and use the usual words (curve, speed, slope, numbers, area, change...), but are too vague to explain anything. "
                f"They must NOT make any of these points:\n{points}\n{voice} {form}{only}")
    wrong = item in c["wrong"]
    examples = "\n".join(f"- {s}" for s in random.sample(item["say"], 4))
    if key.endswith("!"):
        return (start + f"Some people believe this mistake: \"{item['name']}\".\nExamples of the mistake:\n{examples}\n\n"
                f"Write 12 different ways a person who knows better could SAY that this is not so, for example with 'it is not', 'you don't', 'people think ... but', 'never'.\n{voice} {form}{only}")
    others = "; ".join(o["name"] for o in c["ideas"] + c["wrong"] if o is not item)
    return (start + f"Write 12 different ways a person could SAY exactly this one {'mistaken belief' if wrong else 'idea'}: \"{item['name']}\".\n"
            f"Examples of the {'mistake' if wrong else 'idea'}:\n{examples}\n\n{voice} {form}"
            + ("Say the mistake as if it were true; do not correct it.\n" if wrong else "")
            + f"Do NOT also say any of these other points: {others}.\n{only}")


def phrases(model: str, target: int) -> None:
    data = load("phrases.json")
    jobs = [(c, f"{c['id']}.{item['id']}", item, target) for c in CONCEPTS for item in c["ideas"] + c["wrong"]]
    jobs += [(c, f"{c['id']}.{item['id']}!", item, target // 2) for c in CONCEPTS for item in c["wrong"]]
    jobs += [(c, f"{c['id']}.vague", None, target) for c in CONCEPTS]
    t0, calls = time.time(), 0
    for _ in range(40):
        todo = [j for j in jobs if len(data.get(j[1], [])) < j[3]]
        if not todo:
            break
        random.shuffle(todo)
        for c, key, item, _ in todo:
            have = data.setdefault(key, [])
            try:
                got = lines(ask(model, prompt_for(c, key, item), 1.0))
            except Exception as e:   # a slow or broken reply only costs this one request
                print("  failed:", key, e, flush=True)
                continue
            seen = {s.lower() for s in have}
            have += [s for s in got if s.lower() not in seen]
            calls += 1
            save("phrases.json", data)
            if calls % 10 == 0:
                print(f"{time.time() - t0:6.0f}s  {calls} requests, {sum(map(len, data.values()))} sentences; {len(todo)} kinds were short this round", flush=True)
    have = data.setdefault("filler", [])
    while len(have) < 3 * target:
        got = lines(ask(model, f"A student is asked: \"{random.choice(CONCEPTS)['question']}\" but says things that explain nothing: greetings, stalling, vague praise, history, 'it is a formula', "
                               "where it is used, side stories.\nExamples:\n" + "\n".join(f"- {s}" for s in random.sample(FILLER, 5)) +
                               f"\n\nWrite 12 more such spoken sentences, 4 to 25 words, that contain no actual explanation. Voice: {random.choice(VOICES)}. One per line, nothing else.", 1.0))
        have += [s for s in got if s not in have]
        save("phrases.json", data)
    print(f"done after {time.time() - t0:.0f}s: {sum(map(len, data.values()))} sentences", flush=True)


# ---------------------------------------------------------------------------------------------- whole explanations


def explanations(model: str, target: int) -> None:
    """A few sentences that belong together, as people really explain, with some points in and the others left out."""
    data = load("explanations.json") or []
    t0 = time.time()
    while True:
        short = [c for c in CONCEPTS if sum(e["concept"] == c["id"] for e in data) < target]
        if not short:
            break
        c = random.choice(short)
        ideas = random.sample(c["ideas"], random.choice([1, 2, 2, 3, 3, 4]))
        wrong = [random.choice(c["wrong"])] if random.random() < 0.3 else []
        says = "\n".join(f"- {i['name']} (for example: \"{random.choice(i['say'])}\")" for i in ideas)
        out = "\n".join("- " + i["name"] for i in c["ideas"] + c["wrong"] if i not in ideas and i not in wrong)
        prompt = (f"Someone answers this question out loud, in plain words and without formulas: \"{c['question']}\"\nVoice: {random.choice(VOICES)}.\n\n"
                  f"They make exactly these points, each in their own words and not copied from the example:\n{says}\n"
                  + (f"They also believe this mistake and say it as if it were true: {wrong[0]['name']}\n" if wrong else "")
                  + (f"They leave these out completely:\n{out}\n" if out else "")
                  + f"\nWrite what they say: {random.choice(['2 or 3', '3 or 4', '4 to 6'])} spoken sentences that belong together, all built on one everyday example. No symbols, no headings, only their words.")
        try:
            text = " ".join(ask(model, prompt, 1.0, 260).split()).strip('"“” ')
        except Exception as e:
            print("  failed:", e, flush=True)
            continue
        if 12 <= len(text.split()) <= 160:
            data.append({"concept": c["id"], "has": [i["id"] for i in ideas + wrong], "text": text})
            if len(data) % 20 == 0:
                save("explanations.json", data)
                print(f"{time.time() - t0:6.0f}s  {len(data)} explanations", flush=True)
    save("explanations.json", data)
    print(f"done after {time.time() - t0:.0f}s: {len(data)} explanations", flush=True)


# ---------------------------------------------------------------------------------------------- short answers


def replies(model: str, target: int) -> None:
    """
    What people say back when a student asks about one point: whoever knows it, whoever doesn't, and whoever has it wrong.
    Many of these make sense only together with the question ("not always"), so train.py puts the question in front.
    """
    data = load("replies.json") or []
    jobs = []
    for c in CONCEPTS:
        ideas = {i["id"]: i for i in c["ideas"]}
        for p in c["ideas"] + c["wrong"]:
            right = ideas[p.get("fix", p["id"])]
            told = (f'A student in the class asks: "{p["ask"]}"\nWhat is true: {right["review"]}\n', "Only the 12 answers, one per line, nothing else.")
            jobs.append((c, p, [right["id"]], target, f"{told[0]}In one sentence: {right['card']}\n\nWrite 12 different short answers that someone who understands this could SAY back. "
                         f"They answer the question straight away, in plain words, without repeating it. Half of them are only 2 to 6 words, the others up to 14. Each one contains the key thought: {right['name']}.\n", told[1]))
            jobs.append((c, p, [], target // 2, f"{told[0]}\nWrite 12 different short answers from someone who does NOT know this. They admit it, stall, say something vague or off the point, or repeat part of the question. "
                         f"2 to 12 words each. None of them may contain the right answer or a part of it.\n", told[1]))
            for m in c["wrong"]:
                if p is m or p["id"] == m["fix"]:
                    jobs.append((c, p, [m["id"]], target // 2, f'A student in the class asks: "{p["ask"]}"\nThe one who answers has it wrong. They believe: {m["card"]}\n\n'
                                 "Write 12 different short answers, 2 to 14 words each, in which they say this mistaken belief as if it were true.\n", told[1]))
    t0, calls = time.time(), 0
    count = lambda j: sum(e["concept"] == j[0]["id"] and e["asked"] == j[1]["id"] and e["has"] == j[2] for e in data)
    for _ in range(30):
        todo = [j for j in jobs if count(j) < j[3]]
        if not todo:
            break
        random.shuffle(todo)
        for c, p, has, _, prompt, only in todo:
            try:
                got = lines(ask(model, f"{prompt}Voice: {random.choice(VOICES)}. Spoken language, no symbols, vary the words a lot.\n{only}", 1.0, 300), least=1)
            except Exception as e:
                print("  failed:", e, flush=True)
                continue
            seen = {e["text"].lower() for e in data if e["concept"] == c["id"] and e["asked"] == p["id"]}
            for s in got:
                if len(s.split()) <= 18 and s.lower() not in seen:
                    seen.add(s.lower())
                    data.append({"concept": c["id"], "asked": p["id"], "has": has, "text": s})
            calls += 1
            if calls % 20 == 0:
                save("replies.json", data)
                print(f"{time.time() - t0:6.0f}s  {calls} requests, {len(data)} replies; {len(todo)} kinds were short this round", flush=True)
    save("replies.json", data)
    print(f"done after {time.time() - t0:.0f}s: {len(data)} replies", flush=True)


# ---------------------------------------------------------------------------------------------- second look


def check(model: str) -> None:
    """Asks which points each sentence makes, without saying which one it was written for. train.py trusts a label when both agree."""
    data, done = load("phrases.json"), load("checked.json")
    t0, calls = time.time(), 0
    for c in CONCEPTS:
        items = c["ideas"] + c["wrong"]
        letters = "ABCDEF"
        menu = "\n".join(f"{letters[i]}. {'(a mistake) ' if it in c['wrong'] else ''}{it['name']}. For example: \"{it['say'][0]}\"" for i, it in enumerate(items))
        new = [s for key, have in data.items() if key.startswith(c["id"] + ".") for s in have if f"{c['id']}|{s}" not in done]
        random.shuffle(new)
        long = [e["text"] for e in load("explanations.json") or [] if e["concept"] == c["id"] and f"{c['id']}|{e['text']}" not in done]
        groups = [("", new[i:i + 10]) for i in range(0, len(new), 10)] + [("", long[i:i + 3]) for i in range(0, len(long), 3)]
        for it in items:   # a reply is looked at together with its question
            short = [e["text"] for e in load("replies.json") or [] if e["concept"] == c["id"] and e["asked"] == it["id"] and f"{c['id']}?{it['id']}|{e['text']}" not in done]
            random.shuffle(short)
            groups += [(it["id"], short[i:i + 10]) for i in range(0, len(short), 10)]
        for asked, group in groups:
            asks = next((it["ask"] for it in items if it["id"] == asked), "")
            prompt = (f"Students explain: \"{c['question']}\"\nThe points they might make:\n{menu}\n\n"
                      + (f"Each numbered text below is an answer to this question: \"{asks}\"\nTaken together with the question, which of these points does it clearly say? " if asked else "For each numbered text below, which of these points does it clearly say? ") +
                      "Answer with one line per text: its number, a colon, then the letters, or none. A text that denies a mistake does not make that mistake.\n\n"
                      + "\n".join(f"{k + 1}: {s}" for k, s in enumerate(group)) + "\n\nAnswers only.")
            try:
                reply = ask(model, prompt, 0.0, 120)
            except Exception as e:
                print("  failed:", e, flush=True)
                continue
            for m in re.finditer(r"^\s*(\d+)\s*[:.)]\s*(.*)$", reply, flags=re.M):
                k = int(m.group(1)) - 1
                if 0 <= k < len(group):
                    said = "" if "none" in m.group(2).lower() else m.group(2)
                    done[f"{c['id']}{'?' + asked if asked else ''}|{group[k]}"] = [items[letters.index(x)]["id"] for x in sorted(set(re.findall(r"\b[A-F]\b", said)))]
            calls += 1
            if calls % 20 == 0:
                save("checked.json", done)
                print(f"{time.time() - t0:6.0f}s  {c['id']}: {len(done)} sentences checked", flush=True)
        save("checked.json", done)
    print(f"done after {time.time() - t0:.0f}s: {len(done)} sentences checked", flush=True)


# ---------------------------------------------------------------------------------------------- out loud


def speak(workers: int = 6, at_once: int = 200) -> None:
    """
    What people say reaches the app through a speech recognizer, with mistakes no one would type ("never think of
    it as a forbidden line on the graph" becomes "ever think of it as a forbidden light on the gruff"). So a computer voice
    reads every text out, and the recognizer that comes with Windows writes down what it hears (hear.ps1): offline, without
    a microphone and without a sound. The tests are read out, too.
    """
    done = load("spoken.json")
    texts = [s for c in CONCEPTS for p in c["ideas"] + c["wrong"] for s in p["say"] + [p["card"], p["review"], p["ask"]]] + [c["question"] for c in CONCEPTS] + FILLER
    texts += [s for have in load("phrases.json").values() for s in have]
    texts += [e["text"] for name in ("explanations", "replies", "handwritten", "handwritten-replies", "blind-test") for e in load(name + ".json") or []]
    todo = [s for s in dict.fromkeys(texts) if s not in done]
    t0 = time.time()
    with tempfile.TemporaryDirectory() as folder:
        for start in range(0, len(todo), at_once * workers):
            part, jobs = todo[start:start + at_once * workers], []
            for k in range(min(workers, len(part))):
                source, heard = (os.path.join(folder, f"{start}-{k}-{x}.json") for x in ("said", "heard"))
                with open(source, "w", encoding="utf-8") as f:
                    json.dump(part[k::workers], f)
                jobs.append((heard, subprocess.Popen(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", os.path.join(HERE, "hear.ps1"), "-In", source, "-Out", heard])))
            for heard, job in jobs:
                if job.wait() != 0:
                    raise SystemExit("hear.ps1 failed: it needs Windows with its English speech recognizer and voices")
                with open(heard, encoding="utf-8-sig") as f:
                    done.update({r["text"]: r["heard"] for r in json.load(f)})
            save("spoken.json", done)
            print(f"{time.time() - t0:6.0f}s  {start + len(part)} of {len(todo)} texts", flush=True)
    print(f"done after {time.time() - t0:.0f}s: {len(done)} texts", flush=True)


if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--model", default="nemotron-3.5-bolt:e4b")
    ap.add_argument("--target", type=int, default=120, help="ways to say each idea")
    ap.add_argument("--explain", action="store_true")
    ap.add_argument("--replies", action="store_true")
    ap.add_argument("--check", action="store_true")
    ap.add_argument("--speak", action="store_true")
    a = ap.parse_args()
    if a.explain:
        explanations(a.model, a.target)
    elif a.replies:
        replies(a.model, a.target // 3)
    elif a.check:
        check(a.model)
    elif a.speak:
        speak()
    else:
        phrases(a.model, a.target)
