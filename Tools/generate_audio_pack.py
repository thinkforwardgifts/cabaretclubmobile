"""
Synthesizes the complete 100% original, copyright-free Studio Audio Package for King of Cabaret:
  - 5 cohesive original music tracks (Assets/Resources/Audio/Music/*.wav)
      1. BGM_Title_Atmosphere.wav   (84 BPM, Dm9, seamless loop)
      2. BGM_Club_Main.wav          (106 BPM, Fm9, seamless loop)
      3. BGM_Shift_FloorLoop.wav    (114 BPM, Gm7, seamless loop)
      4. BGM_Fever_PartyTime.wav    (124 BPM, Amaj9, seamless loop)
      5. STING_Shift_Results.wav    (110 BPM, Dmaj9, 5.2s golden victory sting)
  - 20 studio SFX & Ambience WAVs (Assets/Resources/Audio/SFX/*.wav)
      Environment, Gameplay Actions, UI, and Character/Table Foley.

All tracks are 44.1 kHz 16-bit Stereo PCM, mobile-speaker sculpted (gentle HPF >65Hz, soft limiter).
"""
import math
import os
import wave
import numpy as np

ROOT = r"C:\Users\erics\CabaretClubMobile"
MUSIC_DIR = os.path.join(ROOT, "Assets", "Resources", "Audio", "Music")
SFX_DIR   = os.path.join(ROOT, "Assets", "Resources", "Audio", "SFX")
os.makedirs(MUSIC_DIR, exist_ok=True)
os.makedirs(SFX_DIR, exist_ok=True)

SR = 44100
RNG = np.random.default_rng(2026)


def midi_to_hz(m):
    return 440.0 * (2.0 ** ((m - 69.0) / 12.0))


def simple_hpf(sig, cutoff_hz=65.0):
    """One-pole high-pass filter so mobile phone speakers stay punchy and never muddy."""
    rc = 1.0 / (2.0 * math.pi * cutoff_hz)
    dt = 1.0 / SR
    alpha = rc / (rc + dt)
    out = np.zeros_like(sig)
    # Vectorized approximation via moving average subtraction for fast, clean DC/sub rolloff
    win = max(3, int(SR / (cutoff_hz * 1.6)))
    kernel = np.ones(win, dtype=np.float32) / win
    if sig.ndim == 2:
        for ch in range(sig.shape[1]):
            low = np.convolve(sig[:, ch], kernel, mode="same")
            out[:, ch] = sig[:, ch] - low * 0.85
    else:
        low = np.convolve(sig, kernel, mode="same")
        out = sig - low * 0.85
    return out


def simple_lpf(sig, cutoff_hz=4000.0):
    win = max(2, int(SR / (cutoff_hz * 1.8)))
    kernel = np.ones(win, dtype=np.float32) / win
    if sig.ndim == 2:
        out = np.zeros_like(sig)
        for ch in range(sig.shape[1]):
            out[:, ch] = np.convolve(sig[:, ch], kernel, mode="same")
        return out
    return np.convolve(sig, kernel, mode="same")


def add_warm_reverb(stereo, mix=0.22):
    """Warm stereo lounge room reverb using prime-spaced multi-tap comb delays."""
    out = stereo.copy()
    taps = [(1481, 0.34, 0.24), (2213, 0.22, 0.30), (3319, 0.20, 0.16), (4877, 0.12, 0.15)]
    n = stereo.shape[0]
    for delay, gl, gr in taps:
        if delay < n:
            out[delay:, 0] += stereo[:-delay, 0] * gl * mix
            out[delay:, 1] += stereo[:-delay, 1] * gr * mix
            # Wrap tail back to start for seamless looping!
            out[:delay, 0] += stereo[-delay:, 0] * gl * mix * 0.65
            out[:delay, 1] += stereo[-delay:, 1] * gr * mix * 0.65
    return out


def save_wav(path, stereo, target_peak=0.82, hpf_hz=65.0):
    if stereo.ndim == 1:
        stereo = np.stack([stereo, stereo], axis=-1)
    if hpf_hz > 0:
        stereo = simple_hpf(stereo, hpf_hz)
    # Soft saturation limiter
    peak = np.max(np.abs(stereo)) + 1e-6
    stereo = stereo * (target_peak / peak)
    stereo = np.tanh(stereo * 1.15) / np.tanh(1.15) * target_peak
    pcm = np.clip(stereo * 32767.0, -32767, 32767).astype(np.int16)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    print(f"Saved {os.path.basename(path)} ({stereo.shape[0]/SR:.2f}s)")


