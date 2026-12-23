"""
The game's music: one slow loop in the effects' key, for the pages between the levels.

Soft held chords, an electric piano that says little and is answered by its own echo, and a low note under each chord. It
has no drum and no voice, nothing that ticks and nothing that hurries, and it lies below the effects' notes, so that a move
is heard over it. The end runs into the beginning: what still rings at the end is laid over the start, and the room is
worked out round the loop.
"""
import numpy as np
from scipy import signal

from synth import RATE, SIXTY_DB, decibels, rise, samples, times

# A beat of 0.875 seconds, which is 42,000 samples: about 69 a minute, and a loop whose length the transforms like.
BEAT = 0.875
BAR = 4.0 * BEAT
BARS = 24
LENGTH = samples(BARS * BAR)

NAMES = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def hertz(name):
    """The pitch of a note such as A4, in equal temperament from A4 = 440."""
    return 440.0 * 2.0 ** (((NAMES[name[0]] + (12 * (int(name[1:]) + 1))) - 69) / 12.0)


# Two bars each: the low note and the held chord above it. The three rounds end differently, and the last leads home.
CHORDS = [
    ("C2", "G3 C4 D4 E4"), ("A2", "G3 C4 D4 E4"), ("F2", "A3 C4 E4 G4"), ("G2", "A3 C4 D4 G4"),
    ("C2", "G3 C4 E4 A4"), ("E2", "G3 B3 D4 E4"), ("F2", "A3 C4 E4 G4"), ("G2", "A3 B3 D4 G4"),
    ("A2", "G3 C4 E4 G4"), ("F2", "A3 C4 D4 G4"), ("D2", "A3 C4 F4 E4"), ("G2", "A3 C4 D4 F4"),
]

# What the piano plays: the bar, the beat in it, the note, how firmly it is touched.
MELODY = [
    (0, 0.0, "E4", 0.60), (0, 1.5, "G4", 0.52), (0, 3.0, "C5", 0.70), (1, 2.0, "A4", 0.48), (1, 3.0, "G4", 0.42),
    (2, 0.0, "E4", 0.55), (2, 1.5, "G4", 0.50), (2, 3.0, "D5", 0.68), (3, 2.0, "C5", 0.46),
    (4, 0.0, "A4", 0.60), (4, 1.5, "C5", 0.55), (4, 3.0, "E5", 0.72), (5, 2.0, "D5", 0.50), (5, 3.0, "C5", 0.44),
    (6, 0.0, "D5", 0.58), (6, 3.0, "A4", 0.46), (7, 1.0, "G4", 0.42),
    (8, 0.0, "E4", 0.58), (8, 1.5, "A4", 0.52), (8, 3.0, "C5", 0.66), (9, 2.0, "E5", 0.54),
    (10, 0.0, "D5", 0.60), (10, 1.5, "B4", 0.48), (10, 3.0, "G4", 0.46), (11, 2.0, "E4", 0.40),
    (12, 0.0, "A4", 0.58), (12, 1.5, "C5", 0.54), (12, 3.0, "G4", 0.50), (13, 2.0, "A4", 0.46),
    (14, 0.0, "B4", 0.56), (14, 3.0, "D5", 0.60), (15, 2.0, "G4", 0.42),
    (16, 0.0, "C5", 0.62), (16, 1.5, "E5", 0.58), (16, 3.0, "G4", 0.48), (17, 2.0, "D5", 0.52),
    (18, 0.0, "C5", 0.58), (18, 1.5, "A4", 0.50), (18, 3.0, "G4", 0.46),
    (20, 0.0, "F4", 0.52), (20, 1.5, "A4", 0.50), (20, 3.0, "C5", 0.60), (21, 2.0, "E5", 0.56),
    (22, 0.0, "D5", 0.58), (22, 3.0, "A4", 0.44), (23, 1.0, "G4", 0.38),
]


def around(length, parts):
    """The parts, each as (start in samples, two rows of sound), laid on a loop of this length: what passes the end goes on at the start."""
    loop = np.zeros((2, length))
    for start, sound in parts:
        first = sound[:, :length - start]
        rest = sound[:, length - start:]
        loop[:, start:start + first.shape[1]] += first
        loop[:, :rest.shape[1]] += rest
    return loop


def between(sound, side):
    """The sound at a place between the left (-1) and the right (1), as loud there as in the middle."""
    angle = (side + 1.0) * np.pi / 4.0
    return np.stack([np.cos(angle) * sound, np.sin(angle) * sound])


def key(pitch, touch, seed):
    """One note of the electric piano: a tone whose brightness falls as it rings, the tine's ping at its start, a slow tremble."""
    ring = 5.2 * (261.6 / pitch) ** 0.35
    t = times(ring)
    bright = (2.5 * touch * np.exp(-t / 0.55)) + (0.45 * np.exp(-t / 2.2))
    tone = np.sin((2.0 * np.pi * pitch * t) + (bright * np.sin(2.0 * np.pi * pitch * 1.0008 * t)))
    tone += 0.22 * touch * np.exp(-t / 0.13) * np.sin(2.0 * np.pi * pitch * 7.01 * t)
    shape = np.exp(-SIXTY_DB * t / ring) * np.minimum(1.0, (ring - t) / 0.05)
    drift = np.random.default_rng(seed).uniform(0.0, 2.0 * np.pi)
    tremble = 0.10 * np.sin((2.0 * np.pi * 0.83 * t) + drift)
    note = rise(tone * shape * touch, 0.006)
    return between(note, -0.12) * (1.0 + tremble) + between(note, 0.12) * (1.0 - tremble)


