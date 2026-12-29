"""Check NUnit reports and Unity demo outputs; no third-party dependencies."""
from pathlib import Path
import struct, sys, xml.etree.ElementTree as ET, zlib

REQUIRED = {'BatteryPS_KineticReduction_BeamPierce_RestartAndPerfectDrops',
            'BatteryPS_OneShotProtection_LeavesOneHp',
            'ACSStrain_ScorchLocksDecay_AndDirectorCapsTokens',
            'BlitzWeakness_AndRatingFormula'}

def check(value, message):
    if not value: raise ValueError(message)

def tests(folder, project=None):
    names = set()
    candidates = list(folder.rglob('*.xml'))
    if project is not None: candidates += list((project/'TestArtifacts').rglob('*.xml'))
    for path in candidates:
        root = ET.parse(path).getroot()
        if root.tag not in {'test-run', 'test-results', 'test-suite'}: continue
        check(root.get('result','Passed') in ('Passed','Success'), 'Test suite not passed')
        for case in root.iter('test-case'):
            name = case.get('fullname') or case.get('name','')
            check(case.get('result') in ('Passed','Success'), 'Test not passed: '+name)
            if 'StrikeZero.Tests.StrikeZeroEditModeTests.' in name:
                names.add(name.split('.')[-1])
    check(REQUIRED <= names, 'Missing EditMode evidence: '+str(sorted(REQUIRED - names)))
    print('Verified',len(names),'distinct STRIKE-ZERO tests')

def image(path):
    data = path.read_bytes()
    check(data.startswith(b'\x89PNG\r\n\x1a\n'), 'Not a PNG: '+path.name)
    pos, packed, ended = 8, bytearray(), False
    while pos < len(data):
        n, tag = struct.unpack_from('>I4s',data,pos)
        chunk = data[pos+8:pos+8+n]
        check(zlib.crc32(tag+chunk)==struct.unpack_from('>I',data,pos+8+n)[0], 'PNG CRC failure')
        if pos==8:
            check(tag==b'IHDR' and struct.unpack('>IIBBBBB',chunk)==(1280,720,8,2,0,0,0),'Expected 1280x720 RGB24')
        if tag==b'IDAT': packed.extend(chunk)
        pos += n+12
        if tag==b'IEND': ended=True;break
    check(ended and pos==len(data), 'Incomplete PNG')
    raw = zlib.decompress(packed)
    stride = 1280*3
    check(len(raw)==720*(stride+1),'Unexpected PNG raster length')
    prior = bytearray(stride)
    sample = bytearray()
    for row in range(720):
        start = row*(stride+1)
        mode, pixels = raw[start], bytearray(raw[start+1:start+1+stride])
        check(mode<=4,'Bad PNG row filter')
        if mode:
            for i in range(stride):
                a = pixels[i-3] if i>=3 else 0
                b = prior[i]; c = prior[i-3] if i>=3 else 0
                if mode==1: predictor=a
                elif mode==2: predictor=b
                elif mode==3: predictor=(a+b)//2
                else:
                    p=a+b-c; pa,pb,pc=abs(p-a),abs(p-b),abs(p-c)
                    predictor=a if pa<=pb and pa<=pc else (b if pb<=pc else c)
                pixels[i]=(pixels[i]+predictor)&255
        if row%8==0:
            for i in range(0,stride,24): sample.extend(pixels[i:i+3])
        prior=pixels
    check(len(set(zip(*[iter(sample)]*3)))>32, 'Capture is blank or nearly flat')
    return sample

def outputs(folder,target):
    shots=folder/'VerifyShots'
    a,b=[image(shots/f'unity_{label}.png') for label in ('01_hero_strike','02_boss_lineup')]
    check(sum(abs(x-y)>8 for x,y in zip(a,b))>len(a)//100,'Shots are too similar')
    base=folder/'Player'/target
    if target=='WebGL':
        check((base/'index.html').stat().st_size>0,'Empty WebGL page')
        for pattern in ('*.wasm*','*.data*','*.loader.js'):
            check(any(p.stat().st_size for p in (base/'Build').glob(pattern)), 'Incomplete WebGL: '+pattern)
    else:
        check(target=='StandaloneWindows64','Unsupported target')
        check((base/'StrikeZero.exe').stat().st_size and (base/'UnityPlayer.dll').stat().st_size and (base/'StrikeZero_Data').is_dir(), 'Incomplete Win64 player')
    print('Verified',target,'files and two non-flat RGB captures. Visual inspection still required.')

if __name__=='__main__':
    if sys.argv[1]=='tests':tests(Path(sys.argv[2]))
    elif sys.argv[1]=='outputs':outputs(Path(sys.argv[2]),sys.argv[3])
    else:raise SystemExit('Use tests DIR | outputs DIR TARGET')
