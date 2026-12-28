# Pipewright

Libreria .NET 8 per costruire pipeline elaborative con un'API fluente. Ogni chiamata a `Execute(input)` attraversa gli step della pipeline e restituisce un `Task<TOut>` che si completa con il risultato, o con l'eccezione dello step che ha fallito.

## Pacchetti

| Pacchetto | Contenuto |
|---|---|
| `Pipewright.Abstractions` | Interfacce: `IPipelineBuilder<TIn,TOut>`, `IExecutablePipeline<TIn,TOut>`, `IPipelineConfigurator<TIn,TOut>`, `IPipelineStepLogicWrapper<TStepIn,TStepOut>` |
| `Pipewright.DataFlow` | Implementazione basata su TPL Dataflow (`DataFlowPipelineBuilder<TIn,TOut>`) |

`Pipewright.Graph`, un grafo di step con chain tipizzata su .NET 10, è in sviluppo e non è pubblicato.

Fino alla 1.0.x i pacchetti si chiamavano `AntonioBilotta.Pipeline.Abstractions` e `AntonioBilotta.Pipeline.DataFlow`. Per passare ai nuovi cambia il nome del pacchetto e i `using`, da `AntonioBilotta.Pipeline.*` a `Pipewright.*`. I nomi dei tipi e dei metodi non cambiano.

I pacchetti sono pubblicati su GitHub Packages (`https://nuget.pkg.github.com/AntonioBilotta/index.json`). Per installarli serve una sorgente NuGet autenticata con un token con permesso `read:packages`. Il token non va mai salvato in un file versionato.

## Esempio

```csharp
using Pipewright.DataFlow.Builders;

var pipeline = new DataFlowPipelineBuilder<int, string>()
    .SetGlobalDegreeOfParallelism(4)
    .SetGlobalBoundedCapacity(100)
    .AddStep<int, int>(x => x * 2)
    .AddStep<int, string>(x => $"valore {x}", maxDegreeOfParallelism: 2)
    .CreatePipeline();

string result = await pipeline.Execute(21); // "valore 42"
```

### Diramazioni

```csharp
var pipeline = new DataFlowPipelineBuilder<int, string>()
    .AddStep<int, int>(x => x)
    .AddBranches<int>(
        x => x % 2 == 0,
        even => even.AddStep<int, string>(x => $"pari {x}"),
        odd => odd.AddStep<int, string>(x => $"dispari {x}"))
    .CreatePipeline();
```

- `AddBranches` instrada ogni input nel ramo "vero" o nel ramo "falso" in base al filtro.
- `AddBranch` ha un solo ramo: gli input che non soddisfano il filtro completano il loro `Task` con una `InvalidOperationException`.
- Dopo una diramazione non si possono aggiungere altri step, e la diramazione non può essere il primo step.

### Errori

Se uno step lancia un'eccezione, il `Task` di quell'input fallisce con la stessa eccezione, gli step successivi non vengono eseguiti e gli altri input proseguono normalmente.

## Sviluppo

```bash
dotnet build Pipewright.sln
dotnet test Pipewright.sln
```

La build locale non richiede l'accesso a GitHub Packages: DataFlow referenzia Abstractions come progetto.

## Rilascio

I pacchetti si pubblicano con un tag:

- `abstractions-v1.2.3` pubblica `Pipewright.Abstractions` 1.2.3.
- `dataflow-v1.2.3` pubblica `Pipewright.DataFlow` 1.2.3.

Il pacchetto DataFlow dipende dalla versione di Abstractions scritta in `Pipewright.Abstractions.csproj` (`<Version>`). Quando rilasci una nuova versione di Abstractions, aggiorna quel valore prima di creare il tag, così DataFlow dipenderà dalla versione appena pubblicata.

La CI (`.github/workflows/ci.yml`) compila ed esegue i test a ogni push e pull request.
