"""
The game's effects: concrete, steel, a tarp, and one tuned instrument, the bays' bar, which rings a note for each colour.

The notes are C major pentatonic, so that sounds which overlap never clash, and they rise with the colours' lightness. They
lie high enough for a phone's speaker. How loud each effect is, and how long it may be heard, stands in EFFECTS.
"""
import numpy as np

from synth import air, close, decibels, falling, grain, lay, rise, rubbed, samples, struck, through, times

C5, D5, E5, G5, A5, C6, D6, E6, G6, A6, C7 = (
    523.25, 587.33, 659.26, 783.99, 880.00, 1046.50, 1174.66, 1318.51, 1567.98, 1760.00, 2093.00)

# The scale from the lowest note a colour has to the highest that a set of three ends on.
SCALE = (C5, D5, E5, G5, A5, C6, D6, E6, G6, A6)

# The colours from the darkest to the lightest, each with its step in the scale.
COLOURS = {"red": 0, "blue": 1, "orange": 2, "pink": 3, "green": 4, "yellow": 5}


def bar(hertz, fall, seconds=None):
    """The tuned instrument: a steel bar under a soft mallet, its first overtones two octaves up, as a marimba's are."""
    seconds = fall if seconds is None else seconds
    return struck(seconds, [
        (hertz, 1.0, fall),
        (hertz * 2.003, 0.13, fall * 0.55),
        (hertz * 3.93, 0.20, fall * 0.22),
        (hertz * 9.4, 0.05, fall * 0.09),
    ], first=0.0012)


def bell(hertz, fall, seconds=None):
    """The same bar struck harder and left to ring: brighter, for what does not happen often."""
    seconds = fall if seconds is None else seconds
    return struck(seconds, [
        (hertz, 1.0, fall),
        (hertz * 1.0023, 0.35, fall * 0.95),
        (hertz * 2.004, 0.24, fall * 0.6),
        (hertz * 2.99, 0.10, fall * 0.4),
        (hertz * 5.41, 0.08, fall * 0.2),
    ], first=0.0016)


def clack(variant):
    """A tag that lands in its bay: a small heavy thing on steel over concrete."""
    pitch = (1.0, 0.957, 1.043)[variant]
    seed = 100 + variant
    return lay(0.16, [
        (0.0, 1.00, struck(0.15, [
            (201 * pitch, 0.50, 0.115), (409 * pitch, 0.75, 0.085), (871 * pitch, 0.50, 0.060),
            (1487 * pitch, 0.34, 0.042), (2633 * pitch, 0.20, 0.030), (4207 * pitch, 0.10, 0.020)], first=0.0003)),
        (0.0, 0.16, rise(rubbed(0.03, 3300, 1.7, seed), 0.0003) * falling(0.03, 0.014)),
        (0.0, 0.55, struck(0.12, [(118 * pitch, 1.0, 0.095)])),
    ])


def note(step):
    """The colour's note as its tag lands, laid over the clack."""
    return bar(SCALE[step], 0.29)


def cleared(step):
    """Three of a colour leave: the colour's note and two more, each two steps up the scale, and the tags' burst."""
    first, second, third = SCALE[step], *((SCALE + (C7,))[step + up] for up in (2, 4))
    rising = lay(0.95, [
        (0.000, 0.80, bar(first, 0.55)),
        (0.085, 0.90, bar(second, 0.60)),
        (0.170, 1.00, bell(third, 0.75)),
        (0.330, 0.10, rise(rubbed(0.22, lambda share: 5200 - (3000 * share), 1.6, 210 + step), 0.004) * falling(0.22, 0.20)),
        (0.330, 0.16, bell(third * 2.0, 0.45)),
    ])
    return air(rising, wet=-19.0, fall=0.55, seed=21)


