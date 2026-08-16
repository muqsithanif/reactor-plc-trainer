Imports System
Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Windows.Forms
Imports Microsoft.VisualBasic.CompilerServices

Namespace ReactorSimulator
	Public Class HelpForm
		Inherits Form

		Private Declare Function ReleaseCapture Lib "user32.dll" () As Boolean

		Private Declare Function SendMessage Lib "user32.dll" (hWnd As IntPtr, msg As Integer, wParam As Integer, lParam As Integer) As IntPtr

		Public Sub New()
			Me.C_BG = Color.FromArgb(15, 23, 42)
			Me.C_PANEL = Color.FromArgb(30, 41, 59)
			Me.C_CARD = Color.FromArgb(20, 28, 46)
			Me.C_BORDER = Color.FromArgb(51, 65, 85)
			Me.C_TEXT = Color.FromArgb(226, 232, 240)
			Me.C_DIM = Color.FromArgb(148, 163, 184)
			Me.C_ACC = Color.FromArgb(56, 189, 248)
			Me.C_GREEN = Color.FromArgb(34, 197, 94)
			Me.C_AMBER = Color.FromArgb(245, 158, 11)
			Me.C_RED = Color.FromArgb(239, 68, 68)
			Me.C_PURPLE = Color.FromArgb(167, 139, 250)
			Me.C_ERR = Color.FromArgb(220, 38, 38)
			Me.C_CODE = Color.FromArgb(11, 16, 28)
			Me._topics = New String() { "1. Apa itu PLC & simulator ini?", "2. Sinyal: Input & Output", "3. Membaca angka sensor (4000–20000)", "4. Daftar tombol & sensor", "5. Resep batch: urutan langkah", "6. Aturan keamanan (interlock)", "7. Setup project (Machine Expert)", "8. Hubungkan simulator ke PLC SIM", "9. Program Ladder + FB_Scaling", "10. Latihan pertama (mode manual)", "11. Istilah singkat", "12. Program lengkap (SR_Main)" }
			MyBase.FormBorderStyle = FormBorderStyle.None
			MyBase.Size = New Size(880, 620)
			Me.MinimumSize = New Size(720, 480)
			MyBase.StartPosition = FormStartPosition.CenterParent
			Me.BackColor = Me.C_BG
			Me.Font = New Font("Segoe UI", 9F)
			Me.Text = "Panduan PLC"
			Me.BuildUI()
			Me.ShowTopic(0)
		End Sub

		Private Sub BuildUI()
			Dim pnlHdr As Panel = New Panel() With { .Dock = DockStyle.Top, .Height = 36, .BackColor = Color.FromArgb(6, 8, 16) }
			Dim lblTitle As Label = New Label() With { .Text = "📘  Panduan Membuat Logic PLC — untuk Pemula", .Font = New Font("Segoe UI", 10.5F, FontStyle.Bold), .ForeColor = Me.C_ACC, .AutoSize = True, .Location = New Point(12, 8) }
			Dim btnClose As Button = New Button() With { .Text = "X", .Size = New Size(36, 34), .Dock = DockStyle.Right, .FlatStyle = FlatStyle.Flat, .BackColor = Color.FromArgb(6, 8, 16), .ForeColor = Me.C_TEXT, .Font = New Font("Segoe UI", 9F, FontStyle.Bold) }
			btnClose.FlatAppearance.BorderSize = 0
			AddHandler btnClose.Click, Sub(s As Object, e As EventArgs)
				MyBase.Close()
			End Sub
			AddHandler btnClose.MouseEnter, Sub(s As Object, e As EventArgs)
				CType(s, Button).BackColor = Me.C_ERR
			End Sub
			Dim control As Control = btnClose
			Dim eventHandler As EventHandler
			If HelpForm._Closure$__.$I21-2 IsNot Nothing Then
				eventHandler = HelpForm._Closure$__.$I21-2
			Else
				Dim eventHandler2 As EventHandler = Sub(s As Object, e As EventArgs)
					CType(s, Button).BackColor = Color.FromArgb(6, 8, 16)
				End Sub
				eventHandler = eventHandler2
				HelpForm._Closure$__.$I21-2 = eventHandler2
			End If
			AddHandler control.MouseLeave, eventHandler
			pnlHdr.Controls.AddRange(New Control() { lblTitle, btnClose })
			AddHandler pnlHdr.MouseDown, AddressOf Me.BeginDrag
			AddHandler lblTitle.MouseDown, AddressOf Me.BeginDrag
			Me._list = New ListBox() With { .Dock = DockStyle.Left, .Width = 240, .BackColor = Me.C_PANEL, .ForeColor = Me.C_TEXT, .BorderStyle = BorderStyle.None, .Font = New Font("Segoe UI", 9F), .ItemHeight = 30, .IntegralHeight = False }
			Me._list.Items.AddRange(Me._topics)
			AddHandler Me._list.SelectedIndexChanged, Sub(s As Object, e As EventArgs)
				Dim flag As Boolean = Me._list.SelectedIndex >= 0
				If flag Then
					Me.ShowTopic(Me._list.SelectedIndex)
				End If
			End Sub
			Dim pnlLeftHdr As Panel = New Panel() With { .Dock = DockStyle.Left, .Width = 240, .BackColor = Me.C_PANEL }
			pnlLeftHdr.Controls.Add(Me._list)
			Dim lblDaftar As Label = New Label() With { .Text = "  DAFTAR ISI", .Dock = DockStyle.Top, .Height = 24, .ForeColor = Me.C_ACC, .BackColor = Color.FromArgb(20, 28, 46), .Font = New Font("Segoe UI", 8F, FontStyle.Bold), .TextAlign = ContentAlignment.MiddleLeft }
			pnlLeftHdr.Controls.Add(lblDaftar)
			Me._rtb = New RichTextBox() With { .Dock = DockStyle.Fill, .BackColor = Me.C_BG, .ForeColor = Me.C_TEXT, .BorderStyle = BorderStyle.None, .[ReadOnly] = True, .Font = New Font("Segoe UI", 9.5F), .ScrollBars = RichTextBoxScrollBars.Vertical, .Margin = New Padding(0) }
			Dim pnlRight As Panel = New Panel() With { .Dock = DockStyle.Fill, .BackColor = Me.C_BG, .Padding = New Padding(14, 10, 14, 10) }
			pnlRight.Controls.Add(Me._rtb)
			MyBase.Controls.Add(pnlRight)
			MyBase.Controls.Add(pnlLeftHdr)
			MyBase.Controls.Add(pnlHdr)
			Me._list.SelectedIndex = 0
		End Sub

		Private Sub ShowTopic(idx As Integer)
			Me._rtb.Clear()
			Select Case idx
				Case 0
					Me.Topic_Intro()
				Case 1
					Me.Topic_Signals()
				Case 2
					Me.Topic_Scaling()
				Case 3
					Me.Topic_TagList()
				Case 4
					Me.Topic_Sequence()
				Case 5
					Me.Topic_Safety()
				Case 6
					Me.Topic_Setup()
				Case 7
					Me.Topic_Connect()
				Case 8
					Me.Topic_Code()
				Case 9
					Me.Topic_Practice()
				Case 10
					Me.Topic_Glossary()
				Case 11
					Me.Topic_FullCode()
			End Select
			Me._rtb.SelectionStart = 0
			Me._rtb.ScrollToCaret()
		End Sub

		Private Sub Topic_Intro()
			Me.H1("Apa itu PLC & simulator ini?")
			Me.P("Bayangkan Anda memasak sup di panci besar. Anda mengisi air, menyalakan kompor, mengaduk, lalu menuang setelah matang. " & vbCrLf & "Reaktor kimia ini persis seperti panci itu — hanya jauh lebih besar dan berbahaya, jadi manusia tidak menyentuhnya langsung.")
			Me.H2("Siapa yang memasak?")
			Me.P("Yang ""memasak"" adalah PLC (Programmable Logic Controller): sebuah komputer industri yang menjalankan program Anda. PLC membuka/menutup kran, menyalakan pemanas, dan mengaduk — otomatis, mengikuti aturan (logic) yang Anda tulis.")
			Me.H2("Lalu simulator ini apa?")
			Me.P("Aplikasi ini adalah TIRUAN reaktor sungguhan (panci-nya). Ia meniru fisika: kalau kran isi dibuka, level naik; kalau pemanas menyala, suhu naik; kalau terlalu panas, tekanan naik. Jadi Anda bisa berlatih menulis program PLC tanpa risiko meledakkan apa pun.")
			Me.Note("Simulator TIDAK ikut mengambil keputusan. Ia hanya bereaksi. SEMUA keputusan (kapan buka kran, kapan panaskan) ada di program PLC yang Anda buat.")
			Me.H2("Bagaimana keduanya terhubung?")
			Me.Bullet("Simulator mengirim SENSOR ke PLC (mis. suhu = 82 °C).")
			Me.Bullet("PLC memutuskan, lalu mengirim PERINTAH ke simulator (mis. tutup steam).")
			Me.Bullet("Ini berulang ±5 kali per detik. Itulah ""loop kontrol"".")
			Me.P("Sambungannya lewat CODESYS Gateway. Nama variabel di PLC = nama tag di sini (contoh: TT_101 → Application.GVL.TT_101).")
		End Sub

		Private Sub Topic_Signals()
			Me.H1("Sinyal: Input & Output")
			Me.P("PLC hanya mengenal 4 macam sinyal. Ingat dari sudut pandang PLC: ""masuk"" (input) artinya PLC MEMBACA, ""keluar"" (output) artinya PLC MENULIS/MEMERINTAH.")
			Me.H2("Analog = angka (bisa 0–100%)")
			Me.Bullet2("AI", Me.C_GREEN, "Analog Input — PLC MEMBACA angka dari sensor. Contoh: suhu, tekanan, level. (Simulator → PLC)")
			Me.Bullet2("AO", Me.C_AMBER, "Analog Output — PLC MENGATUR angka. Contoh: bukaan kran 0–100%. (PLC → Simulator)")
			Me.H2("Digital = hidup/mati (ON/OFF saja)")
			Me.Bullet2("DI", Me.C_GREEN, "Digital Input — PLC MEMBACA status ON/OFF. Contoh: saklar level tinggi, kran sudah tertutup? (Simulator → PLC)")
			Me.Bullet2("DO", Me.C_AMBER, "Digital Output — PLC MENYALAKAN/MEMATIKAN. Contoh: buka kran, jalankan motor. (PLC → Simulator)")
			Me.Note("Analogi lampu: DO seperti saklar lampu (ON/OFF). AO seperti dimmer lampu (bisa 30%, 70%).")
			Me.H2("Contoh nyata di reaktor ini")
			Me.Bullet("PLC BACA suhu (AI ""TT_101"") = 82 °C.")
			Me.Bullet("Suhu terlalu tinggi → PLC TUTUP kran steam (AO ""TCV_02"" = 0%).")
			Me.Bullet("PLC BUKA kran pendingin (AO ""TCV_03"" = 100%).")
			Me.Bullet("PLC cek saklar level tinggi (DI ""LSH_101""). Kalau ON → berhenti isi.")
			Me.P("Lihat semua sinyal lengkap di bab 4, atau tombol ▦ Tabel Tag di jendela utama.")
		End Sub

		Private Sub Topic_Scaling()
			Me.H1("Membaca angka sensor (4000–20000)")
			Me.P("Ini bagian yang sering membingungkan pemula, tapi sebenarnya mudah. Angka analog TIDAK dikirim sebagai ""82 °C"". Ia dikirim sebagai angka mentah (raw) antara 4000 dan 20000.")
			Me.H2("Aturannya cuma satu")
			Me.Bullet2("4000", Me.C_ACC, "= 0%   (paling kecil / batas bawah sensor)")
			Me.Bullet2("20000", Me.C_ACC, "= 100% (paling besar / batas atas sensor)")
			Me.P("Kenapa begini? Karena sensor industri nyata memakai arus 4–20 mA. Angka 4000–20000 hanyalah 4–20 mA dikali 1000. Ini standar, ikuti saja.")
			Me.H2("Contoh: sensor suhu TT_101 (rentang 0–150 °C)")
			Me.Bullet("Raw 4000  → 0 °C")
			Me.Bullet("Raw 20000 → 150 °C")
			Me.Bullet("Raw 12000 → 75 °C (tepat di tengah)")
			Me.H2("Rumus mengubah raw → nilai asli")
			Me.Code("nilai = min + (raw - 4000) / 16000 × (max - min)" & vbCrLf & vbCrLf & "contoh suhu:" & vbCrLf & "  = 0 + (12000 - 4000) / 16000 × (150 - 0)" & vbCrLf & "  = 0 + 0.5 × 150" & vbCrLf & "  = 75 °C")
			Me.H2("Sebaliknya: nilai asli → raw (untuk perintah AO)")
			Me.Code("raw = 4000 + (nilai - min) / (max - min) × 16000" & vbCrLf & vbCrLf & "mau buka kran 50%:" & vbCrLf & "  = 4000 + (50 - 0) / (100 - 0) × 16000" & vbCrLf & "  = 4000 + 0.5 × 16000" & vbCrLf & "  = 12000")
			Me.Note("Rumus di atas hanya untuk PAHAM KONSEPnya. Di software Machine Expert, Anda TIDAK menulis rumus ini sendiri — pakai function block siap pakai FB_Scaling (lihat bab 9) yang sudah menghitung persis rumus ini untuk Anda.")
		End Sub

		Private Sub Topic_TagList()
			Me.H1("Daftar tombol & sensor (tag)")
			Me.P("Inilah 23 ""tag"" yang harus Anda kenal. Nama tag di program PLC = Application.GVL.<Tag>.")
			Me.H2("Sensor yang PLC BACA (AI — angka)")
			Me.TagRow("TT_101", "Suhu cairan", "0–150 °C")
			Me.TagRow("PT_102", "Tekanan", "0–6 bar")
			Me.TagRow("LT_103", "Level isi tangki", "0–100 %")
			Me.TagRow("AT_pH", "Keasaman (pH)", "0–14")
			Me.TagRow("AT_DO", "Oksigen terlarut", "0–100 %")
			Me.TagRow("IT_Agit", "Arus motor pengaduk", "0–30 A")
			Me.H2("Perintah angka yang PLC ATUR (AO — 0–100%)")
			Me.TagRow("TCV_02", "Bukaan kran STEAM (pemanas)", "0–100 %")
			Me.TagRow("TCV_03", "Bukaan kran COOLING (pendingin)", "0–100 %")
			Me.TagRow("AO_Agit", "Kecepatan pengaduk (100% = 300 rpm)", "0–100 %")
			Me.H2("Status ON/OFF yang PLC BACA (DI)")
			Me.TagRow("ZSO_FV01 / ZSC_FV01", "Kran Feed A sudah BUKA / TUTUP penuh?", "ON/OFF")
			Me.TagRow("ZSO_FV05 / ZSC_FV05", "Kran Feed B sudah BUKA / TUTUP penuh?", "ON/OFF")
			Me.TagRow("ZSO_DV04 / ZSC_DV04", "Kran Drain sudah BUKA / TUTUP penuh?", "ON/OFF")
			Me.TagRow("XR_Agit", "Pengaduk benar-benar berputar?", "ON/OFF")
			Me.TagRow("LSH_101", "Level TERLALU TINGGI (≥95%)", "ON/OFF")
			Me.TagRow("PSH_102", "Tekanan TERLALU TINGGI (≥4.5 bar)", "ON/OFF")
			Me.TagRow("TSH_101", "Suhu TERLALU TINGGI (≥95 °C)", "ON/OFF")
			Me.H2("Perintah ON/OFF yang PLC KIRIM (DO)")
			Me.TagRow("FV_01", "Buka kran isi bahan A (asam)", "ON/OFF")
			Me.TagRow("FV_05", "Buka kran isi bahan B (basa)", "ON/OFF")
			Me.TagRow("DV_04", "Buka kran buang/drain", "ON/OFF")
			Me.TagRow("M_Agit", "Jalankan motor pengaduk", "ON/OFF")
			Me.Note("""ZS"" = limit switch posisi kran. ZSO = Zwitch Open, ZSC = Zwitch Closed. Gunakan ini untuk memastikan kran benar-benar sudah bergerak sebelum lanjut.")
		End Sub

		Private Sub Topic_Sequence()
			Me.H1("Resep batch: urutan langkah")
			Me.P("Membuat 1 batch produk = mengikuti resep berurutan, seperti memasak. Setiap langkah punya SYARAT PINDAH ke langkah berikutnya. Ini disebut SEQUENCE (SFC).")
			Me.Step_(1, "ISI BAHAN A", Me.C_ACC, "Buka FV_01. Nyalakan pengaduk (M_Agit + AO_Agit 50%).", "Pindah saat: Level (LT_103) ≥ 40%. Lalu tutup FV_01.")
			Me.Step_(2, "ISI BAHAN B", Me.C_ACC, "Buka FV_05 (FV_01 sudah tutup).", "Pindah saat: Level ≥ 70%. Lalu tutup FV_05.")
			Me.Step_(3, "PANASKAN", Me.C_AMBER, "Buka kran steam TCV_02 pelan-pelan sampai suhu naik. Pendingin siaga.", "Pindah saat: Suhu (TT_101) ≥ 78 °C.")
			Me.Step_(4, "REAKSI", Me.C_RED, "Jaga suhu ±80 °C. Reaksi ini MENGHASILKAN panas sendiri, jadi biasanya perlu sedikit COOLING (TCV_03) supaya tidak kebablasan.", "Pindah saat: timer reaksi selesai (mis. 5 menit) atau pH sudah stabil.")
			Me.Step_(5, "DINGINKAN", Me.C_ACC, "Tutup steam (TCV_02 = 0). Buka pendingin TCV_03 sampai suhu turun.", "Pindah saat: Suhu ≤ 40 °C.")
			Me.Step_(6, "BUANG (DISCHARGE)", Me.C_GREEN, "Matikan pengaduk. Buka kran drain DV_04.", "Pindah saat: Level ≤ 2% (tangki kosong).")
			Me.Step_(7, "SELESAI", Me.C_GREEN, "Semua perintah OFF. Batch selesai — tunggu operator untuk mulai batch baru.", "Kembali ke langkah 1 bila tombol Start ditekan lagi.")
			Me.Note("Angka isi tangki di simulator: bahan A ±9%/detik, bahan B ±7%/detik, drain ±11%/detik. Jadi mengisi sampai 40% butuh ±4–5 detik. Gunakan ini untuk memperkirakan waktu.")
		End Sub

		Private Sub Topic_Safety()
			Me.H1("Aturan keamanan (interlock)")
			Me.P("SEBELUM menjalankan resep, PLC harus selalu mengecek keamanan LEBIH DULU setiap saat. Aturan keamanan ini MENGALAHKAN resep — kalau bahaya, resep berhenti, keamanan menang.")
			Me.H2("Batas berbahaya di reaktor ini")
			Me.Warn("Suhu ≥ 95 °C (TSH_101 ON)  → TUTUP steam, BUKA pendingin penuh.")
			Me.Warn("Tekanan ≥ 4.5 bar (PSH_102 ON) → TUTUP steam, BUKA pendingin, STOP pengisian.")
			Me.Warn("Tekanan ≥ 5.5 bar → relief valve terbuka paksa. Ini sudah DARURAT — stop batch.")
			Me.Warn("Level ≥ 95% (LSH_101 ON) → paksa TUTUP FV_01 & FV_05 (jangan sampai luber).")
			Me.Warn("Pengaduk diperintah ON tapi XR_Agit OFF & arus tinggi → motor macet, matikan.")
			Me.H2("Kenapa reaksi bisa ""lari"" (runaway)?")
			Me.P("Reaksi kimia di sini eksotermik: makin panas → reaksi makin cepat → makin panas lagi. Kalau pendingin gagal, suhu & tekanan bisa meledak naik. Itu sebabnya selama fasa REAKSI pendingin harus aktif menyeimbangkan, bukan hanya menunggu.")
			Me.Note("Aturan emas: tulis blok keamanan di PALING ATAS program, dijalankan tiap scan, SEBELUM logika resep. Saat kondisi aman lagi, resep boleh lanjut.")
		End Sub

		Private Sub Topic_Setup()
			Me.H1("Setup project di Machine Expert (langkah nyata, sebelum ngoding)")
			Me.P("Bab ini urutan KLIK PER KLIK di software Machine Expert Logic Builder (Schneider Electric) — supaya project Anda siap sebelum menulis satu rung ladder pun.")
			Me.H2("Langkah 1 — Buat Project Baru")
			Me.Proc(1, "File > New Project… → pilih tipe ""Default Project"".")
			Me.Proc(2, "Controller: pilih tipe PLC Anda, mis. TM241C24R (Schneider Electric).")
			Me.Proc(3, "Controller name: bebas, mis. MyController.")
			Me.Proc(4, "Language for SR_Main: pilih ""Ladder Logic Diagram (LD)"".")
			Me.Proc(5, "Beri Name & Location project, klik OK.")
			Me.Note("SR_Main otomatis dibuat dan sudah terpasang di Task Configuration > MAST — task yang berjalan berulang-ulang tiap beberapa milidetik. Program Anda ditulis di SR_Main.")
			Me.H2("Langkah 2 — Buat semua Tag di GVL")
			Me.P("GVL (Global Variable List) = daftar semua nama tag (TT_101, FV_01, dst) yang bisa dipakai di seluruh program. Ini WAJIB diisi dulu sesuai reactor_tags.txt.")
			Me.Proc(1, "Di panel kiri ""Applications tree"", klik dua kali GVL.")
			Me.Proc(2, "Klik baris kosong paling bawah tabel untuk menambah baris baru.")
			Me.Proc(3, "Kolom Name → ketik nama tag PERSIS seperti di reactor_tags.txt, mis. TT_101.")
			Me.Proc(4, "Kolom Data type → ketik INT untuk tag AI/AO, atau BOOL untuk tag DI/DO.")
			Me.Proc(5, "Tekan Enter, ulangi sampai semua 23 tag selesai (6 AI, 3 AO, 10 DI, 4 DO).")
			Me.P("Ambil daftar lengkapnya dari jendela utama simulator: klik tombol ⭳ Export Tag TXT, lalu buka file reactor_tags.txt itu sebagai contekan nama & tipe.")
			Me.Note("Di dalam program (SR_Main), tag ditulis TANPA awalan — cukup TT_101, bukan Application.GVL.TT_101. Awalan itu hanya dipakai saat diakses dari LUAR project.")
			Me.H2("Langkah 3 — Aktifkan Library Toolbox (WAJIB untuk konversi angka)")
			Me.P("Machine Expert TIDAK punya fungsi bawaan bernama ""RawToEng"". Konversi raw 4000–20000 ↔ nilai asli dikerjakan pakai function block siap pakai FB_Scaling, dari library Toolbox (Schneider Electric). Library ini TIDAK aktif otomatis — harus ditambahkan manual, sekali saja per project:")
			Me.Proc(1, "Di Applications tree, klik dua kali Library Manager.")
			Me.Proc(2, "Klik tombol ""Add library"" (pojok kiri atas jendela).")
			Me.Proc(3, "Di jendela Add Library, buka kategori Util.")
			Me.Proc(4, "Pilih Toolbox (Schneider Electric) → klik OK.")
			Me.Warn("Kalau langkah ini dilewati: saat memakai FB_Scaling di ladder akan muncul error ""identifier not defined"" atau ""type not defined"" saat Build.")
			Me.Note("Setelah 3 langkah di atas selesai (project, tag GVL, library Toolbox aktif), lanjut ke bab 8 (hubungkan ke PLC SIM), lalu bab 9 untuk menulis ladder-nya.")
		End Sub

		Private Sub Topic_Connect()
			Me.H1("Hubungkan simulator ke PLC SIM")
			Me.P("Setelah project + tag GVL siap (bab 7), Anda menjalankan PLC secara SIMULASI di Machine Expert, lalu menyambungkan aplikasi reactor ini ke sana. Tidak perlu PLC fisik maupun kabel — semua di dalam satu PC.")
			Me.Note("Tips: sambungkan LEBIH DULU sebelum menulis logic yang rumit. Dengan tag GVL kosong pun koneksi sudah bisa diuji — pastikan ""pipa"" data jalan dulu, baru isi logic.")
			Me.H2("Langkah 1 — Jalankan PLC dalam mode Simulasi")
			Me.Proc(1, "Di Machine Expert, buka menu Online > Simulation (beri centang). Controller kini menjadi PLC virtual di PC Anda.")
			Me.Proc(2, "Build project: menu Build > Build (F11). Pastikan hasilnya 0 error.")
			Me.Proc(3, "Online > Login (Alt+F8). Bila muncul pertanyaan ""application not present / download?"", pilih Yes untuk men-download program ke PLC virtual.")
			Me.Proc(4, "Setelah login, jalankan PLC: Debug > Start (F5). Status PLC harus RUN (hijau), bukan STOP.")
			Me.Note("Saat mode Simulation aktif, CODESYS Gateway otomatis menyala di localhost. Node = ""MachineExpert_Simulation"", Port = 1217. Inilah yang dipakai simulator ini.")
			Me.H2("Langkah 2 — Klik CONNECT di aplikasi reactor")
			Me.Proc(1, "Buka aplikasi ReactorSimulator (jendela P&ID ini).")
			Me.Proc(2, "Di kotak KONEKSI (kanan atas): Host = 127.0.0.1 , Port = 1217.")
			Me.Proc(3, "Klik tombol ▶ CONNECT (hijau).")
			Me.Proc(4, "Status berubah jadi ● Connected dan judul atas jadi ● ONLINE (PLC). Angka ""Cycle"" harus bertambah terus — artinya data mengalir tiap ±200 ms.")
			Me.Note("Saat terhubung, panel KONTROL MANUAL otomatis TERKUNCI (PLC LOCK). Sekarang PROGRAM PLC Anda yang menyetir reaktor, bukan lagi tombol/slider manual.")
			Me.H2("Langkah 3 — Pastikan data benar-benar mengalir (2 arah)")
			Me.Bullet("Buka ▦ Tabel Tag. Kolom Raw pada AI (TT_101, LT_103, …) harus bergerak — itu nilai yang DIKIRIM simulator ke PLC.")
			Me.Bullet("Di Machine Expert (saat online), buka GVL. Nilai TT_101, LT_103, dst harus SAMA dengan yang tampil di Tabel Tag. Berarti arah Sim → PLC sudah benar.")
			Me.Bullet("Coba tulis satu output di PLC, mis. set TCV_02 := 12000 (force/write). Kran steam di P&ID harus ikut membuka ~50%. Berarti arah PLC → Sim juga benar.")
			Me.H2("Kalau gagal terhubung — cek ini")
			Me.Warn("Log ""GAGAL konek"" → PLC belum RUN atau Simulation belum aktif. Ulangi Login + Start (F5).")
			Me.Warn("Port bukan 1217 → pastikan Online > Simulation dicentang; port gateway simulasi default 1217.")
			Me.Warn("Log ""Write FAILED result=0x…"" → nama tag di GVL tidak sama PERSIS dengan tag simulator (beda huruf besar/kecil atau underscore). Cocokkan dengan file reactor_tags.txt.")
			Me.Warn("Semua Raw AI = 0 / tak bergerak → tag belum ada di GVL, atau PLC belum di-Login/RUN.")
			Me.H2("Urutan aman start / stop")
			Me.Proc(1, "Machine Expert: Login + Start (RUN) DAHULU.")
			Me.Proc(2, "ReactorSimulator: baru klik ▶ CONNECT.")
			Me.Proc(3, "Selesai: klik CONNECT lagi (jadi DISCONNECT) SEBELUM Logout PLC di Machine Expert.")
			Me.Note("Fisika reaktor tetap berjalan walau OFFLINE. Jadi Anda boleh berlatih mode manual (bab 10) tanpa PLC, lalu sambungkan PLC saat siap menguji logic otomatis.")
		End Sub

		Private Sub Topic_Code()
			Me.H1("Program Ladder + FB_Scaling")
			Me.P("CODESYS / Machine Expert mendukung bahasa LD (Ladder Diagram) — mirip rangkaian kabel & relay. Arus mengalir dari rel kiri ke rel kanan. Berikut simbol dasarnya:")
			Me.Code(" --| |--    kontak NO   : lewat bila bit ON" & vbCrLf & " --|/|--    kontak NC   : lewat bila bit OFF" & vbCrLf & " --( )--    coil        : menyalakan bit output" & vbCrLf & " --(S)--    set-coil    : kunci bit ON  (latch)" & vbCrLf & " --(R)--    reset-coil  : kunci bit OFF" & vbCrLf & " [ BOX ]    blok fungsi : MOVE, GE, LT, LIMIT, TON, RawToEng ...")
			Me.Note("Kontak & coil hanya untuk sinyal ON/OFF (DI/DO). Untuk ANGKA (AI/AO) pakai BOX: MOVE untuk menulis nilai, GE/LT untuk membandingkan.")
			Me.H2("A. Blok keamanan (rung paling atas, jalan tiap scan)")
			Me.P("Rung 1 — gabung dua alarm jadi satu flag (kontak paralel = OR):")
			Me.Code("  TSH_101" & vbCrLf & " ---| |----+----------------------------( )---  bTrip" & vbCrLf & "           |" & vbCrLf & "  PSH_102  |" & vbCrLf & " ---| |----+")
			Me.P("Rung 2 — bila bTrip: paksa steam = 0% dan cooling = 100% (BOX MOVE, EN dari kontak):")
			Me.Code("  bTrip        +---------------------+" & vbCrLf & " ---| |--------| MOVE            ENO |--" & vbCrLf & "               | 4000  --> TCV_02    |   (4000 = 0%)" & vbCrLf & "               +---------------------+" & vbCrLf & vbCrLf & "  bTrip        +---------------------+" & vbCrLf & " ---| |--------| MOVE            ENO |--" & vbCrLf & "               | 20000 --> TCV_03    |   (20000 = 100%)" & vbCrLf & "               +---------------------+")
			Me.P("Rung 3 — level tinggi paksa tutup kedua kran isi (reset-coil):")
			Me.Code("  LSH_101" & vbCrLf & " ---| |---------------------------------(R)---  FV_01" & vbCrLf & vbCrLf & "  LSH_101" & vbCrLf & " ---| |---------------------------------(R)---  FV_05")
			Me.H2("B. Baca sensor pakai FB_Scaling (raw → nilai asli)")
			Me.P("Ini dokumentasi RESMI FB_Scaling (persis seperti muncul di Input Assistant, panel Documentation di software Anda) — ""mengubah 1 nilai input jadi rentang output linear, dan mendeteksi error bila parameter tidak valid"":")
			Me.Code(" i_xEn        BOOL  VAR_INPUT   1:Enabled 0:Disabled" & vbCrLf & " i_rIput      REAL  VAR_INPUT   Value input to be scaled" & vbCrLf & " i_rMinIput   REAL  VAR_INPUT   Minimum Input Value" & vbCrLf & " i_rMaxIput   REAL  VAR_INPUT   Maximum Input Value" & vbCrLf & " i_rMinOput   REAL  VAR_INPUT   Minimum Output Value" & vbCrLf & " i_rMaxOput   REAL  VAR_INPUT   Maximum Output Value" & vbCrLf & " i_xErrRst    BOOL  VAR_INPUT   Reset Error" & vbCrLf & " ─────────────────────────────────────────────────" & vbCrLf & " q_xEn        BOOL  VAR_OUTPUT  Function Block Enabled" & vbCrLf & " q_xBusy      BOOL  VAR_OUTPUT  Busy status of the function block" & vbCrLf & " q_rOput      REAL  VAR_OUTPUT  Scaled Output" & vbCrLf & " q_xErr       BOOL  VAR_OUTPUT  Error" & vbCrLf & " q_uiErrId    UINT  VAR_OUTPUT  Error ID")
			Me.P("Cara pasang box FB_Scaling di ladder:")
			Me.Proc(1, "Seret elemen ""Box"" dari panel Toolbox (kanan) ke rung kosong.")
			Me.Proc(2, "Klik nama box (tertulis ???), ketik ""sca"" di kotak pencarian Input Assistant.")
			Me.Proc(3, "Pilih FB_Scaling (tipe FUNCTION_BLOCK) → OK.")
			Me.Proc(4, "Jendela Auto Declare muncul → beri nama instance yang jelas, mis. sclTemp → OK.")
			Me.Proc(5, "Klik tiap pin di sisi box, ketik sumber/tujuannya (lihat tabel bawah).")
			Me.P("Isi pin untuk membaca TT_101 (suhu, rentang asli 0–150 °C):")
			Me.Code("  i_xEn        := TRUE           (selalu aktif)" & vbCrLf & "  i_rIput      := GVL.TT_101      (raw, INT -> REAL otomatis, aman)" & vbCrLf & "  i_rMinIput   := 4000.0" & vbCrLf & "  i_rMaxIput   := 20000.0" & vbCrLf & "  i_rMinOput   := 0.0             (rentang asli MIN)" & vbCrLf & "  i_rMaxOput   := 150.0           (rentang asli MAX)" & vbCrLf & "  i_xErrRst    := FALSE" & vbCrLf & "  --------------------------------" & vbCrLf & "  q_rOput      --> rTemp          (REAL, inilah suhu asli siap pakai)" & vbCrLf & "  q_xErr       --> bErrTemp       (opsional: ON bila parameter salah)")
			Me.P("Ulangi 1 box FB_Scaling per sensor AI, ganti i_rMinOput/i_rMaxOput sesuai rentangnya:")
			Me.Code(" LT_103   0 .. 100   -> rLevel" & vbCrLf & " PT_102   0 .. 6     -> rPress" & vbCrLf & " AT_pH    0 .. 14    -> rPH" & vbCrLf & " AT_DO    0 .. 100   -> rDO" & vbCrLf & " IT_Agit  0 .. 30    -> rIagit")
			Me.H2("C. Kirim perintah pakai FB_Scaling (nilai asli → raw)")
			Me.P("Arahnya DIBALIK: sekarang input FB_Scaling adalah nilai asli (0–100%), output-nya raw. Contoh menulis bukaan steam TCV_02 dari variabel rSteamCmd (0–100%):")
			Me.Code("  i_xEn        := TRUE" & vbCrLf & "  i_rIput      := rSteamCmd       (nilai asli 0-100%, REAL)" & vbCrLf & "  i_rMinIput   := 0.0" & vbCrLf & "  i_rMaxIput   := 100.0" & vbCrLf & "  i_rMinOput   := 4000.0" & vbCrLf & "  i_rMaxOput   := 20000.0" & vbCrLf & "  i_xErrRst    := FALSE" & vbCrLf & "  --------------------------------" & vbCrLf & "  q_rOput      --> rRawSteam      (REAL, MASIH perlu 1 langkah lagi!)")
			Me.Warn("q_rOput bertipe REAL, sedangkan GVL.TCV_02 bertipe INT. REAL -> INT TIDAK otomatis (beda dengan INT -> REAL yang otomatis aman). Tambah 1 box lagi: REAL_TO_INT.")
			Me.Code("  GVL.TCV_02 := REAL_TO_INT(rRawSteam);" & vbCrLf & "  (pakai box fungsi REAL_TO_INT, atau Assignment box, sebelum menulis ke tag INT)")
			Me.Note("Untuk perintah dengan nilai TETAP (mis. buka pengaduk selalu 50%), Anda boleh langsung MOVE angka raw yang sudah dihitung manual (bab 3) — tidak wajib pakai FB_Scaling. FB_Scaling paling berguna untuk nilai yang BERUBAH-UBAH, mis. keluaran PID.")
			Me.H2("D. Sequence pakai bit langkah (Step) + set/reset")
			Me.P("Tiap langkah = satu bit BOOL (Step10, Step20, ...). Transisi memakai (S) untuk langkah baru dan (R) untuk langkah lama. Contoh 2 langkah pertama:")
			Me.P("Rung — mulai batch (Idle → Step10):")
			Me.Code("  bStart   +---------+" & vbCrLf & " ---| |----| LT      |--+-------------(S)--- Step10" & vbCrLf & "           | rLevel  |  |" & vbCrLf & "           | 2.0     |  +-------------(R)--- Step0" & vbCrLf & "           +---------+   (rLevel < 2.0 = tangki kosong)")
			Me.P("Rung — aksi Step10 (isi A): pengaduk ON, buka FV_01 (kecuali level tinggi):")
			Me.Code("  Step10" & vbCrLf & " ---| |--------------------------------( )--- M_Agit" & vbCrLf & vbCrLf & "  Step10   LSH_101" & vbCrLf & " ---| |-----|/|------------------------( )--- FV_01" & vbCrLf & vbCrLf & "  Step10       +---------------------+" & vbCrLf & " ---| |--------| MOVE            ENO |--" & vbCrLf & "               | 12000 --> AO_Agit   |   (12000 = 50% = 150 rpm)" & vbCrLf & "               +---------------------+")
			Me.P("Rung — transisi Step10 → Step20 saat level ≥ 40%:")
			Me.Code("  Step10   +---------+" & vbCrLf & " ---| |----| GE      |--+-------------(S)--- Step20" & vbCrLf & "           | rLevel  |  |" & vbCrLf & "           | 40.0    |  +-------------(R)--- Step10" & vbCrLf & "           +---------+")
			Me.H2("E. Sisa langkah ikut pola yang sama")
			Me.P("Ganti kontak pemicu & box perbandingan sesuai tabel ini (semua pakai (S) step baru, (R) step lama):")
			Me.Code(" Step20 ISI B    : buka FV_05      -> pindah bila  rLevel GE 70" & vbCrLf & " Step30 PANASKAN : MOVE 16800->TCV_02 (80%) -> bila rTemp GE 78" & vbCrLf & " Step40 REAKSI   : TON T#5M (tahan) -> bila timer.Q = ON" & vbCrLf & " Step50 DINGINKAN: TCV_02=4000, TCV_03=20000 -> bila rTemp LE 40" & vbCrLf & " Step60 BUANG    : M_Agit OFF, DV_04 ON -> bila rLevel LE 2" & vbCrLf & " Step70 SELESAI  : semua OFF -> bila bAck = ON kembali ke Step0")
			Me.Note("Timer TON di ladder: box [TON] dengan IN dari kontak Step40, PT:=T#5M, output Q dipakai sebagai kontak pemicu transisi. Versi Structured Text lengkap ada di file PLC_LOGIC_HELP.md di folder project.")
		End Sub

		Private Sub Topic_Practice()
			Me.H1("Latihan pertama (mode manual)")
			Me.P("Sebelum menulis program, rasakan dulu reaktornya pakai tangan. Saat BELUM terhubung ke PLC (OFFLINE), panel ""KONTROL MANUAL"" di jendela utama aktif. Coba langkah ini:")
			Me.Step_(1, "Isi tangki", Me.C_ACC, "Klik tombol FV_01 Feed A (jadi hijau). Lihat Level di trend naik.", "Klik lagi untuk menutup saat level ±40%.")
			Me.Step_(2, "Aduk", Me.C_ACC, "Klik M_Agit Motor, lalu geser slider AO_Agit ke ±50%.", "Perhatikan arus IT_Agit dan DO naik di Tabel Tag.")
			Me.Step_(3, "Panaskan", Me.C_AMBER, "Geser slider TCV_02 Steam ke 60–80%. Amati suhu (garis merah di trend) naik.", "Perhatikan tekanan ikut naik saat panas.")
			Me.Step_(4, "Amati bahaya", Me.C_RED, "Terus panaskan. Saat suhu ≥95 °C, sensor TSH_101 jadi ON di Tabel Tag.", "Inilah momen di mana program PLC seharusnya bertindak otomatis.")
			Me.Step_(5, "Dinginkan & buang", Me.C_GREEN, "Turunkan TCV_02 ke 0, naikkan TCV_03. Setelah dingin, klik DV_04 Drain.", "Level akan turun sampai kosong.")
			Me.Note("Buka tombol ▦ Tabel Tag untuk melihat SEMUA angka & raw (4000–20000) bergerak live sambil Anda bermain. Ini cara terbaik memahami apa yang ""dilihat"" PLC.")
			Me.H2("Setelah paham manual, baru:")
			Me.Bullet("Tulis program di CODESYS mengikuti bab 5–7 & 9.")
			Me.Bullet("Jalankan PLC SIM, klik CONNECT di jendela utama (langkah rinci di bab 8).")
			Me.Bullet("Saat terhubung, kontrol manual terkunci — sekarang PROGRAM Anda yang menyetir.")
			Me.Bullet("Amati apakah sequence berjalan benar & aman. Perbaiki, ulangi.")
		End Sub

		Private Sub Topic_Glossary()
			Me.H1("Istilah singkat")
			Me.Gloss("PLC", "Komputer industri yang menjalankan program kontrol.")
			Me.Gloss("Tag / Variabel", "Nama sebuah sinyal (mis. TT_101 = suhu).")
			Me.Gloss("GVL", "Global Variable List — daftar semua variabel di CODESYS.")
			Me.Gloss("Scan / Cycle", "Satu putaran program PLC (baca input → hitung → tulis output). Berulang cepat.")
			Me.Gloss("Sequence / SFC", "Rangkaian langkah berurutan (resep) dengan syarat pindah antar langkah.")
			Me.Gloss("Interlock", "Aturan keamanan yang memblokir aksi berbahaya.")
			Me.Gloss("Setpoint (SP)", "Nilai target yang diinginkan (mis. suhu target 80 °C).")
			Me.Gloss("PID", "Cara otomatis menjaga nilai di setpoint dengan mengatur output halus.")
			Me.Gloss("Limit Switch (ZS)", "Saklar yang memberitahu posisi kran: sudah buka/tutup penuh.")
			Me.Gloss("Raw", "Angka mentah analog 4000–20000 (= sinyal 4–20 mA × 1000).")
			Me.Gloss("Eng / Engineering", "Nilai asli yang mudah dibaca manusia (°C, bar, %).")
			Me.Gloss("Eksotermik", "Reaksi yang MELEPAS panas (bisa memanaskan dirinya sendiri).")
			Me.Gloss("Batch", "Satu siklus produksi dari isi → reaksi → buang.")
			Me.Gloss("Split-range", "Satu output kontrol dipecah ke dua kran (mis. panas & dingin).")
		End Sub

		Private Sub Topic_FullCode()
			Me.H1("Program lengkap SR_Main (Ladder)")
			Me.P("Ini SELURUH program PLC Anda — 18 network — digambar sebagai Ladder Diagram (LD), sama seperti tampilan di Machine Expert.")
			Me.Code("Legenda:  -| |- NO    -|/|- NC    -( )- coil    -(/)- coil negasi" & vbCrLf & "          [..] box (GE/LT/GT/LE/MOVE/TON/FB_Scaling)   + cabang OR")
			Me.H2("Network 1 — DIGITAL INPUT  (GVL → image lokal)")
			Me.Code("GVL.ZSO_FV01 -| |-----------------( )- ZSO_FV01" & vbCrLf & "GVL.ZSC_FV01 -| |-----------------( )- ZSC_FV01" & vbCrLf & "GVL.ZSO_FV05 -| |-----------------( )- ZSO_FV05" & vbCrLf & "GVL.ZSC_FV05 -| |-----------------( )- ZSC_FV05" & vbCrLf & "GVL.ZSO_DV04 -| |-----------------( )- ZSO_DV04" & vbCrLf & "GVL.ZSC_DV04 -| |-----------------( )- ZSC_DV04" & vbCrLf & "GVL.XR_Agit  -| |-----------------( )- XR_Agit" & vbCrLf & "GVL.LSH_101  -| |-----------------( )- LSH_101" & vbCrLf & "GVL.PSH_102  -| |-----------------( )- PSH_102" & vbCrLf & "GVL.TSH_101  -| |-----------------( )- TSH_101")
			Me.P("Penjelasan: menyalin semua sinyal ON/OFF dari PLC (GVL) ke variabel lokal agar dipakai logic. ZSO/ZSC = limit switch valve buka/tutup, XR_Agit = umpan balik mixer berputar, LSH/PSH/TSH = alarm level/tekanan/suhu tinggi. Network ini hanya MEMBACA — belum ada keputusan.")
			Me.H2("Network 2 — DIGITAL OUTPUT  (image lokal → GVL)")
			Me.Code("FV_01  -| |-----------------------( )- GVL.FV_01" & vbCrLf & "FV_05  -| |-----------------------( )- GVL.FV_05" & vbCrLf & "DV_04  -| |-----------------------( )- GVL.DV_04" & vbCrLf & "M_Agit -| |-----------------------( )- GVL.M_Agit")
			Me.P("Penjelasan: kebalikan N1 — hasil keputusan logic (FV_01, FV_05, DV_04, M_Agit) ditulis ke tag GVL, lalu simulator menggerakkan valve & motor sesuai bit ini.")
			Me.H2("Network 3 — ANALOG INPUT  (baca 6 AI via FB_Scaling)")
			Me.Code("          +------ FB_Scaling ------+" & vbCrLf & "  TRUE ----|i_xEn         q_rOput |---- TT_101" & vbCrLf & "GVL.TT_101-|i_rIput               |" & vbCrLf & "  4000 ----|i_rMinIput            |" & vbCrLf & " 20000 ----|i_rMaxIput            |" & vbCrLf & "     0 ----|i_rMinOput            |" & vbCrLf & "   150 ----|i_rMaxOput            |" & vbCrLf & "          +-----------------------+" & vbCrLf & vbCrLf & "ulangi 1 box per AI (i_rMinIput=4000, i_rMaxIput=20000):" & vbCrLf & "  TT_101 : out 0..150     PT_102 : out 0..6" & vbCrLf & "  LT_103 : out 0..100     AT_pH  : out 0..14" & vbCrLf & "  AT_DO  : out 0..100     IT_Agit: out 0..30  <- perbaiki (skrg 100)")
			Me.P("Penjelasan: tiap sensor dikirim sebagai angka mentah 4000–20000. FB_Scaling mengubahnya ke satuan asli — i_rMinIput/MaxIput = 4000/20000 (rentang raw), i_rMinOput/MaxOput = rentang asli sensor. Hasil q_rOput (mis. TT_101 dalam °C) dipakai untuk perbandingan di network berikutnya.")
			Me.H2("Network 4 — ANALOG OUTPUT  (tulis 3 AO)")
			Me.Code("          +------ FB_Scaling ------+   +-- REAL_TO_INT --+" & vbCrLf & "  TRUE ----|i_xEn         q_rOput |-X-|EN           ENO|- GVL.TCV_02" & vbCrLf & "SET_TCV_02-|i_rIput               |   +----------------+" & vbCrLf & "     0 ----|i_rMinIput            |   (X = FB_Scaling_TCV_02_OUTPUT)" & vbCrLf & "   100 ----|i_rMaxIput            |" & vbCrLf & "  4000 ----|i_rMinOput            |" & vbCrLf & " 20000 ----|i_rMaxOput            |" & vbCrLf & "          +-----------------------+" & vbCrLf & vbCrLf & "ulangi: SET_TCV_03 -> GVL.TCV_03  (in 0..100)" & vbCrLf & "        SET_AO_Agit-> GVL.AO_Agit (in 0..300 rpm)")
			Me.P("Penjelasan: kebalikan N3 — setpoint 0–100% (mis. SET_TCV_02) diubah jadi raw 4000–20000. Karena tag GVL bertipe INT sedang hasil FB_Scaling REAL, wajib lewat REAL_TO_INT sebelum ditulis. Khusus AO_Agit inputnya 0–300 (rpm).")
			Me.H2("Network 5 — START PROSES  (latch)")
			Me.Code("START_BATCH   EMERGENCY_STOP            RUN_PROSES" & vbCrLf & "---| |----+------|/|--------------------( )" & vbCrLf & "RUN_PROSES|" & vbCrLf & "---| |----+")
			Me.P("Penjelasan: rung 'seal-in' (self-latch). START_BATCH menyalakan RUN_PROSES, lalu kontak RUN_PROSES paralel menahannya tetap ON walau tombol dilepas. EMERGENCY_STOP (kontak NC) memutus semuanya. RUN_PROSES = izin utama seluruh sequence.")
			Me.H2("Network 6 — ISI REAKTAN A")
			Me.Code("RUN_PROSES  CLOSE_FV_01               FV_01" & vbCrLf & "---| |--------|/|----------------------( )")
			Me.P("Penjelasan: selama proses jalan dan belum ada perintah tutup (CLOSE_FV_01 OFF), FV_01 dibuka → reaktan A masuk, level naik.")
			Me.H2("Network 7 — STOP ISI A saat LEVEL 30%")
			Me.Code("RUN_PROSES  [LT_103>=30]  PROSES_FINISH   CLOSE_FV_01" & vbCrLf & "---| |----+---------------|/|-------------( )" & vbCrLf & "CLOSE_FV_01|" & vbCrLf & "---| |----+")
			Me.P("Penjelasan: begitu level ≥ 30%, CLOSE_FV_01 di-set dan mengunci diri (kontak CLOSE_FV_01 paralel) agar tetap tertutup walau level berubah. Reset hanya saat PROSES_FINISH. Akibatnya FV_01 di N6 menutup.")
			Me.H2("Network 8 — ISI REAKTAN B")
			Me.Code("RUN_PROSES CLOSE_FV_01 CLOSE_FV_05     FV_05" & vbCrLf & "---| |-------| |---------|/|------------( )")
			Me.P("Penjelasan: reaktan B (FV_05) baru boleh masuk SETELAH A selesai (CLOSE_FV_01 ON) dan belum ada perintah tutup B.")
			Me.H2("Network 9 — STOP ISI B saat LEVEL 70%")
			Me.Code("RUN_PROSES CLOSE_FV_01 [LT_103>=70] PROSES_FINISH  CLOSE_FV_05" & vbCrLf & "---| |-------| |------+--------------|/|------------( )" & vbCrLf & "CLOSE_FV_05          |" & vbCrLf & "---| |---------------+")
			Me.P("Penjelasan: sama seperti N7 tapi ambang 70%. Level ≥ 70% → CLOSE_FV_05 mengunci → FV_05 menutup.")
			Me.H2("Network 10 — MIXER BERTAHAP (rpm ikut level)")
			Me.Code("RUN_PROSES [LT_103>0]  [LT_103<30]  [MOVE 100->SET_AO_Agit]  M_Agit" & vbCrLf & "---| |--------+-----------------------------------------------( )" & vbCrLf & "RUN_PROSES [LT_103>30] [LT_103<40]  [MOVE 200->SET_AO_Agit]  M_Agit" & vbCrLf & "---| |--------+-----------------------------------------------( )" & vbCrLf & "RUN_PROSES [LT_103>40] [LT_103<100] [MOVE 300->SET_AO_Agit]  M_Agit" & vbCrLf & "---| |--------+-----------------------------------------------( )" & vbCrLf & "RUN_PROSES                                                   M_Agit" & vbCrLf & "---|/|---------------------------------------------------------(/)")
			Me.P("Penjelasan: mixer berjalan dengan kecepatan bertingkat mengikuti level — 0–30% → 100 rpm, 30–40% → 200 rpm, 40–100% → 300 rpm (agar tidak muncrat saat isi masih sedikit). M_Agit di-ON-kan selama RUN_PROSES; rung terakhir (coil negasi) mematikan M_Agit saat proses berhenti. Ingat: mixer butuh M_Agit ON, bukan hanya speed.")
			Me.H2("Network 11 — STOP MIXER")
			Me.Code("RUN_PROSES   [MOVE 0 -> SET_AO_Agit]" & vbCrLf & "---|/|-------+")
			Me.P("Penjelasan: saat proses tidak jalan (RUN_PROSES OFF), kecepatan mixer dipaksa 0.")
			Me.H2("Network 12 — PEMANASAN (steam 0/100%)")
			Me.Code("RUN_PROSES  STOP_SQUNCE_PEMANASAN  STOP_PEMANASAN  [LT_103>30]" & vbCrLf & "---| |----------|/|------------------|/|---------+--[MOVE 100->SET_TCV_02]" & vbCrLf & "STOP_PEMANASAN         |" & vbCrLf & "---| |----------+      |" & vbCrLf & "STOP_SQUNCE_PEMANASAN  +----[MOVE 0 -> SET_TCV_02]" & vbCrLf & "---| |----------+" & vbCrLf & "RUN_PROSES" & vbCrLf & "---|/|---------------[MOVE 0 -> SET_TCV_02]")
			Me.P("Penjelasan: steam dibuka penuh (SET_TCV_02 = 100%) saat proses jalan, level > 30%, dan belum stop. Bila STOP_PEMANASAN (suhu tercapai) atau STOP_SQUNCE_PEMANASAN (timer selesai) → steam 0. Bila proses berhenti → steam 0. Ini kontrol on/off sederhana.")
			Me.H2("Network 13 — STOP PEMANASAN (suhu 78°C)")
			Me.Code("RUN_PROSES  [TT_101>78]                STOP_PEMANASAN" & vbCrLf & "---| |----------+----------------------( )")
			Me.P("Penjelasan: set STOP_PEMANASAN saat suhu TT_101 > 78 °C. Bit ini menghentikan steam (N12) sekaligus memicu timer (N14).")
			Me.H2("Network 14 — TIMER PEMANASAN (tahan 50 s)")
			Me.Code("RUN_PROSES STOP_PEMANASAN  +--- TON_0 ---+       TON_DONE" & vbCrLf & "---| |--------| |----------|IN         Q |-------( )" & vbCrLf & "                    T#50S -|PT        ET |" & vbCrLf & "                           +-------------+" & vbCrLf & "TON_DONE          PROSES_FINISH        STOP_SQUNCE_PEMANASAN" & vbCrLf & "---| |----+----------|/|----------------( )" & vbCrLf & "STOP_SQUNCE_PEMANASAN|" & vbCrLf & "---| |----+")
			Me.P("Penjelasan: setelah suhu tercapai, TON_0 menghitung 50 detik (waktu tahan/reaksi). Saat selesai (TON_DONE), STOP_SQUNCE_PEMANASAN mengunci — menandai fasa panas selesai dan mengizinkan pendinginan.")
			Me.H2("Network 15 — PENDINGINAN (cooling 0/100%)")
			Me.Code("RUN_PROSES STOP_SQUNCE_PEMANASAN STOP_SQUNCE_PENDINGINAN" & vbCrLf & "---| |--------| |------------------|/|---+--[MOVE 100->SET_TCV_03]" & vbCrLf & "STOP_SQUNCE_PENDINGINAN                  |" & vbCrLf & "---| |------------------+----------------+--[MOVE 0 -> SET_TCV_03]" & vbCrLf & "RUN_PROSES" & vbCrLf & "---|/|-------------------[MOVE 0 -> SET_TCV_03]")
			Me.P("Penjelasan: setelah panas selesai (STOP_SQUNCE_PEMANASAN), cooling dibuka penuh (SET_TCV_03 = 100%) sampai perintah stop pendinginan. Strukturnya sama seperti pemanasan.")
			Me.H2("Network 16 — STOP PENDINGINAN (suhu 28°C)")
			Me.Code("RUN_PROSES STOP_SQUNCE_PEMANASAN [TT_101<28] PROSES_FINISH  STOP_SQUNCE_PENDINGINAN" & vbCrLf & "---| |--------| |-----------------+-----------|/|-----------( )" & vbCrLf & "STOP_SQUNCE_PENDINGINAN           |" & vbCrLf & "---| |---------------------------+")
			Me.P("Penjelasan: set STOP_SQUNCE_PENDINGINAN saat suhu turun < 28 °C (mengunci diri, reset saat FINISH). Menghentikan cooling (N15) dan mengizinkan discharge.")
			Me.H2("Network 17 — DISCHARGE")
			Me.Code("RUN_PROSES STOP_SQUNCE_PENDINGINAN       DV_04" & vbCrLf & "---| |----------| |----------------------( )")
			Me.P("Penjelasan: setelah pendinginan selesai, valve drain DV_04 dibuka untuk mengeluarkan produk. Level mulai turun.")
			Me.H2("Network 18 — FINISH (pH 6.9..7.5 & kosong)")
			Me.Code("RUN_PROSES STOP_SQUNCE_PENDINGINAN" & vbCrLf & "---| |----------| |---------+" & vbCrLf & "  [AT_pH>6.9] [AT_pH<=7.5] [LT_103<=0]        PROSES_FINISH" & vbCrLf & "------+---------+-----------+-----------------( )")
			Me.P("Penjelasan: batch dinyatakan selesai bila pendinginan selesai, pH 6.9–7.5 (produk sesuai spek), DAN tangki kosong (LT_103 ≤ 0). PROSES_FINISH lalu mereset semua latch (CLOSE_FV_01/05, STOP_SQUNCE_*) sehingga siklus bisa mulai lagi.")
			Me.H2("Alur ringkas")
			Me.P("START → isi A (→30%) → isi B (→70%) → mixer 100/200/300 rpm ikut level → panaskan sampai 78 °C → tahan 50 s → dinginkan sampai 28 °C → drain → cek pH 6.9–7.5 & kosong → FINISH.")
			Me.H2("Yang masih perlu diperbaiki")
			Me.Warn("IT_Agit: FB_Scaling pakai i_rMaxOput=100, seharusnya 30 (arus sim 0–30 A).")
			Me.Warn("Interlock TSH_101/PSH_102/LSH_101 disalin tapi belum dievaluasi — tambahkan trip di atas N5 (bab 6).")
			Me.Note("PROSES_FINISH me-reset semua latch tapi RUN_PROSES tetap ON → batch berulang otomatis. Kalau mau sekali jalan, reset RUN_PROSES saat PROSES_FINISH. Versi rinci ada di PLC_LOGIC_HELP.md bagian 11.")
		End Sub

		Private Sub Append(text As String, col As Color, size As Single, style As FontStyle, Optional isMono As Boolean = False)
			Me._rtb.SelectionStart = Me._rtb.TextLength
			Me._rtb.SelectionLength = 0
			Me._rtb.SelectionColor = col
			Me._rtb.SelectionFont = New Font(If(isMono, "Consolas", "Segoe UI"), size, style)
			Me._rtb.AppendText(text)
		End Sub

		Private Sub H1(text As String)
			Me.Append(text + vbCrLf, Me.C_ACC, 14F, FontStyle.Bold, False)
			Me.Append(vbCrLf, Me.C_TEXT, 5F, FontStyle.Regular, False)
		End Sub

		Private Sub H2(text As String)
			Me.Append(vbCrLf + text + vbCrLf, Me.C_PURPLE, 10.5F, FontStyle.Bold, False)
		End Sub

		Private Sub P(text As String)
			Me.Append(text + vbCrLf, Me.C_TEXT, 9.5F, FontStyle.Regular, False)
		End Sub

		Private Sub Bullet(text As String)
			Me.Append("   •  ", Me.C_ACC, 9.5F, FontStyle.Bold, False)
			Me.Append(text + vbCrLf, Me.C_TEXT, 9.5F, FontStyle.Regular, False)
		End Sub

		Private Sub Bullet2(label As String, labelCol As Color, text As String)
			Me.Append("   ", Me.C_TEXT, 9.5F, FontStyle.Regular, False)
			Me.Append(label + "  ", labelCol, 9.5F, FontStyle.Bold, False)
			Me.Append(text + vbCrLf, Me.C_TEXT, 9.5F, FontStyle.Regular, False)
		End Sub

		Private Sub Proc(no As Integer, text As String)
			Me.Append("   " + Conversions.ToString(no) + ".  ", Me.C_AMBER, 9.5F, FontStyle.Bold, False)
			Me.Append(text + vbCrLf, Me.C_TEXT, 9.5F, FontStyle.Regular, False)
		End Sub

		Private Sub Note(text As String)
			Me.Append(vbCrLf & "💡 " + text + vbCrLf, Me.C_GREEN, 9.5F, FontStyle.Italic, False)
		End Sub

		Private Sub Warn(text As String)
			Me.Append("   ⚠ ", Me.C_RED, 9.5F, FontStyle.Bold, False)
			Me.Append(text + vbCrLf, Me.C_AMBER, 9.5F, FontStyle.Regular, False)
		End Sub

		Private Sub Code(text As String)
			Me.Append(vbCrLf, Me.C_TEXT, 3F, FontStyle.Regular, False)
			Me.Append(text + vbCrLf, Color.FromArgb(125, 211, 252), 9F, FontStyle.Regular, True)
			Me.Append(vbCrLf, Me.C_TEXT, 3F, FontStyle.Regular, False)
		End Sub

		Private Sub TagRow(tag As String, desc As String, range As String)
			Me.Append("   " + tag, Me.C_ACC, 9F, FontStyle.Bold, True)
			Me.Append("  —  " + desc, Me.C_TEXT, 9.5F, FontStyle.Regular, False)
			Me.Append("  (" + range + ")" & vbCrLf, Me.C_DIM, 9F, FontStyle.Italic, False)
		End Sub

		Private Sub Step_(no As Integer, title As String, col As Color, aksi As String, syarat As String)
			Me.Append(String.Concat(New String() { vbCrLf & "  ▶ Langkah ", Conversions.ToString(no), " — ", title, vbCrLf }), col, 10.5F, FontStyle.Bold, False)
			Me.Append("      Aksi   : ", Me.C_DIM, 9F, FontStyle.Bold, False)
			Me.Append(aksi + vbCrLf, Me.C_TEXT, 9.5F, FontStyle.Regular, False)
			Me.Append("      Pindah : ", Me.C_DIM, 9F, FontStyle.Bold, False)
			Me.Append(syarat + vbCrLf, Me.C_GREEN, 9.5F, FontStyle.Regular, False)
		End Sub

		Private Sub Gloss(term As String, def As String)
			Me.Append(vbCrLf & "  " + term, Me.C_ACC, 10F, FontStyle.Bold, False)
			Me.Append("  —  " + def, Me.C_TEXT, 9.5F, FontStyle.Regular, False)
		End Sub

		Private Sub BeginDrag(sender As Object, e As MouseEventArgs)
			Dim flag As Boolean = e.Button <> MouseButtons.Left
			If Not flag Then
				HelpForm.ReleaseCapture()
				HelpForm.SendMessage(MyBase.Handle, 161, 2, 0)
			End If
		End Sub

		Private C_BG As Color

		Private C_PANEL As Color

		Private C_CARD As Color

		Private C_BORDER As Color

		Private C_TEXT As Color

		Private C_DIM As Color

		Private C_ACC As Color

		Private C_GREEN As Color

		Private C_AMBER As Color

		Private C_RED As Color

		Private C_PURPLE As Color

		Private C_ERR As Color

		Private C_CODE As Color

		Private Const WM_NCLBUTTONDOWN As Integer = 161

		Private Const HTCAPTION As Integer = 2

		Private _rtb As RichTextBox

		Private _list As ListBox

		Private _topics As String()
	End Class
End Namespace
