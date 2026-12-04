// Hero Spotlight carousel — tự chạy, dots, thumbnails, prev/next.

const data = JSON.parse(document.getElementById('frostyData')?.textContent || '{}');
const slides = Array.isArray(data.spotlight) ? data.spotlight : [];

export function formatMoney(value) {
    const n = Number(value || 0);
    return n.toLocaleString('vi-VN') + 'đ';
}

export function initCarousel() {
    if (!slides.length) return;

    const section = document.getElementById('spotlight');
    const image = document.getElementById('heroImage');
    const imageLink = document.getElementById('heroImageLink');
    const titleLink = document.getElementById('heroTitleLink');
    const freeLabel = section?.dataset.freeLabel || 'Free To Play';
    const bannerTitle = document.getElementById('heroBannerTitle');
    const bannerDesc = document.getElementById('heroBannerDesc');
    const dotsBox = document.getElementById('heroDots');
    const cardTitle = document.getElementById('heroCardTitle');
    const thumbs = document.getElementById('heroThumbs');
    const tagsBox = document.getElementById('heroTags');
    const badge = document.getElementById('heroBadge');
    const originalPrice = document.getElementById('heroOriginalPrice');
    const salePrice = document.getElementById('heroPrice');
    const heroCountdown = document.getElementById('heroCountdown');

    let current = 0;
    let timer = null;
    let heroVideo = null;
    let heroHls = null;
    let heroVideoKey = null;

    function clearHeroPreview() {
        if (heroVideo && heroVideoKey && window.FrostyVideoMemory) {
            window.FrostyVideoMemory.save(heroVideo, heroVideoKey);
        }
        if (heroHls) {
            heroHls.destroy();
            heroHls = null;
        }
        if (heroVideo) {
            heroVideo.remove();
            heroVideo = null;
        }
        heroVideoKey = null;
    }

    function playHeroPreview() {
        clearHeroPreview();
        const game = slides[current];
        const stage = document.querySelector('.steam-hero');
        if (!game || !stage) return;

        const raw = game.TrailerUrl || '';
        const isHls = /\.m3u8(\?|$)/i.test(raw);
        const isDirect = /\.(mp4|webm|ogg)(\?.*)?$/i.test(raw);
        if (!isHls && !isDirect) return;

        const vid = document.createElement('video');
        vid.className = 'steam-hover-video';
        vid.muted = true;
        vid.loop = true;
        vid.autoplay = true;
        vid.playsInline = true;
        vid.poster = game.BannerUrl || '';
        vid.setAttribute('controlsList', 'nodownload nofullscreen noremoteplayback');
        vid.disablePictureInPicture = true;
        stage.appendChild(vid);
        heroVideo = vid;
        heroVideoKey = 'trailer:' + (game.TrailerUrl || game.Id);
        window.FrostyVideoMemory?.bind(vid, heroVideoKey);

        if (isHls) {
            if (window.Hls && window.Hls.isSupported()) {
                const hls = new window.Hls({ maxBufferLength: 20 });
                hls.loadSource(raw);
                hls.attachMedia(vid);
                hls.on(window.Hls.Events.MANIFEST_PARSED, () => {
                    window.FrostyVideoMemory?.resume(vid, heroVideoKey);
                    vid.play().catch(() => {});
                });
                heroHls = hls;
            } else if (vid.canPlayType('application/vnd.apple.mpegurl')) {
                vid.src = raw;
                vid.play().catch(() => {});
            } else {
                vid.src = '/videos/hover-sample.mp4';
                vid.play().catch(() => {});
            }
        } else {
            vid.src = raw;
            vid.play().catch(() => {});
        }
    }

    function render(index) {
        clearHeroPreview();
        current = (index + slides.length) % slides.length;
        const game = slides[current];

        if (image) {
            image.src = game.BannerUrl || '';
            image.dataset.base = game.BannerUrl || '';
            image.alt = game.Title || '';
        }
        const detailUrl = `/Home/Detail/${encodeURIComponent(game.Id || '')}`;
        if (imageLink) imageLink.href = detailUrl;
        if (titleLink) titleLink.href = detailUrl;
        if (bannerTitle) bannerTitle.textContent = (game.Title || '').toUpperCase();
        if (bannerDesc) bannerDesc.textContent = game.Description || '';
        if (cardTitle) cardTitle.textContent = game.Title || '';

        if (thumbs) {
            thumbs.innerHTML = (game.Thumbnails || []).map(src =>
                `<img src="${src}" alt="preview" data-thumb onerror="this.onerror=null;this.src='/images/games/placeholder.jpg';" class="aspect-[16/9] w-full cursor-pointer border border-slate-steel/70 object-cover transition hover:border-ice-blue" />`
            ).join('');
        }

        if (tagsBox) {
            tagsBox.innerHTML = (game.Tags || []).map(tag =>
                `<span class="rounded-full border border-slate-steel px-2.5 py-1 text-[10px] text-frost-white/80">${tag}</span>`
            ).join('');
        }

        const hasSale = Number(game.DiscountPercent || 0) > 0;
        if (badge) {
            badge.textContent = `-${game.DiscountPercent || 0}%`;
            badge.classList.toggle('hidden', !hasSale);
        }
        if (originalPrice) {
            originalPrice.textContent = formatMoney(game.OriginalPrice);
            originalPrice.classList.toggle('hidden', !hasSale);
        }
        if (salePrice) {
            salePrice.textContent = Number(game.SalePrice || 0) <= 0
                ? freeLabel
                : formatMoney(game.SalePrice);
        }

        if (heroCountdown) {
            if (game.IsSaleActive && game.SaleEndDate) {
                heroCountdown.dataset.countdown = game.SaleEndDate;
                heroCountdown.dataset.locale = document.documentElement.lang?.startsWith('en') ? 'en' : 'vi';
                heroCountdown.classList.remove('hidden');
            } else {
                heroCountdown.dataset.countdown = '';
                heroCountdown.classList.add('hidden');
            }
        }

        document.querySelectorAll('[data-open-order][data-game-id]').forEach(btn => {
            const inHeroCard = btn.closest('aside.frost-card');
            if (inHeroCard) btn.dataset.gameId = game.Id;
        });

        if (dotsBox) {
            dotsBox.innerHTML = slides.map((_, i) =>
                `<button type="button" data-dot="${i}" aria-label="Slide ${i + 1}"
                         class="steam-hero-dot ${i === current ? 'is-active' : ''}"></button>`
            ).join('');
        }
    }

    function next() { render(current + 1); }
    function prev() { render(current - 1); }
    function start() {
        stop();
        timer = setInterval(next, 6000);
    }
    function stop() {
        if (timer) clearInterval(timer);
        timer = null;
    }

    document.getElementById('heroNext')?.addEventListener('click', () => { next(); start(); });
    document.getElementById('heroPrev')?.addEventListener('click', () => { prev(); start(); });

    dotsBox?.addEventListener('click', e => {
        const dot = e.target.closest('[data-dot]');
        if (!dot) return;
        render(Number(dot.dataset.dot));
        start();
    });

    // Hover vào thumbnail -> đổi tạm ảnh chính; rời đi -> khôi phục banner
    thumbs?.addEventListener('mouseover', e => {
        const thumb = e.target.closest('[data-thumb]');
        if (thumb && image) image.src = thumb.src;
    });
    thumbs?.addEventListener('mouseout', e => {
        const thumb = e.target.closest('[data-thumb]');
        if (thumb && image) image.src = image.dataset.base || '';
    });

    // Click vào thumbnail -> chuyển slide tiếp theo (xem trước các game spotlight)
    thumbs?.addEventListener('click', e => {
        if (e.target.closest('[data-thumb]')) { next(); start(); }
    });

    section?.addEventListener('mouseenter', stop);
    section?.addEventListener('mouseleave', start);

    // Hover vào khung ảnh lớn -> phát trailer; rời ra -> trả lại ảnh tĩnh.
    const heroMedia = section?.querySelector('.steam-hero');
    heroMedia?.addEventListener('mouseenter', playHeroPreview);
    heroMedia?.addEventListener('mouseleave', clearHeroPreview);

    render(0);
    start();
}
