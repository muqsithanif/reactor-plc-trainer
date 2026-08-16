Imports System
Imports System.Windows.Forms
Imports Microsoft.VisualBasic.CompilerServices

Namespace ReactorSimulator
	' Module VB sudah sealed secara implisit; 'NotInheritable' di sini adalah
	' cara dekompiler membaca flag sealed pada IL-nya (BC31052).
	Friend Module Program
		<STAThread()>
		Public Sub Main()
			Application.EnableVisualStyles()
			Application.SetCompatibleTextRenderingDefault(False)
			Application.Run(New MainForm())
		End Sub
	End Module
End Namespace
