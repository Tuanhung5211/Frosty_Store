// Steam-style micro-trailer: video preview khi hover + popover thông tin.
// Card portrait: video nằm ở khung lớn của popover, ảnh bìa tĩnh ở khung nhỏ.

function buildEmbedUrl(raw) {
    if (!raw) return '';
    try {
        const u = new URL(raw, window.location.origin);
        if (u.hostname.includes('youtube.com') || u.hostname.includes('youtu.be')) {
            let embed = raw;
            let videoId = u.searchParams.get('v') || '';

            if (u.hostname.includes('youtube.com') && videoId) {
                embed = 'https://www.youtube.com/embed/' + videoId;
            } else if (u.hostname.includes('youtu.be')) {
                videoId = u.pathname.replace('/', '');
                embed = 'https://www.youtube.com/embed/' + videoId;
            } else {
                const match = u.pathname.match(/\/embed\/([^/?#]+)/);
                if (match) videoId = match[1];
            }

            const sep = embed.includes('?') ? '&' : '?';
            const params = [
                'autoplay=1',
                'mute=1',
                'controls=0',
                'modestbranding=1',
                'iv_load_policy=3',
                'disablekb=1',
                'fs=0',
                'cc_load_policy=0',
                'rel=0',
                'playsinline=1',
                'loop=1'
            ];
            if (videoId) params.push('playlist=' + encodeURIComponent(videoId));
            return `${embed}${sep}${params.join('&')}`;
        }
    } catch { }
    return raw;
}

const PLACEHOLDER_YT_ID = 'ScMzIvxBSi4';
const PLACEHOLDER_MP4 = '/videos/hover-sample.mp4';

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

export function initHoverPreview() {
    const dataEl = document.getElementById('frostyData');
    if (!dataEl) return;

    let parsed;
    try {
        parsed = JSON.parse(dataEl.textContent || '{}');
    } catch {
        return;
    }

    const gameMap = new Map();
    [...(parsed.spotlight || []), ...(parsed.recommended || []), ...(parsed.wishlist || []), ...(parsed.games || [])].forEach(g => {
        if (g && g.Id != null) gameMap.set(String(g.Id), g);
    });
    if (gameMap.size === 0) return;

    const labels = parsed.labels || {};
    const summaryLabels = labels.summaries || {};

    let activeVideoEl = null;
    let activeHls = null;
    let hoverCard = null;
    let activeVideoKey = null;

    function clearVideo() {
        if (activeVideoEl && activeVideoKey && window.FrostyVideoMemory) {
            window.FrostyVideoMemory.save(activeVideoEl, activeVideoKey);
        }
        if (activeHls) {
            activeHls.destroy();
            activeHls = null;
        }
        if (activeVideoEl) {
            activeVideoEl.remove();
            activeVideoEl = null;
        }
        activeVideoKey = null;
        const card = document.querySelector('.steam-hover-card');
        if (card) {
            const media = card.querySelector('.steam-hover-media');
            const frame = card.querySelector('.steam-hover-media-frame');
            if (frame) frame.innerHTML = '';
            const inset = card.querySelector('.steam-hover-inset');
            if (inset) {
                inset.hidden = true;
                inset.removeAttribute('src');
            }
            if (media) media.hidden = true;
        }
    }

    function ensureHoverCard() {
        if (hoverCard) return hoverCard;

        hoverCard = document.createElement('div');
        hoverCard.className = 'steam-hover-card';
        hoverCard.hidden = true;
        hoverCard.innerHTML = `
            <div class="steam-hover-media" hidden>
                <div class="steam-hover-media-frame"></div>
                <img class="steam-hover-inset" alt="" hidden />
            </div>
            <div class="steam-hover-body">
                <h3 class="steam-hover-title"></h3>
                <p class="steam-hover-release"></p>
                <p class="steam-hover-desc"></p>
                <div class="steam-hover-reviews">
                    <p class="steam-hover-review-label"></p>
                    <p class="steam-hover-review-value"></p>
                </div>
                <p class="steam-hover-tags-label"></p>
                <div class="steam-hover-tags"></div>
            </div>
        `;
        document.body.appendChild(hoverCard);
        return hoverCard;
    }

    function hideHoverCard() {
        if (hoverCard) hoverCard.hidden = true;
    }

    function showHoverCard(card, game) {
        const el = ensureHoverCard();
        const title = el.querySelector('.steam-hover-title');
        const release = el.querySelector('.steam-hover-release');
        const desc = el.querySelector('.steam-hover-desc');
        const reviewLabel = el.querySelector('.steam-hover-review-label');
        const reviewValue = el.querySelector('.steam-hover-review-value');
        const tagsLabel = el.querySelector('.steam-hover-tags-label');
        const tagsBox = el.querySelector('.steam-hover-tags');

        title.textContent = game.Title || '';

        release.textContent = `${labels.released || 'Released:'} ${game.ReleaseDate || ''}`.trim();
        release.hidden = !game.ReleaseDate;

        desc.textContent = game.Description || '';
        desc.hidden = !game.Description;

        const count = Number(game.ReviewCount || 0);
        const summaryKey = game.ReviewSummaryKey || 'NoReviews';
        const summary = summaryLabels[summaryKey] || labels.noReviews || summaryKey;
        const reviewsUnit = labels.reviewsUnit || 'reviews';
        reviewLabel.textContent = labels.overallReviews || 'Overall User Reviews';
        reviewValue.textContent = count > 0
            ? `${summary} (${count} ${reviewsUnit})`
            : (labels.noReviews || summary);

        const tags = Array.isArray(game.Tags) ? game.Tags.slice(0, 4) : [];
        tagsBox.innerHTML = '';
        tags.forEach(tag => {
            const chip = document.createElement('span');
            chip.className = 'steam-hover-tag';
            chip.textContent = tag;
            tagsBox.appendChild(chip);
        });
        const hasTags = tags.length > 0;
        tagsLabel.hidden = !hasTags;
        tagsBox.hidden = !hasTags;
        tagsLabel.textContent = labels.userTags || 'User tags:';

        el.hidden = false;
        el.style.visibility = 'hidden';
        el.style.left = '0px';
        el.style.top = '0px';

        const rect = card.getBoundingClientRect();
        const gap = 10;
        const width = el.offsetWidth;
        const height = el.offsetHeight;

        let left = rect.right + gap;
        if (left + width > window.innerWidth - 8) {
            left = rect.left - width - gap;
        }
        if (left < 8) {
            left = Math.max(8, (window.innerWidth - width) / 2);
        }

        let top = rect.top;
        if (top + height > window.innerHeight - 8) {
            top = window.innerHeight - height - 8;
        }
        if (top < 8) top = 8;

        el.style.left = `${left}px`;
        el.style.top = `${top}px`;
        el.style.visibility = 'visible';
    }

    function createVideoElement(game) {
        const vid = document.createElement('video');
        vid.className = 'steam-hover-video';
        vid.poster = game.BannerUrl || '';
        vid.autoplay = true;
        vid.muted = true;
        vid.loop = true;
        vid.playsInline = true;
        vid.controls = false;
        vid.removeAttribute('controls');
        vid.setAttribute('controlsList', 'nodownload nofullscreen noremoteplayback');
        vid.disablePictureInPicture = true;
        return vid;
    }

    function isHlsUrl(raw) {
        return /\.m3u8(\?|$)/i.test(raw);
    }

    function attachVideo(card, game) {
        clearVideo();

        const isPortrait = card.classList.contains('category-portrait-card');
        const pop = ensureHoverCard();
        const media = pop.querySelector('.steam-hover-media');
        const frame = pop.querySelector('.steam-hover-media-frame');
        const inset = pop.querySelector('.steam-hover-inset');

        // Card portrait: video chạy ở khung lớn của popover, ảnh bìa tĩnh nằm ở khung nhỏ.
        // Các card còn lại: video phủ lên ảnh card như trang chủ.
        const target = isPortrait ? frame : (card.matches('a') ? card : card.querySelector('a'));
        const img = isPortrait ? null : (target?.querySelector('img') ?? card.querySelector('img'));
        if (!target || (!isPortrait && !img)) return;

        if (isPortrait) {
            media.hidden = false;
            const insetSrc = game.PortraitUrl
                || (Array.isArray(game.Thumbnails) ? game.Thumbnails[0] : '')
                || game.BannerUrl
                || '';
            if (insetSrc) {
                inset.src = insetSrc;
                inset.hidden = false;
            }
        } else {
            media.hidden = true;
            target.classList.add('steam-hover-media-wrap', 'block');
        }

        let rawUrl = game.TrailerUrl || '';
        if (!rawUrl) {
            if (isPortrait) {
                const fallback = document.createElement('img');
                fallback.className = 'steam-hover-static';
                fallback.src = game.BannerUrl || inset.src || '';
                fallback.alt = '';
                target.appendChild(fallback);
            }
            return;
        }

        if (youtubeIdOf(rawUrl) === PLACEHOLDER_YT_ID) {
            rawUrl = PLACEHOLDER_MP4;
        }

        // Cùng một trailer thì dùng chung vị trí đã lưu (hero, card, panel, trang chi tiết).
        const trailerKey = 'trailer:' + (game.TrailerUrl || game.Id);

        const isDirectVideo = /\.(mp4|webm|ogg)(\?.*)?$/i.test(rawUrl);
        if (isDirectVideo) {
            const vid = createVideoElement(game);
            vid.src = rawUrl;
            target.appendChild(vid);
            activeVideoEl = vid;
            activeVideoKey = trailerKey;
            window.FrostyVideoMemory?.bind(vid, trailerKey);
        } else if (isHlsUrl(rawUrl)) {
            // Steam trả trailer dạng HLS: phát bằng hls.js, fallback clip MP4 local.
            const vid = createVideoElement(game);
            target.appendChild(vid);
            activeVideoEl = vid;
            activeVideoKey = trailerKey;
            window.FrostyVideoMemory?.bind(vid, trailerKey);

            if (window.Hls && window.Hls.isSupported()) {
                const hls = new window.Hls({ maxBufferLength: 20 });
                hls.loadSource(rawUrl);
                hls.attachMedia(vid);
                hls.on(window.Hls.Events.MANIFEST_PARSED, () => {
                    window.FrostyVideoMemory?.resume(vid, trailerKey);
                    vid.play().catch(() => {});
                });
                activeHls = hls;
            } else if (vid.canPlayType('application/vnd.apple.mpegurl')) {
                vid.src = rawUrl;
                vid.play().catch(() => {});
            } else {
                vid.src = PLACEHOLDER_MP4;
                vid.play().catch(() => {});
            }
        } else {
            const iframe = document.createElement('iframe');
            iframe.className = 'steam-hover-video is-embed';
            iframe.src = buildEmbedUrl(rawUrl);
            iframe.allow = 'autoplay; encrypted-media';
            iframe.title = game.Title || 'Preview';
            target.appendChild(iframe);
            activeVideoEl = iframe;
        }
    }

    const cards = document.querySelectorAll(
        'article[data-game-id].steam-card, article[data-game-id].steam-mini-card, ' +
        'article[data-game-id].steam-reco-card, article[data-game-id].steam-deal-card, ' +
        'article[data-game-id].steam-tag-card, article[data-game-id].community-slide, ' +
        'article[data-game-id].category-portrait-card, article[data-game-id].category-popular-card, ' +
        'article[data-game-id].category-row-card, a[data-game-id].detail-similar-card, ' +
        '.steam-calendar-day a[data-game-id]'
    );

    cards.forEach(card => {
        card.addEventListener('mouseenter', () => {
            const game = gameMap.get(String(card.dataset.gameId));
            if (game) {
                attachVideo(card, game);
                const wantsPopover = !card.hasAttribute('data-hover-video-only')
                    || card.classList.contains('category-portrait-card');
                if (wantsPopover) showHoverCard(card, game);
            }
        });
        card.addEventListener('mouseleave', () => {
            clearVideo();
            hideHoverCard();
        });
    });

    window.addEventListener('scroll', () => {
        clearVideo();
        hideHoverCard();
    }, { passive: true });
    window.addEventListener('resize', hideHoverCard);
}
