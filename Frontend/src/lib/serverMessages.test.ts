/// <reference types="node" />
import { existsSync, readFileSync, readdirSync } from 'node:fs'
import * as path from 'node:path'
import { afterEach, describe, expect, it } from 'vitest'
import i18n from '../i18n'
import { translateServerMessage } from './serverMessages'

interface TemplateBundle {
  messages: Record<string, string>
  changes: Record<string, string>
  fragments: Record<string, string>
}

type Tree = { serverMessages: TemplateBundle }

const trFiles = import.meta.glob('../i18n/locales/tr/serverMessages.json', { eager: true }) as Record<
  string,
  { default: Tree }
>
const tr = Object.values(trFiles)[0].default.serverMessages

interface Sample {
  key: string
  input: string
  expected: string
}

const MESSAGE_SAMPLES: Sample[] = [
  {
    key: 'taskAssignedRoutine',
    input: `"Yıl Sonu Raporu" günlük görevine atandınız.`,
    expected: `You were assigned to the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'taskAssignedTask',
    input: `"Bütçe Planı" görevine atandınız.`,
    expected: `You were assigned to the task "Bütçe Planı".`,
  },
  {
    key: 'taskEditGrantedRoutine',
    input: `"Yıl Sonu Raporu" günlük görevinde düzenleme yetkisi verildi.`,
    expected: `You were given edit permission on the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'taskEditGrantedTask',
    input: `"Bütçe Planı" görevinde düzenleme yetkisi verildi.`,
    expected: `You were given edit permission on the task "Bütçe Planı".`,
  },
  {
    key: 'taskCreatedRoutine',
    input: `"Yıl Sonu Raporu" günlük görevini oluşturdu.`,
    expected: `Created the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'taskCreatedTask',
    input: `"Bütçe Planı" görevini oluşturdu.`,
    expected: `Created the task "Bütçe Planı".`,
  },
  {
    key: 'subprojectAdded',
    input: `"Ana Proje" projesine yeni bir alt proje eklendi: "Alt Aşama"`,
    expected: `A new subproject was added to the project "Ana Proje": "Alt Aşama"`,
  },
  {
    key: 'taskDeletedRoutine',
    input: `"Yıl Sonu Raporu" günlük görevini sildi.`,
    expected: `Deleted the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'taskDeletedTask',
    input: `"Bütçe Planı" görevini sildi.`,
    expected: `Deleted the task "Bütçe Planı".`,
  },
  {
    key: 'taskChangesRoutine',
    input: `"Yıl Sonu Raporu" günlük görevinde şunları değiştirdi: Başlık: "Eski" → "Yeni"; Açıklama güncellendi.`,
    expected: `Changed the following in the daily task "Yıl Sonu Raporu": Title: "Eski" → "Yeni"; Description updated.`,
  },
  {
    key: 'taskChangesTask',
    input: `"Bütçe Planı" görevinde şunları değiştirdi: Öncelik: "Dusuk" → "Yuksek".`,
    expected: `Changed the following in the task "Bütçe Planı": Priority: "Low" → "High".`,
  },
  {
    key: 'taskEditorsUpdated',
    input: `"Bütçe Planı" görevinin düzenleme yetkilerini güncelledi.`,
    expected: `Updated the edit permissions of the task "Bütçe Planı".`,
  },
  {
    key: 'taskResponsibilityAction',
    input: `"Yıl Sonu Raporu" günlük işindeki kendi sorumluluğunu sonuçlandırdı.`,
    expected: `Completed their own responsibility in the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'taskAllResolvedRoutine',
    input: `"Yıl Sonu Raporu" günlük işi tüm sorumlular tarafından sonuçlandırıldı.`,
    expected: `The daily task "Yıl Sonu Raporu" was completed by all assignees.`,
  },
  {
    key: 'taskForceResolvedRoutine',
    input: `"Yıl Sonu Raporu" günlük işi zorla sonuçlandırıldı.`,
    expected: `The daily task "Yıl Sonu Raporu" was force-completed.`,
  },
  {
    key: 'taskForceResolvedBy',
    input: `"Yıl Sonu Raporu" günlük işini zorla sonuçlandırdı.`,
    expected: `Force-completed the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'taskForceReopenedRoutine',
    input: `"Yıl Sonu Raporu" günlük işi zorla yeniden açıldı.`,
    expected: `The daily task "Yıl Sonu Raporu" was force-reopened.`,
  },
  {
    key: 'taskForceReopenedBy',
    input: `"Yıl Sonu Raporu" günlük işini zorla yeniden açtı.`,
    expected: `Force-reopened the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'workLogAssignmentAdded',
    input: `"Yıl Sonu Raporu" günlük görevine yeni bir görevlendirme eklendi: "Haftalık sayım"`,
    expected: `A new assignment was added to the daily task "Yıl Sonu Raporu": "Haftalık sayım"`,
  },
  {
    key: 'workLogCreated',
    input: `"Yıl Sonu Raporu" günlük görevine yeni bir kayıt ekledi: "Haftalık sayım".`,
    expected: `Added a new record to the daily task "Yıl Sonu Raporu": "Haftalık sayım".`,
  },
  {
    key: 'workLogUpdated',
    input: `"Yıl Sonu Raporu" günlük görevindeki "Eski not" kaydını "Yeni not" olarak güncelledi.`,
    expected: `Updated the record "Eski not" to "Yeni not" in the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'workLogResponsibilityAction',
    input: `"Yıl Sonu Raporu" günlük görevindeki "Haftalık sayım" kaydındaki kendi sorumluluğunu yeniden açtı.`,
    expected: `Reopened their own responsibility for the "Haftalık sayım" record in the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'workLogAllResolved',
    input: `"Yıl Sonu Raporu" günlük görevinde "Haftalık sayım" kaydı tüm sorumlular tarafından sonuçlandırıldı.`,
    expected: `The "Haftalık sayım" record in the daily task "Yıl Sonu Raporu" was completed by all assignees.`,
  },
  {
    key: 'workLogForceResolved',
    input: `"Yıl Sonu Raporu" günlük görevinde "Haftalık sayım" kaydı zorla sonuçlandırıldı.`,
    expected: `The "Haftalık sayım" record in the daily task "Yıl Sonu Raporu" was force-completed.`,
  },
  {
    key: 'workLogForceResolvedBy',
    input: `"Yıl Sonu Raporu" günlük görevindeki "Haftalık sayım" kaydını zorla sonuçlandırdı.`,
    expected: `Force-completed the "Haftalık sayım" record in the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'workLogForceReopened',
    input: `"Yıl Sonu Raporu" günlük görevinde "Haftalık sayım" kaydı zorla yeniden açıldı.`,
    expected: `The "Haftalık sayım" record in the daily task "Yıl Sonu Raporu" was force-reopened.`,
  },
  {
    key: 'workLogForceReopenedBy',
    input: `"Yıl Sonu Raporu" günlük görevindeki "Haftalık sayım" kaydını zorla yeniden açtı.`,
    expected: `Force-reopened the "Haftalık sayım" record in the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'workLogDeleted',
    input: `"Yıl Sonu Raporu" günlük görevindeki "Haftalık sayım" kaydını sildi.`,
    expected: `Deleted the "Haftalık sayım" record in the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'logNoteAdded',
    input: `"Yıl Sonu Raporu" günlük görevine not ekledi: "Kontrol edildi".`,
    expected: `Added a note to the daily task "Yıl Sonu Raporu": "Kontrol edildi".`,
  },
  {
    key: 'logNoteUpdated',
    input: `"Yıl Sonu Raporu" günlük görevindeki notunu güncelledi.`,
    expected: `Updated their note on the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'logNoteDeleted',
    input: `"Yıl Sonu Raporu" günlük görevindeki notunu sildi.`,
    expected: `Deleted their note on the daily task "Yıl Sonu Raporu".`,
  },
  {
    key: 'tableRenamed',
    input: `"Mali Tablo" tablosunun adını "Eski" → "Yeni" olarak değiştirdi.`,
    expected: `Renamed the table "Mali Tablo" from "Eski" to "Yeni".`,
  },
  {
    key: 'subTableRenamed',
    input: `"Mali Tablo" tablosundaki bir alt tablonun adını "Eski" → "Yeni" olarak değiştirdi.`,
    expected: `Renamed a sub-table in the table "Mali Tablo" from "Eski" to "Yeni".`,
  },
  {
    key: 'tableDeleted',
    input: `"Mali Tablo" tablosunu sildi.`,
    expected: `Deleted the table "Mali Tablo".`,
  },
  {
    key: 'subTableDeleted',
    input: `"Mali Tablo" tablosundaki bir alt tabloyu sildi.`,
    expected: `Deleted a sub-table in the table "Mali Tablo".`,
  },
  {
    key: 'columnAdded',
    input: `"Mali Tablo" tablosuna "Tutar" sütununu ekledi.`,
    expected: `Added the column "Tutar" to the table "Mali Tablo".`,
  },
  {
    key: 'subTableColumnAdded',
    input: `"Mali Tablo" tablosundaki alt tabloya "Tutar" sütununu ekledi.`,
    expected: `Added the column "Tutar" to the sub-table in the table "Mali Tablo".`,
  },
  {
    key: 'columnRenamed',
    input: `"Mali Tablo" tablosunda "Eski" sütununu "Yeni" olarak yeniden adlandırdı.`,
    expected: `Renamed the column "Eski" to "Yeni" in the table "Mali Tablo".`,
  },
  {
    key: 'columnColorChanged',
    input: `"Mali Tablo" tablosunda "Tutar" sütununun rengini "Kırmızı" → "Yeşil" olarak değiştirdi.`,
    expected: `Changed the color of the column "Tutar" in the table "Mali Tablo" from "Kırmızı" to "Yeşil".`,
  },
  {
    key: 'columnDeleted',
    input: `"Mali Tablo" tablosundan "Tutar" sütununu sildi.`,
    expected: `Deleted the column "Tutar" from the table "Mali Tablo".`,
  },
  {
    key: 'rowAdded',
    input: `"Mali Tablo" tablosuna yeni satır ekledi.`,
    expected: `Added a new row to the table "Mali Tablo".`,
  },
  {
    key: 'subTableRowAdded',
    input: `"Mali Tablo" tablosundaki alt tabloya yeni satır ekledi.`,
    expected: `Added a new row to the sub-table in the table "Mali Tablo".`,
  },
  {
    key: 'rowDeleted',
    input: `"Mali Tablo" tablosundan bir satırı sildi.`,
    expected: `Deleted a row from the table "Mali Tablo".`,
  },
  {
    key: 'rowColorChanged',
    input: `"Mali Tablo" tablosunda bir satırın rengini "Kırmızı" → "Yeşil" olarak değiştirdi.`,
    expected: `Changed the color of a row in the table "Mali Tablo" from "Kırmızı" to "Yeşil".`,
  },
  {
    key: 'cellChanged',
    input: `"Mali Tablo" tablosunda "Tutar" hücresi "(boş)" → "120" olarak değiştirildi.`,
    expected: `The cell "Tutar" in the table "Mali Tablo" was changed from "(empty)" to "120".`,
  },
  {
    key: 'cellColorChanged',
    input: `"Mali Tablo" tablosunda "Tutar" hücresinin rengini "Kırmızı" → "Yeşil" olarak değiştirdi.`,
    expected: `Changed the color of the cell "Tutar" in the table "Mali Tablo" from "Kırmızı" to "Yeşil".`,
  },
  {
    key: 'cellTagAdded',
    input: `"Mali Tablo" tablosunda "Tutar" hücresine "Acil" etiketini ekledi.`,
    expected: `Added the tag "Acil" to the cell "Tutar" in the table "Mali Tablo".`,
  },
  {
    key: 'cellTagRemoved',
    input: `"Mali Tablo" tablosunda "Tutar" hücresinden "Acil" etiketini kaldırdı.`,
    expected: `Removed the tag "Acil" from the cell "Tutar" in the table "Mali Tablo".`,
  },
  {
    key: 'tableUndone',
    input: `"Mali Tablo" tablosunu önceki bir haline geri aldı (undo).`,
    expected: `Reverted the table "Mali Tablo" to a previous state (undo).`,
  },
  {
    key: 'tableImported',
    input: `"Mali Tablo" tablosunu Excel dosyasından içe aktardı ("veri.xlsx").`,
    expected: `Imported the table "Mali Tablo" from an Excel file ("veri.xlsx").`,
  },
  {
    key: 'tableExported',
    input: `"Mali Tablo" tablosunu Excel olarak dışa aktardı ("veri.xlsx").`,
    expected: `Exported the table "Mali Tablo" as Excel ("veri.xlsx").`,
  },
  {
    key: 'subTableUndone',
    input: `"Mali Tablo" tablosundaki alt tabloyu önceki bir haline geri aldı (undo).`,
    expected: `Reverted the sub-table in the table "Mali Tablo" to a previous state (undo).`,
  },
  {
    key: 'reportCreated',
    input: `"Mali Tablo" için rapor oluşturdu.`,
    expected: `Created a report for "Mali Tablo".`,
  },
  {
    key: 'temporaryPermissionExpired',
    input: `Geçici yetkinizin süresi doldu, rolünüz tekrar "Tam Yetki" oldu.`,
    expected: `Your temporary permission has expired; your role is "Full access" again.`,
  },
  {
    key: 'userCreated',
    input: `ayse@example.com için yeni kullanıcı hesabı oluşturdu.`,
    expected: `Created a new user account for ayse@example.com.`,
  },
  {
    key: 'roleUpdated',
    input: `Yetki seviyeniz "Çalışma Yetkisi" olarak güncellendi.`,
    expected: `Your permission level was updated to "Work access".`,
  },
  {
    key: 'temporaryPermissionGranted',
    input: `Yetki seviyeniz geçici olarak "Ziyaretçi" yapıldı, 31.12.2026 18:00 (UTC) tarihine kadar geçerli.`,
    expected: `Your permission level was temporarily set to "Visitor", valid until 31.12.2026 18:00 (UTC).`,
  },
  {
    key: 'temporaryPermissionCancelled',
    input: `Geçici yetkiniz sona erdirildi, rolünüz "Admin" olarak geri alındı.`,
    expected: `Your temporary permission was cancelled; your role was reverted to "Admin".`,
  },
  {
    key: 'userDataErased',
    input: `'Ali Veli' adlı kullanıcının kişisel verileri KVKK kapsamında silindi.`,
    expected: `The personal data of the user 'Ali Veli' was deleted under KVKK.`,
  },
  {
    key: 'passwordChanged',
    input: `Hesap parolasını değiştirdi.`,
    expected: `Changed their account password.`,
  },
  {
    key: 'trashRoutineTask',
    input: `Günlük görev`,
    expected: `Daily task`,
  },
  {
    key: 'trashSubproject',
    input: `Alt proje`,
    expected: `Subproject`,
  },
  {
    key: 'trashProject',
    input: `Proje`,
    expected: `Project`,
  },
  {
    key: 'trashCustomTableDefault',
    input: `Özel Tablo`,
    expected: `Custom table`,
  },
  {
    key: 'trashSubTableDefault',
    input: `Alt Tablo`,
    expected: `Sub-table`,
  },
  {
    key: 'trashWorkLogSubtitle',
    input: `İş akışı kaydı · "Yıl Sonu Raporu"`,
    expected: `Work log entry · "Yıl Sonu Raporu"`,
  },
  {
    key: 'trashTaskTableSubtitle',
    input: `Görev tablosu · "Mali Tablo"`,
    expected: `Task table · "Mali Tablo"`,
  },
  {
    key: 'trashTaskNoteSubtitle',
    input: `Görev notu · "Yıl Sonu Raporu"`,
    expected: `Task note · "Yıl Sonu Raporu"`,
  },
  {
    key: 'trashWorkLogNoteSubtitle',
    input: `İş akışı notu · "Yıl Sonu Raporu"`,
    expected: `Work log note · "Yıl Sonu Raporu"`,
  },
]

describe('translateServerMessage', () => {
  afterEach(async () => {
    await i18n.changeLanguage('en')
  })

  for (const { key, input, expected } of MESSAGE_SAMPLES) {
    it(`translates ${key} in English`, async () => {
      await i18n.changeLanguage('en')
      expect(translateServerMessage(input)).toBe(expected)
    })
  }

  it('has a sample for every message template', () => {
    expect(new Set(MESSAGE_SAMPLES.map((sample) => sample.key))).toEqual(new Set(Object.keys(tr.messages)))
  })

  it('keeps the message unchanged in Turkish', async () => {
    await i18n.changeLanguage('tr')
    const input = `"Yıl Sonu Raporu" günlük görevinde şunları değiştirdi: Başlık: "Eski" → "Yeni"; Açıklama güncellendi.`
    expect(translateServerMessage(input)).toBe(input)
  })

  it('keeps quotes and special characters in the title', async () => {
    const title = `Rapor "2026" — özel/karakter`
    const input = `"${title}" günlük görevine atandınız (özel — sadece seçilenler görebilir).`
    expect(translateServerMessage(input)).toBe(
      `You were assigned to the daily task "${title}" (private — only selected people can see it).`,
    )
  })

  it('handles an empty suffix and a filled suffix with the same template', async () => {
    expect(translateServerMessage(`"Mali Tablo" tablosunda "Tutar" hücresi "10" → "20" olarak değiştirildi.`)).toBe(
      `The cell "Tutar" in the table "Mali Tablo" was changed from "10" to "20".`,
    )
    expect(
      translateServerMessage(`"Mali Tablo" tablosunda (alt tablo) "Tutar" hücresi "10" → "20" olarak değiştirildi.`),
    ).toBe(`The cell "Tutar" in the table "Mali Tablo" (sub-table) was changed from "10" to "20".`)
    expect(translateServerMessage(`"Mali Tablo" tablosunu Excel dosyasından içe aktardı.`)).toBe(
      `Imported the table "Mali Tablo" from an Excel file.`,
    )
    expect(
      translateServerMessage(`"Rapor" günlük görevine atandınız (özel — sadece seçilenler görebilir).`),
    ).toBe(`You were assigned to the daily task "Rapor" (private — only selected people can see it).`)
  })

  it('translates every change entry and keeps the ; separator', async () => {
    const input =
      `"X" günlük görevinde şunları değiştirdi: ` +
      `Başlık: "Eski" → "Yeni"; Durum: "Açık" → "Kapalı"; Öncelik: "Dusuk" → "Yuksek"; ` +
      `Başlangıç Tarihi: "(yok)" → "2026-01-05"; Bitiş Tarihi: "2026-01-10" → "(yok)"; ` +
      `Açıklama güncellendi; Görev tanımı güncellendi; Talep eden değişti; Sorumlular: "(yok)" → "Ali Veli".`
    expect(translateServerMessage(input)).toBe(
      `Changed the following in the daily task "X": ` +
        `Title: "Eski" → "Yeni"; Status: "Açık" → "Kapalı"; Priority: "Low" → "High"; ` +
        `Start date: "(none)" → "2026-01-05"; End date: "2026-01-10" → "(none)"; ` +
        `Description updated; Task definition updated; Requester changed; Assignees: "(none)" → "Ali Veli".`,
    )
  })

  it('leaves an unrecognized change entry as is', async () => {
    const input = `"X" görevinde şunları değiştirdi: Bilinmeyen değişiklik; Açıklama güncellendi.`
    expect(translateServerMessage(input)).toBe(
      `Changed the following in the task "X": Bilinmeyen değişiklik; Description updated.`,
    )
  })

  it('translates role names and (boş)', async () => {
    expect(translateServerMessage(`Geçici yetkinizin süresi doldu, rolünüz tekrar "Tam Yetki" oldu.`)).toBe(
      `Your temporary permission has expired; your role is "Full access" again.`,
    )
    expect(translateServerMessage(`"Mali Tablo" tablosunda "Tutar" hücresi "(boş)" → "120" olarak değiştirildi.`)).toBe(
      `The cell "Tutar" in the table "Mali Tablo" was changed from "(empty)" to "120".`,
    )
  })

  it('returns an unknown sentence unchanged', async () => {
    expect(translateServerMessage('Bu bilinen bir sunucu cümlesi değil.')).toBe(
      'Bu bilinen bir sunucu cümlesi değil.',
    )
    expect(translateServerMessage('')).toBe('')
  })
})

function backendSource(): string {
  const candidates = [
    path.resolve(process.cwd(), '../Backend/Modules'),
    path.resolve(process.cwd(), 'Backend/Modules'),
  ]
  const root = candidates.find((candidate) => existsSync(candidate))
  if (!root) throw new Error('Backend/Modules folder not found from the test working directory')

  const collect = (dir: string): string[] =>
    readdirSync(dir, { withFileTypes: true }).flatMap((entry) => {
      const full = path.join(dir, entry.name)
      if (entry.isDirectory()) return collect(full)
      return entry.name.endsWith('.cs') ? [full] : []
    })

  const source = collect(root)
    .map((file) => readFileSync(file, 'utf8'))
    .join('\n')
    .replace(/\\"/g, '"')

  // TasksService builds a few sentences with a local itemLabel variable ("günlük görev" /
  // "görev", "günlük görevi" / "görevi"), while our templates spell each variant out.
  // Expand those values in a copy so the fixed parts of the expanded templates can match.
  const itemLabelValues = new Set<string>()
  for (const match of source.matchAll(/itemLabel\s*=\s*task\.IsRoutine\s*\?\s*"([^"]+)"\s*:\s*"([^"]+)"/g)) {
    itemLabelValues.add(match[1])
    itemLabelValues.add(match[2])
  }
  const expanded = [...itemLabelValues].map((label) => source.replaceAll('{itemLabel}', label))
  return [source, ...expanded].join('\n')
}

function fixedParts(template: string): string[] {
  return template.split(/\{\{\s*\w+\s*\}\}/).filter((part) => part.length >= 6)
}

describe('server message templates stay in sync with the backend', () => {
  const source = backendSource()

  for (const section of ['messages', 'changes'] as const) {
    it(`${section}: every fixed part (6+ chars) still exists in Backend/Modules`, () => {
      const missing: string[] = []
      for (const [key, template] of Object.entries(tr[section])) {
        for (const part of fixedParts(template)) {
          if (!source.includes(part)) missing.push(`${section}.${key}: ${JSON.stringify(part)}`)
        }
      }
      expect(missing).toEqual([])
    })
  }
})
