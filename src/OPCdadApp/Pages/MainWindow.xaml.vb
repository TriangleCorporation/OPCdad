' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports System.Collections.ObjectModel
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Threading
Imports Opc.Ua
Imports OPCdad
Imports OPCdad.Helpers
Imports OPCdad.Subscription
Imports OPCdadApp.Config
Imports OPCdadApp.Models
Imports OPCdadApp.OpcUa
Imports OPCdadApp.Utils

Namespace OPCdadApp.Pages

    Partial Public Class MainWindow
        Inherits Window

        Private _client As OPCdadToolkit
        Private _parser As NodeSetParser
        Private _refreshTimer As DispatcherTimer
        Private ReadOnly _monitorItems As New ObservableCollection(Of MonitorRow)()

        Public Sub New()
            InitializeComponent()
            dgMonitor.ItemsSource = _monitorItems
            AddHandler Logger.LogMessage, AddressOf OnLogMessage
            AddHandler Me.Loaded, Async Sub(s, e) Await InitializeAsync()
        End Sub

        Private Async Function InitializeAsync() As Task
            Try
                Logger.Info("Inizializzazione applicazione...")

                ' Inizializza OPCdad client
                _client = New OPCdadToolkit()
                _client.ApplicationName = AppConfig.ApplicationName
                _client.ApplicationUri = AppConfig.ApplicationUri
                _client.CertificateStorePath = AppConfig.CertificateStorePath
                _client.AutoAcceptCertificates = AppConfig.AutoAcceptCertificates

                AddHandler _client.Connected, Sub(s, e) Dispatcher.Invoke(Sub() OnConnected())
                AddHandler _client.Disconnected, Sub(s, e) Dispatcher.Invoke(Sub() OnDisconnected())
                AddHandler _client.Reconnecting, Sub(s, e) Dispatcher.Invoke(Sub() OnReconnecting())
                AddHandler _client.LogMessage, Sub(s, msg) Logger.Info(msg)

                Await _client.InitializeAsync()

                ' Parsa XML NodeSet
                _parser = New NodeSetParser()
                If IO.File.Exists(AppConfig.NodeSetXmlPath) Then
                    _parser.Parse(AppConfig.NodeSetXmlPath)
                    PopulateTreeView()
                    lblVarCount.Text = $"Variabili: {_parser.Variables.Count}"
                    lblNodeCount.Text = $"Nodi: {_parser.Variables.Count}"
                    Logger.Info($"NodeSet XML caricato: {_parser.Variables.Count} variabili")
                Else
                    Logger.Warning($"File XML non trovato: {AppConfig.NodeSetXmlPath}")
                End If

                ' Timer auto-refresh
                _refreshTimer = New DispatcherTimer()
                _refreshTimer.Interval = TimeSpan.FromMilliseconds(1000)
                AddHandler _refreshTimer.Tick, AddressOf OnRefreshTimer

            Catch ex As Exception
                Logger.Error("Errore inizializzazione", ex)
            End Try
        End Function

        ' --- Popolazione TreeView dall'XML ---
        Private Sub PopulateTreeView()
            tvAddressSpace.Items.Clear()

            Dim rootItem As New TreeViewItem() With {.Header = "Interfaccia server_1 (X)", .IsExpanded = True}
            rootItem.Tag = Nothing

            Dim categories As New Dictionary(Of String, TreeViewItem)()

            For Each v In _parser.Variables
                Dim mapping = If(v.VariableMapping, v.DisplayName)
                Dim parts = mapping.Split(New String() {"""."""}, StringSplitOptions.RemoveEmptyEntries)
                If parts.Length < 2 Then Continue For

                Dim category = parts(1).Trim(""""c)
                If Not categories.ContainsKey(category) Then
                    Dim catItem As New TreeViewItem() With {.Header = category}
                    categories(category) = catItem
                    rootItem.Items.Add(catItem)
                End If

                Dim leafItem As New TreeViewItem() With {
                    .Header = v.DisplayName,
                    .Tag = v
                }

                If parts.Length = 2 Then
                    categories(category).Items.Add(leafItem)
                ElseIf parts.Length >= 3 Then
                    Dim found = False
                    For Each child As TreeViewItem In categories(category).Items
                        If child.Header.ToString() = parts(2).Trim(""""c) Then
                            child.Items.Add(leafItem)
                            found = True
                            Exit For
                        End If
                    Next
                    If Not found Then
                        categories(category).Items.Add(leafItem)
                    End If
                End If
            Next

            tvAddressSpace.Items.Add(rootItem)
        End Sub

        ' --- Connessione ---
        Private Async Sub BtnConnect_Click(sender As Object, e As RoutedEventArgs)
            Try
                Dim endpoint = txtEndpoint.Text.Trim()
                If String.IsNullOrEmpty(endpoint) Then
                    MessageBox.Show("Inserire un endpoint URL.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning)
                    Return
                End If

                Dim secMode = MessageSecurityMode.None
                Select Case cmbSecurity.SelectedIndex
                    Case 1 : secMode = MessageSecurityMode.Sign
                    Case 2 : secMode = MessageSecurityMode.SignAndEncrypt
                End Select

                btnConnect.IsEnabled = False
                Logger.Info($"Connessione a {endpoint} con security {secMode}...")
                Await _client.ConnectAsync(endpoint, secMode)

            Catch ex As Exception
                Logger.Error("Errore connessione", ex)
                MessageBox.Show($"Errore connessione: {ex.Message}", "Errore", MessageBoxButton.OK, MessageBoxImage.Error)
                btnConnect.IsEnabled = True
            End Try
        End Sub

        Private Async Sub BtnDisconnect_Click(sender As Object, e As RoutedEventArgs)
            Try
                Await _client.DisconnectAsync()
            Catch ex As Exception
                Logger.Error("Errore disconnessione", ex)
            End Try
        End Sub

        ' --- Stato connessione ---
        Private Sub OnConnected()
            ledStatus.Fill = System.Windows.Media.Brushes.Green
            lblStatus.Text = "Connesso"
            lblStatusBar.Text = $"Connesso a {txtEndpoint.Text}"
            btnConnect.IsEnabled = False
            btnDisconnect.IsEnabled = True
            btnReadAll.IsEnabled = True
            btnReadSelected.IsEnabled = True
            btnWriteSelected.IsEnabled = True

            ' Aggiungi eventuali monitored items con subscription OPCdad
            If _monitorItems.Count > 0 AndAlso _client.SubscriptionManager IsNot Nothing Then
                AddHandler _client.SubscriptionManager.DataChanged, AddressOf OnSubscriptionDataChanged
            End If
        End Sub

        Private Sub OnDisconnected()
            ledStatus.Fill = System.Windows.Media.Brushes.Gray
            lblStatus.Text = "Disconnesso"
            lblStatusBar.Text = "Disconnesso"
            btnConnect.IsEnabled = True
            btnDisconnect.IsEnabled = False
            btnReadAll.IsEnabled = False
            btnReadSelected.IsEnabled = False
            btnWriteSelected.IsEnabled = False
            _refreshTimer?.Stop()
        End Sub

        Private Sub OnReconnecting()
            ledStatus.Fill = System.Windows.Media.Brushes.Orange
            lblStatus.Text = "Riconnessione..."
            lblStatusBar.Text = "Riconnessione in corso..."
        End Sub

        ' --- TreeView ---
        Private Sub TvAddressSpace_SelectedItemChanged(sender As Object, e As RoutedPropertyChangedEventArgs(Of Object))
            Dim item = TryCast(TryCast(tvAddressSpace.SelectedItem, TreeViewItem)?.Tag, NodeInfo)
            If item IsNot Nothing Then
                txtNodeId.Text = item.NodeIdString
                txtDisplayName.Text = item.DisplayName
                txtDataType.Text = OpcTypeHelper.GetFriendlyName(item.DataType)
                txtMapping.Text = If(item.VariableMapping, "")
                txtAccessLevel.Text = item.AccessLevel.ToString()
            Else
                txtNodeId.Text = ""
                txtDisplayName.Text = ""
                txtDataType.Text = ""
                txtMapping.Text = ""
                txtAccessLevel.Text = ""
            End If
        End Sub

        ' --- Monitor ---
        Private Sub BtnAddToMonitor_Click(sender As Object, e As RoutedEventArgs)
            Dim item = TryCast(TryCast(tvAddressSpace.SelectedItem, TreeViewItem)?.Tag, NodeInfo)
            If item IsNot Nothing Then
                If _monitorItems.Any(Function(m) m.NodeId = item.NodeIdString) Then Return

                _monitorItems.Add(New MonitorRow() With {
                    .NodeId = item.NodeIdString,
                    .DisplayName = item.DisplayName,
                    .Mapping = If(item.VariableMapping, ""),
                    .DataTypeName = OpcTypeHelper.GetFriendlyName(item.DataType),
                    .DataTypeNodeId = item.DataType,
                    .Value = "",
                    .Timestamp = "",
                    .Status = ""
                })

                ' Se connesso, aggiungi subscription tramite OPCdad
                If _client IsNot Nothing AndAlso _client.IsConnected AndAlso _client.SubscriptionManager IsNot Nothing Then
                    Try
                        _client.SubscriptionManager.AddMonitoredItem(item.OpcNodeId, item.DisplayName)
                    Catch ex As Exception
                        Logger.Warning($"Impossibile creare subscription per {item.DisplayName}: {ex.Message}")
                    End Try
                End If

                tabMain.SelectedIndex = 1
            End If
        End Sub

        Private Sub OnSubscriptionDataChanged(sender As Object, e As OpcDataChangedEventArgs)
            Dispatcher.Invoke(Sub()
                                  Dim row = _monitorItems.FirstOrDefault(Function(m) m.NodeId = e.NodeId)
                                  If row IsNot Nothing Then
                                      row.Value = If(e.Value?.ToString(), "null")
                                      row.Timestamp = e.SourceTimestamp.ToString("HH:mm:ss.fff")
                                      row.Status = e.StatusCode.ToString()
                                      dgMonitor.Items.Refresh()
                                      lblLastUpdate.Text = $"Ultimo aggiornamento: {DateTime.Now:HH:mm:ss}"
                                  End If
                              End Sub)
        End Sub

        ' --- Lettura ---
        Private Sub BtnReadAll_Click(sender As Object, e As RoutedEventArgs)
            If _client Is Nothing OrElse Not _client.IsConnected Then Return

            Try
                Logger.Info("Lettura di tutte le variabili monitorate...")
                Dim nodeIds = _monitorItems.Select(Function(m) NodeId.Parse(m.NodeId)).ToList()
                If nodeIds.Count = 0 Then
                    MessageBox.Show("Nessuna variabile nel monitor.", "Info", MessageBoxButton.OK, MessageBoxImage.Information)
                    Return
                End If

                Dim values = _client.Reader.ReadValues(nodeIds)
                For i As Integer = 0 To Math.Min(values.Count, _monitorItems.Count) - 1
                    _monitorItems(i).Value = If(values(i).Value?.ToString(), "null")
                    _monitorItems(i).Timestamp = values(i).SourceTimestamp.ToString("HH:mm:ss.fff")
                    _monitorItems(i).Status = values(i).StatusCode.ToString()
                Next
                dgMonitor.Items.Refresh()
                lblLastUpdate.Text = $"Ultimo aggiornamento: {DateTime.Now:HH:mm:ss}"
                Logger.Info($"Letti {values.Count} valori.")
            Catch ex As Exception
                Logger.Error("Errore lettura batch", ex)
            End Try
        End Sub

        Private Sub BtnReadSelected_Click(sender As Object, e As RoutedEventArgs)
            If _client Is Nothing OrElse Not _client.IsConnected Then Return
            Dim selected = TryCast(dgMonitor.SelectedItem, MonitorRow)
            If selected Is Nothing Then Return

            Try
                Dim result = _client.Reader.ReadValue(NodeId.Parse(selected.NodeId))
                selected.Value = If(result.Value?.ToString(), "null")
                selected.Timestamp = result.SourceTimestamp.ToString("HH:mm:ss.fff")
                selected.Status = result.StatusCode.ToString()
                dgMonitor.Items.Refresh()
            Catch ex As Exception
                Logger.Error($"Errore lettura {selected.NodeId}", ex)
            End Try
        End Sub

        Private Sub BtnWriteSelected_Click(sender As Object, e As RoutedEventArgs)
            If _client Is Nothing OrElse Not _client.IsConnected Then Return
            Dim selected = TryCast(dgMonitor.SelectedItem, MonitorRow)
            If selected Is Nothing Then Return

            Dim input = Microsoft.VisualBasic.Interaction.InputBox(
                $"Inserire il nuovo valore per {selected.DisplayName}:{vbCrLf}Tipo: {selected.DataTypeName}",
                "Scrivi Valore", If(selected.Value, ""))
            If String.IsNullOrEmpty(input) Then Return

            Try
                Dim convertedValue = OpcTypeHelper.ConvertToClr(input, selected.DataTypeNodeId)
                Dim result = _client.Reader.WriteValue(NodeId.Parse(selected.NodeId), convertedValue)
                Logger.Info($"Scrittura {selected.DisplayName} = {input}: {result}")
                MessageBox.Show($"Risultato: {result}", "Scrittura", MessageBoxButton.OK,
                               If(StatusCode.IsGood(result), MessageBoxImage.Information, MessageBoxImage.Warning))
            Catch ex As Exception
                Logger.Error($"Errore scrittura {selected.NodeId}", ex)
                MessageBox.Show($"Errore: {ex.Message}", "Errore", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' --- Unità ---
        Private Sub CmbUnit_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
            If _parser Is Nothing OrElse cmbUnit.SelectedIndex < 0 Then Return
            Dim unitVars = _parser.GetUnitVariables(cmbUnit.SelectedIndex)
            Dim rows = unitVars.Select(Function(v) New FieldRow() With {
                .FieldName = v.DisplayName,
                .DataTypeName = OpcTypeHelper.GetFriendlyName(v.DataType),
                .Value = "",
                .NodeId = v.NodeIdString
            }).ToList()
            dgUnit.ItemsSource = rows
        End Sub

        ' --- Auto-refresh ---
        Private Sub ChkAutoRefresh_Changed(sender As Object, e As RoutedEventArgs)
            If _refreshTimer Is Nothing Then Return
            If chkAutoRefresh.IsChecked.GetValueOrDefault(False) Then
                Dim interval As Integer = 1000
                Integer.TryParse(txtRefreshInterval.Text, interval)
                _refreshTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(interval, 100))
                _refreshTimer.Start()
            Else
                _refreshTimer.Stop()
            End If
        End Sub

        Private Sub OnRefreshTimer(sender As Object, e As EventArgs)
            If _client IsNot Nothing AndAlso _client.IsConnected AndAlso _monitorItems.Count > 0 Then
                BtnReadAll_Click(Nothing, Nothing)
            End If
        End Sub

        ' --- Certificati ---
        Private Sub BtnCertificati_Click(sender As Object, e As RoutedEventArgs)
            Dim certWin As New CertificateWindow(_client.CertificateManager)
            certWin.Owner = Me
            certWin.ShowDialog()
        End Sub

        ' --- Log ---
        Private Sub OnLogMessage(entry As LogEntry)
            Dispatcher.BeginInvoke(Sub()
                                       txtLog.AppendText(entry.ToString() & vbCrLf)
                                       txtLog.ScrollToEnd()
                                   End Sub)
        End Sub

    End Class

    Public Class MonitorRow
        Public Property NodeId As String
        Public Property DisplayName As String
        Public Property Mapping As String
        Public Property DataTypeName As String
        Public Property DataTypeNodeId As String
        Public Property Value As String
        Public Property Timestamp As String
        Public Property Status As String
    End Class

    Public Class FieldRow
        Public Property FieldName As String
        Public Property DataTypeName As String
        Public Property Value As String
        Public Property NodeId As String
    End Class

End Namespace
