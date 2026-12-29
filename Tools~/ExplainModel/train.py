"""
Trains the explanation model: which key ideas and which misunderstandings does a spoken explanation contain?

  python train.py --seed 1 --no-export --out a.json          # trains a model and leaves the shipped files alone
  python train.py --teachers a.json b.json c.json            # one that learns from those, too: tests it, writes report.md and the file the app ships with
  python train.py --ship try.json                            # tests a model trained before and ships it

Needs PyTorch and numpy, and uses the graphics card when there is one. The practice explanations are put together from
the sentences and short answers in data/ (written by a local language model, see generate.py) and the seeds in
concepts.py: mostly one to six pieces, joined the way people talk, without punctuation, with words dropped or misheard
here and there. Half of them are made from what a real speech recognizer wrote down when a computer voice read the pieces out
(spoken.json, see generate.py --speak). In front stands what was asked: the question about the concept, or what a student
in the class wants to know. What the words mean comes from a language model's word table (meaning.py). Several small
models know more together than each of them alone, but the headset has time for one: so the last one also learns what the
others think (--teachers). The tests
(handwritten.json, handwritten-replies.json and blind-test.json) are never trained on. Half of each (dev) was used to choose
the settings, the other half only for the report.
"""

from __future__ import annotations

import argparse
import collections
import difflib
import hashlib
import itertools
import json
import math
import os
import random
import time

import numpy as np
import torch
import torch.nn.functional as F
from torch import nn

from concepts import CONCEPTS, FILLER, JARGON
from textbook import TEXTBOOK
from explain import FORMAT, HERE, SHIPPED, ExplainModel, clean, letter_groups, pack

DATA = os.path.join(HERE, "data")
POINTS = [(c["id"], p["id"]) for c in CONCEPTS for p in c["ideas"] + c["wrong"]]
POINTS += [(c["id"], p["id"] + "!") for c in CONCEPTS for p in c["wrong"]]   # "that mistake is not true"
COLUMN = {k: i for i, k in enumerate(POINTS)}
MARKS = {c["id"]: [p["id"] for p in c["ideas"] + c["wrong"]] + [p["id"] + "!" for p in c["wrong"]] for c in CONCEPTS}   # what each piece is marked for
BUCKETS, DIM, WIDE, STEPS = 4096, 64, 128, (1, 2, 4)
OWN_DROP = LETTER_DROP = 0.4   # how often a word has to do without its own vector, and without its letters, while training
WORD_DROP, NOISE = 0.05, 0.1   # how often it is missing altogether, and how much its numbers shake
ASK_DROP = 0.1                 # how often the network has to find out from the words alone what was asked
TRUST = 0.8                    # with --teachers: how much what they think counts, against the labels
SURE = 6.0                     # how much more a mistake counts that also comes turned round, and the other way
ASKED_LIMIT = 0.2              # so sure the model must be to hear the point that was asked about; for the others it is 0.5
TEXTBOOK_SHARE = 0.08          # how many of the practice explanations are made from textbook.py
TRIES = 1500   # explanations made from sentences kept out of training, to test on
DEVICE = "cuda" if torch.cuda.is_available() else "cpu"

JOINS = ["", "", "", "", "and", "so", "and then", "because", "but", "also", "okay so", "um", "like", "which means", "and also", "well", "you know", "then", "i mean", "for example"]
FILLED = ["um", "uh", "like", "you know", "so", "basically", "kind of", "i guess", "really", "actually"]
TURNS = set("not never no nope nothing none without".split())   # without it, a sentence says the opposite: practice never loses it
SPOILS = TURNS | set("so until any anything ever even just only but pretend assume".split())   # with one of these left, turned_round() makes no sense
LINKS = set("if when whenever because since that which so and then while where who what how but as or unless until once every means mean says say think".split())   # after one of these, "is" isn't what the sentence is about
SOFTENS = set("just simply basically really always actually like exactly literally".split())   # "it is just the speed", but "it is not the speed"
DENIES = set("not no never wrong false incorrect untrue mistake confuse forget".split())   # without its "not", a denial says the opposite
GIVES_NO_REASON = ["yes", "no", "yeah", "nope", "no it is not", "no way", "of course not", "yes of course", "no that is wrong", "no you are wrong", "no i do not think so", "yes i think so", "that is right", "not really", "maybe", "well no"]
# What a speech recognizer may write instead.
MISHEARD = {"hole": "whole", "whole": "hole", "sum": "some", "some": "sum", "brake": "break", "brakes": "breaks", "break": "brake", "there": "their", "their": "there", "two": "to", "to": "two",
            "height": "hight", "curve": "curb", "steep": "deep", "rate": "raid", "slope": "slow", "peak": "peek", "add": "at", "piece": "peace", "pieces": "peaces", "then": "than", "than": "then",
            "sides": "size", "nearer": "near", "right": "write", "by": "buy", "one": "won", "for": "four", "gear": "here", "gears": "years", "slices": "slice", "thinner": "dinner", "inner": "in a",
            "chain": "change", "ends": "end", "tilt": "till", "outer": "out a", "four": "for", "weight": "wait", "way": "weigh", "road": "rode", "speeds": "speed", "times": "time"}


def read(name: str):
    path = os.path.join(DATA, name)
    if not os.path.exists(path):
        return {}
    with open(path, encoding="utf-8") as f:
        return json.load(f)


# ---------------------------------------------------------------------------------------------- sentences and their labels


SPOKEN = read("spoken.json")
SPOKEN_TO_THE_APP = read("blind-test-heard.json")   # the blind test only


def words_of(text: str) -> str:
    """The text as the model reads it. Two texts with the same words are the same text to it."""
    return " ".join(clean(text)[0])


TESTED = {words_of(e["text"]) for name in ("handwritten.json", "handwritten-replies.json", "blind-test.json", "textbook-test.json") for e in read(name)}


class Piece:
    """
    A sentence with, for each point of its concept: 1 it makes the point, 0 it doesn't, -1 nobody is sure. `heard` is what
    the speech recognizer made of it. It is not `clear` where half of the words are lost, or the "not" of a denial: nobody
    could tell the point from that, so the model doesn't practise on it. The tests take what the recognizer wrote as it is.
    """
    __slots__ = ("words", "heard", "clear", "concept", "kind", "marks")   # a mark of 2 or -2: surely, whatever the teachers think

    def __init__(self, text: str, concept: str | None, kind: str, marks: dict[str, int]):
        self.words, self.concept, self.kind, self.marks = clean(text)[0], concept, kind, marks
        self.heard = clean(SPOKEN.get(text, text))[0]
        same = sum(b.size for b in difflib.SequenceMatcher(None, self.words, self.heard, autojunk=False).get_matching_blocks())
        flipped = kind.endswith("!") and DENIES & set(self.words) and not DENIES & set(self.heard)
        self.clear = same >= 0.5 * len(self.words) and not flipped


