// COEN423 sunumu (PowerPoint) üretici. Kullanım (repo kökünden): node docs/guvenlik/sunum/sunum_olustur.js [cikti.pptx]
// Bağımlılıklar proje DIŞINDA: ~/pdf-tools (npm install pptxgenjs sharp react-icons react react-dom).
// Aynı yerleşimden bir HTML önizleme de üretilir (_onizleme/), düzeni Chrome'da gözle denetlemek için.
// Sayılar: docs/guvenlik/OLCUMLER.md, RISK_TABLOSU.md. Burada olmayan sayı uydurulmaz.
const { createRequire } = require('node:module')
const path = require('node:path')
const fs = require('node:fs')
const os = require('node:os')
const tools = path.join(process.env.PDF_TOOLS ?? path.join(os.homedir(), 'pdf-tools'), 'package.json')
const req = createRequire(tools)
const PptxGenJS = req('pptxgenjs')
const sharp = req('sharp')
const React = req('react')
const { renderToStaticMarkup } = req('react-dom/server')
const fa = req('react-icons/fa')

const here = __dirname
const outFile = path.resolve(process.argv[2] ?? path.join(here, 'Presentation.pptx'))
const previewDir = path.join(here, '_onizleme')

// ---- Tasarım ----
const INK = '0F1B2D', TEXT = '1B2A41', MUTED = '55657A', CARD = 'F2F5F9', CARDLINE = 'DCE3EC'
const RED = 'C0392B', BLUE = '2E86C1', ICE = 'CADCFC', WHITE = 'FFFFFF'
const HEAD = 'Cambria', BODY = 'Calibri'

const P = [] // önizleme modeli: slayt başına eleman listesi
let cur = null
function newSlide(pres, layout, notes) {
  const slide = pres.addSlide({ masterName: layout })
  cur = { layout, els: [] }
  P.push(cur)
  slide.addNotes(notes)
  return slide
}
const para = (p) => (typeof p === 'string' ? [{ t: p }] : p)

function title(slide, text) {
  slide.addText(text, { placeholder: 'title' })
  cur.els.push({ k: 'title', text })
}
function box(slide, { x, y, w, h, fill, line, r = 0, oval = false, name }) {
  const shape = oval ? PptxGen.shapes.OVAL : r > 0 ? PptxGen.shapes.ROUNDED_RECTANGLE : PptxGen.shapes.RECTANGLE
  const o = { x, y, w, h, fill: { color: fill }, line: line ? { color: line, width: 0.75 } : { type: 'none' }, objectName: name }
  if (r > 0 && !oval) o.rectRadius = r
  slide.addShape(shape, o)
  cur.els.push({ k: 'box', x, y, w, h, fill, line, r, oval })
}
function text(slide, paras, { x, y, w, h, size = 14, bold = false, color = TEXT, font = BODY, align = 'left', valign = 'top', bullet = false, space = 0, name }) {
  const list = paras.map(para)
  const runs = []
  list.forEach((p, i) => {
    p.forEach((r, j) => {
      const opts = {
        bold: r.b ?? bold, color: r.c ?? color, fontSize: r.size ?? size, fontFace: r.font ?? font, italic: r.i ?? false,
      }
      if (bullet) opts.bullet = { indent: 14 }
      if (space) opts.paraSpaceAfter = space
      if (j === p.length - 1 && i < list.length - 1) opts.breakLine = true
      runs.push({ text: r.t, options: opts })
    })
  })
  slide.addText(runs, { x, y, w, h, align, valign, margin: 0, isTextBox: true, objectName: name })
  cur.els.push({ k: 'text', list, x, y, w, h, size, bold, color, font, align, valign, bullet, space })
}
async function icon(slide, Comp, color, { x, y, size, name }) {
  const svg = renderToStaticMarkup(React.createElement(Comp, { color: '#' + color, size: 256 }))
  const png = await sharp(Buffer.from(svg)).resize(256, 256, { fit: 'contain', background: { r: 0, g: 0, b: 0, alpha: 0 } }).png().toBuffer()
  const data = 'image/png;base64,' + png.toString('base64')
  slide.addImage({ data, x, y, w: size, h: size, altText: name, objectName: name })
  cur.els.push({ k: 'img', data, x, y, w: size, h: size })
}
function image(slide, buf, { x, y, w, h, alt }) {
  const data = 'image/png;base64,' + buf.toString('base64')
  slide.addImage({ data, x, y, w, h, altText: alt, objectName: alt })
  cur.els.push({ k: 'img', data, x, y, w, h })
}
const PptxGen = new PptxGenJS()

