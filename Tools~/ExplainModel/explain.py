"""
The parts of the explanation model that must work the same everywhere: cleaning up what someone said, looking up its
words, and running the network. This is the plain numpy version. The app runs the same steps in C#
(Assets/FeelTheMath/Scripts/Learning/ExplainModel.cs), and the tests compare the two.

  python explain.py derivative "it is what your speedometer shows right now"
  python explain.py extrema "no, it can go on up after" "So on a mountain road, is every flat bit the summit?"
"""

from __future__ import annotations

import base64
import json
import os
import re
import sys

import numpy as np

FORMAT = "feelthemath-explain-1"
HERE = os.path.dirname(os.path.abspath(__file__))
SHIPPED = os.path.join(HERE, "..", "..", "Assets", "FeelTheMath", "Resources", "ExplainModel", "calc1-explain-model.json")

# ---------------------------------------------------------------------------------------------- cleaning up

NUMBERS = "zero one two three four five six seven eight nine ten eleven twelve".split()
SYMBOLS = {"+": "plus", "=": "equals", "*": "times", "\u00d7": "times", "/": "over", "\u2212": "minus", "%": "percent", "\u00b2": "squared", "\u00b3": "cubed", "\u221e": "infinity"}
SHORT = {
    "can't": "can not", "cannot": "can not", "won't": "will not", "ain't": "is not", "let's": "let us", "dx": "d x", "dy": "d y", "ok": "okay", "cuz": "because", "'cause": "because",
    "gonna": "going to", "wanna": "want to", "gotta": "got to", "kinda": "kind of", "sorta": "sort of", "till": "until",
    # The same without the apostrophe, as people type them.
    "dont": "do not", "doesnt": "does not", "didnt": "did not", "isnt": "is not", "arent": "are not", "wasnt": "was not", "cant": "can not", "wont": "will not", "couldnt": "could not",
    "wouldnt": "would not", "shouldnt": "should not", "havent": "have not", "hasnt": "has not", "thats": "that is", "youre": "you are", "theyre": "they are", "im": "i am", "ive": "i have",
}
ENDINGS = [("n't", "not"), ("'re", "are"), ("'ll", "will"), ("'ve", "have"), ("'m", "am"), ("'d", "would")]
IS = set("it that what there he she who where here how everything something nothing".split())   # "it's" is "it is"; "the car's" stays "the car"


def clean(text: str) -> tuple[list[str], list[int]]:
    """The words the model sees, and for each of them the number of the word in the text (split at spaces) it came from."""
    words, source = [], []
    for i, raw in enumerate(text.split()):
        raw = raw.lower().replace("\u2019", "'").replace("\u2018", "'")
        for symbol, name in SYMBOLS.items():
            raw = raw.replace(symbol, f" {name} ")
        for part in re.findall(r"[0-9][0-9.,]*|[a-z']+", raw):
            for w in _spell(part).split():
                words.append(w)
                source.append(i)
    return words, source


def _spell(part: str) -> str:
    if part[0].isdigit():
        digits = part.rstrip(".,").replace(",", "")
        return NUMBERS[int(digits)] if digits.isdigit() and len(digits) < 3 and int(digits) <= 12 else "#"
    if part in SHORT:
        return SHORT[part]
    part = part.strip("'")
    if part in SHORT:
        return SHORT[part]
    for end, word in ENDINGS:
        if part.endswith(end) and len(part) > len(end):
            return part[:-len(end)].replace("'", "") + " " + word
    if part.endswith("'s"):
        base = part[:-2].replace("'", "")
        return base + " is" if base in IS else base
    return part.replace("'", "")


# ---------------------------------------------------------------------------------------------- saying no

NO = ["no", "nope", "nah", "know", "not really", "not always", "not necessarily", "of course not", "i do not think so"]   # "know" is what a speech recognizer makes of many a "no"
FIRST = set("um uh oh ah hm hmm well okay so yeah but".split())   # may come before it
NO_ANSWER = {"no idea", "no clue", "no matter", "no doubt", "no problem", "no question"}
NO_REASON = set("""no nope nah know not never a an the and or but so because if then it that this these those they them he she we you i me my is are was were be been am do does did
    have has had can could will would should of in on to for with at as just only really very quite at all any well um uh oh okay yeah yes like way kind sort what which who how why when where
    there here right wrong true false correct sure maybe guess think thought believe mean means meant say said tell idea clue question answer sorry again repeat explain try help let wait hold hang
    second give get got understand hear see lost confused still either too course absolutely definitely certainly""".split())   # nothing but these is no reason


def says_no(words: list[str]) -> bool:
    """Whether an answer starts with a no and goes on to say anything about it. "No, that's wrong" doesn't, and "no idea" isn't even a no."""
    start = 0
    while start < len(words) and words[start] in FIRST:
        start += 1
    text = (" ".join(words[start:]) + " ").replace("have to ", "must ")
    no = next((n for n in NO if text.startswith(n + " ")), None)
    return no is not None and " ".join(text.split()[:2]) not in NO_ANSWER and any(w not in NO_REASON for w in text[len(no):].split())


# ---------------------------------------------------------------------------------------------- words to numbers


def letter_groups(word: str, buckets: int) -> list[int]:
    """Every run of 3 to 5 letters of ^word$, each hashed (FNV-1a) into one of the buckets. They tell the model about words it never met."""
    s = "^" + word + "$"
    out = []
    for n in (3, 4, 5):
        for i in range(len(s) - n + 1):
            h = 2166136261
            for ch in s[i:i + n]:
                h = ((h ^ ord(ch)) * 16777619) & 0xFFFFFFFF
            out.append(h % buckets)
    return out