def held_out(sentence: str) -> bool:
    """One sentence in ten is kept out of training."""
    return int(hashlib.md5(words_of(sentence).encode()).hexdigest(), 16) % 10 == 0


def turned_round(words: list[str]) -> list[str] | None:
    """
    A mistake that says the opposite, in nearly the same words. Many say that something can't be, "the graph can never go
    past it": without its "not", that is no mistake any more. Others get one: "a limit is not the highest value it reaches".
    None where it isn't that simple.
    """
    at = next((i for i, w in enumerate(words) if w in ("is", "are")), 0)
    if 0 < at <= 5 and not SPOILS & set(words) and not LINKS & set(words[:at]):
        rest = words[at + 1:]
        while rest and rest[0] in SOFTENS:
            rest = rest[1:]
        if len(rest) > 1 and rest[0] in ("a", "an", "the", "my", "your"):
            return words[:at + 1] + ["not"] + rest
    at = next((i for i, w in enumerate(words) if w in ("not", "never")), 0)
    if at < 2 or at == len(words) - 1:
        return None
    before, after, rest = words[at - 1], words[at + 1], words[:at] + words[at + 1:]
    simple = before in ("can", "could", "will") or after == "allowed" or before in ("do", "does") and after in ("matter", "affect", "need") or (before, after) == ("does", "change") or words[at] == "never" and not after.endswith("ing")
    return rest if simple and not SPOILS & set(rest) and "at all" not in " ".join(rest) else None


def second_look(marks: dict[str, int], key: str, checked: dict) -> dict[str, int]:
    """The label of a text after the language model read it again (checked.json): where it disagrees with the writer, nobody is sure."""
    second = checked.get(key)
    if second is None:
        return marks
    # A denied mistake stays a "no" for that mistake, and nobody asked the model whether a text denies one.
    return {i: v if i.endswith("!") or (i in second) == bool(v) else 0 if marks.get(i + "!") == 1 else -1 for i, v in marks.items()}


def sentences() -> tuple[list[Piece], list[Piece]]:
    phrases, checked = read("phrases.json"), read("checked.json")
    train, kept = [], []
    for c in CONCEPTS:
        ids = MARKS[c["id"]]
        fixes = {p["id"] + "!": p["fix"] for p in c["wrong"]}
        # The idea behind a mistake may well say that the mistake is wrong.
        label = lambda kind: {i: -1 if fixes.get(i) == kind else int(i == kind) for i in ids}
        for p in c["ideas"] + c["wrong"]:
            for s in p["say"] + [p["card"]]:
                train.append(Piece(s, c["id"], p["id"], label(p["id"])))
            # What the board says when the learner goes back to the source for it.
            own = {p["id"]: 0, p["fix"]: 1, p["id"] + "!": 1} if p in c["wrong"] else {p["id"]: 1}
            train.append(Piece(p["review"], c["id"], "review " + p["id"], {i: own.get(i, 0 if i in [w["id"] for w in c["wrong"]] else -1) for i in ids}))
        for key in [k for k in phrases if k.startswith(c["id"] + ".")]:
            kind = key.split(".", 1)[1]
            for s in phrases[key]:
                (kept if held_out(s) else train).append(Piece(s, c["id"], kind, second_look(label(kind), f"{c['id']}|{s}", checked)))
        for p in c["wrong"]:
            for one in [x for x in train if x.concept == c["id"] and x.kind == p["id"] and x.marks[p["id"]] == 1]:
                opposite = turned_round(one.words)
                if opposite:
                    one.marks = {**one.marks, p["id"]: 2, p["id"] + "!": -2}
                    one.clear = one.clear and bool(TURNS & set(one.words)) == bool(TURNS & set(one.heard))   # where the recognizer lost the "not", it says the opposite
                    train.append(Piece(" ".join(opposite), c["id"], p["id"] + "!", {**label(p["id"] + "!"), p["id"]: -2, p["id"] + "!": 2}))
        # A question read back explains nothing. The one about a mistake may sound like it, though.
        for q, about in [(c["question"], "")] + [(p["ask"], p["id"] if p in c["wrong"] else "") for p in c["ideas"] + c["wrong"]]:
            for pieces in (train, kept):
                pieces.append(Piece(q, c["id"], "question", {i: -1 if i == about else 0 for i in ids}))
        for s, makes in TEXTBOOK[c["id"]]:   # the teachers have never seen these, so the label counts
            train.append(Piece(s, c["id"], "textbook", {i: 2 if i in makes.split() else -2 for i in ids}))
    for s in FILLER + GIVES_NO_REASON + phrases.get("filler", []):
        (kept if held_out(s) else train).append(Piece(s, None, "filler", {}))
    seeds = {words_of(s) for c in CONCEPTS for p in c["ideas"] + c["wrong"] for s in p["say"] + [p["card"], p["review"]]}   # these are always trained on
    fair = lambda pieces, known: [p for p in pieces if p.kind == "question" or " ".join(p.words) not in known]
    return fair(train, TESTED), fair(kept, TESTED | seeds)


def replies() -> tuple[dict, dict]:
    """Short answers to what a student asks (generate.py --replies), by concept and question."""
    train, kept = collections.defaultdict(list), collections.defaultdict(list)
    checked = read("checked.json")
    for e in read("replies.json"):
        if words_of(e["text"]) in TESTED:
            continue
        key = f"{e['concept']}?{e['asked']}|{e['text']}"
        # Nobody was asked whether these say that a mistake is wrong. What makes no point at all doesn't.
        nothing = not e["has"] and not checked.get(key)
        marks = {i: (0 if nothing else -1) if i.endswith("!") else int(i in e["has"]) for i in MARKS[e["concept"]]}
        (kept if held_out(e["text"]) else train)[e["concept"], e["asked"]].append(Piece(e["text"], e["concept"], "reply", second_look(marks, key, checked)))
    return train, kept


def whole_explanations() -> tuple[list, list]:
    """Explanations written in one go (generate.py --explain), with the points they were asked to make."""
    train, kept = [], []
    checked = read("checked.json")
    for e in read("explanations.json"):
        if words_of(e["text"]) in TESTED:
            continue
        marks = {i: -1 if i.endswith("!") else int(i in e["has"]) for i in MARKS[e["concept"]]}
        marks = second_look(marks, f"{e['concept']}|{e['text']}", checked)
        (kept if held_out(e["text"]) else train).append((e["concept"], [Piece(e["text"], e["concept"], "whole", marks)]))
    return train, kept


class Texts:
    """Everything there is to practise on, and the tenth of it that is kept out of training to test on."""

    def __init__(self):
        self.sentences, self.kept_sentences = sentences()
        self.wholes, self.kept_wholes = whole_explanations()
        self.answers, self.kept_answers = replies()
        together = lambda some, wholes, answers: some + [p for _, ps in wholes for p in ps] + [p for ps in answers.values() for p in ps]
        self.practice = together(self.sentences, self.wholes, self.answers)
        self.kept = together(self.kept_sentences, self.kept_wholes, self.kept_answers)

    def tests(self, by_ear: bool) -> list[tuple]:
        """Explanations put together from the texts kept out of training: always the same ones, as typed or as heard."""
        mixer = Mixer(self.kept_sentences, self.kept_wholes, self.kept_answers, random.Random(99))
        return [practise(mixer, False, float(by_ear)) for _ in range(TRIES)]


