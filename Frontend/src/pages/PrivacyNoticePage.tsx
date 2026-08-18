import { Link } from 'react-router-dom'
import { ArrowLeft } from 'lucide-react'

// KVKK madde 10 (aydınlatma yükümlülüğü) karşılığı taslak metin — açık rıza değil,
// bilgilendirme amaçlı: bu bir işveren-çalışan iç sistemi olduğu için "sözleşmenin ifası" /
// "veri sorumlusunun meşru menfaati" (madde 5/2) hukuki sebebine dayanıyor, onay kutucuğu
// gerektirmiyor. Kurum adı kasıtlı olarak buraya sabitlenmedi; gerçek kullanımda kurumun
// kendi unvanıyla ve hukuk danışmanının onayıyla güncellenmesi gerekir.
export default function PrivacyNoticePage() {
  return (
    <div className="min-h-screen bg-gray-50 px-4 py-8 dark:bg-gray-950">
      <div className="mx-auto max-w-2xl space-y-4">
        <Link
          to="/login"
          className="inline-flex items-center gap-1.5 text-sm text-gray-500 hover:text-gray-700 dark:text-gray-400 dark:hover:text-gray-200"
        >
          <ArrowLeft size={16} strokeWidth={2} />
          Giriş sayfasına dön
        </Link>

        <div className="space-y-6 rounded-xl border border-gray-200 bg-white p-6 shadow-sm dark:border-gray-800 dark:bg-gray-900">
          <div>
            <h1 className="text-xl font-semibold text-gray-900 dark:text-gray-100">
              Kişisel Verilerin İşlenmesine İlişkin Aydınlatma Metni
            </h1>
            <p className="mt-1 text-xs text-gray-400 dark:text-gray-500">
              6698 sayılı Kişisel Verilerin Korunması Kanunu ("KVKK") madde 10 uyarınca
            </p>
          </div>

          <Section title="Veri Sorumlusu">
            Bu sistem, çalıştığınız kurum tarafından iç proje ve görev takibi amacıyla
            işletilmektedir. Kurum, verileriniz bakımından KVKK kapsamında "veri sorumlusu"
            sıfatını taşır.
          </Section>

          <Section title="İşlenen Kişisel Veri Kategorileri">
            <ul className="list-disc space-y-1 pl-5">
              <li>Kimlik ve iletişim bilgileri: ad, soyad, e-posta, telefon numarası</li>
              <li>
                İşlem güvenliği ve denetim kayıtları: sisteme giriş bilgileri, yaptığınız
                işlemlerin (görev/proje oluşturma, düzenleme, sonuçlandırma vb.) kim
                tarafından, ne zaman yapıldığına dair kayıtlar
              </li>
            </ul>
          </Section>

          <Section title="İşleme Amaçları">
            Verileriniz; proje ve görev takibinin yürütülmesi, iş süreçlerinin
            planlanması, yetkilendirme ve erişim kontrolünün sağlanması ile işlem
            güvenliğinin ve hesap verebilirliğin (denetim izi) temini amacıyla
            işlenmektedir.
          </Section>

          <Section title="Hukuki Sebep">
            Verileriniz, KVKK madde 5/2 kapsamında "bir sözleşmenin kurulması veya
            ifasıyla doğrudan doğruya ilgili olması" ve "veri sorumlusunun meşru
            menfaati için veri işlenmesinin zorunlu olması" hukuki sebeplerine
            dayanılarak işlenir. Bu, bir işveren-çalışan ilişkisi kapsamında
            işlendiğinden ayrıca açık rızanıza ihtiyaç duyulmamaktadır.
          </Section>

          <Section title="Saklama Süresi">
            Görev/proje içerikleri silindiğinde 30 gün içinde kalıcı olarak
            temizlenir. Hesabınıza ait kimlik/iletişim bilgileri, hesabınız aktif
            olduğu sürece ve ilgili kişi hakları bölümünde açıklanan başvurunuz
            üzerine silinene kadar saklanır. İşlem güvenliği/denetim kayıtları, hesap
            verebilirlik yükümlülüğü gereği daha uzun süre saklanabilir; hesabınız
            silindiğinde bu kayıtlardaki kimlik bilginiz anonim hale getirilir.
          </Section>

          <Section title="İlgili Kişi Hakkınız (KVKK madde 11)">
            KVKK madde 11 uyarınca; verilerinizin işlenip işlenmediğini öğrenme,
            işlenmişse buna ilişkin bilgi talep etme, verilerinizin bir kopyasını
            edinme ve eksiksiz/hukuka aykırı işlendiğini düşünüyorsanız silinmesini
            talep etme haklarına sahipsiniz. Bu talepleri kurumunuzun sistem
            yöneticisine iletebilirsiniz; yönetici verilerinizi dışa aktarabilir veya
            hesabınızı KVKK kapsamında anonimleştirebilir.
          </Section>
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
