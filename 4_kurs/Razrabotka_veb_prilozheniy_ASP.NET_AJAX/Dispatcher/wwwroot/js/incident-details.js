(function () {
    "use strict";

    const form = document.getElementById("comment-form");
    const listEl = document.getElementById("comments-list");
    const inputEl = document.getElementById("comment-input");
    const errorEl = document.getElementById("comment-error");
    const emptyEl = document.getElementById("comments-empty");

    if (!form) {
        return;
    }

    const incidentId = form.getAttribute("data-incident-id");

    const renderedIds = new Set();
    listEl.querySelectorAll("[data-comment-id]").forEach(function (el) {
        renderedIds.add(el.getAttribute("data-comment-id"));
    });
    window.DispatcherComments = renderedIds;

    function renderComment(comment) {
        if (emptyEl) {
            emptyEl.remove();
        }

        const wrapper = document.createElement("div");
        wrapper.className = "mb-3";

        const meta = document.createElement("div");
        meta.className = "small text-muted";

        const author = document.createElement("span");
        author.className = "fw-semibold text-body";
        author.textContent = comment.author;

        const when = document.createElement("span");
        when.textContent = " · " + comment.createdAt;

        meta.appendChild(author);
        meta.appendChild(when);

        const content = document.createElement("div");
        content.className = "comment-content";
        content.textContent = comment.content;

        wrapper.appendChild(meta);
        wrapper.appendChild(content);

        if (comment.id) {
            wrapper.setAttribute("data-comment-id", comment.id);
            renderedIds.add(String(comment.id));
        }

        return wrapper;
    }

    let lastId = null;

    async function refresh(lastKnownId) {
        const result = await window.Dispatcher.ajax(
            "/Incidents/Details/" + encodeURIComponent(incidentId) + "?handler=comments&lastId=" +
            (lastKnownId == null ? "" : encodeURIComponent(lastKnownId)));

        if (!result.ok || !Array.isArray(result.data) || result.data.length === 0) {
            return;
        }

        result.data.forEach(function (comment) {
            if (!renderedIds.has(String(comment.id))) {
                listEl.appendChild(renderComment(comment));
            }
        });
        lastId = result.data[result.data.length - 1].id;
    }

    form.addEventListener("submit", async function (e) {
        e.preventDefault();
        errorEl.textContent = "";

        const content = (inputEl.value || "").trim();
        if (content.length === 0) {
            errorEl.textContent = "Сначала напишите комментарий.";
            return;
        }

        const result = await window.Dispatcher.ajax(
            "/Incidents/Details/" + encodeURIComponent(incidentId) + "?handler=addComment",
            { method: "POST", body: JSON.stringify({ content: content }) });

        if (!result.ok) {
            errorEl.textContent = window.Dispatcher.describeError(result);
            return;
        }

        inputEl.value = "";
        listEl.appendChild(renderComment(result.data));
        lastId = result.data.id;
    });

    const initialComments = listEl.querySelectorAll("[data-comment-id]");
    if (initialComments.length > 0) {
        lastId = initialComments[initialComments.length - 1].getAttribute("data-comment-id");
    }
    refresh(lastId);

    const statusSelect = document.getElementById("status-select");
    const statusError = document.getElementById("status-error");

    if (!statusSelect) {
        return;
    }

    statusSelect.addEventListener("change", async function () {
        statusError.textContent = "";
        const newStatus = statusSelect.value;
        const previous = statusSelect.getAttribute("data-current");

        const result = await window.Dispatcher.ajax(
            "/Incidents/Details/" + encodeURIComponent(incidentId) + "?handler=changeStatus",
            { method: "POST", body: JSON.stringify({ status: newStatus }) });

        if (!result.ok) {
            statusError.textContent = window.Dispatcher.describeError(result);
            statusSelect.value = previous;
            return;
        }

        statusSelect.setAttribute("data-current", newStatus);

        const badge = document.getElementById("status-badge");
        if (badge) {
            const span = document.createElement("span");
            span.className = "badge " + result.data.statusCss;
            span.textContent = result.data.statusText;
            badge.innerHTML = "";
            badge.appendChild(span);
        }

        const resolved = document.getElementById("resolved-cell");
        if (resolved) {
            resolved.textContent = result.data.resolvedAt;
        }
    });
})();