class Mixer:
    """Puts practice explanations together."""

    def __init__(self, pieces: list[Piece], wholes: list, answers: dict, rng: random.Random):
        self.rng, self.wholes, self.answers = rng, wholes, answers
        self.by_kind = collections.defaultdict(list)
        for p in pieces:
            self.by_kind[p.concept, p.kind].append(p)
        self.noes = [p for p in self.by_kind[None, "filler"] if p.words[0] in ("no", "nope")]
        self.others = {c["id"]: [p for p in pieces if p.concept not in (None, c["id"]) and p.kind != "vague"] for c in CONCEPTS}

    def pick(self, concept, kind):
        have = self.by_kind.get((concept, kind))
        return self.rng.choice(have) if have else None

    def explanation(self) -> tuple[str, str, list[Piece]]:
        """The concept, the question it answers, and the pieces."""
        r, what = self.rng, self.rng.random()
        if self.wholes and what < 0.18:
            c, pieces = r.choice(self.wholes)
            return c, next(x["question"] for x in CONCEPTS if x["id"] == c), pieces
        c = r.choice(CONCEPTS)
        points = c["ideas"] + c["wrong"]
        asked, out = c["question"], []
        if r.random() < TEXTBOOK_SHARE:   # the way a textbook says it, alone or among other things
            out += r.sample(self.by_kind[c["id"], "textbook"], r.choice([1, 1, 1, 2, 3])) if self.by_kind.get((c["id"], "textbook")) else []
            if r.random() < 0.3:
                out.insert(r.randint(0, len(out)), self.pick(c["id"], r.choice(c["ideas"])["id"]))
            if r.random() < 0.2:
                out.insert(0, self.pick(None, "filler"))
            return c["id"], r.choice([asked] * 3 + [p["ask"] for p in points]), [p for p in out if p]
        answered = [p for p in points if self.answers.get((c["id"], p["id"]))]
        if answered and what < 0.43:   # a short answer to a student, sometimes with more around it
            p = r.choice(answered)
            asked = p["ask"]
            out.append(r.choice(self.answers[c["id"], p["id"]]))
            if r.random() < 0.15:
                out.insert(0, self.pick(None, "filler"))
            if r.random() < 0.15:
                out.append(self.pick(c["id"], r.choice(points)["id"]))
        elif what < 0.58:   # one sentence for an answer
            p = r.choice(points)
            kind = r.choice([p["id"], p["id"], p["id"], "vague", "review " + p["id"], p["id"] + "!", p["id"] + "!"])
            out.append(self.pick(c["id"], kind) or self.pick(c["id"], p["id"]))
            if kind.endswith("!") and p in c["wrong"] and r.random() < 0.3:   # "no, that isn't so", and what is
                out.append(self.pick(c["id"], p["fix"]))
            if kind.endswith("!") and p in c["wrong"] and self.noes and r.random() < 0.4:
                out.insert(0, r.choice(self.noes))
            asked = r.choice([asked] + [q["ask"] for q in points if p["id"] in (q["id"], q.get("fix")) or p.get("fix") == q["id"]])
        elif what < 0.61:   # the question read back
            p = r.choice(points)
            asked = p["ask"]
            out.append(next(q for q in self.by_kind[c["id"], "question"] if q.words == clean(asked)[0]))
            if r.random() < 0.7:
                out.insert(r.randint(0, 1), self.pick(None, "filler"))
        elif what < 0.68:   # nothing that explains anything
            asked = r.choice([asked, r.choice(points)["ask"]])
            for _ in range(r.choice([1, 1, 2, 3])):
                out.append(self.pick(None, "filler") if r.random() < 0.6 else self.pick(c["id"], r.choice(["vague", "vague", "question"])))
        else:
            asked = r.choice([asked] * 6 + [r.choice(points)["ask"]] * 2 + [""])
            chance = r.random()
            out += [self.pick(c["id"], p["id"]) for p in c["ideas"] if r.random() < chance]
            for p in c["wrong"]:
                if r.random() < 0.15:
                    out.append(self.pick(c["id"], p["id"]))
                elif r.random() < 0.12:
                    out.append(self.pick(c["id"], p["id"] + "!"))
            out += [self.pick(c["id"], "vague") for _ in range(r.choice([0, 0, 0, 1, 1, 2]))]
            if r.random() < 0.5:
                r.shuffle(out)
            for _ in range(r.choice([0, 0, 1, 1, 2])):
                out.insert(r.randint(0, len(out)), self.pick(None, "filler"))
            if r.random() < 0.15:   # something about another concept
                out.insert(r.randint(0, len(out)), r.choice(self.others[c["id"]]))
        return c["id"], asked, [p for p in out if p]


def practise(mixer: Mixer, noisy: bool, spoken: float) -> tuple:
    """
    One explanation to learn from or to test on: its concept, the words of the question and of the answer, and where each
    piece is and what it says. `spoken` is the chance that the words are those of the speech recognizer.
    """
    c, asked, pieces = mixer.explanation()
    words, spans = speak(pieces, mixer.rng, noisy, mixer.rng.random() < spoken)
    return c, clean(asked)[0], words, spans, marks_for(c, pieces)


def speak(pieces: list[Piece], rng: random.Random, noisy: bool, by_ear: bool) -> tuple[list[str], list[tuple[int, int]]]:
    """The words of an explanation, and where each piece starts and ends."""
    words, spans = [], []
    for p in pieces:
        if words:
            words += rng.choice(JOINS).split()
        start = len(words)
        own = p.heard if by_ear and (p.clear or not noisy) else p.words   # noisy: to practise on
        for w in own:
            if noisy:
                x = rng.random()
                if x < 0.03 and len(own) > 4 and w not in TURNS:
                    continue
                if x < 0.05:
                    words.append(rng.choice(FILLED).split()[0])
                if w in MISHEARD and rng.random() < 0.08:
                    words += MISHEARD[w].split()
                    continue
            words.append(w)
        spans.append((start, max(len(words), start + 1)))
    return words or ["um"], spans


# ---------------------------------------------------------------------------------------------- the network


