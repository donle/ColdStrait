"""Validate and export a two-process loopback match from a Reach QA build."""
import csv
from pathlib import Path
import re
import sys


def check(ok, label):
    if not ok:
        raise ValueError(label)


def endpoint(path, player):
    log = Path(path).read_text(encoding='utf-8',errors='replace')
    check('Exception:' not in log and 'REVIEW ' not in log, 'Failed session in '+path)

    def event(label):
        lines = re.findall('^PEER '+label+' (.*)$',log,re.M)
        check(len(lines)==1, f'Expected one {label} event in {path}')
        return {key:value.replace(' ','').strip('()')
                for key,value in re.findall(r'(\w+)=(\([^)]+\)|[^ ]+)',lines[0])}

    hello,orders,contact,base,finish = map(event, ('connected','orders','contact','expansion','PASS'))
    check(all(int(item['side'])==player for item in (hello,orders,contact,base)), 'Player changed during match')
    check(hello['t']=='0' and hello['code']=='R41/98,63/-32,-93/2284','Wrong deployment')
    check(orders['hold']=='8' and orders['patrol']=='10' and orders['camp']==orders['mine']=='True',
          'Orders were not accepted')
    check(orders['local']==('-22.00,84.00','-109.00,-5.00')[player], 'Factory flag missing')
    check(int(orders['t'])<int(contact['t'])<int(finish['tick']) and int(finish['tick'])>=2400 and
          contact['menu']=='True/True' and base['t']==finish['tick'], 'Interrupted session or late orders')
    check(base['relay']==base['built']=='1' and int(base['crews'])>=1 and int(base['harvest'])>0, 'Outpost or supply check')
    check(finish['outcome']==('Victory','Defeat')[player] and ' Surrender ' in log and
          base['K']==finish['K'] and base['L']==finish['L'], 'End of match')
    return dict(side=player,opening=hello['code'],camera=hello['camera'],orders=orders['t'],hold=orders['hold'],
                patrol=orders['patrol'],flag=orders['local'],combat=contact['t'],mine=base['ore'],
                income=base['harvest'],workers=base['crews'],outpost=base['relay'],production=base['built'],
                kills=finish['K'],losses=finish['L'],tick=finish['tick'],signature=finish['signature'],
                outcome=finish['outcome'],reason='Surrender')


def main(host, guest):
    a,b = endpoint(host,0),endpoint(guest,1)
    check(all(a[key]==b[key] for key in ('opening','tick','signature')), 'State mismatch')
    check(a['kills']==b['losses'] and a['losses']==b['kills'] and int(a['kills'])+int(b['kills'])>0,
          'Losses do not agree')
    check(all(a[key]!=b[key] for key in ('camera','mine','flag')), 'Positions were duplicated')
    writer=csv.DictWriter(sys.stdout,fieldnames=list(a.keys()),lineterminator='\n')
    writer.writeheader()
    writer.writerows([a,b])


if __name__=='__main__':
    if len(sys.argv)!=3:
        raise SystemExit('Give a host log and a guest log for the same match.')
    main(*sys.argv[1:])
