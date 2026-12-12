using Npgsql;
using System.Data;
using System.Globalization;
using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Npgsql;

namespace LimanYonetimSistemi
{
    public partial class Form1 : Form
    {
        private readonly string connStr =
            "Host=localhost;Port=5432;Database=liman_test;Username=postgres;Password=postgres";

        private TabControl tabControl;

        // Sekme 1: Gemiler (Arama, Ekleme, Guncelleme, Silme + Total/Disjoint Kalitim)
        private DataGridView dgvGemiler;
        private TextBox txtGemiAra, txtImo, txtGemiAdi, txtGroston, txtUzunluk, txtYapimYili, txtAltOzellik1, txtAltOzellik2;
        private ComboBox cmbGemiTuru, cmbUlke, cmbSirket;
        private Label lblAlt1, lblAlt2;

        // Sekme 2: Seferler (Arama, Ekleme, Guncelleme, Silme)
        private DataGridView dgvSeferler;
        private TextBox txtSeferAra;
        private ComboBox cmbSeferGemi, cmbSeferKaptan, cmbCikisLiman, cmbVarisLiman, cmbSeferDurum;
        private DateTimePicker dtpPlanlananVaris;

        // Sekme 3: Yanasma & Fatura (3 Sakli Yordam + 2 Fonksiyon)
        private DataGridView dgvYanasmalar, dgvFaturalar, dgvBosRihtimlar;
        private ComboBox cmbYanasmaSefer, cmbYanasmaRihtim, cmbSorguLiman;
        private Label lblYanasmaToplam;

        // Sekme 4: Hizmet & Manifesto (Tetikleyici Dogrulama)
        private DataGridView dgvAlinanHizmetler, dgvManifesto;
        private ComboBox cmbHizmetYanasma, cmbHizmetTur, cmbManSefer, cmbManKonteyner, cmbManIslem;
        private TextBox txtHizmetMiktar;

        // Sekme 5: Denetim Loglari & Kaptan Istatistik (1 Fonksiyon + Log Tetikleyicileri)
        private DataGridView dgvLoglar;
        private ComboBox cmbIstatistikKaptan;
        private Label lblKaptanSonuc;

        public Form1()
        {
            InitializeComponent();
            ArayuzuOlustur();
            this.Load += (s, e) => TumVerileriYenile();
        }

        private void ArayuzuOlustur()
        {
            this.Text = "BSM 211 - Liman ve Gemi Yönetim Sistemi (PostgreSQL Database-First)";
            this.Size = new Size(1380, 820);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9.5F);

            tabControl = new TabControl { Dock = DockStyle.Fill, Multiline = true };
            this.Controls.Add(tabControl);

            Sekme1_GemilerOlustur();
            Sekme2_SeferlerOlustur();
            Sekme3_YanasmaFaturaOlustur();
            Sekme4_HizmetManifestoOlustur();
            Sekme5_LogIstatistikOlustur();
        }

