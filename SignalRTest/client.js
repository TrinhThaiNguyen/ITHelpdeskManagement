
const signalR = require("@microsoft/signalr");
const readline = require("readline");

const role = process.argv[2]?.toUpperCase();

if (!["A", "B", "C"].includes(role)) {
    console.log("Usage: node client.js A|B|C");
    process.exit(1);
}

const conversationId =
    "eaea6865-9d52-413e-a643-e53463f8e2b1";

const rl = readline.createInterface({
    input: process.stdin,
    output: process.stdout
});

let connection;

async function start() {
    const token = await new Promise(resolve => {
        rl.question(`Enter JWT token for user ${role}: `, resolve);
    });

    connection = new signalR.HubConnectionBuilder()
        .withUrl("http://localhost:5008/hubs/chat", {
            accessTokenFactory: () => token.trim()
        })
        .withAutomaticReconnect()
        .configureLogging(signalR.LogLevel.Information)
        .build();

    connection.on("ReceiveMessage", message => {
        console.log("\n========== NEW MESSAGE ==========");
        console.log("Conversation:", message.conversationId);
        console.log("Sender:", message.senderName);
        console.log("Content:", message.content);
        console.log("Sent at:", message.sentAt);
        console.log("=================================\n");
    });

    await connection.start();

    console.log(`User ${role} connected successfully.`);

    await connection.invoke(
        "JoinConversation",
        conversationId
    );

    console.log("Joined conversation:", conversationId);
}

start().catch(error => {
    console.error("Connection error:", error);
    rl.close();
});

process.on("SIGINT", async () => {
    if (connection) {
        await connection.stop();
    }

    rl.close();
    process.exit(0);
});
