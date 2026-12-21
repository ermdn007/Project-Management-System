"""PDF'te başlıkların düştüğü sayfaları bulur (içindekiler sayfa numaraları için). Kullanım: python sayfa_bul.py rapor.pdf basliklar.json sonuc.json
PyMuPDF proje DIŞINDA: ~/pdf-tools/py (pip install --only-binary :all: --target ~/pdf-tools/py pymupdf). PYTHONPATH ile verilir."""
import json, sys
import fitz  # PyMuPDF

pdf, heads_path, out_path = sys.argv[1], sys.argv[2], sys.argv[3]
heads = json.load(open(heads_path, encoding="utf-8"))  # [{"id":..., "plain":...}, ...] belge sırasında
doc = fitz.open(pdf)
texts = [" ".join(p.get_text().split()) for p in doc]

# Gövde başlangıcı: Özet paragrafının ilk cümlesi (içindekilerde geçmez).
body_start = next(i for i, t in enumerate(texts) if "This report documents a security review" in t)
pages, prev = {}, body_start
for h in heads:
    key = " ".join(h["plain"].split())[:34]
    if h["plain"] == "Abstract":
        pages[h["id"]] = body_start + 1
        continue
    found = next((i for i in range(prev, len(texts)) if key in texts[i]), None)
    if found is None:
        sys.exit(f"başlık bulunamadı: {h['plain']!r}")
    pages[h["id"]] = found + 1  # fiziksel sayfa numarası (altbilgideki sayaçla aynı)
    prev = found
json.dump({"pages": pages, "total": len(doc), "body_start": body_start + 1}, open(out_path, "w", encoding="utf-8"))
