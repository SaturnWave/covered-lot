"""The building blocks of the game's sounds: struck tones, shaped noise, the air of a covered car park, and loudness.

Everything is computed, nothing is recorded or taken from anywhere, and every random number comes from a seed, so the same
code writes the same files. Signals are arrays of floats at RATE samples a second, mono, or two rows for stereo.
"""
import numpy as np
from scipy import signal

RATE = 48_000

# What a tone falls by in the time that is given as its fall: 60 dB, as rooms and bells are measured.
SIXTY_DB = np.log(1000.0)


def samples(seconds):
    return int(round(seconds * RATE))


def times(seconds):
    return np.arange(samples(seconds)) / RATE


def decibels(level):
    """The factor of a level in dB."""
    return 10.0 ** (level / 20.0)


def rise(sound, seconds):
    """The sound with its first moment faded in, so that it starts without a click."""
    count = min(samples(seconds), sound.shape[-1])
    faded = sound.copy()
    faded[..., :count] *= 0.5 - (0.5 * np.cos(np.pi * np.arange(count) / count))
    return faded


def close(sound, seconds):
    """The sound with its last moment faded out."""
    return rise(sound[..., ::-1], seconds)[..., ::-1]


def struck(seconds, tones, first=0.0008):
    """What a struck thing gives: a sum of sines, each as (hertz, level, seconds in which it falls by 60 dB)."""
    t = times(seconds)
    total = np.zeros_like(t)
    for hertz, level, fall in tones:
        if hertz < RATE / 2.2:
            total += level * np.exp(-SIXTY_DB * t / fall) * np.sin(2.0 * np.pi * hertz * t)
    return rise(total, first)


def falling(seconds, fall):
    """The envelope of something struck once: from 1 down by 60 dB in this time."""
    return np.exp(-SIXTY_DB * times(seconds) / fall)


def bell_curve(length, centre, octaves):
    """How loud each of the frame's frequencies is in a band around this centre, this many octaves wide."""
    hertz = np.fft.rfftfreq(length, 1.0 / RATE)
    distance = np.log2(np.maximum(hertz, 1.0) / centre)
    return np.exp(-0.5 * (distance / (octaves / 2.0)) ** 2)


def rubbed(seconds, centre, octaves, seed, frame=768):
    """
    Noise in one band that may move: the centre is hertz, or a function from the share of the time gone, 0 to 1, to hertz.
    It is shaped frame by frame with overlapping windows, so that a band that moves leaves no steps.
    """
    count = samples(seconds)
    white = np.random.default_rng(seed).standard_normal(count + (2 * frame))
    window = np.hanning(frame + 1)[:-1]
    hop = frame // 4
    total = np.zeros_like(white)
    for start in range(0, len(white) - frame, hop):
        share = np.clip((start + (frame / 2) - frame) / count, 0.0, 1.0)
        at = centre(share) if callable(centre) else centre
        spectrum = np.fft.rfft(white[start:start + frame] * window) * bell_curve(frame, at, octaves)
        total[start:start + frame] += np.fft.irfft(spectrum, frame) * window
    kept = total[frame:frame + count]
    return kept / np.sqrt(np.mean(kept ** 2))


