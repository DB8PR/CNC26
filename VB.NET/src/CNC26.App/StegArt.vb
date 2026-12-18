Imports System.ComponentModel
Imports System.Globalization
<TypeConverter(GetType(StegAuswahl))>
Public Enum StegArt
    Halb
    Ganz
    Frei
End Enum
Public Class StegAuswahl
    Inherits EnumConverter
    Private Shared ReadOnly Texte As String() = {"½ Fräserdurchmesser", "1 × Fräserdurchmesser", "Frei wählbar"}
    Public Sub New()
        MyBase.New(GetType(StegArt))
    End Sub
    Public Overrides Function ConvertTo(Kontext As ITypeDescriptorContext, Kultur As CultureInfo, Wert As Object, Ziel As Type) As Object
        If Ziel Is GetType(String) AndAlso TypeOf Wert Is StegArt AndAlso [Enum].IsDefined(CType(Wert, StegArt)) Then Return Texte(CInt(Wert))
        Return MyBase.ConvertTo(Kontext, Kultur, Wert, Ziel)
    End Function
    Public Overrides Function ConvertFrom(Kontext As ITypeDescriptorContext, Kultur As CultureInfo, Wert As Object) As Object
        If TypeOf Wert Is String Then
            Dim Index = Array.IndexOf(Texte, CStr(Wert))
            If Index >= 0 Then Return CType(Index, StegArt)
        End If
        Return MyBase.ConvertFrom(Kontext, Kultur, Wert)
    End Function
End Class