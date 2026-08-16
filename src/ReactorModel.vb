Imports System

Namespace ReactorSimulator
	Public Class ReactorModel
		Public Sub New()
			Me.CmdFeedA = False
			Me.CmdFeedB = False
			Me.CmdDrain = False
			Me.CmdAgitator = False
			Me.CmdSteamPct = 0.0
			Me.CmdCoolPct = 0.0
			Me.CmdAgitPct = 0.0
			Me.PosFeedA = 0.0
			Me.PosFeedB = 0.0
			Me.PosDrain = 0.0
			Me.PosSteam = 0.0
			Me.PosCool = 0.0
			Me.Rpm = 0.0
			Me.Temperature = 25.0
			Me.Pressure = 1.0
			Me.PH = 7.0
			Me.DissolvedO = 90.0
			Me.AgitCurrent = 0.0
			Me.Level = 0.0
			Me._T = 25.0
			Me._P = 1.0
			Me._phv = 7.0
			Me._DO = 90.0
			Me._I = 0.0
			Me._nA = 0.0
			Me._nB = 0.0
			Me._nP = 0.0
			Me._qBuf = New Double(255) {}
			Me._qHead = 0
			Me._deadTicks = Math.Min(255, 25)
			Me.TargetTemp = 80.0
			Me.Agitation = 200.0
			Me.BatchAge = 0
			Me.LastServiceBatch = 0
			Me.CurrentPhase = ReactorModel.BatchPhase.Idle
			Me.IsRunning = False
			Me.ActiveAnomaly = ReactorModel.AnomalyMode.None
			Me._lastRate = 0.0
			Me.TrendT = New Single(299) {}
			Me.TrendPH = New Single(299) {}
			Me.TrendL = New Single(299) {}
			Me.TrendDO = New Single(299) {}
			Me.TrendHead = 0
			Me._trendFilled = False
			Me._rng = New Random()
		End Sub

		Public Property CmdFeedA As Boolean

		Public Property CmdFeedB As Boolean

		Public Property CmdDrain As Boolean

		Public Property CmdAgitator As Boolean

		Public Property CmdSteamPct As Double

		Public Property CmdCoolPct As Double

		Public Property CmdAgitPct As Double

		Public Property PosFeedA As Double

		Public Property PosFeedB As Double

		Public Property PosDrain As Double

		Public Property PosSteam As Double

		Public Property PosCool As Double

		Public Property Rpm As Double

		Public Property Temperature As Double

		Public Property Pressure As Double

		Public Property PH As Double

		Public Property DissolvedO As Double

		Public Property AgitCurrent As Double

		Public Property Level As Double

		Public Property TargetTemp As Double

		Public Property Agitation As Double

		Public Property BatchAge As Integer

		Public Property LastServiceBatch As Integer

		Public ReadOnly Property SealWear As Double
			Get
				' The following expression was wrapped in a checked-expression
				Return ReactorModel.Clamp(CDbl((Me.BatchAge - Me.LastServiceBatch)) / 240.0, 0.0, 1.0)
			End Get
		End Property

		Public ReadOnly Property FoulingWear As Double
			Get
				' The following expression was wrapped in a checked-expression
				Return ReactorModel.Clamp(CDbl((Me.BatchAge - Me.LastServiceBatch)) / 280.0, 0.0, 1.0)
			End Get
		End Property

		Public ReadOnly Property SealHealthPct As Double
			Get
				Return 100.0 * (1.0 - Me.SealWear)
			End Get
		End Property

		Public ReadOnly Property FoulingHealthPct As Double
			Get
				Return 100.0 * (1.0 - Me.FoulingWear)
			End Get
		End Property

		Public Property CurrentPhase As ReactorModel.BatchPhase

		Public Property IsRunning As Boolean

		Public Property ActiveAnomaly As ReactorModel.AnomalyMode

		Public ReadOnly Property ReactionRate As Double
			Get
				Return Me._lastRate
			End Get
		End Property

		Public ReadOnly Property BatchProgressPct As Double
			Get
				Dim tot As Double = Me._nA + Me._nB + Me._nP
				Dim flag As Boolean = tot < 0.001
				Dim BatchProgressPct As Double
				If flag Then
					BatchProgressPct = 0.0
				Else
					BatchProgressPct = ReactorModel.Clamp(Me._nP / tot * 100.0, 0.0, 100.0)
				End If
				Return BatchProgressPct
			End Get
		End Property

		Public ReadOnly Property PhaseName As String
			Get
				Dim PhaseName As String
				Select Case Me.CurrentPhase
					Case ReactorModel.BatchPhase.ChargingA
						PhaseName = "CHARGING-A"
					Case ReactorModel.BatchPhase.ChargingB
						PhaseName = "CHARGING-B"
					Case ReactorModel.BatchPhase.Heating
						PhaseName = "HEATING"
					Case ReactorModel.BatchPhase.Reaction
						PhaseName = "REACTION"
					Case ReactorModel.BatchPhase.Cooling
						PhaseName = "COOLING"
					Case ReactorModel.BatchPhase.Discharge
						PhaseName = "DISCHARGE"
					Case ReactorModel.BatchPhase.Complete
						PhaseName = "COMPLETE"
					Case Else
						PhaseName = "IDLE"
				End Select
				Return PhaseName
			End Get
		End Property

		Public ReadOnly Property Ls_FeedA_Open As Boolean
			Get
				Return Me.PosFeedA >= 0.98
			End Get
		End Property

		Public ReadOnly Property Ls_FeedA_Closed As Boolean
			Get
				Return Me.PosFeedA <= 0.02
			End Get
		End Property

		Public ReadOnly Property Ls_FeedB_Open As Boolean
			Get
				Return Me.PosFeedB >= 0.98
			End Get
		End Property

		Public ReadOnly Property Ls_FeedB_Closed As Boolean
			Get
				Return Me.PosFeedB <= 0.02
			End Get
		End Property

		Public ReadOnly Property Ls_Drain_Open As Boolean
			Get
				Return Me.PosDrain >= 0.98
			End Get
		End Property

		Public ReadOnly Property Ls_Drain_Closed As Boolean
			Get
				Return Me.PosDrain <= 0.02
			End Get
		End Property

		Public ReadOnly Property Xr_Agit As Boolean
			Get
				Return Me.CmdAgitator AndAlso Me.Rpm > 90.0
			End Get
		End Property

		Public ReadOnly Property Lsh_Level As Boolean
			Get
				Return Me.Level >= 95.0
			End Get
		End Property

		Public ReadOnly Property Psh_Pressure As Boolean
			Get
				Return Me.Pressure >= 4.5
			End Get
		End Property

		Public ReadOnly Property Tsh_Temp As Boolean
			Get
				Return Me.Temperature >= 95.0
			End Get
		End Property

		Public ReadOnly Property IsFeedAOpen As Boolean
			Get
				Return Me.PosFeedA > 0.1
			End Get
		End Property

		Public ReadOnly Property IsFeedBOpen As Boolean
			Get
				Return Me.PosFeedB > 0.1
			End Get
		End Property

		Public ReadOnly Property IsDrainOpen As Boolean
			Get
				Return Me.PosDrain > 0.1
			End Get
		End Property

		Public ReadOnly Property IsSteamActive As Boolean
			Get
				Return Me.PosSteam > 5.0
			End Get
		End Property

		Public ReadOnly Property IsCoolActive As Boolean
			Get
				Return Me.PosCool > 5.0
			End Get
		End Property

		Public ReadOnly Property IsAgitatorRunning As Boolean
			Get
				Return Me.Rpm > 45.0
			End Get
		End Property

		Public ReadOnly Property TrendFilled As Boolean
			Get
				Return Me._trendFilled
			End Get
		End Property

		Public Sub Advance()
			Dim flag As Boolean = Not Me.IsRunning
			If Not flag Then
				Me.StepPhysics(0.1)
			End If
		End Sub

		Public Sub StepPhysics(dt As Double)
			Me.PosFeedA = ReactorModel.MoveToward(Me.PosFeedA, If(Me.CmdFeedA, 1.0, 0.0), 0.7 * dt)
			Me.PosFeedB = ReactorModel.MoveToward(Me.PosFeedB, If(Me.CmdFeedB, 1.0, 0.0), 0.7 * dt)
			Me.PosDrain = ReactorModel.MoveToward(Me.PosDrain, If(Me.CmdDrain, 1.0, 0.0), 0.7 * dt)
			Me.PosSteam = ReactorModel.MoveToward(Me.PosSteam, ReactorModel.Clamp(Me.CmdSteamPct, 0.0, 100.0), 45.0 * dt)
			Me.PosCool = ReactorModel.MoveToward(Me.PosCool, ReactorModel.Clamp(Me.CmdCoolPct, 0.0, 100.0), 45.0 * dt)
			Dim rpmTarget As Double = If(Me.CmdAgitator, (ReactorModel.Clamp(Me.CmdAgitPct, 0.0, 100.0) / 100.0 * 300.0), 0.0)
			Dim flag As Boolean = Me.ActiveAnomaly = ReactorModel.AnomalyMode.AgitatorStuck AndAlso Me.CmdAgitator
			If flag Then
				rpmTarget *= 0.15
			End If
			Me.Rpm += (rpmTarget - Me.Rpm) * Math.Min(1.0, dt / 1.5)
			Dim flag2 As Boolean = Me.Rpm < 0.1
			If flag2 Then
				Me.Rpm = 0.0
			End If
			Dim levFrac As Double = ReactorModel.Clamp(Me.Level / 100.0, 0.0, 1.0)
			Dim qA As Double = ReactorModel.ValveFlow(Me.PosFeedA) * 9.0 / 100.0
			Dim qB As Double = ReactorModel.ValveFlow(Me.PosFeedB) * 7.0 / 100.0
			Dim qD As Double = ReactorModel.ValveFlow(Me.PosDrain) * 11.0 / 100.0 * Math.Sqrt(levFrac)
			Dim flag3 As Boolean = Me.Level >= 100.0
			If flag3 Then
				qA = 0.0
				qB = 0.0
			End If
			Dim flag4 As Boolean = Me.Level <= 0.0
			If flag4 Then
				qD = 0.0
			End If
			Dim V As Double = Math.Max(0.001, levFrac)
			Dim cA As Double = Me._nA / V
			Dim cB As Double = Me._nB / V
			Dim kT As Double = 10000000.0 * Math.Exp(-6000.0 / (Me._T + 273.15))
			Dim rate As Double = kT * Math.Max(0.0, cA) * Math.Max(0.0, cB)
			Me._lastRate = rate
			Dim reacted As Double = rate * V * dt
			reacted = Math.Min(reacted, Math.Min(Me._nA, Me._nB))
			Dim flag5 As Boolean = reacted < 0.0
			If flag5 Then
				reacted = 0.0
			End If
			Dim ptr As __ByRef(Of Double) = Me._nA
			Me._nA = ptr - reacted
			ptr = Me._nB
			Me._nB = ptr - reacted
			ptr = Me._nP
			Me._nP = ptr + reacted
			ptr = Me._nA
			Me._nA = ptr + qA * 1.0 * dt
			ptr = Me._nB
			Me._nB = ptr + qB * 1.0 * dt
			ptr = Me._nA
			Me._nA = ptr - cA * qD * dt
			ptr = Me._nB
			Me._nB = ptr - cB * qD * dt
			ptr = Me._nP
			Me._nP = ptr - Me._nP / V * qD * dt
			Me._nA = Math.Max(0.0, Me._nA)
			Me._nB = Math.Max(0.0, Me._nB)
			Me._nP = Math.Max(0.0, Me._nP)
			Me.Level = ReactorModel.Clamp(Me.Level + (qA + qB - qD) * 100.0 * dt, 0.0, 100.0)
			Dim flag6 As Boolean = Me.Level <= 0.001
			If flag6 Then
				Me._nA = 0.0
				Me._nB = 0.0
				Me._nP = 0.0
			End If
			Dim Vn As Double = Math.Max(0.001, Me.Level / 100.0)
			cA = Me._nA / Vn
			cB = Me._nB / Vn
			Dim cP As Double = Me._nP / Vn
			Dim foul As Double = Me.FoulingWear
			Dim Cth As Double = 25.0 + 80.0 * (Me.Level / 100.0)
			Dim uaSteam As Double = 1.25 * (1.0 - 0.4 * foul)
			Dim uaCool As Double = 1.45 * (1.0 - 0.4 * foul)
			Dim flag7 As Boolean = Me.ActiveAnomaly = ReactorModel.AnomalyMode.Runaway
			If flag7 Then
				uaCool *= 0.35
			End If
			Dim qSteam As Double = Me.PosSteam / 100.0 * uaSteam * (150.0 - Me._T)
			Dim qCoolTerm As Double = Me.PosCool / 100.0 * uaCool * (Me._T - 12.0)
			Dim actuatorQ As Double = qSteam - qCoolTerm
			Me._qBuf(Me._qHead) = actuatorQ
			Dim delayedActuatorQ As Double
			Dim readIdx As Integer = ((Me._qHead - Me._deadTicks) Mod 256 + 256) Mod 256
			delayedActuatorQ = Me._qBuf(readIdx)
			Me._qHead = (Me._qHead + 1) Mod 256
			Dim qRxn As Double = rate * V * 380.0
			Dim qLoss As Double = 0.05 * (Me._T - 25.0)
			Dim qNet As Double = delayedActuatorQ + qRxn - qLoss
			Me._T = ReactorModel.Clamp(Me._T + qNet / Cth * dt, 15.0, 135.0)
			Dim dTp As Double = Math.Max(0.0, Me._T - 25.0)
			Dim pTarget As Double = 1.0 + 0.02 * dTp + 0.0008 * dTp * dTp + 0.15 * cP
			ptr = Me._P
			Me._P = ptr + (pTarget - Me._P) * Math.Min(1.0, dt / 0.6)
			Dim flag8 As Boolean = Me._P > 5.5
			If flag8 Then
				Me._P = 5.5
			End If
			Me._P = ReactorModel.Clamp(Me._P, 0.6, 6.0)
			Dim flag9 As Boolean = Me.Level < 1.0
			Dim phTarget As Double
			If flag9 Then
				phTarget = 7.0
			Else
				Dim netAcid As Double = cA - cB
				Dim flag10 As Boolean = Me.ActiveAnomaly = ReactorModel.AnomalyMode.Contamination
				If flag10 Then
					netAcid += 0.6
				End If
				phTarget = ReactorModel.Clamp(7.0 - 8.0 * netAcid, 3.0, 11.0)
			End If
			ptr = Me._phv
			Me._phv = ptr + (phTarget - Me._phv) * Math.Min(1.0, dt / 3.0)
			Me._phv = ReactorModel.Clamp(Me._phv, 3.0, 11.0)
			Dim doSat As Double = ReactorModel.Clamp(100.0 - 0.6 * (Me._T - 25.0), 0.0, 100.0)
			Dim rpmNorm As Double = Me.Rpm / 300.0
			Dim kLa As Double = 0.45 * (0.3 + 0.7 * rpmNorm)
			Dim consume As Double = 28.0 * rate * V
			ptr = Me._DO
			Me._DO = ptr + (kLa * (doSat - Me._DO) - consume) * dt
			Dim flag11 As Boolean = Me.ActiveAnomaly = ReactorModel.AnomalyMode.AgitatorStuck
			If flag11 Then
				ptr = Me._DO
				Me._DO = ptr - 4.0 * dt
			End If
			Me._DO = ReactorModel.Clamp(Me._DO, 0.0, 100.0)
			Dim seal As Double = Me.SealWear
			Dim load As Double = Me.Level / 100.0 * 0.6 + 0.4
			Dim visc As Double = 1.0 + 0.3 * cP
			Dim flag12 As Boolean = Me.Rpm > 1.0
			Dim iTarget As Double
			If flag12 Then
				iTarget = (Me.Rpm * 0.045 + seal * 7.0 + 5.0) * load * visc
			Else
				iTarget = 0.0
			End If
			Dim flag13 As Boolean = Me.ActiveAnomaly = ReactorModel.AnomalyMode.AgitatorStuck AndAlso Me.CmdAgitator
			If flag13 Then
				iTarget += 8.0
			End If
			ptr = Me._I
			Me._I = ptr + (iTarget - Me._I) * Math.Min(1.0, dt / 0.5)
			Me._I = ReactorModel.Clamp(Me._I, 0.0, 30.0)
			Dim a As Double = Math.Min(1.0, dt / 0.8)
			Me.Temperature = ReactorModel.Clamp(ReactorModel.Lerp(Me.Temperature, Me._T, a) + Me.Gauss(0.25), 18.0, 130.0)
			Me.Pressure = ReactorModel.Clamp(ReactorModel.Lerp(Me.Pressure, Me._P, a) + Me.Gauss(0.02), 0.6, 6.0)
			Me.PH = ReactorModel.Clamp(ReactorModel.Lerp(Me.PH, Me._phv, a) + Me.Gauss(0.02), 3.0, 11.0)
			Me.DissolvedO = ReactorModel.Clamp(ReactorModel.Lerp(Me.DissolvedO, Me._DO, a) + Me.Gauss(0.4), 0.0, 100.0)
			Me.AgitCurrent = ReactorModel.Clamp(ReactorModel.Lerp(Me.AgitCurrent, Me._I, a) + Me.Gauss(0.15), 0.0, 30.0)
			Me.Level = ReactorModel.Clamp(Me.Level + Me.Gauss(0.05), 0.0, 100.0)
			Me.UpdateDisplayPhase(rate)
			Me.TrendT(Me.TrendHead) = CSng(Me.Temperature)
			Me.TrendPH(Me.TrendHead) = CSng(Me.PH)
			Me.TrendL(Me.TrendHead) = CSng(Me.Level)
			Me.TrendDO(Me.TrendHead) = CSng(Me.DissolvedO)
			' Tanda kurung ini WAJIB, dan dihilangkan oleh dekompiler. Di VB operator
			' Mod berpresedensi lebih tinggi daripada +, jadi tanpa kurung baris ini
			' bermakna TrendHead + (1 Mod 300) = TrendHead + 1: indeks tidak pernah
			' membungkus dan array 300 elemen ini akan terlampaui. IL aslinya
			' (add.ovf lalu rem) membuktikan kurungnya memang ada di kode asli.
			Me.TrendHead = (Me.TrendHead + 1) Mod 300
			Dim flag14 As Boolean = Me.TrendHead = 0
			If flag14 Then
				Me._trendFilled = True
			End If
		End Sub

		Private Sub UpdateDisplayPhase(rate As Double)
			Dim reacting As Boolean = rate > 0.002
			Dim flag As Boolean = Me.IsDrainOpen AndAlso Me.Level > 0.5
			If flag Then
				Me.CurrentPhase = ReactorModel.BatchPhase.Discharge
			Else
				Dim isFeedAOpen As Boolean = Me.IsFeedAOpen
				If isFeedAOpen Then
					Me.CurrentPhase = ReactorModel.BatchPhase.ChargingA
				Else
					Dim isFeedBOpen As Boolean = Me.IsFeedBOpen
					If isFeedBOpen Then
						Me.CurrentPhase = ReactorModel.BatchPhase.ChargingB
					Else
						Dim flag2 As Boolean = reacting
						If flag2 Then
							Me.CurrentPhase = ReactorModel.BatchPhase.Reaction
						Else
							Dim isCoolActive As Boolean = Me.IsCoolActive
							If isCoolActive Then
								Me.CurrentPhase = ReactorModel.BatchPhase.Cooling
							Else
								Dim isSteamActive As Boolean = Me.IsSteamActive
								If isSteamActive Then
									Me.CurrentPhase = ReactorModel.BatchPhase.Heating
								Else
									Dim flag3 As Boolean = Me.Level < 1.0
									If flag3 Then
										Me.CurrentPhase = ReactorModel.BatchPhase.Idle
									Else
										Me.CurrentPhase = ReactorModel.BatchPhase.Reaction
									End If
								End If
							End If
						End If
					End If
				End If
			End If
		End Sub

		Public Sub StartBatch()
			Me.IsRunning = True
		End Sub

		Public Sub StopBatch()
			Me.IsRunning = False
		End Sub

		Public Sub ResetProcess()
			Me.IsRunning = False
			Me.CmdFeedA = False
			Me.CmdFeedB = False
			Me.CmdDrain = False
			Me.CmdAgitator = False
			Me.CmdSteamPct = 0.0
			Me.CmdCoolPct = 0.0
			Me.CmdAgitPct = 0.0
			Me.PosFeedA = 0.0
			Me.PosFeedB = 0.0
			Me.PosDrain = 0.0
			Me.PosSteam = 0.0
			Me.PosCool = 0.0
			Me.Rpm = 0.0
			Me._T = 25.0
			Me._P = 1.0
			Me._phv = 7.0
			Me._DO = 90.0
			Me._I = 0.0
			Me._nA = 0.0
			Me._nB = 0.0
			Me._nP = 0.0
			Me.Temperature = 25.0
			Me.Pressure = 1.0
			Me.PH = 7.0
			Me.DissolvedO = 90.0
			Me.AgitCurrent = 0.0
			Me.Level = 0.0
			Array.Clear(Me._qBuf, 0, 256)
			Me._qHead = 0
			Me.CurrentPhase = ReactorModel.BatchPhase.Idle
			Me.TrendHead = 0
			Me._trendFilled = False
			Array.Clear(Me.TrendT, 0, 300)
			Array.Clear(Me.TrendPH, 0, 300)
			Array.Clear(Me.TrendL, 0, 300)
			Array.Clear(Me.TrendDO, 0, 300)
		End Sub

		Public Sub ServiceMachine()
			Me.LastServiceBatch = Me.BatchAge
		End Sub

		Public ReadOnly Property IsBubblesActive As Boolean
			Get
				Dim flag As Boolean = Me.Level < 5.0
				Return Not flag AndAlso (Me._lastRate > 0.002 OrElse Me.PosSteam > 30.0)
			End Get
		End Property

		Public ReadOnly Property AgitDegPerFrame As Single
			Get
				Return CSng((Me.Rpm / 300.0 * 16.0))
			End Get
		End Property

		Private Shared Function ValveFlow(pos As Double) As Double
			Dim x As Double = ReactorModel.Clamp(pos, 0.0, 1.0)
			Dim flag As Boolean = x <= 0.0
			Dim ValveFlow As Double
			If flag Then
				ValveFlow = 0.0
			Else
				ValveFlow = (Math.Pow(30.0, x - 1.0) - 0.033333333333333333) / 0.96666666666666667
			End If
			Return ValveFlow
		End Function

		Private Shared Function MoveToward(cur As Double, target As Double, maxStep As Double) As Double
			Dim flag As Boolean = cur < target
			Dim MoveToward As Double
			If flag Then
				MoveToward = Math.Min(target, cur + maxStep)
			Else
				Dim flag2 As Boolean = cur > target
				If flag2 Then
					MoveToward = Math.Max(target, cur - maxStep)
				Else
					MoveToward = cur
				End If
			End If
			Return MoveToward
		End Function

		Private Shared Function Lerp(a As Double, b As Double, t As Double) As Double
			Return a + (b - a) * t
		End Function

		Private Function Gauss(sigma As Double) As Double
			Dim u As Double = Math.Max(1E-10, Me._rng.NextDouble())
			Return sigma * Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(6.2831853071795862 * Me._rng.NextDouble())
		End Function

		Private Shared Function Clamp(v As Double, lo As Double, hi As Double) As Double
			Return Math.Max(lo, Math.Min(hi, v))
		End Function

		Private Const SIM_DT As Double = 0.1

		Private Const K_FILL_A As Double = 9.0

		Private Const K_FILL_B As Double = 7.0

		Private Const K_DRAIN As Double = 11.0

		Private Const T_STEAM As Double = 150.0

		Private Const T_COOL As Double = 12.0

		Private Const T_AMB As Double = 25.0

		Private Const C_METAL As Double = 25.0

		Private Const C_LIQ As Double = 80.0

		Private Const UA_STEAM As Double = 1.25

		Private Const UA_COOL As Double = 1.45

		Private Const UA_AMB As Double = 0.05

		Private Const DEAD_TIME_S As Double = 2.5

		Private Const K0 As Double = 10000000.0

		Private Const EA_OVER_R As Double = 6000.0

		Private Const DELTA_H As Double = 380.0

		Private Const K_PH As Double = 8.0

		Private Const TAU_PH As Double = 3.0

		Private Const K_DOSAT As Double = 0.6

		Private Const K_DO_TRANSFER As Double = 0.45

		Private Const K_DO_CONSUME As Double = 28.0

		Private Const A_P As Double = 0.02

		Private Const B_P As Double = 0.0008

		Private Const P_RELIEF As Double = 5.5

		Private Const P_HIGH As Double = 4.5

		Private Const RPM_MAX As Double = 300.0

		Private Const TAU_RPM As Double = 1.5

		Private Const MAX_DEG As Double = 16.0

		Private Const STROKE_RATE As Double = 0.7

		Private Const SLEW_PCT_S As Double = 45.0

		Private Const TAU_SENSOR As Double = 0.8

		Private Const LSH_SETPOINT As Double = 95.0

		Private Const TSH_SETPOINT As Double = 95.0

		Public Shared TEMP_MAX As Double = 150.0

		Public Shared PRESS_MAX As Double = 6.0

		Public Shared LEVEL_MAX As Double = 100.0

		Public Shared PH_MAX As Double = 14.0

		Public Shared DO_MAX As Double = 100.0

		Public Shared AGIT_MAX As Double = 30.0

		Private _T As Double

		Private _P As Double

		Private _phv As Double

		Private _DO As Double

		Private _I As Double

		Private _nA As Double

		Private _nB As Double

		Private _nP As Double

		Private Const QBUF_LEN As Integer = 256

		Private _qBuf As Double()

		Private _qHead As Integer

		Private _deadTicks As Integer

		Private _lastRate As Double

		Public Const TREND_LEN As Integer = 300

		Public TrendT As Single()

		Public TrendPH As Single()

		Public TrendL As Single()

		Public TrendDO As Single()

		Public TrendHead As Integer

		Private _trendFilled As Boolean

		Private _rng As Random

		Public Enum BatchPhase
			Idle
			ChargingA
			ChargingB
			Heating
			Reaction
			Cooling
			Discharge
			Complete
		End Enum

		Public Enum AnomalyMode
			None
			Runaway
			Contamination
			AgitatorStuck
		End Enum
	End Class
End Namespace
