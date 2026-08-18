/**
 * Generates the PWA icon set without any image dependency.
 * Run with: node scripts/generate-icons.mjs
 */
import { deflateSync } from 'node:zlib';
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const publicDir = join(dirname(fileURLToPath(import.meta.url)), '..', 'public');

const ACCENT_TOP = [82, 136, 193];
const ACCENT_BOTTOM = [52, 99, 150];
const WHITE = [255, 255, 255];

// ---------------------------------------------------------------- PNG encoding
const CRC_TABLE = (() => {
  const table = new Int32Array(256);
  for (let n = 0; n < 256; n += 1) {
    let c = n;
    for (let k = 0; k < 8; k += 1) {
      c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
    }
    table[n] = c;
  }
  return table;
})();

function crc32(buffer) {
  let crc = -1;
  for (let i = 0; i < buffer.length; i += 1) {
    crc = CRC_TABLE[(crc ^ buffer[i]) & 0xff] ^ (crc >>> 8);
  }
  return (crc ^ -1) >>> 0;
}

function chunk(type, data) {
  const length = Buffer.alloc(4);
  length.writeUInt32BE(data.length, 0);

  const typeAndData = Buffer.concat([Buffer.from(type, 'ascii'), data]);

  const crc = Buffer.alloc(4);
  crc.writeUInt32BE(crc32(typeAndData), 0);

  return Buffer.concat([length, typeAndData, crc]);
}

function encodePng(width, height, rgba) {
  const stride = width * 4;
  const raw = Buffer.alloc((stride + 1) * height);

  for (let y = 0; y < height; y += 1) {
    raw[y * (stride + 1)] = 0; // filter: none
    rgba.copy(raw, y * (stride + 1) + 1, y * stride, (y + 1) * stride);
  }

  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(width, 0);
  ihdr.writeUInt32BE(height, 4);
  ihdr[8] = 8; // bit depth
  ihdr[9] = 6; // colour type: RGBA
  ihdr[10] = 0;
  ihdr[11] = 0;
  ihdr[12] = 0;

  return Buffer.concat([
    Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]),
    chunk('IHDR', ihdr),
    chunk('IDAT', deflateSync(raw, { level: 9 })),
    chunk('IEND', Buffer.alloc(0)),
  ]);
}

// ---------------------------------------------------------------- drawing
function roundedRectCoverage(x, y, size, radius, inset) {
  const min = inset;
  const max = size - inset;

  if (x < min || y < min || x > max || y > max) return 0;

  const cx = Math.min(Math.max(x, min + radius), max - radius);
  const cy = Math.min(Math.max(y, min + radius), max - radius);
  const dx = x - cx;
  const dy = y - cy;

  return dx * dx + dy * dy <= radius * radius ? 1 : 0;
}

function segmentDistance(px, py, ax, ay, bx, by) {
  const abx = bx - ax;
  const aby = by - ay;
  const t = Math.max(0, Math.min(1, ((px - ax) * abx + (py - ay) * aby) / (abx * abx + aby * aby)));
  const dx = px - (ax + abx * t);
  const dy = py - (ay + aby * t);
  return Math.sqrt(dx * dx + dy * dy);
}

function drawIcon(size, { maskable = false } = {}) {
  const rgba = Buffer.alloc(size * size * 4);
  const inset = maskable ? 0 : size * 0.04;
  const radius = maskable ? 0.0001 : size * 0.22;

  // Checkmark geometry, in relative units, scaled down for maskable safe zone.
  const scale = maskable ? 0.62 : 0.78;
  const offset = (1 - scale) / 2;
  const point = (x, y) => [(offset + x * scale) * size, (offset + y * scale) * size];

  const [ax, ay] = point(0.16, 0.52);
  const [bx, by] = point(0.42, 0.76);
  const [cx, cy] = point(0.84, 0.26);
  const thickness = size * (maskable ? 0.055 : 0.07);

  const samples = 3;

  for (let y = 0; y < size; y += 1) {
    for (let x = 0; x < size; x += 1) {
      let bgCoverage = 0;
      let markCoverage = 0;

      for (let sy = 0; sy < samples; sy += 1) {
        for (let sx = 0; sx < samples; sx += 1) {
          const px = x + (sx + 0.5) / samples;
          const py = y + (sy + 0.5) / samples;

          bgCoverage += roundedRectCoverage(px, py, size, radius, inset);

          const distance = Math.min(
            segmentDistance(px, py, ax, ay, bx, by),
            segmentDistance(px, py, bx, by, cx, cy),
          );

          if (distance <= thickness) markCoverage += 1;
        }
      }

      const total = samples * samples;
      const bgAlpha = bgCoverage / total;
      const markAlpha = (markCoverage / total) * bgAlpha;

      const gradient = y / size;
      const bg = ACCENT_TOP.map((channel, i) => Math.round(channel + (ACCENT_BOTTOM[i] - channel) * gradient));

      const color = bg.map((channel, i) => Math.round(channel * (1 - markAlpha) + WHITE[i] * markAlpha));

      const index = (y * size + x) * 4;
      rgba[index] = color[0];
      rgba[index + 1] = color[1];
      rgba[index + 2] = color[2];
      rgba[index + 3] = Math.round(bgAlpha * 255);
    }
  }

  return encodePng(size, size, rgba);
}

// ---------------------------------------------------------------- output
mkdirSync(publicDir, { recursive: true });

const files = [
  ['icon-192.png', drawIcon(192)],
  ['icon-512.png', drawIcon(512)],
  ['icon-512-maskable.png', drawIcon(512, { maskable: true })],
  ['apple-touch-icon.png', drawIcon(180, { maskable: true })],
];

files.forEach(([name, buffer]) => {
  writeFileSync(join(publicDir, name), buffer);
  console.log(`wrote public/${name} (${buffer.length} bytes)`);
});