class Net(nn.Module):
    """
    A word is the sum of its letter groups, of what it means (meaning.py) and of a vector of its own. While training, each of
    these is missing now and then, and so are whole words, so that none is needed. The app gets the last two as one table.
    """

    def __init__(self, words: list[str], meaning: np.ndarray, drop: float):
        super().__init__()
        flat, offsets = [], []
        for w in words:
            offsets.append(len(flat))
            flat += letter_groups(w, BUCKETS)
        self.register_buffer("flat", torch.tensor(flat))
        self.register_buffer("offsets", torch.tensor(offsets))
        self.register_buffer("meaning", torch.tensor(meaning, dtype=torch.float))
        self.register_buffer("needed", torch.tensor([w in TURNS for w in words]))
        self.project = nn.Parameter(torch.randn(meaning.shape[1], DIM) * 0.3)
        self.word = nn.Parameter(torch.zeros(len(words), DIM))
        self.group = nn.Parameter(torch.randn(BUCKETS, DIM) * 0.3)
        self.ask = nn.Parameter(torch.zeros(len(ASKED), DIM))   # what was asked about, for words too far from the question to see it
        self.layers = nn.ModuleList([nn.Conv1d(DIM if i == 0 else WIDE, WIDE, 3, padding=s, dilation=s) for i, s in enumerate(STEPS)])
        self.out = nn.Linear(WIDE, len(POINTS))
        nn.init.constant_(self.out.bias, -3)
        self.drop = drop

    def table(self) -> torch.Tensor:
        """What the app stores for each word next to its letter groups."""
        return self.meaning @ self.project + self.word

    def forward(self, ids: torch.Tensor, mask: torch.Tensor, asked: torch.Tensor) -> torch.Tensor:
        """`asked`: the number of the point that was asked about, or -1."""
        letters = F.embedding_bag(self.flat, self.group, self.offsets, mode="mean")[ids]
        if self.training:
            keep = lambda p: (torch.rand(ids.shape, device=ids.device) >= p)[..., None]
            known = keep(0.15)   # a word it never saw will be only its letters
            x = letters * (keep(LETTER_DROP) | ~known) + (F.embedding(ids, self.meaning @ self.project) + F.embedding(ids, self.word) * keep(OWN_DROP)) * known
            x = (x + torch.randn_like(x) * NOISE) * (keep(WORD_DROP) | self.needed[ids][..., None])
        else:
            x = letters + F.embedding(ids, self.table())
        x = x + torch.where((asked >= 0)[:, None], F.embedding(asked.clamp(min=0), self.ask), 0.0)[:, None]
        m = mask[:, None].float()
        h = F.dropout(x, self.drop, self.training).transpose(1, 2) * m
        for i, layer in enumerate(self.layers):
            new = F.relu(layer(h)) * m
            h = new if i == 0 else h + F.dropout(new, self.drop, self.training)
        return self.out(F.dropout(h.transpose(1, 2), self.drop, self.training))


COLUMNS = {c: [COLUMN[c, i] for i in ids] for c, ids in MARKS.items()}
ASKED = {words_of(p["ask"]): COLUMN[c["id"], p["id"]] for c in CONCEPTS for p in c["ideas"] + c["wrong"]}


def teacher(path: str, words: list[str]) -> Net:
    """A model trained before, as a network that only says what it thinks."""
    with open(path, encoding="utf-8") as f:
        m = ExplainModel(json.load(f))
    net = Net(words, np.zeros((len(words), 1)), 0.0)
    new = {"word": np.stack([m.word[m.index[w]] if w in m.index else np.zeros(DIM) for w in words]), "group": m.group, "ask": m.ask, "out.weight": m.out, "out.bias": m.bias}
    for i, (w, b) in enumerate(m.layers):   # the other way round than in export()
        new[f"layers.{i}.weight"], new[f"layers.{i}.bias"] = w.reshape(len(w), 3, -1).transpose(0, 2, 1), b
    net.load_state_dict({**net.state_dict(), **{k: torch.tensor(v, dtype=torch.float) for k, v in new.items()}})
    return net.to(DEVICE).eval().requires_grad_(False)


def distance(z: torch.Tensor, labels: torch.Tensor, teachers: list[torch.Tensor]) -> torch.Tensor:
    """How far the network is from the labels (see marks_for), and from what its teachers think on average."""
    there, known, surely = z > -1e8, labels != -1, labels.abs() == 2   # a piece may have lost all of its words
    labels = (labels > 0).float()
    if not teachers:
        return F.binary_cross_entropy_with_logits(z[there & known], labels[there & known])
    think = torch.stack([torch.sigmoid(t) for t in teachers]).mean(0)
    aim = torch.where(surely, labels, torch.where(known, (1 - TRUST) * labels + TRUST * think, think))
    return (F.binary_cross_entropy_with_logits(z[there], aim[there], reduction="none") * torch.where(surely, SURE, torch.where(known, 1.0, TRUST))[there]).mean()


def loss_of(net: Net, teachers: list[Net], batch, index: dict[str, int]) -> torch.Tensor:
    n, longest = len(batch), max(len(q) + len(w) for _, q, w, _, _ in batch)
    ids = np.zeros((n, longest), np.int64)
    mask, said = np.zeros((n, longest), bool), np.zeros((n, longest), bool)   # there is a word; the learner said it
    seg, want = np.full((n, longest), -1, np.int64), []
    whole = np.zeros((n, 8), np.float32)
    count = 0
    for b, (_, question, words, spans, marks) in enumerate(batch):
        q, end = len(question), len(question) + len(words)
        ids[b, :end] = [index[w] for w in question + words]
        mask[b, :end] = said[b, q:end] = True
        union = [0] * 8
        for (s, e), row in zip(spans, marks):
            seg[b, q + s:q + e] = count
            want.append(row)
            count += 1
            union = [max(u, v) if max(u, v) > 0 else -1 if -1 in (u, v) else min(u, v) for u, v in zip(union, row)]   # what one piece says is said
        whole[b] = union
    columns = torch.tensor([COLUMNS[b[0]] for b in batch], device=DEVICE)
    ids, mask, said, seg, whole = (torch.from_numpy(a).to(DEVICE) for a in (ids, mask, said, seg, whole))
    asked = torch.tensor([ASKED.get(" ".join(b[1]), -1) for b in batch], device=DEVICE)
    asked = torch.where(torch.rand(n, device=DEVICE) < ASK_DROP, -1, asked)
    places = lambda of: of(ids, mask, asked).gather(2, columns[:, None].expand(-1, longest, -1))   # only the concept asked about
    top = lambda z: z.masked_fill(~said[..., None], -1e9).amax(1)
    z = places(net)
    with torch.no_grad():
        others = [places(t) for t in teachers]
    loss = distance(top(z), whole, [top(o) for o in others])
    if count:   # and per piece, so the right words get the credit
        inside = seg >= 0
        parts = lambda z: torch.full((count, 8), -1e9, device=DEVICE).scatter_reduce(0, seg[inside][:, None].expand(-1, 8), z[inside], "amax")
        loss = loss + 0.7 * distance(parts(z), torch.tensor(want, dtype=torch.float, device=DEVICE), [parts(o) for o in others])
    return loss


def marks_for(concept: str, pieces: list[Piece]) -> list[list[int]]:
    """For each piece and each point: 1 it makes the point, 0 it doesn't, -1 nobody is sure; 2 and -2 are 1 and 0 where the teachers are known to be wrong."""
    ids = MARKS[concept]
    out = []
    for p in pieces:
        if p.concept == concept:
            out.append([p.marks[i] for i in ids])
        else:   # talk about another concept may still touch on this one, so nobody is sure; filler makes no point
            out.append([0 if p.concept is None else -1] * 8)
    return out


