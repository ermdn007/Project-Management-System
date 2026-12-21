# B-06: güvenlik başlıkları. Farklı yanıt türlerinde (200, 401, 404, dosya indirme) hangi başlıklar var?
import json, urllib.request, urllib.error, uuid
B="http://localhost:5199"
WANT=["x-content-type-options","x-frame-options","referrer-policy","content-security-policy","cache-control","permissions-policy","strict-transport-security","server"]
def call(method, path, body=None, token=None, raw=None, headers=None):
    h=dict(headers or {}); data=raw
    if body is not None: data=json.dumps(body).encode(); h["Content-Type"]="application/json"
    if token: h["Authorization"]="Bearer "+token
    r=urllib.request.Request(B+path, data=data, headers=h, method=method)
    try:
        with urllib.request.urlopen(r) as x: return x.status, x.read(), dict(x.headers)
    except urllib.error.HTTPError as e: return e.code, e.read(), dict(e.headers)
def show(label,s,h):
    hh={k.lower():v for k,v in h.items()}
    print(f"{label} -> {s}")
    for k in WANT: print(f"    {k}: {hh.get(k,'(yok)')}")
s,b,_=call("POST","/api/auth/login",{"email":"admin@lab.test","password":"Passw0rd!xyz"}); ta=json.loads(b)["token"]
s,b,h=call("GET","/api/users/me",token=ta); show("200 JSON (/api/users/me)",s,h)
s,b,h=call("GET","/api/users/me"); show("401 (tokensiz)",s,h)
s,b,h=call("GET","/api/olmayan-yol",token=ta); show("404",s,h)
call("POST","/api/tasks",{"title":"t","statusId":1,"priority":"Orta","assigneeUserIds":[1]},token=ta)
s,b,_=call("POST","/api/tasks/1/notes",{"content":"n"},token=ta); nid=json.loads(b)["id"]
bd="----lab"+uuid.uuid4().hex
body=(f'--{bd}\r\nContent-Disposition: form-data; name="files"; filename="a.html"\r\nContent-Type: text/html\r\n\r\n<script>alert(1)</script>\r\n--{bd}--\r\n').encode()
s,b,_=call("POST",f"/api/tasks/1/notes/{nid}/attachments",raw=body,token=ta,headers={"Content-Type":"multipart/form-data; boundary="+bd}); att=json.loads(b)[0]["id"]
s,b,h=call("GET",f"/api/tasks/1/notes/{nid}/attachments/{att}/download",token=ta); show("200 dosya indirme (a.html, text/html)",s,h)
# Hata işleyicisinden geçen yanıtlar (UseExceptionHandler başlıkları siler; ara katman yeniden ekler)
s,b,_=call("POST","/api/users",{"email":"w@lab.test","password":"OldPassword123","firstName":"W","lastName":"W","phone":"1","role":"CalismaYetkisi"},token=ta)
s,b,_=call("POST","/api/auth/login",{"email":"w@lab.test","password":"OldPassword123"}); tw=json.loads(b)["token"]
s,b,h=call("POST","/api/tasks",{"title":"t","statusId":1,"priority":"Orta","assigneeUserIds":[1]},token=tw); show("403 (ForbiddenException -> hata işleyicisi)",s,h)
s,b,h=call("POST","/api/users",{"email":"x","password":"1","firstName":"","lastName":"","phone":""},token=ta); show("400 (ValidationException -> hata işleyicisi)",s,h)
