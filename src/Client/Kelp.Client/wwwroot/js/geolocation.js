// Resolves to { latitude, longitude }, or null when the browser has no location, access is denied or it takes too
// long. The Geolocation timeout only starts once access is granted, so a separate timer also covers an unanswered
// permission prompt.
export function getCurrentLocation(timeoutMs) {
    return new Promise(resolve => {
        if (!navigator.geolocation) {
            resolve(null);
            return;
        }

        const timer = setTimeout(() => resolve(null), timeoutMs);
        navigator.geolocation.getCurrentPosition(
            position => {
                clearTimeout(timer);
                resolve({ latitude: position.coords.latitude, longitude: position.coords.longitude });
            },
            () => {
                clearTimeout(timer);
                resolve(null);
            },
            { enableHighAccuracy: false, timeout: timeoutMs, maximumAge: 60000 });
    });
}
