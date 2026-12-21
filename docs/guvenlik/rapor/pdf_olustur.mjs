// RAPOR.md -> Report.pdf (Markdown -> HTML -> Chrome ile PDF). Proje bağımlılığı değildir:
// çevirici (marked) proje DIŞINDA kurulur: ~/pdf-tools (npm install marked).
// Kullanım (repo kökünden): node docs/guvenlik/rapor/pdf_olustur.mjs [cikti.pdf]
import { createRequire } from 'node:module'
import { readFileSync, writeFileSync, rmSync } from 'node:fs'
import { execFileSync } from 'node:child_process'
import { homedir } from 'node:os'
import { dirname, join, resolve } from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const toolsDir = process.env.PDF_TOOLS ?? join(homedir(), 'pdf-tools')
const { marked } = createRequire(join(toolsDir, 'package.json'))('marked')
const chrome = process.env.CHROME ?? 'C:/Program Files/Google/Chrome/Application/chrome.exe'
const outPdf = resolve(process.argv[2] ?? join(here, 'Report.pdf'))

let md = readFileSync(join(here, 'RAPOR.md'), 'utf8').replace(/<!--[\s\S]*?-->/g, '')

// Kapak: "## Cover page" bölümündeki maddeleri al, bölümü kaldır; içindekiler bölümünü de kaldır (yenisi üretilir).
const coverMatch = md.match(/## Cover page\n([\s\S]*?)\n## /)
const coverItems = [...coverMatch[1].matchAll(/^- \*\*(.+?):\*\*\s*(.+)$/gm)].map((m) => [m[1], m[2].trim()])
md = md.replace(/## Cover page\n[\s\S]*?\n(## Abstract)/, '$1')
md = md.replace(/## Table of contents\n[\s\S]*?\n(## 1\. Introduction)/, '$1')
md = md.replace(/^# .+\n/m, '') // ana başlık kapakta (yorumlar silindiği için dosya başında değil)

const title = coverItems.find(([k]) => k === 'Project title')[1]

// Başlıklara kimlik ver ve içindekiler tablosunu üret (## ve ###).
const toc = []
const renderer = new marked.Renderer()
renderer.heading = function ({ tokens, depth }) {
  const text = this.parser.parseInline(tokens)
  const plain = text.replace(/<[^>]+>/g, '')
  const id = plain.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '')
  if (depth <= 3) toc.push({ depth, id, plain })
  return `<h${depth} id="${id}">${text}</h${depth}>\n`
}
const body = marked.parse(md, { renderer, gfm: true }).replace(/<p>\[(\d+)\]/g, '<p class="ref">[$1]')

const tocEntries = toc.filter((t) => t.depth === 2 || /^\d+\.\d+ /.test(t.plain))
const tocHtmlFor = (pages) =>
  '<h2 class="toc-title">Table of contents</h2><ul class="toc">' +
  tocEntries
    .map((t) => `<li class="d${t.depth}"><a href="#${t.id}"><span class="t">${t.plain}</span><span class="dots"></span><span class="pg">${pages ? pages[t.id] : ''}</span></a></li>`)
    .join('') +
  '</ul>'

const coverHtml = `<section class="cover">
  <p class="uni">COEN423 · Final Project</p>
  <h1>${title}</h1>
  <table class="cover-table">${coverItems
    .filter(([k]) => k !== 'Project title')
    .map(([k, v]) => `<tr><th>${k}</th><td>${v}</td></tr>`)
    .join('')}</table>
</section>`

const css = `
@page { size: A4; margin: 22mm 20mm 22mm 20mm; @bottom-center { content: counter(page); font: 9pt Arial, sans-serif; color: #555; } }
@page :first { @bottom-center { content: ''; } }
body { font: 10.5pt/1.45 "Times New Roman", Georgia, serif; color: #111; }
h1,h2,h3 { font-family: Arial, Helvetica, sans-serif; color: #12304f; }
h2 { font-size: 15pt; margin: 22pt 0 6pt; border-bottom: 1px solid #c8d3df; padding-bottom: 3pt; break-after: avoid; }
h3 { font-size: 12pt; margin: 14pt 0 4pt; break-after: avoid; }
p { margin: 5pt 0; text-align: justify; }
p.ref { text-align: left; }
table { border-collapse: collapse; width: 100%; margin: 8pt 0; font: 8.6pt/1.3 Arial, Helvetica, sans-serif; break-inside: auto; }
th, td { border: 1px solid #b9c4d0; padding: 3pt 5pt; vertical-align: top; text-align: left; }
th { background: #e8eef5; }
tr { break-inside: avoid; }
code { font: 8.8pt Consolas, "Courier New", monospace; background: #f1f3f5; padding: 0 2pt; }
pre { background: #f1f3f5; padding: 6pt; font: 8.6pt Consolas, monospace; white-space: pre-wrap; }
img { max-width: 100%; display: block; margin: 8pt auto; break-inside: avoid; }
li { margin: 2pt 0; }
.cover { height: 235mm; display: flex; flex-direction: column; justify-content: center; page-break-after: always; }
.cover .uni { font: 12pt Arial, sans-serif; color: #567; letter-spacing: 1pt; text-transform: uppercase; }
.cover h1 { font-size: 24pt; line-height: 1.2; margin: 6pt 0 26pt; }
.cover-table { font: 11pt Arial, sans-serif; width: auto; }
.cover-table th { background: none; border: none; padding: 4pt 14pt 4pt 0; color: #345; }
.cover-table td { border: none; padding: 4pt 0; }
.toc-title { margin-top: 0; }
ul.toc { list-style: none; padding: 0; font: 10pt Arial, sans-serif; page-break-after: always; }
ul.toc li.d2 { margin-top: 5pt; font-weight: bold; }
ul.toc li.d3 { margin-left: 16pt; }
ul.toc a { color: #111; text-decoration: none; display: flex; align-items: baseline; gap: 4pt; }
ul.toc .t { flex: 0 1 auto; }
ul.toc .dots { flex: 1 1 auto; border-bottom: 1px dotted #888; transform: translateY(-2pt); min-width: 12pt; }
ul.toc .pg { flex: 0 0 auto; font-weight: normal; min-width: 14pt; text-align: right; }
`

const htmlPath = join(here, '_rapor_gecici.html')
const buildPdf = (pages) => {
  const html = `<!doctype html><html lang="en"><head><meta charset="utf-8"><title>${title}</title><style>${css}</style></head><body>${coverHtml}${tocHtmlFor(pages)}${body}</body></html>`
  writeFileSync(htmlPath, html, 'utf8')
  execFileSync(chrome, ['--headless=new', '--disable-gpu', '--no-pdf-header-footer', `--print-to-pdf=${outPdf}`, pathToFileURL(htmlPath).href], { stdio: 'ignore' })
}
// İki geçiş: (1) numarasız PDF -> başlıkların sayfaları, (2) numaralı PDF -> sayfalar değişmediğini doğrula.
// Sayfa bulma için PyMuPDF gerekir (proje dışı, ~/pdf-tools/py); yoksa içindekiler numarasız kalır.
const pyPath = join(toolsDir, 'py')
const findPages = () => {
  const headsJson = join(here, '_basliklar_gecici.json')
  writeFileSync(headsJson, JSON.stringify(tocEntries.map(({ id, plain }) => ({ id, plain }))), 'utf8')
  const resJson = join(here, '_sayfalar_gecici.json')
  execFileSync('python', ['-X', 'utf8', join(here, 'sayfa_bul.py'), outPdf, headsJson, resJson], { env: { ...process.env, PYTHONPATH: pyPath }, stdio: 'ignore' })
  const res = JSON.parse(readFileSync(resJson, 'utf8'))
  rmSync(headsJson, { force: true })
  rmSync(resJson, { force: true })
  return res
}
buildPdf(null)
let result
try {
  const first = findPages()
  buildPdf(first.pages)
  const second = findPages()
  if (JSON.stringify(first.pages) !== JSON.stringify(second.pages) || first.total !== second.total) {
    throw new Error('sayfa numaraları ikinci geçişte değişti; içindekiler güvenilir değil')
  }
  result = second
} catch (e) {
  console.error('UYARI: içindekiler sayfa numaraları eklenemedi:', e.message)
  buildPdf(null)
}
console.log('PDF:', outPdf, result ? `(${result.total} sayfa, içindekilerde sayfa numaraları var)` : '(sayfa numarasız)')
