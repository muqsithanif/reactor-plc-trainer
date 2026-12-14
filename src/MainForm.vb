Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Runtime.InteropServices
Imports System.Windows.Forms
Imports Microsoft.VisualBasic.CompilerServices

Namespace ReactorSimulator
	' Atribut <DesignerGenerated()> hidup di MainForm.Designer.vb. Dekompiler
	' menyalinnya ke kedua bagian partial class, dan VB menolak atribut yang
	' sama diterapkan dua kali (BC30663).
	Public Partial Class MainForm
		Inherits Form

		Private Declare Function ReleaseCapture Lib "user32.dll" () As Boolean

		Private Declare Function SendMessage Lib "user32.dll" (hWnd As IntPtr, msg As Integer, wParam As Integer, lParam As Integer) As IntPtr

		Public Sub New()
			Me.C_BG = Color.FromArgb(15, 23, 42)
			Me.C_PANEL = Color.FromArgb(30, 41, 59)
			Me.C_BORDER = Color.FromArgb(51, 65, 85)
			Me.C_TEXT = Color.FromArgb(226, 232, 240)
			Me.C_DIM = Color.FromArgb(148, 163, 184)
			Me.C_ACC = Color.FromArgb(56, 189, 248)
			Me.C_GREEN = Color.FromArgb(34, 197, 94)
			Me.C_RED = Color.FromArgb(239, 68, 68)
			Me.C_ORANGE = Color.FromArgb(249, 115, 22)
			Me.C_AMBER = Color.FromArgb(245, 158, 11)
			Me.C_PURPLE = Color.FromArgb(167, 139, 250)
			Me.C_CYAN = Color.FromArgb(34, 211, 238)
			Me.C_ERR = Color.FromArgb(220, 38, 38)
			Me._reactor = New ReactorModel()
			Me.InitializeComponent()
			MyBase.FormBorderStyle = FormBorderStyle.None
			MyBase.Size = New Size(1200, 780)
			Me.MinimumSize = New Size(1000, 640)
			Me.BackColor = Me.C_BG
			Me.Font = New Font("Segoe UI", 8.5F)
			Me.Text = "Batch Reactor Simulator — PLC SIM ME"
			Me.BuildUI()
			Me._reactor.IsRunning = True
			Me._simTimer = New Timer() With { .Interval = 70 }
			AddHandler Me._simTimer.Tick, Sub(s As Object, e As EventArgs)
				Me._reactor.Advance()
			End Sub
			Me._simTimer.Start()
			Me._uiTimer = New Timer() With { .Interval = 100 }
			AddHandler Me._uiTimer.Tick, AddressOf Me.RefreshUI
			Me._uiTimer.Start()
			AddHandler MyBase.FormClosing, Sub(s As Object, e As FormClosingEventArgs)
				Try
					Dim tagForm As TagTableForm = Me._tagForm
					If tagForm IsNot Nothing Then
						tagForm.Close()
					End If
				Catch ex As Exception
				End Try
				Try
					Dim helpForm As HelpForm = Me._helpForm
					If helpForm IsNot Nothing Then
						helpForm.Close()
					End If
				Catch ex2 As Exception
				End Try
				Try
					Dim link As ReactorMeLink = Me._link
					If link IsNot Nothing Then
						link.[Stop]()
					End If
				Catch ex3 As Exception
				End Try
				Me._simTimer.[Stop]()
				Me._uiTimer.[Stop]()
			End Sub
		End Sub

		Private Sub BuildUI()
			Dim pnlHdr As Panel = New Panel() With { .Dock = DockStyle.Top, .Height = 38, .BackColor = Color.FromArgb(6, 8, 16) }
			Dim lblTitle As Label = New Label() With { .Text = "Batch Reactor Simulator — PLC SIM ME", .Font = New Font("Segoe UI", 11F, FontStyle.Bold), .ForeColor = Me.C_ACC, .AutoSize = True, .Location = New Point(12, 8) }
			Me._lblStatus = Me.MakeLabel("● OFFLINE", Me.C_DIM, 9F, FontStyle.Bold, -1, -1)
			Me._lblStatus.Location = New Point(350, 11)
			Dim btnMin As Button = New Button() With { .Text = "—", .Size = New Size(34, 36), .Dock = DockStyle.Right, .FlatStyle = FlatStyle.Flat, .BackColor = Color.FromArgb(6, 8, 16), .ForeColor = Me.C_TEXT, .Font = New Font("Segoe UI", 9F) }
			btnMin.FlatAppearance.BorderSize = 0
			AddHandler btnMin.Click, Sub(s As Object, e As EventArgs)
				MyBase.WindowState = FormWindowState.Minimized
			End Sub
			Dim btnClose As Button = New Button() With { .Text = "X", .Size = New Size(34, 36), .Dock = DockStyle.Right, .FlatStyle = FlatStyle.Flat, .BackColor = Color.FromArgb(6, 8, 16), .ForeColor = Me.C_TEXT, .Font = New Font("Segoe UI", 9F, FontStyle.Bold) }
			btnClose.FlatAppearance.BorderSize = 0
			AddHandler btnClose.Click, Sub(s As Object, e As EventArgs)
				MyBase.Close()
			End Sub
			AddHandler btnClose.MouseEnter, Sub(s As Object, e As EventArgs)
				CType(s, Button).BackColor = Me.C_ERR
			End Sub
			AddHandler btnClose.MouseLeave, Sub(s As Object, e As EventArgs)
				CType(s, Button).BackColor = Color.FromArgb(6, 8, 16)
			End Sub
			pnlHdr.Controls.AddRange(New Control() { lblTitle, Me._lblStatus, btnMin, btnClose })
			AddHandler pnlHdr.MouseDown, AddressOf Me.BeginDrag
			AddHandler lblTitle.MouseDown, AddressOf Me.BeginDrag
			Dim pnlBottom As Panel = New Panel() With { .Dock = DockStyle.Bottom, .Height = 132, .BackColor = Me.C_BG, .Padding = New Padding(6) }
			Me._pnlTrend = New MainForm.DBPanel() With { .Dock = DockStyle.Fill, .BackColor = Color.FromArgb(11, 16, 28) }
			AddHandler Me._pnlTrend.Paint, AddressOf Me.DrawTrend
			AddHandler Me._pnlTrend.Resize, Sub(s As Object, e As EventArgs)
				Me._pnlTrend.Invalidate()
			End Sub
			Me._pnlLog = New RichTextBox() With { .Dock = DockStyle.Right, .Width = 330, .BackColor = Color.FromArgb(6, 8, 16), .ForeColor = Me.C_DIM, .Font = New Font("Consolas", 8F), .[ReadOnly] = True, .BorderStyle = BorderStyle.None, .ScrollBars = RichTextBoxScrollBars.Vertical }
			pnlBottom.Controls.Add(Me._pnlTrend)
			pnlBottom.Controls.Add(Me._pnlLog)
			Dim pnlMid As Panel = New Panel() With { .Dock = DockStyle.Fill, .BackColor = Me.C_BG }
			Me._canvas = New PidCanvas(Me._reactor) With { .Dock = DockStyle.Fill }
			AddHandler Me._canvas.MouseDown, AddressOf Me.BeginDrag
			Dim sidebar As Panel = Me.BuildSidebar()
			pnlMid.Controls.Add(Me._canvas)
			pnlMid.Controls.Add(sidebar)
			MyBase.Controls.Add(pnlMid)
			MyBase.Controls.Add(pnlBottom)
			MyBase.Controls.Add(pnlHdr)
			AddHandler MyBase.MouseDown, AddressOf Me.BeginDrag
			Me.UpdateManualEnabled()
			Me.LogLine("Ready. Click CONNECT to link directly to PLC SIM ME (CODESYS Gateway).")
		End Sub

		Private Function BuildSidebar() As Panel
			Dim sb As Panel = New Panel() With { .Dock = DockStyle.Right, .Width = 336, .BackColor = Me.C_PANEL, .Padding = New Padding(0), .AutoScroll = True }
			Dim y As Integer = 10
			sb.Controls.Add(Me.SectionHdr("PLC SIM ME CONNECTION — CODESYS Gateway", 10, y))
			y += 20
			sb.Controls.Add(Me.MakeLabel("Host", Me.C_DIM, 7.5F, FontStyle.Regular, 10, y + 3))
			Me._txtHost = New TextBox() With { .Text = "127.0.0.1", .Location = New Point(48, y), .Size = New Size(130, 22), .BackColor = Me.C_BG, .ForeColor = Me.C_TEXT, .BorderStyle = BorderStyle.FixedSingle }
			sb.Controls.Add(Me._txtHost)
			sb.Controls.Add(Me.MakeLabel("Port", Me.C_DIM, 7.5F, FontStyle.Regular, 188, y + 3))
			Me._txtPort = New TextBox() With { .Text = "1217", .Location = New Point(222, y), .Size = New Size(54, 22), .BackColor = Me.C_BG, .ForeColor = Me.C_TEXT, .BorderStyle = BorderStyle.FixedSingle }
			sb.Controls.Add(Me._txtPort)
			y += 30
			Me._btnConnect = Me.MakeButton("CONNECT", Me.C_GREEN, 110, 26)
			Me._btnConnect.Location = New Point(10, y)
			AddHandler Me._btnConnect.Click, AddressOf Me.OnConnectClick
			sb.Controls.Add(Me._btnConnect)
			Me._lblConn = Me.MakeLabel("● Disconnected", Me.C_DIM, 8F, FontStyle.Bold, 130, y + 5)
			sb.Controls.Add(Me._lblConn)
			y += 30
			Me._lblCycle = Me.MakeLabel("Cycle: 0    Err: 0", Me.C_DIM, 7.5F, FontStyle.Regular, 10, y)
			sb.Controls.Add(Me._lblCycle)
			y += 24
			Me._btnTagTable = Me.MakeButton("Tag Table", Color.FromArgb(99, 102, 241), 150, 26)
			Me._btnTagTable.Location = New Point(10, y)
			AddHandler Me._btnTagTable.Click, AddressOf Me.OnShowTagTable
			sb.Controls.Add(Me._btnTagTable)
			Me._btnExportTxt = Me.MakeButton("Export Tag TXT", Me.C_ACC, 160, 26)
			Me._btnExportTxt.Location = New Point(166, y)
			AddHandler Me._btnExportTxt.Click, AddressOf Me.OnExportTagTxt
			sb.Controls.Add(Me._btnExportTxt)
			y += 30
			Me._btnHelp = Me.MakeButton("PLC Guide (Indonesian)", Me.C_PURPLE, 316, 26)
			Me._btnHelp.Location = New Point(10, y)
			AddHandler Me._btnHelp.Click, AddressOf Me.OnShowHelp
			sb.Controls.Add(Me._btnHelp)
			y += 36
			sb.Controls.Add(Me.SectionHdr("MANUAL CONTROL (offline)", 10, y))
			Me._lblManMode = Me.MakeLabel("MANUAL", Me.C_GREEN, 7.5F, FontStyle.Bold, 210, y)
			sb.Controls.Add(Me._lblManMode)
			y += 22
			Me._btnFvA = Me.MakeToggle("FV_01 Feed A", 10, y, 150)
			AddHandler Me._btnFvA.Click, Sub(s As Object, e As EventArgs)
				Me.ToggleCmd("FVA")
			End Sub
			Me._btnFvB = Me.MakeToggle("FV_05 Feed B", 172, y, 150)
			AddHandler Me._btnFvB.Click, Sub(s As Object, e As EventArgs)
				Me.ToggleCmd("FVB")
			End Sub
			sb.Controls.AddRange(New Control() { Me._btnFvA, Me._btnFvB })
			y += 32
			Me._btnDrain = Me.MakeToggle("DV_04 Drain", 10, y, 150)
			AddHandler Me._btnDrain.Click, Sub(s As Object, e As EventArgs)
				Me.ToggleCmd("DRAIN")
			End Sub
			Me._btnAgit = Me.MakeToggle("M_Agit Motor", 172, y, 150)
			AddHandler Me._btnAgit.Click, Sub(s As Object, e As EventArgs)
				Me.ToggleCmd("AGIT")
			End Sub
			sb.Controls.AddRange(New Control() { Me._btnDrain, Me._btnAgit })
			y += 40
			Me._lblTcv2 = Me.MakeLabel("TCV_02 Steam: 0%", Me.C_ORANGE, 7.5F, FontStyle.Bold, 10, y)
			sb.Controls.Add(Me._lblTcv2)
			y += 18
			Me._trkTcv2 = Me.MakeSlider(10, y)
			AddHandler Me._trkTcv2.ValueChanged, Sub(s As Object, e As EventArgs)
				Me.OnSlider("TCV2")
			End Sub
			sb.Controls.Add(Me._trkTcv2)
			y += 44
			Me._lblTcv3 = Me.MakeLabel("TCV_03 Cooling: 0%", Me.C_ACC, 7.5F, FontStyle.Bold, 10, y)
			sb.Controls.Add(Me._lblTcv3)
			y += 18
			Me._trkTcv3 = Me.MakeSlider(10, y)
			AddHandler Me._trkTcv3.ValueChanged, Sub(s As Object, e As EventArgs)
				Me.OnSlider("TCV3")
			End Sub
			sb.Controls.Add(Me._trkTcv3)
			y += 44
			Me._lblAgitVal = Me.MakeLabel("AO_Agit Speed: 0%", Me.C_GREEN, 7.5F, FontStyle.Bold, 10, y)
			sb.Controls.Add(Me._lblAgitVal)
			y += 18
			Me._trkAgit = Me.MakeSlider(10, y)
			AddHandler Me._trkAgit.ValueChanged, Sub(s As Object, e As EventArgs)
				Me.OnSlider("AGITSPD")
			End Sub
			sb.Controls.Add(Me._trkAgit)
			y += 44
			sb.Controls.Add(Me.MakeLabel("All I/O values → Tag Table button", Me.C_DIM, 7.5F, FontStyle.Italic, 10, y))
			y += 22
			sb.Controls.Add(Me.SectionHdr("MACHINE HEALTH", 10, y))
			y += 20
			Me._lblSeal = Me.MakeLabel("Agitator Seal: 100%", Me.C_GREEN, 7.5F, FontStyle.Regular, 14, y)
			sb.Controls.Add(Me._lblSeal)
			y += 15
			Me._lblFoul = Me.MakeLabel("HX Fouling: 100%", Me.C_GREEN, 7.5F, FontStyle.Regular, 14, y)
			sb.Controls.Add(Me._lblFoul)
			y += 20
			Dim btnSvc As Button = Me.MakeButton("Service Machine", Color.FromArgb(13, 148, 136), 150, 24)
			btnSvc.Location = New Point(14, y)
			AddHandler btnSvc.Click, Sub(s As Object, e As EventArgs)
				Me._reactor.ServiceMachine()
				Me.LogLine("Machine serviced")
			End Sub
			sb.Controls.Add(btnSvc)
			Return sb
		End Function

		Private Sub OnConnectClick(sender As Object, e As EventArgs)
			Dim flag As Boolean = Me._link IsNot Nothing AndAlso Me._link.IsRunning
			If flag Then
				Me._link.[Stop]()
			Else
				Dim host As String = Me._txtHost.Text.Trim()
				Dim port As Integer
				Dim flag2 As Boolean = Not Integer.TryParse(Me._txtPort.Text.Trim(), port)
				If flag2 Then
					port = 1217
				End If
				Me._link = New ReactorMeLink(Me._reactor)
				AddHandler Me._link.LogMessage, Sub(m As String)
					Me.LogLine(m)
				End Sub
				AddHandler Me._link.ConnectionChanged, AddressOf Me.OnLinkConnChanged
				AddHandler Me._link.Stopped, AddressOf Me.OnLinkStopped
				Me._btnConnect.Text = "CONNECTING…"
				Me._btnConnect.BackColor = Me.C_AMBER
				Me._lblConn.Text = "● Connecting…"
				Me._lblConn.ForeColor = Me.C_AMBER
				Me._link.Start(host, port)
			End If
		End Sub

		Private Sub OnLinkStopped()
			Dim flag As Boolean = Not MyBase.IsHandleCreated
			If Not flag Then
				MyBase.BeginInvoke(Sub()
					Me._btnConnect.Text = "CONNECT"
					Me._btnConnect.BackColor = Me.C_GREEN
					Me._lblConn.Text = "● Disconnected"
					Me._lblConn.ForeColor = Me.C_DIM
					Me._lblStatus.Text = "● OFFLINE"
					Me._lblStatus.ForeColor = Me.C_DIM
					Me.UpdateManualEnabled()
				End Sub)
			End If
		End Sub

		Private Sub OnLinkConnChanged(connected As Boolean)
			Dim isHandleCreated As Boolean = MyBase.IsHandleCreated
			If isHandleCreated Then
				MyBase.BeginInvoke(Sub()
					' Dekompiler memunculkan variabel lokal bikinan compiler
					' ($VB$Local_connected) untuk tangkapan lambda. Tanda $ tidak sah
					' sebagai pengenal VB; parameter aslinya dipakai langsung.
					If connected Then
						Me._lblConn.Text = "● Connected"
						Me._lblConn.ForeColor = Me.C_GREEN
						Me._lblStatus.Text = "● ONLINE (PLC)"
						Me._lblStatus.ForeColor = Me.C_GREEN
					Else
						Me._lblConn.Text = "● Disconnected"
						Me._lblConn.ForeColor = Me.C_DIM
						Me._lblStatus.Text = "● OFFLINE"
						Me._lblStatus.ForeColor = Me.C_DIM
						Me._btnConnect.Text = "CONNECT"
						Me._btnConnect.BackColor = Me.C_GREEN
					End If
					Me.UpdateManualEnabled()
				End Sub)
			End If
		End Sub

		Private Sub OnShowTagTable(sender As Object, e As EventArgs)
			Dim flag As Boolean = Me._tagForm IsNot Nothing AndAlso Not Me._tagForm.IsDisposed
			If flag Then
				Me._tagForm.BringToFront()
				Me._tagForm.Focus()
			Else
				Me._tagForm = New TagTableForm(Me._reactor, Function() Me._link)
				Me._tagForm.Show(Me)
			End If
		End Sub

		Private Sub OnShowHelp(sender As Object, e As EventArgs)
			Dim flag As Boolean = Me._helpForm IsNot Nothing AndAlso Not Me._helpForm.IsDisposed
			If flag Then
				Me._helpForm.BringToFront()
				Me._helpForm.Focus()
			Else
				Me._helpForm = New HelpForm()
				Me._helpForm.Show(Me)
			End If
		End Sub

		Private Sub OnExportTagTxt(sender As Object, e As EventArgs)
			Using dlg As SaveFileDialog = New SaveFileDialog()
				dlg.Filter = "Text (*.txt)|*.txt"
				dlg.FileName = "reactor_tags.txt"
				dlg.Title = "Export Tag List (PLC program reference)"
				Dim flag As Boolean = dlg.ShowDialog(Me) = DialogResult.OK
				If flag Then
					Try
						Dim map As ReactorRegisterMap = New ReactorRegisterMap()
						map.SaveTagListTxt(dlg.FileName)
						Me.LogLine("Tag list exported: " + dlg.FileName)
					Catch ex As Exception
						Me.LogLine("TXT export FAILED: " + ex.Message)
					End Try
				End If
			End Using
		End Sub

		Private ReadOnly Property IsPlcConnected As Boolean
			Get
				Return Me._link IsNot Nothing AndAlso Me._link.IsConnected
			End Get
		End Property

		Private Sub ToggleCmd(which As String)
			Dim isPlcConnected As Boolean = Me.IsPlcConnected
			If Not isPlcConnected Then
				If Operators.CompareString(which, "FVA", False) <> 0 Then
					If Operators.CompareString(which, "FVB", False) <> 0 Then
						If Operators.CompareString(which, "DRAIN", False) <> 0 Then
							If Operators.CompareString(which, "AGIT", False) = 0 Then
								Me._reactor.CmdAgitator = Not Me._reactor.CmdAgitator
							End If
						Else
							Me._reactor.CmdDrain = Not Me._reactor.CmdDrain
						End If
					Else
						Me._reactor.CmdFeedB = Not Me._reactor.CmdFeedB
					End If
				Else
					Me._reactor.CmdFeedA = Not Me._reactor.CmdFeedA
				End If
			End If
		End Sub

		Private Sub OnSlider(which As String)
			Dim isPlcConnected As Boolean = Me.IsPlcConnected
			If Not isPlcConnected Then
				If Operators.CompareString(which, "TCV2", False) <> 0 Then
					If Operators.CompareString(which, "TCV3", False) <> 0 Then
						If Operators.CompareString(which, "AGITSPD", False) = 0 Then
							Me._reactor.CmdAgitPct = CDbl(Me._trkAgit.Value)
						End If
					Else
						Me._reactor.CmdCoolPct = CDbl(Me._trkTcv3.Value)
					End If
				Else
					Me._reactor.CmdSteamPct = CDbl(Me._trkTcv2.Value)
				End If
			End If
		End Sub

		Private Sub UpdateManualEnabled()
			Dim en As Boolean = Not Me.IsPlcConnected
			For Each c As Control In New Control() { Me._btnFvA, Me._btnFvB, Me._btnDrain, Me._btnAgit, Me._trkTcv2, Me._trkTcv3, Me._trkAgit }
				Dim flag As Boolean = c IsNot Nothing
				If flag Then
					c.Enabled = en
				End If
			Next
			Dim flag2 As Boolean = Me._lblManMode IsNot Nothing
			If flag2 Then
				Me._lblManMode.Text = If(en, "MANUAL", "PLC LOCK")
				Me._lblManMode.ForeColor = If(en, Me.C_GREEN, Me.C_AMBER)
			End If
		End Sub

		Private Sub RefreshUI(sender As Object, e As EventArgs)
			Dim r As ReactorModel = Me._reactor
			Me.SetToggle(Me._btnFvA, r.CmdFeedA, "FV_01 Feed A")
			Me.SetToggle(Me._btnFvB, r.CmdFeedB, "FV_05 Feed B")
			Me.SetToggle(Me._btnDrain, r.CmdDrain, "DV_04 Drain")
			Me.SetToggle(Me._btnAgit, r.CmdAgitator, "M_Agit Motor")
			Me._lblTcv2.Text = String.Concat(New String() { "TCV_02 Steam: ", r.CmdSteamPct.ToString("F0"), "%  (pos ", r.PosSteam.ToString("F0"), "%)" })
			Me._lblTcv3.Text = String.Concat(New String() { "TCV_03 Cooling: ", r.CmdCoolPct.ToString("F0"), "%  (pos ", r.PosCool.ToString("F0"), "%)" })
			Me._lblAgitVal.Text = String.Concat(New String() { "AO_Agit Speed: ", r.CmdAgitPct.ToString("F0"), "%  (", r.Rpm.ToString("F0"), " rpm)" })
			Dim isPlcConnected As Boolean = Me.IsPlcConnected
			If isPlcConnected Then
				Me.SyncSlider(Me._trkTcv2, r.CmdSteamPct)
				Me.SyncSlider(Me._trkTcv3, r.CmdCoolPct)
				Me.SyncSlider(Me._trkAgit, r.CmdAgitPct)
			End If
			Me._lblSeal.Text = "Agitator Seal: " + r.SealHealthPct.ToString("F0") + "%"
			Me._lblFoul.Text = "HX Fouling: " + r.FoulingHealthPct.ToString("F0") + "%"
			Me._lblSeal.ForeColor = Me.HealthColor(r.SealHealthPct / 100.0)
			Me._lblFoul.ForeColor = Me.HealthColor(r.FoulingHealthPct / 100.0)
			Dim flag As Boolean = Me._link IsNot Nothing
			If flag Then
				Me._lblCycle.Text = "Cycle: " + Conversions.ToString(Me._link.CycleCount) + "    Err: " + Conversions.ToString(Me._link.ErrorCount)
			End If
			Me._canvas.UpdateAnimation()
			Me._pnlTrend.Invalidate()
		End Sub

		Private Sub SetToggle(btn As Button, on_ As Boolean, baseText As String)
			Dim flag As Boolean = btn Is Nothing
			If Not flag Then
				btn.BackColor = If(on_, Me.C_GREEN, Me.C_BORDER)
				btn.ForeColor = If(on_, Color.White, Me.C_DIM)
			End If
		End Sub

		Private Sub SyncSlider(trk As TrackBar, val As Double)
			' The following expression was wrapped in a checked-expression
			Dim v As Integer = CInt(Math.Round(Math.Max(CDbl(trk.Minimum), Math.Min(CDbl(trk.Maximum), val))))
			Dim flag As Boolean = trk.Value <> v
			If flag Then
				trk.Value = v
			End If
		End Sub

		Private Function HealthColor(pct As Double) As Color
			Dim flag As Boolean = pct > 0.7
			If flag Then
				HealthColor = Me.C_GREEN
			Else
				Dim flag2 As Boolean = pct > 0.4
				If flag2 Then
					HealthColor = Me.C_AMBER
				Else
					HealthColor = Me.C_RED
				End If
			End If
			Return HealthColor
		End Function

		Private Sub DrawTrend(sender As Object, e As PaintEventArgs)
			Dim g As Graphics = e.Graphics
			Dim rc As Rectangle = Me._pnlTrend.ClientRectangle
			g.Clear(Color.FromArgb(11, 16, 28))
			Dim flag As Boolean = rc.Width < 40 OrElse rc.Height < 40
			If Not flag Then
				g.SmoothingMode = SmoothingMode.AntiAlias
				' The legend keeps the top strip to itself; the curves are drawn below it.
				Const legendH As Integer = 20
				rc = New Rectangle(0, 0, rc.Width, rc.Height - legendH - 2)
				g.TranslateTransform(0F, CSng(legendH))
				Dim row As Integer = 1
				Do
					Dim yy As Integer = CInt(Math.Round(CDbl((rc.Height * row)) / 5.0))
					Using pn As Pen = New Pen(Color.FromArgb(28, 40, 60), 1F)
						g.DrawLine(pn, 0, yy, rc.Width, yy)
					End Using
					row += 1
				Loop While row <= 4
				Dim i As Integer = 300
				Dim head As Integer = Me._reactor.TrendHead
				Me.DrawTrendLine(g, rc, Me._reactor.TrendT, head, i, Me.C_RED, 0.0, ReactorModel.TEMP_MAX, Me._reactor.TrendFilled)
				Me.DrawTrendLine(g, rc, Me._reactor.TrendPH, head, i, Me.C_PURPLE, 0.0, ReactorModel.PH_MAX, Me._reactor.TrendFilled)
				Me.DrawTrendLine(g, rc, Me._reactor.TrendL, head, i, Me.C_ACC, 0.0, 100.0, Me._reactor.TrendFilled)
				Me.DrawTrendLine(g, rc, Me._reactor.TrendDO, head, i, Me.C_GREEN, 0.0, 100.0, Me._reactor.TrendFilled)
				g.ResetTransform()
				Dim legendLbls As String() = New String() { "Temperature (0–150 °C)", "pH (0–14)", "Level (0–100 %)", "Dissolved oxygen (0–100 %)" }
				Dim legendCols As Color() = New Color() { Me.C_RED, Me.C_PURPLE, Me.C_ACC, Me.C_GREEN }
				Dim lx As Integer = 6
				Dim ly As Integer = 4
				Dim num As Integer = legendLbls.Length - 1
				For j As Integer = 0 To num
					Using br As SolidBrush = New SolidBrush(legendCols(j))
						Using f As Font = New Font("Segoe UI", 7F)
							g.DrawString(legendLbls(j), f, br, CSng(lx), CSng(ly))
							lx += CInt(Math.Round(CDbl(g.MeasureString(legendLbls(j), f).Width))) + 10
						End Using
					End Using
				Next
			End If
		End Sub

		Private Sub DrawTrendLine(g As Graphics, rc As Rectangle, data As Single(), head As Integer, n As Integer, col As Color, minV As Double, maxV As Double, filled As Boolean)
			Dim pts As List(Of PointF) = New List(Of PointF)()
			Dim range As Double = maxV - minV
			Dim count As Integer = If(filled, n, head)
			Dim num As Integer = count - 1
			For i As Integer = 0 To num
				Dim idx As Integer = If(filled, ((head + i) Mod n), i)
				Dim v As Single = data(idx)

					Dim x As Single = CSng((CDbl(i) / Math.Max(1.0, CDbl(n) - 1.0) * CDbl(rc.Width)))
					Dim yv As Single = CSng(((1.0 - (CDbl(v) - minV) / range) * CDbl(rc.Height)))
					pts.Add(New PointF(x, yv))

			Next
			Dim flag As Boolean = pts.Count < 2
			If Not flag Then
				Using pn As Pen = New Pen(col, 1.5F)
					g.DrawLines(pn, pts.ToArray())
				End Using
			End If
		End Sub

		Private Sub LogLine(msg As String)
			Dim line As String = DateTime.Now.ToString("HH:mm:ss") + "  " + msg + Environment.NewLine
			Dim flag As Boolean = Me._pnlLog Is Nothing
			If Not flag Then
				Dim invokeRequired As Boolean = Me._pnlLog.InvokeRequired
				If invokeRequired Then
					Me._pnlLog.BeginInvoke(Sub()
						Me._pnlLog.AppendText(line)
						Me._pnlLog.ScrollToCaret()
					End Sub)
				Else
					Me._pnlLog.AppendText(line)
					Me._pnlLog.ScrollToCaret()
				End If
			End If
		End Sub

		Private Function SectionHdr(text As String, x As Integer, y As Integer) As Label
			Return Me.MakeLabel(text, Me.C_ACC, 8F, FontStyle.Bold, x, y)
		End Function

		Private Function MakeLabel(text As String, col As Color, size As Single, Optional style As FontStyle = FontStyle.Regular, Optional x As Integer = -1, Optional y As Integer = -1) As Label
			Dim i As Label = New Label() With { .Text = text, .ForeColor = col, .BackColor = Color.Transparent, .Font = New Font("Segoe UI", size, style), .AutoSize = True }
			Dim flag As Boolean = x >= 0
			If flag Then
				i.Location = New Point(x, y)
			End If
			Return i
		End Function

		Private Function MakeButton(text As String, bg As Color, w As Integer, h As Integer) As Button
			Dim btn As Button = New Button() With { .Text = text, .Size = New Size(w, h), .FlatStyle = FlatStyle.Flat, .BackColor = bg, .ForeColor = Color.White, .Font = New Font("Segoe UI", 8F, FontStyle.Bold) }
			btn.FlatAppearance.BorderSize = 0
			Return btn
		End Function

		Private Function MakeToggle(text As String, x As Integer, y As Integer, w As Integer) As Button
			Dim btn As Button = New Button() With { .Text = text, .Size = New Size(w, 26), .Location = New Point(x, y), .FlatStyle = FlatStyle.Flat, .BackColor = Me.C_BORDER, .ForeColor = Me.C_DIM, .Font = New Font("Segoe UI", 8F, FontStyle.Bold) }
			btn.FlatAppearance.BorderSize = 0
			Return btn
		End Function

		Private Function MakeSlider(x As Integer, y As Integer) As TrackBar
			Return New TrackBar() With { .Minimum = 0, .Maximum = 100, .Value = 0, .TickStyle = TickStyle.None, .SmallChange = 1, .LargeChange = 10, .AutoSize = False, .Location = New Point(x, y), .Size = New Size(310, 32), .BackColor = Me.C_PANEL }
		End Function

		Private Sub BeginDrag(sender As Object, e As MouseEventArgs)
			Dim flag As Boolean = e.Button <> MouseButtons.Left
			If Not flag Then
				MainForm.ReleaseCapture()
				MainForm.SendMessage(MyBase.Handle, 161, 2, 0)
			End If
		End Sub

		Private C_BG As Color

		Private C_PANEL As Color

		Private C_BORDER As Color

		Private C_TEXT As Color

		Private C_DIM As Color

		Private C_ACC As Color

		Private C_GREEN As Color

		Private C_RED As Color

		Private C_ORANGE As Color

		Private C_AMBER As Color

		Private C_PURPLE As Color

		Private C_CYAN As Color

		Private C_ERR As Color

		Private Const WM_NCLBUTTONDOWN As Integer = 161

		Private Const HTCAPTION As Integer = 2

		Private _reactor As ReactorModel

		Private _link As ReactorMeLink

		Private _simTimer As Timer

		Private _uiTimer As Timer

		Private _canvas As PidCanvas

		Private _lblStatus As Label

		Private _txtHost As TextBox

		Private _txtPort As TextBox

		Private _btnConnect As Button

		Private _lblConn As Label

		Private _lblCycle As Label

		Private _btnTagTable As Button

		Private _btnExportTxt As Button

		Private _btnHelp As Button

		Private _tagForm As TagTableForm

		Private _helpForm As HelpForm

		Private _btnFvA As Button

		Private _btnFvB As Button

		Private _btnDrain As Button

		Private _btnAgit As Button

		Private _trkTcv2 As TrackBar

		Private _trkTcv3 As TrackBar

		Private _trkAgit As TrackBar

		Private _lblTcv2 As Label

		Private _lblTcv3 As Label

		Private _lblAgitVal As Label

		Private _lblManMode As Label

		Private _lblSeal As Label

		Private _lblFoul As Label

		Private _pnlTrend As Panel

		Private _pnlLog As RichTextBox

		Private Class DBPanel
			Inherits Panel

			Public Sub New()
				Me.DoubleBuffered = True
			End Sub

			Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
			End Sub
		End Class
	End Class
End Namespace
