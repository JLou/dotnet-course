# SignalR — démonstration de notifications en direct

## Préparation

- SDK .NET 10 et un navigateur avec accès au CDN cdnjs : le client JavaScript
  SignalR est chargé depuis ce CDN. Vérifier l'accès avant le cours ; sans
  accès réseau, la page affiche une erreur et la démonstration ne fonctionne pas.
- Aucun compte, conteneur ou base de données n'est nécessaire.

Depuis la racine du dépôt :

```powershell
dotnet run --project .\courses\session-07-signalr\SignalRDemo --urls http://127.0.0.1:5190
```

Ouvrir `http://127.0.0.1:5190` dans deux onglets. Attendre « Connecté » dans
chacun, envoyer un message depuis l'un et observer son apparition dans les
deux, sans rechargement. Répéter depuis l'autre onglet. Arrêter le serveur avec
Ctrl+C. Ne pas saisir de données sensibles : cette démo locale n'authentifie
pas les utilisateurs.

## Fil conducteur de la présentation

1. Une API HTTP classique répond à une requête ; un événement SignalR peut
   être envoyé par le serveur à des clients connectés.
2. Dans `Program.cs`, `AddSignalR`, `MapHub` et `NotificationHub` enregistrent
   le hub. `SendNotification` reçoit un message et `Clients.All.SendAsync`
   envoie l'événement `ReceiveNotification` aux clients, y compris l'émetteur.
3. Dans `wwwroot/demo.js`, le client se connecte au hub, écoute cet événement
   et invoque la méthode du serveur. L'interface ajoute le texte sans l'interpréter
   comme du HTML.
4. Montrer la coupure du serveur : l'interface indique la déconnexion et tente
   de se reconnecter. SignalR utilise WebSockets si possible et peut négocier
   d'autres transports ; il ne remplace pas les API HTTP.

Les messages ne sont pas stockés : un onglet ouvert plus tard ne voit pas
l'historique, et une reconnexion ne récupère pas les messages manqués.
Pour une application réelle, prévoir notamment authentification, autorisation,
limitation des abus et stratégie de persistance ou de rattrapage.
