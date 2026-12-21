#!/bin/sh
# İzole güvenlik laboratuvarı: boş DB'li yerel backend, localhost:5199. GERÇEK projetakip.db KULLANILMAZ.
# Kullanım (repo kökünden, Git Bash): sh docs/guvenlik/kanit/lab_kur.sh
# İsteğe bağlı: LAB_CORS=http://localhost:5174 (lab arayüzü için), LAB_ENV=Production, Database__Provider=Sqlite
# Lab arayüzü: cd Frontend && VITE_API_URL=http://localhost:5199 npx vite --port 5174 --strictPort
# Kapatma (yalnız lab portları): Get-NetTCPConnection -LocalPort 5174,5199 -State Listen | % { Stop-Process -Id $_.OwningProcess -Force }
# Probe betikleri: python -I docs/guvenlik/kanit/probeN_*.py  (kendi klasöründen DEĞİL, örn. /tmp'den çalıştır)
# Giriş (yalnız lab, gerçek değil): admin@lab.test / Passw0rd!xyz
LAB_DIR="${LAB_DIR:-${TEMP:-/tmp}/pms-lab}"
ROOT="$(cd "$(dirname "$0")/../../.." && pwd)"
mkdir -p "$LAB_DIR"
powershell -NoProfile -Command "Get-NetTCPConnection -LocalPort 5199 -State Listen -ErrorAction SilentlyContinue | % { Stop-Process -Id \$_.OwningProcess -Force }" 2>/dev/null
sleep 2
rm -f "$LAB_DIR"/lab.db*
cd "$ROOT/Backend" || exit 1
dotnet ef database update --connection "Data Source=$LAB_DIR/lab.db" >/dev/null 2>&1
export ASPNETCORE_ENVIRONMENT="${LAB_ENV:-Development}" ASPNETCORE_URLS=http://localhost:5199 \
  ConnectionStrings__Default="Data Source=$LAB_DIR/lab.db" \
  Jwt__Key="lab-only-test-key-0123456789-abcdefghijklmnopqrstuvwxyz-0123456789" \
  Cors__FrontendOrigin="${LAB_CORS:-http://localhost:5173}" \
  Bootstrap__AdminEmail="admin@lab.test" Bootstrap__AdminPassword="Passw0rd!xyz"
(dotnet run --no-launch-profile > "$LAB_DIR/backend.log" 2>&1 &)
sleep 10
curl -s -o /dev/null -w "lab backend: %{http_code} (401 = ayakta)\n" http://localhost:5199/api/tasks
