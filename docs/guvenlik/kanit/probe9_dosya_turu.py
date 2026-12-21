# B-07: dosya türü izin listesi, içerik başlığı denetimi ve sunucunun belirlediği içerik türü.
import json, urllib.request, urllib.error, uuid, struct, zlib
B="http://localhost:5199"
def call(method, path, body=None, token=None, raw=None, headers=None):
    h=dict(headers or {}); data=raw
    if body is not None: data=json.dumps(body).encode(); h["Content-Type"]="application/json"
    if token: h["Authorization"]="Bearer "+token
    r=urllib.request.Request(B+path, data=data, headers=h, method=method)
    try:
        with urllib.request.urlopen(r) as x: return x.status, x.read(), dict(x.headers)
    except urllib.error.HTTPError as e: return e.code, e.read(), dict(e.headers)
def png():
    raw=b"".join(b"\x00"+bytes((220,30,30))*8 for _ in range(8))
    def ch(t,d): c=struct.pack(">I",len(d))+t+d; return c+struct.pack(">I",zlib.crc32(t+d)&0xffffffff)
    return b"\x89PNG\r\n\x1a\n"+ch(b"IHDR",struct.pack(">IIBBBBB",8,8,8,2,0,0,0))+ch(b"IDAT",zlib.compress(raw))+ch(b"IEND",b"")
s,b,_=call("POST","/api/auth/login",{"email":"admin@lab.test","password":"Passw0rd!xyz"}); ta=json.loads(b)["token"]
call("POST","/api/tasks",{"title":"t","statusId":1,"priority":"Orta","assigneeUserIds":[1]},token=ta)
s,b,_=call("POST","/api/tasks/1/notes",{"content":"n"},token=ta); nid=json.loads(b)["id"]
def up(fname,claimed,content):
    bd="----"+uuid.uuid4().hex
    body=(f'--{bd}\r\nContent-Disposition: form-data; name="files"; filename="{fname}"\r\nContent-Type: {claimed}\r\n\r\n').encode()+content+f'\r\n--{bd}--\r\n'.encode()
    return call("POST",f"/api/tasks/1/notes/{nid}/attachments",raw=body,token=ta,headers={"Content-Type":"multipart/form-data; boundary="+bd})
exe=b"MZ\x90\x00\x03\x00\x00\x00\x04\x00\x00\x00\xff\xff"
cases=[("sayfa.html","text/html",b"<script>alert(1)</script>"),("kotu.exe","application/x-msdownload",exe),("resim.svg","image/svg+xml",b"<svg onload=alert(1)/>"),
 ("sahte.png (içerik .exe)","image/png",exe),("gercek.png","application/x-whatever",png()),("rapor.pdf","text/html",b"%PDF-1.4 x"),("not.txt","image/png",b"merhaba"),("uzantisiz","text/plain",b"x"),("a."+"x"*300,"text/plain",b"x")]
for name,claimed,content in cases:
    fname=name.split(" ")[0]
    s,b,_=up(fname,claimed,content)
    try: d=json.loads(b)
    except: d=None
    if s==200: print(f"{name:26} istemci türü={claimed:26} -> {s} | sunucu türü={d[0]['contentType']}")
    else: print(f"{name:26} istemci türü={claimed:26} -> {s} | {d.get('message') if isinstance(d,dict) else (b[:60])}")
