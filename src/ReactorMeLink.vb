Imports System
Imports System.Collections.Generic
Imports System.Threading
Imports Microsoft.VisualBasic.CompilerServices

Namespace ReactorSimulator
	Public Class ReactorMeLink
		Implements IDisposable

		Public Property PollIntervalMs As Integer

		Public ReadOnly Property Map As ReactorRegisterMap
			Get
				Return Me._map
			End Get
		End Property

		Public Event LogMessage As ReactorMeLink.LogMessageEventHandler

		Public Event ConnectionChanged As ReactorMeLink.ConnectionChangedEventHandler

		Public Event Stopped As ReactorMeLink.StoppedEventHandler

		Public Event CycleDone As ReactorMeLink.CycleDoneEventHandler

		Public ReadOnly Property IsConnected As Boolean
			Get
				Return Me._connected
			End Get
		End Property

		Public ReadOnly Property IsRunning As Boolean
			Get
				Return Me._running
			End Get
		End Property

		Public Sub New(model As ReactorModel)
			Me._map = New ReactorRegisterMap()
			Me._running = False
			Me._connected = False
			Me.PollIntervalMs = 200
			Me.LastAiRaw = New Dictionary(Of String, Integer)()
			Me.LastAoRaw = New Dictionary(Of String, Integer)()
			Me.CycleCount = 0L
			Me.ErrorCount = 0L
			Me._tagIndex = New Dictionary(Of String, Integer)()
			Me._prevAiRaw = New Dictionary(Of String, Integer)()
			Me._prevDiVal = New Dictionary(Of String, Boolean)()
			Me._model = model
			Me.BuildVarList()
		End Sub

		Private Sub BuildVarList()
			Dim names As List(Of String) = New List(Of String)()
			Dim bools As List(Of Boolean) = New List(Of Boolean)()
			Try
				For Each p As IoPoint In Me._map.Points
					Me._tagIndex(p.Tag) = names.Count
					names.Add(p.Tag)
					bools.Add(p.Store = MbStore.Coil)
				Next
			Finally
				Dim enumerator As List(Of IoPoint).Enumerator
				CType(enumerator, IDisposable).Dispose()
			End Try
			Me._varNames = names.ToArray()
			Me._varIsBool = bools.ToArray()
		End Sub

		Public Sub Start(host As String, port As Integer)
			Dim running As Boolean = Me._running
			If Not running Then
				Me._running = True
				Me._thread = New Thread(Sub()
					Me.Loop_(host, port)
				End Sub) With { .IsBackground = True, .Name = "Reactor-ME-Link" }
				Me._thread.Start()
			End If
		End Sub

		Public Sub [Stop]()
			Me._running = False
			Try
				Dim engine As MeSimGatewayEngine = Me._engine
				If engine IsNot Nothing Then
					engine.Disconnect()
				End If
			Catch ex As Exception
			End Try
			Dim flag As Boolean = Me._thread IsNot Nothing AndAlso Me._thread.IsAlive AndAlso Me._thread.ManagedThreadId <> Thread.CurrentThread.ManagedThreadId
			If flag Then
				Me._thread.Join(1000)
			End If
			Me._thread = Nothing
			Try
				Dim engine2 As MeSimGatewayEngine = Me._engine
				If engine2 IsNot Nothing Then
					engine2.Dispose()
				End If
			Catch ex2 As Exception
			End Try
			Me._engine = Nothing
			Me.SetConnected(False)
		End Sub

		Private Sub Loop_(host As String, port As Integer)
			Me.Log(String.Concat(New String() { "Menghubungkan ke PLC SIM ME (CODESYS Gateway) ", host, ":", Conversions.ToString(port), " ..." }))
			Me._engine = New MeSimGatewayEngine() With { .Host = host, .Port = port }
			AddHandler Me._engine.LogMessage, AddressOf Me.OnEngineLog
			Dim flag As Boolean = Not Me._engine.Connect(Me._varNames, Me._varIsBool)
			If flag Then
				Me.Log("GAGAL konek ke PLC SIM ME.")
				Me._running = False
				RemoveHandler Me._engine.LogMessage, AddressOf Me.OnEngineLog
				Try
					Dim engine As MeSimGatewayEngine = Me._engine
					If engine IsNot Nothing Then
						engine.Dispose()
					End If
				Catch ex2 As Exception
				End Try
				Me._engine = Nothing
				Me.SetConnected(False)
				Dim stoppedEvent As ReactorMeLink.StoppedEventHandler = Me.StoppedEvent
				If stoppedEvent IsNot Nothing Then
					stoppedEvent()
				End If
			Else
				Me.SetConnected(True)
				Me.Log("PLC SIM ME TERHUBUNG. " + Conversions.ToString(Me._varNames.Length) + " variabel disubscribe.")
				While Me._running
					Try
						Me.ExchangeOnce()
						Dim ptr As __ByRef(Of Long) = Me.CycleCount
						Me.CycleCount = ptr + 1L
						Dim cycleDoneEvent As ReactorMeLink.CycleDoneEventHandler = Me.CycleDoneEvent
						If cycleDoneEvent IsNot Nothing Then
							cycleDoneEvent()
						End If
					Catch ex As Exception
						Dim ptr As __ByRef(Of Long) = Me.ErrorCount
						Me.ErrorCount = ptr + 1L
						Me.Log("Cycle error: " + ex.Message)
						Me._running = False
						Me.SetConnected(False)
						Exit Try
					End Try
					Thread.Sleep(Math.Max(20, Me.PollIntervalMs))
				End While
				RemoveHandler Me._engine.LogMessage, AddressOf Me.OnEngineLog
				Try
					Dim engine2 As MeSimGatewayEngine = Me._engine
					If engine2 IsNot Nothing Then
						engine2.Dispose()
					End If
				Catch ex3 As Exception
				End Try
				Me._engine = Nothing
				Me.SetConnected(False)
				Me.Log("Link berhenti.")
				Dim stoppedEvent2 As ReactorMeLink.StoppedEventHandler = Me.StoppedEvent
				If stoppedEvent2 IsNot Nothing Then
					stoppedEvent2()
				End If
			End If
		End Sub

		Private Sub ExchangeOnce()
			Dim vals As Integer() = Me._engine.PollOnce()
			Dim flag As Boolean = vals Is Nothing
			If Not flag Then
				Dim steamRaw As Integer = vals(Me._tagIndex("TCV_02"))
				Dim coolRaw As Integer = vals(Me._tagIndex("TCV_03"))
				Dim agitRaw As Integer = vals(Me._tagIndex("AO_Agit"))
				Me._model.CmdSteamPct = ReactorRegisterMap.RawToPct(steamRaw)
				Me._model.CmdCoolPct = ReactorRegisterMap.RawToPct(coolRaw)
				Me._model.CmdAgitPct = ReactorRegisterMap.RawToPct(agitRaw)
				Me.LastAoRaw("TCV_02") = steamRaw
				Me.LastAoRaw("TCV_03") = coolRaw
				Me.LastAoRaw("AO_Agit") = agitRaw
				Me._model.CmdFeedA = vals(Me._tagIndex("FV_01")) <> 0
				Me._model.CmdFeedB = vals(Me._tagIndex("FV_05")) <> 0
				Me._model.CmdDrain = vals(Me._tagIndex("DV_04")) <> 0
				Me._model.CmdAgitator = vals(Me._tagIndex("M_Agit")) <> 0
				Me.WriteAiIfChanged("TT_101", Me._model.Temperature)
				Me.WriteAiIfChanged("PT_102", Me._model.Pressure)
				Me.WriteAiIfChanged("LT_103", Me._model.Level)
				Me.WriteAiIfChanged("AT_pH", Me._model.PH)
				Me.WriteAiIfChanged("AT_DO", Me._model.DissolvedO)
				Me.WriteAiIfChanged("IT_Agit", Me._model.AgitCurrent)
				Me.WriteDiIfChanged("ZSO_FV01", Me._model.Ls_FeedA_Open)
				Me.WriteDiIfChanged("ZSC_FV01", Me._model.Ls_FeedA_Closed)
				Me.WriteDiIfChanged("ZSO_FV05", Me._model.Ls_FeedB_Open)
				Me.WriteDiIfChanged("ZSC_FV05", Me._model.Ls_FeedB_Closed)
				Me.WriteDiIfChanged("ZSO_DV04", Me._model.Ls_Drain_Open)
				Me.WriteDiIfChanged("ZSC_DV04", Me._model.Ls_Drain_Closed)
				Me.WriteDiIfChanged("XR_Agit", Me._model.Xr_Agit)
				Me.WriteDiIfChanged("LSH_101", Me._model.Lsh_Level)
				Me.WriteDiIfChanged("PSH_102", Me._model.Psh_Pressure)
				Me.WriteDiIfChanged("TSH_101", Me._model.Tsh_Temp)
			End If
		End Sub

		Private Sub WriteAiIfChanged(tag As String, engValue As Double)
			Dim p As IoPoint = Me._map.Find(tag)
			Dim raw As Integer = If((p Is Nothing), 0, ReactorRegisterMap.EngToRaw(engValue, p.EngMin, p.EngMax))
			Me.LastAiRaw(tag) = raw
			Dim prev As Integer
			Dim flag As Boolean = Me._prevAiRaw.TryGetValue(tag, prev) AndAlso prev = raw
			If Not flag Then
				Me._engine.WriteVar(Me._tagIndex(tag), raw)
				Me._prevAiRaw(tag) = raw
			End If
		End Sub

		Private Sub WriteDiIfChanged(tag As String, value As Boolean)
			Dim prev As Boolean
			Dim flag As Boolean = Me._prevDiVal.TryGetValue(tag, prev) AndAlso prev = value
			If Not flag Then
				Me._engine.WriteVar(Me._tagIndex(tag), If(value, 1, 0))
				Me._prevDiVal(tag) = value
			End If
		End Sub

		Private Sub SetConnected(v As Boolean)
			Dim flag As Boolean = Me._connected <> v
			If flag Then
				Me._connected = v
				Dim connectionChangedEvent As ReactorMeLink.ConnectionChangedEventHandler = Me.ConnectionChangedEvent
				If connectionChangedEvent IsNot Nothing Then
					connectionChangedEvent(v)
				End If
			End If
		End Sub

		Private Sub OnEngineLog(msg As String)
			Me.Log(msg)
		End Sub

		Private Sub Log(msg As String)
			Dim logMessageEvent As ReactorMeLink.LogMessageEventHandler = Me.LogMessageEvent
			If logMessageEvent IsNot Nothing Then
				logMessageEvent(msg)
			End If
		End Sub

		Public Sub Dispose() Implements System.IDisposable.Dispose
			Me.[Stop]()
		End Sub

		Private _model As ReactorModel

		Private _map As ReactorRegisterMap

		Private _engine As MeSimGatewayEngine

		Private _thread As Thread

		Private _running As Boolean

		Private _connected As Boolean

		Public LastAiRaw As Dictionary(Of String, Integer)

		Public LastAoRaw As Dictionary(Of String, Integer)

		Public CycleCount As Long

		Public ErrorCount As Long

		Private _varNames As String()

		Private _varIsBool As Boolean()

		Private _tagIndex As Dictionary(Of String, Integer)

		Private _prevAiRaw As Dictionary(Of String, Integer)

		Private _prevDiVal As Dictionary(Of String, Boolean)

		' (Invoke) Token: 0x06000199 RID: 409
		Public Delegate Sub LogMessageEventHandler(msg As String)

		' (Invoke) Token: 0x0600019D RID: 413
		Public Delegate Sub ConnectionChangedEventHandler(connected As Boolean)

		' (Invoke) Token: 0x060001A1 RID: 417
		Public Delegate Sub StoppedEventHandler()

		' (Invoke) Token: 0x060001A5 RID: 421
		Public Delegate Sub CycleDoneEventHandler()
	End Class
End Namespace
