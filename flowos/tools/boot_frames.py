import math, pathlib, struct, sys, zlib
out=pathlib.Path(sys.argv[1])
out.mkdir(parents=True,exist_ok=True)
def png(path,w,h,pixels):
    def chunk(k,d):
        return struct.pack(">I",len(d))+k+d+struct.pack(">I",zlib.crc32(k+d)&0xffffffff)
    data=b"".join(b"\0"+pixels[y*w*4:(y+1)*w*4] for y in range(h))
    path.write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",w,h,8,6,0,0,0))+chunk(b"IDAT",zlib.compress(data))+chunk(b"IEND",b""))
for n in range(36):
    w=h=280
    img=bytearray(w*h*4)
    t=2*math.pi*n/36
    for k in range(6):
        for i in range(1,32):
            u=i/32
            for j in range(19):
                v=(j-9)/9
                angle=k*math.pi/3+t+v*.78*math.sin(math.pi*u*.9)
                radius=122*u*(1-.22*v*v)*(.84+.15*math.sin(t))
                x=int(140+radius*math.cos(angle))
                y=int(140+radius*math.sin(angle)*(.72+.18*math.cos(t)))
                if 1<=x<279 and 1<=y<279:
                    bright=int(125+120*abs(math.sin(u*6+v+t)))
                    for dx,dy in ((0,0),(1,0),(0,1)):
                        p=((y+dy)*w+x+dx)*4
                        img[p:p+4]=bytes((int(bright*.66),bright,min(255,bright+18),220))
    png(out/f"frame-{n}.png",w,h,img)
png(out/"bar.png",200,3,bytes((137,225,220,255))*600)