# ---------------------------------------------------------------------------------------------- testing


def score(pairs) -> dict[str, float]:
    """Precision, recall and F1 over (sure, truth) pairs."""
    tp = sum(1 for p, t in pairs if p >= 0.5 and t)
    fp = sum(1 for p, t in pairs if p >= 0.5 and not t)
    fn = sum(1 for p, t in pairs if p < 0.5 and t)
    return {"precision": tp / max(1, tp + fp), "recall": tp / max(1, tp + fn), "f1": 2 * tp / max(1, 2 * tp + fp + fn), "n": len(pairs)}


def as_said(text: str, by_ear: bool | str) -> str:
    """A test text as it was written, or as a speech recognizer wrote it down after a computer voice had read it out: Windows' own, or the "app"'s."""
    return text if not by_ear else SPOKEN_TO_THE_APP[text] if by_ear == "app" else SPOKEN[text]


def misheard(by_ear: bool | str) -> float:
    """How many of the words of the blind test a recognizer gets wrong, leaves out or makes up."""
    errors = total = 0
    for e in read("blind-test.json"):
        said, heard = clean(e["text"])[0], clean(as_said(e["text"], by_ear))[0]
        row = list(range(len(heard) + 1))
        for i, word in enumerate(said, 1):
            before, row[0] = row[0], i
            for j, other in enumerate(heard, 1):
                before, row[j] = row[j], min(row[j] + 1, row[j - 1] + 1, before + (word != other))
        errors, total = errors + row[-1], total + len(said)
    return errors / total


def on_handwritten(model: ExplainModel, which: str, by_ear: bool = False) -> tuple[dict, dict, list[str]]:
    """Scores for the ideas and for the mistakes, and every explanation with an error in it."""
    ideas, wrong, errors = [], [], []
    for k, e in enumerate(read("handwritten.json")):
        if (k % 2 == 0) != (which == "dev"):
            continue
        c = next(c for c in CONCEPTS if c["id"] == e["concept"])
        text = as_said(e["text"], by_ear)
        heard = model.hear(e["concept"], text, c["question"])
        bad = []
        for p in c["ideas"] + c["wrong"]:
            if p["id"] in e.get("maybe", []):
                continue
            truth, sure = p["id"] in e["has"], heard[p["id"]][0]
            (wrong if p in c["wrong"] else ideas).append((sure, truth))
            if truth != (sure >= 0.5):
                bad.append(f"{'missed' if truth else 'imagined'} {p['id']} ({sure:.0%})")
        if bad:
            errors.append(f"{e['concept']}: {', '.join(bad)}: {text[:150]}")
    return score(ideas), score(wrong), errors


def on_replies(model: ExplainModel, which: str, by_ear: bool = False) -> tuple[dict, dict, dict, list[str]]:
    """The same for short answers to the class; and of the ones that say nothing, how many it hears nothing in."""
    ideas, wrong, silent, errors = [], [], [], []
    for e in read("handwritten-replies.json"):
        if e["set"] != which:
            continue
        c = next(c for c in CONCEPTS if c["id"] == e["concept"])
        asks = next(p["ask"] for p in c["ideas"] + c["wrong"] if p["id"] == e["asked"])
        text = as_said(e["text"], by_ear)
        heard = {k: v[0] for k, v in model.hear(c["id"], text, asks).items()}
        right = {p["id"]: heard.pop(p["id"] + "!") for p in c["wrong"]}
        for p in c["ideas"] + c["wrong"]:
            (wrong if p in c["wrong"] else ideas).append((heard[p["id"]], p["id"] in e["has"]))
        if not e["has"] and e["asked"] in right:
            heard[e["asked"] + "!"] = right[e["asked"]]
        if not e["has"]:
            silent.append(max(heard.values()) < 0.5)
        bad = [f"{'missed' if i in e['has'] else 'imagined'} {i} ({s:.0%})" for i, s in heard.items() if (i in e["has"]) != (s >= 0.5)]
        if bad:
            errors.append(f"{e['concept']}: {', '.join(bad)}: {asks} -- {text}")
    return score(ideas), score(wrong), {"silent": sum(silent), "n": len(silent)}, errors


def closes(c: dict, asked: str, yes) -> bool:
    """Whether an answer closes the gap it was asked about, by the rule of Learning/Explanation.cs. `yes(point)` is what was said, or heard."""
    p = next(p for p in c["ideas"] + c["wrong"] if p["id"] == asked)
    return yes(p["fix"]) or yes(asked + "!") if p in c["wrong"] else yes(asked)


def on_blind(model: ExplainModel, which: str, by_ear: bool | str = False) -> dict:
    """
    The test that other agents wrote without seeing the practice material (blind-test.json); "maybe" is what a second,
    blind reader wasn't sure of. For answers: how many that close the gap are accepted, and how many that don't are refused,
    after a question about something missing ("idea") and after one about a mistake.
    """
    out = {k: [] for k in ("explanation ideas", "explanation mistakes", "answer ideas", "answer mistakes")}
    accepted, refused, errors = {"idea": [], "mistake": []}, {"idea": [], "mistake": []}, []
    for e in read("blind-test.json"):
        if e["set"] != which:
            continue
        c = next(c for c in CONCEPTS if c["id"] == e["concept"])
        asks = next((p["ask"] for p in c["ideas"] + c["wrong"] if p["id"] == e["asked"]), c["question"])
        text = as_said(e["text"], by_ear)
        heard = {k: v[0] for k, v in model.hear(c["id"], text, asks).items()}
        bad = []
        for p in c["ideas"] + c["wrong"]:
            if p["id"] in e["maybe"]:
                continue
            sure, truth = heard[p["id"]], p["id"] in e["has"]
            out[("answer " if e["asked"] else "explanation ") + ("mistakes" if p in c["wrong"] else "ideas")].append((sure, truth))
            if truth != (sure >= 0.5):
                bad.append(f"{'missed' if truth else 'imagined'} {p['id']} ({sure:.0%})")
        if e["asked"]:
            truth = closes(c, e["asked"], lambda i: i in e["has"])
            if truth or not closes(c, e["asked"], lambda i: i in e["has"] or i in e["maybe"]):   # else the readers don't agree on it
                (accepted if truth else refused)["mistake" if e["asked"] in [p["id"] for p in c["wrong"]] else "idea"].append(closes(c, e["asked"], lambda i: heard[i] >= 0.5) == truth)
                if closes(c, e["asked"], lambda i: heard[i] >= 0.5) != truth:
                    bad.append("refused" if truth else "accepted")
        if bad:
            errors.append(f"{c['id']}{'?' + e['asked'] if e['asked'] else ''}: {', '.join(bad)}: {text[:170]}")
    count = lambda answers: {k: (sum(v), len(v)) for k, v in answers.items()}
    return {**{k: score(v) for k, v in out.items()}, "accepted": count(accepted), "refused": count(refused), "errors": errors}


