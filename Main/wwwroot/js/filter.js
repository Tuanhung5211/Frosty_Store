// Tab chuyển danh sách + lọc nhanh theo thể loại + tìm kiếm + hover preview.

const data = JSON.parse(document.getElementById('frostyData')?.textContent || '{}');
const games = Array.isArray(data.games) ? data.games : [];

let activeGenres = new Set();
let keyword = '';
let activePreviewHls = null;
let activePreviewKey = null;

function activeTab() {
    return document.querySelector('button[data-tab].is-active')?.dataset.tab || 'hot';
}

function applyFilters() {
    const tab = activeTab();

    // Ẩn/hiện panel theo tab
    document.querySelectorAll('[data-tab-panel]').forEach(panel => {
        panel.classList.toggle('hidden', panel.dataset.tabPanel !== tab);
    });

    // Lọc theo genre + từ khóa trên mọi card có data-genre (trừ checkbox)
    document.querySelectorAll('[data-genre]').forEach(card => {
        if (card.tagName === 'INPUT') return;
        const genre = (card.dataset.genre || '').toLowerCase();
        const title = (card.querySelector('h3, h4')?.textContent || '').toLowerCase();
        const genreOk = activeGenres.size === 0 || activeGenres.has(genre);
        const keywordOk = !keyword || title.includes(keyword);
        card.classList.toggle('hidden', !(genreOk && keywordOk));
    });
}

const PLACEHOLDER_YT_ID = 'ScMzIvxBSi4';
const PLACEHOLDER_MP4 = '/videos/hover-sample.mp4';
const FALLBACK_IMG = '/images/games/placeholder.jpg';

