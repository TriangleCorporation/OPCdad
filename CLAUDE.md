# OPCdad - Istruzioni per Claude Code

## Descrizione progetto
OPCdad è un toolkit OPC UA completo in VB.NET per comunicazione con PLC Siemens S7-1500.
Il progetto è dedicato al padre dell'autore (Emilio), programmatore VB.NET che vuole imparare OPC UA.

## Struttura
- `src/OPCdad/` - Libreria toolkit (namespace: OPCdad)
  - Classe principale: `OPCdadToolkit` (facade)
  - Certificates, Connection, Browse, ReadWrite, Subscription, Diagnostics, Helpers, NodeSet
- `src/OPCdadApp/` - App WPF di esempio (namespace: OPCdadApp)
  - Pages/MainWindow, Pages/CertificateWindow
  - Models (NodeInfo)
  - Config, Utils, OpcUa

## Build
```
dotnet build OPCdad.sln
```

## Stack
- VB.NET, .NET 10, WPF
- NuGet: OPCFoundation.NetStandard.Opc.Ua.Core/Client 1.5.378.106

## Convenzioni
- Commenti e UI in italiano
- Namespace libreria: OPCdad.*
- Namespace app: OPCdadApp.*
- DirectoryCertificateStore (no Windows store)
- Batch read max 500 nodi (limite Siemens S7-1500)

## Dati
- La repo è pubblica: niente export di impianti reali. `docs/OPCUA.xml` è un esempio inventato.