def on_textbook(model: ExplainModel) -> tuple[dict, list[str]]:
    """Sentences as in a textbook (textbook-test.json): every point, ideas and mistakes together."""
    pairs, errors = [], []
    for e in read("textbook-test.json"):
        c = next(c for c in CONCEPTS if c["id"] == e["concept"])
        heard = model.hear(c["id"], e["text"], c["question"])
        bad = []
        for p in c["ideas"] + c["wrong"]:
            sure, truth = heard[p["id"]][0], p["id"] in e["has"]
            pairs.append((sure, truth))
            if truth != (sure >= 0.5):
                bad.append(f"{'missed' if truth else 'imagined'} {p['id']} ({sure:.0%})")
        if bad:
            errors.append(f"{c['id']}: {', '.join(bad)}: {e['text']}")
    return score(pairs), errors


def on_mixed(model: ExplainModel, tests) -> tuple[dict, dict, dict, dict]:
    ideas, wrong, right, each = [], [], [], collections.defaultdict(list)
    for c, question, words, _, marks in tests:
        z = model.places(c, question, words)
        mistakes = [p["id"] for x in CONCEPTS if x["id"] == c for p in x["wrong"]]
        for i, p in enumerate(MARKS[c]):
            col = [m[i] for m in marks]
            if -1 in col and 1 not in col:
                continue
            sure, truth = 1 / (1 + np.exp(-z[:, COLUMN[c, p]].max() - model.bonus(c, question, p))), 1 in col
            (right if p.endswith("!") else wrong if p in mistakes else ideas).append((sure, truth))
            each[c, p].append((sure, truth))
    return score(ideas), score(wrong), score(right), {k: score(v) for k, v in each.items()}


def rates(model: ExplainModel) -> dict:
    """
    How often it hears what was said, and what nobody said, in the dev half of the blind test: once as typed and once as
    the speech recognizer heard it. simulate_explain.py gives its learners a listener as good as that. A "correction" is an
    answer to a question about a mistake; with some that are accepted the idea behind it is heard, too. Half a case is added
    on both sides, so that no rate is 0 or 1.
    """
    n = {"explanation": collections.defaultdict(list), "answer": collections.defaultdict(list)}
    blind = [e for e in read("blind-test.json") if e["set"] == "dev"]
    for e, by_ear in itertools.product([e for e in blind if not e["asked"]], (False, True)):
        c = next(c for c in CONCEPTS if c["id"] == e["concept"])
        heard = model.hear(c["id"], as_said(e["text"], by_ear), c["question"])
        for p in c["ideas"] + c["wrong"]:
            if p["id"] not in e["maybe"]:
                n["explanation"][("mistake" if p in c["wrong"] else "idea") + ("" if p["id"] in e["has"] else " imagined")].append(heard[p["id"]][0] >= 0.5)
    for e, by_ear in itertools.product([e for e in blind if e["asked"]], (False, True)):
        c = next(c for c in CONCEPTS if c["id"] == e["concept"])
        asked = next(p for p in c["ideas"] + c["wrong"] if p["id"] == e["asked"])
        heard = {k: v[0] >= 0.5 for k, v in model.hear(c["id"], as_said(e["text"], by_ear), asked["ask"]).items()}
        unsure = e["maybe"]
        truth = closes(c, asked["id"], lambda i: i in e["has"])
        if truth == closes(c, asked["id"], lambda i: i in e["has"] or i in unsure):
            accepted = closes(c, asked["id"], lambda i: heard[i])
            n["answer"][("correction" if asked in c["wrong"] else "idea") + ("" if truth else " imagined")].append(accepted)
            if truth and accepted and asked in c["wrong"]:
                n["answer"]["idea in a correction"].append(heard[asked["fix"]])
        for p in c["ideas"] + c["wrong"]:
            if p["id"] in unsure or p["id"] == asked.get("fix", asked["id"]):   # the idea that closes this gap is counted above
                continue
            if p in c["wrong"]:
                n["answer"]["mistake" if p["id"] in e["has"] else "mistake imagined"].append(heard[p["id"]])
            elif p["id"] not in e["has"]:
                n["answer"]["other idea imagined"].append(heard[p["id"]])
    return {k: {i: round((sum(v) + 0.5) / (len(v) + 1), 4) for i, v in d.items()} for k, d in n.items()}


# ---------------------------------------------------------------------------------------------- the file for the app


def export(net: Net, words: list[str], common: int) -> dict:
    """`common`: so many of the words are good enough to be suggested to someone who types."""
    sd = {k: v.detach().cpu().numpy() for k, v in net.state_dict().items()}
    concepts = [{"id": c["id"], "skill": c["skill"], "title": c["title"], "question": c["question"],
                 "points": [{"id": p["id"], "mistake": p in c["wrong"], **{k: p[k] for k in ("name", "ask", "review", "card", "fix", "no") if k in p}} for p in c["ideas"] + c["wrong"]]} for c in CONCEPTS]
    layers = []
    for i in range(len(STEPS)):
        w = sd[f"layers.{i}.weight"]   # (out, in, 3) becomes (out, 3 * in): the word before, the word itself, the word after
        layers.append({"w": pack(w.transpose(0, 2, 1).reshape(w.shape[0], -1)), "b": [float(f"{x:.6g}") for x in sd[f"layers.{i}.bias"]]})
    return {"format": FORMAT, "concepts": concepts, "jargon": JARGON, "buckets": BUCKETS, "steps": list(STEPS), "words": " ".join(words[:common]), "moreWords": " ".join(words[common:]),
            "askedBonus": round(-math.log(ASKED_LIMIT / (1 - ASKED_LIMIT)), 6), "wordTable": pack(net.table().detach().cpu().numpy()), "groupTable": pack(sd["group"]), "askTable": pack(sd["ask"]), "layers": layers, "out": pack(sd["out.weight"]), "outBias": [float(f"{x:.6g}") for x in sd["out.bias"]]}


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--steps", type=int, default=10000)
    ap.add_argument("--batch", type=int, default=128)
    ap.add_argument("--lr", type=float, default=3e-3)
    ap.add_argument("--drop", type=float, default=0.2)
    ap.add_argument("--decay", type=float, default=0.02)
    ap.add_argument("--spoken", type=float, default=0.5, help="how many of the practice explanations are as the speech recognizer heard them")
    ap.add_argument("--seed", type=int, default=4)
    ap.add_argument("--teachers", nargs="+", default=[], help="models that --out wrote here: learn what they think, too")
    ap.add_argument("--no-export", action="store_true")
    ap.add_argument("--errors", action="store_true", help="list the dev explanations and answers with an error")
    ap.add_argument("--out", help="also write the model here, for trying things out")
    ap.add_argument("--ship", help="don't train: take the model that --out wrote here")
    a = ap.parse_args()
    texts = Texts()
    if a.ship:
        with open(a.ship, encoding="utf-8") as f:
            data = json.load(f)
    else:
        data = learn(texts, a)
        if a.out:
            write(a.out, data)
    if a.errors:
        for ear in (False, True):
            print("\n".join(on_handwritten(ExplainModel(data), "dev", ear)[2] + on_replies(ExplainModel(data), "dev", ear)[3]))
    if not a.no_export:
        ship(data, texts)


