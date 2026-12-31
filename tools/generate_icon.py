import struct, zlib, math, os
def bez(p0,p1,p2,p3,n=24):
    return [tuple((1-t)**3*p0[i]+3*(1-t)**2*t*p1[i]+3*(1-t)*t*t*p2[i]+t**3*p3[i] for i in (0,1)) for t in (j/n for j in range(n+1))]
def shield(scale=1.0):
    pts=[(0.50,0.05),(0.83,0.15),(0.83,0.42)]
    pts+=bez((0.83,0.42),(0.83,0.70),(0.68,0.86),(0.50,0.96))
    pts+=bez((0.50,0.96),(0.32,0.86),(0.17,0.70),(0.17,0.42))
    pts+=[(0.17,0.15)]
    return [(0.5+(x-0.5)*scale,0.5+(y-0.5)*scale) for x,y in pts]
def fill_poly(px,n,poly,color_fn):
    for y in range(n):
        yy=(y+0.5)/n; xs=[]
        for (x1,y1),(x2,y2) in zip(poly,poly[1:]+poly[:1]):
            if (y1<=yy<y2) or (y2<=yy<y1): xs.append(x1+(yy-y1)*(x2-x1)/(y2-y1))
        xs.sort()
        for a,b in zip(xs[::2],xs[1::2]):
            c=color_fn(yy)
            for x in range(max(0,int(a*n)),min(n,int(b*n)+1)):
                if a<=(x+0.5)/n<=b: px[y*n+x]=c
def seg_dist(px_,py_,a,b):
    vx,vy=b[0]-a[0],b[1]-a[1]; t=max(0,min(1,((px_-a[0])*vx+(py_-a[1])*vy)/(vx*vx+vy*vy)))
    return math.hypot(px_-(a[0]+t*vx),py_-(a[1]+t*vy))
def render(size):
    ss=4 if size<=256 else 2; n=size*ss; px=[(0,0,0,0)]*(n*n)
    fill_poly(px,n,shield(1.0),lambda y:(13,71,161,255))
    def grad(y):
        t=max(0,min(1,(y-0.08)/0.85)); return (int(30-17*t),int(136-65*t),int(229-68*t),255)
    fill_poly(px,n,shield(0.90),grad)
    a,b,c=(0.345,0.525),(0.465,0.645),(0.675,0.365)
    for y in range(int(0.30*n),int(0.72*n)):
        for x in range(int(0.28*n),int(0.74*n)):
            if min(seg_dist((x+0.5)/n,(y+0.5)/n,a,b),seg_dist((x+0.5)/n,(y+0.5)/n,b,c))<=0.045: px[y*n+x]=(255,255,255,255)
    out=[]
    for y in range(size):
        for x in range(size):
            s=[0,0,0,0]
            for dy in range(ss):
                for dx in range(ss):
                    p=px[(y*ss+dy)*n+x*ss+dx]
                    for i in range(4): s[i]+=p[i]
            out.append(tuple(v//(ss*ss) for v in s))
    return out
def png(size,px):
    raw=b"".join(b"\0"+b"".join(struct.pack("4B",*p) for p in px[y*size:(y+1)*size]) for y in range(size))
    def chunk(t,d): return struct.pack(">I",len(d))+t+d+struct.pack(">I",zlib.crc32(t+d)&0xffffffff)
    return b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",size,size,8,6,0,0,0))+chunk(b"IDAT",zlib.compress(raw,9))+chunk(b"IEND",b"")
def ico(sizes):
    imgs=[png(s,render(s)) for s in sizes]; head=struct.pack("<HHH",0,1,len(sizes)); off=len(head)+16*len(sizes); entries=b""
    for s,im in zip(sizes,imgs):
        entries+=struct.pack("<BBBBHHII",s%256,s%256,0,0,1,32,len(im),off); off+=len(im)
    return head+entries+b"".join(imgs)
logo=png(512,render(512)); icon=ico([16,24,32,48,64,128,256])
for path,data in [("assets/ipguard-logo.png",logo),("docs/ipguard-logo.png",logo),("src/IpGuard.Client/ipguard.png",logo),("assets/ipguard.ico",icon),("src/IpGuard.Client/ipguard.ico",icon)]:
    os.makedirs(os.path.dirname(path),exist_ok=True); open(path,"wb").write(data); print(path,len(data))
