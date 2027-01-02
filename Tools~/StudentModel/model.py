"""
The student model: deep knowledge tracing (Piech et al., 2015) with a GRU, plus terms for the next question.

After every answer the GRU updates a 64-number summary of the learner (h). From h the model predicts, for every
skill, the chance of answering a fresh typed question right: that is the learner's mastery estimate. For one
particular next question it adds that question's difficulty, a boost when it is multiple choice (guessable), and a
per-skill forgetting term for the days since the last answer:

    logit(next right) = (Wo h + bo + wr log(1 + rights) + ww log(1 + wrongs)) [skill]
                        + bq [question] + c_choice * is_choice + g [skill] * log(1 + days) + bk [kind]

where rights and wrongs count (each answer weighted by its kind, countRight / countWrong, where the model has them) the learner's earlier answers on that skill (as in performance factors analysis), so
one weak section stands out even when the rest of the record is strong, and bk (models from train_tutor.py on) says how
much easier an answer of that kind is, such as one with a hint from Professor Quill. The mastery estimate leaves out
everything after the first line: it is the chance on a fresh typed question.

This file has the plain numpy version, which is exactly what the C# runtime (Learning/StudentModel.cs) computes.
"""

from __future__ import annotations

import json
import math

import numpy as np


def sigmoid(x):
    return 1.0 / (1.0 + np.exp(-x))


class NumpyModel:
    """Reference forward pass. Parameter names match train.py and the exported JSON."""

    def __init__(self, p: dict[str, np.ndarray], n_skills: int):
        self.p = {k: np.asarray(v, dtype=np.float64) for k, v in p.items()}
        self.S = n_skills
        self.H = self.p["Wh"].shape[0]
        self.K = self.p["Wx"].shape[0] - (2 * n_skills + 2)   # kinds of question in the input (0 = not used)

    def input_vector(self, skill: int, correct: int, is_choice: int, gap_days: float, kind: int = 0) -> np.ndarray:
        x = np.zeros(2 * self.S + 2 + self.K)
        x[2 * skill + correct] = 1.0
        x[2 * self.S] = is_choice
        x[2 * self.S + 1] = math.log1p(gap_days)
        if self.K:
            x[2 * self.S + 2 + kind] = 1.0
        return x

    def step(self, h: np.ndarray, x: np.ndarray) -> np.ndarray:
        """GRU cell. Wx is (I, 3H) and Wh is (H, 3H), gates in the order reset, update, new."""
        p, H = self.p, self.H
        gx = x @ p["Wx"] + p["bx"]
        gh = h @ p["Wh"] + p["bh"]
        r = sigmoid(gx[:H] + gh[:H])
        z = sigmoid(gx[H:2 * H] + gh[H:2 * H])
        n = np.tanh(gx[2 * H:] + r * gh[2 * H:])
        return (1.0 - z) * n + z * h

    def new_state(self) -> dict:
        return {"h": np.zeros(self.H), "right": np.zeros(self.S), "wrong": np.zeros(self.S)}

    def observe(self, st: dict, skill: int, correct: int, is_choice: int, gap_days: float, kind: int = 0) -> None:
        st["h"] = self.step(st["h"], self.input_vector(skill, correct, is_choice, gap_days, kind))
        # How much an answer of this kind counts (countRight / countWrong, models from train_tutor.py's second round on).
        w = self.p.get("kr" if correct else "kw")
        st["right" if correct else "wrong"][skill] += w[kind] if w is not None and kind < len(w) else 1.0

    def skill_logits(self, st: dict) -> np.ndarray:
        p = self.p
        return st["h"] @ p["Wo"] + p["bo"] + p["wr"] * np.log1p(st["right"]) + p["ww"] * np.log1p(st["wrong"])

    def mastery(self, st: dict) -> np.ndarray:
        return sigmoid(self.skill_logits(st))

    def p_next(self, st: dict, skill: int, question: int, is_choice: int, gap_days: float, kind: int = 0) -> float:
        p = self.p
        z = self.skill_logits(st)[skill] + p["bq"][question] + p["c_choice"][0] * is_choice + p["g"][skill] * math.log1p(gap_days)
        if "bk" in p and kind < len(p["bk"]):
            z += p["bk"][kind]
        return float(sigmoid(z))


def load_json(path: str) -> tuple[NumpyModel, dict]:
    with open(path, encoding="utf-8") as f:
        j = json.load(f)
    S, H = len(j["skills"]), j["hidden"]
    I = 2 * S + 2 + j.get("kindInputs", 0)
    p = {
        "Wx": np.array(j["Wx"]).reshape(I, 3 * H),
        "Wh": np.array(j["Wh"]).reshape(H, 3 * H),
        "bx": np.array(j["bx"]), "bh": np.array(j["bh"]),
        "Wo": np.array(j["Wo"]).reshape(H, S), "bo": np.array(j["bo"]),
        "bq": np.array(j["bq"]), "g": np.array(j["g"]), "c_choice": np.array([j["cChoice"]]),
        "wr": np.array(j["wr"]), "ww": np.array(j["ww"]),
    }
    if "bk" in j:
        p["bk"] = np.array(j["bk"])
    if "countRight" in j:
        p["kr"], p["kw"] = np.array(j["countRight"]), np.array(j["countWrong"])
    return NumpyModel(p, S), j
