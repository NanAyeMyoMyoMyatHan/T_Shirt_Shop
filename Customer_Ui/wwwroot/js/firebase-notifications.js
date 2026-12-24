(function () {
    const firebaseConfig = {
        apiKey: "AIzaSyD0ZdzBHJQZwVC6zA0VNC7txd3wwTr2guY",
        authDomain: "tshirtshop-d5d71.firebaseapp.com",
        projectId: "tshirtshop-d5d71",
        storageBucket: "tshirtshop-d5d71.firebasestorage.app",
        messagingSenderId: "848268272838",
        appId: "1:848268272838:web:99fe50f03b84bc3277e3c7",
        measurementId: "G-6KGFGZGTNJ"
    };

    const vapidKey = "BIfpItEfswGvKSvwnj5_rdNPbrOEeWUCN1tkVPL9HGrrnNlSW1McJmlupnop8L0ACD6qUvS9wDU0lzNXynxsLiA";

    let messagingInstance = null;
    let activeDotNetRef = null;
    let foregroundListenerAttached = false;

    function isSupported() {
        return typeof window !== "undefined"
            && "Notification" in window
            && "serviceWorker" in navigator
            && typeof firebase !== "undefined"
            && typeof firebase.messaging === "function";
    }

    function ensureMessaging() {
        if (!isSupported()) {
            return null;
        }

        if (!firebase.apps.length) {
            firebase.initializeApp(firebaseConfig);
        }

        if (!messagingInstance) {
            messagingInstance = firebase.messaging();
        }

        return messagingInstance;
    }

    function attachForegroundHandler(dotNetRef) {
        activeDotNetRef = dotNetRef;

        const messaging = ensureMessaging();
        if (!messaging || foregroundListenerAttached) {
            return;
        }

        foregroundListenerAttached = true;
        messaging.onMessage((payload) => {
            const title = payload?.notification?.title || payload?.data?.title || "TeeLove";
            const body = payload?.notification?.body || payload?.data?.body || "";
            const route = payload?.data?.route || "";

            if (activeDotNetRef) {
                activeDotNetRef.invokeMethodAsync("OnForegroundNotificationReceived", title, body, route)
                    .catch(() => { });
            }
        });
    }

    async function getRegistrationAndToken(messaging) {
        const registration = await navigator.serviceWorker.register("/firebase-messaging-sw.js");
        await navigator.serviceWorker.ready;
        return await messaging.getToken({
            vapidKey: vapidKey,
            serviceWorkerRegistration: registration
        });
    }

    window.teeloveFirebase = {
        getState: async function (dotNetRef) {
            if (!isSupported()) {
                return {
                    supported: false,
                    permission: "unsupported",
                    token: null,
                    message: "This browser does not support push notifications."
                };
            }

            attachForegroundHandler(dotNetRef);

            const permission = Notification.permission;
            if (permission !== "granted") {
                return {
                    supported: true,
                    permission: permission,
                    token: null,
                    message: null
                };
            }

            try {
                const messaging = ensureMessaging();
                const token = await getRegistrationAndToken(messaging);
                return {
                    supported: true,
                    permission: permission,
                    token: token || null,
                    message: null
                };
            } catch (error) {
                return {
                    supported: true,
                    permission: permission,
                    token: null,
                    message: error?.message || "Unable to retrieve notification token."
                };
            }
        },

        enableNotifications: async function (dotNetRef) {
            if (!isSupported()) {
                return {
                    success: false,
                    permission: "unsupported",
                    token: null,
                    message: "Push notifications are not supported in this browser."
                };
            }

            try {
                const permission = await Notification.requestPermission();
                if (permission !== "granted") {
                    return {
                        success: false,
                        permission: permission,
                        token: null,
                        message: permission === "denied"
                            ? "Notifications are blocked in your browser settings. Please allow notifications from the address bar."
                            : "Notification permission was not granted. Please click Allow in the browser prompt (Incognito/InPrivate windows block push notifications)."
                    };
                }

                const messaging = ensureMessaging();
                attachForegroundHandler(dotNetRef);
                const token = await getRegistrationAndToken(messaging);

                if (!token) {
                    return {
                        success: false,
                        permission: permission,
                        token: null,
                        message: "Could not obtain a notification token from Firebase."
                    };
                }

                return {
                    success: true,
                    permission: permission,
                    token: token,
                    message: "Browser push notifications enabled."
                };
            } catch (error) {
                return {
                    success: false,
                    permission: Notification.permission,
                    token: null,
                    message: error?.message || "Unable to enable push notifications right now."
                };
            }
        },

        detachListener: function () {
            activeDotNetRef = null;
        },

        copyText: async function (text) {
            if (!text || !navigator.clipboard) {
                return false;
            }

            try {
                await navigator.clipboard.writeText(text);
                return true;
            } catch {
                return false;
            }
        }
    };
})();
