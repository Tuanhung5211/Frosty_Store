// Entry point — khởi tạo toàn bộ tương tác của Frosty Store.
import { initCarousel } from './carousel.js';
import { initFilters } from './filter.js';
import { initOrderModal } from './order-modal.js';
import { initCartCheckout } from './cart-checkout.js';
import { showToast, initProductActions, initCartActions } from './frosty-actions.js';
import { initCountdown } from './countdown.js';
import { initReviews } from './reviews.js';
import { initSteamCarousels } from './carousels.js';
import { initHoverPreview } from './hover-preview.js';

// Dùng chung cho order-modal.js và các view inline (Support)
window.frostyToast = showToast;

function initMobileMenu() {
    const button = document.getElementById('menuToggle');
    const nav = document.getElementById('mobileNav');
    button?.addEventListener('click', () => nav?.classList.toggle('hidden'));
    nav?.querySelectorAll('a').forEach(a =>
        a.addEventListener('click', () => nav.classList.add('hidden'))
    );
}

function initTrailer() {
    const play = document.querySelector('[data-video-id]');
    const frame = document.getElementById('trailerFrame');
    if (!play || !frame) return;

    play.addEventListener('click', () => {
        const raw = play.dataset.videoId || '';
        const id = /^[A-Za-z0-9_-]{11}$/.test(raw) ? raw : 'ScMzIvxBSi4';
        frame.innerHTML =
            `<iframe class="h-full w-full" src="https://www.youtube.com/embed/${id}?autoplay=1&rel=0"
                    title="Trailer" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture"
                    allowfullscreen></iframe>`;
        frame.classList.remove('hidden');
        play.classList.add('hidden');
    });
}

function createSnow() {
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    const count = window.innerWidth < 640 ? 18 : 36;
    for (let i = 0; i < count; i++) {
        const flake = document.createElement('span');
        flake.className = 'snowflake';
        flake.textContent = '❄';
        flake.style.left = Math.random() * 100 + 'vw';
        flake.style.fontSize = (8 + Math.random() * 12) + 'px';
        flake.style.animationDuration = (7 + Math.random() * 8) + 's';
        flake.style.animationDelay = (Math.random() * 6) + 's';
        document.body.appendChild(flake);
    }
}

function initNotificationBadge() {
    const badge = document.getElementById('notificationBadge');
    if (!badge) return;

    function maybeAutoOpen(count) {
        const menu = document.getElementById('menuNotifications');
        if (!menu || count <= 0) return;
        const key = 'frosty_noti_auto_shown';
        if (localStorage.getItem(key) !== String(count)) {
            menu.classList.remove('hidden');
            localStorage.setItem(key, String(count));
        }
    }

    maybeAutoOpen(Number(badge.textContent || 0));

    async function refresh() {
        try {
            const response = await fetch('/Notification/UnreadCount', {
                headers: { 'Accept': 'application/json' }
            });
            if (!response.ok) return;
            const data = await response.json();
            const count = Number(data.count || 0);
            badge.textContent = String(count);
            badge.classList.toggle('hidden', count <= 0);
            maybeAutoOpen(count);
        } catch {
            // Bỏ qua lỗi mạng, lần poll sau sẽ thử lại.
        }
    }

    setInterval(refresh, 20000);
    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible') refresh();
    });
}

function initNavDropdowns() {
    const toggles = document.querySelectorAll('[data-nav-toggle]');
    const menus = document.querySelectorAll('[data-nav-menu]');

    function closeAll() {
        menus.forEach(menu => menu.classList.add('hidden'));
    }

    toggles.forEach(button => {
        button.addEventListener('click', e => {
            e.preventDefault();
            e.stopPropagation();
            const target = document.getElementById(button.dataset.navToggle);
            const willOpen = target && target.classList.contains('hidden');
            closeAll();
            if (willOpen) target.classList.remove('hidden');
        });
    });

    // Mở dropdown ngay khi di chuột vào (kiểu Steam global nav)
    document.querySelectorAll('[data-nav-hover]').forEach(wrapper => {
        let hideTimer;
        const menu = wrapper.querySelector('[data-nav-menu]');
        if (!menu) return;

        wrapper.addEventListener('mouseenter', () => {
            clearTimeout(hideTimer);
            closeAll();
            menu.classList.remove('hidden');
        });

        wrapper.addEventListener('mouseleave', () => {
            hideTimer = setTimeout(() => {
                menu.classList.add('hidden');
            }, 90);
        });
    });

    document.addEventListener('click', e => {
        if (!e.target.closest('[data-nav-toggle]') && !e.target.closest('[data-nav-menu]')) {
            closeAll();
        }
    });

    document.addEventListener('keydown', e => {
        if (e.key === 'Escape') closeAll();
    });
}

