"""Original maritime foley for the Tide fleet. No sound files as inputs.

Screw and Surf are seamless loops. The other two are one-shot transients.
Run with python3 -B SourceArt/Tide/soundings.py --out Logs/Soundings.
"""
import argparse
from pathlib import Path
import wave
import numpy as np

RATE=48000
TAU=np.pi*2


class Noise:
    def __init__(self,length,seed):
        self.rng=np.random.default_rng(seed)
        self.t=np.arange(round(length*RATE))/RATE
        self.freq=np.fft.rfftfreq(len(self.t),1/RATE)
        self.cycle=TAU*self.t/length

    def band(self,f0,high,slope=2):
        f=self.freq
        white=self.rng.normal(0,1,len(f))+1j*self.rng.normal(0,1,len(f))
        gain=(1-np.exp(-(f/f0)**4))/np.sqrt(1+(f/high)**(2*slope))
        a=np.fft.irfft(white*gain)
        return a/np.std(a)

    def fizz(self,amount,low,high):
        a=self.t*0
        for _ in range(amount):
            offset=self.rng.integers(0,len(a))
            f=np.exp(self.rng.uniform(np.log(low),np.log(high)))
            # Individual bubbles and droplets damp rapidly as their size falls.
            t=self.t[:round(RATE*32/f)]
            pulse=np.sin(TAU*f*t*(1+.52*t))*np.exp(-t*f*.37)
            where=(offset+np.arange(len(t)))%len(a)
            a[where]+=pulse*self.rng.uniform(.075,.97)
        return a/np.std(a)

    def pulse(self,start,rise,fall):
        t=np.maximum(self.t-start,0)
        return (1-np.exp(-t/rise))*np.exp(-t/fall)


def engine():
    n=Noise(7.5,51323)
    q=n.cycle
    shaft=q*174+.94*np.sin(q*3)+.27*np.sin(q*7)+.06*np.sin(q*57)
    wake=.57+.23*np.sin(2*q+1.2)+.12*np.sin(7*q)+.08*np.sin(13*q)
    blades=np.sin(shaft*4+.17*np.sin(shaft))
    combustion=(np.sin(3*shaft)+.51*np.sin(6*shaft+.74)+.27*np.sin(9*shaft-.84))
    clatter=(.45+.55*np.maximum(0,combustion-.12))*n.band(210,1560,3)
    wash=.37*n.band(64,420)+.22*n.band(420,3250,3)+.035*n.fizz(400,900,4800)
    pressure=n.band(30,114,4)
    return .29*combustion+.26*blades+.19*clatter+.27*pressure+wash*wake*(1+blades*.33)


def shore():
    n=Noise(13,51013)
    q=n.cycle
    swell=.5+.5*np.sin(q*3+.39*np.sin(q*4)+1.46*np.sin(q))
    base=n.band(38,173,2)*(.37+.12*swell)
    def bank(phase):
        fold=.5+.5*np.sin(q*7+1.23*np.sin(3*q)+phase)
        volume=(.5+.22*swell+.37*fold+.09*np.sin(q*24+phase))**2
        foam=n.fizz(570,610,5200)
        return base+volume*(.45*n.band(84,370)+.29*n.band(250,1240)+
                            .16*n.band(1100,4600,4)+.039*foam)
    return np.stack([bank(-.61),bank(.65)],axis=-1)


def torpedo():
    n=Noise(1.43,51084)
    t=n.t
    slam=n.pulse(.005,.003,.075)*(np.sin(TAU*(42*t+2.18*(1-np.exp(-t*43))))+.47*n.band(69,259,3))
    hatch=n.pulse(.009,.0018,.019)*(.6*n.band(660,1970)+.32*n.band(1750,8430))
    air=n.pulse(.045,.027,.34)*(.57*n.band(181,568)+.23*n.band(1752,7650,3))
    trail=n.pulse(.13,.17,.223)*(.28*n.fizz(130,400,2300)+.42*n.band(85,356))
    return (slam+hatch+air+trail)*np.minimum(1,(t[-1]-t)/.09)


def capsize():
    n=Noise(2.77,51169)
    t=n.t
    deep=n.pulse(.06,.056,.62)*n.band(35,109,3)
    water=n.pulse(.12,.15,.51)*(.69*n.band(96,427)+.45*n.band(660,2200)+.28*n.fizz(265,380,1450))
    strain=0
    for when,f in [(.082,310),(.40,180),(.63,490),(.89,342),(.925,217)]:
        rel=np.maximum(t-when,0)
        crack=n.band(970,4220)*n.pulse(when,.001,.029)
        ring=np.sin(TAU*f*rel*(1-.096*rel))+.62*np.sin(TAU*f*rel*1.57)
        strain+=.36*crack+.31*ring*n.pulse(when,.012,.087)
    bubbles=n.pulse(1.04,.08,.43)*(.28*n.fizz(624,198,1590)+.21*n.band(192,447))
    return (deep+water+strain+bubbles)*np.minimum(1,(t[-1]-t)/.16)


def bake(out):
    out.mkdir(parents=True,exist_ok=True)
    for name,voice,volume in [('Surf',shore,.065),('Screw',engine,.056),('Tube',torpedo,.053),('Breakwater',capsize,.057)]:
        y=voice()
        y=np.tanh((y-y.mean(axis=0))*volume/y.std())
        assert np.isfinite(y).all() and np.abs(y).max()<.94
        if name in ('Surf','Screw'):
            assert np.max(np.abs(y[-1]-y[0]))<.06
        print(name,len(y)/RATE,'RMS',round(float(y.std()),4),'peak',round(float(np.abs(y).max()),4))
        with wave.open(str(out/(name+'.wav')),'wb') as f:
            f.setparams((1 if y.ndim==1 else 2,2,RATE,0,'NONE','not compressed'))
            f.writeframes(np.rint(y*32767).astype('<i2').tobytes())


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--out',type=Path,default=Path('Logs/Soundings'))
    bake(p.parse_args().out)
