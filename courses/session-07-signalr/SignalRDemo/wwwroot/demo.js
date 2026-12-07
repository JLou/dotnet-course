const status = document.getElementById("status");
const form = document.getElementById("form");
const message = document.getElementById("message");
const send = document.getElementById("send");
const messages = document.getElementById("messages");

if (typeof signalR === "undefined") {
  status.textContent = "Client SignalR indisponible : vérifiez l'accès au CDN et rechargez la page.";
} else {
  const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/notifications")
    .withAutomaticReconnect()
    .build();

  connection.on("ReceiveNotification", text => {
    const item = document.createElement("li");
    item.textContent = text;
    messages.appendChild(item);
  });

  connection.onreconnecting(() => {
    send.disabled = true;
    status.textContent = "Connexion interrompue. Reconnexion en cours…";
  });
  connection.onreconnected(() => {
    send.disabled = false;
    status.textContent = "Connecté.";
  });
  connection.onclose(() => {
    send.disabled = true;
    status.textContent = "Connexion fermée. Rechargez la page.";
  });

  form.addEventListener("submit", async event => {
    event.preventDefault();
    const text = message.value.trim();
    if (!text) {
      status.textContent = "Saisissez un message.";
      return;
    }
    try {
      await connection.invoke("SendNotification", text);
      message.value = "";
      status.textContent = "Connecté.";
    } catch (error) {
      console.error("Envoi impossible :", error);
      status.textContent = "Envoi impossible. Vérifiez la connexion et réessayez.";
    }
  });

  connection.start()
    .then(() => {
      send.disabled = false;
      status.textContent = "Connecté.";
    })
    .catch(error => {
      console.error("Connexion SignalR impossible :", error);
      status.textContent = "Connexion impossible. Rechargez la page.";
    });
}
