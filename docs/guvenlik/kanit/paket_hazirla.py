"""Hocaya gidecek teslim paketini hazırlar (COEN423). Bkz. docs/guvenlik/TESLIM.md.

Kullanım (repo kökünden):
  python -I docs/guvenlik/kanit/paket_hazirla.py --out "C:/Users/erdem/Desktop/COEN423_Proje_Teslim" [--report <rapor.pdf>] [--with-notes] [--dry-run]

Paket yalnız git'in İZLEDİĞİ dosyalardan kurulur (.gitignore'daki Notes.txt, veritabanı, yedek, yükleme, bin/obj,
node_modules zaten dışarıda kalır), üstüne aşağıdaki dışlamalar uygulanır. Çıkışta paket taranır: kurum adı ya da
gizli bilgi benzeri bir şey bulunursa betik HATA verir ve paketi bırakır (silmez; incelemen için).
"""
import argparse
import re
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]

# Hocaya gitmeyen iç çalışma belgeleri (Türkçe notlar, geliştirici bilgisi, kurum adı).
ALWAYS_EXCLUDE = [
    "CLAUDE.md",
    "DURUM.md",
    "docs/KARARLAR.md",
    "docs/guvenlik/PLAN.md",          # geliştiricinin özel klasör yolunu içerir
    "docs/guvenlik/rapor/",           # Markdown taslağı; teslim edilen PDF --report ile eklenir
    "docs/guvenlik/TESLIM.md",        # iç not
    "docs/guvenlik/teslim/",          # README şablonu (pakete README.md olarak girer)
    "docs/guvenlik/kanit/paket_hazirla.py",  # bu betik: yasak metin listesi içerir, hocaya gitmez
]
# --with-notes verilmedikçe dışarıda: Türkçe bulgu / risk / ölçüm notları (kanıt betikleri ve çıktıları kalır).
NOTES = [
    "docs/guvenlik/BULGULAR.md",
    "docs/guvenlik/RISK_TABLOSU.md",
    "docs/guvenlik/OLCUMLER.md",
    "docs/guvenlik/MEKANIZMALAR.md",
]
README_TEMPLATE = ROOT / "docs/guvenlik/teslim/PAKET_README.md"

# Pakette bulunmaması gereken metinler (küçük harfe çevrilmiş aranır).
FORBIDDEN_TEXT = ["ankara sanayi", "notes.txt", "project fazs"]
PERSONAL_EMAIL = re.compile(r"[\w.+-]+@(gmail|hotmail|outlook|yahoo)\.\w+", re.I)
SECRET_PATTERN = re.compile(r"(?i)(password|passwd|secret|api[_-]?key|jwt.?key)\s*[:=]\s*['\"][^'\"]{6,}['\"]")
SECRET_ALLOWED = ("passw0rd!xyz", "lab-only", "example", "placeholder")  # yalnız lab'a özgü sahte değerler


def tracked_files():
    out = subprocess.run(["git", "ls-files", "-z"], cwd=ROOT, check=True, capture_output=True).stdout
    return [p for p in out.decode("utf-8").split("\0") if p]


def excluded(path, with_notes):
    rules = ALWAYS_EXCLUDE + ([] if with_notes else NOTES)
    return any(path == r or (r.endswith("/") and path.startswith(r)) for r in rules)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True, help="paketin yazılacağı klasör (yoksa oluşturulur, doluysa hata verir)")
    ap.add_argument("--report", help="teslim edilecek rapor PDF'i (pakete kopyalanır)")
    ap.add_argument("--with-notes", action="store_true", help="Türkçe bulgu / risk / ölçüm notlarını da ekle")
    ap.add_argument("--dry-run", action="store_true", help="yalnız ne yapılacağını yazdır")
    args = ap.parse_args()

    out = Path(args.out)
    files = [f for f in tracked_files() if not excluded(f, args.with_notes)]
    dropped = [f for f in tracked_files() if excluded(f, args.with_notes)]

    print(f"izlenen dosya: {len(files) + len(dropped)} | pakete girecek: {len(files)} | dışlanan: {len(dropped)}")
    for f in dropped:
        print("  dışlandı:", f)
    if args.dry_run:
        return 0

    if out.exists() and any(out.iterdir()):
        print(f"HATA: {out} boş değil; başka bir klasör ver ya da önce sil.", file=sys.stderr)
        return 2

    for f in files:
        dest = out / f
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(ROOT / f, dest)

    # Kök .gitignore geliştiricinin özel not dosyalarının adlarını anar; pakete o bölüm olmadan girer.
    gi = out / ".gitignore"
    if gi.exists():
        kept, skip = [], False
        for line in gi.read_text(encoding="utf-8").splitlines():
            if line.startswith("# Personal working notes"):
                skip = True
                continue
            if skip and line.strip() == "":
                skip = False
            if not skip:
                kept.append(line)
        gi.write_text("\n".join(kept) + "\n", encoding="utf-8")

    # Hocanın istediği "diyagramlar": rapordaki iki şekil (rapor klasörü paket dışı olduğu için ayrıca kopyalanır).
    diagrams = ROOT / "docs/guvenlik/rapor"
    for fig in sorted(diagrams.glob("fig_*.svg")):
        (out / "Diagrams").mkdir(exist_ok=True)
        shutil.copy2(fig, out / "Diagrams" / fig.name)

    if README_TEMPLATE.exists():
        shutil.copy2(README_TEMPLATE, out / "README.md")
    else:
        print("UYARI: README şablonu yok:", README_TEMPLATE, file=sys.stderr)

    if args.report:
        report = Path(args.report)
        if not report.exists():
            print(f"HATA: rapor bulunamadı: {report}", file=sys.stderr)
            return 2
        shutil.copy2(report, out / "Report.pdf")
    else:
        print("UYARI: --report verilmedi; pakette rapor PDF'i YOK.")

    # --- Çıkış taraması ---
    problems = []
    for p in out.rglob("*"):
        if not p.is_file() or p.suffix.lower() in {".pdf", ".png", ".jpg", ".ico", ".zip"}:
            continue
        try:
            text = p.read_text(encoding="utf-8", errors="ignore")
        except OSError:
            continue
        low = text.lower()
        for bad in FORBIDDEN_TEXT:
            if bad in low:
                problems.append(f"{p.relative_to(out)}: yasak metin '{bad}'")
        if PERSONAL_EMAIL.search(text):
            problems.append(f"{p.relative_to(out)}: kişisel e-posta adresi")
        for m in SECRET_PATTERN.finditer(text):
            if not any(a in m.group(0).lower() for a in SECRET_ALLOWED):
                problems.append(f"{p.relative_to(out)}: gizli bilgi benzeri: {m.group(0)[:60]}")

    total = sum(p.stat().st_size for p in out.rglob("*") if p.is_file())
    print(f"paket: {out} | {sum(1 for p in out.rglob('*') if p.is_file())} dosya, {total / 1024:.0f} KB")
    if problems:
        print("\nTARAMA SORUNLARI (paket silinmedi; incele, gerekirse dışlama kuralı ekle):", file=sys.stderr)
        for line in problems:
            print("  -", line, file=sys.stderr)
        return 1
    print("tarama temiz (kurum adı, kişisel e-posta, gizli bilgi benzeri metin yok).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
