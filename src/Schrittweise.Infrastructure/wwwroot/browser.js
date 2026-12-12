// Browser APIs used by Schrittweise. Everything degrades gracefully:
// private windows may block localStorage, some browsers have no Notification API.

export function storageGet(key) {
    try {
        return window.localStorage.getItem(key);
    } catch {
        return null;
    }
}

export function storageSet(key, value) {
    try {
        window.localStorage.setItem(key, value);
        return true;
    } catch {
        return false;
    }
}

export function storageRemove(key) {
    try {
        window.localStorage.removeItem(key);
    } catch {
        // ignored
    }
}

let storageListener = null;

// Another tab changed the data: let .NET drop its cache.
export function watchStorage(dotNetRef, prefix) {
    if (storageListener) {
        window.removeEventListener('storage', storageListener);
    }

    storageListener = (event) => {
        if (event.key === null || event.key.startsWith(prefix)) {
            dotNetRef.invokeMethodAsync('OnStorageChanged', event.key);
        }
    };
    window.addEventListener('storage', storageListener);
}

export function notificationPermission() {
    return 'Notification' in window ? Notification.permission : 'unsupported';
}

export async function requestNotificationPermission() {
    if (!('Notification' in window)) {
        return 'unsupported';
    }

    try {
        return await Notification.requestPermission();
    } catch {
        return Notification.permission;
    }
}

export function showNotification(title, body, tag) {
    if (!('Notification' in window) || Notification.permission !== 'granted') {
        return false;
    }

    try {
        const notification = new Notification(title, { body, tag, lang: 'de' });
        notification.onclick = () => {
            window.focus();
            notification.close();
        };
        return true;
    } catch {
        // Some mobile browsers only allow notifications from a service worker.
        return false;
    }
}

export function isPageHidden() {
    return document.visibilityState === 'hidden';
}
