"""Generate original looping environmental beds; no external recordings."""
from array import array
from math import pi,sin,exp
from pathlib import Path
import random
import wave

root=Path("Assets/HelixCity/Art/Production/Ambience")
root.mkdir(parents=True,exist_ok=True)
rate=16000
seconds=8
for district in range(6):
    randomizer=random.Random(803+district)
    partials=[(randomizer.randint(4,480)/seconds,randomizer.random()*2*pi,
               randomizer.uniform(.03,.13)) for _ in range(22)]
    frames=array('h')
    for sample in range(seconds*rate):
        t=sample/rate
        cycle=t/seconds*2*pi
        broad=sum(sin(2*pi*f*t+p)*a for f,p,a in partials)
        if district in (2,4):
            motif=.26*sin(2*pi*(45+district)*t)+.08*sin(2*pi*93*t+sin(cycle))
        elif district==5:
            motif=.19*broad*sin(cycle*3+.3)
        elif district==3:
            motif=.16*sin(2*pi*32*t+sin(cycle))
        elif district==1:
            motif=.064*sin(2*pi*540*t)*exp(-22*(sin(cycle*2+.7))**2)
        else:
            motif=.25*sin(2*pi*29*t+sin(cycle*2))
        wave_value=(broad*.43+motif)*(.67+.24*sin(cycle*2+district))*12500
        frames.append(max(-24000,min(24000,int(wave_value))))
    with wave.open(str(root/f"District {district}.wav"),'wb') as file:
        file.setparams((1,2,rate,len(frames),'NONE','not compressed'))
        file.writeframes(frames.tobytes())
