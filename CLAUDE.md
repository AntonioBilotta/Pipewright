# CLAUDE.md

Indicazioni per Claude e per chi lavora su questo repository.

## Modo di lavorare
- **ask → plan → do**: prima si chiarisce l'obiettivo, poi si propone un piano e si aspetta l'approvazione esplicita di Antonio prima di modificare codice o configurazione, fare commit, push o aprire PR.
- Conversazione e documentazione in **italiano**; codice, commenti, XML doc e messaggi di commit in **inglese**.
- Messaggi di commit all'**imperativo** (es. "Fix AddBranch hang"), un commit per passo logico, solo dopo che build e test passano.

## Sicurezza
- `NuGet.config` contiene un token in chiaro ed è in `.gitignore`: **non va mai committato**. Mai aggiungere token o password a file versionati.

## Struttura
- `Pipewright.Abstractions`: interfacce pubbliche.
- `Pipewright.DataFlow`: implementazione TPL Dataflow; DataFlow referenzia Abstractions come `ProjectReference`.
- `tests/Pipewright.DataFlow.Tests`: test xUnit.
- `Pipewright`: progetto vuoto, segnaposto.
- `Pipewright.Graph`: grafo e chain tipizzata su .NET 10, in sviluppo e non pubblicato; test in `tests/Pipewright.Graph.Tests`.
- `Pipewright.Graph.Channels`: motore su `System.Threading.Channels`. Ogni motore deve superare la suite `tests/Pipewright.Graph.Tests/Conformance`.
- Metadati comuni dei pacchetti in `Directory.Build.props`; `PackageId`, descrizione e versione nei singoli csproj.

## Comandi
```bash
dotnet build Pipewright.sln
dotnet test Pipewright.sln
```

## Convenzioni del codice
- .NET 8, `Nullable` e `ImplicitUsings` attivi, namespace a blocco (non file-scoped).
- XML doc sui tipi e sui membri pubblici.
- In TPL Dataflow ogni messaggio deve avere sempre un blocco di destinazione: un messaggio non consumato resta in testa al buffer di uscita e blocca tutti i successivi. Ogni nuovo `LinkTo` con predicato va coperto da un test con timeout (vedi `TaskExtensions.WithTimeout`).

## Rilascio
Tag `abstractions-v*` e `dataflow-v*` (vedi README). Quando si rilascia Abstractions, aggiornare prima `<Version>` nel suo csproj.
