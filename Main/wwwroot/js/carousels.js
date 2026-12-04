// Carousel ngang kiểu Steam: mũi tên + chấm điều hướng cho các dải game.

export function initSteamCarousels() {
    document.querySelectorAll('[data-carousel]').forEach(root => {
        const track = root.querySelector('.steam-carousel-track');
        if (!track) return;

        const prev = root.querySelector('[data-carousel-prev]');
        const next = root.querySelector('[data-carousel-next]');
        const dotsBox = root.querySelector('.steam-carousel-dots');
        const progressBar = root.querySelector('[data-carousel-progress] > span');

        const pageStep = root.dataset.carouselStep === 'page';
        const step = () => pageStep
            ? Math.max(1, track.clientWidth)
            : Math.max(180, track.clientWidth * 0.9);
        const pageCount = () => Math.max(1, Math.ceil(track.scrollWidth / Math.max(1, track.clientWidth)));
        const currentPage = () => Math.max(0, Math.min(pageCount() - 1,
            Math.round(track.scrollLeft / Math.max(1, track.clientWidth))));

        function updateProgress() {
            if (!progressBar) return;
            const max = Math.max(0, track.scrollWidth - track.clientWidth);
            const ratio = max > 0 ? track.scrollLeft / max : 0;
            progressBar.style.width = `${Math.min(100, Math.max(0, Math.round(ratio * 100)))}%`;
        }

        function buildDots() {
            if (!dotsBox) return;
            dotsBox.innerHTML = '';
            for (let i = 0; i < pageCount(); i += 1) {
                const dot = document.createElement('button');
                dot.type = 'button';
                dot.className = 'steam-carousel-dot';
                dot.setAttribute('aria-label', `Trang ${i + 1}`);
                dot.addEventListener('click', () => {
                    track.scrollTo({ left: i * track.clientWidth, behavior: 'smooth' });
                });
                dotsBox.appendChild(dot);
            }
        }

        function updateDots() {
            if (!dotsBox) return;
            [...dotsBox.children].forEach((dot, index) => {
                dot.classList.toggle('is-active', index === currentPage());
            });
        }

        prev?.addEventListener('click', () => track.scrollBy({ left: -step(), behavior: 'smooth' }));
        next?.addEventListener('click', () => track.scrollBy({ left: step(), behavior: 'smooth' }));
        track.addEventListener('scroll', () => { updateDots(); updateProgress(); }, { passive: true });
        window.addEventListener('resize', () => { buildDots(); updateDots(); updateProgress(); });

        buildDots();
        updateDots();
        updateProgress();
    });
}
