import { Link } from 'react-router-dom'
import { ArrowLeft } from 'lucide-react'
import { useTranslation } from 'react-i18next'

// KVKK madde 10 (aydınlatma yükümlülüğü) karşılığı taslak metin — açık rıza değil,
// bilgilendirme amaçlı: bu bir işveren-çalışan iç sistemi olduğu için "sözleşmenin ifası" /
// "veri sorumlusunun meşru menfaati" (madde 5/2) hukuki sebebine dayanıyor, onay kutucuğu
// gerektirmiyor. Kurum adı kasıtlı olarak buraya sabitlenmedi; gerçek kullanımda kurumun
// kendi unvanıyla ve hukuk danışmanının onayıyla güncellenmesi gerekir.
export default function PrivacyNoticePage() {
  const { t } = useTranslation()
  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-2xl space-y-4">
        <Link
          to="/login"
          className="inline-flex items-center gap-1.5 text-sm text-gray-500 hover:text-gray-700 dark:text-gray-400 dark:hover:text-gray-200"
        >
          <ArrowLeft size={16} strokeWidth={2} />
          {t('privacy.back')}
        </Link>

        <div className="space-y-6 rounded-xl border border-gray-200 bg-white p-6 shadow-sm dark:border-gray-800 dark:bg-gray-900">
          <div>
            <h1 className="text-xl font-semibold text-gray-900 dark:text-gray-100">{t('privacy.title')}</h1>
            <p className="mt-1 text-xs text-gray-400 dark:text-gray-500">{t('privacy.subtitle')}</p>
          </div>

          <Section title={t('privacy.controller.title')}>{t('privacy.controller.body')}</Section>

          <Section title={t('privacy.categories.title')}>
            <ul className="list-disc space-y-1 pl-5">
              <li>{t('privacy.categories.identity')}</li>
              <li>{t('privacy.categories.audit')}</li>
            </ul>
          </Section>

          <Section title={t('privacy.purposes.title')}>{t('privacy.purposes.body')}</Section>

          <Section title={t('privacy.legalBasis.title')}>{t('privacy.legalBasis.body')}</Section>

          <Section title={t('privacy.retention.title')}>{t('privacy.retention.body')}</Section>

          <Section title={t('privacy.rights.title')}>{t('privacy.rights.body')}</Section>
        </div>
      </div>
    </div>
  )
}

function Section({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div className="space-y-1.5">
      <h2 className="text-sm font-semibold text-gray-900 dark:text-gray-100">{title}</h2>
      <div className="text-sm leading-relaxed text-gray-600 dark:text-gray-400">{children}</div>
    </div>
  )
}
