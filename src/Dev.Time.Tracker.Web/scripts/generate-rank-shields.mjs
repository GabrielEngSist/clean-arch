import { deflateSync } from "node:zlib";
import { mkdirSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const ROOT = dirname(fileURLToPath(import.meta.url));
const OUT = join(ROOT, "../public/shields");
const SIZE = 256;
const SCALE = 4;
const BIG = SIZE * SCALE;
const CX = BIG / 2;
const CY = BIG / 2;

mkdirSync(OUT, { recursive: true });

function crc32(bytes) {
  let crc = 0xffffffff;
  for (const byte of bytes) {
    crc ^= byte;
    for (let bit = 0; bit < 8; bit += 1) {
      crc = (crc >>> 1) ^ (0xedb88320 & -(crc & 1));
    }
  }
  return (crc ^ 0xffffffff) >>> 0;
}

function chunk(type, data) {
  const header = Buffer.from(type);
  const length = Buffer.alloc(4);
  length.writeUInt32BE(data.length);
  const crcInput = Buffer.concat([header, data]);
  const crc = Buffer.alloc(4);
  crc.writeUInt32BE(crc32(crcInput));
  return Buffer.concat([length, crcInput, crc]);
}

function encodePng(width, height, rgba) {
  const raw = Buffer.alloc((width * 4 + 1) * height);
  for (let y = 0; y < height; y += 1) {
    const row = y * (width * 4 + 1);
    raw[row] = 0;
    rgba.copy(raw, row + 1, y * width * 4, (y + 1) * width * 4);
  }
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(width, 0);
  ihdr.writeUInt32BE(height, 4);
  ihdr[8] = 8;
  ihdr[9] = 6;
  return Buffer.concat([
    Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]),
    chunk("IHDR", ihdr),
    chunk("IDAT", deflateSync(raw, { level: 9 })),
    chunk("IEND", Buffer.alloc(0))
  ]);
}

function lerp(a, b, t) {
  return a + (b - a) * t;
}

function fillPolygon(cover, points, value = 1) {
  const edges = [];
  for (let i = 0; i < points.length; i += 1) {
    const [x1, y1] = points[i];
    const [x2, y2] = points[(i + 1) % points.length];
    if (Math.abs(y1 - y2) < 0.01) {
      continue;
    }
    edges.push(y1 < y2 ? [x1, y1, x2, y2] : [x2, y2, x1, y1]);
  }

  const minY = Math.max(0, Math.floor(Math.min(...points.map((p) => p[1]))));
  const maxY = Math.min(BIG - 1, Math.ceil(Math.max(...points.map((p) => p[1]))));

  for (let y = minY; y <= maxY; y += 1) {
    const scan = y + 0.5;
    const xs = [];
    for (const [x1, y1, x2, y2] of edges) {
      if (scan < y1 || scan >= y2) {
        continue;
      }
      xs.push(lerp(x1, x2, (scan - y1) / (y2 - y1)));
    }
    xs.sort((a, b) => a - b);
    for (let i = 0; i + 1 < xs.length; i += 2) {
      const start = Math.max(0, Math.floor(xs[i]));
      const end = Math.min(BIG - 1, Math.ceil(xs[i + 1]));
      const row = y * BIG;
      for (let x = start; x <= end; x += 1) {
        cover[row + x] = value;
      }
    }
  }
}

function diamond(cx, cy, width, height) {
  return [
    [cx, cy - height / 2],
    [cx + width / 2, cy],
    [cx, cy + height / 2],
    [cx - width / 2, cy]
  ];
}

function wingBar(side, innerX, y, height, length, lift) {
  const x0 = CX + side * innerX;
  const x1 = CX + side * (innerX + length);
  return [
    [x0, y],
    [x1, y - lift],
    [x1, y - lift + height],
    [x0, y + height]
  ];
}

const BAR_COUNTS = [1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5];

function polygonsForRank(rank) {
  const k = SCALE;
  const bars = BAR_COUNTS[rank];
  const hasDiamond = rank >= 3;
  const diamondW = (26 + Math.min(rank, 10) * 1.2) * k;
  const diamondH = (40 + Math.min(rank, 10) * 1.8) * k;
  const height = (12 - Math.min(bars, 5) * 0.4) * k;
  const gap = 5.2 * k;
  const lift = 7 * k;
  const longest = (78 + rank * 1.8) * k;
  const taper = (11 + bars * 0.6) * k;
  const innerX = hasDiamond ? diamondW * 0.52 + 8 * k : 5 * k;
  const stackH = bars * height + (bars - 1) * gap;
  const y0 = CY - stackH / 2 + 2 * k;
  const ops = [];

  for (const side of [-1, 1]) {
    for (let i = 0; i < bars; i += 1) {
      const y = y0 + i * (height + gap);
      const length = longest - i * taper;
      ops.push({ points: wingBar(side, innerX, y, height, length, lift), value: 1 });
    }
  }

  if (hasDiamond) {
    ops.push({ points: diamond(CX, CY, diamondW, diamondH), value: 1 });
    if (rank >= 6) {
      ops.push({
        points: diamond(CX, CY, diamondW * 0.46, diamondH * 0.46),
        value: 0
      });
    }
  }

  if (rank >= 11) {
    ops.push({
      points: diamond(CX, CY - diamondH * 0.58, 11 * k, 16 * k),
      value: 1
    });
  }

  return ops;
}

function downsample(cover) {
  const rgba = Buffer.alloc(SIZE * SIZE * 4);
  const cell = SCALE * SCALE;
  for (let y = 0; y < SIZE; y += 1) {
    for (let x = 0; x < SIZE; x += 1) {
      let sum = 0;
      for (let oy = 0; oy < SCALE; oy += 1) {
        for (let ox = 0; ox < SCALE; ox += 1) {
          sum += cover[(y * SCALE + oy) * BIG + (x * SCALE + ox)];
        }
      }
      const alpha = Math.round((sum / cell) * 255);
      const i = (y * SIZE + x) * 4;
      rgba[i] = 255;
      rgba[i + 1] = 255;
      rgba[i + 2] = 255;
      rgba[i + 3] = alpha;
    }
  }
  return rgba;
}

for (let rank = 0; rank < 14; rank += 1) {
  const cover = new Uint8Array(BIG * BIG);
  for (const { points, value } of polygonsForRank(rank)) {
    fillPolygon(cover, points, value);
  }
  const png = encodePng(SIZE, SIZE, downsample(cover));
  const name = `${String(rank).padStart(2, "0")}.png`;
  writeFileSync(join(OUT, name), png);
  console.log(`wrote ${name} (${png.length} bytes)`);
}
