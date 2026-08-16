Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Text
Imports System.Windows.Forms

Namespace ReactorSimulator
	Public Class PidCanvas
		Inherits Panel

		Public Sub New(reactor As ReactorModel)
			Me.C_BG = Color.FromArgb(15, 23, 42)
			Me.C_PANEL = Color.FromArgb(30, 41, 59)
			Me.C_BORDER = Color.FromArgb(51, 65, 85)
			Me.C_TEXT = Color.FromArgb(226, 232, 240)
			Me.C_DIM = Color.FromArgb(100, 116, 139)
			Me.C_MUTED = Color.FromArgb(71, 85, 105)
			Me.C_ACC = Color.FromArgb(56, 189, 248)
			Me.C_GREEN = Color.FromArgb(34, 197, 94)
			Me.C_AMBER = Color.FromArgb(245, 158, 11)
			Me.C_RED = Color.FromArgb(239, 68, 68)
			Me.C_ORANGE = Color.FromArgb(249, 115, 22)
			Me.C_BLUE3 = Color.FromArgb(59, 130, 246)
			Me.C_PURPLE = Color.FromArgb(167, 139, 250)
			Me.C_CYAN = Color.FromArgb(34, 211, 238)
			Me._agitAngle = 0F
			Me._bubbles = New PidCanvas.Bubble(23) {}
			Me._rng = New Random()
			Me._reactor = reactor
			Me.DoubleBuffered = True
			Me.BackColor = Me.C_BG
			Dim i As Integer = 0
			Do
				Me._bubbles(i) = New PidCanvas.Bubble()
				i += 1
			Loop While i <= 23
		End Sub

		Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
		End Sub

		Public Sub UpdateAnimation()
			Me.UpdateBubbles()
			Me._agitAngle = (Me._agitAngle + Me._reactor.AgitDegPerFrame) Mod 360F
			MyBase.Invalidate()
		End Sub

		Private Sub SpawnBubble(b As PidCanvas.Bubble, liquidTopY As Single)
			b.X = 177F + CSng((Me._rng.NextDouble() * 66.0))
			b.Y = Math.Max(liquidTopY + 8F, 162F + CSng((Me._rng.NextDouble() * 14.0)))
			b.Radius = CSng((1.0 + Me._rng.NextDouble() * 3.2))
			b.VX = CSng(((Me._rng.NextDouble() - 0.5) * 0.22))
			b.VY = CSng((-CSng((0.28 + Me._rng.NextDouble() * 0.52))))
			b.Life = 0
			b.MaxLife = 55 + Me._rng.[Next](80)
			b.Active = True
		End Sub

		Private Sub UpdateBubbles()
			Dim bubblesOn As Boolean = Me._reactor.IsBubblesActive
			Dim liqTop As Single = CSng((196.0 - 116.0 * Me._reactor.Level / 100.0))
			For Each b As PidCanvas.Bubble In Me._bubbles
				Dim flag As Boolean = Not b.Active
				If flag Then
					Dim flag2 As Boolean = bubblesOn AndAlso Me._rng.NextDouble() < 0.11
					If flag2 Then
						Me.SpawnBubble(b, liqTop)
					End If
				Else
					Dim flag3 As Boolean = Not bubblesOn
					If flag3 Then
						b.Active = False
					Else
						Dim bubble As PidCanvas.Bubble = b
						Dim ptr As __ByRef(Of Integer) = bubble.Life
						bubble.Life = ptr + 1
						Dim bubble2 As PidCanvas.Bubble = b
						Dim ptr2 As __ByRef(Of Single) = bubble2.X
						bubble2.X = ptr2 + (b.VX + CSng(((Me._rng.NextDouble() - 0.5) * 0.06)))
						Dim bubble3 As PidCanvas.Bubble = b
						ptr2 = bubble3.Y
						bubble3.Y = ptr2 + b.VY
						Dim flag4 As Boolean = b.Life >= b.MaxLife OrElse b.Y < liqTop + 2F
						If flag4 Then
							b.Active = False
						End If
					End If
				End If
			Next
		End Sub

		Protected Overrides Sub OnPaint(e As PaintEventArgs)
			Dim g As Graphics = e.Graphics
			Dim rc As Rectangle = MyBase.ClientRectangle
			g.Clear(Me.C_BG)
			Dim flag As Boolean = rc.Width < 40 OrElse rc.Height < 40
			If Not flag Then
				g.SmoothingMode = SmoothingMode.AntiAlias
				g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit
				Dim sx As Single = CSng(rc.Width) / 500F
				Dim sy As Single = CSng(rc.Height) / 285F
				Dim sc As Single = Math.Min(sx, sy)
				g.TranslateTransform((CSng(rc.Width) - 500F * sc) / 2F, (CSng(rc.Height) - 285F * sc) / 2F)
				g.ScaleTransform(sc, sc)
				Me.DrawPID(g)
			End If
		End Sub

		Private Sub DrawPID(g As Graphics)
			Dim r As ReactorModel = Me._reactor
			Dim T As Single = CSng(r.Temperature)
			Dim pBar As Single = CSng(r.Pressure)
			Dim pHVal As Single = CSng(r.PH)
			Dim doVal As Single = CSng(r.DissolvedO)
			Dim aC As Single = CSng(r.AgitCurrent)
			Dim L As Single = CSng(r.Level)
			Dim curPhase As ReactorModel.BatchPhase = r.CurrentPhase
			Dim run As Boolean = r.IsRunning
			Dim feedA As Boolean = r.IsFeedAOpen
			Dim feedB As Boolean = r.IsFeedBOpen
			Dim steam As Boolean = r.IsSteamActive
			Dim cool As Boolean = r.IsCoolActive
			Dim drain As Boolean = r.IsDrainOpen
			Me.Pipe(g, feedA, Me.C_GREEN, New PointF() { PidCanvas.P(58F, 58F), PidCanvas.P(185F, 58F), PidCanvas.P(185F, 80F) })
			Me.Pipe(g, feedB, Me.C_BLUE3, New PointF() { PidCanvas.P(416F, 44F), PidCanvas.P(240F, 44F), PidCanvas.P(240F, 80F) })
			Me.Pipe(g, steam, Me.C_ORANGE, New PointF() { PidCanvas.P(22F, 205F), PidCanvas.P(159F, 205F), PidCanvas.P(159F, 190F) })
			Me.Pipe(g, cool, Me.C_ACC, New PointF() { PidCanvas.P(490F, 96F), PidCanvas.P(261F, 96F), PidCanvas.P(261F, 100F) })
			Me.Pipe(g, drain, Me.C_GREEN, New PointF() { PidCanvas.P(210F, 196F), PidCanvas.P(210F, 250F) })
			Me.Jacket(g, 157F, 82F, 8F, 112F, steam, Me.C_ORANGE)
			Me.Jacket(g, 255F, 82F, 8F, 112F, cool, Me.C_ACC)
			Me.Vessel(g, 165F, 80F, 90F, 116F, L, T)
			Me.DrawBubbles(g, L)
			Me.Agitator(g, 210F, 42F, 165F, Me._agitAngle)
			Me.FeedTank(g, 18F, 40F, 40F, 38F, "Reaktan A", Me.C_GREEN)
			Me.FeedTank(g, 416F, 22F, 44F, 38F, "Reaktan B", Me.C_BLUE3)
			Me.ValveH(g, 108F, 58F, feedA, "FV-01")
			Me.ValveH(g, 338F, 44F, feedB, "FV-05")
			Me.ValveH(g, 92F, 205F, steam, "TCV-02")
			Me.ValveH(g, 425F, 96F, cool, "TCV-03")
			Me.ValveV(g, 210F, 224F, drain, "DV-04")
			Me.DrawTagCenter(g, 92F, 224F, r.PosSteam.ToString("F0") + "%", Me.C_ORANGE, 6F, FontStyle.Bold)
			Me.DrawTagCenter(g, 425F, 116F, r.PosCool.ToString("F0") + "%", Me.C_ACC, 6F, FontStyle.Bold)
			Dim fpts As PointF() = New PointF() { PidCanvas.P(198F, 250F), PidCanvas.P(222F, 250F), PidCanvas.P(214F, 264F), PidCanvas.P(206F, 264F) }
			Using br As SolidBrush = New SolidBrush(Color.FromArgb(15, 23, 42))
				g.FillPolygon(br, fpts)
			End Using
			Using pn As Pen = New Pen(Me.C_DIM, 1F)
				g.DrawPolygon(pn, fpts)
			End Using
			Me.DrawTag(g, 228F, 252F, "Produk", Me.C_DIM, 6.5F, FontStyle.Regular)
			Me.IsaBubble(g, 300F, 118F, 255F, 118F, "TT", "101", T.ToString("F0") + "°C", Me.C_RED, True)
			Me.IsaBubble(g, 300F, 158F, 255F, 158F, "PT", "102", pBar.ToString("F1") + "b", Me.C_AMBER, True)
			Me.IsaBubble(g, 100F, 104F, 165F, 104F, "LT", "103", L.ToString("F0") + "%", Me.C_ACC, False)
			Me.IsaBubble(g, 100F, 142F, 165F, 142F, "AT", "pH", pHVal.ToString("F1"), Me.C_PURPLE, False)
			Me.IsaBubble(g, 100F, 180F, 165F, 180F, "AT", "DO", doVal.ToString("F0") + "%", Me.C_CYAN, False)
			Me.DrawTag(g, 26F, 218F, "⮕ Steam", Me.C_ORANGE, 7F, FontStyle.Regular)
			Me.DrawTag(g, 446F, 88F, "Cooling ⮕", Me.C_ACC, 7F, FontStyle.Regular)
			Me.DrawTagCenter(g, 210F, 272F, If(run, ("● " + r.PhaseName), "● IDLE"), Me.PhaseCol(curPhase), 7.5F, FontStyle.Bold)
			Me.DrawTag(g, 6F, 6F, "BATCH REACTOR P&ID", Me.C_MUTED, 7F, FontStyle.Bold)
		End Sub

		Private Shared Function P(x As Single, y As Single) As PointF
			Dim P As PointF = New PointF(x, y)
			Return P
		End Function

		Private Sub Pipe(g As Graphics, active As Boolean, col As Color, pts As PointF())
			' The following expression was wrapped in a checked-statement
			Using pn As Pen = New Pen(If(active, col, Me.C_BORDER), 4F)
				pn.LineJoin = LineJoin.Round
				Dim num As Integer = pts.Length - 2
				For i As Integer = 0 To num
					g.DrawLine(pn, pts(i), pts(i + 1))
				Next
			End Using
		End Sub

		Private Sub Jacket(g As Graphics, x As Single, y As Single, w As Single, h As Single, active As Boolean, col As Color)
			Using br As SolidBrush = New SolidBrush(If(active, Color.FromArgb(80, CInt(col.R), CInt(col.G), CInt(col.B)), Me.C_PANEL))
				g.FillRectangle(br, x, y, w, h)
			End Using
			Using pn As Pen = New Pen(If(active, Color.FromArgb(120, CInt(col.R), CInt(col.G), CInt(col.B)), Me.C_BORDER), 0.5F)
				g.DrawRectangle(pn, x, y, w, h)
			End Using
		End Sub

		Private Sub Vessel(g As Graphics, x As Single, y As Single, w As Single, h As Single, level As Single, temp As Single)
			Dim rc As RectangleF = New RectangleF(x, y, w, h)
			Dim clip As GraphicsPath = PidCanvas.RoundRect(rc, 12F)
			g.SetClip(clip)
			Using br As SolidBrush = New SolidBrush(Color.FromArgb(11, 18, 32))
				g.FillRectangle(br, rc)
			End Using
			Dim fh As Single = h * level / 100F
			Dim fy As Single = y + h - fh
			Using br2 As SolidBrush = New SolidBrush(PidCanvas.LiquidCol(temp))
				g.FillRectangle(br2, x, fy, w, fh)
			End Using
			Dim flag As Boolean = fh > 3F
			If flag Then
				Using pn As Pen = New Pen(Color.FromArgb(50, 255, 255, 255), 1F)
					g.DrawLine(pn, x + 3F, fy, x + w - 3F, fy)
				End Using
			End If
			g.ResetClip()
			Using pn2 As Pen = New Pen(Color.FromArgb(148, 163, 184), 1.6F)
				g.DrawPath(pn2, clip)
			End Using
		End Sub

		Private Sub DrawBubbles(g As Graphics, level As Single)
			Dim clip As GraphicsPath = PidCanvas.RoundRect(New RectangleF(165F, 80F, 90F, 116F), 12F)
			g.SetClip(clip)
			For Each b As PidCanvas.Bubble In Me._bubbles
				Dim flag As Boolean = Not b.Active
				If Not flag Then
					Dim t As Single = CSng(b.Life) / CSng(b.MaxLife)
					Dim op As Single = If((t < 0.15F), (t / 0.15F * 0.65F), ((1F - t) * 0.65F))
					Dim flag2 As Boolean = op < 0.01F
					If Not flag2 Then
						Dim a As Integer
						a = CInt(Math.Round(CDbl((op * 255F))))
						Using br As SolidBrush = New SolidBrush(Color.FromArgb(a, 200, 230, 255))
							g.FillEllipse(br, b.X - b.Radius, b.Y - b.Radius, b.Radius * 2F, b.Radius * 2F)
						End Using
						Using pn As Pen = New Pen(Color.FromArgb(CInt(Math.Round(CDbl(a) * 0.8)), 220, 240, 255), 0.45F)
							g.DrawEllipse(pn, b.X - b.Radius, b.Y - b.Radius, b.Radius * 2F, b.Radius * 2F)
						End Using
					End If
				End If
			Next
			g.ResetClip()
		End Sub

		Private Sub Agitator(g As Graphics, cx As Single, mTop As Single, shaftBot As Single, angle As Single)
			Using br As SolidBrush = New SolidBrush(Me.C_PANEL)
				g.FillRectangle(br, cx - 15F, mTop, 30F, 16F)
			End Using
			Using br2 As SolidBrush = New SolidBrush(Color.FromArgb(15, 23, 42))
				g.FillRectangle(br2, cx - 13F, mTop + 2F, 26F, 12F)
			End Using
			Using pn As Pen = New Pen(Me.C_MUTED, 1F)
				g.DrawRectangle(pn, cx - 15F, mTop, 30F, 16F)
			End Using
			Using f As Font = New Font("Segoe UI", 7.5F, FontStyle.Bold)
				Using br3 As SolidBrush = New SolidBrush(Color.FromArgb(148, 163, 184))
					g.DrawString("M", f, br3, cx - g.MeasureString("M", f).Width / 2F, mTop + 4F)
				End Using
			End Using
			Using br4 As SolidBrush = New SolidBrush(Me.C_BORDER)
				g.FillRectangle(br4, cx - 6F, mTop + 16F, 12F, 5F)
			End Using
			Using pn2 As Pen = New Pen(Color.FromArgb(100, 116, 139), 2.5F)
				g.DrawLine(pn2, cx, mTop + 21F, cx, shaftBot)
			End Using
			Using pn3 As Pen = New Pen(Color.FromArgb(80, 148, 163, 184), 1F)
				pn3.DashStyle = DashStyle.Dash
				pn3.DashPattern = New Single() { 14F, 6F }
				g.DrawLine(pn3, cx, mTop + 21F, cx, shaftBot)
			End Using
			Me.Impeller(g, cx, 165F, 30F, angle, True)
			Me.Impeller(g, cx, 120F, 17F, angle + 60F, False)
		End Sub

		Private Sub Impeller(g As Graphics, cx As Single, cy As Single, radius As Single, angle As Single, isLower As Boolean)
			Dim scale As Single = radius / 30F
			Dim blade As Integer = 0
			Do
				Dim st As GraphicsState = g.Save()
				g.TranslateTransform(cx, cy)
				g.RotateTransform(angle + CSng(blade) * 120F)
				g.ScaleTransform(scale, scale)
				Dim path As GraphicsPath = New GraphicsPath()
				If isLower Then
					path.AddBeziers(New PointF() { PidCanvas.P(3F, -5F), PidCanvas.P(8F, -11F), PidCanvas.P(16F, -18F), PidCanvas.P(12F, -26F), PidCanvas.P(10F, -30F), PidCanvas.P(3F, -30F), PidCanvas.P(-1F, -26F), PidCanvas.P(-5F, -22F), PidCanvas.P(-5F, -14F), PidCanvas.P(-3F, -5F) })
					path.CloseFigure()
					Using br As SolidBrush = New SolidBrush(If((blade = 1), Color.FromArgb(148, 163, 184), Color.FromArgb(124, 142, 163)))
						g.FillPath(br, path)
					End Using
					Using pn As Pen = New Pen(Color.FromArgb(71, 85, 105), 0.7F)
						g.DrawPath(pn, path)
					End Using
				Else
					path.AddBeziers(New PointF() { PidCanvas.P(2F, -3F), PidCanvas.P(5F, -7F), PidCanvas.P(10F, -12F), PidCanvas.P(8F, -17F), PidCanvas.P(6F, -20F), PidCanvas.P(2F, -20F), PidCanvas.P(-1F, -17F), PidCanvas.P(-3F, -14F), PidCanvas.P(-3F, -9F), PidCanvas.P(-2F, -3F) })
					path.CloseFigure()
					Using br2 As SolidBrush = New SolidBrush(Color.FromArgb(100, 116, 139))
						g.FillPath(br2, path)
					End Using
					Using pn2 As Pen = New Pen(Color.FromArgb(71, 85, 105), 0.6F)
						g.DrawPath(pn2, path)
					End Using
				End If
				path.Dispose()
				g.Restore(st)
				blade += 1
			Loop While blade <= 2
			Dim hr As Single = If(isLower, 6F, 4F)
			Dim ir As Single = If(isLower, 2.5F, 1.8F)
			Using br3 As SolidBrush = New SolidBrush(Me.C_BORDER)
				g.FillEllipse(br3, cx - hr, cy - hr, hr * 2F, hr * 2F)
			End Using
			Using pn3 As Pen = New Pen(Color.FromArgb(100, 116, 139), 1.2F)
				g.DrawEllipse(pn3, cx - hr, cy - hr, hr * 2F, hr * 2F)
			End Using
			Using br4 As SolidBrush = New SolidBrush(Color.FromArgb(15, 23, 42))
				g.FillEllipse(br4, cx - ir, cy - ir, ir * 2F, ir * 2F)
			End Using
		End Sub

		Private Sub FeedTank(g As Graphics, x As Single, y As Single, w As Single, h As Single, lbl As String, col As Color)
			Using br As SolidBrush = New SolidBrush(Color.FromArgb(15, 23, 42))
				g.FillRectangle(br, x, y, w, h)
			End Using
			Using pn As Pen = New Pen(Me.C_MUTED, 0.7F)
				g.DrawLine(pn, x, y + 8F, x + w, y + 8F)
			End Using
			Using pn2 As Pen = New Pen(col, 1F)
				g.DrawRectangle(pn2, x, y, w, h)
			End Using
			Me.DrawTag(g, x + 2F, y - 13F, lbl, Me.C_DIM, 6.5F, FontStyle.Regular)
			Dim cx As Single = x + w / 2F
			Dim pts As PointF() = New PointF() { PidCanvas.P(cx - 8F, y + 12F), PidCanvas.P(cx + 8F, y + 12F), PidCanvas.P(cx, y + 28F) }
			Using br2 As SolidBrush = New SolidBrush(Color.FromArgb(40, CInt(col.R), CInt(col.G), CInt(col.B)))
				g.FillPolygon(br2, pts)
			End Using
			Using pn3 As Pen = New Pen(col, 0.8F)
				g.DrawPolygon(pn3, pts)
			End Using
		End Sub

		Private Sub ValveH(g As Graphics, cx As Single, cy As Single, isOpen As Boolean, tag As String)
			Using pn As Pen = New Pen(Color.FromArgb(148, 163, 184), 1.5F)
				g.DrawLine(pn, cx, cy - 9F, cx, cy - 17F)
			End Using
			Using br As SolidBrush = New SolidBrush(Me.C_BORDER)
				g.FillRectangle(br, cx - 7F, cy - 24F, 14F, 8F)
			End Using
			Using pn2 As Pen = New Pen(Color.FromArgb(148, 163, 184), 1F)
				g.DrawRectangle(pn2, cx - 7F, cy - 24F, 14F, 8F)
			End Using
			Dim c As Color = If(isOpen, Me.C_GREEN, Me.C_MUTED)
			Dim L As PointF() = New PointF() { PidCanvas.P(cx - 9F, cy - 7F), PidCanvas.P(cx - 9F, cy + 7F), PidCanvas.P(cx, cy) }
			Dim R As PointF() = New PointF() { PidCanvas.P(cx + 9F, cy - 7F), PidCanvas.P(cx + 9F, cy + 7F), PidCanvas.P(cx, cy) }
			Using br2 As SolidBrush = New SolidBrush(c)
				g.FillPolygon(br2, L)
				g.FillPolygon(br2, R)
			End Using
			Using pn3 As Pen = New Pen(Color.FromArgb(30, 41, 59), 0.5F)
				g.DrawPolygon(pn3, L)
				g.DrawPolygon(pn3, R)
			End Using
			Me.DrawTag(g, cx - 16F, cy + 10F, tag, Me.C_DIM, 6F, FontStyle.Regular)
		End Sub

		Private Sub ValveV(g As Graphics, cx As Single, cy As Single, isOpen As Boolean, tag As String)
			Using pn As Pen = New Pen(Color.FromArgb(148, 163, 184), 1.5F)
				g.DrawLine(pn, cx + 9F, cy, cx + 17F, cy)
			End Using
			Using br As SolidBrush = New SolidBrush(Me.C_BORDER)
				g.FillRectangle(br, cx + 17F, cy - 7F, 8F, 14F)
			End Using
			Using pn2 As Pen = New Pen(Color.FromArgb(148, 163, 184), 1F)
				g.DrawRectangle(pn2, cx + 17F, cy - 7F, 8F, 14F)
			End Using
			Dim c As Color = If(isOpen, Me.C_GREEN, Me.C_MUTED)
			Dim T As PointF() = New PointF() { PidCanvas.P(cx - 7F, cy - 9F), PidCanvas.P(cx + 7F, cy - 9F), PidCanvas.P(cx, cy) }
			Dim B As PointF() = New PointF() { PidCanvas.P(cx - 7F, cy + 9F), PidCanvas.P(cx + 7F, cy + 9F), PidCanvas.P(cx, cy) }
			Using br2 As SolidBrush = New SolidBrush(c)
				g.FillPolygon(br2, T)
				g.FillPolygon(br2, B)
			End Using
			Using pn3 As Pen = New Pen(Color.FromArgb(30, 41, 59), 0.5F)
				g.DrawPolygon(pn3, T)
				g.DrawPolygon(pn3, B)
			End Using
			Me.DrawTag(g, cx - 12F, cy + 12F, tag, Me.C_DIM, 6F, FontStyle.Regular)
		End Sub

		Private Sub IsaBubble(g As Graphics, cx As Single, cy As Single, sx As Single, sy As Single, tag As String, num As String, value As String, col As Color, valueRight As Boolean)
			Using pn As Pen = New Pen(Color.FromArgb(71, 85, 105), 1F)
				pn.DashStyle = DashStyle.Dash
				pn.DashPattern = New Single() { 2F, 2F }
				g.DrawLine(pn, cx, cy, sx, sy)
			End Using
			Using br As SolidBrush = New SolidBrush(Color.FromArgb(11, 18, 32))
				g.FillEllipse(br, cx - 12F, cy - 12F, 24F, 24F)
			End Using
			Using pn2 As Pen = New Pen(Color.FromArgb(148, 163, 184), 1.3F)
				g.DrawEllipse(pn2, cx - 12F, cy - 12F, 24F, 24F)
			End Using
			Using pn3 As Pen = New Pen(Color.FromArgb(71, 85, 105), 0.6F)
				g.DrawLine(pn3, cx - 10F, cy, cx + 10F, cy)
			End Using
			Using f As Font = New Font("Segoe UI", 7F, FontStyle.Bold)
				Using br2 As SolidBrush = New SolidBrush(Color.FromArgb(203, 213, 225))
					Dim sz As SizeF = g.MeasureString(tag, f)
					g.DrawString(tag, f, br2, cx - sz.Width / 2F, cy - sz.Height - 0.5F)
				End Using
			End Using
			Using f2 As Font = New Font("Segoe UI", 5.5F)
				Using br3 As SolidBrush = New SolidBrush(Me.C_DIM)
					g.DrawString(num, f2, br3, cx - g.MeasureString(num, f2).Width / 2F, cy + 3F)
				End Using
			End Using
			Using f3 As Font = New Font("Consolas", 8.5F, FontStyle.Bold)
				Using br4 As SolidBrush = New SolidBrush(col)
					If valueRight Then
						g.DrawString(value, f3, br4, cx + 14F, cy - 5F)
					Else
						Dim sz2 As SizeF = g.MeasureString(value, f3)
						g.DrawString(value, f3, br4, cx - 14F - sz2.Width, cy - 5F)
					End If
				End Using
			End Using
		End Sub

		Private Sub DrawTag(g As Graphics, x As Single, y As Single, text As String, col As Color, size As Single, style As FontStyle)
			Using f As Font = New Font("Segoe UI", size, style)
				Using br As SolidBrush = New SolidBrush(col)
					g.DrawString(text, f, br, x, y)
				End Using
			End Using
		End Sub

		Private Sub DrawTagCenter(g As Graphics, cx As Single, y As Single, text As String, col As Color, size As Single, style As FontStyle)
			Using f As Font = New Font("Segoe UI", size, style)
				Using br As SolidBrush = New SolidBrush(col)
					g.DrawString(text, f, br, cx - g.MeasureString(text, f).Width / 2F, y)
				End Using
			End Using
		End Sub

		Private Shared Function LiquidCol(T As Single) As Color
			Dim flag As Boolean = T > 75F
			Dim LiquidCol As Color
			If flag Then
				LiquidCol = Color.FromArgb(220, 38, 38)
			Else
				Dim flag2 As Boolean = T > 55F
				If flag2 Then
					LiquidCol = Color.FromArgb(234, 88, 12)
				Else
					Dim flag3 As Boolean = T > 38F
					If flag3 Then
						LiquidCol = Color.FromArgb(37, 99, 235)
					Else
						LiquidCol = Color.FromArgb(30, 64, 175)
					End If
				End If
			End If
			Return LiquidCol
		End Function

		Private Function PhaseCol(ph As ReactorModel.BatchPhase) As Color
			Dim PhaseCol As Color
			Select Case ph
				Case ReactorModel.BatchPhase.ChargingA
					PhaseCol = Me.C_DIM
				Case ReactorModel.BatchPhase.ChargingB
					PhaseCol = Me.C_BLUE3
				Case ReactorModel.BatchPhase.Heating
					PhaseCol = Me.C_ORANGE
				Case ReactorModel.BatchPhase.Reaction
					PhaseCol = Me.C_RED
				Case ReactorModel.BatchPhase.Cooling
					PhaseCol = Me.C_ACC
				Case ReactorModel.BatchPhase.Discharge
					PhaseCol = Me.C_GREEN
				Case ReactorModel.BatchPhase.Complete
					PhaseCol = Me.C_GREEN
				Case Else
					PhaseCol = Me.C_DIM
			End Select
			Return PhaseCol
		End Function

		Private Shared Function RoundRect(r As RectangleF, rad As Single) As GraphicsPath
			Dim p As GraphicsPath = New GraphicsPath()
			Dim d As Single = rad * 2F
			p.AddArc(r.Left, r.Top, d, d, 180F, 90F)
			p.AddArc(r.Right - d, r.Top, d, d, 270F, 90F)
			p.AddArc(r.Right - d, r.Bottom - d, d, d, 0F, 90F)
			p.AddArc(r.Left, r.Bottom - d, d, d, 90F, 90F)
			p.CloseFigure()
			Return p
		End Function

		Private C_BG As Color

		Private C_PANEL As Color

		Private C_BORDER As Color

		Private C_TEXT As Color

		Private C_DIM As Color

		Private C_MUTED As Color

		Private C_ACC As Color

		Private C_GREEN As Color

		Private C_AMBER As Color

		Private C_RED As Color

		Private C_ORANGE As Color

		Private C_BLUE3 As Color

		Private C_PURPLE As Color

		Private C_CYAN As Color

		Private _reactor As ReactorModel

		Private _agitAngle As Single

		Private Const LW As Single = 500F

		Private Const LH As Single = 285F

		Private Const BPOOL As Integer = 24

		Private _bubbles As PidCanvas.Bubble()

		Private _rng As Random

		Private Class Bubble
			Public Sub New()
				Me.Active = False
			End Sub

			Public Active As Boolean

			Public X As Single

			Public Y As Single

			Public VX As Single

			Public VY As Single

			Public Radius As Single

			Public Life As Integer

			Public MaxLife As Integer
		End Class
	End Class
End Namespace