def grain(seconds, hertz, depth, seed):
    """A rough surface: an envelope near 1 that trembles up to this many times a second, by this depth."""
    count = samples(seconds)
    slow = np.random.default_rng(seed).standard_normal(count + RATE)
    slow = signal.sosfiltfilt(signal.butter(2, hertz, "low", fs=RATE, output="sos"), slow)[RATE // 2:RATE // 2 + count]
    slow = np.abs(slow) / np.max(np.abs(slow))
    return (1.0 - depth) + (depth * slow * 1.6)


def through(points, seconds):
    """An envelope drawn through points of (seconds, level), straight between them."""
    at, levels = zip(*points)
    return np.interp(times(seconds), at, levels)


def lay(length, parts):
    """The parts, each as (seconds at which it starts, level, sound), laid over each other in this many seconds."""
    total = np.zeros(samples(length))
    for start, level, sound in parts:
        begin = samples(start)
        end = min(len(total), begin + len(sound))
        total[begin:end] += level * sound[:end - begin]
    return total


def air(sound, wet, fall, seed, tail=None):
    """
    The sound in the air of the car park: concrete all round, small, its highs gone first. Wet is in dB under the sound
    itself. The result is longer than the sound by the tail, as long as the fall unless it is given.
    """
    tail = fall if tail is None else tail
    count = samples(fall)
    white = np.random.default_rng(seed).standard_normal(count)
    t = np.arange(count) / RATE
    echo = np.zeros(count)
    for low, high, share in ((120, 700, 1.0), (700, 2500, 0.75), (2500, 8000, 0.4)):
        band = signal.sosfilt(signal.butter(2, (low, high), "band", fs=RATE, output="sos"), white)
        echo += band * np.exp(-SIXTY_DB * t / (fall * share))
    gap = samples(0.007)
    echo = np.concatenate([np.zeros(gap), rise(echo, 0.004)])
    echo /= np.sqrt(np.sum(echo ** 2))
    dry = np.concatenate([sound, np.zeros(samples(tail))])
    return dry + (decibels(wet) * signal.fftconvolve(sound, echo)[:len(dry)])


def without_silence(sound, floor=-60.0):
    """The sound without what lies under this many dB below its peak at its end, and closed softly."""
    loud = np.abs(sound) if sound.ndim == 1 else np.max(np.abs(sound), axis=0)
    heard = np.nonzero(loud > np.max(loud) * decibels(floor))[0]
    return close(sound[..., :heard[-1] + 1], 0.004)


def _weighted(sound):
    """The sound as the ear weighs it: the two filters of ITU-R BS.1770, whose numbers hold at 48,000 samples a second."""
    shelf = signal.lfilter([1.53512485958697, -2.69169618940638, 1.19839281085285], [1.0, -1.69065929318241, 0.73248077421585], sound)
    return signal.lfilter([1.0, -2.0, 1.0], [1.0, -1.99004745483398, 0.99007225036621], shelf)


def loudness(sound, window=0.1):
    """The loudest moment of an effect, in LUFS over a window this long: a short sound has no other loudness to speak of."""
    power = _weighted(np.concatenate([np.zeros(samples(window)), sound, np.zeros(samples(window))])) ** 2
    moving = np.convolve(power, np.ones(samples(window)) / samples(window), "valid")
    return -0.691 + (10.0 * np.log10(np.max(moving)))


def programme_loudness(stereo):
    """The loudness of music, in LUFS, over the whole of it and gated as BS.1770 says."""
    size, hop = samples(0.4), samples(0.1)
    weighted = np.stack([_weighted(channel) for channel in stereo])
    blocks = np.array([np.sum(np.mean(weighted[:, at:at + size] ** 2, axis=1)) for at in range(0, stereo.shape[1] - size, hop)])
    level = -0.691 + (10.0 * np.log10(blocks + 1e-12))
    heard = blocks[level > -70.0]
    gate = -0.691 + (10.0 * np.log10(np.mean(heard))) - 10.0
    return -0.691 + (10.0 * np.log10(np.mean(blocks[(level > -70.0) & (level > gate)])))


def true_peak(sound):
    """The highest point between the samples too, in dB of full scale."""
    return 20.0 * np.log10(np.max(np.abs(signal.resample_poly(sound, 4, 1, axis=-1))))


def heard_for(sound, floor=-30.0):
    """How long the sound is heard, in seconds: until its envelope has fallen by this many dB for good."""
    envelope = np.sqrt(signal.fftconvolve(sound ** 2, np.ones(samples(0.004)) / samples(0.004), "same").clip(0.0))
    return np.nonzero(envelope > np.max(envelope) * decibels(floor))[0][-1] / RATE
