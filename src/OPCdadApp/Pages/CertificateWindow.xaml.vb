' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports System.Security.Cryptography.X509Certificates
Imports System.Windows
Imports Microsoft.Win32
Imports OPCdad.Certificates
Imports OPCdadApp.Config
Imports OPCdadApp.Utils

Namespace OPCdadApp.Pages

    Partial Public Class CertificateWindow
        Inherits Window

        Private ReadOnly _certManager As OpcCertificateManager

        Public Sub New(certManager As OpcCertificateManager)
            InitializeComponent()
            _certManager = certManager
            AddHandler Me.Loaded, Async Sub(s, e) Await LoadCertificatesAsync()
        End Sub

        Private Async Function LoadCertificatesAsync() As Task
            Try
                ' Certificato applicazione
                Dim appCert = Await _certManager.GetApplicationCertificateAsync()
                If appCert IsNot Nothing Then
                    txtSubject.Text = appCert.Subject
                    txtThumbprint.Text = appCert.Thumbprint
                    txtValidFrom.Text = appCert.NotBefore.ToString("dd/MM/yyyy HH:mm")
                    txtValidTo.Text = appCert.NotAfter.ToString("dd/MM/yyyy HH:mm")
                Else
                    txtSubject.Text = "(nessun certificato)"
                End If

                ' Trusted
                lvTrusted.Items.Clear()
                Dim trusted = Await _certManager.GetTrustedCertificatesAsync()
                For Each cert In trusted
                    lvTrusted.Items.Add(New CertItem With {
                        .Subject = cert.Subject,
                        .Issuer = cert.Issuer,
                        .NotAfter = cert.NotAfter.ToString("dd/MM/yyyy"),
                        .Thumbprint = cert.Thumbprint,
                        .Certificate = cert
                    })
                Next

                ' Rejected
                lvRejected.Items.Clear()
                Dim rejected = Await _certManager.GetRejectedCertificatesAsync()
                For Each cert In rejected
                    lvRejected.Items.Add(New CertItem With {
                        .Subject = cert.Subject,
                        .Issuer = cert.Issuer,
                        .NotAfter = cert.NotAfter.ToString("dd/MM/yyyy"),
                        .Thumbprint = cert.Thumbprint,
                        .Certificate = cert
                    })
                Next
            Catch ex As Exception
                Logger.Error("Errore caricamento certificati", ex)
                MessageBox.Show($"Errore: {ex.Message}", "Errore", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Function

        Private Async Sub BtnGenerate_Click(sender As Object, e As RoutedEventArgs)
            If MessageBox.Show("Generare un nuovo certificato? Il precedente verrà eliminato.",
                              "Conferma", MessageBoxButton.YesNo, MessageBoxImage.Question) = MessageBoxResult.Yes Then
                Try
                    Await _certManager.GenerateCertificateAsync()
                    Await LoadCertificatesAsync()
                    MessageBox.Show("Certificato generato con successo.", "Info", MessageBoxButton.OK, MessageBoxImage.Information)
                Catch ex As Exception
                    MessageBox.Show($"Errore: {ex.Message}", "Errore", MessageBoxButton.OK, MessageBoxImage.Error)
                End Try
            End If
        End Sub

        Private Sub BtnExport_Click(sender As Object, e As RoutedEventArgs)
            Dim dlg As New SaveFileDialog() With {
                .Filter = "Certificato DER (*.der)|*.der|Tutti i file (*.*)|*.*",
                .DefaultExt = ".der",
                .FileName = "OPCdadApp.der"
            }
            If dlg.ShowDialog() = True Then
                Try
                    Dim appCert = _certManager.GetApplicationCertificateAsync().Result
                    If appCert IsNot Nothing Then
                        _certManager.ExportCertificate(appCert, dlg.FileName)
                        MessageBox.Show("Certificato esportato.", "Info", MessageBoxButton.OK, MessageBoxImage.Information)
                    End If
                Catch ex As Exception
                    MessageBox.Show($"Errore: {ex.Message}", "Errore", MessageBoxButton.OK, MessageBoxImage.Error)
                End Try
            End If
        End Sub

        Private Sub BtnDetails_Click(sender As Object, e As RoutedEventArgs)
            Dim appCert = _certManager.GetApplicationCertificateAsync().Result
            If appCert IsNot Nothing Then
                Dim details = $"Subject: {appCert.Subject}{vbCrLf}" &
                             $"Issuer: {appCert.Issuer}{vbCrLf}" &
                             $"Thumbprint: {appCert.Thumbprint}{vbCrLf}" &
                             $"Serial: {appCert.SerialNumber}{vbCrLf}" &
                             $"Valido da: {appCert.NotBefore:dd/MM/yyyy HH:mm}{vbCrLf}" &
                             $"Valido a: {appCert.NotAfter:dd/MM/yyyy HH:mm}{vbCrLf}" &
                             $"Algoritmo: {appCert.SignatureAlgorithm.FriendlyName}{vbCrLf}" &
                             $"Chiave: {appCert.PublicKey.Key.KeySize} bit"
                MessageBox.Show(details, "Dettagli Certificato", MessageBoxButton.OK, MessageBoxImage.Information)
            End If
        End Sub

        Private Async Sub BtnImport_Click(sender As Object, e As RoutedEventArgs)
            Dim dlg As New OpenFileDialog() With {
                .Filter = "Certificati (*.der;*.cer;*.crt)|*.der;*.cer;*.crt|Tutti i file (*.*)|*.*"
            }
            If dlg.ShowDialog() = True Then
                Try
                    Await _certManager.ImportCertificateAsync(dlg.FileName, "trusted")
                    Await LoadCertificatesAsync()
                    MessageBox.Show("Certificato importato.", "Info", MessageBoxButton.OK, MessageBoxImage.Information)
                Catch ex As Exception
                    MessageBox.Show($"Errore: {ex.Message}", "Errore", MessageBoxButton.OK, MessageBoxImage.Error)
                End Try
            End If
        End Sub

        Private Async Sub BtnRemoveTrusted_Click(sender As Object, e As RoutedEventArgs)
            Dim selected = TryCast(lvTrusted.SelectedItem, CertItem)
            If selected IsNot Nothing Then
                Await _certManager.RemoveTrustedAsync(selected.Thumbprint)
                Await LoadCertificatesAsync()
            End If
        End Sub

        Private Async Sub BtnTrust_Click(sender As Object, e As RoutedEventArgs)
            Dim selected = TryCast(lvRejected.SelectedItem, CertItem)
            If selected IsNot Nothing Then
                Await _certManager.TrustCertificateAsync(selected.Certificate)
                Await LoadCertificatesAsync()
            End If
        End Sub

        Private Async Sub BtnDeleteRejected_Click(sender As Object, e As RoutedEventArgs)
            Dim selected = TryCast(lvRejected.SelectedItem, CertItem)
            If selected IsNot Nothing Then
                ' Rimuovi dai rejected usando l'API OPCdad
                Try
                    Using store = _certManager.AppConfiguration.SecurityConfiguration.RejectedCertificateStore.OpenStore(Nothing)
                        Await store.DeleteAsync(selected.Thumbprint)
                    End Using
                Catch
                End Try
                Await LoadCertificatesAsync()
            End If
        End Sub

        Private Sub ChkAutoAccept_Changed(sender As Object, e As RoutedEventArgs)
            AppConfig.AutoAcceptCertificates = chkAutoAccept.IsChecked.GetValueOrDefault(True)
            _certManager.AutoAcceptUntrustedCertificates = AppConfig.AutoAcceptCertificates
        End Sub

    End Class

    Public Class CertItem
        Public Property Subject As String
        Public Property Issuer As String
        Public Property NotAfter As String
        Public Property Thumbprint As String
        Public Property Certificate As X509Certificate2
    End Class

End Namespace