# ---------------------------------------------------------------------------------------------- the network


def pack(a: np.ndarray) -> dict:
    """A table as one byte per number, with a scale per row."""
    a = np.atleast_2d(np.asarray(a, np.float64))
    scale = np.maximum(np.abs(a).max(1), 1e-9) / 127
    q = np.clip(np.round(a / scale[:, None]), -127, 127).astype(np.int8)
    return {"rows": a.shape[0], "cols": a.shape[1], "scale": [float(f"{s:.6g}") for s in scale], "data": base64.b64encode(q.tobytes()).decode()}


def unpack(d: dict) -> np.ndarray:
    q = np.frombuffer(base64.b64decode(d["data"]), np.int8).reshape(d["rows"], d["cols"])
    return q * np.array(d["scale"])[:, None]


class ExplainModel:
    """Three layers that each look at a word and one word on both sides (1, 2 and 4 words away), so each place sees 15 words."""

    def __init__(self, m: dict):
        assert m["format"] == FORMAT
        self.concepts = m["concepts"]
        self.buckets = m["buckets"]
        self.steps = m["steps"]
        self.index = {w: i for i, w in enumerate((m["words"] + " " + m["moreWords"]).split())}
        self.asked_bonus = m["askedBonus"]
        self.word, self.group, self.ask = unpack(m["wordTable"]), unpack(m["groupTable"]), unpack(m["askTable"])
        self.layers = [(unpack(d["w"]), np.array(d["b"])) for d in m["layers"]]
        self.out, self.bias = unpack(m["out"]), np.array(m["outBias"])
        self.column = {}
        for c in self.concepts:
            for p in c["points"]:
                self.column[c["id"], p["id"]] = len(self.column)
        self.asked = {(c["id"], " ".join(clean(p["ask"])[0])): p for c in self.concepts for p in c["points"]}
        for c in self.concepts:   # after all the points: "that mistake is not true"
            for p in c["points"]:
                if p["mistake"]:
                    self.column[c["id"], p["id"] + "!"] = len(self.column)

    def bonus(self, concept: str, question: list[str], point: str) -> float:
        """Whoever was just asked about a point is more likely to be making it, so it takes less to hear that one."""
        about = self.asked.get((concept, " ".join(question)))
        if about is None:
            return 0.0
        return self.asked_bonus if point in ((about["fix"], about["id"] + "!") if about["mistake"] else (about["id"],)) else 0.0

    def places(self, concept: str, question: list[str], answer: list[str]) -> np.ndarray:
        """For every word of the answer: how strongly each point is made there (before the sigmoid)."""
        words = question + answer
        x = np.zeros((len(words), self.word.shape[1]))
        for t, w in enumerate(words):
            x[t] = self.group[letter_groups(w, self.buckets)].mean(0)
            if w in self.index:
                x[t] += self.word[self.index[w]]
        about = self.asked.get((concept, " ".join(question)))
        if about is not None:
            x += self.ask[self.column[concept, about["id"]]]
        h = x
        for (w, b), step in zip(self.layers, self.steps):
            width = h.shape[1]
            wide = np.zeros((len(words), 3 * width))
            for k, shift in enumerate((-step, 0, step)):
                src = np.arange(len(words)) + shift
                ok = (src >= 0) & (src < len(words))
                wide[ok, k * width:(k + 1) * width] = h[src[ok]]
            new = np.maximum(wide @ w.T + b, 0)
            h = new if h is x else h + new
        return (h @ self.out.T + self.bias)[len(question):]

    def hear(self, concept: str, text: str, asked: str = "") -> dict[str, tuple[float, str]]:
        """
        For every point of the concept: how sure the model is that the text makes it, and the words it goes by. A short
        answer may mean something only after the question it answers, so the model reads that first. The question makes no point itself.
        A mistake has a second entry, its name with "!": the text says that it is not true. To a question that has "no" for its
        answer, a no with any reason says so, too, even one the network can't make sense of, as long as it doesn't hear the mistake in it.
        """
        before, (words, source) = clean(asked)[0], clean(text)
        raw = text.split()
        c = next(c for c in self.concepts if c["id"] == concept)
        ids = [p["id"] for p in c["points"]] + [p["id"] + "!" for p in c["points"] if p["mistake"]]
        if not words:
            return {i: (0.0, "") for i in ids}
        z = self.places(concept, before, words)
        out = {}
        for i in ids:
            col = z[:, self.column[concept, i]]
            t = int(col.argmax())
            a, b = source[max(0, t - 4)], source[min(len(words) - 1, t + 4)]
            certain = i.endswith("!") and out[i[:-1]][0] >= 0.5   # it hears the mistake itself: then it must be sure that it is denied
            out[i] = (float(1 / (1 + np.exp(-col[t] - (0 if certain else self.bonus(concept, before, i))))), " ".join(raw[a:b + 1]))
        about = self.asked.get((concept, " ".join(before)))
        if about is not None and about.get("no") and out[about["id"]][0] < 0.5 and out[about["id"] + "!"][0] < 0.5 and says_no(words):
            out[about["id"] + "!"] = (0.5, text)
        return out


def load(path: str = SHIPPED) -> ExplainModel:
    with open(path, encoding="utf-8") as f:
        return ExplainModel(json.load(f))


if __name__ == "__main__":
    for point, (sure, words) in load().hear(*sys.argv[1:4]).items():
        print(f"{point:10} {sure:5.0%}  {words if sure >= 0.5 else ''}")
