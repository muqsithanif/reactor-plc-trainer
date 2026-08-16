Imports System
Imports System.Windows.Forms
Imports Microsoft.VisualBasic.CompilerServices

Namespace ReactorSimulator
	' Module VB sudah sealed secara implisit; 'NotInheritable' di sini adalah
	' cara dekompiler membaca flag sealed pada IL-nya (BC31052).
	Friend Module Program
		<STAThread()>
		Public Sub Main()
			Dim args As String() = Environment.GetCommandLineArgs()

			' Mode pengumpulan data tanpa antarmuka. Tanpa argumen apa pun,
			' aplikasi berjalan seperti biasa.
			If args.Length > 1 AndAlso args(1) = "--study" Then
				Environment.ExitCode = RunStudy(args)
				Return
			End If

			Application.EnableVisualStyles()
			Application.SetCompatibleTextRenderingDefault(False)
			Application.Run(New MainForm())
		End Sub

		Private Function RunStudy(args As String()) As Integer
			Dim outPath As String = Nothing
			Dim batches As Integer = 200
			Dim serviceEvery As Integer = 0
			Dim serviceUntil As Integer = 0

			Dim i As Integer = 1
			While i < args.Length
				Select Case args(i)
					Case "--study"
						If i + 1 < args.Length Then
							outPath = args(i + 1)
							i += 1
						End If
					Case "--batches"
						If i + 1 < args.Length Then
							Integer.TryParse(args(i + 1), batches)
							i += 1
						End If
					Case "--service-every"
						If i + 1 < args.Length Then
							Integer.TryParse(args(i + 1), serviceEvery)
							i += 1
						End If
					Case "--service-until"
						If i + 1 < args.Length Then
							Integer.TryParse(args(i + 1), serviceUntil)
							i += 1
						End If
				End Select
				i += 1
			End While

			If String.IsNullOrWhiteSpace(outPath) Then
				Console.Error.WriteLine("pemakaian: ReactorSimulator.exe --study <keluaran.csv> [--batches N] [--service-every K] [--service-until B]")
				Return 2
			End If

			Return HeadlessRun.Run(outPath, batches, serviceEvery, serviceUntil)
		End Function
	End Module
End Namespace
