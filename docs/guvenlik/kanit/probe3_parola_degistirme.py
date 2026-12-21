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
call("POST","/api/users",{"email":"p@lab.test","password":"OldPassword123","firstName":"P","lastName":"Q","phone":"1"},token=ta)
s,b=call("POST","/api/auth/login",{"email":"p@lab.test","password":"OldPassword123"}); tp=J(b)["token"]
out["B-09 no token"]=call("PUT","/api/users/me/password",{"currentPassword":"OldPassword123","newPassword":"NewPassword456"})[0]
out["B-09 wrong current"]=call("PUT","/api/users/me/password",{"currentPassword":"nope","newPassword":"NewPassword456"},token=tp)[0]
out["B-09 weak new"]=call("PUT","/api/users/me/password",{"currentPassword":"OldPassword123","newPassword":"short"},token=tp)[0]
out["B-09 same as current"]=call("PUT","/api/users/me/password",{"currentPassword":"OldPassword123","newPassword":"OldPassword123"},token=tp)[0]
out["B-09 correct"]=call("PUT","/api/users/me/password",{"currentPassword":"OldPassword123","newPassword":"NewPassword456"},token=tp)[0]
out["B-09 old password login"]=call("POST","/api/auth/login",{"email":"p@lab.test","password":"OldPassword123"})[0]
out["B-09 new password login"]=call("POST","/api/auth/login",{"email":"p@lab.test","password":"NewPassword456"})[0]
for k,v in out.items(): print(k,"=>",v)