def synth_rhodes_note(freq, dur, vel=0.5):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    # Classic electric piano: warm fundamental + bell tine FM decay + gentle tremolo
    env = np.minimum(1.0, t / 0.012) * np.exp(-t * 2.1)
    tine_env = np.exp(-t * 14.0)
    mod = np.sin(2.0 * math.pi * freq * 3.0 * t) * 1.4 * tine_env
    sig = (np.sin(2.0 * math.pi * freq * t + mod) + 0.22 * np.sin(2.0 * math.pi * freq * 2.0 * t) * np.exp(-t * 4.5))
    trem = 1.0 + 0.06 * np.sin(2.0 * math.pi * 4.8 * t)
    return (sig * env * trem * vel).astype(np.float32)


def synth_bass_note(freq, dur, vel=0.55):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    env = np.minimum(1.0, t / 0.008) * np.exp(-t * 3.2)
    sig = 0.72 * np.sin(2.0 * math.pi * freq * t) + 0.28 * np.sin(2.0 * math.pi * freq * 2.0 * t) * np.exp(-t * 6.0)
    return (sig * env * vel).astype(np.float32)


def synth_brass_note(freq, dur, vel=0.36):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    env = np.minimum(1.0, t / 0.045) * np.exp(-t * 1.8)
    # Warm brassy saw-like harmonic stack (low-passed softly)
    sig = np.zeros(n, dtype=np.float32)
    for k in range(1, 7):
        sig += (1.0 / (k ** 1.15)) * np.sin(2.0 * math.pi * freq * k * t)
    return (sig * env * vel * 0.65).astype(np.float32)


def synth_guitar_chuck(freq, dur=0.14, vel=0.28):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    env = np.minimum(1.0, t / 0.004) * np.exp(-t * 24.0)
    sig = np.sin(2.0 * math.pi * freq * t) + 0.5 * np.sin(2.0 * math.pi * freq * 2.0 * t) + 0.3 * np.sin(2.0 * math.pi * freq * 3.0 * t)
    return (sig * env * vel).astype(np.float32)


def synth_kick(vel=0.58):
    n = int(0.18 * SR)
    t = np.arange(n, dtype=np.float32) / SR
    f = 135.0 * np.exp(-t * 28.0) + 52.0
    phase = np.cumsum(2.0 * math.pi * f / SR)
    env = np.exp(-t * 18.0)
    return (np.sin(phase) * env * vel).astype(np.float32)


def synth_hat(vel=0.18, dur=0.06):
    n = int(dur * SR)
    t = np.arange(n, dtype=np.float32) / SR
    noise = RNG.uniform(-1.0, 1.0, n).astype(np.float32)
    # High-pass emphasize crisp metallic shimmer
    hp = np.diff(noise, prepend=0.0)
    return (hp * np.exp(-t * (28.0 if dur < 0.08 else 9.0)) * vel).astype(np.float32)


def synth_clap(vel=0.28):
    n = int(0.14 * SR)
    t = np.arange(n, dtype=np.float32) / SR
    noise = RNG.uniform(-1.0, 1.0, n).astype(np.float32)
    env = np.exp(-t * 26.0) * (1.0 + 0.6 * np.sin(t * 260.0))
    return (simple_lpf(noise, 3200.0) * env * vel).astype(np.float32)


def mix_into(buf, mono, start_sample, pan=0.0):
    n = len(mono)
    L = buf.shape[0]
    lg = math.cos((pan + 1.0) * math.pi * 0.25)
    rg = math.sin((pan + 1.0) * math.pi * 0.25)
    idx = (np.arange(n) + start_sample) % L  # Seamless bar-wrap!
    buf[idx, 0] += mono * lg
    buf[idx, 1] += mono * rg