function youtubeIdOf(raw) {
    try {
        const u = new URL(raw, window.location.origin);
        if (u.hostname.includes('youtu.be')) return u.pathname.replace('/', '');
        if (u.hostname.includes('youtube.com')) {
            return u.searchParams.get('v') || (u.pathname.match(/\/embed\/([^/?#]+)/) || [])[1] || '';
        }
    } catch { }
    return '';
}

function cleanTrailerSrc(raw) {
    if (!raw) return '';
    if (/\.(mp4|webm|ogg|m3u8)(\?.*)?$/i.test(raw)) return raw;
    // Trailer placeholder YouTube có overlay không ẩn được -> dùng clip MP4 sạch.
    if (youtubeIdOf(raw) === PLACEHOLDER_YT_ID) return PLACEHOLDER_MP4;
    return '';
}

function previewImage(game) {
    return (game.Thumbnails && game.Thumbnails[0]) || game.BannerUrl || FALLBACK_IMG;
}

function showPreview(gameId, playVideo = false) {
    const game = games.find(g => String(g.Id) === String(gameId));
    if (!game) return;

    // Lưu vị trí video đang phát trước khi huỷ HLS/thay bằng game khác.
    const previousVideo = document.querySelector('#previewThumbs video.preview-hero-media');
    if (previousVideo && activePreviewKey && window.FrostyVideoMemory) {
        window.FrostyVideoMemory.save(previousVideo, activePreviewKey);
    }

    if (activePreviewHls) {
        activePreviewHls.destroy();
        activePreviewHls = null;
    }

    const title = document.getElementById('previewTitle');
    const review = document.getElementById('previewReview');
    const desc = document.getElementById('previewDesc');
    const thumbs = document.getElementById('previewThumbs');
    const tags = document.getElementById('previewTags');
    if (title) {
        title.textContent = game.Title || '';
        title.title = game.Title || '';
    }
    if (review) review.textContent = 'Overall User Reviews: Very Positive (115,465)';
    if (desc) {
        desc.textContent = game.Description || '';
        desc.title = game.Description || '';
    }

    if (thumbs) {
        const trailer = cleanTrailerSrc(game.TrailerUrl);
        const isHls = /\.m3u8(\?|$)/i.test(trailer);
        const canPlayHls = isHls && (
            (window.Hls && window.Hls.isSupported()) ||
            document.createElement('video').canPlayType('application/vnd.apple.mpegurl')
        );
        // Lưu vị trí video đang phát trước khi thay bằng game khác.
        activePreviewKey = 'trailer:' + (game.TrailerUrl || game.Id);
        const hero = trailer && (!isHls || canPlayHls)
            ? `<video class="preview-hero-media" ${isHls ? '' : `src="${trailer}"`} autoplay muted loop playsinline></video>`
            : `<img class="preview-hero-media" src="${previewImage(game)}" alt="preview" />`;
        // Khung 1 là video/ảnh lớn 16:9; 2 ảnh dưới giữ nguyên tỷ lệ 16:9 (aspect-video) để không bị bóp dẹt mà vẫn vừa chiều cao cột danh sách.
        const below = (game.Thumbnails || []).slice(1, 3).map(src =>
            `<img src="${src}" alt="preview" class="aspect-video w-full rounded-sm object-cover" />`
        ).join('');
        thumbs.innerHTML = `
            <div class="preview-hero aspect-video w-full overflow-hidden rounded-sm bg-black">${hero}</div>
            <div class="mt-1.5 flex flex-col gap-1.5">${below}</div>`;

        if (isHls && canPlayHls) {
            const vid = thumbs.querySelector('video.preview-hero-media');
            if (vid) {
                window.FrostyVideoMemory?.bind(vid, activePreviewKey);
                if (window.Hls && window.Hls.isSupported()) {
                    const hls = new window.Hls({ maxBufferLength: 20 });
                    hls.loadSource(trailer);
                    hls.attachMedia(vid);
                    hls.on(window.Hls.Events.MANIFEST_PARSED, () => {
                        window.FrostyVideoMemory?.resume(vid, activePreviewKey);
                        vid.play().catch(() => {});
                    });
                    activePreviewHls = hls;
                } else {
                    vid.src = trailer;
                    vid.play().catch(() => {});
                }
            }
        } else {
            const vid = thumbs.querySelector('video.preview-hero-media');
            if (vid) window.FrostyVideoMemory?.bind(vid, activePreviewKey);
        }
    }

    if (tags) {
        // Giới hạn tối đa 6 tag để khung preview bên phải gọn gàng.
        tags.innerHTML = (game.Tags || []).slice(0, 6)
            .map(tag => `<span class="capsule-tag">${tag}</span>`).join('');
    }
}

function showFirstPreview(playVideo = false) {
    const panel = document.querySelector(`[data-tab-panel="${activeTab()}"]`);
    const row = panel?.querySelector('[data-preview-row]:not(.hidden)');
    if (row) showPreview(row.dataset.gameId, playVideo);
}

function initHoverPreview() {
    const rows = document.querySelectorAll('[data-preview-row]');
    rows.forEach(row => {
        row.addEventListener('mouseenter', () => showPreview(row.dataset.gameId, true));
        // Không reset khi rời chuột: giữ lại game được rê vào gần nhất.
        row.addEventListener('click', () => showPreview(row.dataset.gameId, true));
    });
    showFirstPreview(false);
}

export function initFilters() {
    initHoverPreview();

    document.querySelectorAll('button[data-tab]').forEach(btn => {
        btn.addEventListener('click', () => {
            document.querySelectorAll('button[data-tab]').forEach(b => {
                b.classList.toggle('is-active', b === btn);
            });
            applyFilters();
            showFirstPreview(false);
        });
    });

    document.querySelectorAll('input[data-genre]').forEach(box => {
        box.addEventListener('change', () => {
            activeGenres = new Set(
                [...document.querySelectorAll('input[data-genre]:checked')]
                    .map(x => x.dataset.genre.toLowerCase())
            );
            applyFilters();
        });
    });

    document.querySelectorAll('[data-see-more]').forEach(button => {
        button.addEventListener('click', () => {
            const target = button.dataset.seeMore === 'new' ? 'new' : 'hot';
            document.querySelector(`button[data-tab="${target}"]`)?.click();
        });
    });

    applyFilters();
}
