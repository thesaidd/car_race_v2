import struct,json,gzip,numpy as np
T={'Uint32Array':'<u4','Uint16Array':'<u2','Uint8Array':'u1','Int8Array':'i1','Int16Array':'<i2','Int32Array':'<i4','Float32Array':'<f4'}
def load(p):
    b=gzip.open(p,'rb').read(); assert b[:4]==b'MHP1'; n=struct.unpack('<I',b[4:8])[0]; j=json.loads(b[8:8+n]); st=8+n
    return j['meta'],{a['name']:np.frombuffer(b,T[a['type']],a['length'],st+a['offset']) for a in j['arrays']},j['arrays']
