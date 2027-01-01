Imports System.Net
Imports System.Net.Http
Imports System.Net.NetworkInformation
Imports System.Net.Sockets
Imports System.Threading
' Sucht das Display (CNC6) im Heimnetz: zuerst die letzte Adresse und den Namen cnc6.local, dann alle Adressen im Netz.
Friend Module DisplaySuche
    Private Const KENNUNG As String = "CNC6 Display"                                            ' Steht auf der Startseite des Displays.
    Friend Class Fund
        Friend Adresse As String
        Friend IstDisplay As Boolean
        Public Overrides Function ToString() As String
            Return Adresse & If(IstDisplay, "   –   CNC Display", "   –   anderes Gerät")
        End Function
    End Class
    Friend Async Function Suchen(Alt As String, Optional Alle As Boolean = False) As Task(Of List(Of Fund))
        Using Netz As New HttpClient(New SocketsHttpHandler With {.UseProxy = False}) With {.Timeout = TimeSpan.FromSeconds(3)}
            If Not Alle Then
                For Each Adresse In {Alt, "cnc6.local"}
                    If Adresse = "" Then Continue For
                    Dim Treffer = Await Pruefen(Netz, Adresse).ConfigureAwait(False)
                    If Treffer IsNot Nothing AndAlso Treffer.IstDisplay Then Return New List(Of Fund) From {Treffer}
                Next
            End If
            Using Sperre As New SemaphoreSlim(64)
                Dim Aufgaben = NetzAdressen().Select(Async Function(Adresse)
                                                         Await Sperre.WaitAsync().ConfigureAwait(False)
                                                         Try
                                                             Return Await Pruefen(Netz, Adresse).ConfigureAwait(False)
                                                         Finally
                                                             Sperre.Release()
                                                         End Try
                                                     End Function).ToList()
                Dim Ergebnis = Await Task.WhenAll(Aufgaben).ConfigureAwait(False)
                Return Ergebnis.Where(Function(F) F IsNot Nothing).OrderByDescending(Function(F) F.IstDisplay).ToList()
            End Using
        End Using
    End Function
    Private Async Function Pruefen(Netz As HttpClient, Adresse As String) As Task(Of Fund)
        Try
            Using Antwort = Await Netz.GetAsync(New Uri("http://" & Adresse & "/"), HttpCompletionOption.ResponseContentRead).ConfigureAwait(False)
                Dim Seite = Await Antwort.Content.ReadAsStringAsync().ConfigureAwait(False)
                Return New Fund With {.Adresse = Adresse, .IstDisplay = Seite.Contains(KENNUNG)}
            End Using
        Catch ex As Exception When TypeOf ex Is HttpRequestException OrElse TypeOf ex Is OperationCanceledException OrElse TypeOf ex Is UriFormatException OrElse TypeOf ex Is IO.IOException
            Return Nothing                                                                      ' Unter dieser Adresse antwortet nichts.
        End Try
    End Function
    Private Function NetzAdressen() As List(Of String)
        Dim Liste As New List(Of String)
        For Each Karte In NetworkInterface.GetAllNetworkInterfaces()
            Dim Daten = Karte.GetIPProperties()
            If Karte.OperationalStatus <> OperationalStatus.Up OrElse Not Daten.GatewayAddresses.Any(Function(G) G.Address.AddressFamily = AddressFamily.InterNetwork) Then Continue For
            For Each Eigene In Daten.UnicastAddresses.Where(Function(U) U.Address.AddressFamily = AddressFamily.InterNetwork)
                Dim B = Eigene.Address.GetAddressBytes()
                For N = 1 To 254
                    If N <> B(3) Then Liste.Add($"{B(0)}.{B(1)}.{B(2)}.{N}")
                Next
            Next
        Next
        Return Liste.Distinct().ToList()
    End Function
    ' Auswahlfenster, wenn das Display nicht eindeutig gefunden wurde. Leere Rückgabe bedeutet Abbruch.
    Friend Function Waehlen(Besitzer As Form, Funde As List(Of Fund), Alt As String) As String
        Using Fenster As New Form With {.Text = "Display wählen", .FormBorderStyle = FormBorderStyle.FixedDialog, .MaximizeBox = False, .MinimizeBox = False,
                .StartPosition = FormStartPosition.CenterParent, .AutoScaleDimensions = New SizeF(96, 96), .AutoScaleMode = AutoScaleMode.Dpi, .ClientSize = New Size(430, 330)}
            Dim Hinweis As New Label With {.Bounds = New Rectangle(12, 10, 406, 44)}
            Dim Liste As New ListBox With {.Bounds = New Rectangle(12, 58, 406, 170)}
            Dim Eingabe As New TextBox With {.Bounds = New Rectangle(12, 250, 406, 27), .Text = Alt}
            Dim Text1 As New Label With {.Bounds = New Rectangle(12, 230, 406, 20), .Text = "Adresse (steht im Display unten):"}
            Dim Senden As New Button With {.Bounds = New Rectangle(12, 288, 130, 32), .Text = "Senden", .DialogResult = DialogResult.OK}
            Dim Neu As New Button With {.Bounds = New Rectangle(150, 288, 130, 32), .Text = "Neu suchen"}
            Dim Ab As New Button With {.Bounds = New Rectangle(288, 288, 130, 32), .Text = "Abbrechen", .DialogResult = DialogResult.Cancel}
            Dim Fuellen = Sub(Neue As List(Of Fund))
                              Liste.Items.Clear()
                              Liste.Items.AddRange(Neue.Cast(Of Object).ToArray())
                              Hinweis.Text = If(Neue.Any(Function(F) F.IstDisplay), "Bitte das Display antippen.", "Kein Display gefunden. Ist es eingeschaltet und die Taste WLAN grün?")
                          End Sub
            AddHandler Liste.SelectedIndexChanged, Sub() If Liste.SelectedItem IsNot Nothing Then Eingabe.Text = DirectCast(Liste.SelectedItem, Fund).Adresse
            AddHandler Neu.Click, Async Sub()
                                      Neu.Enabled = False
                                      Hinweis.Text = "Suche läuft …"
                                      Dim Neue = Await Task.Run(Function() Suchen("", True))
                                      If Fenster.IsDisposed Then Return
                                      Fuellen(Neue)
                                      Neu.Enabled = True
                                  End Sub
            Fenster.Controls.AddRange({Hinweis, Liste, Text1, Eingabe, Senden, Neu, Ab})
            Fenster.AcceptButton = Senden
            Fenster.CancelButton = Ab
            Fuellen(Funde)
            Return If(Fenster.ShowDialog(Besitzer) = DialogResult.OK, Eingabe.Text.Trim(), "")
        End Using
    End Function
End Module
