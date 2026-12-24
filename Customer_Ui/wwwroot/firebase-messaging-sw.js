importScripts('https://www.gstatic.com/firebasejs/10.14.1/firebase-app-compat.js');
importScripts('https://www.gstatic.com/firebasejs/10.14.1/firebase-messaging-compat.js');

const firebaseConfig = {
    apiKey: "AIzaSyD0ZdzBHJQZwVC6zA0VNC7txd3wwTr2guY",
    authDomain: "tshirtshop-d5d71.firebaseapp.com",
    projectId: "tshirtshop-d5d71",
    storageBucket: "tshirtshop-d5d71.firebasestorage.app",
    messagingSenderId: "848268272838",
    appId: "1:848268272838:web:99fe50f03b84bc3277e3c7",
    measurementId: "G-6KGFGZGTNJ"
};

if (!firebase.apps.length) {
    firebase.initializeApp(firebaseConfig);
}

const messaging = firebase.messaging();

messaging.onBackgroundMessage((payload) => {
    // Firebase SDK automatically shows OS notifications when payload.notification is present.
    if (payload && !payload.notification && payload.data) {
        const title = payload.data.title || "TeeLove";
        const options = {
            body: payload.data.body || "",
            icon: "/favicon.png",
            data: payload.data
        };
        self.registration.showNotification(title, options);
    }
});

self.addEventListener("notificationclick", (event) => {
    event.notification.close();
    const route = event.notification?.data?.FCM_MSG?.data?.route
        || event.notification?.data?.route
        || "/";
    const targetUrl = new URL(route, self.location.origin).href;

    event.waitUntil(
        clients.matchAll({ type: "window", includeUncontrolled: true }).then((windowClients) => {
            for (const client of windowClients) {
                if (client.url.startsWith(self.location.origin) && "focus" in client) {
                    client.navigate(targetUrl);
                    return client.focus();
                }
            }

            if (clients.openWindow) {
                return clients.openWindow(targetUrl);
            }
        })
    );
});
