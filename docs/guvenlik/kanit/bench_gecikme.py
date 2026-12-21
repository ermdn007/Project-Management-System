# İstek gecikmesi ölçümü (B-04 öncesi / sonrası). Kimlikli GET /api/users/me, tek bağlantı (keep-alive),
# 50 ısınma + 5 tur x 300 istek; tur başına medyan ve p95, sonda tüm turların özeti (ms).
import http.client, json, statistics, time, sys
c=http.client.HTTPConnection("localhost",5199)
def req(method,path,body=None,token=None):
    h={}
    if body is not None: h["Content-Type"]="application/json"
    if token: h["Authorization"]="Bearer "+token
    c.request(method,path,json.dumps(body) if body is not None else None,h)
    r=c.getresponse(); d=r.read(); return r.status,d
s,d=req("POST","/api/auth/login",{"email":"admin@lab.test","password":"Passw0rd!xyz"})
tok=json.loads(d)["token"]
for _ in range(50): req("GET","/api/users/me",token=tok)
allms=[]
for t in range(5):
    ms=[]
    for _ in range(300):
        a=time.perf_counter(); s,_=req("GET","/api/users/me",token=tok); ms.append((time.perf_counter()-a)*1000)
        assert s==200,s
    allms+=ms
    q=statistics.quantiles(ms,n=100)
    print(f"tur {t+1}: medyan {statistics.median(ms):.2f} ms, p95 {q[94]:.2f} ms")
q=statistics.quantiles(allms,n=100)
print(f"TOPLAM (1500 istek): ortalama {statistics.mean(allms):.2f} ms, medyan {statistics.median(allms):.2f} ms, p95 {q[94]:.2f} ms, p99 {q[98]:.2f} ms")
