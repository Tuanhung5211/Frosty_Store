// Đồng hồ đếm ngược cho các badge sale có data-countdown (ISO 8601).

function formatRemaining(target, locale) {
    const diff = target - Date.now();
    if (diff <= 0) return locale === 'en' ? 'Offer ended' : 'Ưu đãi đã kết thúc';

    const totalMinutes = Math.floor(diff / 60000);
    const days = Math.floor(totalMinutes / 1440);
    const hours = Math.floor((totalMinutes % 1440) / 60);
    const minutes = totalMinutes % 60;

    return locale === 'en'
        ? `${days}d ${hours}h ${minutes}m`
        : `${days} ngày ${hours} giờ ${minutes} phút`;
}

export function initCountdown() {
    function tick() {
        document.querySelectorAll('[data-countdown]').forEach(el => {
            const raw = el.dataset.countdown;
            if (!raw) {
                el.classList.add('hidden');
                return;
            }

            const target = new Date(raw).getTime();
            if (Number.isNaN(target)) return;

            const locale = el.dataset.locale || 'vi';
            const prefix = locale === 'en' ? 'Offer ends in:' : 'Ưu đãi kết thúc sau:';
            el.textContent = `${prefix} ${formatRemaining(target, locale)}`;
            el.classList.remove('hidden');
        });
    }

    tick();
    setInterval(tick, 1000);
}
