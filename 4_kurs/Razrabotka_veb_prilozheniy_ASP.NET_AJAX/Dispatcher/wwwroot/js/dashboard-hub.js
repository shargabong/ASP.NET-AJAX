(function () {
    "use strict";

    const logEl = document.getElementById("event-log");
    if (!logEl || !window.signalR) {
        return;
    }

    const emptyEl = document.getElementById("event-log-empty");

    const seen = new Set();

    function log(message, key) {
        if (key) {
            if (seen.has(key)) {
                return;
            }
            seen.add(key);
        }

        if (emptyEl) {
            emptyEl.remove();
        }

        const item = document.createElement("div");
        item.className = "event-log-item";

        const time = document.createElement("span");
        time.className = "event-log-time";
        time.textContent = new Date().toLocaleTimeString("ru-RU");

        const text = document.createElement("span");
        text.textContent = message;

        item.appendChild(time);
        item.appendChild(text);
        logEl.prepend(item);
    }

    let refreshTimer = null;

    async function refreshSummary() {
        const result = await window.Dispatcher.ajax("/Incidents/Index?handler=summary");
        if (!result.ok || !result.data) {
            return;
        }

        const data = result.data;

        document.querySelectorAll("[data-summary]").forEach(function (el) {
            const key = el.getAttribute("data-summary");
            if (data[key] !== undefined) {
                el.textContent = data[key];
            }
        });

        const tbody = document.querySelector("#recent-incidents tbody");
        const empty = document.getElementById("recent-empty");
        if (!tbody || !Array.isArray(data.recent)) {
            return;
        }

        tbody.innerHTML = "";
        data.recent.forEach(function (incident) {
            const row = document.createElement("tr");

            const titleCell = document.createElement("td");
            const link = document.createElement("a");
            link.className = "fw-semibold";
            link.href = "/Incidents/Details/" + incident.id;
            link.textContent = incident.title;
            const author = document.createElement("div");
            author.className = "small text-muted";
            author.textContent = incident.author || "";
            titleCell.appendChild(link);
            titleCell.appendChild(author);

            const serviceCell = document.createElement("td");
            serviceCell.className = "text-nowrap";
            serviceCell.textContent = incident.service || "";

            const statusCell = document.createElement("td");
            statusCell.className = "text-nowrap";
            const priorityBadge = document.createElement("span");
            priorityBadge.className = "badge " + incident.priorityCss;
            priorityBadge.textContent = incident.priorityText;
            const statusBadge = document.createElement("span");
            statusBadge.className = "badge ms-1 " + incident.statusCss;
            statusBadge.textContent = incident.statusText;
            statusCell.appendChild(priorityBadge);
            statusCell.appendChild(statusBadge);

            const whenCell = document.createElement("td");
            whenCell.className = "small text-muted text-nowrap";
            whenCell.textContent = incident.when;

            row.appendChild(titleCell);
            row.appendChild(serviceCell);
            row.appendChild(statusCell);
            row.appendChild(whenCell);
            tbody.appendChild(row);
        });

        if (empty) {
            empty.classList.toggle("d-none", data.recent.length > 0);
        }
    }

    function scheduleRefresh() {
        if (refreshTimer) {
            return;
        }
        refreshTimer = window.setTimeout(function () {
            refreshTimer = null;
            refreshSummary();
        }, 300);
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/incidents")
        .withAutomaticReconnect()
        .build();

    connection.on("IncidentCreated", function (payload) {
        log("Новый инцидент: " + payload.title + " (" + (payload.serviceName || "без сервиса") + ")",
            "created:" + payload.id);
        scheduleRefresh();
    });

    connection.on("DashboardDirty", scheduleRefresh);

    connection.on("StatusChanged", function (payload) {
        log("Инцидент #" + payload.id + " сменил статус на " + payload.statusText,
            "status:" + payload.id + ":" + payload.status);
        scheduleRefresh();
    });

    connection.on("CommentAdded", function (payload) {
        log("Комментарий от " + payload.author + " к #" + payload.incidentId,
            "comment:" + payload.incidentId + ":" + payload.commentId);
    });

    connection.on("UserOnline", function (payload) {
        log(payload.user + " на связи");
    });

    connection.on("UserOffline", function (payload) {
        log(payload.user + " отключился");
    });

    connection.on("CriticalReminder", function (payload) {
        log("Напоминание: " + payload.count + " критичных инцидентов без движения");
    });

    connection.onreconnecting(function () {
        log("Связь потеряна, переподключаемся...");
    });

    connection.onreconnected(function () {
        log("Связь восстановлена.");
        scheduleRefresh();
    });

    connection.onclose(function () {
        log("Соединение закрыто.");
    });

    connection.start()
        .then(function () {
            log("Подписка на события активна.");
        })
        .catch(function (err) {
            log("Не удалось подключиться к хабу: " + err.message);
        });
})();
