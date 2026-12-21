# B-05: ek indirmede token adres satırında (?access_token=) kabul ediliyor mu? Başlıkla indirme çalışmaya devam etmeli.
import json, urllib.request, urllib.error, uuid
B="http://localhost:5199"
def call(method, path, body=None, token=None, raw=None, headers=None):
    h=dict(headers or {}); data=raw
    if body is not None: data=json.dumps(body).encode(); h["Content-Type"]="application/json"
    if token: h["Authorization"]="Bearer "+token
    r=urllib.request.Request(B+path, data=data, headers=h, method=method)
    try:
        with urllib.request.urlopen(r) as x: return x.status, x.read()
    except urllib.error.HTTPError as e: return e.code, e.read()
s,b=call("POST","/api/auth/login",{"email":"admin@lab.test","password":"Passw0rd!xyz"}); ta=json.loads(b)["token"]
call("POST","/api/tasks",{"title":"t","statusId":1,"priority":"Orta","assigneeUserIds":[1]},token=ta)
s,b=call("POST","/api/tasks/1/notes",{"content":"n"},token=ta); nid=json.loads(b)["id"]
bd="----"+uuid.uuid4().hex
body=(f'--{bd}\r\nContent-Disposition: form-data; name="files"; filename="s.txt"\r\nContent-Type: text/plain\r\n\r\nGIZLI\r\n--{bd}--\r\n').encode()
s,b=call("POST",f"/api/tasks/1/notes/{nid}/attachments",raw=body,token=ta,headers={"Content-Type":"multipart/form-data; boundary="+bd}); att=json.loads(b)[0]["id"]
p=f"/api/tasks/1/notes/{nid}/attachments/{att}/download"
print("B-05 başlıkla indirme (Authorization)       ->",call("GET",p,token=ta)[0])
print("B-05 adreste token (?access_token=), başlıksız ->",call("GET",p+"?access_token="+ta)[0],"(200 = adreste token kabul ediliyor)")
print("B-05 tokensiz                                ->",call("GET",p)[0])
