window.footballSession = (() => {
    async function send(action, credentials) {
        const security = await fetch(new URL("session/antiforgery", document.baseURI), {
            credentials: "same-origin",
            cache: "no-store"
        });

        if (!security.ok) {
            throw new Error("Unable to obtain a security token.");
        }

        const { token } = await security.json();
        const headers = { "X-CSRF-TOKEN": token };
        if (credentials) {
            headers["Content-Type"] = "application/json";
        }

        return fetch(new URL("session/" + action, document.baseURI), {
            method: "POST",
            credentials: "same-origin",
            headers,
            body: credentials ? JSON.stringify(credentials) : undefined
        });
    }

    return {
        async login(credentials) {
            try {
                const response = await send("login", credentials);
                const data = await response.json();
                return { success: response.ok, message: data.message };
            } catch {
                return { success: false, message: "Unable to complete login." };
            }
        },
        async logout() {
            try {
                const response = await send("logout");
                return response.ok || response.status === 401;
            } catch {
                return false;
            }
        }
    };
})();
