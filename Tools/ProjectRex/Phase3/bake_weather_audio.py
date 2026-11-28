"""Synthesize original loopable rain and a distant thunder bed."""
from array import array
import math
from pathlib import Path
from random import Random
import wave


RATE=16000
OUT=Path(__file__).resolve().parents[3]/'Assets/ProjectRex/Art/Phase3'


def save(name, samples):
    with wave.open(str(OUT/name),'wb') as file:
        file.setparams((1,2,RATE,len(samples),'NONE','not compressed'))
        file.writeframes(array('h',(round(32767*max(-.99,min(.99,s))) for s in samples)).tobytes())


def rain():
    rng=Random(785)
    samples=[]
    broad=0
    slow=0
    for i in range(8*RATE):
        noise=rng.uniform(-1,1)
        broad+=.39*(noise-broad)
        slow+=.032*(noise-slow)
        droplets=(noise-broad)*.055 if rng.random()<.09 else 0
        samples.append(broad*.30+slow*.21+droplets)
    blend=RATE//10
    for i in range(blend):
        factor=i/blend
        samples[-blend+i]=samples[-blend+i]*(1-factor)+samples[i]*factor
    return samples[blend:]


def thunder():
    rng=Random(552)
    samples=[]
    bass=0
    mid=0
    for i in range(6*RATE):
        t=i/RATE
        noise=rng.uniform(-1,1)
        bass+=.008*(noise-bass)
        mid+=.024*(noise-mid)
        envelope=(1-math.exp(-11*t))*math.exp(-t*.62)*(1+.17*math.sin(8*t+.23))
        fade=min(1,(6-t)*1.13)
        samples.append((bass*1.9+mid*.55+math.sin(2*math.pi*(37*t-.80*t*t))*.051)*envelope*fade)
    return samples


if __name__=='__main__':
    save('MonsoonRain.wav',rain())
    save('DistantThunder.wav',thunder())
