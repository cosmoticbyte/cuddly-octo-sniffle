#!/usr/bin/env python3
"""Generate original Indian sunset-themed Android App Icon and Splash artwork for Sheru Bhai."""
import math
from pathlib import Path
import struct
import zlib

ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / 'Assets/Game/Art/Icons'


def write_png(path: Path, width: int, height: int, rgba_rows):
    def chunk(tag: bytes, data: bytes) -> bytes:
        return struct.pack('>I', len(data)) + tag + data + struct.pack('>I', zlib.crc32(tag + data) & 0xFFFFFFFF)

    raw = bytearray()
    for row in rgba_rows:
        raw.append(0)
        raw.extend(row)

    ihdr = struct.pack('>IIBBBBB', width, height, 8, 6, 0, 0, 0)
    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', ihdr) + chunk(b'IDAT', zlib.compress(bytes(raw), 9)) + chunk(b'IEND', b'')
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(png)


def lerp(a, b, t):
    return a + (b - a) * max(0.0, min(1.0, t))


def make_icon(size: int = 512):
    rows = []
    cx, cy = size * 0.5, size * 0.44
    sun_r = size * 0.22
    for y in range(size):
        row = bytearray()
        ny = y / (size - 1)
        for x in range(size):
            nx = x / (size - 1)
            # Rounded corner frame border
            dx = abs(nx - 0.5) * 2.0
            dy = abs(ny - 0.5) * 2.0
            border = dx > 0.91 or dy > 0.91
            inner_trim = (0.87 < dx <= 0.91) or (0.87 < dy <= 0.91)

            # Warm dusk-indigo to saffron-gold sky gradient
            if ny < 0.62:
                t = ny / 0.62
                r = lerp(22, 232, t * t * 0.7 + t * 0.3)
                g = lerp(34, 134, t)
                b = lerp(68, 48, t)
            else:
                # Valley land & receding village-to-town road
                t = (ny - 0.62) / 0.38
                r = lerp(42, 26, t)
                g = lerp(56, 36, t)
                b = lerp(34, 28, t)
                road_half = 0.025 + t * 0.14
                if abs(nx - 0.5) < road_half:
                    r, g, b = 52, 56, 62
                    if abs(nx - 0.5) < 0.006 + t * 0.008 and int(t * 9) % 2 == 0:
                        r, g, b = 242, 198, 108

            # Glowing golden sun disc above horizon
            sd = math.hypot(x - cx, y - cy)
            if ny < 0.62 and sd < sun_r:
                st = 1.0 - (sd / sun_r)
                r = lerp(246, 255, st)
                g = lerp(176, 234, st)
                b = lerp(64, 148, st)

            # Distant rolling hills silhouette
            hill_y = 0.62 - 0.055 * math.sin(nx * math.pi * 2.4 + 0.5) - 0.03 * math.cos(nx * math.pi * 5.0)
            if hill_y <= ny < 0.625:
                r, g, b = 34, 42, 52

            # Stylized Peepal tree silhouette on left side
            tx, ty = size * 0.25, size * 0.49
            if abs(x - tx) < size * 0.018 and size * 0.49 <= y <= size * 0.66:
                r, g, b = 24, 30, 36
            if math.hypot(x - tx, y - ty) < size * 0.095 or math.hypot(x - (tx - size * 0.05), y - (ty + size * 0.02)) < size * 0.07:
                r, g, b = 26, 44, 34

            if border:
                r, g, b = 15, 22, 34
            elif inner_trim:
                r, g, b = 240, 178, 76

            row.extend((int(r), int(g), int(b), 255))
        rows.append(row)
    write_png(OUT_DIR / 'SheruBhaiIcon.png', size, size, rows)


def make_splash(width: int = 1024, height: int = 512):
    rows = []
    cx, cy = width * 0.5, height * 0.48
    sun_r = height * 0.28
    for y in range(height):
        row = bytearray()
        ny = y / (height - 1)
        for x in range(width):
            nx = x / (width - 1)
            # Soft radial vignette around sunset emblem on dusk-indigo canvas
            rx = (nx - 0.5) * 2.0
            ry = (ny - 0.5) * 2.0
            rad = math.hypot(rx * 1.15, ry * 1.25)
            alpha = 255 if rad < 0.88 else int(max(0.0, 1.0 - (rad - 0.88) / 0.12) * 255)

            if ny < 0.60:
                t = ny / 0.60
                r = lerp(18, 228, t * 0.85)
                g = lerp(28, 128, t)
                b = lerp(54, 46, t)
            else:
                t = (ny - 0.60) / 0.40
                r, g, b = lerp(34, 18, t), lerp(44, 24, t), lerp(32, 30, t)
                road_half = 0.015 + t * 0.11
                if abs(nx - 0.5) < road_half:
                    r, g, b = 46, 50, 56
                    if abs(nx - 0.5) < 0.004 + t * 0.005 and int(t * 8) % 2 == 0:
                        r, g, b = 244, 198, 102

            sd = math.hypot(x - cx, y - cy)
            if ny < 0.60 and sd < sun_r:
                st = 1.0 - sd / sun_r
                r = lerp(246, 255, st)
                g = lerp(176, 232, st)
                b = lerp(66, 146, st)

            # Gold ring frame
            if 0.84 <= rad <= 0.88:
                r, g, b = 240, 178, 76

            row.extend((int(r), int(g), int(b), alpha))
        rows.append(row)
    write_png(OUT_DIR / 'SheruBhaiSplash.png', width, height, rows)


if __name__ == '__main__':
    make_icon(512)
    make_splash(1024, 512)
    print('Generated SheruBhaiIcon.png (512x512) and SheruBhaiSplash.png (1024x512).')
