(function () {
    "use strict";

    const detailBlock = document.getElementById("comments-block");
    if (!detailBlock || !window.signalR) {
        return;
    }

    const listEl = document.getElementById("comments-list");
    const statusBadge = document.getElementById("status-badge");
    const form = document.getElementById("comment-form");
    const incidentId = form.getAttribute("data-incident-id");
    const serviceId = Number(detailBlock.getAttribute("data-service-id"));

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/incidents")
        .withAutomaticReconnect()
        .build();

    function appendComment(payload) {
        const empty = document.getElementById("comments-empty");
        if (empty) {
            empty.remove();
        }

        const wrapper = document.createElement("div");
        wrapper.className = "mb-3";

        const meta = document.createElement("div");
        meta.className = "small text-muted";
        const author = document.createElement("span");
        author.className = "fw-semibold text-body";
        author.textContent = payload.author;
        const when = document.createElement("span");
        when.textContent = " · " + payload.createdAt;
        meta.appendChild(author);
        meta.appendChild(when);

        const content = document.createElement("div");
        content.className = "comment-content";
        content.textContent = payload.content;

        wrapper.appendChild(meta);
        wrapper.appendChild(content);

        if (payload.commentId) {
            wrapper.setAttribute("data-comment-id", payload.commentId);
        }

        listEl.appendChild(wrapper);
    }

    connection.on("CommentAdded", function (payload) {
        if (String(payload.incidentId) !== String(incidentId)) {
            return;
        }

        const known = window.DispatcherComments;
        if (known && known.has(String(payload.commentId))) {
            return;
        }

        appendComment(payload);
        if (known) {
            known.add(String(payload.commentId));
        }
    });

    connection.on("StatusChanged", function (payload) {
        if (String(payload.id) !== String(incidentId)) {
            return;
        }

        if (statusBadge) {
            const span = document.createElement("span");
            span.className = "badge " + payload.statusCss;
            span.textContent = payload.statusText;
            statusBadge.innerHTML = "";
            statusBadge.appendChild(span);
        }

        const select = document.getElementById("status-select");
        if (select) {
            select.value = payload.status;
            select.setAttribute("data-current", payload.status);
        }
    });

    function join() {
        return connection.invoke("JoinServiceGroup", serviceId);
    }

    connection.onreconnected(join);

    connection.start()
        .then(join)
        .catch(function (err) {
            console.warn("SignalR на странице инцидента: " + err.message);
        });
})();
