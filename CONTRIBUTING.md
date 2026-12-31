# Brawlkin Katkı Rehberi

## Git akışı
- `main`'e doğrudan push yok. Her şey Pull Request ile gider (1 onay).
- Her zaman güncel `main`'den branch aç.
- Branch adları: `feature/...`, `art/...`, `fix/...`, `setup/...`
- Branch'ler kısa ömürlü olsun (1-3 gün). Birleşince sil.
- Commit mesajları İngilizce, kısa ve emir kipinde yazılır
  (örnek: `Add target selection for Tank priority`).
- `Library/`, `Temp/`, `Logs/`, `UserSettings/` commit'lenmez (.gitignore bunları dışarıda bırakır).
- Boş klasörün `.meta` dosyası commit'lenmez. İlk dosya klasöre girince onunla birlikte gider.

## Unity kuralları
- Herkes aynı Unity sürümünü kullanır (`ProjectSettings/ProjectVersion.txt`).
- Aynı sahneyi ya da prefab'ı iki kişi aynı anda düzenlemez.
- Herkes kendi test sahnesinde çalışır: `Battle_Scene` (Sim ve savaş), `Arena_Mockup`
  (görsel ve animasyon), `Scene_UI_Dev` (arayüz). Ana sahneye sadece entegrasyonda,
  tek kişi dokunur.
- Karakter prefab'larını o karakterin görselini yapan kişi düzenler.
- Büyük dosyalar (png, psd, wav, fbx ...) Git LFS ile saklanır.
- Branch değiştirirken Unity'yi kapat.

## Klasör sahipliği
- `Assets/_Game/Sim`: savaş simülasyonu (Can)
- `Assets/_Game/Art`, `Prefabs`, `Editor`, `Scripts/Fx`, `Scripts/Units`: görsel ve animasyon (Aykan)
- `Assets/_Game/UI`: draft ve arayüz (Emre)
- Başkasının klasörüne dokunman gerekirse önce yaz.

## Kod yapısı
- `Brawlkin.Sim` saf C#'tır, `UnityEngine` kullanmaz. İki takım dizilimi ve bir seed alır,
  her tick için olay listesi üretir.
- `Brawlkin.Game` bu olayları okuyup görsel, arayüz ve girdiyi yönetir.
- Sim, Game'i hiç görmez.

## Sim ile görünüm sözleşmesi
Sim her tick'te `SimEvent` listesi üretir (`Assets/_Game/Sim/Event.cs`). Görünüm sadece
bu olayları okur, Sim görselleri bilmez.

- `TargetChanged`: SourceId yeni hedef seçti (TargetId)
- `Attack`: SourceId, TargetId'ye vurdu (Value = hasar, IsCrit = kritik)
- `Splash`: SourceId'nin alan hasarı TargetId'ye isabet etti (Value = hasar)
- `Heal`: SourceId, TargetId'yi iyileştirdi (Value = iyileşen can)
- `Shield`: TargetId kalkan aldı (Value = miktar)
- `Teleport`: TargetId yeni konuma atladı (konum `Unit.Pos`'tan okunur)
- `Death`: TargetId öldü
- `Collapse`: Çöküş hasarı (şimdilik standart savaşta da açık, #12'de mod ayarına dönecek)
- `BattleEnd`: savaş bitti (Value = `BattleOutcome`)

`Event.cs` değişecekse önce herkese haber verilir.

## Sprite kuralları
- Dosya adı: `KarakterAdi_Durum_KareNo` (örnek: `Ninja_Idle_01`)
- Hücre 256x256, ayaklar alt merkez, karakter sağa bakar.
- Durumlar: Idle, Walk, Attack, Hurt, Special, Death (isteğe bağlı: Throw).

## Çalışma akışı

1. Panodan bir görev al, "In Progress"e taşı.
2. GitHub Desktop'ta `main`'e geç, **Pull origin**.
3. Yeni branch aç, adına kendi görevinin issue numarasını yaz.
   Örnek: #9 için `feature/9-draft-ui`, #6 için `art/6-sim-bridge`.
4. Çalış, sık sık commit et. Commit mesajı İngilizce ve kısa olsun.
5. Birlikte yapılan işlerde commit açıklamasına `Co-authored-by` satırı eklenir.
6. Bitince **Push**, sonra PR aç. Açıklamaya kendi issue numaranla `Closes #9`
   gibi bir satır yaz. PR birleşince görev kapanır ve panoda Done'a gider.
7. Başka biri PR'a bakıp onaylar (branch'i açıp Play'e basmak yeterli).
   Sonra **Merge** denir ve branch silinir.
8. `main`'e geçip **Pull origin**, sıradaki görev.

Kurallar:
- PR'ı küçük tut, bir günlük iş kadar.
- Bozuk bir şeyi `main`'e alma, çalıştığını Play'e basıp gör.
