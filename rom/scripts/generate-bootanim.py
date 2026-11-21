#!/usr/bin/env python3
"""Generate a compact 1220x2712 pOLED W10M bootanimation.zip (ZIP_STORED).

Uses Pillow when available and falls back to a zero-dependency pure-Python
indexed PNG encoder (zlib + struct) so generation works on any Python 3 install.
"""

from __future__ import annotations

import math
import struct
import zlib
import zipfile
from pathlib import Path

try:
    from PIL import Image, ImageDraw  # type: ignore
    HAS_PIL = True
except ImportError:
    HAS_PIL = False

ROOT = Path(__file__).resolve().parents[2]
OUT_ZIP = ROOT / "rom" / "vendor_w10m" / "media" / "bootanimation.zip"

WIDTH = 1220
HEIGHT = 2712
FPS = 60

# Palette indices:
# 0: #000000 (pOLED true black background)
# 1..8: Cobalt #0078D7 fade ramp for the 4-square Start emblem
# 9..13: White #FFFFFF intensity levels for subtle loading dots
COBALT = (0x00, 0x78, 0xD7)
PALETTE: list[tuple[int, int, int]] = [(0, 0, 0)]
for step in range(1, 9):
    t = step / 8.0
    PALETTE.append((int(COBALT[0] * t), int(COBALT[1] * t), int(COBALT[2] * t)))
for step in range(1, 6):
    v = int(255 * (step / 5.0))
    PALETTE.append((v, v, v))

PART0_FRAMES = 10  # Emblem fade-in (plays once)
PART1_FRAMES = 16  # Loading dots loop (plays until boot completes)

# Emblem geometry (centered slightly above vertical midpoint)
CX = WIDTH // 2
CY = HEIGHT // 2 - 120
SQUARE_SIZE = 104
SQUARE_GAP = 16

# Loading dots geometry (5 subtle dots below emblem)
DOT_COUNT = 5
DOT_Y = CY + SQUARE_SIZE + SQUARE_GAP + 220
DOT_RADIUS = 10
DOT_SPACING = 44


def emblem_rects() -> list[tuple[int, int, int, int]]:
    """Return (x0, y0, x1, y1) rectangles for the 4-square Start emblem."""
    half_gap = SQUARE_GAP // 2
    return [
        (CX - half_gap - SQUARE_SIZE, CY - half_gap - SQUARE_SIZE, CX - half_gap, CY - half_gap),
        (CX + half_gap, CY - half_gap - SQUARE_SIZE, CX + half_gap + SQUARE_SIZE, CY - half_gap),
        (CX - half_gap - SQUARE_SIZE, CY + half_gap, CX - half_gap, CY + half_gap + SQUARE_SIZE),
        (CX + half_gap, CY + half_gap, CX + half_gap + SQUARE_SIZE, CY + half_gap + SQUARE_SIZE),
    ]


def dot_rects(phase: float | None) -> list[tuple[int, int, int, int, int]]:
    """Return (x0, y0, x1, y1, palette_idx) for the 5 subtle loading dots."""
    if phase is None:
        return []
    rects: list[tuple[int, int, int, int, int]] = []
    start_x = CX - ((DOT_COUNT - 1) * DOT_SPACING) // 2
    for idx in range(DOT_COUNT):
        # Smooth traveling wave across the 5 dots
        wave = 0.5 + 0.5 * math.cos((phase - idx * 0.16) * 2.0 * math.pi)
        level = max(1, min(5, int(round(1 + wave * 4))))
        pal_idx = 8 + level  # indices 9..13
        dx = start_x + idx * DOT_SPACING
        rects.append((dx - DOT_RADIUS, DOT_Y - DOT_RADIUS, dx + DOT_RADIUS, DOT_Y + DOT_RADIUS, pal_idx))
    return rects


def _png_chunk(chunk_type: bytes, data: bytes) -> bytes:
    crc = zlib.crc32(chunk_type + data) & 0xFFFFFFFF
    return struct.pack(">I", len(data)) + chunk_type + data + struct.pack(">I", crc)


