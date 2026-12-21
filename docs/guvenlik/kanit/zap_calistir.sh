#!/bin/sh
# OWASP ZAP otomatik taraması: YALNIZ izole lab (localhost:5199) ile. Önce: sh docs/guvenlik/kanit/lab_kur.sh
# ZAP taşınabilir sürümü (ZAP_2.17.1_Core.zip, resmi GitHub sürümü) ZAP_DIR altında açılmış olmalı.
# Kullanım (repo kökünden, Git Bash): sh docs/guvenlik/kanit/zap_calistir.sh
# Çıktı: ZAP_OUT (varsayılan: bu klasörün zap_cikti/ altı). Aktif tarama lab verisini değiştirir.
ZAP_DIR="${ZAP_DIR:-C:/Users/erdem/zap-tools/zap/ZAP_2.17.1}"
HERE="$(cd "$(dirname "$0")" && pwd)"
export ZAP_OUT="${ZAP_OUT:-$HERE/zap_cikti}"
mkdir -p "$ZAP_OUT"
export ZAP_TOKEN="$(curl -s -X POST http://localhost:5199/api/auth/login -H 'Content-Type: application/json' \
  -d '{"email":"admin@lab.test","password":"Passw0rd!xyz"}' | python -I -c "import sys,json;print(json.load(sys.stdin)['token'])")"
[ -n "$ZAP_TOKEN" ] || { echo "lab girişi başarısız (lab_kur.sh çalıştı mı?)"; exit 1; }
# Jeton başlığı: ZAP'ın "replacer" ayarıyla her isteğe eklenir (otomasyon planındaki replacer işi başlığı eklemedi:
# ilk koşuda 21 bin API isteğinin hepsi 401 aldı). Jeton komut satırında yalnız lab jetonudur, kayda geçmez.
# ZAP ayarları ~/ZAP/config.xml'e kalıcı yazılır: önceki koşulardan kalan "lab ..." kuralları (eski / yanlış jeton)
# yenisinin üstüne yazar, ve jeton diskte kalmasın diye koşu bitince de silinir.
temizle() {
  python -I -c "
import re,os
p=os.path.expanduser('~/ZAP/config.xml')
if os.path.exists(p):
    s=open(p,encoding='utf-8').read()
    s=re.sub(r'\s*<full_list>(?:(?!</full_list>).)*?<description>lab[^<]*</description>.*?</full_list>','',s,flags=re.S)
    open(p,'w',encoding='utf-8',newline='').write(s)
"
}
temizle
cd "$ZAP_DIR" && ./zap.bat -cmd \
  -config "replacer.full_list(0).description=lab jetonu" \
  -config "replacer.full_list(0).enabled=true" \
  -config "replacer.full_list(0).matchtype=REQ_HEADER" \
  -config "replacer.full_list(0).matchstr=Authorization" \
  -config "replacer.full_list(0).regex=false" \
  -config "replacer.full_list(0).replacement=Bearer $ZAP_TOKEN" \
  -autorun "$(cygpath -w "$HERE/zap_plan.yaml")"
temizle
