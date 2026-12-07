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
    const editMessageUrl = page.dataset.editMessageUrl;
    const deleteMessageUrl = page.dataset.deleteMessageUrl;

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
    let typingTimeout = null;
    let isTyping = false;
    let remoteTypingTimeout = null;


    function showTypingIndicator() {
        const indicator = document.getElementById("chatTypingIndicator");

        if (!indicator) return;

        indicator.hidden = false;
    }

    function hideTypingIndicator() {
        const indicator = document.getElementById("chatTypingIndicator");

        if (!indicator) return;

        indicator.hidden = true;
    }

    function handleUserTyping(payload) {
        if (!payload) return;

        const incomingConversationId = getValue(
            payload,
            "conversationId",
            "ConversationId"
        );

        const senderId = (
            getValue(payload, "userId", "UserId") || ""
        ).toLowerCase();

        if (
            !incomingConversationId ||
            incomingConversationId.toLowerCase() !==
            (conversationId || "").toLowerCase()
        ) {
            return;
        }

        if (!senderId || senderId === currentUserId) return;

        showTypingIndicator();

        clearTimeout(remoteTypingTimeout);

        remoteTypingTimeout = setTimeout(() => {
            hideTypingIndicator();
        }, 5000);
    }

    function handleUserStoppedTyping(payload) {
        if (!payload) return;

        const incomingConversationId = getValue(
            payload,
            "conversationId",
            "ConversationId"
        );

        const senderId = (
            getValue(payload, "userId", "UserId") || ""
        ).toLowerCase();

        if (
            !incomingConversationId ||
            incomingConversationId.toLowerCase() !==
            (conversationId || "").toLowerCase()
        ) {
            return;
        }

        if (!senderId || senderId === currentUserId) return;

        clearTimeout(remoteTypingTimeout);
        hideTypingIndicator();
    }

    async function startTyping() {
        if (!connection || !conversationId || isTyping) return;

        if (connection.state !== signalR.HubConnectionState.Connected) {
            return;
        }

        isTyping = true;

        try {
            await connection.invoke("StartTyping", conversationId);
        } catch (error) {
            isTyping = false;
            console.error("Unable to send typing event:", error);
        }
    }

    async function stopTyping() {

        if (!isTyping) return;

        isTyping = false;

        if (
            !connection ||
            connection.state !== signalR.HubConnectionState.Connected
        ) {
            return;
        }

        try {
            await connection.invoke("StopTyping", conversationId);
        } catch (error) {
            console.error("Unable to send stop typing event:", error);
        }
    }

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


    function updateUserPresence(userId, isOnline) {
        if (!userId) return;

        const normalizedId = userId.toLowerCase();

        // Update all conversation avatars belonging to this user.
        document.querySelectorAll(".chat-presence-dot").forEach(dot => {
            if (
                (dot.dataset.presenceUserId || "").toLowerCase() !== normalizedId
            ) {
                return;
            }

            dot.classList.toggle("online", isOnline);
            dot.classList.toggle("offline", !isOnline);
            dot.title = isOnline ? "Online" : "Offline";
        });

        // Update the currently selected conversation.
        const selectedUserInfo = document.querySelector(
            ".chat-main-user-info[data-presence-user-id]"
        );

        if (
            selectedUserInfo &&
            (selectedUserInfo.dataset.presenceUserId || "").toLowerCase() === normalizedId
        ) {
            const status = document.getElementById("selectedUserPresence");

            if (status) {
                status.textContent = isOnline ? "Online" : "Offline";
                status.classList.toggle("online", isOnline);
                status.classList.toggle("offline", !isOnline);
            }
        }
    }

    function syncOnlineUsers(userIds) {
        if (!Array.isArray(userIds)) return;

        // Default all known contacts to offline.
        document.querySelectorAll(".chat-presence-dot").forEach(dot => {
            dot.classList.remove("online");
            dot.classList.add("offline");
            dot.title = "Offline";
        });

        const selectedStatus = document.getElementById("selectedUserPresence");

        if (selectedStatus) {
            selectedStatus.textContent = "Offline";
            selectedStatus.classList.remove("online");
            selectedStatus.classList.add("offline");
        }

        userIds.forEach(userId => {
            updateUserPresence(userId, true);
        });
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

        const editedAt = getValue(message, "editedAt", "EditedAt");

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

        if (isMine && !isDeleted) {
            const deliveredAt = getValue(
                message,
                "deliveredAt",
                "DeliveredAt"
            );

            const readAt = getValue(
                message,
                "readAt",
                "ReadAt"
            );

            const status = document.createElement("span");
            status.className = "chat-message-status";
            status.dataset.messageStatus = id;

            status.textContent = readAt
                ? "Seen"
                : deliveredAt
                    ? "Delivered"
                    : "Sent";

            wrapper.appendChild(status);
        }

        wrapper.appendChild(bubble);

        if (isMine && !isDeleted) {
            const actions = document.createElement("div");
            actions.className = "chat-message-actions";

            const editButton = document.createElement("button");
            editButton.type = "button";
            editButton.className = "chat-edit-button";
            editButton.dataset.messageId = id;
            editButton.textContent = "Edit";

            const deleteButton = document.createElement("button");
            deleteButton.type = "button";
            deleteButton.className = "chat-delete-button";
            deleteButton.dataset.messageId = id;
            deleteButton.textContent = "Delete";

            actions.appendChild(editButton);
            actions.appendChild(deleteButton);
            wrapper.appendChild(actions);
        }

        if (editedAt && !isDeleted) {
            const edited = document.createElement("span");
            edited.className = "chat-message-edited";
            edited.textContent = "Edited";
            wrapper.appendChild(edited);
        }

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

    function getMessageRow(messageId) {
        if (!messagesContainer || !messageId) return null;

        return Array.from(
            messagesContainer.querySelectorAll(".chat-message-row")
        ).find(row => row.dataset.messageId === String(messageId));
    }

    function handleMessageDelivered(payload) {
        if (!payload) return;

        const messageId = getValue(
            payload,
            "messageId",
            "MessageId"
        );

        const incomingConversationId = getValue(
            payload,
            "conversationId",
            "ConversationId"
        );

        if (!messageId || !incomingConversationId) return;

        if (
            !conversationId ||
            incomingConversationId.toLowerCase() !==
            conversationId.toLowerCase()
        ) {
            return;
        }

        const row = getMessageRow(messageId);

        if (!row || !row.classList.contains("mine")) return;

        const status = row.querySelector("[data-message-status]");

        if (status && status.textContent !== "Seen") {
            status.textContent = "Delivered";
        }
    }

    function handleMessageSeen(payload) {
        if (!payload) return;

        const messageId = getValue(
            payload,
            "messageId",
            "MessageId"
        );

        const incomingConversationId = getValue(
            payload,
            "conversationId",
            "ConversationId"
        );

        if (!messageId || !incomingConversationId) return;

        if (
            !conversationId ||
            incomingConversationId.toLowerCase() !==
            conversationId.toLowerCase()
        ) {
            return;
        }

        const row = getMessageRow(messageId);

        if (!row || !row.classList.contains("mine")) return;

        const status = row.querySelector("[data-message-status]");

        if (status) {
            status.textContent = "Seen";
        }
    }

    function updateMessageInDom(message) {
        if (!message) return;

        const messageId = getValue(message, "id", "Id");
        const row = getMessageRow(messageId);

        if (!row) return;

        const content =
            getValue(message, "content", "Content") || "";

        const editedAt = getValue(message, "editedAt", "EditedAt");

        const isDeleted = Boolean(
            getValue(message, "isDeleted", "IsDeleted")
        );

        let bubble = row.querySelector(".chat-bubble");
        const editForm = row.querySelector(".chat-edit-form");

        if (!bubble && editForm) {
            bubble = document.createElement("div");
            bubble.className = "chat-bubble";
            editForm.replaceWith(bubble);
        }

        if (!bubble) return;

        bubble.replaceChildren();

        if (isDeleted) {
            const deleted = document.createElement("em");
            deleted.textContent = "This message was deleted.";
            bubble.appendChild(deleted);
        } else {
            bubble.textContent = content;
        }

        row.querySelector(".chat-edit-form")?.remove();

        const actions = row.querySelector(".chat-message-actions");

        if (isDeleted) {
            actions?.remove();
        } else if (!actions) {
            const wrapper = row.querySelector(".chat-message-content");

            if (wrapper && row.classList.contains("mine")) {
                const newActions = document.createElement("div");
                newActions.className = "chat-message-actions";

                const editButton = document.createElement("button");
                editButton.type = "button";
                editButton.className = "chat-edit-button";
                editButton.dataset.messageId = messageId;
                editButton.textContent = "Edit";

                const deleteButton = document.createElement("button");
                deleteButton.type = "button";
                deleteButton.className = "chat-delete-button";
                deleteButton.dataset.messageId = messageId;
                deleteButton.textContent = "Delete";

                newActions.appendChild(editButton);
                newActions.appendChild(deleteButton);
                bubble.after(newActions);
            }
        }

        let editedLabel = row.querySelector(".chat-message-edited");

        if (editedAt && !isDeleted) {
            if (!editedLabel) {
                editedLabel = document.createElement("span");
                editedLabel.className = "chat-message-edited";

                const time = row.querySelector(".chat-message-time");
                time?.before(editedLabel);
            }

            editedLabel.textContent = "Edited";
        } else {
            editedLabel?.remove();
        }

        if (!isDeleted) {
            const sentAt = getValue(message, "sentAt", "SentAt");
            const time = row.querySelector(".chat-message-time");

            if (time && sentAt) {
                time.textContent = formatTime(sentAt);
            }
        }
    }

    async function editMessage(messageId) {
        const row = getMessageRow(messageId);

        if (!row) return;

        const bubble = row.querySelector(".chat-bubble");

        if (!bubble || row.querySelector(".chat-edit-form")) return;

        const originalContent = bubble.textContent.trim();

        const form = document.createElement("div");
        form.className = "chat-edit-form";

        const textarea = document.createElement("textarea");
        textarea.className = "chat-edit-input";
        textarea.maxLength = 4000;
        textarea.value = originalContent;
        textarea.rows = 3;

        const saveButton = document.createElement("button");
        saveButton.type = "button";
        saveButton.className = "chat-edit-save";
        saveButton.textContent = "Save";

        const cancelButton = document.createElement("button");
        cancelButton.type = "button";
        cancelButton.className = "chat-edit-cancel";
        cancelButton.textContent = "Cancel";

        form.appendChild(textarea);
        form.appendChild(saveButton);
        form.appendChild(cancelButton);

        bubble.replaceWith(form);

        textarea.focus();
        textarea.setSelectionRange(
            textarea.value.length,
            textarea.value.length
        );

        cancelButton.addEventListener("click", () => {
            form.replaceWith(bubble);
        });

        // Esc = cancel, Ctrl/Cmd + Enter = save
        textarea.addEventListener("keydown", event => {
            if (event.key === "Escape") {
                event.preventDefault();
                cancelButton.click();
            } else if (
                event.key === "Enter" &&
                (event.ctrlKey || event.metaKey)
            ) {
                event.preventDefault();
                saveButton.click();
            }
        });

        saveButton.addEventListener("click", async () => {
            const content = textarea.value.trim();

            if (!content) {
                alert("Message cannot be empty.");
                textarea.focus();
                return;
            }

            if (content.length > 4000) {
                alert("Message cannot exceed 4000 characters.");
                return;
            }

            saveButton.disabled = true;
            cancelButton.disabled = true;

            try {
                const formData = new FormData();

                formData.append("messageId", messageId);
                formData.append("content", content);
                formData.append("__RequestVerificationToken", token || "");

                const response = await fetch(editMessageUrl, {
                    method: "POST",
                    body: formData,
                    credentials: "same-origin"
                });

                const data = await readResponse(response);

                if (!response.ok) {
                    throw new Error(
                        getErrorMessage(data, "Unable to edit message.")
                    );
                }

                if (!data?.message) {
                    throw new Error("The updated message response is invalid.");
                }

                updateMessageInDom(data.message);
            } catch (error) {
                alert(error.message || "Unable to edit message.");
                saveButton.disabled = false;
                cancelButton.disabled = false;
            }
        });
    }

    async function deleteMessage(messageId) {
        const row = getMessageRow(messageId);

        if (!row) return;

        if (!confirm("Are you sure you want to delete this message?")) {
            return;
        }

        try {
            const formData = new FormData();

            formData.append("messageId", messageId);
            formData.append("__RequestVerificationToken", token || "");

            const response = await fetch(deleteMessageUrl, {
                method: "POST",
                body: formData,
                credentials: "same-origin"
            });

            const data = await readResponse(response);

            if (!response.ok) {
                throw new Error(
                    getErrorMessage(data, "Unable to delete message.")
                );
            }

            // Cập nhật giao diện ngay sau khi API xóa thành công.
            updateMessageInDom({
                id: messageId,
                isDeleted: true
            });
        } catch (error) {
            alert(error.message || "Unable to delete message.");
        }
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

    // Finds a conversation link by id (data attribute first, query string as fallback)
    function findConversationLink(id) {
        if (!conversationList || !id) return null;

        const target = String(id).toLowerCase();

        return Array.from(
            conversationList.querySelectorAll(".chat-conversation")
        ).find(link => {
            if ((link.dataset.conversationId || "").toLowerCase() === target) {
                return true;
            }

            const url = new URL(link.href, window.location.origin);

            return (
                (url.searchParams.get("conversationId") || "").toLowerCase() ===
                target
            );
        }) || null;
    }

    // Newest activity first: move the conversation to the top of the list
    function moveConversationToTop(id) {
        const link = findConversationLink(id);

        if (link && conversationList.firstElementChild !== link) {
            conversationList.prepend(link);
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

        const conversationLink = findConversationLink(
            getValue(message, "conversationId", "ConversationId") ||
            conversationId
        );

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

        const link = findConversationLink(incomingConversationId);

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

        const incomingSenderId = (
            getValue(message, "senderId", "SenderId") || ""
        ).toLowerCase();

        const messageId = getValue(message, "id", "Id");

        // Only acknowledge messages sent by another user.
        if (
            incomingSenderId &&
            incomingSenderId !== currentUserId &&
            messageId &&
            connection?.state === signalR.HubConnectionState.Connected
        ) {
            try {
                await connection.invoke(
                    "AcknowledgeMessageDelivered",
                    messageId
                );
            } catch (error) {
                console.error(
                    "Unable to acknowledge message delivery:",
                    error
                );
            }
        }

        if (
            conversationId &&
            incomingConversationId.toLowerCase() ===
            conversationId.toLowerCase()
        ) {
            appendMessage(message);
            updateConversationPreview(message);
            moveConversationToTop(incomingConversationId);

            if (
                incomingSenderId &&
                incomingSenderId !== currentUserId
            ) {
                clearTimeout(remoteTypingTimeout);
                hideTypingIndicator();
            }
        } else {
            updateConversationPreview(message);
            updateUnreadCount(message);
            moveConversationToTop(incomingConversationId);
        }
    }


    async function connectSignalR() {
        if (!signalRConfigUrl) return;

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

            connection.on("UserOnline", userId => {
                updateUserPresence(userId, true);
            });

            connection.on("UserOffline", userId => {
                updateUserPresence(userId, false);
            });

            connection.on("UserTyping", handleUserTyping);

            connection.on("UserStoppedTyping", handleUserStoppedTyping);

            connection.on("ReceiveMessage", handleReceiveMessage);
            connection.on("MessageDelivered", handleMessageDelivered);
            connection.on("MessageSeen", handleMessageSeen);

            connection.on("MessageUpdated", message => {
                if (!message) return;

                const incomingConversationId = getValue(
                    message,
                    "conversationId",
                    "ConversationId"
                );

                if (
                    conversationId &&
                    incomingConversationId &&
                    incomingConversationId.toLowerCase() ===
                    conversationId.toLowerCase()
                ) {
                    appendMessage(message);
                    updateConversationPreview(message);
                }
            });

            connection.on("MessageDeleted", payload => {
                if (!payload) return;

                const incomingConversationId = getValue(
                    payload,
                    "conversationId",
                    "ConversationId"
                );

                const messageId = getValue(
                    payload,
                    "messageId",
                    "MessageId"
                );

                if (
                    incomingConversationId &&
                    incomingConversationId.toLowerCase() ===
                    (conversationId || "").toLowerCase()
                ) {
                    updateMessageInDom({
                        id: messageId,
                        isDeleted: true
                    });
                }
            });

            async function synchronizePresence() {
                try {
                    const onlineUsers = await connection.invoke("GetOnlineUsers");
                    syncOnlineUsers(onlineUsers);
                } catch (error) {
                    console.error("Unable to synchronize presence:", error);
                }
            }

            async function joinCurrentConversation() {
                if (!conversationId) return;

                await connection.invoke(
                    "JoinConversation",
                    conversationId
                );

                await acknowledgeConversationRead();
            }

            async function acknowledgeConversationRead() {
                if (
                    !conversationId ||
                    !connection ||
                    connection.state !== signalR.HubConnectionState.Connected
                ) {
                    return;
                }

                try {
                    await connection.invoke(
                        "AcknowledgeConversationRead",
                        conversationId
                    );
                } catch (error) {
                    console.error(
                        "Unable to acknowledge conversation read:",
                        error
                    );
                }
            }

            connection.onreconnected(async () => {
                try {
                    await joinCurrentConversation();
                    await synchronizePresence();
                } catch (error) {
                    console.error("Unable to restore chat connection:", error);
                }
            });

            await connection.start();

            await joinCurrentConversation();
            await synchronizePresence();

            console.info("Chat SignalR connected.");
        } catch (error) {
            console.error("Chat SignalR connection failed:", error);
        }
    }

    async function sendMessage(event) {
        event.preventDefault();

        if (!messageForm || !messageInput || !sendButton) return;

        if (sendButton.disabled) return;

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

            if (data?.message) {
                appendMessage(data.message);
                updateConversationPreview(data.message);
                moveConversationToTop(conversationId);
            } else {
                throw new Error("Message was sent, but the response was invalid.");
            }

            messageInput.value = "";

            clearTimeout(typingTimeout);
            await stopTyping();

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

    if (messagesContainer) {
        messagesContainer.addEventListener("click", event => {
            const editButton = event.target.closest(".chat-edit-button");
            const deleteButton = event.target.closest(".chat-delete-button");

            if (editButton) {
                const messageId = editButton.dataset.messageId;

                if (messageId) {
                    editMessage(messageId);
                }

                return;
            }

            if (deleteButton) {
                const messageId = deleteButton.dataset.messageId;

                if (messageId) {
                    deleteMessage(messageId);
                }
            }
        });
    }

    if (messageForm) {
        messageForm.addEventListener("submit", sendMessage);
    }

    if (messageInput) {
        messageInput.addEventListener("input", () => {
            if (!conversationId) return;

            clearTimeout(typingTimeout);

            if (messageInput.value.trim().length > 0) {
                startTyping();

                typingTimeout = setTimeout(() => {
                    stopTyping();
                }, 3000);
            } else {
                stopTyping();
            }
        });

        messageInput.addEventListener("blur", () => {
            clearTimeout(typingTimeout);
            stopTyping();
        });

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