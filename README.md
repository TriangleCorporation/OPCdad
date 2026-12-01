# 🛠️ OPCdad — Il toolkit OPC UA per papà

> *Spiego OPC UA a mio papà*

**OPCdad** (OPC + dad 👨‍👦) è un toolkit VB.NET completo per OPC UA, nato per rendere accessibile il mondo dell'automazione industriale a chi già conosce VB.NET ma vuole fare il salto verso OPC UA con i PLC Siemens S7-1500.

![Build Status](https://img.shields.io/badge/build-passing-brightgreen)
![.NET 10](https://img.shields.io/badge/.NET-10.0-blue)
![VB.NET](https://img.shields.io/badge/language-VB.NET-blueviolet)
![License](https://img.shields.io/badge/license-proprietary-lightgrey)

---

## 📖 Cos'è OPCdad

OPCdad è composto da due parti:

- **OPCdad** — Una libreria (namespace `OPCdad`) che fa da toolkit completo per OPC UA. Gestisce tutto: certificati X.509, connessione con riconnessione automatica, navigazione dell'address space, lettura/scrittura variabili, subscription real-time e diagnostica server. Il tutto esposto tramite un'unica classe facade `OPCdadToolkit`, così non devi impazzire con le API OPC Foundation.

- **OPCdadApp** — Un'applicazione WPF di esempio che usa OPCdad per connettersi a un PLC Siemens S7-1500. Parsa un file `OPCUA.xml` nel formato esportato da TIA Portal (quello incluso è un esempio inventato, 53 variabili), offre una UI completa per navigare l'address space, monitorare variabili in tempo reale, leggere/scrivere valori e gestire certificati.

🎯 **Target:** chi conosce VB.NET e vuole imparare OPC UA senza perdersi nella complessità delle API raw.

---

## ⚡ Quick Start

```vb
Imports OPCdad

' 1. Crea il toolkit
Dim toolkit As New OPCdadToolkit()
toolkit.ApplicationName = "MiaApp"

' 2. Inizializza (crea certificati e configurazione)
Await toolkit.InitializeAsync()

' 3. Connettiti al PLC
Await toolkit.ConnectAsync("opc.tcp://192.168.0.1:4840")

' 4. Leggi una variabile
Dim valore = toolkit.Reader.ReadValue(Of Boolean)(NodeId.Parse("ns=2;i=7"))

' 5. Scrivi una variabile
toolkit.Reader.WriteValue(NodeId.Parse("ns=2;i=8"), True)

' 6. Monitora in tempo reale con le Subscription
toolkit.SubscriptionManager.AddMonitoredItem(NodeId.Parse("ns=2;i=7"), "PLC_RUN")
AddHandler toolkit.SubscriptionManager.DataChanged, Sub(s, e)
    Console.WriteLine($"{e.DisplayName} = {e.Value}")
End Sub

' 7. Naviga l'address space
Dim nodi = toolkit.Browser.Browse()

' 8. Diagnostica server
Dim status = toolkit.Diagnostics.GetServerStatus()

' 9. Disconnetti
Await toolkit.DisconnectAsync()
```

Un'unica classe `OPCdadToolkit` fa da punto di ingresso per tutto. Semplice come piace a papà. 😊

---

## 🏗️ Struttura del progetto

```
OPCdad.sln                          # Soluzione Visual Studio
src/
  OPCdad/                           # 📦 Libreria toolkit OPC UA
    OPCdadToolkit.vb                 #   Classe facade principale
    Certificates/                    #   Gestione certificati X.509
      OpcCertificateManager.vb
    Connection/                      #   Connessione e riconnessione automatica
      OpcConnectionManager.vb
    Browse/                          #   Navigazione address space
      OpcBrowser.vb
    ReadWrite/                       #   Lettura e scrittura variabili
      OpcReadWriter.vb
    Subscription/                    #   Monitoraggio real-time
      OpcSubscriptionManager.vb
    Diagnostics/                     #   Diagnostica server
      OpcDiagnostics.vb
    Helpers/                         #   Conversione tipi Siemens
      OpcTypeHelper.vb
    NodeSet/                         #   Parser file XML UANodeSet
      NodeSetReader.vb

  OPCdadApp/                         # 🖥️ Applicazione WPF di esempio
    Pages/                           #   Finestre WPF (MainWindow, CertificateWindow)
    Models/                          #   Modelli dati PLC (UDT Siemens)
    Config/                          #   Configurazione applicazione
    OpcUa/                           #   Parser NodeSet specifico per l'app
    Utils/                           #   Logger

docs/
  OPCUA.xml                          # 📄 NodeSet di esempio (formato Siemens)
  guida/                             # 📚 Documentazione HTML completa
    index.html
    style.css
```

---

## 🔧 Come usare

### Prerequisiti

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (target: `net10.0-windows`)
- Windows (richiesto per WPF)
- Un PLC Siemens S7-1500 con server OPC UA abilitato (per l'app di esempio)

### Build

```bash
# Clona il repository
git clone https://github.com/marcoraineri/OPCdad.git
cd OPCdad

# Build dell'intera soluzione
dotnet build OPCdad.sln

# Build solo della libreria
dotnet build src/OPCdad/OPCdad.vbproj

# Build e avvio dell'app di esempio
dotnet run --project src/OPCdadApp/OPCdadApp.vbproj
```

### Usare OPCdad nel tuo progetto

Aggiungi un riferimento al progetto OPCdad:

```xml
<ProjectReference Include="percorso/OPCdad.vbproj" />
```

Dipendenze NuGet (già incluse in OPCdad):
- `OPCFoundation.NetStandard.Opc.Ua.Core` 1.5.378.106
- `OPCFoundation.NetStandard.Opc.Ua.Client` 1.5.378.106

La libreria `OPCdad` ha target `net10.0` e si può usare anche su Linux o macOS (per esempio dietro un'applicazione web); solo l'app di esempio richiede Windows.

> ⚠️ Per impostazione predefinita il toolkit accetta qualunque certificato del server e `ConnectAsync` usa la sicurezza `None`: va bene per le prove. In produzione impostare `toolkit.AutoAcceptCertificates = False` prima di `InitializeAsync` e connettersi con `MessageSecurityMode.SignAndEncrypt`.

---

## 📚 Documentazione

La guida completa in HTML si trova in [`docs/guida/index.html`](docs/guida/index.html).

Copre tutti i moduli del toolkit con spiegazioni dettagliate, esempi di codice e best practice per lavorare con OPC UA e PLC Siemens.

Il file [`docs/OPCUA.xml`](docs/OPCUA.xml) è un NodeSet di esempio, inventato, nel formato esportato da TIA Portal: una linea con tre stazioni e 53 variabili. Con il proprio PLC va sostituito dal NodeSet esportato dal progetto.

---

## 🤖 Per sviluppatori AI

Nella repository sono presenti file di configurazione per assistenti AI:

- **`CLAUDE.md`** — Contesto per [Claude Code](https://claude.com/claude-code) (Anthropic)
- **`.cursorrules`** — Regole per [Cursor](https://cursor.sh/)

Questi file aiutano gli assistenti AI a comprendere il contesto del progetto, le convenzioni utilizzate e i comandi consentiti.

---

## ⚖️ Licenza

**Software proprietario, non open source.** © 2026 Triangle Corporation SRL. Autore: Marco Raineri.

Il codice è visibile solo per consultazione. Senza un accordo scritto non si può usare, copiare, distribuire né **modificare**, e le note di paternità non si possono togliere. Il testo che fa fede è in [`LICENSE`](LICENSE).

---

## 👤 Autore

Sviluppato da **Marco Raineri** presso **Triangle Corporation**.

Un progetto nato dal cuore, per un papà che non smette mai di imparare. ❤️

---

*"Papà, OPC UA non è poi così difficile. Basta avere il toolkit giusto."*
