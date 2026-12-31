// Makes the mod's sounds out of the recordings in sources (all CC0, from freesound.org/s/<number>).
//   node make.mjs            into out, with a table of what came out
//   node make.mjs <folder>   the same, and copied there (the repo's assets\sounds)
// Each sound is one or more cuts, laid over each other to the sample, then brought to a loudness.
import fs from 'fs';
import path from 'path';
import { load, saveWav, spectrum, bands, envelope, decay, db, RATE } from './lib.mjs';
const here = path.dirname(new URL(import.meta.url).pathname).replace(/^\/([A-Za-z]:)/, '$1'), out = here + '/out';
const files = {}, source = id => files[id] ??= load(`${here}/sources/${id}.mp3`), power = d => 10 ** (d / 20);

// ---- tools ----
function filter(x, [b0, b1, b2, a0, a1, a2]) { const y = new Float32Array(x.length); let x1 = 0, x2 = 0, y1 = 0, y2 = 0; for (let i = 0; i < x.length; i++) { const v = (b0 * x[i] + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2) / a0; x2 = x1; x1 = x[i]; y2 = y1; y1 = v; y[i] = v; } return y; }
const w = f => 2 * Math.PI * f / RATE;
const low = (x, f, q = 0.707) => { const c = Math.cos(w(f)), s = Math.sin(w(f)) / (2 * q); return filter(x, [(1 - c) / 2, 1 - c, (1 - c) / 2, 1 + s, -2 * c, 1 - s]); };
const high = (x, f, q = 0.707) => { const c = Math.cos(w(f)), s = Math.sin(w(f)) / (2 * q); return filter(x, [(1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + s, -2 * c, 1 - s]); };
const bell = (x, f, q, g) => { const c = Math.cos(w(f)), s = Math.sin(w(f)) / (2 * q), a = 10 ** (g / 40); return filter(x, [1 + s * a, -2 * c, 1 - s * a, 1 + s / a, -2 * c, 1 - s / a]); };
function pitched(x, by) {       // by 0.9 is deeper and longer
  if (by === 1) return x; if (by > 1) x = low(low(x, RATE / 2 / by * 0.9), RATE / 2 / by * 0.9);
  const y = new Float32Array(Math.floor(x.length / by)), n = 16;
  for (let i = 0; i < y.length; i++) { const at = i * by, k0 = Math.floor(at); let v = 0; for (let k = k0 - n + 1; k <= k0 + n; k++) { const d = at - k; if (k < 0 || k >= x.length) continue; v += x[k] * (d === 0 ? 1 : Math.sin(Math.PI * d) / (Math.PI * d)) * (0.5 + 0.5 * Math.cos(Math.PI * d / n)); } y[i] = v; }
  return y;
}
/// How loud a knock is: K-weighted (as in LUFS), the loudest 80 ms.
export function loudness(x) {
  const k = filter(filter(x, [1.53512485958697, -2.69169618940638, 1.19839281085285, 1, -1.69065929318241, 0.73248077421585]), [1, -2, 1, 1, -1.99004745483398, 0.99007225036621]);
  const n = Math.round(RATE * 0.08); let s = 0, top = 0; for (let i = 0; i < k.length + n; i++) { s += (k[i] ?? 0) ** 2 - (k[i - n] ?? 0) ** 2; top = Math.max(top, s); } return -0.691 + 10 * Math.log10(top / n + 1e-12);
}
/// One knock of a recording: from its first sound on, at loudness 0.
function cut(id, at, { pitch = 1, from = 55, to = 0, hold = 0.12, fall = 0.05, len = 0.42 } = {}) {
  const x = source(id), a = Math.round((at - 0.02) * RATE), b = a + Math.round(0.09 * RATE); let top = 0; for (let i = a; i < b; i++) top = Math.max(top, Math.abs(x[i] ?? 0));
  let start = a; while (Math.abs(x[start] ?? 0) < top * 0.1) start++; start -= Math.round(RATE * 0.0012);
  let y = pitched(Float32Array.from({ length: Math.ceil(len * pitch * RATE) + 64 }, (_, i) => x[start + i] ?? 0), pitch);
  y = high(y, from); if (to) y = low(y, to);
  const n = Math.min(y.length, Math.round(len * RATE)), rise = RATE * 0.0008, last = RATE * 0.03; y = y.slice(0, n);
  for (let i = 0; i < n; i++) y[i] *= Math.min(1, i / rise) * (i / RATE < hold ? 1 : Math.exp(-(i / RATE - hold) / fall)) * Math.min(1, (n - i) / last);
  const g = power(-loudness(y)); return y.map(v => v * g);
}
/// The first instants of a knock, for its slap: what comes later is left to the other layers.
const slap = (id, at, o = {}) => cut(id, at, { from: 700, hold: 0.006, fall: 0.012, len: 0.12, ...o });
function layers(...list) {      // [cut, dB, later by ms]
  const n = Math.max(...list.map(([x, , ms = 0]) => x.length + Math.round(ms * RATE / 1000))), y = new Float32Array(n);
  for (const [x, d = 0, ms = 0] of list) { const g = power(d), s = Math.round(ms * RATE / 1000); for (let i = 0; i < x.length; i++) y[i + s] += x[i] * g; } return y;
}
/// To this loudness. What sticks out above -2.5 dB is rounded off, as a tape would.
function finish(x, target) {
  let y = x; const limit = power(-2.5), knee = limit * 0.6;
  for (let round = 0; round < 4; round++) { const g = power(target - loudness(y)); y = y.map(v => { v *= g; const m = Math.abs(v); return m <= knee ? v : Math.sign(v) * (knee + (limit - knee) * Math.tanh((m - knee) / (limit - knee))); }); }
  let end = y.length; while (end > 1 && Math.abs(y[end - 1]) < 0.0006) end--; return y.slice(0, end);
}

// ---- the sounds ----
const sounds = {};
const set = (name, target, list) => list.forEach((x, i) => sounds[`${name}-${i + 1}`] = finish(x, target));
// Everything has the same loudness: how loud a knock is in the game is decided there, by its speed.
const KNOCK = -13;
const RUBBER = '675335', LARGE = '264127', DRUM = '124979', WOOD = '734241', DULL = '788247', WHACK = '569541', VOLLEY = '497968', CLOTH = '520943', PUNCH = '685204', SPIKE = '816991', WHISTLE = '218318', CHIRP = '538422';

// The floor. The ball of the game is half a metre across, so everything is a bit deeper than the red playground ball it comes from.
// The harder it lands, the more of the slap and of the hollow ring of a ball that size.
set('floor-soft', KNOCK, [[3.02, 0.86], [5.25, 0.88], [8.93, 0.84], [0.89, 0.88]].map(([at, p], i) =>
  layers([cut(RUBBER, at, { pitch: p, to: 1500, hold: 0.05, fall: 0.045 }), 0], [cut(LARGE, [4.13, 3.46, 4.13, 3.46][i], { pitch: [1, 1.03, 1.06, 0.97][i], to: 700, hold: 0.05, fall: 0.05 }), -9])));
set('floor', KNOCK, [[3.02, 0.88], [5.25, 0.9], [8.93, 0.86], [0.89, 0.9], [3.02, 0.93]].map(([at, p], i) =>
  layers([cut(RUBBER, at, { pitch: p, to: 6000, hold: 0.08, fall: 0.06 }), 0], [cut(LARGE, [3.46, 4.13, 2.74, 1.97, 3.46][i], { pitch: [1, 0.98, 1.02, 1.05, 1.07][i], to: 1200, hold: 0.08, fall: 0.07 }), -5], [slap(DRUM, [2.52, 4.4, 6.31, 8.59, 10.2][i], { pitch: 0.9 }), -5])));
set('floor-hard', KNOCK, [[5.25, 0.86], [3.02, 0.84], [8.93, 0.9], [5.25, 0.92]].map(([at, p], i) =>
  layers([cut(RUBBER, at, { pitch: p, hold: 0.09, fall: 0.07 }), 0], [cut(LARGE, [1.97, 2.74, 3.46, 4.13][i], { pitch: [0.97, 1, 0.94, 1.02][i], to: 2500, hold: 0.12, fall: 0.09 }), -2], [slap(DRUM, [11.83, 14.6, 16.8, 18.6][i], { pitch: 0.92 }), -1])));
// The walls are padded: a dull thump, hardly any slap or ring.
set('wall', KNOCK, [[0.35, 1], [1.42, 1.04], [2.34, 0.95], [3.16, 1.06]].map(([at, p], i) =>
  layers([cut(DULL, at, { pitch: p, from: 45, hold: 0.07, fall: 0.05 }), 0], [cut(RUBBER, [3.02, 5.25, 8.93, 0.89][i], { pitch: 0.8, to: 900, hold: 0.05, fall: 0.04 }), -3], [slap(CLOTH, [1.22, 3.21, 3.46, 7.91][i], { from: 500, to: 3000 }), -13])));
// A stick on the ball: wood and rubber, short.
set('stick', KNOCK, [[13.29, 1.12], [1.83, 1.2], [14.48, 1.16], [7.26, 1.25]].map(([at, p], i) =>
  layers([cut(WHACK, at, { pitch: p, from: 210, hold: 0.025, fall: 0.03, len: 0.25 }), 0], [cut(DRUM, [2.52, 6.31, 10.2, 14.6][i], { pitch: 1.05, from: 120, hold: 0.03, fall: 0.03, len: 0.25 }), -4], [slap(WOOD, [0.15, 4.75, 0.48, 5.1][i], { from: 600, pitch: 1.1 }), -9])));
// Two balls: rubber on rubber, both ring.
set('ball', KNOCK, [[4.4, 1], [16.8, 1.07], [21.46, 0.95]].map(([at, p], i) =>
  layers([cut(DRUM, at, { pitch: p, to: 5000, hold: 0.08, fall: 0.05 }), 0], [cut(LARGE, [3.46, 4.13, 2.74][i], { pitch: [1.12, 1.18, 1.08][i], to: 1500, hold: 0.06, fall: 0.06 }), -5, 1.5])));
// Against somebody, softly or after it was dead.
set('body', KNOCK, [[1.94, 0.95], [4.15, 1], [1.94, 1.08]].map(([at, p], i) =>
  layers([cut(VOLLEY, at, { pitch: p, hold: 0.05, fall: 0.03, len: 0.25 }), 0], [cut(RUBBER, [8.93, 0.89, 12.66][i], { pitch: 0.85, to: 1000, hold: 0.04, fall: 0.03, len: 0.25 }), -5], [cut(CLOTH, [3.46, 3.21, 3.87][i], { from: 300, to: 3500, hold: 0.03, fall: 0.03, len: 0.2 }), -10])));
// Somebody is hit by a throw: the slap on the shirt, the thump of the body and the ball that rings after it.
set('hit', KNOCK + 1.5, [[2.52, 1], [2.52, 0.93], [13.41, 1], [2.52, 1.08]].map(([at, p], i) =>
  layers([cut(CLOTH, at, { pitch: p, from: 250, hold: 0.03, fall: 0.03, len: 0.3 }), -3], [cut(PUNCH, 0.065, { pitch: [0.95, 1.02, 0.9, 0.98][i], from: 60, hold: 0.05, fall: 0.04, len: 0.3 }), 0], [cut(DRUM, [11.83, 14.6, 10.2, 18.6][i], { pitch: [0.95, 0.9, 1, 0.97][i], from: 100, to: 5000, hold: 0.09, fall: 0.07 }), -2], [cut(LARGE, [1.97, 2.74, 3.46, 4.13][i], { pitch: 0.95, to: 700, hold: 0.09, fall: 0.07 }), -7])));

// ---- volleyball ----
// A stick that hits it hard: the hollow pop of a spiked volleyball, under the wood.
set('smash', KNOCK + 0.5, [[0.36, 1], [0.36, 1.08], [0.36, 0.94], [0.36, 1.14]].map(([at, p], i) =>
  layers([cut(SPIKE, at, { pitch: p, from: 80, hold: 0.07, fall: 0.05, len: 0.35 }), -3], [cut(WHACK, [1.83, 13.29, 7.26, 14.48][i], { pitch: [1.16, 1.1, 1.22, 1.13][i], from: 260, hold: 0.02, fall: 0.025, len: 0.2 }), 0], [slap(CLOTH, [2.52, 13.41, 2.52, 13.41][i], { from: 900, pitch: [1.1, 1, 1.18, 1.06][i] }), -1])));
// The umpire's whistle in a hall: a blow with its ring for a point, a short one when somebody may serve. They pierce, so they are softer.
set('whistle', KNOCK - 3, [1, 0.975, 1.02].map(p => cut(WHISTLE, 0.1, { pitch: p, from: 500, hold: 0.9, fall: 0.25, len: 1.25 })));
set('serve', KNOCK - 6, [1.15, 1.18].map(p => cut(CHIRP, 0.02, { pitch: p, from: 500, hold: 0.3, fall: 0.08, len: 0.42 })));

fs.rmSync(out, { recursive: true, force: true }); fs.mkdirSync(out, { recursive: true });
let bytes = 0; console.log('file            length  peak  loud  attack  T20   centre  octaves 63..8000, dB below the whole');
for (const [name, x] of Object.entries(sounds)) {
  saveWav(`${out}/${name}.wav`, x); bytes += 44 + x.length * 2;
  const p = spectrum(x, 0, x.length), b = bands(p), e = envelope(x, 1); let top = 0, at = 0, s = 0, f = 0; for (const v of x) top = Math.max(top, Math.abs(v)); for (let i = 1; i < e.length; i++) if (e[i] > e[at]) at = i; for (let i = 0; i < p.length; i++) { s += p[i]; f += p[i] * i * RATE / p.n; }
  console.log(`${name.padEnd(14)} ${(x.length / RATE * 1000).toFixed(0).padStart(5)}ms ${db(top).toFixed(1).padStart(5)} ${loudness(x).toFixed(1).padStart(5)} ${String(at).padStart(5)}ms ${String(decay(x, 0, x.length)).padStart(4)}ms ${(f / s).toFixed(0).padStart(5)}Hz ${[63, 125, 250, 500, 1000, 2000, 4000, 8000].map(k => Math.round(b[k]).toString().padStart(4)).join('')}`);
}
console.log(Object.keys(sounds).length, 'files,', (bytes / 1024).toFixed(0), 'KB');
if (process.argv[2]) { for (const f of fs.readdirSync(process.argv[2])) if (/\.wav$/.test(f)) fs.rmSync(path.join(process.argv[2], f)); for (const f of fs.readdirSync(out)) fs.copyFileSync(path.join(out, f), path.join(process.argv[2], f)); }
