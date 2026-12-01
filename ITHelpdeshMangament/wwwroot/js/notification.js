
(function () {
    "use strict";

    const badge = document.getElementById("notificationBadge");

    if (!badge) {
        return;
    }

    async function refreshUnreadCount() {
        try {
            const response = await fetch("/Notifications/UnreadCount", {
                method: "GET",
                headers: {
                    "Accept": "application/json"
                },
                credentials: "same-origin",
                cache: "no-store"
            });

            if (response.status === 401) {
                badge.classList.add("d-none");
                return;
            }

            if (!response.ok) {
                return;
            }

            const data = await response.json();
            const count = Number(data.unreadCount) || 0;

            badge.textContent = count > 99 ? "99+" : String(count);
            badge.classList.toggle("d-none", count <= 0);
        } catch (error) {
            console.error("Unable to refresh notification count.", error);
        }
    }

    async function startNotificationHub() {
        if (!window.signalR) {
            console.error("SignalR client library is not loaded.");
            return;
        }

        try {
            const configResponse = await fetch(
                "/Notifications/SignalRConfig",
                {
                    method: "GET",
                    credentials: "same-origin",
                    cache: "no-store",
                    headers: {
                        "Accept": "application/json"
                    }
                }
            );

            if (!configResponse.ok) {
                console.error("Unable to retrieve SignalR configuration.");
                return;
            }

            const config = await configResponse.json();

            const connection = new signalR.HubConnectionBuilder()
                .withUrl(config.hubUrl, {
                    accessTokenFactory: () => config.accessToken
                })
                .withAutomaticReconnect()
                .configureLogging(signalR.LogLevel.Information)
                .build();

            connection.on("NotificationReceived", async function (notification) {
                console.log("New notification received:", notification);

                await refreshUnreadCount();

                if (window.location.pathname
                    .toLowerCase()
                    .startsWith("/notifications")) {
                    window.location.reload();
                }
            });

            connection.onreconnecting(function (error) {
                console.warn("SignalR reconnecting.", error);
            });

            connection.onreconnected(function (connectionId) {
                console.log("SignalR reconnected:", connectionId);
                refreshUnreadCount();
            });

            connection.onclose(function (error) {
                console.error("SignalR connection closed.", error);
            });

            await connection.start();

            console.log("SignalR notification connection established.");
        } catch (error) {
            console.error("Unable to connect to notification hub.", error);
        }
    }

    refreshUnreadCount();

    window.refreshNotificationUnreadCount = refreshUnreadCount;

    startNotificationHub();
})();
