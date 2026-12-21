# Girdi ve hata yolları: XSS yükünün saklanması, hata yanıtlarında bilgi sızması, dosya adı / tür hileleri.
import json, urllib.request, urllib.error, uuid, re
B="http://localhost:5199"
def call(method, path, body=None, token=None, raw=None, headers=None):
    h=dict(headers or {}); data=raw
    if body is not None: data=json.dumps(body).encode(); h["Content-Type"]="application/json"
    if token: h["Authorization"]="Bearer "+token
    r=urllib.request.Request(B+path, data=data, headers=h, method=method)
    try:
        with urllib.request.urlopen(r) as x: return x.status, x.read(), dict(x.headers)
    except urllib.error.HTTPError as e: return e.code, e.read(), dict(e.headers)
def J(b):
    try: return json.loads(b)
    except: return None
s,b,_=call("POST","/api/auth/login",{"email":"admin@lab.test","password":"Passw0rd!xyz"}); ta=J(b)["token"]
XSS="<img src=x onerror=document.title='PWNED'>"
print("== XSS yükü saklanıyor mu, nasıl dönüyor? ==")
s,b,h=call("POST","/api/tasks",{"title":XSS,"statusId":1,"priority":"Orta","assigneeUserIds":[1],"description":"<script>alert(1)</script>"},token=ta)
tid=J(b)["id"]; print("görev başlığı kaydı:",s)
s,b,h=call("GET",f"/api/tasks/{tid}",token=ta)
print("GET görev: Content-Type =",h.get("Content-Type"),"| nosniff =",h.get("X-Content-Type-Options"),"| başlık ham dönüyor =",J(b)["title"]==XSS)
print("== Hata yanıtlarında bilgi sızması ==")
cases=[
 ("bozuk JSON gövdesi","POST","/api/tasks",None,b"{not json",{"Content-Type":"application/json"}),
 ("geçersiz enum","POST","/api/tasks",{"title":"t","statusId":1,"priority":"YOK","assigneeUserIds":[1]},None,None),
 ("var olmayan statusId","POST","/api/tasks",{"title":"t","statusId":99999,"priority":"Orta","assigneeUserIds":[1]},None,None),
 ("profil: telefon listesi null","PUT","/api/users/me",{"firstName":"a","lastName":"b","phoneNumbers":None,"contactEmails":None},None,None),
 ("dev. id (int taşması)","GET","/api/tasks/99999999999",None,None,None),
 ("yanlış tür (string id)","GET","/api/tasks/abc",None,None,None),
]
for label,m,p,body,raw,hd in cases:
    s,b,h=call(m,p,body,token=ta,raw=raw,headers=hd)
    txt=b.decode("utf-8","replace")
    leak=[k for k in ("   at ","Exception","StackTrace","Backend.Modules","C:\\","System.","Microsoft.") if k in txt]
    print(f"{label:34} -> {s} | gövde {len(b)} bayt | sızıntı işaretleri: {leak or 'yok'}")
print("== Dosya adı / tür hileleri ==")
s,b,_=call("POST","/api/tasks/%d/notes"%tid,{"content":"n"},token=ta); nid=J(b)["id"]
def up(fname,ctype,content=b"x"):
    bd="----"+uuid.uuid4().hex
    body=(f'--{bd}\r\nContent-Disposition: form-data; name="files"; filename="{fname}"\r\nContent-Type: {ctype}\r\n\r\n').encode()+content+f'\r\n--{bd}--\r\n'.encode()
    return call("POST",f"/api/tasks/{tid}/notes/{nid}/attachments",raw=body,token=ta,headers={"Content-Type":"multipart/form-data; boundary="+bd})
for label,fname,ctype in [("yol geçişi","..\\\\..\\\\..\\\\evil.html","text/html"),("ters bölü ve nokta","../../etc/passwd.txt","text/plain"),("çift uzantı","a.php.png","image/png"),("çok uzun uzantı","a."+"x"*300,"text/plain"),("tür taklidi (.exe, image/png)","calistir.exe","image/png")]:
    s,b,h=up(fname,ctype); d=J(b)
    att=d[0] if isinstance(d,list) and d else None
    line=f"{label:30} -> yükleme {s}"
    if s>=500:
        txt=b.decode("utf-8","replace"); leak=[k for k in ("   at ","Exception","StackTrace","Backend.","C:\\","System.","Microsoft.") if k in txt]
        line+=f" | gövde {len(b)} bayt | sızıntı işaretleri: {leak or 'yok'}"
    if att:
        s2,b2,h2=call("GET",f"/api/tasks/{tid}/notes/{nid}/attachments/{att['id']}/download",token=ta)
        line+=f" | kayıtlı ad={att['fileName']!r} | indirme {s2} | Content-Type={h2.get('Content-Type')} | Disposition={h2.get('Content-Disposition')}"
    print(line)
print("== SQL enjeksiyonu (etiket / arama alanları) ==")
for p in ("/api/tags?search=%27%20OR%201%3D1--","/api/tasks?search=%27%3B%20DROP%20TABLE%20Users%3B--"):
    s,b,_=call("GET",p,token=ta); print(p,"->",s)
s,b,_=call("GET","/api/users",token=ta); print("kullanıcı tablosu hâlâ duruyor:", s==200 and len(J(b))>=1)
