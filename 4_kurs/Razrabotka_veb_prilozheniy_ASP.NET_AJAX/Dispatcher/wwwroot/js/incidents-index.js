(function () {
    "use strict";

    const modalEl = document.getElementById("confirm-delete-modal");
    const modal = modalEl && window.bootstrap ? new bootstrap.Modal(modalEl) : null;
    let pending = null;

    function setConfirmText(text) {
        if (modalEl) {
            document.getElementById("confirm-delete-text").textContent = text;
        }
    }

    function askConfirm(text, onConfirm) {
        if (modal) {
            setConfirmText(text);
            pending = onConfirm;
            modal.show();
            return;
        }

        if (window.confirm(text)) {
            onConfirm();
        }
    }

    if (modal) {
        document.getElementById("confirm-delete-button").addEventListener("click", function () {
            modal.hide();
            if (pending) {
                const callback = pending;
                pending = null;
                callback();
            }
        });
    }

    async function deleteIncident(button) {
        const id = button.getAttribute("data-id");
        const redirect = button.getAttribute("data-redirect");

        button.disabled = true;
        const result = await window.Dispatcher.ajax(
            "/Incidents/Index?handler=delete&id=" + encodeURIComponent(id),
            { method: "POST" });

        if (!result.ok) {
            button.disabled = false;
            alert(window.Dispatcher.describeError(result));
            return;
        }

        if (redirect) {
            window.location.href = redirect;
            return;
        }

        const row = button.closest("tr");
        if (row) {
            row.remove();
        }
        updateBulkState();
    }

    document.addEventListener("click", function (e) {
        const button = e.target.closest(".btn-delete-incident");
        if (!button) {
            return;
        }

        const title = button.getAttribute("data-title") || "";
        askConfirm("Удалить инцидент «" + title + "»? Действие нельзя отменить.", function () {
            deleteIncident(button);
        });
    });

    const checkAll = document.getElementById("select-all");
    const bulkButton = document.getElementById("bulk-delete-button");

    function selectedIds() {
        return Array.prototype.map.call(
            document.querySelectorAll(".js-incident-check:checked"),
            function (el) { return Number(el.getAttribute("data-id")); });
    }

    function updateBulkState() {
        if (!bulkButton) {
            return;
        }
        const ids = selectedIds();
        bulkButton.disabled = ids.length === 0;
        bulkButton.textContent = ids.length > 0
            ? "Удалить выбранные (" + ids.length + ")"
            : "Удалить выбранные";
    }

    if (checkAll) {
        checkAll.addEventListener("change", function () {
            document.querySelectorAll(".js-incident-check").forEach(function (el) {
                el.checked = checkAll.checked;
            });
            updateBulkState();
        });
    }

    document.addEventListener("change", function (e) {
        if (e.target.classList.contains("js-incident-check")) {
            updateBulkState();
        }
    });

    if (bulkButton) {
        bulkButton.addEventListener("click", function () {
            const ids = selectedIds();
            if (ids.length === 0) {
                return;
            }

            askConfirm("Удалить инциденты: " + ids.join(", ") + "? Действие нельзя отменить.",
                async function () {
                    bulkButton.disabled = true;
                    const result = await window.Dispatcher.ajax(
                        "/Incidents/Index?handler=deleteMany",
                        { method: "POST", body: JSON.stringify(ids) });

                    if (!result.ok) {
                        alert(window.Dispatcher.describeError(result));
                        updateBulkState();
                        return;
                    }

                    result.data.deleted.forEach(function (id) {
                        const checkbox = document.querySelector('.js-incident-check[data-id="' + id + '"]');
                        const row = checkbox ? checkbox.closest("tr") : null;
                        if (row) {
                            row.remove();
                        }
                    });

                    if (checkAll) {
                        checkAll.checked = false;
                    }
                    updateBulkState();

                    if (result.data.forbidden.length > 0) {
                        alert("Не удалено, нет прав: " + result.data.forbidden.join(", "));
                    }
                });
        });
    }

    updateBulkState();
})();
