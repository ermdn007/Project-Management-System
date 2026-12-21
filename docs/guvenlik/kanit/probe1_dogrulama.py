import json, urllib.request, urllib.error, uuid
B="http://localhost:5199"
def call(method, path, body=None, token=None, raw=None, headers=None):
    h=dict(headers or {})
    data=raw
    if body is not None:
        data=json.dumps(body).encode(); h["Content-Type"]="application/json"
    if token: h["Authorization"]="Bearer "+token
    r=urllib.request.Request(B+path, data=data, headers=h, method=method)
    try:
        with urllib.request.urlopen(r) as x: return x.status, x.read(), dict(x.headers)
    except urllib.error.HTTPError as e: return e.code, e.read(), dict(e.headers)
def J(b):
    try: return json.loads(b)
    except: return b[:200]
def reg(email,pw,fn="Lab",ln="User",ph="000"):
    return call("POST","/api/auth/register",{"email":email,"password":pw,"firstName":fn,"lastName":ln,"phone":ph})
out={}
# A1: first user admin
s,b,_=reg("admin@lab.test","Passw0rd!x"); out["A1 first register"]=(s,J(b).get("role"))
s,b,_=reg("b@lab.test","Passw0rd!x"); out["A1 second register"]=(s,J(b).get("role")); tb=J(b)["token"]; idb=J(b)["id"]
s,b,_=reg("c@lab.test","Passw0rd!x"); tc=J(b)["token"]; idc=J(b)["id"]
s,b,_=call("POST","/api/auth/login",{"email":"admin@lab.test","password":"Passw0rd!x"}); ta=J(b)["token"]; ida=J(b)["id"]
# A2: weak input accepted?
for label,(e,p,fn,ln) in {"pw='1'":("w1@lab.test","1","x","y"),"bad email":("notanemail","Passw0rd!x","x","y"),"empty names":("w3@lab.test","Passw0rd!x"," "," ")}.items():
    s,b,_=reg(e,p,fn,ln); out["A2 register "+label]=(s, J(b) if s>=400 else "accepted")
# brute force
codes=[call("POST","/api/auth/login",{"email":"b@lab.test","password":"wrong%d"%i})[0] for i in range(60)]
out["A2 60 wrong logins"]={c:codes.count(c) for c in set(codes)}
out["A2 correct login after"]=call("POST","/api/auth/login",{"email":"b@lab.test","password":"Passw0rd!x"})[0]
# token facts
import base64
pl=json.loads(base64.urlsafe_b64decode(ta.split(".")[1]+"=="))
out["A3 token exp-iat days"]=(pl["exp"]-pl.get("iat",pl["exp"]-604800))/86400 if "iat" in pl else "no iat"
out["A3 claims"]=sorted(pl.keys())
# A3: anonymize b, old token still works?
s,b,_=call("GET","/api/users/me",token=tb); out["A3 b /me before"]=s
s,b,_=call("POST",f"/api/users/{idb}/anonymize",token=ta); out["A3 anonymize b by admin"]=s
s,b,_=call("GET","/api/users/me",token=tb); out["A3 b old token /me after anonymize"]=s
s,b,_=call("POST","/api/auth/login",{"email":"b@lab.test","password":"Passw0rd!x"}); out["A3 b login after anonymize"]=s
# privilege: c (CalismaYetkisi) calling admin endpoints
for m,p,body in [("GET","/api/users/permissions",None),("PATCH",f"/api/users/{idc}/permissions",{"role":"Admin"}),("GET",f"/api/users/{ida}/export",None),("POST",f"/api/users/{ida}/anonymize",None)]:
    s,b,_=call(m,p,body,token=tc); out[f"A8 c {m} {p}"]=s
# A5 IDOR: admin private task + note + attachment; c downloads
s,b,_=call("GET","/api/statuses",token=ta); st=J(b); sid=st[0]["id"] if isinstance(st,list) and st else None; out["statuses"]=(s,sid)
if sid is None:
    s,b,_=call("POST","/api/statuses",{"name":"Todo","color":"#888888"},token=ta); out["create status"]=(s,J(b)); sid=J(b).get("id")
s,b,_=call("POST","/api/tasks",{"title":"SECRET","statusId":sid,"priority":"Orta","assigneeUserIds":[ida],"isPrivate":True},token=ta); out["admin create private task"]=(s,J(b)); tid=J(b).get("id") if isinstance(J(b),dict) else None
s,b,_=call("GET",f"/api/tasks/{tid}",token=tc); out["A5 c GET private task"]=s
s,b,_=call("POST",f"/api/tasks/{tid}/notes",{"content":"secret note"},token=ta); nid=J(b).get("id"); out["admin note"]=(s,nid)
bd="----lab"+uuid.uuid4().hex
def mp(name,fname,ctype,content):
    return (f'--{bd}\r\nContent-Disposition: form-data; name="files"; filename="{fname}"\r\nContent-Type: {ctype}\r\n\r\n').encode()+content+f'\r\n--{bd}--\r\n'.encode()
s,b,_=call("POST",f"/api/tasks/{tid}/notes/{nid}/attachments",raw=mp("files","secret.html","text/html",b"<script>alert(1)</script>SECRETDATA"),token=ta,headers={"Content-Type":"multipart/form-data; boundary="+bd})
out["A6 upload .html as text/html"]=(s,J(b)); att=J(b)[0]["id"] if s==200 else None
if att:
    s,b,h=call("GET",f"/api/tasks/{tid}/notes/{nid}/attachments/{att}/download",token=tc)
    out["A5 c download general-note attachment of private task"]=(s,b[:40],h.get("Content-Type"),h.get("Content-Disposition"))
    s,b,h=call("GET",f"/api/tasks/{tid}/notes/{nid}/attachments/{att}/download?access_token={ta}")
    out["A4 token in query accepted (no header)"]=(s,h.get("Content-Disposition"))
    s,b,h=call("GET",f"/api/tasks/99999/notes/99999/attachments/{att}/download",token=tc)
    out["A5 c download w/ wrong task+note ids, real attachment id"]=(s,b[:40])
# headers
s,b,h=call("GET","/api/tasks",token=ta); out["A7 response headers"]={k:v for k,v in h.items() if k.lower() in("x-content-type-options","content-security-policy","strict-transport-security","x-frame-options","server","cache-control")}
for k,v in out.items(): print(k,"=>",v)
