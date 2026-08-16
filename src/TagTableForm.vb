Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Runtime.CompilerServices
Imports System.Runtime.InteropServices
Imports System.Windows.Forms
Imports Microsoft.VisualBasic.CompilerServices

Namespace ReactorSimulator
	Public Class TagTableForm
		Inherits Form

		Private Declare Function ReleaseCapture Lib "user32.dll" () As Boolean

		Private Declare Function SendMessage Lib "user32.dll" (hWnd As IntPtr, msg As Integer, wParam As Integer, lParam As Integer) As IntPtr

		Public Sub New(model As ReactorModel, getLink As Func(Of ReactorMeLink))
			Me.C_BG = Color.FromArgb(15, 23, 42)
			Me.C_PANEL = Color.FromArgb(30, 41, 59)
			Me.C_CARD = Color.FromArgb(38, 48, 68)
			Me.C_BORDER = Color.FromArgb(51, 65, 85)
			Me.C_TEXT = Color.FromArgb(226, 232, 240)
			Me.C_DIM = Color.FromArgb(100, 116, 139)
			Me.C_ACC = Color.FromArgb(56, 189, 248)
			Me.C_GREEN = Color.FromArgb(34, 197, 94)
			Me.C_RED = Color.FromArgb(239, 68, 68)
			Me.C_ERR = Color.FromArgb(220, 38, 38)
			Me._map = New ReactorRegisterMap()
			Me._rowPoint = New List(Of IoPoint)()
			Me._model = model
			Me._getLink = getLink
			MyBase.FormBorderStyle = FormBorderStyle.None
			MyBase.Size = New Size(760, 560)
			Me.MinimumSize = New Size(620, 360)
			MyBase.StartPosition = FormStartPosition.CenterParent
			Me.BackColor = Me.C_BG
			Me.Font = New Font("Segoe UI", 8.5F)
			Me.Text = "Tag Table"
			Me.BuildUI()
			Me.PopulateRows()
			Me._timer = New Timer() With { .Interval = 200 }
			AddHandler Me._timer.Tick, AddressOf Me.RefreshValues
			Me._timer.Start()
			AddHandler MyBase.FormClosing, Sub(s As Object, e As FormClosingEventArgs)
				Me._timer.[Stop]()
			End Sub
		End Sub

		Private Sub BuildUI()
			Dim pnlHdr As Panel = New Panel() With { .Dock = DockStyle.Top, .Height = 34, .BackColor = Color.FromArgb(6, 8, 16) }
			Dim lblTitle As Label = New Label() With { .Text = "▦  Tag Table — Register Map (direct PLC SIM ME)", .Font = New Font("Segoe UI", 10F, FontStyle.Bold), .ForeColor = Me.C_ACC, .AutoSize = True, .Location = New Point(12, 7) }
			Me._lblConn = New Label() With { .Text = "● Offline", .ForeColor = Me.C_DIM, .AutoSize = True, .Font = New Font("Segoe UI", 8F, FontStyle.Bold), .Location = New Point(430, 9) }
			Dim btnClose As Button = New Button() With { .Text = "X", .Size = New Size(34, 32), .Dock = DockStyle.Right, .FlatStyle = FlatStyle.Flat, .BackColor = Color.FromArgb(6, 8, 16), .ForeColor = Me.C_TEXT, .Font = New Font("Segoe UI", 9F, FontStyle.Bold) }
			btnClose.FlatAppearance.BorderSize = 0
			AddHandler btnClose.Click, Sub(s As Object, e As EventArgs)
				MyBase.Close()
			End Sub
			AddHandler btnClose.MouseEnter, Sub(s As Object, e As EventArgs)
				CType(s, Button).BackColor = Me.C_ERR
			End Sub
			Dim control As Control = btnClose
			Dim eventHandler As EventHandler
			If TagTableForm._Closure$__.$I22-2 IsNot Nothing Then
				eventHandler = TagTableForm._Closure$__.$I22-2
			Else
				Dim eventHandler2 As EventHandler = Sub(s As Object, e As EventArgs)
					CType(s, Button).BackColor = Color.FromArgb(6, 8, 16)
				End Sub
				eventHandler = eventHandler2
				TagTableForm._Closure$__.$I22-2 = eventHandler2
			End If
			AddHandler control.MouseLeave, eventHandler
			pnlHdr.Controls.AddRange(New Control() { lblTitle, Me._lblConn, btnClose })
			AddHandler pnlHdr.MouseDown, AddressOf Me.BeginDrag
			AddHandler lblTitle.MouseDown, AddressOf Me.BeginDrag
			Dim pnlLeg As Panel = New Panel() With { .Dock = DockStyle.Bottom, .Height = 26, .BackColor = Me.C_PANEL }
			Dim lblLeg As Label = New Label() With { .Text = "AI: Sim→PLC (INT 4000–20000)    AO: PLC→Sim    DI: Sim→PLC (BOOL)    DO: PLC→Sim (BOOL)", .ForeColor = Me.C_DIM, .AutoSize = True, .Font = New Font("Segoe UI", 7.5F), .Location = New Point(12, 6) }
			pnlLeg.Controls.Add(lblLeg)
			Me._dgv = New DataGridView() With { .Dock = DockStyle.Fill, .BackgroundColor = Me.C_BG, .BorderStyle = BorderStyle.None, .GridColor = Me.C_BORDER, .RowHeadersVisible = False, .AllowUserToAddRows = False, .AllowUserToDeleteRows = False, .AllowUserToResizeRows = False, .[ReadOnly] = True, .SelectionMode = DataGridViewSelectionMode.FullRowSelect, .MultiSelect = False, .Font = New Font("Consolas", 8.5F), .DefaultCellStyle = New DataGridViewCellStyle() With { .BackColor = Me.C_CARD, .ForeColor = Me.C_TEXT, .SelectionBackColor = Color.FromArgb(50, 80, 140), .SelectionForeColor = Color.White }, .ColumnHeadersDefaultCellStyle = New DataGridViewCellStyle() With { .BackColor = Color.FromArgb(20, 28, 46), .ForeColor = Me.C_ACC, .Font = New Font("Segoe UI", 8F, FontStyle.Bold) }, .AlternatingRowsDefaultCellStyle = New DataGridViewCellStyle() With { .BackColor = Color.FromArgb(34, 44, 62) }, .ColumnHeadersHeight = 26, .RowTemplate = New DataGridViewRow() With { .Height = 22 }, .EnableHeadersVisualStyles = False, .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None }
			Me.BuildColumns()
			MyBase.Controls.Add(Me._dgv)
			MyBase.Controls.Add(pnlLeg)
			MyBase.Controls.Add(pnlHdr)
		End Sub

		Private Sub BuildColumns()
			Dim colTag As DataGridViewTextBoxColumn = New DataGridViewTextBoxColumn() With { .HeaderText = "Tag", .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, .FillWeight = 42F }
			Dim colDesc As DataGridViewTextBoxColumn = New DataGridViewTextBoxColumn() With { .HeaderText = "Description", .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, .FillWeight = 62F }
			Dim colCat As DataGridViewTextBoxColumn = New DataGridViewTextBoxColumn() With { .HeaderText = "Cat", .Width = 40, .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .DefaultCellStyle = New DataGridViewCellStyle() With { .Alignment = DataGridViewContentAlignment.MiddleCenter } }
			Dim colVar As DataGridViewTextBoxColumn = New DataGridViewTextBoxColumn() With { .HeaderText = "ME Variable", .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, .FillWeight = 80F }
			Dim colType As DataGridViewTextBoxColumn = New DataGridViewTextBoxColumn() With { .HeaderText = "Type", .Width = 50, .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .DefaultCellStyle = New DataGridViewCellStyle() With { .Alignment = DataGridViewContentAlignment.MiddleCenter } }
			Dim colVal As DataGridViewTextBoxColumn = New DataGridViewTextBoxColumn() With { .HeaderText = "Value", .Width = 96, .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .DefaultCellStyle = New DataGridViewCellStyle() With { .ForeColor = Me.C_GREEN, .BackColor = Color.FromArgb(20, 28, 46), .Alignment = DataGridViewContentAlignment.MiddleRight } }
			Dim colRaw As DataGridViewTextBoxColumn = New DataGridViewTextBoxColumn() With { .HeaderText = "Raw", .Width = 58, .AutoSizeMode = DataGridViewAutoSizeColumnMode.None, .DefaultCellStyle = New DataGridViewCellStyle() With { .ForeColor = Me.C_ACC, .Alignment = DataGridViewContentAlignment.MiddleRight } }
			Me._dgv.Columns.AddRange(New DataGridViewColumn() { colTag, colDesc, colCat, colVar, colType, colVal, colRaw })
		End Sub

		Private Sub PopulateRows()
			Me._dgv.Rows.Clear()
			Me._rowPoint.Clear()
			Try
				For Each p As IoPoint In Me._map.Points
					Dim typeTxt As String = If((p.Store = MbStore.HoldingRegister), "INT", "BOOL")
					Dim meVar As String = "Application.GVL." + p.Tag
					Me._dgv.Rows.Add(New Object() { p.Tag, p.Description, p.CategoryText, meVar, typeTxt, "—", "—" })
					Me._rowPoint.Add(p)
				Next
			Finally
				Dim enumerator As List(Of IoPoint).Enumerator
				CType(enumerator, IDisposable).Dispose()
			End Try
		End Sub

		Private Sub RefreshValues(sender As Object, e As EventArgs)
			Dim link As ReactorMeLink = Me._getLink()
			Dim connected As Boolean = link IsNot Nothing AndAlso link.IsConnected
			Me._lblConn.Text = If(connected, "● Connected (PLC SIM ME)", "● Offline (nilai lokal)")
			Me._lblConn.ForeColor = If(connected, Me.C_GREEN, Me.C_DIM)
			Dim num As Integer = Me._rowPoint.Count - 1
			For i As Integer = 0 To num
				Dim p As IoPoint = Me._rowPoint(i)
				Dim valText As String = "—"
				Dim rawText As String = "—"
				Dim onState As Integer = -1
				Select Case p.Category
					Case IoCategory.AnalogIn
						Dim eng As Double = Me.SensorEng(p.Tag)
						Dim raw As Integer = ReactorRegisterMap.EngToRaw(eng, p.EngMin, p.EngMax)
						valText = eng.ToString("F1") + If((Operators.CompareString(p.Unit, "", False) = 0), "", (" " + p.Unit))
						rawText = raw.ToString()
					Case IoCategory.AnalogOut
						Dim raw2 As Integer = 0
						Dim flag As Boolean = link IsNot Nothing AndAlso link.LastAoRaw.ContainsKey(p.Tag)
						If flag Then
							raw2 = link.LastAoRaw(p.Tag)
						End If
						valText = ReactorRegisterMap.RawToEng(raw2, p.EngMin, p.EngMax).ToString("F1") + If((Operators.CompareString(p.Unit, "", False) = 0), "", (" " + p.Unit))
						rawText = raw2.ToString()
					Case IoCategory.DigitalIn
						Dim b As Boolean = Me.DiBool(p.Tag)
						valText = If(b, "ON", "OFF")
						rawText = If(b, "1", "0")
						onState = If(b, 1, 0)
					Case IoCategory.DigitalOut
						Dim b2 As Boolean = Me.DoBool(p.Tag)
						valText = If(b2, "ON", "OFF")
						rawText = If(b2, "1", "0")
						onState = If(b2, 1, 0)
				End Select
				Dim row As DataGridViewRow = Me._dgv.Rows(i)
				Dim flag2 As Boolean = Not Object.Equals(RuntimeHelpers.GetObjectValue(row.Cells(5).Value), valText)
				If flag2 Then
					row.Cells(5).Value = valText
				End If
				Dim flag3 As Boolean = Not Object.Equals(RuntimeHelpers.GetObjectValue(row.Cells(6).Value), rawText)
				If flag3 Then
					row.Cells(6).Value = rawText
				End If
				Dim flag4 As Boolean = onState >= 0
				If flag4 Then
					row.Cells(5).Style.ForeColor = If((onState = 1), Me.C_GREEN, Me.C_DIM)
				End If
			Next
		End Sub

		Private Function SensorEng(tag As String) As Double
			Dim SensorEng As Double
			If Operators.CompareString(tag, "TT_101", False) <> 0 Then
				If Operators.CompareString(tag, "PT_102", False) <> 0 Then
					If Operators.CompareString(tag, "LT_103", False) <> 0 Then
						If Operators.CompareString(tag, "AT_pH", False) <> 0 Then
							If Operators.CompareString(tag, "AT_DO", False) <> 0 Then
								If Operators.CompareString(tag, "IT_Agit", False) <> 0 Then
									SensorEng = 0.0
								Else
									SensorEng = Me._model.AgitCurrent
								End If
							Else
								SensorEng = Me._model.DissolvedO
							End If
						Else
							SensorEng = Me._model.PH
						End If
					Else
						SensorEng = Me._model.Level
					End If
				Else
					SensorEng = Me._model.Pressure
				End If
			Else
				SensorEng = Me._model.Temperature
			End If
			Return SensorEng
		End Function

		Private Function DiBool(tag As String) As Boolean
			Dim num As UInteger = <PrivateImplementationDetails>.ComputeStringHash(tag)
			If num <= 3027127019UI Then
				If num <= 1185170623UI Then
					If num <> 1112215398UI Then
						If num = 1185170623UI Then
							If Operators.CompareString(tag, "TSH_101", False) = 0 Then
								Return Me._model.Tsh_Temp
							End If
						End If
					ElseIf Operators.CompareString(tag, "PSH_102", False) = 0 Then
						Return Me._model.Psh_Pressure
					End If
				ElseIf num <> 2498358257UI Then
					If num <> 2683174138UI Then
						If num = 3027127019UI Then
							If Operators.CompareString(tag, "ZSC_FV01", False) = 0 Then
								Return Me._model.Ls_FeedA_Closed
							End If
						End If
					ElseIf Operators.CompareString(tag, "ZSO_DV04", False) = 0 Then
						Return Me._model.Ls_Drain_Open
					End If
				ElseIf Operators.CompareString(tag, "XR_Agit", False) = 0 Then
					Return Me._model.Xr_Agit
				End If
			ElseIf num <= 3306270947UI Then
				If num <> 3094237495UI Then
					If num = 3306270947UI Then
						If Operators.CompareString(tag, "ZSO_FV05", False) = 0 Then
							Return Me._model.Ls_FeedB_Open
						End If
					End If
				ElseIf Operators.CompareString(tag, "ZSC_FV05", False) = 0 Then
					Return Me._model.Ls_FeedB_Closed
				End If
			ElseIf num <> 3373381423UI Then
				If num <> 3572545326UI Then
					If num = 3608780327UI Then
						If Operators.CompareString(tag, "LSH_101", False) = 0 Then
							Return Me._model.Lsh_Level
						End If
					End If
				ElseIf Operators.CompareString(tag, "ZSC_DV04", False) = 0 Then
					Return Me._model.Ls_Drain_Closed
				End If
			ElseIf Operators.CompareString(tag, "ZSO_FV01", False) = 0 Then
				Return Me._model.Ls_FeedA_Open
			End If
			Return False
		End Function

		Private Function DoBool(tag As String) As Boolean
			Dim DoBool As Boolean
			If Operators.CompareString(tag, "FV_01", False) <> 0 Then
				If Operators.CompareString(tag, "FV_05", False) <> 0 Then
					If Operators.CompareString(tag, "DV_04", False) <> 0 Then
						DoBool = Operators.CompareString(tag, "M_Agit", False) = 0 AndAlso Me._model.CmdAgitator
					Else
						DoBool = Me._model.CmdDrain
					End If
				Else
					DoBool = Me._model.CmdFeedB
				End If
			Else
				DoBool = Me._model.CmdFeedA
			End If
			Return DoBool
		End Function

		Private Sub BeginDrag(sender As Object, e As MouseEventArgs)
			Dim flag As Boolean = e.Button <> MouseButtons.Left
			If Not flag Then
				TagTableForm.ReleaseCapture()
				TagTableForm.SendMessage(MyBase.Handle, 161, 2, 0)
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

		Private C_RED As Color

		Private C_ERR As Color

		Private Const WM_NCLBUTTONDOWN As Integer = 161

		Private Const HTCAPTION As Integer = 2

		Private _model As ReactorModel

		Private _map As ReactorRegisterMap

		Private _getLink As Func(Of ReactorMeLink)

		Private _dgv As DataGridView

		Private _lblConn As Label

		Private _timer As Timer

		Private _rowPoint As List(Of IoPoint)

		Private Const COL_VAL As Integer = 5

		Private Const COL_RAW As Integer = 6
	End Class
End Namespace
