# B-04: token iptali. Olay (parola değişimi / anonimleştirme / rol düşürme) sonrası ESKİ token'la istek.
import json, urllib.request, urllib.error
B="http://localhost:5199"
def call(method, path, body=None, token=None):
    h={}; data=None
    if body is not None: data=json.dumps(body).encode(); h["Content-Type"]="application/json"
    if token: h["Authorization"]="Bearer "+token
    r=urllib.request.Request(B+path, data=data, headers=h, method=method)
    try:
        with urllib.request.urlopen(r) as x: return x.status, x.read()
    except urllib.error.HTTPError as e: return e.code, e.read()
def J(b):
    try: return json.loads(b)
    except: return b[:100]
out={}
s,b=call("POST","/api/auth/login",{"email":"admin@lab.test","password":"Passw0rd!xyz"}); ta=J(b)["token"]
def mk(email,role):
    s,b=call("POST","/api/users",{"email":email,"password":"OldPassword123","firstName":"T","lastName":"U","phone":"1","role":role},token=ta); uid=J(b)["id"]
    s,b=call("POST","/api/auth/login",{"email":email,"password":"OldPassword123"}); return uid,J(b)["token"]
task={"title":"t","statusId":1,"priority":"Orta","assigneeUserIds":[1]}
# 1) rol düşürme: TamYetki -> Ziyaretci; eski token görev oluşturabilir mi?
uid,tok=mk("demote@lab.test","TamYetki")
out["B-04 TamYetki token creates task (baseline)"]=call("POST","/api/tasks",task,token=tok)[0]
out["B-04 admin demotes to Ziyaretci"]=call("PATCH",f"/api/users/{uid}/permissions",{"role":"Ziyaretci"},token=ta)[0]
out["B-04 OLD token creates task after demotion (200 = yetki sürüyor)"]=call("POST","/api/tasks",task,token=tok)[0]
# 2) parola değişimi
uid,tok=mk("pw@lab.test","CalismaYetkisi")
out["B-04 pw: /me before change"]=call("GET","/api/users/me",token=tok)[0]
out["B-04 pw: change password"]=call("PUT","/api/users/me/password",{"currentPassword":"OldPassword123","newPassword":"NewPassword456"},token=tok)[0]
out["B-04 pw: OLD token /me after change (200 = eski oturum sürüyor)"]=call("GET","/api/users/me",token=tok)[0]
# 3) anonimleştirme
uid,tok=mk("anon@lab.test","CalismaYetkisi")
out["B-04 anon: /me before"]=call("GET","/api/users/me",token=tok)[0]
out["B-04 anon: admin anonymizes"]=call("POST",f"/api/users/{uid}/anonymize",token=ta)[0]
out["B-04 anon: OLD token /me after (200 = sürüyor)"]=call("GET","/api/users/me",token=tok)[0]
for k,v in out.items(): print(k,"=>",v)
