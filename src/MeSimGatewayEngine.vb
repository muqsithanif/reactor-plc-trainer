Imports System
Imports System.Collections.Generic
Imports System.Net.Sockets
Imports System.Runtime.CompilerServices
Imports System.Text
Imports System.Threading
Imports Microsoft.VisualBasic.CompilerServices

Namespace ReactorSimulator
	Public Class MeSimGatewayEngine
		Implements IDisposable

		Public Sub New()
			Me.Host = "127.0.0.1"
			Me.Port = 1217
			Me.NodeName = "MachineExpert_Simulation"
			Me.PollIntervalMs = 250
			Me._connected = False
			Me._disposed = False
			Me._chanId = 9
			Me._sessionId = New Byte(3) {}
			Me._handle = New Byte(3) {}
			Me._cookie = New Byte(3) {}
			Me._appCookie = New Byte(3) {}
			Me._appPtr = New Byte(3) {}
			Me._seq = 4096UI
			Me._writeLock = RuntimeHelpers.GetObjectValue(New Object())
			Me._pollRunning = False
		End Sub

		Public Event LogMessage As MeSimGatewayEngine.LogMessageEventHandler

		Public Event StateChanged As MeSimGatewayEngine.StateChangedEventHandler

		Public Event ValuesUpdated As MeSimGatewayEngine.ValuesUpdatedEventHandler

		Public Property Host As String

		Public Property Port As Integer

		Public Property NodeName As String

		Public Property PollIntervalMs As Integer

		Public ReadOnly Property IsConnected As Boolean
			Get
				Return Me._connected
			End Get
		End Property

		Public ReadOnly Property LastValues As Integer()
			Get
				Return Me._lastValues
			End Get
		End Property

		Public Function Connect(varNames As String(), varIsBool As Boolean()) As Boolean
			Dim Connect As Boolean
			Try
				Me._varNames = varNames
				Me._varIsBool = varIsBool
				Me._varCount = varNames.Length
				Me._lastValues = New Integer(Me._varCount - 1 + 1 - 1) {}
				Me.Log("Connecting " + Me.Host + ":" + Conversions.ToString(Me.Port))
				Me._client = New TcpClient()
				Me._client.Connect(Me.Host, Me.Port)
				Me._client.NoDelay = True
				Me._stream = Me._client.GetStream()
				Me.Log("TCP connected")
				Me.DoCapability()
				Me.DoChannelOpen()
				Me.DoNodeSelect()
				Me.DoChannelCreate()
				Me.DoGetInfo()
				Me.DoLogin()
				Me.DoGetAppInfo()
				Me.DoSubscribe()
				Me._connected = True
				Me.Log(String.Concat(New String() { "Ready. Session=", MeSimGatewayEngine.Hex4(Me._sessionId), "  Handle=", MeSimGatewayEngine.Hex4(Me._handle), "  Cookie=", MeSimGatewayEngine.Hex4(Me._cookie) }))
				Dim stateChangedEvent As MeSimGatewayEngine.StateChangedEventHandler = Me.StateChangedEvent
				If stateChangedEvent IsNot Nothing Then
					stateChangedEvent(True)
				End If
				Connect = True
			Catch ex As Exception
				Me.Log("Connect error: " + ex.Message)
				Me.Cleanup()
				Connect = False
			End Try
			Return Connect
		End Function

		Public Sub StartPolling()
			Dim flag As Boolean = Not Me._connected
			If Not flag Then
				Me._pollRunning = True
				Me._pollThread = AddressOf Me.PollLoop
				Me._pollThread.Start()
				Me.Log("Poll started, interval=" + Conversions.ToString(Me.PollIntervalMs) + "ms")
			End If
		End Sub

		Public Sub StopPolling()
			Me._pollRunning = False
			Try
				Dim flag As Boolean = Me._pollThread IsNot Nothing
				If flag Then
					Me._pollThread.Join(1000)
					Me._pollThread = Nothing
				End If
			Catch ex As Exception
			End Try
		End Sub

		Public Function PollOnce() As Integer()
			Dim writeLock As Object = Me._writeLock
			ObjectFlowControl.CheckForSyncLockOnValueType(writeLock)
			Dim data As Byte()
			SyncLock writeLock
				data = Me.DoRead()
			End SyncLock
			Return Me.ParseValues(data)
		End Function

		Public Sub WriteVar(varIndex As Integer, value As Integer)
			Dim flag As Boolean = Not Me._connected
			If Not flag Then
				Dim flag2 As Boolean = varIndex < 0 OrElse varIndex >= Me._varNames.Length
				If Not flag2 Then
					Dim writeLock As Object = Me._writeLock
					ObjectFlowControl.CheckForSyncLockOnValueType(writeLock)
					SyncLock writeLock
						Try
							Dim isBool As Boolean = varIndex < Me._varIsBool.Length AndAlso Me._varIsBool(varIndex)
							Dim fullName As String = MeSimGatewayEngine.FullVarName(Me._varNames(varIndex))
							Dim nameP As Byte() = MeSimGatewayEngine.PadTo4(Encoding.ASCII.GetBytes(fullName + vbNullChar))
							Dim p As Byte() = New Byte(12 + nameP.Length + 11 + 1 - 1) {}
							p(0) = 19
							p(1) = 132
							p(2) = 128
							p(8) = 33
							p(9) = 152
							p(10) = 128
							Array.Copy(nameP, 0, p, 12, nameP.Length)
							Dim t As Integer = 12 + nameP.Length
							p(t) = 30
							p(t + 1) = 136
							p(t + 2) = 128
							p(t + 4) = If(isBool, 1, 2)
							p(t + 8) = CByte((value And 255))
							p(t + 9) = CByte(((value >> 8) And 255))
							p(t + 10) = CByte(((value >> 16) And 255))
							p(t + 11) = CByte(((value >> 24) And 255))
							Dim inner As Byte() = Me.BuildInner(9, 4, Me._sessionId, p)
							Dim seq As UInteger = Me.SendEnvelope(3, 0, 3, 0, inner)
							Dim respBytes As Byte() = Me.ReadMatchingResponse(seq)
							Dim innerResult As Integer = If((respBytes IsNot Nothing AndAlso respBytes.Length >= 20), BitConverter.ToInt32(respBytes, 16), (-1))
							Dim flag4 As Boolean = innerResult = 0
							If flag4 Then
								Me.Log("Write OK: " + Me._varNames(varIndex) + "=" + Conversions.ToString(value))
							Else
								Me.Log(String.Concat(New String() { "Write FAILED: ", Me._varNames(varIndex), "=", Conversions.ToString(value), "  result=0x", innerResult.ToString("X8") }))
							End If
						Catch ex As Exception
							Me.Log("WriteVar error: " + ex.Message)
						End Try
					End SyncLock
				End If
			End If
		End Sub

		Public Sub Disconnect()
			Me.StopPolling()
			Me.Cleanup()
		End Sub

		Private Sub DoCapability()
			Dim array As Byte() = New Byte(3) {}
			array(0) = 2
			Dim payload As Byte() = array
			Me.SendEnvelope(1, 0, 1, 0, payload)
			Me.ReadAckData()
			Me.Log("Capability OK")
		End Sub

		Private Sub DoChannelOpen()
			Me.SendEnvelope(1, 0, 2, 0, Nothing)
			Me.ReadAckData()
			Me.Log("Channel open OK")
		End Sub

		Private Sub DoNodeSelect()
			Dim nameBytes As Byte() = Encoding.Unicode.GetBytes(Me.NodeName + vbNullChar)
			Dim payload As Byte() = New Byte(8 + nameBytes.Length - 1 + 1 - 1) {}
			Array.Copy(nameBytes, 0, payload, 8, nameBytes.Length)
			Me.SendEnvelope(1, 1, 2, 0, payload)
			Me.ReadAckData()
			Me.Log("Node select OK: " + Me.NodeName)
		End Sub

		Private Sub DoChannelCreate()
			Dim p As Byte() = New Byte(81) {}
			p(4) = 2
			p(8) = 64
			p(9) = 1
			p(36) = 208
			p(37) = 7
			Me.SendEnvelope(3, 0, 1, 0, p)
			Dim resp As Byte() = Me.ReadAckData()
			Dim flag As Boolean = resp IsNot Nothing AndAlso resp.Length >= 1
			If flag Then
				Me._chanId = resp(0)
			End If
			Me.Log("Channel create OK. ChanID=" + Conversions.ToString(Me._chanId))
		End Sub

		Private Sub DoGetInfo()
			Dim inner As Byte() = Me.BuildInner(1, 1, Me.ZERO4, Nothing)
			Me.SendEnvelope(3, 0, 3, 0, inner)
			Me.ReadAckData()
			Me.Log("GetInfo OK")
		End Sub

		Private Sub DoLogin()
			Dim lp As Byte() = New Byte() { 34, 132, 128, 0, 1, 0, 0, 0, 35, 132, 128, 0, 75, 127, 30, 8, 129, 1, 168, 0, 16, 2, 0, 0, 17, 160, 128, 0, 197, 101, 68, 82, 132, 54, 69, 102, 160, 35, 50, 55, 193, 117, 112, 104, 130, 84, 104, 117, 173, 63, 112, 104, 172, 68, 114, 42, 189, 85, 98, 82 }
			Dim inner As Byte() = Me.BuildInner(1, 2, Me.ZERO4, lp)
			Me.SendEnvelope(3, 0, 3, 0, inner)
			Dim resp As Byte() = Me.ReadAckData()
			Dim flag As Boolean = resp IsNot Nothing AndAlso resp.Length >= 4
			If flag Then
				' The following expression was wrapped in a checked-expression
				Array.Copy(resp, resp.Length - 4, Me._sessionId, 0, 4)
			End If
			Me.Log("Login OK. Session=" + MeSimGatewayEngine.Hex4(Me._sessionId))
		End Sub

		Private Sub DoGetAppInfo()
			Dim inner As Byte() = Me.BuildInner(9, 7, Me._sessionId, Nothing)
			Me.SendEnvelope(3, 0, 3, 0, inner)
			Dim resp As Byte() = Me.ReadAckData()
			Dim flag As Boolean = resp IsNot Nothing AndAlso resp.Length >= 68
			If flag Then
				Array.Copy(resp, 60, Me._appPtr, 0, 4)
				Array.Copy(resp, 64, Me._appCookie, 0, 4)
			Else
				Me._appPtr = New Byte() { 58, 132, 128, 0 }
				Me._appCookie = New Byte() { 171, 86, 52, 69 }
			End If
			Me.Log("GetAppInfo OK. AppPtr=" + MeSimGatewayEngine.Hex4(Me._appPtr) + "  AppCookie=" + MeSimGatewayEngine.Hex4(Me._appCookie))
		End Sub

		Private Sub DoSubscribe()
			Dim entryList As List(Of Byte()) = New List(Of Byte())()
			Dim num As Integer = Me._varNames.Length - 1
			For i As Integer = 0 To num
				Dim fullName As String = MeSimGatewayEngine.FullVarName(Me._varNames(i))
				Dim nameRaw As Byte() = Encoding.ASCII.GetBytes(fullName + vbNullChar)
				Dim nameP As Byte() = MeSimGatewayEngine.PadTo4(nameRaw)
				Dim e As Byte() = New Byte(4 + nameP.Length - 1 + 1 - 1) {}
				e(0) = 25
				e(1) = 26
				e(2) = If(Me._varIsBool(i), 23, 22)
				Array.Copy(nameP, 0, e, 4, nameP.Length)
				entryList.Add(e)
			Next
			Dim varBlockLen As Integer = 0
			Try
				For Each e2 As Byte() In entryList
					varBlockLen += e2.Length
				Next
			Finally
				Dim enumerator As List(Of Byte()).Enumerator
				CType(enumerator, IDisposable).Dispose()
			End Try
			Dim p As Byte() = New Byte(24 + varBlockLen - 1 + 1 - 1) {}
			p(0) = 19
			p(1) = 132
			p(2) = 128
			p(4) = 72
			p(6) = 1
			Array.Copy(Me._appPtr, 0, p, 8, 4)
			Array.Copy(Me._appCookie, 0, p, 12, 4)
			p(16) = 24
			p(17) = 132
			p(18) = 128
			p(20) = CByte((Me._varCount And 255))
			p(21) = CByte(((Me._varCount >> 8) And 255))
			p(22) = CByte(((Me._varCount >> 16) And 255))
			p(23) = CByte(((Me._varCount >> 24) And 255))
			Dim off As Integer = 24
			Try
				For Each e3 As Byte() In entryList
					Array.Copy(e3, 0, p, off, e3.Length)
					off += e3.Length
				Next
			Finally
				Dim enumerator2 As List(Of Byte()).Enumerator
				CType(enumerator2, IDisposable).Dispose()
			End Try
			Dim inner As Byte() = Me.BuildInner(9, 1, Me._sessionId, p)
			Me.SendEnvelope(3, 0, 3, 0, inner)
			Dim resp As Byte() = Me.ReadAckData()
			Dim flag As Boolean = resp IsNot Nothing AndAlso resp.Length >= 28
			If flag Then
				Array.Copy(resp, 20, Me._handle, 0, 4)
				Array.Copy(resp, 24, Me._cookie, 0, 4)
			Else
				Me._handle = New Byte() { 16, 132, 128, 0 }
				Me._cookie = New Byte() { 168, 9, 151, 80 }
			End If
			Me.Log("Subscribe OK. Handle=" + MeSimGatewayEngine.Hex4(Me._handle) + "  Cookie=" + MeSimGatewayEngine.Hex4(Me._cookie))
		End Sub

		Private Sub PollLoop()
			While Me._pollRunning AndAlso Me._connected
				Try
					Dim data As Byte() = Me.DoRead()
					Dim vals As Integer() = Me.ParseValues(data)
					Dim flag As Boolean = vals IsNot Nothing
					If flag Then
						Me._lastValues = vals
						Dim valuesUpdatedEvent As MeSimGatewayEngine.ValuesUpdatedEventHandler = Me.ValuesUpdatedEvent
						If valuesUpdatedEvent IsNot Nothing Then
							valuesUpdatedEvent(vals)
						End If
					End If
				Catch ex As Exception
					Dim pollRunning As Boolean = Me._pollRunning
					If pollRunning Then
						Me.Log("Poll error: " + ex.Message)
					End If
					Me._pollRunning = False
					Me._connected = False
					Dim stateChangedEvent As MeSimGatewayEngine.StateChangedEventHandler = Me.StateChangedEvent
					If stateChangedEvent IsNot Nothing Then
						stateChangedEvent(False)
					End If
				End Try
				Dim pollRunning2 As Boolean = Me._pollRunning
				If pollRunning2 Then
					Thread.Sleep(Me.PollIntervalMs)
				End If
			End While
		End Sub

		Private Function DoRead() As Byte()
			Dim p As Byte() = New Byte(7) {}
			Array.Copy(Me._handle, 0, p, 0, 4)
			Array.Copy(Me._cookie, 0, p, 4, 4)
			Dim inner As Byte() = Me.BuildInner(9, 3, Me._sessionId, p)
			Dim seq As UInteger = Me.SendEnvelope(3, 0, 3, 0, inner)
			Return Me.ReadMatchingResponse(seq)
		End Function

		Private Function ParseValues(resp As Byte()) As Integer()
			Dim flag As Boolean = resp Is Nothing OrElse resp.Length < 32
			Dim ParseValues As Integer()
			If flag Then
				ParseValues = Nothing
			Else
				Dim vals As Integer() = New Integer(Me._varCount - 1 + 1 - 1) {}
				Dim off As Integer = 32
				Dim num As Integer = Me._varCount - 1
				For i As Integer = 0 To num
					Dim flag2 As Boolean = off + 12 > resp.Length
					If flag2 Then
						Exit For
					End If
					vals(i) = BitConverter.ToInt32(resp, off + 8)
					off += 12
				Next
				ParseValues = vals
			End If
			Return ParseValues
		End Function

		Private Function SendEnvelope(t1 As Byte, t2 As Byte, t3 As Byte, t4 As Byte, payload As Byte()) As UInteger
			Dim pLen As Integer = If((payload Is Nothing), 0, payload.Length)
			Dim pkt As Byte() = New Byte(15 + pLen + 1 - 1) {}
			pkt(0) = 107
			pkt(1) = 106
			pkt(2) = 119
			pkt(3) = 182
			pkt(4) = t1
			pkt(5) = t2
			pkt(6) = t3
			pkt(7) = t4
			Dim s As UInteger = Me._seq
			Dim ptr As __ByRef(Of UInteger) = Me._seq
			Me._seq = ptr + 1UI
			pkt(8) = CByte((CULng(s) And 255UL))
			pkt(9) = CByte((CULng((s >> 8)) And 255UL))
			pkt(10) = CByte((CULng((s >> 16)) And 255UL))
			pkt(11) = CByte((CULng((s >> 24)) And 255UL))
			pkt(12) = CByte((pLen And 255))
			pkt(13) = CByte(((pLen >> 8) And 255))
			pkt(14) = CByte(((pLen >> 16) And 255))
			pkt(15) = CByte(((pLen >> 24) And 255))
			Dim flag As Boolean = pLen > 0
			If flag Then
				Array.Copy(payload, 0, pkt, 16, pLen)
			End If
			Me._stream.Write(pkt, 0, pkt.Length)
			Me._stream.Flush()
			Return s
		End Function

		Private Function ReadMatchingResponse(expectedSeq As UInteger) As Byte()
			Dim attempt As Integer = 1
			Dim data As Byte()
			Dim dataLen As Integer
			While True
				Dim hdr As Byte() = Me.ReadExact(16)
				Dim echoSeq As UInteger = BitConverter.ToUInt32(hdr, 4)
				dataLen = BitConverter.ToInt32(hdr, 12)
				Dim flag As Boolean = dataLen < 0 OrElse dataLen > 65536
				If flag Then
					Exit For
				End If
				data = Nothing
				Dim flag2 As Boolean = dataLen > 0
				If flag2 Then
					data = Me.ReadExact(dataLen)
				End If
				Dim flag3 As Boolean = echoSeq = expectedSeq
				If flag3 Then
					GoTo Block_4
				End If
				Me.Log(String.Concat(New String() { "Drained stale frame seq=0x", echoSeq.ToString("X8"), " (waiting for 0x", expectedSeq.ToString("X8"), ")" }))
				attempt += 1
				If attempt > 8 Then
					GoTo Block_5
				End If
			End While
			Me.Log("Read desync: implausible dataLen=" + Conversions.ToString(dataLen) + " — skipping cycle")
			Return Nothing
			Block_4:
			Return data
			Block_5:
			Return Nothing
		End Function

		Private Function BuildInner(svc1 As Byte, svc2 As Byte, session As Byte(), payload As Byte()) As Byte()
			Dim pLen As Integer = If((payload Is Nothing), 0, payload.Length)
			Dim total As Integer = 28 + pLen
			Dim buf As Byte() = New Byte(total - 1 + 1 - 1) {}
			buf(0) = Me._chanId
			Dim il As Integer = total - 8
			buf(4) = CByte((il And 255))
			buf(5) = CByte(((il >> 8) And 255))
			buf(6) = CByte(((il >> 16) And 255))
			buf(7) = CByte(((il >> 24) And 255))
			buf(8) = 85
			buf(9) = 205
			buf(10) = 16
			buf(12) = svc1
			buf(14) = svc2
			Dim flag As Boolean = session IsNot Nothing AndAlso session.Length = 4
			If flag Then
				Array.Copy(session, 0, buf, 16, 4)
			End If
			buf(20) = CByte((pLen And 255))
			buf(21) = CByte(((pLen >> 8) And 255))
			buf(22) = CByte(((pLen >> 16) And 255))
			buf(23) = CByte(((pLen >> 24) And 255))
			Dim flag2 As Boolean = pLen > 0
			If flag2 Then
				Array.Copy(payload, 0, buf, 28, pLen)
			End If
			Return buf
		End Function

		Private Function ReadAckData() As Byte()
			Dim hdr As Byte() = Me.ReadExact(16)
			Dim dataLen As Integer = BitConverter.ToInt32(hdr, 12)
			Dim flag As Boolean = dataLen <= 0
			Dim ReadAckData As Byte()
			If flag Then
				ReadAckData = Nothing
			Else
				ReadAckData = Me.ReadExact(dataLen)
			End If
			Return ReadAckData
		End Function

		Private Function ReadExact(count As Integer) As Byte()
			' The following expression was wrapped in a checked-statement
			Dim buf As Byte() = New Byte(count - 1 + 1 - 1) {}
			Dim i As Integer
			For got As Integer = 0 To count - 1
				i = Me._stream.Read(buf, got, count - got)
				Dim flag As Boolean = i = 0
				If flag Then
					Throw New Exception("Server closed connection")
				End If
			Next
			Return buf
		End Function

		Private Shared Function FullVarName(name As String) As String
			Dim flag As Boolean = name.StartsWith("Application.", StringComparison.OrdinalIgnoreCase)
			Dim FullVarName As String
			If flag Then
				FullVarName = name
			Else
				Dim flag2 As Boolean = name.Contains(".")
				If flag2 Then
					FullVarName = "Application." + name
				Else
					FullVarName = "Application.GVL." + name
				End If
			End If
			Return FullVarName
		End Function

		Private ReadOnly Property ZERO4 As Byte()
			Get
				Return New Byte(3) {}
			End Get
		End Property

		Private Sub Cleanup()
			Me._connected = False
			Try
				Dim flag As Boolean = Me._stream IsNot Nothing
				If flag Then
					Me._stream.Close()
				End If
			Catch ex As Exception
			End Try
			Try
				Dim flag2 As Boolean = Me._client IsNot Nothing
				If flag2 Then
					Me._client.Close()
				End If
			Catch ex2 As Exception
			End Try
			Me._stream = Nothing
			Me._client = Nothing
			Dim stateChangedEvent As MeSimGatewayEngine.StateChangedEventHandler = Me.StateChangedEvent
			If stateChangedEvent IsNot Nothing Then
				stateChangedEvent(False)
			End If
		End Sub

		Private Sub Log(msg As String)
			Dim logMessageEvent As MeSimGatewayEngine.LogMessageEventHandler = Me.LogMessageEvent
			If logMessageEvent IsNot Nothing Then
				logMessageEvent("[MEGateway] " + msg)
			End If
		End Sub

		Private Shared Function Hex4(b As Byte()) As String
			Dim flag As Boolean = b Is Nothing OrElse b.Length < 4
			Dim Hex4 As String
			If flag Then
				Hex4 = "????"
			Else
				Hex4 = b(0).ToString("X2") + b(1).ToString("X2") + b(2).ToString("X2") + b(3).ToString("X2")
			End If
			Return Hex4
		End Function

		Private Shared Function PadTo4(b As Byte()) As Byte()
			Dim r As Integer = b.Length Mod 4
			Dim flag As Boolean = r = 0
			Dim PadTo4 As Byte()
			If flag Then
				PadTo4 = b
			Else
				' The following expression was wrapped in a checked-expression
				Dim result As Byte() = New Byte(b.Length + (4 - r) - 1 + 1 - 1) {}
				Array.Copy(b, result, b.Length)
				PadTo4 = result
			End If
			Return PadTo4
		End Function

		Public Sub Dispose() Implements System.IDisposable.Dispose
			Dim flag As Boolean = Not Me._disposed
			If flag Then
				Me.StopPolling()
				Me.Cleanup()
				Me._disposed = True
			End If
		End Sub

		Private _connected As Boolean

		Private _disposed As Boolean

		Private _lastValues As Integer()

		Private _chanId As Byte

		Private _sessionId As Byte()

		Private _handle As Byte()

		Private _cookie As Byte()

		Private _appCookie As Byte()

		Private _appPtr As Byte()

		Private _seq As UInteger

		Private _client As TcpClient

		Private _stream As NetworkStream

		Private _writeLock As Object

		Private _varNames As String()

		Private _varIsBool As Boolean()

		Private _varCount As Integer

		Private _pollThread As Thread

		Private _pollRunning As Boolean

		Private Const GVL_PREFIX As String = "Application.GVL."

		' (Invoke) Token: 0x06000168 RID: 360
		Public Delegate Sub LogMessageEventHandler(msg As String)

		' (Invoke) Token: 0x0600016C RID: 364
		Public Delegate Sub StateChangedEventHandler(connected As Boolean)

		' (Invoke) Token: 0x06000170 RID: 368
		Public Delegate Sub ValuesUpdatedEventHandler(values As Integer())
	End Class
End Namespace