async function main() {
  const pres = PptxGen
  pres.layout = 'LAYOUT_16x9' // 10 x 5.625 inç
  pres.title = 'Securing a Task-Management Web Application'
  pres.author = 'Erdem Duman'
  pres.subject = 'COEN423 Option 3 presentation'

  const titleObj = (color) => ({ placeholder: { options: { name: 'title', type: 'title', x: 0.5, y: 0.3, w: 9, h: 0.75, fontFace: HEAD, fontSize: 32, bold: true, color, align: 'left', valign: 'middle', margin: 0 }, text: '' } })
  const num = (color) => ({ x: 9.0, y: 5.22, w: 0.5, h: 0.25, fontFace: BODY, fontSize: 11, color, align: 'right' })
  pres.defineSlideMaster({ title: 'TITLE', background: { color: INK }, objects: [] })
  pres.defineSlideMaster({ title: 'LIGHT', background: { color: WHITE }, objects: [titleObj(INK)], slideNumber: num(MUTED) })
  pres.defineSlideMaster({ title: 'DARK', background: { color: INK }, objects: [titleObj(WHITE)], slideNumber: num(ICE) })

  // Görseller: mimari şekil (alt yazıları kırpılmış)
  const svg = fs.readFileSync(path.join(here, '..', 'rapor', 'fig_architecture.svg'))
  const arch = await sharp(svg, { density: 300 }).resize({ width: 2000 }).png().toBuffer()
  const meta = await sharp(arch).metadata()
  const archCrop = await sharp(arch).extract({ left: 0, top: 0, width: meta.width, height: Math.round(meta.height * 0.9) }).toBuffer()
  const cm = await sharp(archCrop).metadata()

  // ---------- 1. Başlık ----------
  let s = newSlide(pres, 'TITLE', `[~0:10] Hello, I am Erdem Duman. This is my COEN423 project, Option 3: web application security analysis.\nIn the next nine minutes: what I tested, what I found, a short demo, and how much the risk fell.\nKey sentence: I attacked my own application, only in a local laboratory, and fixed what I found.`)
  box(s, { x: 7.55, y: 1.45, w: 1.9, h: 1.9, fill: '1D2E4A', oval: true, name: 'shield circle' })
  await icon(s, fa.FaShieldAlt, ICE, { x: 8.0, y: 1.9, size: 1.0, name: 'Shield icon' })
  text(s, ['Securing a Task-Management Web Application'], { x: 0.6, y: 1.3, w: 6.6, h: 1.8, size: 32, bold: true, color: WHITE, font: HEAD, valign: 'middle', name: 'Deck title' })
  text(s, ['Vulnerability assessment, hardening and risk reduction'], { x: 0.6, y: 3.2, w: 6.6, h: 0.7, size: 18, color: ICE, name: 'Subtitle' })
  text(s, ['COEN423 · Erdem Duman (22101830) · Lecturer: Ahmed Hussain'], { x: 0.6, y: 4.7, w: 8.8, h: 0.4, size: 14, color: ICE, name: 'Author line' })

  // ---------- 2. Problem ve yaklaşım ----------
  s = newSlide(pres, 'LIGHT', `[~0:50] A working application can pass all its tests and still be easy to attack. My question: which weaknesses had piled up, how are they exploited, and how much does fixing them lower the risk?\nThe three numbers: 14 weaknesses found and fixed. Risk score from 139 to 51; careful: these scores are my own judgement on a 1-to-5 scale, not measurements. And after the fixes nothing is rated high or critical.\nMethod in four steps: review and test, attack in the lab, fix, measure again with the same script.\nImportant: everything ran against an isolated local copy with an empty database. No real system.`)
  title(s, 'Problem and approach')
  text(s, ['A working app can pass its tests and still be easy to attack. Which weaknesses piled up, how are they exploited, and how much does fixing them reduce risk?'], { x: 0.5, y: 1.15, w: 9, h: 0.85, size: 16, name: 'Problem statement' })
  const stats = [['14', 'weaknesses found and fixed', RED], ['139 → 51', 'risk score: before → after (my own scale)', BLUE], ['0', 'rated high or critical after fixes', BLUE]]
  stats.forEach(([n, label, col], i) => {
    const x = 0.5 + i * 3.1
    box(s, { x, y: 2.15, w: 2.8, h: 1.55, fill: CARD, line: CARDLINE, r: 0.08, name: `Stat card ${i + 1}` })
    text(s, [n], { x: x + 0.15, y: 2.22, w: 2.5, h: 0.75, size: 36, bold: true, color: col, font: HEAD, valign: 'middle', name: `Stat ${i + 1}` })
    text(s, [label], { x: x + 0.15, y: 3.0, w: 2.5, h: 0.6, size: 14, color: TEXT, name: `Stat label ${i + 1}` })
  })
  const steps = ['Review and test', 'Attack (lab only)', 'Fix', 'Measure again']
  steps.forEach((t, i) => {
    const x = 0.5 + i * 2.3
    box(s, { x, y: 3.95, w: 2.1, h: 0.75, fill: INK, r: 0.08, name: `Step ${i + 1}` })
    text(s, [[{ t: `${i + 1}  `, c: ICE, b: true }, { t, c: WHITE, b: true }]], { x: x + 0.1, y: 3.95, w: 1.9, h: 0.75, size: 14, valign: 'middle', name: `Step text ${i + 1}` })
  })
  text(s, ['Isolated local lab only: no real network or third-party system was touched.'], { x: 0.5, y: 4.9, w: 9, h: 0.3, size: 12, color: MUTED, name: 'Scope note' })

  // ---------- 3. Sistem ----------
  s = newSlide(pres, 'LIGHT', `[~0:30] The system: a React client in the browser, an ASP.NET Core API, a database and a file store.\nThe one idea on this slide: the browser is never trusted. Every request is checked again on the server: headers, rate limit, token, role, permissions. Hiding a button in the client is only cosmetic.\nThe amber dashed arrow is me, the attacker, in the lab.`)
  title(s, 'System and trust boundaries')
  image(s, archCrop, { x: 1.0, y: 1.1, w: 8.0, h: 8.0 * cm.height / cm.width, alt: 'Architecture diagram with three trust zones' })
  text(s, ['The browser is never trusted: every request is re-checked on the server.'], { x: 0.5, y: 4.95, w: 9, h: 0.35, size: 16, bold: true, align: 'center', name: 'Takeaway' })

  // ---------- 4. Tehdit modeli ----------
  s = newSlide(pres, 'LIGHT', `[~0:50] Four kinds of attacker. An outsider without an account. A user with a valid account who wants more rights. Someone holding a stolen or old token. And someone who uploads hostile files.\nThe codes B-01 and so on are my findings; each belongs to one of these attackers.\nWhat held: SQL injection, stored cross-site scripting, and access to other users' private tasks all failed. I list those in the report too.`)
  title(s, 'Who attacks what')
  const adv = [
    [fa.FaUserSecret, 'Outsider', 'No account; reaches login and public endpoints', 'B-01  B-03  B-06  B-08'],
    [fa.FaUserLock, 'Low-privilege user', 'Valid account; tries to reach more than allowed', 'B-10\n(IDOR and horizontal access held)'],
    [fa.FaKey, 'Stolen or old token', 'Token still works after the account changed', 'B-04  B-05'],
    [fa.FaFileUpload, 'Hostile uploader', 'Sends crafted files and file names', 'B-07  B-12  B-13'],
  ]
  for (let i = 0; i < adv.length; i++) {
    const [Ic, name, desc, finds] = adv[i]
    const x = 0.5 + i * 2.3
    box(s, { x, y: 1.25, w: 2.1, h: 3.45, fill: CARD, line: CARDLINE, r: 0.08, name: `Adversary card ${i + 1}` })
    box(s, { x: x + 0.15, y: 1.4, w: 0.6, h: 0.6, fill: INK, oval: true, name: `Icon circle ${i + 1}` })
    await icon(s, Ic, WHITE, { x: x + 0.28, y: 1.53, size: 0.34, name: `${name} icon` })
    text(s, [name], { x: x + 0.15, y: 2.12, w: 1.8, h: 0.6, size: 16, bold: true, font: HEAD, name: `Adversary ${i + 1}` })
    text(s, [desc], { x: x + 0.15, y: 2.75, w: 1.8, h: 1.0, size: 14, name: `Adversary text ${i + 1}` })
    text(s, finds.split('\n').map((l, j) => (j === 0 ? [{ t: l, b: true, c: RED }] : [{ t: l, size: 12, c: MUTED }])), { x: x + 0.15, y: 3.85, w: 1.8, h: 0.75, size: 14, name: `Findings ${i + 1}` })
  }
  text(s, ['Threat grouping is my own for this system; no formal method was applied.'], { x: 0.5, y: 4.9, w: 9, h: 0.3, size: 12, color: MUTED, name: 'Method note' })

  // ---------- 5. Dört bulgu ----------
  s = newSlide(pres, 'LIGHT', `[~1:30] Four of the fourteen findings, the ones that teach the most.\nB-01: the registration endpoint needed no login, and the first account became administrator. Fix: endpoint removed; only an administrator creates accounts.\nB-03: sixty wrong passwords in a row, no slowdown. Fix: ten attempts per minute per address. I did not add account lock-out on purpose, because an attacker could lock a victim out.\nB-04: a user demoted by the administrator kept the old rights for seven days, because the role was read from the token. Fix: a token version in the database and the role read from the database on every request.\nB-07: an HTML file with a script inside was accepted as an upload. Fix: an allow-list of file types plus a check of the first bytes.`)
  title(s, 'Four findings that matter')
  const four = [
    ['B-01', 'Open registration', 'First visitor becomes Admin', 'Admin-only account creation'],
    ['B-03', 'No brute-force limit', '60 wrong passwords, no slowdown', '10 attempts per minute per address'],
    ['B-04', 'Tokens cannot be revoked', 'Old token works after demotion', 'Role now read from the database'],
    ['B-07', 'Unchecked uploads', 'HTML file with a script is accepted', 'Allow-list and first-bytes check'],
  ]
  four.forEach(([id, name, attack, fix], i) => {
    const x = 0.5 + (i % 2) * 4.6
    const y = 1.2 + Math.floor(i / 2) * 1.95
    box(s, { x, y, w: 4.4, h: 1.8, fill: CARD, line: CARDLINE, r: 0.08, name: `Finding card ${id}` })
    box(s, { x: x + 0.15, y: y + 0.15, w: 0.75, h: 0.34, fill: RED, r: 0.05, name: `Badge ${id}` })
    text(s, [id], { x: x + 0.15, y: y + 0.15, w: 0.75, h: 0.34, size: 14, bold: true, color: WHITE, align: 'center', valign: 'middle', name: `Badge text ${id}` })
    text(s, [name], { x: x + 1.05, y: y + 0.12, w: 3.2, h: 0.4, size: 16, bold: true, font: HEAD, valign: 'middle', name: `Finding ${id}` })
    text(s, [[{ t: 'Attack: ', b: true, c: RED }, { t: attack }], [{ t: 'Fix: ', b: true, c: BLUE }, { t: fix }]], { x: x + 0.15, y: y + 0.65, w: 4.1, h: 1.05, size: 16, space: 4, name: `Finding text ${id}` })
  })

  // ---------- 6. Demo ----------
  s = newSlide(pres, 'LIGHT', `[~1:40] This is the demo part. Same script, same attack, two states of the code.\nLive version: lab_kur.sh starts the empty lab; then I run the probe scripts. If the live run fails, I show the recorded outputs, which are the same numbers.\nRead the table row by row. Register without credentials: before, 200 and the first user becomes administrator; after, 404, the endpoint is gone. Sixty wrong passwords: before, sixty 401; after, eight 401 and then 429, too many requests. Old token after demotion: before 200, after 403. Token in the address: 200, then 401. Upload of an HTML file: accepted, then rejected.\nSay: "Each line is one script in the evidence folder, with the before output and the after output saved."`)
  title(s, 'Demo: same attack, before and after')
  const rows = [
    ['Register without credentials', '200, becomes Admin', '404, endpoint gone'],
    ['60 wrong passwords', '60 × 401', '8 × 401, then 52 × 429'],
    ['Old token after demotion', '200, still works', '403'],
    ['Token in the URL', '200', '401'],
    ['Upload an HTML file', 'accepted', 'rejected (400)'],
  ]
  text(s, ['Attack'], { x: 0.5, y: 1.2, w: 3.9, h: 0.4, size: 14, bold: true, color: MUTED, valign: 'middle', name: 'Column attack' })
  text(s, ['Before'], { x: 4.5, y: 1.2, w: 2.3, h: 0.4, size: 14, bold: true, color: RED, valign: 'middle', name: 'Column before' })
  text(s, ['After'], { x: 6.9, y: 1.2, w: 2.6, h: 0.4, size: 14, bold: true, color: BLUE, valign: 'middle', name: 'Column after' })
  rows.forEach(([a, b, c], i) => {
    const y = 1.68 + i * 0.64
    box(s, { x: 0.5, y, w: 9, h: 0.56, fill: CARD, r: 0.06, name: `Demo row ${i + 1}` })
    text(s, [a], { x: 0.65, y, w: 3.7, h: 0.56, size: 14, valign: 'middle', name: `Demo attack ${i + 1}` })
    box(s, { x: 4.5, y: y + 0.08, w: 2.3, h: 0.4, fill: RED, r: 0.06, name: `Before pill ${i + 1}` })
    text(s, [b], { x: 4.5, y: y + 0.08, w: 2.3, h: 0.4, size: 14, bold: true, color: WHITE, align: 'center', valign: 'middle', name: `Before ${i + 1}` })
    box(s, { x: 6.9, y: y + 0.08, w: 2.6, h: 0.4, fill: BLUE, r: 0.06, name: `After pill ${i + 1}` })
    text(s, [c], { x: 6.9, y: y + 0.08, w: 2.6, h: 0.4, size: 14, bold: true, color: WHITE, align: 'center', valign: 'middle', name: `After ${i + 1}` })
  })
  text(s, ['Scripts: kanit/probe*.py · the recorded before/after outputs are the backup if the live run fails.'], { x: 0.5, y: 4.95, w: 9, h: 0.3, size: 12, color: MUTED, name: 'Demo note' })

  // ---------- 7. Kriptografi ----------
  s = newSlide(pres, 'LIGHT', `[~1:10] Cryptography, two small demonstrations.\nLeft: password storage. The application uses BCrypt. I compared it with an unsalted SHA-256 hash, on this machine, one core. SHA-256: about six million guesses per second. BCrypt: about ten. That is roughly six hundred sixty thousand times more expensive per guess.\nBut be honest about the second result: with a small dictionary, the same four of six weak accounts were cracked in both cases. BCrypt does not save a weak password. That is why the minimum password length and the login rate limit were fixed together. I did not measure graphics cards or multi-core attackers.\nRight: token signing. I edited the role to Admin and kept the signature; I tried algorithm none; I signed with a guessed key; I corrupted the signature. All four got 401. The real administrator token got 200.`)
  title(s, 'Cryptography in practice')
  box(s, { x: 0.5, y: 1.2, w: 5.4, h: 3.65, fill: CARD, line: CARDLINE, r: 0.08, name: 'Password panel' })
  text(s, ['Password hashing'], { x: 0.7, y: 1.3, w: 5.0, h: 0.35, size: 16, bold: true, font: HEAD, name: 'Password heading' })
  text(s, ['≈ 660,000×'], { x: 0.7, y: 1.7, w: 5.0, h: 0.75, size: 40, bold: true, color: RED, font: HEAD, valign: 'middle', name: 'Cost ratio' })
  text(s, ['more cost per guess: BCrypt vs unsalted SHA-256 (one core, measured)'], { x: 0.7, y: 2.45, w: 5.0, h: 0.55, size: 14, name: 'Cost label' })
  box(s, { x: 0.7, y: 3.1, w: 2.4, h: 0.62, fill: WHITE, line: CARDLINE, r: 0.05, name: 'SHA box' })
  text(s, [[{ t: '6.4 M/s ', b: true }, { t: 'SHA-256' }]], { x: 0.7, y: 3.1, w: 2.4, h: 0.62, size: 14, align: 'center', valign: 'middle', name: 'SHA rate' })
  box(s, { x: 3.3, y: 3.1, w: 2.4, h: 0.62, fill: WHITE, line: CARDLINE, r: 0.05, name: 'BCrypt box' })
  text(s, [[{ t: '9.6 /s ', b: true }, { t: 'BCrypt' }]], { x: 3.3, y: 3.1, w: 2.4, h: 0.62, size: 14, align: 'center', valign: 'middle', name: 'BCrypt rate' })
  text(s, [[{ t: 'Same 4 of 6 weak accounts were still cracked. ', b: true, c: RED }, { t: 'A slow hash does not rescue a weak password.' }]], { x: 0.7, y: 3.85, w: 5.0, h: 0.9, size: 14, name: 'Caution' })
  box(s, { x: 6.1, y: 1.2, w: 3.4, h: 3.65, fill: CARD, line: CARDLINE, r: 0.08, name: 'Token panel' })
  text(s, ['Token signing'], { x: 6.3, y: 1.3, w: 3.0, h: 0.35, size: 16, bold: true, font: HEAD, name: 'Token heading' })
  text(s, ['4 × 401'], { x: 6.3, y: 1.7, w: 3.0, h: 0.75, size: 40, bold: true, color: BLUE, font: HEAD, valign: 'middle', name: 'Forged tokens' })
  text(s, ['forged tokens rejected'], { x: 6.3, y: 2.45, w: 3.0, h: 0.35, size: 14, name: 'Forged label' })
  text(s, ['Role edited, signature kept', 'alg = none, unsigned', 'Guessed signing key', 'Corrupted signature'], { x: 6.3, y: 2.95, w: 3.0, h: 1.2, size: 14, bullet: true, space: 3, name: 'Forgery list' })
  text(s, [[{ t: 'Real Admin token: ', b: true }, { t: '200' }]], { x: 6.3, y: 4.3, w: 3.0, h: 0.4, size: 14, name: 'Control' })

  // ---------- 8. Risk ----------
  s = newSlide(pres, 'LIGHT', `[~0:50] Risk before and after, per finding. Red is before, blue is after.\nScale: likelihood one to five times impact one to five. One finding was critical, six were high; after the fixes none is above medium. The sum of all scores goes from 139 to 51.\nBe clear about this: the scores are my own judgement. They are a way to compare, not an independent measurement.`)
  title(s, 'Risk before and after')
  const ids = Array.from({ length: 14 }, (_, i) => 'B-' + String(i + 1).padStart(2, '0'))
  const before = [25, 12, 16, 12, 12, 9, 12, 12, 9, 6, 3, 6, 3, 2]
  const after = [5, 3, 8, 6, 4, 6, 6, 3, 3, 2, 1, 2, 1, 1]
  s.addChart(pres.charts.BAR, [{ name: 'Before', labels: ids, values: before }, { name: 'After', labels: ids, values: after }], {
    x: 0.4, y: 1.1, w: 6.9, h: 3.9, barDir: 'col', barGrouping: 'clustered', chartColors: [RED, BLUE], barGapWidthPct: 45,
    showLegend: true, legendPos: 'b', legendFontSize: 12, legendFontFace: BODY, legendColor: TEXT,
    showValue: true, dataLabelPosition: 'outEnd', dataLabelFontSize: 10, dataLabelFontFace: BODY, dataLabelColor: TEXT,
    catAxisLabelFontSize: 10, catAxisLabelFontFace: BODY, catAxisLabelColor: TEXT, catAxisLabelRotate: 270,
    valAxisLabelFontSize: 10, valAxisLabelFontFace: BODY, valAxisLabelColor: MUTED, valAxisMaxVal: 25, valAxisMinVal: 0, valAxisMajorUnit: 5,
    valGridLine: { color: 'E1E6EC', size: 0.5 }, catGridLine: { style: 'none' }, showTitle: false,
  })
  cur.els.push({ k: 'chart', x: 0.4, y: 1.1, w: 6.9, h: 3.9 })
  box(s, { x: 7.5, y: 1.2, w: 2.0, h: 3.65, fill: CARD, line: CARDLINE, r: 0.08, name: 'Risk summary panel' })
  text(s, ['139 → 51'], { x: 7.6, y: 1.3, w: 1.8, h: 0.6, size: 28, bold: true, color: INK, font: HEAD, valign: 'middle', align: 'center', name: 'Risk sum' })
  text(s, ['sum of scores, about −63 %'], { x: 7.6, y: 1.95, w: 1.8, h: 0.55, size: 14, align: 'center', name: 'Risk sum label' })
  text(s, [[{ t: 'Critical: ', b: true }, { t: '1 → 0' }], [{ t: 'High: ', b: true }, { t: '6 → 0' }]], { x: 7.65, y: 2.7, w: 1.75, h: 0.7, size: 14, space: 4, name: 'Bands' })
  text(s, ['Scores are my judgement, not measurements.'], { x: 7.65, y: 3.55, w: 1.75, h: 1.2, size: 14, bold: true, color: RED, name: 'Judgement caution' })

  // ---------- 9. ZAP + sınırlar ----------
  s = newSlide(pres, 'LIGHT', `[~0:50] After my own tests I ran an independent automatic scan, OWASP ZAP, against the fixed lab. About forty-eight thousand requests. Only three alerts, all low or informational, and I explain in the report why I accepted them.\nIt also found two real problems I had missed: a server error when two requests changed the same record at once, and a missing header on the API description. Both fixed (B-13 and B-14 in the report).\nOn the right, honestly, what I did not test: load and denial of service, malicious spreadsheet files, virus scanning of uploads. The scan used only the administrator token. The password hashes were not cracked beyond the demonstration.`)
  title(s, 'Independent check and limits')
  const zap = [['48,437', 'requests in the ZAP active scan'], ['3', 'low or informational alerts, all accepted'], ['2', 'real bugs it found, now fixed']]
  zap.forEach(([n, l], i) => {
    const y = 1.2 + i * 1.22
    box(s, { x: 0.5, y, w: 4.5, h: 1.1, fill: CARD, line: CARDLINE, r: 0.08, name: `ZAP card ${i + 1}` })
    text(s, [n], { x: 0.65, y, w: 1.65, h: 1.1, size: 30, bold: true, color: BLUE, font: HEAD, valign: 'middle', name: `ZAP number ${i + 1}` })
    text(s, [l], { x: 2.35, y, w: 2.5, h: 1.1, size: 14, valign: 'middle', name: `ZAP label ${i + 1}` })
  })
  text(s, ['What I did not test'], { x: 5.4, y: 1.2, w: 4.1, h: 0.4, size: 18, bold: true, font: HEAD, name: 'Limits heading' })
  text(s, ['Load and denial of service', 'Malicious spreadsheet files', 'Virus scanning of uploads', 'Scan used the Admin token only', 'Hashes not cracked beyond the demo'], { x: 5.4, y: 1.7, w: 4.1, h: 2.2, size: 16, bullet: true, space: 6, name: 'Limits list' })
  text(s, ['Open decision: visitors can still create reports.'], { x: 5.4, y: 4.1, w: 4.1, h: 0.7, size: 14, color: MUTED, name: 'Open decision' })

  // ---------- 10. Sonuç ----------
  s = newSlide(pres, 'DARK', `[~0:40] Three things to remember.\nOne: working features and passing tests do not mean the application is secure. Two: every fix was measured again with the same script, so the before and after are comparable. Three: defence in layers: a slow hash, a password policy and a rate limit work together.\nWhat a real deployment still needs: a content-security policy for the web client, keeping the token out of reach of scripts, and a shorter token lifetime.\nThank you. I am happy to answer questions.`)
  title(s, 'Takeaways')
  const take = ['Working features and passing tests do not mean secure.', 'Every fix was measured again with the same script.', 'Defence in layers: slow hash, password policy, rate limit.']
  take.forEach((t, i) => {
    const y = 1.3 + i * 0.95
    box(s, { x: 0.5, y, w: 0.65, h: 0.65, fill: BLUE, oval: true, name: `Number circle ${i + 1}` })
    text(s, [String(i + 1)], { x: 0.5, y, w: 0.65, h: 0.65, size: 20, bold: true, color: WHITE, align: 'center', valign: 'middle', font: HEAD, name: `Number ${i + 1}` })
    text(s, [t], { x: 1.4, y, w: 8.1, h: 0.65, size: 20, color: WHITE, valign: 'middle', name: `Takeaway ${i + 1}` })
  })
  box(s, { x: 0.5, y: 4.2, w: 9, h: 0.75, fill: '1D2E4A', r: 0.08, name: 'Next steps panel' })
  text(s, [[{ t: 'Next for a real deployment', b: true, c: ICE }], [{ t: 'Content-security policy · token out of script reach · shorter token life', c: WHITE }]], { x: 0.7, y: 4.2, w: 8.6, h: 0.75, size: 14, valign: 'middle', name: 'Next steps' })

  await pres.writeFile({ fileName: outFile })
  await stripFolderEntries(outFile)
  console.log('PPTX:', outFile)
  writePreview()
}

