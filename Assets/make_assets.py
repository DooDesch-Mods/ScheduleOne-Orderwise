"""Writes check.png (Lucide "check"), the effect pictures and the three interface sounds next to this file.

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


def picture(name, width, height, alpha):
    """A white picture whose alpha comes from a function of -1..1 coordinates; the game tints it."""
    image = Image.new("RGBA", (width, height))
    for y in range(height):
        for x in range(width):
            u, v = (x + 0.5) / width * 2 - 1, (y + 0.5) / height * 2 - 1
            image.putpixel((x, y), (255, 255, 255, int(255 * max(0.0, min(1.0, alpha(u, v))))))
    image.save(HERE / name)


def spark(u, v):
    # A four pointed star with a bright core.
    star = 1 - (abs(u) ** 0.55 + abs(v) ** 0.55)
    return star * 2.2 + max(0.0, 1 - math.hypot(u, v) * 3.5)


def ring(u, v):
    return math.exp(-((math.hypot(u, v) - 0.82) / 0.09) ** 2)


def glow(u, v):
    along = min(1.0, (u + 1) * 5) * (1 - (u + 1) / 2) ** 0.7
    return along * math.exp(-(v / 0.55) ** 2)


def loud(samples, peak=0.9):
    top = max(abs(s) for s in samples)
    return [s * peak / top for s in samples]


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
picture("spark.png", 32, 32, spark)
picture("ring.png", 64, 64, ring)
picture("glow.png", 128, 32, glow)
# A new deal: two rising plops.
write("pop", loud(mix(tone(0.12, 440, 900, 0.5), tone(0.18, 660, 1320, 0.5, delay=0.09))))
# A line is full: a chime running up a major chord, with a high shimmer on top.
write("done", loud(mix(tone(0.22, 784, 784), tone(0.22, 988, 988, delay=0.07), tone(0.24, 1175, 1175, delay=0.14),
                       tone(0.55, 1568, 1568, 0.6, delay=0.21), tone(0.45, 3136, 3136, 0.12, delay=0.24))))
write("fold", loud(mix(tone(0.14, 760, 330, 0.5), tone(0.10, 380, 165, 0.3))))
print("written:", ", ".join(sorted(p.name for p in HERE.iterdir())))
