import { deflateSync } from "node:zlib";
import { mkdirSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const ROOT = dirname(fileURLToPath(import.meta.url));
const OUT = join(ROOT, "../public/icons");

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

function setPixel(rgba, size, x, y, color, cover = 1) {
  if (x < 0 || y < 0 || x >= size || y >= size || cover <= 0) {
    return;
  }
  const i = (y * size + x) * 4;
  const t = Math.min(1, cover);
  rgba[i] = Math.round(rgba[i] * (1 - t) + color[0] * t);
  rgba[i + 1] = Math.round(rgba[i + 1] * (1 - t) + color[1] * t);
  rgba[i + 2] = Math.round(rgba[i + 2] * (1 - t) + color[2] * t);
  rgba[i + 3] = 255;
}

function fillRoundedRect(rgba, size, x0, y0, x1, y1, radius, color) {
  const r2 = radius * radius;
  for (let y = Math.floor(y0); y < Math.ceil(y1); y += 1) {
    for (let x = Math.floor(x0); x < Math.ceil(x1); x += 1) {
      const px = x + 0.5;
      const py = y + 0.5;
      let inside = px >= x0 && px <= x1 && py >= y0 && py <= y1;
      if (!inside) {
        continue;
      }
      const left = px < x0 + radius;
      const right = px > x1 - radius;
      const top = py < y0 + radius;
      const bottom = py > y1 - radius;
      if (left && top && (px - (x0 + radius)) ** 2 + (py - (y0 + radius)) ** 2 > r2) {
        continue;
      }
      if (right && top && (px - (x1 - radius)) ** 2 + (py - (y0 + radius)) ** 2 > r2) {
        continue;
      }
      if (left && bottom && (px - (x0 + radius)) ** 2 + (py - (y1 - radius)) ** 2 > r2) {
        continue;
      }
      if (right && bottom && (px - (x1 - radius)) ** 2 + (py - (y1 - radius)) ** 2 > r2) {
        continue;
      }
      setPixel(rgba, size, x, y, color);
    }
  }
}

function fillDiamond(rgba, size, cx, cy, width, height, color) {
  const hw = width / 2;
  const hh = height / 2;
  const minY = Math.max(0, Math.floor(cy - hh));
  const maxY = Math.min(size - 1, Math.ceil(cy + hh));
  for (let y = minY; y <= maxY; y += 1) {
    const t = Math.abs((y + 0.5 - cy) / hh);
    const span = hw * (1 - t);
    const start = Math.max(0, Math.floor(cx - span));
    const end = Math.min(size - 1, Math.ceil(cx + span));
    for (let x = start; x <= end; x += 1) {
      setPixel(rgba, size, x, y, color);
    }
  }
}

function paintIcon(size) {
  const rgba = Buffer.alloc(size * size * 4, 0);
  const bg = [15, 15, 15];
  const plate = [23, 23, 23];
  const teal = [126, 184, 176];
  const ink = [244, 244, 244];

  for (let i = 0; i < rgba.length; i += 4) {
    rgba[i] = bg[0];
    rgba[i + 1] = bg[1];
    rgba[i + 2] = bg[2];
    rgba[i + 3] = 255;
  }

  const inset = size * 0.12;
  fillRoundedRect(rgba, size, inset, inset, size - inset, size - inset, size * 0.18, plate);
  fillDiamond(rgba, size, size / 2, size / 2, size * 0.42, size * 0.56, teal);
  fillDiamond(rgba, size, size / 2, size / 2, size * 0.18, size * 0.24, ink);
  return rgba;
}

for (const size of [180, 192, 512]) {
  const name = size === 180 ? "apple-touch-icon.png" : `icon-${size}.png`;
  writeFileSync(join(OUT, name), encodePng(size, size, paintIcon(size)));
}

writeFileSync(join(OUT, "icon-512-maskable.png"), encodePng(512, 512, paintIcon(512)));