def build_lounge_track(path, bpm, bars, chords, bass_roots, style="main"):
    beat_sec = 60.0 / bpm
    total_beats = bars * 4
    total_samples = int(total_beats * beat_sec * SR)
    buf = np.zeros((total_samples, 2), dtype=np.float32)

    for bar in range(bars):
        chord = chords[bar % len(chords)]
        root = bass_roots[bar % len(bass_roots)]
        bar_start = int(bar * 4 * beat_sec * SR)

        # 1. Warm Rhodes Electric Piano voicings
        chord_hits = [0.0, 2.5] if style in ("main", "shift") else ([0.0] if style == "title" else [0.0, 1.5, 2.5, 3.5])
        for hb in chord_hits:
            st = bar_start + int(hb * beat_sec * SR)
            dur = beat_sec * (3.6 if style == "title" else 1.8)
            for idx_n, m in enumerate(chord):
                pan = -0.25 + (idx_n / max(1, len(chord) - 1)) * 0.50
                mix_into(buf, synth_rhodes_note(midi_to_hz(m), dur, vel=0.18 if style != "fever" else 0.20), st, pan=pan)

        # 2. Smooth Bassline
        if style == "title":
            mix_into(buf, synth_bass_note(midi_to_hz(root), beat_sec * 3.5, vel=0.38), bar_start, pan=0.0)
        elif style == "fever":
            for b in range(8):
                st = bar_start + int(b * 0.5 * beat_sec * SR)
                note = root + (12 if b % 2 == 1 else 0)
                mix_into(buf, synth_bass_note(midi_to_hz(note), beat_sec * 0.45, vel=0.42), st, pan=0.0)
        else:
            for hb, off in ((0.0, 0), (1.5, 0), (2.5, 7), (3.5, 5)):
                st = bar_start + int(hb * beat_sec * SR)
                mix_into(buf, synth_bass_note(midi_to_hz(root + off), beat_sec * 0.9, vel=0.40), st, pan=0.0)

        # 3. Muted Clean Funk Guitar (Main, Shift, Fever)
        if style in ("main", "shift", "fever"):
            for hb in (0.5, 1.75, 2.5, 3.25):
                st = bar_start + int(hb * beat_sec * SR)
                g_note = chord[-1] + 12
                mix_into(buf, synth_guitar_chuck(midi_to_hz(g_note), 0.12, vel=0.16), st, pan=0.38)

        # 4. Percussion Groove
        for b in range(4):
            bst = bar_start + int(b * beat_sec * SR)
            if style != "title":
                if style == "fever" or b in (0, 2):
                    mix_into(buf, synth_kick(0.46 if style == "fever" else 0.36), bst, pan=0.0)
                if b in (1, 3):
                    mix_into(buf, synth_clap(0.24 if style == "fever" else 0.14), bst, pan=-0.10)
            # Soft brushed 8th-note hats / ride
            for sub in (0.0, 0.5):
                hst = bar_start + int((b + sub) * beat_sec * SR)
                vel = 0.08 if style == "title" else (0.14 if sub == 0.0 else 0.09)
                mix_into(buf, synth_hat(vel, dur=0.12 if style == "title" else 0.055), hst, pan=0.22)

        # 5. Glossy Brass / Sax Accent on Turnaround Bars
        if style == "fever" or (style == "main" and bar % 4 == 3):
            for hb, m in ((0.0, chord[-1] + 12), (0.75, chord[-2] + 12), (1.5, chord[-1] + 14)):
                st = bar_start + int(hb * beat_sec * SR)
                mix_into(buf, synth_brass_note(midi_to_hz(m), beat_sec * 0.65, vel=0.22 if style == "fever" else 0.16), st, pan=-0.28)

    buf = add_warm_reverb(buf, mix=0.24 if style == "title" else 0.18)
    save_wav(path, buf, target_peak=0.78 if style != "fever" else 0.86, hpf_hz=65.0)


