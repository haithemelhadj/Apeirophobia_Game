"""Short decaying pipe resonances. Run with Python 3 alongside the Blender source."""
from pathlib import Path
from math import exp, sin, tau
from random import Random
import wave, struct
out = Path(__file__).resolve().parents[2] / 'Assets' / 'Art' / 'RollCall' / 'Ward'
rng = Random(23)
rate = 44100
with wave.open(str(out / 'BrassReturn.wav'), 'wb') as f:
    f.setparams((1,2,rate,0,'NONE','not compressed'))
    samples = bytearray()
    modes = [(148,.38,6.2), (289,.26,5.1), (454,.17,9), (837,.11,12), (1441,.083,13), (2120,.053,24)]
    last = 0
    for i in range(rate):
        t = i/rate
        last = .74*last + .26*rng.uniform(-1,1)
        sample = sum(a*sin(tau*h*t)*exp(-d*t) for h,a,d in modes)
        sample += last*(.75*exp(-t*87)+.06*exp(-t*9))
        level = min(1,t*950)*min(1,(1-t)*12)
        samples.extend(struct.pack('<h',int(23200*sample*level)))
    f.writeframes(samples)
