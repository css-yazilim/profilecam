# ProfilCAM

CNC profil işleme makineleri için Windows masaüstü CAM yazılımı. CAM, makineden bağımsız bir
**ara format** (olay akışı JSON) üretir; her kontrolcü için ayrı yazılan post-processor bu dosyayı
okuyup NC kodunu yazar.

> Durum: **1. adım — proje iskeleti.** Sırada 3D görünüm, işlem ağacı, mengene yerleşimi ve simülasyon var.

## Yapı

| Proje | Hedef | İçerik |
|---|---|---|
| `src/ProfilCam.Interchange` | net8.0 | Ara format: olay türleri, sürüm kontrolü, okuyucu/yazıcı. Post yazanlar yalnızca bunu kullanır. |
| `src/ProfilCam.Core` | net8.0 | Veri modeli (profil, parça, işlem, mengene, makine), doğrulama, proje dosyası, program üretici. |
| `src/ProfilCam.Post.Test` | net8.0 | `profilcam-post-test` CLI: ara formatı okuyup Fanuc G-code yazan örnek post. |
| `src/ProfilCam.App` | net8.0-windows | WPF kabuk: proje aç/kaydet, işlem ağacı, doğrulama, ara format dışa aktarımı. |
| `tests/ProfilCam.Tests` | net8.0 | xUnit testleri (üretici, format, post, proje dosyası). |
| `samples/` | | Örnek proje, ara format ve test postu çıktısı (`ornek_garnet.nc` ile aynı iş). |
| `docs/ara-format.md` | | Ara format sözleşmesi. |

Bağımlılık yönü: `App → Core → Interchange ← Post.Test`. Post CAM çekirdeğini bilmez.

## Veri akışı

```
proje (.pcam.json) ──ProgramGenerator──▶ ara format (.pcev.json) ──post──▶ NC (.nc)
```

- **Proje**: makine tanımı (yüzey A/C açıları, mengeneler, takımlar, post parametreleri), profiller, iş → bar → parça → işlem.
- **İşlemler (şimdilik)**: delik (dairesel interpolasyon), kanal, testere baş/son kesimi. Konumlar yüzeyin yerel koordinatlarında.
- **Ara format**: bkz. [docs/ara-format.md](docs/ara-format.md). Sürüm `1.1`.
- **Müşteri parametreleri** (makro, `#` değişkenleri, Z-güvenli, park): CAM hesaplamaz, olduğu gibi post'a taşır.

## Derleme ve çalıştırma

.NET 8 SDK gerekir.

```powershell
dotnet build
dotnet test
dotnet run --project src/ProfilCam.Post.Test -- samples/ornek_garnet.pcev.json -o program.nc
dotnet run --project src/ProfilCam.App          # yalnızca Windows
```

Linux/macOS'ta WPF projesi derlenir (`EnableWindowsTargeting`) ama çalışmaz.

Örnek dosyaları yeniden üretmek için: `PROFILCAM_UPDATE_GOLDEN=1 dotnet test` (PowerShell: `$env:PROFILCAM_UPDATE_GOLDEN=1; dotnet test`).

## Test postu ile gerçek post

`ProfilCam.Post.Test` yalnızca formatın uçtan uca çalıştığını gösterir ve gerçek post için örnek olur.
Makineye gönderilecek kod üretmez: ön konumun X/Y'sini (pivot ve takım boyu ile) hesaplamaz, deliği
artımlı değil mutlak modda yazar.
