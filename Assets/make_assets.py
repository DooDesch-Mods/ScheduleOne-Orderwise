"""Writes check.png (Lucide "check") and the three interface sounds next to this file.

    python make_assets.py
"""
import math
import pathlib
import struct
import wave

from PIL import Image, ImageDraw

HERE = pathlib.Path(__file__).parent
RATE = 44100


def check_png():
    # Lucide "check": M20 6 9 17l-5-5 in a 24 box, round caps, drawn large and scaled down.
    size, big = 64, 512
    scale = big / 24
    width = int(3 * scale)
    points = [(20 * scale, 6 * scale), (9 * scale, 17 * scale), (4 * scale, 12 * scale)]
    image = Image.new("RGBA", (big, big), (255, 255, 255, 0))
    draw = ImageDraw.Draw(image)
    draw.line(points, fill=(255, 255, 255, 255), width=width, joint="curve")
    for x, y in points:
        draw.ellipse((x - width / 2, y - width / 2, x + width / 2, y + width / 2), fill=(255, 255, 255, 255))
    image.resize((size, size), Image.LANCZOS).save(HERE / "check.png")


def tone(seconds, start_hz, end_hz, gain=0.5, delay=0.0):
    """A sine that glides from one pitch to another, with a fast attack and an exponential tail."""
    samples = [0.0] * int(delay * RATE)
    count = int(seconds * RATE)
    phase = 0.0
    for i in range(count):
        t = i / count
        phase += 2 * math.pi * (start_hz + (end_hz - start_hz) * t) / RATE
        envelope = min(1.0, i / (0.004 * RATE)) * math.exp(-4.5 * t) * (1 - t)
        samples.append(gain * envelope * (math.sin(phase) + 0.18 * math.sin(2 * phase)))
    return samples


def mix(*tracks):
    length = max(len(t) for t in tracks)
    return [sum(t[i] for t in tracks if i < len(t)) for i in range(length)]


def write(name, samples):
    with wave.open(str(HERE / f"{name}.wav"), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, s)) * 32767)) for s in samples))


check_png()
write("pop", tone(0.11, 520, 940))
write("done", mix(tone(0.16, 880, 880, 0.35), tone(0.24, 1318, 1318, 0.35, delay=0.08)))
write("fold", tone(0.09, 620, 380, 0.35))
print("written:", ", ".join(sorted(p.name for p in HERE.iterdir())))
