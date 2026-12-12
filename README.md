# Liman ve Gemi Yönetim Sistemi

PostgreSQL (Database-First) ve C# Windows Forms ile geliştirilmiş veritabanı dersi projesi.

## Klasör Yapısı
- `database/` : Veritabanını verileriyle oluşturan SQL betiği
- `src/`      : C# Windows Forms uygulaması (Visual Studio)
- `docs/`     : ER diyagramı ve rapor

## Kurulum
1. PostgreSQL'de `liman_test` adlı boş bir veritabanı oluşturun.
2. `database/` klasöründeki betiği bu veritabanında çalıştırın.
3. `src/` klasöründeki çözümü Visual Studio ile açın.
4. `Form1.cs` içindeki bağlantı cümlesinde kendi PostgreSQL şifrenizi yazın:
   `Host=localhost;Port=5432;Database=liman_test;Username=postgres;Password=<sifreniz>`
5. Projeyi çalıştırın (F5). Npgsql paketi NuGet ile otomatik yüklenir.
