// Ghi nhớ vị trí phát của trailer để lần sau quay lại thì phát tiếp đúng đoạn đã dừng.
// Dùng sessionStorage: giữ trong phiên tab hiện tại, không ảnh hưởng lần truy cập mới.
(function () {
    const STORAGE_KEY = 'frosty:trailer-time';
    const MAX_ENTRIES = 80;

    function readStore() {
        try {
            const raw = window.sessionStorage.getItem(STORAGE_KEY);
            if (!raw) return {};
            const data = JSON.parse(raw);
            return data && typeof data === 'object' ? data : {};
        } catch {
            return {};
        }
    }

    let store = readStore();

    function persist() {
        try {
            window.sessionStorage.setItem(STORAGE_KEY, JSON.stringify(store));
        } catch {
            // sessionStorage có thể bị chặn (chế độ riêng tư) — bỏ qua.
        }
    }

    function normalizeKey(key) {
        return key == null ? '' : String(key);
    }

    function get(key) {
        const entry = store[normalizeKey(key)];
        return entry && Number.isFinite(Number(entry.time)) ? Number(entry.time) : 0;
    }

    function set(key, time) {
        const id = normalizeKey(key);
        const value = Number(time);
        if (!id || !Number.isFinite(value)) return;

        const keys = Object.keys(store);
        if (keys.length >= MAX_ENTRIES && !store[id]) {
            // Xoá mục cũ nhất khi bộ nhớ quá lớn.
            let oldestKey = keys[0];
            let oldestAt = Infinity;
            keys.forEach(k => {
                const at = Number(store[k] && store[k].updated) || 0;
                if (at < oldestAt) {
                    oldestAt = at;
                    oldestKey = k;
                }
            });
            delete store[oldestKey];
        }

        store[id] = { time: Math.max(0, value), updated: Date.now() };
        persist();
    }

    function save(video, key) {
        if (!video || !key) return;
        if (video.tagName !== 'VIDEO') return;
        if (!video.isConnected) return;
        if (!Number.isFinite(video.currentTime)) return;
        set(key, video.currentTime);
    }

    function resume(video, key) {
        if (!video || !key) return;
        const saved = get(key);
        if (saved <= 0) return;

        const seek = () => {
            if (!video.isConnected) return;
            const duration = video.duration;
            const target = Number.isFinite(duration) && duration > 0
                ? Math.min(saved, Math.max(0, duration - 0.25))
                : saved;
            if (target <= 0) return;
            try {
                video.currentTime = target;
            } catch {
                return;
            }
            video.play().catch(() => { });
        };

        if (video.readyState >= 1) {
            seek();
        } else {
            video.addEventListener('loadedmetadata', seek, { once: true });
        }
    }

    // Gắn video với khoá ghi nhớ: phát tiếp đoạn đã lưu + tự lưu mỗi giây.
    function bind(video, key) {
        if (!video || !key) return;
        resume(video, key);

        let last = 0;
        video.addEventListener('timeupdate', () => {
            const now = Date.now();
            if (now - last < 1000) return;
            last = now;
            save(video, key);
        });
        video.addEventListener('pause', () => save(video, key));
    }

    window.FrostyVideoMemory = { get, set, save, resume, bind };
})();
