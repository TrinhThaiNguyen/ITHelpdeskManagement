(() => {
    "use strict";

    const page = document.getElementById("chatPage");

    if (!page) return;

    const currentUserId = (page.dataset.currentUserId || "").toLowerCase();
    const conversationId = page.dataset.conversationId;
    const signalRConfigUrl = page.dataset.signalrConfigUrl;
    const searchUrl = page.dataset.searchUrl;
    const startConversationUrl = page.dataset.startConversationUrl;
    const loadMessagesUrl = page.dataset.loadMessagesUrl;
    const sendMessageUrl = page.dataset.sendMessageUrl;

    const messagesContainer = document.getElementById("chatMessages");
    const messageForm = document.getElementById("chatMessageForm");
    const messageInput = document.getElementById("chatMessageInput");
    const sendButton = document.getElementById("sendMessageButton");
    const searchInput = document.getElementById("userSearchInput");
    const searchResults = document.getElementById("userSearchResults");
    const conversationList = document.getElementById("conversationList");
    const olderButton = document.getElementById("loadOlderMessages");

    const token =
        document.querySelector("#chatAntiForgeryForm input[name='__RequestVerificationToken']")
            ?.value ||
        document.querySelector("#chatMessageForm input[name='__RequestVerificationToken']")
            ?.value;

    let connection = null;
    let searchTimeout = null;
    let isLoadingOlder = false;

    function getValue(object, camelName, pascalName) {
        return object?.[camelName] ?? object?.[pascalName];
    }

    function formatTime(value) {
        if (!value) return "";

        const date = new Date(value);

        if (Number.isNaN(date.getTime())) return "";

        return date.toLocaleTimeString([], {
            hour: "2-digit",
            minute: "2-digit",
            hour12: false
        });
    }

    function getErrorMessage(data, fallback) {
        return data?.message || data?.Message || fallback;
    }

    async function readResponse(response) {
        const contentType = response.headers.get("content-type") || "";

        if (contentType.includes("application/json")) {
            return await response.json();
        }

        return null;
    }

    function createMessageElement(message) {
        const id = getValue(message, "id", "Id");
        const senderId = (
            getValue(message, "senderId", "SenderId") || ""
        ).toLowerCase();

        const senderName =
            getValue(message, "senderName", "SenderName") || "User";

        const content =
            getValue(message, "content", "Content") || "";

        const sentAt = getValue(message, "sentAt", "SentAt");
        const isDeleted = Boolean(
            getValue(message, "isDeleted", "IsDeleted")
        );

        const isMine = senderId === currentUserId;

        const row = document.createElement("div");
        row.className = `chat-message-row ${isMine ? "mine" : "theirs"}`;

        if (id) {
            row.dataset.messageId = id;
        }

        const wrapper = document.createElement("div");
        wrapper.className = "chat-message-content";

        if (!isMine) {
            const sender = document.createElement("span");
            sender.className = "chat-sender-name";
            sender.textContent = senderName;
            wrapper.appendChild(sender);
        }

        const bubble = document.createElement("div");
        bubble.className = "chat-bubble";

        if (isDeleted) {
            const deleted = document.createElement("em");
            deleted.textContent = "This message was deleted.";
            bubble.appendChild(deleted);
        } else {
            bubble.textContent = content;
        }

        const time = document.createElement("time");
        time.className = "chat-message-time";
        time.textContent = formatTime(sentAt);

        wrapper.appendChild(bubble);
        wrapper.appendChild(time);
        row.appendChild(wrapper);

        return row;
    }

    function messageExists(id) {
        if (!id || !messagesContainer) return false;

        return Array.from(
            messagesContainer.querySelectorAll("[data-message-id]")
        ).some(element => element.dataset.messageId === String(id));
    }

    function removeEmptyMessage() {
        messagesContainer
            ?.querySelector(".chat-message-empty")
            ?.remove();
    }

    function appendMessage(message) {
        if (!messagesContainer) return;

        const id = getValue(message, "id", "Id");

        if (messageExists(id)) return;

        removeEmptyMessage();

        messagesContainer.appendChild(createMessageElement(message));
        messagesContainer.scrollTop = messagesContainer.scrollHeight;
    }

    function prependMessages(items) {
        if (!messagesContainer || !Array.isArray(items)) return;

        removeEmptyMessage();

        const fragment = document.createDocumentFragment();

        items.forEach(message => {
            const id = getValue(message, "id", "Id");

            if (!messageExists(id)) {
                fragment.appendChild(createMessageElement(message));
            }
        });

        const firstMessage = messagesContainer.querySelector(
            ".chat-message-row"
        );

        if (firstMessage) {
            messagesContainer.insertBefore(fragment, firstMessage);
        } else {
            messagesContainer.appendChild(fragment);
        }
    }

    function updateConversationPreview(message) {
        if (!conversationList) return;

        const senderId = (
            getValue(message, "senderId", "SenderId") || ""
        ).toLowerCase();

        const content =
            getValue(message, "content", "Content") || "";

        const sentAt = getValue(message, "sentAt", "SentAt");

        const conversationLink = Array.from(
            conversationList.querySelectorAll(".chat-conversation")
        ).find(link => {
            const url = new URL(link.href, window.location.origin);
            return url.searchParams.get("conversationId") === conversationId;
        });

        if (conversationLink) {
            const preview = conversationLink.querySelector(
                ".chat-conversation-bottom > span"
            );

            if (preview) {
                preview.textContent =
                    senderId === currentUserId
                        ? `You: ${content}`
                        : content;
            }

            const time = conversationLink.querySelector(
                ".chat-conversation-top time"
            );

            if (time) {
                time.textContent = formatTime(sentAt);
            }
        }
    }

    function updateUnreadCount(message) {
        if (!conversationList) return;

        const incomingConversationId = getValue(
            message,
            "conversationId",
            "ConversationId"
        );

        const incomingSenderId = (
            getValue(message, "senderId", "SenderId") || ""
        ).toLowerCase();

        if (
            !incomingConversationId ||
            incomingConversationId.toLowerCase() ===
                (conversationId || "").toLowerCase() ||
            incomingSenderId === currentUserId
        ) {
            return;
        }

        const link = Array.from(
            conversationList.querySelectorAll(".chat-conversation")
        ).find(item => {
            const url = new URL(item.href, window.location.origin);

            return (
                url.searchParams.get("conversationId") ===
                incomingConversationId
            );
        });

        if (!link) return;

        const bottom = link.querySelector(".chat-conversation-bottom");

        if (!bottom) return;

        let badge = bottom.querySelector(".chat-unread");

        if (!badge) {
            badge = document.createElement("span");
            badge.className = "chat-unread";
            bottom.appendChild(badge);
        }

        const currentCount = parseInt(
            badge.textContent.replace("+", ""),
            10
        ) || 0;

        const nextCount = currentCount + 1;
        badge.textContent = nextCount > 99 ? "99+" : String(nextCount);
    }

    async function handleReceiveMessage(message) {
        if (!message) return;

        const incomingConversationId = getValue(
            message,
            "conversationId",
            "ConversationId"
        );

        if (!incomingConversationId) return;

        if (
            conversationId &&
            incomingConversationId.toLowerCase() ===
                conversationId.toLowerCase()
        ) {
            appendMessage(message);
            updateConversationPreview(message);
        } else {
            updateUnreadCount(message);
        }
    }

    async function connectSignalR() {
        if (!conversationId || !signalRConfigUrl) return;

        if (!window.signalR) {
            console.error("SignalR client library is not loaded.");
            return;
        }

        try {
            const response = await fetch(signalRConfigUrl, {
                credentials: "same-origin"
            });

            const config = await readResponse(response);

            if (!response.ok) {
                throw new Error(
                    getErrorMessage(config, "Unable to load chat configuration.")
                );
            }

            connection = new signalR.HubConnectionBuilder()
                .withUrl(config.hubUrl, {
                    accessTokenFactory: () => config.accessToken
                })
                .withAutomaticReconnect()
                .build();

            connection.on("ReceiveMessage", handleReceiveMessage);

            connection.onreconnected(async () => {
                try {
                    await connection.invoke(
                        "JoinConversation",
                        conversationId
                    );
                } catch (error) {
                    console.error("Unable to rejoin conversation:", error);
                }
            });

            await connection.start();

            await connection.invoke(
                "JoinConversation",
                conversationId
            );

            console.info("Chat SignalR connected.");
        } catch (error) {
            console.error("Chat SignalR connection failed:", error);
        }
    }

    async function sendMessage(event) {
        event.preventDefault();

        if (!messageForm || !messageInput || !sendButton) return;

        const content = messageInput.value.trim();

        if (!content) return;

        if (content.length > 4000) {
            alert("Message cannot exceed 4000 characters.");
            return;
        }

        const formData = new FormData(messageForm);
        formData.set("conversationId", conversationId);
        formData.set("content", content);

        sendButton.disabled = true;

        try {
            const response = await fetch(sendMessageUrl, {
                method: "POST",
                body: formData,
                credentials: "same-origin"
            });

            const data = await readResponse(response);

            if (!response.ok) {
                throw new Error(
                    getErrorMessage(data, "Unable to send message.")
                );
            }

            messageInput.value = "";
            messageInput.focus();
        } catch (error) {
            alert(error.message || "Unable to send message.");
        } finally {
            sendButton.disabled = false;
        }
    }

    async function loadOlderMessages() {
        if (
            !messagesContainer ||
            isLoadingOlder ||
            messagesContainer.dataset.hasOlder !== "true"
        ) {
            return;
        }

        isLoadingOlder = true;

        const button = document.getElementById("loadOlderMessages");

        if (button) {
            button.disabled = true;
            button.textContent = "Loading...";
        }

        const oldHeight = messagesContainer.scrollHeight;
        const oldTop = messagesContainer.scrollTop;

        const nextPage =
            (parseInt(messagesContainer.dataset.pageNumber, 10) || 1) + 1;

        try {
            const url = new URL(loadMessagesUrl, window.location.origin);

            url.searchParams.set("conversationId", conversationId);
            url.searchParams.set("pageNumber", nextPage);

            const response = await fetch(url, {
                credentials: "same-origin"
            });

            const data = await readResponse(response);

            if (!response.ok) {
                throw new Error(
                    getErrorMessage(data, "Unable to load older messages.")
                );
            }

            const items = data.items || data.Items || [];

            prependMessages(items);

            messagesContainer.dataset.pageNumber =
                data.pageNumber ?? data.PageNumber ?? nextPage;

            messagesContainer.dataset.totalPages =
                data.totalPages ?? data.TotalPages ?? 0;

            const hasOlder =
                data.hasOlderMessages ?? data.HasOlderMessages ?? false;

            messagesContainer.dataset.hasOlder =
                String(Boolean(hasOlder));

            if (!hasOlder) {
                document.getElementById("loadOlderMessages")
                    ?.parentElement
                    ?.remove();
            }

            messagesContainer.scrollTop =
                messagesContainer.scrollHeight - oldHeight + oldTop;
        } catch (error) {
            alert(error.message || "Unable to load older messages.");
        } finally {
            isLoadingOlder = false;

            const currentButton = document.getElementById(
                "loadOlderMessages"
            );

            if (currentButton) {
                currentButton.disabled = false;
                currentButton.textContent = "Load older messages";
            }
        }
    }

    function createSearchResult(user) {
        const userId = getValue(user, "userId", "UserId");
        const displayName =
            getValue(user, "displayName", "DisplayName") || "User";

        const email = getValue(user, "email", "Email") || "";

        const form = document.createElement("form");
        form.method = "post";
        form.action = startConversationUrl;
        form.className = "chat-search-result";

        const recipientInput = document.createElement("input");
        recipientInput.type = "hidden";
        recipientInput.name = "recipientId";
        recipientInput.value = userId;

        const tokenInput = document.createElement("input");
        tokenInput.type = "hidden";
        tokenInput.name = "__RequestVerificationToken";
        tokenInput.value = token || "";

        const button = document.createElement("button");
        button.type = "submit";
        button.className = "chat-search-result-button";

        const name = document.createElement("strong");
        name.textContent = displayName;

        const emailElement = document.createElement("span");
        emailElement.textContent = email;

        button.appendChild(name);
        button.appendChild(emailElement);

        form.appendChild(recipientInput);
        form.appendChild(tokenInput);
        form.appendChild(button);

        return form;
    }

    async function searchUsers() {
        if (!searchInput || !searchResults || !searchUrl) return;

        const term = searchInput.value.trim();

        searchResults.replaceChildren();

        if (!term) {
            searchResults.hidden = true;
            return;
        }

        if (term.length < 2) {
            searchResults.hidden = false;

            const hint = document.createElement("p");
            hint.textContent = "Enter at least 2 characters.";
            searchResults.appendChild(hint);
            return;
        }

        searchResults.hidden = false;

        const loading = document.createElement("p");
        loading.textContent = "Searching...";
        searchResults.appendChild(loading);

        try {
            const url = new URL(searchUrl, window.location.origin);
            url.searchParams.set("searchTerm", term);

            const response = await fetch(url, {
                credentials: "same-origin"
            });

            const data = await readResponse(response);

            if (!response.ok) {
                throw new Error(
                    getErrorMessage(data, "Unable to search users.")
                );
            }

            const users = Array.isArray(data)
                ? data
                : data.items || data.Items || [];

            searchResults.replaceChildren();

            if (users.length === 0) {
                const empty = document.createElement("p");
                empty.textContent = "No users found.";
                searchResults.appendChild(empty);
                return;
            }

            users.forEach(user => {
                const userId = getValue(user, "userId", "UserId");

                if (!userId) return;

                searchResults.appendChild(createSearchResult(user));
            });
        } catch (error) {
            searchResults.replaceChildren();

            const errorElement = document.createElement("p");
            errorElement.textContent =
                error.message || "Unable to search users.";

            searchResults.appendChild(errorElement);
        }
    }

    if (messageForm) {
        messageForm.addEventListener("submit", sendMessage);
    }

    if (messageInput) {
        messageInput.addEventListener("keydown", event => {
            if (
                event.key === "Enter" &&
                !event.shiftKey &&
                !event.isComposing
            ) {
                event.preventDefault();
                messageForm?.requestSubmit();
            }
        });
    }

    if (searchInput) {
        searchInput.addEventListener("input", () => {
            clearTimeout(searchTimeout);
            searchTimeout = setTimeout(searchUsers, 350);
        });
    }

    if (olderButton) {
        olderButton.addEventListener("click", loadOlderMessages);
    }

    if (messagesContainer) {
        messagesContainer.scrollTop = messagesContainer.scrollHeight;
    }

    connectSignalR();
})();