def held(pitch, seconds, side, seed):
    """
    One voice of a held chord: three strings a little apart that swell, stay and go. Its ten harmonics end below 4,500 Hz,
    so it is made at a quarter of the rate, each string from the powers of one turning number, and brought up after.
    """
    t = np.arange(samples(seconds) // 4) * 4.0 / RATE
    chance = np.random.default_rng(seed)
    voice = np.zeros((2, len(t)))
    for place, cents in ((side - 0.45, -4.5), (side, 0.0), (side + 0.45, 5.0)):
        turning = np.exp(2.0j * np.pi * pitch * 2.0 ** (cents / 1200.0) * t)
        wave = np.zeros_like(turning)
        for harmonic in range(10, 0, -1):
            wave = (wave + (np.exp(1.0j * chance.uniform(0.0, 2.0 * np.pi)) / harmonic ** 1.45)) * turning
        voice += between(wave.imag, np.clip(place, -1.0, 1.0))
    swell = np.minimum(1.0, t / 2.2) * np.minimum(1.0, (seconds - t) / 2.9)
    return signal.resample_poly(voice * (np.sin(0.5 * np.pi * swell) ** 2), 4, 1, axis=1)


def low(pitch, seconds):
    """The low note under a chord, with enough above it that a phone's speaker lets it be heard."""
    t = times(seconds)
    wave = np.sin(2.0 * np.pi * pitch * t) + (0.42 * np.sin(4.0 * np.pi * pitch * t)) + (0.20 * np.sin(6.0 * np.pi * pitch * t))
    shape = np.exp(-SIXTY_DB * t / (seconds * 1.6)) * np.minimum(1.0, (seconds - t) / 0.6)
    return between(rise(wave * shape, 0.12), 0.0)


def room(loop, wet, fall, seed):
    """The loop in a wide dark room, worked out round it, so that the room's last echo of the end lies on the start."""
    chance = np.random.default_rng(seed)
    t = times(fall)
    spectrum = np.fft.rfft(loop, axis=1)
    out = np.zeros_like(loop)
    for channel in range(2):
        echo = np.zeros(loop.shape[1])
        white = chance.standard_normal(len(t))
        for bottom, top, share in ((150, 600, 1.0), (600, 1800, 0.8), (1800, 5000, 0.45)):
            band = signal.sosfilt(signal.butter(2, (bottom, top), "band", fs=RATE, output="sos"), white)
            echo[:len(t)] += band * np.exp(-SIXTY_DB * t / (fall * share))
        echo[:len(t)] = rise(echo[:len(t)], 0.03)
        echo = np.roll(echo, samples(0.024))
        echo /= np.sqrt(np.sum(echo ** 2))
        out[channel] = np.fft.irfft(spectrum[channel] * np.fft.rfft(echo), loop.shape[1])
    return loop + (decibels(wet) * out)


def soft(loop):
    """The whole without its edge, its mud and what lies too low for a phone; filtered round the loop, so its ends still meet."""
    spectrum = np.fft.rfft(loop, axis=1)
    hz = np.fft.rfftfreq(loop.shape[1], 1.0 / RATE)
    deep = 1.0 / np.sqrt(1.0 + ((90.0 / np.maximum(hz, 1e-3)) ** 4))
    middle = 1.0 - (0.35 * np.exp(-0.5 * (np.log2(np.maximum(hz, 1.0) / 210.0) / 0.7) ** 2))
    high = 1.0 / np.sqrt(1.0 + ((hz / 7500.0) ** 4))
    return np.fft.irfft(spectrum * deep * middle * high, loop.shape[1], axis=1)


def loop():
    """The music, once round: two rows of LENGTH samples."""
    parts = []
    for place, (bottom, chord) in enumerate(CHORDS):
        start = samples(place * 2 * BAR)
        parts.append((start, 0.170 * low(hertz(bottom), 2 * BAR)))
        for voice, name in enumerate(chord.split()):
            side = (-0.5, 0.35, -0.15, 0.55)[voice]
            swelling = 0.026 * held(hertz(name), (2 * BAR) + 2.9, side, 1000 + (10 * place) + voice)
            parts.append(((start - samples(1.1)) % LENGTH, swelling))
    for place, (bar, beat, name, touch) in enumerate(MELODY):
        late = np.random.default_rng(2000 + place).uniform(0.0, 0.018)
        for time, (beats, level) in enumerate(((0.0, 1.0), (1.5, 0.30), (3.0, 0.12))):
            again = level * 0.270 * key(hertz(name), touch * (1.0 - (0.2 * time)), 3000 + place)
            start = samples((bar * BAR) + ((beat + beats) * BEAT) + late) % LENGTH
            parts.append((start, again if time % 2 == 0 else again[::-1]))
    return soft(room(around(LENGTH, parts), wet=-9.0, fall=2.8, seed=77))