// pptxgenjs zip'e boş klasör kayıtları yazar; bulut eşitleme (OneDrive) bunlardan şikayet edebilir. Yalnız dosya kayıtlarıyla yeniden paketle.
async function stripFolderEntries(file) {
  const JSZip = req('jszip')
  const src = await JSZip.loadAsync(fs.readFileSync(file))
  const out = new JSZip()
  for (const [name, entry] of Object.entries(src.files)) {
    if (!entry.dir) out.file(name, await entry.async('nodebuffer'), { createFolders: false })
  }
  fs.writeFileSync(file, await out.generateAsync({ type: 'nodebuffer', compression: 'DEFLATE' }))
}

// ---------- HTML önizleme (aynı yerleşim; yalnız düzen denetimi içindir) ----------
const esc = (t) => t.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
function writePreview() {
  fs.mkdirSync(previewDir, { recursive: true })
  const px = 96
  P.forEach((sl, i) => {
    const bg = sl.layout === 'LIGHT' ? WHITE : INK
    const titleColor = sl.layout === 'LIGHT' ? INK : WHITE
    const parts = []
    for (const e of sl.els) {
      if (e.k === 'title') parts.push(`<div style="position:absolute;left:${0.5 * px}px;top:${0.3 * px}px;width:${9 * px}px;height:${0.75 * px}px;display:flex;align-items:center;font:700 32pt/1.2 ${HEAD};color:#${titleColor}">${esc(e.text)}</div>`)
      else if (e.k === 'box') parts.push(`<div style="position:absolute;left:${e.x * px}px;top:${e.y * px}px;width:${e.w * px}px;height:${e.h * px}px;background:#${e.fill};${e.line ? `border:1px solid #${e.line};box-sizing:border-box;` : ''}border-radius:${e.oval ? '50%' : e.r * px + 'px'}"></div>`)
      else if (e.k === 'img') parts.push(`<img src="data:${e.data}" style="position:absolute;left:${e.x * px}px;top:${e.y * px}px;width:${e.w * px}px;height:${e.h * px}px">`)
      else if (e.k === 'chart') parts.push(`<div style="position:absolute;left:${e.x * px}px;top:${e.y * px}px;width:${e.w * px}px;height:${e.h * px}px;border:1px dashed #999;color:#999;font:12pt Arial;display:flex;align-items:center;justify-content:center">native chart (PowerPoint draws it)</div>`)
      else if (e.k === 'text') {
        const jc = { top: 'flex-start', middle: 'center', bottom: 'flex-end' }[e.valign]
        const ps = e.list.map((p) => {
          const runs = p.map((r) => `<span style="font-family:${r.font ?? e.font};font-size:${r.size ?? e.size}pt;font-weight:${(r.b ?? e.bold) ? 700 : 400};color:#${r.c ?? e.color}">${esc(r.t)}</span>`).join('')
          return `<div style="${e.bullet ? 'display:list-item;list-style:disc;margin-left:14pt;' : ''}margin-bottom:${e.space}pt;line-height:1.2">${runs}</div>`
        }).join('')
        parts.push(`<div style="position:absolute;left:${e.x * px}px;top:${e.y * px}px;width:${e.w * px}px;height:${e.h * px}px;display:flex;flex-direction:column;justify-content:${jc};text-align:${e.align};overflow:visible;outline:1px dotted rgba(255,0,0,.0)">${ps}</div>`)
      }
    }
    if (sl.layout !== 'TITLE') parts.push(`<div style="position:absolute;right:${0.5 * px}px;top:${5.22 * px}px;font:11pt ${BODY};color:#${sl.layout === 'LIGHT' ? MUTED : ICE}">${i + 1}</div>`)
    fs.writeFileSync(path.join(previewDir, `s${String(i + 1).padStart(2, '0')}.html`), `<!doctype html><meta charset="utf-8"><body style="margin:0"><div style="position:relative;width:${10 * px}px;height:${5.625 * px}px;background:#${bg};overflow:hidden">${parts.join('')}</div>`)
  })
  console.log('Önizleme:', previewDir)
}

main().catch((e) => { console.error(e); process.exit(1) })
