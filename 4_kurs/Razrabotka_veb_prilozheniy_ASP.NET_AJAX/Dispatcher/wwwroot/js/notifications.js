(function () {
    "use strict";

    const buttons = document.querySelectorAll(".btn-mark-read");
    if (buttons.length === 0) {
        return;
    }

    document.getElementById("notifications-list").addEventListener("click", async function (e) {
        const button = e.target.closest(".btn-mark-read");
        if (!button) {
            return;
        }

        const id = button.getAttribute("data-id");
        button.disabled = true;

        const result = await window.Dispatcher.ajax(
            "/Notifications/Index?handler=markRead&id=" + encodeURIComponent(id),
            { method: "POST" });

        if (!result.ok) {
            button.disabled = false;
            alert(window.Dispatcher.describeError(result));
            return;
        }

        const item = button.closest("li");
        const badge = item.querySelector(".js-unread-badge");
        if (badge) {
            badge.textContent = "прочитано";
            badge.className = "badge js-unread-badge bg-light text-dark border";
        }
        button.remove();
    });
})();
