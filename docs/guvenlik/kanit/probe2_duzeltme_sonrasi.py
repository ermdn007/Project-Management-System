import json, urllib.request, urllib.error
B="http://localhost:5199"
def call(method, path, body=None, token=None):
    h={}
    data=None
    if body is not None:
        data=json.dumps(body).encode(); h["Content-Type"]="application/json"
    if token: h["Authorization"]="Bearer "+token
    r=urllib.request.Request(B+path, data=data, headers=h, method=method)
    try:
        with urllib.request.urlopen(r) as x: return x.status, x.read()
    except urllib.error.HTTPError as e: return e.code, e.read()
def J(b):
    try: return json.loads(b)
    except: return b[:120]
out={}
# B-01
out["B-01 POST /api/auth/register (was 200)"]=call("POST","/api/auth/register",{"email":"x@lab.test","password":"Passw0rd!xyz","firstName":"a","lastName":"b","phone":"1"})[0]
s,b=call("POST","/api/auth/login",{"email":"admin@lab.test","password":"Passw0rd!xyz"}); out["B-01 bootstrap admin login"]=(s,J(b).get("role")); ta=J(b)["token"]
good={"email":"u1@lab.test","password":"Passw0rd!xyz","firstName":"U","lastName":"One","phone":"555","role":"CalismaYetkisi"}
s,b=call("POST","/api/users",good,token=ta); out["B-01 admin creates user"]=(s,J(b).get("role")); 
s,b=call("POST","/api/auth/login",{"email":"u1@lab.test","password":"Passw0rd!xyz"}); out["B-01 new user logs in"]=s; tu=J(b)["token"]
out["B-01 non-admin POST /api/users"]=call("POST","/api/users",dict(good,email="u2@lab.test"),token=tu)[0]
out["B-01 no token POST /api/users"]=call("POST","/api/users",dict(good,email="u2@lab.test"))[0]
out["B-01 admin creates Admin"]=call("POST","/api/users",dict(good,email="u3@lab.test",role="Admin"),token=ta)[0]
out["B-01 duplicate email"]=call("POST","/api/users",good,token=ta)[0]
# B-02 (was 200,200,200)
for label,ch in {"password '1'":{"password":"1"},"bad email":{"email":"notanemail"},"blank names":{"firstName":" ","lastName":" "},"73-byte password":{"password":"x"*73}}.items():
    s,b=call("POST","/api/users",{**good,"email":"w@lab.test",**ch},token=ta); out["B-02 "+label]=(s,J(b).get("message") if isinstance(J(b),dict) else J(b))
# B-03 (was 60 x 401)
codes=[call("POST","/api/auth/login",{"email":"u1@lab.test","password":"wrong%d"%i})[0] for i in range(60)]
out["B-03 60 wrong logins"]={c:codes.count(c) for c in sorted(set(codes))}
out["B-03 first 12 codes"]=codes[:12]
out["B-03 correct password while limited"]=call("POST","/api/auth/login",{"email":"u1@lab.test","password":"Passw0rd!xyz"})[0]
for k,v in out.items(): print(k,"=>",v)
