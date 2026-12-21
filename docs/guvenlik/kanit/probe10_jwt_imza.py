# JWT imza bütünlüğü (HS256): sahte / değiştirilmiş token'lar reddediliyor mu? YALNIZ izole lab (localhost:5199).
# Kriptografi temeli gösterimi: imza anahtarı bilinmeden payload (rol) değiştirilemez; "alg: none" ve yanlış anahtar kabul edilmez.
import base64, hashlib, hmac, json, urllib.request, urllib.error
B = "http://localhost:5199"

def call(method, path, body=None, token=None):
    h = {}; data = None
    if body is not None: data = json.dumps(body).encode(); h["Content-Type"] = "application/json"
    if token: h["Authorization"] = "Bearer " + token
    r = urllib.request.Request(B + path, data=data, headers=h, method=method)
    try:
        with urllib.request.urlopen(r) as x: return x.status, x.read()
    except urllib.error.HTTPError as e: return e.code, e.read()

def b64d(s): return base64.urlsafe_b64decode(s + "=" * (-len(s) % 4))
def b64e(b): return base64.urlsafe_b64encode(b).rstrip(b"=").decode()
def J(b):
    try: return json.loads(b)
    except Exception: return None

s, b = call("POST", "/api/auth/login", {"email": "admin@lab.test", "password": "Passw0rd!xyz"}); admin = J(b)["token"]
call("POST", "/api/users", {"email": "jwt@lab.test", "password": "OldPassword123", "firstName": "T", "lastName": "U", "phone": "1", "role": "CalismaYetkisi"}, token=admin)
s, b = call("POST", "/api/auth/login", {"email": "jwt@lab.test", "password": "OldPassword123"}); user = J(b)["token"]

h64, p64, sig = user.split(".")
header, payload = json.loads(b64d(h64)), json.loads(b64d(p64))
role_keys = [k for k, v in payload.items() if v == "CalismaYetkisi"]
print("başlık:", header, "| rol alanı:", role_keys, "| imza uzunluğu (bayt):", len(b64d(sig)))

def forged(role_value):
    p = dict(payload)
    for k in role_keys: p[k] = role_value
    return b64e(json.dumps(p, separators=(",", ":")).encode())

n = [0]
def new_user_attempt(token):  # yalnız Admin hesap açabilir (B-01 düzeltmesi): yetki ölçütü
    n[0] += 1
    return call("POST", "/api/users", {"email": f"x{n[0]}@lab.test", "password": "OldPassword123", "firstName": "T", "lastName": "U", "phone": "1", "role": "CalismaYetkisi"}, token=token)[0]

out = {}
out["1 meşru Çalışma Yetkisi token'ı ile hesap açma (403 beklenir)"] = new_user_attempt(user)
out["2 payload'da rol=Admin yapıldı, ORİJİNAL imza korundu (401 beklenir)"] = new_user_attempt(f"{h64}.{forged('Admin')}.{sig}")
none_h = b64e(json.dumps({"alg": "none", "typ": "JWT"}).encode())
out["3 alg=none, imzasız, rol=Admin (401 beklenir)"] = new_user_attempt(f"{none_h}.{forged('Admin')}.")
guess = hmac.new(b"secret", f"{h64}.{forged('Admin')}".encode(), hashlib.sha256).digest()
out["4 tahmin edilen anahtarla ('secret') HS256 imzalı, rol=Admin (401 beklenir)"] = new_user_attempt(f"{h64}.{forged('Admin')}.{b64e(guess)}")
out["5 imzanın son baytı bozuldu (401 beklenir)"] = new_user_attempt(f"{h64}.{p64}.{sig[:-2]}AA")
out["6 kontrol: gerçek Admin token'ı ile hesap açma (200 beklenir)"] = new_user_attempt(admin)
for k, v in out.items(): print(k, "=>", v)
