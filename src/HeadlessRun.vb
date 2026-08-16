Imports System
Imports System.Globalization
Imports System.IO
Imports System.Text

Namespace ReactorSimulator

	''' <summary>
	''' Menjalankan banyak batch tanpa antarmuka dan menulis datanya ke CSV.
	''' Dipakai untuk mengumpulkan data degradasi jangka panjang, yang tidak
	''' mungkin dikumpulkan lewat antarmuka karena satu batch butuh menit dan
	''' fouling baru terasa setelah ratusan batch.
	'''
	''' Penghitung batch dimiliki di sini, bukan di ReactorModel. Model
	''' menyediakan BatchAge dan dua properti keausan yang membacanya, tetapi
	''' tidak ada satu pun jalur kode di aplikasi yang menaikkannya, sehingga
	''' FoulingWear dan SealWear selalu bernilai nol saat aplikasi dipakai.
	''' Lihat catatan cacat di RECOVERY.md.
	''' </summary>
	Friend Module HeadlessRun

		Private Const Dt As Double = 0.1          ' detik simulasi per langkah
		Private Const LogEvery As Integer = 10    ' satu baris CSV tiap 1 detik simulasi

		' Ambang resep, mengikuti bab 5 panduan.
		Private Const LevelA As Double = 40.0
		Private Const LevelB As Double = 70.0
		Private Const HeatTo As Double = 78.0
		Private Const CoolTo As Double = 40.0
		Private Const DrainTo As Double = 2.0
		Private Const HoldSeconds As Double = 60.0

		' Batas aman supaya satu fase tidak menggantung selamanya bila fouling
		' membuat pemanasan atau pendinginan tidak pernah mencapai ambangnya.
		Private Const PhaseTimeoutSeconds As Double = 900.0

		''' <param name="serviceUntil">
		''' Servis berkala hanya dijalankan sampai batch ini, lalu dihentikan.
		''' Nol berarti tidak ada batas. Gunanya membuat periode sehat yang
		''' sungguhan sebelum degradasi mulai: tanpa itu keausan menumpuk sejak
		''' batch pertama, jendela komisioning ikut tercemar, dan lead time
		''' hanya mengukur kapan jendela latih berakhir.
		''' </param>
		Public Function Run(outPath As String, batches As Integer, serviceEvery As Integer,
							Optional serviceUntil As Integer = 0) As Integer
			Dim r As New ReactorModel()
			Dim sb As New StringBuilder()
			sb.AppendLine("batch,t_sec,phase,level_pct,temp_c,press_bar,ph,do_pct," &
						  "agit_current_a,rpm,steam_pos_pct,cool_pos_pct," &
						  "fouling_wear,seal_wear,serviced")

			Dim tick As Long = 0
			Dim serviced As Integer = 0

			Console.WriteLine($"Menjalankan {batches} batch, servis tiap {If(serviceEvery > 0, serviceEvery.ToString(), "tidak pernah")} batch")

			For b As Integer = 1 To batches
				r.ResetProcess()
				r.StartBatch()
				r.CmdAgitator = True
				r.CmdAgitPct = 50.0

				Dim justServiced As Integer = 0
				Dim mayService As Boolean = serviceUntil = 0 OrElse b <= serviceUntil
				If serviceEvery > 0 AndAlso mayService AndAlso b > 1 AndAlso (b - 1) Mod serviceEvery = 0 Then
					r.ServiceMachine()
					serviced += 1
					justServiced = 1
				End If

				' 1. isi reaktan A
				r.CmdFeedA = True
				StepUntil(r, sb, b, tick, justServiced, Function() r.Level >= LevelA)
				r.CmdFeedA = False

				' 2. isi reaktan B
				r.CmdFeedB = True
				StepUntil(r, sb, b, tick, justServiced, Function() r.Level >= LevelB)
				r.CmdFeedB = False

				' 3. panaskan
				r.CmdSteamPct = 85.0
				StepUntil(r, sb, b, tick, justServiced, Function() r.Temperature >= HeatTo)
				r.CmdSteamPct = 0.0

				' 4. tahan reaksi. Reaksinya eksotermik, jadi pendingin dipakai
				'    hanya saat suhu melewati 85 derajat.
				Dim holdEnd As Double = HoldSeconds
				Dim held As Double = 0.0
				While held < holdEnd
					r.CmdCoolPct = If(r.Temperature > 85.0, 60.0, 0.0)
					Advance(r, sb, b, tick, justServiced)
					held += Dt
				End While
				r.CmdCoolPct = 0.0

				' 5. dinginkan
				r.CmdCoolPct = 100.0
				StepUntil(r, sb, b, tick, justServiced, Function() r.Temperature <= CoolTo)
				r.CmdCoolPct = 0.0

				' 6. buang
				r.CmdAgitator = False
				r.CmdAgitPct = 0.0
				r.CmdDrain = True
				StepUntil(r, sb, b, tick, justServiced, Function() r.Level <= DrainTo)
				r.CmdDrain = False

				' 7. batch selesai. Inilah kenaikan yang tidak pernah terjadi di
				'    aplikasi, dan tanpanya model degradasi tidak pernah jalan.
				r.BatchAge += 1

				If b Mod 25 = 0 Then
					Console.WriteLine($"  batch {b}/{batches}  fouling={r.FoulingWear:F3}  seal={r.SealWear:F3}")
				End If
			Next

			File.WriteAllText(outPath, sb.ToString())
			Console.WriteLine($"Selesai. {batches} batch, {serviced} kali servis, ditulis ke {outPath}")
			Return 0
		End Function

		''' <summary>Melangkah sampai syaratnya terpenuhi, dengan batas waktu.</summary>
		Private Sub StepUntil(r As ReactorModel, sb As StringBuilder, batch As Integer,
							  ByRef tick As Long, serviced As Integer, done As Func(Of Boolean))
			Dim elapsed As Double = 0.0
			While Not done() AndAlso elapsed < PhaseTimeoutSeconds
				Advance(r, sb, batch, tick, serviced)
				elapsed += Dt
			End While
		End Sub

		Private Sub Advance(r As ReactorModel, sb As StringBuilder, batch As Integer,
							ByRef tick As Long, serviced As Integer)
			r.StepPhysics(Dt)
			tick += 1
			If tick Mod LogEvery <> 0 Then Return

			Dim c As CultureInfo = CultureInfo.InvariantCulture
			sb.Append(batch.ToString(c)).Append(","c)
			sb.Append((tick * Dt).ToString("F1", c)).Append(","c)
			sb.Append(r.CurrentPhase.ToString()).Append(","c)
			sb.Append(r.Level.ToString("F3", c)).Append(","c)
			sb.Append(r.Temperature.ToString("F3", c)).Append(","c)
			sb.Append(r.Pressure.ToString("F4", c)).Append(","c)
			sb.Append(r.PH.ToString("F3", c)).Append(","c)
			sb.Append(r.DissolvedO.ToString("F3", c)).Append(","c)
			sb.Append(r.AgitCurrent.ToString("F4", c)).Append(","c)
			sb.Append(r.Rpm.ToString("F1", c)).Append(","c)
			sb.Append(r.PosSteam.ToString("F2", c)).Append(","c)
			sb.Append(r.PosCool.ToString("F2", c)).Append(","c)
			sb.Append(r.FoulingWear.ToString("F5", c)).Append(","c)
			sb.Append(r.SealWear.ToString("F5", c)).Append(","c)
			sb.Append(serviced.ToString(c))
			sb.AppendLine()
		End Sub

	End Module

End Namespace
