Imports System

Namespace ReactorSimulator
	Public Class IoPoint
		Public Sub New()
			Me.Tag = ""
			Me.Description = ""
			Me.EngMin = 0.0
			Me.EngMax = 0.0
			Me.Unit = ""
		End Sub

		Public Property Tag As String

		Public Property Description As String

		Public Property Category As IoCategory

		Public Property Store As MbStore

		Public Property Address As Integer

		Public Property EngMin As Double

		Public Property EngMax As Double

		Public Property Unit As String

		Public ReadOnly Property IsAnalog As Boolean
			Get
				Return Me.Category = IoCategory.AnalogIn OrElse Me.Category = IoCategory.AnalogOut
			End Get
		End Property

		Public ReadOnly Property DirectionText As String
			Get
				Dim category As IoCategory = Me.Category
				Dim DirectionText As String
				If category <> IoCategory.AnalogIn AndAlso category <> IoCategory.DigitalIn Then
					DirectionText = "PlcToSim"
				Else
					DirectionText = "SimToPlc"
				End If
				Return DirectionText
			End Get
		End Property

		Public ReadOnly Property CategoryText As String
			Get
				Dim CategoryText As String
				Select Case Me.Category
					Case IoCategory.AnalogIn
						CategoryText = "AI"
					Case IoCategory.AnalogOut
						CategoryText = "AO"
					Case IoCategory.DigitalIn
						CategoryText = "DI"
					Case Else
						CategoryText = "DO"
				End Select
				Return CategoryText
			End Get
		End Property
	End Class
End Namespace
