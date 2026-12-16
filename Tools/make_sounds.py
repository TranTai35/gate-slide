"""Tổng hợp toàn bộ âm thanh cho Gate Slide (không dùng file mẫu nào) -> WAV 44.1kHz 16-bit mono."""
import sys, os, wave
import numpy as np

SR = 44100
OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)


def T(dur):
    return np.arange(int(dur * SR)) / SR


def save(name, x, peak=0.89):
    x = np.asarray(x, dtype=np.float64)
    m = np.max(np.abs(x))
    if m > 0:
        x = x / m * peak
    # fade rất ngắn hai đầu để không bị "tách"
    f = min(64, len(x) // 4)
    if not name.startswith("music"):   # nhạc nền lặp vòng thì không fade
        x[:f] *= np.linspace(0, 1, f)
        x[-f:] *= np.linspace(1, 0, f)
    data = (np.clip(x, -1, 1) * 32767).astype("<i2")
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(data.tobytes())
    print(f"{name}.wav  {len(x)/SR:.2f}s")


def onepole_lp(x, cutoff):
    a = np.exp(-2 * np.pi * cutoff / SR)
    y = np.empty_like(x); s = 0.0
    for i, v in enumerate(x):
        s = (1 - a) * v + a * s
        y[i] = s
    return y


def mix_at(buf, x, start):
    i = int(start * SR)
    if i >= len(buf): return
    n = min(len(x), len(buf) - i)
    buf[i:i + n] += x[:n]


def note_freq(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


# ---------------- nhạc cụ ----------------

def marimba(f, dur=0.6, vol=1.0):
    t = T(dur)
    x = (np.sin(2 * np.pi * f * t) * np.exp(-t * 7)
         + 0.35 * np.sin(2 * np.pi * f * 3.93 * t) * np.exp(-t * 22)
         + 0.12 * np.sin(2 * np.pi * f * 9.2 * t) * np.exp(-t * 45))
    x *= np.minimum(1, t / 0.003)
    return x * vol


def bell(f, dur=1.2, vol=1.0):
    t = T(dur)
    x = (np.sin(2 * np.pi * f * t) * np.exp(-t * 3.0)
         + 0.5 * np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t * 5)
         + 0.25 * np.sin(2 * np.pi * f * 3.01 * t) * np.exp(-t * 8)
         + 0.12 * np.sin(2 * np.pi * f * 4.2 * t) * np.exp(-t * 12))
    return x * np.minimum(1, t / 0.002) * vol


def bass(f, dur=0.5, vol=1.0):
    t = T(dur)
    x = np.sin(2 * np.pi * f * t) + 0.25 * np.sin(2 * np.pi * 2 * f * t) + 0.08 * np.sin(2 * np.pi * 3 * f * t)
    env = np.minimum(1, t / 0.008) * np.exp(-t * 3.5)
    env *= np.minimum(1, (dur - t) / 0.03).clip(0, 1)
    return x * env * vol


def pad(freqs, dur, vol=1.0):
    t = T(dur)
    x = np.zeros_like(t)
    for f in freqs:
        for det in (-0.004, 0.004):
            ff = f * (1 + det)
            x += np.sin(2 * np.pi * ff * t) + 0.18 * np.sin(2 * np.pi * 2 * ff * t)
    env = np.minimum(1, t / 0.35) * np.minimum(1, (dur - t) / 0.35).clip(0, 1)
    return x * env * vol / len(freqs)


def kick(vol=1.0):
    t = T(0.25)
    f = 45 + 95 * np.exp(-t * 30)
    ph = 2 * np.pi * np.cumsum(f) / SR
    return np.sin(ph) * np.exp(-t * 14) * vol


def hat(vol=1.0, dur=0.05):
    t = T(dur)
    n = np.diff(rng.standard_normal(len(t) + 1))
    return n * np.exp(-t * 90) * vol * 0.25


def shaker(vol=1.0):
    t = T(0.08)
    n = np.diff(rng.standard_normal(len(t) + 1))
    env = np.minimum(1, t / 0.015) * np.exp(-t * 50)
    return n * env * vol * 0.2


def clap(vol=1.0):
    t = T(0.18)
    n = rng.standard_normal(len(t))
    n = n - onepole_lp(n, 700)          # bỏ bớt trầm
    env = np.exp(-t * 28)
    for d in (0.0, 0.010, 0.020):       # vài cú vỗ chồng nhau
        env += 0.6 * np.exp(-np.maximum(t - d, 0) * 120) * (t >= d)
    return n * env * vol * 0.35


# ---------------- nhạc nền ----------------

CHORDS = {  # midi gốc của hợp âm (quãng 4)
    "C": [60, 64, 67], "Am": [57, 60, 64], "F": [53, 57, 60], "G": [55, 59, 62],
    "Em": [52, 55, 59], "Dm": [50, 53, 57],
}
SCALE = [60, 62, 64, 67, 69, 72, 74, 76, 79, 81]   # ngũ cung Đô, quãng 5-6 cho giai điệu


def melody_line(chord_names, steps_per_bar, rhythm, seed):
    r = np.random.default_rng(seed)
    notes = []
    idx = 4
    for b, name in enumerate(chord_names):
        tones = set(n % 12 for n in CHORDS[name])
        for s in range(steps_per_bar):
            if not rhythm[s % len(rhythm)] or (b % 4 == 3 and s >= steps_per_bar - 2):
                notes.append(None); continue
            idx = int(np.clip(idx + r.choice([-2, -1, -1, 0, 1, 1, 2]), 0, len(SCALE) - 1))
            if s % 2 == 0:  # phách mạnh: kéo về nốt trong hợp âm
                best = min(range(len(SCALE)), key=lambda k: (SCALE[k] % 12 not in tones, abs(k - idx)))
                idx = best
            notes.append(SCALE[idx])
    return notes


def render_song(bpm, chords, rhythm, drums, bass_pattern, mel_vol, seed, arp=False):
    beat = 60 / bpm
    bar = beat * 4
    length = bar * len(chords)
    tail = 2.0
    buf = np.zeros(int((length + tail) * SR))
    steps = 8
    mel = melody_line(chords, steps, rhythm, seed)

    for b, name in enumerate(chords):
        t0 = b * bar
        ch = CHORDS[name]
        # pad
        mix_at(buf, pad([note_freq(n) for n in ch], bar + 0.3, 0.16), t0)
        # bass
        root = note_freq(ch[0] - 24)
        for (pos, octv, dur) in bass_pattern:
            mix_at(buf, bass(root * octv, dur * beat, 0.55), t0 + pos * beat)
        # arpeggio nhanh (chỉ bài game, nửa sau mỗi 2 ô nhịp)
        if arp and b % 2 == 1:
            seq = [ch[0] + 12, ch[1] + 12, ch[2] + 12, ch[1] + 12]
            for s in range(16):
                mix_at(buf, marimba(note_freq(seq[s % 4] + 12), 0.25, 0.10), t0 + s * beat / 4)
        # trống
        for (kind, positions, vol) in drums:
            for pos in positions:
                fn = {"kick": kick, "hat": hat, "shaker": shaker, "clap": clap}[kind]
                mix_at(buf, fn(vol), t0 + pos * beat)
        # giai điệu
        for s in range(steps):
            n = mel[b * steps + s]
            if n is not None:
                mix_at(buf, marimba(note_freq(n), 0.7, mel_vol), t0 + s * beat / 2)

    # nối vòng: đuôi vang của cuối bài cộng vào đầu bài => lặp không bị hụt
    out = buf[:int(length * SR)].copy()
    t = buf[int(length * SR):]
    out[:len(t)] += t
    return out


# Main menu: 100 BPM, thong thả, trống nhẹ
menu = render_song(
    bpm=100,
    chords=["C", "Am", "F", "G", "C", "Am", "F", "G", "F", "G", "Em", "Am", "Dm", "G", "C", "G"],
    rhythm=[1, 0, 1, 0, 1, 1, 0, 0],
    drums=[("kick", [0, 2], 0.45), ("shaker", [0.5, 1.5, 2.5, 3.5], 0.5), ("hat", [1, 3], 0.25)],
    bass_pattern=[(0, 1, 1.8), (2, 1, 1.0), (3, 2, 0.9)],
    mel_vol=0.30, seed=3)
save("music_menu", menu, peak=0.8)

# Game: 128 BPM, sôi nổi hơn, trống 4 phách + clap + hat móc
game = render_song(
    bpm=128,
    chords=["C", "G", "Am", "F", "C", "G", "Am", "F", "F", "G", "Em", "Am", "F", "G", "C", "G"],
    rhythm=[1, 1, 0, 1, 1, 0, 1, 1],
    drums=[("kick", [0, 1, 2, 3], 0.6), ("clap", [1, 3], 0.55),
           ("hat", [0.5, 1.5, 2.5, 3.5], 0.5), ("hat", [0.25, 0.75, 1.25, 1.75, 2.25, 2.75, 3.25, 3.75], 0.15)],
    bass_pattern=[(0, 1, 0.45), (0.5, 2, 0.4), (1, 1, 0.45), (1.5, 2, 0.4),
                  (2, 1, 0.45), (2.5, 2, 0.4), (3, 1, 0.45), (3.5, 2, 0.4)],
    mel_vol=0.28, seed=11, arp=True)
save("music_game", game, peak=0.8)


# ---------------- hiệu ứng ----------------

# Bấm nút: tiếng "bóp" tròn, ngắn
t = T(0.09)
f = 650 + 650 * np.exp(-t * 60)
ph = 2 * np.pi * np.cumsum(f) / SR
click = (np.sin(ph) + 0.2 * np.sin(2 * ph)) * np.minimum(1, t / 0.002) * np.exp(-t * 55)
save("sfx_button", click, peak=0.7)

# Đặt khối: "cốc" gỗ ngắn
t = T(0.14)
drop = (np.sin(2 * np.pi * 520 * t) * np.exp(-t * 38)
        + 0.45 * np.sin(2 * np.pi * 1190 * t) * np.exp(-t * 65)
        + 0.18 * np.sin(2 * np.pi * 2230 * t) * np.exp(-t * 100))
nz = onepole_lp(rng.standard_normal(len(t)), 3000) * np.exp(-t * 400) * 1.5
drop = (drop + nz) * np.minimum(1, t / 0.0015)
save("sfx_block_drop", drop, peak=0.85)

# Khối bị hút vào cổng: va chạm + vỡ lấp lánh, dài hơn tiếng cốc
dur = 0.9
t = T(dur)
x = np.zeros_like(t)
# cú va: tiếng trầm + nhiễu
x += 0.9 * np.sin(2 * np.pi * (70 + 80 * np.exp(-t * 25)) * t) * np.exp(-t * 18)
n = rng.standard_normal(len(t))
n_hp = n - onepole_lp(n, 1500)
x += 0.7 * n_hp * np.exp(-t * 22)
# mảnh vỡ: nhiều tiếng "ting" cao, dồn ở đầu rồi thưa dần
for _ in range(55):
    st = min(rng.exponential(0.11), dur - 0.1)
    fr = rng.uniform(2200, 7000)
    d = rng.uniform(25, 60)
    tt = T(dur - st)
    ping = np.sin(2 * np.pi * fr * tt + rng.uniform(0, 6.28)) * np.exp(-tt * d)
    ping += 0.4 * np.sin(2 * np.pi * fr * 1.51 * tt) * np.exp(-tt * d * 1.5)
    mix_at(x, ping * rng.uniform(0.15, 0.45) * np.exp(-st * 3), st)
# tiếng "vút" nhỏ dần như bị hút vào
f = 900 * np.exp(-t * 2.5) + 180
ph = 2 * np.pi * np.cumsum(f) / SR
x += 0.25 * np.sin(ph) * np.exp(-t * 4) * np.minimum(1, t / 0.02)
save("sfx_block_exit", x, peak=0.85)

# Thắng: hợp âm rải đi lên + hợp âm vang lấp lánh
buf = np.zeros(int(2.4 * SR))
for i, m in enumerate([72, 76, 79, 84]):
    mix_at(buf, bell(note_freq(m), 0.9, 0.55), i * 0.11)
for m in [72, 76, 79, 84, 88]:
    mix_at(buf, bell(note_freq(m), 1.9, 0.32), 0.48)
for i in range(10):  # lấp lánh
    mix_at(buf, bell(note_freq(rng.choice([88, 91, 96, 100])), 0.4, 0.12), 0.5 + i * 0.07)
mix_at(buf, bass(note_freq(48), 1.6, 0.5), 0.48)
save("sfx_win", buf, peak=0.85)

# Thua: "wah wah wah waaah" đi xuống, kiểu kèn bị chặn tiếng
buf = np.zeros(int(2.6 * SR))
pos = 0.0
for i, (m, d) in enumerate([(67, 0.42), (66, 0.42), (65, 0.42), (64, 1.25)]):
    t = T(d)
    f0 = note_freq(m - 12)
    if i == 3:  # nốt cuối: rung + trượt xuống
        f = f0 * (1 + 0.025 * np.sin(2 * np.pi * 5.5 * t) * np.minimum(1, t / 0.3)) * (1 - 0.06 * (t / d) ** 2)
    else:
        f = np.full_like(t, f0)
    ph = 2 * np.pi * np.cumsum(f) / SR
    bright = np.sin(np.pi * np.minimum(t / min(d, 0.5), 1)) ** 0.7   # "wah": tối -> sáng -> tối
    if i == 3:
        bright = np.minimum(1, t / 0.15) * np.exp(-t * 1.2)
    x = np.zeros_like(t)
    for h in range(1, 10):
        x += np.sin(h * ph) / h * np.exp(-(h - 1) * (1.15 - bright))
    env = np.minimum(1, t / 0.03) * np.minimum(1, (d - t) / 0.06).clip(0, 1)
    mix_at(buf, x * env * 0.6, pos)
    pos += d
save("sfx_lose", buf, peak=0.3)
