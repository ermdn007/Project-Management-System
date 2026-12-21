# Yatay / dikey yetki matrisi: ilgisiz kullanıcılar (CalismaYetkisi, Ziyaretci) özel ve herkese açık görevin
# uçlarına erişebiliyor mu? Her aktör için taze görevler kurulur (yıkıcı çağrılar birbirini etkilemesin).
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
def J(b):
    try: return json.loads(b)
    except: return None
s,b=call("POST","/api/auth/login",{"email":"admin@lab.test","password":"Passw0rd!xyz"}); ta=J(b)["token"]
def mkuser(email,role):
    call("POST","/api/users",{"email":email,"password":"OldPassword123","firstName":"X","lastName":"Y","phone":"1","role":role},token=ta)
    s,b=call("POST","/api/auth/login",{"email":email,"password":"OldPassword123"}); return J(b)["token"]
actors={"CalismaYetkisi":mkuser("out@lab.test","CalismaYetkisi"),"Ziyaretci":mkuser("vis@lab.test","Ziyaretci")}
def setup(private):
    s,b=call("POST","/api/tasks",{"title":"T","statusId":1,"priority":"Orta","assigneeUserIds":[1],"isPrivate":private},token=ta); tid=J(b)["id"]
    s,b=call("POST",f"/api/tasks/{tid}/notes",{"content":"gizli not"},token=ta); nid=J(b)["id"]
    bd="----"+uuid.uuid4().hex
    body=(f'--{bd}\r\nContent-Disposition: form-data; name="files"; filename="s.txt"\r\nContent-Type: text/plain\r\n\r\nGIZLI\r\n--{bd}--\r\n').encode()
    s,b=call("POST",f"/api/tasks/{tid}/notes/{nid}/attachments",raw=body,token=ta,headers={"Content-Type":"multipart/form-data; boundary="+bd}); att=J(b)[0]["id"]
    s,b=call("POST",f"/api/tasks/{tid}/table/columns",{"name":"K"},token=ta); col=J(b)["id"] if isinstance(J(b),dict) else None
    s,b=call("POST",f"/api/tasks/{tid}/table/rows",token=ta); row=J(b)["id"] if isinstance(J(b),dict) else None
    return tid,nid,att,col,row
def calls(tid,nid,att,col,row):
    return [
     ("R GET task",            "GET",f"/api/tasks/{tid}",None),
     ("R GET subtasks",        "GET",f"/api/tasks/{tid}/subtasks",None),
     ("R GET notes",           "GET",f"/api/tasks/{tid}/notes",None),
     ("R GET note attachment", "GET",f"/api/tasks/{tid}/notes/{nid}/attachments/{att}/download",None),
     ("R GET table",           "GET",f"/api/tasks/{tid}/table",None),
     ("R GET worklogs",        "GET",f"/api/tasks/{tid}/worklogs",None),
     ("W POST note",           "POST",f"/api/tasks/{tid}/notes",{"content":"x"}),
     ("W PUT note (not mine)", "PUT",f"/api/tasks/{tid}/notes/{nid}",{"content":"hack"}),
     ("W DELETE note",         "DELETE",f"/api/tasks/{tid}/notes/{nid}",None),
     ("W POST column",         "POST",f"/api/tasks/{tid}/table/columns",{"name":"hack"}),
     ("W PUT cell",            "PUT",f"/api/tasks/{tid}/table/cells/{row}/{col}",{"value":"hack"}),
     ("W PUT table name",      "PUT",f"/api/tasks/{tid}/table/name",{"name":"hack"}),
     ("W PUT task",            "PUT",f"/api/tasks/{tid}",{"title":"hack","statusId":1,"priority":"Orta","assigneeUserIds":[1],"description":"h"}),
     ("W PUT resolve/me",      "PUT",f"/api/tasks/{tid}/resolve/me",{"isResolved":True,"report":"r"}),
     ("W PUT editors (admin)", "PUT",f"/api/tasks/{tid}/editors",{"editorGrants":[]}),
     ("W POST report",         "POST",f"/api/tasks/{tid}/reports",None),
     ("D DELETE table",        "DELETE",f"/api/tasks/{tid}/table",None),
     ("D DELETE task",         "DELETE",f"/api/tasks/{tid}",None),
    ]
res={}
for actor,tok in actors.items():
    for private in (True,False):
        ids=setup(private)
        for label,m,path,body in calls(*ids):
            s,_=call(m,path,body,token=tok)
            res.setdefault(label,{})[f"{actor[:4]}/{'ozel' if private else 'acik'}"]=s
cols=["Calis/ozel","Calis/acik","Zi/ozel","Zi/acik"]
cols=sorted({k for v in res.values() for k in v})
print("%-24s"%"uç"+" ".join("%-11s"%c for c in cols))
for label,v in res.items(): print("%-24s"%label+" ".join("%-11s"%v.get(c,"") for c in cols))
# yan kanallar: başkasının kayıtları
for path in ("/api/activity-log","/api/reports","/api/trash","/api/tags/report","/api/notifications"):
    for actor,tok in actors.items(): print(f"{actor[:4]:5} GET {path} -> {call('GET',path,token=tok)[0]}")
s,b=call("GET","/api/activity-log",token=actors["CalismaYetkisi"]); d=J(b); print("activity-log (CalismaYetkisi) kayıt sayısı:", len(d) if isinstance(d,list) else (len(d.get('items',[])) if isinstance(d,dict) else d))