def encode_frame_pure_python(emblem_pal_idx: int, dot_phase: float | None) -> bytes:
    """Encode a 1220x2712 8-bit indexed PNG using only Python stdlib (zlib + struct)."""
    rects: list[tuple[int, int, int, int, int]] = []
    if emblem_pal_idx > 0:
        for x0, y0, x1, y1 in emblem_rects():
            rects.append((x0, y0, x1, y1, emblem_pal_idx))
    rects.extend(dot_rects(dot_phase))

    # Build sparse row map so empty #000000 scanlines reuse a single immutable bytes object
    row_spans: dict[int, list[tuple[int, int, int]]] = {}
    for x0, y0, x1, y1, pal_idx in rects:
        for y in range(max(0, y0), min(HEIGHT, y1)):
            row_spans.setdefault(y, []).append((max(0, x0), min(WIDTH, x1), pal_idx))

    blank_row = b"\x00" + (b"\x00" * WIDTH)
    compressor = zlib.compressobj(level=9)
    idat_parts: list[bytes] = []

    for y in range(HEIGHT):
        spans = row_spans.get(y)
        if not spans:
            idat_parts.append(compressor.compress(blank_row))
        else:
            row = bytearray(WIDTH + 1)  # filter byte 0 + WIDTH zero pixels
            for x0, x1, pal_idx in spans:
                row[1 + x0 : 1 + x1] = bytes([pal_idx]) * (x1 - x0)
            idat_parts.append(compressor.compress(bytes(row)))
    idat_parts.append(compressor.flush())
    idat_data = b"".join(idat_parts)

    ihdr = struct.pack(">IIBBBBB", WIDTH, HEIGHT, 8, 3, 0, 0, 0)
    plte = b"".join(bytes(rgb) for rgb in PALETTE)

    return (
        b"\x89PNG\r\n\x1a\n"
        + _png_chunk(b"IHDR", ihdr)
        + _png_chunk(b"PLTE", plte)
        + _png_chunk(b"IDAT", idat_data)
        + _png_chunk(b"IEND", b"")
    )


def encode_frame_pil(emblem_pal_idx: int, dot_phase: float | None) -> bytes:
    """Encode a 1220x2712 palette PNG using Pillow."""
    import io

    img = Image.new("P", (WIDTH, HEIGHT), 0)
    flat_palette: list[int] = []
    for r, g, b in PALETTE:
        flat_palette.extend([r, g, b])
    flat_palette.extend([0] * (768 - len(flat_palette)))
    img.putpalette(flat_palette)

    draw = ImageDraw.Draw(img)
    if emblem_pal_idx > 0:
        for x0, y0, x1, y1 in emblem_rects():
            draw.rectangle([x0, y0, x1 - 1, y1 - 1], fill=emblem_pal_idx)
    for x0, y0, x1, y1, pal_idx in dot_rects(dot_phase):
        draw.rectangle([x0, y0, x1 - 1, y1 - 1], fill=pal_idx)

    buf = io.BytesIO()
    img.save(buf, format="PNG", optimize=True, compress_level=9)
    return buf.getvalue()


def encode_frame(emblem_pal_idx: int, dot_phase: float | None) -> bytes:
    if HAS_PIL:
        return encode_frame_pil(emblem_pal_idx, dot_phase)
    return encode_frame_pure_python(emblem_pal_idx, dot_phase)


def main() -> int:
    OUT_ZIP.parent.mkdir(parents=True, exist_ok=True)
    desc_txt = f"{WIDTH} {HEIGHT} {FPS}\np 1 0 part0\np 0 0 part1\n".encode("ascii")

    with zipfile.ZipFile(OUT_ZIP, "w", compression=zipfile.ZIP_STORED) as zf:
        zf.writestr("desc.txt", desc_txt, compress_type=zipfile.ZIP_STORED)

        # part0: fade in 4-square Start emblem
        for i in range(PART0_FRAMES):
            pal_idx = max(1, min(8, int(round((i + 1) / PART0_FRAMES * 8))))
            png_bytes = encode_frame(emblem_pal_idx=pal_idx, dot_phase=None)
            zf.writestr(f"part0/{i:04d}.png", png_bytes, compress_type=zipfile.ZIP_STORED)

        # part1: full Cobalt emblem + looping subtle loading dots
        for i in range(PART1_FRAMES):
            phase = i / PART1_FRAMES
            png_bytes = encode_frame(emblem_pal_idx=8, dot_phase=phase)
            zf.writestr(f"part1/{i:04d}.png", png_bytes, compress_type=zipfile.ZIP_STORED)

    size_kb = OUT_ZIP.stat().st_size / 1024
    encoder = "Pillow" if HAS_PIL else "stdlib zlib+struct"
    print(
        f"[OK] Generated {OUT_ZIP.relative_to(ROOT)} ({size_kb:.1f} KB, "
        f"{PART0_FRAMES}+{PART1_FRAMES} frames, {WIDTH}x{HEIGHT}@{FPS}fps, ZIP_STORED, encoder={encoder})"
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