def write(path: str, data: dict) -> None:
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, ensure_ascii=False, separators=(",", ":"))


def learn(texts: Texts, a: argparse.Namespace) -> dict:
    """Trains the network, and returns it as the app reads it."""
    rng = random.Random(a.seed)
    torch.manual_seed(a.seed)
    by_ear = [p for p in texts.practice if p.clear and p.heard != p.words]
    print(f"{len(texts.sentences)} sentences to train on ({sum(-1 in p.marks.values() for p in texts.sentences)} with a doubtful label), {len(texts.kept_sentences)} kept out; "
          f"{len(texts.wholes)} whole explanations, {len(texts.kept_wholes)} kept out; {sum(map(len, texts.answers.values()))} short answers, {sum(map(len, texts.kept_answers.values()))} kept out; "
          f"the speech recognizer heard {len(by_ear)} of the texts to train on differently, and {sum(not p.clear for p in texts.practice)} too badly to practise on", flush=True)

    written = collections.Counter(w for p in texts.practice for w in p.words)
    common = [w for w, n in written.most_common() if n >= 2]
    more = set(written) | {w for p in by_ear for w in p.heard} | {w for j in JOINS + FILLED + list(MISHEARD.values()) for w in j.split()}
    words = common + sorted(more - set(common))
    index = {w: i for i, w in enumerate(words)}
    with np.load(os.path.join(DATA, "meaning.npz")) as z:
        known = dict(zip(str(z["words"]).split(), z["vectors"] * z["step"]))
    unknown = [w for w in words if w not in known]
    net = Net(words, np.stack([known.get(w, np.zeros_like(known["the"])) for w in words]), a.drop).to(DEVICE)
    print(f"{len(words)} words ({len(unknown)} without a meaning: {' '.join(unknown[:20])}); {sum(p.numel() for p in net.parameters())} numbers to learn", flush=True)

    teachers = [teacher(path, words) for path in a.teachers]
    mixer = Mixer(texts.sentences, texts.wholes, texts.answers, rng)
    opt = torch.optim.AdamW(net.parameters(), a.lr, weight_decay=a.decay)
    plan = torch.optim.lr_scheduler.OneCycleLR(opt, a.lr, total_steps=a.steps, pct_start=0.1)
    t0, running = time.time(), []
    for step in range(1, a.steps + 1):
        net.train()
        loss = loss_of(net, teachers, [practise(mixer, True, a.spoken) for _ in range(a.batch)], index)
        opt.zero_grad()
        loss.backward()
        nn.utils.clip_grad_norm_(net.parameters(), 1.0)
        opt.step()
        plan.step()
        running.append(loss.item())
        if step % 1000 == 0 or step == a.steps:
            net.eval()
            model = ExplainModel(export(net, words, len(common)))
            typed, heard = ("ideas {:.3f} mistakes {:.3f} put right {:.3f}".format(*(x["f1"] for x in on_mixed(model, texts.tests(ear)[:500])[:3])) for ear in (False, True))
            print(f"{time.time() - t0:5.0f}s step {step}: loss {np.mean(running):.4f}; kept-out sentences, F1: typed {typed}; heard {heard}", flush=True)
            for ear in (False, True):
                (di, dw, _), (ri, rw, rs, _) = on_handwritten(model, "dev", ear), on_replies(model, "dev", ear)
                print(f"      dev, {'heard' if ear else 'typed'}: explanations ideas P {di['precision']:.2f} R {di['recall']:.2f} F1 {di['f1']:.3f}, mistakes F1 {dw['f1']:.3f}; "
                      f"answers ideas P {ri['precision']:.2f} R {ri['recall']:.2f} F1 {ri['f1']:.3f}, mistakes F1 {rw['f1']:.3f}, nothing said {rs['silent']}/{rs['n']}", flush=True)
            print("      textbook: P {precision:.2f} R {recall:.2f} F1 {f1:.3f}".format(**on_textbook(model)[0]), flush=True)
            running = []
    return {**export(net, words, len(common)), "training": {"steps": a.steps, "batch": a.batch, "spoken": a.spoken, "seed": a.seed, "teachers": len(teachers)}}


