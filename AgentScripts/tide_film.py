"""Mix the foley event log produced by the isolated TideFilm harness.
No microphone, desktop output, dialogue or music is included.
"""
from pathlib import Path
from collections import defaultdict
import argparse
import csv
import wave

import numpy as np

RATE=48000
SAMPLES=RATE//60
AMBIENT=('Surf','Screw','Tracks')
SPOTS=('Tube','Breakwater','Cannon','Burst','Hulk','Impact','Latch','Confirm')
ROOT=Path(__file__).resolve().parents[1]


def read(name):
    if name not in AMBIENT+SPOTS:
        raise ValueError('Unknown sound '+name)
    with wave.open(str(ROOT/'Assets/Resources/Audio'/(name+'.wav')),'rb') as f:
        assert f.getsampwidth()==2 and f.getnchannels() in (1,2)
        n=f.getnframes()
        a=np.frombuffer(f.readframes(n),'<i2').astype(np.float64).reshape((n,-1))/32768
        return a,f.getframerate()


def place(mix,start,source,rate,level,pan,pitch):
    length=min(len(mix)-start,int(len(source)*RATE/rate/pitch))
    f=np.arange(length)*pitch*rate/RATE
    timeline=np.arange(len(source))
    edge=np.clip(np.minimum(np.arange(length),length-np.arange(length))/144,0,1)
    for k,factor in enumerate((-1,1)):
        v=np.interp(f,timeline,source[:,k%source.shape[1]])
        mix[start:start+length,k]+=v*edge*level*np.sqrt(1+.89*factor*pan)


def main(folder):
    cues=defaultdict(list)
    with (folder/'cues.csv').open() as f:
        for row in csv.DictReader(f):
            cues[row['clip']].append((int(row['frame']),float(row['volume']),float(row['pan']),float(row['pitch'])))
    blocks=len(cues['Surf'])
    frames=sorted((folder/'Frames').glob('tide-*.jpg'))
    assert blocks==2911 and len(cues['Cut'])==9 and len(frames)==blocks
    assert all(p.name==f'tide-{i:05d}.jpg' for i,p in enumerate(frames))
    mix=np.zeros((blocks*SAMPLES,2))
    n=np.arange(len(mix))
    cuts=[i*SAMPLES for i,*_ in cues['Cut']]+[len(mix)]
    for name in AMBIENT:
        samples,rate=read(name)
        events=np.array(cues.pop(name))
        assert len(events)==blocks and np.array_equal(events[:,0],np.arange(blocks))
        levels,pan,pitch=[np.interp(n/SAMPLES,events[:,0],values) for values in events.T[1:]]
        position=np.cumsum(pitch)*rate/RATE%len(samples)
        pos=np.arange(len(samples))
        for k,factor in enumerate((-1,1)):
            mix[:,k]+=np.interp(position,pos,samples[:,k%samples.shape[1]])*levels*np.sqrt(1+factor*pan*.89)
    # Don't carry the sounds of one engagement across a jump to another location.
    del cues['Cut']
    for name,signals in cues.items():
        samples,rate=read(name)
        for frame,level,pan,pitch in signals:
            start=frame*SAMPLES
            end=next(i for i in cuts if i>start)
            gain=level if name in ('Confirm','Latch') else level*.43
            place(mix[:end],start,samples,rate,gain,pan,pitch)
        print(name,len(signals))
    for i in cuts[1:-1]:
        blend=576
        mix[i-blend:i]*=np.linspace(1,.45,blend)[:,None]
        mix[i:i+blend]*=np.linspace(.45,1,blend)[:,None]
    mix*=np.clip(np.minimum(n/(RATE*.15),(len(n)-n)/(RATE*.46)),0,1)[:,None]
    mix=.90*np.tanh(mix*3.3)
    print('Stereo',RATE,len(mix),len(mix)/RATE,'RMS',mix.std(),'peak',np.abs(mix).max())
    assert np.isfinite(mix).all() and .007<mix.std()<.195 and np.max(np.abs(mix))<.95
    with wave.open(str(folder/'Effects.wav'),'wb') as f:
        f.setparams((2,2,RATE,0,'NONE','not compressed'))
        f.writeframes(np.rint(mix*32767).astype('<i2').tobytes())


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('folder',type=Path)
    main(p.parse_args().folder)
