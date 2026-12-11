(function () {
    "use strict";

    function getCsrfToken() {
        const meta = document.querySelector('meta[name="csrf-token"]');
        return meta ? meta.getAttribute("content") : "";
    }

    // fetch с CSRF-токеном и JSON-ответом: {ok, status, data}
    async function ajax(url, options) {
        const opts = options || {};
        const headers = new Headers(opts.headers || {});
        headers.set("X-CSRF-TOKEN", getCsrfToken());
        headers.set("Accept", "application/json");
        if (opts.body && !headers.has("Content-Type")) {
            headers.set("Content-Type", "application/json");
        }

        try {
            const response = await fetch(url, {
                method: opts.method || "GET",
                headers: headers,
                body: opts.body,
                credentials: "same-origin"
            });

            let data = null;
            const contentType = response.headers.get("content-type") || "";
            if (contentType.indexOf("application/json") !== -1) {
                data = await response.json();
            } else {
                data = await response.text();
            }

            return { ok: response.ok, status: response.status, data: data, error: null };
        } catch (err) {
            return { ok: false, status: 0, data: null, error: "network" };
        }
    }

    const NETWORK = "\u041d\u0435\u0442 \u0441\u0432\u044f\u0437\u0438 \u0441 \u0441\u0435\u0440\u0432\u0435\u0440\u043e\u043c.";

    function describeError(result) {
        if (result.error === "network") {
            return NETWORK;
        }
        if (result.error) {
            return result.error;
        }
        if (result.status === 401) {
            return "\u0412\u044b \u043d\u0435 \u0430\u0432\u0442\u043e\u0440\u0438\u0437\u043e\u0432\u0430\u043d\u044b. \u0412\u043e\u0439\u0434\u0438\u0442\u0435 \u0437\u0430\u043d\u043e\u0432\u043e.";
        }
        if (result.status === 403) {
            return "\u041d\u0435\u0434\u043e\u0441\u0442\u0430\u0442\u043e\u0447\u043d\u043e \u043f\u0440\u0430\u0432.";
        }
        if (result.status === 400) {
            if (result.data && result.data.errors) {
                const messages = [];
                for (const key in result.data.errors) {
                    messages.push.apply(messages, result.data.errors[key]);
                }
                if (messages.length) {
                    return messages.join(" ");
                }
            }
            if (result.data && typeof result.data === "string" && result.data.length) {
                return result.data;
            }
            if (result.data && result.data.error) {
                return result.data.error;
            }
            return "\u041d\u0435\u043a\u043e\u0440\u0440\u0435\u043a\u0442\u043d\u044b\u0439 \u0437\u0430\u043f\u0440\u043e\u0441.";
        }
        if (result.data && result.data.error) {
            return result.data.error;
        }
        if (result.data && result.data.title) {
            return result.data.title;
        }
        return "\u041e\u0448\u0438\u0431\u043a\u0430 (" + result.status + ").";
    }

    window.Dispatcher = {
        getCsrfToken: getCsrfToken,
        ajax: ajax,
        describeError: describeError
    };
})();