def generate_all_music():
    # 1. BGM_Title_Atmosphere (84 BPM, D Minor 9, 8 bars ~22.8s seamless)
    build_lounge_track(
        os.path.join(MUSIC_DIR, "BGM_Title_Atmosphere.wav"), bpm=84, bars=8,
        chords=[[62, 65, 69, 72, 76], [55, 58, 62, 65, 69], [58, 62, 65, 69, 72], [57, 61, 64, 67, 73]],
        bass_roots=[38, 43, 46, 45], style="title"
    )
    # 2. BGM_Club_Main (106 BPM, F Minor 9, 8 bars ~18.1s seamless)
    build_lounge_track(
        os.path.join(MUSIC_DIR, "BGM_Club_Main.wav"), bpm=106, bars=8,
        chords=[[65, 68, 72, 75, 79], [61, 65, 68, 72, 75], [63, 67, 70, 74, 77], [60, 64, 67, 70, 74]],
        bass_roots=[41, 37, 39, 36], style="main"
    )
    # 3. BGM_Shift_FloorLoop (114 BPM, G Minor 7, 8 bars ~16.8s seamless)
    build_lounge_track(
        os.path.join(MUSIC_DIR, "BGM_Shift_FloorLoop.wav"), bpm=114, bars=8,
        chords=[[67, 70, 74, 77], [60, 63, 67, 70], [63, 67, 70, 74], [62, 66, 69, 72]],
        bass_roots=[43, 36, 39, 38], style="shift"
    )
    # 4. BGM_Fever_PartyTime (124 BPM, A Major 9, 8 bars ~15.5s seamless)
    build_lounge_track(
        os.path.join(MUSIC_DIR, "BGM_Fever_PartyTime.wav"), bpm=124, bars=8,
        chords=[[69, 73, 76, 80, 83], [66, 69, 73, 76, 80], [62, 66, 69, 73, 76], [64, 68, 71, 74, 78]],
        bass_roots=[45, 42, 38, 40], style="fever"
    )
    # 5. STING_Shift_Results (5.0s golden ascending victory resolution in D Major 9)
    n = int(5.0 * SR)
    buf = np.zeros((n, 2), dtype=np.float32)
    arp = [62, 66, 69, 73, 76, 78, 81, 86]
    for i, m in enumerate(arp):
        st = int((0.05 + i * 0.085) * SR)
        mix_into(buf, synth_rhodes_note(midi_to_hz(m), 2.8, vel=0.22), st, pan=-0.3 + i * 0.08)
    for m in (62, 66, 69, 73, 76, 81):
        mix_into(buf, synth_brass_note(midi_to_hz(m), 3.2, vel=0.18), int(0.65 * SR), pan=0.0)
    mix_into(buf, synth_bass_note(midi_to_hz(38), 3.4, vel=0.45), int(0.65 * SR), pan=0.0)
    buf = add_warm_reverb(buf, mix=0.28)
    # Smooth fade-out tail
    fade = np.linspace(1.0, 0.0, int(1.2 * SR), dtype=np.float32)[:, None]
    buf[-len(fade):] *= fade
    save_wav(os.path.join(MUSIC_DIR, "STING_Shift_Results.wav"), buf, target_peak=0.84)


