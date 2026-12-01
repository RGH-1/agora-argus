// Live updates (AA-40): one SignalR connection per open Argus page. The layout loads SignalR only for logged-in users.
if (window.signalR) {
    const connection = new signalR.HubConnectionBuilder().withUrl("/hubs/status").withAutomaticReconnect().build();

    // The status board listens for this and reloads its cards; other pages ignore it.
    const boardChanged = () => document.dispatchEvent(new Event("argus:board-changed"));

    connection.on("BoardChanged", boardChanged);
    connection.on("StatusChanged", change => {
        boardChanged();
        showAlert(change);
    });
    connection.onreconnected(boardChanged); // changes may have been missed while disconnected
    connection.start().catch(error => console.warn("Live updates are off:", error));
}

/** Show the client's health and reason. Down and Degraded stay until closed or replaced. */
function showAlert(change) {
    // The newest alert of a client replaces its older one, so a recovered client doesn't leave a red alert behind.
    for (const old of document.querySelectorAll(`#alerts [data-client="${CSS.escape(change.clientId)}"]`))
        bootstrap.Toast.getOrCreateInstance(old).hide();

    const health = ["Healthy", "Degraded", "Down", "Stopped"].includes(change.status)
        ? change.status.toLowerCase()
        : "unknown";
    const toast = document.createElement("div");
    toast.dataset.client = change.clientId;
    toast.className = `toast incident-toast ${health}`;
    toast.setAttribute("role", "alert");

    const body = document.createElement("div");
    body.className = "toast-body";
    const content = document.createElement("div");
    content.className = "flex-grow-1";

    const heading = document.createElement("div");
    heading.className = "toast-heading";
    const lamp = document.createElement("span");
    lamp.className = `lamp ${health}`;
    lamp.setAttribute("aria-hidden", "true");
    const status = document.createElement("strong");
    status.className = "toast-status";
    status.textContent = change.status;
    const name = document.createElement("span");
    name.textContent = change.name;
    heading.append(lamp, status, name);

    const reason = document.createElement("div");
    reason.textContent = change.reason; // The reason comes from a client app.
    content.append(heading, reason);

    if (change.incidentId) {
        const link = document.createElement("a");
        link.href = `/Incidents/Details/${change.incidentId}`;
        link.className = "d-inline-block mt-1";
        link.textContent = change.incidentResolved ? `Incident #${change.incidentId} resolved` : `View incident #${change.incidentId}`;
        content.append(link);
    }

    const close = document.createElement("button");
    close.type = "button";
    close.className = "btn-close";
    close.dataset.bsDismiss = "toast";
    close.setAttribute("aria-label", "Close");
    body.append(content, close);

    toast.append(body);
    document.getElementById("alerts").append(toast);
    toast.addEventListener("hidden.bs.toast", () => toast.remove());
    new bootstrap.Toast(toast, { autohide: change.status !== "Down" && change.status !== "Degraded" }).show();
}