        // =====================================================================
        // YARDIMCI ARAYUZ OLUSTURUCULAR (Cakisma ve Kirpilmayi Onler)
        // =====================================================================
        private FlowLayoutPanel SatirPaneliOlustur()
        {
            return new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Padding = new Padding(6, 4, 6, 4)
            };
        }

        private Label EtiketOlustur(string metin, bool kalin = false, Color? renk = null)
        {
            return new Label
            {
                Text = metin,
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, kalin ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = renk ?? Color.Black,
                Margin = new Padding(6, 7, 3, 3)
            };
        }

        private Button ButonOlustur(string metin, Color? arkaPlan = null, Color? yaziRengi = null)
        {
            var btn = new Button
            {
                Text = metin,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10, 4, 10, 4),
                Margin = new Padding(6, 3, 6, 3),
                FlatStyle = FlatStyle.Standard
            };
            if (arkaPlan.HasValue) btn.BackColor = arkaPlan.Value;
            if (yaziRengi.HasValue) btn.ForeColor = yaziRengi.Value;
            return btn;
        }

        // =====================================================================
        // SEKME 1: GEMILER (ARAMA, EKLEME, GUNCELLEME, SILME + KALITIM)
        // =====================================================================
        private void Sekme1_GemilerOlustur()
        {
            var tab = new TabPage("1. Gemiler (Arama / CRUD / Kalıtım)");
            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 245 };
            var pnlTop = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(6), BackColor = Color.WhiteSmoke };

            var rowButonlar = SatirPaneliOlustur();
            var btnEkle = ButonOlustur("Ekle (Kalıtım Transaction)", Color.SeaGreen, Color.White);
            btnEkle.Click += BtnGemiEkle_Click;
            var btnGuncelle = ButonOlustur("Seçili Gemiyi Güncelle", Color.Goldenrod, Color.White);
            btnGuncelle.Click += BtnGemiGuncelle_Click;
            var btnSil = ButonOlustur("Seçili Gemiyi Sil", Color.IndianRed, Color.White);
            btnSil.Click += BtnGemiSil_Click;
            var btnKalitimHataTest = ButonOlustur("Kalıtım İhlal Testi (TOTAL)", Color.DarkOrange, Color.White);
            btnKalitimHataTest.Click += BtnKalitimHataTest_Click;
            rowButonlar.Controls.AddRange(new Control[] { btnEkle, btnGuncelle, btnSil, btnKalitimHataTest });

            var rowAltSinif = SatirPaneliOlustur();
            lblAlt1 = EtiketOlustur("TEU Kapasitesi:", true, Color.DarkBlue);
            txtAltOzellik1 = new TextBox { Width = 120, Text = "10000", Margin = new Padding(3, 4, 12, 3) };
            lblAlt2 = EtiketOlustur("Vinç Sayısı:", true, Color.DarkBlue);
            txtAltOzellik2 = new TextBox { Width = 120, Text = "4", Margin = new Padding(3, 4, 12, 3) };
            rowAltSinif.Controls.AddRange(new Control[] { lblAlt1, txtAltOzellik1, lblAlt2, txtAltOzellik2 });

            var rowBilgi2 = SatirPaneliOlustur();
            cmbSirket = new ComboBox { Width = 230, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 12, 3) };
            txtGroston = new TextBox { Width = 100, Text = "85000", Margin = new Padding(3, 4, 12, 3) };
            txtUzunluk = new TextBox { Width = 90, Text = "290", Margin = new Padding(3, 4, 12, 3) };
            txtYapimYili = new TextBox { Width = 80, Text = "2020", Margin = new Padding(3, 4, 12, 3) };
            rowBilgi2.Controls.AddRange(new Control[] {
                EtiketOlustur("Şirket:"), cmbSirket,
                EtiketOlustur("Groston:"), txtGroston,
                EtiketOlustur("Uzunluk (m):"), txtUzunluk,
                EtiketOlustur("Yapım Yılı:"), txtYapimYili
            });

            var rowBilgi1 = SatirPaneliOlustur();
            txtImo = new TextBox { Width = 140, Margin = new Padding(3, 4, 12, 3) };
            txtGemiAdi = new TextBox { Width = 190, Margin = new Padding(3, 4, 12, 3) };
            cmbGemiTuru = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 12, 3) };
            cmbGemiTuru.Items.AddRange(new object[] { "Konteyner", "Tanker", "Yolcu" });
            cmbGemiTuru.SelectedIndex = 0;
            cmbGemiTuru.SelectedIndexChanged += (s, e) => AltTurAlanlariniGuncelle();
            cmbUlke = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 12, 3) };
            rowBilgi1.Controls.AddRange(new Control[] {
                EtiketOlustur("IMO No:"), txtImo,
                EtiketOlustur("Gemi Adı:"), txtGemiAdi,
                EtiketOlustur("Gemi Türü:"), cmbGemiTuru,
                EtiketOlustur("Ülke:"), cmbUlke
            });

            var rowArama = SatirPaneliOlustur();
            txtGemiAra = new TextBox { Width = 250, Margin = new Padding(4, 5, 6, 3) };
            var btnAra = ButonOlustur("Ara", Color.SteelBlue, Color.White);
            btnAra.Click += (s, e) => GemileriListele(txtGemiAra.Text.Trim());
            var btnTumunuGoster = ButonOlustur("Tümünü Listele");
            btnTumunuGoster.Click += (s, e) => { txtGemiAra.Clear(); GemileriListele(""); };
            rowArama.Controls.AddRange(new Control[] {
                EtiketOlustur("Gemi Ara (Ad / IMO / Tür):", true),
                txtGemiAra, btnAra, btnTumunuGoster
            });

            pnlTop.Controls.AddRange(new Control[] { rowButonlar, rowAltSinif, rowBilgi2, rowBilgi1, rowArama });

            dgvGemiler = GridOlustur();
            dgvGemiler.SelectionChanged += (s, e) =>
            {
                if (dgvGemiler.CurrentRow != null && dgvGemiler.CurrentRow.Cells["gemi_adi"].Value != null)
                {
                    txtImo.Text = dgvGemiler.CurrentRow.Cells["imo_no"].Value.ToString();
                    txtGemiAdi.Text = dgvGemiler.CurrentRow.Cells["gemi_adi"].Value.ToString();
                    txtGroston.Text = dgvGemiler.CurrentRow.Cells["groston"].Value.ToString();
                    txtUzunluk.Text = dgvGemiler.CurrentRow.Cells["uzunluk_m"].Value.ToString();
                    txtYapimYili.Text = dgvGemiler.CurrentRow.Cells["yapim_yili"].Value.ToString();
                }
            };

            split.Panel1.Controls.Add(pnlTop);
            split.Panel2.Controls.Add(dgvGemiler);
            tab.Controls.Add(split);
            tabControl.TabPages.Add(tab);
        }

        private void GemileriListele(string aramaMetni)
        {
            using (var conn = new NpgsqlConnection(connStr))
            {
                string sql = @"SELECT g.gemi_id, g.imo_no, g.gemi_adi, g.gemi_turu, u.ulke_adi, s.sirket_adi,
                                      g.groston, g.uzunluk_m, g.yapim_yili,
                                      kg.teu_kapasitesi, tg.sivi_kapasite_m3, yg.yolcu_kapasitesi
                               FROM Gemi g
                               JOIN Ulke u ON u.ulke_id = g.ulke_id
                               JOIN DenizcilikSirketi s ON s.sirket_id = g.sirket_id
                               LEFT JOIN KonteynerGemisi kg ON kg.gemi_id = g.gemi_id
                               LEFT JOIN TankerGemisi tg ON tg.gemi_id = g.gemi_id
                               LEFT JOIN YolcuGemisi yg ON yg.gemi_id = g.gemi_id
                               WHERE (@ara = '' OR g.gemi_adi ILIKE @desen OR g.imo_no ILIKE @desen OR g.gemi_turu ILIKE @desen)
                               ORDER BY g.gemi_id";
                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("ara", aramaMetni);
                    cmd.Parameters.AddWithValue("desen", "%" + aramaMetni + "%");
                    using (var da = new NpgsqlDataAdapter(cmd))
                    {
                        var dt = new DataTable();
                        da.Fill(dt);
                        dgvGemiler.DataSource = dt;
                    }
                }
            }
        }

        private void AltTurAlanlariniGuncelle()
        {
            string tur = cmbGemiTuru.SelectedItem != null ? cmbGemiTuru.SelectedItem.ToString() : "Konteyner";
            if (tur == "Konteyner")
            {
                lblAlt1.Text = "TEU Kapasitesi:";
                lblAlt2.Text = "Vinç Sayısı:";
                txtAltOzellik1.Text = "10000";
                txtAltOzellik2.Text = "4";
            }
            else if (tur == "Tanker")
            {
                lblAlt1.Text = "Sıvı Kapasite (m3):";
                lblAlt2.Text = "Tehlikeli Madde:";
                txtAltOzellik1.Text = "80000";
                txtAltOzellik2.Text = "Sinif 3";
            }
            else
            {
                lblAlt1.Text = "Yolcu Kapasitesi:";
                lblAlt2.Text = "Kabin Sayısı:";
                txtAltOzellik1.Text = "2500";
                txtAltOzellik2.Text = "950";
            }
        }

        private void BtnGemiEkle_Click(object sender, EventArgs e)
        {
            try
            {
                string tur = cmbGemiTuru.SelectedItem.ToString();
                int ulkeId = Convert.ToInt32(cmbUlke.SelectedValue);
                int sirketId = Convert.ToInt32(cmbSirket.SelectedValue);
                int groston = int.Parse(txtGroston.Text.Trim());
                decimal uzunluk = decimal.Parse(txtUzunluk.Text.Trim().Replace(',', '.'), CultureInfo.InvariantCulture);
                int yil = int.Parse(txtYapimYili.Text.Trim());

                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        int yeniGemiId;
                        using (var cmd = new NpgsqlCommand(
                            @"INSERT INTO Gemi (imo_no, gemi_adi, gemi_turu, ulke_id, sirket_id, groston, uzunluk_m, yapim_yili)
                              VALUES (@imo, @ad, @tur, @ulke, @sirket, @gros, @uzun, @yil) RETURNING gemi_id", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("imo", txtImo.Text.Trim());
                            cmd.Parameters.AddWithValue("ad", txtGemiAdi.Text.Trim());
                            cmd.Parameters.AddWithValue("tur", tur);
                            cmd.Parameters.AddWithValue("ulke", ulkeId);
                            cmd.Parameters.AddWithValue("sirket", sirketId);
                            cmd.Parameters.AddWithValue("gros", groston);
                            cmd.Parameters.AddWithValue("uzun", uzunluk);
                            cmd.Parameters.AddWithValue("yil", yil);
                            yeniGemiId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        if (tur == "Konteyner")
                        {
                            using (var cmdAlt = new NpgsqlCommand(
                                "INSERT INTO KonteynerGemisi (gemi_id, teu_kapasitesi, vinc_sayisi) VALUES (@id, @o1, @o2)", conn, tx))
                            {
                                cmdAlt.Parameters.AddWithValue("id", yeniGemiId);
                                cmdAlt.Parameters.AddWithValue("o1", int.Parse(txtAltOzellik1.Text.Trim()));
                                cmdAlt.Parameters.AddWithValue("o2", int.Parse(txtAltOzellik2.Text.Trim()));
                                cmdAlt.ExecuteNonQuery();
                            }
                        }
                        else if (tur == "Tanker")
                        {
                            using (var cmdAlt = new NpgsqlCommand(
                                "INSERT INTO TankerGemisi (gemi_id, sivi_kapasite_m3, tehlikeli_madde_sinifi) VALUES (@id, @o1, @o2)", conn, tx))
                            {
                                cmdAlt.Parameters.AddWithValue("id", yeniGemiId);
                                cmdAlt.Parameters.AddWithValue("o1", decimal.Parse(txtAltOzellik1.Text.Trim().Replace(',', '.'), CultureInfo.InvariantCulture));
                                cmdAlt.Parameters.AddWithValue("o2", txtAltOzellik2.Text.Trim());
                                cmdAlt.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            using (var cmdAlt = new NpgsqlCommand(
                                "INSERT INTO YolcuGemisi (gemi_id, yolcu_kapasitesi, kabin_sayisi) VALUES (@id, @o1, @o2)", conn, tx))
                            {
                                cmdAlt.Parameters.AddWithValue("id", yeniGemiId);
                                cmdAlt.Parameters.AddWithValue("o1", int.Parse(txtAltOzellik1.Text.Trim()));
                                cmdAlt.Parameters.AddWithValue("o2", int.Parse(txtAltOzellik2.Text.Trim()));
                                cmdAlt.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                    }
                }

                MessageBox.Show("Gemi ve alt tür kaydı başarıyla eklendi!", "Ekleme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TumVerileriYenile();
            }
            catch (PostgresException ex)
            {
                MessageBox.Show("Veritabanı Kural Hatası:\n" + ex.MessageText, "PostgreSQL Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Giriş Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnGemiGuncelle_Click(object sender, EventArgs e)
        {
            if (dgvGemiler.CurrentRow == null) return;
            try
            {
                int gemiId = Convert.ToInt32(dgvGemiler.CurrentRow.Cells["gemi_id"].Value);
                int groston = int.Parse(txtGroston.Text.Trim());
                decimal uzunluk = decimal.Parse(txtUzunluk.Text.Trim().Replace(',', '.'), CultureInfo.InvariantCulture);

                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(
                        "UPDATE Gemi SET gemi_adi = @ad, groston = @gros, uzunluk_m = @uzun WHERE gemi_id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("ad", txtGemiAdi.Text.Trim());
                        cmd.Parameters.AddWithValue("gros", groston);
                        cmd.Parameters.AddWithValue("uzun", uzunluk);
                        cmd.Parameters.AddWithValue("id", gemiId);
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Gemi bilgileri güncellendi (DenetimLog tetiklendi).", "Güncelleme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TumVerileriYenile();
            }
            catch (PostgresException ex)
            {
                MessageBox.Show(ex.MessageText, "PostgreSQL Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Giriş Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnGemiSil_Click(object sender, EventArgs e)
        {
            if (dgvGemiler.CurrentRow == null) return;
            try
            {
                int gemiId = Convert.ToInt32(dgvGemiler.CurrentRow.Cells["gemi_id"].Value);
                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand("DELETE FROM Gemi WHERE gemi_id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("id", gemiId);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Gemi kaydı silindi.", "Silme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TumVerileriYenile();
            }
            catch (PostgresException ex)
            {
                MessageBox.Show("Silme Engellendi (İlişkili Sefer Kaydı Var):\n" + ex.MessageText, "Veritabanı Kısıtı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Giriş Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnKalitimHataTest_Click(object sender, EventArgs e)
        {
            try
            {
                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(
                        @"INSERT INTO Gemi (imo_no, gemi_adi, gemi_turu, ulke_id, sirket_id, groston, uzunluk_m, yapim_yili)
                          VALUES ('IMO0000999', 'Kural İhlal Gemisi', 'Tanker', 1, 1, 50000, 200, 2021)", conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (PostgresException ex)
            {
                MessageBox.Show("Tetikleyici TOTAL Kalıtım İhlalini Yakaladı:\n\n" + ex.MessageText,
                    "Beklenen Kural İhlali", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Giriş Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =====================================================================
        // SEKME 2: SEFER YONETIMI (ARAMA, EKLEME, GUNCELLEME, SILME)
        // =====================================================================
        private void Sekme2_SeferlerOlustur()
        {
            var tab = new TabPage("2. Sefer Yönetimi (Arama / CRUD)");
            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 205 };
            var pnl = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(6), BackColor = Color.WhiteSmoke };

            var rowButonlar = SatirPaneliOlustur();
            var btnSeferEkle = ButonOlustur("Yeni Sefer Ekle", Color.SeaGreen, Color.White);
            btnSeferEkle.Click += BtnSeferEkle_Click;
            var btnSeferDurum = ButonOlustur("Seçili Sefer Durumunu Güncelle", Color.Goldenrod, Color.White);
            btnSeferDurum.Click += BtnSeferDurum_Click;
            var btnSeferSil = ButonOlustur("Seçili Seferi Sil", Color.IndianRed, Color.White);
            btnSeferSil.Click += BtnSeferSil_Click;
            rowButonlar.Controls.AddRange(new Control[] { btnSeferEkle, btnSeferDurum, btnSeferSil });

            var rowTarihDurum = SatirPaneliOlustur();
            dtpPlanlananVaris = new DateTimePicker { Width = 190, Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm", Margin = new Padding(3, 4, 12, 3) };
            cmbSeferDurum = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 12, 3) };
            cmbSeferDurum.Items.AddRange(new object[] { "Planlandi", "Yolda", "Tamamlandi", "Iptal" });
            cmbSeferDurum.SelectedIndex = 0;
            rowTarihDurum.Controls.AddRange(new Control[] {
                EtiketOlustur("Planlanan Varış:"), dtpPlanlananVaris,
                EtiketOlustur("Durum:"), cmbSeferDurum
            });

            var rowSecimler = SatirPaneliOlustur();
            cmbSeferGemi = new ComboBox { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 12, 3) };
            cmbSeferKaptan = new ComboBox { Width = 175, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 12, 3) };
            cmbCikisLiman = new ComboBox { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 12, 3) };
            cmbVarisLiman = new ComboBox { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 12, 3) };
            rowSecimler.Controls.AddRange(new Control[] {
                EtiketOlustur("Gemi:"), cmbSeferGemi,
                EtiketOlustur("Kaptan:"), cmbSeferKaptan,
                EtiketOlustur("Çıkış Limanı:"), cmbCikisLiman,
                EtiketOlustur("Varış Limanı:"), cmbVarisLiman
            });

            var rowArama = SatirPaneliOlustur();
            txtSeferAra = new TextBox { Width = 240, Margin = new Padding(4, 5, 6, 3) };
            var btnSeferAra = ButonOlustur("Ara", Color.SteelBlue, Color.White);
            btnSeferAra.Click += (s, e) => SeferleriListele(txtSeferAra.Text.Trim());
            var btnSeferTumu = ButonOlustur("Tümünü Listele");
            btnSeferTumu.Click += (s, e) => { txtSeferAra.Clear(); SeferleriListele(""); };
            rowArama.Controls.AddRange(new Control[] {
                EtiketOlustur("Sefer Ara (Gemi / Liman / Durum):", true),
                txtSeferAra, btnSeferAra, btnSeferTumu
            });

            pnl.Controls.AddRange(new Control[] { rowButonlar, rowTarihDurum, rowSecimler, rowArama });

            dgvSeferler = GridOlustur();
            split.Panel1.Controls.Add(pnl);
            split.Panel2.Controls.Add(dgvSeferler);
            tab.Controls.Add(split);
            tabControl.TabPages.Add(tab);
        }

        private void SeferleriListele(string aramaMetni)
        {
            using (var conn = new NpgsqlConnection(connStr))
            {
                string sql = @"SELECT s.sefer_id, g.gemi_adi, g.gemi_turu, (k.ad || ' ' || k.soyad) AS kaptan,
                                      l1.liman_adi AS cikis_limani, l2.liman_adi AS varis_limani,
                                      s.planlanan_varis, s.gerceklesen_varis, s.sefer_durumu
                               FROM Sefer s
                               JOIN Gemi g ON g.gemi_id = s.gemi_id
                               JOIN Kaptan k ON k.kaptan_id = s.kaptan_id
                               JOIN Liman l1 ON l1.liman_id = s.cikis_liman_id
                               JOIN Liman l2 ON l2.liman_id = s.varis_liman_id
                               WHERE (@ara = '' OR g.gemi_adi ILIKE @desen OR l1.liman_adi ILIKE @desen OR l2.liman_adi ILIKE @desen OR s.sefer_durumu ILIKE @desen)
                               ORDER BY s.sefer_id";
                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("ara", aramaMetni);
                    cmd.Parameters.AddWithValue("desen", "%" + aramaMetni + "%");
                    using (var da = new NpgsqlDataAdapter(cmd))
                    {
                        var dt = new DataTable();
                        da.Fill(dt);
                        dgvSeferler.DataSource = dt;
                    }
                }
            }
        }

        private void BtnSeferEkle_Click(object sender, EventArgs e)
        {
            try
            {
                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(
                        @"INSERT INTO Sefer (gemi_id, kaptan_id, cikis_liman_id, varis_liman_id, planlanan_varis, sefer_durumu)
                          VALUES (@gemi, @kaptan, @cikis, @varis, @tarih, @durum)", conn))
                    {
                        cmd.Parameters.AddWithValue("gemi", Convert.ToInt32(cmbSeferGemi.SelectedValue));
                        cmd.Parameters.AddWithValue("kaptan", Convert.ToInt32(cmbSeferKaptan.SelectedValue));
                        cmd.Parameters.AddWithValue("cikis", Convert.ToInt32(cmbCikisLiman.SelectedValue));
                        cmd.Parameters.AddWithValue("varis", Convert.ToInt32(cmbVarisLiman.SelectedValue));
                        cmd.Parameters.AddWithValue("tarih", dtpPlanlananVaris.Value);
                        cmd.Parameters.AddWithValue("durum", cmbSeferDurum.SelectedItem.ToString());
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Sefer eklendi!", "Ekleme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TumVerileriYenile();
            }
            catch (PostgresException ex)
            {
                MessageBox.Show("Veritabanı Kural Hatası:\n" + ex.MessageText, "PostgreSQL Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Giriş Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSeferDurum_Click(object sender, EventArgs e)
        {
            if (dgvSeferler.CurrentRow == null) return;
            try
            {
                int seferId = Convert.ToInt32(dgvSeferler.CurrentRow.Cells["sefer_id"].Value);
                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand("UPDATE Sefer SET sefer_durumu = @durum WHERE sefer_id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("durum", cmbSeferDurum.SelectedItem.ToString());
                        cmd.Parameters.AddWithValue("id", seferId);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Sefer durumu güncellendi.", "Güncelleme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TumVerileriYenile();
            }
            catch (PostgresException ex)
            {
                MessageBox.Show(ex.MessageText, "PostgreSQL Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Giriş Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSeferSil_Click(object sender, EventArgs e)
        {
            if (dgvSeferler.CurrentRow == null) return;
            try
            {
                int seferId = Convert.ToInt32(dgvSeferler.CurrentRow.Cells["sefer_id"].Value);
                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand("DELETE FROM Sefer WHERE sefer_id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("id", seferId);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Sefer silindi.", "Silme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TumVerileriYenile();
            }
            catch (PostgresException ex)
            {
                MessageBox.Show("Silme Engellendi:\n" + ex.MessageText, "Veritabanı Kısıtı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Giriş Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =====================================================================
        // SEKME 3: YANASMA & FATURA (SAKLI YORDAMLAR & FONKSIYONLAR)
        // =====================================================================
        private void Sekme3_YanasmaFaturaOlustur()
        {
            var tab = new TabPage("3. Yanaşma & Fatura (SP / Fonksiyonlar)");

            var ustSplit = new SplitContainer
            {
                Dock = DockStyle.Top,
                Height = 220,
                Orientation = Orientation.Vertical,
                FixedPanel = FixedPanel.Panel2
            };
            ustSplit.SizeChanged += (s, e) =>
            {
                try
                {
                    const int sagPanel = 640;
                    int hedef = ustSplit.Width - sagPanel;
                    int min = ustSplit.Panel1MinSize;
                    int max = ustSplit.Width - ustSplit.Panel2MinSize - ustSplit.SplitterWidth;
                    if (hedef >= min && hedef <= max && ustSplit.SplitterDistance != hedef)
                        ustSplit.SplitterDistance = hedef;
                }
                catch (InvalidOperationException) { }
                catch (ArgumentException) { }
            };

            // Sol panel: Sakli yordamlar
            var pnlSol = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(6), BackColor = Color.WhiteSmoke };

            var rowSol3 = SatirPaneliOlustur();
            var btnFatura = ButonOlustur("3) Fatura Kes (sp_fatura_olustur)", Color.SeaGreen, Color.White);
            btnFatura.Click += BtnFaturaKes_Click;
            lblYanasmaToplam = EtiketOlustur("Seçili Yanaşma Toplamı (fn_yanasma_toplam): -", true, Color.DarkGreen);
            rowSol3.Controls.AddRange(new Control[] { btnFatura, lblYanasmaToplam });

            var rowSol2 = SatirPaneliOlustur();
            var btnBaslat = ButonOlustur("1) Yanaşma Başlat (sp_yanasma_baslat)", Color.SteelBlue, Color.White);
            btnBaslat.Click += BtnYanasmaBaslat_Click;
            var btnBitir = ButonOlustur("2) Yanaşmayı Bitir (sp_yanasma_bitir)", Color.DarkSlateBlue, Color.White);
            btnBitir.Click += BtnYanasmaBitir_Click;
            rowSol2.Controls.AddRange(new Control[] { btnBaslat, btnBitir });

            var rowSol1 = SatirPaneliOlustur();
            cmbYanasmaSefer = new ComboBox { Width = 250, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 10, 3) };
            cmbYanasmaRihtim = new ComboBox { Width = 230, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 10, 3) };
            rowSol1.Controls.AddRange(new Control[] {
                EtiketOlustur("Sefer:"), cmbYanasmaSefer,
                EtiketOlustur("Rıhtım:"), cmbYanasmaRihtim
            });
            pnlSol.Controls.AddRange(new Control[] { rowSol3, rowSol2, rowSol1 });

            // Sag panel: fn_bos_rihtimlar
            var pnlSag = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(6), BackColor = Color.WhiteSmoke };

            var rowSagLiman = SatirPaneliOlustur();
            cmbSorguLiman = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 6, 3) };
            rowSagLiman.Controls.AddRange(new Control[] { EtiketOlustur("Liman:"), cmbSorguLiman });

            var rowSagBtn = SatirPaneliOlustur();
            var btnBosRihtim = ButonOlustur("Boş Rıhtımları Getir (fn_bos_rihtimlar)", Color.SteelBlue, Color.White);
            btnBosRihtim.Click += (s, e) => BosRihtimlariGetir();
            rowSagBtn.Controls.Add(btnBosRihtim);

            dgvBosRihtimlar = GridOlustur();
            pnlSag.Controls.Add(dgvBosRihtimlar);
            pnlSag.Controls.Add(rowSagBtn);
            pnlSag.Controls.Add(rowSagLiman);

            ustSplit.Panel1.Controls.Add(pnlSol);
            ustSplit.Panel2.Controls.Add(pnlSag);

            var altSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 240 };
            dgvYanasmalar = GridOlustur();
            dgvYanasmalar.SelectionChanged += (s, e) => SeciliYanasmaToplamHesapla();
            dgvFaturalar = GridOlustur();
            altSplit.Panel1.Controls.Add(dgvYanasmalar);
            altSplit.Panel2.Controls.Add(dgvFaturalar);

            tab.Controls.Add(altSplit);
            tab.Controls.Add(ustSplit);
            tabControl.TabPages.Add(tab);
        }

        private void BtnYanasmaBaslat_Click(object sender, EventArgs e)
        {
            try
            {
                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand("CALL sp_yanasma_baslat(@sefer, @rihtim)", conn))
                    {
                        cmd.Parameters.AddWithValue("sefer", Convert.ToInt32(cmbYanasmaSefer.SelectedValue));
                        cmd.Parameters.AddWithValue("rihtim", Convert.ToInt32(cmbYanasmaRihtim.SelectedValue));
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Yanaşma başlatıldı! Rıhtım durumu tetikleyici ile 'Dolu' yapıldı.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TumVerileriYenile();
            }
            catch (PostgresException ex)
            {
                MessageBox.Show("Tetikleyici Yanaşmayı Engelledi:\n\n" + ex.MessageText, "Uygunluk Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Giriş Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnYanasmaBitir_Click(object sender, EventArgs e)
        {
            if (dgvYanasmalar.CurrentRow == null) return;
            try
            {
                int yanasmaId = Convert.ToInt32(dgvYanasmalar.CurrentRow.Cells["yanasma_id"].Value);
                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand("CALL sp_yanasma_bitir(@id)", conn))
                    {
                        cmd.Parameters.AddWithValue("id", yanasmaId);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Yanaşma tamamlandı, ücret hesaplandı ve rıhtım 'Bos' durumuna döndü!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TumVerileriYenile();
            }
            catch (PostgresException ex)
            {
                MessageBox.Show(ex.MessageText, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Giriş Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnFaturaKes_Click(object sender, EventArgs e)
        {
            if (dgvYanasmalar.CurrentRow == null) return;
            try
            {
                int yanasmaId = Convert.ToInt32(dgvYanasmalar.CurrentRow.Cells["yanasma_id"].Value);
                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand("CALL sp_fatura_olustur(@id)", conn))
                    {
                        cmd.Parameters.AddWithValue("id", yanasmaId);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Fatura oluşturuldu ve DenetimLog'a kaydedildi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TumVerileriYenile();
            }
            catch (PostgresException ex)
            {
                MessageBox.Show(ex.MessageText, "Fatura Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Giriş Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SeciliYanasmaToplamHesapla()
        {
            if (dgvYanasmalar.CurrentRow == null || dgvYanasmalar.CurrentRow.Cells["yanasma_id"].Value == null) return;
            try
            {
                int yanasmaId = Convert.ToInt32(dgvYanasmalar.CurrentRow.Cells["yanasma_id"].Value);
                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand("SELECT fn_yanasma_toplam(@id)", conn))
                    {
                        cmd.Parameters.AddWithValue("id", yanasmaId);
                        object sonuc = cmd.ExecuteScalar();
                        lblYanasmaToplam.Text = "Seçili Yanaşma Toplamı (fn_yanasma_toplam): " + sonuc + " TL";
                    }
                }
            }
            catch { }
        }

        private void BosRihtimlariGetir()
        {
            if (cmbSorguLiman.SelectedValue == null) return;
            int limanId = Convert.ToInt32(cmbSorguLiman.SelectedValue);

            using (var conn = new NpgsqlConnection(connStr))
            using (var cmd = new NpgsqlCommand("SELECT * FROM fn_bos_rihtimlar(@id)", conn))
            {
                cmd.Parameters.AddWithValue("id", limanId);
                using (var da = new NpgsqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    dgvBosRihtimlar.DataSource = dt;
                }
            }
        }

        // =====================================================================
        // SEKME 4: HIZMET & YUK MANIFESTOSU (TETIKLEYICI TESTLERI)
        // =====================================================================
        private void Sekme4_HizmetManifestoOlustur()
        {
            var tab = new TabPage("4. Hizmet & Manifesto (Tetikleyiciler)");
            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };
            split.SizeChanged += (s, e) =>
            {
                try
                {
                    int hedef = split.Width / 2;
                    if (hedef > 200 && split.SplitterDistance != hedef)
                        split.SplitterDistance = hedef;
                }
                catch (InvalidOperationException) { }
                catch (ArgumentException) { }
            };

            // Sol panel: AlinanHizmetler (AutoSize satirlar -> butonlar asla kesilmez)
            var rowSol1 = SatirPaneliOlustur();
            rowSol1.BackColor = Color.WhiteSmoke;
            cmbHizmetYanasma = new ComboBox { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 10, 3) };
            cmbHizmetTur = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 10, 3) };
            rowSol1.Controls.AddRange(new Control[] { EtiketOlustur("Yanaşma:"), cmbHizmetYanasma, EtiketOlustur("Hizmet:"), cmbHizmetTur });

            var rowSol2 = SatirPaneliOlustur();
            rowSol2.BackColor = Color.WhiteSmoke;
            rowSol2.Padding = new Padding(6, 2, 6, 8);
            txtHizmetMiktar = new TextBox { Width = 80, Text = "2", Margin = new Padding(3, 4, 12, 3) };
            var btnHizmetEkle = ButonOlustur("Hizmet Ekle (Tutar Otomatik Hesaplanır)", Color.SeaGreen, Color.White);
            btnHizmetEkle.Click += BtnHizmetEkle_Click;
            rowSol2.Controls.AddRange(new Control[] { EtiketOlustur("Miktar:"), txtHizmetMiktar, btnHizmetEkle });

            dgvAlinanHizmetler = GridOlustur();
            split.Panel1.Controls.Add(dgvAlinanHizmetler);
            split.Panel1.Controls.Add(rowSol2);
            split.Panel1.Controls.Add(rowSol1);

            // Sag panel: YukManifestosu (AutoSize satirlar -> butonlar asla kesilmez)
            var rowSag1 = SatirPaneliOlustur();
            rowSag1.BackColor = Color.WhiteSmoke;
            cmbManSefer = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 8, 3) };
            cmbManKonteyner = new ComboBox { Width = 185, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 8, 3) };
            rowSag1.Controls.AddRange(new Control[] { EtiketOlustur("Sefer:"), cmbManSefer, EtiketOlustur("Konteyner:"), cmbManKonteyner });

            var rowSag2 = SatirPaneliOlustur();
            rowSag2.BackColor = Color.WhiteSmoke;
            rowSag2.Padding = new Padding(6, 2, 6, 8);
            cmbManIslem = new ComboBox { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 10, 3) };
            cmbManIslem.Items.AddRange(new object[] { "Yukleme", "Bosaltma" });
            cmbManIslem.SelectedIndex = 0;
            var btnManEkle = ButonOlustur("Manifestoya Ekle (Tür/TEU Tetikleyicisi)", Color.SteelBlue, Color.White);
            btnManEkle.Click += BtnManifestoEkle_Click;
            rowSag2.Controls.AddRange(new Control[] { EtiketOlustur("İşlem:"), cmbManIslem, btnManEkle });

            dgvManifesto = GridOlustur();
            split.Panel2.Controls.Add(dgvManifesto);
            split.Panel2.Controls.Add(rowSag2);
            split.Panel2.Controls.Add(rowSag1);

            tab.Controls.Add(split);
            tabControl.TabPages.Add(tab);
        }

        private void BtnHizmetEkle_Click(object sender, EventArgs e)
        {
            try
            {
                decimal miktar = decimal.Parse(txtHizmetMiktar.Text.Trim().Replace(',', '.'), CultureInfo.InvariantCulture);
                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(
                        "INSERT INTO AlinanHizmetler (yanasma_id, hizmet_id, miktar) VALUES (@y, @h, @m)", conn))
                    {
                        cmd.Parameters.AddWithValue("y", Convert.ToInt32(cmbHizmetYanasma.SelectedValue));
                        cmd.Parameters.AddWithValue("h", Convert.ToInt32(cmbHizmetTur.SelectedValue));
                        cmd.Parameters.AddWithValue("m", miktar);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Hizmet eklendi ve toplam tutar tetikleyici ile hesaplandı!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TumVerileriYenile();
            }
            catch (PostgresException ex)
            {
                MessageBox.Show(ex.MessageText, "PostgreSQL Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Giriş Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnManifestoEkle_Click(object sender, EventArgs e)
        {
            try
            {
                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(
                        "INSERT INTO YukManifestosu (sefer_id, konteyner_id, islem_turu) VALUES (@s, @k, @i)", conn))
                    {
                        cmd.Parameters.AddWithValue("s", Convert.ToInt32(cmbManSefer.SelectedValue));
                        cmd.Parameters.AddWithValue("k", Convert.ToInt32(cmbManKonteyner.SelectedValue));
                        cmd.Parameters.AddWithValue("i", cmbManIslem.SelectedItem.ToString());
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Konteyner manifestoya eklendi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TumVerileriYenile();
            }
            catch (PostgresException ex)
            {
                MessageBox.Show("Tetikleyici Manifestoyu Engelledi:\n\n" + ex.MessageText, "Kural İhlali", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Giriş Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =====================================================================
        // SEKME 5: DENETIM LOGLARI & KAPTAN ISTATISTIK
        // =====================================================================
        private void Sekme5_LogIstatistikOlustur()
        {
            var tab = new TabPage("5. Denetim Logları & Kaptan İstatistik");

            var rowTop = SatirPaneliOlustur();
            rowTop.BackColor = Color.WhiteSmoke;
            rowTop.Padding = new Padding(8);

            cmbIstatistikKaptan = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 4, 10, 3) };
            var btnKaptanSorgu = ButonOlustur("Tamamlanan Sefer Sayısı (fn_kaptan_sefer_sayisi)", Color.SteelBlue, Color.White);
            btnKaptanSorgu.Click += BtnKaptanSorgu_Click;
            lblKaptanSonuc = EtiketOlustur("Sonuç: -", true, Color.DarkBlue);
            var btnYenile = ButonOlustur("Tüm Verileri Yenile");
            btnYenile.Click += (s, e) => TumVerileriYenile();

            rowTop.Controls.AddRange(new Control[] {
                EtiketOlustur("Kaptan Seç:"), cmbIstatistikKaptan, btnKaptanSorgu, lblKaptanSonuc, btnYenile
            });

            dgvLoglar = GridOlustur();
            tab.Controls.Add(dgvLoglar);
            tab.Controls.Add(rowTop);
            tabControl.TabPages.Add(tab);
        }

        private void BtnKaptanSorgu_Click(object sender, EventArgs e)
        {
            if (cmbIstatistikKaptan.SelectedValue == null) return;
            try
            {
                int kaptanId = Convert.ToInt32(cmbIstatistikKaptan.SelectedValue);
                using (var conn = new NpgsqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand("SELECT fn_kaptan_sefer_sayisi(@id)", conn))
                    {
                        cmd.Parameters.AddWithValue("id", kaptanId);
                        object sayi = cmd.ExecuteScalar();
                        lblKaptanSonuc.Text = "Tamamlanan Sefer Sayısı: " + sayi;
                    }
                }
            }
            catch (PostgresException ex)
            {
                MessageBox.Show(ex.MessageText, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Giriş Hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =====================================================================
        // YARDIMCI METOTLAR
        // =====================================================================
        private void TumVerileriYenile()
        {
            try
            {
                GemileriListele("");
                SeferleriListele("");

                dgvYanasmalar.DataSource = SorguTabloGetir(
                    @"SELECT y.yanasma_id, y.sefer_id, g.gemi_adi, r.rihtim_kodu, r.durum AS rihtim_durumu,
                             y.giris_zamani, y.cikis_zamani, y.rihtim_ucreti
                      FROM Yanasmalar y
                      JOIN Sefer s ON s.sefer_id = y.sefer_id
                      JOIN Gemi g ON g.gemi_id = s.gemi_id
                      JOIN Rihtim r ON r.rihtim_id = y.rihtim_id
                      ORDER BY y.yanasma_id");

                dgvFaturalar.DataSource = SorguTabloGetir(
                    @"SELECT f.fatura_id, f.yanasma_id, ds.sirket_adi, f.kesim_tarihi, f.genel_toplam, f.odeme_durumu
                      FROM Fatura f
                      JOIN DenizcilikSirketi ds ON ds.sirket_id = f.sirket_id
                      ORDER BY f.fatura_id");

                dgvAlinanHizmetler.DataSource = SorguTabloGetir(
                    @"SELECT a.kayit_id, a.yanasma_id, lh.hizmet_adi, lh.birim_ucret, a.miktar, a.toplam_tutar
                      FROM AlinanHizmetler a
                      JOIN LimanHizmeti lh ON lh.hizmet_id = a.hizmet_id
                      ORDER BY a.kayit_id");

                dgvManifesto.DataSource = SorguTabloGetir(
                    @"SELECT ym.manifesto_id, ym.sefer_id, g.gemi_adi, k.konteyner_no, ym.islem_turu
                      FROM YukManifestosu ym
                      JOIN Sefer s ON s.sefer_id = ym.sefer_id
                      JOIN Gemi g ON g.gemi_id = s.gemi_id
                      JOIN Konteyner k ON k.konteyner_id = ym.konteyner_id
                      ORDER BY ym.manifesto_id");

                dgvLoglar.DataSource = SorguTabloGetir("SELECT * FROM DenetimLog ORDER BY log_id DESC");

                ComboDoldur(cmbUlke, "SELECT ulke_id, ulke_adi FROM Ulke ORDER BY ulke_adi", "ulke_adi", "ulke_id");
                ComboDoldur(cmbSirket, "SELECT sirket_id, sirket_adi FROM DenizcilikSirketi ORDER BY sirket_adi", "sirket_adi", "sirket_id");

                var gemiDt = SorguTabloGetir("SELECT gemi_id, (gemi_adi || ' (' || gemi_turu || ')') AS ad FROM Gemi ORDER BY gemi_id");
                ComboDoldur(cmbSeferGemi, gemiDt, "ad", "gemi_id");

                var kaptanDt = SorguTabloGetir("SELECT kaptan_id, (ad || ' ' || soyad) AS ad FROM Kaptan ORDER BY kaptan_id");
                ComboDoldur(cmbSeferKaptan, kaptanDt, "ad", "kaptan_id");
                ComboDoldur(cmbIstatistikKaptan, kaptanDt.Copy(), "ad", "kaptan_id");

                var limanDt = SorguTabloGetir("SELECT liman_id, liman_adi FROM Liman ORDER BY liman_id");
                ComboDoldur(cmbCikisLiman, limanDt, "liman_adi", "liman_id");
                ComboDoldur(cmbVarisLiman, limanDt.Copy(), "liman_adi", "liman_id");
                ComboDoldur(cmbSorguLiman, limanDt.Copy(), "liman_adi", "liman_id");

                var seferDt = SorguTabloGetir("SELECT s.sefer_id, ('Sefer #' || s.sefer_id || ' - ' || g.gemi_adi || ' (' || g.gemi_turu || ')') AS ad FROM Sefer s JOIN Gemi g ON g.gemi_id = s.gemi_id ORDER BY s.sefer_id");
                ComboDoldur(cmbYanasmaSefer, seferDt, "ad", "sefer_id");
                ComboDoldur(cmbManSefer, seferDt.Copy(), "ad", "sefer_id");

                ComboDoldur(cmbYanasmaRihtim, "SELECT r.rihtim_id, (l.liman_adi || ' - ' || r.rihtim_kodu || ' [' || r.durum || ']') AS ad FROM Rihtim r JOIN Liman l ON l.liman_id = r.liman_id ORDER BY r.rihtim_id", "ad", "rihtim_id");
                ComboDoldur(cmbHizmetYanasma, "SELECT yanasma_id, ('Yanaşma #' || yanasma_id) AS ad FROM Yanasmalar ORDER BY yanasma_id", "ad", "yanasma_id");
                ComboDoldur(cmbHizmetTur, "SELECT hizmet_id, (hizmet_adi || ' (' || birim_ucret || ' TL)') AS ad FROM LimanHizmeti ORDER BY hizmet_id", "ad", "hizmet_id");
                ComboDoldur(cmbManKonteyner, "SELECT konteyner_id, (konteyner_no || ' - ' || tip) AS ad FROM Konteyner ORDER BY konteyner_id", "ad", "konteyner_id");

                BosRihtimlariGetir();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Veritabanı bağlantı hatası:\n" + ex.Message, "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DataTable SorguTabloGetir(string sql)
        {
            using (var conn = new NpgsqlConnection(connStr))
            using (var da = new NpgsqlDataAdapter(sql, conn))
            {
                var dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        private void ComboDoldur(ComboBox cmb, string sql, string display, string value)
        {
            ComboDoldur(cmb, SorguTabloGetir(sql), display, value);
        }

        private void ComboDoldur(ComboBox cmb, DataTable dt, string display, string value)
        {
            cmb.DisplayMember = display;
            cmb.ValueMember = value;
            cmb.DataSource = dt;
        }

        private DataGridView GridOlustur()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
        }
    }
}
