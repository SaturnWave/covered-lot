"""
Writes the game's sounds into Assets/CoveredLot/Resources/Sounds: every effect as a mono WAV and the music as an Ogg Vorbis
file. Run it after a change to effects.py or music.py; the files are kept in the repository, so nothing else needs it.

    py -3 tools/sounds/make.py             every file
    py -3 tools/sounds/make.py --effects   the effects alone, as the music takes about a minute

It needs numpy and scipy, and for the music the imageio-ffmpeg package, whose ffmpeg writes Vorbis. Nothing is recorded or
taken from anywhere: the sounds are the project's own. The same code writes the same effects. An effect that is heard
for longer than its event allows, or that comes too near full scale, stops the run.
"""
import re
import subprocess
import sys
import wave
from pathlib import Path

import numpy as np

sys.dont_write_bytecode = True  # The modules beside this one leave no folder of theirs in the repository.

import effects
import music
import synth

FOLDER = Path(__file__).resolve().parents[2] / "Assets" / "CoveredLot" / "Resources" / "Sounds"

# The most a file may reach between its samples, in dB of full scale: room for sounds that fall together.
HIGHEST_PEAK = -3.0

# How loud the music's file is, in LUFS; the game plays it well below that.
MUSIC_LOUDNESS = -18.0

# The music's quality on Vorbis's scale, and how many times it is packed at most, each time a hundredth higher.
MUSIC_QUALITY = 6.0
MOST_PACKINGS = 40

# What tools/scan-before-push.sh takes for a path on somebody's computer or for an address. In a megabyte of packed sound a
# few bytes read like one now and then, and the scan is right to let no such file through.
READS_AS_PERSONAL = re.compile(
    rb"(^|[^A-Za-z0-9])[A-Za-z]:[\\/][A-Za-z0-9._$ -]|[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}",
    re.MULTILINE)


def as_samples(sound):
    """The sound as 16-bit whole numbers, as a WAV holds them."""
    return np.round(sound * 32767.0).astype("<i2")


def effect(name):
    """The effect as the game gets it: without silence round it, and as loud as EFFECTS says."""
    make, target, longest = effects.EFFECTS[name]
    sound = synth.without_silence(make())
    sound = sound * synth.decibels(target - synth.loudness(sound))
    peak, heard = synth.true_peak(sound), synth.heard_for(sound)
    if peak > HIGHEST_PEAK or heard > longest:
        sys.exit(f"{name}: its peak is {peak:.1f} dB of at most {HIGHEST_PEAK}, and it is heard for {heard:.2f} s of at most {longest:.2f}.")
    print(f"{name:15} {len(sound) / synth.RATE:5.2f} s long, heard for {heard:4.2f}, {target:5.1f} LUFS, peak {peak:5.1f} dB")
    return sound


def write_wav(path, sound):
    with wave.open(str(path), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(synth.RATE)
        file.writeframes(as_samples(sound).tobytes())


def pack(loop, path):
    """Writes the music as Vorbis, and again a little better as long as its bytes read as something of somebody's."""
    from imageio_ffmpeg import get_ffmpeg_exe

    samples = as_samples(loop.T).tobytes()
    for time in range(MOST_PACKINGS):
        quality = MUSIC_QUALITY + time / 100
        command = [
            get_ffmpeg_exe(), "-hide_banner", "-loglevel", "error", "-y", "-f", "s16le", "-ar", str(synth.RATE), "-ac", "2", "-i", "-",
            "-c:a", "libvorbis", "-q:a", f"{quality:.2f}", "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", str(path)]
        subprocess.run(command, input=samples, check=True)
        if not READS_AS_PERSONAL.search(path.read_bytes()):
            return quality

    sys.exit(f"music: each of {MOST_PACKINGS} packings has bytes that tools/scan-before-push.sh stops.")


def write_music(path):
    loop = music.loop()
    loop = loop * synth.decibels(MUSIC_LOUDNESS - synth.programme_loudness(loop))
    peak = max(synth.true_peak(channel) for channel in loop)
    if peak > HIGHEST_PEAK:
        sys.exit(f"music: its peak is {peak:.1f} dB of at most {HIGHEST_PEAK}.")
    quality = pack(loop, path)
    print(f"{'music':15} {loop.shape[1] / synth.RATE:5.2f} s long, {MUSIC_LOUDNESS:5.1f} LUFS, peak {peak:5.1f} dB, quality {quality:.2f}")


def main():
    FOLDER.mkdir(parents=True, exist_ok=True)
    for name in effects.EFFECTS:
        write_wav(FOLDER / f"{name}.wav", effect(name))
    if "--effects" not in sys.argv[1:]:
        write_music(FOLDER / "music.ogg")


if __name__ == "__main__":
    main()