def slide(variant):
    """A tag let go: it scrapes over the concrete and out of the lot, faster and higher as it goes."""
    seed = 300 + (10 * variant)
    seconds = (0.21, 0.23, 0.20)[variant]
    scrape = rubbed(seconds, lambda share: 850 + (1700 * share), 1.7, seed) * grain(seconds, 260, 0.75, seed + 1)
    weight = rubbed(seconds, 175, 1.2, seed + 2)
    path = through([(0.0, 0.0), (0.018, 0.55), (0.09, 0.80), (seconds - 0.075, 1.0), (seconds, 0.0)], seconds)
    return (scrape + (0.30 * weight)) * path ** 1.2


def tarp(variant):
    """A heavy tarp yanked off: it catches the air, flaps a few times, each softer than the last, and is gone."""
    seed = 400 + (10 * variant)
    seconds = 0.42
    flaps = ((0.000, 0.55), (0.052, 1.00), (0.104, 0.62), (0.147, 0.46), (0.184, 0.32), (0.217, 0.22), (0.246, 0.14))
    cloth = rubbed(seconds, lambda share: 1500 - (850 * share), 2.4, seed)
    beat = np.zeros(samples(seconds))
    for at, level in flaps:
        start = samples(at * (1.0 + (0.05 * variant)))
        one = rise(falling(seconds - (start / 48_000), 0.10), 0.005)
        beat[start:start + len(one)] = np.maximum(beat[start:start + len(one)], level * one[:len(beat) - start])
    snap = rise(rubbed(0.05, 3600, 1.8, seed + 3), 0.0006) * falling(0.05, 0.030)
    gust = rise(rubbed(0.25, 230, 1.3, seed + 4), 0.02) * falling(0.25, 0.22)
    return close(lay(seconds, [(0.0, 1.0, cloth * beat), (0.052, 0.75, snap), (0.0, 0.40, gust)]), 0.05)


def revealed():
    """The colour under a tarp seen for the first time: one soft bell, the same each time. It promises nothing."""
    return air(lay(0.75, [(0.0, 1.0, bell(E6, 0.72)), (0.0, 0.55, bell(A5, 0.60))]), wet=-20.0, fall=0.5, seed=22)


def peeked():
    """Insight lifts a tarp to look under it: the cloth moves and settles, and nothing tears."""
    seconds = 0.46
    cloth = rubbed(seconds, lambda share: 700 + (1500 * np.sin(np.pi * share)), 1.9, 501) * grain(seconds, 45, 0.55, 502)
    return cloth * np.sin(np.pi * np.linspace(0.0, 1.0, samples(seconds)) ** 0.6) ** 1.4


def knock(variant):
    """A tag against what stands in its way: low and dull, never a buzzer."""
    pitch = (1.0, 1.07)[variant]
    return lay(0.16, [
        (0.0, 1.00, struck(0.15, [
            (131 * pitch, 0.90, 0.125), (212 * pitch, 0.75, 0.105), (371 * pitch, 0.60, 0.075),
            (613 * pitch, 0.34, 0.050), (985 * pitch, 0.13, 0.030)], first=0.0010)),
        (0.0, 0.22, rise(rubbed(0.05, 520, 1.6, 600 + variant), 0.001) * falling(0.05, 0.035)),
    ])


def armed():
    """A slide far enough to go: a small latch, two clicks close together."""
    click = lay(0.03, [
        (0.0, 1.0, struck(0.03, [(2150, 0.55, 0.018), (3420, 0.35, 0.012)], first=0.0002)),
        (0.0, 0.18, rubbed(0.012, 4800, 1.2, 701) * falling(0.012, 0.008))])
    return lay(0.05, [(0.0, 0.45, click), (0.016, 1.0, click)])


def marked(variant):
    """A colour marked on a tarp's tape: one short stroke of a marker."""
    seconds = (0.085, 0.075)[variant]
    stroke = rubbed(seconds, lambda share: 2700 + (900 * share), 1.1, 800 + variant, frame=384) * grain(seconds, 320, 0.7, 810 + variant)
    return stroke * through([(0.0, 0.0), (0.008, 1.0), (seconds * 0.6, 0.55), (seconds, 0.0)], seconds)


