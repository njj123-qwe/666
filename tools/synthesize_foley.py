"""Rebuild just the two B3 cues. Python standard library, no audio inputs."""

import argparse
import io
import math
import random
import struct
import wave
from pathlib import Path

RATE = 48000
OUT = Path(__file__).resolve().parents[1] / "Game/Assets/OffDuty/Art/Foley"


def ease(t):
    t = min(1.0, max(0.0, t))
    return t * t * (3 - 2 * t)


def gate(t, length, attack, release):
    return ease(t / attack) * ease((length - t) / release)


def tone(cycles):
    return math.sin(math.tau * cycles)


def brush():
    """Two hand-polish strokes with a little rubber chirp on the way back."""
    rng = random.Random(1601)
    slow = fast = phase = 0.0
    for i in range(round(.81 * RATE)):
        t = i / RATE
        noise = rng.random() * 2 - 1
        fast += .51 * (noise - fast)
        slow += .087 * (noise - slow)
        value = 0
        for start, duration, level in ((0, .39, 1), (.335, .454, .87)):
            u = t - start
            gain = level * gate(u, duration, .065, .215)
            friction = 1 + .21 * tone(28 * u + .08 * tone(9 * u))
            value += gain * friction * (.61 * fast + .84 * slow)
        u = t - .49
        phase += (810 + 445 * tone(3.2 * u) + 35 * tone(51 * u)) / RATE
        value += gate(u, .187, .024, .106) * (.21 * tone(phase) + .032 * tone(2 * phase))
        yield value


def casters():
    """Rubbery wheels on tile joints, then three staggered axle squeaks."""
    rng = random.Random(1602)
    rim = hub = 0.0
    voices = ((0, 101, 662), (.335, 113, 786), (.68, 96, 911))
    for i in range(round(1.31 * RATE)):
        t = i / RATE
        noise = rng.random() * 2 - 1
        rim += .16 * (noise - rim)
        hub += .015 * (noise - hub)
        value = 0.0
        for offset, pitch, squeak in voices:
            u = t - offset
            gain = gate(u, .61, .016, .305)
            if not gain:
                continue
            tread = .73 + .23 * tone(14 * u + 2 * u * u) + .13 * tone(38 * u)
            value += gain * tread * (1.95 * hub + .23 * rim + .085 * tone(pitch * u + .05 * tone(23 * u)))
            for joint in (.012, .073, .237, .293):
                v = u - joint
                if 0 < v < .085:
                    value += gain * ease(v / .0018) * math.exp(-57 * v) * (
                        .32 * tone((2.3 * pitch - v * 850) * v) + .18 * tone(pitch * 5.4 * v) + rim * .55)
            v = u - .132
            phase = squeak * v + 82 * v * v + .55 * tone(9 * v) + .05 * tone(73 * v)
            value += gate(v, .158, .016, .077) * (.212 * tone(phase) + .046 * tone(2.01 * phase))
        yield value


def encode(samples):
    # Remove subsonic drift, round sharp peaks and fade both edges before
    # matching the original five cues' peak of 21000 in signed 16-bit PCM.
    dc = 0.0
    filtered = []
    for sample in samples:
        dc += .004 * (sample - dc)
        filtered.append(math.tanh(.9 * (sample - dc)))
    size = len(filtered)
    scale = 21000 / max(abs(v) for v in filtered)
    pcm = [round(scale * v * gate(i, size - 1, 150, 1000)) for i, v in enumerate(filtered)]
    buf = io.BytesIO()
    with wave.open(buf, "wb") as stream:
        stream.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        stream.writeframes(struct.pack(f"<{size}h", *pcm))
    return buf.getvalue()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="compare files without modifying them")
    args = parser.parse_args()
    for name, synth in (("Wax", brush), ("Train", casters)):
        path = OUT / f"SFX_{name}.wav"
        data = encode(synth())
        if args.check:
            if not path.is_file() or path.read_bytes() != data:
                raise SystemExit(f"Missing or modified audio: {path}")
        else:
            OUT.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)
        print("Verified" if args.check else "Generated", path.name, len(data), "bytes")


if __name__ == "__main__":
    main()