def ship(data: dict, texts: Texts) -> None:
    """Writes the app's model with a few examples for its tests, how well it listens (rates.json), and the report."""
    model = ExplainModel(data)
    ask = {(c["id"], p["id"]): p["ask"] for c in CONCEPTS for p in c["ideas"] + c["wrong"]}
    examples = [(e["concept"], next(c["question"] for c in CONCEPTS if c["id"] == e["concept"]), e["text"]) for e in read("handwritten.json")[::9]]
    examples += [(e["concept"], ask[e["concept"], e["asked"]], e["text"]) for e in read("handwritten-replies.json")[::17]]
    examples.append(("extrema", ask["extrema", "allflat"], "Nope, my granny lives on a flat bit halfway up."))   # says_no
    data["golden"] = []
    for c, asked, text in examples:
        heard = model.hear(c, text, asked)
        data["golden"].append({"concept": c, "asked": asked, "text": text, "sure": {k: v[0] for k, v in heard.items()}, "words": {k: v[1] for k, v in heard.items()}})
    with open(os.path.join(DATA, "rates.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(rates(model), f, indent=1)
    os.makedirs(os.path.dirname(SHIPPED), exist_ok=True)
    write(SHIPPED, data)
    with open(os.path.join(HERE, "report.md"), "w", encoding="utf-8", newline="\n") as f:
        f.write(report(model, texts, data["training"]))
    print(f"written: {os.path.relpath(SHIPPED)} ({os.path.getsize(SHIPPED) / 1e6:.2f} MB) and report.md")


def report(model: ExplainModel, texts: Texts, how: dict) -> str:
    """The test results in words and tables: everything as typed, and as the speech recognizer heard it."""
    mixed = [on_mixed(model, texts.tests(ear)) for ear in (False, True)]
    different = {(c["id"], p["id"]): len({" ".join(x.words) for x in texts.kept if x.concept == c["id"] and x.marks[p["id"]] == 1}) for c in CONCEPTS for p in c["ideas"] + c["wrong"]}
    rows, silent, gaps = collections.defaultdict(list), collections.defaultdict(list), []
    for by_ear in (False, True):
        blind = on_blind(model, "test", by_ear)
        for what in ("explanation", "answer"):
            for points in ("ideas", "mistakes"):
                rows[f"**{'Explanations' if what == 'explanation' else 'Short answers'}, blind test: {'key ideas' if points == 'ideas' else 'misunderstandings'}**"].append(blind[f"{what} {points}"])
        gaps.append((blind["accepted"], blind["refused"]))
        for which in ("test", "dev"):
            (i, w, _), (ri, rw, rs, _) = on_handwritten(model, which, by_ear), on_replies(model, which, by_ear)
            for name, points, one in [("Explanations", "key ideas", i), ("Explanations", "misunderstandings", w), ("Short answers", "key ideas", ri), ("Short answers", "misunderstandings", rw)]:
                rows[f"{name}, {which} half: {points}"].append(one)
            silent[which].append(rs)
    for scores in mixed:
        for name, one in zip(("key ideas", "misunderstandings", "a misunderstanding put right"), scores):
            rows[f"Made from sentences kept out of training: {name}"].append(one)

    turned = sum(p.kind.endswith("!") and 2 in p.marks.values() for p in texts.sentences)
    points = [p for c in CONCEPTS for p in c["ideas"] + c["wrong"]]
    own = {words_of(s) for s in [c["question"] for c in CONCEPTS] + FILLER + GIVES_NO_REASON + [s for p in points for s in p["say"] + [p["card"], p["review"], p["ask"]]]}
    own |= {words_of(s) for some in TEXTBOOK.values() for s, _ in some}
    ours = sum(" ".join(p.words) in own for p in texts.sentences)
    cells = lambda s: f"{s['precision']:.1%} | {s['recall']:.1%} | {s['f1']:.3f}"
    out = ["# The explanation model: test results", "", f"Written by `train.py`. A point counts as heard when the model is at least 50% sure, or {ASKED_LIMIT:.0%} for the one a student has just asked about.", "",
           f"Trained on {len(texts.sentences) - ours - turned} sentences, {sum(map(len, texts.answers.values()))} short answers and {len(texts.wholes)} whole explanations written by a local language model, on {ours} texts from `concepts.py`, `textbook.py` "
           f"and `train.py`, and on {turned} sentences that say the opposite of a misunderstanding because `train.py` took a \"not\" out of it or put one in: {how['steps']} steps of {how['batch']} explanations. "
           + (f"What it aimed at was {TRUST:.0%} what {'the model shipped before' if how['teachers'] == 1 else str(how['teachers']) + ' models trained before'} thought{'' if how['teachers'] == 1 else ' on average'}, and {1 - TRUST:.0%} the labels. " if how["teachers"] else "")
           + f"The file is {os.path.getsize(SHIPPED) / 1e6:.2f} MB.", "",
           "\"Typed\" is the text as it was written. \"Heard\" is what Windows' own speech recognizer wrote down when a computer voice read the same text out, with all its mistakes.", "",
           "| Tested on | Typed: precision | recall | F1 | Heard: precision | recall | F1 | Decisions |", "|---|---|---|---|---|---|---|---|"]
    out += [f"| {name} | {cells(typed)} | {cells(heard)} | {typed['n']} |" for name, (typed, heard) in rows.items()]
    out += ["", "Short answers that say nothing (\"I'd have to look that up\"), and it heard nothing: " +
            "; ".join(f"{t['silent']} of {t['n']} typed and {h['silent']} of {h['n']} heard ({which} half)" for which, (t, h) in silent.items()) + "."]
    book = on_textbook(model)[0]
    out += ["", f"The way a textbook says it (`data/textbook-test.json`, {len(read('textbook-test.json'))} sentences, typed, every point counted): precision {book['precision']:.1%}, recall {book['recall']:.1%}, F1 {book['f1']:.3f}. "
            "The agent that wrote `textbook.py` wrote these too, so some are close to what the model practised on."]
    (ta, tr), (ha, hr) = gaps
    of = lambda count: "{} of {}".format(*count)
    blind = read("blind-test.json")
    out += ["", "What the class does with the short answers of the blind test. After a question about a misunderstanding, a \"no\" with a reason is enough (`says_no` in `explain.py`).", "",
            "| A student asked about | Right answers accepted: typed | heard | Others refused: typed | heard |", "|---|---|---|---|---|"]
    out += [f"| {name} | {of(ta[k])} | {of(ha[k])} | {of(tr[k])} | {of(hr[k])} |" for k, name in (("idea", "an idea that was missing"), ("mistake", "a misunderstanding"))]
    out += ["", f"The blind test was written by AI agents that had seen the points, what the source says about them, the misunderstandings and the questions, but none of the practice sentences. The table shows {sum(e['set'] == 'test' for e in blind)} of its {len(blind)} texts; the others were used to choose the settings, after an earlier model had been tested once on all of them. "
            "The shown half was looked at once more on the way. That showed that answers about a misunderstanding were the weak spot, which has been worked on since, so their row may look a little better than it is. "
            f"More agents labelled the texts again without seeing the first labels, with the same result but for {sum(len(e['maybe']) for e in blind)} doubtful marks, which don't count. "
            "They are all the same AI model, so this shows that the labels follow the definitions, not that people would judge the same."]
    out += ["", "The other explanations and answers were written by hand for this project, by an AI agent. The dev half was used to choose the settings, the test half wasn't. What was made from sentences kept out of training was looked at, too. None of the texts here comes from a real learner."]
    app = on_blind(model, "test", "app")
    out += ["", "## With the recognizer that is in the app", "",
            f"When this model was trained, the app still used the speech recognizer of the device, if there was one, and Windows' stood in for it. Now it brings its own (Vosk with its small English model). Of the words of the blind test, read out by the same computer voices, it gets {misheard('app'):.1%} wrong; Windows' gets {misheard(True):.1%} wrong. The same texts as above, as the app hears them:", "",
            "| Blind test | Precision | Recall | F1 |", "|---|---|---|---|"]
    out += [f"| {'Explanations' if what == 'explanation' else 'Short answers'}: {name} | {cells(app[f'{what} {points}'])} |" for what in ("explanation", "answer") for points, name in (("ideas", "key ideas"), ("mistakes", "misunderstandings"))]
    out += ["", "| A student asked about | Right answers accepted | Others refused |", "|---|---|---|"]
    out += [f"| {name} | {of(app['accepted'][k])} | {of(app['refused'][k])} |" for k, name in (("idea", "an idea that was missing"), ("mistake", "a misunderstanding"))]
    out += ["", "## Every point, on explanations made from sentences kept out of training", "",
            f"These {TRIES} explanations are put together from few sentences: each point is made by only {min(different.values())} to {max(different.values())} different texts. So a point can look much better or worse here than it is.", "",
            "| Concept | Point | Different texts | Typed: precision | recall | F1 | Heard: precision | recall | F1 |", "|---|---|---|---|---|---|---|---|---|"]
    out += [f"| {c['title']} | {'Mistake: ' if p in c['wrong'] else ''}{p['name']} | {different[c['id'], p['id']]} | {cells(mixed[0][3][c['id'], p['id']])} | {cells(mixed[1][3][c['id'], p['id']])} |" for c in CONCEPTS for p in c["ideas"] + c["wrong"]]
    return "\n".join(out) + "\n"


if __name__ == "__main__":
    main()
