# Синтез звуков волка: вой, рык, укус, визг. Только стандартная библиотека Python.
import math, random, struct, wave, sys, os
SR = 44100
random.seed(7)
OUT = sys.argv[1]

def lowpass(x, cutoff):
    a = math.exp(-2*math.pi*cutoff/SR); y=0.0; out=[]
    for v in x: y = (1-a)*v + a*y; out.append(y)
    return out

def highpass(x, cutoff):
    lp = lowpass(x, cutoff); return [a-b for a,b in zip(x,lp)]

def bandpass(x, lo, hi): return lowpass(highpass(x, lo), hi)

def reverb(x, wet=0.25, tail=1.2):
    n = len(x) + int(tail*SR); out = list(x) + [0.0]*(n-len(x))
    wetbuf = [0.0]*n
    for d, g in ((1557, .80), (1617, .79), (1491, .81), (1422, .80)):
        buf = [0.0]*n
        for i in range(n):
            buf[i] = out[i] + (g*buf[i-d] if i>=d else 0.0)
        for i in range(n): wetbuf[i] += buf[i]*0.25
    wetbuf = lowpass(wetbuf, 3000)
    return [o*(1-wet) + w*wet for o,w in zip(out, wetbuf)]

def tone(f0_at, amp_at, dur, harm, vib_rate=5.0, vib_depth=0.012, jitter=0.0):
    n = int(dur*SR); ph = 0.0; out=[]; jit = 0.0
    for i in range(n):
        t = i/SR
        jit = 0.995*jit + jitter*random.uniform(-1,1)
        f = f0_at(t) * (1 + vib_depth*math.sin(2*math.pi*vib_rate*t) + jit)
        ph += 2*math.pi*f/SR
        s = sum(a*math.sin(k*ph) for k,a in enumerate(harm, start=1))
        out.append(s*amp_at(t))
    return out

def noise(dur): return [random.uniform(-1,1) for _ in range(int(dur*SR))]

def env(t, dur, att, rel):
    if t < att: return t/att
    if t > dur-rel: return max(0.0, (dur-t)/rel)
    return 1.0

def mix(*parts):
    n = max(len(p) for p in parts); out=[0.0]*n
    for p in parts:
        for i,v in enumerate(p): out[i]+=v
    return out

def save(name, x, peak=0.89):
    m = max(abs(v) for v in x) or 1
    fade = int(0.01*SR)
    x = [v/m*peak for v in x]
    for i in range(fade): x[-1-i] *= i/fade
    with wave.open(os.path.join(OUT, name), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(b''.join(struct.pack('<h', int(max(-1,min(1,v))*32767)) for v in x))

# ВОЙ: нота поднимается, долго тянется, медленно опускается; дыхание; эхо степи.
D = 3.6
def howl_f(t):
    if t < 0.5: return 300 + (520-300)*(t/0.5)**0.6
    if t < 2.4: return 520 + 15*math.sin(t*1.3)
    return 520 - 170*((t-2.4)/(D-2.4))**1.5
howl = tone(howl_f, lambda t: env(t, D, 0.35, 1.0), D, [1, .45, .22, .10, .05, .03], vib_rate=4.5, vib_depth=0.010, jitter=0.0004)
breath = [v*0.06*env(i/SR, D, 0.3, 1.0) for i,v in enumerate(bandpass(noise(D), 800, 3000))]
howl = lowpass(mix(howl, breath), 3500)
save('SFX_Wolf_Howl.wav', reverb(howl, wet=0.35, tail=1.5))

# РЫК: низкая дрожащая «пила» 80 Гц, рваная по громкости (30 Гц), шум горла.
D = 1.5
def growl_core(dur, f0, swell=True):
    n = int(dur*SR); ph=0.0; out=[]; jit=0.0; rough=0.0
    for i in range(n):
        t = i/SR
        jit = 0.99*jit + 0.004*random.uniform(-1,1)
        f = f0*(1+jit)
        ph = (ph + f/SR) % 1.0
        saw = 2*ph-1
        rough = 0.9*rough + 0.1*random.uniform(0,1)
        am = 0.55 + 0.45*math.sin(2*math.pi*(28+6*rough)*t)
        a = env(t, dur, 0.25 if swell else 0.03, 0.25)
        out.append(saw*am*a)
    return out
g = growl_core(D, 82)
gn = [v*0.5*env(i/SR, D, 0.25, 0.25) for i,v in enumerate(bandpass(noise(D), 150, 1200))]
growl = lowpass(mix(lowpass(g, 900), gn), 1100)
save('SFX_Wolf_Growl.wav', reverb(growl, wet=0.12, tail=0.4))

# УКУС: короткий рык-оскал + два щелчка зубов.
D = 0.5
snarl = lowpass(growl_core(0.3, 130, swell=False), 1500)
snarl += [0.0]*(int(D*SR)-len(snarl))
def clack(at):
    n = int(D*SR); out=[0.0]*n; s=int(at*SR)
    burst = bandpass(noise(0.04), 2000, 7000)
    for i,v in enumerate(burst):
        if s+i<n: out[s+i] = v*math.exp(-i/(0.006*SR))*1.6
    return out
bite = mix([v*0.8 for v in snarl], clack(0.18), clack(0.26))
save('SFX_Wolf_Bite.wav', reverb(bite, wet=0.1, tail=0.25))

# ВИЗГ: два коротких «ай» сверху вниз и затихающее поскуливание.
def yip(dur, f_hi, f_lo):
    return tone(lambda t: f_hi + (f_lo-f_hi)*(t/dur), lambda t: env(t, dur, 0.01, dur*0.5),
                dur, [1, .6, .35, .2, .1], vib_rate=9, vib_depth=0.02, jitter=0.002)
y1 = yip(0.16, 1050, 700); y2 = yip(0.15, 980, 650)
wh = tone(lambda t: 780 - 220*(t/0.35), lambda t: env(t, 0.35, 0.03, 0.3), 0.35, [1, .4, .15], vib_rate=11, vib_depth=0.03, jitter=0.002)
gap = [0.0]*int(0.05*SR)
yelp = lowpass(y1 + gap + y2 + gap + [v*0.6 for v in wh], 4500)
save('SFX_Wolf_Yelp.wav', reverb(yelp, wet=0.15, tail=0.3))
print('ok')