function initLiveSearch() {
    const input = document.getElementById('siteSearch');
    const box = document.getElementById('searchSuggestBox');
    const wrapper = document.getElementById('searchWrapper');
    const dropdown = document.getElementById('searchDropdown');
    const popular = document.getElementById('searchPopularBox');
    const clearButton = document.getElementById('siteSearchClear');
    if (!input || !box || !wrapper || !dropdown) return;

    let timer;
    const freeLabel = wrapper.dataset.freeLabel || 'Miễn phí';
    const fmt = v => Number(v || 0) <= 0
        ? freeLabel
        : Math.round(Number(v || 0)).toLocaleString('vi-VN').replace(/,/g, '.') + 'đ';

    function hide() {
        dropdown.classList.add('hidden');
    }

    function showPopular() {
        box.classList.add('hidden');
        popular?.classList.remove('hidden');
        dropdown.classList.remove('hidden');
    }

    function showSuggest(html) {
        popular?.classList.add('hidden');
        box.innerHTML = html;
        box.classList.remove('hidden');
        dropdown.classList.remove('hidden');
    }

    function updateClear() {
        clearButton?.classList.toggle('hidden', input.value.length === 0);
    }

    function escapeHtml(s) {
        return String(s).replace(/[&<>"']/g, ch => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch]));
    }

    async function search(q) {
        if (!q) {
            box.innerHTML = '';
            showPopular();
            return;
        }

        try {
            const res = await fetch('/Home/SearchSuggest?q=' + encodeURIComponent(q));
            if (!res.ok) {
                hide();
                return;
            }
            const items = await res.json();

            if (!items || items.length === 0) {
                showSuggest(
                    `<p class="search-dropdown-title">Kết quả tìm kiếm</p>` +
                    `<p class="search-empty-text">Không có kết quả phù hợp với từ khóa.</p>`
                );
                return;
            }

            const html =
                `<p class="search-dropdown-title">Kết quả tìm kiếm</p>` +
                `<div class="search-suggest-list">` +
                items.map(g => {
                    const priceHtml = Number(g.salePrice) <= 0
                        ? `<span class="search-pop-free">${freeLabel}</span>`
                        : g.discountPercent > 0
                            ? `<span class="search-pop-badge">-${g.discountPercent}%</span>` +
                              `<span class="search-pop-old">${fmt(g.originalPrice)}</span>` +
                              `<span class="search-pop-new">${fmt(g.salePrice)}</span>`
                            : `<span class="search-pop-new">${fmt(g.salePrice)}</span>`;

                    return `<a href="/Home/Detail/${encodeURIComponent(g.id)}" class="search-suggest-row">` +
                        `<img src="${escapeHtml(g.bannerUrl || '/images/games/placeholder.jpg')}" alt="" class="search-suggest-cover" />` +
                        `<div class="search-suggest-info">` +
                        `<p class="search-pop-title">${escapeHtml(g.title)}</p>` +
                        `<div class="search-pop-price">${priceHtml}</div>` +
                        `</div></a>`;
                }).join('') +
                `</div>`;
            showSuggest(html);
        } catch {
            hide();
        }
    }

    input.addEventListener('input', () => {
        updateClear();
        clearTimeout(timer);
        const q = input.value.trim();
        if (!q) {
            box.innerHTML = '';
            if (document.activeElement === input) showPopular();
            else hide();
            return;
        }
        popular?.classList.add('hidden');
        timer = setTimeout(() => search(q), 150);
    });

    input.addEventListener('focus', () => {
        updateClear();
        const q = input.value.trim();
        if (q) search(q);
        else showPopular();
    });

    clearButton?.addEventListener('click', () => {
        input.value = '';
        updateClear();
        showPopular();
        input.focus();
    });

    document.addEventListener('click', e => {
        if (!wrapper.contains(e.target)) hide();
    });

    document.addEventListener('keydown', e => {
        if (e.key === 'Escape') hide();
    });

    updateClear();
}

function boot() {
    const initializers = [
        initCarousel,
        initFilters,
        initOrderModal,
        initCartCheckout,
        initNotificationBadge,
        initProductActions,
        initCartActions,
        initCountdown,
        initReviews,
        initSteamCarousels,
        initHoverPreview,
        initMobileMenu,
        initNavDropdowns,
        initLiveSearch,
        initTrailer,
        createSnow
    ];
    for (const init of initializers) {
        try {
            init();
        } catch (err) {
            console.error('Init failed:', init.name, err);
        }
    }
}

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', boot);
} else {
    boot();
}
