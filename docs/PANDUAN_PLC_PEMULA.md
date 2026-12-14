# 📘 Panduan Membuat Logic PLC — untuk Pemula

> Panduan ini tertanam di dalam aplikasi **Reactor PLC Trainer** (tombol *PLC Guide*).
> Versi Markdown ini disediakan agar bisa dibaca tanpa menjalankan aplikasinya.

**Daftar isi**

1. [Apa itu PLC & simulator ini?](#1-apa-itu-plc--simulator-ini)
2. [Sinyal: Input & Output](#2-sinyal-input--output)
3. [Membaca angka sensor (4000–20000)](#3-membaca-angka-sensor-400020000)
4. [Daftar tombol & sensor](#4-daftar-tombol--sensor-tag)
5. [Resep batch: urutan langkah](#5-resep-batch-urutan-langkah)
6. [Aturan keamanan (interlock)](#6-aturan-keamanan-interlock)
7. [Setup project (Machine Expert)](#7-setup-project-di-machine-expert)
8. [Hubungkan simulator ke PLC SIM](#8-hubungkan-simulator-ke-plc-sim)
9. [Program Ladder + FB_Scaling](#9-program-ladder--fb_scaling)
10. [Latihan pertama (mode manual)](#10-latihan-pertama-mode-manual)
11. [Istilah singkat](#11-istilah-singkat)
12. [Program lengkap (SR_Main)](#12-program-lengkap-sr_main-ladder)

---

## 1. Apa itu PLC & simulator ini?

Bayangkan Anda memasak sup di panci besar. Anda mengisi air, menyalakan kompor, mengaduk, lalu menuang setelah matang. Reaktor kimia ini persis seperti panci itu — hanya jauh lebih besar dan berbahaya, jadi manusia tidak menyentuhnya langsung.

### Siapa yang memasak?

Yang "memasak" adalah **PLC** (Programmable Logic Controller): sebuah komputer industri yang menjalankan program Anda. PLC membuka/menutup kran, menyalakan pemanas, dan mengaduk — otomatis, mengikuti aturan (logic) yang Anda tulis.

### Lalu simulator ini apa?

Aplikasi ini adalah **TIRUAN** reaktor sungguhan (panci-nya). Ia meniru fisika: kalau kran isi dibuka, level naik; kalau pemanas menyala, suhu naik; kalau terlalu panas, tekanan naik. Jadi Anda bisa berlatih menulis program PLC tanpa risiko meledakkan apa pun.

> 💡 Simulator **TIDAK** ikut mengambil keputusan. Ia hanya bereaksi. **SEMUA** keputusan (kapan buka kran, kapan panaskan) ada di program PLC yang Anda buat.

### Bagaimana keduanya terhubung?

- Simulator mengirim **SENSOR** ke PLC (mis. suhu = 82 °C).
- PLC memutuskan, lalu mengirim **PERINTAH** ke simulator (mis. tutup steam).
- Ini berulang ±5 kali per detik. Itulah "loop kontrol".

Sambungannya lewat **CODESYS Gateway**. Nama variabel di PLC = nama tag di sini (contoh: `TT_101` → `Application.GVL.TT_101`).

---

## 2. Sinyal: Input & Output

PLC hanya mengenal 4 macam sinyal. Ingat dari sudut pandang PLC: "masuk" (input) artinya PLC **MEMBACA**, "keluar" (output) artinya PLC **MENULIS/MEMERINTAH**.

### Analog = angka (bisa 0–100%)

| | |
|---|---|
| **AI** | Analog Input — PLC MEMBACA angka dari sensor. Contoh: suhu, tekanan, level. (Simulator → PLC) |
| **AO** | Analog Output — PLC MENGATUR angka. Contoh: bukaan kran 0–100%. (PLC → Simulator) |

### Digital = hidup/mati (ON/OFF saja)

| | |
|---|---|
| **DI** | Digital Input — PLC MEMBACA status ON/OFF. Contoh: saklar level tinggi, kran sudah tertutup? (Simulator → PLC) |
| **DO** | Digital Output — PLC MENYALAKAN/MEMATIKAN. Contoh: buka kran, jalankan motor. (PLC → Simulator) |

> 💡 Analogi lampu: **DO** seperti saklar lampu (ON/OFF). **AO** seperti dimmer lampu (bisa 30%, 70%).

### Contoh nyata di reaktor ini

- PLC BACA suhu (AI `TT_101`) = 82 °C.
- Suhu terlalu tinggi → PLC TUTUP kran steam (AO `TCV_02` = 0%).
- PLC BUKA kran pendingin (AO `TCV_03` = 100%).
- PLC cek saklar level tinggi (DI `LSH_101`). Kalau ON → berhenti isi.

Lihat semua sinyal lengkap di bab 4, atau tombol **Tag Table** di jendela utama.

---

## 3. Membaca angka sensor (4000–20000)

Ini bagian yang sering membingungkan pemula, tapi sebenarnya mudah. Angka analog **TIDAK** dikirim sebagai "82 °C". Ia dikirim sebagai angka **mentah (raw)** antara 4000 dan 20000.

### Aturannya cuma satu

| Raw | Artinya |
|---|---|
| **4000** | = 0% (paling kecil / batas bawah sensor) |
| **20000** | = 100% (paling besar / batas atas sensor) |

Kenapa begini? Karena sensor industri nyata memakai arus **4–20 mA**. Angka 4000–20000 hanyalah 4–20 mA dikali 1000. Ini standar, ikuti saja.

### Contoh: sensor suhu TT_101 (rentang 0–150 °C)

| Raw | Nilai asli |
|---|---|
| 4000 | 0 °C |
| 20000 | 150 °C |
| 12000 | 75 °C (tepat di tengah) |

### Rumus mengubah raw → nilai asli

```
nilai = min + (raw - 4000) / 16000 × (max - min)

contoh suhu:
  = 0 + (12000 - 4000) / 16000 × (150 - 0)
  = 0 + 0.5 × 150
  = 75 °C
```

### Sebaliknya: nilai asli → raw (untuk perintah AO)

```
raw = 4000 + (nilai - min) / (max - min) × 16000

mau buka kran 50%:
  = 4000 + (50 - 0) / (100 - 0) × 16000
  = 4000 + 0.5 × 16000
  = 12000
```

> ⚠️ Rumus di atas hanya untuk **PAHAM KONSEP**nya. Di software Machine Expert, Anda **TIDAK** menulis rumus ini sendiri — pakai function block siap pakai **`FB_Scaling`** (lihat bab 9) yang sudah menghitung persis rumus ini untuk Anda.

---

## 4. Daftar tombol & sensor (tag)

Inilah 23 "tag" yang harus Anda kenal. Nama tag di program PLC = `Application.GVL.<Tag>`.

### Sensor yang PLC BACA (AI — angka)

| Tag | Keterangan | Rentang |
|---|---|---|
| `TT_101` | Suhu cairan | 0–150 °C |
| `PT_102` | Tekanan | 0–6 bar |
| `LT_103` | Level isi tangki | 0–100 % |
| `AT_pH` | Keasaman (pH) | 0–14 |
| `AT_DO` | Oksigen terlarut | 0–100 % |
| `IT_Agit` | Arus motor pengaduk | 0–30 A |

### Perintah angka yang PLC ATUR (AO — 0–100%)

| Tag | Keterangan |
|---|---|
| `TCV_02` | Bukaan kran STEAM (pemanas) |
| `TCV_03` | Bukaan kran COOLING (pendingin) |
| `AO_Agit` | Kecepatan pengaduk (100% = 300 rpm) |

### Status ON/OFF yang PLC BACA (DI)

| Tag | Keterangan |
|---|---|
| `ZSO_FV01` / `ZSC_FV01` | Kran Feed A sudah BUKA / TUTUP penuh? |
| `ZSO_FV05` / `ZSC_FV05` | Kran Feed B sudah BUKA / TUTUP penuh? |
| `ZSO_DV04` / `ZSC_DV04` | Kran Drain sudah BUKA / TUTUP penuh? |
| `XR_Agit` | Pengaduk benar-benar berputar? |
| `LSH_101` | Level TERLALU TINGGI (≥95%) |
| `PSH_102` | Tekanan TERLALU TINGGI (≥4.5 bar) |
| `TSH_101` | Suhu TERLALU TINGGI (≥95 °C) |

### Perintah ON/OFF yang PLC KIRIM (DO)

| Tag | Keterangan |
|---|---|
| `FV_01` | Buka kran isi bahan A (asam) |
| `FV_05` | Buka kran isi bahan B (basa) |
| `DV_04` | Buka kran buang/drain |
| `M_Agit` | Jalankan motor pengaduk |

> 💡 `ZS` = limit switch posisi kran. ZSO = *Zwitch Open*, ZSC = *Zwitch Closed*. Gunakan ini untuk memastikan kran benar-benar sudah bergerak sebelum lanjut.

---

## 5. Resep batch: urutan langkah

Membuat 1 batch produk = mengikuti resep berurutan, seperti memasak. Setiap langkah punya **SYARAT PINDAH** ke langkah berikutnya. Ini disebut **SEQUENCE (SFC)**.

**1 — ISI BAHAN A**
Buka `FV_01`. Nyalakan pengaduk (`M_Agit` + `AO_Agit` 50%).
*Pindah saat:* Level (`LT_103`) ≥ 40%. Lalu tutup `FV_01`.

**2 — ISI BAHAN B**
Buka `FV_05` (`FV_01` sudah tutup).
*Pindah saat:* Level ≥ 70%. Lalu tutup `FV_05`.

**3 — PANASKAN**
Buka kran steam `TCV_02` pelan-pelan sampai suhu naik. Pendingin siaga.
*Pindah saat:* Suhu (`TT_101`) ≥ 78 °C.

**4 — REAKSI**
Jaga suhu ±80 °C. Reaksi ini MENGHASILKAN panas sendiri, jadi biasanya perlu sedikit COOLING (`TCV_03`) supaya tidak kebablasan.
*Pindah saat:* timer reaksi selesai (mis. 5 menit) atau pH sudah stabil.

**5 — DINGINKAN**
Tutup steam (`TCV_02` = 0). Buka pendingin `TCV_03` sampai suhu turun.
*Pindah saat:* Suhu ≤ 40 °C.

**6 — BUANG (DISCHARGE)**
Matikan pengaduk. Buka kran drain `DV_04`.
*Pindah saat:* Level ≤ 2% (tangki kosong).

**7 — SELESAI**
Semua perintah OFF. Batch selesai — tunggu operator untuk mulai batch baru.
Kembali ke langkah 1 bila tombol Start ditekan lagi.

> 💡 Angka isi tangki di simulator: bahan A ±9%/detik, bahan B ±7%/detik, drain ±11%/detik. Jadi mengisi sampai 40% butuh ±4–5 detik. Gunakan ini untuk memperkirakan waktu.

---

## 6. Aturan keamanan (interlock)

**SEBELUM** menjalankan resep, PLC harus selalu mengecek keamanan **LEBIH DULU** setiap saat. Aturan keamanan ini **MENGALAHKAN** resep — kalau bahaya, resep berhenti, keamanan menang.

### Batas berbahaya di reaktor ini

- Suhu ≥ 95 °C (`TSH_101` ON) → TUTUP steam, BUKA pendingin penuh.
- Tekanan ≥ 4.5 bar (`PSH_102` ON) → TUTUP steam, BUKA pendingin, STOP pengisian.
- Tekanan ≥ 5.5 bar → relief valve terbuka paksa. Ini sudah **DARURAT** — stop batch.
- Level ≥ 95% (`LSH_101` ON) → paksa TUTUP `FV_01` & `FV_05` (jangan sampai luber).
- Pengaduk diperintah ON tapi `XR_Agit` OFF & arus tinggi → motor macet, matikan.

### Kenapa reaksi bisa "lari" (runaway)?

Reaksi kimia di sini **eksotermik**: makin panas → reaksi makin cepat → makin panas lagi. Kalau pendingin gagal, suhu & tekanan bisa meledak naik. Itu sebabnya selama fasa REAKSI pendingin harus **aktif menyeimbangkan**, bukan hanya menunggu. Catatan: di simulator ini panas reaksinya kecil (menaikkan suhu paling banyak sekitar 2 °C), jadi kenaikan suhu yang Anda lihat hampir seluruhnya berasal dari steam.

> ⚠️ **Aturan emas:** tulis blok keamanan di **PALING ATAS** program, dijalankan tiap scan, **SEBELUM** logika resep. Saat kondisi aman lagi, resep boleh lanjut.

---

## 7. Setup project di Machine Expert

*(langkah nyata, sebelum ngoding)*

Bab ini urutan **KLIK PER KLIK** di software Machine Expert Logic Builder (Schneider Electric) — supaya project Anda siap sebelum menulis satu rung ladder pun.

### Langkah 1 — Buat Project Baru

1. `File > New Project…` → pilih tipe **"Default Project"**.
2. **Controller:** pilih tipe PLC Anda, mis. `TM241C24R` (Schneider Electric).
3. **Controller name:** bebas, mis. `MyController`.
4. **Language for SR_Main:** pilih **"Ladder Logic Diagram (LD)"**.
5. Beri Name & Location project, klik OK.

> 💡 `SR_Main` otomatis dibuat dan sudah terpasang di `Task Configuration > MAST` — task yang berjalan berulang-ulang tiap beberapa milidetik. Program Anda ditulis di `SR_Main`.

### Langkah 2 — Buat semua Tag di GVL

GVL (Global Variable List) = daftar semua nama tag (`TT_101`, `FV_01`, dst) yang bisa dipakai di seluruh program. Ini **WAJIB** diisi dulu sesuai `reactor_tags.txt`.

1. Di panel kiri "Applications tree", klik dua kali **GVL**.
2. Klik baris kosong paling bawah tabel untuk menambah baris baru.
3. Kolom **Name** → ketik nama tag **PERSIS** seperti di `reactor_tags.txt`, mis. `TT_101`.
4. Kolom **Data type** → ketik `INT` untuk tag AI/AO, atau `BOOL` untuk tag DI/DO.
5. Tekan Enter, ulangi sampai semua **23 tag** selesai (6 AI, 3 AO, 10 DI, 4 DO).

> 💡 Ambil daftar lengkapnya dari jendela utama simulator: klik tombol **Export Tag TXT**, lalu buka file `reactor_tags.txt` itu sebagai contekan nama & tipe.

> ⚠️ Di dalam program (`SR_Main`), tag ditulis **TANPA** awalan — cukup `TT_101`, bukan `Application.GVL.TT_101`. Awalan itu hanya dipakai saat diakses dari **LUAR** project.

### Langkah 3 — Aktifkan Library Toolbox (WAJIB untuk konversi angka)

Machine Expert **TIDAK** punya fungsi bawaan bernama "RawToEng". Konversi raw 4000–20000 ↔ nilai asli dikerjakan pakai function block siap pakai **`FB_Scaling`**, dari library **Toolbox (Schneider Electric)**. Library ini **TIDAK** aktif otomatis — harus ditambahkan manual, sekali saja per project:

1. Di Applications tree, klik dua kali **Library Manager**.
2. Klik tombol **"Add library"** (pojok kiri atas jendela).
3. Di jendela Add Library, buka kategori **Util**.
4. Pilih **Toolbox (Schneider Electric)** → klik OK.

> ⚠️ Kalau langkah ini dilewati: saat memakai `FB_Scaling` di ladder akan muncul error *"identifier not defined"* atau *"type not defined"* saat Build.

Setelah 3 langkah di atas selesai (project, tag GVL, library Toolbox aktif), lanjut ke bab 8 (hubungkan ke PLC SIM), lalu bab 9 untuk menulis ladder-nya.

---

## 8. Hubungkan simulator ke PLC SIM

Setelah project + tag GVL siap (bab 7), Anda menjalankan PLC secara **SIMULASI** di Machine Expert, lalu menyambungkan aplikasi reactor ini ke sana. Tidak perlu PLC fisik maupun kabel — semua di dalam satu PC.

> 💡 **Tips:** sambungkan **LEBIH DULU** sebelum menulis logic yang rumit. Dengan tag GVL kosong pun koneksi sudah bisa diuji — pastikan "pipa" data jalan dulu, baru isi logic.

### Langkah 1 — Jalankan PLC dalam mode Simulasi

1. Di Machine Expert, buka menu `Online > Simulation` (beri centang). Controller kini menjadi PLC virtual di PC Anda.
2. Build project: menu `Build > Build` (F11). Pastikan hasilnya **0 error**.
3. `Online > Login` (Alt+F8). Bila muncul pertanyaan *"application not present / download?"*, pilih **Yes**.
4. Setelah login, jalankan PLC: `Debug > Start` (F5). Status PLC harus **RUN** (hijau), bukan STOP.

> 💡 Saat mode Simulation aktif, CODESYS Gateway otomatis menyala di localhost. Node = `MachineExpert_Simulation`, Port = **1217**. Inilah yang dipakai simulator ini.

### Langkah 2 — Klik CONNECT di aplikasi reactor

1. Buka aplikasi ReactorSimulator (jendela P&ID).
2. Di kotak PLC SIM ME CONNECTION (kanan atas): **Host = `127.0.0.1`**, **Port = `1217`**.
3. Klik tombol **CONNECT** (hijau).
4. Status berubah jadi **● Connected** dan judul atas jadi **● ONLINE (PLC)**. Angka "Cycle" harus bertambah terus — artinya data mengalir tiap ±200 ms.

> ⚠️ Saat terhubung, panel MANUAL CONTROL otomatis **TERKUNCI (PLC LOCK)**. Sekarang PROGRAM PLC Anda yang menyetir reaktor, bukan lagi tombol/slider manual.

### Langkah 3 — Pastikan data benar-benar mengalir (2 arah)

1. Buka **Tag Table**. Kolom Raw pada AI (`TT_101`, `LT_103`, …) harus bergerak — itu nilai yang DIKIRIM simulator ke PLC.
2. Di Machine Expert (saat online), buka GVL. Nilai `TT_101`, `LT_103`, dst harus **SAMA** dengan yang tampil di Tag Table. Berarti arah **Sim → PLC** sudah benar.
3. Coba tulis satu output di PLC, mis. set `TCV_02 := 12000` (force/write). Kran steam di P&ID harus ikut membuka ~50%. Berarti arah **PLC → Sim** juga benar.

### Kalau gagal terhubung — cek ini

| Gejala | Penyebab |
|---|---|
| Log *"FAILED to connect"* | PLC belum RUN atau Simulation belum aktif. Ulangi Login + Start (F5) |
| Port bukan 1217 | Pastikan `Online > Simulation` dicentang; port gateway simulasi default 1217 |
| Log *"Write FAILED result=0x…"* | Nama tag di GVL tidak sama PERSIS dengan tag simulator (beda huruf besar/kecil atau underscore). Cocokkan dengan `reactor_tags.txt` |
| Semua Raw AI = 0 / tak bergerak | Tag belum ada di GVL, atau PLC belum di-Login/RUN |

### Urutan aman start / stop

1. Machine Expert: Login + Start (RUN) **DAHULU**.
2. ReactorSimulator: baru klik **CONNECT**.
3. Selesai: klik CONNECT lagi (jadi DISCONNECT) **SEBELUM** Logout PLC di Machine Expert.

> 💡 Fisika reaktor tetap berjalan walau OFFLINE. Jadi Anda boleh berlatih mode manual (bab 10) tanpa PLC, lalu sambungkan PLC saat siap menguji logic otomatis.

---

## 9. Program Ladder + FB_Scaling

CODESYS / Machine Expert mendukung bahasa **LD (Ladder Diagram)** — mirip rangkaian kabel & relay. Arus mengalir dari rel kiri ke rel kanan. Berikut simbol dasarnya:

```
 --| |--    kontak NO   : lewat bila bit ON
 --|/|--    kontak NC   : lewat bila bit OFF
 --( )--    coil        : menyalakan bit output
 --(S)--    set-coil    : kunci bit ON  (latch)
 --(R)--    reset-coil  : kunci bit OFF
 [ BOX ]    blok fungsi : MOVE, GE, LT, LIMIT, TON, FB_Scaling ...
```

> 💡 Kontak & coil hanya untuk sinyal ON/OFF (DI/DO). Untuk **ANGKA** (AI/AO) pakai BOX: `MOVE` untuk menulis nilai, `GE`/`LT` untuk membandingkan.

### A. Blok keamanan (rung paling atas, jalan tiap scan)

**Rung 1** — gabung dua alarm jadi satu flag (kontak paralel = OR):

```
  TSH_101
 ---| |----+----------------------------( )---  bTrip
           |
  PSH_102  |
 ---| |----+
```

**Rung 2** — bila `bTrip`: paksa steam = 0% dan cooling = 100% (BOX MOVE, EN dari kontak):

```
  bTrip        +---------------------+
 ---| |--------| MOVE            ENO |--
               | 4000  --> TCV_02    |   (4000 = 0%)
               +---------------------+

  bTrip        +---------------------+
 ---| |--------| MOVE            ENO |--
               | 20000 --> TCV_03    |   (20000 = 100%)
               +---------------------+
```

**Rung 3** — level tinggi paksa tutup kedua kran isi (reset-coil):

```
  LSH_101
 ---| |---------------------------------(R)---  FV_01

  LSH_101
 ---| |---------------------------------(R)---  FV_05
```

### B. Baca sensor pakai FB_Scaling (raw → nilai asli)

Ini dokumentasi **RESMI** `FB_Scaling` (persis seperti muncul di Input Assistant, panel Documentation di software Anda) — *"mengubah 1 nilai input jadi rentang output linear, dan mendeteksi error bila parameter tidak valid"*:

```
 i_xEn        BOOL  VAR_INPUT   1:Enabled 0:Disabled
 i_rIput      REAL  VAR_INPUT   Value input to be scaled
 i_rMinIput   REAL  VAR_INPUT   Minimum Input Value
 i_rMaxIput   REAL  VAR_INPUT   Maximum Input Value
 i_rMinOput   REAL  VAR_INPUT   Minimum Output Value
 i_rMaxOput   REAL  VAR_INPUT   Maximum Output Value
 i_xErrRst    BOOL  VAR_INPUT   Reset Error
 ─────────────────────────────────────────────────
 q_xEn        BOOL  VAR_OUTPUT  Function Block Enabled
 q_xBusy      BOOL  VAR_OUTPUT  Busy status of the function block
 q_rOput      REAL  VAR_OUTPUT  Scaled Output
 q_xErr       BOOL  VAR_OUTPUT  Error
 q_uiErrId    UINT  VAR_OUTPUT  Error ID
```

**Cara pasang box FB_Scaling di ladder:**

1. Seret elemen **"Box"** dari panel Toolbox (kanan) ke rung kosong.
2. Klik nama box (tertulis `???`), ketik `sca` di kotak pencarian Input Assistant.
3. Pilih **`FB_Scaling`** (tipe FUNCTION_BLOCK) → OK.
4. Jendela Auto Declare muncul → beri nama instance yang jelas, mis. `sclTemp` → OK.
5. Klik tiap pin di sisi box, ketik sumber/tujuannya.

**Isi pin untuk membaca `TT_101` (suhu, rentang asli 0–150 °C):**

```
  i_xEn        := TRUE           (selalu aktif)
  i_rIput      := GVL.TT_101      (raw, INT -> REAL otomatis, aman)
  i_rMinIput   := 4000.0
  i_rMaxIput   := 20000.0
  i_rMinOput   := 0.0             (rentang asli MIN)
  i_rMaxOput   := 150.0           (rentang asli MAX)
  i_xErrRst    := FALSE
  --------------------------------
  q_rOput      --> rTemp          (REAL, inilah suhu asli siap pakai)
  q_xErr       --> bErrTemp       (opsional: ON bila parameter salah)
```

Ulangi 1 box `FB_Scaling` per sensor AI, ganti `i_rMinOput`/`i_rMaxOput` sesuai rentangnya:

```
 LT_103   0 .. 100   -> rLevel
 PT_102   0 .. 6     -> rPress
 AT_pH    0 .. 14    -> rPH
 AT_DO    0 .. 100   -> rDO
 IT_Agit  0 .. 30    -> rIagit
```

### C. Kirim perintah pakai FB_Scaling (nilai asli → raw)

Arahnya **DIBALIK**: sekarang input `FB_Scaling` adalah nilai asli (0–100%), output-nya raw. Contoh menulis bukaan steam `TCV_02` dari variabel `rSteamCmd` (0–100%):

```
  i_xEn        := TRUE
  i_rIput      := rSteamCmd       (nilai asli 0-100%, REAL)
  i_rMinIput   := 0.0
  i_rMaxIput   := 100.0
  i_rMinOput   := 4000.0
  i_rMaxOput   := 20000.0
  i_xErrRst    := FALSE
  --------------------------------
  q_rOput      --> rRawSteam      (REAL, MASIH perlu 1 langkah lagi!)
```

> ⚠️ `q_rOput` bertipe **REAL**, sedangkan `GVL.TCV_02` bertipe **INT**. REAL → INT **TIDAK** otomatis (beda dengan INT → REAL yang otomatis aman). Tambah 1 box lagi: `REAL_TO_INT`.

```
  GVL.TCV_02 := REAL_TO_INT(rRawSteam);
  (pakai box fungsi REAL_TO_INT, atau Assignment box, sebelum menulis ke tag INT)
```

> 💡 Untuk perintah dengan nilai **TETAP** (mis. buka pengaduk selalu 50%), Anda boleh langsung MOVE angka raw yang sudah dihitung manual (bab 3) — tidak wajib pakai `FB_Scaling`. `FB_Scaling` paling berguna untuk nilai yang **BERUBAH-UBAH**, mis. keluaran PID.

### D. Sequence pakai bit langkah (Step) + set/reset

Tiap langkah = satu bit BOOL (`Step10`, `Step20`, …). Transisi memakai `(S)` untuk langkah baru dan `(R)` untuk langkah lama. Contoh 2 langkah pertama:

**Rung — mulai batch (Idle → Step10):**

```
  bStart   +---------+
 ---| |----| LT      |--+-------------(S)--- Step10
           | rLevel  |  |
           | 2.0     |  +-------------(R)--- Step0
           +---------+   (rLevel < 2.0 = tangki kosong)
```

**Rung — aksi Step10 (isi A):** pengaduk ON, buka `FV_01` (kecuali level tinggi):

```
  Step10
 ---| |--------------------------------( )--- M_Agit

  Step10   LSH_101
 ---| |-----|/|------------------------( )--- FV_01

  Step10       +---------------------+
 ---| |--------| MOVE            ENO |--
               | 12000 --> AO_Agit   |   (12000 = 50% = 150 rpm)
               +---------------------+
```

**Rung — transisi Step10 → Step20 saat level ≥ 40%:**

```
  Step10   +---------+
 ---| |----| GE      |--+-------------(S)--- Step20
           | rLevel  |  |
           | 40.0    |  +-------------(R)--- Step10
           +---------+
```

### E. Sisa langkah ikut pola yang sama

Ganti kontak pemicu & box perbandingan sesuai tabel ini (semua pakai `(S)` step baru, `(R)` step lama):

```
 Step20 ISI B    : buka FV_05      -> pindah bila  rLevel GE 70
 Step30 PANASKAN : MOVE 16800->TCV_02 (80%) -> bila rTemp GE 78
 Step40 REAKSI   : TON T#5M (tahan) -> bila timer.Q = ON
 Step50 DINGINKAN: TCV_02=4000, TCV_03=20000 -> bila rTemp LE 40
 Step60 BUANG    : M_Agit OFF, DV_04 ON -> bila rLevel LE 2
 Step70 SELESAI  : semua OFF -> bila bAck = ON kembali ke Step0
```

> 💡 Timer TON di ladder: box `[TON]` dengan IN dari kontak `Step40`, `PT := T#5M`, output Q dipakai sebagai kontak pemicu transisi.

---

## 10. Latihan pertama (mode manual)

Sebelum menulis program, **rasakan dulu** reaktornya pakai tangan. Saat BELUM terhubung ke PLC (OFFLINE), panel "MANUAL CONTROL" di jendela utama aktif. Coba langkah ini:

**Isi tangki**
- Klik tombol `FV_01 Feed A` (jadi hijau). Lihat Level di trend naik.
- Klik lagi untuk menutup saat level ±40%.

**Aduk**
- Klik `M_Agit Motor`, lalu geser slider `AO_Agit` ke ±50%.
- Perhatikan arus `IT_Agit` dan DO naik di Tag Table.

**Panaskan**
- Geser slider `TCV_02 Steam` ke 60–80%. Amati suhu (garis merah di trend) naik.
- Perhatikan tekanan ikut naik saat panas.

**Amati bahaya**
- Terus panaskan. Saat suhu ≥95 °C, sensor `TSH_101` jadi ON di Tag Table.
- **Inilah momen di mana program PLC seharusnya bertindak otomatis.**

**Dinginkan & buang**
- Turunkan `TCV_02` ke 0, naikkan `TCV_03`. Setelah dingin, klik `DV_04 Drain`.
- Level akan turun sampai kosong.

> 💡 Buka tombol **Tag Table** untuk melihat SEMUA angka & raw (4000–20000) bergerak live sambil Anda bermain. Ini cara terbaik memahami apa yang "dilihat" PLC.

**Setelah paham manual, baru:**

1. Tulis program di CODESYS mengikuti bab 5–7 & 9.
2. Jalankan PLC SIM, klik CONNECT di jendela utama (langkah rinci di bab 8).
3. Saat terhubung, kontrol manual terkunci — sekarang PROGRAM Anda yang menyetir.
4. Amati apakah sequence berjalan benar & aman. Perbaiki, ulangi.

---

## 11. Istilah singkat

| Istilah | Arti |
|---|---|
| **PLC** | Komputer industri yang menjalankan program kontrol |
| **Tag / Variabel** | Nama sebuah sinyal (mis. `TT_101` = suhu) |
| **GVL** | Global Variable List — daftar semua variabel di CODESYS |
| **Scan / Cycle** | Satu putaran program PLC (baca input → hitung → tulis output). Berulang cepat |
| **Sequence / SFC** | Rangkaian langkah berurutan (resep) dengan syarat pindah antar langkah |
| **Interlock** | Aturan keamanan yang memblokir aksi berbahaya |
| **Setpoint (SP)** | Nilai target yang diinginkan (mis. suhu target 80 °C) |
| **PID** | Cara otomatis menjaga nilai di setpoint dengan mengatur output halus |
| **Limit Switch (ZS)** | Saklar yang memberitahu posisi kran: sudah buka/tutup penuh |
| **Raw** | Angka mentah analog 4000–20000 (= sinyal 4–20 mA × 1000) |
| **Eng / Engineering** | Nilai asli yang mudah dibaca manusia (°C, bar, %) |
| **Eksotermik** | Reaksi yang MELEPAS panas (bisa memanaskan dirinya sendiri) |
| **Batch** | Satu siklus produksi dari isi → reaksi → buang |
| **Split-range** | Satu output kontrol dipecah ke dua kran (mis. panas & dingin) |

---

## 12. Program lengkap SR_Main (Ladder)

Ini **SELURUH** program PLC Anda — **18 network** — digambar sebagai Ladder Diagram (LD), sama seperti tampilan di Machine Expert.

```
Legenda:  -| |- NO    -|/|- NC    -( )- coil    -(/)- coil negasi
          [..] box (GE/LT/GT/LE/MOVE/TON/FB_Scaling)   + cabang OR
```

### Network 1 — DIGITAL INPUT (GVL → image lokal)

```
GVL.ZSO_FV01 -| |-----------------( )- ZSO_FV01
GVL.ZSC_FV01 -| |-----------------( )- ZSC_FV01
GVL.ZSO_FV05 -| |-----------------( )- ZSO_FV05
GVL.ZSC_FV05 -| |-----------------( )- ZSC_FV05
GVL.ZSO_DV04 -| |-----------------( )- ZSO_DV04
GVL.ZSC_DV04 -| |-----------------( )- ZSC_DV04
GVL.XR_Agit  -| |-----------------( )- XR_Agit
GVL.LSH_101  -| |-----------------( )- LSH_101
GVL.PSH_102  -| |-----------------( )- PSH_102
GVL.TSH_101  -| |-----------------( )- TSH_101
```

Menyalin semua sinyal ON/OFF dari PLC (GVL) ke variabel lokal agar dipakai logic. ZSO/ZSC = limit switch valve buka/tutup, `XR_Agit` = umpan balik mixer berputar, LSH/PSH/TSH = alarm level/tekanan/suhu tinggi. Network ini hanya MEMBACA — belum ada keputusan.

### Network 2 — DIGITAL OUTPUT (image lokal → GVL)

```
FV_01  -| |-----------------------( )- GVL.FV_01
FV_05  -| |-----------------------( )- GVL.FV_05
DV_04  -| |-----------------------( )- GVL.DV_04
M_Agit -| |-----------------------( )- GVL.M_Agit
```

Kebalikan N1 — hasil keputusan logic ditulis ke tag GVL, lalu simulator menggerakkan valve & motor sesuai bit ini.

### Network 3 — ANALOG INPUT (baca 6 AI via FB_Scaling)

```
          +------ FB_Scaling ------+
  TRUE ----|i_xEn         q_rOput |---- TT_101
GVL.TT_101-|i_rIput               |
  4000 ----|i_rMinIput            |
 20000 ----|i_rMaxIput            |
     0 ----|i_rMinOput            |
   150 ----|i_rMaxOput            |
          +-----------------------+

ulangi 1 box per AI (i_rMinIput=4000, i_rMaxIput=20000):
  TT_101 : out 0..150     PT_102 : out 0..6
  LT_103 : out 0..100     AT_pH  : out 0..14
  AT_DO  : out 0..100     IT_Agit: out 0..30  <- perbaiki (skrg 100)
```

Tiap sensor dikirim sebagai angka mentah 4000–20000. `FB_Scaling` mengubahnya ke satuan asli. Hasil `q_rOput` dipakai untuk perbandingan di network berikutnya.

### Network 4 — ANALOG OUTPUT (tulis 3 AO)

```
          +------ FB_Scaling ------+   +-- REAL_TO_INT --+
  TRUE ----|i_xEn         q_rOput |-X-|EN           ENO|- GVL.TCV_02
SET_TCV_02-|i_rIput               |   +----------------+
     0 ----|i_rMinIput            |   (X = FB_Scaling_TCV_02_OUTPUT)
   100 ----|i_rMaxIput            |
  4000 ----|i_rMinOput            |
 20000 ----|i_rMaxOput            |

ulangi: SET_TCV_03 -> GVL.TCV_03  (in 0..100)
        SET_AO_Agit-> GVL.AO_Agit (in 0..300 rpm)
```

Kebalikan N3 — setpoint 0–100% diubah jadi raw 4000–20000. Karena tag GVL bertipe INT sedang hasil `FB_Scaling` REAL, **wajib** lewat `REAL_TO_INT` sebelum ditulis. Khusus `AO_Agit` inputnya 0–300 (rpm).

### Network 5 — START PROSES (latch)

```
START_BATCH   EMERGENCY_STOP            RUN_PROSES
---| |----+------|/|--------------------( )
RUN_PROSES|
---| |----+
```

Rung *seal-in* (self-latch). `START_BATCH` menyalakan `RUN_PROSES`, lalu kontak `RUN_PROSES` paralel menahannya tetap ON walau tombol dilepas. `EMERGENCY_STOP` (kontak NC) memutus semuanya. `RUN_PROSES` = izin utama seluruh sequence.

### Network 6 — ISI REAKTAN A

```
RUN_PROSES  CLOSE_FV_01               FV_01
---| |--------|/|----------------------( )
```

Selama proses jalan dan belum ada perintah tutup, `FV_01` dibuka — reaktan A masuk, level naik.

### Network 7 — STOP ISI A saat LEVEL 30%

```
RUN_PROSES  [LT_103>=30]  PROSES_FINISH   CLOSE_FV_01
---| |----+---------------|/|-------------( )
CLOSE_FV_01|
---| |-----+
```

Begitu level ≥ 30%, `CLOSE_FV_01` di-set dan mengunci diri agar tetap tertutup walau level berubah. Reset hanya saat `PROSES_FINISH`.

### Network 8 — ISI REAKTAN B

```
RUN_PROSES CLOSE_FV_01 CLOSE_FV_05     FV_05
---| |-------| |---------|/|------------( )
```

Reaktan B baru boleh masuk **SETELAH** A selesai (`CLOSE_FV_01` ON) dan belum ada perintah tutup B.

### Network 9 — STOP ISI B saat LEVEL 70%

```
RUN_PROSES CLOSE_FV_01 [LT_103>=70] PROSES_FINISH  CLOSE_FV_05
---| |-------| |------+--------------|/|------------( )
CLOSE_FV_05          |
---| |---------------+
```

Sama seperti N7 tapi ambang 70%.

### Network 10 — MIXER BERTAHAP (rpm ikut level)

```
RUN_PROSES [LT_103>0]  [LT_103<30]  [MOVE 100->SET_AO_Agit]  M_Agit
---| |--------+-----------------------------------------------( )
RUN_PROSES [LT_103>30] [LT_103<40]  [MOVE 200->SET_AO_Agit]  M_Agit
RUN_PROSES [LT_103>40] [LT_103<100] [MOVE 300->SET_AO_Agit]  M_Agit

RUN_PROSES                                                   M_Agit
---|/|---------------------------------------------------------(/)
```

Mixer berjalan dengan kecepatan bertingkat mengikuti level — <30% → 100 rpm, 30–40% → 200 rpm, 40–100% → 300 rpm (agar tidak muncrat saat isi masih sedikit). Ingat: mixer butuh `M_Agit` ON, bukan hanya speed.

### Network 11 — STOP MIXER

```
RUN_PROSES   [MOVE 0 -> SET_AO_Agit]
---|/|-------+
```

### Network 12 — PEMANASAN (steam 0/100%)

```
RUN_PROSES  STOP_SQUNCE_PEMANASAN  STOP_PEMANASAN  [LT_103>30]
---| |----------|/|------------------|/|---------+--[MOVE 100->SET_TCV_02]
STOP_PEMANASAN         |
---| |----------+      |
STOP_SQUNCE_PEMANASAN  +----[MOVE 0 -> SET_TCV_02]
---| |----------+

RUN_PROSES
---|/|---------------[MOVE 0 -> SET_TCV_02]
```

Steam dibuka penuh saat proses jalan, level > 30%, dan belum stop. Ini kontrol on/off sederhana.

### Network 13 — STOP PEMANASAN (suhu 78 °C)

```
RUN_PROSES  [TT_101>78]                STOP_PEMANASAN
---| |----------+----------------------( )
```

### Network 14 — TIMER PEMANASAN (tahan 50 s)

```
RUN_PROSES STOP_PEMANASAN  +--- TON_0 ---+       TON_DONE
---| |--------| |----------|IN         Q |-------( )
                    T#50S -|PT        ET |
                           +-------------+

TON_DONE          PROSES_FINISH        STOP_SQUNCE_PEMANASAN
---| |----+----------|/|----------------( )
STOP_SQUNCE_PEMANASAN|
---| |---------------+
```

Setelah suhu tercapai, `TON_0` menghitung 50 detik (waktu tahan/reaksi).

### Network 15 — PENDINGINAN (cooling 0/100%)

```
RUN_PROSES STOP_SQUNCE_PEMANASAN STOP_SQUNCE_PENDINGINAN
---| |--------| |------------------|/|---+--[MOVE 100->SET_TCV_03]
STOP_SQUNCE_PENDINGINAN                  |
---| |------------------+----------------+--[MOVE 0 -> SET_TCV_03]

RUN_PROSES
---|/|-------------------[MOVE 0 -> SET_TCV_03]
```

### Network 16 — STOP PENDINGINAN (suhu 28 °C)

```
RUN_PROSES STOP_SQUNCE_PEMANASAN [TT_101<28] PROSES_FINISH  STOP_SQUNCE_PENDINGINAN
---| |--------| |-----------------+-----------|/|-----------( )
STOP_SQUNCE_PENDINGINAN           |
---| |----------------------------+
```

### Network 17 — DISCHARGE

```
RUN_PROSES STOP_SQUNCE_PENDINGINAN       DV_04
---| |----------| |----------------------( )
```

### Network 18 — FINISH (pH 6.9..7.5 & kosong)

```
RUN_PROSES STOP_SQUNCE_PENDINGINAN
---| |----------| |---------+
  [AT_pH>6.9] [AT_pH<=7.5] [LT_103<=0]        PROSES_FINISH
------+---------+-----------+-----------------( )
```

Batch dinyatakan selesai bila pendinginan selesai, pH 6.9–7.5 (produk sesuai spek), **DAN** tangki kosong. `PROSES_FINISH` lalu mereset semua latch sehingga siklus bisa mulai lagi.

### Alur ringkas

```
START → isi A (≥30%) → isi B (≥70%) → mixer 100/200/300 rpm ikut level
      → panaskan sampai 78 °C → tahan 50 s → dinginkan sampai 28 °C
      → drain → cek pH 6.9–7.5 & kosong → FINISH
```

---

## ⚠️ Yang masih perlu diperbaiki

Program referensi di bab 12 sengaja **belum sempurna**. Tiga cacat berikut nyata, dan menemukannya adalah latihan berikutnya:

1. **`IT_Agit` salah skala.** `FB_Scaling` memakai `i_rMaxOput = 100`, seharusnya **30** (arus simulator 0–30 A). Akibatnya pembacaan arus motor meleset lebih dari 3×.

2. **Interlock belum dievaluasi.** `TSH_101` / `PSH_102` / `LSH_101` disalin di Network 1 tapi tidak pernah dipakai untuk memutus apa pun — jadi pengamannya **mati**. Tambahkan blok trip di atas Network 5, sesuai bab 6.

3. **Batch berulang otomatis.** `PROSES_FINISH` mereset semua latch tapi `RUN_PROSES` tetap ON, jadi siklus langsung mulai lagi. Kalau ingin sekali jalan, reset `RUN_PROSES` saat `PROSES_FINISH`.

