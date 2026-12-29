// Convert a binary PPM (P6) produced by the Core previewer to PNG using Node's zlib.
import { readFileSync, writeFileSync } from 'node:fs';
import { deflateSync } from 'node:zlib';

const [, , inPath, outPath] = process.argv;
if (!inPath || !outPath) { console.error('usage: node ppm-to-png.mjs in.ppm out.png'); process.exit(2); }
const buf = readFileSync(inPath);
let pos = 0;
function token() {
  while (pos < buf.length && /\s/.test(String.fromCharCode(buf[pos]))) pos++;
  let s = '';
  while (pos < buf.length && !/\s/.test(String.fromCharCode(buf[pos]))) { s += String.fromCharCode(buf[pos]); pos++; }
  return s;
}
const magic = token();
if (magic !== 'P6') throw new Error('expected P6, got ' + magic);
const w = Number(token()), h = Number(token()), maxv = Number(token());
pos++; // single whitespace after maxval
if (maxv !== 255) throw new Error('only 8-bit PPM supported');
const pixels = buf.subarray(pos, pos + w * h * 3);
const raw = Buffer.alloc((w * 3 + 1) * h);
for (let y = 0; y < h; y++) {
  raw[y * (w * 3 + 1)] = 0;
  pixels.copy(raw, y * (w * 3 + 1) + 1, y * w * 3, (y + 1) * w * 3);
}
function crc32(buf) {
  let c = ~0;
  for (let i = 0; i < buf.length; i++) {
    c ^= buf[i];
    for (let k = 0; k < 8; k++) c = (c >>> 1) ^ (0xEDB88320 & -(c & 1));
  }
  return (~c) >>> 0;
}
function chunk(type, data) {
  const len = Buffer.alloc(4); len.writeUInt32BE(data.length);
  const td = Buffer.concat([Buffer.from(type, 'ascii'), data]);
  const crc = Buffer.alloc(4); crc.writeUInt32BE(crc32(td));
  return Buffer.concat([len, td, crc]);
}
const ihdr = Buffer.alloc(13);
ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4);
ihdr[8] = 8; ihdr[9] = 2; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
const png = Buffer.concat([
  Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]),
  chunk('IHDR', ihdr),
  chunk('IDAT', deflateSync(raw, { level: 9 })),
  chunk('IEND', Buffer.alloc(0))
]);
writeFileSync(outPath, png);
console.log('wrote', outPath, w + 'x' + h, png.length, 'bytes');
