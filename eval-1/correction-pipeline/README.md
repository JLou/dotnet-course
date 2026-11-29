# Correction — Ordonnancement d'un pipeline

Solution .NET 10 : bibliothèque `Pipeline`, Worker Service et tests TUnit.
Le Worker télécharge le JSON par HTTP, utilise `IPipelineScheduler` par injection
de dépendances, affiche les groupes puis s'arrête. Les erreurs sont journalisées
et entraînent un code de sortie non nul.

Depuis ce dossier :

```powershell
dotnet build Pipeline.slnx
dotnet run --project Pipeline.Tests
dotnet run --project Pipeline.Worker
```

Le Worker utilise par défaut le fichier `eval-1/pipeline.json` de la branche
`main` sur GitHub. Ce fichier doit donc y être publié avant de lancer cette
commande. Pour une autre URL, y compris un serveur HTTP local :

```powershell
dotnet run --project Pipeline.Worker -- --PipelineUrl "http://localhost:8080/pipeline.json"
```

Le calcul identifie toutes les tâches disponibles avant de les marquer comme
terminées : une dépendance et sa tâche ne peuvent pas appartenir au même groupe.
L'ordre à l'intérieur d'un groupe est indifférent. Les modèles ne sont pas modifiés.

Les tests couvrent les cinq cas du sujet, les méthodes intermédiaires, les erreurs
HTTP/JSON et le planning exact des 40 tâches (16 groupes), sans accès réseau.
Les fichiers d'entrée sont liés depuis le dossier parent pour éviter les copies
divergentes. Le scheduler vérifie également les noms dupliqués et les dépendances
inconnues, bien que le sujet garantisse leur absence.
