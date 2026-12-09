/* Owner: Malak. Live notifications for signed-in users.
   - Connects to /hubs/notifications (Mohamed's hub). The server sends "notify" with { title, body }.
   - Shows a toast through Natalie's window.MediCareUi.toast and refreshes the bell counter.
   - The counter also refreshes on load, every minute, when the tab becomes visible and after a reconnect,
     so it stays right even when live push is off for the user or the connection drops. */
(function () {
  "use strict";

  var bell = document.querySelector("[data-bell]");
  if (!bell) return;                                   // not signed in: nothing to do

  var badge = bell.querySelector("[data-bell-count]");
  var countUrl = bell.getAttribute("data-count-url");
  var current = 0;

  function render(n) {
    current = Math.max(0, n | 0);
    badge.textContent = current > 99 ? "99+" : String(current);
    badge.hidden = current === 0;
    bell.setAttribute("aria-label", current === 0 ? "Notifications" : "Notifications, " + current + " unread");
  }

  function refresh() {
    if (!countUrl) return;
    fetch(countUrl, { credentials: "same-origin", headers: { Accept: "application/json" } })
      .then(function (r) { return r.ok ? r.json() : null; })
      .then(function (d) { if (d && typeof d.count === "number") render(d.count); })
      .catch(function () { /* offline or signed out: keep the last number */ });
  }

  function toast(title, body) {
    var message = body ? title + " \u2014 " + body : title;   // plain text only, the toast uses textContent
    if (window.MediCareUi && typeof window.MediCareUi.toast === "function") {
      window.MediCareUi.toast(message, { tone: "ok", timeout: 7000 });
    }
  }

  refresh();
  window.setInterval(refresh, 60000);
  document.addEventListener("visibilitychange", function () { if (!document.hidden) refresh(); });

  if (!window.signalR) return;                         // CDN blocked: the polling above still keeps the bell right

  var connection = new window.signalR.HubConnectionBuilder()
    .withUrl("/hubs/notifications")
    .withAutomaticReconnect()
    .build();

  connection.on("notify", function (m) {
    if (!m) return;
    toast(String(m.title || "Notification"), m.body ? String(m.body) : "");
    render(current + 1);                               // instant feedback; the refresh below sets the exact number
    refresh();
  });
  connection.onreconnected(refresh);

  connection.start().catch(function () { /* hub unavailable (for example the dev role switcher): polling still works */ });
})();