def generate_all_sfx():
    # --- ENVIRONMENT ---
    # 1. AMB_Club_RoomTone_Loop (12s warm subtle murmur/air)
    n = int(12.0 * SR)
    raw = RNG.normal(0.0, 1.0, (n, 2)).astype(np.float32)
    murmur = simple_hpf(simple_lpf(raw, 900.0), 140.0) * 0.25
    t = np.arange(n, dtype=np.float32) / SR
    swell = (0.75 + 0.25 * np.sin(2.0 * math.pi * t / 6.0))[:, None]
    save_wav(os.path.join(SFX_DIR, "AMB_Club_RoomTone_Loop.wav"), murmur * swell, target_peak=0.22, hpf_hz=110.0)

    # 2. AMB_Distant_Glassware & SFX_Glass_Clink_Toast
    def make_glass_clink(path, freqs, dur=0.75, peak=0.55):
        n = int(dur * SR); t = np.arange(n, dtype=np.float32) / SR
        s = np.zeros(n, dtype=np.float32)
        for f, amp, dec in freqs:
            s += amp * np.sin(2.0 * math.pi * f * t) * np.exp(-t * dec)
        save_wav(path, s, target_peak=peak, hpf_hz=300.0)

    make_glass_clink(os.path.join(SFX_DIR, "AMB_Distant_Glassware.wav"), [(2650, 0.6, 12), (4120, 0.4, 18), (5890, 0.25, 24)], 0.85, 0.45)
    make_glass_clink(os.path.join(SFX_DIR, "SFX_Glass_Clink_Toast.wav"), [(2980, 0.7, 9), (4640, 0.5, 14), (6210, 0.3, 20)], 0.70, 0.72)

    # 3. SFX_Footstep_Carpet
    n = int(0.20 * SR); t = np.arange(n, dtype=np.float32) / SR
    step = simple_lpf(RNG.normal(0, 1, n).astype(np.float32), 480.0) * np.exp(-t * 28.0) + np.sin(2 * math.pi * 92 * t) * np.exp(-t * 34.0) * 0.4
    save_wav(os.path.join(SFX_DIR, "SFX_Footstep_Carpet.wav"), step, target_peak=0.45, hpf_hz=60.0)

    # 4. SFX_Door_GrandEntrance
    n = int(0.85 * SR); t = np.arange(n, dtype=np.float32) / SR
    swish = simple_lpf(RNG.normal(0, 1, n).astype(np.float32), 1400.0) * np.sin(math.pi * t / 0.85) * 0.35
    latch = np.zeros(n, dtype=np.float32)
    i0 = int(0.55 * SR); tl = np.arange(n - i0, dtype=np.float32) / SR
    latch[i0:] = np.sin(2 * math.pi * 240 * tl) * np.exp(-tl * 40.0) * 0.6
    save_wav(os.path.join(SFX_DIR, "SFX_Door_GrandEntrance.wav"), swish + latch, target_peak=0.60, hpf_hz=80.0)

    # --- GAMEPLAY ACTIONS & UI ---
    # 5. SFX_Guest_Arrive_Chime (Warm vibraphone D5 -> A5)
    n = int(0.85 * SR); buf = np.zeros((n, 2), dtype=np.float32)
    mix_into(buf, synth_rhodes_note(midi_to_hz(74), 0.75, 0.65), 0, pan=-0.15)
    mix_into(buf, synth_rhodes_note(midi_to_hz(81), 0.65, 0.70), int(0.14 * SR), pan=0.15)
    save_wav(os.path.join(SFX_DIR, "SFX_Guest_Arrive_Chime.wav"), add_warm_reverb(buf, 0.25), target_peak=0.75)

    # 6. SFX_Hostess_Assign_Confirm (Silky whoosh + golden chime)
    n = int(0.55 * SR); buf = np.zeros((n, 2), dtype=np.float32)
    mix_into(buf, synth_rhodes_note(midi_to_hz(76), 0.45, 0.60), 0, pan=-0.1)
    mix_into(buf, synth_rhodes_note(midi_to_hz(83), 0.45, 0.65), int(0.08 * SR), pan=0.1)
    save_wav(os.path.join(SFX_DIR, "SFX_Hostess_Assign_Confirm.wav"), add_warm_reverb(buf, 0.2), target_peak=0.75)

    # 7. SFX_Match_Positive_Sting (Ascending F#5 - A5 - D6)
    n = int(1.0 * SR); buf = np.zeros((n, 2), dtype=np.float32)
    for i, m in enumerate((78, 81, 86)):
        mix_into(buf, synth_rhodes_note(midi_to_hz(m), 0.75, 0.62), int(i * 0.09 * SR), pan=-0.2 + i * 0.2)
    save_wav(os.path.join(SFX_DIR, "SFX_Match_Positive_Sting.wav"), add_warm_reverb(buf, 0.25), target_peak=0.80)

    # 8. SFX_Match_Negative_Tone (Soft muted minor-2nd drop C4 -> B3)
    n = int(0.70 * SR); buf = np.zeros((n, 2), dtype=np.float32)
    mix_into(buf, synth_rhodes_note(midi_to_hz(60), 0.35, 0.55), 0, pan=0.0)
    mix_into(buf, synth_rhodes_note(midi_to_hz(59), 0.45, 0.60), int(0.16 * SR), pan=0.0)
    save_wav(os.path.join(SFX_DIR, "SFX_Match_Negative_Tone.wav"), buf, target_peak=0.72)

    # 9. SFX_Cash_Tick
    make_glass_clink(os.path.join(SFX_DIR, "SFX_Cash_Tick.wav"), [(3600, 0.7, 45), (5400, 0.4, 60)], 0.12, 0.62)

    # 10. SFX_Cash_Checkout_Register (Boutique brass desk bell + sparkle)
    n = int(0.90 * SR); buf = np.zeros((n, 2), dtype=np.float32)
    t = np.arange(n, dtype=np.float32) / SR
    bell = (0.7 * np.sin(2 * math.pi * 2240 * t) * np.exp(-t * 6.5) + 0.4 * np.sin(2 * math.pi * 4480 * t) * np.exp(-t * 11.0))
    mix_into(buf, bell.astype(np.float32), 0, pan=0.0)
    mix_into(buf, synth_rhodes_note(midi_to_hz(86), 0.6, 0.45), int(0.08 * SR), pan=0.15)
    save_wav(os.path.join(SFX_DIR, "SFX_Cash_Checkout_Register.wav"), add_warm_reverb(buf, 0.2), target_peak=0.82)

    # 11. SFX_Fever_Gauge_Tick
    make_glass_clink(os.path.join(SFX_DIR, "SFX_Fever_Gauge_Tick.wav"), [(1760, 0.6, 16), (3520, 0.4, 22)], 0.28, 0.65)

    # 12. SFX_Fever_Activate_Burst (Champagne pop + ascending golden brass/harp swell)
    n = int(1.60 * SR); buf = np.zeros((n, 2), dtype=np.float32)
    # Cork pop at t=0
    pop_n = int(0.12 * SR); tp = np.arange(pop_n, dtype=np.float32) / SR
    pop = (np.sin(2 * math.pi * (420 * np.exp(-tp * 24) + 120) * tp) * np.exp(-tp * 30.0) * 0.9).astype(np.float32)
    mix_into(buf, pop, 0, pan=0.0)
    for i, m in enumerate((69, 73, 76, 81, 85, 88)):
        mix_into(buf, synth_brass_note(midi_to_hz(m), 1.1, 0.35), int((0.08 + i * 0.06) * SR), pan=-0.3 + i * 0.12)
    save_wav(os.path.join(SFX_DIR, "SFX_Fever_Activate_Burst.wav"), add_warm_reverb(buf, 0.28), target_peak=0.88)

    # 13. SFX_Timer_Warning_Pulse
    make_glass_clink(os.path.join(SFX_DIR, "SFX_Timer_Warning_Pulse.wav"), [(880, 0.8, 18), (1320, 0.3, 24)], 0.35, 0.68)

    # 14. UI Click / Confirm / Panel Transition
    make_glass_clink(os.path.join(SFX_DIR, "SFX_UI_Click_Soft.wav"), [(1450, 0.7, 75), (2900, 0.3, 95)], 0.09, 0.55)
    n = int(0.32 * SR); buf = np.zeros((n, 2), dtype=np.float32)
    mix_into(buf, synth_rhodes_note(midi_to_hz(79), 0.28, 0.55), 0, pan=0.0)
    mix_into(buf, synth_rhodes_note(midi_to_hz(86), 0.24, 0.55), int(0.06 * SR), pan=0.0)
    save_wav(os.path.join(SFX_DIR, "SFX_UI_Confirm_Gold.wav"), buf, target_peak=0.72)

    n = int(0.25 * SR); t = np.arange(n, dtype=np.float32) / SR
    whoosh = simple_hpf(simple_lpf(RNG.normal(0, 1, n).astype(np.float32), 2400.0), 400.0) * np.sin(math.pi * t / 0.25)
    save_wav(os.path.join(SFX_DIR, "SFX_UI_Panel_Transition.wav"), whoosh, target_peak=0.45)

    # --- CHARACTER & TABLE FOLEY ---
    # 15. SFX_Glass_Pour_Whisky
    n = int(1.05 * SR); t = np.arange(n, dtype=np.float32) / SR
    pour = simple_hpf(simple_lpf(RNG.normal(0, 1, n).astype(np.float32), 3200.0), 650.0) * (0.5 + 0.5 * np.sin(t * 36.0)) * np.sin(math.pi * t / 1.05)
    save_wav(os.path.join(SFX_DIR, "SFX_Glass_Pour_Whisky.wav"), pour, target_peak=0.52)

    # 16. SFX_Fabric_Seat_Rustle & SFX_Booth_Leather_Creak
    n = int(0.38 * SR); t = np.arange(n, dtype=np.float32) / SR
    rustle = simple_hpf(simple_lpf(RNG.normal(0, 1, n).astype(np.float32), 1800.0), 300.0) * np.sin(math.pi * t / 0.38)
    save_wav(os.path.join(SFX_DIR, "SFX_Fabric_Seat_Rustle.wav"), rustle, target_peak=0.38)

    n = int(0.35 * SR); t = np.arange(n, dtype=np.float32) / SR
    creak = np.sin(2 * math.pi * (140 + 45 * np.sin(t * 28.0)) * t) * np.exp(-t * 9.0)
    save_wav(os.path.join(SFX_DIR, "SFX_Booth_Leather_Creak.wav"), creak, target_peak=0.35, hpf_hz=80.0)


if __name__ == "__main__":
    generate_all_music()
    generate_all_sfx()
    print("COMPLETE original copyright-free Music & SFX package generated!")
