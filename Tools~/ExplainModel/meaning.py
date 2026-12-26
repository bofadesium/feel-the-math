"""
What words mean: a short vector for every word of the practice texts, taken from the word table of a language model.

  python meaning.py     # reads the file of gemma4:12b that Ollama keeps on this PC, and writes data/meaning.npz

A language model keeps a vector for every piece of a word, and words that mean similar things have similar ones: near
"tiny" are "minuscule", "small" and "microscopic". Boiled down to their main directions, they are what train.py starts
from, so that what the small model learns about one of these words also holds for the others. Only that table is read. The
language model itself doesn't run, and nothing is downloaded.
"""

from __future__ import annotations

import collections
import os
import struct
import subprocess

import numpy as np

from train import DATA, FILLED, JOINS, MISHEARD, Texts

MODEL, SIZE = "gemma4:12b", 256
SIMPLE = {0: "B", 1: "b", 2: "H", 3: "h", 4: "I", 5: "i", 6: "f", 7: "?", 10: "Q", 11: "q", 12: "d"}   # the number types of a GGUF file
Q6_K = 14   # how this model packs its table: blocks of 256 numbers in 210 bytes


def model_file() -> str:
    shown = subprocess.run(["ollama", "show", MODEL, "--modelfile"], capture_output=True, text=True, encoding="utf-8", check=True).stdout
    return next(line[5:].strip() for line in shown.splitlines() if line.startswith("FROM "))


def open_table(path: str) -> tuple[list[str], np.memmap, int]:
    """The word pieces the model knows, and its word table, still packed: a row for each piece."""
    with open(path, "rb") as f:
        read = lambda kind: struct.unpack("<" + kind, f.read(struct.calcsize("<" + kind)))[0]
        text = lambda: f.read(read("Q")).decode("utf-8", "replace")

        def value(kind: int):
            if kind == 8:
                return text()
            if kind != 9:
                return read(SIMPLE[kind])
            kind, n = read("I"), read("Q")
            return [text() for _ in range(n)] if kind == 8 else np.frombuffer(f.read(struct.calcsize("<" + SIMPLE[kind]) * n), "<" + SIMPLE[kind])

        assert f.read(4) == b"GGUF"
        _, n_tables, n_facts = read("I"), read("Q"), read("Q")
        facts = {}
        for _ in range(n_facts):
            name = text()
            facts[name] = value(read("I"))
        tables = {}
        for _ in range(n_tables):
            name = text()
            tables[name] = [read("Q") for _ in range(read("I"))], read("I"), read("Q")   # its size, how it is packed, where it starts
        step = facts.get("general.alignment", 32)
        start = (f.tell() + step - 1) // step * step
    (width, rows), kind, at = tables["token_embd.weight"]
    assert kind == Q6_K, "the word table is packed in a way this script doesn't know"
    return facts["tokenizer.ggml.tokens"], np.memmap(path, np.uint8, "r", start + at, (rows, width // 256 * 210)), width


def unpack(rows: np.ndarray, width: int) -> np.ndarray:
    """Q6_K: 6 bits for each number (4 in one place, 2 in another), a scale for every 16 of them, and one for all 256."""
    b = rows.reshape(-1, 210)
    low, high = b[:, :128], b[:, 128:192]
    scale, whole = b[:, 192:208].view(np.int8).astype(np.float32), b[:, 208:210].copy().view("<f2").astype(np.float32)
    out = np.zeros((len(b), 256), np.float32)
    for half in range(2):
        lo, hi, s = low[:, 64 * half:64 * half + 64], high[:, 32 * half:32 * half + 32], scale[:, 8 * half:8 * half + 8]
        for k in range(4):
            four = lo[:, 32 * (k % 2):32 * (k % 2) + 32] >> (4 * (k // 2)) & 15
            six = four | (hi >> (2 * k) & 3) << 4
            out[:, 128 * half + 32 * k:128 * half + 32 * k + 32] = (six.astype(np.float32) - 32) * np.repeat(s[:, 2 * k:2 * k + 2], 16, 1)
    return (out * whole).reshape(-1, width)


def split(word: str, first: dict[str, int], later: dict[str, int]) -> list[int]:
    """The pieces of a word: always the longest one that fits next."""
    out, at = [], 0
    while at < len(word):
        have = later if at else first
        end = next((e for e in range(len(word), at, -1) if word[at:e] in have), None)
        if end is None:
            return []
        out.append(have[word[at:end]])
        at = end
    return out


def main() -> None:
    pieces, table, width = open_table(model_file())
    plain = lambda s: s.isascii() and s.isalpha() and s.islower()
    first = {p[1:]: i for i, p in enumerate(pieces) if p.startswith("\u2581") and plain(p[1:])}   # at the start of a word
    later = {p: i for i, p in enumerate(pieces) if plain(p)}
    count = collections.Counter(w for p in Texts().practice for w in (p.words + p.heard if p.clear else p.words))
    count.update(w for some in JOINS + FILLED + list(MISHEARD.values()) for w in some.split())
    parts = {w: split(w, first, later) for w in sorted(count) if plain(w)}
    parts = {w: ids for w, ids in parts.items() if ids}

    used = sorted({i for ids in parts.values() for i in ids})
    at = {i: k for k, i in enumerate(used)}
    vectors = unpack(np.array(table[used]), width)
    vectors -= vectors[[at[ids[0]] for ids in parts.values() if len(ids) == 1]].mean(0)
    vectors /= np.linalg.norm(vectors, axis=1, keepdims=True) + 1e-9
    words = np.stack([vectors[[at[i] for i in ids]].mean(0) for ids in parts.values()])
    strength, directions = np.linalg.eigh(words.T @ words)
    words = words @ directions[:, ::-1][:, :SIZE]
    words /= np.sqrt((words ** 2).sum(1).mean())
    step = np.abs(words).max() / 127
    path = os.path.join(DATA, "meaning.npz")
    np.savez_compressed(path, words=" ".join(parts), vectors=np.round(words / step).astype(np.int8), step=np.float32(step))
    print(f"{len(parts)} words ({sum(len(ids) > 1 for ids in parts.values())} of several pieces), {len(count) - len(parts)} left out; {SIZE} directions keep {strength[::-1][:SIZE].sum() / strength.sum():.0%}; {os.path.getsize(path) / 1e6:.2f} MB")
    names, near = list(parts), words / np.linalg.norm(words, axis=1, keepdims=True)
    for w in ("steep", "tiny", "undo", "speedometer"):
        print(f"  {w}: {', '.join(names[i] for i in np.argsort(-near @ near[names.index(w)])[1:9])}")


if __name__ == "__main__":
    main()
