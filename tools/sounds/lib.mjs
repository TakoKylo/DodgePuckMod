import { execFileSync } from 'child_process';
import fs from 'fs';
export const RATE = 48000;
export function load(file, rate = RATE, channels = 1) {
  const b = execFileSync('ffmpeg', ['-v', 'error', '-i', file, '-ac', String(channels), '-ar', String(rate), '-f', 'f32le', '-'], { maxBuffer: 1 << 30 });
  return new Float32Array(b.buffer.slice(b.byteOffset, b.byteOffset + (b.length & ~3)));
}
export function saveWav(file, x, rate = RATE) {
  const b = Buffer.alloc(44 + x.length * 2);
  b.write('RIFF', 0); b.writeUInt32LE(36 + x.length * 2, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(1, 22);
  b.writeUInt32LE(rate, 24); b.writeUInt32LE(rate * 2, 28); b.writeUInt16LE(2, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(x.length * 2, 40);
  for (let i = 0; i < x.length; i++) b.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(x[i] * 32767))), 44 + i * 2);
  fs.writeFileSync(file, b);
}
export function fft(re, im) {
  const n = re.length;
  for (let i = 1, j = 0; i < n; i++) { let bit = n >> 1; for (; j & bit; bit >>= 1) j ^= bit; j ^= bit; if (i < j) { [re[i], re[j]] = [re[j], re[i]]; [im[i], im[j]] = [im[j], im[i]]; } }
  for (let len = 2; len <= n; len <<= 1) {
    const a = -2 * Math.PI / len, half = len >> 1;
    for (let k = 0; k < half; k++) { const c = Math.cos(a * k), s = Math.sin(a * k);
      for (let i = k; i < n; i += len) { const j = i + half, r = re[j] * c - im[j] * s, m = re[j] * s + im[j] * c; re[j] = re[i] - r; im[j] = im[i] - m; re[i] += r; im[i] += m; } }
  }
}
export const db = v => 20 * Math.log10(Math.max(1e-9, v));
export function spectrum(x, from, len) {       // power per bin, Hann, padded to the next power of two
  let n = 1; while (n < len) n <<= 1; n = Math.max(n, 8192);
  const re = new Float64Array(n), im = new Float64Array(n);
  for (let i = 0; i < len; i++) re[i] = (x[from + i] || 0) * (0.5 - 0.5 * Math.cos(2 * Math.PI * i / len));
  fft(re, im); const p = new Float64Array(n / 2); for (let i = 0; i < n / 2; i++) p[i] = re[i] * re[i] + im[i] * im[i]; p.n = n; return p;
}
export function bands(p, rate = RATE) {        // share of the energy in each octave, dB below the whole
  const out = {}; let all = 0; for (const v of p) all += v;
  for (const f of [31, 63, 125, 250, 500, 1000, 2000, 4000, 8000, 16000]) { let s = 0; for (let i = Math.ceil(f / Math.SQRT2 * p.n / rate); i < Math.min(p.length, f * Math.SQRT2 * p.n / rate); i++) s += p[i]; out[f] = 10 * Math.log10(s / all + 1e-12); }
  return out;
}
export function peaks(p, count = 5, rate = RATE, lo = 60, hi = 9000) {
  const list = []; const w = Math.max(2, Math.round(15 * p.n / rate));
  for (let i = Math.round(lo * p.n / rate); i < hi * p.n / rate; i++) { let top = true; for (let k = 1; k <= w && top; k++) top = p[i] >= p[i - k] && p[i] >= p[i + k]; if (top) list.push([i * rate / p.n, 10 * Math.log10(p[i] + 1e-20)]); }
  list.sort((a, b) => b[1] - a[1]); const t = list[0]?.[1] ?? 0; return list.slice(0, count).map(([f, d]) => `${Math.round(f)}Hz${d - t < -0.05 ? (d - t).toFixed(0) : ''}`);
}
export function envelope(x, ms = 2, rate = RATE) { const w = Math.round(rate * ms / 1000), e = new Float32Array(Math.floor(x.length / w)); for (let i = 0; i < e.length; i++) { let s = 0; for (let k = 0; k < w; k++) s += x[i * w + k] ** 2; e[i] = Math.sqrt(s / w); } e.step = w; return e; }
export function onsets(x, { over = 12, floor = -48, gap = 0.12, ms = 2, rate = RATE } = {}) {
  const e = envelope(x, ms, rate), out = []; let last = -1e9; const back = Math.round(40 / ms);
  for (let i = 1; i < e.length; i++) { let before = 0; for (let k = 2; k <= back; k++) before += e[i - k] ?? 0; before /= back - 1;
    if (db(e[i]) > floor && db(e[i]) - db(before + 1e-6) > over && (i - last) * ms / 1000 > gap) { out.push(i * e.step); last = i; } }
  return out;
}
export function decay(x, from, len, fall = 20, rate = RATE) { const e = envelope(x.subarray(from, from + len), 5, rate); let top = 0, at = 0; for (let i = 0; i < Math.min(e.length, 12); i++) if (e[i] > top) { top = e[i]; at = i; } for (let i = at; i < e.length; i++) if (db(e[i]) < db(top) - fall && db(e[i + 1] ?? 0) < db(top) - fall) return (i - at) * 5; return NaN; }
/// K-weighted loudness of the loudest 400 ms window
export function loud(file) { const t = execFileSync('ffmpeg', ['-hide_banner', '-nostats', '-i', file, '-af', 'apad=pad_dur=0.5,ebur128=peak=true:framelog=verbose', '-f', 'null', '-'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }); return t; }
