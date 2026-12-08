
(function () {
    "use strict";

    const badge = document.getElementById("notificationBadge");

    if (!badge || !window.signalR) {
        if (!window.signalR) {
            console.error("SignalR client library is not loaded.");
        }
        return;
    }

    let connection = null;
    let isStarting = false;
    let isStopped = false;
    let retryTimer = null;
    let initialRetryCount = 0;

    const initialRetryDelays = [0, 2000, 5000, 10000, 30000];
    const reconnectDelays = [0, 2000, 10000, 30000];

    async function fetchSignalRConfig() {
        const response = await fetch(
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

        if (response.status === 401) {
            badge.classList.add("d-none");
            isStopped = true;
            throw new Error("Authentication expired. Please log in again.");
        }

        if (!response.ok) {
            throw new Error(
                `Unable to retrieve SignalR configuration. HTTP ${response.status}`
            );
        }

        const config = await response.json();

        if (!config.accessToken || !config.hubUrl) {
            throw new Error("Invalid SignalR configuration.");
        }

        return config;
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
            const count = Math.max(0, Number(data.unreadCount) || 0);

            badge.textContent = count > 99 ? "99+" : String(count);
            badge.classList.toggle("d-none", count <= 0);
        } catch (error) {
            console.error("Unable to refresh notification count.", error);
        }
    }

    function scheduleInitialRetry() {
        if (isStopped || retryTimer !== null) {
            return;
        }

        if (initialRetryCount >= initialRetryDelays.length) {
            console.error(
                "Notification Hub initial connection retries exhausted."
            );
            initialRetryCount = 0;
        }

        const delay = initialRetryDelays[initialRetryCount++];

        console.warn(
            `Retrying Notification Hub connection in ${delay} ms.`
        );

        retryTimer = setTimeout(async function () {
            retryTimer = null;
            await startNotificationHub();
        }, delay);
    }

    async function startNotificationHub() {
        if (isStopped || isStarting) {
            return;
        }

        if (connection &&
            connection.state !== signalR.HubConnectionState.Disconnected) {
            return;
        }

        isStarting = true;

        try {
            if (!connection) {
                // Retrieve the initial hub URL.
                const config = await fetchSignalRConfig();

                connection = new signalR.HubConnectionBuilder()
                    .withUrl(config.hubUrl, {
                        // Get a fresh JWT every time SignalR requests a token,
                        // including automatic reconnects.
                        accessTokenFactory: async function () {
                            const freshConfig = await fetchSignalRConfig();
                            return freshConfig.accessToken;
                        }
                    })
                    .withAutomaticReconnect(reconnectDelays)
                    .configureLogging(signalR.LogLevel.Warning)
                    .build();

                connection.on(
                    "NotificationReceived",
                    async function (notification) {
                        console.log(
                            "New notification received:",
                            notification
                        );

                        await refreshUnreadCount();

                        if (window.location.pathname
                            .toLowerCase()
                            .startsWith("/notifications")) {
                            window.location.reload();
                        }
                    }
                );

                connection.onreconnecting(function (error) {
                    console.warn("SignalR reconnecting.", error);
                });

                connection.onreconnected(async function (connectionId) {
                    console.log("SignalR reconnected:", connectionId);
                    initialRetryCount = 0;
                    await refreshUnreadCount();
                });

                connection.onclose(function (error) {
                    console.error("SignalR connection closed.", error);

                    if (!isStopped) {
                        scheduleInitialRetry();
                    }
                });
            }

            await connection.start();

            initialRetryCount = 0;

            console.log(
                "SignalR notification connection established."
            );
        } catch (error) {
            console.error(
                "Unable to connect to notification hub.",
                error
            );

            if (!isStopped) {
                scheduleInitialRetry();
            }
        } finally {
            isStarting = false;
        }
    }

    refreshUnreadCount();

    window.refreshNotificationUnreadCount = refreshUnreadCount;

    startNotificationHub();
})();