def pressed():
    """A plate pressed: its face goes down on the base."""
    return lay(0.08, [
        (0.0, 1.00, struck(0.08, [(247, 0.75, 0.060), (518, 0.42, 0.040), (1190, 0.28, 0.026), (2510, 0.14, 0.016)], first=0.0004)),
        (0.0, 0.10, rubbed(0.02, 3000, 1.5, 901) * falling(0.02, 0.010)),
    ])


def failed():
    """The bays are full: two soft notes, the second a step below the first. No crash, and no sad trombone."""
    def felt(hertz, fall):
        return struck(fall, [(hertz, 1.0, fall), (hertz * 2.0, 0.30, fall * 0.6), (hertz * 3.0, 0.10, fall * 0.35), (hertz * 0.5, 0.35, fall * 0.8)], first=0.004)

    return air(lay(1.0, [(0.0, 0.95, felt(A5 / 2.0, 0.55)), (0.27, 1.0, felt(G5 / 2.0, 0.80))]), wet=-22.0, fall=0.5, seed=23)


def won():
    """The lot is empty: four notes up, on the way to the stars, over a chord that stays."""
    steps = [(0.00, 0.62, C5), (0.09, 0.72, E5), (0.18, 0.82, G5), (0.27, 1.00, C6)]
    chord = [(0.270, 0.30, C5), (0.282, 0.26, G5), (0.294, 0.22, E6)]
    parts = [(at, level, bell(hertz, 0.80)) for at, level, hertz in steps]
    parts += [(at, level, bar(hertz, 1.70)) for at, level, hertz in chord]
    parts += [(at, 0.16, clack(place % 3)) for place, (at, _, _) in enumerate(steps)]
    return air(lay(1.9, parts), wet=-16.0, fall=1.0, seed=24)


def star(place):
    """A star of the win card: the first, the second or the third, each higher than the one before."""
    hertz = (E6, G6, C7)[place]
    glitter = rise(rubbed(0.25, lambda share: 7000 + (2500 * share), 0.9, 950 + place), 0.003) * falling(0.25, 0.20)
    return air(lay(0.9, [(0.0, 1.0, bell(hertz, 0.85)), (0.0, 0.32, bell(hertz / 2.0, 0.55)), (0.0, 0.05, glitter)]), wet=-17.0, fall=0.7, seed=25)


# Each file: how it is made, how loud its loudest tenth of a second is (LUFS), and how long it may be heard (seconds). The
# rare and the good lie on top, what every move makes lies under them, and a press or a mark is hardly there.
EFFECTS = {
    **{f"clack-{variant + 1}": (lambda variant=variant: clack(variant), -22.0, 0.15) for variant in range(3)},
    **{f"note-{colour}": (lambda step=step: note(step), -21.5, 0.20) for colour, step in COLOURS.items()},
    **{f"cleared-{colour}": (lambda step=step: cleared(step), -16.0, 0.65) for colour, step in COLOURS.items()},
    **{f"slide-{variant + 1}": (lambda variant=variant: slide(variant), -26.0, 0.25) for variant in range(3)},
    **{f"tarp-{variant + 1}": (lambda variant=variant: tarp(variant), -21.0, 0.35) for variant in range(2)},
    "revealed": (revealed, -20.0, 0.45),
    "peeked": (peeked, -25.0, 0.45),
    **{f"knock-{variant + 1}": (lambda variant=variant: knock(variant), -22.0, 0.15) for variant in range(2)},
    "armed": (armed, -33.0, 0.05),
    **{f"marked-{variant + 1}": (lambda variant=variant: marked(variant), -29.0, 0.10) for variant in range(2)},
    "pressed": (pressed, -27.0, 0.08),
    "failed": (failed, -19.0, 0.80),
    "won": (won, -15.0, 1.20),
    **{f"star-{place + 1}": (lambda place=place: star(place), -17.0, 0.60) for place in range(3)},
}
