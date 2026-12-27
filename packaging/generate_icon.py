#!/usr/bin/env python3
"""Generate a crisp multi-resolution Windows .ico icon for Java21 Visual Tutor using pure Python."""
from __future__ import annotations

import math
import struct
import zlib
from pathlib import Path


def _png_chunk(tag: bytes, data: bytes) -> bytes:
    crc = zlib.crc32(tag + data) & 0xFFFFFFFF
    return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", crc)


def _encode_rgba_png(width: int, height: int, pixels: bytearray) -> bytes:
    raw_rows = bytearray()
    stride = width * 4
    for y in range(height):
        raw_rows.append(0)
        start = y * stride
        raw_rows.extend(pixels[start : start + stride])
    ihdr = struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)
    idat = zlib.compress(bytes(raw_rows), level=9)
    return (
        b"\x89PNG\r\n\x1a\n"
        + _png_chunk(b"IHDR", ihdr)
        + _png_chunk(b"IDAT", idat)
        + _png_chunk(b"IEND", b"")
    )


def _render_icon_rgba(size: int) -> bytearray:
    buf = bytearray(size * size * 4)
    cx = (size - 1) / 2.0
    cy = (size - 1) / 2.0
    radius = size * 0.22

    for y in range(size):
        for x in range(size):
            nx = abs(x - cx) - (size * 0.45 - radius)
            ny = abs(y - cy) - (size * 0.45 - radius)
            outside = math.hypot(max(nx, 0.0), max(ny, 0.0)) + min(max(nx, ny), 0.0) - radius
            alpha_bg = max(0.0, min(1.0, 0.5 - outside))
            if alpha_bg <= 0.0:
                continue

            # Rich indigo -> sky-blue diagonal background
            t = (x + y) / max(1.0, 2.0 * size)
            r = int(17 + t * 28)
            g = int(28 + t * 62)
            b = int(78 + t * 96)

            ux = (x - cx) / (size * 0.5)
            uy = (y - cy) / (size * 0.5)
            dist = math.hypot(ux, uy)

            # Outer sky-blue / amber knowledge halo ring
            if 0.62 <= dist <= 0.72:
                mix = (ux + 1.0) * 0.5
                r = int(56 * (1 - mix) + 129 * mix)
                g = int(189 * (1 - mix) + 140 * mix)
                b = int(248 * (1 - mix) + 248 * mix)

            # Stylized Java coffee cup body (clean white)
            in_cup_body = (-0.36 <= ux <= 0.24) and (-0.02 <= uy <= 0.44)
            if in_cup_body:
                # Slightly taper bottom corners
                if uy <= 0.28 or ((ux + 0.06) ** 2 / 0.11 + (uy - 0.28) ** 2 / 0.04 <= 1.0):
                    r, g, b = 248, 250, 252

            # Cup handle on right
            h_dist = math.hypot((ux - 0.27) / 0.14, (uy - 0.17) / 0.16)
            if ux >= 0.22 and 0.58 <= h_dist <= 1.0:
                r, g, b = 224, 242, 254

            # Cup saucer bar underneath
            if -0.44 <= ux <= 0.34 and 0.48 <= uy <= 0.56:
                r, g, b = 56, 189, 248

            # Warm golden rising Java steam curves (2 stylized waves)
            for sx in (-0.18, 0.04):
                wave_x = sx + 0.055 * math.sin((uy + 0.35) * 9.5)
                if -0.52 <= uy <= -0.10 and abs(ux - wave_x) <= 0.055:
                    r, g, b = 251, 191, 36

            # Visual graph node dots around top-right (symbolizing flowchart + memory nodes)
            for dx, dy in ((0.44, -0.34), (0.28, -0.48)):
                if math.hypot(ux - dx, uy - dy) <= 0.075:
                    r, g, b = 52, 211, 153

            # Crisp rim highlight
            if -1.6 <= outside <= -0.3:
                r = min(255, r + 55)
                g = min(255, g + 100)
                b = min(255, b + 145)

            idx = (y * size + x) * 4
            buf[idx] = r
            buf[idx + 1] = g
            buf[idx + 2] = b
            buf[idx + 3] = int(alpha_bg * 255)
    return buf


def generate_ico(output_path: Path) -> None:
    sizes = [16, 32, 48, 256]
    png_blobs = []
    for sz in sizes:
        rgba = _render_icon_rgba(sz)
        png_blobs.append((sz, _encode_rgba_png(sz, sz, rgba)))

    header = struct.pack("<HHH", 0, 1, len(png_blobs))
    dir_entries = bytearray()
    offset = 6 + 16 * len(png_blobs)

    for sz, blob in png_blobs:
        w_byte = 0 if sz >= 256 else sz
        h_byte = 0 if sz >= 256 else sz
        dir_entries.extend(
            struct.pack("<BBBBHHII", w_byte, h_byte, 0, 0, 1, 32, len(blob), offset)
        )
        offset += len(blob)

    output_path.parent.mkdir(parents=True, exist_ok=True)
    output_path.write_bytes(header + bytes(dir_entries) + b"".join(b for _, b in png_blobs))


if __name__ == "__main__":
    out = Path(__file__).resolve().parent / "Java21VisualTutor.ico"
    generate_ico(out)
    print(f"ICON_GENERATED {out} ({out.stat().st_size} bytes)")
