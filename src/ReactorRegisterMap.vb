Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports System.Text.Encodings.Web
Imports System.Text.Json
Imports System.Text.Json.Serialization
Imports Microsoft.VisualBasic.CompilerServices

Namespace ReactorSimulator
	Public Class ReactorRegisterMap
		Public Sub New()
			Me.Points = New List(Of IoPoint)()
			Me.BuildDefault()
		End Sub

		Private Sub Add(tag As String, desc As String, cat As IoCategory, store As MbStore, addr As Integer, Optional emin As Double = 0.0, Optional emax As Double = 0.0, Optional unit As String = "")
			Me.Points.Add(New IoPoint() With { .Tag = tag, .Description = desc, .Category = cat, .Store = store, .Address = addr, .EngMin = emin, .EngMax = emax, .Unit = unit })
		End Sub

		Private Sub BuildDefault()
			Me.Points.Clear()
			Me.Add("TT_101", "Temperature", IoCategory.AnalogIn, MbStore.HoldingRegister, 0, 0.0, 150.0, "degC")
			Me.Add("PT_102", "Pressure", IoCategory.AnalogIn, MbStore.HoldingRegister, 1, 0.0, 6.0, "bar")
			Me.Add("LT_103", "Level", IoCategory.AnalogIn, MbStore.HoldingRegister, 2, 0.0, 100.0, "%")
			Me.Add("AT_pH", "pH Analyzer", IoCategory.AnalogIn, MbStore.HoldingRegister, 3, 0.0, 14.0, "pH")
			Me.Add("AT_DO", "Dissolved Oxygen", IoCategory.AnalogIn, MbStore.HoldingRegister, 4, 0.0, 100.0, "%")
			Me.Add("IT_Agit", "Agitator Current", IoCategory.AnalogIn, MbStore.HoldingRegister, 5, 0.0, 30.0, "A")
			Me.Add("TCV_02", "Steam CV Opening", IoCategory.AnalogOut, MbStore.HoldingRegister, 10, 0.0, 100.0, "%")
			Me.Add("TCV_03", "Cooling CV Opening", IoCategory.AnalogOut, MbStore.HoldingRegister, 11, 0.0, 100.0, "%")
			Me.Add("AO_Agit", "Agitator Speed", IoCategory.AnalogOut, MbStore.HoldingRegister, 12, 0.0, 300.0, "rpm")
			Me.Add("ZSO_FV01", "FV_01 Open LS", IoCategory.DigitalIn, MbStore.Coil, 0, 0.0, 0.0, "")
			Me.Add("ZSC_FV01", "FV_01 Close LS", IoCategory.DigitalIn, MbStore.Coil, 1, 0.0, 0.0, "")
			Me.Add("ZSO_FV05", "FV_05 Open LS", IoCategory.DigitalIn, MbStore.Coil, 2, 0.0, 0.0, "")
			Me.Add("ZSC_FV05", "FV_05 Close LS", IoCategory.DigitalIn, MbStore.Coil, 3, 0.0, 0.0, "")
			Me.Add("ZSO_DV04", "DV_04 Open LS", IoCategory.DigitalIn, MbStore.Coil, 4, 0.0, 0.0, "")
			Me.Add("ZSC_DV04", "DV_04 Close LS", IoCategory.DigitalIn, MbStore.Coil, 5, 0.0, 0.0, "")
			Me.Add("XR_Agit", "Agitator Running", IoCategory.DigitalIn, MbStore.Coil, 6, 0.0, 0.0, "")
			Me.Add("LSH_101", "Level High Switch", IoCategory.DigitalIn, MbStore.Coil, 7, 0.0, 0.0, "")
			Me.Add("PSH_102", "Pressure High Switch", IoCategory.DigitalIn, MbStore.Coil, 8, 0.0, 0.0, "")
			Me.Add("TSH_101", "Temp High Switch", IoCategory.DigitalIn, MbStore.Coil, 9, 0.0, 0.0, "")
			Me.Add("FV_01", "Feed A Command", IoCategory.DigitalOut, MbStore.Coil, 20, 0.0, 0.0, "")
			Me.Add("FV_05", "Feed B Command", IoCategory.DigitalOut, MbStore.Coil, 21, 0.0, 0.0, "")
			Me.Add("DV_04", "Drain Command", IoCategory.DigitalOut, MbStore.Coil, 22, 0.0, 0.0, "")
			Me.Add("M_Agit", "Agitator Command", IoCategory.DigitalOut, MbStore.Coil, 23, 0.0, 0.0, "")
		End Sub

		Public Shared Function EngToRaw(value As Double, emin As Double, emax As Double) As Integer
			Dim flag As Boolean = emax <= emin
			Dim EngToRaw As Integer
			If flag Then
				EngToRaw = 4000
			Else
				Dim frac As Double = (value - emin) / (emax - emin)
				Dim r As Double = 4000.0 + frac * 16000.0
				EngToRaw = CInt(Math.Round(Math.Max(4000.0, Math.Min(20000.0, r))))
			End If
			Return EngToRaw
		End Function

		Public Shared Function RawToEng(raw As Integer, emin As Double, emax As Double) As Double
			Dim r As Integer = Math.Max(4000, Math.Min(20000, raw))
			Return emin + CDbl((r - 4000)) / 16000.0 * (emax - emin)
		End Function

		Public Shared Function RawToPct(raw As Integer) As Double
			Dim r As Integer = Math.Max(4000, Math.Min(20000, raw))
			Return CDbl((r - 4000)) / 16000.0 * 100.0
		End Function

		Public Function Find(tag As String) As IoPoint
			Try
				For Each p As IoPoint In Me.Points
					Dim flag As Boolean = String.Equals(p.Tag, tag, StringComparison.OrdinalIgnoreCase)
					If flag Then
						Return p
					End If
				Next
			Finally
				Dim enumerator As List(Of IoPoint).Enumerator
				CType(enumerator, IDisposable).Dispose()
			End Try
			Return Nothing
		End Function

		Public Function ToJson() As String
			Dim doc As ReactorRegisterMap.RegisterMapDto = New ReactorRegisterMap.RegisterMapDto()
			doc.source = "ReactorSimulator"
			doc.version = "1.0"
			doc.generated = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss")
			doc.description = "CSTR Batch Reactor — Register Map (4000–20000 scaling)"
			doc.raw_min = 4000
			doc.raw_max = 20000
			Try
				For Each p As IoPoint In Me.Points
					Dim d As ReactorRegisterMap.IoPointDto = New ReactorRegisterMap.IoPointDto()
					d.tag = p.Tag
					d.description = p.Description
					d.category = p.CategoryText
					d.direction = p.DirectionText
					d.store = If((p.Store = MbStore.HoldingRegister), "HoldingRegister", "Coil")
					d.address = p.Address
					Dim isAnalog As Boolean = p.IsAnalog
					If isAnalog Then
						d.engMin = New Double?(p.EngMin)
						d.engMax = New Double?(p.EngMax)
						d.unit = p.Unit
					End If
					Dim store As MbStore = p.Store
					If store <> MbStore.HoldingRegister Then
						If store = MbStore.Coil Then
							doc.coils.Add(d)
						End If
					Else
						doc.holding_registers.Add(d)
					End If
				Next
			Finally
				Dim enumerator As List(Of IoPoint).Enumerator
				CType(enumerator, IDisposable).Dispose()
			End Try
			Dim opt As JsonSerializerOptions = New JsonSerializerOptions() With { .WriteIndented = True, .Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, .DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull }
			Return JsonSerializer.Serialize(Of ReactorRegisterMap.RegisterMapDto)(doc, opt)
		End Function

		Public Sub SaveJson(path As String)
			File.WriteAllText(path, Me.ToJson(), New UTF8Encoding(False))
		End Sub

		Public Function ToTagListText() As String
			Dim sb As StringBuilder = New StringBuilder()
			Dim bar As String = New String("="c, 92)
			sb.AppendLine(bar)
			sb.AppendLine(" CSTR BATCH REACTOR — TAG LIST (referensi pembuatan program PLC)")
			sb.AppendLine(" Generated  : " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
			sb.AppendLine(String.Concat(New String() { " Skala AI/AO: raw ", Conversions.ToString(4000), " (0%) .. ", Conversions.ToString(20000), " (100%)" }))
			sb.AppendLine(" Koneksi    : CODESYS Gateway  →  Application.GVL.<Tag>")
			sb.AppendLine(bar)
			sb.AppendLine()
			Me.AppendAnalogSection(sb, IoCategory.AnalogIn, String.Concat(New String() { "AI — ANALOG INPUT   (Simulator -> PLC, INT ", Conversions.ToString(4000), "-", Conversions.ToString(20000), ")" }))
			Me.AppendAnalogSection(sb, IoCategory.AnalogOut, String.Concat(New String() { "AO — ANALOG OUTPUT  (PLC -> Simulator, INT ", Conversions.ToString(4000), "-", Conversions.ToString(20000), ")" }))
			Me.AppendDigitalSection(sb, IoCategory.DigitalIn, "DI — DIGITAL INPUT  (Simulator -> PLC, BOOL)")
			Me.AppendDigitalSection(sb, IoCategory.DigitalOut, "DO — DIGITAL OUTPUT (PLC -> Simulator, BOOL)")
			Return sb.ToString()
		End Function

		Private Sub AppendAnalogSection(sb As StringBuilder, cat As IoCategory, title As String)
			Dim sub_ As String = New String("-"c, 92)
			sb.AppendLine(sub_)
			sb.AppendLine(" " + title)
			sb.AppendLine(sub_)
			sb.AppendLine(String.Concat(New String() { " No  ", "Tag".PadRight(11), "ME Variable".PadRight(30), "Type  ", "Range".PadRight(18), "Unit  Description" }))
			Dim i As Integer = 0
			Try
				For Each p As IoPoint In Me.Points
					Dim flag As Boolean = p.Category <> cat
					If Not flag Then
						i += 1
						Dim rng As String = p.EngMin.ToString("0.###") + " .. " + p.EngMax.ToString("0.###")
						sb.AppendLine(String.Concat(New String() { " ", i.ToString().PadRight(3), " ", p.Tag.PadRight(11), ("Application.GVL." + p.Tag).PadRight(30), "INT   ", rng.PadRight(18), If((Operators.CompareString(p.Unit, "", False) = 0), "-", p.Unit).PadRight(6), p.Description }))
					End If
				Next
			Finally
				Dim enumerator As List(Of IoPoint).Enumerator
				CType(enumerator, IDisposable).Dispose()
			End Try
			sb.AppendLine()
		End Sub

		Private Sub AppendDigitalSection(sb As StringBuilder, cat As IoCategory, title As String)
			Dim sub_ As String = New String("-"c, 92)
			sb.AppendLine(sub_)
			sb.AppendLine(" " + title)
			sb.AppendLine(sub_)
			sb.AppendLine(" No  " + "Tag".PadRight(11) + "ME Variable".PadRight(30) + "Type  Description")
			Dim i As Integer = 0
			Try
				For Each p As IoPoint In Me.Points
					Dim flag As Boolean = p.Category <> cat
					If Not flag Then
						i += 1
						sb.AppendLine(String.Concat(New String() { " ", i.ToString().PadRight(3), " ", p.Tag.PadRight(11), ("Application.GVL." + p.Tag).PadRight(30), "BOOL  ", p.Description }))
					End If
				Next
			Finally
				Dim enumerator As List(Of IoPoint).Enumerator
				CType(enumerator, IDisposable).Dispose()
			End Try
			sb.AppendLine()
		End Sub

		Public Sub SaveTagListTxt(path As String)
			File.WriteAllText(path, Me.ToTagListText(), New UTF8Encoding(False))
		End Sub

		Public Const RAW_MIN As Integer = 4000

		Public Const RAW_MAX As Integer = 20000

		Public Points As List(Of IoPoint)

		Private Class RegisterMapDto
			Public Sub New()
				Me.source = ""
				Me.version = ""
				Me.generated = ""
				Me.description = ""
				Me.raw_min = 0
				Me.raw_max = 0
				Me.holding_registers = New List(Of ReactorRegisterMap.IoPointDto)()
				Me.coils = New List(Of ReactorRegisterMap.IoPointDto)()
			End Sub

			Public Property source As String

			Public Property version As String

			Public Property generated As String

			Public Property description As String

			Public Property raw_min As Integer

			Public Property raw_max As Integer

			Public Property holding_registers As List(Of ReactorRegisterMap.IoPointDto)

			Public Property coils As List(Of ReactorRegisterMap.IoPointDto)
		End Class

		Private Class IoPointDto
			Public Sub New()
				Me.tag = ""
				Me.description = ""
				Me.category = ""
				Me.direction = ""
				Me.store = ""
				Me.address = 0
				Me.engMin = Nothing
				Me.engMax = Nothing
				Me.unit = Nothing
			End Sub

			Public Property tag As String

			Public Property description As String

			Public Property category As String

			Public Property direction As String

			Public Property store As String

			Public Property address As Integer

			Public Property engMin As Double?

			Public Property engMax As Double?

			Public Property unit As String
		End Class
	End Class
End Namespace
