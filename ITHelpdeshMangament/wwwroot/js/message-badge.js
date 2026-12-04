(() => {
    "use strict";

    const messageLink = document.querySelector(
        'a[aria-label="Messages"][data-unread-count-url]'
    );

    if (!messageLink || !window.signalR) {
        return;
    }

    const badge = document.getElementById("messageBadge");

    if (!badge) {
        return;
    }

    const countUrl = messageLink.dataset.unreadCountUrl;
    const configUrl = messageLink.dataset.signalrConfigUrl;

    let connection = null;
    let refreshInProgress = false;

    function updateBadge(count) {
        const unreadCount = Math.max(0, Number(count) || 0);

        if (unreadCount === 0) {
            badge.textContent = "";
            badge.classList.add("d-none");
            messageLink.setAttribute("aria-label", "Messages");
            return;
        }

        badge.textContent = unreadCount > 99
            ? "99+"
            : String(unreadCount);

        badge.classList.remove("d-none");
        messageLink.setAttribute(
            "aria-label",
            `Messages, ${unreadCount} unread`
        );
    }

    async function refreshUnreadCount() {
        if (refreshInProgress) {
            return;
        }

        refreshInProgress = true;

        try {
            const response = await fetch(countUrl, {
                method: "GET",
                credentials: "same-origin",
                headers: {
                    "Accept": "application/json"
                },
                cache: "no-store"
            });

            if (response.status === 401 || response.status === 403) {
                updateBadge(0);
                return;
            }

            if (!response.ok) {
                throw new Error("Unable to load unread message count.");
            }

            const data = await response.json();
            updateBadge(data.unreadCount);
        } catch (error) {
            console.error("Message badge:", error);
        } finally {
            refreshInProgress = false;
        }
    }

    async function connectSignalR() {
        try {
            const configResponse = await fetch(configUrl, {
                credentials: "same-origin",
                cache: "no-store"
            });

            if (!configResponse.ok) {
                throw new Error("Unable to load chat configuration.");
            }

            const config = await configResponse.json();

            connection = new signalR.HubConnectionBuilder()
                .withUrl(config.hubUrl, {
                    accessTokenFactory: () => config.accessToken
                })
                .withAutomaticReconnect()
                .build();

            connection.on("NewMessageNotification", () => {
                refreshUnreadCount();
            });

            connection.onreconnected(() => {
                refreshUnreadCount();
            });

            await connection.start();

        } catch (error) {
            console.error("Message SignalR connection:", error);
        }
    }

    refreshUnreadCount();
    connectSignalR();

    // Recheck when the user returns to this browser tab.
    document.addEventListener("visibilitychange", () => {
        if (!document.hidden) {
            refreshUnreadCount();
        }
    });
})();
